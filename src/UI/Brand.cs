using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using DevExpress.XtraEditors;

namespace Servis.UI
{
    internal static class Brand
    {
        public static readonly Color Night = Color.FromArgb(20, 33, 64);
        public static readonly Color Gold = Color.FromArgb(255, 188, 59);
        public static readonly Color Aqua = Color.FromArgb(0, 136, 122);
        public static readonly Color Indigo = Color.FromArgb(53, 82, 192);

        public static void Style(SimpleButton button, Color background, Color foreground)
        {
            button.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.UltraFlat;
            button.Appearance.BackColor = background;
            button.Appearance.ForeColor = foreground;
            button.Appearance.Font = new Font("Segoe UI Semibold", 9.5f);
            button.AppearanceHovered.BackColor = ControlPaint.Light(background, 0.18f);
            button.AppearanceHovered.ForeColor = foreground;
            button.Cursor = Cursors.Hand;
        }

        public static Control Logo()
        {
            var logo = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty, BackColor = Night };
            logo.Paint += (sender, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                int y = (logo.Height - 36) / 2;
                using (var gold = new SolidBrush(Gold))
                using (var dark = new SolidBrush(Night))
                using (var title = new Font("Segoe UI", 13, FontStyle.Bold))
                using (var subtitle = new Font("Segoe UI Semibold", 8))
                {
                    g.FillEllipse(gold, 0, y - 3, 42, 42);
                    g.FillRectangle(dark, 10, y + 6, 22, 22);
                    g.FillRectangle(gold, 13, y + 9, 16, 10);
                    g.FillRectangle(dark, 12, y + 26, 4, 5);
                    g.FillRectangle(dark, 26, y + 26, 4, 5);
                    g.FillEllipse(gold, 13, y + 22, 3, 3);
                    g.FillEllipse(gold, 26, y + 22, 3, 3);
                    g.DrawString("Harran Servis", title, Brushes.White, 49, y - 3);
                    g.DrawString("Ş A N L I U R F A", subtitle, gold, 51, y + 21);
                }
            };
            return logo;
        }

        public static Bitmap Symbol(string glyph, Color color)
        {
            var image = new Bitmap(21, 21);
            using (var graphics = Graphics.FromImage(image))
            using (var font = new Font("Segoe MDL2 Assets", 12))
                TextRenderer.DrawText(graphics, glyph, font, new Rectangle(0, 0, 21, 21), color,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            return image;
        }
    }

    internal sealed class MetricTile : Panel
    {
        private readonly Color start;
        private readonly Color end;
        private readonly string symbol;

        public MetricTile(Color start, Color end, string symbol)
        {
            this.start = start;
            this.end = end;
            this.symbol = symbol;
            DoubleBuffered = true;
            ResizeRedraw = true;
            Dock = DockStyle.Fill;
            Padding = new Padding(16, 9, 4, 9);
            Margin = new Padding(6, 4, 6, 8);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            if (Width == 0 || Height == 0) return;
            var graphics = e.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var gradient = new LinearGradientBrush(ClientRectangle, start, end, 28f))
            using (var decor = new SolidBrush(Color.FromArgb(24, Color.White)))
            using (var icon = new Font("Segoe MDL2 Assets", 15))
            {
                graphics.FillRectangle(gradient, ClientRectangle);
                graphics.FillEllipse(decor, Width - 68, -44, 126, 126);
                graphics.FillEllipse(decor, Width - 46, Height - 45, 80, 80);
                graphics.DrawString(symbol, icon, Brushes.White, Width - 40, 12);
            }
        }
    }
}
