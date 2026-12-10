using ModelClass;
using ModelClass.Master;
using ModelClass.Report;
using Repository;
using Repository.ReportRepository;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace PosBranch_Win.Dashboard
{
    public partial class FrmExecutiveKpiDashboard : Form
    {
        private static readonly Color BgColor = Color.FromArgb(243, 247, 252);
        private static readonly Color CardBgColor = Color.White;
        private static readonly Color CardBorderColor = Color.FromArgb(215, 228, 242);
        private static readonly Color SectionHeaderColor = Color.FromArgb(15, 34, 64);
        private static readonly Color SectionSubColor = Color.FromArgb(85, 105, 135);

        private readonly ExecutiveKpiRepository _repository = new ExecutiveKpiRepository();
        private readonly Dropdowns _dropdowns = new Dropdowns();
        private readonly List<ComboItem> _groupOptions = new List<ComboItem>();
        private readonly List<ComboItem> _categoryOptions = new List<ComboItem>();
        private readonly Action<Form, string> _openFormInTab;
        private readonly CultureInfo _culture = new CultureInfo("en-IN");
        private ExecutiveKpiModel _model = new ExecutiveKpiModel();
        private BackgroundWorker _worker;

        private class ComboItem
        {
            public string Text { get; set; }
            public string Value { get; set; }
            public string ParentValue { get; set; }
        }

        public FrmExecutiveKpiDashboard() : this(null)
        {
        }

        public FrmExecutiveKpiDashboard(Action<Form, string> openFormInTab)
        {
            _openFormInTab = openFormInTab;
            InitializeComponent();
            InitializeBackgroundWorker();
            Load += FrmExecutiveKpiDashboard_Load;
            Resize += FrmExecutiveKpiDashboard_Resize;
        }

        private void InitializeBackgroundWorker()
        {
            _worker = new BackgroundWorker();
            _worker.DoWork += (s, e) =>
            {
                var args = (Tuple<DateTime, DateTime, int?, int?, string, string>)e.Argument;
                try
                {
                    var result = _repository.GetExecutiveKpiData(args.Item1, args.Item2, groupId: args.Item3, categoryId: args.Item4);
                    result.GroupId = args.Item3;
                    result.CategoryId = args.Item4;
                    result.GroupName = args.Item5;
                    result.CategoryName = args.Item6;
                    e.Result = result;
                }
                catch (Exception ex)
                {
                    e.Result = ex;
                }
            };
            _worker.RunWorkerCompleted += (s, e) =>
            {
                btnApply.Enabled = true;
                btnRefresh.Enabled = true;
                Cursor = Cursors.Default;
                if (e.Error != null)
                {
                    MessageBox.Show("Error loading dashboard data: " + e.Error.Message, "Executive Dashboard", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                else if (e.Result is Exception ex)
                {
                    MessageBox.Show("Error loading dashboard data: " + ex.Message, "Executive Dashboard", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                else if (e.Result is ExecutiveKpiModel data)
                {
                    _model = data;
                }
                PopulateDashboardData();
            };
        }

        private void FrmExecutiveKpiDashboard_Load(object sender, EventArgs e)
        {
            InitGroupAndCategoryCombos();
            InitPeriodCombo();
            SetDefaultDates();
            btnDailyMovement.Click += (s, ev) => DrillDown("DailyMovement");
            LoadDashboardData();
        }

        private void FrmExecutiveKpiDashboard_Resize(object sender, EventArgs e)
        {
            if (_model != null)
            {
                PopulateDashboardData();
            }
        }

        private void InitGroupAndCategoryCombos()
        {
            BindGroupCombo();
            BindCategoryCombo();

            comboGroup.ValueChanged += (s, e) =>
            {
                ApplyCategoryOptions();
            };
        }

        private void BindGroupCombo()
        {
            _groupOptions.Clear();
            _groupOptions.Add(new ComboItem { Text = "ALL", Value = "ALL" });

            try
            {
                GroupDDlGrid groups = _dropdowns.getGroupDDl();
                if (groups != null && groups.List != null)
                {
                    foreach (GroupDDL item in groups.List)
                    {
                        _groupOptions.Add(new ComboItem
                        {
                            Text = item.GroupName ?? string.Empty,
                            Value = item.Id.ToString()
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading groups: {ex.Message}");
            }

            BindCombo(comboGroup, _groupOptions, "ALL");
        }

        private void BindCategoryCombo()
        {
            _categoryOptions.Clear();
            _categoryOptions.Add(new ComboItem { Text = "ALL", Value = "ALL", ParentValue = "ALL" });

            try
            {
                CategoryDDlGrid categories = _dropdowns.getCategoryDDl(string.Empty);
                if (categories != null && categories.List != null)
                {
                    foreach (CategoryDDL item in categories.List)
                    {
                        _categoryOptions.Add(new ComboItem
                        {
                            Text = item.CategoryName ?? string.Empty,
                            Value = item.Id.ToString(),
                            ParentValue = item.GroupId > 0 ? item.GroupId.ToString() : "ALL"
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading categories: {ex.Message}");
            }

            ApplyCategoryOptions();
        }

        private void ApplyCategoryOptions()
        {
            string selectedGroup = GetSelectedValue(comboGroup);

            List<ComboItem> items = _categoryOptions
                .Where(x => x.Value == "ALL" || string.Equals(selectedGroup, "ALL", StringComparison.OrdinalIgnoreCase) || x.ParentValue == selectedGroup)
                .ToList();

            string existingValue = GetSelectedValue(comboCategory);
            string selectedValue = items.Any(x => x.Value == existingValue) ? existingValue : "ALL";
            BindCombo(comboCategory, items, selectedValue);
        }

        private void BindCombo(Infragistics.Win.UltraWinEditors.UltraComboEditor combo, List<ComboItem> items, string selectedValue)
        {
            combo.Items.Clear();
            foreach (ComboItem item in items)
            {
                combo.Items.Add(item.Value, item.Text);
            }
            combo.Value = selectedValue;
        }

        private string GetSelectedValue(Infragistics.Win.UltraWinEditors.UltraComboEditor combo)
        {
            return combo.Value == null ? "ALL" : combo.Value.ToString();
        }

        private int? ToNullableInt(string value)
        {
            if (string.IsNullOrWhiteSpace(value) || string.Equals(value, "ALL", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }
            int parsed;
            return int.TryParse(value, out parsed) ? (int?)parsed : null;
        }

        private void InitPeriodCombo()
        {
            comboPeriod.Items.Clear();
            comboPeriod.Items.Add("All", "All");
            comboPeriod.Items.Add("Today", "Today");
            comboPeriod.Items.Add("This Week", "This Week");
            comboPeriod.Items.Add("This Month", "This Month");
            comboPeriod.Items.Add("This Quarter", "This Quarter");
            comboPeriod.Items.Add("This Year", "This Year");
            comboPeriod.Items.Add("Custom", "Custom");
            comboPeriod.SelectedIndex = 0; // Default: All

            comboPeriod.ValueChanged += (s, e) =>
            {
                string sel = comboPeriod.Text;
                DateTime now = DateTime.Today;

                if (sel == "All")
                {
                    dtFrom.Enabled = false;
                    dtTo.Enabled = false;
                    dtFrom.Value = new DateTime(1990, 1, 1);
                    dtTo.Value = now;
                    return;
                }

                dtFrom.Enabled = true;
                dtTo.Enabled = true;

                switch (sel)
                {
                    case "Today":
                        dtFrom.Value = now;
                        dtTo.Value = now;
                        break;
                    case "This Week":
                        dtFrom.Value = now.AddDays(-(int)now.DayOfWeek);
                        dtTo.Value = now;
                        break;
                    case "This Month":
                        dtFrom.Value = new DateTime(now.Year, now.Month, 1);
                        dtTo.Value = now;
                        break;
                    case "This Quarter":
                        int qMonth = ((now.Month - 1) / 3) * 3 + 1;
                        dtFrom.Value = new DateTime(now.Year, qMonth, 1);
                        dtTo.Value = now;
                        break;
                    case "This Year":
                        dtFrom.Value = new DateTime(now.Year, 1, 1);
                        dtTo.Value = now;
                        break;
                }
            };

            btnApply.Click += (s, e) => LoadDashboardData();
            btnRefresh.Click += (s, e) => LoadDashboardData();
            btnPrint.Click += (s, e) => ExportExecutiveSummary();
        }

        private void SetDefaultDates()
        {
            DateTime now = DateTime.Today;
            dtFrom.Enabled = false;
            dtTo.Enabled = false;
            dtFrom.Value = new DateTime(1990, 1, 1);
            dtTo.Value = now;
        }

        private void LoadDashboardData()
        {
            btnApply.Enabled = false;
            btnRefresh.Enabled = false;
            Cursor = Cursors.WaitCursor;

            DateTime from;
            DateTime to;

            if (comboPeriod.Text == "All")
            {
                from = new DateTime(1990, 1, 1);
                to = DateTime.Today;
            }
            else
            {
                from = dtFrom.Value != null ? Convert.ToDateTime(dtFrom.Value).Date : new DateTime(1990, 1, 1);
                to = dtTo.Value != null ? Convert.ToDateTime(dtTo.Value).Date : DateTime.Today;
            }

            if (to < from)
            {
                DateTime swap = from;
                from = to;
                to = swap;
            }

            int? groupId = ToNullableInt(GetSelectedValue(comboGroup));
            int? categoryId = ToNullableInt(GetSelectedValue(comboCategory));
            string groupName = comboGroup.SelectedItem != null && GetSelectedValue(comboGroup) != "ALL" ? comboGroup.SelectedItem.DisplayText : "";
            string categoryName = comboCategory.SelectedItem != null && GetSelectedValue(comboCategory) != "ALL" ? comboCategory.SelectedItem.DisplayText : "";

            var requestArgs = Tuple.Create(from, to, groupId, categoryId, groupName, categoryName);

            if (_worker != null && !_worker.IsBusy)
            {
                _worker.RunWorkerAsync(requestArgs);
            }
            else
            {
                try
                {
                    _model = _repository.GetExecutiveKpiData(from, to, groupId: groupId, categoryId: categoryId);
                    _model.GroupId = groupId;
                    _model.CategoryId = categoryId;
                    _model.GroupName = groupName;
                    _model.CategoryName = categoryName;
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error loading dashboard data: " + ex.Message, "Executive Dashboard", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                btnApply.Enabled = true;
                btnRefresh.Enabled = true;
                Cursor = Cursors.Default;
                PopulateDashboardData();
            }
        }

        private ToolTip _toolTip = new ToolTip
        {
            AutoPopDelay = 8000,
            InitialDelay = 300,
            ReshowDelay = 100,
            ShowAlways = true
        };

        private void PopulateDashboardData()
        {
            pnlScrollableContent.SuspendLayout();
            pnlScrollableContent.Controls.Clear();

            int leftMargin = 16;
            int containerWidth = Math.Max(960, pnlScrollableContent.ClientSize.Width - (leftMargin * 2));
            int currentY = 8;

            if (lblDashboardSubtitle != null)
            {
                lblDashboardSubtitle.Text = "44 Key Business Metrics, EOD Reconciliation & Performance Matrix";
            }

            // ═══════════════════════════════════════════════════════════════════
            // ALL 43 METRICS IN EXACT NUMERICAL ORDER (1 to 43)
            // ═══════════════════════════════════════════════════════════════════
            var allCards = new List<Control>
            {
                // 1. Total Stock Value
                CreateKpiCard("1. Total Stock Value", "Total warehouse stock valued at purchase cost", FormatCurr(_model.TotalStockCostValue), $"Items: {_model.TotalStockItemCount:N0} | Units: {_model.TotalStockQuantity:N0}", Color.FromArgb(41, 128, 185), () => DrillDown("TotalStockValue")),
                
                // 2. Stock Profit Potential
                CreateKpiCard("2. Stock Potential Profit", "Estimated gross profit on 100% stock liquidation", FormatCurr(_model.StockProfitPotential), $"Retail: {FormatCurr(_model.TotalStockRetailValue)}", Color.FromArgb(39, 174, 96), () => DrillDown("StockValuation")),
                
                // 3. Non-Moving / Dead Stock Value
                CreateKpiCard("3. Dead Stock (>90d)", "Capital locked in stock with no sales in last 90 days", FormatCurr(_model.DeadStockValue), $"{_model.DeadStockItemCount:N0} Inactive Items", Color.FromArgb(211, 84, 0), () => DrillDown("StockValuationDead")),

                // 4. Negative Stock Impact
                CreateKpiCard("4. Neg. Stock Impact", "Estimated financial distortion due to negative stock at cost", FormatCurr(_model.NegativeStockImpactValue), "Cost of Negative Items", Color.FromArgb(231, 76, 60), () => DrillDown("StockValuationNegative")),
                
                // 5. Negative Stock Items
                CreateKpiCard("5. Neg. Stock Items", "Products currently running in negative inventory balance", $"{_model.NegativeStockItemCount} Items", $"Negative Qty: {_model.NegativeStockTotalQty:N0}", Color.FromArgb(192, 57, 43), () => DrillDown("StockValuationNegative")),
                
                // 6. Loss Stock (Stock OUT Adjustments)
                CreateKpiCard("6. Loss Stock (Out)", "Total stock written off or reduced (Stock OUT adjustments)", FormatCurr(_model.LossStockValue), $"Items: {_model.LossStockItemCount:N0} | Qty: {_model.LossStockQty:N2}", Color.FromArgb(192, 57, 43), () => DrillDown("StockAdjustment")),

                // 7. Extra Stock (Stock IN Adjustments)
                CreateKpiCard("7. Extra Stock (In)", "Total surplus stock found and added (Stock IN adjustments)", FormatCurr(_model.ExtraStockValue), $"Items: {_model.ExtraStockItemCount:N0} | Qty: {_model.ExtraStockQty:N2}", Color.FromArgb(22, 160, 133), () => DrillDown("StockAdjustment")),
                
                // 8. Net Stock Adjustment
                CreateKpiCard("8. Stock Adj. Balance", "Net variance between stock additions and write-offs", FormatCurr(_model.NetStockAdjustmentValue), _model.NetStockAdjustmentValue >= 0 ? "Surplus Net Balance" : "Shortage Variance", _model.NetStockAdjustmentValue >= 0 ? Color.FromArgb(22, 160, 133) : Color.FromArgb(192, 57, 43), () => DrillDown("StockAdjustment")),
                
                // 9. Excess Stock Alert
                CreateKpiCard("9. Excess Stock Alert", "Products exceeding maximum inventory threshold", $"{_model.ExcessStockAlertCount} Items", "Over Maximum Limit", Color.FromArgb(243, 156, 18), () => DrillDown("StockValuationExcess")),
                
                // 10. Low Stock Alert
                CreateKpiCard("10. Low Stock Alert", "Products below minimum critical inventory threshold", $"{_model.LowStockAlertCount} Items", "Below Minimum Limit", Color.FromArgb(230, 126, 34), () => DrillDown("LowStockAlert")),
                
                // 11. Reorder Alert
                CreateKpiCard("11. Reorder Alert", "Products at or below reorder level requiring purchase", $"{_model.ReorderAlertCount} Items", "Reorder Recommended", Color.FromArgb(192, 57, 43), () => DrillDown("SmartReorder")),

                // 12. Total Sales Revenue
                CreateKpiCard("12. Sales Turnover", "Total net billing revenue for the selected date period", FormatCurr(_model.TotalSalesRevenue), $"{_model.TotalSalesBillCount:N0} Invoices Billed", Color.FromArgb(30, 136, 229), () => DrillDown("SalesDetailsReport")),

                // 13. Cost of Goods Sold (COGS)
                CreateKpiCard("13. Cost of Goods (COGS)", "Total purchase cost of merchandise sold during the period", FormatCurr(_model.CostOfGoodsSold), "Cost of Sold Items", Color.FromArgb(100, 116, 139), () => DrillDown("SalesProfit")),

                // 14. Sales Return (Customer Returns)
                CreateKpiCard("14. Sales Return (Cust)", "Goods returned and credit notes issued to customers", FormatCurr(_model.TotalSalesReturn), $"{_model.TotalSalesReturnCount} Return Vouchers", Color.FromArgb(231, 76, 60), () => DrillDown("DatewiseSalesReturnReport")),

                // 15. Total Purchases (Inward Stock)
                CreateKpiCard("15. Total Purchases", "Total inward purchases billed from vendors and suppliers", FormatCurr(_model.TotalPurchases), $"{_model.TotalPurchasesBillCount:N0} Purchase Bills", Color.FromArgb(41, 128, 185), () => DrillDown("PurchaseDetailsReport")),

                // 16. Purchase Return (Vendor Returns)
                CreateKpiCard("16. Purchase Return", "Goods returned back to suppliers and debit notes issued", FormatCurr(_model.TotalPurchaseReturn), $"{_model.TotalPurchaseReturnCount} Debit Vouchers", Color.FromArgb(230, 126, 34), () => DrillDown("PurchaseReturnReport")),

                // 17. Holded Items / Bills
                CreateKpiCard("17. Hold Items / Bills", "Suspended sales bills and hold items pending counter checkout", FormatCurr(_model.HoldBillsValue), $"{_model.HoldBillsCount} Bills | {_model.HoldItemsCount:N0} Items", Color.FromArgb(230, 126, 34), () => DrillDown("HoldBills")),

                // 18. Gross Profit & Margin %
                CreateKpiCard("18. Gross Margin %", "Gross earnings on sold goods (Sales Revenue - Cost of Sales)", FormatCurr(_model.GrossProfit), $"Gross Margin: {_model.GrossProfitMarginPercent:N1}%", Color.FromArgb(39, 174, 96), () => DrillDown("SalesProfit")),

                // 19. Total Business Expenses
                CreateKpiCard("19. Business Expenses", "Combined operational overheads, utilities, and running costs", FormatCurr(_model.TotalBusinessExpenses), $"Dir: {FormatCurr(_model.DirectExpenses)} | Indir: {FormatCurr(_model.IndirectExpenses)}", Color.FromArgb(192, 57, 43), () => DrillDown("BusinessExpenses")),

                // 20. Actual Net Profit
                CreateKpiCard("20. Actual Net Profit", "Bottom-line net earnings after deducting cost of sales and expenses", FormatCurr(_model.ActualNetProfit), $"Margin: {_model.OperatingProfitMarginPercent:N2}%", _model.ActualNetProfit >= 0 ? Color.FromArgb(39, 174, 96) : Color.FromArgb(192, 57, 43), () => DrillDown("SalesProfit")),

                // 21. Operating Profit Margin %
                CreateKpiCard("21. Profit Margin %", "Ratio of net profit generated from sales turnover", $"{_model.OperatingProfitMarginPercent:N2}%", "Net Profit / Sales", _model.OperatingProfitMarginPercent >= 0 ? Color.FromArgb(22, 160, 133) : Color.FromArgb(192, 57, 43), () => DrillDown("SalesProfit")),

                // 22. GST / Net Tax Liability
                CreateKpiCard("22. GST Tax Liability", "Net government GST liability (Output GST - Input GST credit)", FormatCurr(_model.NetTaxLiability), $"Out: {FormatCurr(_model.OutputGstAmount)} | In: {FormatCurr(_model.InputGstAmount)}", Color.FromArgb(52, 73, 94), () => DrillDown("GovtGSTReturnReport")),

                // 23. Cash in Hand
                CreateKpiCard("23. Cash in Hand", "Total liquid cash in cash drawers, counter tills, and main safe", FormatCurr(_model.CashInHand), "Available Counter Cash", Color.FromArgb(46, 204, 113), () => DrillDown("CashBankBook")),
                
                // 24. Bank Balance
                CreateKpiCard("24. Bank Balance", "Total combined active bank account balances", FormatCurr(_model.BankBalance), "Commercial Accounts", Color.FromArgb(52, 152, 219), () => DrillDown("BankStatement")),
                
                // 25. Vendor Outstanding
                CreateKpiCard("25. Vendor Outstanding", "Total outstanding liabilities owed to vendors and suppliers", FormatCurr(_model.SupplierPayables), $"{_model.SupplierPayablesCount} Pending Bills", Color.FromArgb(231, 76, 60), () => DrillDown("VendorOutstanding")),
                
                // 26. Customer Outstanding
                CreateKpiCard("26. Cust. Outstanding", "Total outstanding dues to collect from customers", FormatCurr(_model.CustomerReceivables), $"{_model.CustomerReceivablesCount} Unpaid Invoices", Color.FromArgb(241, 196, 15), () => DrillDown("CustomerOutstanding")),

                // 27. Delayed Customer Receivables (>30D)
                CreateKpiCard("27. Delayed Cust >30d", "Overdue customer receivables past 30 days credit period", FormatCurr(_model.DelayedCustomerReceivables30Days), $"{_model.DelayedCustomerCount30Days} High-Risk Bills", Color.FromArgb(231, 76, 60), () => DrillDown("CustomerOutstanding")),
                
                // 28. Delayed Supplier Payables (>30D)
                CreateKpiCard("28. Delayed Supp >30d", "Overdue purchase invoices past 30 days credit period", FormatCurr(_model.DelayedSupplierPayables30Days), $"{_model.DelayedSupplierCount30Days} Overdue Bills", Color.FromArgb(230, 126, 34), () => DrillDown("VendorOutstanding")),

                // 29. Net Business Asset (NBA)
                CreateKpiCard("29. Net Asset (NBA)", "True net worth of the business (Total Assets minus Liabilities)", FormatCurr(_model.NetBusinessAsset), $"Assets: {FormatCurr(_model.TotalAssets)} | Liab: {FormatCurr(_model.TotalLiabilities)}", Color.FromArgb(16, 85, 154), () => DrillDown("BalanceSheet")),

                // 30. Owner Drawings
                CreateKpiCard("30. Owner Drawings", "Capital withdrawals and personal drawings taken by proprietors", FormatCurr(_model.OwnerDrawings), "Capital Withdrawals", Color.FromArgb(155, 89, 182), () => DrillDown("DayBook")),

                // 31. Customer Bad Debts
                CreateKpiCard("31. Cust. Bad Debts", "Uncollectible customer credit balances written off", FormatCurr(_model.CustomerBadDebts), "Credit Loss Written Off", Color.FromArgb(149, 165, 166), () => DrillDown("CustomerOutstanding")),
                
                // 32. Supplier Write-Offs
                CreateKpiCard("32. Supp. Write-Offs", "Vendor invoice write-offs and negotiated settlement discounts", FormatCurr(_model.SupplierWriteOffs), "Discounts Settled", Color.FromArgb(127, 140, 141), () => DrillDown("VendorOutstanding")),

                // 33. Supplier Advance / Overpayment
                CreateKpiCard("33. Supp. Advance", "Advance payments and debit balances with vendors", FormatCurr(_model.SupplierAdvanceBalance), "Advance Payments / Debit", Color.FromArgb(52, 73, 94), () => DrillDown("VendorPaymentReport")),
                
                // 34. Customer Advance / Deposits
                CreateKpiCard("34. Cust. Advance", "Customer advance payments and credit deposits received", FormatCurr(_model.CustomerAdvanceBalance), "Deposits / Credit", Color.FromArgb(127, 140, 141), () => DrillDown("CustomerReceiptReport")),

                // 35. Deletion & Cancellation Logs
                CreateKpiCard("35. Deletion Logs", "Track of deleted sales bills, purchase bills, and account vouchers", $"{_model.DeletionCount} Events", "Deleted Documents", Color.FromArgb(192, 57, 43), () => DrillDown("AuditDeletions")),
                
                // 36. Price Change Modifications
                CreateKpiCard("36. Price Change Logs", "Track of item selling and cost price edits in Item Master", $"{_model.PriceChangeCount} Events", "Item Master Edits", Color.FromArgb(41, 128, 185), () => DrillDown("AuditPriceChanges")),
                
                // 37. Physical Stock Discrepancy Logs
                CreateKpiCard("37. Stock Adjustment", "Track of physical stock count reconciliations and adjustments", $"{_model.StockAdjustmentCount} Adjustments", "Stock Adjustment Report", Color.FromArgb(142, 68, 173), () => DrillDown("StockAdjustment")),

                // 38. Manual Party Balance
                CreateKpiCard("38. Manual Balance", "Total outstanding manual party balances (Customers & Vendors)", FormatCurr(_model.TotalManualBalance), $"Cust: {FormatCurr(_model.ManualCustomerBalance)} | Supp: {FormatCurr(_model.ManualVendorBalance)}", Color.FromArgb(123, 31, 162), () => DrillDown("ManualPartyBalanceReport")),

                // 39. Cash In / Cash Out Flow
                CreateKpiCard("39. Cash In / Out", "Total cash movement: Money In vs Money Out", FormatCurr(_model.NetCashFlow), $"In: {FormatCurr(_model.TotalCashIn)} | Out: {FormatCurr(_model.TotalCashOut)}", _model.NetCashFlow >= 0 ? Color.FromArgb(46, 125, 50) : Color.FromArgb(198, 40, 40), () => DrillDown("CashInOutReport")),

                // 40. Daily Tender Split (Cash vs Bank/UPI Sales & Reconciliation)
                CreateKpiCard("40. Cash vs Bank Sales", "Daily sales tender breakup: Cash vs Bank/UPI/Card with day-end reconciliation", 
                    FormatCurr((_model.DailyCashSales + _model.DailyBankSales + _model.DailyCreditSales) > 0 ? (_model.DailyCashSales + _model.DailyBankSales + _model.DailyCreditSales) : _model.TotalSalesRevenue), 
                    _model.DailyCreditSales > 0 
                        ? $"Cash: {FormatCurr(_model.DailyCashSales)} | Bank: {FormatCurr(_model.DailyBankSales)} | Cr: {FormatCurr(_model.DailyCreditSales)}" 
                        : $"Cash: {FormatCurr(_model.DailyCashSales)} | Bank: {FormatCurr(_model.DailyBankSales)}", 
                    Color.FromArgb(13, 148, 136), () => DrillDown("CounterReport")),

                // 41. Counter Cash Shortage / Excess Tracker (Discrepancy Audit)
                CreateKpiCard("41. Shortage / Excess", "Counter cash discrepancy: Counted vs System Expected cash (Shift/Day Close)",
                    _model.NetCashDifference == 0 
                        ? "₹ 0.00 (Balanced)" 
                        : (_model.NetCashDifference < 0 
                            ? $"- {FormatCurr(Math.Abs(_model.NetCashDifference))} (Shortage)" 
                            : $"+ {FormatCurr(_model.NetCashDifference)} (Excess)"),
                    _model.NetCashDifference < 0 
                        ? $"Shortage: {FormatCurr(Math.Abs(_model.TotalShortageAmount))} ({_model.ShortageShiftCount} Shifts)" 
                        : (_model.NetCashDifference > 0 
                            ? $"Excess: {FormatCurr(_model.TotalExcessAmount)} ({_model.ExcessShiftCount} Shifts)" 
                            : (_model.TotalShiftClosingCount > 0 ? $"All {_model.TotalShiftClosingCount} Shifts Balanced" : "0 Discrepancy (Reconciled)")),
                    _model.NetCashDifference < 0 ? Color.FromArgb(220, 38, 38) : (_model.NetCashDifference > 0 ? Color.FromArgb(37, 99, 235) : Color.FromArgb(22, 163, 74)),
                    () => DrillDown("ShiftReconciliation")),

                // 42. Date-wise Reports Hub
                CreateKpiCard("42. Date-wise", "Consolidated multi-dimensional date-wise activity reports (Sales, Purchase, Stock, Profit, Expense, Payments)",
                    "8 Reports", "Date Matrix Hub ➔", Color.FromArgb(2, 132, 199),
                    () => DrillDown("DateWiseReports")),

                // 43. Daily Financial Movement & Asset Progression
                CreateKpiCard("43. Daily Fin Movement", "Daily 12 AM closing valuations for Cash, Bank, Debtors, Stock, Creditors & Net Store Worth",
                    FormatCurr(_model.TotalAssets),
                    $"Liab: {FormatCurr(_model.TotalLiabilities)}",
                    Color.FromArgb(14, 47, 108),
                    () => DrillDown("DailyMovement")),

                // 44. All Transactions Summary
                CreateKpiCard("44. All Transactions", "Consolidated one-page summary of Sales, Returns, Purchases, Stock Adjustments, Receipts, Payments & Journals",
                    "10 Types",
                    "All Transactions ➔",
                    Color.FromArgb(15, 118, 110),
                    () => DrillDown("AllTransactions"))
            };

            // Display in clean full-width responsive grid:
            // 9 columns on standard screens, 6 columns on smaller screens
            int columns = containerWidth >= 1050 ? 9 : (containerWidth >= 750 ? 6 : 4);
            int totalRows = (int)Math.Ceiling(allCards.Count / (double)columns);

            int clientH = pnlScrollableContent.ClientSize.Height;
            int gap = 6;

            // Compute compact height for Growth Performance Matrix based on number of rows
            int matrixRows = (_model.MonthlyGrowthMatrix != null && _model.MonthlyGrowthMatrix.Count > 0) ? _model.MonthlyGrowthMatrix.Count : 1;
            int tableHeight = 24 + (matrixRows * 22) + 2; // header (24) + each row (22) + border
            int matrixTotalBlockHeight = 18 + 3 + tableHeight + 8; // header + spacing + table + bottom margin

            // Calculate card height to fill the screen down to the bottom matrix
            int availableForCards = clientH - currentY - matrixTotalBlockHeight - 8;
            int targetCardH = (int)Math.Floor((availableForCards - ((totalRows - 1) * gap)) / (double)totalRows);
            int cardHeight = Math.Max(56, Math.Min(125, targetCardH));

            var cardsGrid = CreateCardGridPanel(allCards, containerWidth, cardHeight, gap, columns);
            cardsGrid.Location = new Point(leftMargin, currentY);
            pnlScrollableContent.Controls.Add(cardsGrid);
            currentY += cardsGrid.Height + 8;

            // ═══════════════════════════════════════════════════════════════════
            // 38. GROWTH PERFORMANCE MATRIX
            // ═══════════════════════════════════════════════════════════════════
            var headerGrowth = CreateSectionHeader("Growth Performance Matrix", 0, containerWidth);
            headerGrowth.Location = new Point(leftMargin, currentY);
            pnlScrollableContent.Controls.Add(headerGrowth);
            currentY += headerGrowth.Height + 3;

            var dgvGrowth = CreateGrowthMatrixGrid(containerWidth, tableHeight);
            dgvGrowth.Location = new Point(leftMargin, currentY);
            pnlScrollableContent.Controls.Add(dgvGrowth);
            currentY += dgvGrowth.Height + 8;

            pnlScrollableContent.ResumeLayout(true);
        }

        private Panel CreateSectionHeader(string title, int kpiCount, int width)
        {
            var pnl = new Panel
            {
                Size = new Size(width, 18),
                BackColor = Color.Transparent,
                Margin = new Padding(0)
            };

            var lblTitle = new Label
            {
                Text = title,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                ForeColor = SectionHeaderColor,
                Location = new Point(0, 0),
                AutoSize = true
            };
            pnl.Controls.Add(lblTitle);

            pnl.Paint += (s, e) =>
            {
                int titleRight = lblTitle.Right + 8;
                if (titleRight < width)
                {
                    using (var pen = new Pen(Color.FromArgb(215, 228, 242), 1))
                    {
                        e.Graphics.DrawLine(pen, titleRight, 9, width - 4, 9);
                    }
                }
            };

            return pnl;
        }

        private Panel CreateCardGridPanel(List<Control> cards, int containerWidth, int cardHeight, int gap = 6, int columns = 9)
        {
            int totalRows = (int)Math.Ceiling(cards.Count / (double)columns);
            int totalHeight = totalRows * cardHeight + (totalRows - 1) * gap;

            var pnl = new Panel
            {
                Size = new Size(containerWidth, totalHeight),
                BackColor = Color.Transparent,
                Margin = new Padding(0)
            };

            int cardWidth = (containerWidth - ((columns - 1) * gap)) / columns;
            for (int i = 0; i < cards.Count; i++)
            {
                int row = i / columns;
                int col = i % columns;
                int x = col * (cardWidth + gap);
                int y = row * (cardHeight + gap);

                cards[i].Location = new Point(x, y);
                cards[i].Size = new Size(cardWidth, cardHeight);
                pnl.Controls.Add(cards[i]);
            }

            return pnl;
        }

        private Panel CreateKpiCard(string title, string description, string mainValue, string footerInfo, Color accentColor, Action onClick)
        {
            var card = new Panel
            {
                Size = new Size(160, 60),
                BackColor = CardBgColor,
                Cursor = Cursors.Hand,
                Margin = new Padding(0)
            };

            var topBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 3,
                BackColor = accentColor
            };
            card.Controls.Add(topBar);

            var lblTitle = new Label
            {
                Text = title,
                Font = new Font("Segoe UI Semibold", 7.2F, FontStyle.Bold),
                ForeColor = Color.FromArgb(60, 75, 95),
                Location = new Point(4, 4),
                Size = new Size(152, 15),
                AutoEllipsis = true,
                BackColor = Color.Transparent,
                UseCompatibleTextRendering = true
            };
            card.Controls.Add(lblTitle);

            bool isValNegative = mainValue.Trim().StartsWith("-") 
                              || mainValue.Contains("-₹") 
                              || (mainValue.EndsWith("%") && mainValue.StartsWith("-"));

            Color valueColor = isValNegative ? Color.FromArgb(192, 57, 43) : Color.FromArgb(12, 30, 58);
            Color barColor = isValNegative ? Color.FromArgb(192, 57, 43) : accentColor;
            topBar.BackColor = barColor;

            var lblValue = new Label
            {
                Text = mainValue,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = valueColor,
                Location = new Point(4, 20),
                Size = new Size(152, 22),
                AutoEllipsis = true,
                BackColor = Color.Transparent,
                UseCompatibleTextRendering = true
            };
            card.Controls.Add(lblValue);

            bool isFooterNegative = !string.IsNullOrEmpty(footerInfo) && (footerInfo.Contains("Negative Qty: -") || footerInfo.Contains("Shortage") || footerInfo.Contains("-"));
            Color footerColor = isFooterNegative ? Color.FromArgb(192, 57, 43) : Color.FromArgb(110, 125, 145);

            var lblFooter = new Label
            {
                Text = footerInfo,
                Font = new Font("Segoe UI", 6.8F, isFooterNegative ? FontStyle.Bold : FontStyle.Regular),
                ForeColor = footerColor,
                Location = new Point(4, 42),
                Size = new Size(152, 14),
                AutoEllipsis = true,
                BackColor = Color.Transparent,
                UseCompatibleTextRendering = true
            };
            card.Controls.Add(lblFooter);

            Action adjustCardLayout = () =>
            {
                int w = card.ClientSize.Width;
                int h = card.ClientSize.Height;
                int availW = Math.Max(10, w - 8);

                // Auto-scale title font size so full text always fits without ellipsis
                float titleFontSize = (h >= 75 && w >= 135) ? 8.0F : (w >= 120 ? 7.4F : 6.9F);
                while (titleFontSize > 5.5F)
                {
                    using (var testFont = new Font("Segoe UI Semibold", titleFontSize, FontStyle.Bold))
                    {
                        var sz = TextRenderer.MeasureText(title, testFont, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
                        if (sz.Width <= availW)
                        {
                            break;
                        }
                    }
                    titleFontSize -= 0.25F;
                }

                lblTitle.Location = new Point(4, 4);
                lblTitle.Font = new Font("Segoe UI Semibold", Math.Max(5.5F, titleFontSize), FontStyle.Bold);
                lblTitle.Size = new Size(availW, h >= 75 ? 17 : 15);

                if (h >= 85)
                {
                    lblValue.Font = new Font("Segoe UI", 12.0F, FontStyle.Bold);
                    lblValue.Location = new Point(4, 24);
                    lblValue.Size = new Size(availW, 26);

                    lblFooter.Font = new Font("Segoe UI", 7.2F, FontStyle.Regular);
                    lblFooter.Location = new Point(4, h - 20);
                    lblFooter.Size = new Size(availW, 16);
                }
                else if (h >= 70)
                {
                    lblValue.Font = new Font("Segoe UI", 11.0F, FontStyle.Bold);
                    lblValue.Location = new Point(4, 22);
                    lblValue.Size = new Size(availW, 23);

                    lblFooter.Font = new Font("Segoe UI", 6.8F, FontStyle.Regular);
                    lblFooter.Location = new Point(4, h - 18);
                    lblFooter.Size = new Size(availW, 15);
                }
                else if (h >= 58)
                {
                    lblValue.Font = new Font("Segoe UI", 10.0F, FontStyle.Bold);
                    lblValue.Location = new Point(4, 19);
                    lblValue.Size = new Size(availW, 21);

                    lblFooter.Font = new Font("Segoe UI", 6.5F, FontStyle.Regular);
                    lblFooter.Location = new Point(4, h - 16);
                    lblFooter.Size = new Size(availW, 14);
                }
                else
                {
                    lblValue.Font = new Font("Segoe UI", 8.8F, FontStyle.Bold);
                    lblValue.Location = new Point(4, 17);
                    lblValue.Size = new Size(availW, 18);

                    lblFooter.Font = new Font("Segoe UI", 6.2F, FontStyle.Regular);
                    lblFooter.Location = new Point(4, 34);
                    lblFooter.Size = new Size(availW, 13);
                }
            };

            card.Resize += (s, e) => adjustCardLayout();
            adjustCardLayout();

            card.Paint += (s, e) =>
            {
                using (var pen = new Pen(CardBorderColor, 1))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
                }
            };

            if (!string.IsNullOrEmpty(description))
            {
                string fullTip = $"{title}\n{description}\nValue: {mainValue}\n{footerInfo}";
                _toolTip.SetToolTip(card, fullTip);
                _toolTip.SetToolTip(lblTitle, fullTip);
                _toolTip.SetToolTip(lblValue, fullTip);
                _toolTip.SetToolTip(lblFooter, fullTip);
            }

            card.MouseEnter += (s, e) => card.BackColor = Color.FromArgb(242, 248, 255);
            card.MouseLeave += (s, e) => card.BackColor = CardBgColor;

            if (onClick != null)
            {
                void WireClick(Control ctrl)
                {
                    ctrl.Click += (s, e) => onClick();
                    ctrl.Cursor = Cursors.Hand;
                    foreach (Control child in ctrl.Controls)
                    {
                        WireClick(child);
                    }
                }
                WireClick(card);
            }

            return card;
        }

        private DataGridView CreateGrowthMatrixGrid(int width, int height)
        {
            var grid = new DataGridView
            {
                Width = width,
                Height = height,
                BackgroundColor = Color.White,
                GridColor = Color.FromArgb(225, 235, 245),
                BorderStyle = BorderStyle.FixedSingle,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                ReadOnly = true,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                EnableHeadersVisualStyles = false,
                Margin = new Padding(0),
                ScrollBars = ScrollBars.Both
            };

            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(28, 70, 130);
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 8F, FontStyle.Bold);
            grid.ColumnHeadersHeight = height >= 140 ? 25 : 22;
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;

            grid.DefaultCellStyle.Font = new Font("Segoe UI", 7.5F);
            grid.DefaultCellStyle.ForeColor = Color.FromArgb(20, 40, 70);
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(215, 235, 255);
            grid.DefaultCellStyle.SelectionForeColor = Color.FromArgb(10, 30, 60);
            grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 251, 255);
            grid.RowTemplate.Height = height >= 160 ? 24 : 20;

            grid.Columns.Add("Month", "Period");
            grid.Columns.Add("Sales", "Sales Turnover");
            grid.Columns.Add("SalesGrowth", "Sales Growth %");
            grid.Columns.Add("Purchases", "Total Purchases");
            grid.Columns.Add("Expenses", "Total Expenses");
            grid.Columns.Add("NetProfit", "Actual Net Profit");
            grid.Columns.Add("ProfitGrowth", "Profit Growth %");
            grid.Columns.Add("Status", "Performance");

            grid.Columns["Month"].FillWeight = 110;
            grid.Columns["Sales"].FillWeight = 120;
            grid.Columns["SalesGrowth"].FillWeight = 95;
            grid.Columns["Purchases"].FillWeight = 120;
            grid.Columns["Expenses"].FillWeight = 110;
            grid.Columns["NetProfit"].FillWeight = 120;
            grid.Columns["ProfitGrowth"].FillWeight = 95;
            grid.Columns["Status"].FillWeight = 90;

            grid.Columns["Sales"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            grid.Columns["SalesGrowth"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            grid.Columns["Purchases"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            grid.Columns["Expenses"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            grid.Columns["NetProfit"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            grid.Columns["ProfitGrowth"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            grid.Columns["Status"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;

            if (_model.MonthlyGrowthMatrix != null && _model.MonthlyGrowthMatrix.Count > 0)
            {
                foreach (var row in _model.MonthlyGrowthMatrix)
                {
                    string status = row.NetProfitAmount >= 0 ? "Profitable" : "Deficit";
                    int rIdx = grid.Rows.Add(
                        row.MonthName,
                        FormatCurr(row.SalesAmount),
                        (row.SalesGrowthPercent >= 0 ? "+" : "") + row.SalesGrowthPercent.ToString("N1") + "%",
                        FormatCurr(row.PurchaseAmount),
                        FormatCurr(row.ExpenseAmount),
                        FormatCurr(row.NetProfitAmount),
                        (row.NetProfitGrowthPercent >= 0 ? "+" : "") + row.NetProfitGrowthPercent.ToString("N1") + "%",
                        status
                    );

                    var sCell = grid.Rows[rIdx].Cells["SalesGrowth"];
                    sCell.Style.ForeColor = row.SalesGrowthPercent >= 0 ? Color.FromArgb(46, 125, 50) : Color.FromArgb(198, 40, 40);
                    sCell.Style.Font = new Font("Segoe UI Semibold", 7.5F, FontStyle.Bold);

                    var pCell = grid.Rows[rIdx].Cells["ProfitGrowth"];
                    pCell.Style.ForeColor = row.NetProfitGrowthPercent >= 0 ? Color.FromArgb(46, 125, 50) : Color.FromArgb(198, 40, 40);
                    pCell.Style.Font = new Font("Segoe UI Semibold", 7.5F, FontStyle.Bold);

                    var statusCell = grid.Rows[rIdx].Cells["Status"];
                    statusCell.Style.ForeColor = row.NetProfitAmount >= 0 ? Color.FromArgb(46, 125, 50) : Color.FromArgb(198, 40, 40);
                    statusCell.Style.Font = new Font("Segoe UI Semibold", 7.5F, FontStyle.Bold);
                }
            }

            return grid;
        }

        private void DrillDown(string target)
        {
            try
            {
                Form formToOpen = null;
                string title = "";

                switch (target)
                {
                    case "TotalStockValue":
                        if (_openFormInTab != null && Application.OpenForms.OfType<Home>().FirstOrDefault() is Home stockHome)
                        {
                            stockHome.OpenDashboardStockValuation(_model);
                            return;
                        }
                        goto case "StockValuation";
                    case "StockValuation":
                        formToOpen = new Reports.InventoryReport.frmStockValuationReport("All Items", _model.GroupId, _model.CategoryId);
                        title = "Stock Valuation Report";
                        break;
                    case "StockValuationPositive":
                        formToOpen = new Reports.InventoryReport.frmStockValuationReport("Positive Stock", _model.GroupId, _model.CategoryId);
                        title = "Stock Valuation Report (Positive Stock)";
                        break;
                    case "StockValuationNegative":
                        formToOpen = new Reports.InventoryReport.frmStockValuationReport("Negative Stock", _model.GroupId, _model.CategoryId);
                        title = "Stock Valuation Report (Negative Stock)";
                        break;
                    case "StockValuationExcess":
                        formToOpen = new Reports.InventoryReport.frmStockValuationReport("Excess Stock", _model.GroupId, _model.CategoryId);
                        title = "Stock Valuation Report (Excess Stock)";
                        break;
                    case "StockValuationDead":
                        formToOpen = new Reports.InventoryReport.frmStockValuationReport("Dead Stock", _model.GroupId, _model.CategoryId);
                        title = "Stock Valuation Report (Dead Stock)";
                        break;
                    case "StockAnalytics":
                        formToOpen = new FrmStockAnalytics();
                        title = "Stock Analytics";
                        break;
                    case "StockAdjustment":
                        formToOpen = new Reports.InventoryReport.frmStockAdjustmentReport();
                        title = "Stock Adjustment Report";
                        break;
                    case "SmartReorder":
                        formToOpen = new Reports.InventoryReport.FrmSmartReorderDashboard("Reorder Level Reached");
                        title = "Smart Reorder Dashboard";
                        break;
                    case "LowStockAlert":
                        formToOpen = new Reports.InventoryReport.frmLowStockAlertReport();
                        title = "Low Stock Alert Report";
                        break;
                    case "CashBankBook":
                        if (_openFormInTab != null && Application.OpenForms.OfType<Home>().FirstOrDefault() is Home cashHome)
                        {
                            cashHome.OpenDashboardCashInHand(_model);
                            return;
                        }
                        formToOpen = new Reports.FinancialReports.FrmCashBankBook
                        {
                            DashboardSnapshot = _model,
                            OpenCashInHandOnLoad = true
                        };
                        title = "Cash & Bank Book";
                        break;
                    case "CashInOutReport":
                    case "CashInOut":
                        formToOpen = new Reports.FinancialReports.FrmCashInOutReport(_model.FromDate, _model.ToDate);
                        title = "Cash In / Cash Out Flow Report";
                        break;
                    case "BankStatement":
                        formToOpen = new Reports.FinancialReports.FrmBankStatementReport();
                        title = "Bank Statement Report";
                        break;
                    case "VendorOutstanding":
                        formToOpen = new Reports.FinancialReports.frmVendorOutstandingReport();
                        title = "Vendor Outstanding Report";
                        break;
                    case "CustomerOutstanding":
                        formToOpen = new Reports.FinancialReports.frmCustomerOutstandingReport();
                        title = "Customer Outstanding Report";
                        break;
                    case "BalanceSheet":
                        formToOpen = new Reports.FinancialReports.FrmBalanceSheet();
                        title = "Balance Sheet";
                        break;
                    case "DailyMovement":
                    case "DailyFinancialMovement":
                    case "AssetProgression":
                        formToOpen = new Reports.FinancialReports.FrmDailyFinancialMovement();
                        title = "Daily Financial Movement & Asset Progression";
                        break;
                    case "AllTransactions":
                        formToOpen = new Reports.FinancialReports.frmAllTransactionsReport();
                        title = "All Transactions Summary";
                        break;
                    case "VendorPaymentReport":
                        formToOpen = new Reports.FinancialReports.frmVendorPaymentReport();
                        title = "Vendor Payment Report";
                        break;
                    case "CustomerReceiptReport":
                        formToOpen = new Reports.FinancialReports.frmCustomerReceiptReport();
                        title = "Customer Receipt Report";
                        break;
                    case "SalesDetailsReport":
                        DateTime salesFrom = _model != null && _model.FromDate > DateTime.MinValue ? _model.FromDate : new DateTime(1990, 1, 1);
                        DateTime salesTo = _model != null && _model.ToDate > DateTime.MinValue ? _model.ToDate : DateTime.Today;
                        if (_openFormInTab != null && Application.OpenForms.OfType<Home>().FirstOrDefault() is Home salesHome)
                        {
                            salesHome.OpenDashboardSalesDetails(salesFrom, salesTo, _model);
                            return;
                        }
                        formToOpen = new Reports.SalesReports.frmSalesReportMasterDetail(salesFrom, salesTo) { DashboardSnapshot = _model };
                        title = "Sales Details Report";
                        break;
                    case "SalesAnalytics":
                        formToOpen = new FrmSalesAnalytics();
                        title = "Sales Analytics";
                        break;
                    case "DatewiseSalesReturnReport":
                        if (_openFormInTab != null && Application.OpenForms.OfType<Home>().FirstOrDefault() is Home salesReturnHome)
                        {
                            salesReturnHome.OpenDashboardSalesReturn(_model);
                            return;
                        }
                        formToOpen = new Reports.SalesReports.frmdatewisesalesreturnreport { DashboardSnapshot = _model };
                        title = "Date-wise Sales Return Report";
                        break;
                    case "SalesReturnReport":
                        formToOpen = new Reports.SalesReports.SalesReturnReport();
                        title = "Sales Return Report";
                        break;
                    case "HoldBills":
                        formToOpen = new Reports.SalesReports.FrmSalesHoldReport();
                        title = "Sales Hold Report";
                        break;
                    case "BusinessExpenses":
                    case "Expenses":
                    case "ExpenseReport":
                        formToOpen = new Reports.FinancialReports.FrmBusinessExpenseReport(_model.FromDate, _model.ToDate, SessionContext.BranchId);
                        title = "Business Expenses Report";
                        break;
                    case "ProfitLoss":
                        formToOpen = new Reports.FinancialReports.FrmProfitLossAccount(_model.FromDate, _model.ToDate);
                        title = "Profit & Loss Account";
                        break;
                    case "TradingPL":
                        formToOpen = new Reports.FinancialReports.FrmTradingPLAccount(_model.FromDate, _model.ToDate);
                        title = "Trading & P/L Account";
                        break;
                    case "SalesProfit":
                    case "SalesProfitReport":
                        DateTime profitFrom = _model != null && _model.FromDate > DateTime.MinValue ? _model.FromDate : new DateTime(1990, 1, 1);
                        DateTime profitTo = _model != null && _model.ToDate > DateTime.MinValue ? _model.ToDate : DateTime.Today;
                        formToOpen = new Reports.SalesReports.frmSalesProfit(profitFrom, profitTo);
                        title = "Sales Profit Report";
                        break;
                    case "PurchaseDetailsReport":
                        if (_openFormInTab != null && Application.OpenForms.OfType<Home>().FirstOrDefault() is Home home)
                        {
                            home.OpenDashboardPurchaseDetails(_model);
                            return;
                        }
                        formToOpen = new Reports.PurchaseReports.frmPurchaseReportDetails { DashboardSnapshot = _model };
                        title = "Purchase Details";
                        break;
                    case "DatewisePurchaseReturnReport":
                        formToOpen = new Reports.PurchaseReports.frmdatewisepurchasereturnreport();
                        title = "Date-wise Purchase Return Report";
                        break;
                    case "PurchaseReturnReport":
                    case "PurchaseReturn":
                        if (_openFormInTab != null && Application.OpenForms.OfType<Home>().FirstOrDefault() is Home purchaseReturnHome)
                        {
                            purchaseReturnHome.OpenDashboardPurchaseReturn(_model);
                            return;
                        }
                        formToOpen = new Reports.PurchaseReports.PurchaseReturnReport { DashboardSnapshot = _model };
                        title = "Purchase Return Report";
                        break;
                    case "GovtGSTReturnReport":
                        formToOpen = new Reports.FinancialReports.frmGovtGSTReturnReport();
                        title = "Govt GST Return Report";
                        break;
                    case "DayBook":
                        formToOpen = new Reports.FinancialReports.FrmDayBook();
                        title = "Day Book";
                        break;
                    case "AuditDeletions":
                        formToOpen = new Reports.FinancialReports.frmDeletionAuditReport();
                        title = "Deletion & Cancellation Audit Report";
                        break;
                    case "AuditPriceChanges":
                        formToOpen = new Settings.ItemHistoryLog();
                        title = "Item History Log";
                        break;
                    case "ManualPartyBalanceReport":
                    case "ManualBalance":
                        formToOpen = new Reports.FinancialReports.FrmManualPartyBalanceReport();
                        title = "Manual Party Balance Report";
                        break;
                    case "CounterReport":
                    case "TenderSplit":
                        formToOpen = new Reports.SalesReports.frmCounterReport();
                        title = "Counter Report & Tender Breakdown";
                        break;
                    case "ShiftReconciliation":
                    case "DailyReconciliation":
                    case "ShortageExcess":
                        formToOpen = new Reports.FinancialReports.FrmShiftReconciliationReport();
                        title = "Shift Cashier Reconciliation & Z-Report Audit";
                        break;
                    case "BankReconciliation":
                        formToOpen = new Accounts.FrmBankReconciliation();
                        title = "Bank Reconciliation";
                        break;
                    case "DateWise":
                    case "DateWiseReports":
                        Home.OpenReportCategory("Date-wise");

                        break;
                }

                if (formToOpen != null)
                {
                    if (formToOpen is Reports.InventoryReport.frmStockValuationReport valuation)
                        valuation.DashboardSnapshot = _model;

                    if (_openFormInTab != null)
                    {
                        _openFormInTab(formToOpen, title);
                    }
                    else
                    {
                        formToOpen.Show();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Could not open drilldown report: {ex.Message}", "Drilldown Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void ShowBusinessExpensesDrilldown()
        {
            try
            {
                this.Cursor = Cursors.WaitCursor;

                var ledgerSummary = _repository.GetExpenseLedgerSummary(_model.FromDate, _model.ToDate, _model.BranchId, _model.CompanyId);
                var voucherTransactions = _repository.GetExpenseVoucherTransactions(_model.FromDate, _model.ToDate, _model.BranchId, _model.CompanyId);

                Form popup = new Form
                {
                    Text = "19. Business Expenses — Detailed Breakdown & Audit",
                    StartPosition = FormStartPosition.CenterParent,
                    Size = new Size(1000, 640),
                    MinimizeBox = false,
                    MaximizeBox = true,
                    ShowIcon = false,
                    BackColor = Color.FromArgb(236, 244, 247),
                    Font = new Font("Segoe UI", 9F, FontStyle.Regular),
                    Padding = new Padding(12)
                };

                // Top Panel
                Panel pnlTop = new Panel
                {
                    Dock = DockStyle.Top,
                    Height = 114,
                    BackColor = Color.FromArgb(248, 251, 252),
                    Padding = new Padding(14, 8, 14, 8)
                };

                Label lblHeaderTitle = new Label
                {
                    Text = "19. Business Expenses — Detailed Breakdown & Audit",
                    Font = new Font("Segoe UI", 12.5F, FontStyle.Bold),
                    ForeColor = Color.FromArgb(8, 47, 73),
                    Location = new Point(14, 6),
                    AutoSize = true
                };
                pnlTop.Controls.Add(lblHeaderTitle);

                Label lblSub = new Label
                {
                    Text = $"Reporting Period: {_model.FromDate:dd-MM-yyyy} to {_model.ToDate:dd-MM-yyyy}   |   Branch: {_model.BranchName}",
                    Font = new Font("Segoe UI", 8.5F, FontStyle.Regular),
                    ForeColor = Color.FromArgb(91, 111, 127),
                    Location = new Point(14, 32),
                    AutoSize = true
                };
                pnlTop.Controls.Add(lblSub);

                // Top KPI Summary Cards inside Top Panel
                Panel pnlCards = new Panel
                {
                    Location = new Point(14, 54),
                    Size = new Size(950, 52),
                    BackColor = Color.Transparent
                };

                int cWidth = 220;
                int cGap = 12;

                pnlCards.Controls.Add(CreateMiniSummaryCard("Total Expenses", FormatCurr(_model.TotalBusinessExpenses), Color.FromArgb(192, 57, 43), 0, cWidth));
                pnlCards.Controls.Add(CreateMiniSummaryCard("Direct Expenses", FormatCurr(_model.DirectExpenses), Color.FromArgb(211, 84, 0), cWidth + cGap, cWidth));
                pnlCards.Controls.Add(CreateMiniSummaryCard("Indirect Expenses", FormatCurr(_model.IndirectExpenses), Color.FromArgb(41, 128, 185), (cWidth + cGap) * 2, cWidth));
                pnlCards.Controls.Add(CreateMiniSummaryCard("Expense Ledgers", $"{ledgerSummary.Count} Accounts ({voucherTransactions.Count} Vouchers)", Color.FromArgb(22, 160, 133), (cWidth + cGap) * 3, cWidth));

                pnlTop.Controls.Add(pnlCards);
                popup.Controls.Add(pnlTop);

                // Bottom Action Panel
                Panel pnlBottom = new Panel
                {
                    Dock = DockStyle.Bottom,
                    Height = 50,
                    BackColor = Color.FromArgb(248, 251, 252),
                    Padding = new Padding(14, 8, 14, 8)
                };

                Button btnOpenPL = new Button
                {
                    Text = "📊 Profit & Loss Account",
                    Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                    Size = new Size(180, 32),
                    Location = new Point(14, 9),
                    BackColor = Color.FromArgb(18, 65, 89),
                    ForeColor = Color.White,
                    FlatStyle = FlatStyle.Flat,
                    Cursor = Cursors.Hand
                };
                btnOpenPL.FlatAppearance.BorderSize = 0;
                btnOpenPL.Click += (s, e) =>
                {
                    popup.Close();
                    DrillDown("ProfitLoss");
                };
                pnlBottom.Controls.Add(btnOpenPL);

                Button btnOpenTradingPL = new Button
                {
                    Text = "📈 Trading & P/L Account",
                    Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                    Size = new Size(180, 32),
                    Location = new Point(btnOpenPL.Right + 10, 9),
                    BackColor = Color.FromArgb(30, 136, 229),
                    ForeColor = Color.White,
                    FlatStyle = FlatStyle.Flat,
                    Cursor = Cursors.Hand
                };
                btnOpenTradingPL.FlatAppearance.BorderSize = 0;
                btnOpenTradingPL.Click += (s, e) =>
                {
                    popup.Close();
                    DrillDown("TradingPL");
                };
                pnlBottom.Controls.Add(btnOpenTradingPL);

                Button btnExportCsv = new Button
                {
                    Text = "💾 Export CSV",
                    Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                    Size = new Size(120, 32),
                    Location = new Point(btnOpenTradingPL.Right + 10, 9),
                    BackColor = Color.FromArgb(46, 125, 50),
                    ForeColor = Color.White,
                    FlatStyle = FlatStyle.Flat,
                    Cursor = Cursors.Hand
                };
                btnExportCsv.FlatAppearance.BorderSize = 0;
                btnExportCsv.Click += (s, e) =>
                {
                    ExportExpenseSummaryToCsv(ledgerSummary, voucherTransactions);
                };
                pnlBottom.Controls.Add(btnExportCsv);

                Button btnClose = new Button
                {
                    Text = "Close",
                    Font = new Font("Segoe UI", 9F, FontStyle.Regular),
                    Size = new Size(90, 32),
                    Anchor = AnchorStyles.Top | AnchorStyles.Right,
                    Location = new Point(pnlBottom.ClientSize.Width - 104, 9),
                    BackColor = Color.FromArgb(220, 224, 230),
                    ForeColor = Color.FromArgb(33, 37, 41),
                    FlatStyle = FlatStyle.Flat,
                    Cursor = Cursors.Hand
                };
                btnClose.FlatAppearance.BorderSize = 0;
                btnClose.Click += (s, e) => popup.Close();
                pnlBottom.Controls.Add(btnClose);

                popup.Controls.Add(pnlBottom);

                // Center Tab Control
                TabControl tabControl = new TabControl
                {
                    Dock = DockStyle.Fill,
                    Font = new Font("Segoe UI", 9F, FontStyle.Regular),
                    Padding = new Point(12, 6)
                };

                // Tab 1: Ledger Summary
                TabPage tabSummary = new TabPage("Ledger-Wise Expense Summary");
                tabSummary.BackColor = Color.White;
                tabSummary.Padding = new Padding(6);

                DataGridView gridSummary = CreateStyledDrilldownGrid();
                gridSummary.Columns.Add("SlNo", "#");
                gridSummary.Columns.Add("LedgerName", "Expense Ledger Name");
                gridSummary.Columns.Add("GroupName", "Account Group");
                gridSummary.Columns.Add("ExpenseType", "Category");
                gridSummary.Columns.Add("TotalDebit", "Debit Amount (₹)");
                gridSummary.Columns.Add("TotalCredit", "Credit Amount (₹)");
                gridSummary.Columns.Add("NetAmount", "Net Expense (₹)");
                gridSummary.Columns.Add("PercentageOfTotal", "% Share");
                gridSummary.Columns.Add("VoucherCount", "Vouchers");

                gridSummary.Columns["SlNo"].Width = 45;
                gridSummary.Columns["LedgerName"].FillWeight = 160;
                gridSummary.Columns["GroupName"].FillWeight = 110;
                gridSummary.Columns["ExpenseType"].FillWeight = 95;
                gridSummary.Columns["TotalDebit"].FillWeight = 85;
                gridSummary.Columns["TotalCredit"].FillWeight = 85;
                gridSummary.Columns["NetAmount"].FillWeight = 95;
                gridSummary.Columns["PercentageOfTotal"].FillWeight = 65;
                gridSummary.Columns["VoucherCount"].FillWeight = 55;

                gridSummary.Columns["TotalDebit"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                gridSummary.Columns["TotalCredit"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                gridSummary.Columns["NetAmount"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                gridSummary.Columns["PercentageOfTotal"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                gridSummary.Columns["VoucherCount"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
                gridSummary.Columns["SlNo"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;

                if (ledgerSummary.Count > 0)
                {
                    foreach (var item in ledgerSummary)
                    {
                        int rIdx = gridSummary.Rows.Add(
                            item.SlNo,
                            item.LedgerName,
                            item.GroupName,
                            item.ExpenseType,
                            item.TotalDebit.ToString("N2"),
                            item.TotalCredit.ToString("N2"),
                            item.NetAmount.ToString("N2"),
                            $"{item.PercentageOfTotal:N1}%",
                            item.VoucherCount
                        );

                        var netCell = gridSummary.Rows[rIdx].Cells["NetAmount"];
                        netCell.Style.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold);
                        netCell.Style.ForeColor = Color.FromArgb(192, 57, 43);
                    }
                }
                else
                {
                    gridSummary.Rows.Add("-", "No expense transactions recorded in this period", "-", "-", "0.00", "0.00", "0.00", "0.0%", 0);
                }

                tabSummary.Controls.Add(gridSummary);
                tabControl.TabPages.Add(tabSummary);

                // Tab 2: Voucher Transactions
                TabPage tabVouchers = new TabPage("Itemized Voucher Transactions");
                tabVouchers.BackColor = Color.White;
                tabVouchers.Padding = new Padding(6);

                DataGridView gridVouchers = CreateStyledDrilldownGrid();
                gridVouchers.Columns.Add("Date", "Date");
                gridVouchers.Columns.Add("VoucherNo", "Voucher No.");
                gridVouchers.Columns.Add("VoucherType", "Type");
                gridVouchers.Columns.Add("LedgerName", "Expense Ledger");
                gridVouchers.Columns.Add("Category", "Category");
                gridVouchers.Columns.Add("Amount", "Expense Amount (₹)");
                gridVouchers.Columns.Add("Narration", "Narration / Remarks");

                gridVouchers.Columns["Date"].FillWeight = 75;
                gridVouchers.Columns["VoucherNo"].FillWeight = 85;
                gridVouchers.Columns["VoucherType"].FillWeight = 65;
                gridVouchers.Columns["LedgerName"].FillWeight = 140;
                gridVouchers.Columns["Category"].FillWeight = 85;
                gridVouchers.Columns["Amount"].FillWeight = 85;
                gridVouchers.Columns["Narration"].FillWeight = 180;

                gridVouchers.Columns["Amount"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                gridVouchers.Columns["Date"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;

                if (voucherTransactions.Count > 0)
                {
                    foreach (var v in voucherTransactions)
                    {
                        int rIdx = gridVouchers.Rows.Add(
                            v.VoucherDate.ToString("dd-MM-yyyy"),
                            v.VoucherNumber,
                            v.VoucherType,
                            v.LedgerName,
                            v.ExpenseType,
                            v.NetAmount.ToString("N2"),
                            v.Narration
                        );

                        var amtCell = gridVouchers.Rows[rIdx].Cells["Amount"];
                        amtCell.Style.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold);
                        amtCell.Style.ForeColor = Color.FromArgb(192, 57, 43);
                    }
                }
                else
                {
                    gridVouchers.Rows.Add("-", "-", "-", "No expense vouchers found in this period", "-", "0.00", "-");
                }

                tabVouchers.Controls.Add(gridVouchers);
                tabControl.TabPages.Add(tabVouchers);

                popup.Controls.Add(tabControl);
                tabControl.BringToFront();

                popup.ShowDialog(this);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error generating Business Expenses breakdown: {ex.Message}", "Expenses Drilldown", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                this.Cursor = Cursors.Default;
            }
        }

        private Panel CreateMiniSummaryCard(string title, string value, Color accentColor, int x, int width)
        {
            var pnl = new Panel
            {
                Location = new Point(x, 0),
                Size = new Size(width, 48),
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };

            var bar = new Panel
            {
                Dock = DockStyle.Left,
                Width = 4,
                BackColor = accentColor
            };
            pnl.Controls.Add(bar);

            var lblT = new Label
            {
                Text = title,
                Font = new Font("Segoe UI", 7.5F, FontStyle.Regular),
                ForeColor = Color.FromArgb(91, 111, 127),
                Location = new Point(8, 4),
                AutoSize = true
            };
            pnl.Controls.Add(lblT);

            var lblV = new Label
            {
                Text = value,
                Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(18, 49, 102),
                Location = new Point(8, 20),
                AutoSize = true
            };
            pnl.Controls.Add(lblV);

            return pnl;
        }

        private DataGridView CreateStyledDrilldownGrid()
        {
            return new DataGridView
            {
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoGenerateColumns = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                AllowUserToResizeRows = false,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                Dock = DockStyle.Fill,
                EnableHeadersVisualStyles = false,
                GridColor = Color.FromArgb(220, 233, 246),
                ReadOnly = true,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
                {
                    BackColor = Color.FromArgb(18, 65, 89),
                    ForeColor = Color.White,
                    Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold),
                    Alignment = DataGridViewContentAlignment.MiddleLeft
                },
                ColumnHeadersHeight = 32,
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    Font = new Font("Segoe UI", 9F),
                    ForeColor = Color.FromArgb(31, 42, 55),
                    SelectionBackColor = Color.FromArgb(219, 234, 254),
                    SelectionForeColor = Color.FromArgb(8, 47, 73)
                },
                RowTemplate = { Height = 28 }
            };
        }

        private void ExportExpenseSummaryToCsv(List<ExpenseLedgerSummaryItem> ledgerSummary, List<ExpenseVoucherTransactionItem> voucherTransactions)
        {
            try
            {
                using (var sfd = new SaveFileDialog())
                {
                    sfd.Filter = "CSV File (*.csv)|*.csv";
                    sfd.FileName = $"Business_Expenses_{_model.FromDate:yyyyMMdd}_{_model.ToDate:yyyyMMdd}.csv";
                    if (sfd.ShowDialog(this) == DialogResult.OK)
                    {
                        var sb = new StringBuilder();
                        sb.AppendLine("Business Expenses Breakdown Report");
                        sb.AppendLine($"Period,{_model.FromDate:dd-MM-yyyy} to {_model.ToDate:dd-MM-yyyy}");
                        sb.AppendLine($"Branch,{_model.BranchName}");
                        sb.AppendLine($"Total Business Expenses,{_model.TotalBusinessExpenses}");
                        sb.AppendLine($"Direct Expenses,{_model.DirectExpenses}");
                        sb.AppendLine($"Indirect Expenses,{_model.IndirectExpenses}");
                        sb.AppendLine();
                        sb.AppendLine("Ledger Name,Account Group,Category,Debit Amount,Credit Amount,Net Expense Amount,% Share,Voucher Count");
                        foreach (var item in ledgerSummary)
                        {
                            sb.AppendLine($"\"{item.LedgerName}\",\"{item.GroupName}\",\"{item.ExpenseType}\",{item.TotalDebit},{item.TotalCredit},{item.NetAmount},{item.PercentageOfTotal}%,{item.VoucherCount}");
                        }
                        sb.AppendLine();
                        sb.AppendLine("Voucher Date,Voucher Number,Voucher Type,Expense Ledger,Category,Amount,Narration");
                        foreach (var v in voucherTransactions)
                        {
                            sb.AppendLine($"{v.VoucherDate:dd-MM-yyyy},\"{v.VoucherNumber}\",\"{v.VoucherType}\",\"{v.LedgerName}\",\"{v.ExpenseType}\",{v.NetAmount},\"{v.Narration.Replace("\"", "\"\"")}\"");
                        }
                        File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.UTF8);
                        MessageBox.Show("Business Expenses breakdown exported successfully.", "Export Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Export failed: {ex.Message}", "Export Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ExportExecutiveSummary()
        {
            try
            {
                using (var sfd = new SaveFileDialog())
                {
                    sfd.Filter = "Excel Workbook (*.xls)|*.xls|PDF / Printable Report (*.html)|*.html|CSV Document (*.csv)|*.csv";
                    sfd.FileName = $"Executive_KPI_Report_{DateTime.Now:yyyyMMdd_HHmm}.xls";

                    if (sfd.ShowDialog() == DialogResult.OK)
                    {
                        string ext = Path.GetExtension(sfd.FileName).ToLowerInvariant();
                        if (ext == ".csv")
                        {
                            ExportCsv(sfd.FileName);
                        }
                        else if (ext == ".xls" || ext == ".xlsx")
                        {
                            ExportExcel(sfd.FileName);
                        }
                        else
                        {
                            ExportHtml(sfd.FileName);
                        }

                        var res = MessageBox.Show("Executive Summary Report exported successfully!\n\nDo you want to open the exported file now?", "Export Success", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
                        if (res == DialogResult.Yes)
                        {
                            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(sfd.FileName) { UseShellExecute = true });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Export failed: {ex.Message}", "Export Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ExportExcel(string filePath)
        {
            var sb = new StringBuilder();
            sb.AppendLine("<?xml version=\"1.0\" encoding=\"UTF-8\"?>");
            sb.AppendLine("<?mso-application progid=\"Excel.Sheet\"?>");
            sb.AppendLine("<Workbook xmlns=\"urn:schemas-microsoft-com:office:spreadsheet\"");
            sb.AppendLine(" xmlns:o=\"urn:schemas-microsoft-com:office:office\"");
            sb.AppendLine(" xmlns:x=\"urn:schemas-microsoft-com:office:excel\"");
            sb.AppendLine(" xmlns:ss=\"urn:schemas-microsoft-com:office:spreadsheet\"");
            sb.AppendLine(" xmlns:html=\"http://www.w3.org/TR/REC-html40\">");
            sb.AppendLine(" <DocumentProperties xmlns=\"urn:schemas-microsoft-com:office:office\">");
            sb.AppendLine("  <Author>Nexoris ERP</Author>");
            sb.AppendLine($"  <Created>{DateTime.UtcNow:yyyy-MM-ddTHH:mm:ssZ}</Created>");
            sb.AppendLine("  <Title>Executive Business KPI Dashboard</Title>");
            sb.AppendLine(" </DocumentProperties>");
            sb.AppendLine(" <Styles>");
            sb.AppendLine("  <Style ss:ID=\"Default\" ss:Name=\"Normal\"><Alignment ss:Vertical=\"Center\"/><Font ss:FontName=\"Segoe UI\" ss:Size=\"10\"/></Style>");
            sb.AppendLine("  <Style ss:ID=\"Title\"><Font ss:FontName=\"Segoe UI\" ss:Size=\"14\" ss:Bold=\"1\" ss:Color=\"#1F4E78\"/><Alignment ss:Horizontal=\"Left\" ss:Vertical=\"Center\"/></Style>");
            sb.AppendLine("  <Style ss:ID=\"Meta\"><Font ss:FontName=\"Segoe UI\" ss:Size=\"9\" ss:Italic=\"1\" ss:Color=\"#595959\"/><Alignment ss:Horizontal=\"Left\" ss:Vertical=\"Center\"/></Style>");
            sb.AppendLine("  <Style ss:ID=\"Header\"><Font ss:FontName=\"Segoe UI\" ss:Size=\"10\" ss:Bold=\"1\" ss:Color=\"#FFFFFF\"/><Interior ss:Color=\"#1F4E78\" ss:Pattern=\"Solid\"/><Alignment ss:Horizontal=\"Center\" ss:Vertical=\"Center\" ss:WrapText=\"1\"/><Borders><Border ss:Position=\"Bottom\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#B0C4DE\"/><Border ss:Position=\"Left\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#B0C4DE\"/><Border ss:Position=\"Right\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#B0C4DE\"/><Border ss:Position=\"Top\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#B0C4DE\"/></Borders></Style>");
            sb.AppendLine("  <Style ss:ID=\"HeaderSummary\"><Font ss:FontName=\"Segoe UI\" ss:Size=\"10\" ss:Bold=\"1\" ss:Color=\"#FFFFFF\"/><Interior ss:Color=\"#203864\" ss:Pattern=\"Solid\"/><Alignment ss:Horizontal=\"Center\" ss:Vertical=\"Center\"/><Borders><Border ss:Position=\"Bottom\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#B0C4DE\"/><Border ss:Position=\"Left\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#B0C4DE\"/><Border ss:Position=\"Right\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#B0C4DE\"/><Border ss:Position=\"Top\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#B0C4DE\"/></Borders></Style>");
            sb.AppendLine("  <Style ss:ID=\"CellText\"><Alignment ss:Horizontal=\"Left\" ss:Vertical=\"Center\"/><Borders><Border ss:Position=\"Bottom\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#E0E0E0\"/><Border ss:Position=\"Left\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#E0E0E0\"/><Border ss:Position=\"Right\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#E0E0E0\"/><Border ss:Position=\"Top\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#E0E0E0\"/></Borders></Style>");
            sb.AppendLine("  <Style ss:ID=\"CellTextBold\"><Font ss:FontName=\"Segoe UI\" ss:Size=\"10\" ss:Bold=\"1\"/><Alignment ss:Horizontal=\"Left\" ss:Vertical=\"Center\"/><Borders><Border ss:Position=\"Bottom\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#E0E0E0\"/><Border ss:Position=\"Left\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#E0E0E0\"/><Border ss:Position=\"Right\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#E0E0E0\"/><Border ss:Position=\"Top\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#E0E0E0\"/></Borders></Style>");
            sb.AppendLine("  <Style ss:ID=\"CellCenter\"><Alignment ss:Horizontal=\"Center\" ss:Vertical=\"Center\"/><Borders><Border ss:Position=\"Bottom\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#E0E0E0\"/><Border ss:Position=\"Left\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#E0E0E0\"/><Border ss:Position=\"Right\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#E0E0E0\"/><Border ss:Position=\"Top\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#E0E0E0\"/></Borders></Style>");
            sb.AppendLine("  <Style ss:ID=\"CellCurrency\"><Alignment ss:Horizontal=\"Right\" ss:Vertical=\"Center\"/><NumberFormat ss:Format=\"#,##0.00\"/><Borders><Border ss:Position=\"Bottom\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#E0E0E0\"/><Border ss:Position=\"Left\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#E0E0E0\"/><Border ss:Position=\"Right\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#E0E0E0\"/><Border ss:Position=\"Top\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#E0E0E0\"/></Borders></Style>");
            sb.AppendLine("  <Style ss:ID=\"CellCurrencyBold\"><Font ss:FontName=\"Segoe UI\" ss:Size=\"10\" ss:Bold=\"1\"/><Alignment ss:Horizontal=\"Right\" ss:Vertical=\"Center\"/><NumberFormat ss:Format=\"#,##0.00\"/><Borders><Border ss:Position=\"Bottom\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#E0E0E0\"/><Border ss:Position=\"Left\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#E0E0E0\"/><Border ss:Position=\"Right\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#E0E0E0\"/><Border ss:Position=\"Top\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#E0E0E0\"/></Borders></Style>");
            sb.AppendLine("  <Style ss:ID=\"CellInteger\"><Alignment ss:Horizontal=\"Center\" ss:Vertical=\"Center\"/><NumberFormat ss:Format=\"#,##0\"/><Borders><Border ss:Position=\"Bottom\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#E0E0E0\"/><Border ss:Position=\"Left\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#E0E0E0\"/><Border ss:Position=\"Right\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#E0E0E0\"/><Border ss:Position=\"Top\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#E0E0E0\"/></Borders></Style>");
            sb.AppendLine("  <Style ss:ID=\"CellPercent\"><Alignment ss:Horizontal=\"Center\" ss:Vertical=\"Center\"/><Borders><Border ss:Position=\"Bottom\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#E0E0E0\"/><Border ss:Position=\"Left\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#E0E0E0\"/><Border ss:Position=\"Right\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#E0E0E0\"/><Border ss:Position=\"Top\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#E0E0E0\"/></Borders></Style>");
            sb.AppendLine("  <Style ss:ID=\"CellTotal\"><Font ss:FontName=\"Segoe UI\" ss:Size=\"10\" ss:Bold=\"1\" ss:Color=\"#0F274A\"/><Interior ss:Color=\"#EDF2F8\" ss:Pattern=\"Solid\"/><Alignment ss:Horizontal=\"Right\" ss:Vertical=\"Center\"/><NumberFormat ss:Format=\"#,##0.00\"/><Borders><Border ss:Position=\"Bottom\" ss:LineStyle=\"Continuous\" ss:Weight=\"2\" ss:Color=\"#1F4E78\"/><Border ss:Position=\"Left\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#B0C4DE\"/><Border ss:Position=\"Right\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#B0C4DE\"/><Border ss:Position=\"Top\" ss:LineStyle=\"Continuous\" ss:Weight=\"2\" ss:Color=\"#1F4E78\"/></Borders></Style>");
            sb.AppendLine("  <Style ss:ID=\"CellTotalLabel\"><Font ss:FontName=\"Segoe UI\" ss:Size=\"10\" ss:Bold=\"1\" ss:Color=\"#0F274A\"/><Interior ss:Color=\"#EDF2F8\" ss:Pattern=\"Solid\"/><Alignment ss:Horizontal=\"Left\" ss:Vertical=\"Center\"/><Borders><Border ss:Position=\"Bottom\" ss:LineStyle=\"Continuous\" ss:Weight=\"2\" ss:Color=\"#1F4E78\"/><Border ss:Position=\"Left\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#B0C4DE\"/><Border ss:Position=\"Right\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#B0C4DE\"/><Border ss:Position=\"Top\" ss:LineStyle=\"Continuous\" ss:Weight=\"2\" ss:Color=\"#1F4E78\"/></Borders></Style>");
            sb.AppendLine("  <Style ss:ID=\"CellTotalCenter\"><Font ss:FontName=\"Segoe UI\" ss:Size=\"10\" ss:Bold=\"1\" ss:Color=\"#0F274A\"/><Interior ss:Color=\"#EDF2F8\" ss:Pattern=\"Solid\"/><Alignment ss:Horizontal=\"Center\" ss:Vertical=\"Center\"/><Borders><Border ss:Position=\"Bottom\" ss:LineStyle=\"Continuous\" ss:Weight=\"2\" ss:Color=\"#1F4E78\"/><Border ss:Position=\"Left\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#B0C4DE\"/><Border ss:Position=\"Right\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#B0C4DE\"/><Border ss:Position=\"Top\" ss:LineStyle=\"Continuous\" ss:Weight=\"2\" ss:Color=\"#1F4E78\"/></Borders></Style>");
            sb.AppendLine("  <Style ss:ID=\"PositiveGrowth\"><Font ss:FontName=\"Segoe UI\" ss:Size=\"10\" ss:Bold=\"1\" ss:Color=\"#1B5E20\"/><Alignment ss:Horizontal=\"Center\" ss:Vertical=\"Center\"/><Borders><Border ss:Position=\"Bottom\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#E0E0E0\"/><Border ss:Position=\"Left\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#E0E0E0\"/><Border ss:Position=\"Right\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#E0E0E0\"/><Border ss:Position=\"Top\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#E0E0E0\"/></Borders></Style>");
            sb.AppendLine("  <Style ss:ID=\"NegativeGrowth\"><Font ss:FontName=\"Segoe UI\" ss:Size=\"10\" ss:Bold=\"1\" ss:Color=\"#B71C1C\"/><Alignment ss:Horizontal=\"Center\" ss:Vertical=\"Center\"/><Borders><Border ss:Position=\"Bottom\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#E0E0E0\"/><Border ss:Position=\"Left\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#E0E0E0\"/><Border ss:Position=\"Right\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#E0E0E0\"/><Border ss:Position=\"Top\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\" ss:Color=\"#E0E0E0\"/></Borders></Style>");
            sb.AppendLine(" </Styles>");

            string filterLabel = GetFilterLabel();

            // ═══════════════════════════════════════════════════════════════════
            // WORKSHEET 1: GROWTH PERFORMANCE MATRIX
            // ═══════════════════════════════════════════════════════════════════
            sb.AppendLine(" <Worksheet ss:Name=\"Growth Performance\">");
            sb.AppendLine("  <Table>");
            sb.AppendLine("   <Column ss:Width=\"90\"/>"); // Period
            for (int i = 0; i < 37; i++)
            {
                sb.AppendLine("   <Column ss:Width=\"80\"/>");
            }
            sb.AppendLine("   <Column ss:Width=\"85\"/>"); // Sales Growth %
            sb.AppendLine("   <Column ss:Width=\"85\"/>"); // Profit Growth %

            // Title Rows
            sb.AppendLine("   <Row ss:Height=\"24\">");
            sb.AppendLine("    <Cell ss:StyleID=\"Title\"><Data ss:Type=\"String\">Executive Business KPI Dashboard — Growth Performance Matrix</Data></Cell>");
            sb.AppendLine("   </Row>");
            sb.AppendLine("   <Row ss:Height=\"18\">");
            sb.AppendLine($"    <Cell ss:StyleID=\"Meta\"><Data ss:Type=\"String\">{EscapeXml(filterLabel)} | Generated: {_model.GeneratedAt:dd-MMM-yyyy hh:mm tt}</Data></Cell>");
            sb.AppendLine("   </Row>");
            sb.AppendLine("   <Row ss:Height=\"6\"/>"); // Spacer

            // Header Row
            sb.AppendLine("   <Row ss:Height=\"26\">");
            string[] headers = new string[] {
                "Period", "1.Stock", "2.StkProfit", "3.DeadStock", "4.NegStk", "5.NegItems",
                "6.Loss", "7.Extra", "8.AdjBal", "9.ExcAlert", "10.LowAlert",
                "11.Reorder", "12.Sales", "13.SalesRet", "14.Purchases", "15.PurchRet",
                "16.HoldBills", "17.GrossProfit", "18.Expenses", "19.NetProfit", "20.OpMargin%",
                "21.NetGST", "22.Cash", "23.Bank", "24.VenOut", "25.CustOut",
                "26.DelayCust", "27.DelaySupp", "28.NBA", "29.Drawings", "30.BadDebt",
                "31.WriteOff", "32.SupAdvance", "33.CustAdvance", "34.Deletions", "35.PriceChange", "36.StockAdj", "37.ManualBal",
                "Sales Growth %", "Profit Growth %"
            };
            foreach (var h in headers)
            {
                sb.AppendLine($"    <Cell ss:StyleID=\"Header\"><Data ss:Type=\"String\">{EscapeXml(h)}</Data></Cell>");
            }
            sb.AppendLine("   </Row>");

            if (_model.MonthlyGrowthMatrix != null && _model.MonthlyGrowthMatrix.Count > 0)
            {
                foreach (var m in _model.MonthlyGrowthMatrix)
                {
                    decimal profitMargin = m.SalesAmount > 0 ? (m.NetProfitAmount / m.SalesAmount) * 100m : 0m;
                    string sStyle = m.SalesGrowthPercent >= 0 ? "PositiveGrowth" : "NegativeGrowth";
                    string pStyle = m.NetProfitGrowthPercent >= 0 ? "PositiveGrowth" : "NegativeGrowth";

                    sb.AppendLine("   <Row ss:Height=\"20\">");
                    sb.AppendLine($"    <Cell ss:StyleID=\"CellTextBold\"><Data ss:Type=\"String\">{EscapeXml(m.MonthName)}</Data></Cell>");
                    sb.AppendLine($"    <Cell ss:StyleID=\"CellCurrency\"><Data ss:Type=\"Number\">{_model.TotalStockCostValue}</Data></Cell>");
                    sb.AppendLine($"    <Cell ss:StyleID=\"CellCurrency\"><Data ss:Type=\"Number\">{_model.StockProfitPotential}</Data></Cell>");
                    sb.AppendLine($"    <Cell ss:StyleID=\"CellCurrency\"><Data ss:Type=\"Number\">{_model.DeadStockValue}</Data></Cell>");
                    sb.AppendLine($"    <Cell ss:StyleID=\"CellCurrency\"><Data ss:Type=\"Number\">{_model.NegativeStockImpactValue}</Data></Cell>");
                    sb.AppendLine($"    <Cell ss:StyleID=\"CellInteger\"><Data ss:Type=\"Number\">{_model.NegativeStockItemCount}</Data></Cell>");
                    sb.AppendLine($"    <Cell ss:StyleID=\"CellCurrency\"><Data ss:Type=\"Number\">{_model.LossStockValue}</Data></Cell>");
                    sb.AppendLine($"    <Cell ss:StyleID=\"CellCurrency\"><Data ss:Type=\"Number\">{_model.ExtraStockValue}</Data></Cell>");
                    sb.AppendLine($"    <Cell ss:StyleID=\"CellCurrency\"><Data ss:Type=\"Number\">{_model.NetStockAdjustmentValue}</Data></Cell>");
                    sb.AppendLine($"    <Cell ss:StyleID=\"CellInteger\"><Data ss:Type=\"Number\">{_model.ExcessStockAlertCount}</Data></Cell>");
                    sb.AppendLine($"    <Cell ss:StyleID=\"CellInteger\"><Data ss:Type=\"Number\">{_model.LowStockAlertCount}</Data></Cell>");
                    sb.AppendLine($"    <Cell ss:StyleID=\"CellInteger\"><Data ss:Type=\"Number\">{_model.ReorderAlertCount}</Data></Cell>");
                    sb.AppendLine($"    <Cell ss:StyleID=\"CellCurrency\"><Data ss:Type=\"Number\">{m.SalesAmount}</Data></Cell>");
                    sb.AppendLine($"    <Cell ss:StyleID=\"CellCurrency\"><Data ss:Type=\"Number\">{_model.TotalSalesReturn}</Data></Cell>");
                    sb.AppendLine($"    <Cell ss:StyleID=\"CellCurrency\"><Data ss:Type=\"Number\">{m.PurchaseAmount}</Data></Cell>");
                    sb.AppendLine($"    <Cell ss:StyleID=\"CellCurrency\"><Data ss:Type=\"Number\">{_model.TotalPurchaseReturn}</Data></Cell>");
                    sb.AppendLine($"    <Cell ss:StyleID=\"CellCurrency\"><Data ss:Type=\"Number\">{_model.HoldBillsValue}</Data></Cell>");
                    sb.AppendLine($"    <Cell ss:StyleID=\"CellCurrency\"><Data ss:Type=\"Number\">{_model.GrossProfit}</Data></Cell>");
                    sb.AppendLine($"    <Cell ss:StyleID=\"CellCurrency\"><Data ss:Type=\"Number\">{m.ExpenseAmount}</Data></Cell>");
                    sb.AppendLine($"    <Cell ss:StyleID=\"CellCurrencyBold\"><Data ss:Type=\"Number\">{m.NetProfitAmount}</Data></Cell>");
                    sb.AppendLine($"    <Cell ss:StyleID=\"CellPercent\"><Data ss:Type=\"String\">{profitMargin:N1}%</Data></Cell>");
                    sb.AppendLine($"    <Cell ss:StyleID=\"CellCurrency\"><Data ss:Type=\"Number\">{_model.NetTaxLiability}</Data></Cell>");
                    sb.AppendLine($"    <Cell ss:StyleID=\"CellCurrency\"><Data ss:Type=\"Number\">{_model.CashInHand}</Data></Cell>");
                    sb.AppendLine($"    <Cell ss:StyleID=\"CellCurrency\"><Data ss:Type=\"Number\">{_model.BankBalance}</Data></Cell>");
                    sb.AppendLine($"    <Cell ss:StyleID=\"CellCurrency\"><Data ss:Type=\"Number\">{_model.SupplierPayables}</Data></Cell>");
                    sb.AppendLine($"    <Cell ss:StyleID=\"CellCurrency\"><Data ss:Type=\"Number\">{_model.CustomerReceivables}</Data></Cell>");
                    sb.AppendLine($"    <Cell ss:StyleID=\"CellCurrency\"><Data ss:Type=\"Number\">{_model.DelayedCustomerReceivables30Days}</Data></Cell>");
                    sb.AppendLine($"    <Cell ss:StyleID=\"CellCurrency\"><Data ss:Type=\"Number\">{_model.DelayedSupplierPayables30Days}</Data></Cell>");
                    sb.AppendLine($"    <Cell ss:StyleID=\"CellCurrency\"><Data ss:Type=\"Number\">{_model.NetBusinessAsset}</Data></Cell>");
                    sb.AppendLine($"    <Cell ss:StyleID=\"CellCurrency\"><Data ss:Type=\"Number\">{_model.OwnerDrawings}</Data></Cell>");
                    sb.AppendLine($"    <Cell ss:StyleID=\"CellCurrency\"><Data ss:Type=\"Number\">{_model.CustomerBadDebts}</Data></Cell>");
                    sb.AppendLine($"    <Cell ss:StyleID=\"CellCurrency\"><Data ss:Type=\"Number\">{_model.SupplierWriteOffs}</Data></Cell>");
                    sb.AppendLine($"    <Cell ss:StyleID=\"CellCurrency\"><Data ss:Type=\"Number\">{_model.SupplierAdvanceBalance}</Data></Cell>");
                    sb.AppendLine($"    <Cell ss:StyleID=\"CellCurrency\"><Data ss:Type=\"Number\">{_model.CustomerAdvanceBalance}</Data></Cell>");
                    sb.AppendLine($"    <Cell ss:StyleID=\"CellInteger\"><Data ss:Type=\"Number\">{_model.DeletionCount}</Data></Cell>");
                    sb.AppendLine($"    <Cell ss:StyleID=\"CellInteger\"><Data ss:Type=\"Number\">{_model.PriceChangeCount}</Data></Cell>");
                    sb.AppendLine($"    <Cell ss:StyleID=\"CellInteger\"><Data ss:Type=\"Number\">{_model.StockAdjustmentCount}</Data></Cell>");
                    sb.AppendLine($"    <Cell ss:StyleID=\"CellCurrency\"><Data ss:Type=\"Number\">{_model.TotalManualBalance}</Data></Cell>");
                    sb.AppendLine($"    <Cell ss:StyleID=\"{sStyle}\"><Data ss:Type=\"String\">{(m.SalesGrowthPercent >= 0 ? "+" : "")}{m.SalesGrowthPercent:N1}%</Data></Cell>");
                    sb.AppendLine($"    <Cell ss:StyleID=\"{pStyle}\"><Data ss:Type=\"String\">{(m.NetProfitGrowthPercent >= 0 ? "+" : "")}{m.NetProfitGrowthPercent:N1}%</Data></Cell>");
                    sb.AppendLine("   </Row>");
                }
            }

            // Period Total Row
            sb.AppendLine("   <Row ss:Height=\"22\">");
            sb.AppendLine("    <Cell ss:StyleID=\"CellTotalLabel\"><Data ss:Type=\"String\">Selected Period Total</Data></Cell>");
            sb.AppendLine($"    <Cell ss:StyleID=\"CellTotal\"><Data ss:Type=\"Number\">{_model.TotalStockCostValue}</Data></Cell>");
            sb.AppendLine($"    <Cell ss:StyleID=\"CellTotal\"><Data ss:Type=\"Number\">{_model.StockProfitPotential}</Data></Cell>");
            sb.AppendLine($"    <Cell ss:StyleID=\"CellTotal\"><Data ss:Type=\"Number\">{_model.DeadStockValue}</Data></Cell>");
            sb.AppendLine($"    <Cell ss:StyleID=\"CellTotal\"><Data ss:Type=\"Number\">{_model.NegativeStockImpactValue}</Data></Cell>");
            sb.AppendLine($"    <Cell ss:StyleID=\"CellTotalCenter\"><Data ss:Type=\"Number\">{_model.NegativeStockItemCount}</Data></Cell>");
            sb.AppendLine($"    <Cell ss:StyleID=\"CellTotal\"><Data ss:Type=\"Number\">{_model.LossStockValue}</Data></Cell>");
            sb.AppendLine($"    <Cell ss:StyleID=\"CellTotal\"><Data ss:Type=\"Number\">{_model.ExtraStockValue}</Data></Cell>");
            sb.AppendLine($"    <Cell ss:StyleID=\"CellTotal\"><Data ss:Type=\"Number\">{_model.NetStockAdjustmentValue}</Data></Cell>");
            sb.AppendLine($"    <Cell ss:StyleID=\"CellTotalCenter\"><Data ss:Type=\"Number\">{_model.ExcessStockAlertCount}</Data></Cell>");
            sb.AppendLine($"    <Cell ss:StyleID=\"CellTotalCenter\"><Data ss:Type=\"Number\">{_model.LowStockAlertCount}</Data></Cell>");
            sb.AppendLine($"    <Cell ss:StyleID=\"CellTotalCenter\"><Data ss:Type=\"Number\">{_model.ReorderAlertCount}</Data></Cell>");
            sb.AppendLine($"    <Cell ss:StyleID=\"CellTotal\"><Data ss:Type=\"Number\">{_model.TotalSalesRevenue}</Data></Cell>");
            sb.AppendLine($"    <Cell ss:StyleID=\"CellTotal\"><Data ss:Type=\"Number\">{_model.TotalSalesReturn}</Data></Cell>");
            sb.AppendLine($"    <Cell ss:StyleID=\"CellTotal\"><Data ss:Type=\"Number\">{_model.TotalPurchases}</Data></Cell>");
            sb.AppendLine($"    <Cell ss:StyleID=\"CellTotal\"><Data ss:Type=\"Number\">{_model.TotalPurchaseReturn}</Data></Cell>");
            sb.AppendLine($"    <Cell ss:StyleID=\"CellTotal\"><Data ss:Type=\"Number\">{_model.HoldBillsValue}</Data></Cell>");
            sb.AppendLine($"    <Cell ss:StyleID=\"CellTotal\"><Data ss:Type=\"Number\">{_model.GrossProfit}</Data></Cell>");
            sb.AppendLine($"    <Cell ss:StyleID=\"CellTotal\"><Data ss:Type=\"Number\">{_model.TotalBusinessExpenses}</Data></Cell>");
            sb.AppendLine($"    <Cell ss:StyleID=\"CellTotal\"><Data ss:Type=\"Number\">{_model.ActualNetProfit}</Data></Cell>");
            sb.AppendLine($"    <Cell ss:StyleID=\"CellTotalCenter\"><Data ss:Type=\"String\">{_model.OperatingProfitMarginPercent:N1}%</Data></Cell>");
            sb.AppendLine($"    <Cell ss:StyleID=\"CellTotal\"><Data ss:Type=\"Number\">{_model.NetTaxLiability}</Data></Cell>");
            sb.AppendLine($"    <Cell ss:StyleID=\"CellTotal\"><Data ss:Type=\"Number\">{_model.CashInHand}</Data></Cell>");
            sb.AppendLine($"    <Cell ss:StyleID=\"CellTotal\"><Data ss:Type=\"Number\">{_model.BankBalance}</Data></Cell>");
            sb.AppendLine($"    <Cell ss:StyleID=\"CellTotal\"><Data ss:Type=\"Number\">{_model.SupplierPayables}</Data></Cell>");
            sb.AppendLine($"    <Cell ss:StyleID=\"CellTotal\"><Data ss:Type=\"Number\">{_model.CustomerReceivables}</Data></Cell>");
            sb.AppendLine($"    <Cell ss:StyleID=\"CellTotal\"><Data ss:Type=\"Number\">{_model.DelayedCustomerReceivables30Days}</Data></Cell>");
            sb.AppendLine($"    <Cell ss:StyleID=\"CellTotal\"><Data ss:Type=\"Number\">{_model.DelayedSupplierPayables30Days}</Data></Cell>");
            sb.AppendLine($"    <Cell ss:StyleID=\"CellTotal\"><Data ss:Type=\"Number\">{_model.NetBusinessAsset}</Data></Cell>");
            sb.AppendLine($"    <Cell ss:StyleID=\"CellTotal\"><Data ss:Type=\"Number\">{_model.OwnerDrawings}</Data></Cell>");
            sb.AppendLine($"    <Cell ss:StyleID=\"CellTotal\"><Data ss:Type=\"Number\">{_model.CustomerBadDebts}</Data></Cell>");
            sb.AppendLine($"    <Cell ss:StyleID=\"CellTotal\"><Data ss:Type=\"Number\">{_model.SupplierWriteOffs}</Data></Cell>");
            sb.AppendLine($"    <Cell ss:StyleID=\"CellTotal\"><Data ss:Type=\"Number\">{_model.SupplierAdvanceBalance}</Data></Cell>");
            sb.AppendLine($"    <Cell ss:StyleID=\"CellTotal\"><Data ss:Type=\"Number\">{_model.CustomerAdvanceBalance}</Data></Cell>");
            sb.AppendLine($"    <Cell ss:StyleID=\"CellTotalCenter\"><Data ss:Type=\"Number\">{_model.DeletionCount}</Data></Cell>");
            sb.AppendLine($"    <Cell ss:StyleID=\"CellTotalCenter\"><Data ss:Type=\"Number\">{_model.PriceChangeCount}</Data></Cell>");
            sb.AppendLine($"    <Cell ss:StyleID=\"CellTotalCenter\"><Data ss:Type=\"Number\">{_model.StockAdjustmentCount}</Data></Cell>");
            sb.AppendLine($"    <Cell ss:StyleID=\"CellTotal\"><Data ss:Type=\"Number\">{_model.TotalManualBalance}</Data></Cell>");
            sb.AppendLine("    <Cell ss:StyleID=\"CellTotalCenter\"><Data ss:Type=\"String\">-</Data></Cell>");
            sb.AppendLine("    <Cell ss:StyleID=\"CellTotalCenter\"><Data ss:Type=\"String\">-</Data></Cell>");
            sb.AppendLine("   </Row>");
            sb.AppendLine("  </Table>");
            sb.AppendLine(" </Worksheet>");

            // ═══════════════════════════════════════════════════════════════════
            // WORKSHEET 2: COMPLETE 37 KPI SUMMARY
            // ═══════════════════════════════════════════════════════════════════
            sb.AppendLine(" <Worksheet ss:Name=\"Executive Summary\">");
            sb.AppendLine("  <Table>");
            sb.AppendLine("   <Column ss:Width=\"55\"/>");  // SI No
            sb.AppendLine("   <Column ss:Width=\"240\"/>"); // Metric Name
            sb.AppendLine("   <Column ss:Width=\"130\"/>"); // Value
            sb.AppendLine("   <Column ss:Width=\"380\"/>"); // Business Notes

            sb.AppendLine("   <Row ss:Height=\"24\">");
            sb.AppendLine("    <Cell ss:StyleID=\"Title\"><Data ss:Type=\"String\">Executive Business KPI Dashboard — Complete 37 Metrics Summary</Data></Cell>");
            sb.AppendLine("   </Row>");
            sb.AppendLine("   <Row ss:Height=\"18\">");
            sb.AppendLine($"    <Cell ss:StyleID=\"Meta\"><Data ss:Type=\"String\">{EscapeXml(filterLabel)} | Generated: {_model.GeneratedAt:dd-MMM-yyyy hh:mm tt}</Data></Cell>");
            sb.AppendLine("   </Row>");
            sb.AppendLine("   <Row ss:Height=\"6\"/>");

            sb.AppendLine("   <Row ss:Height=\"24\">");
            sb.AppendLine("    <Cell ss:StyleID=\"HeaderSummary\"><Data ss:Type=\"String\">SI No</Data></Cell>");
            sb.AppendLine("    <Cell ss:StyleID=\"HeaderSummary\"><Data ss:Type=\"String\">Metric Name</Data></Cell>");
            sb.AppendLine("    <Cell ss:StyleID=\"HeaderSummary\"><Data ss:Type=\"String\">Value</Data></Cell>");
            sb.AppendLine("    <Cell ss:StyleID=\"HeaderSummary\"><Data ss:Type=\"String\">Business Context &amp; Notes</Data></Cell>");
            sb.AppendLine("   </Row>");

            var summaryList = new List<Tuple<int, string, string, string>>()
            {
                Tuple.Create(1, "Total Stock Value", FormatCurr(_model.TotalStockCostValue), $"Valued at Cost Price ({_model.TotalStockItemCount:N0} Items, {_model.TotalStockQuantity:N0} Units)"),
                Tuple.Create(2, "Stock Profit Potential", FormatCurr(_model.StockProfitPotential), $"Retail Value: {FormatCurr(_model.TotalStockRetailValue)}"),
                Tuple.Create(3, "Non-Moving / Dead Stock Value", FormatCurr(_model.DeadStockValue), $"{_model.DeadStockItemCount:N0} Inactive items with no sales in past 90 days"),
                Tuple.Create(4, "Negative Stock Impact", FormatCurr(_model.NegativeStockImpactValue), "Cost value distortion from negative stock"),
                Tuple.Create(5, "Negative Stock Items", $"{_model.NegativeStockItemCount} Items", $"Total Negative Quantity: {_model.NegativeStockTotalQty:N0}"),
                Tuple.Create(6, "Loss Stock (Out)", FormatCurr(_model.LossStockValue), _model.LossStockItemCount > 0 ? $"Stock Out ({_model.LossStockItemCount:N0} Items, {_model.LossStockQty:N2} Qty)" : $"Stock Out ({_model.LossStockQty:N2} Qty)"),
                Tuple.Create(7, "Extra Stock (In)", FormatCurr(_model.ExtraStockValue), _model.ExtraStockItemCount > 0 ? $"Stock In ({_model.ExtraStockItemCount:N0} Items, {_model.ExtraStockQty:N2} Qty)" : $"Stock In ({_model.ExtraStockQty:N2} Qty)"),
                Tuple.Create(8, "Net Stock Adjustment", FormatCurr(_model.NetStockAdjustmentValue), "Net Discrepancy Balance"),
                Tuple.Create(9, "Excess Stock Alert", $"{_model.ExcessStockAlertCount} Items", "Items above maximum inventory limits"),
                Tuple.Create(10, "Low Stock Alert", $"{_model.LowStockAlertCount} Items", "Items below minimum safety stock"),
                Tuple.Create(11, "Reorder Alert", $"{_model.ReorderAlertCount} Items", "Items at or below reorder level"),
                Tuple.Create(12, "Total Sales Revenue", FormatCurr(_model.TotalSalesRevenue), $"{_model.TotalSalesBillCount:N0} Bills Billed"),
                Tuple.Create(13, "Sales Return (Customer Returns)", FormatCurr(_model.TotalSalesReturn), $"{_model.TotalSalesReturnCount} Customer Return / Credit Vouchers"),
                Tuple.Create(14, "Total Purchases (Inward Stock)", FormatCurr(_model.TotalPurchases), $"{_model.TotalPurchasesBillCount:N0} Purchase Bills"),
                Tuple.Create(15, "Purchase Return (Vendor Returns)", FormatCurr(_model.TotalPurchaseReturn), $"{_model.TotalPurchaseReturnCount} Vendor Return / Debit Vouchers"),
                Tuple.Create(16, "Holded Items / Hold Bills", FormatCurr(_model.HoldBillsValue), $"{_model.HoldBillsCount} Suspended sales bills ({_model.HoldItemsCount:N0} items on hold)"),
                Tuple.Create(17, "Gross Profit & Margin %", FormatCurr(_model.GrossProfit), $"Gross Profit Margin: {_model.GrossProfitMarginPercent:N1}%"),
                Tuple.Create(18, "Total Business Expenses", FormatCurr(_model.TotalBusinessExpenses), $"Direct: {FormatCurr(_model.DirectExpenses)} | Indirect: {FormatCurr(_model.IndirectExpenses)}"),
                Tuple.Create(19, "Actual Net Profit", FormatCurr(_model.ActualNetProfit), $"Operating Margin: {_model.OperatingProfitMarginPercent:N2}%"),
                Tuple.Create(20, "Operating Profit Margin %", $"{_model.OperatingProfitMarginPercent:N2}%", "Net Profit / Sales Turnover"),
                Tuple.Create(21, "GST / Net Tax Liability", FormatCurr(_model.NetTaxLiability), $"Output GST: {FormatCurr(_model.OutputGstAmount)} | Input GST: {FormatCurr(_model.InputGstAmount)}"),
                Tuple.Create(22, "Cash in Hand", FormatCurr(_model.CashInHand), "Liquid cash available in tills and safe"),
                Tuple.Create(23, "Bank Balance", FormatCurr(_model.BankBalance), "Active commercial bank accounts balance"),
                Tuple.Create(24, "Vendor Outstanding", FormatCurr(_model.SupplierPayables), $"Owed to vendors across {_model.SupplierPayablesCount} bills"),
                Tuple.Create(25, "Customer Outstanding", FormatCurr(_model.CustomerReceivables), $"Outstanding dues from {_model.CustomerReceivablesCount} customer invoices"),
                Tuple.Create(26, "Delayed Customer Receivables (>30 Days)", FormatCurr(_model.DelayedCustomerReceivables30Days), $"{_model.DelayedCustomerCount30Days} High-Risk Invoices overdue"),
                Tuple.Create(27, "Delayed Supplier Payables (>30 Days)", FormatCurr(_model.DelayedSupplierPayables30Days), $"{_model.DelayedSupplierCount30Days} Vendor Invoices overdue"),
                Tuple.Create(28, "Net Business Asset (NBA)", FormatCurr(_model.NetBusinessAsset), $"Total Assets: {FormatCurr(_model.TotalAssets)} | Liabilities: {FormatCurr(_model.TotalLiabilities)}"),
                Tuple.Create(29, "Owner Drawings", FormatCurr(_model.OwnerDrawings), "Proprietor capital withdrawals"),
                Tuple.Create(30, "Customer Bad Debts", FormatCurr(_model.CustomerBadDebts), "Uncollectible receivables written off"),
                Tuple.Create(31, "Supplier Write-Offs", FormatCurr(_model.SupplierWriteOffs), "Vendor settlement discounts / write-offs"),
                Tuple.Create(32, "Supplier Advance / Overpayment", FormatCurr(_model.SupplierAdvanceBalance), "Advance payments & vendor debit balances"),
                Tuple.Create(33, "Customer Advance / Deposits", FormatCurr(_model.CustomerAdvanceBalance), "Advance deposits & customer credit balances"),
                Tuple.Create(34, "Deletion & Cancellation Logs", $"{_model.DeletionCount} Events", "Cancelled bills, deleted receipts & vouchers"),
                Tuple.Create(35, "Price Change Modifications", $"{_model.PriceChangeCount} Events", "Item Master price updates"),
                Tuple.Create(36, "Physical Stock Discrepancy Logs", $"{_model.StockAdjustmentCount} Adjustments", "Stock reconciliation entries"),
                Tuple.Create(37, "Manual Party Balance", FormatCurr(_model.TotalManualBalance), $"Cust: {FormatCurr(_model.ManualCustomerBalance)} | Supp: {FormatCurr(_model.ManualVendorBalance)} ({_model.ManualBalanceCount} Open Entries)"),
                Tuple.Create(38, "Cash In / Cash Out Flow", FormatCurr(_model.NetCashFlow), $"In: {FormatCurr(_model.TotalCashIn)} | Out: {FormatCurr(_model.TotalCashOut)} (Net)"),
                Tuple.Create(39, "Daily Cash vs Bank Sales (Tender Split)", FormatCurr((_model.DailyCashSales + _model.DailyBankSales) > 0 ? (_model.DailyCashSales + _model.DailyBankSales) : _model.TotalSalesRevenue), $"Cash: {FormatCurr(_model.DailyCashSales)} | Bank/UPI: {FormatCurr(_model.DailyBankSales)}"),
                Tuple.Create(40, "Counter Cash Shortage / Excess Tracker", _model.NetCashDifference == 0 ? "₹ 0.00 (Balanced)" : (_model.NetCashDifference < 0 ? $"- {FormatCurr(Math.Abs(_model.NetCashDifference))} (Shortage)" : $"+ {FormatCurr(_model.NetCashDifference)} (Excess)"), $"Expected: {FormatCurr(_model.TotalExpectedCash)} | Counted: {FormatCurr(_model.TotalCountedCash)} ({_model.TotalShiftClosingCount} Shifts)")
            };

            foreach (var item in summaryList)
            {
                sb.AppendLine("   <Row ss:Height=\"20\">");
                sb.AppendLine($"    <Cell ss:StyleID=\"CellCenter\"><Data ss:Type=\"Number\">{item.Item1}</Data></Cell>");
                sb.AppendLine($"    <Cell ss:StyleID=\"CellText\"><Data ss:Type=\"String\">{EscapeXml(item.Item2)}</Data></Cell>");
                sb.AppendLine($"    <Cell ss:StyleID=\"CellCurrencyBold\"><Data ss:Type=\"String\">{EscapeXml(item.Item3)}</Data></Cell>");
                sb.AppendLine($"    <Cell ss:StyleID=\"CellText\"><Data ss:Type=\"String\">{EscapeXml(item.Item4)}</Data></Cell>");
                sb.AppendLine("   </Row>");
            }

            sb.AppendLine("  </Table>");
            sb.AppendLine(" </Worksheet>");
            sb.AppendLine("</Workbook>");

            File.WriteAllText(filePath, sb.ToString(), Encoding.UTF8);
        }

        private static string EscapeXml(string input)
        {
            if (string.IsNullOrEmpty(input)) return string.Empty;
            return input
                .Replace("&", "&amp;")
                .Replace("<", "&lt;")
                .Replace(">", "&gt;")
                .Replace("\"", "&quot;")
                .Replace("'", "&apos;");
        }

        private void ExportHtml(string filePath)
        {
            var sb = new StringBuilder();
            sb.AppendLine("<!DOCTYPE html><html><head><meta charset='utf-8'><title>Executive Business KPI Report</title>");
            sb.AppendLine("<style>");
            sb.AppendLine("@page { size: landscape; margin: 10mm; }");
            sb.AppendLine("body { font-family: 'Segoe UI', -apple-system, BlinkMacSystemFont, Arial, sans-serif; background: #f8fafc; color: #0f172a; padding: 20px; line-height: 1.4; }");
            sb.AppendLine(".container { max-width: 100%; margin: 0 auto; background: #ffffff; padding: 24px; border-radius: 8px; box-shadow: 0 4px 12px rgba(0,0,0,0.06); }");
            sb.AppendLine("h1 { color: #0f274a; margin: 0 0 6px 0; font-size: 22px; font-weight: 700; }");
            sb.AppendLine(".meta { color: #64748b; font-size: 12px; margin-bottom: 20px; border-bottom: 1px solid #e2e8f0; padding-bottom: 8px; }");
            sb.AppendLine("h2 { color: #1e3a8a; font-size: 15px; margin-top: 20px; margin-bottom: 8px; border-bottom: 2px solid #3b82f6; padding-bottom: 4px; }");
            sb.AppendLine("table { width: 100%; border-collapse: collapse; margin-top: 6px; margin-bottom: 16px; font-size: 11px; }");
            sb.AppendLine("th, td { border: 1px solid #e2e8f0; padding: 6px 8px; text-align: left; }");
            sb.AppendLine("th { background: #1e40af; color: #ffffff; font-weight: 600; font-size: 11px; white-space: nowrap; }");
            sb.AppendLine("tr:nth-child(even) { background: #f8fafc; }");
            sb.AppendLine(".value { font-weight: 700; color: #0369a1; text-align: right; }");
            sb.AppendLine(".positive { color: #15803d; font-weight: 600; text-align: center; }");
            sb.AppendLine(".negative { color: #b91c1c; font-weight: 600; text-align: center; }");
            sb.AppendLine(".center { text-align: center; }");
            sb.AppendLine(".right { text-align: right; }");
            sb.AppendLine("</style></head><body><div class='container'>");

            string filterLabel = GetFilterLabel();
            sb.AppendLine("<h1>Executive Business KPI Cockpit — 43 Key Metrics &amp; EOD Reconciliation</h1>");
            sb.AppendLine($"<div class='meta'>{EscapeXml(filterLabel)} | Generated: <b>{_model.GeneratedAt:dd-MMM-yyyy hh:mm tt}</b></div>");

            // 1. Growth Performance Matrix
            sb.AppendLine("<h2>1. Growth Performance Matrix</h2>");
            sb.AppendLine("<div style='overflow-x:auto;'><table><tr>");
            sb.AppendLine("<th>Period</th><th>1.Stock</th><th>2.StkProfit</th><th>3.DeadStock</th><th>4.NegStk</th><th>5.NegItems</th><th>6.Loss</th><th>7.Extra</th><th>8.AdjBal</th><th>9.ExcAlert</th><th>10.LowAlert</th><th>11.Reorder</th><th>12.Sales</th><th>13.SalesRet</th><th>14.Purchases</th><th>15.PurchRet</th><th>16.HoldBills</th><th>17.GrossProfit</th><th>18.Expenses</th><th>19.NetProfit</th><th>20.OpMargin%</th><th>21.NetGST</th><th>22.Cash</th><th>23.Bank</th><th>24.VenOut</th><th>25.CustOut</th><th>26.DelayCust</th><th>27.DelaySupp</th><th>28.NBA</th><th>29.Drawings</th><th>30.BadDebt</th><th>31.WriteOff</th><th>32.SupAdvance</th><th>33.CustAdvance</th><th>34.Deletions</th><th>35.PriceChange</th><th>36.StockAdj</th><th>37.ManualBal</th><th>Sales Growth %</th><th>Profit Growth %</th></tr>");

            if (_model.MonthlyGrowthMatrix != null && _model.MonthlyGrowthMatrix.Count > 0)
            {
                foreach (var m in _model.MonthlyGrowthMatrix)
                {
                    decimal profitMargin = m.SalesAmount > 0 ? (m.NetProfitAmount / m.SalesAmount) * 100m : 0m;
                    string sColor = m.SalesGrowthPercent >= 0 ? "positive" : "negative";
                    string pColor = m.NetProfitGrowthPercent >= 0 ? "positive" : "negative";

                    sb.AppendLine($"<tr><td><b>{m.MonthName}</b></td><td class='right'>{FormatCurr(_model.TotalStockCostValue)}</td><td class='right'>{FormatCurr(_model.StockProfitPotential)}</td><td class='right'>{FormatCurr(_model.DeadStockValue)}</td><td class='right'>{FormatCurr(_model.NegativeStockImpactValue)}</td><td class='center'>{_model.NegativeStockItemCount}</td><td class='right'>{FormatCurr(_model.LossStockValue)}</td><td class='right'>{FormatCurr(_model.ExtraStockValue)}</td><td class='right'>{FormatCurr(_model.NetStockAdjustmentValue)}</td><td class='center'>{_model.ExcessStockAlertCount}</td><td class='center'>{_model.LowStockAlertCount}</td><td class='center'>{_model.ReorderAlertCount}</td><td class='right'>{FormatCurr(m.SalesAmount)}</td><td class='right'>{FormatCurr(_model.TotalSalesReturn)}</td><td class='right'>{FormatCurr(m.PurchaseAmount)}</td><td class='right'>{FormatCurr(_model.TotalPurchaseReturn)}</td><td class='right'>{FormatCurr(_model.HoldBillsValue)}</td><td class='right'>{FormatCurr(_model.GrossProfit)}</td><td class='right'>{FormatCurr(m.ExpenseAmount)}</td><td class='right' style='font-weight:700;'>{FormatCurr(m.NetProfitAmount)}</td><td class='center'>{profitMargin:N1}%</td><td class='right'>{FormatCurr(_model.NetTaxLiability)}</td><td class='right'>{FormatCurr(_model.CashInHand)}</td><td class='right'>{FormatCurr(_model.BankBalance)}</td><td class='right'>{FormatCurr(_model.SupplierPayables)}</td><td class='right'>{FormatCurr(_model.CustomerReceivables)}</td><td class='right'>{FormatCurr(_model.DelayedCustomerReceivables30Days)}</td><td class='right'>{FormatCurr(_model.DelayedSupplierPayables30Days)}</td><td class='right'>{FormatCurr(_model.NetBusinessAsset)}</td><td class='right'>{FormatCurr(_model.OwnerDrawings)}</td><td class='right'>{FormatCurr(_model.CustomerBadDebts)}</td><td class='right'>{FormatCurr(_model.SupplierWriteOffs)}</td><td class='right'>{FormatCurr(_model.SupplierAdvanceBalance)}</td><td class='right'>{FormatCurr(_model.CustomerAdvanceBalance)}</td><td class='center'>{_model.DeletionCount}</td><td class='center'>{_model.PriceChangeCount}</td><td class='center'>{_model.StockAdjustmentCount}</td><td class='right'>{FormatCurr(_model.TotalManualBalance)}</td><td class='{sColor}'>{(m.SalesGrowthPercent >= 0 ? "+" : "")}{m.SalesGrowthPercent:N1}%</td><td class='{pColor}'>{(m.NetProfitGrowthPercent >= 0 ? "+" : "")}{m.NetProfitGrowthPercent:N1}%</td></tr>");
                }
            }
            sb.AppendLine("</table></div>");

            // 2. Complete 43 Business KPI Summary
            sb.AppendLine("<h2>2. Complete 43 Business KPI Summary</h2>");
            sb.AppendLine("<table><tr><th style='width:50px;'>#</th><th>Metric Name</th><th style='text-align:right;'>Value</th><th>Business Context & Notes</th></tr>");
            sb.AppendLine($"<tr><td>1</td><td>Total Stock Value</td><td class='value'>{FormatCurr(_model.TotalStockCostValue)}</td><td>Valued at Cost Price ({_model.TotalStockItemCount:N0} Items, {_model.TotalStockQuantity:N0} Units)</td></tr>");
            sb.AppendLine($"<tr><td>2</td><td>Stock Profit Potential</td><td class='value'>{FormatCurr(_model.StockProfitPotential)}</td><td>Retail Value: {FormatCurr(_model.TotalStockRetailValue)}</td></tr>");
            sb.AppendLine($"<tr><td>3</td><td>Non-Moving / Dead Stock Value</td><td class='value'>{FormatCurr(_model.DeadStockValue)}</td><td>{_model.DeadStockItemCount:N0} Inactive items with no sales in past 90 days</td></tr>");
            sb.AppendLine($"<tr><td>4</td><td>Negative Stock Impact</td><td class='value'>{FormatCurr(_model.NegativeStockImpactValue)}</td><td>Cost value distortion from negative stock</td></tr>");
            sb.AppendLine($"<tr><td>5</td><td>Negative Stock Items</td><td class='value'>{_model.NegativeStockItemCount} Items</td><td>Total Negative Quantity: {_model.NegativeStockTotalQty:N0}</td></tr>");
            sb.AppendLine($"<tr><td>6</td><td>Loss Stock (Out)</td><td class='value'>{FormatCurr(_model.LossStockValue)}</td><td>{(_model.LossStockItemCount > 0 ? $"Stock Out ({_model.LossStockItemCount:N0} Items, {_model.LossStockQty:N2} Qty)" : $"Stock Out ({_model.LossStockQty:N2} Qty)")}</td></tr>");
            sb.AppendLine($"<tr><td>7</td><td>Extra Stock (In)</td><td class='value'>{FormatCurr(_model.ExtraStockValue)}</td><td>{(_model.ExtraStockItemCount > 0 ? $"Stock In ({_model.ExtraStockItemCount:N0} Items, {_model.ExtraStockQty:N2} Qty)" : $"Stock In ({_model.ExtraStockQty:N2} Qty)")}</td></tr>");
            sb.AppendLine($"<tr><td>8</td><td>Net Stock Adjustment</td><td class='value'>{FormatCurr(_model.NetStockAdjustmentValue)}</td><td>Net Discrepancy Balance</td></tr>");
            sb.AppendLine($"<tr><td>9</td><td>Excess Stock Alert</td><td class='value'>{_model.ExcessStockAlertCount} Items</td><td>Items above maximum inventory limits</td></tr>");
            sb.AppendLine($"<tr><td>10</td><td>Low Stock Alert</td><td class='value'>{_model.LowStockAlertCount} Items</td><td>Items below minimum safety stock</td></tr>");
            sb.AppendLine($"<tr><td>11</td><td>Reorder Alert</td><td class='value'>{_model.ReorderAlertCount} Items</td><td>Items at or below reorder level</td></tr>");
            sb.AppendLine($"<tr><td>12</td><td>Total Sales Revenue</td><td class='value'>{FormatCurr(_model.TotalSalesRevenue)}</td><td>{_model.TotalSalesBillCount:N0} Bills Billed</td></tr>");
            sb.AppendLine($"<tr><td>13</td><td>Cost of Goods Sold (COGS)</td><td class='value'>{FormatCurr(_model.CostOfGoodsSold)}</td><td>Cost of sold merchandise</td></tr>");
            sb.AppendLine($"<tr><td>14</td><td>Sales Return (Customer Returns)</td><td class='value'>{FormatCurr(_model.TotalSalesReturn)}</td><td>{_model.TotalSalesReturnCount} Customer Return / Credit Vouchers</td></tr>");
            sb.AppendLine($"<tr><td>15</td><td>Total Purchases (Inward Stock)</td><td class='value'>{FormatCurr(_model.TotalPurchases)}</td><td>{_model.TotalPurchasesBillCount:N0} Purchase Bills</td></tr>");
            sb.AppendLine($"<tr><td>16</td><td>Purchase Return (Vendor Returns)</td><td class='value'>{FormatCurr(_model.TotalPurchaseReturn)}</td><td>{_model.TotalPurchaseReturnCount} Vendor Return / Debit Vouchers</td></tr>");
            sb.AppendLine($"<tr><td>17</td><td>Holded Items / Hold Bills</td><td class='value'>{FormatCurr(_model.HoldBillsValue)}</td><td>{_model.HoldBillsCount} Suspended sales bills ({_model.HoldItemsCount:N0} items on hold)</td></tr>");
            sb.AppendLine($"<tr><td>18</td><td>Gross Profit & Margin %</td><td class='value'>{FormatCurr(_model.GrossProfit)}</td><td>Gross Profit Margin: {_model.GrossProfitMarginPercent:N1}%</td></tr>");
            sb.AppendLine($"<tr><td>19</td><td>Total Business Expenses</td><td class='value'>{FormatCurr(_model.TotalBusinessExpenses)}</td><td>Direct: {FormatCurr(_model.DirectExpenses)} | Indirect: {FormatCurr(_model.IndirectExpenses)}</td></tr>");
            sb.AppendLine($"<tr><td>20</td><td>Actual Net Profit</td><td class='value'>{FormatCurr(_model.ActualNetProfit)}</td><td>Operating Margin: {_model.OperatingProfitMarginPercent:N2}%</td></tr>");
            sb.AppendLine($"<tr><td>21</td><td>Operating Profit Margin %</td><td class='value'>{_model.OperatingProfitMarginPercent:N2}%</td><td>Net Profit / Sales Turnover</td></tr>");
            sb.AppendLine($"<tr><td>22</td><td>GST / Net Tax Liability</td><td class='value'>{FormatCurr(_model.NetTaxLiability)}</td><td>Output GST: {FormatCurr(_model.OutputGstAmount)} | Input GST: {FormatCurr(_model.InputGstAmount)}</td></tr>");
            sb.AppendLine($"<tr><td>23</td><td>Cash in Hand</td><td class='value'>{FormatCurr(_model.CashInHand)}</td><td>Liquid cash available in tills and safe</td></tr>");
            sb.AppendLine($"<tr><td>24</td><td>Bank Balance</td><td class='value'>{FormatCurr(_model.BankBalance)}</td><td>Active commercial bank accounts balance</td></tr>");
            sb.AppendLine($"<tr><td>25</td><td>Vendor Outstanding</td><td class='value'>{FormatCurr(_model.SupplierPayables)}</td><td>Owed to vendors across {_model.SupplierPayablesCount} bills</td></tr>");
            sb.AppendLine($"<tr><td>26</td><td>Customer Outstanding</td><td class='value'>{FormatCurr(_model.CustomerReceivables)}</td><td>Outstanding dues from {_model.CustomerReceivablesCount} customer invoices</td></tr>");
            sb.AppendLine($"<tr><td>27</td><td>Delayed Customer Receivables (>30 Days)</td><td class='value'>{FormatCurr(_model.DelayedCustomerReceivables30Days)}</td><td>{_model.DelayedCustomerCount30Days} High-Risk Invoices overdue</td></tr>");
            sb.AppendLine($"<tr><td>28</td><td>Delayed Supplier Payables (>30 Days)</td><td class='value'>{FormatCurr(_model.DelayedSupplierPayables30Days)}</td><td>{_model.DelayedSupplierCount30Days} Vendor Invoices overdue</td></tr>");
            sb.AppendLine($"<tr><td>29</td><td>Net Business Asset (NBA)</td><td class='value'>{FormatCurr(_model.NetBusinessAsset)}</td><td>Total Assets: {FormatCurr(_model.TotalAssets)} | Liabilities: {FormatCurr(_model.TotalLiabilities)}</td></tr>");
            sb.AppendLine($"<tr><td>30</td><td>Owner Drawings</td><td class='value'>{FormatCurr(_model.OwnerDrawings)}</td><td>Proprietor capital withdrawals</td></tr>");
            sb.AppendLine($"<tr><td>31</td><td>Customer Bad Debts</td><td class='value'>{FormatCurr(_model.CustomerBadDebts)}</td><td>Uncollectible receivables written off</td></tr>");
            sb.AppendLine($"<tr><td>32</td><td>Supplier Write-Offs</td><td class='value'>{FormatCurr(_model.SupplierWriteOffs)}</td><td>Vendor settlement discounts / write-offs</td></tr>");
            sb.AppendLine($"<tr><td>33</td><td>Supplier Advance / Overpayment</td><td class='value'>{FormatCurr(_model.SupplierAdvanceBalance)}</td><td>Advance payments & vendor debit balances</td></tr>");
            sb.AppendLine($"<tr><td>34</td><td>Customer Advance / Deposits</td><td class='value'>{FormatCurr(_model.CustomerAdvanceBalance)}</td><td>Advance deposits & customer credit balances</td></tr>");
            sb.AppendLine($"<tr><td>35</td><td>Deletion & Cancellation Logs</td><td class='value'>{_model.DeletionCount} Events</td><td>Cancelled bills, deleted receipts & vouchers</td></tr>");
            sb.AppendLine($"<tr><td>36</td><td>Price Change Modifications</td><td class='value'>{_model.PriceChangeCount} Events</td><td>Item Master price updates</td></tr>");
            sb.AppendLine($"<tr><td>37</td><td>Physical Stock Discrepancy Logs</td><td class='value'>{_model.StockAdjustmentCount} Adjustments</td><td>Stock reconciliation entries</td></tr>");
            sb.AppendLine($"<tr><td>38</td><td>Manual Party Balance</td><td class='value'>{FormatCurr(_model.TotalManualBalance)}</td><td>Cust: {FormatCurr(_model.ManualCustomerBalance)} | Supp: {FormatCurr(_model.ManualVendorBalance)} ({_model.ManualBalanceCount} Open Entries)</td></tr>");
            sb.AppendLine($"<tr><td>39</td><td>Cash In / Cash Out Flow</td><td class='value'>{FormatCurr(_model.NetCashFlow)}</td><td>In: {FormatCurr(_model.TotalCashIn)} | Out: {FormatCurr(_model.TotalCashOut)} (Net)</td></tr>");
            sb.AppendLine($"<tr><td>40</td><td>Daily Cash vs Bank Sales</td><td class='value'>{FormatCurr((_model.DailyCashSales + _model.DailyBankSales + _model.DailyCreditSales) > 0 ? (_model.DailyCashSales + _model.DailyBankSales + _model.DailyCreditSales) : _model.TotalSalesRevenue)}</td><td>Cash: {FormatCurr(_model.DailyCashSales)} | Bank/UPI: {FormatCurr(_model.DailyBankSales)}</td></tr>");
            sb.AppendLine($"<tr><td>41</td><td>Counter Cash Shortage / Excess</td><td class='value' style='color:{(_model.NetCashDifference < 0 ? "#dc2626" : "#16a34a")};'>{(_model.NetCashDifference == 0 ? "₹ 0.00 (Balanced)" : (_model.NetCashDifference < 0 ? $"- {FormatCurr(Math.Abs(_model.NetCashDifference))} (Shortage)" : $"+ {FormatCurr(_model.NetCashDifference)} (Excess)"))}</td><td>Expected: {FormatCurr(_model.TotalExpectedCash)} | Counted: {FormatCurr(_model.TotalCountedCash)} ({_model.TotalShiftClosingCount} Shifts)</td></tr>");
            sb.AppendLine($"<tr><td>42</td><td>Date-wise Reports Hub</td><td class='value'>8 Reports</td><td>Date-wise Purchase, Sales, Stock Adj, Profit, Expense, Item Stock, Customer & Vendor Payments</td></tr>");
            sb.AppendLine($"<tr><td>43</td><td>Daily Financial Movement</td><td class='value'>{FormatCurr(_model.TotalAssets)}</td><td>Daily 12 AM closing valuations (Assets: {FormatCurr(_model.TotalAssets)} | Liab: {FormatCurr(_model.TotalLiabilities)})</td></tr>");
            sb.AppendLine("</table>");

            sb.AppendLine("</div></body></html>");
            File.WriteAllText(filePath, sb.ToString(), Encoding.UTF8);
        }

        private void ExportCsv(string filePath)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"# Filter: {GetFilterLabel()} | Generated: {_model.GeneratedAt:dd-MMM-yyyy hh:mm tt}");
            sb.AppendLine("SI No,Metric Name,Value,Notes");
            sb.AppendLine($"1,Total Stock Value,\"{_model.TotalStockCostValue:N2}\",At Cost Price ({_model.TotalStockItemCount} Items, {_model.TotalStockQuantity} Units)");
            sb.AppendLine($"2,Stock Profit Potential,\"{_model.StockProfitPotential:N2}\",Retail Value: {_model.TotalStockRetailValue:N2}");
            sb.AppendLine($"3,Non-Moving / Dead Stock Value,\"{_model.DeadStockValue:N2}\",Inactive Items: {_model.DeadStockItemCount}");
            sb.AppendLine($"4,Negative Stock Impact,\"{_model.NegativeStockImpactValue:N2}\",Cost Value Distortion");
            sb.AppendLine($"5,Negative Stock Items,\"{_model.NegativeStockItemCount}\",Total Qty: {_model.NegativeStockTotalQty:N0}");
            sb.AppendLine($"6,Loss Stock (Out),\"{_model.LossStockValue:N2}\",{(_model.LossStockItemCount > 0 ? $"Stock Out ({_model.LossStockItemCount:N0} Items | {_model.LossStockQty:N2} Qty)" : $"Out Qty: {_model.LossStockQty:N2}")}");
            sb.AppendLine($"7,Extra Stock (In),\"{_model.ExtraStockValue:N2}\",{(_model.ExtraStockItemCount > 0 ? $"Stock In ({_model.ExtraStockItemCount:N0} Items | {_model.ExtraStockQty:N2} Qty)" : $"In Qty: {_model.ExtraStockQty:N2}")}");
            sb.AppendLine($"8,Net Stock Adjustment,\"{_model.NetStockAdjustmentValue:N2}\",Net Variance");
            sb.AppendLine($"9,Excess Stock Alert,\"{_model.ExcessStockAlertCount}\",Over Max Limit");
            sb.AppendLine($"10,Low Stock Alert,\"{_model.LowStockAlertCount}\",Below Min Limit");
            sb.AppendLine($"11,Reorder Alert,\"{_model.ReorderAlertCount}\",Reorder Needed");
            sb.AppendLine($"12,Total Sales Revenue,\"{_model.TotalSalesRevenue:N2}\",Bills: {_model.TotalSalesBillCount}");
            sb.AppendLine($"13,Cost of Goods Sold (COGS),\"{_model.CostOfGoodsSold:N2}\",Cost of sold merchandise");
            sb.AppendLine($"14,Sales Return (Customer Returns),\"{_model.TotalSalesReturn:N2}\",Return Count: {_model.TotalSalesReturnCount}");
            sb.AppendLine($"15,Total Purchases (Inward Stock),\"{_model.TotalPurchases:N2}\",Purchase Bills: {_model.TotalPurchasesBillCount}");
            sb.AppendLine($"16,Purchase Return (Vendor Returns),\"{_model.TotalPurchaseReturn:N2}\",Return Count: {_model.TotalPurchaseReturnCount}");
            sb.AppendLine($"17,Holded Items / Hold Bills,\"{_model.HoldBillsValue:N2}\",Bills: {_model.HoldBillsCount} | Items: {_model.HoldItemsCount:N0}");
            sb.AppendLine($"18,Gross Profit & Margin %,\"{_model.GrossProfit:N2}\",Gross Margin: {_model.GrossProfitMarginPercent:N1}%");
            sb.AppendLine($"19,Total Business Expenses,\"{_model.TotalBusinessExpenses:N2}\",Direct: {_model.DirectExpenses:N2}, Indir: {_model.IndirectExpenses:N2}");
            sb.AppendLine($"20,Actual Net Profit,\"{_model.ActualNetProfit:N2}\",Margin: {_model.OperatingProfitMarginPercent:N2}%");
            sb.AppendLine($"21,Operating Profit Margin %,\"{_model.OperatingProfitMarginPercent:N2}%\",Net Margin");
            sb.AppendLine($"22,GST / Net Tax Liability,\"{_model.NetTaxLiability:N2}\",Out: {_model.OutputGstAmount:N2}, In: {_model.InputGstAmount:N2}");
            sb.AppendLine($"23,Cash in Hand,\"{_model.CashInHand:N2}\",Counter & Safe Cash");
            sb.AppendLine($"24,Bank Balance,\"{_model.BankBalance:N2}\",Active Bank Accounts");
            sb.AppendLine($"25,Vendor Outstanding,\"{_model.SupplierPayables:N2}\",Bills Count: {_model.SupplierPayablesCount}");
            sb.AppendLine($"26,Customer Outstanding,\"{_model.CustomerReceivables:N2}\",Invoices Count: {_model.CustomerReceivablesCount}");
            sb.AppendLine($"27,Delayed Customer Receivables (>30 Days),\"{_model.DelayedCustomerReceivables30Days:N2}\",Count: {_model.DelayedCustomerCount30Days}");
            sb.AppendLine($"28,Delayed Supplier Payables (>30 Days),\"{_model.DelayedSupplierPayables30Days:N2}\",Count: {_model.DelayedSupplierCount30Days}");
            sb.AppendLine($"29,Net Business Asset (NBA),\"{_model.NetBusinessAsset:N2}\",Assets: {_model.TotalAssets:N2} | Liab: {_model.TotalLiabilities:N2}");
            sb.AppendLine($"30,Owner Drawings,\"{_model.OwnerDrawings:N2}\",Capital Withdrawals");
            sb.AppendLine($"31,Customer Bad Debts,\"{_model.CustomerBadDebts:N2}\",Written Off");
            sb.AppendLine($"32,Supplier Write-Offs,\"{_model.SupplierWriteOffs:N2}\",Discounts Settled");
            sb.AppendLine($"33,Supplier Advance / Overpayment,\"{_model.SupplierAdvanceBalance:N2}\",Debit Balances");
            sb.AppendLine($"34,Customer Advance / Deposits,\"{_model.CustomerAdvanceBalance:N2}\",Credit Balances");
            sb.AppendLine($"35,Deletion & Cancellation Logs,\"{_model.DeletionCount}\",Deleted Bills/Vouchers");
            sb.AppendLine($"36,Price Change Modifications,\"{_model.PriceChangeCount}\",Item Master Edits");
            sb.AppendLine($"37,Physical Stock Discrepancy Logs,\"{_model.StockAdjustmentCount}\",Stock Adjustments");
            sb.AppendLine($"38,Manual Party Balance,\"{_model.TotalManualBalance:N2}\",Cust: {_model.ManualCustomerBalance:N2} | Supp: {_model.ManualVendorBalance:N2} (Entries: {_model.ManualBalanceCount})");
            sb.AppendLine($"39,Cash In / Cash Out Flow,\"{_model.NetCashFlow:N2}\",In: {_model.TotalCashIn:N2} | Out: {_model.TotalCashOut:N2} (Net)");
            sb.AppendLine($"40,Daily Cash vs Bank Sales,\"{((_model.DailyCashSales + _model.DailyBankSales + _model.DailyCreditSales) > 0 ? (_model.DailyCashSales + _model.DailyBankSales + _model.DailyCreditSales) : _model.TotalSalesRevenue):N2}\",Cash: {_model.DailyCashSales:N2} | Bank/UPI: {_model.DailyBankSales:N2}");
            sb.AppendLine($"41,Counter Cash Shortage / Excess,\"{(_model.NetCashDifference == 0 ? "0.00 (Balanced)" : (_model.NetCashDifference < 0 ? $"-{Math.Abs(_model.NetCashDifference):N2} (Shortage)" : $"+{_model.NetCashDifference:N2} (Excess)"))}\",Expected: {_model.TotalExpectedCash:N2} | Counted: {_model.TotalCountedCash:N2}");
            sb.AppendLine($"42,Date-wise Reports Hub,\"8 Reports\",Date-wise Sales/Purchase/Stock/Expense/Payments");
            sb.AppendLine($"43,Daily Financial Movement,\"{_model.TotalAssets:N2}\",Daily 12 AM closing valuations (Assets: {_model.TotalAssets:N2} | Liab: {_model.TotalLiabilities:N2})");

            // Growth Matrix in CSV
            sb.AppendLine();
            sb.AppendLine("Growth Performance Matrix");
            sb.AppendLine("Period,1.Stock,2.StkProfit,3.DeadStock,4.NegStk,5.NegItems,6.Loss,7.Extra,8.AdjBal,9.ExcAlert,10.LowAlert,11.Reorder,12.Sales,13.SalesRet,14.Purchases,15.PurchRet,16.HoldBills,17.GrossProfit,18.Expenses,19.NetProfit,20.OpMargin%,21.NetGST,22.Cash,23.Bank,24.VenOut,25.CustOut,26.DelayCust,27.DelaySupp,28.NBA,29.Drawings,30.BadDebt,31.WriteOff,32.SupAdvance,33.CustAdvance,34.Deletions,35.PriceChange,36.StockAdj,37.ManualBal,Sales Growth %,Profit Growth %");

            if (_model.MonthlyGrowthMatrix != null && _model.MonthlyGrowthMatrix.Count > 0)
            {
                foreach (var m in _model.MonthlyGrowthMatrix)
                {
                    decimal profitMargin = m.SalesAmount > 0 ? (m.NetProfitAmount / m.SalesAmount) * 100m : 0m;
                    sb.AppendLine($"\"{m.MonthName}\",\"{_model.TotalStockCostValue:N2}\",\"{_model.StockProfitPotential:N2}\",\"{_model.DeadStockValue:N2}\",\"{_model.NegativeStockImpactValue:N2}\",{_model.NegativeStockItemCount},\"{_model.LossStockValue:N2}\",\"{_model.ExtraStockValue:N2}\",\"{_model.NetStockAdjustmentValue:N2}\",{_model.ExcessStockAlertCount},{_model.LowStockAlertCount},{_model.ReorderAlertCount},\"{m.SalesAmount:N2}\",\"{_model.TotalSalesReturn:N2}\",\"{m.PurchaseAmount:N2}\",\"{_model.TotalPurchaseReturn:N2}\",\"{_model.HoldBillsValue:N2}\",\"{_model.GrossProfit:N2}\",\"{m.ExpenseAmount:N2}\",\"{m.NetProfitAmount:N2}\",\"{profitMargin:N1}%\",\"{_model.NetTaxLiability:N2}\",\"{_model.CashInHand:N2}\",\"{_model.BankBalance:N2}\",\"{_model.SupplierPayables:N2}\",\"{_model.CustomerReceivables:N2}\",\"{_model.DelayedCustomerReceivables30Days:N2}\",\"{_model.DelayedSupplierPayables30Days:N2}\",\"{_model.NetBusinessAsset:N2}\",\"{_model.OwnerDrawings:N2}\",\"{_model.CustomerBadDebts:N2}\",\"{_model.SupplierWriteOffs:N2}\",\"{_model.SupplierAdvanceBalance:N2}\",\"{_model.CustomerAdvanceBalance:N2}\",{_model.DeletionCount},{_model.PriceChangeCount},{_model.StockAdjustmentCount},\"{_model.TotalManualBalance:N2}\",\"{m.SalesGrowthPercent:N1}%\",\"{m.NetProfitGrowthPercent:N1}%\"");
                }
            }
            File.WriteAllText(filePath, sb.ToString(), Encoding.UTF8);
        }

        private string GetFilterLabel()
        {
            string periodLabel = _model.FromDate <= new DateTime(1990, 1, 1) ? $"All Time (Up to {_model.ToDate:dd-MMM-yyyy})" : $"{_model.FromDate:dd-MMM-yyyy} to {_model.ToDate:dd-MMM-yyyy}";
            var filters = new List<string> { $"Period: {periodLabel}" };
            if (!string.IsNullOrEmpty(_model.GroupName))
            {
                filters.Add($"Group: {_model.GroupName}");
            }
            if (!string.IsNullOrEmpty(_model.CategoryName))
            {
                filters.Add($"Category: {_model.CategoryName}");
            }
            return string.Join(" | ", filters);
        }

        private string FormatCurr(decimal val)
        {
            if (val < 0)
                return "-₹ " + Math.Abs(val).ToString("N2", _culture);
            return "₹ " + val.ToString("N2", _culture);
        }
    }
}
