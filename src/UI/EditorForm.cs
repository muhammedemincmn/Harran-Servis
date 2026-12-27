using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using DevExpress.XtraLayout;
using Servis.Business;
using Servis.Entities;

namespace Servis.UI
{
    internal sealed class Field
    {
        public string Key { get; }
        public string Caption { get; }
        public Type Lookup { get; }
        public bool Money { get; }
        public Field(string key, string caption, Type lookup = null, bool money = false)
        {
            Key = key;
            Caption = caption;
            Lookup = lookup;
            Money = money;
        }
    }

    internal sealed class EditorForm : XtraForm
    {
        private readonly LayoutControl layout = new LayoutControl { Dock = DockStyle.Fill };
        private readonly Dictionary<string, BaseEdit> inputs = new Dictionary<string, BaseEdit>();
        private readonly Action<EditorForm> onSave;

        public EditorForm(string title, Action<EditorForm> onSave)
        {
            this.onSave = onSave;
            Text = title;
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(470, 240);
            var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 51, Padding = new Padding(10),
                FlowDirection = FlowDirection.RightToLeft };
            var save = new SimpleButton { Text = "Onayla", Width = 105, Height = 29 };
            save.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.Flat;
            save.Appearance.BackColor = Color.FromArgb(0, 126, 118);
            save.Appearance.ForeColor = Color.White;
            save.Appearance.Font = new Font("Segoe UI Semibold", 10);
            var cancel = new SimpleButton { Text = "Vazgeç", Width = 105, Height = 29, DialogResult = DialogResult.Cancel };
            save.Click += Save;
            buttons.Controls.Add(save);
            buttons.Controls.Add(cancel);
            Controls.Add(layout);
            Controls.Add(buttons);
            AcceptButton = save;
            CancelButton = cancel;
        }

        public void AddDemoButton()
        {
            var demo = new SimpleButton { Text = "Örnek verilerle aç   •   432 öğrenci", Height = 36, Dock = DockStyle.Bottom };
            demo.Click += (sender, args) => Feedback.Run(this, () =>
            {
                System.Diagnostics.Process.Start(Application.ExecutablePath, "--demo");
                DialogResult = DialogResult.Cancel;
            });
            Controls.Add(demo);
            Brand.Style(demo, Brand.Gold, Brand.Night);
            var banner = new Panel { Dock = DockStyle.Top, Height = 75, BackColor = Brand.Night, Padding = new Padding(16, 0, 0, 0) };
            banner.Controls.Add(Brand.Logo());
            Controls.Add(banner);
            layout.BringToFront();
            ClientSize = new Size(470, ClientSize.Height + 127);
        }

        public void Add(string key, string caption, BaseEdit editor)
        {
            inputs.Add(key, editor);
            var item = layout.Root.AddItem(caption, editor);
            item.TextVisible = true;
            ClientSize = new Size(470, Math.Max(155, 78 + inputs.Count * 38));
        }

        public object Value(string key) => inputs[key].EditValue;
        public string TextValue(string key) => Convert.ToString(Value(key))?.Trim() ?? "";
        public int Cents(string key) => checked((int)decimal.Round(Convert.ToDecimal(Value(key)) * 100m, 0, MidpointRounding.AwayFromZero));

        private void Save(object sender, EventArgs args)
        {
            Feedback.Run(this, () =>
            {
                onSave(this);
                DialogResult = DialogResult.OK;
                Close();
            });
        }

        public static BaseEdit For(Field field, Type valueType, object value, Operations operations)
        {
            if (field.Lookup != null)
            {
                var editor = new LookUpEdit();
                editor.Properties.DataSource = operations.Lookup(field.Lookup);
                editor.Properties.DisplayMember = nameof(Record.Label);
                editor.Properties.ValueMember = nameof(Record.Id);
                editor.Properties.ShowHeader = false;
                editor.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.Standard;
                editor.Properties.SearchMode = DevExpress.XtraEditors.Controls.SearchMode.AutoFilter;
                editor.Properties.PopupWidth = 340;
                editor.Properties.ShowFooter = false;
                editor.Properties.NullText = "Seçin";
                editor.Properties.Columns.Add(new DevExpress.XtraEditors.Controls.LookUpColumnInfo(nameof(Record.Label), "Kayıt"));
                editor.Properties.AllowNullInput = DevExpress.Utils.DefaultBoolean.True;
                editor.EditValue = Equals(value, 0) ? null : value;
                return editor;
            }

            var type = Nullable.GetUnderlyingType(valueType) ?? valueType;
            if (type == typeof(DateTime)) return new DateEdit { EditValue = value };
            if (type == typeof(bool)) return new CheckEdit { EditValue = value };
            if (type == typeof(int) || type == typeof(decimal))
            {
                var spin = new SpinEdit { Value = field.Money && valueType == typeof(int) ? Convert.ToDecimal(value) / 100m : Convert.ToDecimal(value) };
                spin.Properties.IsFloatValue = field.Money;
                spin.Properties.MinValue = 0m;
                spin.Properties.MaxValue = 1000000m;
                spin.Properties.Increment = field.Money ? 0.01m : 1m;
                spin.Properties.Mask.EditMask = field.Money ? "n2" : "n0";
                spin.Properties.Mask.UseMaskAsDisplayFormat = true;
                return spin;
            }

            return new TextEdit { EditValue = value };
        }

        public void Read(Record record, IEnumerable<Field> fields)
        {
            foreach (var field in fields)
            {
                var property = record.GetType().GetProperty(field.Key);
                var raw = Value(field.Key);
                var type = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
                if (field.Lookup != null && raw == null && type == property.PropertyType)
                    throw new ValidationException(field.Caption + " alanını seçin.");
                if (type == typeof(DateTime) && raw == null && type == property.PropertyType)
                    throw new ValidationException(field.Caption + " alanına tarih girin.");
                var value = field.Money ? (object)Cents(field.Key) : raw == null ? null : Convert.ChangeType(raw, type);
                property.SetValue(record, value);
            }
        }
    }

    internal static class Feedback
    {
        public static void Run(IWin32Window owner, Action work)
        {
            try { work(); }
            catch (Exception error)
            {
                var message = error is ValidationException || error is FormatException
                    ? error.Message : "İşlem tamamlanamadı. Bağlantılı kayıtları ve girdiğiniz değerleri kontrol edin.";
                var detail = error.GetBaseException().Message;
                if (detail.Contains("UNIQUE constraint failed")) message = "Aynı benzersiz değere sahip bir kayıt zaten var.";
                if (detail.Contains("FOREIGN KEY constraint failed")) message = "Kayıt başka bir işlemle bağlantılı. Önce ilgili kayıtları kontrol edin.";
                XtraMessageBox.Show(owner, message, "İşlem uyarısı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}
