using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Interop;
using ScriptPortal.Vegas;
using TextSplitter.Presentations;

public class EntryPoint
{
    public void FromVegas(Vegas vegas)
    {
        try
        {
            var events = vegas.Project.Tracks.OfType<VideoTrack>()
                .SelectMany(t => t.Events.OfType<VideoEvent>()).Where(e => e.Selected).ToList();
            if (events.Count == 0) throw new InvalidOperationException("请先在时间线上选择 VEGAS「字幕与文字」事件。");
            var plans = events.Select(e => new SplitPlan(e)).ToList();
            var window = new SplitWindow(plans.SelectMany(p => p.Letters).ToList(), plans.Count);
            new WindowInteropHelper(window).Owner = vegas.MainWindow.Handle;
            if (window.ShowDialog() != true) return;
            using (var undo = new UndoBlock(vegas.Project, "逐字分割"))
            {
                try
                {
                    foreach (var plan in plans) plan.Apply(vegas.Project, window.MuteOriginal);
                }
                catch
                {
                    undo.Cancel = true;
                    throw;
                }
            }
            vegas.UpdateUI();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "文字分割", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}

namespace TextSplitter.Presentations
{
    internal sealed class SplitPlan
    {
        readonly VideoEvent source;
        readonly VideoTrack track;
        readonly Media media;
        readonly OFXEffect fx;
        public readonly List<Letter> Letters;

        public SplitPlan(VideoEvent item)
        {
            source = item;
            track = (VideoTrack)item.Track;
            media = item.ActiveTake?.Media;
            var generator = media?.Generator;
            if (generator == null || !generator.IsOFX ||
                generator.PlugIn.UniqueID.IndexOf(":titlesandtext", StringComparison.OrdinalIgnoreCase) < 0)
                throw new InvalidOperationException("请选择 VEGAS「字幕与文字」生成器事件。");
            fx = generator.OFXEffect;
            var video = item.Project.Video;
            var stream = media.GetVideoStreamByIndex(0);
            if (stream.Width != video.Width || stream.Height != video.Height ||
                Math.Abs(video.PixelAspectRatio - 1) > .0001 || Math.Abs(stream.PixelAspectRatio - 1) > .0001)
                throw new InvalidOperationException("请将生成媒体尺寸设为项目尺寸，并使用方形像素。");

            if (item.Locked || item.Mute || track.Mute || track.Solo || track.IsCompositingChild ||
                track.IsCompositingParent || track.CompositeMode != CompositeMode.SrcAlpha ||
                track.Effects.Count != 0 || item.Effects.Count != 0 || media.Effects.Count != 0 ||
                track.Envelopes.Count != 0 || track.TrackMotion.ShadowEnabled || track.TrackMotion.GlowEnabled ||
                item.FadeIn.Transition != null || item.FadeOut.Transition != null)
                throw new InvalidOperationException("请使用未锁定、未静音的普通二维轨道，移除效果、转场、包络和父子合成后再分割。");

            var motion = track.TrackMotion.MotionKeyframes;
            var pan = item.VideoMotion.Keyframes;
            if (motion.Count != 1 || pan.Count != 1 ||
                Math.Abs(motion[0].Width - video.Width) > .01 || Math.Abs(motion[0].Height - video.Height) > .01 ||
                Math.Abs(motion[0].RotationZ) > .00001 || Math.Abs(motion[0].OrientationZ) > .00001 ||
                !At(pan[0].TopLeft, 0, 0) || !At(pan[0].TopRight, video.Width, 0) ||
                !At(pan[0].BottomLeft, 0, video.Height) || !At(pan[0].BottomRight, video.Width, video.Height))
                throw new InvalidOperationException("目前支持静态轨道平移，请先重置事件平移/裁切及轨道缩放、旋转和动画。");

            foreach (OFXParameter param in fx.Parameters)
                if (param.CanAnimate && param.IsAnimated)
                    throw new InvalidOperationException("请先移除生成器关键帧（" + param.Label + "）。");
            if (((OFXChoiceParameter)fx["collection"]).Value.Index != 0 ||
                ((OFXRGBAParameter)fx["Background"]).Value.A > 0)
                throw new InvalidOperationException("请将文字动画设为「无」，并将背景设为透明。");

            var location = ((OFXDouble2DParameter)fx["Location"]).Value;
            Letters = Layout.Split(((OFXStringParameter)fx["Text"]).Value, video.Width, video.Height,
                Number("Scale"), Number("Tracking"), Number("LineSpacing"), location.X, location.Y,
                ((OFXChoiceParameter)fx["Alignment"]).Value.Index);
            foreach (var letter in Letters)
            {
                letter.X += motion[0].PositionX;
                letter.Y += motion[0].PositionY;
            }
        }

        static bool At(VideoMotionVertex point, int x, int y) =>
            Math.Abs(point.X - x) < .01 && Math.Abs(point.Y - y) < .01;

        double Number(string name) => ((OFXDoubleParameter)fx[name]).Value;

        void SetText(OFXEffect target, Letter letter)
        {
            foreach (string name in new[] { "Scale", "Tracking", "LineSpacing", "OutlineWidth",
                "ShadowBlur", "ShadowOffsetX", "ShadowOffsetY" })
                ((OFXDoubleParameter)target[name]).Value = Number(name);
            foreach (string name in new[] { "TextColor", "OutlineColor", "ShadowColor", "Background" })
                ((OFXRGBAParameter)target[name]).Value = ((OFXRGBAParameter)fx[name]).Value;
            ((OFXBooleanParameter)target["ShadowEnable"]).Value = ((OFXBooleanParameter)fx["ShadowEnable"]).Value;
            var anchor = (OFXChoiceParameter)target["Alignment"];
            anchor.Value = anchor.Choices[4];
            ((OFXDouble2DParameter)target["Location"]).Value = new OFXDouble2D { X = .5, Y = .5 };
            ((OFXStringParameter)target["Text"]).Value = letter.Rtf;
            target.AllParametersChanged();
        }

        public void Apply(Project project, bool mute)
        {
            int index = 0;
            foreach (var letter in Letters)
            {
                var layer = new VideoTrack(project, track.Index, $"{++index:00}  {letter.Text}");
                project.Tracks.Add(layer);
                layer.CompositeLevel = track.CompositeLevel;
                var frame = layer.TrackMotion.MotionKeyframes[0];
                frame.PositionX = letter.X;
                frame.PositionY = letter.Y;
                var copy = new Media(media.Generator.PlugIn);
                copy.Length = media.Length;
                var stream = copy.GetVideoStreamByIndex(0);
                stream.Size = media.GetVideoStreamByIndex(0).Size;
                stream.PixelAspectRatio = 1;
                var output = layer.AddVideoEvent(source.Start, source.Length);
                output.AddTake(stream);
                SetText(copy.Generator.OFXEffect, letter);
                output.FadeIn.Length = source.FadeIn.Length;
                output.FadeOut.Length = source.FadeOut.Length;
                output.FadeIn.Curve = source.FadeIn.Curve;
                output.FadeOut.Curve = source.FadeOut.Curve;
                output.FadeIn.Gain = source.FadeIn.Gain;
                output.Selected = true;
            }
            if (mute) source.Mute = true;
            source.Selected = false;
        }
    }
}
