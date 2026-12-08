using Infragistics.Win;
using Infragistics.Win.Misc;
using Infragistics.Win.UltraWinEditors;
using Infragistics.Win.UltraWinGrid;
using Repository.ReportRepository;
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
    public sealed class frmgrneralreceiptreport : Form
    {
        internal const string Title = "General Receipt Report";
        internal const string ToolKey = "GeneralReceiptReport";
        private const string AmountFormat = "#,##0.00";
        private static readonly Color AmountColor = Color.FromArgb(27, 94, 32);
        private static readonly Color DifferenceColor = Color.FromArgb(191, 54, 12);

        private readonly UltraComboEditor dateMode = new UltraComboEditor { Width = 145 };
        private readonly UltraDateTimeEditor fromDate = new UltraDateTimeEditor { Width = 115 };
        private readonly UltraDateTimeEditor toDate = new UltraDateTimeEditor { Width = 115 };
        private readonly CheckBox includeCancelled = new CheckBox { Text = "Include cancelled", AutoSize = true };
        private readonly UltraGrid gridReport = new UltraGrid { Name = "gridReport", Dock = DockStyle.Fill };
        private readonly FinancialReportGrid reportGrid;
        private DataSet reportData;
        private string loadedPeriod;
        private bool loading;

        public frmgrneralreceiptreport()
        {
            Name = nameof(frmgrneralreceiptreport);
            Text = Title;
            BackColor = FormBackColor;
            Font = new Font("Microsoft Sans Serif", 8.25F);
            ClientSize = new Size(1120, 660);
            KeyPreview = true;

            var filters = CreatePanel(DockStyle.Top, FilterPanelBackColor, 47);
            var selection = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(8, 8, 8, 0) };
            AddFilter(selection, "Date", dateMode);
            AddFilter(selection, "From", fromDate);
            AddFilter(selection, "To", toDate);
            includeCancelled.Margin = new Padding(12, 8, 3, 0);
            selection.Controls.Add(includeCancelled);
            filters.ClientArea.Controls.Add(selection);

            var today = DateTime.Today;
            ConfigureDate(fromDate, today.AddDays(1 - today.Day));
            ConfigureDate(toDate, today);
            StyleFilterCombo(dateMode, true);
            dateMode.Items.Add("ALL", "ALL");
            dateMode.Items.Add("RANGE", "Date by Range");
            dateMode.ValueChanged += (sender, e) => fromDate.Enabled = toDate.Enabled = IsDateRange;
            dateMode.Value = "ALL";

            var actions = CreatePanel(DockStyle.Top, ActionPanelBackColor, 47);
            var actionButtons = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(7, 6, 0, 0), WrapContents = false };
            AddAction(actionButtons, "View Grid", 136, async () => await LoadReportAsync());
            AddAction(actionButtons, "Preview Grid", 138, () => Preview(false));
            AddAction(actionButtons, "Preview Report", 145, () => Preview(true));
            AddAction(actionButtons, "Export Grid", 110, ExportGrid);
            var selectionButtons = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 145, Padding = new Padding(0, 6, 0, 0) };
            var toggle = AddAction(selectionButtons, "Hide Selection", 135, null);
            toggle.Click += (sender, e) =>
            {
                filters.Visible = !filters.Visible;
                toggle.Text = filters.Visible ? "Hide Selection" : "View Selection";
            };
            actions.ClientArea.Controls.Add(actionButtons);
            actions.ClientArea.Controls.Add(selectionButtons);

            var footer = new UltraPanel { Dock = DockStyle.Bottom };
            var body = CreatePanel(DockStyle.Fill, FormBackColor, 0);
            body.ClientArea.Controls.Add(gridReport);
            body.ClientArea.Controls.Add(footer);
            Controls.Add(body);
            Controls.Add(actions);
            Controls.Add(filters);

            reportGrid = new FinancialReportGrid(this, gridReport, footer, () => nameof(frmgrneralreceiptreport), "Amount", "Difference");
            reportGrid.UseMatrixFooter("VoucherNumber", count => $"Total ({count:N0} receipts)", null);
            gridReport.InitializeLayout += InitializeGridLayout;
            gridReport.InitializeRow += StyleReceiptRow;
            gridReport.DoubleClickRow += (sender, e) =>
            {
                if (e.Row?.IsDataRow == true && e.Row.Band.Index == 0 && e.Row.HasChild())
                    e.Row.Expanded = !e.Row.Expanded;
            };
            Load += async (sender, e) =>
            {
                reportGrid.Initialize();
                await LoadReportAsync();
            };
            FormClosing += (sender, e) => reportGrid.SaveLayout();
            Disposed += (sender, e) => reportData?.Dispose();
            KeyDown += async (sender, e) =>
            {
                if (e.KeyCode == Keys.F5)
                {
                    e.SuppressKeyPress = true;
                    await LoadReportAsync();
                }
                else if (e.Control && e.KeyCode == Keys.E)
                {
                    e.SuppressKeyPress = true;
                    ExportGrid();
                }
            };
        }

        private bool IsDateRange => Convert.ToString(dateMode.Value) == "RANGE";

        private async Task LoadReportAsync()
        {
            if (loading)
                return;

            DateTime? from = IsDateRange ? fromDate.Value as DateTime? : null;
            DateTime? to = IsDateRange ? toDate.Value as DateTime? : null;
            if (IsDateRange && (!from.HasValue || !to.HasValue || from.Value.Date > to.Value.Date))
            {
                MessageBox.Show(this, "Select a valid date range.", Title, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            bool showCancelled = includeCancelled.Checked;
            loading = UseWaitCursor = true;
            DataSet data = null;
            try
            {
                data = await Task.Run(() =>
                {
                    using (var repository = new GeneralReceiptReportRepository())
                        return repository.GetReport(from, to, showCancelled);
                });

                if (IsDisposed || Disposing)
                    return;

                var previous = reportData;
                gridReport.DataSource = data.Tables[0];
                reportData = data;
                data = null;
                previous?.Dispose();
                loadedPeriod = from.HasValue ? $"{from:dd-MMM-yyyy} to {to:dd-MMM-yyyy}" : "All dates";
                reportGrid.ApplySavedLayout();
                reportGrid.DataBound();
            }
            catch (Exception ex)
            {
                if (!IsDisposed && !Disposing)
                    MessageBox.Show(this, "Unable to load the report. " + ex.Message, Title, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                data?.Dispose();
                loading = false;
                if (!IsDisposed && !Disposing)
                    UseWaitCursor = false;
            }
        }

        private void InitializeGridLayout(object sender, InitializeLayoutEventArgs e)
        {
            e.Layout.AutoFitStyle = AutoFitStyle.None;
            foreach (UltraGridBand band in e.Layout.Bands)
                foreach (UltraGridColumn column in band.Columns)
                {
                    column.Hidden = true;
                    column.ExcludeFromColumnChooser = ExcludeFromColumnChooser.True;
                }

            if (e.Layout.Bands.Count == 0)
                return;

            var receipts = e.Layout.Bands[0];
            reportGrid.ConfigureGridColumn(receipts, "VoucherNumber", "Voucher No", 105, null, HAlign.Left, 0);
            reportGrid.ConfigureGridColumn(receipts, "VoucherDate", "Receipt Date", 105, "dd-MMM-yyyy", HAlign.Left, 1);
            reportGrid.ConfigureGridColumn(receipts, "ReceivedFrom", "Received From", 185, null, HAlign.Left, 2);
            reportGrid.ConfigureGridColumn(receipts, "ReceivedInto", "Cash / Bank Ledger", 175, null, HAlign.Left, 3);
            reportGrid.ConfigureGridColumn(receipts, "Amount", "Received Amt", 115, AmountFormat, HAlign.Right, 4);
            reportGrid.ConfigureGridColumn(receipts, "Difference", "Difference", 95, AmountFormat, HAlign.Right, 5);
            reportGrid.ConfigureGridColumn(receipts, "Narration", "Remarks / Narration", 205, null, HAlign.Left, 6);
            reportGrid.ConfigureGridColumn(receipts, "Status", "Status", 90, null, HAlign.Left, 7);
            reportGrid.ConfigureGridColumn(receipts, "RecordedBy", "Recorded By", 110, null, HAlign.Left, 8);
            reportGrid.ConfigureGridColumn(receipts, "RecordedOn", "Recorded On", 145, "dd-MMM-yyyy HH:mm", HAlign.Left, 9);
            reportGrid.ConfigureGridColumn(receipts, "BranchName", "Branch", 105, null, HAlign.Left, 10);
            reportGrid.ConfigureGridColumn(receipts, "FinYearId", "Financial Year ID", 110, null, HAlign.Right, 11);
            receipts.Columns["Amount"].CellAppearance.ForeColor = AmountColor;
            receipts.Columns["Amount"].CellAppearance.FontData.Bold = DefaultableBoolean.True;

            if (e.Layout.Bands.Count > 1)
            {
                var details = e.Layout.Bands[1];
                StyleDetailBand(details, "Receipt Details");
                reportGrid.ConfigureGridColumn(details, "LineNo", "Line", 55, null, HAlign.Right, 0);
                reportGrid.ConfigureGridColumn(details, "PostingType", "Posting", 120, null, HAlign.Left, 1);
                reportGrid.ConfigureGridColumn(details, "LedgerName", "Ledger", 205, null, HAlign.Left, 2);
                reportGrid.ConfigureGridColumn(details, "Debit", "Debit", 100, AmountFormat, HAlign.Right, 3);
                reportGrid.ConfigureGridColumn(details, "Credit", "Credit", 100, AmountFormat, HAlign.Right, 4);
                reportGrid.ConfigureGridColumn(details, "Narration", "Remarks / Narration", 250, null, HAlign.Left, 5);
                details.Columns["Debit"].CellAppearance.ForeColor = AmountColor;
                details.Columns["Credit"].CellAppearance.ForeColor = Color.FromArgb(13, 71, 161);
            }
        }

        private static void StyleReceiptRow(object sender, InitializeRowEventArgs e)
        {
            if (e.Row.Band.Index != 0 || !e.Row.Cells.Exists("Difference"))
                return;

            var cell = e.Row.Cells["Difference"];
            if (cell.Value is decimal difference)
            {
                cell.Appearance.FontData.Bold = DefaultableBoolean.True;
                cell.Appearance.ForeColor = difference == 0m ? AmountColor : DifferenceColor;
            }
        }

        private bool HasVisibleReceipts()
        {
            if (reportGrid.GetVisibleDataRows().Any())
                return true;

            MessageBox.Show(this, "No receipts match the current selection.", Title, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return false;
        }

        private void Preview(bool includeReportHeader)
        {
            if (!HasVisibleReceipts())
                return;

            try
            {
                using (var document = new UltraGridPrintDocument { Grid = gridReport })
                using (var dialog = new PrintPreviewDialog { Document = document, WindowState = FormWindowState.Maximized })
                {
                    document.DefaultPageSettings.Landscape = true;
                    if (includeReportHeader)
                    {
                        document.Header.TextLeft = Title;
                        document.Header.TextRight = loadedPeriod;
                    }
                    document.Footer.TextRight = "Page [Page #]";
                    dialog.ShowDialog(this);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Preview failed. " + ex.Message, Title, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ExportGrid()
        {
            if (!HasVisibleReceipts())
                return;

            using (var dialog = new SaveFileDialog
            {
                Filter = ReportPdfExporter.CsvAndPdfFilter,
                FileName = $"GeneralReceipt_{DateTime.Today:yyyyMMdd}.csv"
            })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return;

                try
                {
                    if (ReportPdfExporter.CheckAndExportPdf(dialog, gridReport, Title, loadedPeriod))
                        return;

                    var columns = gridReport.DisplayLayout.Bands[0].Columns.Cast<UltraGridColumn>()
                        .Where(column => !column.Hidden && !column.IsChaptered)
                        .OrderBy(column => column.Header.VisiblePosition).ToArray();

                    using (var writer = new StreamWriter(dialog.FileName, false, new UTF8Encoding(true)))
                    {
                        writer.WriteLine(string.Join(",", columns.Select(column => CsvValue(column.Header.Caption))));
                        foreach (var row in reportGrid.GetVisibleDataRows())
                            writer.WriteLine(string.Join(",", columns.Select(column => CsvValue(row.Cells[column.Key].Value))));
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "Export failed. " + ex.Message, Title, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private static string CsvValue(object value)
        {
            string text = value is DateTime date ? date.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)
                : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
            string trimmed = text.TrimStart();
            if (value is string && trimmed.Length > 0 && "=+-@".IndexOf(trimmed[0]) >= 0)
                text = "'" + text;

            return "\"" + text.Replace("\"", "\"\"") + "\"";
        }

        private static UltraPanel CreatePanel(DockStyle dock, Color color, int height)
        {
            var panel = new UltraPanel { Dock = dock, BorderStyle = UIElementBorderStyle.Solid };
            if (height > 0)
                panel.Height = height;
            panel.Appearance.BackColor = color;
            panel.Appearance.BorderColor = BorderBlue;
            return panel;
        }

        private static void ConfigureDate(UltraDateTimeEditor editor, DateTime date)
        {
            editor.Value = date;
            editor.MaskInput = "{date}";
            editor.FormatString = "dd/MM/yyyy";
            StyleDateEditor(editor);
        }

        private static void AddFilter(FlowLayoutPanel toolbar, string caption, Control editor)
        {
            var label = new UltraLabel { Text = caption, AutoSize = true, Margin = new Padding(10, 7, 2, 0) };
            StyleLabel(label);
            toolbar.Controls.Add(label);
            toolbar.Controls.Add(editor);
        }

        private static UltraButton AddAction(FlowLayoutPanel toolbar, string caption, int width, Action action)
        {
            var button = new UltraButton { Text = caption, Width = width, Height = 28, Margin = new Padding(3, 3, 4, 0) };
            StyleClassicButton(button);
            if (action != null)
                button.Click += (sender, e) => action();
            toolbar.Controls.Add(button);
            return button;
        }
    }
}
