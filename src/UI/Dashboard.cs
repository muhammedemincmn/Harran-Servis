using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DevExpress.XtraBars;
using DevExpress.XtraBars.Ribbon;
using DevExpress.XtraCharts;
using DevExpress.XtraEditors;
using Servis.Business;
using Servis.Entities;

namespace Servis.UI
{
    internal sealed partial class MainForm
    {
        private static readonly Color Ink = Brand.Night;
        private static readonly Color Canvas = Color.FromArgb(237, 241, 249);
        private static readonly Color Teal = Brand.Aqua;
        private static readonly Color Blue = Brand.Indigo;
        private static readonly Color Coral = Color.FromArgb(185, 60, 41);
        private static readonly Color Muted = Color.FromArgb(83, 104, 128);
        private readonly bool isDemo;
        private readonly Label heading = Caption("", 15, Color.White, true);

        private static Label Caption(string text, float size, Color color, bool bold = false)
        {
            return new Label { Text = text, Font = new Font(bold ? "Segoe UI Semibold" : "Segoe UI", size),
                ForeColor = color, BackColor = Color.Transparent, AutoEllipsis = true,
                TextAlign = ContentAlignment.MiddleLeft, Dock = DockStyle.Fill, Margin = Padding.Empty };
        }

        private Control Header()
        {
            var row = new TableLayoutPanel { Dock = DockStyle.Top, Height = 70, BackColor = Ink,
                ColumnCount = 5, RowCount = 1, Padding = new Padding(18, 0, 18, 0) };
            row.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 212));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 158));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 124));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 188));
            row.Controls.Add(Brand.Logo(), 0, 0);
            row.Controls.Add(heading, 1, 0);
            row.Controls.Add(Caption(isDemo ? "●   Demo oturumu" : user.Username, 10, Brand.Gold), 2, 0);
            var shortcuts = new SimpleButton { Text = "Hızlı işlemler", Anchor = AnchorStyles.None, Size = new Size(108, 32) };
            Brand.Style(shortcuts, Color.FromArgb(49, 68, 108), Color.White);
            shortcuts.Click += (sender, args) =>
            {
                var ribbon = Controls.OfType<RibbonControl>().Single();
                ribbon.Minimized = false;
                ribbon.Visible = !ribbon.Visible;
            };
            row.Controls.Add(shortcuts, 3, 0);
            var demo = new SimpleButton { Text = isDemo ? "Yönetici girişini aç" : "Örnek verileri aç  •  432",
                Size = new Size(179, 32), Anchor = AnchorStyles.None };
            Brand.Style(demo, Brand.Gold, Ink);
            demo.Click += (sender, args) => Feedback.Run(this, () =>
                System.Diagnostics.Process.Start(Application.ExecutablePath, isDemo ? "" : "--demo"));
            row.Controls.Add(demo, 4, 0);
            return row;
        }

        private void Shortcuts(RibbonControl ribbon)
        {
            var group = new RibbonPageGroup("Sık kullanılan ekranlar");
            ribbonPage.Groups.Add(group);
            Action<string, Func<Control>> add = (title, create) =>
            {
                var button = new BarButtonItem { Caption = title, RibbonStyle = RibbonItemStyles.SmallWithoutText | RibbonItemStyles.SmallWithText };
                ribbon.Items.Add(button);
                group.ItemLinks.Add(button);
                button.ItemClick += (sender, args) => Feedback.Run(this, () => ShowPage(title, create()));
            };
            add("Aylık Borçlar", DebtPage);
            add("Tahsilatlar ve Makbuzlar", PaymentPage);
            add("Aylık Finans Özeti", FinancePage);
        }

        private Control DashboardPage()
        {
            var today = DateTime.Today;
            var summary = operations.Summary(today);
            var payments = operations.Payments();
            var expenses = operations.List<Expense>();
            var debts = operations.Debts();
            var month = new DateTime(today.Year, today.Month, 1);
            var current = debts.Where(x => x.Period == month).ToList();
            var page = new TableLayoutPanel { BackColor = Canvas, ColumnCount = 1, RowCount = 4 };
            page.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            page.RowStyles.Add(new RowStyle(SizeType.Absolute, 124));
            page.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
            page.RowStyles.Add(new RowStyle(SizeType.Percent, 45));
            var date = Caption("Şanlıurfa   •   " + today.ToString("MMMM yyyy"), 14, Ink, true);
            page.Controls.Add(date, 0, 0);
            var cards = Columns(25, 25, 25, 25);
            cards.Controls.Add(Card("Aktif öğrenci", summary.Students.ToString(), summary.Vehicles.Count + " servis aracı", Blue, Color.FromArgb(69, 118, 231), ""), 0, 0);
            cards.Controls.Add(Card("Aylık tahsilat", summary.Income.ToString("N0") + " ₺", payments.Count(x => x.Date >= month && x.Date < month.AddMonths(1)) + " ödeme", Color.FromArgb(0, 111, 101), Color.FromArgb(0, 157, 136), ""), 1, 0);
            cards.Controls.Add(Card("Aylık gider", summary.Expense.ToString("N0") + " ₺", "Net " + (summary.Income - summary.Expense).ToString("N0") + " ₺", Coral, Color.FromArgb(225, 94, 48), ""), 2, 0);
            cards.Controls.Add(Card("Dönem alacağı", current.Sum(x => x.Remaining).ToString("N0") + " ₺",
                current.Count(x => x.Remaining > 0) + " açık borç", Color.FromArgb(100, 54, 170), Color.FromArgb(145, 85, 210), ""), 3, 0);
            page.Controls.Add(cards, 0, 1);

            var middle = Columns(63, 37);
            var chart = new ChartControl { CrosshairEnabled = DevExpress.Utils.DefaultBoolean.False, Dock = DockStyle.Fill, BorderOptions = { Visibility = DevExpress.Utils.DefaultBoolean.False } };
            var income = new Series("Tahsilat", ViewType.Bar);
            var expense = new Series("Gider", ViewType.Bar);
            income.View.Color = Teal;
            expense.View.Color = Color.FromArgb(247, 131, 74);
            for (int i = -5; i <= 0; i++)
            {
                var start = month.AddMonths(i);
                var end = start.AddMonths(1);
                var name = start.ToString("MMM");
                income.Points.Add(new SeriesPoint(name, (double)payments.Where(x => x.Date >= start && x.Date < end).Sum(x => x.Amount)));
                expense.Points.Add(new SeriesPoint(name, (double)expenses.Where(x => x.Date >= start && x.Date < end).Sum(x => x.Amount) / 100));
            }
            chart.Series.AddRange(new[] { income, expense });
            chart.Legend.Direction = LegendDirection.LeftToRight;
            chart.Legend.AlignmentHorizontal = LegendAlignmentHorizontal.Right;
            chart.Legend.AlignmentVertical = LegendAlignmentVertical.TopOutside;
            chart.Legend.Border.Visibility = DevExpress.Utils.DefaultBoolean.False;
            var diagram = (XYDiagram)chart.Diagram;
            diagram.AxisY.GridLines.Color = Color.FromArgb(229, 235, 246);
            diagram.AxisY.Label.TextColor = Muted;
            diagram.AxisX.Label.TextColor = Muted;
            diagram.AxisX.Color = Canvas;
            diagram.AxisY.Color = Canvas;
            diagram.AxisY.Label.TextPattern = "{V:N0}";
            diagram.AxisX.Label.ResolveOverlappingOptions.AllowRotate = false;
            middle.Controls.Add(Section("Tahsilat ve giderler   •   Son 6 ay (₺)", chart), 0, 0);

            int seats = summary.Vehicles.Sum(x => x.Capacity);
            int occupied = summary.Vehicles.Sum(x => x.Occupied);
            var ring = new ChartControl { Dock = DockStyle.Fill };
            var series = new Series("Koltuklar", ViewType.Doughnut);
            series.Points.Add(new SeriesPoint("Dolu", occupied) { Color = Blue });
            series.Points.Add(new SeriesPoint("Boş", seats - occupied) { Color = Brand.Gold });
            series.LabelsVisibility = DevExpress.Utils.DefaultBoolean.False;
            ring.Series.Add(series);
            ring.Legend.Visibility = DevExpress.Utils.DefaultBoolean.False;
            ring.BorderOptions.Visibility = DevExpress.Utils.DefaultBoolean.False;
            var seatPanel = new Panel { Dock = DockStyle.Fill };
            var seatLabel = Caption(occupied + " dolu     /     " + (seats - occupied) + " boş koltuk", 10, Muted, true);
            seatLabel.TextAlign = ContentAlignment.MiddleCenter;
            seatLabel.Dock = DockStyle.Bottom;
            seatLabel.Height = 30;
            seatPanel.Controls.Add(ring);
            seatPanel.Controls.Add(seatLabel);
            middle.Controls.Add(Section("Filo doluluğu   " + (seats == 0 ? "—" : ((double)occupied / seats).ToString("P0")), seatPanel), 1, 0);
            page.Controls.Add(middle, 0, 2);

            var lower = Columns(63, 37);
            var recent = Columns(48, 27, 25);
            recent.RowCount = 6;
            int row = 0;
            foreach (var payment in payments.Take(6))
            {
                recent.RowStyles.Add(new RowStyle(SizeType.Percent, 16.66f));
                recent.Controls.Add(Caption(payment.Student, 9.5f, Ink), 0, row);
                recent.Controls.Add(Caption(payment.Date.ToString("dd MMM yyyy"), 9, Muted), 1, row);
                recent.Controls.Add(Caption(payment.Amount.ToString("N2") + " ₺", 9.5f, Teal, true), 2, row++);
            }
            if (row == 0) recent.Controls.Add(Caption("Henüz tahsilat yok.", 10, Muted), 0, 0);
            lower.Controls.Add(Section("Son tahsilatlar", recent), 0, 0);
            var fleet = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown,
                WrapContents = false, AutoScroll = true };
            foreach (var vehicle in summary.Vehicles.OrderByDescending(x => (double)x.Occupied / x.Capacity))
            {
                var item = new TableLayoutPanel { Width = 218, Height = 28, ColumnCount = 3, Margin = Padding.Empty };
                item.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 82));
                item.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 80));
                item.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 56));
                var plate = Caption(vehicle.Plate, 9, Ink, true);
                plate.BackColor = Color.FromArgb(231, 238, 253);
                plate.TextAlign = ContentAlignment.MiddleCenter;
                plate.Margin = new Padding(0, 2, 4, 2);
                item.Controls.Add(plate, 0, 0);
                var bar = new Panel { Width = 68, Height = 7, BackColor = Canvas, Anchor = AnchorStyles.Left };
                bar.Controls.Add(new Panel { Dock = DockStyle.Left, Width = 68 * vehicle.Occupied / vehicle.Capacity, BackColor = vehicle.Occupied == vehicle.Capacity ? Coral : Teal });
                item.Controls.Add(bar, 1, 0);
                item.Controls.Add(Caption(vehicle.Occupied + " / " + vehicle.Capacity, 9, Muted), 2, 0);
                fleet.Controls.Add(item);
            }
            lower.Controls.Add(Section("Araç başına yolcu", fleet), 1, 0);
            page.Controls.Add(lower, 0, 3);
            return page;
        }

        private static TableLayoutPanel Columns(params int[] widths)
        {
            var table = new TableLayoutPanel { Dock = DockStyle.Fill, Margin = Padding.Empty, ColumnCount = widths.Length, RowCount = 1 };
            foreach (int width in widths) table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, width));
            return table;
        }

        private static Panel Section(string title, Control content)
        {
            var panel = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = new Padding(5, 6, 5, 6),
                Padding = new Padding(15, 7, 15, 10) };
            var label = Caption(title, 11, Ink, true);
            label.Dock = DockStyle.Top;
            label.Height = 36;
            label.Padding = new Padding(9, 0, 0, 0);
            label.Paint += (sender, args) =>
            {
                using (var accent = new SolidBrush(Brand.Gold))
                    args.Graphics.FillRectangle(accent, 0, 10, 4, 16);
            };
            panel.Controls.Add(content);
            panel.Controls.Add(label);
            return panel;
        }

        private static Control Card(string title, string value, string note, Color color, Color end, string icon)
        {
            var panel = new MetricTile(color, end, icon);
            var label = Caption(title, 10, Color.White, true);
            label.Dock = DockStyle.Top;
            label.Height = 24;
            var detail = Caption(note, 9, Color.White);
            detail.Dock = DockStyle.Bottom;
            detail.Height = 23;
            panel.Controls.Add(Caption(value, 18, Color.White, true));
            panel.Controls.Add(label);
            panel.Controls.Add(detail);
            return panel;
        }
    }
}
