using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using ScriptPortal.MediaSoftware.TextGen.CoreGraphics.FilterLibrary;
using ScriptPortal.MediaSoftware.TextGen.CoreGraphics.NodeLibrary;
using ScriptPortal.MediaSoftware.TextGen.OFXInterop;

namespace TextSplitter.Presentations
{
    internal sealed class Letter
    {
        public string Text { get; set; }
        public string Rtf;
        public double X { get; set; }
        public double Y { get; set; }
    }

    internal static class Layout
    {
        public static List<Letter> Split(string rtf, int width, int height, double scale,
            double tracking, double spacing, double x, double y, int anchor)
        {
            if (anchor < 0 || anchor > 8 || scale <= 0 || double.IsNaN(scale))
                throw new InvalidOperationException("无法识别锚点或缩放比例。");

            // Let the installed Titles & Text engine resolve fonts, kerning and baselines.
            var titler = new Titler();
            var filter = new FilterObject(new FilterNode(titler));
            filter.setTextRtf(rtf);
            double w = 0, h = 0, largeW = 0, largeH = 0;
            filter.getTextSize(width, height, 1, ref w, ref h, ref largeW, ref largeH);
            filter.setParameters(new TextParameters {
                RenderWidth = width, RenderHeight = height, Scale = scale,
                Tracking = tracking, LineSpacing = spacing
            });
            var node = titler.MetaTextNodes[0];
            node.UpdateSubNodeMatrices();
            var block = node.BoundingRectangle;
            var boxes = new Dictionary<int, RectangleF>();
            foreach (var line in node.Lines)
                foreach (var word in line.Words)
                    foreach (var c in word.Characters)
                        boxes[c.TextSourceIndex] = c.BoundingRectangle;

            var result = new List<Letter>();
            using (var editor = new RichTextBox { DetectUrls = false, WordWrap = false })
            {
                editor.Rtf = rtf;
                var elements = StringInfo.GetTextElementEnumerator(editor.Text);
                while (elements.MoveNext())
                {
                    string text = elements.GetTextElement();
                    if (string.IsNullOrWhiteSpace(text)) continue;
                    int index = elements.ElementIndex;
                    if (!boxes.TryGetValue(index, out var box))
                        throw new InvalidOperationException("无法匹配字符位置，第 " + (index + 1) + " 个字符。");
                    for (int j = 1; j < text.Length; j++)
                        if (boxes.TryGetValue(index + j, out var part))
                            box = RectangleF.Union(box, part);

                    editor.Select(index, text.Length);
                    double dx = box.Left + box.Width / 2.0 - block.Left - (anchor % 3) * block.Width / 2.0;
                    double dy = box.Top + box.Height / 2.0 - block.Top - (anchor / 3) * block.Height / 2.0;
                    result.Add(new Letter {
                        Text = text, Rtf = editor.SelectedRtf,
                        X = (x - .5) * width + dx, Y = (y - .5) * height - dy
                    });
                }
            }
            if (result.Count == 0) throw new InvalidOperationException("所选事件没有可分割的文字。");
            return result;
        }
    }
}
