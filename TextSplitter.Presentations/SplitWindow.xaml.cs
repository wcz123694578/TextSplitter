using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using ScriptPortal.MediaSoftware.Skins;

namespace TextSplitter.Presentations
{
    public partial class SplitWindow : Window
    {
        internal SplitWindow(List<Letter> letters, int count)
        {
            InitializeComponent();
            var colors = Skins.Colors;
            SetBrush("Panel", colors.Background);
            SetBrush("Ink", colors.WindowText);
            SetBrush("Paper", colors.WindowBackground);
            SetBrush("Edge", colors.ControlDark);
            SetBrush("Face", colors.ButtonFace);
            SetBrush("Label", colors.ButtonText);
            SetBrush("Accent", colors.Highlight);
            SetBrush("OnAccent", colors.HighlightText);
            Summary.Text = $"已选 {count} 个事件，新增 {letters.Count} 条轨道";
            Rows.ItemsSource = letters;
        }

        void SetBrush(string key, System.Drawing.Color c)
        {
            var brush = new SolidColorBrush(Color.FromRgb(c.R, c.G, c.B));
            brush.Freeze();
            Resources[key] = brush;
        }

        public bool MuteOriginal => Mute.IsChecked == true;
        void Confirm(object sender, RoutedEventArgs e) => DialogResult = true;
    }
}
