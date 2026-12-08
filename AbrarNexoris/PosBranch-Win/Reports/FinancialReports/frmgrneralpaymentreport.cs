using Infragistics.Win;
using Infragistics.Win.Misc;
using Infragistics.Win.UltraWinGrid;
using Repository.ReportRepository;
using System;
using System.Data;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using static PosBranch_Win.Reports.FinancialReports.FinancialReportGrid;

namespace PosBranch_Win.Reports.FinancialReports
{
    public sealed class frmgrneralpaymentreport : Form
    {
        internal const string Title = "General Payment Report";
        internal const string ToolKey = "GeneralPaymentReport";
        private readonly CheckBox allDates = new CheckBox { Text = "All dates", Checked = true, AutoSize = true };
        private readonly DateTimePicker fromDate = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 110, Enabled = false };
        private readonly DateTimePicker toDate = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 110, Enabled = false };
        private readonly CheckBox includeCancelled = new CheckBox { Text = "Include cancelled", AutoSize = true };
        private readonly UltraGrid gridReport = new UltraGrid { Name = "gridReport", Dock = DockStyle.Fill };
        private readonly FinancialReportGrid reportGrid;
        private DataSet reportData;
        private bool loading;

        public frmgrneralpaymentreport()
        {
            Name = nameof(frmgrneralpaymentreport);
            Text = Title;
            BackColor = FormBackColor;
            ClientSize = new Size(1120, 660);
            KeyPreview = true;

            var filters = CreateToolbar(FilterPanelBackColor);
            filters.Controls.Add(allDates);
            filters.Controls.Add(new Label { Text = "From", AutoSize = true, Margin = new Padding(8, 5, 3, 0) });
            filters.Controls.Add(fromDate);
            filters.Controls.Add(new Label { Text = "To", AutoSize = true, Margin = new Padding(8, 5, 3, 0) });
            filters.Controls.Add(toDate);
            filters.Controls.Add(includeCancelled);
            allDates.CheckedChanged += (sender, e) => fromDate.Enabled = toDate.Enabled = !allDates.Checked;
            fromDate.Value = DateTime.Today.AddDays(1 - DateTime.Today.Day);

            var actions = CreateToolbar(ActionPanelBackColor);
            AddAction(actions, "View Grid", async () => await LoadReportAsync());
            AddAction(actions, "Expand All", () => gridReport.Rows.ExpandAll(true));
            AddAction(actions, "Collapse All", () => gridReport.Rows.CollapseAll(true));
            AddAction(actions, "Column Chooser", () => reportGrid.ShowColumnChooserForm());

            var footer = new UltraPanel { Dock = DockStyle.Bottom };
            var body = new Panel { Dock = DockStyle.Fill };
            body.Controls.Add(gridReport);
            body.Controls.Add(footer);
            Controls.Add(body);
            Controls.Add(actions);
            Controls.Add(filters);

            reportGrid = new FinancialReportGrid(this, gridReport, footer, () => nameof(frmgrneralpaymentreport), "Amount", "Difference");
            reportGrid.UseMatrixFooter("VoucherNumber", count => $"Total ({count:N0} payments)", null);
            gridReport.InitializeLayout += InitializeGridLayout;
            Load += async (sender, e) =>
            {
                reportGrid.Initialize();
                await LoadReportAsync();
            };
            KeyDown += async (sender, e) =>
            {
                if (e.KeyCode == Keys.F5)
                {
                    e.SuppressKeyPress = true;
                    await LoadReportAsync();
                }
            };
            FormClosing += (sender, e) => reportGrid.SaveLayout();
            Disposed += (sender, e) => reportData?.Dispose();
        }

        private async Task LoadReportAsync()
        {
            if (loading)
                return;

            DateTime? from = allDates.Checked ? (DateTime?)null : fromDate.Value.Date;
            DateTime? to = allDates.Checked ? (DateTime?)null : toDate.Value.Date;
            if (from > to)
            {
                MessageBox.Show(this, "The start date must be on or before the end date.", Title,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            bool showCancelled = includeCancelled.Checked;
            loading = UseWaitCursor = true;
            DataSet data = null;
            try
            {
                data = await Task.Run(() =>
                {
                    using (var repository = new GeneralPaymentReportRepository())
                        return repository.GetReport(from, to, showCancelled);
                });

                if (IsDisposed || Disposing)
                    return;

                var previous = reportData;
                reportData = data;
                data = null;
                gridReport.DataSource = reportData.Tables[0];
                reportGrid.ApplySavedLayout();
                reportGrid.DataBound();
                previous?.Dispose();
            }
            catch (Exception ex)
            {
                if (!IsDisposed && !Disposing)
                    MessageBox.Show(this, "Unable to load General Payment Report. " + ex.Message, Title,
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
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
                    column.Hidden = true;

            if (e.Layout.Bands.Count == 0)
                return;

            var payments = e.Layout.Bands[0];
            reportGrid.ConfigureGridColumn(payments, "VoucherDate", "Payment Date", 105, "dd-MMM-yyyy", HAlign.Left, 0);
            reportGrid.ConfigureGridColumn(payments, "VoucherNumber", "Voucher No", 115, null, HAlign.Left, 1);
            reportGrid.ConfigureGridColumn(payments, "PaidFrom", "Paid From", 165, null, HAlign.Left, 2);
            reportGrid.ConfigureGridColumn(payments, "PaidTo", "Paid To", 200, null, HAlign.Left, 3);
            reportGrid.ConfigureGridColumn(payments, "Amount", "Paid Amount", 115, "N2", HAlign.Right, 4);
            reportGrid.ConfigureGridColumn(payments, "Narration", "Narration", 235, null, HAlign.Left, 5);
            reportGrid.ConfigureGridColumn(payments, "Status", "Status", 90, null, HAlign.Left, 6);
            reportGrid.ConfigureGridColumn(payments, "RecordedBy", "Recorded By", 115, null, HAlign.Left, 7);
            reportGrid.ConfigureGridColumn(payments, "RecordedOn", "Recorded On", 155, "dd-MMM-yyyy HH:mm", HAlign.Left, 8);
            reportGrid.ConfigureGridColumn(payments, "BranchName", "Branch", 110, null, HAlign.Left, 9);
            reportGrid.ConfigureGridColumn(payments, "FinYearId", "Financial Year ID", 110, null, HAlign.Right, 10);
            reportGrid.ConfigureGridColumn(payments, "PostingCount", "Postings", 75, null, HAlign.Right, 11);
            reportGrid.ConfigureGridColumn(payments, "Difference", "Debit/Credit Difference", 150, "N2", HAlign.Right, 12);

            if (e.Layout.Bands.Count > 1)
            {
                var lines = e.Layout.Bands[1];
                lines.Header.Caption = "Payment Details";
                reportGrid.ConfigureGridColumn(lines, "LineNo", "Line", 55, null, HAlign.Right, 0);
                reportGrid.ConfigureGridColumn(lines, "PostingType", "Posting", 95, null, HAlign.Left, 1);
                reportGrid.ConfigureGridColumn(lines, "LedgerName", "Ledger", 210, null, HAlign.Left, 2);
                reportGrid.ConfigureGridColumn(lines, "Debit", "Debit", 105, "N2", HAlign.Right, 3);
                reportGrid.ConfigureGridColumn(lines, "Credit", "Credit", 105, "N2", HAlign.Right, 4);
                reportGrid.ConfigureGridColumn(lines, "Narration", "Narration", 270, null, HAlign.Left, 5);
            }
        }

        private static FlowLayoutPanel CreateToolbar(Color color)
        {
            return new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                BackColor = color,
                Padding = new Padding(8, 4, 8, 4)
            };
        }

        private static void AddAction(FlowLayoutPanel toolbar, string caption, Action action)
        {
            var button = new UltraButton { Text = caption, Width = 115, Height = 28 };
            StyleClassicButton(button);
            button.Click += (sender, e) => action();
            toolbar.Controls.Add(button);
        }
    }
}
