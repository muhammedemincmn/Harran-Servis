using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using Servis.Business;

namespace Servis.UI
{
    internal sealed partial class MainForm
    {
        private Control AssistantPage()
        {
            var page = Columns(100);
            page.RowCount = 6;
            page.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
            page.RowStyles.Add(new RowStyle(SizeType.Absolute, 114));
            page.RowStyles.Add(new RowStyle(SizeType.Absolute, 57));
            page.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            page.RowStyles.Add(new RowStyle(SizeType.Absolute, 59));
            page.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));

            var top = Columns(70, 30);
            top.Padding = new Padding(6, 0, 6, 0);
            var title = Caption("Dönem özeti", 14, Ink, true);
            top.Controls.Add(title, 0, 0);
            var date = new DateEdit { DateTime = DateTime.Today, Width = 170, Anchor = AnchorStyles.Right };
            date.Properties.Appearance.Font = new Font("Segoe UI Semibold", 11);
            date.Properties.Mask.EditMask = "MMMM yyyy";
            date.Properties.Mask.UseMaskAsDisplayFormat = true;
            date.Properties.AllowNullInput = DevExpress.Utils.DefaultBoolean.False;
            top.Controls.Add(date, 1, 0);
            page.Controls.Add(top, 0, 0);

            var cards = Columns(33, 33, 34);
            page.Controls.Add(cards, 0, 1);
            var actions = Columns(24, 22, 27, 27);
            page.Controls.Add(actions, 0, 2);
            var finance = AssistantButton("Finans özeti", "", Blue);
            var fleet = AssistantButton("Araç doluluğu", "", Teal);
            var reminder = AssistantButton("Hatırlatma taslağı", "", Color.FromArgb(106, 66, 176));
            var debtors = AssistantButton("Borçluları göster", "", Brand.Night);
            actions.Controls.Add(finance, 0, 0);
            actions.Controls.Add(fleet, 1, 0);
            actions.Controls.Add(reminder, 2, 0);
            actions.Controls.Add(debtors, 3, 0);

            var response = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(18, 10, 18, 12),
                Margin = new Padding(6, 7, 6, 6) };
            var status = Caption("", 11, Blue, true);
            status.Dock = DockStyle.Top;
            status.Height = 36;
            var result = new MemoEdit { Dock = DockStyle.Fill };
            result.Properties.ReadOnly = true;
            result.Properties.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
            result.Properties.Appearance.BackColor = Color.White;
            result.Properties.Appearance.ForeColor = Ink;
            result.Properties.Appearance.Font = new Font("Segoe UI", 11);
            result.Properties.ScrollBars = ScrollBars.Vertical;
            response.Controls.Add(result);
            response.Controls.Add(status);
            page.Controls.Add(response, 0, 3);

            var composer = Columns(80, 20);
            var prompt = new TextEdit { Dock = DockStyle.Fill, Margin = new Padding(6, 7, 6, 7) };
            prompt.Properties.AutoHeight = false;
            prompt.Properties.Appearance.Font = new Font("Segoe UI", 11);
            prompt.Properties.NullValuePrompt = "Örneğin, bu ay ne kadar alacağımız kaldı?";
            prompt.Properties.ShowNullValuePromptWhenFocused = true;
            var send = AssistantButton("Asistana sor", "", Brand.Gold);
            Brand.Style(send, Brand.Gold, Ink);
            composer.Controls.Add(prompt, 0, 0);
            composer.Controls.Add(send, 1, 0);
            page.Controls.Add(composer, 0, 4);
            var note = Caption("Sorular ve toplu veriler API’ye iletilir. Kişisel bilgi yazmayın. Borçlu listesi yalnızca bu cihazda açılır.", 9, Muted);
            note.Padding = new Padding(6, 0, 0, 0);
            page.Controls.Add(note, 0, 5);

            var assistant = new HttpServiceAssistant(operations);
            var cancellation = new CancellationTokenSource();
            page.Disposed += (sender, args) =>
            {
                cancellation.Cancel();
                cancellation.Dispose();
            };

            void Display(string headingText, string text, Color color)
            {
                if (page.IsDisposed) return;
                status.ForeColor = color;
                status.Text = headingText;
                result.Text = text;
                result.SelectionStart = 0;
            }

            List<DebtRow> open = null;
            void RefreshMonth()
            {
                var month = new DateTime(date.DateTime.Year, date.DateTime.Month, 1);
                var summary = operations.Summary(month);
                open = operations.Debts().Where(x => x.Period == month && x.Remaining > 0).ToList();
                title.Text = month.ToString("MMMM yyyy") + "   /   Dönem özeti";
                cards.SuspendLayout();
                while (cards.Controls.Count > 0) cards.Controls[0].Dispose();
                cards.Controls.Add(Card("Tahsilat", summary.Income.ToString("N2") + " ₺", "Ödeme tarihine göre",
                    Color.FromArgb(0, 105, 97), Teal, ""), 0, 0);
                cards.Controls.Add(Card("Gider", summary.Expense.ToString("N2") + " ₺",
                    "Net " + (summary.Income - summary.Expense).ToString("N2") + " ₺", Coral, Color.FromArgb(219, 88, 47), ""), 1, 0);
                cards.Controls.Add(Card("Kalan borç", open.Sum(x => x.Remaining).ToString("N2") + " ₺",
                    open.Count + " açık borç", Blue, Color.FromArgb(72, 110, 211), ""), 2, 0);
                cards.ResumeLayout();
                Display("Servis asistanı", "Bir konu seçerek soru hazırlayın veya aşağıya kendi sorunuzu yazın.\r\n\r\n" +
                    "Öğrenci bazında kalan tutarları görmek için “Borçluları göster” seçeneğini kullanın.", Blue);
            }

            debtors.Click += (sender, args) =>
            {
                var lines = open.OrderByDescending(x => x.Remaining)
                    .Select(x => x.Student + "     •     " + x.Remaining.ToString("N2") + " ₺");
                Display("Yerel borç listesi   /   " + date.DateTime.ToString("MMMM yyyy"),
                    open.Count == 0 ? "Bu dönemde açık borç yok." : string.Join("\r\n", lines), Teal);
            };

            void Prepare(string question)
            {
                prompt.Text = question;
                prompt.Focus();
                prompt.SelectionStart = prompt.Text.Length;
            }
            finance.Click += (sender, args) => Prepare("Bu ayın tahsilatını, giderlerini, net gelirini ve açık borçlarını özetle.");
            fleet.Click += (sender, args) => Prepare("Araçların doluluklarını değerlendir ve boş koltuğu en fazla olan araçları belirt.");
            reminder.Click += (sender, args) => Prepare("Açık servis borcu için [Veli] ve [Tutar] içeren kısa bir ödeme hatırlatması yaz.");
            date.EditValueChanged += (sender, args) => Feedback.Run(this, RefreshMonth);
            prompt.KeyDown += (sender, args) =>
            {
                if (args.KeyCode != Keys.Enter) return;
                args.SuppressKeyPress = true;
                if (send.Enabled) send.PerformClick();
            };
            send.Click += async (sender, args) =>
            {
                if (!send.Enabled) return;
                var question = prompt.Text.Trim();
                if (question.Length == 0)
                {
                    Display("Soru eksik", "Bir konu seçin veya soru yazın.", Coral);
                    prompt.Focus();
                    return;
                }
                var month = date.DateTime;
                date.Enabled = actions.Enabled = prompt.Enabled = send.Enabled = false;
                Display("Yanıt hazırlanıyor…", question, Blue);
                try
                {
                    var answer = await assistant.AskAsync(question, month, cancellation.Token);
                    Display("Yapay zekâ yanıtı   /   " + month.ToString("MMMM yyyy"), answer.Replace("**", ""), Teal);
                }
                catch (ValidationException error) { Display("Asistan ayarları", error.Message, Coral); }
                catch (OperationCanceledException) { Display("Zaman aşımı", "Yanıt süresi doldu. Tekrar deneyin.", Coral); }
                catch (HttpRequestException) { Display("Bağlantı hatası", "Servise ulaşılamadı. Ağ bağlantısını ve API adresini kontrol edin.", Coral); }
                catch (Exception) { Display("İşlem tamamlanamadı", "Dönem verilerini ve asistan ayarlarını kontrol edin.", Coral); }
                finally
                {
                    if (!page.IsDisposed) date.Enabled = actions.Enabled = prompt.Enabled = send.Enabled = true;
                }
            };
            RefreshMonth();
            return page;
        }

        private static SimpleButton AssistantButton(string text, string icon, Color color)
        {
            var button = new SimpleButton { Text = text, Dock = DockStyle.Fill, Margin = new Padding(6, 7, 6, 7) };
            Brand.Style(button, color, Color.White);
            button.Image = Brand.Symbol(icon, color == Brand.Gold ? Ink : Color.White);
            return button;
        }
    }
}
