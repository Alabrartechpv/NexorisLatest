using ModelClass;
using ModelClass.TransactionModels;
using PosBranch_Win.Accounts;
using PosBranch_Win.Master;
using PosBranch_Win.Transaction;
using Infragistics.Win;
using Infragistics.Win.Misc;
using Infragistics.Win.UltraWinEditors;
using Infragistics.Win.UltraWinGrid;
using Repository.ReportRepository;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlTypes;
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
    public class frmactivityreport : Form
    {
        internal const string Title = "Activity Report";
        private const string Snapshot = "Snapshot";
        private const string VoucherSnapshotColumn = "VoucherSnapshot";
        private const string ChangesColumn = "Changes";
        private const string ActionLabelColumn = "ActionLabel";
        private enum ReportPeriod
        {
            Range,
            AsOfNow,
            Today,
            Yesterday,
            ThisMonth,
            ThisYear
        }

        private readonly UltraComboEditor period = new UltraComboEditor { Width = 112 };
        private readonly UltraDateTimeEditor fromDate = new UltraDateTimeEditor();
        private readonly UltraDateTimeEditor toDate = new UltraDateTimeEditor();
        private readonly UltraComboEditor branch = new UltraComboEditor { Width = 170 };
        private readonly UltraComboEditor user = new UltraComboEditor { Width = 150 };
        private readonly UltraComboEditor counter = new UltraComboEditor { Width = 150 };
        private readonly UltraComboEditor category = new UltraComboEditor { Width = 125 };
        private readonly UltraComboEditor action = new UltraComboEditor { Width = 135 };
        private readonly UltraTextEditor search = new UltraTextEditor { Width = 280, MaxLength = 200 };
        private readonly UltraGrid gridReport = new UltraGrid { Name = "gridReport", Dock = DockStyle.Fill };
        private readonly UltraPanel gridFooter = new UltraPanel { Dock = DockStyle.Bottom };
        private readonly FinancialReportGrid reportGrid;
        private DataTable activityData;
        private string loadedSelection;
        private bool loading;

        public frmactivityreport()
        {
            Name = nameof(frmactivityreport);
            Text = Title;
            BackColor = FormBackColor;
            Font = new Font("Microsoft Sans Serif", 8.25F);
            ClientSize = new Size(1120, 650);
            KeyPreview = true;

            var filterPanel = CreatePanel(DockStyle.Top, FilterPanelBackColor, 74);
            var secondRow = AddFlow(filterPanel, 34);
            var firstRow = AddFlow(filterPanel, 34);
            AddFilter(firstRow, "Period", period);
            AddFilter(firstRow, "From", fromDate);
            AddFilter(firstRow, "To", toDate);
            AddFilter(firstRow, "Branch", branch);
            AddFilter(firstRow, "User", user);
            AddFilter(secondRow, "Category", category);
            AddFilter(secondRow, "Action", action);
            AddFilter(secondRow, "Counter", counter);
            AddFilter(secondRow, "Search", search);
            search.KeyDown += async (sender, e) =>
            {
                if (e.KeyCode != Keys.Enter)
                    return;
                e.SuppressKeyPress = true;
                await LoadReportAsync();
            };

            foreach (UltraDateTimeEditor editor in new[] { fromDate, toDate })
            {
                editor.Width = 125;
                editor.MaskInput = "{date}";
                editor.FormatString = "dd/MM/yyyy";
                StyleDateEditor(editor);
            }

            foreach (UltraComboEditor editor in new[] { period, branch, user, counter, category, action })
                StyleFilterCombo(editor, true);

            period.Items.Add(ReportPeriod.Range, "Range");
            period.Items.Add(ReportPeriod.AsOfNow, "As of Now");
            period.Items.Add(ReportPeriod.Today, "Today");
            period.Items.Add(ReportPeriod.Yesterday, "Yesterday");
            period.Items.Add(ReportPeriod.ThisMonth, "This Month");
            period.Items.Add(ReportPeriod.ThisYear, "This Year");
            period.ValueChanged += (sender, e) => ApplyPeriod();

            category.Items.Add("", "All categories");
            foreach (string name in new[] { "Transaction", "Payment", "Master", "User", "Counter" })
                category.Items.Add(name, name);
            PopulateOptions(branch, null, "All branches");
            PopulateOptions(user, null, "All users");
            PopulateOptions(counter, null, "All counters");
            PopulateOptions(action, null, "All actions");
            ResetSelection();

            var actionPanel = CreatePanel(DockStyle.Top, ActionPanelBackColor, 47);
            var actions = AddFlow(actionPanel, 43);
            AddAction(actions, "View Grid", async () => await LoadReportAsync());
            AddAction(actions, "Preview Grid", () => Preview(false));
            AddAction(actions, "Preview Report", () => Preview(true));
            AddAction(actions, "Export Grid", ExportGrid);
            AddAction(actions, "Column Chooser", () => reportGrid.ShowColumnChooserForm());
            AddAction(actions, "Reset Filters", async () => await ResetReportAsync());
            var toggle = AddAction(actions, "Hide Selection", null);
            toggle.Click += (sender, e) =>
            {
                filterPanel.Visible = !filterPanel.Visible;
                toggle.Text = filterPanel.Visible ? "Hide Selection" : "View Selection";
            };

            var body = CreatePanel(DockStyle.Fill, FormBackColor, 0);
            body.ClientArea.Controls.Add(gridReport);
            body.ClientArea.Controls.Add(gridFooter);
            Controls.Add(body);
            Controls.Add(actionPanel);
            Controls.Add(filterPanel);

            reportGrid = new FinancialReportGrid(this, gridReport, gridFooter, () => nameof(frmactivityreport));
            reportGrid.UseMatrixFooter("Module", count => $"Total ({count:N0} activities)", null);
            gridReport.InitializeLayout += InitializeGridLayout;
            gridReport.InitializeRow += StyleActivityRow;
            gridReport.MouseClick += OpenRowDetails;
            Load += async (sender, e) =>
            {
                reportGrid.Initialize();
                await LoadReportAsync(refreshOptions: true);
            };
            FormClosing += (sender, e) => reportGrid.SaveLayout();
            Disposed += (sender, e) => activityData?.Dispose();
            KeyDown += async (sender, e) =>
            {
                if (e.KeyCode != Keys.F5 && e.KeyCode != Keys.F6 && e.KeyCode != Keys.F7 && e.KeyCode != Keys.F8)
                    return;

                e.Handled = e.SuppressKeyPress = true;
                switch (e.KeyCode)
                {
                    case Keys.F5: await LoadReportAsync(); break;
                    case Keys.F6: Preview(false); break;
                    case Keys.F7: ExportGrid(); break;
                    case Keys.F8: Preview(true); break;
                }
            };
        }

        private static void StyleActivityRow(object sender, InitializeRowEventArgs e)
        {
            if (!e.Row.Cells.Exists("ActionType"))
                return;

            string action = Convert.ToString(e.Row.Cells["ActionType"].Value);
            Color color;
            switch (action)
            {
                case "SAVE": color = Color.FromArgb(0, 100, 46); break;
                case "UPDATE":
                case "REACTIVATE": color = Color.FromArgb(156, 66, 0); break;
                case "DELETE": color = Color.FromArgb(176, 25, 36); break;
                default: color = Color.Empty; break;
            }

            string[] columns = { ActionLabelColumn, Snapshot, ChangesColumn };
            foreach (string column in columns)
            {
                if (!e.Row.Cells.Exists(column))
                    continue;

                var appearance = e.Row.Cells[column].Appearance;
                appearance.ForeColor = color;
                appearance.FontData.Bold = color.IsEmpty ? DefaultableBoolean.Default : DefaultableBoolean.True;
            }
        }

        private void ResetSelection()
        {
            period.Value = ReportPeriod.ThisMonth;
            ApplyPeriod();
            branch.Value = user.Value = counter.Value = category.Value = action.Value = "";
            search.Text = "";
        }

        private void ApplyPeriod()
        {
            if (!(period.Value is ReportPeriod selected))
                return;

            DateTime today = DateTime.Today;
            fromDate.Enabled = toDate.Enabled = selected == ReportPeriod.Range;
            switch (selected)
            {
                case ReportPeriod.Range:
                    if (!(fromDate.Value is DateTime))
                        fromDate.Value = new DateTime(today.Year, today.Month, 1);
                    if (!(toDate.Value is DateTime))
                        toDate.Value = today;
                    break;
                case ReportPeriod.AsOfNow:
                    fromDate.Value = null;
                    toDate.Value = today;
                    break;
                case ReportPeriod.Today:
                    fromDate.Value = toDate.Value = today;
                    break;
                case ReportPeriod.Yesterday:
                    fromDate.Value = toDate.Value = today.AddDays(-1);
                    break;
                case ReportPeriod.ThisMonth:
                    fromDate.Value = new DateTime(today.Year, today.Month, 1);
                    toDate.Value = today;
                    break;
                case ReportPeriod.ThisYear:
                    fromDate.Value = new DateTime(today.Year, 1, 1);
                    toDate.Value = today;
                    break;
            }
        }

        private async Task ResetReportAsync()
        {
            if (loading)
                return;

            ResetSelection();
            reportGrid.ClearFilters();
            await LoadReportAsync(refreshOptions: true);
        }

        private async Task LoadReportAsync(bool refreshOptions = false)
        {
            if (loading)
                return;

            if (!Equals(period.Value, ReportPeriod.Range))
                ApplyPeriod();

            bool asOfNow = Equals(period.Value, ReportPeriod.AsOfNow);
            DateTime? from = asOfNow ? SqlDateTime.MinValue.Value : fromDate.Value as DateTime?;
            if (!from.HasValue || !(toDate.Value is DateTime to) || from.Value.Date > to.Date ||
                from.Value < SqlDateTime.MinValue.Value)
            {
                MessageBox.Show(this, "Select a valid From and To date.", Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int? selectedBranch = branch.Value is int branchId ? branchId : (int?)null;
            string selectedUser = user.Value as string;
            string selectedCounter = counter.Value as string;
            string selectedCategory = category.Value as string;
            string selectedAction = action.Value as string;
            string selectedSearch = search.Text.Trim();
            string dateCaption = asOfNow ? "As of Now" : $"{from.Value:dd-MMM-yyyy} to {to:dd-MMM-yyyy}";
            string selection = $"{dateCaption} | {branch.Text} | {category.Text} | {action.Text}";
            loading = UseWaitCursor = true;
            DataSet filters = null;
            DataTable newData = null;

            try
            {
                await Task.Run(() =>
                {
                    using (var repository = new ActivityReportRepository())
                    {
                        if (refreshOptions)
                            filters = repository.GetFilters();

                        using (DataSet data = repository.GetActivity(from.Value, to, selectedBranch,
                            selectedUser, selectedCounter, selectedCategory, selectedSearch, selectedAction, asOfNow))
                            newData = AddActivityDetails(data);
                    }
                });

                if (IsDisposed || Disposing)
                    return;

                if (filters != null)
                {
                    PopulateOptions(branch, filters.Tables[0], "All branches");
                    PopulateOptions(user, filters.Tables[1], "All users");
                    PopulateOptions(counter, filters.Tables[2], "All counters");
                    PopulateOptions(action, filters.Tables[3], "All actions", ActivityReportText.ActionLabel);
                }

                DataTable previous = activityData;
                activityData = newData;
                newData = null;
                gridReport.DataSource = activityData;
                reportGrid.DataBound();
                loadedSelection = selection;
                previous?.Dispose();
            }
            catch (Exception ex)
            {
                if (!IsDisposed && !Disposing)
                    MessageBox.Show(this, "Unable to load activity. " + ex.Message, Title, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                filters?.Dispose();
                newData?.Dispose();
                loading = false;
                if (!IsDisposed && !Disposing)
                    UseWaitCursor = false;
            }
        }

        private static void PopulateOptions(UltraComboEditor editor, DataTable options, string allCaption,
            Func<string, string> formatCaption = null)
        {
            object selected = editor.Value;
            editor.Items.Clear();
            editor.Items.Add("", allCaption);
            if (options != null)
            {
                foreach (DataRow option in options.Rows)
                {
                    object key = option[0];
                    string caption = Convert.ToString(option[option.Table.Columns.Count - 1]);
                    editor.Items.Add(key, formatCaption == null ? caption : formatCaption(caption));
                }
            }
            editor.Value = editor.Items.Cast<ValueListItem>().Any(item => Equals(item.DataValue, selected)) ? selected : "";
        }

        private static DataTable AddActivityDetails(DataSet result)
        {
            DataTable rows = result.Tables[0];
            var images = result.Tables[1].AsEnumerable().ToLookup(row => row.Field<Guid>("AnchorId"));
            result.Tables.Remove(rows);
            rows.Columns.Add(Snapshot, typeof(string));
            rows.Columns.Add(VoucherSnapshotColumn, typeof(JournalVoucher));
            rows.Columns.Add(ChangesColumn, typeof(string));
            rows.Columns.Add(ActionLabelColumn, typeof(string));

            rows.BeginLoadData();
            foreach (DataRow row in rows.Rows)
            {
                string module = Convert.ToString(row["Module"]);
                string action = Convert.ToString(row["ActionType"]);
                string source = Convert.ToString(row["Source"]);
                string notes = Convert.ToString(row["Details"]);
                string document = $"{module} {row["DocumentNo"]}".Trim();
                row[ActionLabelColumn] = ActivityReportText.ActionLabel(action);

                IEnumerable<DataRow> captured = row["AuditGroupId"] is Guid group
                    ? images[group] : Enumerable.Empty<DataRow>();
                if (module == "General Payment" || module == "General Receipt")
                {
                    JournalVoucher voucher = ActivityReportText.VoucherSnapshot(row, captured);
                    if (voucher != null)
                        row[VoucherSnapshotColumn] = voucher;

                    if (action == "DELETE")
                    {
                        object amount = voucher == null ? row["Amount"] : voucher.TotalDebit;
                        row[Snapshot] = ActivityReportText.Summary(action, module, string.Empty, amount);
                        continue;
                    }
                }

                if (action == "SAVE" || (action == "HOLD" && module == "Sales Invoice"))
                {
                    row[Snapshot] = ActivityReportText.SavedForm(module, notes, captured, row["Amount"]);
                    continue;
                }

                if (action != "UPDATE" && action != "REACTIVATE" && action != "DELETE")
                {
                    row[Snapshot] = ActivityReportText.Summary(action, module, notes, row["Amount"]);
                    continue;
                }

                bool documentEdit = ActivityReportText.IsInvoice(module) ||
                    module == "Sales Return" || module == "Purchase Return";
                var changes = action == "UPDATE" && documentEdit && source == "Activity log"
                    ? ActivityReportText.FormEdits(notes, document).ToList()
                    : new List<ActivityReportText.Detail>();
                if (changes.Count == 0)
                    changes.AddRange(ActivityReportText.CapturedChanges(captured,
                        action == "UPDATE" ? module : null, action == "UPDATE" && documentEdit));

                if (action == "UPDATE" && source == "Item activity log")
                {
                    if (changes.Count == 0)
                        changes.AddRange(ActivityReportText.FormEdits(notes, document));
                    else
                    {
                        string classification = ActivityReportText.ItemClassificationChanges(notes);
                        if (classification.Length > 0)
                            changes.Add(new ActivityReportText.Detail("Item details", null, document, classification));
                    }

                    foreach (var unit in ActivityReportText.ItemUnitChanges(notes))
                        if (!changes.Any(change => change.UnitAdded == unit.UnitAdded &&
                            string.Equals(change.Record, unit.Record, StringComparison.OrdinalIgnoreCase)))
                            changes.Add(unit);
                }

                string itemName = action == "UPDATE" && module == "Item Master"
                    ? ActivityReportText.ItemNameAtUpdate(notes, source == "Item activity log", captured)
                    : string.Empty;
                string changeText = string.Join(Environment.NewLine, changes.Select(change =>
                    change.UnitAdded.HasValue ||
                    string.Equals(change.Record, document, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(change.Record, itemName, StringComparison.OrdinalIgnoreCase)
                        ? change.Text : $"{change.Record} — {change.Text}").Distinct());
                if (itemName.Length > 0 && changeText.Length > 0)
                    changeText = $"{itemName} — {changeText}";

                string snapshot = action == "UPDATE" && module == "Sales Invoice"
                    ? ActivityReportText.SalesInvoiceUpdate(source == "Activity log" ? notes : string.Empty,
                        captured, row["Amount"], changeText)
                    : changeText;
                row[Snapshot] = snapshot.Length > 0 ? snapshot : action == "UPDATE"
                    ? "No field changes recorded." : ActivityReportText.Summary(action, module, notes, row["Amount"]);
                if (action != "DELETE")
                    row[ChangesColumn] = ActivityReportText.ShortDetailText(changeText);
            }
            rows.EndLoadData();
            return rows;
        }

        private async void OpenRowDetails(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
                return;

            UIElement element = gridReport.DisplayLayout.UIElement?.ElementFromPoint(e.Location);
            var clickedRow = element?.GetContext(typeof(UltraGridRow)) as UltraGridRow;
            if (!(clickedRow?.ListObject is DataRowView item))
                return;

            Home home = Application.OpenForms.OfType<Home>().FirstOrDefault();
            if (home == null || home.IsDisposed)
                return;

            DataRow row = item.Row;
            string module = Convert.ToString(row["Module"]);
            string action = Convert.ToString(row["ActionType"]);
            string document = Convert.ToString(row["DocumentNo"]);
            string source = Convert.ToString(row["Source"]);
            string title = string.IsNullOrWhiteSpace(document) ? module : $"{module} #{document}";
            try
            {
                Form form = CreateDocumentForm(row, module, action, document);
                if (form != null)
                {
                    string tabTitle = row[VoucherSnapshotColumn] is JournalVoucher
                        ? ActivityTabTitle(row, title, ActivityReportText.ActionLabel(action))
                        : title;
                    home.OpenFormInTabSafe(form, tabTitle);
                    return;
                }

                string value = Convert.ToString(row[Snapshot]);
                string detailTitle = ActivityTabTitle(row, title, ActivityReportText.ActionLabel(action));
                var cell = element.GetContext(typeof(UltraGridCell)) as UltraGridCell;
                Color textColor = cell?.Appearance.ForeColor ?? Color.Empty;

                if (action == "DELETE" && source == "Voucher deletion audit")
                {
                    int? branchId = row.Field<int?>("EventBranchId");
                    int? yearId = row.Field<int?>("EventFinYearId");
                    int? counterId = row.Field<int?>("EventCounterId");
                    DateTime activityDate = row.Field<DateTime>("ActivityDate");
                    using (DataTable archive = await Task.Run(() =>
                    {
                        using (var repository = new ActivityReportRepository())
                            return repository.GetDetails(branchId, yearId, counterId, module, document,
                                source, action, activityDate);
                    }))
                    {
                        if (archive.Rows.Count > 0)
                            value = Convert.ToString(archive.Rows[0]["Details"]);
                    }
                }

                if (!IsDisposed && !home.IsDisposed && !string.IsNullOrWhiteSpace(value))
                    home.OpenFormInTabSafe(CreateActivityTextForm(detailTitle, value, textColor), detailTitle);
            }
            catch (Exception ex)
            {
                if (!IsDisposed)
                    MessageBox.Show(this, ex.Message, "Unable to open activity", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private static string ActivityTabTitle(DataRow row, string title, string action)
        {
            DateTime activityDate = row.Field<DateTime>("ActivityDate");
            string branchName = Convert.ToString(row["BranchName"]);
            int? yearId = row.Field<int?>("EventFinYearId");
            return $"{title} - {action} ({branchName}, FY {yearId}, {activityDate:dd MMM yyyy HH:mm:ss.fff})";
        }

        private static Form CreateDocumentForm(DataRow row, string module, string action, string document)
        {
            if (row[VoucherSnapshotColumn] is JournalVoucher voucher)
            {
                string label = ActivityReportText.ActionLabel(action);
                if (module == "General Payment")
                    return new FrmGeneralPayment(voucher, label);
                if (module == "General Receipt")
                    return new FrmGeneralReceipt(voucher, label);
            }

            if (action == "DELETE")
                return null;

            int? branchId = row.Field<int?>("EventBranchId");
            int? yearId = row.Field<int?>("EventFinYearId");
            if (branchId != SessionContext.BranchId || (yearId.HasValue && yearId != SessionContext.FinYearId))
                return null;

            if (module == "Item Master" && Convert.ToString(row["Source"]) == "Item activity log")
            {
                using (var repository = new ActivityReportRepository())
                {
                    int? itemId = repository.GetLoggedItemId(document, branchId.Value,
                        yearId ?? SessionContext.FinYearId, row.Field<DateTime>("ActivityDate"));
                    return itemId.HasValue
                        ? LoadDocument(new frmItemMasterNew(), form => form.LoadItemById(itemId.Value))
                        : null;
                }
            }

            if (!int.TryParse(document, out int id) || id <= 0)
                return null;

            switch (module)
            {
                case "Salesman Stock Assignment":
                case "Salesman Settlement":
                    return new frmSalesmanStockReport();
                case "General Payment": return new FrmGeneralPayment(document);
                case "General Receipt": return new FrmGeneralReceipt(document);
                case "Vendor Payment": return new FrmPayment(id);
                case "Customer Receipt": return new FrmReceipt(id);
                case "Sales Invoice": return new frmSalesInvoice(id);
                case "Purchase Invoice":
                    using (var repository = new ActivityReportRepository())
                    {
                        int? purchaseId = repository.GetPurchaseId(id, branchId.Value, yearId ?? SessionContext.FinYearId);
                        return purchaseId.HasValue ? new FrmPurchase(purchaseId.Value) : null;
                    }
                case "Sales Return": return LoadDocument(new frmSalesReturn(), form => form.LoadSalesReturnDetails(id));
                case "Purchase Return": return LoadDocument(new frmPurchaseReturn(), form => form.LoadPurchaseReturnByNumber(id));
                case "Stock Adjustment": return LoadDocument(new FrmStockAdjustment(), form => form.LoadActivityAdjustment(id, branchId.Value, yearId ?? SessionContext.FinYearId));
                case "Item Master": return LoadDocument(new frmItemMasterNew(), form => form.LoadItemById(id));
                case "Ledger Master": return LoadDocument(new FrmLedgers(), form => form.LoadLedgerById(id));
                default: return null;
            }
        }

        private static T LoadDocument<T>(T form, Action<T> load) where T : Form
        {
            form.Load += (sender, args) => load(form);
            return form;
        }

        private static Form CreateActivityTextForm(string title, string value, Color textColor)
        {
            var viewer = new Form { Text = title };
            viewer.Controls.Add(new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                Text = value,
                ForeColor = textColor.IsEmpty ? SystemColors.WindowText : textColor
            });
            return viewer;
        }

        private void InitializeGridLayout(object sender, InitializeLayoutEventArgs e)
        {
            if (e.Layout.Bands.Count == 0 || !e.Layout.Bands[0].Columns.Exists("ActivityDate"))
                return;

            e.Layout.AutoFitStyle = AutoFitStyle.None;
            var main = e.Layout.Bands[0];
            foreach (string key in new[] { "RowVersion", "Details", "Source", "ActionType", "EventBranchId", "EventFinYearId", "EventCounterId", "AuditGroupId", VoucherSnapshotColumn })
                HideInternalColumn(main.Columns[key]);
            int position = 0;
            void Column(string key, string caption, int width, string format = null, HAlign align = HAlign.Left)
            {
                reportGrid.ConfigureGridColumn(main, key, caption, width, format, align, position++);
            }

            Column("ActivityDate", "Date and Time", 147, "dd-MMM-yyyy HH:mm:ss");
            Column("Module", "Form / Module", 184);
            Column(ActionLabelColumn, "Action", 95);
            Column(Snapshot, "Snapshot", 460);
            Column("DocumentNo", "Document / ID", 110);
            Column("Category", "Category", 95);
            Column("BranchName", "Branch", 145);
            Column("UserName", "User", 125);
            Column("CounterName", "Counter", 125);
            Column("Amount", "Amount", 105, "N2", HAlign.Right);
            Column("DocumentStatus", "Status at Event", 110);
            Column(ChangesColumn, "Changes", 390);
            main.Columns[ChangesColumn].Header.ToolTipText = "Double-click a Changes cell to read all recorded changes.";
            main.Columns[Snapshot].Header.ToolTipText = "Double-click a Snapshot cell to read all recorded details.";
            main.Columns[Snapshot].CellMultiLine = DefaultableBoolean.True;
            main.Override.RowSizing = RowSizing.AutoFree;
            main.Override.RowSizingAutoMaxLines = 3;
            main.Columns["Module"].CellAppearance.FontData.Bold = DefaultableBoolean.True;

            reportGrid.ApplySavedLayout();

            var snapshotHeader = main.Columns[Snapshot].Header;
            int actionPosition = main.Columns[ActionLabelColumn].Header.VisiblePosition;
            int snapshotPosition = snapshotHeader.VisiblePosition;
            int positionAfterAction = snapshotPosition < actionPosition ? actionPosition : actionPosition + 1;
            if (snapshotPosition != positionAfterAction)
                snapshotHeader.VisiblePosition = positionAfterAction;
        }

        private static void HideInternalColumn(UltraGridColumn column)
        {
            column.Hidden = true;
            column.ExcludeFromColumnChooser = ExcludeFromColumnChooser.True;
        }

        private bool HasVisibleRows()
        {
            if (reportGrid.GetVisibleDataRows().Any())
                return true;

            MessageBox.Show(this, "No activities match the current selection.", Title,
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return false;
        }

        private void Preview(bool includeReportHeader)
        {
            if (!HasVisibleRows())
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
                        document.Header.TextRight = loadedSelection;
                        document.Footer.TextLeft = $"Activities {reportGrid.GetVisibleDataRows().Count():N0}";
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
            if (!HasVisibleRows())
                return;

            using (var dialog = new SaveFileDialog
            {
                Filter = ReportPdfExporter.CsvAndPdfFilter,
                FileName = $"ActivityReport_{DateTime.Today:yyyyMMdd}.csv"
            })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return;

                try
                {
                    if (ReportPdfExporter.CheckAndExportPdf(dialog, gridReport, Title, loadedSelection))
                        return;

                    var columns = gridReport.DisplayLayout.Bands[0].Columns.Cast<UltraGridColumn>()
                        .Where(column => !column.Hidden && !column.IsChaptered)
                        .OrderBy(column => column.Header.VisiblePosition).ToArray();

                    if (columns.Length == 0)
                        throw new InvalidOperationException("Show at least one column before exporting.");

                    using (var writer = new StreamWriter(dialog.FileName, false, new UTF8Encoding(true)))
                    {
                        writer.WriteLine(string.Join(",", columns.Select(column => CsvValue(column.Header.Caption))));
                        foreach (UltraGridRow row in reportGrid.GetVisibleDataRows())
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

        private static FlowLayoutPanel AddFlow(UltraPanel panel, int height)
        {
            var flow = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = height,
                Padding = new Padding(8, 4, 0, 0),
                WrapContents = false
            };
            panel.ClientArea.Controls.Add(flow);
            return flow;
        }

        private static void AddFilter(FlowLayoutPanel row, string caption, Control editor)
        {
            var label = new UltraLabel { Text = caption, AutoSize = true, Margin = new Padding(3, 7, 2, 0) };
            StyleLabel(label);
            row.Controls.Add(label);
            row.Controls.Add(editor);
        }

        private static UltraButton AddAction(FlowLayoutPanel row, string caption, Action action)
        {
            var button = new UltraButton { Text = caption, Width = 110, Height = 29 };
            StyleClassicButton(button);
            if (action != null)
                button.Click += (sender, e) => action();
            row.Controls.Add(button);
            return button;
        }
    }
}
