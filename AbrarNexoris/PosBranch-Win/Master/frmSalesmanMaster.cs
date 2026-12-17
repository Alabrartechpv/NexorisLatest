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
        private readonly FlowLayoutPanel dashboard = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, WrapContents = true };
        private readonly UltraGrid moving = Grid();
        private readonly UltraLabel totals = new UltraLabel { Height = 30, Padding = new Size(8, 4), Font = new Font("Tahoma", 9, FontStyle.Bold) };
        private DataTable people;
        private int selectedId;
        private bool selectedCancelled;
        private bool binding;
        private int reportVersion;
        private bool reportLoading;
        private readonly Dictionary<UltraGrid, DataTable> pendingGrids = new Dictionary<UltraGrid, DataTable>();
        private readonly long? itemFilter;

        public frmSalesmanMaster() : this(null, false) { }

        protected frmSalesmanMaster(long? itemId, bool readOnly)
        {
            itemFilter = itemId;
            reportOnly = readOnly;
            Text = reportOnly ? "Salesman Stock Report" : "Salesman Master";
            BackColor = Color.FromArgb(214, 230, 240);
            Font = new Font("Tahoma", 9);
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
            var stockPanel = new Panel { Dock = DockStyle.Fill };
            var transfer = Flow();
            assignmentItem.ReadOnly = true;
            var assignButton = Button("Assign from general", () => Transfer(0, selectedId));
            transfer.Controls.AddRange(new Control[] { Button("Load Item", PickAssignedItem), Field("Item", assignmentItem),
                Field("Quantity (base unit)", quantity), assignButton,
                Field("Transfer to", destination), Field("Remarks", remarks),
                Button("Transfer / return", () => Transfer(selectedId, SelectedAccount(destination))), Button("Remove Item", RemoveAssignedItem),
                Button("Stock adjustment", OpenAdjustment), Button("Record physical count", RecordCount) });
            transfer.SetFlowBreak(assignButton, true);
            stockPanel.Controls.Add(GridPanel(items, "AssignedItems"));
            if (!reportOnly) stockPanel.Controls.Add(transfer);
            AddTab(tabs, "Assigned Items", stockPanel);
            AddTab(tabs, "Stock Activity", activity);
            AddTab(tabs, "Sales", sales);
            AddTab(tabs, "Sales Return", returns);
            AddTab(tabs, "Adjustments", adjustments);
            AddTab(tabs, "Commission & Incentives", earnings);
            AddTab(tabs, "Settlement", settlements);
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
            tabs.SelectedTabChanged += (s, e) => ApplyPendingGrid();
            salesman.ValueChanged += (s, e) => { if (!binding) SelectSalesman(); };
            Load += (s, e) => Run(() =>
            {
                using (var repository = new SalesmanRepository()) repository.EnsureInstalled();
                LoadPeople();
            });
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
                pendingGrids.Remove(activity);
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

        private Control GridPanel(UltraGrid grid, string key)
        {
            var panel = new Panel { Dock = DockStyle.Fill, BackColor = BackColor };
            var footer = new UltraPanel { Dock = DockStyle.Bottom, Height = 27 };
            footer.Appearance.BackColor = GridHeaderBlue;
            footer.Appearance.BorderColor = GridFooterBorder;
            var theme = new FinancialReportGrid(this, grid, footer, () => Text + "_" + key,
                "StockValue", "AssignedQty", "SoldQty", "ReturnedQty", "AdjustmentQty", "AssignedStock",
                "HeldQty", "AvailableQty", "StockIn", "StockOut", "SalesValue", "CostValue", "Commission", "Incentive");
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
                    bool numeric = column.DataType == typeof(decimal) || column.DataType == typeof(double) || column.DataType == typeof(int) || column.DataType == typeof(long);
                    int width = column.Key == "ItemName" || column.Key == "Reason" || column.Key == "Remarks" ? 200
                        : column.Key == "Unit" ? 70 : column.Key == "Barcode" ? 115
                        : column.Key.EndsWith("Id", StringComparison.OrdinalIgnoreCase) ? 80 : numeric ? 108 : 145;
                    theme.ConfigureGridColumn(band, column.Key, caption, width,
                        column.DataType == typeof(decimal) || column.DataType == typeof(double) ? "0.####" : null,
                        numeric ? HAlign.Right : HAlign.Left, column.Header.VisiblePosition);
                }
                theme.ApplySavedLayout();
            };
            panel.Controls.Add(grid);
            panel.Controls.Add(footer);
            return panel;
        }

        private void BindGrid(UltraGrid grid, object data)
        {
            grid.DataSource = data;
            if (gridThemes.TryGetValue(grid, out FinancialReportGrid theme)) theme.DataBound();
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
            pendingGrids.Clear();
            selectedId = 0;
            selectedCancelled = false;
            binding = true;
            salesman.SelectedIndex = -1;
            binding = false;
            name.Text = string.Empty; phone.Text = string.Empty; linkedUser.Value = 0;
            joined.Value = DateTime.Today; commission.Value = 0; incentive.Value = 0; target.Value = 0; active.Checked = true;
            if (!reportOnly) name.Focus();
            foreach (var grid in new[] { items, activity, sales, returns, adjustments, earnings, settlements, rules, allocation, moving }) BindGrid(grid, null);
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
                        DataRow item = data.Tables[0].Rows[0];
                        items.Selected.Rows.Clear();
                        items.ActiveRow = null;
                        SelectAssignmentItem(dialog.SelectedItemId, Convert.ToString(item["ItemName"]), Convert.ToDecimal(item["GeneralStock"]));
                    }
                    quantity.Focus();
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
                pendingGrids.Clear();
                foreach (var grid in gridThemes.Keys) BindGrid(grid, null);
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
                    using (DataSet data = repository.Report(id, start, end, itemFilter))
                    {
                        var stock = data.Tables[0].Copy();
                        var assigned = stock.Clone();
                        foreach (DataRow row in stock.Rows)
                            if (reportOnly || id == 0 || itemFilter.HasValue || Convert.ToDecimal(row["AssignedStock"]) != 0 || Convert.ToDecimal(row["HeldQty"]) != 0)
                                assigned.ImportRow(row);
                        return new[]
                        {
                            stock, assigned, data.Tables[1].Copy(), Filter(data.Tables[1], "SALE"),
                            Filter(data.Tables[1], "RETURN"), Filter(data.Tables[1], "ADJUSTMENT"),
                            data.Tables[2].Copy(), data.Tables[3].Copy(), data.Tables[4].Copy(),
                            !reportOnly && id > 0 ? repository.Rules(id) : new DataTable()
                        };
                    }
                });
                if (IsDisposed || Disposing || version != reportVersion) return;
                pendingGrids.Clear();
                pendingGrids[items] = tables[1];
                pendingGrids[activity] = tables[2];
                pendingGrids[sales] = tables[3];
                pendingGrids[returns] = tables[4];
                pendingGrids[adjustments] = tables[5];
                pendingGrids[earnings] = tables[6];
                pendingGrids[settlements] = tables[7];
                pendingGrids[allocation] = tables[8];
                if (!reportOnly) pendingGrids[rules] = tables[9];
                DataRow summary = tables[6].Rows[0];
                BindDashboard(tables[0], summary);
                ClearAssignmentItem();
                reportLoading = false;
                ApplyPendingGrid();
                totals.Text = $"Stock Value  {tables[0].Compute("SUM(StockValue)", ""):N2}     Net Sales  {summary["NetSales"]:N2}     Profit  {summary["GrossProfit"]:N2}     Commission  {summary["Commission"]:N2}     Incentive  {summary["Incentive"]:N2}";
            }
            catch (Exception ex)
            {
                if (IsDisposed || Disposing || version != reportVersion) return;
                pendingGrids.Clear();
                foreach (var grid in gridThemes.Keys) BindGrid(grid, null);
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

        private void ApplyPendingGrid()
        {
            if (reportLoading || tabs.SelectedTab == null) return;
            UltraGrid grid;
            switch (tabs.SelectedTab.Text)
            {
                case "Assigned Items": grid = items; break;
                case "Stock Activity": grid = activity; break;
                case "Sales": grid = sales; break;
                case "Sales Return": grid = returns; break;
                case "Adjustments": grid = adjustments; break;
                case "Commission & Incentives": grid = earnings; break;
                case "Settlement": grid = settlements; break;
                case "Earning Rules": grid = rules; break;
                case "Item stock by salesman": grid = allocation; break;
                case "Dashboard": grid = moving; break;
                default: return;
            }
            if (!pendingGrids.TryGetValue(grid, out DataTable table)) return;
            pendingGrids.Remove(grid);
            BindGrid(grid, table);
            if (grid == items)
            {
                items.ActiveRow = null;
                items.Selected.Rows.Clear();
                ClearAssignmentItem();
            }
        }

        private void BindDashboard(DataTable stock, DataRow summary)
        {
            foreach (Control control in dashboard.Controls.Cast<Control>().ToArray()) control.Dispose();
            decimal Total(string column) => stock.AsEnumerable().Sum(row => row.IsNull(column) ? 0m : Convert.ToDecimal(row[column]));
            void Tile(string caption, decimal value, string tab)
            {
                var button = new UltraButton
                {
                    Text = $"{caption}{Environment.NewLine}{value:N2}", Width = 175, Height = 74,
                    Font = new Font("Tahoma", 10, FontStyle.Bold)
                };
                StyleClassicButton(button);
                button.Click += (sender, args) => tabs.SelectedTab = tabs.Tabs.Cast<UltraTab>().First(page => page.Text == tab);
                dashboard.Controls.Add(button);
            }
            Tile("Assigned Stock Value", Total("StockValue"), "Assigned Items");
            Tile("Assigned Quantity", Total("AssignedQty"), "Stock Activity");
            Tile("Available Quantity", Total("AvailableQty"), "Assigned Items");
            Tile("Held Quantity", Total("HeldQty"), "Stock Activity");
            Tile("Sold Quantity", Total("SoldQty"), "Sales");
            Tile("Stock Adjustments", Total("AdjustmentQty"), "Adjustments");
            Tile("Net Sales", Convert.ToDecimal(summary["NetSales"]), "Sales");
            Tile("Gross Profit", Convert.ToDecimal(summary["GrossProfit"]), "Commission & Incentives");
            Tile("Commission", Convert.ToDecimal(summary["Commission"]), "Commission & Incentives");
            Tile("Incentive", Convert.ToDecimal(summary["Incentive"]), "Commission & Incentives");
            if (Convert.ToDecimal(target.Value) > 0)
                Tile("Target Achievement %", Convert.ToDecimal(summary["NetSales"]) * 100 / Convert.ToDecimal(target.Value), "Sales");
            var movement = stock.Clone();
            foreach (DataRow row in stock.Select("AssignedStock <> 0 OR SoldQty <> 0", "SoldQty DESC"))
                movement.ImportRow(row);
            pendingGrids[moving] = movement;
        }

        private static DataTable Filter(DataTable table, string kind)
        {
            var result = table.Clone();
            foreach (DataRow row in table.Select("SourceType = '" + kind + "'")) result.ImportRow(row);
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

        private void RemoveAssignedItem()
        {
            Run(() =>
            {
                if (!SessionContext.IsAdmin) throw new UnauthorizedAccessException("Only an administrator can remove assigned stock.");
                if (selectedId <= 0) throw new InvalidOperationException("Select a salesman first.");
                long itemId = SelectedItem();
                var row = items.ActiveRow;
                if (Convert.ToDecimal(row.Cells["HeldQty"].Value) != 0)
                    throw new InvalidOperationException("Release held bills before removing this item.");
                if (MessageBox.Show(this, $"Return all remaining {row.Cells["ItemName"].Value} stock to General Stock?", Text,
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                using (var repository = new SalesmanRepository())
                    repository.Transfer(selectedId, 0, itemId, 0, "Removed from salesman allocation", Guid.NewGuid(), removeAll: true);
                RefreshData();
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
                var main = Application.OpenForms.OfType<Home>().FirstOrDefault();
                if (main == null) return;
                long id = SelectedItem();
                var row = items.ActiveRow;
                var form = new Transaction.FrmStockAdjustment();
                form.Load += (s, e) => form.LoadSalesmanStockItem(checked((int)id), Convert.ToString(row.Cells["Barcode"].Value),
                    Convert.ToString(row.Cells["ItemName"].Value), Convert.ToString(row.Cells["Unit"].Value),
                    Convert.ToDecimal(row.Cells["BranchStock"].Value), selectedId);
                main.OpenFormInTabSafe(form, $"Stock Adjustment - {name.Text} - {id}");
            });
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
