using Infragistics.Win;
using Infragistics.Win.Misc;
using Infragistics.Win.UltraWinEditors;
using Infragistics.Win.UltraWinGrid;
using ModelClass;
using ModelClass.Report;
using Repository.ReportRepository;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace PosBranch_Win.Reports.FinancialReports
{
    public partial class frmAllTransactionsReport : Form
    {
        private static readonly Color FormBackColor = Color.FromArgb(232, 246, 255);
        private static readonly Color FilterPanelBackColor = Color.FromArgb(232, 246, 255);
        private static readonly Color ActionPanelBackColor = Color.FromArgb(206, 223, 238);
        private static readonly Color BorderBlue = Color.FromArgb(118, 154, 198);
        private static readonly Color ControlBackColor = Color.White;
        private static readonly Color ControlTextColor = Color.FromArgb(18, 49, 102);
        private static readonly Color GridHeaderBlue = Color.FromArgb(93, 151, 214);
        private static readonly Color GridHeaderBlueDark = Color.FromArgb(67, 118, 184);
        private static readonly Color GridSelectedBlue = Color.FromArgb(173, 216, 255);
        private static readonly Color GridRowLine = Color.FromArgb(197, 217, 241);
        private static readonly Color GridAltRow = Color.FromArgb(246, 250, 255);
        private static readonly Color GridFooterBorder = Color.FromArgb(144, 181, 223);
        private static readonly Color ButtonBlueTop = Color.FromArgb(232, 241, 252);
        private static readonly Color ButtonBlueBottom = Color.FromArgb(145, 181, 224);
        private static readonly Color ButtonLightOutline = Color.FromArgb(166, 183, 202);
        private static readonly Color ButtonTextBlue = Color.FromArgb(14, 47, 108);
        private static readonly Color SkyBlueOutline = Color.FromArgb(160, 210, 255);

        private readonly AllTransactionsReportRepository _repository = new AllTransactionsReportRepository();
        private BackgroundWorker _searchWorker;
        private List<AllTransactionDetailRow> _allDetails = new List<AllTransactionDetailRow>();
        private List<AllTransactionDetailRow> _filteredDetails = new List<AllTransactionDetailRow>();
        private bool _isInitializing = true;
        private bool _isUpdatingDates;
        private bool _pendingFetch;

        private UltraPanel panelFilters;
        private UltraPanel ultraPanelAction;
        private UltraPanel panelGrid;
        private UltraPanel ultraPanelGridFooter;
        private UltraGrid gridReport;
        private UltraPanel panelSummary;
        private StatusStrip statusStrip;
        private ToolStripStatusLabel lblStatus;

        private UltraLabel lblPeriod;
        private UltraComboEditor comboPeriod;
        private UltraLabel lblFromDate;
        private DateTimePicker dtpFromDate;
        private UltraLabel lblToDate;
        private DateTimePicker dtpToDate;
        private UltraLabel lblType;
        private UltraComboEditor comboType;
        private UltraLabel lblViewMode;
        private UltraComboEditor comboViewMode;
        private UltraLabel lblSearch;
        private UltraTextEditor txtSearch;

        private UltraButton btnViewGrid;
        private UltraButton btnPreviewGrid;
        private UltraButton btnExportGrid;
        private UltraButton btnClearFilters;
        private UltraButton btnExpandAll;
        private UltraButton btnCollapseAll;
        private UltraButton btnClose;

        private UltraPanel cardSales;
        private UltraLabel lblSalesCaption;
        private UltraLabel lblSalesValue;
        private UltraPanel cardPurchases;
        private UltraLabel lblPurchasesCaption;
        private UltraLabel lblPurchasesValue;
        private UltraPanel cardCashFlow;
        private UltraLabel lblCashFlowCaption;
        private UltraLabel lblCashFlowValue;
        private UltraPanel cardStockAdj;
        private UltraLabel lblStockAdjCaption;
        private UltraLabel lblStockAdjValue;

        private readonly Dictionary<string, Label> _footerLabels = new Dictionary<string, Label>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _sumColumns = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "DocCount", "SubTotal", "TaxAmount", "DiscountAmount", "NetAmount", "InflowAmount", "OutflowAmount"
        };
        private ReportColumnFilterManager _filterManager;

        private bool IsSummaryWise =>
            string.Equals(Convert.ToString(comboViewMode?.Value), "SummaryWise", StringComparison.OrdinalIgnoreCase);

        public frmAllTransactionsReport()
        {
            Text = "All Transactions Summary Report";
            Size = new Size(1280, 760);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9F);
            BackColor = FormBackColor;

            BuildControls();
            InitializeBackgroundWorker();
            InitializeFormState();
        }

        private void BuildControls()
        {
            panelFilters = new UltraPanel { Dock = DockStyle.Top, Height = 46, UseAppStyling = false, UseOsThemes = DefaultableBoolean.False };
            panelFilters.Appearance.BackColor = FilterPanelBackColor;
            panelFilters.Appearance.BorderColor = BorderBlue;
            panelFilters.BorderStyle = UIElementBorderStyle.Solid;

            ultraPanelAction = new UltraPanel { Dock = DockStyle.Top, Height = 38, UseAppStyling = false, UseOsThemes = DefaultableBoolean.False };
            ultraPanelAction.Appearance.BackColor = ActionPanelBackColor;
            ultraPanelAction.Appearance.BorderColor = BorderBlue;
            ultraPanelAction.BorderStyle = UIElementBorderStyle.Solid;

            panelSummary = new UltraPanel { Dock = DockStyle.Bottom, Height = 82, UseAppStyling = false, UseOsThemes = DefaultableBoolean.False };
            panelSummary.Appearance.BackColor = FormBackColor;
            panelSummary.BorderStyle = UIElementBorderStyle.None;

            statusStrip = new StatusStrip();
            lblStatus = new ToolStripStatusLabel { Text = "Ready" };
            statusStrip.Items.Add(lblStatus);

            panelGrid = new UltraPanel { Dock = DockStyle.Fill, UseAppStyling = false, UseOsThemes = DefaultableBoolean.False };
            panelGrid.Appearance.BackColor = FormBackColor;
            panelGrid.BorderStyle = UIElementBorderStyle.None;

            ultraPanelGridFooter = new UltraPanel { Dock = DockStyle.Bottom, Height = 26, UseAppStyling = false, UseOsThemes = DefaultableBoolean.False };
            ultraPanelGridFooter.Appearance.BackColor = GridHeaderBlue;
            ultraPanelGridFooter.Appearance.BorderColor = GridFooterBorder;
            ultraPanelGridFooter.BorderStyle = UIElementBorderStyle.Solid;

            gridReport = new UltraGrid { Dock = DockStyle.Fill };

            panelGrid.ClientArea.Controls.Add(gridReport);
            panelGrid.ClientArea.Controls.Add(ultraPanelGridFooter);

            lblPeriod = new UltraLabel { AutoSize = true, Text = "Period:", Location = new Point(12, 14) };
            comboPeriod = new UltraComboEditor { Location = new Point(62, 10), Size = new Size(115, 25), DropDownStyle = Infragistics.Win.DropDownStyle.DropDownList };

            lblFromDate = new UltraLabel { AutoSize = true, Text = "From:", Location = new Point(188, 14) };
            dtpFromDate = new DateTimePicker { Location = new Point(230, 10), Size = new Size(102, 25), Format = DateTimePickerFormat.Custom, CustomFormat = "dd-MM-yyyy" };

            lblToDate = new UltraLabel { AutoSize = true, Text = "To:", Location = new Point(342, 14) };
            dtpToDate = new DateTimePicker { Location = new Point(368, 10), Size = new Size(102, 25), Format = DateTimePickerFormat.Custom, CustomFormat = "dd-MM-yyyy" };

            lblType = new UltraLabel { AutoSize = true, Text = "Type:", Location = new Point(480, 14) };
            comboType = new UltraComboEditor { Location = new Point(518, 10), Size = new Size(135, 25), DropDownStyle = Infragistics.Win.DropDownStyle.DropDownList };

            lblViewMode = new UltraLabel { AutoSize = true, Text = "View:", Location = new Point(663, 14) };
            comboViewMode = new UltraComboEditor { Location = new Point(701, 10), Size = new Size(125, 25), DropDownStyle = Infragistics.Win.DropDownStyle.DropDownList };

            lblSearch = new UltraLabel { AutoSize = true, Text = "Filter:", Location = new Point(836, 14) };
            txtSearch = new UltraTextEditor { Location = new Point(878, 10), Size = new Size(210, 25) };

            btnViewGrid = new UltraButton { Text = "View Grid", Location = new Point(6, 5), Size = new Size(110, 28) };
            btnPreviewGrid = new UltraButton { Text = "Preview Grid", Location = new Point(122, 5), Size = new Size(110, 28) };
            btnExportGrid = new UltraButton { Text = "Export Grid", Location = new Point(238, 5), Size = new Size(110, 28) };
            btnClearFilters = new UltraButton { Text = "Clear Filters", Location = new Point(354, 5), Size = new Size(110, 28) };
            btnExpandAll = new UltraButton { Text = "Expand All", Location = new Point(470, 5), Size = new Size(105, 28) };
            btnCollapseAll = new UltraButton { Text = "Collapse All", Location = new Point(581, 5), Size = new Size(105, 28) };
            btnClose = new UltraButton { Text = "Close", Location = new Point(692, 5), Size = new Size(90, 28) };

            foreach (var lbl in new[] { lblPeriod, lblFromDate, lblToDate, lblType, lblViewMode, lblSearch })
            {
                lbl.Appearance.BackColor = Color.Transparent;
                lbl.Appearance.ForeColor = Color.FromArgb(18, 47, 95);
            }

            foreach (var cmb in new[] { comboPeriod, comboType, comboViewMode })
            {
                cmb.UseAppStyling = false;
                cmb.UseOsThemes = DefaultableBoolean.False;
                cmb.DisplayStyle = EmbeddableElementDisplayStyle.Office2013;
                cmb.BorderStyle = UIElementBorderStyle.Solid;
                cmb.Appearance.BackColor = ControlBackColor;
                cmb.Appearance.BorderColor = SkyBlueOutline;
                cmb.Appearance.ForeColor = ControlTextColor;
                cmb.ButtonStyle = UIElementButtonStyle.Office2003ToolbarButton;
            }

            txtSearch.UseAppStyling = false;
            txtSearch.UseOsThemes = DefaultableBoolean.False;
            txtSearch.DisplayStyle = EmbeddableElementDisplayStyle.Office2013;
            txtSearch.BorderStyle = UIElementBorderStyle.Solid;
            txtSearch.Appearance.BackColor = ControlBackColor;
            txtSearch.Appearance.BorderColor = SkyBlueOutline;
            txtSearch.Appearance.ForeColor = ControlTextColor;

            foreach (var btn in new[] { btnViewGrid, btnPreviewGrid, btnExportGrid, btnClearFilters, btnExpandAll, btnCollapseAll, btnClose })
            {
                StyleActionButton(btn);
            }

            panelFilters.ClientArea.Controls.AddRange(new Control[]
            {
                lblPeriod, comboPeriod, lblFromDate, dtpFromDate, lblToDate, dtpToDate,
                lblType, comboType, lblViewMode, comboViewMode, lblSearch, txtSearch
            });

            ultraPanelAction.ClientArea.Controls.AddRange(new Control[]
            {
                btnViewGrid, btnPreviewGrid, btnExportGrid, btnClearFilters, btnExpandAll, btnCollapseAll, btnClose
            });

            cardSales = new UltraPanel(); lblSalesCaption = new UltraLabel(); lblSalesValue = new UltraLabel();
            cardPurchases = new UltraPanel(); lblPurchasesCaption = new UltraLabel(); lblPurchasesValue = new UltraLabel();
            cardCashFlow = new UltraPanel(); lblCashFlowCaption = new UltraLabel(); lblCashFlowValue = new UltraLabel();
            cardStockAdj = new UltraPanel(); lblStockAdjCaption = new UltraLabel(); lblStockAdjValue = new UltraLabel();

            SetupCard(cardSales, lblSalesCaption, lblSalesValue, "TOTAL SALES (NET)", Color.FromArgb(25, 118, 210));
            SetupCard(cardPurchases, lblPurchasesCaption, lblPurchasesValue, "TOTAL PURCHASES (NET)", Color.FromArgb(198, 40, 40));
            SetupCard(cardCashFlow, lblCashFlowCaption, lblCashFlowValue, "RECEIPTS / PAYMENTS", Color.FromArgb(0, 150, 136));
            SetupCard(cardStockAdj, lblStockAdjCaption, lblStockAdjValue, "STOCK ADJ NET VALUE", Color.FromArgb(81, 45, 168));
            panelSummary.ClientArea.Controls.AddRange(new Control[] { cardSales, cardPurchases, cardCashFlow, cardStockAdj });
            panelSummary.Resize += (s, e) => LayoutSummaryCards();

            Controls.Add(panelGrid);
            Controls.Add(ultraPanelAction);
            Controls.Add(panelFilters);
            Controls.Add(panelSummary);
            Controls.Add(statusStrip);
        }

        private static void StyleActionButton(UltraButton button)
        {
            if (button == null) return;
            button.UseAppStyling = false;
            button.UseOsThemes = DefaultableBoolean.False;
            button.ButtonStyle = UIElementButtonStyle.Flat;
            button.UseFlatMode = DefaultableBoolean.False;
            button.Appearance.BackColor = ButtonBlueTop;
            button.Appearance.BackColor2 = ButtonBlueBottom;
            button.Appearance.BackGradientStyle = GradientStyle.Vertical;
            button.Appearance.ForeColor = ButtonTextBlue;
            button.Appearance.BorderColor = ButtonLightOutline;
            button.Appearance.TextHAlign = HAlign.Center;
            button.Appearance.TextVAlign = VAlign.Middle;
            button.Appearance.FontData.Name = "Microsoft Sans Serif";
            button.Appearance.FontData.SizeInPoints = 8.25F;
            button.Font = new Font("Microsoft Sans Serif", 8.25F, FontStyle.Regular, GraphicsUnit.Point, 0);

            button.HotTrackAppearance.BackColor = Color.FromArgb(241, 247, 254);
            button.HotTrackAppearance.BackColor2 = Color.FromArgb(166, 195, 231);
            button.HotTrackAppearance.BorderColor = Color.FromArgb(60, 120, 200);
            button.HotTrackAppearance.ForeColor = Color.FromArgb(10, 35, 85);
        }

        private static void SetupCard(UltraPanel card, UltraLabel caption, UltraLabel value, string title, Color accentColor)
        {
            card.UseAppStyling = false;
            card.UseOsThemes = DefaultableBoolean.False;
            card.Appearance.BackColor = Color.White;
            card.Appearance.BorderColor = BorderBlue;
            card.BorderStyle = UIElementBorderStyle.Solid;

            caption.Text = title;
            caption.Location = new Point(12, 10);
            caption.AutoSize = true;
            caption.Appearance.BackColor = Color.Transparent;
            caption.Appearance.ForeColor = Color.FromArgb(71, 85, 105);
            caption.Appearance.FontData.Bold = DefaultableBoolean.True;
            caption.Appearance.FontData.SizeInPoints = 8F;

            value.Text = "₹0.00";
            value.Location = new Point(12, 32);
            value.AutoSize = true;
            value.Appearance.BackColor = Color.Transparent;
            value.Appearance.ForeColor = accentColor;
            value.Appearance.FontData.Bold = DefaultableBoolean.True;
            value.Appearance.FontData.SizeInPoints = 12.5F;

            card.ClientArea.Controls.Add(caption);
            card.ClientArea.Controls.Add(value);
        }

        private void LayoutSummaryCards()
        {
            if (panelSummary == null) return;
            int w = panelSummary.ClientSize.Width;
            int gap = 12;
            int cardW = Math.Max(180, (w - gap * 5) / 4);
            int y = 8;
            int h = 66;
            UltraPanel[] cards = { cardSales, cardPurchases, cardCashFlow, cardStockAdj };
            for (int i = 0; i < cards.Length; i++)
            {
                cards[i].Location = new Point(gap + i * (cardW + gap), y);
                cards[i].Size = new Size(cardW, h);
            }
        }

        private void InitializeBackgroundWorker()
        {
            _searchWorker = new BackgroundWorker { WorkerSupportsCancellation = true };
            _searchWorker.DoWork += (s, e) => e.Result = _repository.GetAllTransactions((AllTransactionsFilter)e.Argument);
            _searchWorker.RunWorkerCompleted += SearchWorker_RunWorkerCompleted;
        }

        private void InitializeFormState()
        {
            comboPeriod.Items.Add("Today", "Today");
            comboPeriod.Items.Add("Yesterday", "Yesterday");
            comboPeriod.Items.Add("This Week", "This Week");
            comboPeriod.Items.Add("Last Week", "Last Week");
            comboPeriod.Items.Add("This Month", "This Month");
            comboPeriod.Items.Add("Last Month", "Last Month");
            comboPeriod.Items.Add("This Quarter", "This Quarter");
            comboPeriod.Items.Add("This Year", "This Year");
            comboPeriod.Items.Add("This Financial Year", "This Financial Year");
            comboPeriod.Items.Add("ALL", "ALL");
            comboPeriod.Items.Add("Custom Range", "Custom Range");

            comboType.Items.Add("", "All Types");
            comboType.Items.Add("SALES", "Sales Invoices");
            comboType.Items.Add("SALES_RETURN", "Sales Returns");
            comboType.Items.Add("PURCHASE", "Purchases");
            comboType.Items.Add("PURCHASE_RETURN", "Purchase Returns");
            comboType.Items.Add("STOCK_ADJ", "Stock Adjustments");
            comboType.Items.Add("CUST_RECEIPT", "Customer Receipts");
            comboType.Items.Add("GEN_RECEIPT", "General Receipts");
            comboType.Items.Add("VEND_PAYMENT", "Vendor Payments");
            comboType.Items.Add("GEN_PAYMENT", "General Payments (Expenses)");
            comboType.Items.Add("JOURNAL", "Journal Vouchers");
            comboType.Value = "";

            comboViewMode.Items.Add("SummaryWise", "Summary Wise (+)");
            comboViewMode.Items.Add("DetailWise", "Detail Wise");
            comboViewMode.Value = "SummaryWise";

            comboPeriod.ValueChanged += (s, e) => { ApplyPeriodSelection(); if (!_isInitializing) FetchFromDatabase(); };
            dtpFromDate.ValueChanged += (s, e) => { if (!_isInitializing && !_isUpdatingDates && Convert.ToString(comboPeriod.Value) == "Custom Range") FetchFromDatabase(); };
            dtpToDate.ValueChanged += (s, e) => { if (!_isInitializing && !_isUpdatingDates && Convert.ToString(comboPeriod.Value) == "Custom Range") FetchFromDatabase(); };
            comboType.ValueChanged += (s, e) => { if (!_isInitializing) ApplyFiltersAndBind(); };
            comboViewMode.ValueChanged += (s, e) => { if (!_isInitializing) ApplyFiltersAndBind(); };
            txtSearch.TextChanged += (s, e) => { if (!_isInitializing) ApplyFiltersAndBind(); };

            StyleGrid();
            _filterManager = new ReportColumnFilterManager(gridReport, () => { UpdateFooterCellPositions(); UpdateFooterValues(); });

            gridReport.Resize += (s, e) => UpdateFooterCellPositions();
            gridReport.AfterColPosChanged += (s, e) => { CreateFooterCells(); _filterManager?.UpdateHeaderFilterIcons(); UpdateFooterCellPositions(); UpdateFooterValues(); };
            gridReport.AfterColRegionScroll += (s, e) => UpdateFooterCellPositions();
            gridReport.Paint += (s, e) => UpdateFooterCellPositions();
            gridReport.AfterRowFilterChanged += (s, e) => { UpdateFooterValues(); UpdateFooterCellPositions(); };
            gridReport.AfterSortChange += (s, e) => UpdateFooterValues();

            btnViewGrid.Click += (s, e) => FetchFromDatabase();
            btnPreviewGrid.Click += (s, e) => { if (gridReport.Rows.Count > 0) gridReport.PrintPreview(); };
            btnExportGrid.Click += BtnExport_Click;
            btnClearFilters.Click += BtnReset_Click;
            btnExpandAll.Click += (s, e) => { if (IsSummaryWise && gridReport.Rows != null && gridReport.Rows.Count > 0) gridReport.Rows.ExpandAll(true); };
            btnCollapseAll.Click += (s, e) => { if (IsSummaryWise && gridReport.Rows != null && gridReport.Rows.Count > 0) gridReport.Rows.CollapseAll(true); };
            btnClose.Click += (s, e) => Close();

            KeyPreview = true;
            KeyDown += FrmAllTransactionsReport_KeyDown;
            Load += (s, e) => { LayoutSummaryCards(); FetchFromDatabase(); };

            comboPeriod.Value = "Today";
            ApplyPeriodSelection();
            _isInitializing = false;
        }

        private void ApplyPeriodSelection()
        {
            _isUpdatingDates = true;
            try
            {
                DateTime today = DateTime.Today;
                string p = Convert.ToString(comboPeriod.Value);
                bool isCustom = p == "Custom Range";
                dtpFromDate.Enabled = isCustom;
                dtpToDate.Enabled = isCustom;

                switch (p)
                {
                    case "Today":
                        dtpFromDate.Value = today;
                        dtpToDate.Value = today;
                        break;
                    case "Yesterday":
                        dtpFromDate.Value = today.AddDays(-1);
                        dtpToDate.Value = today.AddDays(-1);
                        break;
                    case "This Week":
                        int diff = (7 + (today.DayOfWeek - DayOfWeek.Monday)) % 7;
                        dtpFromDate.Value = today.AddDays(-diff);
                        dtpToDate.Value = today;
                        break;
                    case "Last Week":
                        int d2 = (7 + (today.DayOfWeek - DayOfWeek.Monday)) % 7;
                        DateTime thisMon = today.AddDays(-d2);
                        dtpFromDate.Value = thisMon.AddDays(-7);
                        dtpToDate.Value = thisMon.AddDays(-1);
                        break;
                    case "This Month":
                        dtpFromDate.Value = new DateTime(today.Year, today.Month, 1);
                        dtpToDate.Value = today;
                        break;
                    case "Last Month":
                        DateTime lm = today.AddMonths(-1);
                        dtpFromDate.Value = new DateTime(lm.Year, lm.Month, 1);
                        dtpToDate.Value = new DateTime(lm.Year, lm.Month, DateTime.DaysInMonth(lm.Year, lm.Month));
                        break;
                    case "This Quarter":
                        int qStart = ((today.Month - 1) / 3) * 3 + 1;
                        dtpFromDate.Value = new DateTime(today.Year, qStart, 1);
                        dtpToDate.Value = today;
                        break;
                    case "This Year":
                        dtpFromDate.Value = new DateTime(today.Year, 1, 1);
                        dtpToDate.Value = today;
                        break;
                    case "This Financial Year":
                        int fyYear = today.Month >= 4 ? today.Year : today.Year - 1;
                        dtpFromDate.Value = new DateTime(fyYear, 4, 1);
                        dtpToDate.Value = today;
                        break;
                    case "ALL":
                        dtpFromDate.Value = new DateTime(1990, 1, 1);
                        dtpToDate.Value = today;
                        break;
                }
            }
            finally
            {
                _isUpdatingDates = false;
            }
        }

        private void StyleGrid()
        {
            gridReport.UseAppStyling = false;
            gridReport.UseOsThemes = DefaultableBoolean.False;
            gridReport.DisplayLayout.Appearance.BackColor = FormBackColor;
            gridReport.DisplayLayout.AutoFitStyle = AutoFitStyle.None;
            gridReport.DisplayLayout.Scrollbars = Scrollbars.Both;
            gridReport.DisplayLayout.BorderStyle = UIElementBorderStyle.Solid;
            gridReport.DisplayLayout.CaptionVisible = DefaultableBoolean.False;
            gridReport.DisplayLayout.GroupByBox.Hidden = true;

            var ov = gridReport.DisplayLayout.Override;
            ov.HeaderStyle = HeaderStyle.Standard;
            ov.HeaderClickAction = HeaderClickAction.SortSingle;
            ov.AllowAddNew = AllowAddNew.No;
            ov.AllowDelete = DefaultableBoolean.False;
            ov.AllowUpdate = DefaultableBoolean.False;
            ov.AllowColMoving = AllowColMoving.WithinBand;
            ov.AllowColSizing = AllowColSizing.Free;
            ov.CellClickAction = CellClickAction.RowSelect;
            ov.RowSelectors = DefaultableBoolean.True;
            ov.RowSelectorWidth = 25;
            ov.RowSelectorNumberStyle = RowSelectorNumberStyle.RowIndex;
            ov.RowSelectorAppearance.BackColor = GridHeaderBlueDark;
            ov.RowSelectorAppearance.BackColor2 = GridHeaderBlue;
            ov.RowSelectorAppearance.BackGradientStyle = GradientStyle.Vertical;
            ov.RowSelectorAppearance.ForeColor = Color.White;
            ov.RowSelectorAppearance.FontData.Bold = DefaultableBoolean.True;
            ov.MinRowHeight = 24;
            ov.DefaultRowHeight = 24;
            ov.RowAppearance.BackColor = Color.White;
            ov.RowAppearance.ForeColor = ControlTextColor;
            ov.RowAppearance.BorderColor = GridRowLine;
            ov.RowAlternateAppearance.BackColor = GridAltRow;
            ov.ActiveRowAppearance.BackColor = GridSelectedBlue;
            ov.ActiveRowAppearance.ForeColor = ControlTextColor;
            ov.SelectedRowAppearance.BackColor = GridSelectedBlue;
            ov.SelectedRowAppearance.ForeColor = ControlTextColor;
            ov.HeaderAppearance.BackColor = GridHeaderBlue;
            ov.HeaderAppearance.BackColor2 = GridHeaderBlueDark;
            ov.HeaderAppearance.BackGradientStyle = GradientStyle.Vertical;
            ov.HeaderAppearance.ForeColor = Color.White;
            ov.HeaderAppearance.BorderColor = BorderBlue;
            ov.HeaderAppearance.TextHAlign = HAlign.Center;
            ov.HeaderAppearance.ThemedElementAlpha = Alpha.Transparent;
            ov.CellAppearance.BorderColor = GridRowLine;
            ov.CellAppearance.ForeColor = ControlTextColor;

            gridReport.InitializeLayout += GridReport_InitializeLayout;
            gridReport.InitializeRow += GridReport_InitializeRow;
            gridReport.DoubleClickRow += GridReport_DoubleClickRow;
        }

        private void GridReport_InitializeLayout(object sender, InitializeLayoutEventArgs e)
        {
            if (e.Layout.Bands.Count == 0) return;
            bool isHier = IsSummaryWise && e.Layout.Bands.Count > 1;
            e.Layout.AutoFitStyle = AutoFitStyle.None;
            e.Layout.ViewStyleBand = isHier ? ViewStyleBand.Vertical : ViewStyleBand.Horizontal;
            e.Layout.Override.ExpansionIndicator = isHier ? ShowExpansionIndicator.CheckOnDisplay : ShowExpansionIndicator.Never;

            var band = e.Layout.Bands[0];
            foreach (UltraGridColumn c in band.Columns) c.Hidden = true;

            if (isHier)
            {
                ConfigureCol(band, "SlNo", "S.No", 55, HAlign.Center, 0, "N0");
                ConfigureCol(band, "TransactionType", "Transaction Type", 240, HAlign.Left, 1, null);
                ConfigureCol(band, "DocCount", "Docs", 80, HAlign.Center, 2, "N0");
                ConfigureCol(band, "SubTotal", "Sub Total", 140, HAlign.Right, 3, "N2");
                ConfigureCol(band, "TaxAmount", "Tax", 110, HAlign.Right, 4, "N2");
                ConfigureCol(band, "DiscountAmount", "Discount", 110, HAlign.Right, 5, "N2");
                ConfigureCol(band, "NetAmount", "Net Amount", 150, HAlign.Right, 6, "N2");
                ConfigureCol(band, "InflowAmount", "Inflow (+)", 145, HAlign.Right, 7, "N2");
                ConfigureCol(band, "OutflowAmount", "Outflow (-)", 145, HAlign.Right, 8, "N2");

                var child = e.Layout.Bands[1];
                child.Override.RowSelectors = DefaultableBoolean.False;
                child.Override.HeaderAppearance.BackColor = Color.FromArgb(120, 170, 224);
                child.Override.HeaderAppearance.BackColor2 = Color.FromArgb(95, 146, 205);
                child.Override.HeaderAppearance.BackGradientStyle = GradientStyle.Vertical;
                child.Override.HeaderAppearance.ForeColor = Color.White;
                child.Override.RowAppearance.BackColor = Color.FromArgb(248, 252, 255);
                child.Override.RowAlternateAppearance.BackColor = Color.FromArgb(238, 246, 255);
                foreach (UltraGridColumn c in child.Columns) c.Hidden = true;

                ConfigureCol(child, "SlNo", "#", 50, HAlign.Center, 0, "N0");
                ConfigureCol(child, "TxDate", "Date / Time", 125, HAlign.Center, 1, "dd-MM-yyyy HH:mm");
                ConfigureCol(child, "RefNo", "Bill / Vch No", 120, HAlign.Left, 2, null);
                ConfigureCol(child, "PartyOrLedger", "Party / Ledger", 200, HAlign.Left, 3, null);
                ConfigureCol(child, "PaymentMode", "Mode / Type", 110, HAlign.Center, 4, null);
                ConfigureCol(child, "SubTotal", "Sub Total", 100, HAlign.Right, 5, "N2");
                ConfigureCol(child, "TaxAmount", "Tax", 85, HAlign.Right, 6, "N2");
                ConfigureCol(child, "DiscountAmount", "Discount", 85, HAlign.Right, 7, "N2");
                ConfigureCol(child, "NetAmount", "Net Amount", 110, HAlign.Right, 8, "N2");
                ConfigureCol(child, "Remarks", "Remarks / Narration", 200, HAlign.Left, 9, null);
                ConfigureCol(child, "UserName", "User", 90, HAlign.Left, 10, null);
            }
            else
            {
                ConfigureCol(band, "SlNo", "S.No", 55, HAlign.Center, 0, "N0");
                ConfigureCol(band, "TransactionType", "Type", 145, HAlign.Left, 1, null);
                ConfigureCol(band, "TxDate", "Date / Time", 125, HAlign.Center, 2, "dd-MM-yyyy HH:mm");
                ConfigureCol(band, "RefNo", "Bill / Vch No", 120, HAlign.Left, 3, null);
                ConfigureCol(band, "PartyOrLedger", "Party / Ledger", 200, HAlign.Left, 4, null);
                ConfigureCol(band, "PaymentMode", "Mode", 105, HAlign.Center, 5, null);
                ConfigureCol(band, "SubTotal", "Sub Total", 100, HAlign.Right, 6, "N2");
                ConfigureCol(band, "TaxAmount", "Tax", 85, HAlign.Right, 7, "N2");
                ConfigureCol(band, "DiscountAmount", "Discount", 85, HAlign.Right, 8, "N2");
                ConfigureCol(band, "NetAmount", "Net Amount", 110, HAlign.Right, 9, "N2");
                ConfigureCol(band, "InflowAmount", "Inflow (+)", 105, HAlign.Right, 10, "N2");
                ConfigureCol(band, "OutflowAmount", "Outflow (-)", 105, HAlign.Right, 11, "N2");
                ConfigureCol(band, "Remarks", "Remarks", 180, HAlign.Left, 12, null);
                ConfigureCol(band, "UserName", "User", 90, HAlign.Left, 13, null);
            }

            CreateFooterCells();
            _filterManager?.UpdateHeaderFilterIcons();
            UpdateFooterCellPositions();
            UpdateFooterValues();
        }

        private void GridReport_InitializeRow(object sender, InitializeRowEventArgs e)
        {
            try
            {
                if (e.Row.Band.Index == 0 && IsSummaryWise)
                {
                    if (e.Row.Cells.Exists("TransactionType"))
                        e.Row.Cells["TransactionType"].Appearance.FontData.Bold = DefaultableBoolean.True;
                    if (e.Row.Cells.Exists("NetAmount"))
                        e.Row.Cells["NetAmount"].Appearance.FontData.Bold = DefaultableBoolean.True;
                }

                if (e.Row.Cells.Exists("InflowAmount"))
                {
                    decimal inflow = e.Row.Cells["InflowAmount"].Value != null && e.Row.Cells["InflowAmount"].Value != DBNull.Value
                        ? Convert.ToDecimal(e.Row.Cells["InflowAmount"].Value) : 0m;
                    if (inflow > 0)
                    {
                        e.Row.Cells["InflowAmount"].Appearance.ForeColor = Color.FromArgb(27, 94, 32);
                        e.Row.Cells["InflowAmount"].Appearance.FontData.Bold = DefaultableBoolean.True;
                    }
                }

                if (e.Row.Cells.Exists("OutflowAmount"))
                {
                    decimal outflow = e.Row.Cells["OutflowAmount"].Value != null && e.Row.Cells["OutflowAmount"].Value != DBNull.Value
                        ? Convert.ToDecimal(e.Row.Cells["OutflowAmount"].Value) : 0m;
                    if (outflow > 0)
                    {
                        e.Row.Cells["OutflowAmount"].Appearance.ForeColor = Color.FromArgb(198, 40, 40);
                        e.Row.Cells["OutflowAmount"].Appearance.FontData.Bold = DefaultableBoolean.True;
                    }
                }
            }
            catch { }
        }

        private void GridReport_DoubleClickRow(object sender, DoubleClickRowEventArgs e)
        {
            if (e.Row == null || !e.Row.IsDataRow) return;
            if (IsSummaryWise && e.Row.Band.Index == 0)
            {
                e.Row.Expanded = !e.Row.Expanded;
                return;
            }

            string refNo = e.Row.Cells.Exists("RefNo") ? Convert.ToString(e.Row.Cells["RefNo"].Value) : "";
            string party = e.Row.Cells.Exists("PartyOrLedger") ? Convert.ToString(e.Row.Cells["PartyOrLedger"].Value) : "";
            string mode = e.Row.Cells.Exists("PaymentMode") ? Convert.ToString(e.Row.Cells["PaymentMode"].Value) : "";
            string date = e.Row.Cells.Exists("TxDate") && e.Row.Cells["TxDate"].Value is DateTime dt
                ? dt.ToString("dd-MM-yyyy HH:mm") : "";
            decimal sub = e.Row.Cells.Exists("SubTotal") && e.Row.Cells["SubTotal"].Value != DBNull.Value ? Convert.ToDecimal(e.Row.Cells["SubTotal"].Value) : 0m;
            decimal tax = e.Row.Cells.Exists("TaxAmount") && e.Row.Cells["TaxAmount"].Value != DBNull.Value ? Convert.ToDecimal(e.Row.Cells["TaxAmount"].Value) : 0m;
            decimal disc = e.Row.Cells.Exists("DiscountAmount") && e.Row.Cells["DiscountAmount"].Value != DBNull.Value ? Convert.ToDecimal(e.Row.Cells["DiscountAmount"].Value) : 0m;
            decimal net = e.Row.Cells.Exists("NetAmount") && e.Row.Cells["NetAmount"].Value != DBNull.Value ? Convert.ToDecimal(e.Row.Cells["NetAmount"].Value) : 0m;
            string remarks = e.Row.Cells.Exists("Remarks") ? Convert.ToString(e.Row.Cells["Remarks"].Value) : "";
            string user = e.Row.Cells.Exists("UserName") ? Convert.ToString(e.Row.Cells["UserName"].Value) : "";

            MessageBox.Show(
                $"Ref No: {refNo}\nDate: {date}\nParty / Ledger: {party}\nMode / Type: {mode}\n\n" +
                $"Sub Total: ₹ {sub:N2}\nTax: ₹ {tax:N2}\nDiscount: ₹ {disc:N2}\nNet Amount: ₹ {net:N2}\n\n" +
                $"Remarks: {remarks}\nUser: {user}",
                $"Transaction Details - {refNo}",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        private static void ConfigureCol(UltraGridBand band, string key, string caption, int width, HAlign align, int pos, string fmt)
        {
            if (!band.Columns.Exists(key)) return;
            var col = band.Columns[key];
            col.Hidden = false;
            col.Header.Caption = caption;
            col.Width = width;
            col.CellAppearance.TextHAlign = align;
            col.Header.VisiblePosition = pos;
            if (!string.IsNullOrEmpty(fmt)) col.Format = fmt;
        }

        private void FetchFromDatabase()
        {
            if (_searchWorker.IsBusy) { _pendingFetch = true; return; }
            Cursor.Current = Cursors.WaitCursor;
            btnViewGrid.Enabled = false;
            lblStatus.Text = "Loading all transactions...";

            var filter = new AllTransactionsFilter
            {
                CompanyId = SessionContext.CompanyId,
                BranchId = SessionContext.BranchId,
                FinYearId = 0,
                FromDate = dtpFromDate.Value.Date,
                ToDate = dtpToDate.Value.Date
            };
            _searchWorker.RunWorkerAsync(filter);
        }

        private void SearchWorker_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
        {
            if (IsDisposed || Disposing) return;
            try
            {
                if (e.Error != null)
                {
                    MessageBox.Show($"Failed to load transactions: {e.Error.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    lblStatus.Text = "Load failed.";
                    return;
                }

                var res = e.Result as AllTransactionsReportResult ?? new AllTransactionsReportResult();
                _allDetails = res.Details ?? new List<AllTransactionDetailRow>();
                ApplyFiltersAndBind();
            }
            finally
            {
                btnViewGrid.Enabled = true;
                Cursor.Current = Cursors.Default;
                if (_pendingFetch) { _pendingFetch = false; FetchFromDatabase(); }
            }
        }

        private void ApplyFiltersAndBind()
        {
            string typeFilter = Convert.ToString(comboType.Value);
            string search = txtSearch.Text.Trim().ToLower();

            var filtered = _allDetails.Where(r =>
                (string.IsNullOrEmpty(typeFilter) || string.Equals(r.CategoryKey, typeFilter, StringComparison.OrdinalIgnoreCase)) &&
                (string.IsNullOrEmpty(search) ||
                    (r.RefNo != null && r.RefNo.ToLower().Contains(search)) ||
                    (r.PartyOrLedger != null && r.PartyOrLedger.ToLower().Contains(search)) ||
                    (r.TransactionType != null && r.TransactionType.ToLower().Contains(search)) ||
                    (r.PaymentMode != null && r.PaymentMode.ToLower().Contains(search)) ||
                    (r.Remarks != null && r.Remarks.ToLower().Contains(search)) ||
                    (r.UserName != null && r.UserName.ToLower().Contains(search)))
            ).ToList();

            _filteredDetails = filtered;

            if (IsSummaryWise)
            {
                DataSet ds = BuildSummaryDataSet(filtered);
                gridReport.DataSource = ds;
                gridReport.DataMember = "Categories";
                lblStatus.Text = $"Ready | {ds.Tables["Categories"].Rows.Count} transaction types, {filtered.Count} total documents.";
            }
            else
            {
                long i = 0;
                foreach (var r in filtered) r.SlNo = ++i;
                gridReport.DataMember = string.Empty;
                gridReport.DataSource = filtered;
                lblStatus.Text = $"Ready | {filtered.Count} documents.";
            }

            _filterManager?.ClearFilters();
            UpdateSummaryCards(filtered);
            CreateFooterCells();
            _filterManager?.UpdateHeaderFilterIcons();
            UpdateFooterCellPositions();
            UpdateFooterValues();
            UpdateExpandCollapseButtonState();
        }

        private static DataSet BuildSummaryDataSet(List<AllTransactionDetailRow> rows)
        {
            var ds = new DataSet();
            var master = new DataTable("Categories");
            master.Columns.Add("SlNo", typeof(int));
            master.Columns.Add("CategoryKey", typeof(string));
            master.Columns.Add("TransactionType", typeof(string));
            master.Columns.Add("DocCount", typeof(int));
            master.Columns.Add("SubTotal", typeof(decimal));
            master.Columns.Add("TaxAmount", typeof(decimal));
            master.Columns.Add("DiscountAmount", typeof(decimal));
            master.Columns.Add("NetAmount", typeof(decimal));
            master.Columns.Add("InflowAmount", typeof(decimal));
            master.Columns.Add("OutflowAmount", typeof(decimal));

            var detail = new DataTable("Transactions");
            detail.Columns.Add("CategoryKey", typeof(string));
            detail.Columns.Add("SlNo", typeof(long));
            detail.Columns.Add("TxDate", typeof(DateTime));
            detail.Columns.Add("RefNo", typeof(string));
            detail.Columns.Add("PartyOrLedger", typeof(string));
            detail.Columns.Add("PaymentMode", typeof(string));
            detail.Columns.Add("SubTotal", typeof(decimal));
            detail.Columns.Add("TaxAmount", typeof(decimal));
            detail.Columns.Add("DiscountAmount", typeof(decimal));
            detail.Columns.Add("NetAmount", typeof(decimal));
            detail.Columns.Add("Remarks", typeof(string));
            detail.Columns.Add("UserName", typeof(string));

            var order = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
            {
                ["SALES"] = 1, ["SALES_RETURN"] = 2, ["PURCHASE"] = 3, ["PURCHASE_RETURN"] = 4,
                ["STOCK_ADJ"] = 5, ["CUST_RECEIPT"] = 6, ["GEN_RECEIPT"] = 7,
                ["VEND_PAYMENT"] = 8, ["GEN_PAYMENT"] = 9, ["JOURNAL"] = 10
            };

            int mSl = 0;
            foreach (var grp in rows.GroupBy(r => r.CategoryKey).OrderBy(g => order.ContainsKey(g.Key) ? order[g.Key] : 99))
            {
                mSl++;
                var first = grp.First();
                master.Rows.Add(
                    mSl,
                    grp.Key,
                    first.TransactionType,
                    grp.Count(),
                    grp.Sum(x => x.SubTotal),
                    grp.Sum(x => x.TaxAmount),
                    grp.Sum(x => x.DiscountAmount),
                    grp.Sum(x => x.NetAmount),
                    grp.Sum(x => x.InflowAmount),
                    grp.Sum(x => x.OutflowAmount)
                );

                long dSl = 0;
                foreach (var item in grp)
                {
                    dSl++;
                    detail.Rows.Add(
                        grp.Key, dSl, item.TxDate, item.RefNo, item.PartyOrLedger, item.PaymentMode,
                        item.SubTotal, item.TaxAmount, item.DiscountAmount, item.NetAmount, item.Remarks, item.UserName
                    );
                }
            }

            ds.Tables.Add(master);
            ds.Tables.Add(detail);
            ds.Relations.Add("CategoryTransactions", master.Columns["CategoryKey"], detail.Columns["CategoryKey"], false);
            return ds;
        }

        private void UpdateSummaryCards(List<AllTransactionDetailRow> rows)
        {
            decimal sales = rows.Where(x => x.CategoryKey == "SALES").Sum(x => x.NetAmount);
            decimal purchases = rows.Where(x => x.CategoryKey == "PURCHASE").Sum(x => x.NetAmount);
            decimal receipts = rows.Where(x => x.CategoryKey == "CUST_RECEIPT" || x.CategoryKey == "GEN_RECEIPT").Sum(x => x.NetAmount);
            decimal payments = rows.Where(x => x.CategoryKey == "VEND_PAYMENT" || x.CategoryKey == "GEN_PAYMENT").Sum(x => x.NetAmount);
            decimal stockAdj = rows.Where(x => x.CategoryKey == "STOCK_ADJ").Sum(x => x.NetAmount);

            lblSalesValue.Text = $"₹ {sales:N2}";
            lblPurchasesValue.Text = $"₹ {purchases:N2}";
            lblCashFlowValue.Text = $"₹ {receipts:N2} / ₹ {payments:N2}";
            lblStockAdjValue.Text = (stockAdj >= 0 ? "₹ " : "-₹ ") + Math.Abs(stockAdj).ToString("N2");
        }

        private void CreateFooterCells()
        {
            if (ultraPanelGridFooter == null) return;
            ultraPanelGridFooter.ClientArea.Controls.Clear();
            _footerLabels.Clear();
            if (gridReport.DisplayLayout == null || gridReport.DisplayLayout.Bands.Count == 0) return;

            var band = gridReport.DisplayLayout.Bands[0];
            foreach (UltraGridColumn col in band.Columns.Cast<UltraGridColumn>().OrderBy(c => c.Header.VisiblePosition))
            {
                if (col.Hidden) continue;
                var align = col.CellAppearance.TextHAlign == HAlign.Right
                    ? ContentAlignment.MiddleRight
                    : (col.CellAppearance.TextHAlign == HAlign.Left ? ContentAlignment.MiddleLeft : ContentAlignment.MiddleCenter);

                var lbl = new Label
                {
                    Name = "footer_" + col.Key,
                    Text = string.Empty,
                    TextAlign = align,
                    Padding = col.CellAppearance.TextHAlign == HAlign.Right ? new Padding(0, 0, 4, 0) : Padding.Empty,
                    BackColor = GridHeaderBlue,
                    ForeColor = Color.White,
                    AutoSize = false,
                    Width = col.Width,
                    Height = Math.Max(ultraPanelGridFooter.Height - 2, 20),
                    Top = 1,
                    Font = new Font("Microsoft Sans Serif", 8.25F, FontStyle.Bold)
                };
                ultraPanelGridFooter.ClientArea.Controls.Add(lbl);
                _footerLabels[col.Key] = lbl;
            }
        }

        private void UpdateFooterCellPositions()
        {
            if (gridReport?.DisplayLayout == null || gridReport.DisplayLayout.Bands.Count == 0 || _footerLabels.Count == 0) return;
            var band = gridReport.DisplayLayout.Bands[0];
            foreach (UltraGridColumn col in band.Columns.Cast<UltraGridColumn>().OrderBy(c => c.Header.VisiblePosition))
            {
                if (col.Hidden || !_footerLabels.TryGetValue(col.Key, out var lbl)) continue;
                var ui = col.Header.GetUIElement();
                if (ui != null)
                {
                    lbl.Left = ui.Rect.Left;
                    lbl.Width = ui.Rect.Width;
                    lbl.Visible = (ui.Rect.Right > 0 && ui.Rect.Left < ultraPanelGridFooter.Width);
                }
            }
        }

        private void UpdateFooterValues()
        {
            if (_footerLabels.Count == 0 || gridReport.Rows == null) return;
            var visibleRows = gridReport.Rows.Where(r => r != null && r.IsDataRow && !r.IsFilteredOut && !r.Hidden).ToList();
            foreach (var kv in _footerLabels)
            {
                if (!_sumColumns.Contains(kv.Key)) { kv.Value.Text = kv.Key == "TransactionType" ? "TOTAL" : ""; continue; }
                decimal sum = visibleRows.Where(r => r.Cells.Exists(kv.Key) && r.Cells[kv.Key].Value != null && r.Cells[kv.Key].Value != DBNull.Value)
                    .Sum(r => Convert.ToDecimal(r.Cells[kv.Key].Value));
                kv.Value.Text = kv.Key == "DocCount" ? sum.ToString("N0") : sum.ToString("N2");
            }
        }

        private void UpdateExpandCollapseButtonState()
        {
            bool enabled = IsSummaryWise && gridReport.Rows != null && gridReport.Rows.Count > 0;
            btnExpandAll.Enabled = enabled;
            btnCollapseAll.Enabled = enabled;
        }

        private void BtnReset_Click(object sender, EventArgs e)
        {
            _isInitializing = true;
            comboPeriod.Value = "Today";
            ApplyPeriodSelection();
            comboType.Value = "";
            comboViewMode.Value = "SummaryWise";
            txtSearch.Text = string.Empty;
            _isInitializing = false;
            FetchFromDatabase();
        }

        private void BtnExport_Click(object sender, EventArgs e)
        {
            if (gridReport.Rows == null || gridReport.Rows.Count == 0)
            {
                MessageBox.Show("No data to export.", "Export", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (var dlg = new SaveFileDialog { Filter = ReportPdfExporter.CsvAndPdfFilter, FileName = $"AllTransactions_{DateTime.Now:yyyyMMdd_HHmmss}.csv" })
            {
                if (dlg.ShowDialog() != DialogResult.OK) return;
                if (ReportPdfExporter.CheckAndExportPdf(dlg, gridReport, "All Transactions Summary Report")) return;

                var sb = new StringBuilder();
                sb.AppendLine("Type,Date,Ref No,Party / Ledger,Mode,Sub Total,Tax,Discount,Net Amount,Inflow,Outflow,Remarks,User");
                foreach (var r in _filteredDetails)
                {
                    sb.AppendLine(string.Join(",",
                        Csv(r.TransactionType), Csv(r.TxDate.ToString("dd-MM-yyyy HH:mm")), Csv(r.RefNo),
                        Csv(r.PartyOrLedger), Csv(r.PaymentMode), r.SubTotal.ToString("F2"),
                        r.TaxAmount.ToString("F2"), r.DiscountAmount.ToString("F2"), r.NetAmount.ToString("F2"),
                        r.InflowAmount.ToString("F2"), r.OutflowAmount.ToString("F2"),
                        Csv(r.Remarks), Csv(r.UserName)));
                }
                File.WriteAllText(dlg.FileName, sb.ToString(), Encoding.UTF8);
                MessageBox.Show("Exported successfully!", "Export", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private static string Csv(string v) => "\"" + (v ?? string.Empty).Replace("\"", "\"\"") + "\"";

        private void FrmAllTransactionsReport_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.F5) { e.Handled = true; FetchFromDatabase(); }
            else if (e.Control && e.KeyCode == Keys.E) { e.Handled = true; btnExportGrid.PerformClick(); }
            else if (e.Control && e.KeyCode == Keys.P) { e.Handled = true; btnPreviewGrid.PerformClick(); }
            else if (e.KeyCode == Keys.Escape) { e.Handled = true; Close(); }
        }
    }
}

