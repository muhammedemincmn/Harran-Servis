using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using Servis.Business;
using Servis.Entities;

namespace Servis.UI
{
    internal sealed class TablePage : XtraUserControl
    {
        private readonly FlowLayoutPanel toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top, Height = 49, Padding = new Padding(4, 7, 4, 3), WrapContents = false,
            AutoScroll = true
        };
        private readonly GridControl grid = new GridControl { Dock = DockStyle.Fill };
        private readonly GridView view;

        public TablePage()
        {
            view = new GridView(grid);
            grid.MainView = view;
            view.OptionsBehavior.Editable = false;
            view.OptionsFind.AlwaysVisible = true;
            view.OptionsFind.ShowFindButton = false;
            view.OptionsFind.ShowClearButton = false;
            view.RowCellStyle += (sender, args) =>
            {
                if (args.Column.FieldName == "Kalan" && args.CellValue is decimal balance)
                    args.Appearance.ForeColor = balance > 0 ? Color.FromArgb(180, 62, 32) : Color.FromArgb(0, 115, 95);
            };
            view.OptionsFind.FindNullPrompt = "Kayıtlarda ara";
            view.OptionsView.ShowAutoFilterRow = true;
            view.OptionsView.ShowGroupPanel = false;
            view.OptionsView.ShowIndicator = false;
            view.CustomDrawColumnHeader += (sender, args) =>
            {
                args.Appearance.ForeColor = Brand.Night;
                args.Painter.DrawObject(args.Info);
                args.Handled = true;
            };
            view.RowHeight = 35;
            view.ColumnPanelRowHeight = 38;
            view.OptionsView.EnableAppearanceEvenRow = true;
            view.OptionsView.ShowVerticalLines = DevExpress.Utils.DefaultBoolean.False;
            view.Appearance.EvenRow.BackColor = Color.FromArgb(244, 248, 252);
            view.Appearance.Row.Font = new Font("Segoe UI", 9.5f);
            view.Appearance.HeaderPanel.Font = new Font("Segoe UI Semibold", 9.5f);
            view.Appearance.FocusedRow.BackColor = Color.FromArgb(209, 235, 246);
            view.Appearance.FocusedRow.ForeColor = Color.FromArgb(22, 48, 77);
            view.OptionsSelection.EnableAppearanceFocusedCell = false;
            toolbar.BackColor = Color.White;
            Controls.Add(grid);
            Controls.Add(toolbar);
        }

        public int SelectedId
        {
            get
            {
                var row = view.GetFocusedDataRow();
                if (row == null) throw new ValidationException("Önce bir kayıt seçin.");
                return (int)row["ID"];
            }
        }

        public void Add(Control control)
        {
            control.Margin = new Padding(4, 0, 4, 0);
            toolbar.Controls.Add(control);
        }

        public void Button(string title, Action action)
        {
            var button = new SimpleButton { Text = title, Width = Math.Max(76, title.Length * 8 + 18), Height = 29 };
            var color = toolbar.Controls.Count == 0 ? Brand.Aqua : Brand.Indigo;
            if (title == "Sil" || title.Contains("PDF")) color = Color.FromArgb(188, 65, 68);
            if (title == "Excel") color = Color.FromArgb(23, 120, 80);
            if (title == "Yenile") color = Color.FromArgb(76, 94, 125);
            Brand.Style(button, color, Color.White);
            button.Click += (sender, args) => Feedback.Run(FindForm(), action);
            Add(button);
        }

        public void SetRows<T>(IEnumerable<T> rows, IEnumerable<Field> fields, Operations operations)
        {
            var columns = fields.ToArray();
            var table = new DataTable();
            table.Columns.Add("ID", typeof(int));
            var fieldsByType = columns.Where(x => x.Lookup != null).Select(x => x.Lookup).Distinct().ToDictionary(
                x => x, x => operations.Lookup(x).ToDictionary(item => item.Id, item => item.Label));
            var id = typeof(T).GetProperty("Id");
            var properties = columns.Select(x => typeof(T).GetProperty(x.Key)).ToArray();

            for (int i = 0; i < columns.Length; i++)
            {
                var field = columns[i];
                var type = properties[i].PropertyType;
                table.Columns.Add(field.Caption, field.Lookup != null ? typeof(string) :
                    field.Money ? typeof(decimal) : Nullable.GetUnderlyingType(type) ?? type);
            }

            foreach (var item in rows)
            {
                var values = new object[columns.Length + 1];
                values[0] = id.GetValue(item);
                for (int i = 0; i < columns.Length; i++)
                {
                    var field = columns[i];
                    var value = properties[i].GetValue(item);
                    if (item is Vehicle vehicle && field.Key == "Plate") value = vehicle.Label;
                    if (value != null && field.Lookup != null)
                        value = fieldsByType[field.Lookup].TryGetValue((int)value, out string label) ? label : "";
                    if (value != null && field.Money) value = Convert.ToDecimal(value) / 100m;
                    values[i + 1] = value ?? DBNull.Value;
                }
                table.Rows.Add(values);
            }

            grid.DataSource = table;
            view.PopulateColumns();
            view.Columns["ID"].Visible = false;
            foreach (var field in columns)
            {
                var column = view.Columns[field.Caption];
                if (column.ColumnType == typeof(decimal))
                {
                    column.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
                    column.DisplayFormat.FormatString = "c2";
                }
                if (column.ColumnType == typeof(DateTime))
                {
                    column.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime;
                    column.DisplayFormat.FormatString = field.Key == "Period" ? "MM/yyyy" : "dd.MM.yyyy";
                }
            }
        }

        public void ExportExcel()
        {
            using (var picker = new SaveFileDialog { Filter = "Excel çalışma kitabı (*.xlsx)|*.xlsx", FileName = "servis-raporu.xlsx" })
                if (picker.ShowDialog(FindForm()) == DialogResult.OK) ExportExcel(picker.FileName);
        }

        internal void ExportExcel(string file) => grid.ExportToXlsx(file);

        public void ExportPdf()
        {
            using (var picker = new SaveFileDialog { Filter = "PDF belgesi (*.pdf)|*.pdf", FileName = "servis-raporu.pdf" })
                if (picker.ShowDialog(FindForm()) == DialogResult.OK) grid.ExportToPdf(picker.FileName);
        }
    }
}
