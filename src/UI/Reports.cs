using System.Drawing;
using DevExpress.XtraReports.UI;
using Servis.Business;

namespace Servis.UI
{
    internal static class Reports
    {
        public static void Receipt(PaymentRow payment, string file)
        {
            using (var report = new XtraReport())
            {
                report.DisplayName = "Servis Tahsilat Makbuzu";
                var detail = new DetailBand { HeightF = 270 };
                report.Bands.Add(detail);
                Line(detail, "Harran Servis   /   Şanlıurfa     •     Tahsilat Makbuzu", 8, 15, true);
                Line(detail, "Makbuz no: " + payment.Id, 52);
                Line(detail, "Öğrenci: " + payment.Student, 84);
                Line(detail, "Borç dönemi: " + payment.Period.ToString("MM/yyyy"), 116);
                Line(detail, "Ödeme tarihi: " + payment.Date.ToString("dd.MM.yyyy"), 148);
                Line(detail, "Ödeme yöntemi: " + payment.Method, 180);
                Line(detail, "Tahsil edilen: " + payment.Amount.ToString("c"), 218, 13, true);
                report.ExportToPdf(file);
            }
        }

        private static void Line(DetailBand band, string text, float top, float size = 11, bool bold = false)
        {
            band.Controls.Add(new XRLabel
            {
                Text = text,
                ForeColor = bold ? Brand.Aqua : Brand.Night,
                BoundsF = new RectangleF(0, top, 620, 30),
                Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular)
            });
        }
    }
}
