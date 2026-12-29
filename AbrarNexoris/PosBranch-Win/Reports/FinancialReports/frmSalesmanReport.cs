using Infragistics.Win;
using Infragistics.Win.Misc;
using Infragistics.Win.UltraWinEditors;
using Infragistics.Win.UltraWinGrid;
using Repository.MasterRepositry;
using System;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static PosBranch_Win.Reports.FinancialReports.FinancialReportGrid;

namespace PosBranch_Win.Reports.FinancialReports
{
    public sealed class frmSalesmanReport : Form
    {
        internal const string ToolKey = "SalesmanGroupItemReport";
        internal const string ReportTitle = "Salesman Report";
        private readonly UltraComboEditor salesman = new UltraComboEditor { Width = 200 };
        private readonly UltraComboEditor period = new UltraComboEditor { Width = 130 };
        private readonly UltraDateTimeEditor from = new UltraDateTimeEditor { Width = 115 };
        private readonly UltraDateTimeEditor to = new UltraDateTimeEditor { Width = 115 };
        private readonly UltraGrid grid = new UltraGrid { Dock = DockStyle.Fill };
        private readonly FinancialReportGrid theme;
        private DataSet report;
        private bool loading;
        private bool filtersReady;
        private int loadVersion;
        private readonly Timer reloadTimer = new Timer { Interval = 200 };
        private string loadedPeriod;
        private static readonly string[] Metrics = { "SalesCount", "SoldQty", "ReturnedQty", "NetSoldQty", "SalesValue", "ReturnValue",
            "NetSales", "CostValue", "Profit", "Commission", "Incentive", "NetAssignedQty", "AdjustmentQty",
            "StockIn", "StockOut", "CurrentStock", "HeldQty", "AvailableQty", "StockValue" };

        public frmSalesmanReport()
        {
            Text = ReportTitle;
            BackColor = FormBackColor;
            Font = new Font("Microsoft Sans Serif", 8.25F);
            ClientSize = new Size(1300, 650);
            KeyPreview = true;
            var filters = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 45, BackColor = FilterPanelBackColor, Padding = new Padding(8, 6, 0, 0) };
            StyleFilterCombo(salesman, true);
            StyleFilterCombo(period, true);
            foreach (string option in new[] { "Today", "Yesterday", "This Month", "Yearly", "Custom" })
                period.Items.Add(option, option);
            StyleDateEditor(from);
            StyleDateEditor(to);
            from.FormatString = to.FormatString = "dd/MM/yyyy";
            from.MaskInput = to.MaskInput = "{date}";
            period.ValueChanged += (sender, args) => { ApplyPeriod(); ScheduleReload(); };
            period.Value = "This Month";
            salesman.ValueChanged += (sender, args) => ScheduleReload();
            from.ValueChanged += (sender, args) => { if (Convert.ToString(period.Value) == "Custom") ScheduleReload(); };
            to.ValueChanged += (sender, args) => { if (Convert.ToString(period.Value) == "Custom") ScheduleReload(); };
            reloadTimer.Tick += async (sender, args) => await LoadReportAsync(false);
            AddFilter(filters, "Salesman", salesman);
            AddFilter(filters, "Period", period);
            AddFilter(filters, "From", from);
            AddFilter(filters, "To", to);

            var actions = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 45, BackColor = ActionPanelBackColor, Padding = new Padding(6, 5, 0, 0) };
            AddButton(actions, "View Grid", async () => await LoadReportAsync());
            AddButton(actions, "Preview Grid", () => Preview(false));
            AddButton(actions, "Preview Report", () => Preview(true));
            AddButton(actions, "Export Grid", ExportGrid);
            AddButton(actions, "Column Chooser", () => theme.ShowColumnChooserForm());
            AddButton(actions, "Expand All", () => grid.Rows.ExpandAll(true));
            AddButton(actions, "Collapse All", () => grid.Rows.CollapseAll(true));
            AddButton(actions, "Reset Filters", () => { salesman.Value = 0; period.Value = "This Month"; ApplyPeriod(); theme.ClearFilters(); ScheduleReload(); });
            var toggle = AddButton(actions, "Hide Selection", null);
            toggle.Click += (sender, args) => { filters.Visible = !filters.Visible; toggle.Text = filters.Visible ? "Hide Selection" : "View Selection"; };
            var footer = new UltraPanel { Dock = DockStyle.Bottom };
            Controls.Add(grid);
            Controls.Add(footer);
            Controls.Add(actions);
            Controls.Add(filters);
            theme = new FinancialReportGrid(this, grid, footer, () => ToolKey, Metrics);
            theme.UseMatrixFooter("SalesmanName", count => $"Total ({count:N0} salesmen)", null);
            grid.InitializeLayout += ConfigureLayout;
            grid.DoubleClickRow += (sender, args) =>
            {
                if (args.Row?.IsDataRow == true && args.Row.HasChild()) args.Row.Expanded = !args.Row.Expanded;
            };
            Load += async (sender, args) =>
            {
                theme.Initialize();
                try
                {
                    using (var repository = new SalesmanRepository())
                    {
                        repository.EnsureInstalled();
                        salesman.Items.Add(0, "All salesmen");
                        foreach (DataRow row in repository.GetSalesmen(true).Rows)
                            salesman.Items.Add(Convert.ToInt32(row["SalesmanId"]), Convert.ToString(row["SalesmanName"]) +
                                (Convert.ToBoolean(row["CancelFlag"]) ? " (Cancelled)" : ""));
                    }
                    salesman.Value = 0;
                    filtersReady = true;
                    await LoadReportAsync();
                }
                catch (Exception ex) { MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            };
            FormClosing += (sender, args) => theme.SaveLayout();
            Disposed += (sender, args) =>
            {
                reloadTimer.Dispose();
                report?.Dispose();
            };
            KeyDown += async (sender, args) =>
            {
                if (args.KeyCode == Keys.F5) { args.SuppressKeyPress = true; await LoadReportAsync(); }
                else if (args.Control && args.KeyCode == Keys.E) { args.SuppressKeyPress = true; ExportGrid(); }
            };
        }

        private void ApplyPeriod()
        {
            var today = DateTime.Today;
            bool custom = Convert.ToString(period.Value) == "Custom";
            from.Enabled = to.Enabled = custom;
            if (custom) return;
            switch (Convert.ToString(period.Value))
            {
                case "Today": from.Value = to.Value = today; break;
                case "Yesterday": from.Value = to.Value = today.AddDays(-1); break;
                case "Yearly": from.Value = new DateTime(today.Year, 1, 1); to.Value = today; break;
                default: from.Value = new DateTime(today.Year, today.Month, 1); to.Value = today; break;
            }
        }

        private void ScheduleReload()
        {
            if (!filtersReady || IsDisposed || Disposing) return;
            ++loadVersion;
            loading = true;
            grid.Enabled = false;
            UseWaitCursor = true;
            reloadTimer.Stop();
            reloadTimer.Start();
        }

        private async Task LoadReportAsync(bool showInvalidDateMessage = true)
        {
            reloadTimer.Stop();
            int version = ++loadVersion;
            if (!(from.Value is DateTime start) || !(to.Value is DateTime end) || start.Date > end.Date)
            {
                theme.BindData(null);
                report?.Dispose();
                report = null;
                loading = false;
                grid.Enabled = true;
                UseWaitCursor = false;
                if (showInvalidDateMessage) MessageBox.Show(this, "Choose a valid date range.", Text);
                return;
            }
            int id = salesman.Value is int selected ? selected : 0;
            loading = true;
            grid.Enabled = false;
            UseWaitCursor = true;
            try
            {
                var data = await Task.Run(() =>
                {
                    using (var repository = new SalesmanRepository()) return repository.GroupItemReport(id, start, end);
                });
                if (IsDisposed || Disposing || version != loadVersion) { data.Dispose(); return; }
                var old = report;
                report = data;
                theme.BindData(report.Tables[0]);
                old?.Dispose();
                loadedPeriod = $"{start:dd-MMM-yyyy} to {end:dd-MMM-yyyy} | Current stock for items with period activity";
            }
            catch (Exception ex)
            {
                if (!IsDisposed && !Disposing && version == loadVersion)
                {
                    theme.BindData(null);
                    report?.Dispose();
                    report = null;
                    MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            finally
            {
                if (!IsDisposed && !Disposing && version == loadVersion)
                {
                    loading = false;
                    grid.Enabled = true;
                    UseWaitCursor = false;
                }
            }
        }

        private void ConfigureLayout(object sender, InitializeLayoutEventArgs args)
        {
            foreach (UltraGridBand band in args.Layout.Bands)
            {
                foreach (UltraGridColumn column in band.Columns)
                {
                    column.Hidden = true;
                    column.ExcludeFromColumnChooser = ExcludeFromColumnChooser.True;
                }
                if (band.Index > 0) StyleDetailBand(band, band.Index == 1 ? "Group Summary" : "Item Details");
                var keys = band.Index == 0 ? new[] { "SalesmanName", "Phone", "JoiningDate", "IsActive", "CancelFlag", "SalesTarget", "CommissionPercent", "IncentivePercent" }
                    : band.Index == 1 ? new[] { "GroupName" } : new[] { "ItemName", "Barcode", "Unit", "UnitCost" };
                int position = 0;
                foreach (string key in keys.Concat(Metrics))
                {
                    bool numeric = Metrics.Contains(key) || key == "SalesTarget" || key.EndsWith("Percent") || key == "UnitCost";
                    string caption = System.Text.RegularExpressions.Regex.Replace(key, "(?<=[a-z])(?=[A-Z])", " ");
                    int width = key.EndsWith("Name") ? 185 : numeric ? 105 : 105;
                    theme.ConfigureGridColumn(band, key, caption, width,
                        numeric ? (key == "SalesCount" ? "N0" : "#,##0.####") : key == "JoiningDate" ? "dd-MMM-yyyy" : null,
                        numeric ? HAlign.Right : HAlign.Left, position++);
                    if ((key == "Profit" || key == "NetSales") && band.Columns.Exists(key))
                        band.Columns[key].CellAppearance.ForeColor = Color.FromArgb(27, 94, 32);
                }
            }
            args.Layout.AutoFitStyle = AutoFitStyle.None;
            theme.ApplySavedLayout();
        }

        private void Preview(bool header)
        {
            if (loading) return;
            if (report == null || grid.Rows.Count == 0) { MessageBox.Show(this, "No report data.", Text); return; }
            try
            {
                using (var document = new UltraGridPrintDocument { Grid = grid })
                using (var preview = new PrintPreviewDialog { Document = document, WindowState = FormWindowState.Maximized })
                {
                    document.DefaultPageSettings.Landscape = true;
                    if (header) { document.Header.TextLeft = ReportTitle; document.Header.TextRight = loadedPeriod; }
                    document.Footer.TextRight = "Page [Page #]";
                    preview.ShowDialog(this);
                }
            }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, Text); }
        }

        private void ExportGrid()
        {
            if (loading) return;
            if (report == null || grid.Rows.Count == 0) { MessageBox.Show(this, "No report data.", Text); return; }
            using (var dialog = new SaveFileDialog { Filter = ReportPdfExporter.CsvAndPdfFilter, FileName = $"SalesmanReport_{DateTime.Today:yyyyMMdd}.csv" })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    string[] columns = new[] { "Level", "SalesmanName", "GroupName", "ItemName", "Barcode", "Unit", "UnitCost",
                        "Phone", "JoiningDate", "IsActive", "CancelFlag", "SalesTarget", "CommissionPercent", "IncentivePercent" }.Concat(Metrics).ToArray();
                    using (var output = new DataTable())
                    {
                        foreach (string key in columns) output.Columns.Add(key, key == "Level" ? typeof(string) : report.Tables[0].Columns[key].DataType);
                        void WriteRows(System.Collections.IEnumerable rows)
                        {
                            foreach (UltraGridRow row in rows)
                            {
                                if (!row.IsDataRow || row.Hidden || row.IsFilteredOut) continue;
                                string level = row.Band.Index == 0 ? "Salesman" : row.Band.Index == 1 ? "Group" : "Item";
                                var record = output.NewRow();
                                record["Level"] = level;
                                foreach (string key in columns.Skip(1))
                                    if (row.Cells.Exists(key) && (key != "GroupName" || row.Band.Index > 0) &&
                                        (key != "ItemName" || row.Band.Index == 2))
                                        record[key] = row.Cells[key].Value ?? DBNull.Value;
                                output.Rows.Add(record);
                                foreach (UltraGridChildBand child in row.ChildBands) WriteRows(child.Rows);
                            }
                        }
                        WriteRows(grid.Rows);
                        if (ReportPdfExporter.CheckAndExportPdf(dialog, output, ReportTitle, loadedPeriod)) return;
                        using (var writer = new StreamWriter(dialog.FileName, false, new UTF8Encoding(true)))
                        {
                            writer.WriteLine(string.Join(",", columns.Select(Csv)));
                            foreach (DataRow row in output.Rows) writer.WriteLine(string.Join(",", row.ItemArray.Select(Csv)));
                        }
                    }
                }
                catch (Exception ex) { MessageBox.Show(this, ex.Message, Text); }
            }
        }

        private static string Csv(object value)
        {
            string text = Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
            if (value is string && text.TrimStart().Length > 0 && "=+-@".IndexOf(text.TrimStart()[0]) >= 0) text = "'" + text;
            string quote = ((char)34).ToString();
            return quote + text.Replace(quote, quote + quote) + quote;
        }

        private static void AddFilter(FlowLayoutPanel panel, string text, Control control)
        {
            var label = new UltraLabel { Text = text, AutoSize = true, Margin = new Padding(8, 6, 2, 0) };
            StyleLabel(label);
            panel.Controls.Add(label);
            panel.Controls.Add(control);
        }

        private static UltraButton AddButton(FlowLayoutPanel panel, string text, Action action)
        {
            var button = new UltraButton { Text = text, Width = Math.Max(85, TextRenderer.MeasureText(text, SystemFonts.DefaultFont).Width + 22), Height = 28 };
            StyleClassicButton(button);
            if (action != null) button.Click += (sender, args) => action();
            panel.Controls.Add(button);
            return button;
        }
    }
}
