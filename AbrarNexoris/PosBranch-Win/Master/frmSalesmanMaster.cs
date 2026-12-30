using Infragistics.Win;
using Infragistics.Win.UltraWinGrid;
using Infragistics.Win.UltraWinEditors;
using Infragistics.Win.UltraWinTabControl;
using Infragistics.Win.Misc;
using PosBranch_Win.Reports.FinancialReports;
using System.Collections.Generic;
using static PosBranch_Win.Reports.FinancialReports.FinancialReportGrid;
using ModelClass;
using ModelClass.Master;
using Repository.MasterRepositry;
using System;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace PosBranch_Win.Master
{
    public class frmSalesmanMaster : Form
    {
        private readonly UltraComboEditor salesman = Combo(200);
        private readonly UltraTextEditor name = TextEditor(190);
        private readonly UltraTextEditor phone = TextEditor(130);
        private readonly UltraComboEditor linkedUser = Combo(170);
        private readonly UltraDateTimeEditor joined = DateEditor(DateTime.Today);
        private readonly UltraNumericEditor commission = Rate();
        private readonly UltraNumericEditor incentive = Rate();
        private readonly UltraNumericEditor target = Number(1000000000, 2, 125);
        private readonly UltraCheckEditor active = Check("Active");
        private readonly UltraCheckEditor showCancelled = new UltraCheckEditor { Text = "Show cancelled", AutoSize = true };
        private readonly UltraTextEditor ruleItemName = TextEditor(190);
        private readonly UltraDateTimeEditor from = DateEditor(new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1));
        private readonly UltraDateTimeEditor to = DateEditor(DateTime.Today);
        private readonly UltraComboEditor destination = Combo(175);
        private readonly UltraTextEditor assignmentItem = TextEditor(225);
        private long assignmentItemId;
        private readonly UltraNumericEditor quantity = Number(1000000000, 4, 130);
        private readonly UltraTextEditor remarks = TextEditor(250);
        private readonly UltraGrid items = Grid();
        private readonly UltraGrid activity = Grid();
        private readonly UltraGrid sales = Grid();
        private readonly UltraGrid returns = Grid();
        private readonly UltraGrid adjustments = Grid();
        private readonly UltraGrid earnings = Grid();
        private readonly UltraGrid settlements = Grid();
        private readonly UltraGrid rules = Grid();
        private readonly UltraGrid allocation = Grid();
        private readonly UltraComboEditor ruleScope = Combo(110);
        private readonly UltraNumericEditor ruleKey = Number(int.MaxValue, 0, 100);
        private readonly UltraNumericEditor ruleCommission = Rate();
        private readonly UltraNumericEditor ruleIncentive = Rate();
        private readonly UltraCheckEditor ruleActive = Check("Active");
        private readonly bool reportOnly;
        private readonly UltraTabControl tabs = new UltraTabControl { Dock = DockStyle.Fill };
        private readonly Dictionary<UltraGrid, FinancialReportGrid> gridThemes = new Dictionary<UltraGrid, FinancialReportGrid>();
        private static readonly HashSet<string> HiddenGridKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "ActivityMovementId", "LineNo", "LineNumber", "SlNo", "FinYearId", "ItemId", "SalesmanId", "UserId"
        };
        private readonly FlowLayoutPanel dashboard = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, WrapContents = true };
        private readonly UltraGrid moving = Grid();
        private readonly UltraGrid dashboardDetailGrid = Grid();
        private readonly UltraTab dashboardDetailTab;
        private Dictionary<string, DataTable> dashboardDetails;
        private const string HeldDetails = "Held Quantity";
        private const string SoldDetails = "Sold Quantity by Item";
        private const string NetSalesDetails = "Net Sales by Item";
        private UltraLabel[] itemStockTiles = Array.Empty<UltraLabel>();
        private UltraGrid highlightedGrid;
        private Action restoreDashboardHighlight;
        private readonly UltraLabel totals = new UltraLabel { Height = 30, Padding = new Size(8, 4), Font = new Font("Tahoma", 9, FontStyle.Bold) };
        private DataTable people;
        private int selectedId;
        private bool selectedCancelled;
        private bool binding;
        private int reportVersion;
        private bool reportLoading;
        private readonly long? itemFilter;

        public frmSalesmanMaster() : this(null, false) { }

        protected frmSalesmanMaster(long? itemId, bool readOnly)
        {
            itemFilter = itemId;
            reportOnly = readOnly;
            Text = reportOnly ? "Salesman Stock Report" : "Salesman Master";
            BackColor = Color.FromArgb(214, 230, 240);
            Font = new Font("Tahoma", 9);
            KeyPreview = true;
            KeyDown += (sender, args) =>
            {
                if (TryFocusGridForArrow(args.KeyData))
                {
                    args.Handled = true;
                    args.SuppressKeyPress = true;
                }
            };
            tabs.UseAppStyling = false;
            tabs.UseOsThemes = DefaultableBoolean.False;
            tabs.Appearance.BackColor = BackColor;
            tabs.ActiveTabAppearance.BackColor = Color.FromArgb(235, 243, 255);
            tabs.ActiveTabAppearance.ForeColor = ControlTextColor;
            totals.Appearance.BackColor = GridHeaderBlue;
            totals.Appearance.ForeColor = Color.White;

            var filters = Flow();
            filters.Controls.AddRange(new Control[] { Field("Salesman", salesman), Field("From", from), Field("To", to),
                Button("View Grid", RefreshData) });
            if (!reportOnly)
            {
                showCancelled.UseAppStyling = false;
                showCancelled.Appearance.ForeColor = ControlTextColor;
                filters.Controls.AddRange(new Control[] { showCancelled, Button("New salesman", RibbonClear), Button("Save profile", SaveProfile) });
                showCancelled.CheckedChanged += (sender, args) => Run(LoadPeople);
            }
            var profile = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = true, AutoScroll = true, Padding = new Padding(12), BackColor = Color.FromArgb(214, 229, 241) };
            var joiningField = Field("Joining Date", joined);
            profile.Controls.AddRange(new Control[] { Field("Name", name), Field("Linked User", linkedUser), Field("Phone", phone),
                joiningField, Field("Commission %", commission), Field("Incentive %", incentive),
                Field("Sales Target", target), active });
            profile.SetFlowBreak(joiningField, true);
            if (itemFilter.HasValue) AddTab(tabs, "Item stock by salesman", allocation);
            if (!reportOnly) AddTab(tabs, "General", profile);
            var dashboardPage = new Panel { Dock = DockStyle.Fill };
            dashboardPage.Controls.Add(GridPanel(moving, "Dashboard"));
            dashboardPage.Controls.Add(dashboard);
            AddTab(tabs, "Dashboard", dashboardPage);
            AddTab(tabs, "Dashboard Details", dashboardDetailGrid);
            dashboardDetailTab = tabs.Tabs["Dashboard Details"];
            dashboardDetailTab.Visible = false;
            dashboardDetailGrid.DoubleClickRow += (sender, args) =>
            {
                if (args.Row?.IsDataRow == true && args.Row.Cells.Exists("SourceType"))
                    OpenDocument(sender, args);
            };
            var stockPanel = new Panel { Dock = DockStyle.Fill };
            var transfer = Flow();
            assignmentItem.ReadOnly = true;
            var assignButton = Button("Assign from general", () => Transfer(0, selectedId));
            var categoryButton = Button("Assign CATEGORY", () => AssignClassification(false));
            transfer.Controls.AddRange(new Control[] { Button("Load Item", PickAssignedItem), Field("Item", assignmentItem),
                Field("Quantity (base unit)", quantity), assignButton,
                Button("Assign GROUP", () => AssignClassification(true)),
                categoryButton,
                Field("Transfer to", destination), Field("Remarks", remarks),
                Button("Transfer / return", () => Transfer(selectedId, SelectedAccount(destination))), Button("Remove Item", RemoveAssignedItem), Button("Edit Qty", () => ChangeAssignedQty(false)),
                Button("Add Qty", () => ChangeAssignedQty(true)), Button("STOCK ADJUSTMENT", OpenAdjustment), Button("Record physical count", RecordCount), Button("Go to Purchase", GoToPurchase) });
            transfer.SetFlowBreak(categoryButton, true);
            stockPanel.Controls.Add(GridPanel(items, "AssignedItems"));
            if (!reportOnly) stockPanel.Controls.Add(transfer);
            AddTab(tabs, "Assigned Items", stockPanel);
            AddTab(tabs, "Stock Activity", activity);
            AddTab(tabs, "Sales", sales);
            AddTab(tabs, "Sales Return", returns);
            AddTab(tabs, "Adjustments", adjustments);
            AddTab(tabs, "Commission & Incentives", earnings);
            var settlementPanel = new Panel { Dock = DockStyle.Fill };
            settlementPanel.Controls.Add(GridPanel(settlements, "Settlement"));
            if (!reportOnly)
            {
                var settlementActions = Flow();
                settlementActions.Controls.Add(Button("Record Physical Count", RecordSettlementCount));
                settlementActions.Controls.Add(Label("Pending counts use current assigned stock. Recorded counts retain their original system quantity."));
                settlementPanel.Controls.Add(settlementActions);
            }
            AddTab(tabs, "Settlement", settlementPanel);
            if (!reportOnly)
            {
                var rulePanel = new Panel { Dock = DockStyle.Fill };
                var ruleActions = Flow();
                ruleScope.Items.Add("Item");
                ruleScope.Items.Add("Category");
                ruleScope.SelectedIndex = 0;
                ruleItemName.ReadOnly = true;
                ruleScope.ValueChanged += (sender, args) => ruleItemName.Text = string.Empty;
                ruleKey.ValueChanged += (sender, args) => ruleItemName.Text = string.Empty;
                ruleActions.Controls.AddRange(new Control[] { Field("Rule scope", ruleScope), Field("Item / category ID", ruleKey),
                    Button("Load Item", PickRuleItem), ruleItemName,
                    Field("Commission %", ruleCommission), Field("Incentive %", ruleIncentive), ruleActive,
                    Button("Save rule", SaveRule), Button("Remove Rule", RemoveRule) });
                rulePanel.Controls.Add(GridPanel(rules, "EarningRules"));
                rulePanel.Controls.Add(ruleActions);
                AddTab(tabs, "Earning Rules", rulePanel);
                rules.DoubleClickRow += (s, e) =>
                {
                    if (!e.Row.IsDataRow) return;
                    bool itemRule = e.Row.Cells["ItemId"].Value != DBNull.Value;
                    ruleScope.SelectedIndex = itemRule ? 0 : 1;
                    ruleKey.Value = Convert.ToDecimal(e.Row.Cells[itemRule ? "ItemId" : "CategoryId"].Value);
                    ruleItemName.Text = itemRule ? Convert.ToString(e.Row.Cells["ItemName"].Value) : string.Empty;
                    ruleCommission.Value = Convert.ToDecimal(e.Row.Cells["CommissionPercent"].Value);
                    ruleIncentive.Value = Convert.ToDecimal(e.Row.Cells["IncentivePercent"].Value);
                    ruleActive.Checked = Convert.ToBoolean(e.Row.Cells["IsActive"].Value);
                };
            }
            Controls.Add(tabs);
            Controls.Add(totals);
            totals.Dock = DockStyle.Top;
            Controls.Add(filters);
            salesman.ValueChanged += (s, e) => { if (!binding) SelectSalesman(); };
            Load += (s, e) => Run(() =>
            {
                using (var repository = new SalesmanRepository()) repository.EnsureInstalled();
                LoadPeople();
            });
            moving.AfterRowActivate += (s, e) => UpdateItemStockTiles(moving.ActiveRow);
            moving.ClickCell += (s, e) => UpdateItemStockTiles(e.Cell.Row);
            moving.AfterRowFilterChanged += (s, e) => UpdateItemStockTiles(moving.ActiveRow);
            items.AfterRowActivate += (s, e) =>
            {
                if (items.ActiveRow == null || !items.ActiveRow.IsDataRow) return;
                var row = items.ActiveRow;
                SelectAssignmentItem(Convert.ToInt64(row.Cells["ItemId"].Value), Convert.ToString(row.Cells["ItemName"].Value),
                    Convert.ToDecimal(row.Cells["GeneralStock"].Value));
            };
            items.DoubleClickRow += (s, e) =>
            {
                if (e.Row == null || !e.Row.IsDataRow) return;
                long id = Convert.ToInt64(e.Row.Cells["ItemId"].Value);
                using (var repository = new SalesmanRepository())
                using (DataSet data = repository.Report(selectedId, from.DateTime, to.DateTime, id))
                    BindGrid(activity, data.Tables[1].Copy());
                tabs.SelectedTab = tabs.Tabs.Cast<UltraTab>().First(page => page.Text == "Stock Activity");
            };
            FormClosing += (s, e) => { foreach (var theme in gridThemes.Values) theme.SaveLayout(); };
            activity.DoubleClickRow += OpenDocument;
            sales.DoubleClickRow += OpenDocument;
            returns.DoubleClickRow += OpenDocument;
            adjustments.DoubleClickRow += OpenDocument;
        }

        private static UltraComboEditor Combo(int width)
        {
            var editor = new UltraComboEditor { Width = width };
            StyleFilterCombo(editor, true);
            return editor;
        }

        private static UltraTextEditor TextEditor(int width)
        {
            var editor = new UltraTextEditor { Width = width, UseAppStyling = false, UseOsThemes = DefaultableBoolean.False,
                DisplayStyle = EmbeddableElementDisplayStyle.Office2013, BorderStyle = UIElementBorderStyle.Solid };
            editor.Appearance.BackColor = ControlBackColor;
            editor.Appearance.BorderColor = SkyBlueOutline;
            editor.Appearance.ForeColor = ControlTextColor;
            editor.Font = new Font("Tahoma", 10);
            return editor;
        }

        private static UltraNumericEditor Number(decimal max, int decimals, int width)
        {
            var editor = new UltraNumericEditor { Width = width, NumericType = NumericType.Decimal, MinValue = 0m, MaxValue = max,
                MaskInput = decimals == 0 ? "{LOC}nnnnnnnnnn" : "{double:10." + decimals + "}", PromptChar = ' ', Value = 0m,
                AlwaysInEditMode = true, SpinButtonDisplayStyle = Infragistics.Win.ButtonDisplayStyle.Always,
                SpinButtonAlignment = ButtonAlignment.Right, SpinIncrement = 1m,
                ButtonStyle = UIElementButtonStyle.Office2003ToolbarButton,
                UseAppStyling = false, UseOsThemes = DefaultableBoolean.False,
                DisplayStyle = EmbeddableElementDisplayStyle.Office2013, BorderStyle = UIElementBorderStyle.Solid };
            editor.Appearance.BackColor = ControlBackColor;
            editor.Appearance.ForeColor = ControlTextColor;
            editor.Appearance.BorderColor = SkyBlueOutline;
            editor.Font = new Font("Tahoma", 10);
            editor.Enter += (sender, args) =>
            {
                editor.BeginInvoke(new Action(() =>
                {
                    if (!editor.IsDisposed && editor.ContainsFocus)
                        editor.SelectAll();
                }));
            };
            return editor;
        }

        private static UltraNumericEditor Rate() => Number(100, 4, 100);

        private static UltraDateTimeEditor DateEditor(DateTime value)
        {
            var editor = new UltraDateTimeEditor { Width = 115, Value = value, FormatString = "dd/MM/yyyy", MaskInput = "{date}" };
            StyleDateEditor(editor);
            return editor;
        }

        private static UltraCheckEditor Check(string text)
        {
            var editor = new UltraCheckEditor { Text = text, Checked = true, AutoSize = true, UseAppStyling = false,
                UseOsThemes = DefaultableBoolean.False };
            editor.Appearance.ForeColor = ControlTextColor;
            editor.Font = new Font("Tahoma", 9);
            return editor;
        }

        private static UltraLabel Label(string text)
        {
            var label = new UltraLabel { Text = text, AutoSize = true, Padding = new Size(4, 4) };
            StyleLabel(label);
            return label;
        }

        private static Control Field(string caption, Control editor)
        {
            var field = new FlowLayoutPanel
            {
                AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = false,
                Margin = new Padding(3), BackColor = Color.Transparent
            };
            field.Controls.Add(Label(caption));
            field.Controls.Add(editor);
            return field;
        }

        private static FlowLayoutPanel Flow() => new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, WrapContents = true,
            Padding = new Padding(5), BackColor = ActionPanelBackColor };

        private static UltraButton Button(string text, Action action)
        {
            var button = new UltraButton { Text = text, Width = Math.Max(95, TextRenderer.MeasureText(text, SystemFonts.DefaultFont).Width + 28), Height = 28 };
            StyleClassicButton(button);
            button.Click += (s, e) => action();
            return button;
        }

        private static UltraGrid Grid() => new UltraGrid { Dock = DockStyle.Fill };

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            return TryFocusGridForArrow(keyData) || base.ProcessCmdKey(ref msg, keyData);
        }

        private bool TryFocusGridForArrow(Keys keyData)
        {
            if (keyData != Keys.Up && keyData != Keys.Down && keyData != Keys.Left && keyData != Keys.Right)
                return false;
            if (reportLoading || !tabs.Enabled || tabs.SelectedTab == null) return false;

            var page = tabs.SelectedTab.TabPage;
            var grid = gridThemes.Keys.FirstOrDefault(candidate => page.Contains(candidate));
            if (grid == null || !grid.CanFocus || grid.ContainsFocus) return false;

            // Arrow keys retain their normal editing behavior when an input editor owns focus.
            Control focused = FindFocusedControl(this);
            for (Control control = focused; control != null && control != this; control = control.Parent)
            {
                if (control is UltraTextEditor || control is UltraNumericEditor || control is UltraDateTimeEditor ||
                    control is UltraComboEditor || control is TextBoxBase || control is ComboBox)
                    return false;
            }

            grid.Focus();
            if (grid.ActiveRow == null || !grid.ActiveRow.IsDataRow || grid.ActiveRow.Hidden || grid.ActiveRow.IsFilteredOut)
            {
                var visible = grid.Rows.Cast<UltraGridRow>().Where(candidate => candidate.IsDataRow && !candidate.Hidden && !candidate.IsFilteredOut);
                var row = keyData == Keys.Up ? visible.LastOrDefault() : visible.FirstOrDefault();
                if (row != null)
                {
                    row.Activate();
                    grid.ActiveRowScrollRegion?.ScrollRowIntoView(row);
                }
            }
            return grid.ContainsFocus;
        }

        private static Control FindFocusedControl(Control root)
        {
            if (root.Focused) return root;
            foreach (Control child in root.Controls)
                if (child.ContainsFocus) return FindFocusedControl(child);
            return null;
        }

        private Control GridPanel(UltraGrid grid, string key)
        {
            var panel = new Panel { Dock = DockStyle.Fill, BackColor = BackColor };
            var footer = new UltraPanel { Dock = DockStyle.Bottom, Height = 27 };
            footer.Appearance.BackColor = GridHeaderBlue;
            footer.Appearance.BorderColor = GridFooterBorder;
            var theme = new FinancialReportGrid(this, grid, footer, () => Text + "_" + key,
                "StockValue", "AssignedQty", "FirstAssignedQty", "SoldQty", "ReturnedQty", "AdjustmentQty", "AssignedStock",
                "HeldQty", "AvailableQty", "StockIn", "StockOut", "SalesValue", "TaxAmt", "TotalSales", "ReturnValue", "NetSales", "NetQty", "CostValue", "Profit", "Commission", "Incentive");
            gridThemes.Add(grid, theme);
            theme.Initialize();
            grid.BackColor = BackColor;
            grid.DisplayLayout.Appearance.BackColor = BackColor;
            grid.DisplayLayout.Override.RowSelectorWidth = 20;
            grid.DisplayLayout.Override.MinRowHeight = 19;
            grid.DisplayLayout.Override.DefaultRowHeight = 19;
            grid.InitializeLayout += (sender, args) =>
            {
                if (args.Layout.Bands.Count == 0) return;
                var band = args.Layout.Bands[0];
                foreach (UltraGridColumn column in band.Columns)
                {
                    string caption = System.Text.RegularExpressions.Regex.Replace(column.Key, "(?<=[a-z])(?=[A-Z])", " ");
                    if (column.Key == "TargetAchievement") caption = "Target Achievement %";
                    if (HiddenGridKeys.Contains(column.Key))
                    {
                        column.Hidden = true;
                        column.ExcludeFromColumnChooser = ExcludeFromColumnChooser.True;
                        continue;
                    }
                    if (grid == adjustments && column.Key == "SalesmanName") caption = "Stock Source";
                    if (column.Key == "FirstAssignedQty") caption = "First Assigned Qty";
                    if (column.Key == "AssignedQty" && band.Columns.Exists("FirstAssignedQty")) caption = "Assigned Qty (Period)";
                    if (column.Key == "ActivityAction") caption = "Action";
                    if (column.Key == "UserName") caption = "User Name";
                    if (column.Key == "CounterName") caption = "Counter";
                    if (column.Key == "TaxPercent") caption = "Tax %";
                    if (column.Key == "TaxAmt") caption = "Tax Amount";
                    if (column.Key == "TotalSales") caption = "Total Sales (Incl. Tax)";
                    if (grid == dashboardDetailGrid)
                    {
                        if (column.Key == "SourceType")
                        {
                            column.Hidden = true;
                            column.ExcludeFromColumnChooser = ExcludeFromColumnChooser.True;
                            continue;
                        }
                        if (column.Key == "DocumentId") caption = "Held Bill No";
                        if (column.Key == "AverageUnitPrice") caption = "Avg Sale Price";
                    }
                    bool numeric = column.DataType == typeof(decimal) || column.DataType == typeof(double) || column.DataType == typeof(int) || column.DataType == typeof(long);
                    int width = column.Key == "ItemName" || column.Key == "Reason" || column.Key == "Remarks" ? 200
                        : column.Key == "Unit" ? 70 : column.Key == "Barcode" ? 115
                        : column.Key.EndsWith("Id", StringComparison.OrdinalIgnoreCase) ? 80 : numeric ? 108 : 145;
                    theme.ConfigureGridColumn(band, column.Key, caption, width,
                        column.DataType == typeof(decimal) || column.DataType == typeof(double) ? "0.####" :
                        column.Key == "HeldOn" ? "dd-MMM-yyyy HH:mm" : null,
                        numeric ? HAlign.Right : HAlign.Left, column.Header.VisiblePosition);
                }
                theme.ApplySavedLayout();
                if (grid == items && band.Columns.Exists("Select"))
                {
                    band.Override.AllowUpdate = DefaultableBoolean.True;
                    band.Override.CellClickAction = CellClickAction.Edit;
                    foreach (UltraGridColumn column in band.Columns) column.CellActivation = Activation.NoEdit;
                    var check = band.Columns["Select"];
                    check.Hidden = false;
                    check.Header.Caption = "✓";
                    check.Header.VisiblePosition = 0;
                    check.Width = 45;
                    check.Style = Infragistics.Win.UltraWinGrid.ColumnStyle.CheckBox;
                    check.CellActivation = Activation.AllowEdit;
                    if (band.Columns.Exists("AvailableQty"))
                        band.Columns["AvailableQty"].Header.VisiblePosition = 3;
                }
            };
            if (grid == items)
                grid.InitializeRow += (sender, args) =>
                {
                    foreach (string keyName in new[] { "AvailableQty", "GeneralStock" })
                    {
                        if (!args.Row.Cells.Exists(keyName)) continue;
                        var cell = args.Row.Cells[keyName];
                        if (cell.Value != DBNull.Value && Convert.ToDecimal(cell.Value) <= 10)
                        {
                            cell.Appearance.BackColor = Color.MistyRose;
                            cell.Appearance.ForeColor = Color.DarkRed;
                            cell.Appearance.FontData.Bold = DefaultableBoolean.True;
                        }
                        else cell.Appearance.Reset();
                    }
                };
            if (grid == settlements)
                grid.InitializeRow += (sender, args) =>
                {
                    if (!args.Row.Cells.Exists("Status")) return;
                    var cell = args.Row.Cells["Status"];
                    string status = Convert.ToString(cell.Value);
                    cell.Appearance.BackColor = status == "Pending Count" ? Color.LemonChiffon :
                        status == "Matched" ? Color.Honeydew : Color.MistyRose;
                    cell.Appearance.ForeColor = status == "Matched" ? Color.DarkGreen :
                        status == "Pending Count" ? Color.DarkBlue : Color.DarkRed;
                };
            panel.Controls.Add(grid);
            panel.Controls.Add(footer);
            return panel;
        }

        private void BindGrid(UltraGrid grid, object data)
        {
            if (highlightedGrid == grid) ClearDashboardHighlight();
            if (gridThemes.TryGetValue(grid, out FinancialReportGrid theme)) theme.BindData(data);
            else grid.DataSource = data;
        }

        private void AddTab(UltraTabControl control, string title, Control content)
        {
            var tab = control.Tabs.Add(title, title);
            tab.Appearance.BackColor = ButtonBlueTop;
            tab.Appearance.BackColor2 = ButtonBlueBottom;
            tab.Appearance.BackGradientStyle = GradientStyle.Vertical;
            tab.Appearance.ForeColor = ButtonTextBlue;
            if (content is UltraGrid grid) content = GridPanel(grid, title);
            content.Dock = DockStyle.Fill;
            tab.TabPage.Controls.Add(content);
        }

        private void LoadPeople()
        {
            binding = true;
            try
            {
                using (var repository = new SalesmanRepository())
                {
                    people = repository.GetSalesmen(reportOnly || showCancelled.Checked);
                    people.Columns.Add("DisplayName", typeof(string));
                    foreach (DataRow person in people.Rows)
                        person["DisplayName"] = Convert.ToString(person["SalesmanName"]) + (Convert.ToBoolean(person["CancelFlag"]) ? " (Cancelled)" : "");
                    linkedUser.Items.Clear();
                    linkedUser.Items.Add(0, "No linked user");
                    if (!reportOnly)
                    {
                        foreach (DataRow user in repository.GetLinkableUsers().Rows)
                            linkedUser.Items.Add(Convert.ToInt32(user["UserId"]), Convert.ToString(user["UserName"]));
                    }
                    linkedUser.Value = 0;
                }
                salesman.DisplayMember = "DisplayName";
                salesman.ValueMember = "SalesmanId";
                salesman.DataSource = people;
                var accounts = people.Clone();
                DataRow general = accounts.NewRow();
                general["SalesmanId"] = 0;
                general["SalesmanName"] = "General Stock";
                accounts.Rows.Add(general);
                foreach (DataRow row in people.Rows)
                    if (Convert.ToBoolean(row["IsActive"])) accounts.ImportRow(row);
                destination.DisplayMember = "SalesmanName";
                destination.ValueMember = "SalesmanId";
                destination.DataSource = accounts;
                if (selectedId > 0) salesman.Value = selectedId;
            }
            finally { binding = false; }
            SelectSalesman();
        }

        private void SelectSalesman()
        {
            if (!(salesman.Value is int id) || people == null || people.Select("SalesmanId = " + id).Length == 0)
            {
                NewSalesman();
                if (itemFilter.HasValue) RefreshData();
                return;
            }
            var row = people.Select("SalesmanId = " + id)[0];
            ClearAssignmentItem();
            ClearRuleEditor();
            selectedId = Convert.ToInt32(row["SalesmanId"]);
            selectedCancelled = Convert.ToBoolean(row["CancelFlag"]);
            name.Text = Convert.ToString(row["SalesmanName"]);
            phone.Text = Convert.ToString(row["Phone"]);
            int user = row.IsNull("UserId") ? 0 : Convert.ToInt32(row["UserId"]);
            if (user > 0 && !linkedUser.Items.Cast<ValueListItem>().Any(item => Equals(item.DataValue, user)))
                linkedUser.Items.Add(user, $"Unavailable user #{user}");
            linkedUser.Value = user;
            joined.Value = Convert.ToDateTime(row["JoiningDate"]);
            commission.Value = Convert.ToDecimal(row["CommissionPercent"]);
            incentive.Value = Convert.ToDecimal(row["IncentivePercent"]);
            target.Value = Convert.ToDecimal(row["SalesTarget"]);
            active.Checked = Convert.ToBoolean(row["IsActive"]);
            RefreshData();
        }

        private void NewSalesman()
        {
            ++reportVersion;
            reportLoading = false;
            tabs.Enabled = true;
            selectedId = 0;
            selectedCancelled = false;
            binding = true;
            salesman.SelectedIndex = -1;
            binding = false;
            name.Text = string.Empty; phone.Text = string.Empty; linkedUser.Value = 0;
            joined.Value = DateTime.Today; commission.Value = 0; incentive.Value = 0; target.Value = 0; active.Checked = true;
            if (!reportOnly) name.Focus();
            foreach (var grid in new[] { items, activity, sales, returns, adjustments, earnings, settlements, rules, allocation, moving, dashboardDetailGrid }) BindGrid(grid, null);
            dashboardDetails = null;
            dashboardDetailTab.Visible = false;
            foreach (Control control in dashboard.Controls.Cast<Control>().ToArray()) control.Dispose();
            ClearAssignmentItem();
            remarks.Text = string.Empty;
            ClearRuleEditor();
            totals.Text = "New salesman";
        }

        public void Save()
        {
            if (reportOnly || reportLoading) return;
            if (tabs.SelectedTab?.Text == "Earning Rules") SaveRule();
            else SaveProfile();
        }

        public void RibbonClear()
        {
            if (reportOnly) return;
            tabs.SelectedTab = tabs.Tabs["General"];
            NewSalesman();
        }

        public void Delete()
        {
            if (reportOnly) return;
            Run(() =>
            {
                if (!SessionContext.IsAdmin) throw new UnauthorizedAccessException("Only an administrator can delete a salesman.");
                if (selectedId <= 0 || selectedCancelled) throw new InvalidOperationException("Select a salesman to delete.");
                if (MessageBox.Show(this, $"Delete salesman {name.Text}? Stock and transaction history will remain available.",
                    Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                using (var repository = new SalesmanRepository()) repository.Delete(selectedId);
                LoadPeople();
                RibbonClear();
            });
        }

        private void PickAssignedItem()
        {
            Run(() =>
            {
                if (selectedId <= 0) throw new InvalidOperationException("Select a salesman first.");
                using (var dialog = new DialogBox.frmdialForItemMaster("SalesmanMaster"))
                {
                    if (dialog.ShowDialog(this) != DialogResult.OK || dialog.SelectedItemId <= 0) return;
                    using (var repository = new SalesmanRepository())
                    using (DataSet data = repository.Report(selectedId, from.DateTime, to.DateTime, dialog.SelectedItemId))
                    {
                        if (data.Tables[0].Rows.Count == 0)
                            throw new InvalidOperationException("This item is not available in the branch stock.");
                        if (repository.AssignedOwners().TryGetValue(dialog.SelectedItemId, out int ownerId) && ownerId != selectedId)
                        {
                            DataRow owner = people?.Select("SalesmanId = " + ownerId).FirstOrDefault();
                            string ownerName = owner == null ? $"salesman #{ownerId}" : Convert.ToString(owner["SalesmanName"]);
                            throw new InvalidOperationException($"This item is already assigned to {ownerName}.");
                        }
                        DataRow item = data.Tables[0].Rows[0];
                        items.Selected.Rows.Clear();
                        items.ActiveRow = null;
                        SelectAssignmentItem(dialog.SelectedItemId, Convert.ToString(item["ItemName"]), Convert.ToDecimal(item["GeneralStock"]));
                    }
                    quantity.Focus();
                }
            });
        }

        private void AssignClassification(bool byGroup)
        {
            Run(() =>
            {
                if (!SessionContext.IsAdmin) throw new UnauthorizedAccessException("Only an administrator can assign stock.");
                if (selectedId <= 0 || selectedCancelled || !active.Checked)
                    throw new InvalidOperationException("Select an active salesman first.");

                int salesmanId = selectedId;
                string classification = byGroup ? "Group" : "Category";
                using (var repository = new SalesmanRepository())
                using (DataTable data = repository.AssignmentItems())
                using (var dialog = new Form
                {
                    Text = $"Assign {classification} - {name.Text}", StartPosition = FormStartPosition.CenterParent,
                    Size = new Size(980, 540), MinimumSize = new Size(760, 420), BackColor = FormBackColor,
                    Font = Font
                })
                {
                    string idColumn = classification + "Id";
                    string nameColumn = classification + "Name";
                    var choices = data.AsEnumerable()
                        .Where(row => Convert.ToInt32(row[idColumn]) > 0 && !string.IsNullOrWhiteSpace(Convert.ToString(row[nameColumn])))
                        .GroupBy(row => Convert.ToInt32(row[idColumn]))
                        .Select(group => new { Id = group.Key, Name = Convert.ToString(group.First()[nameColumn]) })
                        .OrderBy(group => group.Name).ToList();
                    if (choices.Count == 0) throw new InvalidOperationException($"No {classification.ToLowerInvariant()} items are available.");

                    var selector = Combo(220);
                    var groupList = new CheckedListBox
                    {
                        Dock = DockStyle.Fill, CheckOnClick = true, IntegralHeight = false,
                        BackColor = ControlBackColor, ForeColor = ControlTextColor, BorderStyle = BorderStyle.FixedSingle
                    };
                    if (!byGroup)
                        foreach (var choice in choices) selector.Items.Add(choice.Id, choice.Name);
                    data.Columns.Add(new DataColumn("Select", typeof(bool)) { DefaultValue = false });
                    var view = new DataView(data);
                    var grid = new DataGridView
                    {
                        Dock = DockStyle.Fill, AutoGenerateColumns = false, AllowUserToAddRows = false,
                        AllowUserToDeleteRows = false, SelectionMode = DataGridViewSelectionMode.CellSelect,
                        BackgroundColor = FormBackColor, BorderStyle = BorderStyle.FixedSingle,
                        RowHeadersVisible = false, EnableHeadersVisualStyles = false,
                        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
                    };
                    grid.ColumnHeadersDefaultCellStyle.BackColor = GridHeaderBlueDark;
                    grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
                    grid.DefaultCellStyle.ForeColor = ControlTextColor;
                    grid.AlternatingRowsDefaultCellStyle.BackColor = GridAltRow;
                    grid.GridColor = GridRowLine;
                    void AddColumn(string key, string caption, int weight, bool editable = false, bool numeric = false)
                    {
                        var column = new DataGridViewTextBoxColumn
                        {
                            Name = key, DataPropertyName = key, HeaderText = caption, FillWeight = weight, ReadOnly = !editable
                        };
                        if (numeric)
                        {
                            column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                            column.DefaultCellStyle.Format = "0.####";
                        }
                        if (editable) column.DefaultCellStyle.BackColor = Color.FromArgb(255, 245, 215);
                        grid.Columns.Add(column);
                    }
                    grid.Columns.Add(new DataGridViewCheckBoxColumn { Name = "Select", DataPropertyName = "Select", HeaderText = "✓", FillWeight = 30 });
                    grid.CurrentCellDirtyStateChanged += (sender, args) =>
                    {
                        if (grid.IsCurrentCellDirty && grid.CurrentCell is DataGridViewCheckBoxCell) grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
                    };
                    AddColumn("ItemName", "Item Name", 180);
                    if (byGroup) AddColumn("GroupName", "Group", 100);
                    AddColumn("Barcode", "Barcode", 75);
                    AddColumn("Unit", "Unit", 55);
                    AddColumn("UnitCost", "Unit Cost", 70, numeric: true);
                    AddColumn("AvailableGeneral", "Available General", 100, numeric: true);
                    AddColumn("AssignedTo", "Assigned To", 100);
                    AddColumn("AssignQty", "Assign Qty", 80, editable: true, numeric: true);

                    bool Eligible(DataRow row) => (Convert.ToInt32(row["OwnerId"]) == 0 ||
                        Convert.ToInt32(row["OwnerId"]) == salesmanId) && Convert.ToDecimal(row["AvailableGeneral"]) > 0;
                    grid.CellFormatting += (sender, args) =>
                    {
                        if (args.RowIndex >= 0 && grid.Columns[args.ColumnIndex].Name == "AvailableGeneral" &&
                            args.Value != null && args.Value != DBNull.Value && Convert.ToDecimal(args.Value) <= 10)
                        {
                            args.CellStyle.BackColor = Color.MistyRose;
                            args.CellStyle.ForeColor = Color.DarkRed;
                        }
                    };
                    grid.CellBeginEdit += (sender, args) =>
                    {
                        if (grid.Columns[args.ColumnIndex].Name == "AssignQty" &&
                            grid.Rows[args.RowIndex].DataBoundItem is DataRowView item && !Eligible(item.Row))
                            args.Cancel = true;
                    };
                    grid.CellValidating += (sender, args) =>
                    {
                        if (args.RowIndex < 0 || args.ColumnIndex < 0 || grid.Columns[args.ColumnIndex].Name != "AssignQty") return;
                        if (!(grid.Rows[args.RowIndex].DataBoundItem is DataRowView item)) return;
                        if (!decimal.TryParse(Convert.ToString(args.FormattedValue), out decimal qty) ||
                            qty < 0 || (qty > 0 && (!Eligible(item.Row) || qty > Convert.ToDecimal(item["AvailableGeneral"]))) ||
                            decimal.Round(qty, 4) != qty)
                        {
                            args.Cancel = true;
                            grid.Rows[args.RowIndex].ErrorText = "Enter a quantity within available general stock (up to 4 decimal places).";
                        }
                        else grid.Rows[args.RowIndex].ErrorText = string.Empty;
                    };
                    grid.DataSource = view;
                    void LoadSelection()
                    {
                        if (selector.Value is int id) view.RowFilter = idColumn + " = " + id;
                        else view.RowFilter = "1 = 0";
                    }
                    var groupSearch = TextEditor(190);
                    groupSearch.Dock = DockStyle.Top;
                    var groupLabel = Label("Groups selected: 0");
                    groupLabel.Dock = DockStyle.Top;
                    if (byGroup)
                    {
                        var selectedGroups = new HashSet<int> { choices[0].Id };
                        var visibleGroups = choices.ToList();
                        bool rebuildingGroups = false;

                        void LoadGroups()
                        {
                            view.RowFilter = selectedGroups.Count == 0 ? "1 = 0" :
                                "GroupId IN (" + string.Join(",", selectedGroups) + ")";
                            groupLabel.Text = $"Groups selected: {selectedGroups.Count}";
                        }

                        void FilterGroups()
                        {
                            string search = groupSearch.Text.Trim();
                            visibleGroups = choices.Where(choice => choice.Name.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
                            rebuildingGroups = true;
                            groupList.BeginUpdate();
                            try
                            {
                                groupList.Items.Clear();
                                foreach (var choice in visibleGroups)
                                    groupList.Items.Add(choice.Name, selectedGroups.Contains(choice.Id));
                            }
                            finally
                            {
                                groupList.EndUpdate();
                                rebuildingGroups = false;
                            }
                        }

                        groupList.ItemCheck += (sender, args) =>
                        {
                            if (rebuildingGroups) return;
                            if (!grid.EndEdit())
                            {
                                args.NewValue = args.CurrentValue;
                                return;
                            }
                            int id = visibleGroups[args.Index].Id;
                            if (args.NewValue == CheckState.Checked) selectedGroups.Add(id);
                            else selectedGroups.Remove(id);
                            LoadGroups();
                        };
                        groupSearch.TextChanged += (sender, args) => FilterGroups();
                        FilterGroups();
                        LoadGroups();
                    }
                    else
                    {
                        selector.ValueChanged += (sender, args) => { if (grid.EndEdit()) LoadSelection(); };
                        selector.SelectedIndex = 0;
                        LoadSelection();
                    }

                    var allQty = Number(1000000000, 4, 115);
                    DataRow adjustmentItem = null;
                    var actions = Flow();
                    if (!byGroup) actions.Controls.Add(Field(classification, selector));
                    actions.Controls.AddRange(new Control[]
                    {
                        Field("Quantity for each", allQty),
                        Button("Apply quantity", () =>
                        {
                            if (!grid.EndEdit()) return;
                            decimal qty = Convert.ToDecimal(allQty.Value);
                            int skipped = 0;
                            var checkedRows = view.Cast<DataRowView>().Where(row => Convert.ToBoolean(row["Select"])).ToList();
                            foreach (DataRowView item in checkedRows.Count > 0 ? checkedRows : view.Cast<DataRowView>())
                            {
                                bool canAssign = Eligible(item.Row) && qty <= Convert.ToDecimal(item["AvailableGeneral"]);
                                item["AssignQty"] = canAssign ? qty : 0m;
                                if (!canAssign && qty > 0) skipped++;
                            }
                            if (skipped > 0) MessageBox.Show(dialog, $"{skipped} item(s) skipped because stock is unavailable or assigned to another salesman.", dialog.Text);
                        }),
                        Button("Add Qty", () =>
                        {
                            if (!grid.EndEdit()) return;
                            decimal qty = Convert.ToDecimal(allQty.Value);
                            if (qty <= 0) return;
                            var checkedRows = view.Cast<DataRowView>().Where(row => Convert.ToBoolean(row["Select"])).ToList();
                            if (checkedRows.Count == 0 && grid.CurrentRow?.DataBoundItem is DataRowView highlighted)
                                checkedRows.Add(highlighted);
                            int skipped = 0;
                            foreach (var item in checkedRows)
                            {
                                decimal total = Convert.ToDecimal(item["AssignQty"]) + qty;
                                if (Eligible(item.Row) && total <= Convert.ToDecimal(item["AvailableGeneral"])) item["AssignQty"] = total;
                                else skipped++;
                            }
                            if (skipped > 0) MessageBox.Show(dialog, $"{skipped} item(s) skipped due to stock availability or ownership.", dialog.Text);
                        }),
                        Button("STOCK ADJUSTMENT", () =>
                        {
                            if (!grid.EndEdit() || !(grid.CurrentRow?.DataBoundItem is DataRowView item)) return;
                            if (view.Cast<DataRowView>().Any(row => Convert.ToDecimal(row["AssignQty"]) > 0) &&
                                MessageBox.Show(dialog, "Open Stock Adjustment and discard pending assignment quantities?", dialog.Text,
                                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                            adjustmentItem = item.Row;
                            dialog.DialogResult = DialogResult.Retry;
                        }),
                        Button("Assign items", () =>
                        {
                            try
                            {
                                if (!grid.EndEdit()) return;
                                var quantities = view.Cast<DataRowView>().Where(row => Convert.ToDecimal(row["AssignQty"]) > 0)
                                    .Select(row => new KeyValuePair<long, decimal>(Convert.ToInt64(row["ItemId"]), Convert.ToDecimal(row["AssignQty"]))).ToList();
                                if (quantities.Count == 0) throw new InvalidOperationException("Enter the quantity for at least one item.");
                                repository.AssignBatch(salesmanId, quantities, remarks.Text.Trim());
                                dialog.DialogResult = DialogResult.OK;
                            }
                            catch (Exception ex) { MessageBox.Show(dialog, ex.Message, dialog.Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); }
                        }),
                        Button("Cancel", () => dialog.DialogResult = DialogResult.Cancel)
                    });
                    dialog.Controls.Add(grid);
                    if (byGroup)
                    {
                        var groupPanel = new Panel { Dock = DockStyle.Left, Width = 205, Padding = new Padding(5), BackColor = ActionPanelBackColor };
                        var searchLabel = Label("Search groups");
                        searchLabel.Dock = DockStyle.Top;
                        groupPanel.Controls.Add(groupList);
                        groupPanel.Controls.Add(groupLabel);
                        groupPanel.Controls.Add(groupSearch);
                        groupPanel.Controls.Add(searchLabel);
                        dialog.Controls.Add(groupPanel);
                    }
                    else
                    {
                        groupList.Dispose();
                        groupSearch.Dispose();
                        groupLabel.Dispose();
                    }
                    if (byGroup) selector.Dispose();
                    dialog.Controls.Add(actions);
                    DialogResult result = dialog.ShowDialog(this);
                    if (result == DialogResult.OK) RefreshData();
                    else if (result == DialogResult.Retry && adjustmentItem != null)
                        OpenStockAdjustment(Convert.ToInt64(adjustmentItem["ItemId"]), Convert.ToString(adjustmentItem["Barcode"]),
                            Convert.ToString(adjustmentItem["ItemName"]), Convert.ToString(adjustmentItem["Unit"]),
                            Convert.ToDecimal(adjustmentItem["BranchStock"]), 0);
                }
            });
        }

        private void SelectAssignmentItem(long itemId, string itemName, decimal generalStock)
        {
            if (assignmentItemId != itemId) quantity.Value = 0;
            assignmentItemId = itemId;
            assignmentItem.Text = $"{itemName} (General: {generalStock:0.####})";
        }

        private void ClearAssignmentItem()
        {
            assignmentItemId = 0;
            assignmentItem.Text = string.Empty;
            quantity.Value = 0;
        }

        private void PickRuleItem()
        {
            Run(() =>
            {
                if (selectedId <= 0 || selectedCancelled) throw new InvalidOperationException("Select an active salesman first.");
                using (var dialog = new DialogBox.frmdialForItemMaster("SalesmanMaster"))
                {
                    if (dialog.ShowDialog(this) != DialogResult.OK || dialog.SelectedItemId <= 0) return;
                    ruleScope.SelectedIndex = 0;
                    ruleKey.Value = dialog.SelectedItemId;
                    ruleItemName.Text = dialog.SelectedItemName;
                    ruleCommission.Focus();
                }
            });
        }

        private void SaveProfile()
        {
            Run(() =>
            {
                if (!SessionContext.IsAdmin) throw new UnauthorizedAccessException("Only an administrator can change salesman profiles.");
                if (selectedCancelled) throw new InvalidOperationException("This salesman has been cancelled.");
                using (var repository = new SalesmanRepository())
                    selectedId = repository.Save(new SalesmanMasterModel
                    {
                        SalesmanId = selectedId, SalesmanName = name.Text.Trim(), Phone = phone.Text,
                        UserId = linkedUser.Value is int user && user > 0 ? (int?)user : null, JoiningDate = joined.DateTime,
                        CommissionPercent = Convert.ToDecimal(commission.Value), IncentivePercent = Convert.ToDecimal(incentive.Value),
                        SalesTarget = Convert.ToDecimal(target.Value), IsActive = active.Checked
                    });
                LoadPeople();
            });
        }

        private async void RefreshData()
        {
            if (selectedId <= 0 && !itemFilter.HasValue) return;
            DateTime start = from.DateTime.Date;
            DateTime end = to.DateTime.Date;
            if (start > end)
            {
                ++reportVersion;
                reportLoading = false;
                foreach (var grid in gridThemes.Keys) BindGrid(grid, null);
                dashboardDetails = null;
                dashboardDetailTab.Visible = false;
                foreach (Control control in dashboard.Controls.Cast<Control>().ToArray()) control.Dispose();
                ClearAssignmentItem();
                tabs.Enabled = true;
                totals.Text = "Choose a valid date range";
                MessageBox.Show(this, "Choose a valid date range.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            int id = selectedId;
            int version = ++reportVersion;
            reportLoading = true;
            tabs.Enabled = false;
            totals.Text = "Loading salesman details...";
            try
            {
                var tables = await Task.Run(() =>
                {
                    using (var repository = new SalesmanRepository())
                    using (DataSet data = repository.Report(id, start, end, itemFilter, includeHeldDetails: true, includeAdjustmentDetails: true))
                    {
                        var stock = data.Tables[0].Copy();
                        var firstAssigned = id > 0 ? repository.FirstAssignedQuantities(id) : new Dictionary<long, decimal>();
                        var firstQty = stock.Columns.Add("FirstAssignedQty", typeof(decimal));
                        firstQty.SetOrdinal(stock.Columns["AssignedQty"].Ordinal);
                        foreach (DataRow row in stock.Rows)
                            if (firstAssigned.TryGetValue(Convert.ToInt64(row["ItemId"]), out decimal qty))
                                row[firstQty] = qty;
                        var assigned = stock.Clone();
                        foreach (DataRow row in stock.Rows)
                            if (reportOnly || id == 0 || itemFilter.HasValue || Convert.ToDecimal(row["AssignedStock"]) != 0 || Convert.ToDecimal(row["HeldQty"]) != 0)
                                assigned.ImportRow(row);
                        if (!reportOnly)
                        {
                            var select = new DataColumn("Select", typeof(bool)) { DefaultValue = false };
                            assigned.Columns.Add(select);
                            select.SetOrdinal(0);
                        }
                        return new[]
                        {
                            stock, assigned, data.Tables[1].Copy(), Filter(data.Tables[1], "SALE"),
                            Filter(data.Tables[1], "RETURN"), Filter(data.Tables[6], "ADJUSTMENT"),
                            data.Tables[2].Copy(), BuildSettlementRows(stock, data.Tables[3]), data.Tables[4].Copy(),
                            !reportOnly && id > 0 ? repository.Rules(id) : new DataTable(),
                            data.Tables[5].Copy(), BuildItemSalesDetails(data.Tables[1], false), BuildItemSalesDetails(data.Tables[1], true)
                        };
                    }
                });
                if (IsDisposed || Disposing || version != reportVersion) return;
                BindGrid(items, tables[1]);
                items.ActiveRow = null;
                items.Selected.Rows.Clear();
                ClearAssignmentItem();
                BindGrid(activity, tables[2]);
                BindGrid(sales, tables[3]);
                BindGrid(returns, tables[4]);
                BindGrid(adjustments, tables[5]);
                if (Convert.ToDecimal(target.Value) > 0)
                {
                    tables[6].Columns.Add("TargetAchievement", typeof(decimal));
                    tables[6].Rows[0]["TargetAchievement"] = Convert.ToDecimal(tables[6].Rows[0]["NetSales"]) * 100 / Convert.ToDecimal(target.Value);
                }
                BindGrid(earnings, tables[6]);
                BindGrid(settlements, tables[7]);
                if (itemFilter.HasValue) BindGrid(allocation, tables[8]);
                if (!reportOnly) BindGrid(rules, tables[9]);
                DataRow summary = tables[6].Rows[0];
                dashboardDetails = new Dictionary<string, DataTable>
                {
                    [HeldDetails] = tables[10], [SoldDetails] = tables[11], [NetSalesDetails] = tables[12]
                };
                BindDashboard(tables[0], summary);
                if (dashboardDetailTab.Visible && dashboardDetails.ContainsKey(dashboardDetailTab.Text))
                    BindGrid(dashboardDetailGrid, dashboardDetails[dashboardDetailTab.Text]);
                totals.Text = $"Stock Value  {tables[0].Compute("SUM(StockValue)", ""):N2}     Net Sales  {summary["NetSales"]:N2}     Profit  {summary["GrossProfit"]:N2}     Commission  {summary["Commission"]:N2}     Incentive  {summary["Incentive"]:N2}";
            }
            catch (Exception ex)
            {
                if (IsDisposed || Disposing || version != reportVersion) return;
                foreach (var grid in gridThemes.Keys) BindGrid(grid, null);
                dashboardDetails = null;
                dashboardDetailTab.Visible = false;
                foreach (Control control in dashboard.Controls.Cast<Control>().ToArray()) control.Dispose();
                totals.Text = "Could not load salesman details";
                MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                if (!IsDisposed && !Disposing && version == reportVersion)
                {
                    reportLoading = false;
                    tabs.Enabled = true;
                }
            }
        }

        private void BindDashboard(DataTable stock, DataRow summary)
        {
            itemStockTiles = Array.Empty<UltraLabel>();
            foreach (Control control in dashboard.Controls.Cast<Control>().ToArray()) control.Dispose();
            decimal Total(string column) => stock.AsEnumerable().Sum(row => row.IsNull(column) ? 0m : Convert.ToDecimal(row[column]));
            var currentAssignments = stock.AsEnumerable().Where(row =>
                Convert.ToDecimal(row["AssignedStock"]) != 0 || Convert.ToDecimal(row["HeldQty"]) != 0).ToArray();
            decimal currentAssignedQty = currentAssignments.Sum(row => row.Field<decimal?>("FirstAssignedQty") ?? 0m);
            void Tile(string caption, decimal value, Action openDetail)
            {
                var button = new UltraButton
                {
                    Text = $"{caption}{Environment.NewLine}{value:N2}", Width = 175, Height = 74,
                    Font = new Font("Tahoma", 10, FontStyle.Bold)
                };
                StyleClassicButton(button);
                button.Click += (sender, args) => Run(openDetail);
                dashboard.Controls.Add(button);
            }
            Tile("Assigned Stock Value", Total("StockValue"), () => HighlightMetric("Assigned Items", items, "StockValue"));
            Tile("Assigned Quantity", currentAssignedQty, () => HighlightMetric("Assigned Items", items, "FirstAssignedQty",
                row => Convert.ToDecimal(row.Cells["AssignedStock"].Value) != 0 || Convert.ToDecimal(row.Cells["HeldQty"].Value) != 0));
            Tile("Available Quantity", Total("AvailableQty"), () => HighlightMetric("Assigned Items", items, "AvailableQty"));
            Tile("Held Quantity", dashboardDetails[HeldDetails].AsEnumerable().Sum(row => row.Field<decimal>("HeldQty")),
                () => ShowDashboardDetail(HeldDetails, "HeldQty"));
            Tile("Sold Quantity", dashboardDetails[SoldDetails].AsEnumerable().Sum(row => row.Field<decimal>("SoldQty")),
                () => ShowDashboardDetail(SoldDetails, "SoldQty"));
            Tile("Stock Adjustments", Total("AdjustmentQty"), () => HighlightMetric("Adjustments", adjustments, "AdjustmentQty",
                row => Convert.ToInt32(row.Cells["SalesmanId"].Value) == selectedId));
            Tile("Net Sales", Convert.ToDecimal(summary["NetSales"]), () => ShowDashboardDetail(NetSalesDetails, "NetSales"));
            Tile("Gross Profit", Convert.ToDecimal(summary["GrossProfit"]), () => HighlightMetric("Commission & Incentives", earnings, "GrossProfit"));
            Tile("Commission", Convert.ToDecimal(summary["Commission"]), () => HighlightMetric("Commission & Incentives", earnings, "Commission"));
            Tile("Incentive", Convert.ToDecimal(summary["Incentive"]), () => HighlightMetric("Commission & Incentives", earnings, "Incentive"));
            if (Convert.ToDecimal(target.Value) > 0)
                Tile("Target Achievement %", Convert.ToDecimal(summary["NetSales"]) * 100 / Convert.ToDecimal(target.Value),
                    () => HighlightMetric("Commission & Incentives", earnings, "TargetAchievement"));
            var newItemStockTiles = new UltraLabel[3];
            for (int index = 0; index < newItemStockTiles.Length; index++)
            {
                var tile = new UltraLabel
                {
                    Width = 175, Height = 74, Visible = false,
                    UseAppStyling = false, UseOsThemes = DefaultableBoolean.False, Font = new Font("Tahoma", 10, FontStyle.Bold)
                };
                tile.Appearance.BackColor = ButtonBlueTop;
                tile.Appearance.BackColor2 = ButtonBlueBottom;
                tile.Appearance.BackGradientStyle = GradientStyle.Vertical;
                tile.Appearance.BorderColor = ButtonLightOutline;
                tile.Appearance.ForeColor = ButtonTextBlue;
                tile.Appearance.TextHAlign = HAlign.Center;
                tile.Appearance.TextVAlign = VAlign.Middle;
                int tileIndex = index;
                tile.Cursor = Cursors.Hand;
                tile.Click += (sender, args) => Run(() => HighlightSelectedItemMetric(tileIndex));
                newItemStockTiles[index] = tile;
                dashboard.Controls.Add(tile);
            }
            itemStockTiles = newItemStockTiles;
            var movement = stock.Clone();
            foreach (DataRow row in currentAssignments.OrderByDescending(row => Convert.ToDecimal(row["SoldQty"])))
                movement.ImportRow(row);
            BindGrid(moving, movement);
            UpdateItemStockTiles(moving.ActiveRow);
        }

        private void ShowDashboardDetail(string title, string columnKey, Func<UltraGridRow, bool> match = null)
        {
            if (dashboardDetails == null || !dashboardDetails.TryGetValue(title, out DataTable data)) return;
            gridThemes[dashboardDetailGrid].ClearFilters();
            BindGrid(dashboardDetailGrid, data);
            dashboardDetailTab.Text = title;
            dashboardDetailTab.Visible = true;
            tabs.SelectedTab = dashboardDetailTab;
            HighlightGridCells(dashboardDetailGrid, columnKey, match);
        }

        private void HighlightSelectedItemMetric(int tileIndex)
        {
            var row = moving.ActiveRow;
            if (row?.IsDataRow != true) return;
            long itemId = Convert.ToInt64(row.Cells["ItemId"].Value);
            bool MatchItem(UltraGridRow candidate) => Convert.ToInt64(candidate.Cells["ItemId"].Value) == itemId;
            if (tileIndex == 1 && dashboardDetails[SoldDetails].AsEnumerable().Any(item => item.Field<long>("ItemId") == itemId))
            {
                ShowDashboardDetail(SoldDetails, "SoldQty", MatchItem);
                return;
            }
            string columnKey = tileIndex == 0 ? "FirstAssignedQty" : tileIndex == 1 ? "SoldQty" : "AssignedStock";
            if (items.Rows.Cast<UltraGridRow>().Any(candidate => candidate.IsDataRow && MatchItem(candidate)))
                HighlightMetric("Assigned Items", items, columnKey, MatchItem);
            else
                HighlightMetric("Dashboard", moving, columnKey, MatchItem);
        }

        private void HighlightMetric(string tab, UltraGrid grid, string columnKey, Func<UltraGridRow, bool> match = null)
        {
            tabs.SelectedTab = tabs.Tabs[tab];
            HighlightGridCells(grid, columnKey, match);
        }

        private void ClearDashboardHighlight()
        {
            restoreDashboardHighlight?.Invoke();
            restoreDashboardHighlight = null;
            highlightedGrid = null;
        }

        private void HighlightGridCells(UltraGrid grid, string columnKey, Func<UltraGridRow, bool> match)
        {
            ClearDashboardHighlight();
            if (grid.DisplayLayout.Bands.Count == 0 || !grid.DisplayLayout.Bands[0].Columns.Exists(columnKey)) return;
            var column = grid.DisplayLayout.Bands[0].Columns[columnKey];
            column.Hidden = false;
            var rows = grid.Rows.Cast<UltraGridRow>().Where(row => row.IsDataRow && !row.IsFilteredOut && !row.Hidden &&
                (match == null || match(row))).ToList();
            if (rows.Count == 0 && match != null)
            {
                gridThemes[grid].ClearFilters();
                rows = grid.Rows.Cast<UltraGridRow>().Where(row => row.IsDataRow && !row.IsFilteredOut && !row.Hidden && match(row)).ToList();
            }

            var header = column.Header.Appearance;
            var headerColor = header.BackColor;
            var headerColor2 = header.BackColor2;
            var headerText = header.ForeColor;
            var saved = new List<(UltraGridCell Cell, Color Back, Color Fore, DefaultableBoolean Bold, Color ActiveBack, Color ActiveFore, DefaultableBoolean ActiveBold)>();
            grid.BeginUpdate();
            try
            {
                header.BackColor = header.BackColor2 = Color.Goldenrod;
                header.ForeColor = Color.Black;
                foreach (var row in rows)
                {
                    var cell = row.Cells[columnKey];
                    saved.Add((cell, cell.Appearance.BackColor, cell.Appearance.ForeColor, cell.Appearance.FontData.Bold,
                        cell.ActiveAppearance.BackColor, cell.ActiveAppearance.ForeColor, cell.ActiveAppearance.FontData.Bold));
                    cell.Appearance.BackColor = Color.LemonChiffon;
                    cell.Appearance.ForeColor = Color.DarkBlue;
                    cell.Appearance.FontData.Bold = DefaultableBoolean.True;
                    cell.ActiveAppearance.BackColor = Color.Gold;
                    cell.ActiveAppearance.ForeColor = Color.DarkBlue;
                    cell.ActiveAppearance.FontData.Bold = DefaultableBoolean.True;
                }
                grid.Selected.Rows.Clear();
                if (rows.Count > 0)
                {
                    rows[0].Activate();
                    rows[0].Cells[columnKey].Activate();
                    grid.ActiveRowScrollRegion?.ScrollRowIntoView(rows[0]);
                }
                grid.ActiveColScrollRegion?.ScrollColIntoView(column);
            }
            finally { grid.EndUpdate(); }
            highlightedGrid = grid;
            restoreDashboardHighlight = () =>
            {
                if (grid.IsDisposed) return;
                header.BackColor = headerColor;
                header.BackColor2 = headerColor2;
                header.ForeColor = headerText;
                foreach (var entry in saved)
                {
                    entry.Cell.Appearance.BackColor = entry.Back;
                    entry.Cell.Appearance.ForeColor = entry.Fore;
                    entry.Cell.Appearance.FontData.Bold = entry.Bold;
                    entry.Cell.ActiveAppearance.BackColor = entry.ActiveBack;
                    entry.Cell.ActiveAppearance.ForeColor = entry.ActiveFore;
                    entry.Cell.ActiveAppearance.FontData.Bold = entry.ActiveBold;
                }
            };
        }

        private static DataTable BuildItemSalesDetails(DataTable movements, bool net)
        {
            var result = new DataTable();
            result.Columns.Add("ItemId", typeof(long));
            result.Columns.Add("ItemName", typeof(string));
            result.Columns.Add("SoldQty", typeof(decimal));
            if (net)
            {
                result.Columns.Add("ReturnedQty", typeof(decimal));
                result.Columns.Add("NetQty", typeof(decimal));
            }
            else result.Columns.Add("AverageUnitPrice", typeof(decimal));
            result.Columns.Add("SalesValue", typeof(decimal));
            if (net)
            {
                result.Columns.Add("ReturnValue", typeof(decimal));
                result.Columns.Add("NetSales", typeof(decimal));
            }
            result.Columns.Add("CostValue", typeof(decimal));
            result.Columns.Add("Profit", typeof(decimal));

            var groups = movements.AsEnumerable().Where(row =>
                Convert.ToString(row["SourceType"]) == "SALE" || (net && Convert.ToString(row["SourceType"]) == "RETURN"))
                .GroupBy(row => Convert.ToInt64(row["ItemId"]))
                .OrderBy(group => Convert.ToString(group.First()["ItemName"]));
            foreach (var group in groups)
            {
                var sold = group.Where(row => Convert.ToString(row["SourceType"]) == "SALE").ToArray();
                var returned = group.Where(row => Convert.ToString(row["SourceType"]) == "RETURN").ToArray();
                decimal soldQty = sold.Sum(row => Convert.ToDecimal(row["StockOut"]) - Convert.ToDecimal(row["StockIn"]));
                decimal returnedQty = returned.Sum(row => Convert.ToDecimal(row["StockIn"]) - Convert.ToDecimal(row["StockOut"]));
                decimal salesValue = sold.Sum(row => Convert.ToDecimal(row["SalesValue"]));
                decimal returnValue = -returned.Sum(row => Convert.ToDecimal(row["SalesValue"]));
                decimal cost = group.Sum(row => Convert.ToDecimal(row["CostValue"]));
                if (soldQty == 0 && returnedQty == 0 && salesValue == 0 && returnValue == 0 && cost == 0) continue;
                string itemName = Convert.ToString(group.First()["ItemName"]);
                if (net)
                    result.Rows.Add(group.Key, itemName, soldQty, returnedQty, soldQty - returnedQty,
                        salesValue, returnValue, salesValue - returnValue, cost, salesValue - returnValue - cost);
                else
                    result.Rows.Add(group.Key, itemName, soldQty, soldQty != 0 ? (object)(salesValue / soldQty) : DBNull.Value,
                        salesValue, cost, salesValue - cost);
            }
            return result;
        }

        private void UpdateItemStockTiles(UltraGridRow row)
        {
            if (itemStockTiles.Length == 0 || itemStockTiles[0].IsDisposed) return;
            bool show = row?.IsDataRow == true && !row.IsFilteredOut && row.Cells.Exists("FirstAssignedQty");
            if (show)
            {
                string itemName = Convert.ToString(row.Cells["ItemName"].Value);
                object firstQty = row.Cells["FirstAssignedQty"].Value;
                string firstText = firstQty == DBNull.Value || firstQty == null ? "Unrecorded" : $"{firstQty:#,##0.####}";
                itemStockTiles[0].Text = $"{itemName}\nFirst stock (assigned)\n{firstText}";
                itemStockTiles[1].Text = $"{itemName}\nSold stock\n{row.Cells["SoldQty"].Value:#,##0.####}";
                itemStockTiles[2].Text = $"{itemName}\nBalance stock\n{row.Cells["AssignedStock"].Value:#,##0.####}";
            }
            foreach (var tile in itemStockTiles) tile.Visible = show;
        }

        private static DataTable Filter(DataTable table, string kind)
        {
            var result = table.Clone();
            foreach (DataRow row in table.Select("SourceType = '" + kind + "'")) result.ImportRow(row);
            if (kind == "ADJUSTMENT") result.Columns.Add("AdjustmentQty", typeof(decimal), "StockIn - StockOut");
            return result;
        }

        private static int SelectedAccount(UltraComboEditor combo) => combo.Value is int id ? id : -1;
        private long SelectedItem()
        {
            if (items.ActiveRow == null || !items.ActiveRow.IsDataRow) throw new InvalidOperationException("Select an assigned item in the grid first.");
            long itemId = Convert.ToInt64(items.ActiveRow.Cells["ItemId"].Value);
            if (assignmentItemId != itemId) throw new InvalidOperationException("Select an assigned item in the grid first.");
            return itemId;
        }

        private void Transfer(int source, int receiver)
        {
            Run(() =>
            {
                if (!SessionContext.IsAdmin) throw new UnauthorizedAccessException("Only an administrator can assign or transfer stock.");
                if (selectedCancelled && receiver == selectedId) throw new InvalidOperationException("Stock cannot be assigned to a cancelled salesman.");
                if (selectedId <= 0 || receiver < 0 || Convert.ToDecimal(quantity.Value) <= 0) throw new InvalidOperationException("Select a salesman, item and positive quantity.");
                using (var repository = new SalesmanRepository())
                {
                    long itemId = source == 0 ? assignmentItemId : SelectedItem();
                    if (itemId <= 0) throw new InvalidOperationException("Click Load Item and select an item first.");
                    repository.Transfer(source, receiver, itemId, Convert.ToDecimal(quantity.Value), remarks.Text, Guid.NewGuid());
                }
                quantity.Value = 0;
                RefreshData();
            });
        }

        private List<UltraGridRow> CheckedOrActiveItems()
        {
            items.PerformAction(UltraGridAction.ExitEditMode);
            items.UpdateData();
            var rows = items.Rows.Cast<UltraGridRow>().Where(row => row.IsDataRow && row.Cells.Exists("Select") &&
                row.Cells["Select"].Value is bool checkedItem && checkedItem).ToList();
            if (rows.Count == 0 && items.ActiveRow != null && items.ActiveRow.IsDataRow) rows.Add(items.ActiveRow);
            if (rows.Count == 0) throw new InvalidOperationException("Check one or more items or select an item in the grid.");
            return rows;
        }

        private void GoToPurchase()
        {
            Run(() =>
            {
                if (selectedId <= 0) throw new InvalidOperationException("Select a salesman first.");
                var main = Application.OpenForms.OfType<Home>().FirstOrDefault();
                if (main == null) throw new InvalidOperationException("The main application window is unavailable.");
                int salesmanId = selectedId;
                var rows = CheckedOrActiveItems();
                using (var table = new DataTable())
                using (var dialog = new Form
                {
                    Text = "Purchase Quantities", StartPosition = FormStartPosition.CenterParent,
                    Size = new Size(640, 400), MinimumSize = new Size(480, 270), BackColor = FormBackColor,
                    Font = Font, ShowInTaskbar = false
                })
                {
                    table.Columns.Add("ItemId", typeof(int));
                    table.Columns.Add("ItemName", typeof(string));
                    table.Columns.Add("Barcode", typeof(string));
                    table.Columns.Add("Unit", typeof(string));
                    table.Columns.Add("Quantity", typeof(decimal));
                    foreach (var row in rows)
                        table.Rows.Add(Convert.ToInt32(row.Cells["ItemId"].Value), Convert.ToString(row.Cells["ItemName"].Value),
                            Convert.ToString(row.Cells["Barcode"].Value), Convert.ToString(row.Cells["Unit"].Value), 1m);

                    var grid = new DataGridView
                    {
                        Dock = DockStyle.Fill, AutoGenerateColumns = false, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
                        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, RowHeadersVisible = false,
                        BackgroundColor = FormBackColor, EnableHeadersVisualStyles = false
                    };
                    grid.ColumnHeadersDefaultCellStyle.BackColor = GridHeaderBlueDark;
                    grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
                    grid.GridColor = GridRowLine;
                    grid.AlternatingRowsDefaultCellStyle.BackColor = GridAltRow;
                    grid.Columns.AddRange(
                        new DataGridViewTextBoxColumn { DataPropertyName = "ItemName", HeaderText = "Item Name", FillWeight = 180, ReadOnly = true },
                        new DataGridViewTextBoxColumn { DataPropertyName = "Barcode", HeaderText = "Barcode", ReadOnly = true },
                        new DataGridViewTextBoxColumn { DataPropertyName = "Unit", HeaderText = "Unit", ReadOnly = true },
                        new DataGridViewTextBoxColumn { Name = "Quantity", DataPropertyName = "Quantity", HeaderText = "Purchase Qty",
                            DefaultCellStyle = new DataGridViewCellStyle { Format = "0.####", BackColor = Color.FromArgb(255, 245, 215) } });
                    grid.DataSource = table;
                    grid.CellValidating += (sender, args) =>
                    {
                        if (args.RowIndex < 0 || args.ColumnIndex != grid.Columns["Quantity"].Index) return;
                        if (!decimal.TryParse(Convert.ToString(args.FormattedValue), out decimal qty) ||
                            qty <= 0 || qty > 1000000000m || decimal.Round(qty, 4) != qty)
                        {
                            args.Cancel = true;
                            grid.Rows[args.RowIndex].ErrorText = "Enter a positive quantity with up to four decimal places.";
                        }
                        else grid.Rows[args.RowIndex].ErrorText = string.Empty;
                    };
                    var actions = Flow();
                    actions.Dock = DockStyle.Bottom;
                    var confirm = Button("Open Purchase", () =>
                    {
                        if (grid.EndEdit()) dialog.DialogResult = DialogResult.OK;
                    });
                    var useAssignedQty = Button("Add Assigned Qty", () =>
                    {
                        if (!grid.EndEdit()) return;
                        try
                        {
                            Dictionary<long, decimal> quantities;
                            using (var repository = new SalesmanRepository())
                                quantities = repository.FirstAssignedQuantities(salesmanId);
                            int missing = 0;
                            foreach (DataRow row in table.Rows)
                            {
                                if (quantities.TryGetValue(row.Field<int>("ItemId"), out decimal qty))
                                    row["Quantity"] = qty;
                                else missing++;
                            }
                            if (missing > 0)
                                MessageBox.Show(dialog, $"First assignment quantity is unavailable for {missing} item(s). Enter those quantities manually.",
                                    dialog.Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show(dialog, ex.Message, dialog.Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        }
                    });
                    var cancel = Button("Cancel", () => dialog.DialogResult = DialogResult.Cancel);
                    cancel.CausesValidation = false;
                    actions.Controls.AddRange(new Control[] { confirm, useAssignedQty, cancel });
                    dialog.Controls.Add(grid);
                    dialog.Controls.Add(actions);
                    if (dialog.ShowDialog(this) != DialogResult.OK) return;
                    var details = table.AsEnumerable().Select(row =>
                        (ItemId: row.Field<int>("ItemId"), ItemName: row.Field<string>("ItemName"), Unit: row.Field<string>("Unit"), Barcode: row.Field<string>("Barcode"),
                         Quantity: row.Field<decimal>("Quantity"))).ToArray();
                    main.OpenSalesmanPurchaseDraft(name.Text, details);
                }
            });
        }

        private void ChangeAssignedQty(bool add)
        {
            Run(() =>
            {
                if (!SessionContext.IsAdmin) throw new UnauthorizedAccessException("Only an administrator can change assigned stock.");
                if (selectedId <= 0) throw new InvalidOperationException("Select a salesman first.");
                var rows = CheckedOrActiveItems();
                decimal qty = Convert.ToDecimal(quantity.Value);
                if (add && qty <= 0) throw new InvalidOperationException("Enter the quantity to add.");
                string action = add ? $"Add {qty:0.####} to each of {rows.Count} item(s)?" :
                    $"Set remaining assigned stock to {qty:0.####} for each of {rows.Count} item(s)?";
                if (MessageBox.Show(this, action, Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                using (var repository = new SalesmanRepository())
                    repository.ChangeAssignedQuantities(selectedId, rows.Select(row => Convert.ToInt64(row.Cells["ItemId"].Value)),
                        qty, add, string.IsNullOrWhiteSpace(remarks.Text) ? (add ? "Added assigned quantity" : "Edited assigned quantity") : remarks.Text);
                RefreshData();
            });
        }

        private void RemoveAssignedItem()
        {
            Run(() =>
            {
                if (!SessionContext.IsAdmin) throw new UnauthorizedAccessException("Only an administrator can remove assigned stock.");
                if (selectedId <= 0) throw new InvalidOperationException("Select a salesman first.");
                var rows = CheckedOrActiveItems();
                if (rows.Any(row => Convert.ToDecimal(row.Cells["HeldQty"].Value) != 0))
                    throw new InvalidOperationException("Release held bills for the selected items before removing them.");
                if (MessageBox.Show(this, $"Return all remaining stock for {rows.Count} selected item(s) to General Stock?", Text,
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                using (var repository = new SalesmanRepository())
                    repository.ChangeAssignedQuantities(selectedId, rows.Select(row => Convert.ToInt64(row.Cells["ItemId"].Value)),
                        0, false, "Removed from salesman allocation");
                RefreshData();
            });
        }

        private static DataTable BuildSettlementRows(DataTable stock, DataTable history)
        {
            var result = new DataTable();
            result.Columns.Add("ItemId", typeof(long));
            result.Columns.Add("ItemName", typeof(string));
            result.Columns.Add("SystemQty", typeof(decimal));
            result.Columns.Add("PhysicalQty", typeof(decimal));
            result.Columns.Add("Difference", typeof(decimal));
            result.Columns.Add("Status", typeof(string));
            result.Columns.Add("CreatedOn", typeof(DateTime));
            result.Columns.Add("UserName", typeof(string));
            result.Columns.Add("Remarks", typeof(string));

            var latest = history.AsEnumerable().GroupBy(row => Convert.ToInt64(row["ItemId"]))
                .ToDictionary(group => group.Key, group => group.OrderByDescending(row => Convert.ToInt64(row["SettlementId"])).First());
            foreach (DataRow item in stock.Select("AssignedStock > 0 OR HeldQty > 0", "ItemName"))
            {
                long id = Convert.ToInt64(item["ItemId"]);
                decimal currentQty = Convert.ToDecimal(item["AssignedStock"]);
                if (!latest.TryGetValue(id, out DataRow previous) || Convert.ToDecimal(previous["SystemQty"]) != currentQty)
                    result.Rows.Add(id, item["ItemName"], currentQty, DBNull.Value, DBNull.Value, "Pending Count",
                        DBNull.Value, DBNull.Value, DBNull.Value);
            }

            foreach (DataRow record in history.Select("", "SettlementId DESC"))
            {
                decimal systemQty = Convert.ToDecimal(record["SystemQty"]);
                decimal physicalQty = Convert.ToDecimal(record["PhysicalQty"]);
                decimal difference = physicalQty - systemQty;
                string status = difference == 0 ? "Matched" : difference < 0 ? "Shortage" : "Excess";
                result.Rows.Add(record["ItemId"], record["ItemName"], systemQty, physicalQty, difference, status,
                    record["CreatedOn"], record["UserName"], record["Remarks"]);
            }
            return result;
        }

        private void RecordSettlementCount()
        {
            Run(() =>
            {
                if (selectedId <= 0 || settlements.ActiveRow?.IsDataRow != true)
                    throw new InvalidOperationException("Select an item in Settlement first.");
                long id = Convert.ToInt64(settlements.ActiveRow.Cells["ItemId"].Value);
                var assigned = items.Rows.Cast<UltraGridRow>().FirstOrDefault(row => row.IsDataRow &&
                    Convert.ToInt64(row.Cells["ItemId"].Value) == id);
                if (assigned == null)
                    throw new InvalidOperationException("Select an item with currently assigned stock.");
                decimal systemQty = Convert.ToDecimal(assigned.Cells["AssignedStock"].Value);
                string itemName = Convert.ToString(assigned.Cells["ItemName"].Value);
                using (var dialog = new Form
                {
                    Text = "Record Physical Count - " + itemName, StartPosition = FormStartPosition.CenterParent,
                    Size = new Size(470, 220), BackColor = FormBackColor, Font = Font, ShowInTaskbar = false,
                    FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false
                })
                {
                    var actual = Number(1000000000, 4, 145);
                    actual.Value = systemQty;
                    var notes = TextEditor(235);
                    var fields = new FlowLayoutPanel
                    {
                        Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false,
                        Padding = new Padding(12), BackColor = FormBackColor
                    };
                    fields.Controls.Add(Label($"System Qty: {systemQty:0.####}"));
                    fields.Controls.Add(Field("Physical Qty", actual));
                    fields.Controls.Add(Field("Remarks", notes));
                    var actions = Flow();
                    actions.Dock = DockStyle.Bottom;
                    actions.Controls.Add(Button("Save Count", () => dialog.DialogResult = DialogResult.OK));
                    actions.Controls.Add(Button("Cancel", () => dialog.DialogResult = DialogResult.Cancel));
                    dialog.Controls.Add(fields);
                    dialog.Controls.Add(actions);
                    dialog.Shown += (sender, args) => actual.Focus();
                    if (dialog.ShowDialog(this) != DialogResult.OK) return;
                    using (var repository = new SalesmanRepository())
                        repository.Settle(selectedId, id, Convert.ToDecimal(actual.Value), notes.Text.Trim());
                    RefreshData();
                }
            });
        }

        private void RecordCount()
        {
            Run(() =>
            {
                if (selectedId <= 0) throw new InvalidOperationException("Select a salesman.");
                if (MessageBox.Show(this, $"Record physical quantity {Convert.ToDecimal(quantity.Value):0.####} for the selected item?", Text,
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                using (var repository = new SalesmanRepository()) repository.Settle(selectedId, SelectedItem(), Convert.ToDecimal(quantity.Value), remarks.Text);
                RefreshData();
            });
        }

        private void OpenAdjustment()
        {
            Run(() =>
            {
                if (selectedId <= 0) throw new InvalidOperationException("Select a salesman.");
                var rows = CheckedOrActiveItems();
                var row = items.ActiveRow != null && rows.Contains(items.ActiveRow) ? items.ActiveRow : rows[0];
                OpenStockAdjustment(Convert.ToInt64(row.Cells["ItemId"].Value), Convert.ToString(row.Cells["Barcode"].Value),
                    Convert.ToString(row.Cells["ItemName"].Value), Convert.ToString(row.Cells["Unit"].Value),
                    Convert.ToDecimal(row.Cells["BranchStock"].Value), selectedId);
            });
        }

        private void OpenStockAdjustment(long id, string barcode, string description, string unit, decimal branchStock, int owner)
        {
            var main = Application.OpenForms.OfType<Home>().FirstOrDefault();
            if (main == null) throw new InvalidOperationException("The main application window is unavailable.");
            var form = new Transaction.FrmStockAdjustment();
            form.Load += (s, e) => form.LoadSalesmanStockItem(checked((int)id), barcode, description, unit, branchStock, owner);
            main.OpenFormInTabSafe(form, $"Stock Adjustment - {description} - {owner} - {id}");
        }

        private void OpenDocument(object sender, DoubleClickRowEventArgs e)
        {
            if (e.Row == null || !e.Row.IsDataRow) return;
            var main = Application.OpenForms.OfType<Home>().FirstOrDefault();
            if (main == null || Convert.ToInt32(e.Row.Cells["FinYearId"].Value) != SessionContext.FinYearId) return;
            long id = Convert.ToInt64(e.Row.Cells["DocumentId"].Value);
            string kind = Convert.ToString(e.Row.Cells["SourceType"].Value);
            if (kind == "SALE")
            {
                using (var repository = new Repository.TransactionRepository.SalesRepository())
                {
                    var bill = repository.GetById(id);
                    var header = bill?.ListSales?.SingleOrDefault();
                    if (header == null || header.CancelFlag) return;
                    if (string.Equals(header.Status, "Hold", StringComparison.OrdinalIgnoreCase))
                    {
                        var invoice = new Transaction.frmSalesInvoice();
                        var lines = bill.ListSDetails.ToArray();
                        invoice.Load += (s, args) => { invoice.GetMyBill(header); invoice.LoadBillItems(lines); };
                        main.OpenFormInTabSafe(invoice, $"Held Sales Invoice #{id}");
                    }
                    else main.OpenFormInTabSafe(new Transaction.frmSalesInvoice(id), $"Sales Invoice #{id}");
                }
            }
            else if (kind == "RETURN")
            {
                var form = new Transaction.frmSalesReturn();
                form.Load += (s, args) => form.LoadSalesReturnDetails(checked((int)id));
                main.OpenFormInTabSafe(form, $"Sales Return #{id}");
            }
            else if (kind == "ADJUSTMENT")
            {
                using (var repository = new SalesmanRepository())
                {
                    int number = repository.GetAdjustmentNumber(id);
                    if (number <= 0) return;
                    var form = new Transaction.FrmStockAdjustment();
                    form.Load += (s, args) => form.LoadActivityAdjustment(number, SessionContext.BranchId, SessionContext.FinYearId);
                    main.OpenFormInTabSafe(form, $"Stock Adjustment #{number}");
                }
            }
        }

        private void ClearRuleEditor()
        {
            ruleKey.Value = 0;
            ruleCommission.Value = 0;
            ruleIncentive.Value = 0;
            ruleActive.Checked = true;
            ruleItemName.Text = string.Empty;
        }

        private void RemoveRule()
        {
            Run(() =>
            {
                if (!SessionContext.IsAdmin) throw new UnauthorizedAccessException("Only an administrator can remove earning rules.");
                if (selectedId <= 0 || rules.ActiveRow == null || !rules.ActiveRow.IsDataRow)
                    throw new InvalidOperationException("Select an earning rule in the grid first.");
                int ruleId = Convert.ToInt32(rules.ActiveRow.Cells["RuleId"].Value);
                if (MessageBox.Show(this, "Remove the selected earning rule? Previously recorded commission and incentive amounts will be retained.", Text,
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                using (var repository = new SalesmanRepository()) repository.DeleteRule(selectedId, ruleId);
                ClearRuleEditor();
                RefreshData();
            });
        }

        private void SaveRule()
        {
            Run(() =>
            {
                if (!SessionContext.IsAdmin) throw new UnauthorizedAccessException("Only an administrator can change earning rules.");
                if (selectedCancelled) throw new InvalidOperationException("This salesman has been cancelled.");
                if (selectedId <= 0 || Convert.ToDecimal(ruleKey.Value) <= 0) throw new InvalidOperationException("Select a salesman and enter an item or category ID.");
                using (var repository = new SalesmanRepository())
                    repository.SaveRule(selectedId, ruleScope.SelectedIndex == 0 ? (long?)Convert.ToDecimal(ruleKey.Value) : null,
                        ruleScope.SelectedIndex == 1 ? (int?)Convert.ToDecimal(ruleKey.Value) : null, Convert.ToDecimal(ruleCommission.Value), Convert.ToDecimal(ruleIncentive.Value), ruleActive.Checked);
                RefreshData();
            });
        }

        private void Run(Action action)
        {
            try { action(); }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        }
    }
}
