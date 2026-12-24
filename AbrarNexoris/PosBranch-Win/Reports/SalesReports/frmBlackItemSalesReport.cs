using Infragistics.Win;
using Infragistics.Win.Misc;
using Infragistics.Win.UltraWinEditors;
using Infragistics.Win.UltraWinGrid;
using ModelClass;
using Repository.ReportRepository;
using System;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace PosBranch_Win.Reports.SalesReports
{
    public class frmBlackItemSalesReport : Form
    {
        #region Exact Sales Details Theme
        private static readonly Color FormBackColor        = Color.FromArgb(232, 246, 255);
        private static readonly Color ActionPanelBackColor = Color.FromArgb(206, 223, 238);
        private static readonly Color BorderBlue           = Color.FromArgb(118, 154, 198);
        private static readonly Color ControlTextColor     = Color.FromArgb(18, 49, 102);
        private static readonly Color GridHeaderBlue       = Color.FromArgb(93, 151, 214);
        private static readonly Color GridHeaderBlueDark   = Color.FromArgb(67, 118, 184);
        private static readonly Color GridSelectedBlue     = Color.FromArgb(173, 216, 255);
        private static readonly Color GridRowLine          = Color.FromArgb(197, 217, 241);
        private static readonly Color GridAltRow           = Color.FromArgb(245, 250, 255);
        private static readonly Color ButtonBlueTop        = Color.FromArgb(232, 241, 252);
        private static readonly Color ButtonBlueBottom     = Color.FromArgb(145, 181, 224);
        private static readonly Color ButtonLightOutline   = Color.FromArgb(140, 168, 200);
        private static readonly Color ButtonTextBlue       = Color.FromArgb(14, 47, 108);
        private static readonly Color FooterBlue           = Color.FromArgb(93, 151, 214);
        private static readonly Color AmountBlue           = Color.FromArgb(30, 90, 180);
        private static readonly Color TaxOrange            = Color.FromArgb(194, 98, 22);
        private static readonly Color NetGreen             = Color.FromArgb(22, 101, 52);
        private static readonly Color ProfitTeal           = Color.FromArgb(15, 118, 110);
        #endregion

        private readonly BlackItemSalesReportRepository _repository = new BlackItemSalesReportRepository();
        private BlackItemSalesReportResult _lastResult = new BlackItemSalesReportResult();
        private bool _isChangingDates;

        private UltraPanel panelFilters;
        private UltraPanel panelActions;
        private UltraPanel panelGrid;
        private UltraPanel panelFooter;

        private UltraComboEditor comboViewMode;
        private UltraComboEditor comboPeriod;
        private UltraDateTimeEditor dtFrom;
        private UltraDateTimeEditor dtTo;
        private UltraTextEditor txtSearch;

        private UltraButton btnViewGrid;
        private UltraButton btnExportGrid;
        private UltraButton btnResetFilters;
        private UltraButton btnHideSelection;

        private UltraGrid gridReport;
        private Label lblFooterSummary;
        private Label lblFooterCount;

        public frmBlackItemSalesReport()
        {
            Font = new Font("Segoe UI", 9F);
            InitializeUi();
            KeyPreview = true;
            KeyDown += FrmBlackItemSalesReport_KeyDown;
            Load += FrmBlackItemSalesReport_Load;
        }

        private void InitializeUi()
        {
            Text = "Black Item Sales Report";
            Size = new Size(1240, 720);
            StartPosition = FormStartPosition.CenterParent;
            BackColor = FormBackColor;

            // 1. Compact Filter Panel (2 rows, exact Sales Details look, NO banner/KPI cards)
            panelFilters = new UltraPanel { Dock = DockStyle.Top, Height = 68 };
            panelFilters.Appearance.BackColor = FormBackColor;
            panelFilters.Appearance.BorderColor = GridRowLine;
            panelFilters.BorderStyle = UIElementBorderStyle.Solid;

            // Row 1: View Mode | Search | From | To
            panelFilters.ClientArea.Controls.Add(CreateFilterLabel("View Mode", 14, 12));
            comboViewMode = CreateCombo(92, 9, 175);
            comboViewMode.Items.Add("ITEM", "Item-wise");
            comboViewMode.Items.Add("BILL", "Bill-wise");
            comboViewMode.Value = "BILL";
            comboViewMode.ValueChanged += (s, e) => BindGrid();
            panelFilters.ClientArea.Controls.Add(comboViewMode);

            panelFilters.ClientArea.Controls.Add(CreateFilterLabel("Search", 292, 12));
            txtSearch = new UltraTextEditor
            {
                Location = new Point(352, 9),
                Size = new Size(210, 23),
                UseAppStyling = false,
                UseOsThemes = DefaultableBoolean.False,
                DisplayStyle = EmbeddableElementDisplayStyle.Office2013,
                BorderStyle = UIElementBorderStyle.Solid
            };
            txtSearch.Appearance.BackColor = Color.White;
            txtSearch.Appearance.BorderColor = BorderBlue;
            txtSearch.Appearance.ForeColor = ControlTextColor;
            txtSearch.Appearance.FontData.Name = "Segoe UI";
            txtSearch.Appearance.FontData.SizeInPoints = 9F;
            txtSearch.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) LoadReport(); };
            panelFilters.ClientArea.Controls.Add(txtSearch);

            panelFilters.ClientArea.Controls.Add(CreateFilterLabel("From", 590, 12));
            dtFrom = CreateDateEditor(632, 9, 118);
            dtFrom.Value = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            dtFrom.ValueChanged += DtDate_ValueChanged;
            panelFilters.ClientArea.Controls.Add(dtFrom);

            panelFilters.ClientArea.Controls.Add(CreateFilterLabel("To", 772, 12));
            dtTo = CreateDateEditor(798, 9, 118);
            dtTo.Value = DateTime.Today;
            dtTo.ValueChanged += DtDate_ValueChanged;
            panelFilters.ClientArea.Controls.Add(dtTo);

            // Row 2: Date preset dropdown
            panelFilters.ClientArea.Controls.Add(CreateFilterLabel("Date", 14, 41));
            comboPeriod = CreateCombo(92, 38, 175);
            comboPeriod.Items.Add("Today", "Today");
            comboPeriod.Items.Add("This Week", "This Week");
            comboPeriod.Items.Add("This Month", "This Month");
            comboPeriod.Items.Add("Last Month", "Last Month");
            comboPeriod.Items.Add("This Quarter", "This Quarter");
            comboPeriod.Items.Add("This Year", "This Year");
            comboPeriod.Items.Add("Custom", "Custom Range");
            comboPeriod.Value = "This Month";
            comboPeriod.ValueChanged += ComboPeriod_ValueChanged;
            panelFilters.ClientArea.Controls.Add(comboPeriod);

            // 2. Action Toolbar (exact Sales Details gradient blue buttons)
            panelActions = new UltraPanel { Dock = DockStyle.Top, Height = 40 };
            panelActions.Appearance.BackColor = ActionPanelBackColor;
            panelActions.Appearance.BorderColor = BorderBlue;
            panelActions.BorderStyle = UIElementBorderStyle.Solid;

            btnViewGrid = CreateActionButton("View Grid", 12, 6, 122);
            btnViewGrid.Click += (s, e) => LoadReport();
            panelActions.ClientArea.Controls.Add(btnViewGrid);

            btnExportGrid = CreateActionButton("Export Grid", 142, 6, 122);
            btnExportGrid.Click += BtnExport_Click;
            panelActions.ClientArea.Controls.Add(btnExportGrid);

            btnResetFilters = CreateActionButton("Reset Filters", 272, 6, 122);
            btnResetFilters.Click += BtnReset_Click;
            panelActions.ClientArea.Controls.Add(btnResetFilters);

            btnHideSelection = CreateActionButton("Hide Selection", 1094, 6, 128);
            btnHideSelection.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnHideSelection.Click += (s, e) =>
            {
                panelFilters.Visible = !panelFilters.Visible;
                btnHideSelection.Text = panelFilters.Visible ? "Hide Selection" : "Show Selection";
            };
            panelActions.ClientArea.Controls.Add(btnHideSelection);

            // 3. Solid Blue Summary Footer Bar (matching bottom bar of Sales Details)
            panelFooter = new UltraPanel { Dock = DockStyle.Bottom, Height = 30 };
            panelFooter.Appearance.BackColor = FooterBlue;
            panelFooter.Appearance.BorderColor = GridHeaderBlueDark;
            panelFooter.BorderStyle = UIElementBorderStyle.Solid;

            lblFooterCount = new Label
            {
                Dock = DockStyle.Left,
                Width = 340,
                Text = "  0 record(s)",
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.Transparent
            };
            lblFooterSummary = new Label
            {
                Dock = DockStyle.Fill,
                Text = "",
                TextAlign = ContentAlignment.MiddleRight,
                Padding = new Padding(0, 0, 18, 0),
                Font = new Font("Segoe UI", 9.25F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.Transparent
            };
            panelFooter.ClientArea.Controls.Add(lblFooterSummary);
            panelFooter.ClientArea.Controls.Add(lblFooterCount);

            // 4. Main UltraGrid (matching Sales Details with filter row, row selector, color-coded money columns)
            panelGrid = new UltraPanel { Dock = DockStyle.Fill, Padding = new Padding(4, 2, 4, 2) };
            panelGrid.Appearance.BackColor = FormBackColor;
            panelGrid.BorderStyle = UIElementBorderStyle.None;

            gridReport = new UltraGrid
            {
                Dock = DockStyle.Fill,
                UseAppStyling = false,
                UseOsThemes = DefaultableBoolean.False
            };
            StyleGrid();
            panelGrid.ClientArea.Controls.Add(gridReport);

            Controls.Add(panelGrid);
            Controls.Add(panelFooter);
            Controls.Add(panelActions);
            Controls.Add(panelFilters);
        }

        private static Label CreateFilterLabel(string text, int x, int y)
        {
            return new Label
            {
                Text = text,
                Location = new Point(x, y),
                AutoSize = true,
                Font = new Font("Segoe UI", 9F, FontStyle.Regular),
                ForeColor = ControlTextColor,
                BackColor = Color.Transparent
            };
        }

        private static UltraComboEditor CreateCombo(int x, int y, int width)
        {
            var combo = new UltraComboEditor
            {
                Location = new Point(x, y),
                Size = new Size(width, 23),
                DropDownStyle = DropDownStyle.DropDownList,
                UseAppStyling = false,
                UseOsThemes = DefaultableBoolean.False,
                DisplayStyle = EmbeddableElementDisplayStyle.Office2013,
                BorderStyle = UIElementBorderStyle.Solid
            };
            combo.Appearance.BackColor = Color.White;
            combo.Appearance.BorderColor = BorderBlue;
            combo.Appearance.ForeColor = ControlTextColor;
            combo.Appearance.FontData.Name = "Segoe UI";
            combo.Appearance.FontData.SizeInPoints = 9F;
            return combo;
        }

        private static UltraDateTimeEditor CreateDateEditor(int x, int y, int width)
        {
            var dt = new UltraDateTimeEditor
            {
                Location = new Point(x, y),
                Size = new Size(width, 23),
                MaskInput = "dd-mm-yyyy",
                FormatString = "dd-MM-yyyy",
                UseAppStyling = false,
                UseOsThemes = DefaultableBoolean.False,
                DisplayStyle = EmbeddableElementDisplayStyle.Office2013,
                BorderStyle = UIElementBorderStyle.Solid
            };
            dt.Appearance.BackColor = Color.White;
            dt.Appearance.BorderColor = BorderBlue;
            dt.Appearance.ForeColor = ControlTextColor;
            dt.Appearance.FontData.Name = "Segoe UI";
            dt.Appearance.FontData.SizeInPoints = 9F;
            return dt;
        }

        private static UltraButton CreateActionButton(string text, int x, int y, int width)
        {
            var btn = new UltraButton
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(width, 27),
                UseAppStyling = false,
                UseOsThemes = DefaultableBoolean.False,
                ButtonStyle = UIElementButtonStyle.FlatBorderless,
                Cursor = Cursors.Hand
            };
            btn.Appearance.BackColor = ButtonBlueTop;
            btn.Appearance.BackColor2 = ButtonBlueBottom;
            btn.Appearance.BackGradientStyle = GradientStyle.Vertical;
            btn.Appearance.BorderColor = ButtonLightOutline;
            btn.Appearance.ForeColor = ButtonTextBlue;
            btn.Appearance.FontData.Name = "Segoe UI";
            btn.Appearance.FontData.SizeInPoints = 9F;
            btn.HotTrackAppearance.BackColor = Color.FromArgb(215, 232, 252);
            btn.HotTrackAppearance.BackColor2 = Color.FromArgb(125, 168, 218);
            btn.HotTrackAppearance.BackGradientStyle = GradientStyle.Vertical;
            btn.HotTrackAppearance.BorderColor = BorderBlue;
            return btn;
        }

        private void StyleGrid()
        {
            var layout = gridReport.DisplayLayout;
            layout.Override.AllowUpdate = DefaultableBoolean.False;
            layout.Override.AllowAddNew = AllowAddNew.No;
            layout.Override.AllowDelete = DefaultableBoolean.False;
            layout.Override.CellClickAction = CellClickAction.RowSelect;
            layout.Override.SelectTypeRow = SelectType.Single;
            layout.Override.HeaderClickAction = HeaderClickAction.SortMulti;

            // Exact Sales Details built-in filter row + header filter icon
            layout.Override.AllowRowFiltering = DefaultableBoolean.True;
            layout.Override.FilterUIType = FilterUIType.FilterRow;
            layout.Override.FilterRowAppearance.BackColor = Color.White;
            layout.Override.FilterRowAppearance.BorderColor = GridRowLine;
            layout.Override.FilterOperatorDefaultValue = FilterOperatorDefaultValue.Contains;

            // Exact Sales Details row selectors with numbers
            layout.Override.RowSelectors = DefaultableBoolean.True;
            layout.Override.RowSelectorNumberStyle = RowSelectorNumberStyle.VisibleIndex;
            layout.Override.RowSelectorWidth = 34;
            layout.Override.RowSelectorAppearance.BackColor = GridHeaderBlueDark;
            layout.Override.RowSelectorAppearance.ForeColor = Color.White;
            layout.Override.RowSelectorAppearance.FontData.Bold = DefaultableBoolean.True;
            layout.Override.RowSelectorAppearance.TextHAlign = HAlign.Center;

            layout.Override.BorderStyleRow = UIElementBorderStyle.Solid;
            layout.Override.BorderStyleCell = UIElementBorderStyle.Solid;
            layout.Override.BorderStyleHeader = UIElementBorderStyle.Solid;
            layout.Override.RowSizing = RowSizing.Fixed;
            layout.Override.DefaultRowHeight = 25;
            layout.Override.HeaderStyle = HeaderStyle.WindowsXPCommand;

            layout.Appearance.BackColor = Color.White;
            layout.Appearance.BorderColor = BorderBlue;
            layout.Override.RowAppearance.BackColor = Color.White;
            layout.Override.RowAppearance.ForeColor = ControlTextColor;
            layout.Override.RowAppearance.BorderColor = GridRowLine;
            layout.Override.RowAlternateAppearance.BackColor = GridAltRow;
            layout.Override.SelectedRowAppearance.BackColor = GridSelectedBlue;
            layout.Override.SelectedRowAppearance.ForeColor = ControlTextColor;
            layout.Override.ActiveRowAppearance.BackColor = GridSelectedBlue;
            layout.Override.ActiveRowAppearance.ForeColor = ControlTextColor;

            layout.Override.HeaderAppearance.BackColor = GridHeaderBlue;
            layout.Override.HeaderAppearance.BackColor2 = GridHeaderBlueDark;
            layout.Override.HeaderAppearance.BackGradientStyle = GradientStyle.Vertical;
            layout.Override.HeaderAppearance.ForeColor = Color.White;
            layout.Override.HeaderAppearance.BorderColor = GridHeaderBlueDark;
            layout.Override.HeaderAppearance.FontData.Name = "Segoe UI";
            layout.Override.HeaderAppearance.FontData.SizeInPoints = 9F;
            layout.Override.HeaderAppearance.FontData.Bold = DefaultableBoolean.True;
            layout.Override.HeaderAppearance.TextHAlign = HAlign.Center;
            layout.AutoFitStyle = AutoFitStyle.ResizeAllColumns;

            gridReport.InitializeLayout += GridReport_InitializeLayout;
        }

        private void GridReport_InitializeLayout(object sender, InitializeLayoutEventArgs e)
        {
            if (e.Layout.Bands.Count == 0)
                return;

            var band = e.Layout.Bands[0];
            bool isItemMode = string.Equals(Convert.ToString(comboViewMode.Value), "ITEM", StringComparison.OrdinalIgnoreCase);

            if (isItemMode)
            {
                ConfigureCol(band, "ItemId", hidden: true);
                ConfigureCol(band, "Barcode", "Barcode", 110, HAlign.Left, foreColor: ControlTextColor, bold: true);
                ConfigureCol(band, "ItemName", "Item Name", 240, HAlign.Left);
                ConfigureCol(band, "Unit", "Unit", 70, HAlign.Center);
                ConfigureCol(band, "Qty", "Qty", 80, HAlign.Right, "N2");
                ConfigureCol(band, "AvgRate", "Avg Rate", 90, HAlign.Right, "₹ #,##0.00", AmountBlue);
                ConfigureCol(band, "Amount", "Sub Total", 105, HAlign.Right, "₹ #,##0.00", AmountBlue);
                ConfigureCol(band, "DiscountAmt", "Discount", 90, HAlign.Right, "₹ #,##0.00", TaxOrange);
                ConfigureCol(band, "TaxAmt", "Tax Amount", 90, HAlign.Right, "₹ #,##0.00", TaxOrange);
                ConfigureCol(band, "NetAmount", "Net Amount", 115, HAlign.Right, "₹ #,##0.00", NetGreen, bold: true);
                ConfigureCol(band, "Profit", "Profit", 100, HAlign.Right, "₹ #,##0.00", ProfitTeal, bold: true);
            }
            else
            {
                ConfigureCol(band, "BillNo", "Bill No", 85, HAlign.Center, foreColor: AmountBlue, bold: true);
                ConfigureCol(band, "BillDate", "Bill Date", 145, HAlign.Center, "dd-MM-yyyy hh:mm tt");
                ConfigureCol(band, "CustomerName", "Customer", 220, HAlign.Left);
                ConfigureCol(band, "PaymodeName", "Pay Mode", 95, HAlign.Center);
                ConfigureCol(band, "BlackItemCount", "Black Lines", 85, HAlign.Center, "N0");
                ConfigureCol(band, "BlackQty", "Black Qty", 85, HAlign.Right, "N2");
                ConfigureCol(band, "BlackTotal", "Black Total", 115, HAlign.Right, "₹ #,##0.00", NetGreen, bold: true);
                ConfigureCol(band, "NormalTotal", "Normal Total", 115, HAlign.Right, "₹ #,##0.00", AmountBlue);
                ConfigureCol(band, "GrandTotal", "Grand Total", 115, HAlign.Right, "₹ #,##0.00", ControlTextColor, bold: true);
                ConfigureCol(band, "Profit", "Profit", 100, HAlign.Right, "₹ #,##0.00", ProfitTeal, bold: true);

                if (e.Layout.Bands.Count > 1)
                {
                    var childBand = e.Layout.Bands[1];
                    childBand.Override.AllowRowFiltering = DefaultableBoolean.False;
                    childBand.Override.HeaderAppearance.BackColor = Color.FromArgb(120, 168, 222);
                    childBand.Override.HeaderAppearance.BackColor2 = Color.FromArgb(93, 145, 205);
                    childBand.Override.HeaderAppearance.BackGradientStyle = GradientStyle.Vertical;
                    childBand.Override.HeaderAppearance.ForeColor = Color.White;
                    childBand.Override.HeaderAppearance.FontData.Bold = DefaultableBoolean.True;
                    childBand.Override.RowAppearance.BackColor = Color.FromArgb(248, 252, 255);
                    childBand.Override.RowAlternateAppearance.BackColor = Color.FromArgb(238, 246, 255);

                    ConfigureCol(childBand, "BillNo", hidden: true);
                    ConfigureCol(childBand, "SlNo", "S.No", 55, HAlign.Center);
                    ConfigureCol(childBand, "Barcode", "Barcode", 105, HAlign.Left, foreColor: ControlTextColor, bold: true);
                    ConfigureCol(childBand, "ItemName", "Black Item Name", 240, HAlign.Left);
                    ConfigureCol(childBand, "Unit", "Unit", 70, HAlign.Center);
                    ConfigureCol(childBand, "Qty", "Qty", 75, HAlign.Right, "N2");
                    ConfigureCol(childBand, "Rate", "Rate", 85, HAlign.Right, "₹ #,##0.00", AmountBlue);
                    ConfigureCol(childBand, "Amount", "Sub Total", 95, HAlign.Right, "₹ #,##0.00", AmountBlue);
                    ConfigureCol(childBand, "DiscountAmt", "Discount", 85, HAlign.Right, "₹ #,##0.00", TaxOrange);
                    ConfigureCol(childBand, "TaxAmt", "Tax Amount", 85, HAlign.Right, "₹ #,##0.00", TaxOrange);
                    ConfigureCol(childBand, "NetAmount", "Net Amount", 105, HAlign.Right, "₹ #,##0.00", NetGreen, bold: true);
                    ConfigureCol(childBand, "Profit", "Profit", 90, HAlign.Right, "₹ #,##0.00", ProfitTeal, bold: true);
                }
            }
        }

        private static void ConfigureCol(
            UltraGridBand band,
            string key,
            string header = null,
            int width = 0,
            HAlign align = HAlign.Left,
            string format = null,
            Color? foreColor = null,
            bool bold = false,
            bool hidden = false)
        {
            if (!band.Columns.Exists(key))
                return;

            var col = band.Columns[key];
            col.Hidden = hidden;
            if (hidden) return;
            if (!string.IsNullOrEmpty(header)) col.Header.Caption = header;
            if (width > 0) col.Width = width;
            col.CellAppearance.TextHAlign = align;
            if (!string.IsNullOrEmpty(format)) col.Format = format;
            if (foreColor.HasValue) col.CellAppearance.ForeColor = foreColor.Value;
            if (bold) col.CellAppearance.FontData.Bold = DefaultableBoolean.True;
        }

        private void ComboPeriod_ValueChanged(object sender, EventArgs e)
        {
            string period = Convert.ToString(comboPeriod.Value);
            if (string.IsNullOrEmpty(period) || string.Equals(period, "Custom", StringComparison.OrdinalIgnoreCase))
                return;

            _isChangingDates = true;
            try
            {
                DateTime today = DateTime.Today;
                switch (period)
                {
                    case "Today":
                        dtFrom.Value = today;
                        dtTo.Value = today;
                        break;
                    case "This Week":
                        int diff = (7 + (today.DayOfWeek - DayOfWeek.Monday)) % 7;
                        dtFrom.Value = today.AddDays(-diff);
                        dtTo.Value = today;
                        break;
                    case "This Month":
                        dtFrom.Value = new DateTime(today.Year, today.Month, 1);
                        dtTo.Value = today;
                        break;
                    case "Last Month":
                        DateTime lm = today.AddMonths(-1);
                        dtFrom.Value = new DateTime(lm.Year, lm.Month, 1);
                        dtTo.Value = new DateTime(lm.Year, lm.Month, DateTime.DaysInMonth(lm.Year, lm.Month));
                        break;
                    case "This Quarter":
                        int qStartMonth = ((today.Month - 1) / 3) * 3 + 1;
                        dtFrom.Value = new DateTime(today.Year, qStartMonth, 1);
                        dtTo.Value = today;
                        break;
                    case "This Year":
                        dtFrom.Value = new DateTime(today.Year, 1, 1);
                        dtTo.Value = today;
                        break;
                }
            }
            finally
            {
                _isChangingDates = false;
            }
        }

        private void DtDate_ValueChanged(object sender, EventArgs e)
        {
            if (!_isChangingDates && comboPeriod != null)
            {
                comboPeriod.Value = "Custom";
            }
        }

        private void FrmBlackItemSalesReport_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.F5)
            {
                LoadReport();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Escape)
            {
                Close();
                e.Handled = true;
            }
        }

        private void FrmBlackItemSalesReport_Load(object sender, EventArgs e)
        {
            if (!SessionContext.IsAdmin)
            {
                MessageBox.Show("Access Denied: Only administrators can view the Black Item Sales Report.",
                    "Access Denied", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                Close();
                return;
            }

            LoadReport();
        }

        private void BtnReset_Click(object sender, EventArgs e)
        {
            txtSearch.Text = string.Empty;
            comboPeriod.Value = "This Month";
            comboViewMode.Value = "BILL";
            if (gridReport.DisplayLayout.Bands.Count > 0)
            {
                gridReport.DisplayLayout.Bands[0].ColumnFilters.ClearAllFilters();
            }
            LoadReport();
        }

        private void LoadReport()
        {
            if (!SessionContext.IsAdmin)
                return;

            try
            {
                Cursor = Cursors.WaitCursor;
                DateTime fromDate = dtFrom.Value is DateTime f ? f : DateTime.Today;
                DateTime toDate = dtTo.Value is DateTime t ? t : DateTime.Today;

                _lastResult = _repository.GetReport(
                    fromDate,
                    toDate,
                    SessionContext.BranchId,
                    SessionContext.CompanyId,
                    SessionContext.FinYearId,
                    txtSearch.Text);

                BindGrid();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading Black Item Sales Report:\n{ex.Message}",
                    "Report Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void BindGrid()
        {
            bool isItemMode = string.Equals(Convert.ToString(comboViewMode.Value), "ITEM", StringComparison.OrdinalIgnoreCase);

            if (isItemMode)
            {
                gridReport.DisplayLayout.ViewStyle = ViewStyle.SingleBand;
                gridReport.DataSource = _lastResult.Items;
            }
            else
            {
                gridReport.DisplayLayout.ViewStyle = ViewStyle.MultiBand;
                gridReport.DataSource = BuildBillDetailsDataSet();
                gridReport.Rows.CollapseAll(true);
            }

            decimal blackTotal = _lastResult.Items.Sum(x => x.NetAmount);
            decimal normalTotal = _lastResult.Bills.Sum(x => x.NormalTotal);
            decimal grandTotal = _lastResult.Bills.Sum(x => x.GrandTotal);
            decimal taxTotal = _lastResult.Items.Sum(x => x.TaxAmt);
            decimal profitTotal = _lastResult.Items.Sum(x => x.Profit);

            int count = isItemMode ? _lastResult.Items.Count : _lastResult.Bills.Count;
            lblFooterCount.Text = isItemMode ? $"  {count:N0} item(s)" : $"  {count:N0} bill(s)  (click + to view items)";
            lblFooterSummary.Text = isItemMode
                ? $"Tax: ₹{taxTotal:N2}     |     Black Total: ₹{blackTotal:N2}     |     Profit: ₹{profitTotal:N2}"
                : $"Black Total: ₹{blackTotal:N2}     |     Normal Total: ₹{normalTotal:N2}     |     Grand Total: ₹{grandTotal:N2}     |     Profit: ₹{profitTotal:N2}";
        }

        private DataSet BuildBillDetailsDataSet()
        {
            var ds = new DataSet("BlackItemSales");

            var billsTable = new DataTable("Bills");
            billsTable.Columns.Add("BillNo", typeof(long));
            billsTable.Columns.Add("BillDate", typeof(DateTime));
            billsTable.Columns.Add("CustomerName", typeof(string));
            billsTable.Columns.Add("PaymodeName", typeof(string));
            billsTable.Columns.Add("BlackItemCount", typeof(int));
            billsTable.Columns.Add("BlackQty", typeof(decimal));
            billsTable.Columns.Add("BlackTotal", typeof(decimal));
            billsTable.Columns.Add("NormalTotal", typeof(decimal));
            billsTable.Columns.Add("GrandTotal", typeof(decimal));
            billsTable.Columns.Add("Profit", typeof(decimal));

            foreach (var b in _lastResult.Bills)
            {
                billsTable.Rows.Add(b.BillNo, b.BillDate, b.CustomerName, b.PaymodeName,
                    b.BlackItemCount, b.BlackQty, b.BlackTotal, b.NormalTotal, b.GrandTotal, b.Profit);
            }

            var detailsTable = new DataTable("Details");
            detailsTable.Columns.Add("BillNo", typeof(long));
            detailsTable.Columns.Add("SlNo", typeof(int));
            detailsTable.Columns.Add("Barcode", typeof(string));
            detailsTable.Columns.Add("ItemName", typeof(string));
            detailsTable.Columns.Add("Unit", typeof(string));
            detailsTable.Columns.Add("Qty", typeof(decimal));
            detailsTable.Columns.Add("Rate", typeof(decimal));
            detailsTable.Columns.Add("Amount", typeof(decimal));
            detailsTable.Columns.Add("DiscountAmt", typeof(decimal));
            detailsTable.Columns.Add("TaxAmt", typeof(decimal));
            detailsTable.Columns.Add("NetAmount", typeof(decimal));
            detailsTable.Columns.Add("Profit", typeof(decimal));

            foreach (var d in _lastResult.BillDetails)
            {
                detailsTable.Rows.Add(d.BillNo, d.SlNo, d.Barcode, d.ItemName, d.Unit,
                    d.Qty, d.Rate, d.Amount, d.DiscountAmt, d.TaxAmt, d.NetAmount, d.Profit);
            }

            ds.Tables.Add(billsTable);
            ds.Tables.Add(detailsTable);
            ds.Relations.Add("BlackItems", billsTable.Columns["BillNo"], detailsTable.Columns["BillNo"], false);
            return ds;
        }

        private void BtnExport_Click(object sender, EventArgs e)
        {
            if (gridReport.Rows.Count == 0)
            {
                MessageBox.Show("No rows to export.", "Export Grid", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            bool isItemMode = string.Equals(Convert.ToString(comboViewMode.Value), "ITEM", StringComparison.OrdinalIgnoreCase);
            using (var sfd = new SaveFileDialog
            {
                Filter = "CSV Files (*.csv)|*.csv",
                FileName = $"BlackItemSales_{(isItemMode ? "ItemWise" : "BillWise")}_{DateTime.Now:yyyyMMdd_HHmm}.csv"
            })
            {
                if (sfd.ShowDialog(this) != DialogResult.OK)
                    return;

                var visibleCols = gridReport.DisplayLayout.Bands[0].Columns
                    .Cast<UltraGridColumn>()
                    .Where(c => !c.Hidden)
                    .OrderBy(c => c.Header.VisiblePosition)
                    .ToList();

                var sb = new StringBuilder();
                sb.AppendLine(string.Join(",", visibleCols.Select(c => EscapeCsv(c.Header.Caption))));

                foreach (UltraGridRow row in gridReport.Rows)
                {
                    var vals = visibleCols.Select(c => EscapeCsv(row.Cells[c.Key].Text ?? string.Empty));
                    sb.AppendLine(string.Join(",", vals));
                }

                File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.UTF8);
                MessageBox.Show("Exported successfully.", "Export Grid", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private static string EscapeCsv(string value)
        {
            if (value == null) return string.Empty;
            if (value.Contains(",") || value.Contains("\"") || value.Contains("\n"))
                return "\"" + value.Replace("\"", "\"\"") + "\"";
            return value;
        }
    }
}
