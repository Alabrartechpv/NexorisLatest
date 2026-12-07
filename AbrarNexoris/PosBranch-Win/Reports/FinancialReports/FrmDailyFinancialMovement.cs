using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using Infragistics.Win;
using Infragistics.Win.UltraWinGrid;
using ModelClass;
using ModelClass.Report;
using Repository.ReportRepository;

namespace PosBranch_Win.Reports.FinancialReports
{
    public partial class FrmDailyFinancialMovement : Form
    {
        #region Styling Constants (Identical to FrmBalanceSheet)
        private static readonly Color FormBackColor = Color.FromArgb(232, 246, 255);
        private static readonly Color FilterPanelBackColor = Color.FromArgb(232, 246, 255);
        private static readonly Color BorderBlue = Color.FromArgb(118, 154, 198);
        private static readonly Color ControlTextColor = Color.FromArgb(18, 49, 102);
        private static readonly Color GridHeaderBlue = Color.FromArgb(93, 151, 214);
        private static readonly Color GridHeaderBlueDark = Color.FromArgb(67, 118, 184);
        private static readonly Color GridSelectedBlue = Color.FromArgb(126, 126, 245);
        private static readonly Color GridRowLine = Color.FromArgb(197, 217, 241);
        private static readonly Color GridAltRow = Color.FromArgb(246, 250, 255);
        private static readonly Color ButtonTextBlue = Color.FromArgb(14, 47, 108);

        private static readonly Color DebitGreen = Color.FromArgb(27, 94, 32);
        private static readonly Color CreditRed = Color.FromArgb(198, 40, 40);
        #endregion

        private readonly DailyFinancialMovementRepository _repository;
        private DailyFinancialMovementReport _currentReport;
        private bool _isPopulatingCombo = false;
        private bool _isDaywiseView = false;
        private Panel _pnlDayBreakdown;
        private Label _lblDayBreakdownHeader;
        private UltraGrid _gridDayBreakdown;
        private DateTime? _selectedBreakdownDate;

        public FrmDailyFinancialMovement()
        {
            InitializeComponent();

            _repository = new DailyFinancialMovementRepository();
            _currentReport = new DailyFinancialMovementReport();

            SetupGridTheme(ultraGridLiabilities);
            SetupGridTheme(ultraGridAssets);
            SetupGridTheme(ultraGridDaywise);
            InitializeDayBreakdownPanel();

            this.Load += FrmDailyFinancialMovement_Load;
            this.KeyPreview = true;
            this.KeyDown += FrmDailyFinancialMovement_KeyDown;

            btnGenerate.Click += (s, e) => LoadData();
            btnToggleView.Click += (s, e) => ToggleViewMode();
            btnToday.Click += (s, e) => SetPreset(DateTime.Today, DateTime.Today);
            btnYesterday.Click += (s, e) => SetPreset(DateTime.Today.AddDays(-1), DateTime.Today.AddDays(-1));
            btnLast7Days.Click += (s, e) => SetPreset(DateTime.Today.AddDays(-6), DateTime.Today);
            btnThisMonth.Click += (s, e) => SetPreset(new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1), DateTime.Today);

            cmbDaySelect.SelectedIndexChanged += CmbDaySelect_SelectedIndexChanged;

            btnExportCsv.Click += (s, e) => ExportCsv();
            btnPrint.Click += (s, e) => PrintGrids();

            ultraGridLiabilities.DoubleClickRow += UltraGrid_DoubleClickRow;
            ultraGridAssets.DoubleClickRow += UltraGrid_DoubleClickRow;
            ultraGridDaywise.DoubleClickRow += UltraGridDaywise_DoubleClickRow;
            ultraGridDaywise.InitializeRow += UltraGridDaywise_InitializeRow;
            ultraGridDaywise.ClickCell += UltraGridDaywise_ClickCell;
        }

        private void SetupGridTheme(UltraGrid grid)
        {
            grid.UseOsThemes = DefaultableBoolean.False;
            grid.DisplayLayout.Reset();

            grid.DisplayLayout.Override.HeaderPlacement = HeaderPlacement.OncePerRowIsland;
            grid.DisplayLayout.Override.HeaderAppearance.BackColor = GridHeaderBlue;
            grid.DisplayLayout.Override.HeaderAppearance.BackColor2 = GridHeaderBlueDark;
            grid.DisplayLayout.Override.HeaderAppearance.BackGradientStyle = GradientStyle.Vertical;
            grid.DisplayLayout.Override.HeaderAppearance.ForeColor = Color.White;
            grid.DisplayLayout.Override.HeaderAppearance.FontData.Bold = DefaultableBoolean.True;
            grid.DisplayLayout.Override.HeaderAppearance.FontData.SizeInPoints = 9f;
            grid.DisplayLayout.Override.HeaderAppearance.TextHAlign = HAlign.Center;

            grid.DisplayLayout.Override.RowAppearance.BackColor = Color.White;
            grid.DisplayLayout.Override.RowAlternateAppearance.BackColor = GridAltRow;
            grid.DisplayLayout.Override.CellAppearance.BorderColor = GridRowLine;
            grid.DisplayLayout.Override.BorderStyleCell = UIElementBorderStyle.Solid;
            grid.DisplayLayout.Override.BorderStyleRow = UIElementBorderStyle.Solid;

            grid.DisplayLayout.Override.MinRowHeight = 26;
            grid.DisplayLayout.Override.DefaultRowHeight = 26;

            grid.DisplayLayout.Override.SelectedRowAppearance.BackColor = GridSelectedBlue;
            grid.DisplayLayout.Override.SelectedRowAppearance.ForeColor = Color.White;
            grid.DisplayLayout.Override.SelectedRowAppearance.FontData.Bold = DefaultableBoolean.True;

            grid.DisplayLayout.Override.AllowAddNew = AllowAddNew.No;
            grid.DisplayLayout.Override.AllowDelete = DefaultableBoolean.False;
            grid.DisplayLayout.Override.AllowUpdate = DefaultableBoolean.False;
            grid.DisplayLayout.Override.SelectTypeRow = SelectType.Single;
            grid.DisplayLayout.Override.CellClickAction = CellClickAction.RowSelect;
            grid.DisplayLayout.CaptionVisible = DefaultableBoolean.False;
            grid.DisplayLayout.GroupByBox.Hidden = true;
        }

        private void FrmDailyFinancialMovement_Load(object sender, EventArgs e)
        {
            dtFromDate.DateTime = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            dtToDate.DateTime = DateTime.Today;

            LoadData();
        }

        private void FrmDailyFinancialMovement_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                this.Close();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.F5)
            {
                LoadData();
                e.Handled = true;
            }
        }

        private void SetPreset(DateTime from, DateTime to)
        {
            dtFromDate.DateTime = from;
            dtToDate.DateTime = to;
            LoadData();
        }

        public void LoadData()
        {
            try
            {
                Cursor.Current = Cursors.WaitCursor;
                Application.DoEvents();

                int branchId = 1;
                try
                {
                    int sessBranch = SessionContext.BranchId;
                    branchId = sessBranch > 0 ? sessBranch : Convert.ToInt32(DataBase.BranchId);
                }
                catch { branchId = 1; }
                if (branchId <= 0) branchId = 1;

                var filter = new DailyFinancialMovementFilter
                {
                    CompanyId = 1,
                    BranchId = branchId,
                    FinYearId = 1,
                    FromDate = dtFromDate.DateTime.Date,
                    ToDate = dtToDate.DateTime.Date,
                    DrillDownCategory = "ALL"
                };

                _currentReport = _repository.GetReport(filter);

                PopulateDayCombo();
                DisplayCurrentSelection();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading Balance Sheet Movement:\n" + ex.Message,
                    "Balance Sheet Movement Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Cursor.Current = Cursors.Default;
            }
        }

        private void PopulateDayCombo()
        {
            _isPopulatingCombo = true;
            cmbDaySelect.Items.Clear();

            cmbDaySelect.Items.Add("Whole Period (Summary)");

            if (_currentReport != null && _currentReport.DayRows.Count > 0)
            {
                for (int i = _currentReport.DayRows.Count - 1; i >= 0; i--)
                {
                    var r = _currentReport.DayRows[i];
                    cmbDaySelect.Items.Add($"{r.TxDate:dd-MM-yyyy} ({r.DayName})");
                }
            }

            cmbDaySelect.SelectedIndex = 0;
            _isPopulatingCombo = false;
        }

        private void CmbDaySelect_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_isPopulatingCombo) return;
            DisplayCurrentSelection();
        }

        private void DisplayCurrentSelection()
        {
            if (_currentReport == null) return;

            if (cmbDaySelect.SelectedIndex <= 0 || _currentReport.DayRows.Count == 0)
            {
                DisplayPeriodSummary();
            }
            else
            {
                int dayIndex = (_currentReport.DayRows.Count - 1) - (cmbDaySelect.SelectedIndex - 1);
                if (dayIndex >= 0 && dayIndex < _currentReport.DayRows.Count)
                {
                    DisplaySingleDay(_currentReport.DayRows[dayIndex]);
                }
            }
        }

        private void DisplayPeriodSummary()
        {
            if (_currentReport.DayRows.Count == 0) return;

            var firstDay = _currentReport.DayRows.First();
            var lastDay = _currentReport.DayRows.Last();

            decimal totalCashIn = _currentReport.Summary.PeriodCashInflow;
            decimal totalCashOut = _currentReport.Summary.PeriodCashOutflow;

            decimal totalBankIn = _currentReport.DayRows.Sum(d => d.BankInflow);
            decimal totalBankOut = _currentReport.DayRows.Sum(d => d.BankOutflow);

            decimal totalStockIn = _currentReport.Summary.PeriodStockInwardCost;
            decimal totalStockOut = _currentReport.Summary.PeriodStockOutwardCost;

            decimal totalCreditSales = _currentReport.Summary.PeriodCreditSales;
            decimal totalDebtorsColl = _currentReport.Summary.PeriodDebtorsCollected;

            decimal totalCreditPurchases = _currentReport.Summary.PeriodCreditPurchases;
            decimal totalCreditorsPaid = _currentReport.Summary.PeriodCreditorsPaid;

            decimal totalLoansDrawn = _currentReport.DayRows.Sum(d => d.LoansClosing - d.LoansOpening > 0 ? d.LoansClosing - d.LoansOpening : 0);
            decimal totalLoansRepaid = _currentReport.DayRows.Sum(d => d.LoansOpening - d.LoansClosing > 0 ? d.LoansOpening - d.LoansClosing : 0);

            // Bind Liabilities Table (from full GroupRows if available, or fallback)
            DataTable dtLiab = CreateBalanceSheetTable();
            var liabGroups = _currentReport.GroupRows?.Where(g => g.Side == "LIABILITIES").ToList();
            if (liabGroups != null && liabGroups.Count > 0)
            {
                foreach (var g in liabGroups)
                {
                    string categoryCode = g.GroupID == 17 ? "CREDITORS" : (g.GroupID >= 25 && g.GroupID <= 27 ? "LOANS" : "LIAB_" + g.GroupID);
                    AddBalanceSheetRow(dtLiab, g.GroupName, g.OpeningBal, g.CreditTotal, g.DebitTotal, g.ClosingBal, categoryCode);
                }
            }
            else
            {
                AddBalanceSheetRow(dtLiab, "Sundry Creditors (Supplier / Vendor Udhaar)", firstDay.CreditorsOpening, totalCreditPurchases, totalCreditorsPaid, lastDay.CreditorsClosing, "CREDITORS");
                AddBalanceSheetRow(dtLiab, "Bank Overdraft & Loans", firstDay.LoansOpening, totalLoansDrawn, totalLoansRepaid, lastDay.LoansClosing, "LOANS");
            }
            BindSideGrid(ultraGridLiabilities, dtLiab, isAsset: false);

            // Bind Assets Table (from full GroupRows if available, or fallback)
            DataTable dtAssets = CreateBalanceSheetTable();
            var assetGroups = _currentReport.GroupRows?.Where(g => g.Side == "ASSETS").ToList();
            if (assetGroups != null && assetGroups.Count > 0)
            {
                foreach (var g in assetGroups)
                {
                    string categoryCode = g.GroupID == 14 ? "CASH" : (g.GroupID == 15 ? "BANK" : (g.GroupID == 16 ? "DEBTORS" : (g.GroupID == 18 ? "STOCK" : "ASSET_" + g.GroupID)));
                    AddBalanceSheetRow(dtAssets, g.GroupName, g.OpeningBal, g.DebitTotal, g.CreditTotal, g.ClosingBal, categoryCode);
                }
            }
            else
            {
                AddBalanceSheetRow(dtAssets, "Cash in Hand (Counter Drawers & Safe)", firstDay.CashOpening, totalCashIn, totalCashOut, lastDay.CashClosing, "CASH");
                AddBalanceSheetRow(dtAssets, "Bank Accounts & UPI / Card Machines", firstDay.BankOpening, totalBankIn, totalBankOut, lastDay.BankClosing, "BANK");
                AddBalanceSheetRow(dtAssets, "Stock on Hand (Shelf & Godown Valuation)", firstDay.StockOpening, totalStockIn, totalStockOut, lastDay.StockClosing, "STOCK");
                AddBalanceSheetRow(dtAssets, "Sundry Debtors (Customer Udhaar Book)", firstDay.DebtorsOpening, totalCreditSales, totalDebtorsColl, lastDay.DebtorsClosing, "DEBTORS");
            }
            BindSideGrid(ultraGridAssets, dtAssets, isAsset: true);

            // Sub-Totals inside containers
            lblLiabTotalValue.Text = "₹ " + lastDay.TotalLiabilities.ToString("N2");
            lblAssetsTotalValue.Text = "₹ " + lastDay.TotalAssets.ToString("N2");

            // Bottom Footer
            lblTotalLiabilities.Text = "Total Liabilities: ₹ " + lastDay.TotalLiabilities.ToString("N2");
            lblTotalAssets.Text = "Total Assets: ₹ " + lastDay.TotalAssets.ToString("N2");

            string sign = _currentReport.Summary.PeriodNetWorthGrowth >= 0 ? "+" : "";
            string assetSign = _currentReport.Summary.PeriodAssetGrowth >= 0 ? "+" : "";
            lblNetPositionBadge.Text = $"NET STORE WORTH: ₹ {lastDay.NetStorePosition:N2} (GAIN: {sign}₹ {_currentReport.Summary.PeriodNetWorthGrowth:N2}) | ASSET GROWTH: {assetSign}₹ {_currentReport.Summary.PeriodAssetGrowth:N2} ({assetSign}{_currentReport.Summary.PeriodAssetGrowthPct:N2}%)";

            // Update Day-wise Grid data
            BindDaywiseGrid();
        }

        private void DisplaySingleDay(DailyFinancialMovementDayRow day)
        {
            if (day == null) return;

            // Bind Liabilities Table
            DataTable dtLiab = CreateBalanceSheetTable();
            AddBalanceSheetRow(dtLiab, "Sundry Creditors (Supplier / Vendor Udhaar)", day.CreditorsOpening, day.CreditorsPurchases, day.CreditorsPaid, day.CreditorsClosing, "CREDITORS");
            AddBalanceSheetRow(dtLiab, "Bank Overdraft & Loans", day.LoansOpening, 0, 0, day.LoansClosing, "LOANS");
            BindSideGrid(ultraGridLiabilities, dtLiab, isAsset: false);

            // Bind Assets Table
            DataTable dtAssets = CreateBalanceSheetTable();
            AddBalanceSheetRow(dtAssets, "Cash in Hand (Counter Drawers & Safe)", day.CashOpening, day.CashInflow, day.CashOutflow, day.CashClosing, "CASH");
            AddBalanceSheetRow(dtAssets, "Bank Accounts & UPI / Card Machines", day.BankOpening, day.BankInflow, day.BankOutflow, day.BankClosing, "BANK");
            AddBalanceSheetRow(dtAssets, "Stock on Hand (Shelf & Godown Valuation)", day.StockOpening, day.StockInflow, day.StockOutflow, day.StockClosing, "STOCK");
            AddBalanceSheetRow(dtAssets, "Sundry Debtors (Customer Udhaar Book)", day.DebtorsOpening, day.DebtorsCreditSales, day.DebtorsCollected, day.DebtorsClosing, "DEBTORS");
            BindSideGrid(ultraGridAssets, dtAssets, isAsset: true);

            // Sub-Totals inside containers
            lblLiabTotalValue.Text = "₹ " + day.TotalLiabilities.ToString("N2");
            lblAssetsTotalValue.Text = "₹ " + day.TotalAssets.ToString("N2");

            // Bottom Footer
            lblTotalLiabilities.Text = "Total Liabilities: ₹ " + day.TotalLiabilities.ToString("N2");
            lblTotalAssets.Text = "Total Assets: ₹ " + day.TotalAssets.ToString("N2");

            string sign = day.DailyNetChange >= 0 ? "+" : "";
            string assetSign = day.DailyAssetChange >= 0 ? "+" : "";
            lblNetPositionBadge.Text = $"NET STORE WORTH: ₹ {day.NetStorePosition:N2} (DAY GAIN: {sign}₹ {day.DailyNetChange:N2}) | ASSET PROGRESSION: {assetSign}₹ {day.DailyAssetChange:N2} ({assetSign}{day.DailyAssetChangePct:N2}%)";
        }

        private void ToggleViewMode()
        {
            _isDaywiseView = !_isDaywiseView;

            if (_isDaywiseView)
            {
                if (_pnlDayBreakdown != null)
                {
                    _pnlDayBreakdown.Visible = false;
                }
                ultraGridDaywise.Visible = true;
                ultraGridDaywise.BringToFront();
                splitContainerMain.Visible = false;
                btnToggleView.Text = "Balance Sheet View";
                lblDaySelect.Visible = false;
                cmbDaySelect.Visible = false;
                BindDaywiseGrid();
            }
            else
            {
                if (_pnlDayBreakdown != null)
                {
                    _pnlDayBreakdown.Visible = false;
                }
                ultraGridDaywise.Visible = false;
                splitContainerMain.Visible = true;
                splitContainerMain.BringToFront();
                btnToggleView.Text = "Day-wise Timeline";
                lblDaySelect.Visible = true;
                cmbDaySelect.Visible = true;
                DisplayCurrentSelection();
            }
        }

        private void BindDaywiseGrid()
        {
            if (_currentReport == null || _currentReport.DayRows == null || _currentReport.DayRows.Count == 0)
            {
                ultraGridDaywise.DataSource = null;
                return;
            }

            DataTable dt = new DataTable();
            dt.Columns.Add("TxDate", typeof(DateTime));
            dt.Columns.Add("DayName", typeof(string));
            dt.Columns.Add("AssetOpening", typeof(decimal));
            dt.Columns.Add("AssetAdditions", typeof(decimal));
            dt.Columns.Add("AssetReductions", typeof(decimal));
            dt.Columns.Add("TotalAssets", typeof(decimal));
            dt.Columns.Add("DailyAssetChange", typeof(decimal));
            dt.Columns.Add("DailyAssetChangePct", typeof(decimal));
            dt.Columns.Add("LiabOpening", typeof(decimal));
            dt.Columns.Add("TotalLiabilities", typeof(decimal));
            dt.Columns.Add("DailyLiabChange", typeof(decimal));
            dt.Columns.Add("NetStorePosition", typeof(decimal));
            dt.Columns.Add("DailyNetChange", typeof(decimal));

            foreach (var r in _currentReport.DayRows)
            {
                dt.Rows.Add(
                    r.TxDate,
                    r.DayName,
                    r.AssetOpening,
                    r.AssetAdditions,
                    r.AssetReductions,
                    r.TotalAssets,
                    r.DailyAssetChange,
                    r.DailyAssetChangePct,
                    r.LiabOpening,
                    r.TotalLiabilities,
                    r.DailyLiabChange,
                    r.NetStorePosition,
                    r.DailyNetChange
                );
            }

            ultraGridDaywise.DataSource = dt;
            if (ultraGridDaywise.DisplayLayout.Bands.Count > 0)
            {
                var b = ultraGridDaywise.DisplayLayout.Bands[0];
                b.ColHeadersVisible = true;
                ultraGridDaywise.DisplayLayout.Override.HeaderPlacement = HeaderPlacement.OncePerRowIsland;

                FormatDaywiseCol(b, "TxDate", "Date", 90, isDate: true);
                FormatDaywiseCol(b, "DayName", "Day", 70);
                FormatDaywiseCol(b, "AssetOpening", "Asset Opn (12 AM)", 125);
                FormatDaywiseCol(b, "AssetAdditions", "Asset In (+)", 105);
                FormatDaywiseCol(b, "AssetReductions", "Asset Out (-)", 105);
                FormatDaywiseCol(b, "TotalAssets", "Asset Close (12 AM)", 135, isBold: true, foreColor: DebitGreen);
                FormatDaywiseCol(b, "DailyAssetChange", "Asset Growth (₹)", 115, isBold: true, format: "+#,##0.00;-#,##0.00;0.00");
                FormatDaywiseCol(b, "DailyAssetChangePct", "Asset Growth %", 95, isBold: true, format: "+0.00'%';-0.00'%';0.00'%'");
                FormatDaywiseCol(b, "LiabOpening", "Liab Opn (12 AM)", 125);
                FormatDaywiseCol(b, "TotalLiabilities", "Liab Close (12 AM)", 135, isBold: true, foreColor: CreditRed);
                FormatDaywiseCol(b, "DailyLiabChange", "Liab Change", 105, isBold: true, format: "+#,##0.00;-#,##0.00;0.00");
                FormatDaywiseCol(b, "NetStorePosition", "Net Store Worth", 125, isBold: true);
                FormatDaywiseCol(b, "DailyNetChange", "Day Net Gain", 110, isBold: true, format: "+#,##0.00;-#,##0.00;0.00");
            }

            ClearDayBreakdown();
        }

        private void FormatDaywiseCol(UltraGridBand band, string colKey, string caption, int width, bool isBold = false, Color? foreColor = null, bool isDate = false, string format = "#,##0.00")
        {
            if (band.Columns.Exists(colKey))
            {
                var col = band.Columns[colKey];
                col.Header.Caption = caption;
                col.Width = width;
                col.Header.Appearance.BackColor = GridHeaderBlue;
                col.Header.Appearance.BackColor2 = GridHeaderBlueDark;
                col.Header.Appearance.BackGradientStyle = GradientStyle.Vertical;
                col.Header.Appearance.ForeColor = Color.White;
                col.Header.Appearance.FontData.Bold = DefaultableBoolean.True;
                col.Header.Appearance.TextHAlign = HAlign.Center;

                if (isDate)
                {
                    col.Format = "dd-MM-yyyy";
                    col.CellAppearance.TextHAlign = HAlign.Center;
                }
                else if (col.DataType == typeof(decimal))
                {
                    col.Format = format;
                    col.CellAppearance.TextHAlign = HAlign.Right;
                }

                if (isBold) col.CellAppearance.FontData.Bold = DefaultableBoolean.True;
                if (foreColor.HasValue) col.CellAppearance.ForeColor = foreColor.Value;
            }
        }

        private void UltraGridDaywise_InitializeRow(object sender, InitializeRowEventArgs e)
        {
            if (e.Row == null || !e.Row.IsDataRow) return;

            if (e.Row.Cells.Exists("AssetAdditions"))
            {
                decimal assetIn = Convert.ToDecimal(e.Row.Cells["AssetAdditions"].Value ?? 0);
                e.Row.Cells["AssetAdditions"].Appearance.ForeColor = assetIn > 0 ? DebitGreen : ControlTextColor;
                if (assetIn > 0) e.Row.Cells["AssetAdditions"].Appearance.FontData.Bold = DefaultableBoolean.True;
            }

            if (e.Row.Cells.Exists("AssetReductions"))
            {
                decimal assetOut = Convert.ToDecimal(e.Row.Cells["AssetReductions"].Value ?? 0);
                e.Row.Cells["AssetReductions"].Appearance.ForeColor = assetOut > 0 ? CreditRed : ControlTextColor;
                if (assetOut > 0) e.Row.Cells["AssetReductions"].Appearance.FontData.Bold = DefaultableBoolean.True;
            }

            if (e.Row.Cells.Exists("DailyAssetChange"))
            {
                decimal change = Convert.ToDecimal(e.Row.Cells["DailyAssetChange"].Value ?? 0);
                if (change > 0)
                {
                    e.Row.Cells["DailyAssetChange"].Appearance.ForeColor = DebitGreen;
                    if (e.Row.Cells.Exists("DailyAssetChangePct")) e.Row.Cells["DailyAssetChangePct"].Appearance.ForeColor = DebitGreen;
                }
                else if (change < 0)
                {
                    e.Row.Cells["DailyAssetChange"].Appearance.ForeColor = CreditRed;
                    if (e.Row.Cells.Exists("DailyAssetChangePct")) e.Row.Cells["DailyAssetChangePct"].Appearance.ForeColor = CreditRed;
                }
            }

            if (e.Row.Cells.Exists("DailyNetChange"))
            {
                decimal netChange = Convert.ToDecimal(e.Row.Cells["DailyNetChange"].Value ?? 0);
                e.Row.Cells["DailyNetChange"].Appearance.ForeColor = netChange >= 0 ? DebitGreen : CreditRed;
            }
        }

        private void UltraGridDaywise_DoubleClickRow(object sender, DoubleClickRowEventArgs e)
        {
            if (e.Row == null || !e.Row.IsDataRow) return;
            DateTime targetDate = Convert.ToDateTime(e.Row.Cells["TxDate"].Value);

            // Switch to single-day Balance Sheet view
            for (int i = 1; i < cmbDaySelect.Items.Count; i++)
            {
                if (cmbDaySelect.Items[i].ToString().StartsWith(targetDate.ToString("dd-MM-yyyy")))
                {
                    ToggleViewMode();
                    cmbDaySelect.SelectedIndex = i;
                    return;
                }
            }
        }

        private DataTable CreateBalanceSheetTable()
        {
            DataTable dt = new DataTable();
            dt.Columns.Add("CategoryCode", typeof(string));
            dt.Columns.Add("Particulars", typeof(string));
            dt.Columns.Add("OpeningBal", typeof(decimal));
            dt.Columns.Add("Inflow", typeof(decimal));
            dt.Columns.Add("Outflow", typeof(decimal));
            dt.Columns.Add("ClosingBal", typeof(decimal));
            dt.Columns.Add("NetChange", typeof(decimal));
            return dt;
        }

        private void AddBalanceSheetRow(DataTable dt, string name, decimal opn, decimal inAmt, decimal outAmt, decimal close, string code)
        {
            decimal change = close - opn;
            dt.Rows.Add(code, name, opn, inAmt, outAmt, close, change);
        }

        private void BindSideGrid(UltraGrid grid, DataTable dt, bool isAsset)
        {
            grid.DataSource = dt;
            if (grid.DisplayLayout.Bands.Count > 0)
            {
                var band = grid.DisplayLayout.Bands[0];
                band.ColHeadersVisible = true;
                grid.DisplayLayout.Override.HeaderPlacement = HeaderPlacement.OncePerRowIsland;

                if (band.Columns.Exists("CategoryCode")) band.Columns["CategoryCode"].Hidden = true;

                if (band.Columns.Exists("Particulars"))
                {
                    band.Columns["Particulars"].Header.Caption = "Particulars";
                    band.Columns["Particulars"].Width = 230;
                    band.Columns["Particulars"].CellAppearance.FontData.Bold = DefaultableBoolean.True;
                    band.Columns["Particulars"].CellAppearance.ForeColor = ButtonTextBlue;
                }
                FormatCol(band, "OpeningBal", "Opening (12 AM)", 100);
                FormatCol(band, "Inflow", "Additions (+)", 95);
                FormatCol(band, "Outflow", "Reductions (-)", 95);
                FormatCol(band, "ClosingBal", "Closing (12 AM)", 110, isBold: true, foreColor: isAsset ? DebitGreen : CreditRed);
                FormatCol(band, "NetChange", "Net Change", 95, isBold: true);
            }
        }

        private void FormatCol(UltraGridBand band, string colKey, string caption, int width, bool isBold = false, Color? foreColor = null)
        {
            if (band.Columns.Exists(colKey))
            {
                var col = band.Columns[colKey];
                col.Header.Caption = caption;
                col.Format = "#,##0.00";
                col.Width = width;
                col.CellAppearance.TextHAlign = HAlign.Right;
                col.Header.Appearance.BackColor = GridHeaderBlue;
                col.Header.Appearance.BackColor2 = GridHeaderBlueDark;
                col.Header.Appearance.BackGradientStyle = GradientStyle.Vertical;
                col.Header.Appearance.ForeColor = Color.White;
                col.Header.Appearance.FontData.Bold = DefaultableBoolean.True;
                if (isBold) col.CellAppearance.FontData.Bold = DefaultableBoolean.True;
                if (foreColor.HasValue) col.CellAppearance.ForeColor = foreColor.Value;
            }
        }

        private void UltraGrid_DoubleClickRow(object sender, DoubleClickRowEventArgs e)
        {
            if (e.Row == null || !e.Row.IsDataRow) return;

            string categoryCode = e.Row.Cells.Exists("CategoryCode") ? e.Row.Cells["CategoryCode"].Value?.ToString() : "ALL";
            string particularName = e.Row.Cells.Exists("Particulars") ? e.Row.Cells["Particulars"].Value?.ToString() : "";

            DateTime targetFrom = dtFromDate.DateTime.Date;
            DateTime targetTo = dtToDate.DateTime.Date;

            if (cmbDaySelect.SelectedIndex > 0 && _currentReport != null && _currentReport.DayRows.Count > 0)
            {
                int dayIndex = (_currentReport.DayRows.Count - 1) - (cmbDaySelect.SelectedIndex - 1);
                if (dayIndex >= 0 && dayIndex < _currentReport.DayRows.Count)
                {
                    targetFrom = _currentReport.DayRows[dayIndex].TxDate;
                    targetTo = targetFrom;
                }
            }

            ShowCategoryDrilldown(categoryCode, particularName, targetFrom, targetTo);
        }

        private void ShowCategoryDrilldown(string categoryCode, string title, DateTime fromDate, DateTime toDate)
        {
            try
            {
                Cursor.Current = Cursors.WaitCursor;

                int branchId = 1;
                try
                {
                    int sessBranch = SessionContext.BranchId;
                    branchId = sessBranch > 0 ? sessBranch : Convert.ToInt32(DataBase.BranchId);
                }
                catch { branchId = 1; }

                var filter = new DailyFinancialMovementFilter
                {
                    CompanyId = 1,
                    BranchId = branchId,
                    FinYearId = 1,
                    FromDate = fromDate,
                    ToDate = toDate,
                    DrillDownCategory = categoryCode,
                    DrillDownDate = fromDate == toDate ? (DateTime?)fromDate : null
                };

                var rpt = _repository.GetReport(filter);

                Form dlg = new Form
                {
                    Text = $"{title} - Detailed Movement ({fromDate:dd-MM-yyyy} to {toDate:dd-MM-yyyy})",
                    Size = new Size(1080, 540),
                    MinimumSize = new Size(820, 420),
                    StartPosition = FormStartPosition.CenterParent,
                    BackColor = FormBackColor,
                    Font = new Font("Segoe UI", 9F)
                };

                UltraGrid grid = new UltraGrid
                {
                    Dock = DockStyle.Fill,
                    Font = new Font("Segoe UI", 9F)
                };

                DataTable dt = new DataTable();
                dt.Columns.Add("TxDate", typeof(DateTime));
                dt.Columns.Add("RefNo", typeof(string));
                dt.Columns.Add("MovementType", typeof(string));
                dt.Columns.Add("LedgerName", typeof(string));
                dt.Columns.Add("InAmount", typeof(decimal));
                dt.Columns.Add("OutAmount", typeof(decimal));
                dt.Columns.Add("Narration", typeof(string));
                dt.Columns.Add("UserName", typeof(string));

                decimal totalIn = 0m;
                decimal totalOut = 0m;
                if (rpt.DrilldownRows != null)
                {
                    foreach (var item in rpt.DrilldownRows)
                    {
                        totalIn += item.InAmount;
                        totalOut += item.OutAmount;
                        dt.Rows.Add(
                            item.TxDate != DateTime.MinValue ? (object)item.TxDate : DBNull.Value,
                            item.RefNo,
                            item.MovementType,
                            item.LedgerName,
                            item.InAmount,
                            item.OutAmount,
                            item.Narration,
                            item.UserName
                        );
                    }
                }

                grid.DataSource = dt;
                SetupGridTheme(grid);
                grid.DisplayLayout.AutoFitStyle = AutoFitStyle.ResizeAllColumns;
                grid.DisplayLayout.Override.RowSizing = RowSizing.AutoFree;
                grid.DisplayLayout.Override.CellMultiLine = DefaultableBoolean.True;
                grid.DisplayLayout.Override.MinRowHeight = 24;
                grid.DisplayLayout.Override.DefaultRowHeight = 24;
                grid.InitializeLayout += (s, ev) =>
                {
                    var b = ev.Layout.Bands[0];
                    b.ColHeadersVisible = true;
                    ev.Layout.Override.HeaderPlacement = HeaderPlacement.OncePerRowIsland;

                    if (b.Columns.Exists("TxDate")) { b.Columns["TxDate"].Header.Caption = "Date/Time"; b.Columns["TxDate"].Format = "dd-MM-yyyy HH:mm"; b.Columns["TxDate"].Width = 115; b.Columns["TxDate"].CellAppearance.TextHAlign = HAlign.Center; }
                    if (b.Columns.Exists("RefNo")) { b.Columns["RefNo"].Header.Caption = "Voucher / Bill #"; b.Columns["RefNo"].Width = 105; }
                    if (b.Columns.Exists("MovementType")) { b.Columns["MovementType"].Header.Caption = "Type"; b.Columns["MovementType"].Width = 75; b.Columns["MovementType"].CellAppearance.TextHAlign = HAlign.Center; }
                    if (b.Columns.Exists("LedgerName")) { b.Columns["LedgerName"].Header.Caption = "Particulars / Account"; b.Columns["LedgerName"].Width = 175; }
                    if (b.Columns.Exists("InAmount"))
                    {
                        b.Columns["InAmount"].Header.Caption = "Inflow / Add (+) ₹";
                        b.Columns["InAmount"].Format = "#,##0.00";
                        b.Columns["InAmount"].Width = 110;
                        b.Columns["InAmount"].CellAppearance.TextHAlign = HAlign.Right;
                    }
                    if (b.Columns.Exists("OutAmount"))
                    {
                        b.Columns["OutAmount"].Header.Caption = "Outflow / Less (-) ₹";
                        b.Columns["OutAmount"].Format = "#,##0.00";
                        b.Columns["OutAmount"].Width = 110;
                        b.Columns["OutAmount"].CellAppearance.TextHAlign = HAlign.Right;
                    }
                    if (b.Columns.Exists("Narration")) { b.Columns["Narration"].Header.Caption = "Narration / Details"; b.Columns["Narration"].Width = 285; }
                    if (b.Columns.Exists("UserName")) { b.Columns["UserName"].Header.Caption = "User"; b.Columns["UserName"].Width = 75; b.Columns["UserName"].CellAppearance.TextHAlign = HAlign.Center; }
                };
                grid.InitializeRow += (s, ev) =>
                {
                    if (ev.Row == null || !ev.Row.IsDataRow) return;

                    if (ev.Row.Cells.Exists("InAmount"))
                    {
                        decimal inAmt = Convert.ToDecimal(ev.Row.Cells["InAmount"].Value ?? 0);
                        ev.Row.Cells["InAmount"].Appearance.ForeColor = inAmt > 0 ? DebitGreen : Color.Gray;
                        if (inAmt > 0) ev.Row.Cells["InAmount"].Appearance.FontData.Bold = DefaultableBoolean.True;
                    }
                    if (ev.Row.Cells.Exists("OutAmount"))
                    {
                        decimal outAmt = Convert.ToDecimal(ev.Row.Cells["OutAmount"].Value ?? 0);
                        ev.Row.Cells["OutAmount"].Appearance.ForeColor = outAmt > 0 ? CreditRed : Color.Gray;
                        if (outAmt > 0) ev.Row.Cells["OutAmount"].Appearance.FontData.Bold = DefaultableBoolean.True;
                    }
                };

                decimal netMovement = totalIn - totalOut;
                string netSign = netMovement >= 0 ? "+" : "-";
                Panel pnlTopSummary = new Panel
                {
                    Dock = DockStyle.Top,
                    Height = 34,
                    BackColor = Color.FromArgb(240, 247, 255),
                    Padding = new Padding(10, 4, 10, 4)
                };
                Label lblCount = new Label
                {
                    Dock = DockStyle.Left,
                    Width = 190,
                    Text = $"Transactions: {dt.Rows.Count}",
                    Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                    ForeColor = ControlTextColor,
                    TextAlign = ContentAlignment.MiddleLeft
                };
                Label lblNet = new Label
                {
                    Dock = DockStyle.Right,
                    Width = 240,
                    Text = $"Net: {netSign}₹ {Math.Abs(netMovement):N2}",
                    Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                    ForeColor = netMovement >= 0 ? DebitGreen : CreditRed,
                    TextAlign = ContentAlignment.MiddleRight
                };
                Label lblOut = new Label
                {
                    Dock = DockStyle.Right,
                    Width = 220,
                    Text = $"Total Out (-): ₹ {totalOut:N2}",
                    Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                    ForeColor = CreditRed,
                    TextAlign = ContentAlignment.MiddleRight
                };
                Label lblIn = new Label
                {
                    Dock = DockStyle.Right,
                    Width = 220,
                    Text = $"Total In (+): ₹ {totalIn:N2}",
                    Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                    ForeColor = DebitGreen,
                    TextAlign = ContentAlignment.MiddleRight
                };
                pnlTopSummary.Controls.Add(lblCount);
                pnlTopSummary.Controls.Add(lblIn);
                pnlTopSummary.Controls.Add(lblOut);
                pnlTopSummary.Controls.Add(lblNet);

                Panel pnlClose = new Panel
                {
                    Dock = DockStyle.Bottom,
                    Height = 42,
                    BackColor = Color.FromArgb(232, 246, 255),
                    Padding = new Padding(10, 7, 12, 7)
                };
                Button btnClose = new Button
                {
                    Text = "Close (Esc)",
                    DialogResult = DialogResult.OK,
                    Dock = DockStyle.Right,
                    Width = 100,
                    FlatStyle = FlatStyle.Flat,
                    BackColor = Color.FromArgb(232, 241, 252),
                    ForeColor = ButtonTextBlue,
                    Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                    Cursor = Cursors.Hand
                };
                btnClose.FlatAppearance.BorderColor = BorderBlue;
                pnlClose.Controls.Add(btnClose);

                dlg.Controls.Add(grid);
                dlg.Controls.Add(pnlTopSummary);
                dlg.Controls.Add(pnlClose);
                grid.BringToFront();
                dlg.AcceptButton = btnClose;
                dlg.CancelButton = btnClose;

                dlg.ShowDialog(this);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error opening drill-down:\n" + ex.Message, "Drilldown Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Cursor.Current = Cursors.Default;
            }
        }

        private void ExportCsv()
        {
            if (_currentReport == null || _currentReport.DayRows.Count == 0)
            {
                MessageBox.Show("No data to export.", "Export CSV", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Filter = "CSV Files (*.csv)|*.csv|All Files (*.*)|*.*";
                sfd.FileName = $"AssetProgression_BalanceSheet_{dtFromDate.DateTime:yyyyMMdd}_{dtToDate.DateTime:yyyyMMdd}.csv";
                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    StringBuilder sb = new StringBuilder();
                    sb.AppendLine("=== ASSET PROGRESSION & BALANCE SHEET MOVEMENT REPORT ===");
                    sb.AppendLine($"Reporting Period: {dtFromDate.DateTime:dd-MM-yyyy} to {dtToDate.DateTime:dd-MM-yyyy}");
                    sb.AppendLine($"Starting Assets (12 AM): ₹ {_currentReport.Summary.PeriodAssetOpening:F2}");
                    sb.AppendLine($"Ending Assets (12 AM): ₹ {_currentReport.Summary.PeriodAssetClosing:F2}");
                    sb.AppendLine($"Period Asset Growth: ₹ {_currentReport.Summary.PeriodAssetGrowth:F2} ({_currentReport.Summary.PeriodAssetGrowthPct:F2}%)");
                    sb.AppendLine($"Ending Net Store Worth: ₹ {_currentReport.Summary.LatestNetStorePosition:F2} (Net Worth Gain: ₹ {_currentReport.Summary.PeriodNetWorthGrowth:F2})");
                    sb.AppendLine();
                    sb.AppendLine("Date,Day,Asset Opening (12 AM),Asset Inflow (+),Asset Outflow (-),Asset Closing (12 AM),Asset Growth (₹),Asset Growth %,Liab Opening (12 AM),Liab Closing (12 AM),Liab Growth (₹),Net Store Worth,Day Net Gain,Cash Close,Bank Close,Stock Close,Debtors Close,Creditors Close");

                    foreach (var r in _currentReport.DayRows)
                    {
                        sb.AppendLine(string.Format("{0:dd-MM-yyyy},{1},{2:F2},{3:F2},{4:F2},{5:F2},{6:F2},{7:F2}%,{8:F2},{9:F2},{10:F2},{11:F2},{12:F2},{13:F2},{14:F2},{15:F2},{16:F2},{17:F2}",
                            r.TxDate, r.DayName, r.AssetOpening, r.AssetAdditions, r.AssetReductions, r.TotalAssets, r.DailyAssetChange, r.DailyAssetChangePct,
                            r.LiabOpening, r.TotalLiabilities, r.DailyLiabChange, r.NetStorePosition, r.DailyNetChange,
                            r.CashClosing, r.BankClosing, r.StockClosing, r.DebtorsClosing, r.CreditorsClosing));
                    }

                    File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.UTF8);
                    MessageBox.Show("CSV exported successfully to:\n" + sfd.FileName, "Export Successful", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
        }

        private void PrintGrids()
        {
            try
            {
                if (_isDaywiseView && ultraGridDaywise != null)
                {
                    ultraGridDaywise.PrintPreview();
                }
                else
                {
                    ultraGridAssets.PrintPreview();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error displaying print preview:\n" + ex.Message, "Print Preview", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void InitializeDayBreakdownPanel()
        {
            _pnlDayBreakdown = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 198,
                BackColor = FormBackColor,
                Visible = false,
                Padding = new Padding(0, 4, 0, 0)
            };

            Panel headerPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 28,
                BackColor = GridHeaderBlueDark
            };

            _lblDayBreakdownHeader = new Label
            {
                Dock = DockStyle.Fill,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft,
                Text = "  Selected Day Asset & Liability Breakdown"
            };

            Button btnViewTransactions = new Button
            {
                Dock = DockStyle.Right,
                Width = 175,
                Text = "View Component Transactions",
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(232, 241, 252),
                ForeColor = ButtonTextBlue,
                Font = new Font("Segoe UI", 8.25F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnViewTransactions.FlatAppearance.BorderColor = BorderBlue;
            btnViewTransactions.Click += (s, e) => OpenSelectedBreakdownDrilldown();

            Label lblHint = new Label
            {
                Dock = DockStyle.Right,
                Width = 260,
                ForeColor = Color.FromArgb(225, 240, 255),
                Font = new Font("Segoe UI", 8F, FontStyle.Italic),
                TextAlign = ContentAlignment.MiddleRight,
                Padding = new Padding(0, 0, 10, 0),
                Text = "Double-click any row for voucher details"
            };

            Button btnCloseBreakdown = new Button
            {
                Dock = DockStyle.Right,
                Width = 30,
                Text = "✕",
                FlatStyle = FlatStyle.Flat,
                BackColor = GridHeaderBlueDark,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnCloseBreakdown.FlatAppearance.BorderSize = 0;
            btnCloseBreakdown.Click += (s, e) => ClearDayBreakdown();

            headerPanel.Controls.Add(_lblDayBreakdownHeader);
            headerPanel.Controls.Add(lblHint);
            headerPanel.Controls.Add(btnViewTransactions);
            headerPanel.Controls.Add(btnCloseBreakdown);

            _gridDayBreakdown = new UltraGrid
            {
                Dock = DockStyle.Fill
            };
            SetupGridTheme(_gridDayBreakdown);
            _gridDayBreakdown.DisplayLayout.AutoFitStyle = AutoFitStyle.ResizeAllColumns;
            _gridDayBreakdown.DisplayLayout.Override.MinRowHeight = 22;
            _gridDayBreakdown.DisplayLayout.Override.DefaultRowHeight = 22;
            _gridDayBreakdown.InitializeRow += GridDayBreakdown_InitializeRow;
            _gridDayBreakdown.DoubleClickRow += GridDayBreakdown_DoubleClickRow;

            _pnlDayBreakdown.Controls.Add(_gridDayBreakdown);
            _pnlDayBreakdown.Controls.Add(headerPanel);

            ultraPanelMaster.ClientArea.Controls.Add(_pnlDayBreakdown);
            _pnlDayBreakdown.BringToFront();
            if (_isDaywiseView)
                ultraGridDaywise.BringToFront();
        }

        private void UltraGridDaywise_ClickCell(object sender, ClickCellEventArgs e)
        {
            if (e?.Cell == null || e.Cell.Row == null || !e.Cell.Row.IsDataRow)
                return;

            if (!e.Cell.Row.Cells.Exists("TxDate") || e.Cell.Row.Cells["TxDate"].Value == null)
                return;

            if (!DateTime.TryParse(e.Cell.Row.Cells["TxDate"].Value.ToString(), out DateTime txDate))
                return;

            string colKey = e.Cell.Column?.Key ?? string.Empty;
            string filterMode = "All";
            if (colKey == "AssetOpening" || colKey == "AssetAdditions" || colKey == "AssetReductions" ||
                colKey == "TotalAssets" || colKey == "DailyAssetChange" || colKey == "DailyAssetChangePct")
            {
                filterMode = "Asset";
            }
            else if (colKey == "LiabOpening" || colKey == "TotalLiabilities" || colKey == "DailyLiabChange")
            {
                filterMode = "Liability";
            }

            ShowDayBreakdown(txDate, filterMode);
        }

        private void ClearDayBreakdown()
        {
            _selectedBreakdownDate = null;
            if (_pnlDayBreakdown != null)
                _pnlDayBreakdown.Visible = false;
            if (_gridDayBreakdown != null)
                _gridDayBreakdown.DataSource = null;
        }

        private void ShowDayBreakdown(DateTime targetDate, string filterMode)
        {
            if (_pnlDayBreakdown == null || _gridDayBreakdown == null || _currentReport?.DayRows == null)
                return;

            var day = _currentReport.DayRows.FirstOrDefault(r => r.TxDate.Date == targetDate.Date);
            if (day == null)
            {
                ClearDayBreakdown();
                return;
            }

            _selectedBreakdownDate = day.TxDate;
            string scopeLabel = filterMode == "Asset" ? "Asset Breakdown"
                              : filterMode == "Liability" ? "Liability Breakdown"
                              : "Asset & Liability Breakdown";
            _lblDayBreakdownHeader.Text =
                $"  {day.TxDate:dd-MM-yyyy} ({day.DayName}) — {scopeLabel}   |   Asset Close: ₹ {day.TotalAssets:N2}   |   Liab Close: ₹ {day.TotalLiabilities:N2}";

            DataTable dt = new DataTable();
            dt.Columns.Add("CategoryCode", typeof(string));
            dt.Columns.Add("Side", typeof(string));
            dt.Columns.Add("Particulars", typeof(string));
            dt.Columns.Add("OpeningBal", typeof(decimal));
            dt.Columns.Add("Inflow", typeof(decimal));
            dt.Columns.Add("Outflow", typeof(decimal));
            dt.Columns.Add("ClosingBal", typeof(decimal));
            dt.Columns.Add("NetChange", typeof(decimal));

            if (filterMode == "Asset" || filterMode == "All")
            {
                dt.Rows.Add("CASH", "Asset", "Cash in Hand (Counter Drawers & Safe)", day.CashOpening, day.CashInflow, day.CashOutflow, day.CashClosing, day.CashClosing - day.CashOpening);
                dt.Rows.Add("BANK", "Asset", "Bank Accounts & UPI / Card Machines", day.BankOpening, day.BankInflow, day.BankOutflow, day.BankClosing, day.BankClosing - day.BankOpening);
                dt.Rows.Add("STOCK", "Asset", "Stock on Hand (Shelf & Godown Valuation)", day.StockOpening, day.StockInflow, day.StockOutflow, day.StockClosing, day.StockClosing - day.StockOpening);
                dt.Rows.Add("DEBTORS", "Asset", "Sundry Debtors (Customer Udhaar Book)", day.DebtorsOpening, day.DebtorsCreditSales, day.DebtorsCollected, day.DebtorsClosing, day.DebtorsClosing - day.DebtorsOpening);

                decimal otherAssetOpn = day.AssetOpening - (day.CashOpening + day.BankOpening + day.StockOpening + day.DebtorsOpening);
                decimal otherAssetIn = day.AssetAdditions - (day.CashInflow + day.BankInflow + day.StockInflow + day.DebtorsCreditSales);
                decimal otherAssetOut = day.AssetReductions - (day.CashOutflow + day.BankOutflow + day.StockOutflow + day.DebtorsCollected);
                decimal otherAssetClose = day.TotalAssets - (day.CashClosing + day.BankClosing + day.StockClosing + day.DebtorsClosing);

                if (otherAssetOpn != 0m || otherAssetIn != 0m || otherAssetOut != 0m || otherAssetClose != 0m)
                {
                    dt.Rows.Add("ASSETS", "Asset", "Other Assets (Fixed Assets / Deposits / Advances)", otherAssetOpn, otherAssetIn, otherAssetOut, otherAssetClose, otherAssetClose - otherAssetOpn);
                }
            }

            if (filterMode == "Liability" || filterMode == "All")
            {
                dt.Rows.Add("CREDITORS", "Liability", "Sundry Creditors (Supplier / Vendor Udhaar)", day.CreditorsOpening, day.CreditorsPurchases, day.CreditorsPaid, day.CreditorsClosing, day.CreditorsClosing - day.CreditorsOpening);

                decimal loansIn = day.LiabAdditions - day.CreditorsPurchases;
                decimal loansOut = day.LiabReductions - day.CreditorsPaid;
                if (loansIn < 0m) loansIn = 0m;
                if (loansOut < 0m) loansOut = 0m;
                if (loansIn == 0m && loansOut == 0m && day.LoansClosing != day.LoansOpening)
                {
                    loansIn = day.LoansClosing > day.LoansOpening ? day.LoansClosing - day.LoansOpening : 0m;
                    loansOut = day.LoansOpening > day.LoansClosing ? day.LoansOpening - day.LoansClosing : 0m;
                }
                dt.Rows.Add("LOANS", "Liability", "Bank Overdraft, Loans & Other Liabilities", day.LoansOpening, loansIn, loansOut, day.LoansClosing, day.LoansClosing - day.LoansOpening);
            }

            _gridDayBreakdown.DataSource = dt;
            if (_gridDayBreakdown.DisplayLayout.Bands.Count > 0)
            {
                var b = _gridDayBreakdown.DisplayLayout.Bands[0];
                b.ColHeadersVisible = true;

                if (b.Columns.Exists("CategoryCode"))
                    b.Columns["CategoryCode"].Hidden = true;

                FormatDaywiseCol(b, "Side", "Type", 75, isBold: true);
                if (b.Columns.Exists("Side"))
                    b.Columns["Side"].CellAppearance.TextHAlign = HAlign.Center;

                FormatDaywiseCol(b, "Particulars", "Asset / Liability Component", 290, isBold: true);
                FormatDaywiseCol(b, "OpeningBal", "Opening (12 AM)", 125);
                FormatDaywiseCol(b, "Inflow", "In (+)", 115);
                FormatDaywiseCol(b, "Outflow", "Out (-)", 115);
                FormatDaywiseCol(b, "ClosingBal", "Closing (12 AM)", 130, isBold: true);
                FormatDaywiseCol(b, "NetChange", "Day Net Change", 125, isBold: true, format: "+#,##0.00;-#,##0.00;0.00");
            }

            _pnlDayBreakdown.Height = Math.Min(250, 74 + (dt.Rows.Count * 24));
            _pnlDayBreakdown.Visible = true;
            ultraGridDaywise.BringToFront();
        }

        private void GridDayBreakdown_InitializeRow(object sender, InitializeRowEventArgs e)
        {
            if (e.Row == null || !e.Row.IsDataRow)
                return;

            string side = Convert.ToString(e.Row.Cells["Side"].Value);
            bool isAsset = string.Equals(side, "Asset", StringComparison.OrdinalIgnoreCase);

            if (e.Row.Cells.Exists("Side"))
                e.Row.Cells["Side"].Appearance.ForeColor = isAsset ? DebitGreen : CreditRed;

            if (e.Row.Cells.Exists("Inflow"))
            {
                decimal inflow = Convert.ToDecimal(e.Row.Cells["Inflow"].Value ?? 0);
                e.Row.Cells["Inflow"].Appearance.ForeColor = inflow > 0 ? DebitGreen : Color.Gray;
                if (inflow > 0) e.Row.Cells["Inflow"].Appearance.FontData.Bold = DefaultableBoolean.True;
            }

            if (e.Row.Cells.Exists("Outflow"))
            {
                decimal outflow = Convert.ToDecimal(e.Row.Cells["Outflow"].Value ?? 0);
                e.Row.Cells["Outflow"].Appearance.ForeColor = outflow > 0 ? CreditRed : Color.Gray;
                if (outflow > 0) e.Row.Cells["Outflow"].Appearance.FontData.Bold = DefaultableBoolean.True;
            }

            if (e.Row.Cells.Exists("ClosingBal"))
                e.Row.Cells["ClosingBal"].Appearance.ForeColor = isAsset ? DebitGreen : CreditRed;

            if (e.Row.Cells.Exists("NetChange"))
            {
                decimal net = Convert.ToDecimal(e.Row.Cells["NetChange"].Value ?? 0);
                e.Row.Cells["NetChange"].Appearance.ForeColor = net >= 0 ? DebitGreen : CreditRed;
            }
        }

        private void GridDayBreakdown_DoubleClickRow(object sender, DoubleClickRowEventArgs e)
        {
            if (e.Row == null || !e.Row.IsDataRow)
                return;

            OpenBreakdownRowDrilldown(e.Row);
        }

        private void OpenSelectedBreakdownDrilldown()
        {
            var row = _gridDayBreakdown?.ActiveRow;
            if (row == null || !row.IsDataRow)
            {
                MessageBox.Show("Please select an Asset or Liability component row in the breakdown table.", "Component Breakdown", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            OpenBreakdownRowDrilldown(row);
        }

        private void OpenBreakdownRowDrilldown(UltraGridRow row)
        {
            if (!_selectedBreakdownDate.HasValue || row == null)
                return;

            string categoryCode = Convert.ToString(row.Cells["CategoryCode"].Value);
            string title = Convert.ToString(row.Cells["Particulars"].Value);
            DateTime date = _selectedBreakdownDate.Value.Date;

            ShowCategoryDrilldown(categoryCode, title, date, date);
        }
    }
}
