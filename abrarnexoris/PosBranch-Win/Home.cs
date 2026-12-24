using ModelClass;
using ModelClass.Report;
using PosBranch_Win.Accounts;
using PosBranch_Win.Master;
using PosBranch_Win.Reports.SalesReports;
using PosBranch_Win.Transaction;
using PosBranch_Win.Utilities;
using PosBranch_Win.Settings;
using Repository;
using Repository.SettingsRepo;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Linq;

namespace PosBranch_Win
{
    public partial class Home : Form
    {
        private int childFormNumber = 0;
        private bool isCtrlPressed = false;
        private bool isF2Pressed = false;
        private bool isShiftPressed = false;
        // Track close button rectangles for each tab
        private Dictionary<int, Rectangle> closeButtonRects = new Dictionary<int, Rectangle>();
        private int closeHotTrackTab = -1; // No hot-tracking initially
        private int tabHoverIndex = -1;    // Track which tab is being hovered
        private bool enableTabScrolling = true; // Enable tab scrolling feature
        private Timer scrollTimer = new Timer(); // Timer for smooth scrolling
        private int scrollDirection = 0; // 0 = none, -1 = left, 1 = right
        private string _lastActivatedToolKey = null; // Track which toolbar key opened the current form
        private bool _openingFromFavourite = false; // When true, allow duplicate form instances
        private Timer closingAlertTimer = new Timer();
        private bool closingAlertShown = false;
        private bool closingRequiredAlertShown = false;
        public bool IsLoggingOff { get; set; } = false;

        // Report Navigator fields
        private Infragistics.Win.UltraWinExplorerBar.UltraExplorerBar ultraExplorerBarReportNavigator;
        private Panel panelReportNavigatorWrapper;
        private bool _isReportNavigatorVisible = false;
        private bool _isReportNavigatorPinned = false;
        private Panel _reportNavigatorPinButton;
        private const string CashInHandReportCategory = "Cash in Hand";
        private ReportNavigatorDefinition[] _scopedNavigatorReports;
        private string _activeReportNavigatorItemKey = null;

        private sealed class ReportNavigatorDefinition
        {
            public string Category { get; private set; }
            public string Text { get; private set; }
            public string Key { get; private set; }
            public string ActionKey { get; private set; }
            public bool IsReturnReport { get; }

            public ReportNavigatorDefinition(string category, string text, string key, string actionKey = null, bool isReturnReport = false)
            {
                Category = category;
                Text = text;
                Key = key;
                ActionKey = string.IsNullOrEmpty(actionKey) ? key : actionKey;
                IsReturnReport = isReturnReport;
            }
        }

        private static readonly ReportNavigatorDefinition[] ReportNavigatorDefinitions = new[]
        {
            new ReportNavigatorDefinition("Item", "Stock Listing", "StockListingReport"),
            new ReportNavigatorDefinition("Item", "Item Report", "ItemReport"),
            new ReportNavigatorDefinition("Item", "Stock Report Advanced", "StockReportAdv", "StockReport"),
            new ReportNavigatorDefinition("Item", "Inventory Audit Trail", "AuditTrail"),
            new ReportNavigatorDefinition("Item", "Stock Valuation Report", "StockValuationReport"),
            new ReportNavigatorDefinition("Item", "Low Stock Alert Report", "LowStockAlertReport"),
            new ReportNavigatorDefinition("Item", "Stock Adjustment Report", "StockAdjustmentReport"),
            new ReportNavigatorDefinition("Item", "Stock Adjustment Audit Report", "StockAdjustmentAuditReport"),
            new ReportNavigatorDefinition("Item", "Date-wise Stock Adjustment Report", "DatewiseStockAdjustmentReport"),
            new ReportNavigatorDefinition("Item", "Date-wise Item Stock Report", "DatewiseItemStockReport"),
            new ReportNavigatorDefinition("Item", "Inactive Items Report", "InactiveItemsReport"),
            new ReportNavigatorDefinition("Sales", "Sales Details", "Sales Details"),
            new ReportNavigatorDefinition("Sales", "Sales Audit Report", "SalesAuditReport"),
            new ReportNavigatorDefinition("Sales", "Item-wise Sales Summary", "ItemwiseSalesSummaryReport"),
            new ReportNavigatorDefinition("Sales", "Customer-wise Sales Summary", "CustomerwiseSalesSummaryReport"),
            new ReportNavigatorDefinition("Sales", "Salesman-wise Sales Summary", "SalesmanwiseSalesSummaryReport"),
            new ReportNavigatorDefinition("Sales", "Sales Return Report", "SalesReturnReport", "SalesReturn", isReturnReport: true),
            new ReportNavigatorDefinition("Sales", "Sales Return Audit Report", "SalesReturnAuditReport", isReturnReport: true),
            new ReportNavigatorDefinition("Sales", "Sales Profit", "SalesProfit"),
            new ReportNavigatorDefinition("Sales", "Salesman Incentive Report", "SalesmanIncentiveReport"),
            new ReportNavigatorDefinition("Sales", "Salesman Stock Report", "SalesmanStockReport"),
            new ReportNavigatorDefinition("Sales", "Salesman Report", "SalesmanGroupItemReport"),
            new ReportNavigatorDefinition("Sales", "Sales Hold Report", "SalesHoldReport"),
            new ReportNavigatorDefinition("Sales", "Daily Sales", "DSales"),
            new ReportNavigatorDefinition("Sales", "Counter Report", "CounterReport"),
            new ReportNavigatorDefinition("Sales", "Date-wise Sales Report", "DatewiseSalesReport"),
            new ReportNavigatorDefinition("Sales", "Black Item Sales Report", "BlackItemSalesReport"),

            new ReportNavigatorDefinition("Sales", "Date-wise Sales Return Report", "DatewiseSalesReturnReport", isReturnReport: true),
            new ReportNavigatorDefinition("Sales", "Date-wise Profit Report", "DatewiseProfitReport"),
            new ReportNavigatorDefinition("Sales", "Date-wise Customer Payment Report", "DatewiseCustomerPaymentReport"),
            new ReportNavigatorDefinition("Sales", "Sales Quotations Register", "SalesQuotationRegister"),
            new ReportNavigatorDefinition("Purchase", "Purchase Details", "Purchase Details"),
            new ReportNavigatorDefinition("Purchase", "Purchase Audit Report", "PurchaseAuditReport"),
            new ReportNavigatorDefinition("Purchase", "Purchase Return Report", "PurchaseReturnReport", "PurchaseReturn", isReturnReport: true),
            new ReportNavigatorDefinition("Purchase", "Purchase Return Audit Report", "PurchaseReturnAuditReport", isReturnReport: true),
            new ReportNavigatorDefinition("Purchase", "Vendor Purchase Report", "VendorPurchaseReport"),
            new ReportNavigatorDefinition("Purchase", "Date-wise Purchase Report", "DatewisePurchaseReport"),
            new ReportNavigatorDefinition("Purchase", "Date-wise Purchase Return Report", "DatewisePurchaseReturnReport", isReturnReport: true),
            new ReportNavigatorDefinition("Purchase", "Date-wise Vendor Payment Report", "DatewiseVendorPaymentReport"),
            new ReportNavigatorDefinition("Customer", "Customer Outstanding Listing", "CustomerOutstandingReport"),
            new ReportNavigatorDefinition("Customer", "Customer Receipt Report", "CustomerReceiptReport"),
            new ReportNavigatorDefinition("Customer", "Date-wise Customer Payment Report", "DatewiseCustomerPaymentReport"),
            new ReportNavigatorDefinition("Customer", "Customer Ledger Statement", "CustomerLedgerReport"),
            new ReportNavigatorDefinition("Customer", "Customer Report Details", "CustomerReportDetails"),
            new ReportNavigatorDefinition("Vendor", "Vendor Outstanding Listing", "VendorOutstandingReport"),
            new ReportNavigatorDefinition("Vendor", Reports.FinancialReports.frmVendorLedgerReport.Title, "VendorLedgerReport"),
            new ReportNavigatorDefinition("Vendor", "Vendor Payment Report", "VendorPaymentReport"),
            new ReportNavigatorDefinition("Vendor", "Date-wise Vendor Payment Report", "DatewiseVendorPaymentReport"),
            new ReportNavigatorDefinition("Vendor", "Unallocated Purchase Returns", "UnallocatedPurchaseReturns"),
            new ReportNavigatorDefinition("Vendor", "Vendor Report Details", "VendorReportDetails"),
            new ReportNavigatorDefinition("Analysis", "Executive Dashboard (30 KPIs)", "ExecutiveDashboard"),
            new ReportNavigatorDefinition("Analysis", "Date-wise Expense Report", "DatewiseExpenseReport"),
            new ReportNavigatorDefinition("Analysis", "Trading Account", "TradingAccount"),
            new ReportNavigatorDefinition("Analysis", "Profit & Loss Account", "ProfitLossAccount"),
            new ReportNavigatorDefinition("Analysis", "Balance Sheet", "BalanceSheet"),
            new ReportNavigatorDefinition("Analysis", "Trial Balance", "TrialBalance"),
            new ReportNavigatorDefinition("Analysis", "Cash & Bank Book", "CashBankBook"),
            new ReportNavigatorDefinition("Analysis", Reports.FinancialReports.frmgrneralpaymentreport.Title,
                Reports.FinancialReports.frmgrneralpaymentreport.ToolKey),
            new ReportNavigatorDefinition("Analysis", Reports.FinancialReports.frmgrneralreceiptreport.Title,
                Reports.FinancialReports.frmgrneralreceiptreport.ToolKey),
            new ReportNavigatorDefinition("Analysis", "General Ledger Statement", "GeneralLedger"),
            new ReportNavigatorDefinition("Analysis", "Daily Movement", "DailyFinancialMovement"),
            new ReportNavigatorDefinition("Analysis", "Day Book", "DayBook"),
            new ReportNavigatorDefinition("Analysis", "All Transactions Summary", "AllTransactionsReport"),
            new ReportNavigatorDefinition("Analysis", "Counter Closing Report", "ShiftReconciliationReport"),
            new ReportNavigatorDefinition("Analysis", "Bank Statement", "BankStatementReport"),
            new ReportNavigatorDefinition("Date-wise", "Date-wise Purchase Report", "DatewisePurchaseReport"),
            new ReportNavigatorDefinition("Date-wise", "Date-wise Purchase Return Report", "DatewisePurchaseReturnReport"),
            new ReportNavigatorDefinition("Date-wise", "Date-wise Sales Report", "DatewiseSalesReport"),

            new ReportNavigatorDefinition("Date-wise", "Date-wise Sales Return Report", "DatewiseSalesReturnReport"),
            new ReportNavigatorDefinition("Date-wise", "Date-wise Stock Adjustment Report", "DatewiseStockAdjustmentReport"),
            new ReportNavigatorDefinition("Date-wise", "Date-wise Profit Report", "DatewiseProfitReport"),
            new ReportNavigatorDefinition("Date-wise", "Date-wise Expense Report", "DatewiseExpenseReport"),
            new ReportNavigatorDefinition("Date-wise", Reports.FinancialReports.datewisecashinhandreport.Title, "DatewiseCashInHandReport"),
            new ReportNavigatorDefinition("Date-wise", "Date-wise Item Stock Report", "DatewiseItemStockReport"),
            new ReportNavigatorDefinition("Date-wise", "Date-wise Customer Payment Report", "DatewiseCustomerPaymentReport"),
            new ReportNavigatorDefinition("Date-wise", "Date-wise Vendor Payment Report", "DatewiseVendorPaymentReport"),
            new ReportNavigatorDefinition("Others", "Manual Party Balance Report", "ManualPartyBalanceReport"),
            new ReportNavigatorDefinition("Others", "Combined Party Balance Report", "CombinedPartyBalanceReport"),
            new ReportNavigatorDefinition("GST Reports", "Input GST Report", "InputGSTReport"),
            new ReportNavigatorDefinition("GST Reports", "Output GST Report", "OutputGSTReport"),
            new ReportNavigatorDefinition("GST Reports", "Government GST Return Report", "GovtGSTReturnReport"),
            new ReportNavigatorDefinition("Audit", "Activity Report", "ActivityReport"),
            new ReportNavigatorDefinition("Audit", "Deletion & Cancellation Audit Report", "DeletionAuditReport")
        };

        private static readonly Dictionary<string, string> ReportNavigatorActionAliases = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "StockReportAdv", "StockReport" },
            { "VendorDNPaymentReport", "VendorPaymentReport" },
            { "SalesReturnReport", "SalesReturn" },
            { "PurchaseReturnReport", "PurchaseReturn" }
        };

        public Home()
        {
            InitializeComponent();
            AddPrintReportsGroup();
            AddSalesQuotationRibbonTool();

            // Ensure "SEARCH" button exists in Home ribbon
            EnsureSearchRibbonButton();

            // Ensure "Vendor Payment Report" button exists in Vendor ribbon
            EnsureVendorPaymentReportRibbonButton();
            EnsureDatewiseVendorPaymentReportRibbonButton();
            EnsureDatewiseCustomerPaymentReportRibbonButton();
            EnsureDatewiseExpenseReportRibbonButton();

            // Ensure Purchase, Stock Adjustment, Purchase Return, Sales Return, Payment, Receipt buttons exist in Home ribbon
            EnsureHomeTransactionRibbonButtons();
            EnsureSalesmanMasterButton();

            // Ribbon tools are now serialized in the designer (Home.Designer.cs)

            // UltraTabControl doesn't need DrawItem handler as it has built-in styling

            // Wire up mouse events for tabs
            tabControlMain.MouseClick += tabControlMain_MouseClick;
            tabControlMain.MouseMove += tabControlMain_MouseMove;
            tabControlMain.MouseUp += tabControlMain_MouseUp;
            tabControlMain.Resize += tabControlMain_Resize;
            tabControlMain.MouseDown += tabControlMain_MouseDown;
            tabControlMain.MouseLeave += tabControlMain_MouseLeave;
            tabControlMain.MouseWheel += tabControlMain_MouseWheel;
            tabControlMain.DoubleClick += tabControlMain_DoubleClick;

            // Enable drag-and-drop tab moving and repositioning
            tabControlMain.AllowTabMoving = true;
            tabControlMain.TabMoving += TabControlMain_TabMoving;
            tabControlMain.TabMoved += TabControlMain_TabMoved;

            // Wire up mouse events for auto-focusing the Home ribbon tab
            tabControlMain.MouseEnter += MainWorkspace_MouseEnter;
            tabControlMain.MouseMove += MainWorkspace_MouseEnter;
            ultraTabSharedControlsPage1.MouseEnter += MainWorkspace_MouseEnter;
            ultraTabSharedControlsPage1.MouseMove += MainWorkspace_MouseEnter;
            panelMain.MouseEnter += MainWorkspace_MouseEnter;
            panelMain.MouseMove += MainWorkspace_MouseEnter;

            // Set up the timer for smooth scrolling
            scrollTimer.Interval = 50;
            scrollTimer.Tick += ScrollTimer_Tick;

            closingAlertTimer.Interval = 60000;
            closingAlertTimer.Tick += ClosingAlertTimer_Tick;

            // Track tab changes for POS-only ribbon actions
            tabControlMain.SelectedTabChanged += TabControlMain_SelectedTabChanged;
            UpdateHoldToolVisibility();

            // Subscribe to persistent language change events
            LanguageManager.LanguageChanged += (s, e) =>
            {
                if (!this.IsDisposed && this.IsHandleCreated)
                {
                    this.BeginInvoke(new Action(() => ApplyLanguageToAllForms()));
                }
            };

            // Configure specific properties for UltraTabControl v22.2
            // Note: Some properties may not exist in v22.2, so we use try-catch
            try
            {
                // Try to set scroll buttons if the property exists
                var scrollButtonsProp = this.tabControlMain.GetType().GetProperty("ScrollButtons");
                if (scrollButtonsProp != null)
                {
                    scrollButtonsProp.SetValue(this.tabControlMain, true);
                }
            }
            catch { /* Ignore if property doesn't exist */ }

            try
            {
                // Try to set tab orientation if the property exists
                var tabOrientationProp = this.tabControlMain.GetType().GetProperty("TabOrientation");
                if (tabOrientationProp != null)
                {
                    var enumType = tabOrientationProp.PropertyType;
                    try
                    {
                        var topLeftValue = System.Enum.Parse(enumType, "TopLeft");
                        tabOrientationProp.SetValue(this.tabControlMain, topLeftValue);
                    }
                    catch { /* Ignore if enum value doesn't exist */ }
                }
            }
            catch { /* Ignore if property doesn't exist */ }

            // Set appearance - will be themed dynamically

            // Try to enable close buttons (these properties may or may not exist in v22.2)
            try
            {
                // Using reflection to safely set properties that might exist
                var tabControlType = this.tabControlMain.GetType();

                var closeButtonLocationProp = tabControlType.GetProperty("CloseButtonLocation");
                if (closeButtonLocationProp != null)
                {
                    var enumType = closeButtonLocationProp.PropertyType;
                    try
                    {
                        var tabValue = System.Enum.Parse(enumType, "Tab");
                        closeButtonLocationProp.SetValue(this.tabControlMain, tabValue);
                    }
                    catch { /* Ignore if enum value doesn't exist */ }
                }

                var allowTabClosingProp = tabControlType.GetProperty("AllowTabClosing");
                if (allowTabClosingProp != null)
                {
                    allowTabClosingProp.SetValue(this.tabControlMain, true);
                }
            }
            catch
            {
                // If reflection fails, continue without close buttons
            }

        }

        private void MainWorkspace_MouseEnter(object sender, EventArgs e)
        {
            try
            {
                if (ultraToolbarsManager1.Ribbon.SelectedTab != null &&
                    ultraToolbarsManager1.Ribbon.SelectedTab.Key != "Home")
                {
                    if (ultraToolbarsManager1.Ribbon.Tabs.Exists("Home"))
                    {
                        ultraToolbarsManager1.Ribbon.SelectedTab = ultraToolbarsManager1.Ribbon.Tabs["Home"];
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error auto-selecting Home tab: {ex.Message}");
            }
        }

        private void AttachMouseEnterRecursively(Control parentControl)
        {
            try
            {
                // Attach to the current control
                parentControl.MouseEnter -= MainWorkspace_MouseEnter;
                parentControl.MouseMove -= MainWorkspace_MouseEnter;

                parentControl.MouseEnter += MainWorkspace_MouseEnter;
                parentControl.MouseMove += MainWorkspace_MouseEnter;

                // Recursively attach to all child controls
                foreach (Control child in parentControl.Controls)
                {
                    AttachMouseEnterRecursively(child);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error attaching mouse enter recursively: {ex.Message}");
            }
        }

        // Process mouse wheel for tab scrolling
        private void tabControlMain_MouseWheel(object sender, MouseEventArgs e)
        {
            if (!enableTabScrolling || tabControlMain.Tabs.Count <= 1)
                return;

            // Let forms/grids handle normal mouse wheel scrolling.
            // Use Ctrl + MouseWheel over tab header only for tab switching.
            if ((Control.ModifierKeys & Keys.Control) != Keys.Control)
                return;

            if (!IsMouseOverTabHeader(e.Location))
                return;

            if (tabControlMain.ActiveTab == null)
                return;

            // Calculate how many tabs to scroll based on delta
            int scrollCount = (e.Delta > 0) ? -1 : 1;
            int newIndex = Math.Min(Math.Max(0, tabControlMain.ActiveTab.Index + scrollCount),
                tabControlMain.Tabs.Count - 1);

            tabControlMain.ActiveTab = tabControlMain.Tabs[newIndex];
        }

        private bool IsMouseOverTabHeader(Point mouseLocation)
        {
            try
            {
                if (tabControlMain.ActiveTab != null && tabControlMain.ActiveTab.TabPage != null)
                {
                    return mouseLocation.Y < tabControlMain.ActiveTab.TabPage.Top;
                }
            }
            catch
            {
            }

            return mouseLocation.Y <= 32;
        }

        // Timer callback for smooth scrolling animation
        private void ScrollTimer_Tick(object sender, EventArgs e)
        {
            if (scrollDirection == 0 || tabControlMain.Tabs.Count <= 1)
            {
                scrollTimer.Stop();
                return;
            }

            int newIndex = tabControlMain.ActiveTab.Index + scrollDirection;
            if (newIndex >= 0 && newIndex < tabControlMain.Tabs.Count)
            {
                tabControlMain.ActiveTab = tabControlMain.Tabs[newIndex];
            }
            else
            {
                scrollTimer.Stop();
                scrollDirection = 0;
            }
        }

        // Track mouse leave to reset hover states
        private void tabControlMain_MouseLeave(object sender, EventArgs e)
        {
            if (tabHoverIndex != -1)
            {
                tabHoverIndex = -1;
                tabControlMain.Invalidate();
            }

            // Stop scrolling when mouse leaves the control
            scrollDirection = 0;
            scrollTimer.Stop();
        }

        // Process mouse down events including middle-click for close and right-click for tab options
        private void tabControlMain_MouseDown(object sender, MouseEventArgs e)
        {
            var tab = tabControlMain.TabFromPoint(e.Location);
            if (tab == null) return;

            if (e.Button == MouseButtons.Middle)
            {
                // Middle-click to close the clicked tab
                CloseSpecificTab(tab);
            }
            else if (e.Button == MouseButtons.Right)
            {
                // Right-click to show rich tab options (Move Left/Right/Start/End, Float/Detach, Close)
                tabControlMain.SelectedTab = tab;
                ShowTabContextMenu(tab, tabControlMain.PointToScreen(e.Location));
            }
        }

        private void tabControlMain_DoubleClick(object sender, EventArgs e)
        {
            // Double-click on a tab header detaches/floats the tab into a separate window to place somewhere
            var mousePos = tabControlMain.PointToClient(Cursor.Position);
            var tab = tabControlMain.TabFromPoint(mousePos);
            if (tab != null)
            {
                FloatTab(tab);
            }
        }

        // Handles Infragistics native drag-and-drop tab moving
        private void TabControlMain_TabMoving(object sender, Infragistics.Win.UltraWinTabControl.TabMovingEventArgs e)
        {
            // Protect permanent Home tab from being moved if present
            if (e.Tab != null && (string.Equals(e.Tab.Key, "Home", StringComparison.OrdinalIgnoreCase) ||
                                  string.Equals(e.Tab.Text, "Home", StringComparison.OrdinalIgnoreCase)))
            {
                e.Cancel = true;
            }
        }

        private void TabControlMain_TabMoved(object sender, Infragistics.Win.UltraWinTabControl.TabMovedEventArgs e)
        {
            try
            {
                if (e.Tab != null)
                {
                    tabControlMain.SelectedTab = e.Tab;
                    ApplyTabStyling(e.Tab, true);
                }
                foreach (Infragistics.Win.UltraWinTabControl.UltraTab tab in tabControlMain.Tabs)
                {
                    if (tab != tabControlMain.SelectedTab)
                    {
                        ApplyTabStyling(tab, false);
                    }
                }
                EnsureAllTabFormsAreProperlySized();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"TabMoved error: {ex.Message}");
            }
        }

        private void tabControlMain_MouseMove(object sender, MouseEventArgs e)
        {
            // UltraTabControl handles mouse movement automatically
        }

        private void tabControlMain_MouseClick(object sender, MouseEventArgs e)
        {
            // UltraTabControl handles tab clicking automatically
        }

        private void tabControlMain_MouseUp(object sender, MouseEventArgs e)
        {
            // UltraTabControl handles mouse up automatically
        }

        private void tabControlMain_Resize(object sender, EventArgs e)
        {
            // Force redraw to update close button positions
            tabControlMain.Invalidate();

            // CRITICAL FIX: Ensure all forms in tabs are properly resized
            EnsureAllTabFormsAreProperlySized();
        }

        // CRITICAL FIX: Method to ensure all forms in tabs are properly sized
        private void EnsureAllTabFormsAreProperlySized()
        {
            try
            {
                foreach (Infragistics.Win.UltraWinTabControl.UltraTab tab in tabControlMain.Tabs)
                {
                    if (tab.TabPage.Controls.Count > 0 && tab.TabPage.Controls[0] is Form form)
                    {
                        if (!form.IsDisposed && form.Visible)
                        {
                            // Force form to fill the tab page
                            form.Dock = DockStyle.Fill;
                            form.Size = tab.TabPage.Size;
                            form.Location = new Point(0, 0);

                            // Force layout updates
                            form.PerformLayout();
                            form.Invalidate();
                            form.Update();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error ensuring tab forms are properly sized: {ex.Message}");
            }
        }

        #region Tab Reordering and Moving Methods

        private void MoveTabByOffset(Infragistics.Win.UltraWinTabControl.UltraTab tab, int offset)
        {
            try
            {
                if (tab == null || tabControlMain.Tabs.Count <= 1) return;

                var orderedTabs = tabControlMain.Tabs.Cast<Infragistics.Win.UltraWinTabControl.UltraTab>()
                                    .OrderBy(t => t.VisibleIndex).ToList();
                int currentPos = orderedTabs.IndexOf(tab);
                if (currentPos < 0) return;

                int targetPos = currentPos + offset;
                if (targetPos < 0 || targetPos >= orderedTabs.Count) return;

                var targetTab = orderedTabs[targetPos];
                if (offset < 0)
                {
                    tab.Reposition(targetTab, Infragistics.Win.RelativePosition.Before);
                }
                else
                {
                    tab.Reposition(targetTab, Infragistics.Win.RelativePosition.After);
                }

                tabControlMain.SelectedTab = tab;
                ApplyTabStyling(tab, true);
                EnsureAllTabFormsAreProperlySized();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error moving tab: {ex.Message}");
            }
        }

        private void MoveTabToExtreme(Infragistics.Win.UltraWinTabControl.UltraTab tab, bool toBeginning)
        {
            try
            {
                if (tab == null || tabControlMain.Tabs.Count <= 1) return;

                var orderedTabs = tabControlMain.Tabs.Cast<Infragistics.Win.UltraWinTabControl.UltraTab>()
                                    .OrderBy(t => t.VisibleIndex).ToList();
                if (toBeginning)
                {
                    var firstTab = orderedTabs.First();
                    if (firstTab != tab)
                    {
                        tab.Reposition(firstTab, Infragistics.Win.RelativePosition.Before);
                    }
                }
                else
                {
                    var lastTab = orderedTabs.Last();
                    if (lastTab != tab)
                    {
                        tab.Reposition(lastTab, Infragistics.Win.RelativePosition.After);
                    }
                }

                tabControlMain.SelectedTab = tab;
                ApplyTabStyling(tab, true);
                EnsureAllTabFormsAreProperlySized();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error moving tab to extreme: {ex.Message}");
            }
        }

        private void ShowTabContextMenu(Infragistics.Win.UltraWinTabControl.UltraTab tab, Point screenPoint)
        {
            if (tab == null) return;

            var menu = new ContextMenuStrip();

            var orderedTabs = tabControlMain.Tabs.Cast<Infragistics.Win.UltraWinTabControl.UltraTab>()
                                .OrderBy(t => t.VisibleIndex).ToList();
            int currentPos = orderedTabs.IndexOf(tab);
            bool canMoveLeft = currentPos > 0;
            bool canMoveRight = currentPos < orderedTabs.Count - 1;

            var itemMoveLeft = new ToolStripMenuItem("⬅️ Move Tab Left", null, (s, e) => MoveTabByOffset(tab, -1))
            {
                Enabled = canMoveLeft
            };
            var itemMoveRight = new ToolStripMenuItem("➡️ Move Tab Right", null, (s, e) => MoveTabByOffset(tab, 1))
            {
                Enabled = canMoveRight
            };
            var itemMoveStart = new ToolStripMenuItem("⏪ Move to Beginning", null, (s, e) => MoveTabToExtreme(tab, true))
            {
                Enabled = canMoveLeft
            };
            var itemMoveEnd = new ToolStripMenuItem("⏩ Move to End", null, (s, e) => MoveTabToExtreme(tab, false))
            {
                Enabled = canMoveRight
            };

            var itemFloat = new ToolStripMenuItem("🪟 Float / Detach Window", null, (s, e) => FloatTab(tab))
            {
                ToolTipText = "Open in separate window so you can place it anywhere on screen or another monitor"
            };

            var itemClose = new ToolStripMenuItem("❌ Close Tab", null, (s, e) => CloseSpecificTab(tab));
            var itemCloseOthers = new ToolStripMenuItem("❌ Close Other Tabs", null, (s, e) => CloseOtherTabs(tab))
            {
                Enabled = tabControlMain.Tabs.Count > 1
            };
            var itemCloseAll = new ToolStripMenuItem("❌ Close All Tabs", null, (s, e) => CloseAllTabs())
            {
                Enabled = tabControlMain.Tabs.Count > 0
            };

            menu.Items.Add(itemMoveLeft);
            menu.Items.Add(itemMoveRight);
            menu.Items.Add(itemMoveStart);
            menu.Items.Add(itemMoveEnd);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(itemFloat);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(itemClose);
            menu.Items.Add(itemCloseOthers);
            menu.Items.Add(itemCloseAll);

            menu.Show(screenPoint);
        }

        #endregion

        #region Floating Tab Windows (Tear-off & Multi-Monitor Support)

        private readonly List<FloatingTabHostForm> _floatingHosts = new List<FloatingTabHostForm>();

        private void FloatTab(Infragistics.Win.UltraWinTabControl.UltraTab tab)
        {
            try
            {
                if (tab == null || tab.TabPage.Controls.Count == 0) return;
                if (!(tab.TabPage.Controls[0] is Form form)) return;

                if (string.Equals(tab.Key, "Home", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(tab.Text, "Home", StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }

                string tabText = tab.Text;
                string tabKey = tab.Key;
                object tag = tab.Tag;

                // Remove form from tab control
                tab.TabPage.Controls.Remove(form);
                tabControlMain.Tabs.Remove(tab);

                // Select adjacent tab if any
                if (tabControlMain.Tabs.Count > 0)
                {
                    tabControlMain.SelectedTab = tabControlMain.Tabs[0];
                }

                // Show floating host
                var host = new FloatingTabHostForm(this, form, tabText, tabKey, tag);
                _floatingHosts.Add(host);
                host.Show();
                host.BringToFront();
                host.Focus();
                SyncReportNavigatorActiveItemWithOpenTabs();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error floating tab: {ex.Message}");
            }
        }

        public void DockFormBack(Form form, string tabText, string tabKey, object tag)
        {
            try
            {
                if (form == null || form.IsDisposed) return;

                string uniqueKey = string.IsNullOrEmpty(tabKey) ? $"Tab_{DateTime.Now.Ticks}_{tabText}" : tabKey;
                var newTab = tabControlMain.Tabs.Add(uniqueKey, tabText);
                newTab.Tag = tag;

                form.TopLevel = false;
                form.FormBorderStyle = FormBorderStyle.None;
                form.Dock = DockStyle.Fill;
                form.Visible = true;

                newTab.TabPage.Controls.Add(form);
                tabControlMain.SelectedTab = newTab;
                ApplyTabStyling(newTab, true);
                EnsureAllTabFormsAreProperlySized();

                form.BringToFront();
                form.Focus();
                UpdateHoldToolVisibility();

                // Wire up form closed
                form.FormClosed += (sender, e) =>
                {
                    try
                    {
                        if (newTab != null && tabControlMain.Tabs.Contains(newTab))
                        {
                            int prevIndex = Math.Max(0, newTab.Index - 1);
                            tabControlMain.Tabs.Remove(newTab);
                            if (tabControlMain.Tabs.Count > 0)
                            {
                                if (prevIndex >= 0 && prevIndex < tabControlMain.Tabs.Count)
                                    tabControlMain.SelectedTab = tabControlMain.Tabs[prevIndex];
                                else
                                    tabControlMain.SelectedTab = tabControlMain.Tabs[0];
                            }
                        }
                        SyncReportNavigatorActiveItemWithOpenTabs();
                    }
                    catch { }
                };

                SyncReportNavigatorActiveItemWithOpenTabs();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error docking form back: {ex.Message}");
            }
        }

        public void RemoveFloatingHost(FloatingTabHostForm host)
        {
            if (host != null)
            {
                _floatingHosts.Remove(host);
                SyncReportNavigatorActiveItemWithOpenTabs();
            }
        }

        #endregion

        private void closeTabToolStripMenuItem_Click(object sender, EventArgs e)
        {
            CloseCurrentTab();
        }

        private void closeAllTabsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            CloseAllTabs();
        }

        private void CloseCurrentTab()
        {
            if (tabControlMain.ActiveTab != null && tabControlMain.Tabs.Count > 0)
            {
                CloseSpecificTab(tabControlMain.ActiveTab);
            }
            else if (tabControlMain.SelectedTab != null && tabControlMain.Tabs.Count > 0)
            {
                CloseSpecificTab(tabControlMain.SelectedTab);
            }
        }

        private void CloseSpecificTab(Infragistics.Win.UltraWinTabControl.UltraTab tabToClose)
        {
            if (tabToClose == null || !tabControlMain.Tabs.Contains(tabToClose)) return;

            // Never close the main Home tab
            if (string.Equals(tabToClose.Key, "Home", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(tabToClose.Text, "Home", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            int prevIndex = Math.Max(0, tabToClose.Index - 1);

            // Close the form in the tab
            if (tabToClose.TabPage.Controls.Count > 0 && tabToClose.TabPage.Controls[0] is Form form)
            {
                try
                {
                    form.Close();
                    form.Dispose();
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Error disposing form: {ex.Message}");
                }
            }

            // Remove the tab if it wasn't already removed by FormClosed handler
            if (tabControlMain.Tabs.Contains(tabToClose))
            {
                tabControlMain.Tabs.Remove(tabToClose);
            }

            // Always ensure SelectedTab is valid so UltraTabControl never disappears
            if (tabControlMain.Tabs.Count > 0)
            {
                if (prevIndex >= 0 && prevIndex < tabControlMain.Tabs.Count)
                {
                    tabControlMain.SelectedTab = tabControlMain.Tabs[prevIndex];
                }
                else
                {
                    tabControlMain.SelectedTab = tabControlMain.Tabs[0];
                }
            }
            SyncReportNavigatorActiveItemWithOpenTabs();
        }

        private void CloseOtherTabs(Infragistics.Win.UltraWinTabControl.UltraTab keepTab)
        {
            var tabsToClose = tabControlMain.Tabs.Cast<Infragistics.Win.UltraWinTabControl.UltraTab>()
                                .Where(t => t != keepTab &&
                                            !string.Equals(t.Key, "Home", StringComparison.OrdinalIgnoreCase) &&
                                            !string.Equals(t.Text, "Home", StringComparison.OrdinalIgnoreCase))
                                .ToList();

            foreach (var tab in tabsToClose)
            {
                CloseSpecificTab(tab);
            }
        }

        private void CloseAllTabs()
        {
            // Close all forms in tabs
            for (int i = tabControlMain.Tabs.Count - 1; i >= 0; i--)
            {
                var tab = tabControlMain.Tabs[i];
                CloseSpecificTab(tab);
            }

            closeButtonRects.Clear();
        }

        private void LogLogout(string details)
        {
            try
            {
                if (SessionContext.UserId > 0)
                {
                    using (var repo = new UserActivityLogRepository())
                    {
                        repo.SaveUserActivity(
                            userId: SessionContext.UserId,
                            userName: SessionContext.UserName,
                            userRole: SessionContext.UserLevel,
                            counterId: SessionContext.CounterId,
                            counterName: SessionContext.CounterName,
                            activityType: "Logout",
                            activityDetails: details,
                            formName: null,
                            sessionId: SessionContext.CounterSessionId
                        );
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error logging logout: {ex.Message}");
            }
        }

        private void LogFormEntry(string formName)
        {
            try
            {
                if (SessionContext.UserId > 0)
                {
                    using (var repo = new UserActivityLogRepository())
                    {
                        repo.SaveUserActivity(
                            userId: SessionContext.UserId,
                            userName: SessionContext.UserName,
                            userRole: SessionContext.UserLevel,
                            counterId: SessionContext.CounterId,
                            counterName: SessionContext.CounterName,
                            activityType: "FormEntry",
                            activityDetails: $"Entered form: {formName}",
                            formName: formName,
                            sessionId: SessionContext.CounterSessionId
                        );
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error logging form entry: {ex.Message}");
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!IsLoggingOff)
            {
                LogLogout("User closed application");
            }
            SessionContext.Clear();
            if (!e.Cancel)
            {
                foreach (var host in _floatingHosts.ToList())
                {
                    try { host.Close(); } catch { }
                }
            }
            base.OnFormClosing(e);
        }

        public void OpenReasonMasterTab()
        {
            Master.FrmReason frmReason = new Master.FrmReason();
            OpenFormInTab(frmReason, "Reason");
        }

        public void OpenSalesmanPurchaseDraft(
            string salesmanName,
            IReadOnlyList<(int ItemId, string ItemName, string Unit, string Barcode, decimal Quantity)> details)
        {
            var purchaseForm = new Transaction.FrmPurchase();
            string tabName = string.IsNullOrWhiteSpace(salesmanName) ? "Purchase" : $"Purchase - {salesmanName.Trim()}";
            OpenFormInTab(purchaseForm, tabName);
            purchaseForm.LoadSalesmanPurchaseItems(details);
        }

        private void OpenFormInTab(Form formToOpen, string tabName)
        {
            try
            {
                if (!SessionContext.IsAdmin && formToOpen != null)
                {
                    string formTypeName = formToOpen.GetType().Name;
                    string checkTabKey = tabName;
                    if (formToOpen is Reports.SalesReports.SalesReturnReport || string.Equals(tabName, "SalesReturn", StringComparison.OrdinalIgnoreCase))
                    {
                        checkTabKey = "salesreturnreport";
                        tabName = "Sales Return Report";
                    }
                    else if (formToOpen is Reports.PurchaseReports.PurchaseReturnReport || string.Equals(tabName, "PurchaseReturn", StringComparison.OrdinalIgnoreCase))
                    {
                        checkTabKey = "purchasereturnreport";
                        tabName = "Purchase Return Report";
                    }

                    bool allowed = SessionContext.CanView(checkTabKey) || SessionContext.CanView(ResolveCanonicalPermissionKey(checkTabKey)) || SessionContext.CanView(formTypeName) || SessionContext.CanView(ResolveCanonicalPermissionKey(formTypeName));
                    if (!allowed)
                    {
                        MessageBox.Show($"Access Denied: You do not have permission to access '{tabName}'. Please contact your administrator.",
                            "Access Denied", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        try { formToOpen.Dispose(); } catch { }
                        return;
                    }
                }

                LogFormEntry(tabName);
                // Auto-close Report Navigator when any form is opened, unless the user pinned it.
                if (_isReportNavigatorVisible && !_isReportNavigatorPinned) HideReportNavigator();
                // Check if tab already exists (skip when opening from favourites to allow multiple instances)
                if (!_openingFromFavourite)
                {
                    foreach (Infragistics.Win.UltraWinTabControl.UltraTab tab in tabControlMain.Tabs)
                    {
                        if (tab.Text == tabName)
                        {
                            if (formToOpen is Reports.InventoryReport.frmStockValuationReport incoming &&
                                incoming.DashboardSnapshot != null &&
                                tab.TabPage.Controls.OfType<Reports.InventoryReport.frmStockValuationReport>().FirstOrDefault() is Reports.InventoryReport.frmStockValuationReport existing)
                            {
                                existing.DashboardSnapshot = incoming.DashboardSnapshot;
                                incoming.Dispose();
                            }
                            else if (formToOpen is Reports.PurchaseReports.frmPurchaseReportDetails purchase &&
                                purchase.DashboardSnapshot != null &&
                                tab.TabPage.Controls.OfType<Reports.PurchaseReports.frmPurchaseReportDetails>().FirstOrDefault() is Reports.PurchaseReports.frmPurchaseReportDetails existingPurchase)
                            {
                                existingPurchase.DashboardSnapshot = purchase.DashboardSnapshot;
                                purchase.Dispose();
                            }
                            tabControlMain.SelectedTab = tab;
                            return;
                        }
                    }
                }
                else
                {
                    // Generate unique tab name for favourite duplicates
                    int count = 1;
                    string originalName = tabName;
                    while (tabControlMain.Tabs.Cast<Infragistics.Win.UltraWinTabControl.UltraTab>().Any(t => t.Text == tabName))
                    {
                        count++;
                        tabName = $"{originalName} ({count})";
                    }
                }

                // Create new tab
                string uniqueKey = $"Tab_{DateTime.Now.Ticks}_{tabName}";
                var newTab = tabControlMain.Tabs.Add(uniqueKey, tabName);
                newTab.Tag = _lastActivatedToolKey; // Store toolbar key for favorites

                // CRITICAL FIX: Ensure form is properly initialized BEFORE setting properties
                EnsureFormIsReady(formToOpen);

                // IMPORTANT: Set form properties BEFORE adding to tab
                formToOpen.TopLevel = false;
                formToOpen.FormBorderStyle = FormBorderStyle.None;
                formToOpen.Dock = DockStyle.Fill;
                formToOpen.Visible = true;
                formToOpen.WindowState = FormWindowState.Normal;

                // CRITICAL FIX: Set form size to match tab page size
                formToOpen.Size = newTab.TabPage.Size;
                formToOpen.Location = new Point(0, 0);

                // Apply current theme color to the new form
                formToOpen.BackColor = Color.FromArgb(
                    Math.Min(255, currentThemeColor.R + 5),
                    Math.Min(255, currentThemeColor.G + 5),
                    Math.Min(255, currentThemeColor.B + 5)
                );

                // Apply theme to all controls in the new form
                ApplyThemeToControls(formToOpen.Controls, currentThemeColor);

                // Apply active language to the newly opened form
                LanguageManager.ApplyLanguageToForm(formToOpen);

                // Add the form to the tab page
                newTab.TabPage.Controls.Add(formToOpen);

                // CRITICAL FIX: Force layout updates after adding to tab
                newTab.TabPage.SuspendLayout();
                formToOpen.SuspendLayout();

                // Show the form AFTER adding to tab page
                formToOpen.Show();
                formToOpen.BringToFront();

                // User Request: Apply auto-focus Home tab event to the fully loaded form
                AttachMouseEnterRecursively(formToOpen);

                // CRITICAL FIX: Resume layout and force proper sizing
                formToOpen.ResumeLayout(false);
                newTab.TabPage.ResumeLayout(false);

                // CRITICAL FIX: Force form to fill the entire tab page
                formToOpen.Dock = DockStyle.Fill;
                formToOpen.PerformLayout();
                newTab.TabPage.PerformLayout();

                // Set the new tab as active/selected
                tabControlMain.SelectedTab = newTab;

                // Apply active styling to the new tab
                ApplyTabStyling(newTab, true);

                // Update Hold/LastBill visibility based on active tab
                UpdateHoldToolVisibility();

                // CRITICAL FIX: Force multiple refresh cycles to ensure proper layout
                Application.DoEvents();
                newTab.TabPage.Refresh();
                formToOpen.Refresh();
                tabControlMain.Refresh();

                // CRITICAL FIX: Additional layout enforcement
                formToOpen.Invalidate();
                formToOpen.Update();
                newTab.TabPage.Invalidate();
                newTab.TabPage.Update();

                // Focus the form and its initial active control immediately
                try
                {
                    formToOpen.Focus();
                    formToOpen.Select();
                    if (formToOpen.ActiveControl != null)
                    {
                        formToOpen.ActiveControl.Focus();
                    }
                }
                catch { }

                // Wire up the form's FormClosed event to remove the tab
                formToOpen.FormClosed += (sender, e) =>
                {
                    try
                    {
                        if (newTab != null && tabControlMain.Tabs.Contains(newTab))
                        {
                            int prevIndex = Math.Max(0, newTab.Index - 1);
                            tabControlMain.Tabs.Remove(newTab);

                            if (tabControlMain.Tabs.Count > 0)
                            {
                                if (prevIndex >= 0 && prevIndex < tabControlMain.Tabs.Count)
                                {
                                    tabControlMain.SelectedTab = tabControlMain.Tabs[prevIndex];
                                }
                                else
                                {
                                    tabControlMain.SelectedTab = tabControlMain.Tabs[0];
                                }
                            }
                        }
                        SyncReportNavigatorActiveItemWithOpenTabs();
                        UpdateHoldToolVisibility();
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"Error removing tab: {ex.Message}");
                    }
                };

                System.Diagnostics.Debug.WriteLine($"Successfully created tab '{tabName}' with {formToOpen.Controls.Count} controls");
                System.Diagnostics.Debug.WriteLine($"Form visible: {formToOpen.Visible}, Handle created: {formToOpen.IsHandleCreated}");
                System.Diagnostics.Debug.WriteLine($"Form size: {formToOpen.Size}, Tab page size: {newTab.TabPage.Size}");

            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error opening form in tab: {ex.Message}");
                MessageBox.Show($"Error opening form: {ex.Message}\n{ex.StackTrace}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);

                // Clean up on error
                if (formToOpen != null && !formToOpen.IsDisposed)
                {
                    formToOpen.Dispose();
                }
            }
        }

        // Additional helper method to ensure proper form initialization
        private void EnsureFormIsReady(Form form)
        {
            try
            {
                // CRITICAL FIX: Ensure form is not disposed
                if (form.IsDisposed)
                {
                    throw new ObjectDisposedException("Form is already disposed");
                }

                // Force handle creation if not already created
                if (!form.IsHandleCreated)
                {
                    var handle = form.Handle; // This forces handle creation
                }

                // CRITICAL FIX: Ensure form is in proper state for embedding
                form.WindowState = FormWindowState.Normal;
                form.StartPosition = FormStartPosition.Manual;

                // Ensure all child controls are created
                foreach (Control control in form.Controls)
                {
                    if (!control.IsHandleCreated)
                    {
                        var handle = control.Handle;
                    }
                }

                // CRITICAL FIX: Call PerformLayout to ensure proper layout
                form.SuspendLayout();
                form.PerformLayout();
                form.ResumeLayout(false);

                // CRITICAL FIX: Force form to be ready for embedding
                form.Visible = false; // Will be set to true later

            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error ensuring form is ready: {ex.Message}");
                throw; // Re-throw to prevent embedding a broken form
            }
        }

        public void OpenSmartReorderPurchaseOrder(IEnumerable<SmartReorderItemModel> items)
        {
            List<SmartReorderItemModel> reorderItems = items == null
                ? new List<SmartReorderItemModel>()
                : items.Where(x => x != null && x.FinalQuantity > 0).ToList();

            if (reorderItems.Count == 0)
                return;

            frmPurchaseOrder existingPurchaseOrder = FindOpenPurchaseOrderForm();
            if (existingPurchaseOrder != null)
            {
                existingPurchaseOrder.LoadSmartReorderItems(reorderItems);
                SelectTabForForm(existingPurchaseOrder);
                existingPurchaseOrder.BringToFront();
                existingPurchaseOrder.Focus();
                return;
            }

            frmPurchaseOrder purchaseOrder = new frmPurchaseOrder();
            purchaseOrder.LoadSmartReorderItems(reorderItems);
            OpenFormInTab(purchaseOrder, "Purchase Order");
        }

        private frmPurchaseOrder FindOpenPurchaseOrderForm()
        {
            foreach (Infragistics.Win.UltraWinTabControl.UltraTab tab in tabControlMain.Tabs)
            {
                frmPurchaseOrder purchaseOrder = tab.TabPage.Controls.OfType<frmPurchaseOrder>().FirstOrDefault();
                if (purchaseOrder != null)
                {
                    return purchaseOrder;
                }
            }

            return null;
        }

        private void SelectTabForForm(Form form)
        {
            foreach (Infragistics.Win.UltraWinTabControl.UltraTab tab in tabControlMain.Tabs)
            {
                if (!tab.TabPage.Controls.Contains(form))
                    continue;

                tabControlMain.SelectedTab = tab;
                ApplyTabStyling(tab, true);
                UpdateHoldToolVisibility();
                tab.TabPage.Refresh();
                break;
            }
        }

        // Modified version with additional safety checks
        public void OpenFormInTabSafe(Form formToOpen, string tabName) =>
            OpenOrActivateFormTab(formToOpen, tabName);

        public void OpenSalesInvoiceFromQuotation(int quotationId)
        {
            var form = OpenOrActivateFormTab(new Transaction.frmSalesInvoice(), "Sales Invoice", "Sales") as Transaction.frmSalesInvoice;
            form?.LoadFromQuotation(quotationId);
        }

        internal void OpenDashboardPurchaseDetails(ExecutiveKpiModel dashboard)
        {
            const string reportKey = "Purchase Details";
            var report = new Reports.PurchaseReports.frmPurchaseReportDetails { DashboardSnapshot = dashboard };
            if (!(OpenOrActivateFormTab(report, reportKey, reportKey) is Reports.PurchaseReports.frmPurchaseReportDetails openedReport))
                return;

            openedReport.DashboardSnapshot = dashboard;

        }

        internal void OpenDashboardStockValuation(ExecutiveKpiModel dashboard)
        {
            const string reportKey = "StockValuationReport";
            var report = new Reports.InventoryReport.frmStockValuationReport("All Items", dashboard.GroupId, dashboard.CategoryId)
            {
                DashboardSnapshot = dashboard
            };
            if (!(OpenOrActivateFormTab(report, "Stock Valuation Report", reportKey) is Reports.InventoryReport.frmStockValuationReport openedReport))
                return;

            openedReport.DashboardSnapshot = dashboard;

        }

        internal void OpenDashboardSalesDetails(DateTime fromDate, DateTime toDate, ExecutiveKpiModel dashboard)
        {
            const string reportKey = "Sales Details";
            var report = new Reports.SalesReports.frmSalesReportMasterDetail(fromDate, toDate) { DashboardSnapshot = dashboard };
            if (OpenOrActivateFormTab(report, reportKey, reportKey) is Reports.SalesReports.frmSalesReportMasterDetail openedReport)
            {
                openedReport.DashboardSnapshot = dashboard;

            }
        }

        internal void OpenDashboardSalesReturn(ExecutiveKpiModel dashboard)
        {
            const string reportKey = "DatewiseSalesReturnReport";
            var report = new Reports.SalesReports.frmdatewisesalesreturnreport { DashboardSnapshot = dashboard };
            if (OpenOrActivateFormTab(report, "Date-wise Sales Return Report", reportKey) is Reports.SalesReports.frmdatewisesalesreturnreport openedReport)
            {
                openedReport.DashboardSnapshot = dashboard;

            }
        }

        internal void OpenDashboardPurchaseReturn(ExecutiveKpiModel dashboard)
        {
            var report = new Reports.PurchaseReports.PurchaseReturnReport { DashboardSnapshot = dashboard };
            if (OpenOrActivateFormTab(report, "Purchase Return Report", "PurchaseReturn") is Reports.PurchaseReports.PurchaseReturnReport openedReport)
            {
                openedReport.DashboardSnapshot = dashboard;

            }
        }

        internal void OpenDashboardCashInHand(ExecutiveKpiModel dashboard)
        {
            const string reportKey = "CashBankBook";
            var report = new Reports.FinancialReports.FrmCashBankBook
            {
                DashboardSnapshot = dashboard,
                OpenCashInHandOnLoad = true
            };
            if (OpenOrActivateFormTab(report, "Cash & Bank Book", reportKey) is Reports.FinancialReports.FrmCashBankBook openedReport)
            {
                openedReport.DashboardSnapshot = dashboard;
                if (!ReferenceEquals(report, openedReport))
                    openedReport.LoadCashInHand();


            }
        }

        private void ShowPinnedDashboardNavigator(string category, string reportKey, bool returnsOnly = false)
        {
            _isReportNavigatorPinned = true;
            ShowReportNavigator(category, returnsOnly);
            UpdateReportNavigatorPinButtonState();
            var definition = GetNavigatorReports(category, returnsOnly).FirstOrDefault(report => report.Key == reportKey);
            if (definition != null)
                SelectVisibleNavigatorReport(definition);
        }

        private void SelectVisibleNavigatorReport(ReportNavigatorDefinition report)
        {
            var group = ultraExplorerBarReportNavigator?.Groups[$"Grp_{report.Category}"];
            var item = group?.Items[report.Key];
            if (group?.Visible == true && item?.Visible == true)
                SetActiveReportNavigatorItem(item);
        }

        internal void OpenVendorPaymentBill(VendorOutstandingReportRow bill)
        {
            var payment = Accounts.FrmPayment.ForVendorBill(bill);
            string title = $"Payment - Bill #{bill.PurchaseNo} ({bill.LedgerID})";
            if (OpenOrActivateFormTab(payment, title, "Payment") is Accounts.FrmPayment openedPayment &&
                !ReferenceEquals(openedPayment, payment))
                openedPayment.LoadBillFromReport(bill);
        }

        internal void OpenVendorPaymentVoucher(int paymentMasterId, int voucherId)
        {
            var payment = Accounts.FrmPayment.ForPaymentMaster(paymentMasterId);
            string title = $"Payment #{voucherId} (ID {paymentMasterId})";
            if (OpenOrActivateFormTab(payment, title, "Payment") is Accounts.FrmPayment openedPayment &&
                !ReferenceEquals(openedPayment, payment))
                openedPayment.LoadReportPayment(paymentMasterId);
        }

        internal void OpenStockAdjustmentForItem(int itemId, string barcode, string description, string unit, decimal stock)
        {
            var stockAdjustment = OpenOrActivateFormTab(new FrmStockAdjustment(), "Stock Adjustment", "stockadjustment") as FrmStockAdjustment;
            if (stockAdjustment != null && !stockAdjustment.IsDisposed)
                stockAdjustment.AddItemToGrid(itemId, barcode, description, unit, stock);
        }

        private Form OpenOrActivateFormTab(Form formToOpen, string tabName, string toolKey = null)
        {
            try
            {
                if (!SessionContext.IsAdmin && formToOpen != null)
                {
                    string formTypeName = formToOpen.GetType().Name;
                    string checkTabKey = tabName;
                    if (formToOpen is Reports.SalesReports.SalesReturnReport || string.Equals(tabName, "SalesReturn", StringComparison.OrdinalIgnoreCase))
                    {
                        checkTabKey = "salesreturnreport";
                        tabName = "Sales Return Report";
                    }
                    else if (formToOpen is Reports.PurchaseReports.PurchaseReturnReport || string.Equals(tabName, "PurchaseReturn", StringComparison.OrdinalIgnoreCase))
                    {
                        checkTabKey = "purchasereturnreport";
                        tabName = "Purchase Return Report";
                    }

                    bool allowed = SessionContext.CanView(checkTabKey) || SessionContext.CanView(ResolveCanonicalPermissionKey(checkTabKey)) || SessionContext.CanView(formTypeName) || SessionContext.CanView(ResolveCanonicalPermissionKey(formTypeName));
                    if (!allowed)
                    {
                        MessageBox.Show($"Access Denied: You do not have permission to access '{tabName}'. Please contact your administrator.",
                            "Access Denied", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        try { formToOpen.Dispose(); } catch { }
                        return null;
                    }
                }

                LogFormEntry(tabName);
                // Auto-close Report Navigator when any form is opened, unless the user pinned it.
                if (_isReportNavigatorVisible && !_isReportNavigatorPinned) HideReportNavigator();
                // Check if tab already exists (skip when opening from favourites to allow multiple instances)
                if (!_openingFromFavourite)
                {
                    foreach (Infragistics.Win.UltraWinTabControl.UltraTab tab in tabControlMain.Tabs)
                    {
                        if (tab.Text == tabName)
                        {
                            if (tab.TabPage.Controls.Count > 0 && tab.TabPage.Controls[0] is Form existingForm)
                            {
                                if (existingForm.IsDisposed)
                                {
                                    tabControlMain.Tabs.Remove(tab);
                                    break;
                                }
                                else
                                {
                                    tabControlMain.SelectedTab = tab;
                                    existingForm.BringToFront();
                                    existingForm.Focus();
                                    if (formToOpen is Reports.SalesReports.frmSalesReportMasterDetail newSalesRpt && existingForm is Reports.SalesReports.frmSalesReportMasterDetail existingSalesRpt)
                                    {
                                        if (newSalesRpt.InitialFromDate.HasValue && newSalesRpt.InitialToDate.HasValue)
                                        {
                                            existingSalesRpt.ApplyDateRange(newSalesRpt.InitialFromDate.Value, newSalesRpt.InitialToDate.Value);
                                            existingSalesRpt.LoadData();
                                        }
                                    }
                                    else if (formToOpen is Reports.SalesReports.frmSalesProfit newProfitRpt && existingForm is Reports.SalesReports.frmSalesProfit existingProfitRpt)
                                    {
                                        if (newProfitRpt.InitialFromDate.HasValue && newProfitRpt.InitialToDate.HasValue)
                                        {
                                            existingProfitRpt.ApplyDateRange(newProfitRpt.InitialFromDate.Value, newProfitRpt.InitialToDate.Value);
                                            existingProfitRpt.LoadData();
                                        }
                                    }
                                    try { formToOpen.Dispose(); } catch { }
                                    return existingForm;
                                }
                            }
                            else
                            {
                                tabControlMain.SelectedTab = tab;
                                return null;
                            }
                        }
                    }
                }
                else
                {
                    // Generate unique tab name for favourite duplicates
                    int count = 1;
                    string originalName = tabName;
                    while (tabControlMain.Tabs.Cast<Infragistics.Win.UltraWinTabControl.UltraTab>().Any(t => t.Text == tabName))
                    {
                        count++;
                        tabName = $"{originalName} ({count})";
                    }
                }

                // Ensure form is properly initialized before embedding
                EnsureFormIsReady(formToOpen);

                // Set form properties for embedding
                formToOpen.TopLevel = false;
                formToOpen.FormBorderStyle = FormBorderStyle.None;
                formToOpen.Dock = DockStyle.Fill;
                formToOpen.Visible = true;
                formToOpen.WindowState = FormWindowState.Normal;

                // Apply current theme color to the new form
                formToOpen.BackColor = Color.FromArgb(
                    Math.Min(255, currentThemeColor.R + 5),
                    Math.Min(255, currentThemeColor.G + 5),
                    Math.Min(255, currentThemeColor.B + 5)
                );

                // Apply theme to all controls in the new form
                ApplyThemeToControls(formToOpen.Controls, currentThemeColor);

                // Apply active language to the newly opened form
                LanguageManager.ApplyLanguageToForm(formToOpen);

                // Create new tab
                string uniqueKey = $"Tab_{DateTime.Now.Ticks}_{tabName}";
                var newTab = tabControlMain.Tabs.Add(uniqueKey, tabName);
                newTab.Tag = toolKey ?? _lastActivatedToolKey; // Store toolbar key for favorites

                // Add form to tab page
                newTab.TabPage.Controls.Add(formToOpen);

                // Activate the tab
                tabControlMain.SelectedTab = newTab;

                // Apply active styling to the new tab
                ApplyTabStyling(newTab, true);

                // Update Hold/LastBill visibility based on active tab
                UpdateHoldToolVisibility();

                // Show and focus the form
                formToOpen.Show();
                formToOpen.BringToFront();
                formToOpen.Focus();

                // User Request: Apply auto-focus Home tab event to the fully loaded form
                AttachMouseEnterRecursively(formToOpen);

                // Force layout and refresh
                newTab.TabPage.PerformLayout();
                formToOpen.PerformLayout();
                Application.DoEvents(); // Process any pending messages

                // Wire up cleanup event
                formToOpen.FormClosed += (sender, e) =>
                {
                    try
                    {
                        if (newTab != null && tabControlMain.Tabs.Contains(newTab))
                        {
                            int prevIndex = Math.Max(0, newTab.Index - 1);
                            // Remove all controls first, then the tab
                            newTab.TabPage.Controls.Clear();
                            tabControlMain.Tabs.Remove(newTab);

                            if (tabControlMain.Tabs.Count > 0)
                            {
                                if (prevIndex >= 0 && prevIndex < tabControlMain.Tabs.Count)
                                {
                                    tabControlMain.SelectedTab = tabControlMain.Tabs[prevIndex];
                                }
                                else
                                {
                                    tabControlMain.SelectedTab = tabControlMain.Tabs[0];
                                }
                            }

                            // Force garbage collection of the closed form sooner
                            GC.Collect();
                        }
                        SyncReportNavigatorActiveItemWithOpenTabs();
                        UpdateHoldToolVisibility();
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"Error removing tab: {ex.Message}");
                    }
                };

                System.Diagnostics.Debug.WriteLine($"Successfully opened '{tabName}' in new tab");
                return formToOpen;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in OpenFormInTabSafe: {ex.Message}");
                MessageBox.Show($"Error opening form: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);

                if (formToOpen != null && !formToOpen.IsDisposed)
                {
                    formToOpen.Dispose();
                }
                return null;
            }
        }

        // (removed legacy template menu handlers and test button handlers)

        private void Home_Load(object sender, EventArgs e)
        {
            this.KeyPreview = true;

            toolStripStatusLabel1.Text = DataBase.Branch;
            toolStripStatusUserValLabel3.Text = DataBase.UserName;
            InitializeCustomStatusBar();
            ultraRadialMenu1.Show(this, new Point(Bounds.Right, Bounds.Top));

            // Initialize Language Manager listener
            LanguageManager.LanguageChanged += (s, ev) =>
            {
                try
                {
                    if (this.IsDisposed || !this.IsHandleCreated) return;
                    this.BeginInvoke(new Action(() =>
                    {
                        PopulateLanguageGroup();
                        LanguageManager.ApplyLanguageToRibbon(this.ultraToolbarsManager1);
                        LanguageManager.ApplyLanguageToForm(this);
                        foreach (Infragistics.Win.UltraWinTabControl.UltraTab tab in tabControlMain.Tabs)
                        {
                            if (tab != null)
                            {
                                string origTab = LanguageManager.GetString(tab.Text, tab.Text);
                                tab.Text = origTab;

                                foreach (Control c in tab.TabPage.Controls)
                                {
                                    if (c is Form tabForm)
                                    {
                                        LanguageManager.ApplyLanguageToForm(tabForm);
                                    }
                                    else if (c != null)
                                    {
                                        LanguageManager.ApplyLanguageToControls(c.Controls);
                                    }
                                }
                            }
                        }
                    }));
                }
                catch { }
            };
            LanguageManager.ApplyLanguageToRibbon(this.ultraToolbarsManager1);
            LanguageManager.ApplyLanguageToForm(this);

            // Initialize Report Navigator sidebar
            InitializeReportNavigator();
            closingAlertTimer.Start();

            // Set ExplorerBar Style to Outlook Navigation Pane
            ultraExplorerBarSideMenu.Style = Infragistics.Win.UltraWinExplorerBar.UltraExplorerBarStyle.OutlookNavigationPane;
            try
            {
                // Ensure Sidebar is minimized initially (like IRS POS reference)
                ultraExplorerBarSideMenu.NavigationPaneExpandedState = Infragistics.Win.UltraWinExplorerBar.NavigationPaneExpandedState.Collapsed;
                ultraExplorerBarSideMenu.Style = Infragistics.Win.UltraWinExplorerBar.UltraExplorerBarStyle.OutlookNavigationPane;

                // Handle item removing to bypass any built-in confirmation prompt
                ultraExplorerBarSideMenu.ItemRemoving += (s, args) =>
                {
                    // Just let it remove without prompt, but check if it's the Add button
                    if (args.Item.Key == "AddToFavourite")
                        args.Cancel = true; // Never allow removing the add button
                };

                // Handle item removed to persist the removal to file
                ultraExplorerBarSideMenu.ItemRemoved += (s, args) =>
                {
                    SaveAllFavorites();
                };

                // Add styling globally
                ultraExplorerBarSideMenu.NavigationPaneExpansionMode = Infragistics.Win.UltraWinExplorerBar.NavigationPaneExpansionMode.OnButtonClick;
                ultraExplorerBarSideMenu.NavigationOverflowButtonAreaVisible = false;
                ultraExplorerBarSideMenu.ItemClick += ultraExplorerBarSideMenu_ItemClick;
                ultraExplorerBarSideMenu.ContextMenuInitializing += ultraExplorerBarSideMenu_ContextMenuInitializing;
                LoadFavorites();

                // === STYLING TO MATCH IRS POS DESIGN ===

                // Style the overall ExplorerBar background
                ultraExplorerBarSideMenu.UseOsThemes = Infragistics.Win.DefaultableBoolean.False;
                ultraExplorerBarSideMenu.Appearance.BackColor = Color.FromArgb(215, 236, 255);

                // Style the "My Favourite Menu" group header
                var favGroup = ultraExplorerBarSideMenu.Groups["MyFavouriteMenu"];
                if (favGroup != null)
                {
                    // Set collapsed pane text to show "My Favourite Menu" instead of "Navigation Pane"
                    favGroup.Settings.NavigationPaneCollapsedGroupAreaText = "My Favourite Menu";
                    // Group header appearance - vibrant gradient
                    favGroup.Settings.AppearancesSmall.HeaderAppearance.BackColor = Color.FromArgb(0, 174, 219);
                    favGroup.Settings.AppearancesSmall.HeaderAppearance.BackColor2 = Color.FromArgb(0, 140, 186);
                    favGroup.Settings.AppearancesSmall.HeaderAppearance.BackGradientStyle = Infragistics.Win.GradientStyle.Vertical;
                    favGroup.Settings.AppearancesSmall.HeaderAppearance.ForeColor = Color.White;
                    favGroup.Settings.AppearancesSmall.HeaderAppearance.FontData.Bold = Infragistics.Win.DefaultableBoolean.True;
                    favGroup.Settings.AppearancesSmall.HeaderAppearance.FontData.SizeInPoints = 9f;

                    // Add heart icon to the group header (shows in minimized view)
                    try
                    {
                        favGroup.Settings.AppearancesSmall.HeaderAppearance.Image = PosBranch_Win.Properties.Resources.heart;
                    }
                    catch { }


                    favGroup.Settings.AppearancesSmall.HeaderAppearance.FontData.Name = "Segoe UI";

                    // Hot-track (hover) for group header 
                    favGroup.Settings.AppearancesSmall.HeaderHotTrackAppearance.BackColor = Color.FromArgb(0, 190, 235);
                    favGroup.Settings.AppearancesSmall.HeaderHotTrackAppearance.BackColor2 = Color.FromArgb(0, 155, 200);
                    favGroup.Settings.AppearancesSmall.HeaderHotTrackAppearance.ForeColor = Color.White;

                    // Item area background - clean light blue
                    favGroup.Settings.AppearancesSmall.ItemAreaAppearance.BackColor = Color.FromArgb(215, 236, 255);

                    // Equal padding on both sides so buttons don't touch the border
                    favGroup.Settings.ItemAreaInnerMargins.Left = 8;
                    favGroup.Settings.ItemAreaInnerMargins.Right = 8;
                    favGroup.Settings.ItemAreaInnerMargins.Top = 3;
                    favGroup.Settings.ItemAreaInnerMargins.Bottom = 3;
                    favGroup.Settings.ItemAreaOuterMargins.Left = 0;
                    favGroup.Settings.ItemAreaOuterMargins.Right = 0;
                    favGroup.Settings.ItemAreaOuterMargins.Top = 0;
                    favGroup.Settings.ItemAreaOuterMargins.Bottom = 0;

                    // Style all items in the favourite group as flat blue buttons
                    foreach (Infragistics.Win.UltraWinExplorerBar.UltraExplorerBarItem item in favGroup.Items)
                    {
                        StyleFavouriteItem(item);
                    }

                    // Force refresh after styling
                    ultraExplorerBarSideMenu.Refresh();
                }

                // Style "My Screen Colour" group header
                var screenGroup = ultraExplorerBarSideMenu.Groups["MyScreenColour"];
                if (screenGroup != null)
                {
                    screenGroup.Settings.AppearancesSmall.HeaderAppearance.BackColor = Color.FromArgb(0, 174, 219);
                    screenGroup.Settings.AppearancesSmall.HeaderAppearance.BackColor2 = Color.FromArgb(0, 140, 186);
                    screenGroup.Settings.AppearancesSmall.HeaderAppearance.BackGradientStyle = Infragistics.Win.GradientStyle.Vertical;
                    screenGroup.Settings.AppearancesSmall.HeaderAppearance.ForeColor = Color.White;
                    screenGroup.Settings.AppearancesSmall.HeaderAppearance.FontData.Bold = Infragistics.Win.DefaultableBoolean.True;
                    screenGroup.Settings.AppearancesSmall.HeaderAppearance.FontData.SizeInPoints = 9f;
                    screenGroup.Settings.AppearancesSmall.HeaderHotTrackAppearance.BackColor = Color.FromArgb(0, 190, 235);
                    screenGroup.Settings.AppearancesSmall.HeaderHotTrackAppearance.ForeColor = Color.White;

                    // Add icon to the group header (shows in minimized view)
                    try
                    {
                        screenGroup.Settings.AppearancesSmall.HeaderAppearance.Image = PosBranch_Win.Properties.Resources.color_selection;
                    }
                    catch { }
                }

                // Populate color palette blocks in MyScreenColour group
                PopulateColorPalette();

                // Style "My Language" group header
                var langGroup = ultraExplorerBarSideMenu.Groups["MyLanguage"];
                if (langGroup != null)
                {
                    langGroup.Settings.AppearancesSmall.HeaderAppearance.BackColor = Color.FromArgb(0, 174, 219);
                    langGroup.Settings.AppearancesSmall.HeaderAppearance.BackColor2 = Color.FromArgb(0, 140, 186);
                    langGroup.Settings.AppearancesSmall.HeaderAppearance.BackGradientStyle = Infragistics.Win.GradientStyle.Vertical;
                    langGroup.Settings.AppearancesSmall.HeaderAppearance.ForeColor = Color.White;
                    langGroup.Settings.AppearancesSmall.HeaderAppearance.FontData.Bold = Infragistics.Win.DefaultableBoolean.True;
                    langGroup.Settings.AppearancesSmall.HeaderAppearance.FontData.SizeInPoints = 9f;
                    langGroup.Settings.AppearancesSmall.HeaderHotTrackAppearance.BackColor = Color.FromArgb(0, 190, 235);
                    langGroup.Settings.AppearancesSmall.HeaderHotTrackAppearance.ForeColor = Color.White;

                    // Add icon to the group header (shows in minimized view)
                    try
                    {
                        langGroup.Settings.AppearancesSmall.HeaderAppearance.Image = PosBranch_Win.Properties.Resources.languages__2_;
                    }
                    catch { }
                }

                // Populate available languages inside "My Language" sidebar group
                PopulateLanguageGroup();

                // Wire up group selection/click to refresh language list
                ultraExplorerBarSideMenu.GroupClick += (s, args) =>
                {
                    if (args.Group != null && args.Group.Key == "MyLanguage")
                    {
                        PopulateLanguageGroup();
                    }
                };
                ultraExplorerBarSideMenu.SelectedGroupChanged += (s, args) =>
                {
                    if (args.Group != null && args.Group.Key == "MyLanguage")
                    {
                        PopulateLanguageGroup();
                    }
                };
            }
            catch { } // If property doesn't exist

            // Fix tab control appearance
            AdjustTabControlAppearance();

            // Apply role-based permissions to toolbar buttons
            ApplyRolePermissions();

            // Apply watermark logo to background
            ApplyWatermark();

            // Set tabControlMain BackColor programmatically - will be themed dynamically



            // Apply initial theme color
            UpdateHoldToolVisibility();

            // Ensure "Item Type" button exists in the Utilities ribbon
            EnsureItemTypeRibbonButton();

            // Ensure "SEARCH" button exists in the Home ribbon
            EnsureSearchRibbonButton();

            // Ensure "Vendor Payment Report" button exists in the Vendor ribbon
            EnsureVendorPaymentReportRibbonButton();
            EnsureDatewiseVendorPaymentReportRibbonButton();
            EnsureDatewiseCustomerPaymentReportRibbonButton();
            EnsureDatewiseExpenseReportRibbonButton();

            // Ensure Purchase, Stock Adjustment, Purchase Return, Sales Return, Payment, Receipt buttons exist in Home ribbon
            EnsureHomeTransactionRibbonButtons();
            EnsureSalesmanMasterButton();

            // Apply active persistent language to Home and all controls
            ApplyLanguageToAllForms();
        }


        /// Programmatically ensures the "Item Type" button exists in the Utilities ribbon group.
        /// Scans ALL tabs and groups to find the one that contains UnitMaster/Users/Paymode.
        /// Safe to call multiple times — never creates duplicates.
        /// </summary>
        private void EnsureSalesmanMasterButton()
        {
            var group = ultraToolbarsManager1.Ribbon.Tabs["ribbon1"].Groups["ItemMasterGroup"];
            foreach (var entry in new[] { new { Key = "SalesmanMaster", Caption = "Salesman Master" },
                new { Key = "SalesmanStockReport", Caption = "Salesman Stock Report" },
                new { Key = "SalesmanGroupItemReport", Caption = "Salesman Report" } })
            {
                if (!ultraToolbarsManager1.Tools.Exists(entry.Key))
                {
                    var tool = new Infragistics.Win.UltraWinToolbars.ButtonTool(entry.Key);
                    tool.SharedProps.Caption = entry.Caption;
                    ultraToolbarsManager1.Tools.Add(tool);
                }
                if (!group.Tools.Exists(entry.Key)) group.Tools.AddTool(entry.Key);
            }
        }

        private void EnsureItemTypeRibbonButton()
        {
            try
            {
                const string TOOL_KEY = "Item Type";

                // 1. Ensure the shared ButtonTool exists in the manager
                if (!ultraToolbarsManager1.Tools.Exists(TOOL_KEY))
                {
                    var btnTool = new Infragistics.Win.UltraWinToolbars.ButtonTool(TOOL_KEY);
                    btnTool.SharedProps.Caption = "Item Type";
                    btnTool.SharedProps.ToolTipText = "Manage Item Types";
                    btnTool.SharedProps.Enabled = true;
                    btnTool.SharedProps.Visible = true;
                    ultraToolbarsManager1.Tools.Add(btnTool);
                    System.Diagnostics.Debug.WriteLine("EnsureItemTypeRibbonButton: Created new ButtonTool 'Item Type'.");
                }

                // 2. Scan ALL ribbon tabs and groups to find the one with UnitMaster / Users / Paymode
                Infragistics.Win.UltraWinToolbars.RibbonGroup targetGroup = null;

                foreach (Infragistics.Win.UltraWinToolbars.RibbonTab tab in ultraToolbarsManager1.Ribbon.Tabs)
                {
                    System.Diagnostics.Debug.WriteLine($"  Tab: Key='{tab.Key}' Caption='{tab.Caption}'");
                    foreach (Infragistics.Win.UltraWinToolbars.RibbonGroup grp in tab.Groups)
                    {
                        System.Diagnostics.Debug.WriteLine($"    Group: Key='{grp.Key}' Caption='{grp.Caption}'");
                        foreach (Infragistics.Win.UltraWinToolbars.ToolBase tool in grp.Tools)
                        {
                            System.Diagnostics.Debug.WriteLine($"      Tool: Key='{tool.Key}'");
                            if (tool.Key == "UnitMaster" || tool.Key == "Users" ||
                                tool.Key == "PaymodeMaster" || tool.Key == "Paymode" ||
                                tool.Key == "Paymode Setup")
                            {
                                targetGroup = grp;
                                break;
                            }
                        }
                        if (targetGroup != null) break;
                    }
                    if (targetGroup != null) break;
                }

                if (targetGroup == null)
                {
                    System.Diagnostics.Debug.WriteLine("EnsureItemTypeRibbonButton: Could not find target group. Trying Utilities tab by caption...");

                    // Last resort: find tab whose caption contains "Utilities"
                    foreach (Infragistics.Win.UltraWinToolbars.RibbonTab tab in ultraToolbarsManager1.Ribbon.Tabs)
                    {
                        if (tab.Caption != null && tab.Caption.IndexOf("Utilities", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            if (tab.Groups.Count > 0)
                            {
                                targetGroup = tab.Groups[tab.Groups.Count - 1]; // use last group
                                break;
                            }
                        }
                    }
                }

                if (targetGroup == null)
                {
                    System.Diagnostics.Debug.WriteLine("EnsureItemTypeRibbonButton: No group found. Button cannot be added.");
                    return;
                }

                // 3. Check for duplicates
                foreach (Infragistics.Win.UltraWinToolbars.ToolBase existingTool in targetGroup.Tools)
                {
                    if (existingTool.Key == TOOL_KEY)
                    {
                        System.Diagnostics.Debug.WriteLine("EnsureItemTypeRibbonButton: Button already exists in group. Nothing to do.");
                        return;
                    }
                }

                // 4. Add to the group
                targetGroup.Tools.AddTool(TOOL_KEY);

                // 5. Ensure visibility/enabled
                ultraToolbarsManager1.Tools[TOOL_KEY].SharedProps.Enabled = true;
                ultraToolbarsManager1.Tools[TOOL_KEY].SharedProps.Visible = true;

                System.Diagnostics.Debug.WriteLine($"EnsureItemTypeRibbonButton: 'Item Type' button added to group '{targetGroup.Key}'/'{targetGroup.Caption}'.");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"EnsureItemTypeRibbonButton error: {ex.Message}");
            }
        }


        /// Programmatically ensures the "SEARCH" button (Ctrl+S) exists in the Home ribbon tab.
        /// When clicked or triggered by Ctrl+S, opens the Form Search dialog (FrmFormSearch).
        /// </summary>
        private void EnsureSearchRibbonButton()
        {
            try
            {
                const string TOOL_KEY = "Search";
                const string GROUP_KEY = "ribbonGroupSearch";

                // 1. Ensure the shared ButtonTool exists in the manager
                Infragistics.Win.UltraWinToolbars.ButtonTool btnTool;
                if (!ultraToolbarsManager1.Tools.Exists(TOOL_KEY))
                {
                    btnTool = new Infragistics.Win.UltraWinToolbars.ButtonTool(TOOL_KEY);
                    btnTool.SharedProps.Caption = "SEARCH";
                    btnTool.SharedProps.ToolTipText = "Search All Forms & Menus (Ctrl+S)";
                    btnTool.SharedProps.DisplayStyle = Infragistics.Win.UltraWinToolbars.ToolDisplayStyle.ImageAndText;
                    btnTool.SharedProps.Enabled = true;
                    btnTool.SharedProps.Visible = true;

                    // Apply high-res custom search icon
                    btnTool.SharedProps.AppearancesLarge.Appearance.Image = CreateSearchRibbonIcon(32);
                    btnTool.SharedProps.AppearancesSmall.Appearance.Image = CreateSearchRibbonIcon(16);

                    ultraToolbarsManager1.Tools.Add(btnTool);
                }
                else
                {
                    btnTool = ultraToolbarsManager1.Tools[TOOL_KEY] as Infragistics.Win.UltraWinToolbars.ButtonTool;
                    if (btnTool != null)
                    {
                        btnTool.SharedProps.Caption = "SEARCH";
                        btnTool.SharedProps.ToolTipText = "Search All Forms & Menus (Ctrl+S)";
                        btnTool.SharedProps.DisplayStyle = Infragistics.Win.UltraWinToolbars.ToolDisplayStyle.ImageAndText;
                        btnTool.SharedProps.Enabled = true;
                        btnTool.SharedProps.Visible = true;
                        if (btnTool.SharedProps.AppearancesLarge.Appearance.Image == null)
                        {
                            btnTool.SharedProps.AppearancesLarge.Appearance.Image = CreateSearchRibbonIcon(32);
                            btnTool.SharedProps.AppearancesSmall.Appearance.Image = CreateSearchRibbonIcon(16);
                        }
                    }
                }

                // 2. Find Home ribbon tab
                Infragistics.Win.UltraWinToolbars.RibbonTab homeTab = null;
                if (ultraToolbarsManager1.Ribbon != null && ultraToolbarsManager1.Ribbon.Tabs != null)
                {
                    if (ultraToolbarsManager1.Ribbon.Tabs.Exists("Home"))
                    {
                        homeTab = ultraToolbarsManager1.Ribbon.Tabs["Home"];
                    }
                    else
                    {
                        foreach (Infragistics.Win.UltraWinToolbars.RibbonTab tab in ultraToolbarsManager1.Ribbon.Tabs)
                        {
                            if (tab.Caption != null && tab.Caption.Equals("Home", StringComparison.OrdinalIgnoreCase))
                            {
                                homeTab = tab;
                                break;
                            }
                        }
                    }
                }

                if (homeTab == null) return;

                // 3. Find Log Off group so Search sits immediately after it (Exit -> Log Off -> Search)
                int logOffIndex = -1;
                for (int i = 0; i < homeTab.Groups.Count; i++)
                {
                    var g = homeTab.Groups[i];
                    if (g.Key == "ribbonGroup5" ||
                        (g.Caption != null && g.Caption.Equals("Ctrl+O", StringComparison.OrdinalIgnoreCase)) ||
                        g.Tools.Exists("LogIn"))
                    {
                        logOffIndex = i;
                        break;
                    }
                }

                Infragistics.Win.UltraWinToolbars.RibbonGroup searchGroup = null;
                if (homeTab.Groups.Exists(GROUP_KEY))
                {
                    searchGroup = homeTab.Groups[GROUP_KEY];
                }
                else
                {
                    foreach (Infragistics.Win.UltraWinToolbars.RibbonGroup grp in homeTab.Groups)
                    {
                        if (grp.Caption != null && grp.Caption.Equals("Ctrl+S", StringComparison.OrdinalIgnoreCase))
                        {
                            searchGroup = grp;
                            break;
                        }
                    }
                }

                int targetIndex = (logOffIndex >= 0) ? logOffIndex + 1 : -1;

                if (searchGroup == null)
                {
                    searchGroup = new Infragistics.Win.UltraWinToolbars.RibbonGroup(GROUP_KEY, "Ctrl+S");
                    if (targetIndex >= 0 && targetIndex <= homeTab.Groups.Count)
                    {
                        homeTab.Groups.Insert(targetIndex, searchGroup);
                    }
                    else
                    {
                        homeTab.Groups.Add(searchGroup);
                    }
                }
                else
                {
                    int currentIndex = homeTab.Groups.IndexOf(searchGroup);
                    if (targetIndex >= 0 && currentIndex != targetIndex)
                    {
                        homeTab.Groups.Remove(searchGroup);
                        int newLogOffIndex = -1;
                        for (int i = 0; i < homeTab.Groups.Count; i++)
                        {
                            var g = homeTab.Groups[i];
                            if (g.Key == "ribbonGroup5" ||
                                (g.Caption != null && g.Caption.Equals("Ctrl+O", StringComparison.OrdinalIgnoreCase)) ||
                                g.Tools.Exists("LogIn"))
                            {
                                newLogOffIndex = i;
                                break;
                            }
                        }
                        int newTarget = (newLogOffIndex >= 0) ? newLogOffIndex + 1 : homeTab.Groups.Count;
                        if (newTarget <= homeTab.Groups.Count)
                        {
                            homeTab.Groups.Insert(newTarget, searchGroup);
                        }
                        else
                        {
                            homeTab.Groups.Add(searchGroup);
                        }
                    }
                }

                // 4. Ensure tool instance in group with Large size
                if (!searchGroup.Tools.Exists(TOOL_KEY))
                {
                    var instanceTool = searchGroup.Tools.AddTool(TOOL_KEY);
                    if (instanceTool != null)
                    {
                        instanceTool.InstanceProps.PreferredSizeOnRibbon = Infragistics.Win.UltraWinToolbars.RibbonToolSize.Large;
                        instanceTool.InstanceProps.MinimumSizeOnRibbon = Infragistics.Win.UltraWinToolbars.RibbonToolSize.Large;
                    }
                }
                else
                {
                    var instanceTool = searchGroup.Tools[TOOL_KEY];
                    if (instanceTool != null)
                    {
                        instanceTool.InstanceProps.PreferredSizeOnRibbon = Infragistics.Win.UltraWinToolbars.RibbonToolSize.Large;
                        instanceTool.InstanceProps.MinimumSizeOnRibbon = Infragistics.Win.UltraWinToolbars.RibbonToolSize.Large;
                    }
                }

                if (ultraToolbarsManager1.Tools.Exists(TOOL_KEY))
                {
                    ultraToolbarsManager1.Tools[TOOL_KEY].SharedProps.Enabled = true;
                    ultraToolbarsManager1.Tools[TOOL_KEY].SharedProps.Visible = true;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"EnsureSearchRibbonButton error: {ex.Message}");
            }
        }

        private static Image CreateSearchRibbonIcon(int size)
        {
            Bitmap bmp = new Bitmap(size, size);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.Clear(Color.Transparent);

                float s = size / 32f;

                // Magnifying glass lens
                float cx = 4f * s;
                float cy = 4f * s;
                float d = 17f * s;

                // Glass lens gradient fill
                using (LinearGradientBrush brush = new LinearGradientBrush(
                    new RectangleF(cx, cy, d, d),
                    Color.FromArgb(225, 243, 255),
                    Color.FromArgb(145, 200, 248),
                    LinearGradientMode.ForwardDiagonal))
                {
                    g.FillEllipse(brush, cx, cy, d, d);
                }

                // Glass lens rim
                using (Pen rimPen = new Pen(Color.FromArgb(0, 114, 206), 2.8f * s))
                {
                    g.DrawEllipse(rimPen, cx + 0.5f, cy + 0.5f, d - 1f, d - 1f);
                }

                // Lens reflection / highlight arc
                using (Pen glarePen = new Pen(Color.FromArgb(200, 255, 255, 255), 1.6f * s))
                {
                    g.DrawArc(glarePen, cx + 3f * s, cy + 3f * s, d - 6f * s, d - 6f * s, 190, 80);
                }

                // Handle shadow
                using (Pen shadowPen = new Pen(Color.FromArgb(50, 0, 0, 0), 4.2f * s))
                {
                    shadowPen.StartCap = LineCap.Round;
                    shadowPen.EndCap = LineCap.Round;
                    g.DrawLine(shadowPen, 18.5f * s, 18.5f * s, 27.5f * s, 27.5f * s);
                }

                // Handle body
                using (Pen handlePen = new Pen(Color.FromArgb(0, 85, 160), 3.4f * s))
                {
                    handlePen.StartCap = LineCap.Round;
                    handlePen.EndCap = LineCap.Round;
                    g.DrawLine(handlePen, 17.5f * s, 17.5f * s, 26.5f * s, 26.5f * s);
                }

                // Handle inner highlight
                using (Pen handleGlow = new Pen(Color.FromArgb(100, 190, 255), 1.5f * s))
                {
                    handleGlow.StartCap = LineCap.Round;
                    handleGlow.EndCap = LineCap.Round;
                    g.DrawLine(handleGlow, 18.5f * s, 18.5f * s, 25.5f * s, 25.5f * s);
                }
            }
            return bmp;
        }


        /// Programmatically ensures the "Vendor Payment Report" button exists in the Vendor ribbon tab.
        /// Places it directly in the Report group so users can easily launch it from the ribbon.
        /// Safe to call multiple times.
        /// </summary>
        /// <summary>
        /// Programmatically ensures the "Date-wise Vendor Payment Report" button exists in the Vendor ribbon tab.
        /// </summary>
        /// <summary>
        /// Programmatically ensures the "Date-wise Customer Payment Report" button exists in the Customer ribbon tab.
        /// </summary>
        /// <summary>
        /// Programmatically ensures the "Date-wise Expense Report" button exists in the Accounts ribbon tab.
        /// </summary>
        private void EnsureDatewiseExpenseReportRibbonButton()
        {
            try
            {
                const string TOOL_KEY = "DatewiseExpenseReport";

                Infragistics.Win.UltraWinToolbars.ButtonTool btnTool;
                if (!ultraToolbarsManager1.Tools.Exists(TOOL_KEY))
                {
                    btnTool = new Infragistics.Win.UltraWinToolbars.ButtonTool(TOOL_KEY);
                    btnTool.SharedProps.Caption = "Date-wise Expense";
                    btnTool.SharedProps.ToolTipText = "Date-wise Expense Report";
                    btnTool.SharedProps.DisplayStyle = Infragistics.Win.UltraWinToolbars.ToolDisplayStyle.ImageAndText;
                    btnTool.SharedProps.Enabled = true;
                    btnTool.SharedProps.Visible = true;

                    if (ultraToolbarsManager1.Tools.Exists("GeneralPayment"))
                    {
                        var gTool = ultraToolbarsManager1.Tools["GeneralPayment"] as Infragistics.Win.UltraWinToolbars.ButtonTool;
                        if (gTool?.SharedProps?.AppearancesLarge?.Appearance?.Image != null)
                        {
                            btnTool.SharedProps.AppearancesLarge.Appearance.Image = gTool.SharedProps.AppearancesLarge.Appearance.Image;
                        }
                    }
                    else if (ultraToolbarsManager1.Tools.Exists("Payment"))
                    {
                        var pTool = ultraToolbarsManager1.Tools["Payment"] as Infragistics.Win.UltraWinToolbars.ButtonTool;
                        if (pTool?.SharedProps?.AppearancesLarge?.Appearance?.Image != null)
                        {
                            btnTool.SharedProps.AppearancesLarge.Appearance.Image = pTool.SharedProps.AppearancesLarge.Appearance.Image;
                        }
                    }

                    ultraToolbarsManager1.Tools.Add(btnTool);
                }
                else
                {
                    btnTool = ultraToolbarsManager1.Tools[TOOL_KEY] as Infragistics.Win.UltraWinToolbars.ButtonTool;
                    if (btnTool != null)
                    {
                        btnTool.SharedProps.Caption = "Date-wise Expense";
                        btnTool.SharedProps.ToolTipText = "Date-wise Expense Report";
                        btnTool.SharedProps.DisplayStyle = Infragistics.Win.UltraWinToolbars.ToolDisplayStyle.ImageAndText;
                        btnTool.SharedProps.Enabled = true;
                        btnTool.SharedProps.Visible = true;
                    }
                }

                Infragistics.Win.UltraWinToolbars.RibbonTab accountsTab = null;
                if (ultraToolbarsManager1.Ribbon != null && ultraToolbarsManager1.Ribbon.Tabs != null)
                {
                    if (ultraToolbarsManager1.Ribbon.Tabs.Exists("ribbon3"))
                    {
                        accountsTab = ultraToolbarsManager1.Ribbon.Tabs["ribbon3"];
                    }
                    else
                    {
                        foreach (Infragistics.Win.UltraWinToolbars.RibbonTab tab in ultraToolbarsManager1.Ribbon.Tabs)
                        {
                            if (tab.Caption != null && tab.Caption.Equals("Accounts", StringComparison.OrdinalIgnoreCase))
                            {
                                accountsTab = tab;
                                break;
                            }
                        }
                    }
                }

                if (accountsTab == null) return;

                Infragistics.Win.UltraWinToolbars.RibbonGroup reportGroup = null;
                if (accountsTab.Groups.Exists("ribbonGroup32"))
                {
                    reportGroup = accountsTab.Groups["ribbonGroup32"];
                }
                else
                {
                    foreach (Infragistics.Win.UltraWinToolbars.RibbonGroup grp in accountsTab.Groups)
                    {
                        if (grp.Caption != null && grp.Caption.IndexOf("Financial", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            reportGroup = grp;
                            break;
                        }
                    }
                }

                if (reportGroup != null)
                {
                    if (!reportGroup.Tools.Exists(TOOL_KEY))
                    {
                        var instanceTool = reportGroup.Tools.InsertTool(reportGroup.Tools.Count, TOOL_KEY);
                        if (instanceTool != null)
                        {
                            instanceTool.InstanceProps.PreferredSizeOnRibbon = Infragistics.Win.UltraWinToolbars.RibbonToolSize.Large;
                            instanceTool.InstanceProps.MinimumSizeOnRibbon = Infragistics.Win.UltraWinToolbars.RibbonToolSize.Large;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"EnsureDatewiseExpenseReportRibbonButton error: {ex.Message}");
            }
        }

        private void EnsureDatewiseCustomerPaymentReportRibbonButton()
        {
            try
            {
                const string TOOL_KEY = "DatewiseCustomerPaymentReport";

                Infragistics.Win.UltraWinToolbars.ButtonTool btnTool;
                if (!ultraToolbarsManager1.Tools.Exists(TOOL_KEY))
                {
                    btnTool = new Infragistics.Win.UltraWinToolbars.ButtonTool(TOOL_KEY);
                    btnTool.SharedProps.Caption = "Date-wise Payment";
                    btnTool.SharedProps.ToolTipText = "Date-wise Customer Payment Report";
                    btnTool.SharedProps.DisplayStyle = Infragistics.Win.UltraWinToolbars.ToolDisplayStyle.ImageAndText;
                    btnTool.SharedProps.Enabled = true;
                    btnTool.SharedProps.Visible = true;

                    if (ultraToolbarsManager1.Tools.Exists("CustomerReceiptReport"))
                    {
                        var vTool = ultraToolbarsManager1.Tools["CustomerReceiptReport"] as Infragistics.Win.UltraWinToolbars.ButtonTool;
                        if (vTool?.SharedProps?.AppearancesLarge?.Appearance?.Image != null)
                        {
                            btnTool.SharedProps.AppearancesLarge.Appearance.Image = vTool.SharedProps.AppearancesLarge.Appearance.Image;
                        }
                    }
                    else if (ultraToolbarsManager1.Tools.Exists("CustomerOutstandingReport"))
                    {
                        var vTool = ultraToolbarsManager1.Tools["CustomerOutstandingReport"] as Infragistics.Win.UltraWinToolbars.ButtonTool;
                        if (vTool?.SharedProps?.AppearancesLarge?.Appearance?.Image != null)
                        {
                            btnTool.SharedProps.AppearancesLarge.Appearance.Image = vTool.SharedProps.AppearancesLarge.Appearance.Image;
                        }
                    }
                    else if (ultraToolbarsManager1.Tools.Exists("Receipt"))
                    {
                        var rTool = ultraToolbarsManager1.Tools["Receipt"] as Infragistics.Win.UltraWinToolbars.ButtonTool;
                        if (rTool?.SharedProps?.AppearancesLarge?.Appearance?.Image != null)
                        {
                            btnTool.SharedProps.AppearancesLarge.Appearance.Image = rTool.SharedProps.AppearancesLarge.Appearance.Image;
                        }
                    }

                    ultraToolbarsManager1.Tools.Add(btnTool);
                }
                else
                {
                    btnTool = ultraToolbarsManager1.Tools[TOOL_KEY] as Infragistics.Win.UltraWinToolbars.ButtonTool;
                    if (btnTool != null)
                    {
                        btnTool.SharedProps.Caption = "Date-wise Payment";
                        btnTool.SharedProps.ToolTipText = "Date-wise Customer Payment Report";
                        btnTool.SharedProps.DisplayStyle = Infragistics.Win.UltraWinToolbars.ToolDisplayStyle.ImageAndText;
                        btnTool.SharedProps.Enabled = true;
                        btnTool.SharedProps.Visible = true;
                    }
                }

                Infragistics.Win.UltraWinToolbars.RibbonTab customerTab = null;
                if (ultraToolbarsManager1.Ribbon != null && ultraToolbarsManager1.Ribbon.Tabs != null)
                {
                    if (ultraToolbarsManager1.Ribbon.Tabs.Exists("ribbonCustomer"))
                    {
                        customerTab = ultraToolbarsManager1.Ribbon.Tabs["ribbonCustomer"];
                    }
                    else
                    {
                        foreach (Infragistics.Win.UltraWinToolbars.RibbonTab tab in ultraToolbarsManager1.Ribbon.Tabs)
                        {
                            if (tab.Caption != null && tab.Caption.Equals("Customer", StringComparison.OrdinalIgnoreCase))
                            {
                                customerTab = tab;
                                break;
                            }
                        }
                    }
                }

                if (customerTab == null) return;

                Infragistics.Win.UltraWinToolbars.RibbonGroup reportGroup = null;
                if (customerTab.Groups.Exists("CustomerReport"))
                {
                    reportGroup = customerTab.Groups["CustomerReport"];
                }
                else if (customerTab.Groups.Exists("ribbonGroup36"))
                {
                    reportGroup = customerTab.Groups["ribbonGroup36"];
                }
                else
                {
                    foreach (Infragistics.Win.UltraWinToolbars.RibbonGroup grp in customerTab.Groups)
                    {
                        if (grp.Caption != null && grp.Caption.Equals("Report", StringComparison.OrdinalIgnoreCase))
                        {
                            reportGroup = grp;
                            break;
                        }
                    }
                }

                if (reportGroup != null)
                {
                    if (!reportGroup.Tools.Exists(TOOL_KEY))
                    {
                        var instanceTool = reportGroup.Tools.InsertTool(reportGroup.Tools.Count, TOOL_KEY);
                        if (instanceTool != null)
                        {
                            instanceTool.InstanceProps.PreferredSizeOnRibbon = Infragistics.Win.UltraWinToolbars.RibbonToolSize.Large;
                            instanceTool.InstanceProps.MinimumSizeOnRibbon = Infragistics.Win.UltraWinToolbars.RibbonToolSize.Large;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"EnsureDatewiseCustomerPaymentReportRibbonButton error: {ex.Message}");
            }
        }

        private void EnsureDatewiseVendorPaymentReportRibbonButton()
        {
            try
            {
                const string TOOL_KEY = "DatewiseVendorPaymentReport";

                Infragistics.Win.UltraWinToolbars.ButtonTool btnTool;
                if (!ultraToolbarsManager1.Tools.Exists(TOOL_KEY))
                {
                    btnTool = new Infragistics.Win.UltraWinToolbars.ButtonTool(TOOL_KEY);
                    btnTool.SharedProps.Caption = "Date-wise Payment";
                    btnTool.SharedProps.ToolTipText = "Date-wise Vendor Payment Report";
                    btnTool.SharedProps.DisplayStyle = Infragistics.Win.UltraWinToolbars.ToolDisplayStyle.ImageAndText;
                    btnTool.SharedProps.Enabled = true;
                    btnTool.SharedProps.Visible = true;

                    if (ultraToolbarsManager1.Tools.Exists("VendorPaymentReport"))
                    {
                        var vTool = ultraToolbarsManager1.Tools["VendorPaymentReport"] as Infragistics.Win.UltraWinToolbars.ButtonTool;
                        if (vTool?.SharedProps?.AppearancesLarge?.Appearance?.Image != null)
                        {
                            btnTool.SharedProps.AppearancesLarge.Appearance.Image = vTool.SharedProps.AppearancesLarge.Appearance.Image;
                        }
                    }
                    else if (ultraToolbarsManager1.Tools.Exists("Payment"))
                    {
                        var payTool = ultraToolbarsManager1.Tools["Payment"] as Infragistics.Win.UltraWinToolbars.ButtonTool;
                        if (payTool?.SharedProps?.AppearancesLarge?.Appearance?.Image != null)
                        {
                            btnTool.SharedProps.AppearancesLarge.Appearance.Image = payTool.SharedProps.AppearancesLarge.Appearance.Image;
                        }
                    }

                    ultraToolbarsManager1.Tools.Add(btnTool);
                }
                else
                {
                    btnTool = ultraToolbarsManager1.Tools[TOOL_KEY] as Infragistics.Win.UltraWinToolbars.ButtonTool;
                    if (btnTool != null)
                    {
                        btnTool.SharedProps.Caption = "Date-wise Payment";
                        btnTool.SharedProps.ToolTipText = "Date-wise Vendor Payment Report";
                        btnTool.SharedProps.DisplayStyle = Infragistics.Win.UltraWinToolbars.ToolDisplayStyle.ImageAndText;
                        btnTool.SharedProps.Enabled = true;
                        btnTool.SharedProps.Visible = true;
                    }
                }

                Infragistics.Win.UltraWinToolbars.RibbonTab vendorTab = null;
                if (ultraToolbarsManager1.Ribbon != null && ultraToolbarsManager1.Ribbon.Tabs != null)
                {
                    if (ultraToolbarsManager1.Ribbon.Tabs.Exists("ribbon4"))
                    {
                        vendorTab = ultraToolbarsManager1.Ribbon.Tabs["ribbon4"];
                    }
                    else
                    {
                        foreach (Infragistics.Win.UltraWinToolbars.RibbonTab tab in ultraToolbarsManager1.Ribbon.Tabs)
                        {
                            if (tab.Caption != null && tab.Caption.Equals("Vendor", StringComparison.OrdinalIgnoreCase))
                            {
                                vendorTab = tab;
                                break;
                            }
                        }
                    }
                }

                if (vendorTab == null) return;

                Infragistics.Win.UltraWinToolbars.RibbonGroup reportGroup = null;
                if (vendorTab.Groups.Exists("ribbonGroup2"))
                {
                    reportGroup = vendorTab.Groups["ribbonGroup2"];
                }
                else
                {
                    foreach (Infragistics.Win.UltraWinToolbars.RibbonGroup grp in vendorTab.Groups)
                    {
                        if (grp.Caption != null && grp.Caption.Equals("Report", StringComparison.OrdinalIgnoreCase))
                        {
                            reportGroup = grp;
                            break;
                        }
                    }
                }

                if (reportGroup != null)
                {
                    if (!reportGroup.Tools.Exists(TOOL_KEY))
                    {
                        var instanceTool = reportGroup.Tools.InsertTool(1, TOOL_KEY);
                        if (instanceTool != null)
                        {
                            instanceTool.InstanceProps.PreferredSizeOnRibbon = Infragistics.Win.UltraWinToolbars.RibbonToolSize.Large;
                            instanceTool.InstanceProps.MinimumSizeOnRibbon = Infragistics.Win.UltraWinToolbars.RibbonToolSize.Large;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"EnsureDatewiseVendorPaymentReportRibbonButton error: {ex.Message}");
            }
        }

        private void EnsureVendorPaymentReportRibbonButton()
        {
            try
            {
                const string TOOL_KEY = "VendorPaymentReport";

                // 1. Ensure shared ButtonTool exists in ultraToolbarsManager1
                Infragistics.Win.UltraWinToolbars.ButtonTool btnTool;
                if (!ultraToolbarsManager1.Tools.Exists(TOOL_KEY))
                {
                    btnTool = new Infragistics.Win.UltraWinToolbars.ButtonTool(TOOL_KEY);
                    btnTool.SharedProps.Caption = "Payment Report";
                    btnTool.SharedProps.ToolTipText = "Vendor Payment Report";
                    btnTool.SharedProps.DisplayStyle = Infragistics.Win.UltraWinToolbars.ToolDisplayStyle.ImageAndText;
                    btnTool.SharedProps.Enabled = true;
                    btnTool.SharedProps.Visible = true;

                    if (ultraToolbarsManager1.Tools.Exists("Payment"))
                    {
                        var payTool = ultraToolbarsManager1.Tools["Payment"] as Infragistics.Win.UltraWinToolbars.ButtonTool;
                        if (payTool?.SharedProps?.AppearancesLarge?.Appearance?.Image != null)
                        {
                            btnTool.SharedProps.AppearancesLarge.Appearance.Image = payTool.SharedProps.AppearancesLarge.Appearance.Image;
                        }
                    }

                    ultraToolbarsManager1.Tools.Add(btnTool);
                }
                else
                {
                    btnTool = ultraToolbarsManager1.Tools[TOOL_KEY] as Infragistics.Win.UltraWinToolbars.ButtonTool;
                    if (btnTool != null)
                    {
                        btnTool.SharedProps.Caption = "Payment Report";
                        btnTool.SharedProps.ToolTipText = "Vendor Payment Report";
                        btnTool.SharedProps.DisplayStyle = Infragistics.Win.UltraWinToolbars.ToolDisplayStyle.ImageAndText;
                        btnTool.SharedProps.Enabled = true;
                        btnTool.SharedProps.Visible = true;

                        if (btnTool.SharedProps.AppearancesLarge.Appearance.Image == null && ultraToolbarsManager1.Tools.Exists("Payment"))
                        {
                            var payTool = ultraToolbarsManager1.Tools["Payment"] as Infragistics.Win.UltraWinToolbars.ButtonTool;
                            if (payTool?.SharedProps?.AppearancesLarge?.Appearance?.Image != null)
                            {
                                btnTool.SharedProps.AppearancesLarge.Appearance.Image = payTool.SharedProps.AppearancesLarge.Appearance.Image;
                            }
                        }
                    }
                }

                // 2. Find Vendor ribbon tab (key 'ribbon4' or caption 'Vendor')
                Infragistics.Win.UltraWinToolbars.RibbonTab vendorTab = null;
                if (ultraToolbarsManager1.Ribbon != null && ultraToolbarsManager1.Ribbon.Tabs != null)
                {
                    if (ultraToolbarsManager1.Ribbon.Tabs.Exists("ribbon4"))
                    {
                        vendorTab = ultraToolbarsManager1.Ribbon.Tabs["ribbon4"];
                    }
                    else
                    {
                        foreach (Infragistics.Win.UltraWinToolbars.RibbonTab tab in ultraToolbarsManager1.Ribbon.Tabs)
                        {
                            if (tab.Caption != null && tab.Caption.Equals("Vendor", StringComparison.OrdinalIgnoreCase))
                            {
                                vendorTab = tab;
                                break;
                            }
                        }
                    }
                }

                if (vendorTab == null) return;

                // 3. Find Report group in Vendor tab (key 'ribbonGroup2' or caption 'Report')
                Infragistics.Win.UltraWinToolbars.RibbonGroup reportGroup = null;
                if (vendorTab.Groups.Exists("ribbonGroup2"))
                {
                    reportGroup = vendorTab.Groups["ribbonGroup2"];
                }
                else
                {
                    foreach (Infragistics.Win.UltraWinToolbars.RibbonGroup grp in vendorTab.Groups)
                    {
                        if (grp.Caption != null && grp.Caption.Equals("Report", StringComparison.OrdinalIgnoreCase))
                        {
                            reportGroup = grp;
                            break;
                        }
                    }
                }

                if (reportGroup != null)
                {
                    if (!reportGroup.Tools.Exists(TOOL_KEY))
                    {
                        var instanceTool = reportGroup.Tools.InsertTool(0, TOOL_KEY);
                        if (instanceTool != null)
                        {
                            instanceTool.InstanceProps.PreferredSizeOnRibbon = Infragistics.Win.UltraWinToolbars.RibbonToolSize.Large;
                            instanceTool.InstanceProps.MinimumSizeOnRibbon = Infragistics.Win.UltraWinToolbars.RibbonToolSize.Large;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"EnsureVendorPaymentReportRibbonButton error: {ex.Message}");
            }
        }


        /// Programmatically ensures the Purchase, Stock Adjustment, Purchase Return, Sales Return, Payment, Receipt
        /// buttons exist in the Home ribbon tab immediately following the Exit (F4) button.
        /// Safe to call multiple times without creating duplicates.
        /// </summary>
        private void EnsureHomeTransactionRibbonButtons()
        {
            try
            {
                // 1. Locate Home ribbon tab
                Infragistics.Win.UltraWinToolbars.RibbonTab homeTab = null;
                if (ultraToolbarsManager1.Ribbon != null && ultraToolbarsManager1.Ribbon.Tabs != null)
                {
                    if (ultraToolbarsManager1.Ribbon.Tabs.Exists("Home"))
                    {
                        homeTab = ultraToolbarsManager1.Ribbon.Tabs["Home"];
                    }
                    else
                    {
                        foreach (Infragistics.Win.UltraWinToolbars.RibbonTab tab in ultraToolbarsManager1.Ribbon.Tabs)
                        {
                            if (tab.Caption != null && tab.Caption.Equals("Home", StringComparison.OrdinalIgnoreCase))
                            {
                                homeTab = tab;
                                break;
                            }
                        }
                    }
                }

                if (homeTab == null) return;

                // 2. Ensure shared tools have large appearance and proper captions
                if (ultraToolbarsManager1.Tools.Exists("Purchase"))
                {
                    var pTool = ultraToolbarsManager1.Tools["Purchase"] as Infragistics.Win.UltraWinToolbars.ButtonTool;
                    if (pTool?.SharedProps != null)
                    {
                        pTool.SharedProps.Caption = "Purchase";
                        if (pTool.SharedProps.AppearancesLarge.Appearance.Image == null && pTool.SharedProps.AppearancesSmall.Appearance.Image != null)
                        {
                            pTool.SharedProps.AppearancesLarge.Appearance.Image = pTool.SharedProps.AppearancesSmall.Appearance.Image;
                        }
                    }
                }

                if (ultraToolbarsManager1.Tools.Exists("Payment"))
                {
                    var payTool = ultraToolbarsManager1.Tools["Payment"] as Infragistics.Win.UltraWinToolbars.ButtonTool;
                    if (payTool?.SharedProps != null)
                    {
                        payTool.SharedProps.Caption = "Payment";
                        if (payTool.SharedProps.AppearancesSmall.Appearance.Image == null && payTool.SharedProps.AppearancesLarge.Appearance.Image != null)
                        {
                            payTool.SharedProps.AppearancesSmall.Appearance.Image = payTool.SharedProps.AppearancesLarge.Appearance.Image;
                        }
                    }
                }

                if (ultraToolbarsManager1.Tools.Exists("Receipt"))
                {
                    var recTool = ultraToolbarsManager1.Tools["Receipt"] as Infragistics.Win.UltraWinToolbars.ButtonTool;
                    if (recTool?.SharedProps != null)
                    {
                        recTool.SharedProps.Caption = "Receipt";
                        if (recTool.SharedProps.AppearancesSmall.Appearance.Image == null && recTool.SharedProps.AppearancesLarge.Appearance.Image != null)
                        {
                            recTool.SharedProps.AppearancesSmall.Appearance.Image = recTool.SharedProps.AppearancesLarge.Appearance.Image;
                        }
                    }
                }

                if (homeTab.Groups.Exists("ribbonGroupPurchaseReturnHome"))
                {
                    homeTab.Groups.Remove(homeTab.Groups["ribbonGroupPurchaseReturnHome"]);
                }
                if (homeTab.Groups.Exists("ribbonGroupSalesReturnHome"))
                {
                    homeTab.Groups.Remove(homeTab.Groups["ribbonGroupSalesReturnHome"]);
                }

                var items = new (string GroupKey, string Caption, string ToolKey)[]
                {
                    ("ribbonGroupPurchaseHome", "Ctrl+F3", "Purchase"),
                    ("ribbonGroupStockAdjHome", "Ctrl+F5", "stockadjustment"),
                    ("ribbonGroupPaymentHome", "Ctrl+F9", "Payment"),
                    ("ribbonGroupReceiptHome", "Ctrl+F11", "Receipt")
                };

                // Find index after Search group or Log Off group so transaction buttons follow them
                int insertIndex = homeTab.Groups.Count;
                if (homeTab.Groups.Exists("ribbonGroupSearch"))
                {
                    insertIndex = homeTab.Groups.IndexOf(homeTab.Groups["ribbonGroupSearch"]) + 1;
                }
                else
                {
                    for (int i = 0; i < homeTab.Groups.Count; i++)
                    {
                        var grp = homeTab.Groups[i];
                        if (grp.Key == "ribbonGroup5" ||
                            (grp.Caption != null && (grp.Caption.Equals("Ctrl+O", StringComparison.OrdinalIgnoreCase) || grp.Caption.Equals("Ctrl+S", StringComparison.OrdinalIgnoreCase))) ||
                            grp.Tools.Exists("LogIn") || grp.Tools.Exists("Search"))
                        {
                            insertIndex = i + 1;
                        }
                    }
                }

                foreach (var item in items)
                {
                    Infragistics.Win.UltraWinToolbars.RibbonGroup grp = null;
                    if (homeTab.Groups.Exists(item.GroupKey))
                    {
                        grp = homeTab.Groups[item.GroupKey];
                    }
                    else
                    {
                        grp = new Infragistics.Win.UltraWinToolbars.RibbonGroup(item.GroupKey, item.Caption);
                        if (insertIndex >= 0 && insertIndex <= homeTab.Groups.Count)
                        {
                            homeTab.Groups.Insert(insertIndex, grp);
                        }
                        else
                        {
                            homeTab.Groups.Add(grp);
                        }
                    }

                    grp.Caption = item.Caption;
                    grp.Visible = true;

                    if (!grp.Tools.Exists(item.ToolKey))
                    {
                        var tool = grp.Tools.AddTool(item.ToolKey);
                        if (tool != null)
                        {
                            tool.InstanceProps.PreferredSizeOnRibbon = Infragistics.Win.UltraWinToolbars.RibbonToolSize.Large;
                            tool.InstanceProps.MinimumSizeOnRibbon = Infragistics.Win.UltraWinToolbars.RibbonToolSize.Large;
                        }
                    }
                    else
                    {
                        var tool = grp.Tools[item.ToolKey];
                        if (tool != null)
                        {
                            tool.InstanceProps.PreferredSizeOnRibbon = Infragistics.Win.UltraWinToolbars.RibbonToolSize.Large;
                            tool.InstanceProps.MinimumSizeOnRibbon = Infragistics.Win.UltraWinToolbars.RibbonToolSize.Large;
                        }
                    }

                    if (ultraToolbarsManager1.Tools.Exists(item.ToolKey))
                    {
                        ultraToolbarsManager1.Tools[item.ToolKey].SharedProps.Visible = true;
                        ultraToolbarsManager1.Tools[item.ToolKey].SharedProps.Enabled = true;
                    }

                    insertIndex = homeTab.Groups.IndexOf(grp) + 1;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"EnsureHomeTransactionRibbonButtons error: {ex.Message}");
            }
        }

        private void ApplyWatermark()
        {
            try
            {
                string logoPath = null;
                string[] possiblePaths = new string[]
                {
                    System.IO.Path.Combine(System.AppDomain.CurrentDomain.BaseDirectory, "Resources", "splash_logo.png"),
                    System.IO.Path.Combine(System.AppDomain.CurrentDomain.BaseDirectory, "..", "..", "Resources", "splash_logo.png"),
                    System.IO.Path.Combine(System.AppDomain.CurrentDomain.BaseDirectory, "..", "Resources", "splash_logo.png")
                };

                foreach (string path in possiblePaths)
                {
                    if (System.IO.File.Exists(path))
                    {
                        logoPath = path;
                        break;
                    }
                }

                if (logoPath != null)
                {
                    using (Image original = Image.FromFile(logoPath))
                    {
                        // Create a watermark with 15% opacity
                        Bitmap watermark = new Bitmap(original.Width, original.Height);
                        using (Graphics g = Graphics.FromImage(watermark))
                        {
                            System.Drawing.Imaging.ColorMatrix matrix = new System.Drawing.Imaging.ColorMatrix();
                            matrix.Matrix33 = 0.15f; // 15% Opacity for "lil minimal blend in"
                            System.Drawing.Imaging.ImageAttributes attributes = new System.Drawing.Imaging.ImageAttributes();
                            attributes.SetColorMatrix(matrix, System.Drawing.Imaging.ColorMatrixFlag.Default, System.Drawing.Imaging.ColorAdjustType.Bitmap);
                            g.DrawImage(original, new Rectangle(0, 0, original.Width, original.Height), 0, 0, original.Width, original.Height, GraphicsUnit.Pixel, attributes);
                        }

                        // Set as background
                        this.tabControlMain.Appearance.ImageBackground = watermark;
                        this.tabControlMain.Appearance.ImageBackgroundStyle = Infragistics.Win.ImageBackgroundStyle.Centered;
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error applying watermark: {ex.Message}");
            }
        }


        /// Adjusts the tab control appearance
        /// </summary>
        private void AdjustTabControlAppearance()
        {
            try
            {
                // Disable OS themes for custom styling
                tabControlMain.UseOsThemes = Infragistics.Win.DefaultableBoolean.False;
                tabControlMain.AllowTabMoving = true;

                // Set matching light blue background
                tabControlMain.BackColor = System.Drawing.Color.FromArgb(240, 248, 255);

                // Configure tab appearance for custom styling
                ConfigureTabAppearance();

                // Wire up tab closing events
                tabControlMain.TabClosed += TabControlMain_TabClosed;
                tabControlMain.TabClosing += TabControlMain_TabClosing;

                tabControlMain.Refresh();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error adjusting tab control appearance: {ex.Message}");
            }
        }


        /// Configures tab appearance and handles selection changes
        /// </summary>
        private void ConfigureTabAppearance()
        {
            try
            {
                // Set tab appearance using reflection with matching colors
                SetTabAppearanceProperty("Appearance", "BackColor", System.Drawing.Color.FromArgb(240, 248, 255)); // Light blue background
                SetTabAppearanceProperty("Appearance", "BorderColor", System.Drawing.Color.FromArgb(0, 120, 215)); // Matching blue border
                SetTabAppearanceProperty("ActiveTabAppearance", "BackColor", System.Drawing.Color.FromArgb(0, 120, 215)); // Bright blue active
                SetTabAppearanceProperty("ActiveTabAppearance", "ForeColor", System.Drawing.Color.White); // White text
                SetTabAppearanceProperty("HotTrackAppearance", "BackColor", System.Drawing.Color.FromArgb(173, 216, 230)); // Light blue hover
                SetTabAppearanceProperty("TabHeaderAppearance", "BackColor", System.Drawing.Color.FromArgb(240, 248, 255)); // Light blue tab area

                // Wire up tab selection event
                tabControlMain.SelectedTabChanged += (sender, e) =>
                {
                    if (e.Tab != null) ApplyTabStyling(e.Tab, true);
                    foreach (var tab in tabControlMain.Tabs) if (tab != e.Tab) ApplyTabStyling(tab, false);

                    // CRITICAL FIX: Ensure form in selected tab is properly sized
                    if (e.Tab != null && e.Tab.TabPage.Controls.Count > 0 && e.Tab.TabPage.Controls[0] is Form form)
                    {
                        if (!form.IsDisposed && form.Visible)
                        {
                            // Force form to fill the tab page when tab is selected
                            form.Dock = DockStyle.Fill;
                            form.Size = e.Tab.TabPage.Size;
                            form.Location = new Point(0, 0);

                            // Force layout updates
                            form.PerformLayout();
                            form.Invalidate();
                            form.Update();

                            // Bring form to front
                            form.BringToFront();
                        }
                    }
                };
            }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"Tab config error: {ex.Message}"); }
        }


        /// Helper method to set tab appearance properties
        /// </summary>
        private void SetTabAppearanceProperty(string propertyName, string subProperty, object value)
        {
            try
            {
                var prop = tabControlMain.GetType().GetProperty(propertyName);
                var obj = prop?.GetValue(tabControlMain);
                var subProp = obj?.GetType().GetProperty(subProperty);
                subProp?.SetValue(obj, value);
            }
            catch { /* Ignore reflection errors */ }
        }


        /// Applies styling to a tab (active or inactive)
        /// </summary>
        private void ApplyTabStyling(Infragistics.Win.UltraWinTabControl.UltraTab tab, bool isActive)
        {
            try
            {
                var appearance = tab.GetType().GetProperty("Appearance")?.GetValue(tab);
                if (appearance != null)
                {
                    appearance.GetType().GetProperty("BackColor")?.SetValue(appearance,
                        isActive ? System.Drawing.Color.FromArgb(0, 120, 215) : System.Drawing.SystemColors.Control);
                    appearance.GetType().GetProperty("ForeColor")?.SetValue(appearance,
                        isActive ? System.Drawing.Color.White : System.Drawing.SystemColors.ControlText);
                }
            }
            catch { /* Ignore reflection errors */ }
        }


        /// Tries to enable close buttons using reflection for UltraTabControl v22.2
        /// </summary>
        private void EnableCloseButtons()
        {
            try
            {
                // Use reflection to access properties that might exist in v22.2
                var type = tabControlMain.GetType();

                // Try to set CloseButtonVisibility
                var closeButtonProp = type.GetProperty("CloseButtonVisibility");
                if (closeButtonProp != null)
                {
                    // Try to find the enum value
                    var enumType = closeButtonProp.PropertyType;
                    var alwaysValue = Enum.Parse(enumType, "Always");
                    closeButtonProp.SetValue(tabControlMain, alwaysValue);
                }

                // Try to set AllowTabClosing
                var allowClosingProp = type.GetProperty("AllowTabClosing");
                if (allowClosingProp != null)
                {
                    allowClosingProp.SetValue(tabControlMain, true);
                }

                // Try alternative property names
                var closeButtonProp2 = type.GetProperty("ShowCloseButton");
                if (closeButtonProp2 != null)
                {
                    closeButtonProp2.SetValue(tabControlMain, true);
                }

                var closeButtonProp3 = type.GetProperty("CloseButton");
                if (closeButtonProp3 != null)
                {
                    closeButtonProp3.SetValue(tabControlMain, true);
                }
            }
            catch (Exception ex)
            {
                // If reflection fails, just continue without close buttons
                System.Diagnostics.Debug.WriteLine($"Could not enable close buttons: {ex.Message}");
            }
        }



        /// Handles tab closing event
        /// </summary>
        private void TabControlMain_TabClosed(object sender, Infragistics.Win.UltraWinTabControl.TabClosedEventArgs e)
        {
            try
            {
                // Clean up any resources when a tab is closed
                if (e.Tab.TabPage.Controls.Count > 0 && e.Tab.TabPage.Controls[0] is Form)
                {
                    Form form = (Form)e.Tab.TabPage.Controls[0];
                    if (!form.IsDisposed)
                    {
                        try
                        {
                            // Attempt to unsubscribe generic handlers
                            form.FormClosed -= null;
                        }
                        catch { }
                        form.Close();
                        form.Dispose();
                    }
                    // Clear the tab page to drop references
                    e.Tab.TabPage.Controls.Clear();
                    e.Tab.TabPage.Dispose();
                }
                System.Diagnostics.Debug.WriteLine($"Tab closed: {e.Tab.Text}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in TabClosed event: {ex.Message}");
            }
        }


        /// Handles tab closing event (before closing)
        /// </summary>
        private void TabControlMain_TabClosing(object sender, Infragistics.Win.UltraWinTabControl.TabClosingEventArgs e)
        {
            try
            {
                // You can cancel the closing here if needed
                // e.Cancel = true;
                System.Diagnostics.Debug.WriteLine($"Tab closing: {e.Tab.Text}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in TabClosing event: {ex.Message}");
            }
        }

        private void TabControlMain_SelectedTabChanged(object sender, Infragistics.Win.UltraWinTabControl.SelectedTabChangedEventArgs e)
        {
            UpdateHoldToolVisibility();
            try
            {
                var activeForm = GetActiveTabForm();
                if (activeForm != null)
                {
                    activeForm.Focus();
                    activeForm.Select();
                    if (activeForm.ActiveControl != null)
                    {
                        activeForm.ActiveControl.Focus();
                    }
                }
            }
            catch { }
        }

        private void UpdateHoldToolVisibility()
        {
            try
            {
                bool isPosActive = false;
                var activeForm = GetActiveTabForm();
                if (activeForm is frmPos || activeForm is Transaction.frmSalesInvoice)
                {
                    isPosActive = true;
                }

                if (ultraToolbarsManager1?.Ribbon != null &&
                    ultraToolbarsManager1.Ribbon.Tabs.Exists("Home"))
                {
                    var homeTab = ultraToolbarsManager1.Ribbon.Tabs["Home"];
                    if (homeTab.Groups.Exists("ribbonGroupHold"))
                    {
                        homeTab.Groups["ribbonGroupHold"].Visible = isPosActive;
                    }
                    if (homeTab.Groups.Exists("ribbonGroupLastBill"))
                    {
                        homeTab.Groups["ribbonGroupLastBill"].Visible = isPosActive;
                    }
                }

                if (ultraToolbarsManager1.Tools.Exists("Hold"))
                {
                    ultraToolbarsManager1.Tools["Hold"].SharedProps.Visible = isPosActive;
                    ultraToolbarsManager1.Tools["Hold"].SharedProps.Enabled = isPosActive;
                }
                if (ultraToolbarsManager1.Tools.Exists("LastBill"))
                {
                    ultraToolbarsManager1.Tools["LastBill"].SharedProps.Visible = isPosActive;
                    ultraToolbarsManager1.Tools["LastBill"].SharedProps.Enabled = isPosActive;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error updating Hold/LastBill visibility: {ex.Message}");
            }
        }

        // (test button click handlers removed)

        private void toolStripStatusLabel2_Click(object sender, EventArgs e)
        {

        }

        // (removed unused barcode menu handler)

        // (removed unused POS menu handlers)

        // (removed obsolete ToolClick handler, using ultraToolbarsManager1_ToolClick_1)

        private static readonly Dictionary<Image, Image> _disabledImageCache = new Dictionary<Image, Image>();
        private static readonly Dictionary<string, Image> _originalSmallImages = new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, Image> _originalLargeImages = new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);

        private static Image GetGrayscaleImage(Image original)
        {
            if (original == null) return null;
            lock (_disabledImageCache)
            {
                if (_disabledImageCache.TryGetValue(original, out Image cached))
                    return cached;

                try
                {
                    Bitmap bmp = new Bitmap(original.Width, original.Height);
                    using (Graphics g = Graphics.FromImage(bmp))
                    {
                        var cm = new System.Drawing.Imaging.ColorMatrix(new float[][]
                        {
                            new float[] { 0.299f, 0.299f, 0.299f, 0, 0 },
                            new float[] { 0.587f, 0.587f, 0.587f, 0, 0 },
                            new float[] { 0.114f, 0.114f, 0.114f, 0, 0 },
                            new float[] { 0,      0,      0,      0.55f, 0 },
                            new float[] { 0.15f,  0.15f,  0.15f,  0, 1 }
                        });
                        using (var ia = new System.Drawing.Imaging.ImageAttributes())
                        {
                            ia.SetColorMatrix(cm);
                            g.DrawImage(original, new Rectangle(0, 0, original.Width, original.Height),
                                0, 0, original.Width, original.Height, GraphicsUnit.Pixel, ia);
                        }
                    }
                    _disabledImageCache[original] = bmp;
                    return bmp;
                }
                catch
                {
                    return original;
                }
            }
        }



        private static bool IsGlobalActionTool(string toolKey)
        {
            if (string.IsNullOrWhiteSpace(toolKey)) return false;
            string tk = toolKey.Trim();
            return tk == "Save" || tk == "Delet" || tk == "Clear" || tk == "Remove" || tk == "Exit" ||
                   tk == "LogOff" || tk == "LogIn" || tk == "Hold" || tk == "LastBill" ||
                   tk == "Search" || tk == "SEARCH" || tk == "StockLookup" || tk == "FrmFormSearch";
        }

        /// <summary>
        /// Disables buttons that the user does not have CanView permission for.
        /// </summary>
        public void ApplyRolePermissions()
        {
            try
            {
                bool isAdmin = SessionContext.IsAdmin;
                ApplyReportNavigatorPermissions();

                // (RadialMenu permissions check skipped)


                if (ultraExplorerBarSideMenu != null && ultraExplorerBarSideMenu.Groups.Exists("MyFavouriteMenu"))
                {
                    try
                    {
                        var favGrp = ultraExplorerBarSideMenu.Groups["MyFavouriteMenu"];
                        foreach (Infragistics.Win.UltraWinExplorerBar.UltraExplorerBarItem fItem in favGrp.Items)
                        {
                            if (fItem.Key == "AddToFavourite") continue;
                            bool fAllowed = isAdmin || SessionContext.CanView(fItem.Key) || SessionContext.CanView(fItem.Text);
                            fItem.Visible = true;
                            fItem.Settings.Enabled = fAllowed ? Infragistics.Win.DefaultableBoolean.True : Infragistics.Win.DefaultableBoolean.False;


                        }
                    }
                    catch { }
                }

                // 1. Iterate Shared Tools
                foreach (Infragistics.Win.UltraWinToolbars.ToolBase tool in ultraToolbarsManager1.Tools)
                {
                    try
                    {
                        string toolKey = tool.Key?.Trim();
                        string permCheckKey = ResolveCanonicalPermissionKey(toolKey);
                        if (toolKey == "SalesReturn") permCheckKey = "salesreturnreport";
                        else if (toolKey == "PurchaseReturn") permCheckKey = "purchasereturnreport";
                        bool isGlobalAction = IsGlobalActionTool(toolKey);

















                        bool isReportLauncher = toolKey == "Report";
                        bool hasReportAccess = isReportLauncher && (isAdmin || (ReportNavigatorDefinitions != null && ReportNavigatorDefinitions.Any(def => SessionContext.CanView(def.Key) || SessionContext.CanView(def.ActionKey) || SessionContext.CanView(def.Text))));
                        bool hasPermission = isAdmin || isGlobalAction || (isReportLauncher ? hasReportAccess : SessionContext.CanView(permCheckKey));
                        
                        if (tool.SharedProps != null)
                        {
                            tool.SharedProps.Enabled = hasPermission;

                            if (!string.IsNullOrEmpty(toolKey))
                            {
                                if (!_originalSmallImages.ContainsKey(toolKey) || _originalSmallImages[toolKey] == null)
                                    _originalSmallImages[toolKey] = tool.SharedProps.AppearancesSmall?.Appearance?.Image as Image;
                                if (!_originalLargeImages.ContainsKey(toolKey) || _originalLargeImages[toolKey] == null)
                                    _originalLargeImages[toolKey] = tool.SharedProps.AppearancesLarge?.Appearance?.Image as Image;
                                if (_originalSmallImages[toolKey] == null && _originalLargeImages[toolKey] != null) _originalSmallImages[toolKey] = _originalLargeImages[toolKey];
                                if (_originalLargeImages[toolKey] == null && _originalSmallImages[toolKey] != null) _originalLargeImages[toolKey] = _originalSmallImages[toolKey];
                                if (tool.SharedProps.AppearancesSmall.Appearance == null) tool.SharedProps.AppearancesSmall.Appearance = new Infragistics.Win.Appearance();
                                if (tool.SharedProps.AppearancesLarge.Appearance == null) tool.SharedProps.AppearancesLarge.Appearance = new Infragistics.Win.Appearance();

                                Image origSmall = _originalSmallImages[toolKey];
                                Image origLarge = _originalLargeImages[toolKey];

                                if (!hasPermission)
                                {
                                    if (origSmall != null && tool.SharedProps.AppearancesSmall?.Appearance != null)
                                        tool.SharedProps.AppearancesSmall.Appearance.Image = GetGrayscaleImage(origSmall);
                                    if (origLarge != null && tool.SharedProps.AppearancesLarge?.Appearance != null)
                                        tool.SharedProps.AppearancesLarge.Appearance.Image = GetGrayscaleImage(origLarge);
                                }
                                else
                                {
                                    if (origSmall != null && tool.SharedProps.AppearancesSmall?.Appearance != null)
                                        tool.SharedProps.AppearancesSmall.Appearance.Image = origSmall;
                                    if (origLarge != null && tool.SharedProps.AppearancesLarge?.Appearance != null)
                                        tool.SharedProps.AppearancesLarge.Appearance.Image = origLarge;
                                }
                            }




                            {
    
                            }
                        }
                    }
                    catch { }
                }

                // 2. Iterate Ribbon Tabs & Groups to update UI Ribbon buttons directly
                if (ultraToolbarsManager1.Ribbon != null && ultraToolbarsManager1.Ribbon.Tabs != null)
                {
                    foreach (Infragistics.Win.UltraWinToolbars.RibbonTab tab in ultraToolbarsManager1.Ribbon.Tabs)
                    {
                        try
                        {
                            bool tabHasVisibleTools = false;

                            foreach (Infragistics.Win.UltraWinToolbars.RibbonGroup group in tab.Groups)
                            {
                                try
                                {
                                    bool groupHasVisibleTools = false;

                                    foreach (Infragistics.Win.UltraWinToolbars.ToolBase tool in group.Tools)
                                    {
                                        try
                                        {
                                            string toolKey = tool.Key?.Trim();
                        string permCheckKey = ResolveCanonicalPermissionKey(toolKey);
                        if (toolKey == "SalesReturn") permCheckKey = "salesreturnreport";
                        else if (toolKey == "PurchaseReturn") permCheckKey = "purchasereturnreport";
                                            bool isGlobalAction = IsGlobalActionTool(toolKey); /*
                     toolKey == "Exit" ||
                     toolKey == "LogIn" ||
                     
                    
                     toolKey == "FrmFormSearch"; */

                                            bool isReportLauncher = toolKey == "Report";
                        bool hasReportAccess = isReportLauncher && (isAdmin || (ReportNavigatorDefinitions != null && ReportNavigatorDefinitions.Any(def => SessionContext.CanView(def.Key) || SessionContext.CanView(def.ActionKey) || SessionContext.CanView(def.Text))));
                        bool hasPermission = isAdmin || isGlobalAction || (isReportLauncher ? hasReportAccess : SessionContext.CanView(permCheckKey));
                                            
                


                                            tool.SharedProps.Enabled = hasPermission;
                                            Image origSmall = null;
                                            Image origLarge = null;

                            if (!string.IsNullOrEmpty(toolKey))
                            {
                                if (!_originalSmallImages.ContainsKey(toolKey) || _originalSmallImages[toolKey] == null)
                                {
                                    Image sImg = tool.SharedProps.AppearancesSmall?.Appearance?.Image as Image;
                                    if (sImg == null && tool.InstanceProps?.AppearancesSmall?.Appearance?.Image != null)
                                        sImg = tool.InstanceProps.AppearancesSmall.Appearance.Image as Image;
                                    _originalSmallImages[toolKey] = sImg;
                                }
                                if (!_originalLargeImages.ContainsKey(toolKey) || _originalLargeImages[toolKey] == null)
                                {
                                    Image lImg = tool.SharedProps.AppearancesLarge?.Appearance?.Image as Image;
                                    if (lImg == null && tool.InstanceProps?.AppearancesLarge?.Appearance?.Image != null)
                                        lImg = tool.InstanceProps.AppearancesLarge.Appearance.Image as Image;
                                    _originalLargeImages[toolKey] = lImg;
                                }
                                if (_originalSmallImages[toolKey] == null && _originalLargeImages[toolKey] != null) _originalSmallImages[toolKey] = _originalLargeImages[toolKey];
                                if (_originalLargeImages[toolKey] == null && _originalSmallImages[toolKey] != null) _originalLargeImages[toolKey] = _originalSmallImages[toolKey];
                                if (tool.SharedProps.AppearancesSmall.Appearance == null) tool.SharedProps.AppearancesSmall.Appearance = new Infragistics.Win.Appearance();
                                if (tool.SharedProps.AppearancesLarge.Appearance == null) tool.SharedProps.AppearancesLarge.Appearance = new Infragistics.Win.Appearance();

                                origSmall = _originalSmallImages[toolKey];
                                origLarge = _originalLargeImages[toolKey];

                                if (!hasPermission)
                                {
                                    if (origSmall != null && tool.SharedProps.AppearancesSmall?.Appearance != null)
                                        tool.SharedProps.AppearancesSmall.Appearance.Image = GetGrayscaleImage(origSmall);
                                    if (origLarge != null && tool.SharedProps.AppearancesLarge?.Appearance != null)
                                        tool.SharedProps.AppearancesLarge.Appearance.Image = GetGrayscaleImage(origLarge);
                                }
                                else
                                {
                                    if (origSmall != null && tool.SharedProps.AppearancesSmall?.Appearance != null)
                                        tool.SharedProps.AppearancesSmall.Appearance.Image = origSmall;
                                    if (origLarge != null && tool.SharedProps.AppearancesLarge?.Appearance != null)
                                        tool.SharedProps.AppearancesLarge.Appearance.Image = origLarge;
                                }
                            }
                                            if (tool.InstanceProps != null)
                                            {
                                                tool.InstanceProps.Visible = Infragistics.Win.DefaultableBoolean.True;
                                                if (origLarge != null && tool.InstanceProps.AppearancesLarge != null)
                                                {
                                                    if (tool.InstanceProps.AppearancesLarge.Appearance == null) tool.InstanceProps.AppearancesLarge.Appearance = new Infragistics.Win.Appearance();
                                                    tool.InstanceProps.AppearancesLarge.Appearance.Image = hasPermission ? origLarge : GetGrayscaleImage(origLarge);
                                                }
                                                if (origSmall != null && tool.InstanceProps.AppearancesSmall != null)
                                                {
                                                    if (tool.InstanceProps.AppearancesSmall.Appearance == null) tool.InstanceProps.AppearancesSmall.Appearance = new Infragistics.Win.Appearance();
                                                    tool.InstanceProps.AppearancesSmall.Appearance.Image = hasPermission ? origSmall : GetGrayscaleImage(origSmall);
                                                }
                                                if (hasPermission)
                                                {
                                                    groupHasVisibleTools = true;
                                                    tabHasVisibleTools = true;
                                                }


                                            }
                                        }
                                        catch { }
                                    }

                                    group.Visible = true;
                                }
                                catch { }
                            }

                            tab.Visible = true;
                        }
                        catch { }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error applying role permissions: {ex.Message}");
            }
        }


        /// Filters items and groups in the Report Navigator so only permitted reports are visible and clickable.
        /// </summary>
        public void ApplyReportNavigatorPermissions()
        {
            try
            {
                if (ultraExplorerBarReportNavigator == null || ultraExplorerBarReportNavigator.Groups == null)
                    return;

                var reportsByGroup = _scopedNavigatorReports?.ToLookup(report => $"Grp_{report.Category}", report => report.Key);

                foreach (Infragistics.Win.UltraWinExplorerBar.UltraExplorerBarGroup group in ultraExplorerBarReportNavigator.Groups)
                {
                    bool showGroup = reportsByGroup == null || reportsByGroup.Contains(group.Key);
                    foreach (Infragistics.Win.UltraWinExplorerBar.UltraExplorerBarItem item in group.Items)
                    {
                        string actionKey = ResolveReportNavigatorActionKey(item.Key);
                        string cleanText = item.Text?.Replace("•", "").Trim();
                        bool canView = CanViewNavigatorReport(item.Key, cleanText, actionKey);

                        item.Visible = showGroup && (reportsByGroup == null || reportsByGroup[group.Key].Contains(item.Key));
                        item.Settings.Enabled = canView ? Infragistics.Win.DefaultableBoolean.True : Infragistics.Win.DefaultableBoolean.False;
                    }

                    group.Visible = showGroup;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error applying Report Navigator permissions: {ex.Message}");
            }
        }


        /// Checks if user has CanView permission for the specified form key.
        /// Shows access denied message if not permitted.
        /// </summary>
        /// <param name="formKey">Form key to check</param>
        /// <returns>True if permitted, false if denied</returns>
        private string ResolveCanonicalPermissionKey(string toolKey)
        {
            if (string.IsNullOrWhiteSpace(toolKey)) return "";
            string tk = toolKey.Trim();
            if (tk == "Roles") return "RolePermissions";
            if (tk == "SalesReturn") return "salesreturnreport";
            if (tk == "PurchaseReturn") return "purchasereturnreport";
            if (tk == "DatewiseSalesReturnReport" || tk == "frmdatewisesalesreturnreport") return "datewisesalesreturnreport";
            if (tk == "DatewisePurchaseReturnReport" || tk == "frmdatewisepurchasereturnreport") return "datewisepurchasereturnreport";
            if (tk == "Ledger" || tk == "Account Ledgers" || tk == "FrmLedgers" || tk == "AccountLedgers") return "ledgers";
            if (tk == "ChartOfAccount" || tk == "Chart Of Account" || tk == "Chart Of Acc" || tk == "ChartofAccounts" || tk == "FrmChartOfAcc" || tk == "FrmChartOfAccount" || tk == "chartofacc") return "chartofaccount";
            if (tk == "frmvendor") return "vendor";
            if (tk == "General PM setup" || tk == "GeneralPMsetup") return "paymode";
            if (tk == "Print Barcode") return "barcode";
            if (tk == "PLU Weighing") return "plu";
            if (tk == "OpeningStock") return "openingstock";
            if (tk == "BtnClosing" || tk == "Closing" || tk == "frmClosing" || tk == "counterclosing") return "closing";
            if (tk == "Change Item No") return "changeitemno";
            if (tk == "Database") return "databasemaintenance";
            if (tk == "ActivityLog " || tk == "ActivityLog") return "activitylog";
            if (tk == "POSSettings") return "possettings";
            if (tk == "FinancialYearClosing") return "yearclosing";
            if (tk == "AppLanguage") return "applanguage";
            if (tk == "GeneralPayment" || tk == "General Payment" || tk == Reports.FinancialReports.frmgrneralpaymentreport.ToolKey ||
                tk == Reports.FinancialReports.frmgrneralpaymentreport.Title) return "generalpayment";
            if (tk == "GeneralReceipt" || tk == "General Receipt" || tk == Reports.FinancialReports.frmgrneralreceiptreport.ToolKey ||
                tk == Reports.FinancialReports.frmgrneralreceiptreport.Title) return "generalreceipt";
            if (tk == "Journal") return "journal";
            if (tk == "Contra") return "contra";
            if (tk == "ManualPartyBalance" || tk == "Manual Party Balance") return "manualpartybalance";
            if (tk == "ExecutiveDashboard" || tk == "BossDashboard" || tk == "ExecutiveKPI" || tk == "Executive Dashboard") return "dashboard";
            if (tk == "Overview" || tk == "Dashboard Overview") return "overview";
            if (tk == "BusinessSummary" || tk == "Business Summary") return "businesssummary";
            if (tk == "ExcelImport" || tk == "Excel Import") return "excelimport";
            if (tk == "UnitMaster" || tk == "Unit Master") return "unit";
            if (tk == "Item Type" || tk == "ItemType") return "itemtype";
            if (tk == "TaxManagement" || tk == "Tax Management") return "TaxManagement";
            if (tk == "TradingPLAccount" || tk == "TradingAccount") return "tradingpl";
            if (tk == "ProfitLossAccount") return "profitloss";
            if (tk == "BalanceSheet") return "balancesheet";
            if (tk == "TrialBalance") return "trialbalance";
            if (tk == "CashBankBook") return "cashbankbook";
            if (string.Equals(tk, "DatewiseCashInHandReport", StringComparison.OrdinalIgnoreCase) ||
                tk == Reports.FinancialReports.datewisecashinhandreport.Title) return "cashbankbook";
            if (tk == "GeneralLedger") return "generalledger";
            if (tk == "DailyFinancialMovement") return "dailyfinancialmovement";
            if (tk == "DayBook") return "daybook";
            if (tk == "AllTransactionsReport") return "daybook";
            if (tk == "BankReconciliation") return "bankreconciliation";
            if (tk == "BankStatementReport") return "bankstatement";
            if (tk == "ShiftReconciliationReport") return "shiftreconciliation";
            if (tk == "DebitNote") return "debitnote";
            if (tk == "CreditNote") return "creditnote";
            if (tk == "Stock Adjustment" || tk == "stockadjustment" || tk == "StockAdjustment") return "stockadjustment";
            if (tk == "Stock Transfer" || tk == "stocktransfer" || tk == "StockTransfer") return "stocktransfer";
            if (tk == "Reason") return "reason";
            if (tk == "Customer") return "customer";
            if (tk == "Vendor") return "vendor";
            if (tk == "Users") return "users";
            if (tk == "Company" || tk == "PurchasePrintSetup" || tk == "FrmPurchasePrintSettings") return "company";
            if (tk == "Branch") return "branch";
            if (tk == "Category") return "category";
            if (tk == "Group") return "group";
            if (tk == "Rack") return "rack";
            if (tk == "Line") return "line";
            if (tk == "Row") return "row";
            if (tk == "State") return "state";
            if (tk == "Country") return "country";
            if (tk == "Currency") return "currency";
            if (tk == "Brand") return "brand";
            if (tk == "Pos") return "pos";
            if (tk == "Sales") return "sales";
            if (tk == "Purchase") return "purchase";
            if (tk == "Purchase Order" || tk == "PurchaseOrder") return "purchaseorder";
            if (tk == "SalesQuotation" || tk == "Sales Quotation") return "quotation";
            if (tk == "CustomerOutstandingReport") return "customeroutstanding";
            if (tk == "CustomerReceiptReport") return "customerreceiptreport";
            if (tk == "CustomerLedgerReport") return "customerledger";
            if (tk == "VendorLedgerReport" || tk == nameof(Reports.FinancialReports.frmVendorLedgerReport) ||
                tk == Reports.FinancialReports.frmVendorLedgerReport.Title) return "vendorledger";
            if (tk == "VendorOutstandingReport") return "vendoroutstanding";
            if (tk == "VendorPaymentReport") return "vendorpaymentreport";
            if (tk == "DatewiseVendorPaymentReport") return "datewisevendorpaymentreport";
            if (tk == "DatewiseCustomerPaymentReport") return "datewisecustomerpaymentreport";
            if (tk == "DatewiseExpenseReport") return "datewiseexpensereport";
            if (tk == "Sales Details") return "salesdetails";
            if (tk == "Purchase Details") return "purchasedetails";
            if (tk == "DatewisePurchaseReport") return "datewisepurchasereport";
            if (tk == "DatewisePurchaseReturnReport") return "datewisepurchasereturnreport";
            if (tk == "DatewiseSalesReport") return "datewisesalesreport";
            if (tk == "DatewiseSalesReturnReport") return "datewisesalesreturnreport";
            if (tk == "DatewiseStockAdjustmentReport") return "datewisestockadjustmentreport";
            if (tk == "DatewiseItemStockReport") return "datewiseitemstockreport";
            if (tk == "DatewiseProfitReport") return "datewiseprofitreport";
            if (tk == "ItemwiseSalesSummaryReport") return "itemwisesalessummary";
            if (tk == "DSales") return "salesreport";
            if (tk == "CounterReport") return "counterreport";
            if (tk == "SalesProfit") return "salesprofit";
            if (tk == "SalesmanIncentiveReport") return "salesmanincentive";
            if (string.Equals(tk, "SalesmanStockReport", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(tk, "Salesman Stock Report", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(tk, nameof(Master.frmSalesmanStockReport), StringComparison.OrdinalIgnoreCase)) return "salesreport";
            if (string.Equals(tk, "SalesmanMaster", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(tk, "Salesman Master", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(tk, nameof(Master.frmSalesmanMaster), StringComparison.OrdinalIgnoreCase)) return "users";
            if (tk == "SalesHoldReport" || tk == "Tool_SalesHoldReport") return "salesreport";
            if (tk == "ReOrder") return "smartreorder";
            return tk;
        }

        private bool CheckViewPermission(string formKey, params string[] alternateFormKeys)
        {
            if (SessionContext.IsAdmin) return true;
            string canonical = ResolveCanonicalPermissionKey(formKey);
            var formKeys = new[] { formKey, canonical }.Concat(alternateFormKeys ?? Enumerable.Empty<string>()).Distinct();
            if (!formKeys.Any(key => SessionContext.CanView(key)))
            {
                MessageBox.Show($"You do not have permission to access this module.\n\nRequired permission: View access to '{formKey}'",
                    "Access Denied", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            return true;
        }


        /// Gets the Form embedded in the currently active/selected tab.
        /// </summary>
        private Form GetActiveTabForm()
        {
            try
            {
                var activeTab = tabControlMain.ActiveTab ?? tabControlMain.SelectedTab;
                if (activeTab != null &&
                    activeTab.TabPage.Controls.Count > 0 &&
                    activeTab.TabPage.Controls[0] is Form form &&
                    !form.IsDisposed)
                {
                    return form;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error getting active tab form: {ex.Message}");
            }
            return null;
        }

        private void AddPrintReportsGroup()
        {
            var tool = new Infragistics.Win.UltraWinToolbars.ButtonTool("PurchasePrintSetup");
            tool.SharedProps.Caption = "Purchase Print";
            ultraToolbarsManager1.Tools.Add(tool);
            var group = new Infragistics.Win.UltraWinToolbars.RibbonGroup("PrintReports", "Print Reports");
            ultraToolbarsManager1.Ribbon.Tabs["ribbonGeneralSetup"].Groups.Add(group);
            group.Tools.AddTool(tool.Key);
        }

        private void AddSalesQuotationRibbonTool()
        {
            const string key = "SalesQuotation";
            Infragistics.Win.UltraWinToolbars.ButtonTool tool;
            if (!ultraToolbarsManager1.Tools.Exists(key))
            {
                tool = new Infragistics.Win.UltraWinToolbars.ButtonTool(key);
                tool.SharedProps.Caption = "Sales Quotation";
                tool.SharedProps.ToolTipText = "Create, manage, and convert Sales Quotations / Estimates";
                tool.SharedProps.DisplayStyle = Infragistics.Win.UltraWinToolbars.ToolDisplayStyle.ImageAndText;
                tool.SharedProps.Enabled = true;
                tool.SharedProps.Visible = true;
                tool.SharedProps.AppearancesLarge.Appearance.Image = CreateQuotationRibbonIcon(32);
                tool.SharedProps.AppearancesSmall.Appearance.Image = CreateQuotationRibbonIcon(16);
                ultraToolbarsManager1.Tools.Add(tool);
            }
            else
            {
                tool = ultraToolbarsManager1.Tools[key] as Infragistics.Win.UltraWinToolbars.ButtonTool;
                if (tool != null)
                {
                    tool.SharedProps.Visible = true;
                    tool.SharedProps.Enabled = true;
                    if (tool.SharedProps.AppearancesLarge.Appearance.Image == null)
                        tool.SharedProps.AppearancesLarge.Appearance.Image = CreateQuotationRibbonIcon(32);
                    if (tool.SharedProps.AppearancesSmall.Appearance.Image == null)
                        tool.SharedProps.AppearancesSmall.Appearance.Image = CreateQuotationRibbonIcon(16);
                }
            }

            // Add only to Customer -> Transaction ribbon group (not Home)
            var customerTab = ultraToolbarsManager1.Ribbon.Tabs
                .Cast<Infragistics.Win.UltraWinToolbars.RibbonTab>()
                .FirstOrDefault(t => string.Equals(t.Caption, "Customer", StringComparison.OrdinalIgnoreCase));
            if (customerTab == null || customerTab.Groups.Count == 0) return;

            var txGroup = customerTab.Groups
                .Cast<Infragistics.Win.UltraWinToolbars.RibbonGroup>()
                .FirstOrDefault(g => string.Equals(g.Caption, "Transaction", StringComparison.OrdinalIgnoreCase))
                ?? customerTab.Groups[0];

            if (!txGroup.Tools.Exists(key))
            {
                var instance = txGroup.Tools.AddTool(key);
                instance.InstanceProps.MinimumSizeOnRibbon = Infragistics.Win.UltraWinToolbars.RibbonToolSize.Large;
                instance.InstanceProps.PreferredSizeOnRibbon = Infragistics.Win.UltraWinToolbars.RibbonToolSize.Large;
            }
        }

        private static Bitmap CreateQuotationRibbonIcon(int size)
        {
            var bmp = new Bitmap(size, size);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                float s = size / 32f;
                using (var pageBrush = new SolidBrush(Color.FromArgb(245, 250, 255)))
                using (var borderPen = new Pen(Color.FromArgb(24, 92, 168), Math.Max(1.2f, 1.8f * s)))
                using (var hdrBrush = new SolidBrush(Color.FromArgb(24, 92, 168)))
                using (var linePen = new Pen(Color.FromArgb(70, 130, 195), Math.Max(1f, 1.5f * s)))
                using (var badgeBrush = new SolidBrush(Color.FromArgb(25, 135, 84)))
                {
                    var rect = new RectangleF(5 * s, 3 * s, 20 * s, 26 * s);
                    g.FillRectangle(pageBrush, rect);
                    g.DrawRectangle(borderPen, rect.X, rect.Y, rect.Width, rect.Height);
                    g.FillRectangle(hdrBrush, rect.X, rect.Y, rect.Width, 6 * s);
                    g.DrawLine(linePen, 8 * s, 13 * s, 22 * s, 13 * s);
                    g.DrawLine(linePen, 8 * s, 17 * s, 20 * s, 17 * s);
                    g.DrawLine(linePen, 8 * s, 21 * s, 17 * s, 21 * s);
                    g.FillEllipse(badgeBrush, 18 * s, 19 * s, 10 * s, 10 * s);
                    using (var tickPen = new Pen(Color.White, Math.Max(1.2f, 1.8f * s)))
                    {
                        g.DrawLine(tickPen, 20.5f * s, 24 * s, 22.5f * s, 26 * s);
                        g.DrawLine(tickPen, 22.5f * s, 26 * s, 26 * s, 21.5f * s);
                    }
                }
            }
            return bmp;
        }

        private void ultraToolbarsManager1_ToolClick_1(object sender, Infragistics.Win.UltraWinToolbars.ToolClickEventArgs e)
        {
            if (e.Tool.Key == "SalesmanGroupItemReport")
            {
                OpenFormInTabSafe(new Reports.FinancialReports.frmSalesmanReport(), "Salesman Report");
                return;
            }
            if (e.Tool.Key == "SalesmanStockReport")
            {
                OpenFormInTabSafe(new Master.frmSalesmanStockReport(), "Salesman Stock Report");
                return;
            }
            if (e.Tool.Key == "SalesmanMaster")
            {
                OpenFormInTabSafe(new Master.frmSalesmanMaster(), "Salesman Master");
                return;
            }

            string toolKey = e.Tool.Key?.Trim();

            // Debug the clicked tool key
            System.Diagnostics.Debug.WriteLine($"Tool Clicked: {e.Tool.Key}");
            _lastActivatedToolKey = toolKey; // Store for favorites tracking

            // Handle LogOff immediately before permission checks
            if (toolKey == "LogIn" || toolKey == "LogOff")
            {
                // Confirm logoff
                var result = MessageBox.Show("Are you sure you want to log off?", "Confirm Log Off",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question);

                if (result == DialogResult.Yes)
                {
                    LogLogout("User logged off via menu");
                    // Close all tabs to free resources
                    CloseAllTabs();

                    SessionContext.Clear();

                    // Find and reuse the original Login form without hardcoding
                    var existingLoginForm = Application.OpenForms.OfType<Login>().FirstOrDefault();
                    if (existingLoginForm != null)
                    {
                        existingLoginForm.ResetLoginFields();
                        
                        this.IsLoggingOff = true;
                        this.Close();
                        
                        existingLoginForm.Show();
                    }
                    else
                    {
                        // Fallback logic
                        Login loginForm = new Login();
                        loginForm.Show();
                        loginForm.FormClosed += (s, args) => Application.Exit();
                        
                        this.IsLoggingOff = true;
                        this.Close();
                    }
                    return;
                }
                return;
            }

            if (toolKey == "Nexoris AI")
            {
                using (var frmSettings = new FrmNexorisAISettings())
                {
                    if (frmSettings.ShowDialog(this) == DialogResult.OK)
                    {
                        if (_nexorisAI != null && !_nexorisAI.IsDisposed)
                        {
                            var method = _nexorisAI.GetType().GetMethod("ApplyTheme", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                            if (method != null) method.Invoke(_nexorisAI, null);
                        }
                    }
                }
                return;
            }

            if (toolKey == "Overview")
            {
                if (!CheckViewPermission("Overview", "overview", "FrmDashboardOverview", "Dashboard Overview"))
                    return;
                Dashboard.FrmDashboardOverview overview = new Dashboard.FrmDashboardOverview(OpenFormInTabSafe);
                OpenFormInTabSafe(overview, "Overview");
                return;
            }

            if (toolKey == "ExecutiveDashboard" || toolKey == "BossDashboard" || toolKey == "ExecutiveKPI")
            {
                if (!CheckViewPermission("ExecutiveDashboard", "dashboard", "FrmExecutiveKpiDashboard", "Executive Dashboard", "Executive Dashboard & KPIs"))
                    return;
                Dashboard.FrmExecutiveKpiDashboard execDashboard = new Dashboard.FrmExecutiveKpiDashboard(OpenFormInTabSafe);
                OpenFormInTabSafe(execDashboard, "Executive Dashboard");
                return;
            }

            if (toolKey == "BusinessSummary")
            {
                if (!CheckViewPermission("BusinessSummary", "businesssummary", "FinalAnalysis", "Business Summary"))
                    return;
                Settings.FinalAnalysis finalAnalysis = new Settings.FinalAnalysis();
                OpenFormInTabSafe(finalAnalysis, "Business Summary");
                return;
            }

            if (toolKey.Equals("Search", StringComparison.OrdinalIgnoreCase) ||
                toolKey.Equals("SEARCH", StringComparison.OrdinalIgnoreCase) ||
                toolKey.Equals("FrmFormSearch", StringComparison.OrdinalIgnoreCase) ||
                toolKey.Equals("FormSearch", StringComparison.OrdinalIgnoreCase) ||
                toolKey.Equals("StockLookup", StringComparison.OrdinalIgnoreCase))
            {
                PosBranch_Win.DialogBox.FrmFormSearch.ShowFormSearch(this);
                return;
            }

            if (toolKey == "ExcelImport")
            {
                Utilities.FrmExcelImport importForm = new Utilities.FrmExcelImport();
                OpenFormInTabSafe(importForm, "Excel Import/Export");
                return;
            }

            // Map aliases to permission keys
            string permissionKey = ResolveCanonicalPermissionKey(toolKey);
            if (toolKey == "Roles") permissionKey = "RolePermissions";
            if (toolKey == "SalesReturn") permissionKey = "salesreturnreport";
            if (toolKey == "PurchaseReturn") permissionKey = "purchasereturnreport";

            // Check permission before opening any form (skip for global action tools)
            bool isGlobalAction = IsGlobalActionTool(toolKey) || toolKey == "Report"; /*
                                 toolKey == "Delet" ||
                                 toolKey == "Clear" ||
                                 toolKey == "Remove" ||
                                  toolKey == "Exit" ||
           
                                 toolKey == "Report" ||
                                 toolKey == "LogOff" ||
                                 toolKey == "LogIn" ||



                                 toolKey == "Hold" ||
                                 toolKey == "LastBill" ||
                                 toolKey == "Search" ||
                                 toolKey == "SEARCH" ||
                                 toolKey == "StockLookup" ||
                                  toolKey == "FrmFormSearch"; */
           

            if (!isGlobalAction)
            {
                if (!CheckViewPermission(permissionKey))
                    return;
            }

            // Universal Save button — delegates to the active tab's form save method
            // Covers all forms: FrmPurchase (SavePurchase), most Master/Accounts/Settings forms (btnSave_Click),
            // frmSalesReturn/frmPurchaseReturn (pbxSave_Click), and any form with a public Save()/SaveData() method.
            if (toolKey == "Save")
            {
                try
                {
                    Form activeForm = GetActiveTabForm();
                    if (activeForm == null || activeForm.IsDisposed)
                    {
                        MessageBox.Show("No active form to save.", "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }

                    if (!EnsureTransactionAllowed(activeForm))
                        return;

                    if (!SessionContext.IsAdmin)
                    {
                        string formTypeName = activeForm.GetType().Name;
                        string formTitle = activeForm.Text ?? formTypeName;
                        bool canAdd = SessionContext.CanAdd(formTypeName) || SessionContext.CanAdd(ResolveCanonicalPermissionKey(formTypeName)) || SessionContext.CanAdd(formTitle) || SessionContext.CanAdd(ResolveCanonicalPermissionKey(formTitle));
                        bool canEdit = SessionContext.CanEdit(formTypeName) || SessionContext.CanEdit(ResolveCanonicalPermissionKey(formTypeName)) || SessionContext.CanEdit(formTitle) || SessionContext.CanEdit(ResolveCanonicalPermissionKey(formTitle));

                        if (!canAdd && !canEdit)
                        {
                            MessageBox.Show("Access Denied: You do not have permission to Save or Edit in this form.",
                                "Access Denied", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }
                    }

                    bool saved = false;

                    // 1. FrmPurchase — has dedicated public SavePurchase() / UpdatePurchase() methods
                    //    pbxSave visible = save mode, ultraPictureBox4 visible = update mode
                    if (activeForm is Transaction.FrmPurchase purchaseForm)
                    {
                        var pbxSaveControls = activeForm.Controls.Find("pbxSave", true);
                        var updateControls = activeForm.Controls.Find("ultraPictureBox4", true);
                        if (updateControls.Length > 0 && updateControls[0].Visible)
                        {
                            purchaseForm.UpdatePurchase();
                        }
                        else
                        {
                            purchaseForm.SavePurchase();
                        }
                        saved = true;
                    }

                    // 2. frmSalesInvoice - use explicit RibbonSave to avoid generic button collisions
                    //    (button3_Click opens the Hold dialog, which shouldn't be called on Save)
                    if (!saved && activeForm is Transaction.frmSalesInvoice salesInvoice)
                    {
                        salesInvoice.RibbonSave();
                        saved = true;
                    }

                    // 3. frmOpeningStock - explicit SaveRecord
                    if (!saved && activeForm is Utilities.frmOpeningStock openingStock)
                    {
                        openingStock.SaveRecord();
                        saved = true;
                    }

                    // 2. Generic fallback: try public Save(), SaveRecord(), or SaveData() methods FIRST
                    if (!saved)
                    {
                        var saveMethod = activeForm.GetType().GetMethod("SaveRecord",
                            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance,
                            null, Type.EmptyTypes, null)
                            ?? activeForm.GetType().GetMethod("Save",
                            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance,
                            null, Type.EmptyTypes, null)
                            ?? activeForm.GetType().GetMethod("SaveData",
                            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance,
                            null, Type.EmptyTypes, null);
                        if (saveMethod != null)
                        {
                            saveMethod.Invoke(activeForm, null);
                            saved = true;
                        }
                    }

                    // 3. Generic handler for all other forms — searches for click handlers by name
                    //    and checks if the associated control is visible to pick save vs update.
                    if (!saved)
                    {
                        string[] candidateMethods = { "SaveRecord", "Save", "btnSave_Click", "button3_Click", "ultraPictureBox4_Click",
                            "pbxSave_Click", "btnUpdate_Click", "updtbtn_Click" };
                        foreach (var methodName in candidateMethods)
                        {
                            var method = activeForm.GetType().GetMethod(methodName,
                                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
                            if (method != null)
                            {
                                var parameters = method.GetParameters();
                                if (parameters.Length == 0)
                                {
                                    method.Invoke(activeForm, null);
                                    saved = true;
                                    break;
                                }
                                else if (parameters.Length == 2)
                                {
                                    string controlName = methodName.Replace("_Click", "");
                                    var controls = activeForm.Controls.Find(controlName, true);
                                    if (controls.Length == 0 || controls[0].Visible)
                                    {
                                        method.Invoke(activeForm, new object[] { this, EventArgs.Empty });
                                        saved = true;
                                        break;
                                    }
                                }
                            }
                        }
                    }

                    if (!saved)
                    {
                        MessageBox.Show("Save is not supported for this form.", "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
                catch (System.Reflection.TargetInvocationException tie)
                {
                    // Unwrap the inner exception from reflection
                    var innerEx = tie.InnerException ?? tie;
                    System.Diagnostics.Debug.WriteLine($"Error in universal save: {innerEx.Message}");
                    MessageBox.Show($"Error saving: {innerEx.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Error in universal save: {ex.Message}");
                    MessageBox.Show($"Error saving: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                return;
            }

            if (toolKey == "Clear" || toolKey == "Delet" || toolKey == "Update" || toolKey == "Hold" || toolKey == "LastBill")
            {
                try
                {
                    Form activeForm = GetActiveTabForm();
                    if (activeForm == null || activeForm.IsDisposed) return;

                    if (toolKey == "Clear" && activeForm is Utilities.frmOpeningStock openingStock)
                    {
                        openingStock.RibbonClear();
                        return;
                    }

                    string[] candidateMethods = new string[0];
                    if (toolKey == "Clear")
                        candidateMethods = new[] { 
                            "RibbonClear", "ClearFields", "ClearRecord", "Clear", "Reset", "ClearForm", "ResetForm", 
                            "ResetFilters", "ClearFilters", "ResetReportView", "ResetFormState", "btnClearFilters_Click", 
                            "BtnClearFilters_Click", "btnClearFilters", "BtnClearFilters", "btnClear_Click", "BtnClear_Click", 
                            "brnClear_Click", "btnReset_Click", "BtnReset_Click", "btnResetFilters_Click", "BtnResetFilters_Click", 
                            "BtnNew_Click", "btnNew_Click", "button7_Click", "ultraPictureBox1_Click", "button2_Click", "button4_Click", 
                            "btnClear_Click_1", "ultraBtnClear_Click", "btn_clear_Click", "btn_Reset_Click", "BtnClearSalesman_Click", 
                            "BtnClearCustomer_Click" 
                        };
                    else if (toolKey == "Delet")
                        candidateMethods = new[] { "RibbonDeleteInvoice", "Delete", "DeleteRecord", "DeleteItem", "DeletePurchase", "DeletePurchaseReturn", "DeleteReturn", "btnDelete_Click", "BtnDelete_Click", "btn_delete_Click", "ultraPictureBox2_Click", "ultraBtnDelete_Click" };
                    else if (toolKey == "Update")
                        candidateMethods = new[] { "btnUpdate_Click", "BtnUpdate_Click", "updtbtn_Click", "ultraPictureBox7_Click", "UpdateRecord", "UpdateData", "btn_update_Click", "ultraBtnUpdate_Click" };
                    else if (toolKey == "Hold")
                        candidateMethods = new[] { "pbxHold_Click" };
                    else if (toolKey == "LastBill")
                        candidateMethods = new[] { "RibbonLastBill" };

                    bool handled = false;

                    foreach (var methodName in candidateMethods)
                    {
                        var method = activeForm.GetType().GetMethod(methodName, 
                            System.Reflection.BindingFlags.IgnoreCase | System.Reflection.BindingFlags.NonPublic | 
                            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
                        if (method != null)
                        {
                            var parameters = method.GetParameters();
                            if (parameters.Length == 0)
                            {
                                method.Invoke(activeForm, null);
                                handled = true;
                                break;
                            }
                            else if (parameters.Length == 1 && parameters[0].HasDefaultValue)
                            {
                                method.Invoke(activeForm, new object[] { parameters[0].DefaultValue });
                                handled = true;
                                break;
                            }
                            else if (parameters.Length == 1 && parameters[0].ParameterType == typeof(bool))
                            {
                                method.Invoke(activeForm, new object[] { true });
                                handled = true;
                                break;
                            }
                            else if (parameters.Length == 2)
                            {
                                method.Invoke(activeForm, new object[] { this, EventArgs.Empty });
                                handled = true;
                                break;
                            }
                        }
                    }

                    // Fallback: search for clear or reset buttons inside active form
                    if (!handled && toolKey == "Clear")
                    {
                        var clearBtnNames = new[] { "btnClearFilters", "btnResetFilters", "btnClear", "btnReset", "btn_clear", "btn_reset", "_btnClear", "_btnReset", "ultraBtnClear", "ultraBtnReset", "buttonClear", "buttonReset" };
                        foreach (var btnName in clearBtnNames)
                        {
                            var foundControls = activeForm.Controls.Find(btnName, true);
                            if (foundControls != null && foundControls.Length > 0)
                            {
                                foreach (var c in foundControls)
                                {
                                    if (c.Visible && c.Enabled)
                                    {
                                        if (c is Button winBtn)
                                        {
                                            winBtn.PerformClick();
                                            handled = true;
                                            break;
                                        }
                                        else if (c is Infragistics.Win.Misc.UltraButton ultraBtn)
                                        {
                                            ultraBtn.PerformClick();
                                            handled = true;
                                            break;
                                        }
                                    }
                                }
                                if (handled) break;
                            }
                        }
                    }

                    if (!handled)
                    {
                        MessageBox.Show($"{toolKey} is not supported for this form.", "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
                catch (System.Reflection.TargetInvocationException tie)
                {
                    var innerEx = tie.InnerException ?? tie;
                    System.Diagnostics.Debug.WriteLine($"Error in universal clear: {innerEx.Message}");
                    MessageBox.Show($"Error clearing: {innerEx.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Error in universal clear: {ex.Message}");
                    MessageBox.Show($"Error clearing: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                return;
            }

            // Universal Delete button — delegates to the active tab's form delete method
            if (e.Tool.Key == "Delete")
            {
                try
                {
                    Form activeForm = GetActiveTabForm();
                    if (activeForm == null || activeForm.IsDisposed)
                    {
                        MessageBox.Show("No active form to delete from.", "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }

                    if (!SessionContext.IsAdmin)
                    {
                        string formTypeName = activeForm.GetType().Name;
                        string formTitle = activeForm.Text ?? formTypeName;
                        if (!SessionContext.CanDelete(formTypeName) && !SessionContext.CanDelete(ResolveCanonicalPermissionKey(formTypeName)) && !SessionContext.CanDelete(formTitle) && !SessionContext.CanDelete(ResolveCanonicalPermissionKey(formTitle)))
                        {
                            MessageBox.Show("Access Denied: You do not have permission to Delete in this form.",
                                "Access Denied", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }
                    }

                    bool deleted = false;
                    string formName = activeForm.GetType().Name;

                    // 1. Try form-specific delete methods first
                    string[] deleteMethods;

                    if (formName == "FrmPurchase")
                    {
                        deleteMethods = new string[] { "DeletePurchase" };
                    }
                    else if (formName == "frmPurchaseReturn")
                    {
                        deleteMethods = new string[] { "DeletePurchaseReturn", "DeleteReturn" };
                    }
                    else
                    {
                        deleteMethods = new string[] { "Delete", "DeleteRecord", "DeleteItem" };
                    }

                    foreach (var methodName in deleteMethods)
                    {
                        var method = activeForm.GetType().GetMethod(methodName,
                            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance,
                            null, Type.EmptyTypes, null);
                        if (method != null)
                        {
                            method.Invoke(activeForm, null);
                            deleted = true;
                            break;
                        }
                    }

                    // 2. Fallback: try common delete button click handlers
                    if (!deleted)
                    {
                        string[] candidateMethods = { "btnDelete_Click", "BtnDelete_Click", "btn_delete_Click", "ultraPictureBox2_Click", "ultraBtnDelete_Click" };
                        foreach (var methodName in candidateMethods)
                        {
                            var method = activeForm.GetType().GetMethod(methodName,
                                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.IgnoreCase);
                            if (method != null)
                            {
                                method.Invoke(activeForm, new object[] { this, EventArgs.Empty });
                                deleted = true;
                                break;
                            }
                        }
                    }

                    if (!deleted)
                    {
                        MessageBox.Show($"{e.Tool.Key} is not supported for this form.", "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
                catch (System.Reflection.TargetInvocationException tie)
                {
                    var innerEx = tie.InnerException ?? tie;
                    System.Diagnostics.Debug.WriteLine($"Error in universal delete: {innerEx.Message}");
                    MessageBox.Show($"Error deleting: {innerEx.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Error in universal delete: {ex.Message}");
                    MessageBox.Show($"Error deleting: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                return;
            }

            // Universal Exit button — closes the active tab in ultraTabSharedControlsPage1
            if (e.Tool.Key == "Exit" || e.Tool.Key == "Remove")
            {
                try
                {
                    if (tabControlMain.ActiveTab != null && tabControlMain.Tabs.Count > 0)
                    {
                        CloseCurrentTab();
                    }
                    else
                    {
                        MessageBox.Show("No active tab to close.", "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error executing {toolKey}: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                return;
            }

            if (!EnsureTransactionAllowed(e.Tool.Key))
                return;

            if (e.Tool.Key == "Pos")
            {
                frmPos frmPos = new frmPos();
                OpenFormInTabSafe(frmPos, "POS");
            }

            if (e.Tool.Key == "Sales")
            {
                // Prevent duplicate instances by using the safe opener
                frmSalesInvoice frmsales = new frmSalesInvoice();
                OpenFormInTabSafe(frmsales, "Sales Invoice");
            }
            if (e.Tool.Key == "Sales Return" || e.Tool.Key == "salesreturn" || e.Tool.Key == "SalesReturnTransaction")
            {
                frmSalesReturn frmsalesreturn = new frmSalesReturn();
                OpenFormInTabSafe(frmsalesreturn, "Sales Return");
            }
            if (e.Tool.Key == "Branch")
            {
                FrmBranch frmbranch = new FrmBranch();
                OpenFormInTabSafe(frmbranch, "Branch");
            }
            if (e.Tool.Key == "Category")
            {
                Master.FrmCategory frmcategory = new Master.FrmCategory();
                OpenFormInTabSafe(frmcategory, "Category");
            }
            if (e.Tool.Key == "Reason")
            {
                OpenReasonMasterTab();
            }
            if (e.Tool.Key == "Group")
            {
                Master.FrmGroup frmcategory = new Master.FrmGroup();
                OpenFormInTabSafe(frmcategory, "Group");
            }
            if (e.Tool.Key == "ItemMaster")
            {
                // FrmItemMaster ItemMaster = new FrmItemMaster();
                frmItemMasterNew ItemMaster = new frmItemMasterNew();
                OpenFormInTabSafe(ItemMaster, "Item Master");
            }
            if (e.Tool.Key == "Line")
            {
                frmLine line = new frmLine();
                OpenFormInTabSafe(line, "Line");
            }
            if (e.Tool.Key == "Company")
            {
                frmCompany compa = new frmCompany();
                OpenFormInTabSafe(compa, "Company");
            }

            if (toolKey == "PurchasePrintSetup")
            {
                try
                {
                    OpenFormInTabSafe(new Settings.FrmPurchasePrintSettings(), "Purchase Print");
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, ex.Message, "Purchase Print", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                return;
            }
            if (e.Tool.Key == "Rack")
            {
                frmRack rack = new frmRack();
                OpenFormInTabSafe(rack, "Rack");
            }
            if (e.Tool.Key == "Row")
            {
                FrmRow Row = new FrmRow();
                OpenFormInTabSafe(Row, "Row");
            }
            if (e.Tool.Key == "State")
            {
                FrmState state = new FrmState();
                OpenFormInTabSafe(state, "State");
            }
            if (e.Tool.Key == "Brand")
            {
                FrmBrand Brand = new FrmBrand();
                OpenFormInTabSafe(Brand, "Brand");
            }
            if (e.Tool.Key == "Customer")
            {
                FrmCustomer Customer = new FrmCustomer();
                OpenFormInTabSafe(Customer, "Customer");
            }
            if (e.Tool.Key == "Vendor")
            {
                Accounts.FrmVendor vendor = new FrmVendor();
                OpenFormInTabSafe(vendor, "Vendor");
            }
            if (e.Tool.Key == "Ledger" || e.Tool.Key == "ledgers" || e.Tool.Key == "AccountLedgers" || e.Tool.Key == "FrmLedgers")
            {
                Accounts.FrmLedgers ledgers = new FrmLedgers();
                OpenFormInTabSafe(ledgers, "Ledger");
            }
            if (e.Tool.Key == "AccountGroup")
            {
                Accounts.FrmAccountGroup AccountGroup = new FrmAccountGroup();
                OpenFormInTabSafe(AccountGroup, "AccountGroup");
            }
            if (e.Tool.Key == "Receipt" || e.Tool.Key == "receipt")
            {
                Accounts.FrmReceipt receipt = new FrmReceipt();
                OpenFormInTabSafe(receipt, "Receipt");
            }
            if (e.Tool.Key == "ManualPartyBalance")
            {
                PosBranch_Win.Accounts.FrmManualPartyBalance frmManualBalance = new PosBranch_Win.Accounts.FrmManualPartyBalance();
                OpenFormInTabSafe(frmManualBalance, "Manual Party Balance");
            }
            if (e.Tool.Key == "TradingPLAccount")
            {
                PosBranch_Win.Reports.FinancialReports.FrmTradingPLAccount tradingAccount = new PosBranch_Win.Reports.FinancialReports.FrmTradingPLAccount();
                OpenFormInTabSafe(tradingAccount, "Trading Account");
            }
            if (e.Tool.Key == "TradingAccount")
            {
                PosBranch_Win.Reports.FinancialReports.FrmTradingPLAccount tradingAccount = new PosBranch_Win.Reports.FinancialReports.FrmTradingPLAccount();
                OpenFormInTabSafe(tradingAccount, "Trading Account");
            }
            if (e.Tool.Key == "ProfitLossAccount")
            {
                PosBranch_Win.Reports.FinancialReports.FrmProfitLossAccount plAccount = new PosBranch_Win.Reports.FinancialReports.FrmProfitLossAccount();
                OpenFormInTabSafe(plAccount, "Profit & Loss Account");
            }
            if (e.Tool.Key == "BalanceSheet")
            {
                PosBranch_Win.Reports.FinancialReports.FrmBalanceSheet bsReport = new PosBranch_Win.Reports.FinancialReports.FrmBalanceSheet();
                OpenFormInTabSafe(bsReport, "Balance Sheet");
            }
            if (e.Tool.Key == "TrialBalance")
            {
                PosBranch_Win.Reports.FinancialReports.FrmTrialBalance tbReport = new PosBranch_Win.Reports.FinancialReports.FrmTrialBalance();
                OpenFormInTabSafe(tbReport, "Trial Balance");
            }
            if (e.Tool.Key == Reports.FinancialReports.frmgrneralreceiptreport.ToolKey)
            {
                OpenOrActivateFormTab(new Reports.FinancialReports.frmgrneralreceiptreport(),
                    Reports.FinancialReports.frmgrneralreceiptreport.Title, Reports.FinancialReports.frmgrneralreceiptreport.ToolKey);
            }
            if (e.Tool.Key == Reports.FinancialReports.frmgrneralpaymentreport.ToolKey)
            {
                OpenOrActivateFormTab(new Reports.FinancialReports.frmgrneralpaymentreport(),
                    Reports.FinancialReports.frmgrneralpaymentreport.Title, Reports.FinancialReports.frmgrneralpaymentreport.ToolKey);
            }
            if (e.Tool.Key == "CashBankBook")
            {
                PosBranch_Win.Reports.FinancialReports.FrmCashBankBook cbBook = new PosBranch_Win.Reports.FinancialReports.FrmCashBankBook();
                OpenFormInTabSafe(cbBook, "Cash & Bank Book");
            }
            if (e.Tool.Key == "DatewiseCashInHandReport")
            {
                OpenFormInTabSafe(new Reports.FinancialReports.datewisecashinhandreport(),
                    Reports.FinancialReports.datewisecashinhandreport.Title);
            }
            if (e.Tool.Key == "GeneralLedger")
            {
                PosBranch_Win.Reports.FinancialReports.FrmGeneralLedger glReport = new PosBranch_Win.Reports.FinancialReports.FrmGeneralLedger();
                OpenFormInTabSafe(glReport, "General Ledger Statement");
            }
            if (e.Tool.Key == "DailyFinancialMovement")
            {
                PosBranch_Win.Reports.FinancialReports.FrmDailyFinancialMovement dfmReport = new PosBranch_Win.Reports.FinancialReports.FrmDailyFinancialMovement();
                OpenFormInTabSafe(dfmReport, "Daily Movement");
            }
            if (e.Tool.Key == "DayBook")
            {
                PosBranch_Win.Reports.FinancialReports.FrmDayBook dbBook = new PosBranch_Win.Reports.FinancialReports.FrmDayBook();
                OpenFormInTabSafe(dbBook, "Day Book");
            }
            if (e.Tool.Key == "AllTransactionsReport")
            {
                PosBranch_Win.Reports.FinancialReports.frmAllTransactionsReport allTx = new PosBranch_Win.Reports.FinancialReports.frmAllTransactionsReport();
                OpenFormInTabSafe(allTx, "All Transactions Summary");
            }
            if (e.Tool.Key == "CashInOut" || e.Tool.Key == "CashInOutReport")
            {
                PosBranch_Win.Reports.FinancialReports.FrmCashInOutReport cioReport = new PosBranch_Win.Reports.FinancialReports.FrmCashInOutReport();
                OpenFormInTabSafe(cioReport, "Cash In / Cash Out");
            }
            if (e.Tool.Key == "Payment" || e.Tool.Key == "payment")
            {
                Accounts.FrmPayment payment = new FrmPayment();
                OpenFormInTabSafe(payment, "Payment");
            }
            if (e.Tool.Key == "GeneralPayment")
            {
                Accounts.FrmGeneralPayment payment = new FrmGeneralPayment();
                OpenFormInTabSafe(payment, "General Payment");
            }
            if (e.Tool.Key == "GeneralReceipt")
            {
                Accounts.FrmGeneralReceipt receipt = new FrmGeneralReceipt();
                OpenFormInTabSafe(receipt, "General Receipt");
            }
            if (e.Tool.Key == "BankReconciliation")
            {
                Accounts.FrmBankReconciliation bankRec = new Accounts.FrmBankReconciliation();
                OpenFormInTabSafe(bankRec, "Bank Reconciliation");
            }
            if (e.Tool.Key == "General PM setup" || e.Tool.Key == "GeneralPMsetup" || e.Tool.Key == "General Paymode Setup" || e.Tool.Key == "PaymodeSetup" || e.Tool.Key == "PaymodeMaster" || e.Tool.Key == "Paymode")
            {
                Master.frmGeneralPaymodeSetup paymodeForm = new Master.frmGeneralPaymodeSetup();
                OpenFormInTabSafe(paymodeForm, "General PM Setup");
            }
            if (e.Tool.Key == "BankStatementReport")
            {
                PosBranch_Win.Reports.FinancialReports.FrmBankStatementReport bankStatement = new PosBranch_Win.Reports.FinancialReports.FrmBankStatementReport();
                OpenFormInTabSafe(bankStatement, "Bank Statement");
            }
            if (e.Tool.Key == "ShiftReconciliationReport")
            {
                PosBranch_Win.Reports.FinancialReports.FrmShiftReconciliationReport shiftReport = new PosBranch_Win.Reports.FinancialReports.FrmShiftReconciliationReport();
                OpenFormInTabSafe(shiftReport, "Shift Report");
            }
            if (e.Tool.Key == "Contra")
            {
                Accounts.FrmContra contra = new FrmContra();
                OpenFormInTabSafe(contra, "Contra");
            }
            if (e.Tool.Key == "Journal")
            {
                Accounts.FrmJournal journal = new FrmJournal();
                OpenFormInTabSafe(journal, "Journal");
            }
            if (e.Tool.Key == "ChartOfAccount")
            {
                //ChartOfAccount.FrmChartOfAccount chartOfAcc = new ChartOfAccount.FrmChartOfAccount();
                ChartOfAccount.FrmChartOfAcc chartOfAcc = new ChartOfAccount.FrmChartOfAcc();
                OpenFormInTabSafe(chartOfAcc, "ChartOfAccount");
            }
            if (e.Tool.Key == "DebitNote")
            {
                Accounts.FrmDebitNote debitNote = new FrmDebitNote();
                OpenFormInTabSafe(debitNote, "DebitNote");
            }
            if (e.Tool.Key == "CreditNote")
            {
                Accounts.FrmCreditNote creditNote = new FrmCreditNote();
                OpenFormInTabSafe(creditNote, "CreditNote");
            }
            if (e.Tool.Key == "ManualPartyBalanceReport")
            {
                PosBranch_Win.Reports.FinancialReports.FrmManualPartyBalanceReport manualPartyBalanceReport = new PosBranch_Win.Reports.FinancialReports.FrmManualPartyBalanceReport();
                OpenFormInTabSafe(manualPartyBalanceReport, "Manual Party Balance Report");
            }
            if (e.Tool.Key == "CombinedPartyBalanceReport")
            {
                PosBranch_Win.Reports.FinancialReports.FrmCombinedPartyBalanceReport combinedPartyBalanceReport = new PosBranch_Win.Reports.FinancialReports.FrmCombinedPartyBalanceReport();
                OpenFormInTabSafe(combinedPartyBalanceReport, "Combined Party Balance Report");
            }
            if (e.Tool.Key == "Users")
            {
                FrmUsers users = new FrmUsers();
                OpenFormInTabSafe(users, "Users");
            }
            if (e.Tool.Key == "Purchase" || e.Tool.Key == "purchase")
            {
                FrmPurchase purchase = new FrmPurchase();
                OpenFormInTabSafe(purchase, "Purchase");
            }
            if (e.Tool.Key == "Purchase Order")
            {
                frmPurchaseOrder purchaseOrder = new frmPurchaseOrder();
                OpenFormInTabSafe(purchaseOrder, "Purchase Order");
            }
            if (e.Tool.Key == "SalesQuotation")
            {
                Transaction.FrmSalesQuotation quotation = new Transaction.FrmSalesQuotation();
                OpenFormInTabSafe(quotation, "Sales Quotation");
            }
            if (e.Tool.Key == "SalesQuotationRegister")
            {
                using (var dlg = new DialogBox.FrmQuotationListDialog(false))
                {
                    if (dlg.ShowDialog() == DialogResult.OK && dlg.SelectedQuotationId > 0)
                    {
                        var quotation = new Transaction.FrmSalesQuotation(dlg.SelectedQuotationId);
                        OpenFormInTabSafe(quotation, "Sales Quotation");
                    }
                }
            }
            if (e.Tool.Key == "Purchase R/n" || e.Tool.Key == "Purchase Return" || e.Tool.Key == "purchasereturn")
            {
                frmPurchaseReturn preturn = new frmPurchaseReturn();
                OpenFormInTabSafe(preturn, "Purchase Return");
            }
            if (e.Tool.Key == "PurchaseReturnWithoutGR")
            {
                frmPurchaseReturn preturn = new frmPurchaseReturn();
                OpenFormInTabSafe(preturn, "Purchase Return");
                if (preturn.chkWithoutGRN != null)
                {
                    preturn.chkWithoutGRN.Checked = true;
                }
            }
            if (e.Tool.Key == "Country")
            {
                FrmCountry country = new FrmCountry();
                OpenFormInTabSafe(country, "Country");
            }
            if (e.Tool.Key == "Currency" || e.Tool.Key == "currency")
            {
                FrmCurrency currencyForm = new FrmCurrency();
                OpenFormInTabSafe(currencyForm, "Currency");
            }
            if (e.Tool.Key == "stockadjustment" || e.Tool.Key == "Stock Adjustment" || e.Tool.Key == "StockAdjustment")
            {
                FrmStockAdjustment stokadj = new FrmStockAdjustment();
                OpenFormInTabSafe(stokadj, "Stock Adjustment");
            }
            if (e.Tool.Key == "stocktransfer")
            {
                FrmStockTransfer stoktransfer = new FrmStockTransfer();
                OpenFormInTabSafe(stoktransfer, "Stock Transfer");
            }
            if (e.Tool.Key == "frmvendor")
            {
                FrmVendor vendor = new FrmVendor();
                OpenFormInTabSafe(vendor, "Vendor");
            }
            if (e.Tool.Key == "Goods Received")
            {
                FrmPurchase purchase = new FrmPurchase();
                OpenFormInTab(purchase, "Goods Received");
            }

            // ADD THIS NEW CONDITION FOR PRINT BARCODE
            if (e.Tool.Key == "Print Barcode")
            {
                Utilities.frmBarcode barcodeForm = new Utilities.frmBarcode();
                OpenFormInTab(barcodeForm, "Print Barcode");
            }

            if (e.Tool.Key == "PLU Weighing")
            {
                Utilities.FrmPlu frmPlu = new Utilities.FrmPlu();
                OpenFormInTab(frmPlu, "PLU Weighing");
            }
            if (e.Tool.Key == "OpeningStock")
            {
                Utilities.frmOpeningStock frmOpnstk = new Utilities.frmOpeningStock();
                OpenFormInTabSafe(frmOpnstk, "Opening Stock");
            }
            if (e.Tool.Key == "BtnClosing" || e.Tool.Key == "Closing" || e.Tool.Key == "counterclosing" || e.Tool.Key == "frmClosing")
            {
                Utilities.frmClosing frmClosing = new Utilities.frmClosing();
                OpenFormInTabSafe(frmClosing, "Closing");
            }

            if (e.Tool.Key == "Change Item No")
            {
                Utilities.frmChangeItemNo frmChangeItemNo = new Utilities.frmChangeItemNo();
                frmChangeItemNo.ShowDialog(this);
               
            }

            if (e.Tool.Key == "Database")
            {
                Utilities.frmDataBase frmDb = new Utilities.frmDataBase();
                OpenFormInTab(frmDb, "Database Backup");
            }

            if (e.Tool.Key == "StockLookup")
            {
                PosBranch_Win.DialogBox.FrmFormSearch.ShowFormSearch(this);
            }

            if (e.Tool.Key == "SalesLookup")
            {
                DialogBox.frmSalesListDialog salesListDialog = new DialogBox.frmSalesListDialog();
                salesListDialog.ShowDialog(this);
            }

            if (e.Tool.Key == "PointsLookup")
            {
                MessageBox.Show("Points Lookup is ready.", "Points Lookup", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }

            if (e.Tool.Key == "TopUpLookup")
            {
                MessageBox.Show("TopUp Lookup is ready.", "TopUp Lookup", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }


            if (e.Tool.Key == "Sales Details")
            {
                Reports.SalesReports.frmSalesReportMasterDetail frmSalesDetails = new Reports.SalesReports.frmSalesReportMasterDetail();
                OpenFormInTab(frmSalesDetails, "Sales Details");
            }
            if (e.Tool.Key == "SalesReturn")
            {
                Reports.SalesReports.SalesReturnReport frmSalesRetun = new Reports.SalesReports.SalesReturnReport();
                OpenFormInTab(frmSalesRetun, "Sales Return Report");
            }
            if (e.Tool.Key == "SalesProfit")
            {
                Reports.SalesReports.frmSalesProfit frmSalesProfit = new Reports.SalesReports.frmSalesProfit();
                OpenFormInTab(frmSalesProfit, "Sales Profit");
            }
            if (e.Tool.Key == "SalesmanIncentiveReport")
            {
                Reports.SalesReports.frmSalesmanIncentiveReport frmSalesmanIncentiveReport = new Reports.SalesReports.frmSalesmanIncentiveReport();
                OpenFormInTab(frmSalesmanIncentiveReport, "Salesman Incentive Report");
            }
            if (e.Tool.Key == "SalesHoldReport" || e.Tool.Key == "Tool_SalesHoldReport")
            {
                Reports.SalesReports.FrmSalesHoldReport frmSalesHold = new Reports.SalesReports.FrmSalesHoldReport();
                OpenFormInTab(frmSalesHold, "Sales Hold Report");
            }
            if (e.Tool.Key == "Purchase Details")
            {

                Reports.PurchaseReports.frmPurchaseReportDetails frmPurchaseReport = new Reports.PurchaseReports.frmPurchaseReportDetails();
                OpenFormInTab(frmPurchaseReport, "Purchase Details");
            }
            if (e.Tool.Key == "PurchaseReturn")
            {

                Reports.PurchaseReports.PurchaseReturnReport frmPurchaseReturnReport = new Reports.PurchaseReports.PurchaseReturnReport();
                OpenFormInTab(frmPurchaseReturnReport, "Purchase Return Report");
            }
            if (e.Tool.Key == "VendorPurchaseReport")
            {
                Reports.PurchaseReports.frmvendorpurchasereport vendorPurchaseReport = new Reports.PurchaseReports.frmvendorpurchasereport();
                OpenFormInTab(vendorPurchaseReport, "Vendor Purchase Report");
            }
            if (e.Tool.Key == "PurchaseAuditReport")
            {
                Reports.PurchaseReports.frmpurchaseAuditreport purchaseAuditReport = new Reports.PurchaseReports.frmpurchaseAuditreport();
                OpenFormInTab(purchaseAuditReport, "Purchase Audit Report");
            }
            if (e.Tool.Key == "DatewisePurchaseReport")
            {
                Reports.PurchaseReports.frmdatewisepurchasereport datewiseReport = new Reports.PurchaseReports.frmdatewisepurchasereport();
                OpenFormInTab(datewiseReport, "Date-wise Purchase Report");
            }
            if (e.Tool.Key == "DatewiseSalesReport")
            {
                Reports.SalesReports.frmdatewisesalesreport datewiseSalesReport = new Reports.SalesReports.frmdatewisesalesreport();
                OpenFormInTab(datewiseSalesReport, "Date-wise Sales Report");
            }
            if (e.Tool.Key == "DatewiseStockAdjustmentReport")
            {
                Reports.InventoryReport.frmdatewisestockadjustmentreport datewiseStockAdjReport = new Reports.InventoryReport.frmdatewisestockadjustmentreport();
                OpenFormInTab(datewiseStockAdjReport, "Date-wise Stock Adjustment Report");
            }
            if (e.Tool.Key == "DatewiseProfitReport")
            {
                Reports.SalesReports.frmdatewiseprofitreport datewiseProfitReport = new Reports.SalesReports.frmdatewiseprofitreport();
                OpenFormInTab(datewiseProfitReport, "Date-wise Profit Report");
            }
            if (e.Tool.Key == "DatewiseItemStockReport")
            {
                Reports.InventoryReport.frmdatewiseitemstockreport datewiseItemStockReport = new Reports.InventoryReport.frmdatewiseitemstockreport();
                OpenFormInTab(datewiseItemStockReport, "Date-wise Item Stock Movement Report");
            }
            if (e.Tool.Key == "DatewiseExpenseReport" || e.Tool.Key == "frmdatewiseexpensereport")
            {
                Reports.FinancialReports.frmdatewiseexpensereport datewiseExpenseReport = new Reports.FinancialReports.frmdatewiseexpensereport();
                OpenFormInTab(datewiseExpenseReport, "Date-wise Expense Report");
            }
            if (e.Tool.Key == "DatewiseCustomerPaymentReport" || e.Tool.Key == "frmdatewisecustomerpaymentreport")
            {
                Reports.FinancialReports.frmdatewisecustomerpaymentreport datewiseCustomerPaymentReport = new Reports.FinancialReports.frmdatewisecustomerpaymentreport();
                OpenFormInTab(datewiseCustomerPaymentReport, "Date-wise Customer Payment Report");
            }
            if (e.Tool.Key == "DatewiseVendorPaymentReport")
            {
                Reports.FinancialReports.frmdatewisevendorpaymentreport datewiseVendorPaymentReport = new Reports.FinancialReports.frmdatewisevendorpaymentreport();
                OpenFormInTab(datewiseVendorPaymentReport, "Date-wise Vendor Payment Report");
            }
            if (e.Tool.Key == "DatewisePurchaseReturnReport" || e.Tool.Key == "frmdatewisepurchasereturnreport")
            {
                Reports.PurchaseReports.frmdatewisepurchasereturnreport datewisePReturnReport = new Reports.PurchaseReports.frmdatewisepurchasereturnreport();
                OpenFormInTab(datewisePReturnReport, "Date-wise Purchase Return Report");
            }
            if (e.Tool.Key == "DatewiseSalesReturnReport" || e.Tool.Key == "frmdatewisesalesreturnreport")
            {
                Reports.SalesReports.frmdatewisesalesreturnreport datewiseSReturnReport = new Reports.SalesReports.frmdatewisesalesreturnreport();
                OpenFormInTab(datewiseSReturnReport, "Date-wise Sales Return Report");
            }
            if (e.Tool.Key == "PurchaseReturnAuditReport")
            {
                Reports.PurchaseReports.purchasereturnauditreport returnAuditReport = new Reports.PurchaseReports.purchasereturnauditreport();
                OpenFormInTab(returnAuditReport, "Purchase Return Audit Report");
            }
            if (e.Tool.Key == "SalesAuditReport")
            {
                Reports.SalesReports.salesauditreport salesAuditReport = new Reports.SalesReports.salesauditreport();
                OpenFormInTab(salesAuditReport, "Sales Audit Report");
            }
            if (e.Tool.Key == "SalesReturnAuditReport")
            {
                Reports.SalesReports.salesreturnauditreport salesReturnAuditReport = new Reports.SalesReports.salesreturnauditreport();
                OpenFormInTab(salesReturnAuditReport, "Sales Return Audit Report");
            }
            if (e.Tool.Key == "AuditTrail")
            {
                Reports.AuditReport.frmAuditReport frmAuditTrail = new Reports.AuditReport.frmAuditReport();
                OpenFormInTab(frmAuditTrail, "Inventory Audit Trail");
            }
            if (e.Tool.Key == "ItemReport")
            {
                Reports.InventoryReport.frmItemReport frmitemRpt = new Reports.InventoryReport.frmItemReport();
                OpenFormInTab(frmitemRpt, "ItemReport");

            }
            if (e.Tool.Key == "StockListingReport")
            {
                Reports.InventoryReport.frmStockReport frmStockRpt = new Reports.InventoryReport.frmStockReport();
                OpenFormInTab(frmStockRpt, "Stock Report");
            }
            if (e.Tool.Key == "StockReport")
            {
                Reports.InventoryReport.frmStockReportAdvanced frmStkRptAdv = new Reports.InventoryReport.frmStockReportAdvanced();
                OpenFormInTab(frmStkRptAdv, "StockReport");
            }
            if (e.Tool.Key == "StockValuationReport")
            {
                Reports.InventoryReport.frmStockValuationReport frmStkVal = new Reports.InventoryReport.frmStockValuationReport();
                OpenFormInTab(frmStkVal, "Stock Valuation Report");
            }
            if (e.Tool.Key == "LowStockAlertReport")
            {
                Reports.InventoryReport.frmLowStockAlertReport frmLowStock = new Reports.InventoryReport.frmLowStockAlertReport();
                OpenFormInTab(frmLowStock, "Low Stock Alert Report");
            }
            if (e.Tool.Key == "StockAdjustmentReport")
            {
                Reports.InventoryReport.frmStockAdjustmentReport frmStockAdjustment = new Reports.InventoryReport.frmStockAdjustmentReport();
                OpenFormInTab(frmStockAdjustment, "Stock Adjustment Report");
            }
            if (e.Tool.Key == "StockAdjustmentAuditReport")
            {
                Reports.InventoryReport.stockadjustmentauditreport frmStockAdjustmentAudit = new Reports.InventoryReport.stockadjustmentauditreport();
                OpenFormInTab(frmStockAdjustmentAudit, "Stock Adjustment Audit Report");
            }
            if (e.Tool.Key == "InactiveItemsReport")
            {
                Reports.InventoryReport.frmInactiveItemsReport frmInactiveRpt = new Reports.InventoryReport.frmInactiveItemsReport();
                OpenFormInTab(frmInactiveRpt, "Inactive Items Report");
            }
            if (e.Tool.Key == "CustomerwiseSalesSummaryReport")
            {
                Reports.SalesReports.frmCustomerwiseSalesSummaryReport frmCustSales = new Reports.SalesReports.frmCustomerwiseSalesSummaryReport();
                OpenFormInTab(frmCustSales, "Customer-wise Sales Summary");
            }
            if (e.Tool.Key == "SalesmanwiseSalesSummaryReport")
            {
                Reports.SalesReports.frmSalesmanwiseSalesSummaryReport frmSalesmanSales = new Reports.SalesReports.frmSalesmanwiseSalesSummaryReport();
                OpenFormInTab(frmSalesmanSales, "Salesman-wise Sales Summary");
            }
            if (e.Tool.Key == "ItemwiseSalesSummaryReport")
            {
                Reports.SalesReports.frmItemwiseSalesSummaryReport frmItemSales = new Reports.SalesReports.frmItemwiseSalesSummaryReport();
                OpenFormInTab(frmItemSales, "Item-wise Sales Summary");
            }
            if (e.Tool.Key == "BlackItemSalesReport")
            {
                if (!SessionContext.IsAdmin)
                {
                    MessageBox.Show("Access Denied: Only administrators can view the Black Item Sales Report.",
                        "Access Denied", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                Reports.SalesReports.frmBlackItemSalesReport frmBlackSales = new Reports.SalesReports.frmBlackItemSalesReport();
                OpenFormInTab(frmBlackSales, "Black Item Sales Report");
            }
            if (e.Tool.Key == "ReOrder")
            {
                if (!CheckViewPermission("ReOrder", "smartreorder", "FrmSmartReorderDashboard", "Smart Reorder Dashboard"))
                    return;
                Reports.InventoryReport.FrmSmartReorderDashboard reorderDashboard = new Reports.InventoryReport.FrmSmartReorderDashboard();
                OpenFormInTab(reorderDashboard, "Smart Reorder Dashboard");
            }

            // ADD THIS NEW CONDITION FOR UNIT MASTER
            if (e.Tool.Key == "UnitMaster")
            {
                Master.FrmUnitMaster unitMasterForm = new Master.FrmUnitMaster();
                OpenFormInTab(unitMasterForm, "Unit Master");
            }

            // ADD THIS NEW CONDITION FOR ITEM TYPE
            if (e.Tool.Key == "Item Type" || e.Tool.Key == "ItemType")
            {
                Master.frmItemType itemTypeForm = new Master.frmItemType();
                OpenFormInTabSafe(itemTypeForm, "Item Type");
            }

            // ADD THIS NEW CONDITION FOR TAX MANAGEMENT
            if (e.Tool.Key == "TaxManagement")
            {
                Master.frmTaxManagement taxManagementForm = new Master.frmTaxManagement();
                if (taxManagementForm.ShowDialog() == DialogResult.OK)
                {
                    // Refresh tax status display after settings change
                    UpdateTaxStatusDisplay();
                }
            }
            if (e.Tool.Key == "CustomerOutstandingReport")
            {
                PosBranch_Win.Reports.FinancialReports.frmCustomerOutstandingReport customerOutstandingReport = new PosBranch_Win.Reports.FinancialReports.frmCustomerOutstandingReport();
                OpenFormInTab(customerOutstandingReport, "Customer Outstanding Report");
            }
            if (e.Tool.Key == "CustomerReceiptReport")
            {
                PosBranch_Win.Reports.FinancialReports.frmCustomerReceiptReport customerReceiptReport = new PosBranch_Win.Reports.FinancialReports.frmCustomerReceiptReport();
                OpenFormInTab(customerReceiptReport, "Customer Receipt Report");
            }
            if (e.Tool.Key == "CustomerLedgerReport")
            {
                PosBranch_Win.Reports.FinancialReports.frmCustomerLedgerReport customerLedgerReport = new PosBranch_Win.Reports.FinancialReports.frmCustomerLedgerReport();
                OpenFormInTab(customerLedgerReport, "Customer Ledger Statement");
            }
            if (e.Tool.Key == "VendorLedgerReport")
            {
                OpenFormInTab(new Reports.FinancialReports.frmVendorLedgerReport(),
                    Reports.FinancialReports.frmVendorLedgerReport.Title);
            }
            if (e.Tool.Key == "CustomerReportDetails" || e.Tool.Key == "frmcustomerreportdetails" || e.Tool.Key == "CustomerDetailsReport")
            {
                PosBranch_Win.Reports.FinancialReports.frmcustomerreportdetails customerDetailsReport = new PosBranch_Win.Reports.FinancialReports.frmcustomerreportdetails();
                OpenFormInTab(customerDetailsReport, "Customer Report Details");
            }
            if (e.Tool.Key == "VendorOutstandingReport")
            {
                PosBranch_Win.Reports.FinancialReports.frmVendorOutstandingReport vendorOutstandingReport = new PosBranch_Win.Reports.FinancialReports.frmVendorOutstandingReport();
                OpenFormInTab(vendorOutstandingReport, "Vendor Outstanding Report");
            }
            if (e.Tool.Key == "VendorPaymentReport" || e.Tool.Key == "VendorDNPaymentReport")
            {
                PosBranch_Win.Reports.FinancialReports.frmVendorPaymentReport vendorPaymentReport = new PosBranch_Win.Reports.FinancialReports.frmVendorPaymentReport();
                OpenFormInTab(vendorPaymentReport, "Vendor Payment Report");
            }
            if (e.Tool.Key == "UnallocatedPurchaseReturns")
            {
                PosBranch_Win.Reports.FinancialReports.frmVendorOutstandingReport unallocatedReturnsReport = new PosBranch_Win.Reports.FinancialReports.frmVendorOutstandingReport(true);
                OpenFormInTab(unallocatedReturnsReport, "Unallocated Purchase Returns");
            }
            if (e.Tool.Key == "VendorReportDetails" || e.Tool.Key == "frmvendorreportdetails" || e.Tool.Key == "VendorDetailsReport")
            {
                PosBranch_Win.Reports.FinancialReports.frmvendorreportdetails vendorDetailsReport = new PosBranch_Win.Reports.FinancialReports.frmvendorreportdetails();
                OpenFormInTab(vendorDetailsReport, "Vendor Report Details");
            }
            if (e.Tool.Key == "ActivityReport")
            {
                if (!SessionContext.IsAdmin)
                {
                    MessageBox.Show("The Activity Report is available to administrators.", "Activity Report",
                        MessageBoxButtons.OK, MessageBoxIcon.Stop);
                    return;
                }
                OpenFormInTab(new Reports.FinancialReports.frmactivityreport(), "Activity Report");
            }
            if (e.Tool.Key == "DeletionAuditReport" || e.Tool.Key == "frmDeletionAuditReport" || e.Tool.Key == "DeletedTransactionsReport")
            {
                if (!SessionContext.IsAdmin && !string.Equals(SessionContext.UserName, "admin", StringComparison.OrdinalIgnoreCase) && SessionContext.RoleId != 1)
                {
                    MessageBox.Show("Access Denied.\n\nThis Deletion & Cancellation Audit Report contains sensitive security records and is strictly restricted to Administrators only.", "Admin Only", MessageBoxButtons.OK, MessageBoxIcon.Stop);
                    return;
                }
                PosBranch_Win.Reports.FinancialReports.frmDeletionAuditReport deletionReport = new PosBranch_Win.Reports.FinancialReports.frmDeletionAuditReport();
                OpenFormInTab(deletionReport, "Deletion & Cancellation Audit Report");
            }
            if (e.Tool.Key == "InputGSTReport" || e.Tool.Key == "frmInputGSTReport")
            {
                PosBranch_Win.Reports.FinancialReports.frmInputGSTReport inputGstReport = new PosBranch_Win.Reports.FinancialReports.frmInputGSTReport();
                OpenFormInTab(inputGstReport, "Input GST & ITC Report");
            }
            if (e.Tool.Key == "OutputGSTReport" || e.Tool.Key == "frmOutputGSTReport")
            {
                PosBranch_Win.Reports.FinancialReports.frmOutputGSTReport outputGstReport = new PosBranch_Win.Reports.FinancialReports.frmOutputGSTReport();
                OpenFormInTab(outputGstReport, "Output GST Report");
            }
            if (e.Tool.Key == "GovtGSTReturnReport" || e.Tool.Key == "frmGovtGSTReturnReport")
            {
                PosBranch_Win.Reports.FinancialReports.frmGovtGSTReturnReport govtGstReport = new PosBranch_Win.Reports.FinancialReports.frmGovtGSTReturnReport();
                OpenFormInTab(govtGstReport, "Government GST Return Report");
            }

            #region here for reports sections menu
            if (e.Tool.Key == "DSales")
            {
                frmSales_RPT salesRptv = new frmSales_RPT();
                OpenFormInTab(salesRptv, "Daily Sales Report");
            }
            if (e.Tool.Key == "CounterReport")
            {
                Reports.SalesReports.frmCounterReport frmCounterReport = new Reports.SalesReports.frmCounterReport();
                OpenFormInTab(frmCounterReport, "Counter Report");
            }

            // Activity Log
            if (toolKey == "ActivityLog")
            {
                ActivityLogSelector activityLog = new ActivityLogSelector();
                OpenFormInTab(activityLog, "Activity Log");
            }

            // POS Settings
            if (toolKey == "POSSettings" || toolKey == "Settings")
            {
                frmPOSSettings posSettings = new frmPOSSettings();
                OpenFormInTab(posSettings, "Sale Settings");
            }

            // Financial Year Closing
            if (toolKey == "FinancialYearClosing")
            {
                FrmFinancialYearClosing yearClosing = new FrmFinancialYearClosing();
                OpenFormInTab(yearClosing, "Financial Year Closing");
            }

            // Role Permissions (Admin only)
            if (toolKey == "RolePermissions" || toolKey == "Roles")
            {
                FrmRolePermissions rolePerms = new FrmRolePermissions();
                OpenFormInTab(rolePerms, "Role Permissions");
            }

            // App Language Settings
            if (toolKey == "AppLanguage" || toolKey == "LanguageSettings" || toolKey == "Language")
            {
                Settings.FrmLanguageSettings langSettings = new Settings.FrmLanguageSettings();
                OpenFormInTab(langSettings, "App Language");
            }

            // Report Navigator Toggle
            if (toolKey == "Report")
            {
                ToggleReportNavigatorForActiveContext(useRibbonFallback: true);
            }

            #endregion
        }

        private void Home_KeyPress(object sender, KeyPressEventArgs e)
        {

        }


        /// Updates the tax status display in the status bar or form
        /// </summary>
        private void UpdateTaxStatusDisplay()
        {
            try
            {
                // You can add a status label or status bar item to show tax status
                // For now, we'll use debug output and could add a status bar item
                System.Diagnostics.Debug.WriteLine($"Tax Status: {DataBase.TaxToggleMessage}");

                // If you have a status bar, you could update it here:
                // statusStrip1.Items["taxStatus"].Text = DataBase.TaxToggleMessage;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error updating tax status display: {ex.Message}");
            }
        }

        private FrmNexorisAI _nexorisAI;
        private Panel _pnlAIBase;

        private void ToggleNexorisAI()
        {
            // If forms were disposed or not initialized, build them
            if (_pnlAIBase == null || _pnlAIBase.IsDisposed || _nexorisAI == null || _nexorisAI.IsDisposed)
            {
                if (_pnlAIBase != null) _pnlAIBase.Dispose();
                if (_nexorisAI != null) _nexorisAI.Dispose();

                _pnlAIBase = new Panel();
                _pnlAIBase.Dock = DockStyle.Right;
                _pnlAIBase.Width = 400;
                _pnlAIBase.BackColor = Color.FromArgb(18, 18, 18);

                this.Controls.Add(_pnlAIBase);
                _pnlAIBase.BringToFront();

                _nexorisAI = new FrmNexorisAI();
                _nexorisAI.TopLevel = false;
                _nexorisAI.Dock = DockStyle.Fill;

                _nexorisAI.VisibleChanged += delegate
                {
                    if (_pnlAIBase != null && !_pnlAIBase.IsDisposed)
                    {
                        _pnlAIBase.Visible = _nexorisAI.Visible;
                        if (_pnlAIBase.Visible)
                        {
                            _pnlAIBase.BringToFront();
                        }
                    }
                };

                _pnlAIBase.Controls.Add(_nexorisAI);
                _pnlAIBase.Visible = true;
                _nexorisAI.Show();
                _pnlAIBase.BringToFront();
                _nexorisAI.Focus();
            }
            else
            {
                // Explicitly toggle state based on AI form validity
                if (_nexorisAI.Visible)
                {
                    // If focused in txtbox, FrmNexorisAI usually intercepts and fires this natively.
                    // But if Home clicked, we manually hide here.
                    _nexorisAI.Hide();
                    _pnlAIBase.Visible = false;
                }
                else
                {
                    _pnlAIBase.Visible = true;
                    _pnlAIBase.BringToFront();
                    _nexorisAI.Show();
                    _nexorisAI.Focus();
                }
            }
        }

        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Auto)]
        private static extern IntPtr GetFocus();

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            Keys keyCode = keyData & Keys.KeyCode;
            bool ctrl = (keyData & Keys.Control) == Keys.Control;
            bool alt = (keyData & Keys.Alt) == Keys.Alt;

            // If user is currently typing in ANY text/grid/numeric input control, never intercept!
            if (IsTextInputControlFocused())
            {
                return base.ProcessCmdKey(ref msg, keyData);
            }

            if (ctrl && keyCode == Keys.S)
            {
                // Only open Form Search if Home tab/dashboard is active and not inside an open child form tab
                bool isHomeActive = tabControlMain == null || tabControlMain.SelectedTab == null ||
                                   string.Equals(tabControlMain.SelectedTab.Key, "Home", StringComparison.OrdinalIgnoreCase) ||
                                   string.Equals(tabControlMain.SelectedTab.Text, "Home", StringComparison.OrdinalIgnoreCase);

                if (isHomeActive)
                {
                    PosBranch_Win.DialogBox.FrmFormSearch.ShowFormSearch(this);
                    return true;
                }
                return base.ProcessCmdKey(ref msg, keyData);
            }

            if (ctrl && keyCode == Keys.I)
            {
                ToggleNexorisAI();
                return true;
            }

            if (ctrl && keyCode == Keys.D)
            {
                OpenItemMasterDialog();
                return true;
            }

            if (ctrl && !alt)
            {
                if (keyCode == Keys.F3 || keyCode == Keys.P)
                {
                    Transaction.FrmPurchase purchase = new Transaction.FrmPurchase();
                    OpenFormInTabSafe(purchase, "Purchase");
                    return true;
                }
                if (keyCode == Keys.F5)
                {
                    Transaction.FrmStockAdjustment stockAdj = new Transaction.FrmStockAdjustment();
                    OpenFormInTabSafe(stockAdj, "Stock Adjustment");
                    return true;
                }
                if (keyCode == Keys.F6)
                {
                    Transaction.frmPurchaseReturn pReturn = new Transaction.frmPurchaseReturn();
                    OpenFormInTabSafe(pReturn, "Purchase Return");
                    return true;
                }
                if (keyCode == Keys.F7)
                {
                    Transaction.frmSalesReturn sReturn = new Transaction.frmSalesReturn();
                    OpenFormInTabSafe(sReturn, "Sales Return");
                    return true;
                }
                if (keyCode == Keys.F9)
                {
                    Accounts.FrmPayment payment = new Accounts.FrmPayment();
                    OpenFormInTabSafe(payment, "Payment");
                    return true;
                }
                if (keyCode == Keys.F11)
                {
                    Accounts.FrmReceipt receipt = new Accounts.FrmReceipt();
                    OpenFormInTabSafe(receipt, "Receipt");
                    return true;
                }
            }

            if (keyCode == Keys.Escape && !ctrl && !alt)
            {
                // Check if an UltraGrid cell is actively in edit mode
                IntPtr focusHandle = GetFocus();
                if (focusHandle != IntPtr.Zero)
                {
                    Control focused = Control.FromHandle(focusHandle) ?? Control.FromChildHandle(focusHandle);
                    Control parent = focused;
                    while (parent != null)
                    {
                        if (parent is Infragistics.Win.UltraWinGrid.UltraGrid grid && grid.ActiveCell != null && grid.ActiveCell.IsInEditMode)
                        {
                            return base.ProcessCmdKey(ref msg, keyData);
                        }
                        parent = parent.Parent;
                    }
                }

                CloseCurrentTab();
                return true;
            }

            // Shortcuts to open forms: I (Item Master), P (Purchase), S (Sales Invoice), A (Stock Adjustment), R (Sales Return), E (Purchase Return)
            // Should ONLY run when NO tab is open or Home tab is active, AND no text control is focused!
            if (!ctrl && !alt)
            {
                bool isHomeTabActive = (tabControlMain == null || tabControlMain.SelectedTab == null ||
                                       string.Equals(tabControlMain.SelectedTab.Key, "Home", StringComparison.OrdinalIgnoreCase) ||
                                       string.Equals(tabControlMain.SelectedTab.Text, "Home", StringComparison.OrdinalIgnoreCase));

                if (isHomeTabActive && !IsTextInputControlFocused())
                {
                    switch (keyCode)
                    {
                        case Keys.I:
                            OpenFormInTab(new Master.frmItemMasterNew(), "Item Master");
                            return true;
                        case Keys.P:

                            OpenFormInTab(new Transaction.FrmPurchase(), "Purchase");
                            return true;
                        case Keys.S:
                            OpenFormInTab(new Transaction.frmSalesInvoice(), "Sales Invoice");
                            return true;
                        case Keys.A:

                            OpenFormInTab(new Transaction.FrmStockAdjustment(), "Stock Adjustment");
                            return true;
                        case Keys.R:

                            OpenFormInTab(new Transaction.frmSalesReturn(), "Sales Return");
                            return true;
                        case Keys.E:

                            OpenFormInTab(new Transaction.frmPurchaseReturn(), "Purchase Return");
                            return true;

                    }
                }
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }

        public void OpenItemMasterDialog()
        {
            try
            {
                PosBranch_Win.DialogBox.FrmItemReferencePopup.ShowPopup(this);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error opening Item Reference Popup: {ex.Message}");
            }
        }

        private bool IsTextInputControlFocused()
        {
            try
            {
                // 1. Check native Win32 thread focus handle
                IntPtr focusHandle = GetFocus();
                if (focusHandle != IntPtr.Zero)
                {
                    Control focused = Control.FromHandle(focusHandle) ?? Control.FromChildHandle(focusHandle);
                    if (focused != null && IsControlOrAncestorTextInput(focused))
                    {
                        return true;
                    }
                }

                // 2. Check ActiveControl in tab control & child form hierarchy
                if (tabControlMain != null && tabControlMain.SelectedTab != null && tabControlMain.SelectedTab.TabPage != null)
                {
                    foreach (Control child in tabControlMain.SelectedTab.TabPage.Controls)
                    {
                        Control focusedChild = GetFocusedControl(child);
                        if (focusedChild != null && IsControlOrAncestorTextInput(focusedChild))
                        {
                            return true;
                        }
                    }
                }

                // 3. Fallback check on Home active control
                Control activeControl = GetFocusedControl(this);
                if (activeControl != null && IsControlOrAncestorTextInput(activeControl))
                {
                    return true;
                }

                return false;
            }
            catch
            {
                return false;
            }
        }

        private bool IsControlOrAncestorTextInput(Control control)
        {
            Control current = control;
            while (current != null)
            {
                if (current is TextBoxBase ||
                    current is DateTimePicker ||
                    current is ComboBox ||
                    current is ListControl ||
                    current is UpDownBase)
                {
                    return true;
                }

                Type t = current.GetType();
                string typeName = t.Name;
                string fullName = t.FullName ?? string.Empty;

                if (typeName.Contains("TextBox") ||
                    typeName.Contains("TextEditor") ||
                    typeName.Contains("ComboEditor") ||
                    typeName.Contains("DateTimeEditor") ||
                    typeName.Contains("NumericEditor") ||
                    typeName.Contains("MaskedEdit") ||
                    typeName.Contains("Editor") ||
                    typeName.Contains("Edit") ||
                    typeName.Contains("Text") ||
                    typeName.Contains("Grid") ||
                    typeName.Contains("Cell") ||
                    fullName.Contains("UltraWinEditors") ||
                    fullName.Contains("UltraWinGrid") ||
                    fullName.Contains("Embeddable"))
                {
                    return true;
                }

                if (current is Infragistics.Win.UltraWinGrid.UltraGrid grid && (grid.Focused || (grid.ActiveCell != null && grid.ActiveCell.IsInEditMode)))
                {
                    return true;
                }

                current = current.Parent;
            }
            return false;
        }

        private Control GetFocusedControl(Control parent)
        {
            if (parent == null) return null;
            if (parent is ContainerControl container && container.ActiveControl != null)
            {
                return GetFocusedControl(container.ActiveControl);
            }
            return parent;
        }

        private void Home_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.F2)
            {
                //frmSalesInvoice frmsales = new frmSalesInvoice();
                //OpenFormInTab(frmsales, "Sales Invoice");
            }
            if (e.KeyCode == Keys.F5)
            {
                //Accounts.FrmCustomer ObjCustomer = new FrmCustomer();
                //OpenFormInTab(ObjCustomer, "Customer");
            }
            if (e.KeyCode == Keys.F6)
            {
                //Accounts.FrmVendor Objvendor = new FrmVendor();
                //OpenFormInTab(Objvendor, "Vendor");
            }

            if (e.KeyCode == Keys.ControlKey)
            {
                isCtrlPressed = true;
            }
            if (e.KeyCode == Keys.F2)
            {
                isF2Pressed = true;
            }
            if (isCtrlPressed && isF2Pressed)
            {

            }

            // Global Shortcuts
            if (e.Control && e.KeyCode == Keys.F2)
            {
                // Open Sales Invoice tab
                Transaction.frmSalesInvoice frmsales = new Transaction.frmSalesInvoice();
                OpenFormInTab(frmsales, "Sales Invoice");
                e.Handled = true;
            }
            else if (e.Control && e.KeyCode == Keys.I)
            {
                // Open Item Master tab
                Master.frmItemMasterNew itemMaster = new Master.frmItemMasterNew();
                OpenFormInTab(itemMaster, "Item Master");
                e.Handled = true;
            }
            else if (e.Control && e.KeyCode == Keys.U)
            {
                // Open Customer Master tab
                Accounts.FrmCustomer frmCustomer = new Accounts.FrmCustomer();
                OpenFormInTab(frmCustomer, "Customer");
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.F2)
            {
                ToggleReportNavigatorForActiveContext(useRibbonFallback: false);
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.F12)
            {
                // Trigger Delete action on active tab
                if (ultraToolbarsManager1.Tools.Exists("Delete"))
                {
                    ultraToolbarsManager1_ToolClick_1(this, new Infragistics.Win.UltraWinToolbars.ToolClickEventArgs(ultraToolbarsManager1.Tools["Delete"], null));
                    e.Handled = true;
                }
            }
            else if (e.Control && (e.KeyCode == Keys.F3 || e.KeyCode == Keys.P))
            {
                Transaction.FrmPurchase purchase = new Transaction.FrmPurchase();
                OpenFormInTabSafe(purchase, "Purchase");
                e.Handled = true;
            }
            else if (e.Control && e.KeyCode == Keys.F5)
            {
                Transaction.FrmStockAdjustment stockAdj = new Transaction.FrmStockAdjustment();
                OpenFormInTabSafe(stockAdj, "Stock Adjustment");
                e.Handled = true;
            }
            else if (e.Control && e.KeyCode == Keys.F6)
            {
                Transaction.frmPurchaseReturn pReturn = new Transaction.frmPurchaseReturn();
                OpenFormInTabSafe(pReturn, "Purchase Return");
                e.Handled = true;
            }
            else if (e.Control && e.KeyCode == Keys.F7)
            {
                Transaction.frmSalesReturn sReturn = new Transaction.frmSalesReturn();
                OpenFormInTabSafe(sReturn, "Sales Return");
                e.Handled = true;
            }
            else if (e.Control && e.KeyCode == Keys.F9)
            {
                Accounts.FrmPayment payment = new Accounts.FrmPayment();
                OpenFormInTabSafe(payment, "Payment");
                e.Handled = true;
            }
            else if (e.Control && e.KeyCode == Keys.F11)
            {
                Accounts.FrmReceipt receipt = new Accounts.FrmReceipt();
                OpenFormInTabSafe(receipt, "Receipt");
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.F4 && !e.Alt)
            {
                // Exit / Close current tab
                CloseCurrentTab();
                e.Handled = true;
            }
        }


        /// Resets modifier key flags on key release
        /// </summary>
        private void Home_KeyUp(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.ControlKey) isCtrlPressed = false;
            if (e.KeyCode == Keys.F2) isF2Pressed = false;
            if (e.KeyCode == Keys.ShiftKey) isShiftPressed = false;
        }




        /// Current application theme color
        /// </summary>
        private Color currentThemeColor = Color.FromArgb(240, 248, 255);


        /// Applies the selected color to the entire application like IRS POS
        /// </summary>

        private bool IsHeaderControl(Control control)
        {
            if (control == null) return false;
            if (!string.IsNullOrEmpty(control.Name) && control.Name.IndexOf("header", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (control.Parent != null) return IsHeaderControl(control.Parent);
            return false;
        }

        private void ApplyThemeToControls(Control.ControlCollection controls, Color themeColor)
        {
            try
            {
                foreach (Control control in controls)
                {
                    if (IsHeaderControl(control))
                    {
                        if (control.HasChildren)
                        {
                            ApplyThemeToControls(control.Controls, themeColor);
                        }
                        continue;
                    }

                    bool isIrsBlue = (themeColor.R == 0 && themeColor.G == 174 && themeColor.B == 219);

                    // Apply theme based on control type (clean IRS POS palette: 90% light/white, 10% blue accents)
                    if (control is Panel panel && !panel.Name.Contains("color") && !panel.Name.Contains("language"))
                    {
                        panel.BackColor = isIrsBlue ? Color.FromArgb(247, 251, 255) : themeColor;
                    }
                    else if (control is Button button && !button.Name.StartsWith("color") && !button.Name.StartsWith("colorButton"))
                    {
                        if (button.Name.Equals("btnBackup", StringComparison.OrdinalIgnoreCase) || 
                            button.Name.Equals("btnRestore", StringComparison.OrdinalIgnoreCase))
                        {
                            if (control.HasChildren)
                            {
                                ApplyThemeToControls(control.Controls, themeColor);
                            }
                            continue;
                        }

                        if (isIrsBlue)
                        {
                            button.FlatStyle = FlatStyle.Flat;
                            button.FlatAppearance.BorderSize = 1;
                            button.FlatAppearance.BorderColor = Color.FromArgb(0, 140, 186);
                            button.BackColor = Color.FromArgb(0, 174, 219);
                            button.ForeColor = Color.White;
                            button.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
                        }
                        else
                        {
                            button.BackColor = Color.FromArgb(
                                Math.Min(255, themeColor.R + 20),
                                Math.Min(255, themeColor.G + 20),
                                Math.Min(255, themeColor.B + 20)
                            );
                        }
                    }
                    else if (control is TextBox || control is ComboBox)
                    {
                        control.BackColor = Color.White;
                        control.ForeColor = Color.FromArgb(45, 55, 72);
                        control.Font = new Font("Segoe UI", 10f, FontStyle.Regular);
                    }
                    else if (control is DataGridView grid)
                    {
                        grid.BackgroundColor = isIrsBlue ? Color.FromArgb(247, 251, 255) : themeColor;
                        grid.DefaultCellStyle.BackColor = Color.White;
                        grid.DefaultCellStyle.ForeColor = Color.FromArgb(45, 55, 72);
                    }
                    else if (control is Label || control is GroupBox)
                    {
                        control.BackColor = Color.Transparent;
                        if (isIrsBlue)
                        {
                            if (control.Name.Equals("lblledger", StringComparison.OrdinalIgnoreCase))
                            {
                                control.ForeColor = Color.FromArgb(0, 102, 204);
                                control.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
                            }
                            else
                            {
                                control.ForeColor = Color.FromArgb(45, 55, 72);
                                if (!control.Font.Bold)
                                {
                                    control.Font = new Font("Segoe UI", control.Font.Size > 12 ? control.Font.Size : 9.5f, control.Font.Style);
                                }
                            }
                        }
                        else
                        {
                            control.BackColor = Color.FromArgb(
                                Math.Min(255, themeColor.R + 5),
                                Math.Min(255, themeColor.G + 5),
                                Math.Min(255, themeColor.B + 5)
                            );
                        }
                    }

                    // Recursively apply to child controls
                    if (control.HasChildren)
                    {
                        ApplyThemeToControls(control.Controls, themeColor);
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error applying theme to controls: {ex.Message}");
            }
        }


        /// Applies theme to UltraPanel controls and their child controls
        /// </summary>
        /// <param name="ultraPanel">UltraPanel to theme</param>
        /// <param name="themeColor">Theme color to apply</param>
        private void ApplyThemeToUltraPanelControls(Infragistics.Win.Misc.UltraPanel ultraPanel, Color themeColor)
        {
            try
            {
                if (ultraPanel != null)
                {
                    // Apply theme to the UltraPanel itself
                    ultraPanel.Appearance.BackColor = themeColor;

                    // Apply theme to all controls in the UltraPanel's ClientArea
                    ApplyThemeToControls(ultraPanel.ClientArea.Controls, themeColor);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error applying theme to UltraPanel: {ex.Message}");
            }
        }


        /// Applies theme to all open MDI child forms (Sales, Purchase, etc.)
        /// </summary>
        /// <param name="themeColor">Theme color to apply</param>
        private void ApplyThemeToMDIChildren(Color themeColor)
        {
            try
            {
                foreach (Form childForm in this.MdiChildren)
                {
                    childForm.BackColor = Color.FromArgb(
                        Math.Min(255, themeColor.R + 5),
                        Math.Min(255, themeColor.G + 5),
                        Math.Min(255, themeColor.B + 5)
                    );

                    // Apply to all controls in the child form
                    ApplyThemeToControls(childForm.Controls, themeColor);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error applying theme to MDI children: {ex.Message}");
            }
        }


        /// Applies theme to all open tabbed forms (Sales, Purchase, etc.)
        /// </summary>
        /// <param name="themeColor">Theme color to apply</param>
        private void ApplyThemeToTabbedForms(Color themeColor)
        {
            try
            {
                System.Diagnostics.Debug.WriteLine($"Starting to theme {tabControlMain.Tabs.Count} tabbed forms...");

                // Apply to all forms in tabs
                foreach (Infragistics.Win.UltraWinTabControl.UltraTab tab in tabControlMain.Tabs)
                {
                    System.Diagnostics.Debug.WriteLine($"Processing tab: {tab.Text}");

                    if (tab.TabPage.Controls.Count > 0 && tab.TabPage.Controls[0] is Form)
                    {
                        Form tabbedForm = (Form)tab.TabPage.Controls[0];
                        System.Diagnostics.Debug.WriteLine($"Found form: {tabbedForm.GetType().Name}");

                        // Use the comprehensive form theming method
                        ApplyThemeToForm(tabbedForm, themeColor);
                    }
                    else
                    {
                        System.Diagnostics.Debug.WriteLine($"Tab {tab.Text} has no form or {tab.TabPage.Controls.Count} controls");
                    }

                    // Also apply theme to the tab page itself
                    tab.TabPage.BackColor = Color.FromArgb(
                        Math.Min(255, themeColor.R + 10),
                        Math.Min(255, themeColor.G + 10),
                        Math.Min(255, themeColor.B + 10)
                    );
                }

                // Apply theme to the tab control itself
                tabControlMain.BackColor = themeColor;

                System.Diagnostics.Debug.WriteLine($"Applied theme to {tabControlMain.Tabs.Count} tabbed forms");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error applying theme to tabbed forms: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Stack trace: {ex.StackTrace}");
            }
        }


        /// Applies comprehensive theming to any form, overriding hardcoded Designer colors
        /// </summary>
        /// <param name="form">Form to theme</param>
        /// <param name="themeColor">Theme color to apply</param>
        private void ApplyThemeToForm(Form form, Color themeColor)
        {
            try
            {
                System.Diagnostics.Debug.WriteLine($"=== THEMING FORM: {form.GetType().Name} ===");

                bool isIrsBlue = (themeColor.R == 0 && themeColor.G == 174 && themeColor.B == 219);

                // Apply theme color to the form background (soft #F4FAFF background like IRS POS)
                form.BackColor = isIrsBlue ? Color.FromArgb(244, 250, 255) : Color.FromArgb(
                    Math.Min(255, themeColor.R + 5),
                    Math.Min(255, themeColor.G + 5),
                    Math.Min(255, themeColor.B + 5)
                );
                System.Diagnostics.Debug.WriteLine($"Set form BackColor to: {form.BackColor.Name}");

                // Apply comprehensive theming to all controls
                ApplyThemeToControls(form.Controls, themeColor);

                // Special handling for specific form types
                ApplySpecialFormTheming(form, themeColor);

                // Force refresh to show changes immediately
                form.Refresh();

                System.Diagnostics.Debug.WriteLine($"=== COMPLETED THEMING: {form.GetType().Name} ===");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error theming form {form.GetType().Name}: {ex.Message}");
            }
        }


        /// Applies special theming for specific form types that need extra attention
        /// </summary>
        /// <param name="form">Form to apply special theming to</param>
        /// <param name="themeColor">Theme color to apply</param>
        private void ApplySpecialFormTheming(Form form, Color themeColor)
        {
            try
            {
                // Handle Infragistics UltraPanel controls (common in forms like frmBarcode)
                ApplyThemeToUltraPanels(form.Controls, themeColor);

                // Handle Infragistics UltraGrid controls
                ApplyThemeToUltraGrids(form.Controls, themeColor);

                // Handle Infragistics UltraButton controls
                ApplyThemeToUltraButtons(form.Controls, themeColor);

                // Handle Infragistics UltraLabel controls
                ApplyThemeToUltraLabels(form.Controls, themeColor);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in special form theming: {ex.Message}");
            }
        }


        /// Recursively applies theming to Infragistics UltraPanel controls
        /// </summary>
        private void ApplyThemeToUltraPanels(Control.ControlCollection controls, Color themeColor)
        {
            try
            {
                bool isIrsBlue = (themeColor.R == 0 && themeColor.G == 174 && themeColor.B == 219);
                Color panelBg = isIrsBlue ? Color.FromArgb(247, 251, 255) : themeColor;

                foreach (Control control in controls)
                {
                    // Handle UltraPanel controls
                    if (control.GetType().Name == "UltraPanel")
                    {
                        string pnlName = control.Name ?? "";

                        if (pnlName.Equals("ultraPanel9", StringComparison.OrdinalIgnoreCase))
                        {
                            if (isIrsBlue)
                            {
                                var appearanceProp = control.GetType().GetProperty("Appearance");
                                if (appearanceProp != null)
                                {
                                    var appearance = appearanceProp.GetValue(control);
                                    if (appearance != null)
                                    {
                                        appearance.GetType().GetProperty("BackColor")?.SetValue(appearance, Color.FromArgb(170, 50, 0));
                                        appearance.GetType().GetProperty("BackColor2")?.SetValue(appearance, Color.FromArgb(80, 10, 0));
                                        appearance.GetType().GetProperty("BackGradientStyle")?.SetValue(appearance, Infragistics.Win.GradientStyle.Vertical);
                                    }
                                }
                            }
                        }
                        else if (pnlName.Equals("ultraPanel7", StringComparison.OrdinalIgnoreCase))
                        {
                            // ultraPanel7 is the dark navy info widget (Total/Pymt/Change)
                            // Keep its original dark appearance for contrast - do not override.
                        }
                        else if (pnlName.Equals("gridFooterPanel", StringComparison.OrdinalIgnoreCase))
                        {
                            // gridFooterPanel is the thin splitter bar below the grid.
                            // For IRS Blue: keep it as light sky blue (matches the form background).
                            // For other themes: use the theme color.
                            Color footerColor = isIrsBlue ? Color.FromArgb(200, 228, 248) : themeColor;
                            control.BackColor = footerColor;
                            var appearanceProp = control.GetType().GetProperty("Appearance");
                            if (appearanceProp != null)
                            {
                                var appearance = appearanceProp.GetValue(control);
                                if (appearance != null)
                                {
                                    appearance.GetType().GetProperty("BackColor")?.SetValue(appearance, footerColor);
                                    appearance.GetType().GetProperty("BackColor2")?.SetValue(appearance, footerColor);
                                    appearance.GetType().GetProperty("BackGradientStyle")?.SetValue(appearance, Infragistics.Win.GradientStyle.None);
                                }
                            }
                        }
                        else
                        {
                            // Use reflection to set appearance properties
                            var appearanceProp = control.GetType().GetProperty("Appearance");
                            if (appearanceProp != null)
                            {
                                var appearance = appearanceProp.GetValue(control);
                                if (appearance != null)
                                {
                                    appearance.GetType().GetProperty("BackColor")?.SetValue(appearance, panelBg);
                                    // Clear any gradient so solid color shows
                                    if (isIrsBlue)
                                    {
                                        appearance.GetType().GetProperty("BackColor2")?.SetValue(appearance, panelBg);
                                        appearance.GetType().GetProperty("BackGradientStyle")?.SetValue(appearance, Infragistics.Win.GradientStyle.None);
                                    }
                                    System.Diagnostics.Debug.WriteLine($"Set UltraPanel appearance BackColor: {control.Name}");
                                }
                            }

                            // Also set regular BackColor as fallback
                            control.BackColor = panelBg;
                        }
                    }

                    // Recursively apply to child controls
                    if (control.HasChildren)
                    {
                        ApplyThemeToUltraPanels(control.Controls, themeColor);
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error theming UltraPanels: {ex.Message}");
            }
        }


        /// Recursively applies theming to Infragistics UltraGrid controls
        /// </summary>
        private void ApplyThemeToUltraGrids(Control.ControlCollection controls, Color themeColor)
        {
            try
            {
                bool isIrsBlue = (themeColor.R == 0 && themeColor.G == 174 && themeColor.B == 219);
                Color headerTop = isIrsBlue ? Color.FromArgb(0, 174, 219) : themeColor;
                Color headerBottom = isIrsBlue ? Color.FromArgb(0, 140, 186) : Color.FromArgb(Math.Max(0, themeColor.R - 20), Math.Max(0, themeColor.G - 20), Math.Max(0, themeColor.B - 20));

                foreach (Control control in controls)
                {
                    // Handle UltraGrid controls
                    if (control.GetType().Name == "UltraGrid")
                    {
                        // Theme the grid background
                        control.BackColor = isIrsBlue ? Color.FromArgb(247, 251, 255) : Color.FromArgb(
                            Math.Min(255, themeColor.R + 20),
                            Math.Min(255, themeColor.G + 20),
                            Math.Min(255, themeColor.B + 20)
                        );

                        // Use reflection to theme grid appearance properties
                        try
                        {
                            var displayLayoutProp = control.GetType().GetProperty("DisplayLayout");
                            if (displayLayoutProp != null)
                            {
                                var displayLayout = displayLayoutProp.GetValue(control);
                                if (displayLayout != null)
                                {
                                    // Theme header appearance
                                    var overrideProp = displayLayout.GetType().GetProperty("Override");
                                    if (overrideProp != null)
                                    {
                                        var overrideObj = overrideProp.GetValue(displayLayout);
                                        if (overrideObj != null)
                                        {
                                            var headerStyleProp = overrideObj.GetType().GetProperty("HeaderStyle");
                                            if (headerStyleProp != null)
                                            {
                                                headerStyleProp.SetValue(overrideObj, Infragistics.Win.HeaderStyle.WindowsXPCommand);
                                            }

                                            var headerAppearanceProp = overrideObj.GetType().GetProperty("HeaderAppearance");
                                            if (headerAppearanceProp != null)
                                            {
                                                var headerAppearance = headerAppearanceProp.GetValue(overrideObj);
                                                if (headerAppearance != null)
                                                {
                                                    headerAppearance.GetType().GetProperty("BackColor")?.SetValue(headerAppearance, headerTop);
                                                    headerAppearance.GetType().GetProperty("BackColor2")?.SetValue(headerAppearance, headerBottom);
                                                    headerAppearance.GetType().GetProperty("BackGradientStyle")?.SetValue(headerAppearance, Infragistics.Win.GradientStyle.Vertical);
                                                    headerAppearance.GetType().GetProperty("ForeColor")?.SetValue(headerAppearance, Color.White);
                                                    headerAppearance.GetType().GetProperty("ThemedElementAlpha")?.SetValue(headerAppearance, Infragistics.Win.Alpha.Transparent);
                                                    System.Diagnostics.Debug.WriteLine($"Set UltraGrid header BackColor: {control.Name}");
                                                }
                                            }

                                            if (isIrsBlue)
                                            {
                                                var rowAltProp = overrideObj.GetType().GetProperty("RowAlternateAppearance");
                                                if (rowAltProp != null)
                                                {
                                                    var rowAlt = rowAltProp.GetValue(overrideObj);
                                                    rowAlt?.GetType().GetProperty("BackColor")?.SetValue(rowAlt, Color.FromArgb(242, 248, 255));
                                                }

                                                var activeRowProp = overrideObj.GetType().GetProperty("ActiveRowAppearance");
                                                if (activeRowProp != null)
                                                {
                                                    var activeRow = activeRowProp.GetValue(overrideObj);
                                                    activeRow?.GetType().GetProperty("BackColor")?.SetValue(activeRow, Color.FromArgb(190, 225, 255));
                                                    activeRow?.GetType().GetProperty("ForeColor")?.SetValue(activeRow, Color.Black);
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                        catch (Exception gridEx)
                        {
                            System.Diagnostics.Debug.WriteLine($"Error theming UltraGrid details: {gridEx.Message}");
                        }
                    }

                    // Recursively apply to child controls
                    if (control.HasChildren)
                    {
                        ApplyThemeToUltraGrids(control.Controls, themeColor);
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error theming UltraGrids: {ex.Message}");
            }
        }


        /// Recursively applies theming to Infragistics UltraButton controls (preserve functional colors)
        /// </summary>
        private void ApplyThemeToUltraButtons(Control.ControlCollection controls, Color themeColor)
        {
            try
            {
                foreach (Control control in controls)
                {
                    // Handle UltraButton controls
                    if (control.GetType().Name == "UltraButton")
                    {
                        string buttonName = control.Name?.ToLower() ?? "";
                        bool isIrsBlue = (themeColor.R == 0 && themeColor.G == 174 && themeColor.B == 219);

                        // For IRS Blue: theme ALL buttons with cyan-blue except special delete/cancel/verify
                        // For other themes: only skip destructive-action buttons
                        bool skipButton = buttonName.Contains("delete") || buttonName.Contains("cancel") ||
                                          buttonName.Contains("verify") || buttonName.Contains("closing");

                        if (!skipButton)
                        {
                            var appearanceProp = control.GetType().GetProperty("Appearance");
                            if (appearanceProp != null)
                            {
                                var appearance = appearanceProp.GetValue(control);
                                if (appearance != null)
                                {
                                    if (isIrsBlue)
                                    {
                                        appearance.GetType().GetProperty("BackColor")?.SetValue(appearance, Color.FromArgb(0, 174, 219));
                                        appearance.GetType().GetProperty("BackColor2")?.SetValue(appearance, Color.FromArgb(0, 140, 186));
                                        appearance.GetType().GetProperty("BackGradientStyle")?.SetValue(appearance, Infragistics.Win.GradientStyle.Vertical);
                                        appearance.GetType().GetProperty("ForeColor")?.SetValue(appearance, Color.White);
                                        appearance.GetType().GetProperty("FontData")?.GetType()
                                            .GetProperty("Bold")?.SetValue(appearance.GetType().GetProperty("FontData")?.GetValue(appearance), Infragistics.Win.DefaultableBoolean.True);
                                        System.Diagnostics.Debug.WriteLine($"Set UltraButton IRS Blue: {control.Name}");
                                    }
                                    else
                                    {
                                        if (!buttonName.Contains("print") && !buttonName.Contains("save") && !buttonName.Contains("close"))
                                        {
                                            var backColorProp = appearance.GetType().GetProperty("BackColor");
                                            if (backColorProp != null)
                                            {
                                                backColorProp.SetValue(appearance, Color.FromArgb(
                                                    Math.Min(255, themeColor.R + 30),
                                                    Math.Min(255, themeColor.G + 30),
                                                    Math.Min(255, themeColor.B + 30)
                                                ));
                                                System.Diagnostics.Debug.WriteLine($"Set UltraButton appearance BackColor: {control.Name}");
                                            }
                                        }
                                    }
                                }
                            }

                            // Also set control.BackColor for buttons that respond to it
                            if (isIrsBlue)
                            {
                                control.BackColor = Color.FromArgb(0, 174, 219);
                                control.ForeColor = Color.White;
                            }
                        }
                    }

                    // Recursively apply to child controls
                    if (control.HasChildren)
                    {
                        ApplyThemeToUltraButtons(control.Controls, themeColor);
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error theming UltraButtons: {ex.Message}");
            }
        }


        /// Recursively applies theming to Infragistics UltraLabel controls
        /// </summary>
        private void ApplyThemeToUltraLabels(Control.ControlCollection controls, Color themeColor)
        {
            try
            {
                foreach (Control control in controls)
                {
                    // Handle UltraLabel controls
                    if (control.GetType().Name == "UltraLabel")
                    {
                        bool isIrsBlue = (themeColor.R == 0 && themeColor.G == 174 && themeColor.B == 219);
                        string labelName = control.Name?.ToLower() ?? "";

                        if (isIrsBlue)
                        {
                            if (labelName.Equals("txtnettotal", StringComparison.OrdinalIgnoreCase))
                            {
                                // Net total digital display - white text on dark orange background
                                var appearanceProp = control.GetType().GetProperty("Appearance");
                                if (appearanceProp != null)
                                {
                                    var appearance = appearanceProp.GetValue(control);
                                    appearance?.GetType().GetProperty("ForeColor")?.SetValue(appearance, Color.FromArgb(255, 230, 100));
                                }
                                control.ForeColor = Color.FromArgb(255, 230, 100);
                            }
                            else
                            {
                                // Standard labels - transparent background, dark text
                                var appearanceProp = control.GetType().GetProperty("Appearance");
                                if (appearanceProp != null)
                                {
                                    var appearance = appearanceProp.GetValue(control);
                                    if (appearance != null)
                                    {
                                        appearance.GetType().GetProperty("BackColor")?.SetValue(appearance, Color.Transparent);
                                        appearance.GetType().GetProperty("ForeColor")?.SetValue(appearance, Color.FromArgb(20, 30, 50));
                                    }
                                }
                                control.BackColor = Color.Transparent;
                                control.ForeColor = Color.FromArgb(20, 30, 50);
                            }
                        }
                        else
                        {
                            // Only theme background labels, not text labels
                            if (control.BackColor != Color.Transparent)
                            {
                                control.BackColor = Color.FromArgb(
                                    Math.Min(255, themeColor.R + 10),
                                    Math.Min(255, themeColor.G + 10),
                                    Math.Min(255, themeColor.B + 10)
                                );
                                System.Diagnostics.Debug.WriteLine($"Set UltraLabel BackColor: {control.Name}");
                            }
                        }
                    }

                    // Recursively apply to child controls
                    if (control.HasChildren)
                    {
                        ApplyThemeToUltraLabels(control.Controls, themeColor);
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error theming UltraLabels: {ex.Message}");
            }
        }


        /// Applies the selected language
        /// </summary>
        private void ApplyLanguage(string language)
        {
            try
            {
                // Here you would implement language switching logic
                System.Diagnostics.Debug.WriteLine($"Language changed to: {language}");
                MessageBox.Show($"Language changed to: {language}", "Language Changed", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error applying language: {ex.Message}");
            }
        }

        private string GetFavoritesFilePath()
        {
            return System.IO.Path.Combine(Application.StartupPath, "favorites.txt");
        }

        private void LoadFavorites()
        {
            try
            {
                string path = GetFavoritesFilePath();
                if (System.IO.File.Exists(path))
                {
                    var lines = System.IO.File.ReadAllLines(path);
                    var group = ultraExplorerBarSideMenu.Groups["MyFavouriteMenu"];
                    if (group != null)
                    {
                        foreach (var line in lines)
                        {
                            var parts = line.Split('|');
                            if (parts.Length == 2)
                            {
                                string toolKey = parts[0];
                                string caption = parts[1];

                                // Prevent duplicates
                                if (!group.Items.Exists(toolKey))
                                {
                                    var newItem = new Infragistics.Win.UltraWinExplorerBar.UltraExplorerBarItem();
                                    newItem.Key = toolKey;
                                    newItem.Text = caption;
                                    group.Items.Add(newItem);
                                    StyleFavouriteItem(newItem);
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to load favorites: {ex.Message}");
            }
        }


        /// Rewrites the favourites file from the current items in the group (persists removals)
        /// </summary>
        private void SaveAllFavorites()
        {
            try
            {
                var group = ultraExplorerBarSideMenu.Groups["MyFavouriteMenu"];
                if (group != null)
                {
                    var lines = new System.Collections.Generic.List<string>();
                    foreach (Infragistics.Win.UltraWinExplorerBar.UltraExplorerBarItem item in group.Items)
                    {
                        if (item.Key != "AddToFavourite")
                        {
                            lines.Add($"{item.Key}|{item.Text}");
                        }
                    }
                    System.IO.File.WriteAllLines(GetFavoritesFilePath(), lines);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to save favorites: {ex.Message}");
            }
        }

        private void ultraExplorerBarSideMenu_ItemClick(object sender, Infragistics.Win.UltraWinExplorerBar.ItemEventArgs e)
        {
            try
            {
                if (e.Item != null && (e.Item.Group?.Key == "MyLanguage" || (e.Item.Key != null && e.Item.Key.StartsWith("LANG_"))))
                {
                    string langCode = e.Item.Tag as string;
                    if (string.IsNullOrEmpty(langCode) && e.Item.Key != null && e.Item.Key.StartsWith("LANG_"))
                    {
                        langCode = e.Item.Key.Substring("LANG_".Length);
                    }

                    if (!string.IsNullOrEmpty(langCode))
                    {
                        bool success = LanguageManager.SetLanguage(langCode);
                        if (success)
                        {
                            LanguageManager.ApplyLanguageToApplication();
                            PopulateLanguageGroup();
                        }
                    }
                    return;
                }

                if (e.Item.Key == "AddToFavourite")
                {
                    if (tabControlMain.SelectedTab != null)
                    {
                        string activeTabText = tabControlMain.SelectedTab.Text;
                        // Read the tool key stored in the Tab's Tag property
                        string matchedToolKey = tabControlMain.SelectedTab.Tag as string;

                        if (string.IsNullOrEmpty(matchedToolKey))
                        {
                            // Smart fallback: determine tool key from active form type or tab title
                            Form activeForm = GetActiveTabForm();
                            string formTypeName = activeForm?.GetType().Name;
                            string tabTextClean = activeTabText.Split('(')[0].Trim();

                            if (formTypeName == "frmSalesInvoice" || tabTextClean == "Sales Invoice" || tabTextClean == "Sales") matchedToolKey = "Sales";
                            else if (formTypeName == "frmItemMasterNew" || formTypeName == "FrmItemMaster" || tabTextClean == "Item Master") matchedToolKey = "ItemMaster";
                            else if (formTypeName == "frmPos" || tabTextClean == "POS") matchedToolKey = "Pos";
                            else if (formTypeName == "FrmCustomer" || tabTextClean == "Customer") matchedToolKey = "Customer";
                            else if (formTypeName == "FrmVendor" || tabTextClean == "Vendor") matchedToolKey = "frmvendor";
                            else if (formTypeName == "FrmPurchase" && tabTextClean == "Goods Received") matchedToolKey = "Goods Received";
                            else if (formTypeName == "frmPurchaseOrder" || tabTextClean == "Purchase Order") matchedToolKey = "Purchase Order";
                            else if (formTypeName == "frmPurchaseReturn" || tabTextClean == "Purchase Return") matchedToolKey = "Purchase R/n";
                            else if (formTypeName == "frmSalesReturn" || tabTextClean == "Sales Return") matchedToolKey = "Sales Return";
                            else if (formTypeName == "FrmGeneralPayment" || tabTextClean == "General Payment" || tabTextClean == "Accounts Payment") matchedToolKey = "GeneralPayment";
                            else if (formTypeName == "FrmGeneralReceipt" || tabTextClean == "General Receipt" || tabTextClean == "Accounts Receipt") matchedToolKey = "GeneralReceipt";
                            else if (formTypeName == "FrmReceipt" || tabTextClean == "Receipt") matchedToolKey = "Receipt";
                            else if (formTypeName == "FrmPayment" || tabTextClean == "Payment") matchedToolKey = "Payment";
                            else if (formTypeName == "FrmContra" || tabTextClean == "Contra") matchedToolKey = "Contra";
                            else if (formTypeName == "FrmJournal" || tabTextClean == "Journal") matchedToolKey = "Journal";
                            else if (formTypeName == "FrmManualPartyBalance" || tabTextClean == "Manual Party Balance") matchedToolKey = "ManualPartyBalance";
                            else if (formTypeName == "FrmExcelImport" || tabTextClean == "Excel Import/Export") matchedToolKey = "ExcelImport";
                            else if (formTypeName == "frmOpeningStock" || tabTextClean == "OpeningStock" || tabTextClean == "Opening Stock") matchedToolKey = "OpeningStock";
                            else if (formTypeName == "frmClosing" || tabTextClean == "Closing") matchedToolKey = "BtnClosing";
                            else if (formTypeName == "frmBarcode" || tabTextClean == "Print Barcode") matchedToolKey = "Print Barcode";
                            else if (formTypeName == "FrmPlu" || tabTextClean == "PLU Weighing") matchedToolKey = "PLU Weighing";
                            else if (formTypeName == "frmCompany" || tabTextClean == "Company") matchedToolKey = "Company";
                            else if (formTypeName == "FrmBranch" || tabTextClean == "Branch") matchedToolKey = "Branch";
                            else if (formTypeName == "FrmCategory" || tabTextClean == "Category") matchedToolKey = "Category";
                            else if (formTypeName == "FrmGroup" || tabTextClean == "Group") matchedToolKey = "Group";
                            else if (formTypeName == "FrmUsers" || tabTextClean == "Users") matchedToolKey = "Users";
                            else if (formTypeName == "FrmRolePermissions" || tabTextClean == "Roles") matchedToolKey = "Roles";
                            else if (formTypeName == "FrmTaxManagement" || tabTextClean == "TaxManagement") matchedToolKey = "TaxManagement";
                            else if (formTypeName == "FrmCurrency" || tabTextClean == "Currency") matchedToolKey = "Currency";
                            else if (formTypeName == "FrmStockAdjustment" || tabTextClean == "Stock Adjustment") matchedToolKey = "stockadjustment";
                            else if (formTypeName == "FrmStockTransfer" || tabTextClean == "Stock Transfer") matchedToolKey = "stocktransfer";
                            else if (formTypeName == "FrmTradingPLAccount" || tabTextClean == "Trading Account") matchedToolKey = "TradingPLAccount";
                            else if (formTypeName == "FrmProfitLossAccount" || tabTextClean == "Profit & Loss Account") matchedToolKey = "ProfitLossAccount";
                            else if (formTypeName == "FrmBalanceSheet" || tabTextClean == "Balance Sheet") matchedToolKey = "BalanceSheet";
                            else if (formTypeName == "FrmTrialBalance" || tabTextClean == "Trial Balance") matchedToolKey = "TrialBalance";
                            else if (formTypeName == "FrmCashBankBook" || tabTextClean == "Cash & Bank Book") matchedToolKey = "CashBankBook";
                            else if (formTypeName == nameof(Reports.FinancialReports.datewisecashinhandreport)) matchedToolKey = "DatewiseCashInHandReport";
                            else if (formTypeName == "FrmGeneralLedger" || tabTextClean == "General Ledger Statement" || tabTextClean == "General Ledger") matchedToolKey = "GeneralLedger";
                            else if (formTypeName == "FrmDailyFinancialMovement" || tabTextClean == "Daily Financial Movement") matchedToolKey = "DailyFinancialMovement";
                            else if (formTypeName == "FrmDayBook" || tabTextClean == "Day Book") matchedToolKey = "DayBook";
                            else if (formTypeName == "frmAllTransactionsReport" || tabTextClean == "All Transactions Summary") matchedToolKey = "AllTransactionsReport";
                            else if (formTypeName == "FrmBankReconciliation" || tabTextClean == "Bank Reconciliation") matchedToolKey = "BankReconciliation";
                            else if (formTypeName == "FrmBankStatementReport" || tabTextClean == "Bank Statement") matchedToolKey = "BankStatementReport";
                            else if (formTypeName == "FrmDebitNote" || tabTextClean == "DebitNote") matchedToolKey = "DebitNote";
                            else if (formTypeName == "FrmCreditNote" || tabTextClean == "CreditNote") matchedToolKey = "CreditNote";
                            else if (formTypeName == "FrmSalesHoldReport" || tabTextClean == "Sales Hold Report") matchedToolKey = "SalesHoldReport";
                        }

                        if (string.IsNullOrEmpty(matchedToolKey))
                        {
                            MessageBox.Show("Could not determine the toolbar action for this form.");
                            return;
                        }

                        var group = ultraExplorerBarSideMenu.Groups["MyFavouriteMenu"];
                        if (group != null)
                        {
                            if (!group.Items.Exists(matchedToolKey))
                            {
                                var newItem = new Infragistics.Win.UltraWinExplorerBar.UltraExplorerBarItem();
                                newItem.Key = matchedToolKey;
                                newItem.Text = activeTabText;
                                group.Items.Add(newItem);
                                StyleFavouriteItem(newItem);

                                // Save to file
                                SaveAllFavorites();
                            }
                        }
                    }
                    else
                    {
                        MessageBox.Show("Please open a form first to add it to favorites.");
                    }
                }
                else
                {
                    // It's a favorite item click — always open a new instance
                    string keyToExecute = e.Item.Key;
                    if (!ultraToolbarsManager1.Tools.Exists(keyToExecute))
                    {
                        if (keyToExecute == "Vendor" && ultraToolbarsManager1.Tools.Exists("frmvendor"))
                            keyToExecute = "frmvendor";
                        else if (keyToExecute == "frmvendor" && ultraToolbarsManager1.Tools.Exists("Vendor"))
                            keyToExecute = "Vendor";
                        else if (keyToExecute == "Sales Invoice" && ultraToolbarsManager1.Tools.Exists("Sales"))
                            keyToExecute = "Sales";
                        else if (keyToExecute == "Opening Stock" && ultraToolbarsManager1.Tools.Exists("OpeningStock"))
                            keyToExecute = "OpeningStock";
                        else if (keyToExecute == "Change Item No" && ultraToolbarsManager1.Tools.Exists("Change Item No"))
                            keyToExecute = "Change Item No";
                    }

                    if (!SessionContext.IsAdmin &&
                        !SessionContext.CanView(keyToExecute == "SalesReturn" ? "salesreturnreport" : (keyToExecute == "PurchaseReturn" ? "purchasereturnreport" : keyToExecute)) &&
                        !SessionContext.CanView(e.Item.Key) &&
                        !SessionContext.CanView(e.Item.Text))
                    {
                        MessageBox.Show($"Access Denied: You do not have permission to access '{e.Item.Text}'.",
                            "Access Denied", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    if (ultraToolbarsManager1.Tools.Exists(keyToExecute))
                    {
                        _openingFromFavourite = true;
                        try
                        {
                            var tool = ultraToolbarsManager1.Tools[keyToExecute];
                            var eventArgs = new Infragistics.Win.UltraWinToolbars.ToolClickEventArgs(tool, null);
                            ultraToolbarsManager1_ToolClick_1(this, eventArgs);
                        }
                        finally
                        {
                            _openingFromFavourite = false;
                        }
                    }
                    else
                    {
                        MessageBox.Show($"Could not find the action for this favorite item: {e.Item.Text}");
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error in favorites: {ex.Message}");
            }
        }

        private void ultraExplorerBarSideMenu_ContextMenuInitializing(object sender, Infragistics.Win.UltraWinExplorerBar.CancelableContextMenuInitializingEventArgs e)
        {
            try
            {
                // Only modify context menu for items, not groups
                if (e.Item != null)
                {
                    // "Add To Favourite" cannot be renamed or removed
                    if (e.Item.Key == "AddToFavourite")
                    {
                        e.Cancel = true;
                        return;
                    }

                    // Cancel the default context menu entirely
                    e.Cancel = true;

                    // Build our own simple context menu with just "Remove"
                    var customMenu = new System.Windows.Forms.ContextMenuStrip();
                    var removeMenuItem = new System.Windows.Forms.ToolStripMenuItem("Remove");
                    var itemToRemove = e.Item;
                    removeMenuItem.Click += (s2, e2) =>
                    {
                        var group = itemToRemove.Group;
                        if (group != null)
                        {
                            group.Items.Remove(itemToRemove);
                            SaveAllFavorites();
                        }
                    };
                    customMenu.Items.Add(removeMenuItem);
                    customMenu.Show(ultraExplorerBarSideMenu, ultraExplorerBarSideMenu.PointToClient(System.Windows.Forms.Cursor.Position));
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error initializing context menu: {ex.Message}");
            }
        }


        /// Populates the MyScreenColour group with a grid of clickable color square blocks
        /// </summary>
        private void PopulateColorPalette()
        {
            try
            {
                var screenGroup = ultraExplorerBarSideMenu.Groups["MyScreenColour"];
                if (screenGroup == null) return;

                // Define the preset colors
                // Each entry: { baseColor, highlightColor (top), shadowColor (bottom), label }
                var presets = new[]
                {
                    new { Base = Color.FromArgb(0, 174, 219),   Hi = Color.FromArgb(100, 220, 255), Lo = Color.FromArgb(0, 140, 186),   Label = "IRS Blue" },
                    new { Base = Color.FromArgb(0, 200, 220),   Hi = Color.FromArgb(120, 240, 255), Lo = Color.FromArgb(0, 140, 160),   Label = "Cyan" },
                    new { Base = Color.FromArgb(170, 200, 235), Hi = Color.FromArgb(220, 235, 255), Lo = Color.FromArgb(120, 155, 195), Label = "Pearl Blue" },
                    new { Base = Color.FromArgb(240, 230, 210), Hi = Color.FromArgb(255, 250, 240), Lo = Color.FromArgb(200, 185, 160), Label = "Pearl Cream" },
                    new { Base = Color.FromArgb(160, 160, 165), Hi = Color.FromArgb(210, 210, 215), Lo = Color.FromArgb(110, 110, 115), Label = "Grey" },
                    new { Base = Color.FromArgb(30, 30, 35),    Hi = Color.FromArgb(80, 80, 90),    Lo = Color.FromArgb(5, 5, 10),      Label = "Black" }
                };

                int blockSize = 36;
                int spacing = 4;

                // Create a container panel for the color blocks
                FlowLayoutPanel colorPanel = new FlowLayoutPanel();
                colorPanel.FlowDirection = FlowDirection.LeftToRight;
                colorPanel.WrapContents = true;
                colorPanel.AutoSize = false;
                colorPanel.Width = (blockSize + spacing + 2) * presets.Length + spacing + 8;
                colorPanel.Height = blockSize + spacing * 2 + 20; // extra height for label
                colorPanel.Padding = new Padding(4);
                colorPanel.BackColor = Color.FromArgb(215, 236, 255);
                colorPanel.Name = "colorPalettePanel";

                foreach (var preset in presets)
                {
                    // Outer wrapper to hold the metallic block + label
                    Panel wrapper = new Panel();
                    wrapper.Size = new Size(blockSize + 2, blockSize + 16);
                    wrapper.Margin = new Padding(spacing / 2 + 1);
                    wrapper.BackColor = Color.Transparent;

                    // The metallic color block (owner-drawn for gradient)
                    Panel block = new Panel();
                    block.Size = new Size(blockSize, blockSize);
                    block.Location = new Point(1, 0);
                    block.Cursor = Cursors.Hand;
                    block.Tag = preset.Base;
                    block.Name = $"colorBlock_{preset.Label.Replace(" ", "")}";

                    // Owner-draw metallic gradient
                    Color hi = preset.Hi;
                    Color lo = preset.Lo;
                    block.Paint += (s, pev) =>
                    {
                        Panel p = (Panel)s;
                        using (var brush = new System.Drawing.Drawing2D.LinearGradientBrush(
                            p.ClientRectangle, hi, lo, System.Drawing.Drawing2D.LinearGradientMode.Vertical))
                        {
                            pev.Graphics.FillRectangle(brush, p.ClientRectangle);
                        }
                        // Draw a subtle highlight line at the top for metallic shine
                        using (var pen = new Pen(Color.FromArgb(80, 255, 255, 255), 1))
                        {
                            pev.Graphics.DrawLine(pen, 1, 1, p.Width - 2, 1);
                        }
                        // Draw border
                        using (var pen = new Pen(Color.FromArgb(100, 0, 0, 0), 1))
                        {
                            pev.Graphics.DrawRectangle(pen, 0, 0, p.Width - 1, p.Height - 1);
                        }
                    };

                    // Apply theme on click
                    Color baseColor = preset.Base;
                    block.Click += (s, ev) =>
                    {
                        currentThemeColor = baseColor;

                        // Apply to the Home form itself
                        this.BackColor = Color.FromArgb(
                            Math.Min(255, baseColor.R + 5),
                            Math.Min(255, baseColor.G + 5),
                            Math.Min(255, baseColor.B + 5)
                        );

                        // Apply to all open tabbed forms
                        ApplyThemeToTabbedForms(baseColor);

                        System.Diagnostics.Debug.WriteLine($"Theme color changed to: {preset.Label}");
                    };

                    // Hover effect
                    block.MouseEnter += (s, ev) => { ((Panel)s).Invalidate(); };
                    block.MouseLeave += (s, ev) => { ((Panel)s).Invalidate(); };

                    // Label below the block
                    Label lbl = new Label();
                    lbl.Text = preset.Label;
                    lbl.Font = new Font("Segoe UI", 6.5f, FontStyle.Regular);
                    lbl.ForeColor = Color.FromArgb(60, 60, 60);
                    lbl.BackColor = Color.Transparent;
                    lbl.TextAlign = ContentAlignment.TopCenter;
                    lbl.Size = new Size(blockSize + 2, 14);
                    lbl.Location = new Point(0, blockSize + 1);

                    wrapper.Controls.Add(block);
                    wrapper.Controls.Add(lbl);
                    colorPanel.Controls.Add(wrapper);
                }

                // Add the color panel as an embedded control in the MyScreenColour group
                // Use an UltraExplorerBarContainerControl to host the FlowLayoutPanel
                screenGroup.Settings.Style = Infragistics.Win.UltraWinExplorerBar.GroupStyle.ControlContainer;

                // Find or create the container control
                string containerKey = "MyScreenColourContainer";
                Infragistics.Win.UltraWinExplorerBar.UltraExplorerBarContainerControl container = null;

                // Check if container exists
                foreach (Control ctrl in this.Controls)
                {
                    if (ctrl is Infragistics.Win.UltraWinExplorerBar.UltraExplorerBarContainerControl existingContainer
                        && existingContainer.Name == "MyScreenColourContainer")
                    {
                        container = existingContainer;
                        break;
                    }
                }

                if (container == null)
                {
                    container = new Infragistics.Win.UltraWinExplorerBar.UltraExplorerBarContainerControl();
                    container.Name = containerKey;
                    this.Controls.Add(container);
                }

                screenGroup.Container = container;
                container.Controls.Clear();
                container.Controls.Add(colorPanel);
                container.Height = colorPanel.Height + 8;

                System.Diagnostics.Debug.WriteLine("Color palette populated successfully");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error populating color palette: {ex.Message}");
            }
        }

        private void StyleFavouriteItem(Infragistics.Win.UltraWinExplorerBar.UltraExplorerBarItem item)
        {
            try
            {
                item.Settings.ReserveImageSpace = Infragistics.Win.DefaultableBoolean.False;
                item.Settings.UseDefaultImage = Infragistics.Win.DefaultableBoolean.False;

                // ===== BUTTON STYLE =====
                item.Settings.Style = Infragistics.Win.UltraWinExplorerBar.ItemStyle.Button;
                item.Settings.MaxLines = 2;

                // ===== HEIGHT TO MATCH IRS POS =====
                item.Settings.Height = 28;

                // ===== REMOVE THEMED ELEMENT =====
                item.Settings.AppearancesSmall.Appearance.ThemedElementAlpha =
                    Infragistics.Win.Alpha.Transparent;
                item.Settings.AppearancesSmall.HotTrackAppearance.ThemedElementAlpha =
                    Infragistics.Win.Alpha.Transparent;
                item.Settings.AppearancesSmall.ActiveAppearance.ThemedElementAlpha =
                    Infragistics.Win.Alpha.Transparent;

                // ===== BLUE GRADIENT BACKGROUND =====
                item.Settings.AppearancesSmall.Appearance.BackColor = SidebarTheme.AccentPrimary;
                item.Settings.AppearancesSmall.Appearance.BackColor2 = SidebarTheme.AccentDark;
                item.Settings.AppearancesSmall.Appearance.BackGradientStyle =
                    Infragistics.Win.GradientStyle.Vertical;

                // ===== REMOVE HARD BORDER =====
                item.Settings.AppearancesSmall.Appearance.BorderAlpha =
                    Infragistics.Win.Alpha.Transparent;

                // ===== FONT STYLING =====
                item.Settings.AppearancesSmall.Appearance.FontData.Bold =
                    Infragistics.Win.DefaultableBoolean.True;
                item.Settings.AppearancesSmall.Appearance.FontData.SizeInPoints = 8.5f;
                item.Settings.AppearancesSmall.Appearance.FontData.Name = SidebarTheme.FontFamily;

                // ===== CENTER TEXT =====
                item.Settings.AppearancesSmall.Appearance.TextHAlignAsString = "Center";
                item.Settings.AppearancesSmall.Appearance.TextVAlignAsString = "Middle";

                // ===== HOVER APPEARANCE =====
                item.Settings.AppearancesSmall.HotTrackAppearance.BackColor =
                    Color.FromArgb(50, 170, 250);
                item.Settings.AppearancesSmall.HotTrackAppearance.BackColor2 =
                    SidebarTheme.AccentDark;
                item.Settings.AppearancesSmall.HotTrackAppearance.BackGradientStyle =
                    Infragistics.Win.GradientStyle.Vertical;
                item.Settings.AppearancesSmall.HotTrackAppearance.BorderAlpha =
                    Infragistics.Win.Alpha.Transparent;
                item.Settings.AppearancesSmall.HotTrackAppearance.FontData.Bold =
                    Infragistics.Win.DefaultableBoolean.True;
                item.Settings.AppearancesSmall.HotTrackAppearance.FontData.SizeInPoints = 8.5f;
                item.Settings.AppearancesSmall.HotTrackAppearance.FontData.Name = SidebarTheme.FontFamily;

                // ===== ADD TO FAVOURITE vs REGULAR ITEMS =====
                if (item.Key == "AddToFavourite")
                {
                    // Blue background, RED text (IRS POS style)
                    item.Settings.AppearancesSmall.Appearance.ForeColor = Color.Red;
                    item.Settings.AppearancesSmall.HotTrackAppearance.ForeColor = Color.Red;
                }
                else
                {
                    // Blue background, WHITE text (IRS POS style)
                    item.Settings.AppearancesSmall.Appearance.ForeColor = Color.White;
                    item.Settings.AppearancesSmall.HotTrackAppearance.ForeColor = Color.White;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error styling favourite item: {ex.Message}");
            }
        }

        private void PopulateLanguageGroup()
        {
            try
            {
                var langGroup = ultraExplorerBarSideMenu.Groups["MyLanguage"];
                if (langGroup == null) return;

                langGroup.Items.Clear();
                var availableLanguages = LanguageManager.GetAvailableLanguages();
                string currentLangCode = LanguageManager.CurrentLanguageCode;

                foreach (var lang in availableLanguages)
                {
                    string itemKey = "LANG_" + lang.Code;
                    bool isActive = string.Equals(lang.Code, currentLangCode, StringComparison.OrdinalIgnoreCase);

                    string display = $"{lang.FlagSymbol}  {lang.Name}";
                    if (isActive)
                    {
                        display += "  ✓";
                    }

                    var item = new Infragistics.Win.UltraWinExplorerBar.UltraExplorerBarItem(itemKey);
                    item.Text = display;
                    item.Tag = lang.Code;

                    StyleLanguageItem(item, isActive);

                    langGroup.Items.Add(item);
                }

                langGroup.Settings.AppearancesSmall.ItemAreaAppearance.BackColor = Color.FromArgb(215, 236, 255);
                langGroup.Settings.ItemAreaInnerMargins.Left = 8;
                langGroup.Settings.ItemAreaInnerMargins.Right = 8;
                langGroup.Settings.ItemAreaInnerMargins.Top = 3;
                langGroup.Settings.ItemAreaInnerMargins.Bottom = 3;

                ultraExplorerBarSideMenu.Refresh();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error populating language group in sidebar: {ex.Message}");
            }
        }

        private void StyleLanguageItem(Infragistics.Win.UltraWinExplorerBar.UltraExplorerBarItem item, bool isActive)
        {
            if (item == null) return;

            try
            {
                item.Settings.ReserveImageSpace = Infragistics.Win.DefaultableBoolean.False;
                item.Settings.UseDefaultImage = Infragistics.Win.DefaultableBoolean.False;

                item.Settings.Style = Infragistics.Win.UltraWinExplorerBar.ItemStyle.Button;
                item.Settings.Height = 32;

                item.Settings.AppearancesSmall.Appearance.ThemedElementAlpha = Infragistics.Win.Alpha.Transparent;
                item.Settings.AppearancesSmall.HotTrackAppearance.ThemedElementAlpha = Infragistics.Win.Alpha.Transparent;
                item.Settings.AppearancesSmall.ActiveAppearance.ThemedElementAlpha = Infragistics.Win.Alpha.Transparent;

                if (isActive)
                {
                    item.Settings.AppearancesSmall.Appearance.BackColor = Color.FromArgb(42, 121, 232);
                    item.Settings.AppearancesSmall.Appearance.BackColor2 = Color.FromArgb(20, 90, 190);
                    item.Settings.AppearancesSmall.Appearance.BackGradientStyle = Infragistics.Win.GradientStyle.Vertical;
                    item.Settings.AppearancesSmall.Appearance.ForeColor = Color.White;
                    item.Settings.AppearancesSmall.Appearance.FontData.Bold = Infragistics.Win.DefaultableBoolean.True;
                }
                else
                {
                    item.Settings.AppearancesSmall.Appearance.BackColor = Color.FromArgb(236, 246, 255);
                    item.Settings.AppearancesSmall.Appearance.BackColor2 = Color.FromArgb(215, 236, 255);
                    item.Settings.AppearancesSmall.Appearance.BackGradientStyle = Infragistics.Win.GradientStyle.Vertical;
                    item.Settings.AppearancesSmall.Appearance.ForeColor = Color.FromArgb(20, 55, 120);
                    item.Settings.AppearancesSmall.Appearance.FontData.Bold = Infragistics.Win.DefaultableBoolean.False;
                }

                item.Settings.AppearancesSmall.Appearance.FontData.Name = "Segoe UI";
                item.Settings.AppearancesSmall.Appearance.FontData.SizeInPoints = 9f;
                item.Settings.AppearancesSmall.Appearance.TextHAlignAsString = "Left";
                item.Settings.AppearancesSmall.Appearance.TextVAlignAsString = "Middle";

                item.Settings.AppearancesSmall.HotTrackAppearance.BackColor = Color.FromArgb(0, 190, 235);
                item.Settings.AppearancesSmall.HotTrackAppearance.BackColor2 = Color.FromArgb(0, 155, 200);
                item.Settings.AppearancesSmall.HotTrackAppearance.BackGradientStyle = Infragistics.Win.GradientStyle.Vertical;
                item.Settings.AppearancesSmall.HotTrackAppearance.ForeColor = Color.White;
                item.Settings.AppearancesSmall.HotTrackAppearance.FontData.Bold = Infragistics.Win.DefaultableBoolean.True;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error styling language item: {ex.Message}");
            }
        }

        #region Report Navigator Logic

        private void InitializeReportNavigator()
        {
            try
            {
                // 1. Create Wrapper Panel to host Header and ExplorerBar seamlessly
                panelReportNavigatorWrapper = new Panel();
                panelReportNavigatorWrapper.Dock = DockStyle.Left;
                panelReportNavigatorWrapper.Width = 285;
                panelReportNavigatorWrapper.Name = "panelReportNavigatorWrapper";
                panelReportNavigatorWrapper.Visible = false;
                panelReportNavigatorWrapper.BackColor = Color.FromArgb(215, 236, 255); // soft office-blue background
                panelReportNavigatorWrapper.Padding = new Padding(2); // subtle border and breathing room

                // 2. Create standard IRS POS Report Navigator Header
                Panel headerPanel = new Panel();
                headerPanel.Dock = DockStyle.Top;
                headerPanel.Height = 28;
                headerPanel.BackColor = Color.FromArgb(202, 224, 247); // softer, cleaner header tone
                headerPanel.Margin = new Padding(0);

                // Add gradient paint to header to match IRS Office2007 Blue Dock Pane exactly
                headerPanel.Paint += (s, e) => 
                {
                    Rectangle rect = headerPanel.ClientRectangle;
                    if (rect.Width <= 0 || rect.Height <= 0) return;

                    using (LinearGradientBrush b = new LinearGradientBrush(rect, Color.FromArgb(241, 247, 255), Color.FromArgb(191, 216, 243), LinearGradientMode.Vertical))
                    {
                        e.Graphics.FillRectangle(b, rect);
                    }
                    using (Pen borderPen = new Pen(Color.FromArgb(142, 179, 220)))
                    using (Font headerFont = new Font("Segoe UI", 8.5f, FontStyle.Bold))
                    using (SolidBrush headerBrush = new SolidBrush(Color.FromArgb(18, 64, 126)))
                    {
                        e.Graphics.DrawString("Report Navigator", headerFont, headerBrush, new PointF(8, 6));
                        e.Graphics.DrawLine(borderPen, 0, headerPanel.Height - 1, headerPanel.Width, headerPanel.Height - 1);
                    }
                };

                // Add IRS POS matched Close button
                AddPaneCaptionButton(headerPanel, 20, true, (s, e) => HideReportNavigator());
                
                // Add IRS POS matched Pin button, now used to keep the navigator open
                AddPaneCaptionButton(headerPanel, 40, false, (s, e) => ToggleReportNavigatorPin());

                panelReportNavigatorWrapper.Controls.Add(headerPanel);

                // 3. Initialize ExplorerBar
                ultraExplorerBarReportNavigator = new Infragistics.Win.UltraWinExplorerBar.UltraExplorerBar();
                ((System.ComponentModel.ISupportInitialize)(ultraExplorerBarReportNavigator)).BeginInit();

                ultraExplorerBarReportNavigator.Dock = DockStyle.Fill;
                ultraExplorerBarReportNavigator.Name = "ultraExplorerBarReportNavigator";
                
                // IRS POS uses standard ExplorerBar style
                ultraExplorerBarReportNavigator.Style = Infragistics.Win.UltraWinExplorerBar.UltraExplorerBarStyle.ExplorerBar;
                ultraExplorerBarReportNavigator.GroupSettings.HeaderVisible = Infragistics.Win.DefaultableBoolean.True;
                ultraExplorerBarReportNavigator.UseOsThemes = Infragistics.Win.DefaultableBoolean.False;
                ultraExplorerBarReportNavigator.ImageListSmall = null;
                ultraExplorerBarReportNavigator.ImageListLarge = null;
                ultraExplorerBarReportNavigator.Appearance.BackColor = Color.FromArgb(215, 236, 255); // Seamless match
                ultraExplorerBarReportNavigator.BorderStyle = Infragistics.Win.UIElementBorderStyle.None;
                ultraExplorerBarReportNavigator.ContextMenuInitializing += (s, e) =>
                {
                    e.Cancel = true;
                };
                
                panelReportNavigatorWrapper.Controls.Add(ultraExplorerBarReportNavigator);
                ultraExplorerBarReportNavigator.BringToFront();

                this.Controls.Add(panelReportNavigatorWrapper);
                
                // CRITICAL FIX: Z-Order must match ultraExplorerBarSideMenu so Docking works without overlapping the main panel or ribbon
                int sideMenuIndex = this.Controls.GetChildIndex(ultraExplorerBarSideMenu);
                this.Controls.SetChildIndex(panelReportNavigatorWrapper, sideMenuIndex);

                // Define categories from the item catalog so empty groups are not shown
                foreach (string category in ReportNavigatorDefinitions.Select(def => def.Category).Distinct())
                {
                    var group = new Infragistics.Win.UltraWinExplorerBar.UltraExplorerBarGroup();
                    group.Key = $"Grp_{category}";
                    group.Text = category;
                    group.Settings.ShowExpansionIndicator = Infragistics.Win.DefaultableBoolean.True;
                    group.Expanded = false;
                    ultraExplorerBarReportNavigator.Groups.Add(group);
                }

                foreach (ReportNavigatorDefinition definition in ReportNavigatorDefinitions)
                {
                    if (string.Equals(definition.Key, "BlackItemSalesReport", StringComparison.OrdinalIgnoreCase) && !SessionContext.IsAdmin)
                        continue;
                    AddReportItem(definition);
                }

                StyleReportNavigator();

                ultraExplorerBarReportNavigator.ItemClick += ReportNavigator_ItemClick;
                
                ((System.ComponentModel.ISupportInitialize)(ultraExplorerBarReportNavigator)).EndInit();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error initializing Report Navigator: {ex.Message}");
            }
        }

        private void AddPaneCaptionButton(Panel headerPanel, int rightOffset, bool isClose, EventHandler clickHandler)
        {
            Panel btn = new Panel();
            btn.Size = new Size(16, 15);
            btn.Location = new Point(headerPanel.Width - rightOffset, 4);
            btn.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btn.BackColor = Color.Transparent;
            btn.Cursor = Cursors.Hand;
            btn.TabStop = true;
            btn.AccessibleRole = AccessibleRole.PushButton;
            btn.AccessibleName = isClose ? "Close report navigator" : "Pin report navigator";
            btn.AccessibleDescription = isClose ? "Closes the report navigator pane" : "Pins or unpins the report navigator pane";
            
            bool isHovered = false;
            btn.MouseEnter += (s, e) => { isHovered = true; btn.Invalidate(); };
            btn.MouseLeave += (s, e) => { isHovered = false; btn.Invalidate(); };
            if (clickHandler != null) btn.Click += clickHandler;
            if (!isClose)
            {
                _reportNavigatorPinButton = btn;
                toolTip.SetToolTip(btn, "Pin report navigator");
            }
            else
            {
                toolTip.SetToolTip(btn, "Close report navigator");
            }

            btn.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.None; // Crisp lines matching IRS
                
                if (isHovered)
                {
                    // Soft orange/yellow hover effect typical of Office 2007 dock buttons
                    using (SolidBrush b = new SolidBrush(Color.FromArgb(255, 244, 214)))
                    using (Pen p = new Pen(Color.FromArgb(255, 177, 86)))
                    {
                        e.Graphics.FillRectangle(b, 0, 0, 15, 14);
                        e.Graphics.DrawRectangle(p, 0, 0, 15, 14);
                    }
                }
                else
                {
                    // Gradient matched to IRS button box
                    using (LinearGradientBrush b = new LinearGradientBrush(new Rectangle(0, 0, 16, 16), Color.FromArgb(245, 250, 255), Color.FromArgb(194, 218, 244), LinearGradientMode.Vertical))
                    using (Pen p = new Pen(Color.FromArgb(115, 151, 196))) 
                    {
                        e.Graphics.FillRectangle(b, 0, 0, 15, 14);
                        e.Graphics.DrawRectangle(p, 0, 0, 15, 14);
                    }
                }

                // White drop shadow for icons
                using (Pen shadowPen = new Pen(Color.FromArgb(150, 255, 255, 255), 1.5f))
                using (Pen iconPen = new Pen(Color.FromArgb(21, 66, 139), 1.5f))
                {
                    if (isClose)
                    {
                        // Shadow
                        e.Graphics.DrawLine(shadowPen, 4, 5, 11, 12);
                        e.Graphics.DrawLine(shadowPen, 4, 12, 11, 5);
                        // Main X
                        e.Graphics.DrawLine(iconPen, 4, 4, 11, 11);
                        e.Graphics.DrawLine(iconPen, 4, 11, 11, 4);
                    }
                    else
                    {
                        // Pin icon
                        if (_isReportNavigatorPinned)
                        {
                            e.Graphics.DrawLine(iconPen, 8, 10, 8, 13); // Needle
                            using (SolidBrush bodyBrush = new SolidBrush(Color.FromArgb(21, 66, 139)))
                            {
                                e.Graphics.FillRectangle(bodyBrush, 5, 6, 7, 4); // Body
                            }
                            e.Graphics.DrawLine(iconPen, 4, 5, 12, 5); // Head
                        }
                        else
                        {
                            e.Graphics.DrawLine(iconPen, 8, 7, 8, 13); // Needle
                            e.Graphics.DrawLine(iconPen, 5, 6, 11, 6); // Head
                            e.Graphics.DrawLine(iconPen, 6, 8, 10, 8); // Body
                        }
                    }
                }
            };
            
            headerPanel.Controls.Add(btn);
        }

        private void AddReportItem(ReportNavigatorDefinition definition)
        {
            if (definition.Key == "ActivityReport" && !SessionContext.IsAdmin)
                return;

            var group = ultraExplorerBarReportNavigator.Groups[$"Grp_{definition.Category}"];
            if (group != null)
            {
                var item = new Infragistics.Win.UltraWinExplorerBar.UltraExplorerBarItem();
                item.Key = definition.Key;
                item.Text = "  •  " + definition.Text;
                item.ToolTipText = definition.Text;
                group.Items.Add(item);
            }
        }

        private void StyleReportNavigator()
        {
            try
            {
                // Setup overall background to match IRS perfectly 
                ultraExplorerBarReportNavigator.Appearance.BackColor = Color.FromArgb(215, 236, 255);
                
                ultraExplorerBarReportNavigator.Margins.Top = 2;
                ultraExplorerBarReportNavigator.Margins.Bottom = 2;
                ultraExplorerBarReportNavigator.Margins.Left = 2;
                ultraExplorerBarReportNavigator.Margins.Right = 2;
                ultraExplorerBarReportNavigator.GroupSpacing = 3;
                
                foreach (var group in ultraExplorerBarReportNavigator.Groups)
                {
                    // Modern, flat solid design for group headers
                    group.Settings.AppearancesSmall.HeaderAppearance.BackColor = Color.FromArgb(198, 222, 246);
                    group.Settings.AppearancesSmall.HeaderAppearance.BackColor2 = Color.Empty;
                    group.Settings.AppearancesSmall.HeaderAppearance.BackGradientStyle = Infragistics.Win.GradientStyle.None;
                    group.Settings.AppearancesSmall.HeaderAppearance.ForeColor = Color.FromArgb(24, 66, 115);
                    group.Settings.AppearancesSmall.HeaderAppearance.FontData.Name = "Segoe UI";
                    group.Settings.AppearancesSmall.HeaderAppearance.FontData.SizeInPoints = 9.5f;
                    group.Settings.AppearancesSmall.HeaderAppearance.FontData.Bold = Infragistics.Win.DefaultableBoolean.True;
                    group.Settings.AppearancesSmall.HeaderAppearance.BorderColor = Color.FromArgb(165, 195, 225);
                    group.Settings.AppearancesSmall.HeaderAppearance.ThemedElementAlpha = Infragistics.Win.Alpha.Transparent;

                    group.Settings.AppearancesSmall.HeaderHotTrackAppearance.BackColor = Color.FromArgb(215, 235, 255);
                    group.Settings.AppearancesSmall.HeaderHotTrackAppearance.BackColor2 = Color.Empty;
                    group.Settings.AppearancesSmall.HeaderHotTrackAppearance.BackGradientStyle = Infragistics.Win.GradientStyle.None;
                    group.Settings.AppearancesSmall.HeaderHotTrackAppearance.ForeColor = Color.FromArgb(24, 66, 115);
                    group.Settings.AppearancesSmall.HeaderHotTrackAppearance.BorderColor = Color.FromArgb(165, 195, 225);
                    group.Settings.AppearancesSmall.HeaderHotTrackAppearance.ThemedElementAlpha = Infragistics.Win.Alpha.Transparent;

                    // Item area styling - richer soft blue background to avoid looking "full in white"
                    group.Settings.AppearancesSmall.ItemAreaAppearance.BackColor = Color.FromArgb(215, 230, 246);
                    group.Settings.AppearancesSmall.ItemAreaAppearance.BorderColor = Color.FromArgb(165, 190, 215);
                    group.Settings.ItemAreaInnerMargins.Left = 6;
                    group.Settings.ItemAreaInnerMargins.Top = 6;
                    group.Settings.ItemAreaInnerMargins.Right = 6;
                    group.Settings.ItemAreaInnerMargins.Bottom = 6;
                    
                    // Set Group Header Icons to match IRS categories
                    try
                    {
                        if (group.Key == "Grp_Item") group.Settings.AppearancesSmall.HeaderAppearance.Image = PosBranch_Win.Properties.Resources.list_items;
                        else if (group.Key == "Grp_Sales") group.Settings.AppearancesSmall.HeaderAppearance.Image = PosBranch_Win.Properties.Resources.transaction1;
                        else if (group.Key == "Grp_Purchase") group.Settings.AppearancesSmall.HeaderAppearance.Image = PosBranch_Win.Properties.Resources.commercial__1_;
                        else if (group.Key == "Grp_Discount") group.Settings.AppearancesSmall.HeaderAppearance.Image = PosBranch_Win.Properties.Resources.rate_of_return;
                        else if (group.Key == "Grp_Customer") group.Settings.AppearancesSmall.HeaderAppearance.Image = PosBranch_Win.Properties.Resources.icons8_roles_96;
                        else if (group.Key == "Grp_Vendor") group.Settings.AppearancesSmall.HeaderAppearance.Image = PosBranch_Win.Properties.Resources.transaction;
                        else if (group.Key == "Grp_Analysis") group.Settings.AppearancesSmall.HeaderAppearance.Image = PosBranch_Win.Properties.Resources.profit_and_loss;
                        else if (group.Key == "Grp_Date-wise") group.Settings.AppearancesSmall.HeaderAppearance.Image = PosBranch_Win.Properties.Resources.yearly_report;
                        else if (group.Key == "Grp_Others") group.Settings.AppearancesSmall.HeaderAppearance.Image = PosBranch_Win.Properties.Resources.report1;
                    } catch { }

                    foreach (Infragistics.Win.UltraWinExplorerBar.UltraExplorerBarItem item in group.Items)
                    {
                        ApplyReportNavigatorItemStyle(item);
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error styling Report Navigator: {ex.Message}");
            }
        }

        private void ClosingAlertTimer_Tick(object sender, EventArgs e)
        {
            if (SessionContext.UserLevel?.Equals("Administrator", StringComparison.OrdinalIgnoreCase) == true)
            {
                return;
            }

            DateTime now = DateTime.Now;

            if (SessionContext.IsInitialized && SessionContext.LoginTime != DateTime.MinValue &&
                now.Date > SessionContext.LoginTime.Date)
            {
                SessionContext.RequiresClosing = true;

                if (!closingRequiredAlertShown)
                {
                    closingRequiredAlertShown = true;
                    MessageBox.Show("Please complete shift closing before continuing transactions.",
                        "Shift Closing Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }

                return;
            }

            if (!closingAlertShown && SessionContext.ShouldShowClosingAlert(now))
            {
                closingAlertShown = true;
                MessageBox.Show("Please complete shift closing before day end.",
                    "Shift Closing Reminder", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private bool IsBlockedTransactionTool(string toolKey)
        {
            if (string.IsNullOrWhiteSpace(toolKey))
                return false;

            string[] blockedTools =
            {
                "Pos",
                "Sales",
                "Sales Return",
                "Receipt",
                "Payment",
                "DebitNote",
                "CreditNote",
                "Purchase",
                "Purchase Order",
                "Purchase R/n",
                "stockadjustment",
                "Stock Adjustment",
                "purchasereturn",
                "Purchase Return",
                "salesreturn",
                "Goods Received"
            };

            return blockedTools.Any(key => key.Equals(toolKey, StringComparison.OrdinalIgnoreCase));
        }

        private bool EnsureTransactionAllowed(string toolKey)
        {
            if (!IsBlockedTransactionTool(toolKey))
                return true;

            if (ShiftSessionGuard.CanDoTransaction(out string transactionError))
                return true;

            MessageBox.Show(transactionError, "Shift Closing Required",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        private bool IsTransactionForm(Form form)
        {
            return form is frmPos ||
                   form is Transaction.frmSalesInvoice ||
                   form is Transaction.frmSalesReturn ||
                   form is Transaction.FrmPurchase ||
                   form is Transaction.frmPurchaseOrder ||
                   form is Transaction.frmPurchaseReturn ||
                   form is Transaction.FrmStockAdjustment ||
                   form is Accounts.FrmReceipt ||
                   form is Accounts.FrmPayment ||
                   form is Accounts.FrmDebitNote ||
                   form is Accounts.FrmCreditNote;
        }

        private bool EnsureTransactionAllowed(Form form)
        {
            if (!IsTransactionForm(form))
                return true;

            if (ShiftSessionGuard.CanDoTransaction(out string transactionError))
                return true;

            MessageBox.Show(transactionError, "Shift Closing Required",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        private void ApplyReportNavigatorItemStyle(Infragistics.Win.UltraWinExplorerBar.UltraExplorerBarItem item)
        {
            item.Settings.Style = Infragistics.Win.UltraWinExplorerBar.ItemStyle.Button;
            item.Settings.ReserveImageSpace = Infragistics.Win.DefaultableBoolean.False;
            item.Settings.UseDefaultImage = Infragistics.Win.DefaultableBoolean.False;
            item.Settings.Height = SidebarTheme.ItemHeight;
            item.Settings.MaxLines = 1;
            item.Settings.Indent = SidebarTheme.ItemIndent;

            var normal = item.Settings.AppearancesSmall.Appearance;
            normal.ForeColor = SidebarTheme.TextPrimary;
            normal.FontData.SizeInPoints = SidebarTheme.ItemFontSize;
            normal.FontData.Name = SidebarTheme.FontFamily;
            normal.FontData.Underline = Infragistics.Win.DefaultableBoolean.False;
            normal.Cursor = Cursors.Hand;
            normal.TextHAlignAsString = "Left";
            normal.TextVAlignAsString = "Middle";
            normal.BackColor = Color.Transparent;
            normal.BackColor2 = Color.Empty;
            normal.BackGradientStyle = Infragistics.Win.GradientStyle.None;
            normal.BorderAlpha = Infragistics.Win.Alpha.Transparent;
            normal.Image = null;
            normal.ThemedElementAlpha = Infragistics.Win.Alpha.Transparent;

            item.Settings.AppearancesLarge.Appearance.Image = null;
            item.Settings.AppearancesSmall.ActiveAppearance.Image = null;
            item.Settings.AppearancesLarge.ActiveAppearance.Image = null;
            item.Settings.AppearancesSmall.HotTrackAppearance.Image = null;
            item.Settings.AppearancesLarge.HotTrackAppearance.Image = null;

            item.Settings.AppearancesLarge.Appearance.ThemedElementAlpha = Infragistics.Win.Alpha.Transparent;
            item.Settings.AppearancesLarge.HotTrackAppearance.ThemedElementAlpha = Infragistics.Win.Alpha.Transparent;
            item.Settings.AppearancesLarge.ActiveAppearance.ThemedElementAlpha = Infragistics.Win.Alpha.Transparent;

            // Active/selected — FLAT light blue fill, dark blue bold text. Modern, not dated.
            var active = item.Settings.AppearancesSmall.ActiveAppearance;
            active.BackColor = Color.FromArgb(214, 235, 255);
            active.BackColor2 = Color.Empty;
            active.BackGradientStyle = Infragistics.Win.GradientStyle.None;
            active.BorderAlpha = Infragistics.Win.Alpha.Transparent;
            active.ForeColor = SidebarTheme.TextPrimary;
            active.FontData.Bold = Infragistics.Win.DefaultableBoolean.True;
            active.FontData.Underline = Infragistics.Win.DefaultableBoolean.False;
            active.FontData.SizeInPoints = SidebarTheme.ItemFontSize;
            active.FontData.Name = SidebarTheme.FontFamily;
            active.TextHAlignAsString = "Left";
            active.TextVAlignAsString = "Middle";
            active.ThemedElementAlpha = Infragistics.Win.Alpha.Transparent;

            // Hover — soft tint, flat, no underline
            var hot = item.Settings.AppearancesSmall.HotTrackAppearance;
            hot.BackColor = SidebarTheme.HoverBackground;
            hot.BackColor2 = Color.Empty;
            hot.BackGradientStyle = Infragistics.Win.GradientStyle.None;
            hot.BorderAlpha = Infragistics.Win.Alpha.Transparent; // no border either — cleaner than the boxed hover before
            hot.ForeColor = SidebarTheme.HoverText;
            hot.FontData.Bold = Infragistics.Win.DefaultableBoolean.False; // don't bold on hover — only active should feel "selected"
            hot.FontData.Underline = Infragistics.Win.DefaultableBoolean.False;
            hot.FontData.SizeInPoints = SidebarTheme.ItemFontSize;
            hot.FontData.Name = SidebarTheme.FontFamily;
            hot.TextHAlignAsString = "Left";
            hot.TextVAlignAsString = "Middle";
            hot.ThemedElementAlpha = Infragistics.Win.Alpha.Transparent;
        }

        private void SetActiveReportNavigatorItem(Infragistics.Win.UltraWinExplorerBar.UltraExplorerBarItem activeItem)
        {
            if (activeItem == null)
                return;

            _activeReportNavigatorItemKey = activeItem.Key;
            try
            {
                ultraExplorerBarReportNavigator.ActiveItem = activeItem;
            }
            catch
            {
            }
        }

        private void ClearActiveReportNavigatorItem()
        {
            _activeReportNavigatorItemKey = null;
            try
            {
                if (ultraExplorerBarReportNavigator != null)
                {
                    ultraExplorerBarReportNavigator.ActiveItem = null;
                }
            }
            catch
            {
            }
        }

        private void SyncReportNavigatorActiveItemWithOpenTabs()
        {
            if (string.IsNullOrEmpty(_activeReportNavigatorItemKey) || ultraExplorerBarReportNavigator == null)
                return;

            string actionKey = ResolveReportNavigatorActionKey(_activeReportNavigatorItemKey);

            foreach (Infragistics.Win.UltraWinTabControl.UltraTab tab in tabControlMain.Tabs)
            {
                string tabToolKey = tab.Tag as string;
                if (string.Equals(tabToolKey, actionKey, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }
            }

            ClearActiveReportNavigatorItem();
        }

        public static void OpenReportCategory(string targetGroupKey)
        {
            try
            {
                var home = Application.OpenForms.OfType<Home>().FirstOrDefault();
                if (home != null)
                {
                    if (home.InvokeRequired)
                    {
                        home.BeginInvoke(new Action(() => home.ShowReportNavigator(targetGroupKey)));
                    }
                    else
                    {
                        home.ShowReportNavigator(targetGroupKey);
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to open report category: {ex.Message}");
            }
        }

        private void ToggleReportNavigatorForActiveContext(bool useRibbonFallback)
        {
            string targetCategory = ResolveActiveFormReportCategory();
            if (string.IsNullOrEmpty(targetCategory) && useRibbonFallback)
            {
                targetCategory = ResolveRibbonTabReportCategory();
            }

            if (_isReportNavigatorVisible)
            {
                if (!string.IsNullOrEmpty(targetCategory) && ultraExplorerBarReportNavigator != null)
                {
                    if (targetCategory == CashInHandReportCategory)
                    {
                        if (_scopedNavigatorReports == null)
                        {
                            ShowReportNavigator(targetCategory);
                            return;
                        }

                        HideReportNavigator();
                        return;
                    }

                    string groupKey = $"Grp_{targetCategory}";
                    if (ultraExplorerBarReportNavigator.Groups.Exists(groupKey))
                    {
                        var targetGrp = ultraExplorerBarReportNavigator.Groups[groupKey];
                        if (!targetGrp.Expanded)
                        {
                            ShowReportNavigator(targetCategory);
                            return;
                        }
                    }
                }

                HideReportNavigator();
            }
            else
            {
                ShowReportNavigator(targetCategory);
            }
        }

        private string ResolveRibbonTabReportCategory()
        {
            if (ultraToolbarsManager1?.Ribbon?.SelectedTab == null)
                return null;

            string tabKey = ultraToolbarsManager1.Ribbon.SelectedTab.Key ?? "";
            string tabCaption = ultraToolbarsManager1.Ribbon.SelectedTab.Caption ?? "";

            if (tabKey == "ribbonCustomer" || tabCaption.Equals("Customer", StringComparison.OrdinalIgnoreCase))
                return "Customer";
            if (tabKey == "ribbon4" || tabCaption.Equals("Vendor", StringComparison.OrdinalIgnoreCase))
                return "Vendor";
            if (tabKey == "ribbon1" || tabCaption.Equals("Item", StringComparison.OrdinalIgnoreCase))
                return "Item";
            if (tabCaption.Equals("Sales", StringComparison.OrdinalIgnoreCase))
                return "Sales";
            if (tabCaption.Equals("Purchase", StringComparison.OrdinalIgnoreCase))
                return "Purchase";
            if (tabKey == "ribbon3" || tabCaption.Equals("Accounts", StringComparison.OrdinalIgnoreCase))
                return "Analysis";
            if (tabCaption.IndexOf("GST", StringComparison.OrdinalIgnoreCase) >= 0)
                return "GST Reports";
            if (tabCaption.Equals("Manual Balance", StringComparison.OrdinalIgnoreCase))
                return "Others";

            return null;
        }

        private string ResolveActiveFormReportCategory()
        {
            var activeTab = tabControlMain?.SelectedTab;
            if (activeTab == null)
                return null;

            string tabKey = activeTab.Key ?? string.Empty;
            string tabText = activeTab.Text ?? string.Empty;
            if (tabKey.Equals("Home", StringComparison.OrdinalIgnoreCase) ||
                tabText.Equals("Home", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            Form activeForm = activeTab.TabPage?.Controls.OfType<Form>().FirstOrDefault();
            if (activeForm is Dashboard.FrmExecutiveKpiDashboard)
                return null;

            if ((activeForm is Reports.FinancialReports.FrmCashBankBook cashBank && cashBank.OpenCashInHandOnLoad) ||
                activeForm is Reports.FinancialReports.FrmCashInOutReport ||
                activeForm is Reports.FinancialReports.datewisecashinhandreport)
            {
                return CashInHandReportCategory;
            }

            string tagKey = activeTab.Tag as string;
            if (!string.IsNullOrWhiteSpace(tagKey))
            {
                var byTag = ReportNavigatorDefinitions.FirstOrDefault(r =>
                    string.Equals(r.Key, tagKey, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(r.ActionKey, tagKey, StringComparison.OrdinalIgnoreCase));
                if (byTag != null)
                    return byTag.Category;
            }

            if (!string.IsNullOrWhiteSpace(tabText))
            {
                var byText = ReportNavigatorDefinitions.FirstOrDefault(r =>
                    string.Equals(r.Text, tabText, StringComparison.OrdinalIgnoreCase));
                if (byText != null)
                    return byText.Category;
            }

            if (activeForm != null)
            {
                string formTypeName = activeForm.GetType().Name;
                string formNamespace = activeForm.GetType().Namespace ?? string.Empty;

                if (formNamespace.IndexOf("InventoryReport", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    formTypeName.IndexOf("Stock", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    formTypeName.IndexOf("Item", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return "Item";
                }

                if (formNamespace.IndexOf("SalesReports", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    formTypeName.IndexOf("Sales", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    formTypeName.IndexOf("Counter", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return "Sales";
                }

                if (formNamespace.IndexOf("PurchaseReports", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    formTypeName.IndexOf("Purchase", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return "Purchase";
                }

                if (formTypeName.IndexOf("Customer", StringComparison.OrdinalIgnoreCase) >= 0)
                    return "Customer";

                if (formTypeName.IndexOf("Vendor", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    formTypeName.IndexOf("Supplier", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return "Vendor";
                }

                if (formTypeName.IndexOf("GST", StringComparison.OrdinalIgnoreCase) >= 0)
                    return "GST Reports";

                if (formTypeName.IndexOf("ManualPartyBalance", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    formTypeName.IndexOf("CombinedPartyBalance", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return "Others";
                }

                if (formTypeName.IndexOf("DeletionAudit", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    formTypeName.IndexOf("ActivityReport", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return "Audit";
                }

                if (formNamespace.IndexOf("FinancialReports", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    formNamespace.IndexOf("Accounts", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return "Analysis";
                }
            }

            if (tabText.IndexOf("GST", StringComparison.OrdinalIgnoreCase) >= 0)
                return "GST Reports";
            if (tabText.IndexOf("Stock", StringComparison.OrdinalIgnoreCase) >= 0 ||
                tabText.IndexOf("Item", StringComparison.OrdinalIgnoreCase) >= 0)
                return "Item";
            if (tabText.IndexOf("Sales", StringComparison.OrdinalIgnoreCase) >= 0)
                return "Sales";
            if (tabText.IndexOf("Purchase", StringComparison.OrdinalIgnoreCase) >= 0)
                return "Purchase";
            if (tabText.IndexOf("Customer", StringComparison.OrdinalIgnoreCase) >= 0)
                return "Customer";
            if (tabText.IndexOf("Vendor", StringComparison.OrdinalIgnoreCase) >= 0)
                return "Vendor";

            return null;
        }

        public void ShowReportNavigator(string targetGroupKey = null) =>
            ShowReportNavigator(targetGroupKey, returnsOnly: false);

        private void ShowReportNavigator(string targetGroupKey, bool returnsOnly)
        {
            _scopedNavigatorReports = returnsOnly || targetGroupKey == CashInHandReportCategory
                ? GetNavigatorReports(targetGroupKey, returnsOnly) : null;
            if (ultraExplorerBarSideMenu != null)
                ultraExplorerBarSideMenu.Visible = false;

            if (panelReportNavigatorWrapper != null)
                panelReportNavigatorWrapper.Visible = true;

            _isReportNavigatorVisible = true;
            ApplyReportNavigatorPermissions();

            if (ultraExplorerBarReportNavigator != null && ultraExplorerBarReportNavigator.Groups.Count > 0)
            {
                string effectiveTarget = !string.IsNullOrWhiteSpace(targetGroupKey) ? targetGroupKey : null;
                bool foundTarget = false;

                if (!string.IsNullOrEmpty(effectiveTarget))
                {
                    foreach (Infragistics.Win.UltraWinExplorerBar.UltraExplorerBarGroup group in ultraExplorerBarReportNavigator.Groups)
                    {
                        if (_scopedNavigatorReports != null ? group.Visible
                            : group.Key.Equals(effectiveTarget, StringComparison.OrdinalIgnoreCase) ||
                              group.Key.Equals($"Grp_{effectiveTarget}", StringComparison.OrdinalIgnoreCase) ||
                              group.Text.Equals(effectiveTarget, StringComparison.OrdinalIgnoreCase))
                        {
                            group.Expanded = true;
                            foundTarget = true;
                            try
                            {
                                ultraExplorerBarReportNavigator.ActiveGroup = group;
                            }
                            catch { }
                        }
                        else
                        {
                            group.Expanded = false;
                        }
                    }
                }

                if (!foundTarget)
                {
                    // Opened from Home tab or general shortcut -> keep all groups collapsed so nothing is opened by default
                    foreach (Infragistics.Win.UltraWinExplorerBar.UltraExplorerBarGroup group in ultraExplorerBarReportNavigator.Groups)
                    {
                        group.Expanded = false;
                    }
                }
            }
        }

        private void HideReportNavigator()
        {
            if (panelReportNavigatorWrapper != null)
                panelReportNavigatorWrapper.Visible = false;

            if (ultraExplorerBarSideMenu != null)
                ultraExplorerBarSideMenu.Visible = true;

            _isReportNavigatorPinned = false;
            UpdateReportNavigatorPinButtonState();
            _isReportNavigatorVisible = false;
            _scopedNavigatorReports = null;
        }

        private void ToggleReportNavigatorPin()
        {
            _isReportNavigatorPinned = !_isReportNavigatorPinned;
            UpdateReportNavigatorPinButtonState();
        }

        private void UpdateReportNavigatorPinButtonState()
        {
            if (_reportNavigatorPinButton == null)
            {
                return;
            }

            toolTip.SetToolTip(_reportNavigatorPinButton, _isReportNavigatorPinned ? "Unpin report navigator" : "Pin report navigator");
            _reportNavigatorPinButton.AccessibleName = _isReportNavigatorPinned ? "Unpin report navigator" : "Pin report navigator";
            _reportNavigatorPinButton.AccessibleDescription = _isReportNavigatorPinned ? "Keeps the report navigator open after report clicks" : "Allows the report navigator to auto-hide after report clicks";
            _reportNavigatorPinButton.Invalidate();
        }

        private string ResolveReportNavigatorActionKey(string navigatorKey)
        {
            string actionKey;
            if (ReportNavigatorActionAliases.TryGetValue(navigatorKey, out actionKey))
            {
                return actionKey;
            }

            return navigatorKey;
        }

        private void ReportNavigator_ItemClick(object sender, Infragistics.Win.UltraWinExplorerBar.ItemEventArgs e)
        {
            SetActiveReportNavigatorItem(e.Item);
            if (OpenNavigatorReport(e.Item.Key, e.Item.Text) && !_isReportNavigatorPinned)
                HideReportNavigator();
        }

        private bool OpenNavigatorReport(string reportKey, string reportText)
        {
            try
            {
                string keyToExecute = ResolveReportNavigatorActionKey(reportKey);
                
                if (ultraToolbarsManager1.Tools.Exists(keyToExecute) ||
                    keyToExecute == "AuditTrail" ||
                    keyToExecute == "ItemReport" ||
                    keyToExecute == "StockReport" ||
                    keyToExecute == "VendorPurchaseReport" ||
                    keyToExecute == "Purchase Details" ||
                    keyToExecute == "PurchaseReturn" ||
                    keyToExecute == "PurchaseAuditReport" ||
                    keyToExecute == "DatewisePurchaseReport" ||
                    keyToExecute == "DatewisePurchaseReturnReport" ||
                    keyToExecute == "DatewiseSalesReturnReport" ||
                    keyToExecute == "DatewiseStockAdjustmentReport" ||
                    keyToExecute == "DatewiseSalesReport" ||
                    keyToExecute == "DatewiseProfitReport" ||
                    keyToExecute == "DatewiseItemStockReport" ||
                    keyToExecute == "PurchaseReturnAuditReport" ||
                    keyToExecute == "SalesAuditReport" ||
                    keyToExecute == "SalesReturnAuditReport" ||
                    keyToExecute == "VendorDNPaymentReport" ||
                    keyToExecute == "VendorPaymentReport" ||
                    keyToExecute == "DatewiseVendorPaymentReport" ||
                    keyToExecute == "DatewiseCustomerPaymentReport" ||
                    keyToExecute == "DatewiseExpenseReport" ||
                    keyToExecute == "VendorReportDetails" ||
                    keyToExecute == "CustomerReceiptReport" ||
                    keyToExecute == "CustomerLedgerReport" ||
                    keyToExecute == "VendorLedgerReport" ||
                    keyToExecute == "CustomerReportDetails" ||
                    keyToExecute == "StockValuationReport" ||
                    keyToExecute == "LowStockAlertReport" ||
                    keyToExecute == "StockAdjustmentReport" ||
                    keyToExecute == "StockAdjustmentAuditReport" ||
                    keyToExecute == "InactiveItemsReport" ||
                    keyToExecute == "CustomerwiseSalesSummaryReport" ||
                    keyToExecute == "SalesmanwiseSalesSummaryReport" ||
                    keyToExecute == "ItemwiseSalesSummaryReport" ||
                    keyToExecute == "BlackItemSalesReport" ||
                    keyToExecute == "SalesmanIncentiveReport" ||
                    keyToExecute == "SalesmanStockReport" ||
                    keyToExecute == "SalesmanGroupItemReport" ||
                    keyToExecute == "SalesHoldReport" ||
                    keyToExecute == "CounterReport" ||
                    keyToExecute == "ShiftReconciliationReport" ||
                    keyToExecute == "TradingAccount" ||
                    keyToExecute == "UnallocatedPurchaseReturns" ||
                    keyToExecute == "ProfitLossAccount" ||
                    keyToExecute == "StockListingReport" ||
                    keyToExecute == "ActivityReport" ||
                    keyToExecute == Reports.FinancialReports.frmgrneralpaymentreport.ToolKey ||
                    keyToExecute == Reports.FinancialReports.frmgrneralreceiptreport.ToolKey ||
                    keyToExecute == "DeletionAuditReport" ||
                    keyToExecute == "InputGSTReport" ||
                    keyToExecute == "OutputGSTReport" ||
                    keyToExecute == "GovtGSTReturnReport" ||
                    keyToExecute == "AllTransactionsReport")
                {
                    Infragistics.Win.UltraWinToolbars.ToolBase toolToExecute;

                    if (!CanViewNavigatorReport(reportKey, reportText, keyToExecute))
                    {
                        MessageBox.Show($"Access Denied: You do not have permission to access '{reportText}'.",
                            "Access Denied", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return false;
                    }

                    if (ultraToolbarsManager1.Tools.Exists(keyToExecute))
                    {
                        toolToExecute = ultraToolbarsManager1.Tools[keyToExecute];
                    }
                    else
                    {
                        toolToExecute = new Infragistics.Win.UltraWinToolbars.ButtonTool(keyToExecute);
                    }

                    var eventArgs = new Infragistics.Win.UltraWinToolbars.ToolClickEventArgs(toolToExecute, null);
                    ultraToolbarsManager1_ToolClick_1(this, eventArgs);
                    return true;
                }

                MessageBox.Show($"Report form for '{reportText}' is currently unavailable or a placeholder.",
                    "Not Implemented", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error opening report: {ex.Message}");
            }

            return false;
        }

        private static bool CanViewNavigatorReport(string reportKey, string reportText, string actionKey)
        {
            if (string.Equals(reportKey, "BlackItemSalesReport", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(actionKey, "BlackItemSalesReport", StringComparison.OrdinalIgnoreCase))
            {
                return SessionContext.IsAdmin;
            }
            string permissionKey = actionKey == "SalesReturn" ? "salesreturnreport"
                : actionKey == "PurchaseReturn" ? "purchasereturnreport"
                : actionKey == "DatewiseCashInHandReport" ? "cashbankbook"
                : actionKey == Reports.FinancialReports.frmgrneralpaymentreport.ToolKey ? "generalpayment"
                : actionKey == Reports.FinancialReports.frmgrneralreceiptreport.ToolKey ? "generalreceipt" : actionKey;
            return SessionContext.IsAdmin || SessionContext.CanView(permissionKey) ||
                SessionContext.CanView(reportKey) || SessionContext.CanView(reportText);
        }

        internal void ShowItemReportTiles(ExecutiveKpiModel dashboard)
        {
            ShowReportTiles("Item", dashboard);
        }

        private static ReportNavigatorDefinition[] GetNavigatorReports(string category, bool returnsOnly) =>
            ReportNavigatorDefinitions.Where(report =>
                (!string.Equals(report.Key, "BlackItemSalesReport", StringComparison.OrdinalIgnoreCase) || SessionContext.IsAdmin) &&
                (category == CashInHandReportCategory
                    ? report.Key == "CashBankBook" || report.Key == "DatewiseCashInHandReport"
                    : report.Category == category && (!returnsOnly || report.IsReturnReport))).ToArray();

        internal void ShowReportTiles(string category, ExecutiveKpiModel dashboard, bool returnsOnly = false)
        {
            ReportNavigatorDefinition selected = null;
            var reports = GetNavigatorReports(category, returnsOnly);
            int columnCount = Math.Min(4, reports.Length);
            if (columnCount == 0)
                return;
            int rowCount = (reports.Length + columnCount - 1) / columnCount;

            using (var titleFont = new Font("Segoe UI", 9F, FontStyle.Bold))
            using (var valueFont = new Font("Segoe UI", 12F, FontStyle.Bold))
            using (var detailFont = new Font("Segoe UI", 8F))
            using (var dialog = new Form
            {
                Text = category + (returnsOnly ? " Return Reports" : " Reports"),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                ClientSize = new Size(24 + columnCount * 202, 24 + rowCount * 102),
                BackColor = Color.FromArgb(238, 246, 253),
                MinimizeBox = false,
                MaximizeBox = false,
                ShowInTaskbar = false,
                ShowIcon = false,
                KeyPreview = true
            })
            using (var tiles = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(12),
                ColumnCount = columnCount,
                RowCount = rowCount
            })
            {
                for (int column = 0; column < columnCount; column++)
                    tiles.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F / columnCount));
                for (int row = 0; row < rowCount; row++)
                    tiles.RowStyles.Add(new RowStyle(SizeType.Percent, 100F / rowCount));

                for (int i = 0; i < reports.Length; i++)
                {
                    var report = reports[i];
                    bool canView = CanViewNavigatorReport(report.Key, report.Text, report.ActionKey);
                    var snapshot = canView ? dashboard : null;
                    var info = category == "Sales" ? GetSalesReportTileInfo(report.Key, snapshot)
                        : category == "Purchase" ? GetPurchaseReportTileInfo(report.Key, snapshot)
                        : category == CashInHandReportCategory ? GetCashInHandReportTileInfo(report.Key, snapshot)
                        : GetItemReportTileInfo(report.Key, snapshot);
                    var tile = new Button
                    {
                        AccessibleName = report.Text,
                        AccessibleDescription = string.Join(" ", new[] { info.Value, info.Detail }),
                        Dock = DockStyle.Fill,
                        Margin = new Padding(4),
                        FlatStyle = FlatStyle.Flat,
                        UseVisualStyleBackColor = false,
                        BackColor = Color.White,
                        Cursor = Cursors.Hand,
                        DialogResult = DialogResult.OK
                    };
                    tile.FlatAppearance.BorderColor = Color.FromArgb(203, 222, 242);
                    tile.FlatAppearance.MouseOverBackColor = Color.FromArgb(225, 241, 254);
                    tile.FlatAppearance.MouseDownBackColor = Color.FromArgb(210, 232, 250);
                    tile.Paint += (sender, e) =>
                    {
                        using (var bar = new SolidBrush(info.Accent))
                            e.Graphics.FillRectangle(bar, 1, 1, tile.ClientSize.Width - 2, 3);

                        int width = tile.ClientSize.Width - 20;
                        var flags = TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
                        TextRenderer.DrawText(e.Graphics, report.Text, titleFont,
                            new Rectangle(10, 9, width, 33), Color.FromArgb(60, 75, 95), flags);
                        if (!string.IsNullOrEmpty(info.Value))
                            TextRenderer.DrawText(e.Graphics, info.Value, valueFont,
                                new Rectangle(10, 42, width, 23), Color.FromArgb(12, 30, 58),
                                TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                        TextRenderer.DrawText(e.Graphics, info.Detail, detailFont,
                            new Rectangle(10, string.IsNullOrEmpty(info.Value) ? 43 : 67, width, 26),
                            Color.FromArgb(81, 101, 123), flags);
                    };
                    tile.Click += (sender, e) => selected = report;
                    tiles.Controls.Add(tile, i % columnCount, i / columnCount);
                }

                dialog.Controls.Add(tiles);
                dialog.KeyDown += (sender, e) =>
                {
                    if (e.KeyCode == Keys.Escape)
                        dialog.DialogResult = DialogResult.Cancel;
                };

                if (dialog.ShowDialog(this) != DialogResult.OK || selected == null)
                    return;
            }

            if (OpenNavigatorReport(selected.Key, selected.Text) && _isReportNavigatorVisible &&
                (category == "Sales" || returnsOnly || category == CashInHandReportCategory))
                SelectVisibleNavigatorReport(selected);
        }

        private static (Color Accent, string Value, string Detail) GetCashInHandReportTileInfo(string key, ExecutiveKpiModel dashboard)
        {
            var culture = System.Globalization.CultureInfo.GetCultureInfo("en-IN");
            return key == "CashBankBook"
                ? (Color.FromArgb(39, 174, 96), dashboard?.CashInHand.ToString("C2", culture), "View cash ledger transactions")
                : (Color.FromArgb(22, 160, 133), null, "Review daily cash movements and balances");
        }

        private static (Color Accent, string Value, string Detail) GetSalesReportTileInfo(string key, ExecutiveKpiModel dashboard)
        {
            var blue = Color.FromArgb(41, 128, 185);
            var purple = Color.FromArgb(143, 77, 179);
            var amber = Color.FromArgb(230, 126, 34);
            var teal = Color.FromArgb(22, 160, 133);
            var culture = System.Globalization.CultureInfo.GetCultureInfo("en-IN");
            string Money(decimal value) => value.ToString("C2", culture);

            switch (key)
            {
                case "Sales Details":
                    return (blue, dashboard == null ? null : Money(dashboard.TotalSalesRevenue),
                        dashboard == null ? "Sales invoices and item lines" : $"{dashboard.TotalSalesBillCount:N0} invoices billed");
                case "SalesAuditReport":
                    return (purple, null, "Review sales invoice activity");
                case "ItemwiseSalesSummaryReport":
                    return (blue, null, "Summarize quantities and sales by item");
                case "BlackItemSalesReport":
                    return (purple, null, "Black item sales (item-wise & bill-wise, Admin only)");
                case "CustomerwiseSalesSummaryReport":
                    return (blue, null, "Compare sales by customer");
                case "SalesmanwiseSalesSummaryReport":
                    return (blue, null, "Compare sales by salesperson");
                case "SalesReturnReport":
                    return (amber, dashboard == null ? null : Money(dashboard.TotalSalesReturn),
                        dashboard == null ? "Sales returns and item lines" : $"{dashboard.TotalSalesReturnCount:N0} sales returns");
                case "SalesReturnAuditReport":
                    return (purple, null, "Review sales return activity");
                case "SalesProfit":
                    return (teal, null, "Review profit on sales");
                case "SalesmanIncentiveReport":
                    return (teal, null, "Review salesperson incentives");
                case "SalesmanGroupItemReport":
                    return (teal, null, "Review group and item sales, profit and stock");
                case "SalesmanStockReport":
                    return (teal, null, "Review assigned stock and earnings");
                case "SalesHoldReport":
                    return (amber, dashboard == null ? null : Money(dashboard.HoldBillsValue),
                        dashboard == null ? "Review sales bills on hold" : $"{dashboard.HoldBillsCount:N0} bills on hold");
                case "DSales":
                    return (blue, null, "Review daily sales totals");
                case "CounterReport":
                    return (blue, null, "Review activity by counter");
                case "DatewiseSalesReport":
                    return (teal, null, "Compare sales by date");
                case "DatewiseSalesReturnReport":
                    return (amber, null, "Track sales returns by date");
                case "DatewiseProfitReport":
                    return (teal, null, "Compare profit by date");
                case "DatewiseCustomerPaymentReport":
                    return (teal, null, "Review customer payments by date");
                default:
                    return (blue, null, "Open sales report");
            }
        }

        private static (Color Accent, string Value, string Detail) GetPurchaseReportTileInfo(string key, ExecutiveKpiModel dashboard)
        {
            var blue = Color.FromArgb(41, 128, 185);
            var amber = Color.FromArgb(230, 126, 34);
            var purple = Color.FromArgb(143, 77, 179);
            var teal = Color.FromArgb(22, 160, 133);
            var culture = System.Globalization.CultureInfo.GetCultureInfo("en-IN");
            string Money(decimal value) => value.ToString("C2", culture);

            switch (key)
            {
                case "Purchase Details":
                    return (blue, dashboard == null ? null : Money(dashboard.TotalPurchases),
                        dashboard == null ? "Purchase invoices and item lines" : $"{dashboard.TotalPurchasesBillCount:N0} purchase bills");
                case "PurchaseAuditReport":
                    return (purple, null, "Review purchase invoice activity");
                case "PurchaseReturnReport":
                    return (amber, dashboard == null ? null : Money(dashboard.TotalPurchaseReturn),
                        dashboard == null ? "Purchase returns and item lines" : $"{dashboard.TotalPurchaseReturnCount:N0} purchase returns");
                case "PurchaseReturnAuditReport":
                    return (purple, null, "Review purchase return activity");
                case "VendorPurchaseReport":
                    return (blue, null, "Review purchases by vendor");
                case "DatewisePurchaseReport":
                    return (teal, null, "Compare purchase activity by date");
                case "DatewisePurchaseReturnReport":
                    return (amber, null, "Track purchase returns by date");
                default:
                    return (teal, dashboard == null ? null : Money(dashboard.VendorPaymentsCompleted),
                        "Review vendor payments by date");
            }
        }

        private static (Color Accent, string Value, string Detail) GetItemReportTileInfo(string key, ExecutiveKpiModel dashboard)
        {
            var blue = Color.FromArgb(41, 128, 185);
            var green = Color.FromArgb(39, 174, 96);
            var amber = Color.FromArgb(230, 126, 34);
            var purple = Color.FromArgb(143, 77, 179);
            var teal = Color.FromArgb(22, 160, 133);
            var culture = System.Globalization.CultureInfo.GetCultureInfo("en-IN");
            string Money(decimal value) => (value < 0 ? "-₹ " : "₹ ") + Math.Abs(value).ToString("N2", culture);

            switch (key)
            {
                case "StockListingReport":
                    return (blue, dashboard == null ? null : $"{dashboard.TotalStockItemCount:N0} items in stock",
                        dashboard == null ? "Stock quantities by item and unit" : $"{dashboard.TotalStockQuantity:N2} units in stock");
                case "ItemReport":
                    return (blue, null, "Item details, barcodes and units");
                case "StockReportAdv":
                    return (teal, dashboard == null ? null : $"{dashboard.NegativeStockItemCount:N0} negative stock items",
                        "Stock balances and valuation breakdown");
                case "AuditTrail":
                    return (purple, null, "Trace stock movements and item transactions");
                case "StockValuationReport":
                    return (green, dashboard == null ? null : Money(dashboard.TotalStockCostValue),
                        dashboard == null ? "Stock value at cost and retail" : $"At cost · Retail {Money(dashboard.TotalStockRetailValue)}");
                case "LowStockAlertReport":
                    return (amber, dashboard == null ? null : $"{dashboard.LowStockAlertCount:N0} items",
                        "Stock below the minimum level");
                case "StockAdjustmentReport":
                    return (purple, dashboard == null ? null : $"{dashboard.StockAdjustmentCount:N0} adjustments",
                        "Stock additions and deductions");
                case "StockAdjustmentAuditReport":
                    return (purple, null, "Review stock adjustment records");
                case "DatewiseStockAdjustmentReport":
                    return (teal, null, "Compare stock adjustments by date");
                case "DatewiseItemStockReport":
                    return (teal, null, "Track item stock balances by date");
                default:
                    return (amber, null, "Find items with no recent movement");
            }
        }

        #endregion

        #region Custom Status Bar (Image 3 Look)

        private Panel pnlCustomStatusBar;
        private Label lblUserVal;
        private Label lblDateVal;
        private Label lblVersionVal;

        private void InitializeCustomStatusBar()
        {
            try
            {
                if (statusStrip != null)
                {
                    statusStrip.Visible = false;
                }

                if (_Home_Toolbars_Dock_Area_Bottom != null)
                {
                    _Home_Toolbars_Dock_Area_Bottom.Visible = false;
                }

                // Remove dark 3D sunken border from MdiClient workspace using Win32 API
                RemoveMdiClientBorder();

                if (pnlCustomStatusBar != null)
                {
                    this.Controls.Remove(pnlCustomStatusBar);
                    pnlCustomStatusBar.Dispose();
                }

                pnlCustomStatusBar = new Panel
                {
                    Dock = DockStyle.Bottom,
                    Height = 22,
                    Padding = new Padding(4, 1, 6, 1)
                };

                pnlCustomStatusBar.Paint += (s, e) =>
                {
                    Rectangle rect = pnlCustomStatusBar.ClientRectangle;
                    if (rect.Width <= 0 || rect.Height <= 0) return;

                    using (LinearGradientBrush b = new LinearGradientBrush(
                        rect,
                        Color.FromArgb(195, 235, 255),
                        Color.FromArgb(150, 210, 250),
                        LinearGradientMode.Vertical))
                    {
                        e.Graphics.FillRectangle(b, rect);
                    }

                    // Soft sky-blue top line
                    using (Pen p = new Pen(Color.FromArgb(135, 198, 242), 1))
                    {
                        e.Graphics.DrawLine(p, 0, 0, pnlCustomStatusBar.Width, 0);
                    }
                };

                Font labelFont = new Font("Segoe UI", 8.25F, FontStyle.Regular);
                Font boxFont = new Font("Segoe UI", 8.25F, FontStyle.Regular);
                Color darkTextColor = Color.FromArgb(0, 30, 80);
                Color borderColor = Color.FromArgb(0, 145, 230);

                // Left Flow Panel
                FlowLayoutPanel leftFlow = new FlowLayoutPanel
                {
                    Dock = DockStyle.Left,
                    AutoSize = true,
                    AutoSizeMode = AutoSizeMode.GrowAndShrink,
                    BackColor = Color.Transparent,
                    WrapContents = false,
                    Margin = new Padding(0)
                };

                // 1. User
                Label lblUserHead = new Label
                {
                    Text = "User",
                    Font = labelFont,
                    ForeColor = darkTextColor,
                    AutoSize = true,
                    Margin = new Padding(2, 2, 2, 0)
                };

                Panel pnlUserBox = CreateStatusBox(out lblUserVal, 68, 17, borderColor, boxFont, darkTextColor);
                string currentUser = !string.IsNullOrWhiteSpace(SessionContext.UserName) 
                    ? SessionContext.UserName 
                    : (!string.IsNullOrWhiteSpace(DataBase.UserName) ? DataBase.UserName : "admin2");
                lblUserVal.Text = currentUser;

                // 2. Business Date (Textbox look without combobox dropdown arrow)
                Label lblDateHead = new Label
                {
                    Text = "Business Date",
                    Font = labelFont,
                    ForeColor = darkTextColor,
                    AutoSize = true,
                    Margin = new Padding(10, 2, 2, 0)
                };

                Panel pnlDateBox = CreateStatusBox(out lblDateVal, 85, 17, borderColor, boxFont, darkTextColor);
                lblDateVal.Text = DateTime.Now.ToString("dd-MMM-yyyy");

                leftFlow.Controls.Add(lblUserHead);
                leftFlow.Controls.Add(pnlUserBox);
                leftFlow.Controls.Add(lblDateHead);
                leftFlow.Controls.Add(pnlDateBox);

                // Right Flow Panel
                FlowLayoutPanel rightFlow = new FlowLayoutPanel
                {
                    Dock = DockStyle.Right,
                    AutoSize = true,
                    AutoSizeMode = AutoSizeMode.GrowAndShrink,
                    BackColor = Color.Transparent,
                    WrapContents = false,
                    Margin = new Padding(0)
                };

                // 3. SQL File Size (Accurate dynamic indicator box matching Image 2)
                Label lblSqlHead = new Label
                {
                    Text = "SQL File Size",
                    Font = labelFont,
                    ForeColor = darkTextColor,
                    AutoSize = true,
                    Margin = new Padding(2, 2, 2, 0)
                };

                Panel pnlSqlBox = new Panel
                {
                    Size = new Size(40, 17),
                    BackColor = Color.White,
                    Margin = new Padding(2, 1, 2, 0)
                };

                string sqlSizeText = "0.0 MB";
                float fillRatio = GetSqlDatabaseFillRatio(out sqlSizeText);

                ToolTip ttSql = new ToolTip();
                ttSql.SetToolTip(pnlSqlBox, $"SQL Database Size: {sqlSizeText}");
                ttSql.SetToolTip(lblSqlHead, $"SQL Database Size: {sqlSizeText}");

                pnlSqlBox.Paint += (s, e) =>
                {
                    if (pnlSqlBox.Width <= 0 || pnlSqlBox.Height <= 0) return;

                    using (Pen p = new Pen(borderColor, 1))
                    {
                        e.Graphics.DrawRectangle(p, 0, 0, pnlSqlBox.Width - 1, pnlSqlBox.Height - 1);
                    }

                    // Accurate dynamic blue vertical indicator bar calculated from real database size
                    int maxBarWidth = pnlSqlBox.Width - 4;
                    if (maxBarWidth <= 0) return;
                    int barWidth = Math.Max(1, (int)(maxBarWidth * fillRatio));
                    int barHeight = Math.Max(1, pnlSqlBox.Height - 4);

                    Rectangle fillRect = new Rectangle(2, 2, barWidth, barHeight);
                    if (fillRect.Width > 0 && fillRect.Height > 0)
                    {
                        using (LinearGradientBrush gb = new LinearGradientBrush(fillRect, Color.FromArgb(0, 160, 235), Color.FromArgb(0, 120, 200), LinearGradientMode.Vertical))
                        {
                            e.Graphics.FillRectangle(gb, fillRect);
                        }
                    }
                };

                // 4. Version
                lblVersionVal = new Label
                {
                    Text = "Nexoris Version ( version 2.00.00)",
                    Font = labelFont,
                    ForeColor = darkTextColor,
                    AutoSize = true,
                    Margin = new Padding(12, 2, 4, 0)
                };

                rightFlow.Controls.Add(lblSqlHead);
                rightFlow.Controls.Add(pnlSqlBox);
                rightFlow.Controls.Add(lblVersionVal);

                pnlCustomStatusBar.Controls.Add(leftFlow);
                pnlCustomStatusBar.Controls.Add(rightFlow);

                // Insert into Controls collection in correct z-order to prevent workspace overflow
                int statusIndex = statusStrip != null ? this.Controls.IndexOf(statusStrip) : -1;
                if (statusIndex >= 0)
                {
                    this.Controls.Add(pnlCustomStatusBar);
                    this.Controls.SetChildIndex(pnlCustomStatusBar, statusIndex);
                }
                else
                {
                    this.Controls.Add(pnlCustomStatusBar);
                    pnlCustomStatusBar.SendToBack();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error initializing custom status bar: {ex.Message}");
            }
        }

        private float GetSqlDatabaseFillRatio(out string sizeText)
        {
            sizeText = "0.0 MB";
            try
            {
                using (var baseRepo = new Repository.BaseRepostitory())
                using (var conn = (System.Data.SqlClient.SqlConnection)baseRepo.DataConnection)
                {
                    if (conn.State == System.Data.ConnectionState.Closed) conn.Open();
                    string sql = "SELECT ISNULL(SUM(size * 8.0 / 1024), 0) FROM sys.database_files";
                    using (var cmd = new System.Data.SqlClient.SqlCommand(sql, conn))
                    {
                        var val = cmd.ExecuteScalar();
                        if (val != null && val != DBNull.Value)
                        {
                            double dbSizeMB = Convert.ToDouble(val);
                            sizeText = $"{dbSizeMB:N1} MB";
                            double maxLimitMB = 10240.0; // SQL Express 10GB limit
                            float ratio = (float)(dbSizeMB / maxLimitMB);
                            return Math.Max(0.15f, Math.Min(1.0f, ratio));
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error querying database size: {ex.Message}");
            }
            return 0.15f;
        }

        private Panel CreateStatusBox(out Label lblVal, int width, int height, Color borderColor, Font font, Color textColor)
        {
            Panel box = new Panel
            {
                Size = new Size(width, height),
                BackColor = Color.White,
                Margin = new Padding(2, 1, 2, 0)
            };

            box.Paint += (s, e) =>
            {
                using (Pen p = new Pen(borderColor, 1))
                {
                    e.Graphics.DrawRectangle(p, 0, 0, box.Width - 1, box.Height - 1);
                }
            };

            lblVal = new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = font,
                ForeColor = textColor,
                BackColor = Color.Transparent
            };

            box.Controls.Add(lblVal);
            return box;
        }

        #region Win32 MdiClient Border Removal

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_CLIENTEDGE = 0x00000200;
        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOMOVE = 0x0002;
        private const uint SWP_NOZORDER = 0x0004;
        private const uint SWP_FRAMECHANGED = 0x0020;

        private void RemoveMdiClientBorder()
        {
            try
            {
                foreach (Control c in this.Controls)
                {
                    MdiClient mdi = c as MdiClient;
                    if (mdi != null)
                    {
                        int style = GetWindowLong(mdi.Handle, GWL_EXSTYLE);
                        if ((style & WS_EX_CLIENTEDGE) != 0)
                        {
                            SetWindowLong(mdi.Handle, GWL_EXSTYLE, style & ~WS_EX_CLIENTEDGE);
                            SetWindowPos(mdi.Handle, IntPtr.Zero, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOZORDER | SWP_FRAMECHANGED);
                        }
                    }
                }
            }
            catch { }
        }

        #endregion

        #endregion

        private void ultraTabSharedControlsPage1_Paint(object sender, PaintEventArgs e)
        {

        }


        /// Public helper method to open any Form type dynamically in Home tabs or dialogs.
        /// </summary>
        public void OpenFormByType(Type formType, string formTitle = null)
        {
            if (formType == null || !typeof(Form).IsAssignableFrom(formType))
                return;

            try
            {
                string tabName = string.IsNullOrEmpty(formTitle) 
                    ? PosBranch_Win.DialogBox.FrmFormSearch.GetFriendlyFormName(formType) 
                    : formTitle;

                if (!SessionContext.IsAdmin &&
                    !SessionContext.CanView(tabName) &&
                    !SessionContext.CanView(ResolveCanonicalPermissionKey(tabName)) && !SessionContext.CanView(formType.Name) && !SessionContext.CanView(ResolveCanonicalPermissionKey(formType.Name)))
                {
                    MessageBox.Show($"Access Denied: You do not have permission to access '{tabName}'. Please contact your administrator.",
                        "Access Denied", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // Ensure single form instance across open tabs
                foreach (Infragistics.Win.UltraWinTabControl.UltraTab tab in tabControlMain.Tabs)
                {
                    if (tab.TabPage.Controls.Count > 0 && formType.IsInstanceOfType(tab.TabPage.Controls[0]))
                    {
                        Form existingForm = tab.TabPage.Controls[0] as Form;
                        if (existingForm != null && !existingForm.IsDisposed)
                        {
                            tabControlMain.SelectedTab = tab;
                            existingForm.BringToFront();
                            existingForm.Focus();
                            if (existingForm is PosBranch_Win.Master.frmItemMasterNew itemMaster)
                            {
                                itemMaster.FocusBarcodeBox();
                            }
                            return;
                        }
                    }
                }

                if (formType.Namespace != null && formType.Namespace.Contains("DialogBox"))
                {
                    Form dialogInstance = (Form)Activator.CreateInstance(formType);
                    dialogInstance.StartPosition = FormStartPosition.CenterScreen;
                    dialogInstance.ShowDialog(this);
                }
                else
                {
                    Form formInstance = (Form)Activator.CreateInstance(formType);
                    OpenFormInTabSafe(formInstance, tabName);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error opening form by type: {ex.Message}");
                MessageBox.Show($"Error opening form: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }


        /// Universal method that translates Home, Ribbon, ExplorerBar, StatusStrip, all tabbed forms, MDI children, and standalone dialogs
        /// </summary>
        public void ApplyLanguageToAllForms()
        {
            try
            {
                // 1. Translate Home form controls
                LanguageManager.ApplyLanguageToForm(this);

                // 2. Translate Ribbon
                if (this.ultraToolbarsManager1 != null)
                {
                    LanguageManager.ApplyLanguageToRibbon(this.ultraToolbarsManager1);
                }

                // 3. Translate Side Menu ExplorerBar
                if (this.ultraExplorerBarSideMenu != null)
                {
                    LanguageManager.ApplyLanguageToExplorerBar(this.ultraExplorerBarSideMenu);
                }

                // 4. Translate Report Navigator ExplorerBar
                if (this.ultraExplorerBarReportNavigator != null)
                {
                    LanguageManager.ApplyLanguageToExplorerBar(this.ultraExplorerBarReportNavigator);
                }

                // 5. Translate any status strip or status bar controls on Home if present
                foreach (Control ctrl in this.Controls)
                {
                    if (ctrl is StatusStrip ss)
                    {
                        foreach (ToolStripItem item in ss.Items)
                        {
                            if (item != null && !string.IsNullOrWhiteSpace(item.Text))
                            {
                                item.Text = LanguageManager.GetString(item.Text, item.Text);
                            }
                        }
                    }
                }

                // 6. Translate all active tab pages and embedded child forms
                if (this.tabControlMain != null && this.tabControlMain.Tabs != null)
                {
                    foreach (Infragistics.Win.UltraWinTabControl.UltraTab tab in this.tabControlMain.Tabs)
                    {
                        if (tab != null && !string.IsNullOrWhiteSpace(tab.Text))
                        {
                            tab.Text = LanguageManager.GetString(tab.Text, tab.Text);
                        }
                        if (tab?.TabPage != null)
                        {
                            foreach (Control c in tab.TabPage.Controls)
                            {
                                if (c is Form childForm && !childForm.IsDisposed)
                                {
                                    LanguageManager.ApplyLanguageToForm(childForm);
                                }
                            }
                        }
                    }
                }

                // 7. Translate MDI Children
                if (this.MdiChildren != null)
                {
                    foreach (Form mdiChild in this.MdiChildren)
                    {
                        if (mdiChild != null && !mdiChild.IsDisposed)
                        {
                            LanguageManager.ApplyLanguageToForm(mdiChild);
                        }
                    }
                }

                // 8. Translate all Application.OpenForms
                foreach (Form openForm in Application.OpenForms.Cast<Form>().ToList())
                {
                    if (openForm != null && !openForm.IsDisposed && openForm != this)
                    {
                        LanguageManager.ApplyLanguageToForm(openForm);
                    }
                }

                this.Refresh();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in Home.ApplyLanguageToAllForms: {ex.Message}");
            }
        }
    }

    /// <summary>
    /// Host window for floating/detached tab forms so users can move forms anywhere on screen or across multiple monitors.
    /// </summary>
    public class FloatingTabHostForm : Form
    {
        private readonly Home _home;
        private readonly Form _hostedForm;
        private readonly string _tabText;
        private readonly string _tabKey;
        private readonly object _tag;
        private bool _isDockingBack = false;

        public Form HostedForm => _hostedForm;

        public FloatingTabHostForm(Home home, Form hostedForm, string tabText, string tabKey, object tag)
        {
            _home = home;
            _hostedForm = hostedForm;
            _tabText = tabText;
            _tabKey = tabKey;
            _tag = tag;

            InitializeHost();
        }

        private void InitializeHost()
        {
            this.Text = $"{_tabText} - Nexoris";
            int initialWidth = Math.Max(1024, _hostedForm.Width + 24);
            int initialHeight = Math.Max(700, _hostedForm.Height + 70);
            this.Size = new Size(initialWidth, initialHeight);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.ShowInTaskbar = true;
            this.Icon = _home?.Icon;

            // Docking banner at top
            var topPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 36,
                BackColor = Color.FromArgb(235, 244, 255),
                Padding = new Padding(10, 4, 10, 4)
            };

            var titleLabel = new Label
            {
                Text = $"📄 {_tabText}",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(0, 70, 150),
                AutoSize = true,
                Location = new Point(10, 8)
            };

            var btnDock = new Button
            {
                Text = "📌 Dock Back to Tabs",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                BackColor = Color.FromArgb(0, 120, 215),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(160, 26),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(topPanel.Width - 170, 5),
                Cursor = Cursors.Hand
            };
            btnDock.FlatAppearance.BorderSize = 0;
            btnDock.Click += (s, e) => DockBack();

            topPanel.Resize += (s, e) =>
            {
                btnDock.Location = new Point(topPanel.Width - 170, 5);
            };

            topPanel.Controls.Add(titleLabel);
            topPanel.Controls.Add(btnDock);

            // Container for hosted form
            var contentPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White
            };

            this.Controls.Add(contentPanel);
            this.Controls.Add(topPanel);

            // Place hosted form inside content panel
            _hostedForm.TopLevel = false;
            _hostedForm.FormBorderStyle = FormBorderStyle.None;
            _hostedForm.Dock = DockStyle.Fill;
            _hostedForm.Visible = true;
            contentPanel.Controls.Add(_hostedForm);
            _hostedForm.BringToFront();

            this.FormClosing += FloatingTabHostForm_FormClosing;
        }

        public void DockBack()
        {
            if (_isDockingBack) return;
            _isDockingBack = true;

            var contentPanel = this.Controls.OfType<Panel>().FirstOrDefault(p => p.Dock == DockStyle.Fill);
            if (contentPanel != null)
            {
                contentPanel.Controls.Remove(_hostedForm);
            }

            _home?.RemoveFloatingHost(this);
            this.Close();
            _home?.DockFormBack(_hostedForm, _tabText, _tabKey, _tag);
        }

        private void FloatingTabHostForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (!_isDockingBack)
            {
                try
                {
                    if (!_hostedForm.IsDisposed)
                    {
                        _hostedForm.Close();
                        _hostedForm.Dispose();
                    }
                }
                catch { }
                _home?.RemoveFloatingHost(this);
            }
        }
    }
}
