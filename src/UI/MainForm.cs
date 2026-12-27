using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraBars.Ribbon;

using DevExpress.XtraEditors;
using Servis.Business;
using Servis.Entities;

namespace Servis.UI
{
    internal sealed partial class MainForm : XtraForm
    {
        private readonly Operations operations;
        private readonly User user;
        private readonly PanelControl body = new PanelControl { Dock = DockStyle.Fill, Padding = new Padding(14) };
        private readonly RibbonPage ribbonPage = new RibbonPage("Genel Bakış");
        private readonly AccordionControl navigation = new AccordionControl { Dock = DockStyle.Left, Width = 228 };
        private readonly Dictionary<string, AccordionControlElement> groups = new Dictionary<string, AccordionControlElement>();

        public MainForm(Operations operations, User user, bool demo = false)
        {
            this.operations = operations;
            this.user = user;
            isDemo = demo;
            Text = "Harran Servis • Şanlıurfa • " + user.Username;
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(980, 680);
            var area = Screen.FromControl(this).WorkingArea;
            Size = new Size(Math.Min(1290, area.Width), Math.Min(820, area.Height));

            var ribbon = new RibbonControl { Dock = DockStyle.Top };
            ribbon.ShowApplicationButton = DevExpress.Utils.DefaultBoolean.False;
            ribbon.Minimized = true;
            ribbon.Pages.Add(ribbonPage);
            Controls.Add(body);
            Controls.Add(navigation);
            ribbon.ShowExpandCollapseButton = DevExpress.Utils.DefaultBoolean.False;
            ribbon.ToolbarLocation = RibbonQuickAccessToolbarLocation.Hidden;
            ribbon.ShowPageHeadersMode = ShowPageHeadersMode.Hide;
            ribbon.Visible = false;
            Shortcuts(ribbon);
            Controls.Add(ribbon);
            Controls.Add(Header());
            body.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
            body.Appearance.BackColor = Canvas;
            body.Appearance.Options.UseBackColor = true;
            navigation.ExpandElementMode = ExpandElementMode.Multiple;
            navigation.Appearance.Group.Normal.Font = new Font("Segoe UI Semibold", 10);
            navigation.Appearance.Item.Normal.Font = new Font("Segoe UI", 9.5f);
            navigation.Appearance.AccordionControl.BackColor = Ink;
            navigation.Appearance.Group.Normal.BackColor = Color.FromArgb(30, 48, 84);
            navigation.Appearance.Group.Normal.ForeColor = Brand.Gold;
            navigation.Appearance.Item.Normal.BackColor = Ink;
            navigation.Appearance.Item.Normal.ForeColor = Color.FromArgb(225, 234, 251);
            navigation.Appearance.Group.Hovered.BackColor = Color.FromArgb(47, 67, 104);
            navigation.Appearance.Group.Hovered.ForeColor = Color.White;
            navigation.Appearance.Item.Hovered.BackColor = Color.FromArgb(44, 63, 103);
            navigation.Appearance.Item.Hovered.ForeColor = Color.White;
            navigation.Appearance.Item.Pressed.BackColor = Blue;
            navigation.Appearance.Item.Pressed.ForeColor = Color.White;
            navigation.Appearance.Item.Pressed.Font = new Font("Segoe UI Semibold", 9.5f);
            navigation.Appearance.Item.Hovered.Font = new Font("Segoe UI Semibold", 9.5f);
            navigation.AllowItemSelection = true;

            Link("Başlangıç", "Genel Bakış", DashboardPage);
            Link("Kayıtlar", "Öğrenciler", () => Manage<Student>("Öğrenci",
                F("Number", "Öğrenci no"), F("Name", "Ad soyad"), F("Grade", "Sınıf"),
                F("GuardianId", "Veli", typeof(Guardian)), F("SchoolId", "Okul", typeof(School)),
                F("MonthlyFee", "Aylık ücret", money: true), F("Active", "Aktif")));
            Link("Kayıtlar", "Veliler", () => Manage<Guardian>("Veli", F("Name", "Ad soyad"), F("Phone", "Telefon")));
            Link("Kayıtlar", "Okullar", () => Manage<School>("Okul", F("Name", "Okul adı"), F("Address", "Adres")));
            Link("Servis planı", "Araçlar", () => Manage<Vehicle>("Araç", F("Plate", "Plaka"), F("Capacity", "Kapasite")));
            Link("Servis planı", "Şoförler", () => Manage<Driver>("Şoför", F("Name", "Ad soyad"), F("Phone", "Telefon")));
            Link("Servis planı", "Güzergâhlar", () => Manage<Route>("Güzergâh", F("Name", "Güzergâh adı")));
            Link("Servis planı", "Duraklar", () => Manage<Stop>("Durak", F("Name", "Durak adı"),
                F("RouteId", "Güzergâh", typeof(Route)), F("Sequence", "Sıra")));
            Link("Servis planı", "Seferler", () => Manage<Trip>("Sefer", F("Name", "Sefer adı"),
                F("VehicleId", "Araç", typeof(Vehicle)), F("DriverId", "Şoför", typeof(Driver)),
                F("RouteId", "Güzergâh", typeof(Route))));
            Link("Servis planı", "Öğrenci Atamaları", () => Manage<Assignment>("Atama",
                F("StudentId", "Öğrenci", typeof(Student)), F("TripId", "Sefer", typeof(Trip)),
                F("StopId", "Durak", typeof(Stop)), F("Started", "Başlangıç"), F("Ended", "Bitiş")));
            Link("Finans", "Aylık Borçlar", DebtPage);
            Link("Finans", "Tahsilatlar ve Makbuzlar", PaymentPage);
            Link("Finans", "Giderler", () => Manage<Expense>("Gider", F("Date", "Tarih"), F("Category", "Kategori"),
                F("Description", "Açıklama"), F("VehicleId", "Araç", typeof(Vehicle)), F("Amount", "Tutar", money: true)));
            Link("Araçlar ve raporlar", "Aylık Finans Özeti", FinancePage);
            Link("Araçlar ve raporlar", "Akıllı Servis Asistanı", AssistantPage);
            ShowPage("Genel Bakış", DashboardPage());
        }

        private static Field F(string key, string caption, Type lookup = null, bool money = false) => new Field(key, caption, lookup, money);

        private static string MenuIcon(string title)
        {
            switch (title)
            {
                case "Genel Bakış": return "";
                case "Öğrenciler": return "";
                case "Veliler": return "";
                case "Okullar": return "";
                case "Araçlar": return "";
                case "Şoförler": return "";
                case "Güzergâhlar": return "";
                case "Duraklar": return "";
                case "Seferler": return "";
                case "Öğrenci Atamaları": return "";
                case "Aylık Borçlar": return "";
                case "Tahsilatlar ve Makbuzlar": return "";
                case "Giderler": return "";
                case "Aylık Finans Özeti": return "";
                default: return "";
            }
        }

        private void Link(string group, string title, Func<Control> create)
        {
            if (!groups.TryGetValue(group, out AccordionControlElement parent))
            {
                parent = new AccordionControlElement { Text = group, Style = ElementStyle.Group, Expanded = true };
                groups.Add(group, parent);
                navigation.Elements.Add(parent);
            }
            var element = new AccordionControlElement { Text = title, Style = ElementStyle.Item };
            element.Image = Brand.Symbol(MenuIcon(title), Color.FromArgb(146, 192, 255));
            element.Click += (sender, args) => Feedback.Run(this, () => ShowPage(title, create()));
            parent.Elements.Add(element);
        }

        internal void ShowPage(string title, Control control)
        {
            ribbonPage.Text = title;
            heading.Text = title;
            foreach (var group in groups.Values)
                foreach (AccordionControlElement item in group.Elements)
                    if (item.Text == title) navigation.SelectedElement = item;
            if (body.Controls.Count != 0)
            {
                var previous = body.Controls[0];
                body.Controls.Remove(previous);
                previous.Dispose();
            }
            control.Dock = DockStyle.Fill;
            body.Controls.Add(control);
        }

        private TablePage Manage<T>(string title, params Field[] fields) where T : Record, new()
        {
            var page = new TablePage();

            Action refresh = () =>
            {
                var items = operations.List<T>();
                page.SetRows(items, fields, operations);
            };
            Action<T> edit = item =>
            {
                using (var form = new EditorForm(title + (item.Id == 0 ? " ekle" : " düzenle"), dialog =>
                {
                    dialog.Read(item, fields);
                    if (item is Expense expense && item.Id == 0) expense.UserId = user.Id;
                    operations.Save(item);
                }))
                {
                    foreach (var field in fields)
                    {
                        var property = typeof(T).GetProperty(field.Key);
                        form.Add(field.Key, field.Caption, EditorForm.For(field, property.PropertyType, property.GetValue(item), operations));
                    }
                    if (form.ShowDialog(this) == DialogResult.OK) refresh();
                }
            };

            page.Button("Yeni kayıt", () => edit(new T()));
            page.Button("Düzenle", () =>
            {
                int id = page.SelectedId;
                edit(operations.List<T>().Single(x => x.Id == id));
            });
            page.Button("Sil", () =>
            {
                var id = page.SelectedId;
                if (XtraMessageBox.Show(this, "Seçili kayıt silinsin mi?", "Kayıt silme", MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question) != DialogResult.Yes) return;
                operations.Delete<T>(id);
                refresh();
            });
            page.Button("Yenile", refresh);
            page.Button("Excel", page.ExportExcel);
            page.Button("PDF", page.ExportPdf);
            refresh();
            return page;
        }

        private static Field[] DebtFields() => new[]
        {
            F("Student", "Öğrenci"), F("Period", "Dönem"), F("Due", "Vade"), F("Amount", "Borç"),
            F("Paid", "Tahsil edilen"), F("Remaining", "Kalan")
        };

        internal TablePage DebtPage()
        {
            var page = new TablePage();
            var unpaid = new CheckEdit { Text = "Açık borçlar", Width = 111, Height = 29 };
            Action refresh = () => page.SetRows(operations.Debts().Where(x => !unpaid.Checked || x.Remaining > 0),
                DebtFields(), operations);
            unpaid.CheckedChanged += (sender, args) => Feedback.Run(this, refresh);
            page.Button("Aylık borç oluştur", () =>
            {
                using (var form = new EditorForm("Aylık borç oluştur", dialog =>
                {
                    int created = operations.CreateDebts(RequiredDate(dialog, "period"), RequiredDate(dialog, "due"));
                    XtraMessageBox.Show(this, created + " yeni öğrenci borcu oluşturuldu.", "Aylık borç");
                }))
                {
                    var today = DateTime.Today;
                    form.Add("period", "Dönem ayı", new DateEdit { DateTime = today });
                    form.Add("due", "Vade tarihi", new DateEdit { DateTime = new DateTime(today.Year, today.Month, 1).AddMonths(1).AddDays(-1) });
                    if (form.ShowDialog(this) == DialogResult.OK) refresh();
                }
            });
            page.Button("Ödeme al", () =>
            {
                var id = page.SelectedId;
                var debt = operations.Debts().Single(x => x.Id == id);
                if (debt.Remaining <= 0) throw new ValidationException("Bu borç tamamen ödendi.");
                using (var form = new EditorForm("Ödeme al • " + debt.Student, dialog =>
                    operations.Collect(debt.Id, user.Id, dialog.Cents("amount"), RequiredDate(dialog, "date"), dialog.TextValue("method"))))
                {
                    form.Add("amount", "Tutar (kalan " + debt.Remaining.ToString("c") + ")",
                        EditorForm.For(F("amount", "Tutar", money: true), typeof(decimal), debt.Remaining, operations));
                    form.Add("date", "Ödeme tarihi", new DateEdit { DateTime = DateTime.Today });
                    var methods = new ComboBoxEdit();
                    methods.Properties.Items.AddRange(new[] { "Nakit", "Banka havalesi", "Kart" });
                    methods.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
                    methods.SelectedIndex = 0;
                    form.Add("method", "Ödeme yöntemi", methods);
                    if (form.ShowDialog(this) == DialogResult.OK) refresh();
                }
            });
            page.Add(unpaid);
            page.Button("Excel", page.ExportExcel);
            page.Button("PDF", page.ExportPdf);
            refresh();
            return page;
        }

        private static DateTime RequiredDate(EditorForm editor, string key)
        {
            if (!(editor.Value(key) is DateTime date)) throw new ValidationException("Tarih seçin.");
            return date.Date;
        }

        private TablePage PaymentPage()
        {
            var page = new TablePage();
            var payments = operations.Payments();
            page.Button("Makbuz PDF", () =>
            {
                var id = page.SelectedId;
                var payment = payments.Single(x => x.Id == id);
                using (var picker = new SaveFileDialog { Filter = "PDF belgesi (*.pdf)|*.pdf",
                    FileName = "makbuz-" + payment.Id + ".pdf" })
                    if (picker.ShowDialog(this) == DialogResult.OK) Reports.Receipt(payment, picker.FileName);
            });
            page.Button("Excel", page.ExportExcel);
            page.Button("PDF", page.ExportPdf);
            page.SetRows(payments, new[] { F("Id", "Makbuz no"), F("Student", "Öğrenci"), F("Period", "Dönem"),
                F("Date", "Tarih"), F("Method", "Yöntem"), F("Amount", "Tutar") }, operations);
            return page;
        }

        private TablePage FinancePage()
        {
            var page = new TablePage();
            DateTime month = DateTime.Today;
            Action refresh = () =>
            {
                var summary = operations.Summary(month);
                page.SetRows(new[] { new FinanceRow { Id = 1, Period = month, Income = summary.Income, Expense = summary.Expense } },
                    new[] { F("Period", "Dönem"), F("Income", "Tahsilat"), F("Expense", "Gider"), F("Net", "Net") }, operations);
            };
            var selector = new DateEdit { DateTime = month, Width = 126 };
            selector.EditValueChanged += (sender, args) =>
            {
                if (!(selector.EditValue is DateTime date)) return;
                month = date;
                Feedback.Run(this, refresh);
            };
            page.Add(selector);
            page.Button("Excel", page.ExportExcel);
            page.Button("PDF", page.ExportPdf);
            refresh();
            return page;
        }

        private sealed class FinanceRow
        {
            public int Id { get; set; }
            public DateTime Period { get; set; }
            public decimal Income { get; set; }
            public decimal Expense { get; set; }
            public decimal Net => Income - Expense;
        }
    }
}
