using Infragistics.Win;
using Infragistics.Win.Misc;
using Infragistics.Win.UltraWinEditors;
using Infragistics.Win.UltraWinGrid;
using Infragistics.Win.UltraWinTabControl;
using ModelClass;
using Repository.MasterRepositry;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Security;
using System.Text;
using System.Windows.Forms;

namespace PosBranch_Win.Utilities
{
    public partial class FrmExcelImport : Form
    {
        private static readonly Color FormBackColor = Color.FromArgb(232, 246, 255);
        private static readonly Color PanelBackColor = Color.FromArgb(218, 234, 248);
        private static readonly Color BorderBlue = Color.FromArgb(118, 154, 198);
        private static readonly Color ControlTextColor = Color.FromArgb(18, 49, 102);
        private static readonly Color GridHeaderBlue = Color.FromArgb(93, 151, 214);
        private static readonly Color GridHeaderBlueDark = Color.FromArgb(67, 118, 184);
        private static readonly Color GridSelectedBlue = Color.FromArgb(173, 216, 255);
        private static readonly Color GridRowLine = Color.FromArgb(197, 217, 241);
        private static readonly Color GridAltRow = Color.FromArgb(246, 250, 255);
        private static readonly Color ButtonBlueTop = Color.FromArgb(232, 241, 252);
        private static readonly Color ButtonBlueBottom = Color.FromArgb(145, 181, 224);
        private static readonly Color ButtonLightOutline = Color.FromArgb(166, 183, 202);
        private static readonly Color ButtonTextBlue = Color.FromArgb(14, 47, 108);

        private readonly ExcelImportRepository _itemImportRepo = new ExcelImportRepository();
        private readonly MasterImportExportRepository _masterRepo = new MasterImportExportRepository();

        private UltraTabControl _tabControl;

        // ─── Tab 1: Import Data ──────────────────────────────────────────────────────
        private UltraComboEditor _cmbImportTable;
        private UltraButton _btnSampleFormat;
        private UltraTextEditor _txtExcelPath;
        private UltraButton _btnBrowseExcel;
        private UltraTextEditor _txtSheetName;
        private UltraComboEditor _cmbDuplicateMode;
        private UltraButton _btnLoadExcel;
        private UltraButton _btnImport;
        private UltraGrid _gridImportedData;
        private UltraGrid _gridProblemData;
        private Label _lblImportedHeader;
        private Label _lblProblemHeader;

        private DataTable _validPartyTable;
        private List<ExcelImportRepository.ImportRow> _validItemRows = new List<ExcelImportRepository.ImportRow>();

        // ─── Tab 2: Export ───────────────────────────────────────────────────────────
        private UltraComboEditor _cmbExportTable;
        private UltraLabel _lblItemType;
        private UltraComboEditor _cmbItemType;
        private UltraButton _btnSelectAllCols;
        private UltraGrid _gridTableColumns;
        private UltraGrid _gridExportColumns;
        private UltraButton _btnMoveRight;
        private UltraButton _btnMoveLeft;
        private UltraButton _btnMoveAllLeft;
        private UltraButton _btnRefreshExport;
        private Label _lblExportRowCount;
        private UltraGrid _gridExportPreview;
        private UltraButton _btnExportFile;

        private DataTable _dtTableColumns;
        private DataTable _dtExportColumns;
        private DataTable _dtExportPreview;

        public FrmExcelImport()
        {
            Text = "Import / Export Data";
            Size = new Size(1260, 740);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = FormBackColor;
            Font = new Font("Segoe UI", 9F);

            BuildIrsUi();
            Load += (s, e) =>
            {
                try { _itemImportRepo.LoadDBCaches(); } catch { }
                LoadExportColumnsForSelectedTable();
            };
        }

        private void BuildIrsUi()
        {
            _tabControl = new UltraTabControl
            {
                Dock = DockStyle.Fill,
                UseAppStyling = false,
                UseOsThemes = DefaultableBoolean.False
            };

            var tabImport = _tabControl.Tabs.Add("ImportData", "Import Data");
            var tabExport = _tabControl.Tabs.Add("Export", "Export");

            BuildImportTab(tabImport.TabPage);
            BuildExportTab(tabExport.TabPage);

            Controls.Add(_tabControl);
        }

        #region Tab 1: Import Data

        private void BuildImportTab(UltraTabPageControl page)
        {
            page.BackColor = FormBackColor;

            var topPanel = new UltraPanel
            {
                Dock = DockStyle.Top,
                Height = 96,
                UseAppStyling = false,
                UseOsThemes = DefaultableBoolean.False
            };
            topPanel.Appearance.BackColor = PanelBackColor;
            topPanel.Appearance.BorderColor = BorderBlue;
            topPanel.BorderStyle = UIElementBorderStyle.Solid;

            var lblTable = CreateLabel("Table Name", 12, 12);
            _cmbImportTable = CreateCombo(105, 8, 165);
            _cmbImportTable.Items.Add("ITEM", "ITEMMAST");
            _cmbImportTable.Items.Add("VENDOR", "VENDOR");
            _cmbImportTable.Items.Add("CUSTOMER", "CUSTOMER");
            _cmbImportTable.Value = "ITEM";
            _cmbImportTable.ValueChanged += (s, e) => ResetImportGrids();

            _btnSampleFormat = CreateActionButton("Generate Sample Format", 278, 7, 175, 26);
            _btnSampleFormat.Click += BtnSampleFormat_Click;

            var lblDup = CreateLabel("Duplicate", 468, 12);
            _cmbDuplicateMode = CreateCombo(535, 8, 95);
            _cmbDuplicateMode.Items.Add("Skip", "Skip");
            _cmbDuplicateMode.Items.Add("Merge", "Merge");
            _cmbDuplicateMode.Value = "Skip";

            var lblExcel = CreateLabel("Excel Path", 12, 41);
            _txtExcelPath = CreateTextBox(105, 37, 348);
            _btnBrowseExcel = CreateActionButton("...", 458, 37, 34, 23);
            _btnBrowseExcel.Click += BtnBrowseExcel_Click;

            var lblSheet = CreateLabel("Sheet Name", 12, 70);
            _txtSheetName = CreateTextBox(105, 66, 165);
            _txtSheetName.Text = "Sheet1";

            _btnLoadExcel = CreateActionButton("Load Excel", 278, 65, 110, 25);
            _btnLoadExcel.Click += BtnLoadExcel_Click;

            _btnImport = CreateActionButton("Import", 394, 65, 100, 25);
            _btnImport.Enabled = false;
            _btnImport.Click += BtnImport_Click;

            topPanel.ClientArea.Controls.AddRange(new Control[]
            {
                lblTable, _cmbImportTable, _btnSampleFormat, lblDup, _cmbDuplicateMode,
                lblExcel, _txtExcelPath, _btnBrowseExcel,
                lblSheet, _txtSheetName, _btnLoadExcel, _btnImport
            });

            var split = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Horizontal,
                SplitterWidth = 6,
                BackColor = BorderBlue
            };

            // Top: Imported Data
            var pnlTop = new Panel { Dock = DockStyle.Fill, BackColor = FormBackColor };
            _lblImportedHeader = new Label
            {
                Dock = DockStyle.Top,
                Height = 24,
                Text = "  Imported Data (Valid Rows: 0)",
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = ControlTextColor,
                BackColor = PanelBackColor,
                TextAlign = ContentAlignment.MiddleLeft
            };
            _gridImportedData = new UltraGrid { Dock = DockStyle.Fill };
            StyleGrid(_gridImportedData);
            pnlTop.Controls.Add(_gridImportedData);
            pnlTop.Controls.Add(_lblImportedHeader);

            // Bottom: Problem Data
            var pnlBottom = new Panel { Dock = DockStyle.Fill, BackColor = FormBackColor };
            _lblProblemHeader = new Label
            {
                Dock = DockStyle.Top,
                Height = 24,
                Text = "  Problem Data (Invalid / Duplicate Rows: 0)",
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(180, 28, 28),
                BackColor = Color.FromArgb(255, 240, 240),
                TextAlign = ContentAlignment.MiddleLeft
            };
            _gridProblemData = new UltraGrid { Dock = DockStyle.Fill };
            StyleGrid(_gridProblemData);
            _gridProblemData.InitializeRow += (s, e) =>
            {
                if (e.Row.Cells.Exists("ProblemReason"))
                {
                    e.Row.Cells["ProblemReason"].Appearance.ForeColor = Color.FromArgb(180, 28, 28);
                    e.Row.Cells["ProblemReason"].Appearance.FontData.Bold = DefaultableBoolean.True;
                }
            };
            pnlBottom.Controls.Add(_gridProblemData);
            pnlBottom.Controls.Add(_lblProblemHeader);

            split.Panel1.Controls.Add(pnlTop);
            split.Panel2.Controls.Add(pnlBottom);
            Load += (s, e) => { try { split.SplitterDistance = Math.Max(150, split.Height / 2); } catch { } };
            split.Resize += (s, e) => { if (split.Height > 200 && split.SplitterDistance < 100) split.SplitterDistance = split.Height / 2; };

            page.Controls.Add(split);
            page.Controls.Add(topPanel);
        }

        private void ResetImportGrids()
        {
            _validPartyTable = null;
            _validItemRows.Clear();
            _gridImportedData.DataSource = null;
            _gridProblemData.DataSource = null;
            _lblImportedHeader.Text = "  Imported Data (Valid Rows: 0)";
            _lblProblemHeader.Text = "  Problem Data (Invalid / Duplicate Rows: 0)";
            _btnImport.Enabled = false;
        }

        private void BtnSampleFormat_Click(object sender, EventArgs e)
        {
            string initialTable = Convert.ToString(_cmbImportTable.Value) ?? "ITEM";

            using (var dlg = new Form
            {
                Text = "Excel Template",
                Size = new Size(640, 480),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                BackColor = FormBackColor,
                Font = new Font("Segoe UI", 9F)
            })
            {
                var topBar = new UltraPanel { Dock = DockStyle.Top, Height = 68, UseAppStyling = false, UseOsThemes = DefaultableBoolean.False };
                topBar.Appearance.BackColor = PanelBackColor;
                topBar.Appearance.BorderColor = BorderBlue;
                topBar.BorderStyle = UIElementBorderStyle.Solid;

                var lblTbl = CreateLabel("Table Name", 12, 12);
                var cmbTbl = CreateCombo(95, 8, 175);
                cmbTbl.Items.Add("ITEM", "ITEM");
                cmbTbl.Items.Add("VENDOR", "VENDOR");
                cmbTbl.Items.Add("CUSTOMER", "CUSTOMER");
                cmbTbl.Value = initialTable;

                var chkMultiUom = new CheckBox
                {
                    Text = "Include Multi-UOM",
                    Location = new Point(285, 11),
                    AutoSize = true,
                    ForeColor = ControlTextColor,
                    Visible = string.Equals(initialTable, "ITEM", StringComparison.OrdinalIgnoreCase)
                };

                var btnSelAll = CreateActionButton("Select All", 12, 37, 90, 25);
                var btnUnSelAll = CreateActionButton("UnSelect All", 108, 37, 95, 25);
                topBar.ClientArea.Controls.AddRange(new Control[] { lblTbl, cmbTbl, chkMultiUom, btnSelAll, btnUnSelAll });

                var gridCols = new UltraGrid { Dock = DockStyle.Fill };
                StyleGrid(gridCols);
                gridCols.DisplayLayout.Override.AllowUpdate = DefaultableBoolean.True;
                gridCols.DisplayLayout.Override.CellClickAction = CellClickAction.EditAndSelectText;

                DataTable dtCols = null;
                Action loadCols = () =>
                {
                    string t = Convert.ToString(cmbTbl.Value) ?? "ITEM";
                    chkMultiUom.Visible = string.Equals(t, "ITEM", StringComparison.OrdinalIgnoreCase);

                    dtCols = new DataTable();
                    dtCols.Columns.Add("Selection", typeof(bool));
                    dtCols.Columns.Add("Column_Name", typeof(string));
                    dtCols.Columns.Add("Column_Description", typeof(string));
                    dtCols.Columns.Add("IsRequired", typeof(bool));

                    foreach (var c in _masterRepo.GetColumnsForTable(t))
                    {
                        dtCols.Rows.Add(true, c.ColumnName, c.Description, c.IsRequired);
                    }

                    gridCols.DataSource = dtCols;
                    if (gridCols.DisplayLayout.Bands.Count > 0)
                    {
                        var b = gridCols.DisplayLayout.Bands[0];
                        b.Columns["Selection"].Width = 65;
                        b.Columns["Column_Name"].Width = 175;
                        b.Columns["Column_Name"].CellActivation = Activation.NoEdit;
                        b.Columns["Column_Description"].Width = 340;
                        b.Columns["Column_Description"].CellActivation = Activation.NoEdit;
                        b.Columns["IsRequired"].Hidden = true;
                    }
                };

                cmbTbl.ValueChanged += (s2, e2) => loadCols();
                btnSelAll.Click += (s2, e2) =>
                {
                    if (dtCols == null) return;
                    foreach (DataRow r in dtCols.Rows) r["Selection"] = true;
                };
                btnUnSelAll.Click += (s2, e2) =>
                {
                    if (dtCols == null) return;
                    foreach (DataRow r in dtCols.Rows)
                    {
                        bool req = r["IsRequired"] != DBNull.Value && Convert.ToBoolean(r["IsRequired"]);
                        r["Selection"] = req;
                    }
                };

                var bottomBar = new UltraPanel { Dock = DockStyle.Bottom, Height = 44, UseAppStyling = false, UseOsThemes = DefaultableBoolean.False };
                bottomBar.Appearance.BackColor = PanelBackColor;
                bottomBar.Appearance.BorderColor = BorderBlue;
                bottomBar.BorderStyle = UIElementBorderStyle.Solid;

                var btnGen = CreateActionButton("Generate Sample Format", 12, 8, 175, 28);
                var btnCancel = CreateActionButton("Cancel", 195, 8, 95, 28);
                btnCancel.Click += (s2, e2) => dlg.Close();

                btnGen.Click += (s2, e2) =>
                {
                    gridCols.UpdateData();
                    if (dtCols == null) return;

                    var selectedCols = dtCols.Rows.Cast<DataRow>()
                        .Where(r => r["Selection"] != DBNull.Value && Convert.ToBoolean(r["Selection"]))
                        .Select(r => Convert.ToString(r["Column_Name"]))
                        .ToList();

                    if (selectedCols.Count == 0)
                    {
                        MessageBox.Show("Please select at least one column.", "Excel Template", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    string t = Convert.ToString(cmbTbl.Value) ?? "ITEM";
                    DataTable fullSample = _masterRepo.GetSampleTable(t);
                    DataTable filteredSample = new DataTable(t);
                    foreach (string col in selectedCols)
                    {
                        if (fullSample.Columns.Contains(col))
                            filteredSample.Columns.Add(col, typeof(string));
                    }

                    foreach (DataRow src in fullSample.Rows)
                    {
                        DataRow dst = filteredSample.NewRow();
                        foreach (DataColumn c in filteredSample.Columns)
                            dst[c.ColumnName] = src[c.ColumnName];
                        filteredSample.Rows.Add(dst);
                    }

                    if (chkMultiUom.Visible && chkMultiUom.Checked && filteredSample.Columns.Contains("Packing"))
                    {
                        DataRow extra = filteredSample.NewRow();
                        foreach (DataColumn c in filteredSample.Columns)
                            extra[c.ColumnName] = filteredSample.Rows[0][c.ColumnName];
                        if (filteredSample.Columns.Contains("Unit")) extra["Unit"] = "BOX";
                        if (filteredSample.Columns.Contains("Packing")) extra["Packing"] = "12";
                        if (filteredSample.Columns.Contains("Barcode")) extra["Barcode"] = "8901234567891";
                        filteredSample.Rows.Add(extra);
                    }

                    using (var saveDlg = new SaveFileDialog
                    {
                        Title = "Save Sample Format",
                        Filter = "Excel Workbook (*.xlsx)|*.xlsx|CSV File (*.csv)|*.csv",
                        FileName = $"{t}_SampleFormat.xlsx"
                    })
                    {
                        if (saveDlg.ShowDialog(dlg) != DialogResult.OK) return;
                        if (saveDlg.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
                            WriteCsv(filteredSample, saveDlg.FileName);
                        else
                            WriteXlsx(filteredSample, saveDlg.FileName, _txtSheetName.Text.Trim());

                        MessageBox.Show($"Sample format saved to:\n{saveDlg.FileName}", "Sample Format", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        dlg.Close();
                    }
                };

                bottomBar.ClientArea.Controls.AddRange(new Control[] { btnGen, btnCancel });
                dlg.Controls.Add(gridCols);
                dlg.Controls.Add(topBar);
                dlg.Controls.Add(bottomBar);

                loadCols();
                dlg.ShowDialog(this);
            }
        }

        private void BtnBrowseExcel_Click(object sender, EventArgs e)
        {
            using (var dlg = new OpenFileDialog
            {
                Title = "Select Excel / CSV File",
                Filter = "Excel & CSV Files (*.xlsx;*.xls;*.csv)|*.xlsx;*.xls;*.csv|All Files (*.*)|*.*"
            })
            {
                if (dlg.ShowDialog() == DialogResult.OK)
                    _txtExcelPath.Text = dlg.FileName;
            }
        }

        private void BtnLoadExcel_Click(object sender, EventArgs e)
        {
            string path = _txtExcelPath.Text.Trim();
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                MessageBox.Show("Please select a valid Excel or CSV file.", "Load Excel", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                Cursor.Current = Cursors.WaitCursor;
                DataTable loaded = ReadInputFile(path, _txtSheetName.Text.Trim());
                if (loaded == null || loaded.Rows.Count == 0)
                {
                    MessageBox.Show("No rows found in the selected file/sheet.", "Load Excel", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                string table = Convert.ToString(_cmbImportTable.Value) ?? "ITEM";
                bool isMerge = string.Equals(Convert.ToString(_cmbDuplicateMode.Value), "Merge", StringComparison.OrdinalIgnoreCase);

                if (string.Equals(table, "ITEM", StringComparison.OrdinalIgnoreCase))
                {
                    LoadAndValidateItems(loaded, isMerge);
                }
                else
                {
                    var split = _masterRepo.ValidatePartyTable(table, loaded, isMerge);
                    _validPartyTable = split.ValidTable;
                    _validItemRows.Clear();

                    _gridImportedData.DataSource = split.ValidTable;
                    _gridProblemData.DataSource = split.ProblemTable;
                    _lblImportedHeader.Text = $"  Imported Data (Valid Rows: {split.ValidTable.Rows.Count})";
                    _lblProblemHeader.Text = $"  Problem Data (Invalid / Duplicate Rows: {split.ProblemTable.Rows.Count})";
                    _btnImport.Enabled = split.ValidTable.Rows.Count > 0;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading file: {ex.Message}", "Load Excel Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Cursor.Current = Cursors.Default;
            }
        }

        private void LoadAndValidateItems(DataTable loaded, bool isMerge)
        {
            _itemImportRepo.LoadDBCaches();
            var rawRows = new List<ExcelImportRepository.ImportRow>();
            int idx = 0;

            foreach (DataRow dr in loaded.Rows)
            {
                idx++;
                var row = new ExcelImportRepository.ImportRow
                {
                    RowIndex = idx,
                    Barcode = GetColVal(dr, "Barcode", "IM_ITEMNO", "BarCode"),
                    Description = GetColVal(dr, "Description", "IM_DESCRIPTION", "ItemName"),
                    ItemType = GetColVal(dr, "ItemType", "IM_TYPE"),
                    Category = GetColVal(dr, "Category", "IM_CATEGORY"),
                    Brand = GetColVal(dr, "Brand", "IM_BRAND"),
                    Group = GetColVal(dr, "Group", "IM_GROUP"),
                    Unit = GetColVal(dr, "Unit", "IU_UOM", "IM_UOM", "UOM", "BaseUnit"),
                    Packing = ParseDbl(GetColVal(dr, "Packing", "IU_RATE"), 1.0),
                    Cost = ParseDbl(GetColVal(dr, "Cost", "IM_UNITCOST"), 0.0),
                    RetailPrice = ParseDbl(GetColVal(dr, "RetailPrice", "IM_SALESPRICE", "SellingPrice"), 0.0),
                    WholeSalePrice = ParseDbl(GetColVal(dr, "WholeSalePrice", "IM_SALESPRICE2"), 0.0),
                    MRP = ParseDbl(GetColVal(dr, "MRP"), 0.0),
                    CardPrice = ParseDbl(GetColVal(dr, "CardPrice"), 0.0),
                    CreditPrice = ParseDbl(GetColVal(dr, "CreditPrice"), 0.0),
                    StaffPrice = ParseDbl(GetColVal(dr, "StaffPrice"), 0.0),
                    MinPrice = ParseDbl(GetColVal(dr, "MinPrice", "IM_MINPRICE"), 0.0),
                    OpnStk = ParseDbl(GetColVal(dr, "OpnStk", "OpeningStock"), 0.0),
                    ReOrder = ParseDbl(GetColVal(dr, "ReOrder", "IM_QTYALERT"), 0.0),
                    TaxType = GetColVal(dr, "TaxType", "IM_SALESTAX"),
                    TaxPer = ParseDbl(GetColVal(dr, "TaxPer"), 0.0),
                    HSNCode = GetColVal(dr, "HSNCode"),
                    AlternativeBarcodes = GetColVal(dr, "AlternativeBarcodes", "IU_BARCODE"),
                    OrderCycleDays = (int)ParseDbl(GetColVal(dr, "OrderCycleDays"), 7),
                    BoxQty = ParseDbl(GetColVal(dr, "BoxQty"), 1.0),
                    Perishable = GetColVal(dr, "Perishable")
                };
                if (string.IsNullOrWhiteSpace(row.Perishable)) row.Perishable = "N";
                rawRows.Add(row);
            }

            var seenItemVariants = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var r in rawRows)
            {
                var errs = new List<string>();
                if (string.IsNullOrWhiteSpace(r.Barcode))
                {
                    errs.Add("Missing Barcode.");
                }
                else
                {
                    string unitKey = string.IsNullOrWhiteSpace(r.Unit) ? "PCS" : r.Unit.Trim();
                    string variantKey = $"{r.Barcode.Trim()}|{unitKey}|{r.Packing}|{r.RetailPrice}|{r.Cost}";
                    if (!seenItemVariants.Add(variantKey))
                        errs.Add($"Duplicate Barcode/Unit/Price '{r.Barcode}' in file.");
                    else if (!isMerge && _itemImportRepo.ExistingBarcodes.Contains(r.Barcode))
                        errs.Add($"Barcode '{r.Barcode}' already exists (Duplicate=Skip).");
                }

                if (string.IsNullOrWhiteSpace(r.Description))
                    errs.Add("Missing Description.");

                if (errs.Count > 0)
                {
                    r.HasError = true;
                    r.StatusMessage = string.Join(" | ", errs);
                }
            }

            var validList = rawRows.Where(r => !r.HasError).ToList();
            var problemList = rawRows.Where(r => r.HasError).ToList();
            _validItemRows = validList;
            _validPartyTable = null;

            _gridImportedData.DataSource = BuildItemGridTable(validList, false);
            _gridProblemData.DataSource = BuildItemGridTable(problemList, true);
            _lblImportedHeader.Text = $"  Imported Data (Valid Rows: {validList.Count})";
            _lblProblemHeader.Text = $"  Problem Data (Invalid / Duplicate Rows: {problemList.Count})";
            _btnImport.Enabled = validList.Count > 0;
        }

        private static DataTable BuildItemGridTable(List<ExcelImportRepository.ImportRow> rows, bool includeProblemReason)
        {
            var dt = new DataTable();
            dt.Columns.Add("RowNo", typeof(int));
            if (includeProblemReason) dt.Columns.Add("ProblemReason", typeof(string));
            dt.Columns.Add("Barcode", typeof(string));
            dt.Columns.Add("Description", typeof(string));
            dt.Columns.Add("ItemType", typeof(string));
            dt.Columns.Add("Category", typeof(string));
            dt.Columns.Add("Brand", typeof(string));
            dt.Columns.Add("Group", typeof(string));
            dt.Columns.Add("Unit", typeof(string));
            dt.Columns.Add("Packing", typeof(double));
            dt.Columns.Add("Cost", typeof(double));
            dt.Columns.Add("RetailPrice", typeof(double));
            dt.Columns.Add("WholeSalePrice", typeof(double));
            dt.Columns.Add("MRP", typeof(double));
            dt.Columns.Add("CardPrice", typeof(double));
            dt.Columns.Add("CreditPrice", typeof(double));
            dt.Columns.Add("StaffPrice", typeof(double));
            dt.Columns.Add("MinPrice", typeof(double));
            dt.Columns.Add("OpnStk", typeof(double));
            dt.Columns.Add("ReOrder", typeof(double));
            dt.Columns.Add("TaxType", typeof(string));
            dt.Columns.Add("TaxPer", typeof(double));
            dt.Columns.Add("HSNCode", typeof(string));
            dt.Columns.Add("OrderCycleDays", typeof(int));
            dt.Columns.Add("BoxQty", typeof(double));
            dt.Columns.Add("Perishable", typeof(string));

            foreach (var r in rows)
            {
                if (includeProblemReason)
                {
                    dt.Rows.Add(r.RowIndex, r.StatusMessage, r.Barcode, r.Description, r.ItemType, r.Category, r.Brand, r.Group,
                        r.Unit, r.Packing, r.Cost, r.RetailPrice, r.WholeSalePrice, r.MRP, r.CardPrice, r.CreditPrice,
                        r.StaffPrice, r.MinPrice, r.OpnStk, r.ReOrder, r.TaxType, r.TaxPer, r.HSNCode, r.OrderCycleDays, r.BoxQty, r.Perishable);
                }
                else
                {
                    dt.Rows.Add(r.RowIndex, r.Barcode, r.Description, r.ItemType, r.Category, r.Brand, r.Group,
                        r.Unit, r.Packing, r.Cost, r.RetailPrice, r.WholeSalePrice, r.MRP, r.CardPrice, r.CreditPrice,
                        r.StaffPrice, r.MinPrice, r.OpnStk, r.ReOrder, r.TaxType, r.TaxPer, r.HSNCode, r.OrderCycleDays, r.BoxQty, r.Perishable);
                }
            }
            return dt;
        }

        private void BtnImport_Click(object sender, EventArgs e)
        {
            string table = Convert.ToString(_cmbImportTable.Value) ?? "ITEM";
            bool isMerge = string.Equals(Convert.ToString(_cmbDuplicateMode.Value), "Merge", StringComparison.OrdinalIgnoreCase);

            try
            {
                Cursor.Current = Cursors.WaitCursor;
                _btnImport.Enabled = false;

                if (string.Equals(table, "ITEM", StringComparison.OrdinalIgnoreCase))
                {
                    if (_validItemRows == null || _validItemRows.Count == 0) return;
                    var res = _itemImportRepo.ImportProducts(_validItemRows, isMerge ? "Merge" : "Skip", true, false, null);
                    var failed = res.Rows.Where(x => x.HasError).ToList();
                    MessageBox.Show(
                        $"Item Import Completed!\n\nCreated: {res.NewItemsCreated}\nUpdated: {res.ItemsUpdated}\nSucceeded: {res.SucceededCount}\nFailed: {res.FailedCount}",
                        "Import Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    if (failed.Count > 0)
                    {
                        _gridProblemData.DataSource = BuildItemGridTable(failed, true);
                        _lblProblemHeader.Text = $"  Problem Data (Failed Rows: {failed.Count})";
                    }
                    else
                    {
                        ResetImportGrids();
                    }
                }
                else
                {
                    if (_validPartyTable == null || _validPartyTable.Rows.Count == 0) return;
                    var res = _masterRepo.ImportParties(table, _validPartyTable);
                    string msg = $"{table} Import Completed!\n\nImported: {res.SuccessCount}\nSkipped: {res.SkippedCount}\nErrors: {res.Errors.Count}";
                    if (res.Errors.Count > 0) msg += "\n\n" + string.Join("\n", res.Errors.Take(10));
                    MessageBox.Show(msg, "Import Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    ResetImportGrids();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Import failed: {ex.Message}", "Import Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Cursor.Current = Cursors.Default;
            }
        }

        #endregion

        #region Tab 2: Export

        private void BuildExportTab(UltraTabPageControl page)
        {
            page.BackColor = FormBackColor;

            // Top bar
            var topBar = new UltraPanel { Dock = DockStyle.Top, Height = 68, UseAppStyling = false, UseOsThemes = DefaultableBoolean.False };
            topBar.Appearance.BackColor = PanelBackColor;
            topBar.Appearance.BorderColor = BorderBlue;
            topBar.BorderStyle = UIElementBorderStyle.Solid;

            var lblTable = CreateLabel("Table Name", 12, 12);
            _cmbExportTable = CreateCombo(100, 8, 165);
            _cmbExportTable.Items.Add("ITEM", "ITEM");
            _cmbExportTable.Items.Add("VENDOR", "VENDOR");
            _cmbExportTable.Items.Add("CUSTOMER", "CUSTOMER");
            _cmbExportTable.Value = "ITEM";
            _cmbExportTable.ValueChanged += (s, e) => LoadExportColumnsForSelectedTable();

            _lblItemType = CreateLabel("Item Type", 285, 12);
            _cmbItemType = CreateCombo(360, 8, 220);
            _cmbItemType.Items.Add("ALL", "ALL ITEM TYPES");
            _cmbItemType.Items.Add("Stock Item", "STOCK ITEM");
            _cmbItemType.Items.Add("Service Item", "SERVICE ITEM");
            _cmbItemType.Value = "ALL";

            _btnSelectAllCols = CreateActionButton("Select All", 12, 37, 110, 25);
            _btnSelectAllCols.Click += (s, e) =>
            {
                if (_dtTableColumns == null) return;
                bool selectAll = string.Equals(_btnSelectAllCols.Text, "Select All", StringComparison.OrdinalIgnoreCase);
                foreach (DataRow r in _dtTableColumns.Rows) r["Selection"] = selectAll;
                _btnSelectAllCols.Text = selectAll ? "Unselect All" : "Select All";
            };

            topBar.ClientArea.Controls.AddRange(new Control[] { lblTable, _cmbExportTable, _lblItemType, _cmbItemType, _btnSelectAllCols });

            // Middle Dual-List Column Picker
            var pickerPanel = new Panel { Dock = DockStyle.Top, Height = 230, BackColor = FormBackColor, Padding = new Padding(8, 6, 8, 4) };

            var leftBox = new Panel { Dock = DockStyle.Left, Width = 540, BackColor = FormBackColor };
            var lblLeft = new Label { Dock = DockStyle.Top, Height = 22, Text = "Table Columns", Font = new Font("Segoe UI", 9.5F, FontStyle.Bold), ForeColor = ControlTextColor };
            _gridTableColumns = new UltraGrid { Dock = DockStyle.Fill };
            StyleGrid(_gridTableColumns);
            _gridTableColumns.DisplayLayout.Override.AllowUpdate = DefaultableBoolean.True;
            _gridTableColumns.DisplayLayout.Override.CellClickAction = CellClickAction.EditAndSelectText;
            leftBox.Controls.Add(_gridTableColumns);
            leftBox.Controls.Add(lblLeft);

            var midBtns = new Panel { Dock = DockStyle.Left, Width = 58, BackColor = FormBackColor };
            _btnMoveRight = CreateActionButton(">", 10, 52, 38, 28);
            _btnMoveLeft = CreateActionButton("<", 10, 96, 38, 28);
            _btnMoveAllLeft = CreateActionButton("<<", 10, 132, 38, 28);
            _btnMoveRight.Click += BtnMoveRight_Click;
            _btnMoveLeft.Click += BtnMoveLeft_Click;
            _btnMoveAllLeft.Click += (s, e) => { _dtExportColumns?.Rows.Clear(); _gridExportPreview.DataSource = null; if (_lblExportRowCount != null) _lblExportRowCount.Text = ""; };
            midBtns.Controls.AddRange(new Control[] { _btnMoveRight, _btnMoveLeft, _btnMoveAllLeft });

            var rightBox = new Panel { Dock = DockStyle.Fill, BackColor = FormBackColor };
            var lblRight = new Label { Dock = DockStyle.Top, Height = 22, Text = "Export Column", Font = new Font("Segoe UI", 9.5F, FontStyle.Bold), ForeColor = ControlTextColor };
            _gridExportColumns = new UltraGrid { Dock = DockStyle.Fill };
            StyleGrid(_gridExportColumns);
            _gridExportColumns.DisplayLayout.Override.AllowUpdate = DefaultableBoolean.True;
            _gridExportColumns.DisplayLayout.Override.CellClickAction = CellClickAction.EditAndSelectText;
            rightBox.Controls.Add(_gridExportColumns);
            rightBox.Controls.Add(lblRight);

            pickerPanel.Controls.Add(rightBox);
            pickerPanel.Controls.Add(midBtns);
            pickerPanel.Controls.Add(leftBox);

            // Refresh Bar
            var refreshBar = new Panel { Dock = DockStyle.Top, Height = 36, BackColor = FormBackColor, Padding = new Padding(8, 4, 8, 4) };
            _btnRefreshExport = CreateActionButton("Refresh", 8, 4, 110, 28);
            _btnRefreshExport.Click += BtnRefreshExport_Click;
            _lblExportRowCount = new Label
            {
                Location = new Point(128, 9),
                AutoSize = true,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = Color.FromArgb(40, 80, 140),
                Text = ""
            };
            refreshBar.Controls.Add(_btnRefreshExport);
            refreshBar.Controls.Add(_lblExportRowCount);

            // Bottom Export Bar
            var bottomBar = new UltraPanel { Dock = DockStyle.Bottom, Height = 40, UseAppStyling = false, UseOsThemes = DefaultableBoolean.False };
            bottomBar.Appearance.BackColor = PanelBackColor;
            bottomBar.Appearance.BorderColor = BorderBlue;
            bottomBar.BorderStyle = UIElementBorderStyle.Solid;
            _btnExportFile = CreateActionButton("Export", 10, 6, 120, 28);
            _btnExportFile.Click += BtnExportFile_Click;
            bottomBar.ClientArea.Controls.Add(_btnExportFile);

            // Preview Grid
            _gridExportPreview = new UltraGrid { Dock = DockStyle.Fill };
            StyleGrid(_gridExportPreview);

            page.Controls.Add(_gridExportPreview);
            page.Controls.Add(refreshBar);
            page.Controls.Add(pickerPanel);
            page.Controls.Add(topBar);
            page.Controls.Add(bottomBar);
        }

        private void LoadExportColumnsForSelectedTable()
        {
            string table = Convert.ToString(_cmbExportTable?.Value) ?? "ITEM";
            bool isItem = string.Equals(table, "ITEM", StringComparison.OrdinalIgnoreCase);
            _lblItemType.Visible = isItem;
            _cmbItemType.Visible = isItem;

            _dtTableColumns = new DataTable();
            _dtTableColumns.Columns.Add("Selection", typeof(bool));
            _dtTableColumns.Columns.Add("Column", typeof(string));
            _dtTableColumns.Columns.Add("Description", typeof(string));
            _dtTableColumns.Columns.Add("DefaultExportName", typeof(string));

            foreach (var c in _masterRepo.GetColumnsForTable(table))
            {
                _dtTableColumns.Rows.Add(false, c.ColumnName, c.Description, c.DefaultExportName);
            }

            _dtExportColumns = new DataTable();
            _dtExportColumns.Columns.Add("Column", typeof(string));
            _dtExportColumns.Columns.Add("Export Name", typeof(string));

            _gridTableColumns.DataSource = _dtTableColumns;
            if (_gridTableColumns.DisplayLayout.Bands.Count > 0)
            {
                var b = _gridTableColumns.DisplayLayout.Bands[0];
                b.Columns["Selection"].Width = 65;
                b.Columns["Column"].Width = 150;
                b.Columns["Column"].CellActivation = Activation.NoEdit;
                b.Columns["Description"].Width = 285;
                b.Columns["Description"].CellActivation = Activation.NoEdit;
                b.Columns["DefaultExportName"].Hidden = true;
            }

            _gridExportColumns.DataSource = _dtExportColumns;
            if (_gridExportColumns.DisplayLayout.Bands.Count > 0)
            {
                var b = _gridExportColumns.DisplayLayout.Bands[0];
                b.Columns["Column"].Width = 180;
                b.Columns["Column"].CellActivation = Activation.NoEdit;
                b.Columns["Export Name"].Width = 240;
            }

            _dtExportPreview = null;
            _gridExportPreview.DataSource = null;
            if (_lblExportRowCount != null) _lblExportRowCount.Text = "";
            if (_btnSelectAllCols != null) _btnSelectAllCols.Text = "Select All";
        }

        private void BtnMoveRight_Click(object sender, EventArgs e)
        {
            if (_dtTableColumns == null || _dtExportColumns == null) return;
            _gridTableColumns.UpdateData();

            var existing = new HashSet<string>(
                _dtExportColumns.Rows.Cast<DataRow>().Select(r => Convert.ToString(r["Column"])),
                StringComparer.OrdinalIgnoreCase);

            foreach (DataRow r in _dtTableColumns.Rows)
            {
                if (r["Selection"] != DBNull.Value && Convert.ToBoolean(r["Selection"]))
                {
                    string col = Convert.ToString(r["Column"]);
                    if (!existing.Contains(col))
                    {
                        _dtExportColumns.Rows.Add(col, Convert.ToString(r["DefaultExportName"]));
                        existing.Add(col);
                    }
                    r["Selection"] = false;
                }
            }
        }

        private void BtnMoveLeft_Click(object sender, EventArgs e)
        {
            if (_dtExportColumns == null || _gridExportColumns.ActiveRow == null || !_gridExportColumns.ActiveRow.IsDataRow) return;
            int idx = _gridExportColumns.ActiveRow.ListIndex;
            if (idx >= 0 && idx < _dtExportColumns.Rows.Count)
                _dtExportColumns.Rows.RemoveAt(idx);
        }

        private void BtnRefreshExport_Click(object sender, EventArgs e)
        {
            _gridExportColumns.UpdateData();
            if (_dtExportColumns == null || _dtExportColumns.Rows.Count == 0)
            {
                MessageBox.Show("Please move at least one column to 'Export Column' first.", "Export", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                Cursor.Current = Cursors.WaitCursor;
                string table = Convert.ToString(_cmbExportTable.Value) ?? "ITEM";
                string itemType = Convert.ToString(_cmbItemType.Value) ?? "ALL";

                var mappings = _dtExportColumns.Rows.Cast<DataRow>()
                    .Select(r => new MasterImportExportRepository.ExportColumnMapping
                    {
                        ColumnName = Convert.ToString(r["Column"]),
                        ExportName = Convert.ToString(r["Export Name"])
                    })
                    .ToList();

                _dtExportPreview = _masterRepo.GetExportData(table, itemType, mappings);
                _gridExportPreview.DataSource = _dtExportPreview;
                if (_lblExportRowCount != null)
                    _lblExportRowCount.Text = $"Total Rows: {_dtExportPreview.Rows.Count:N0}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading export data: {ex.Message}", "Refresh Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Cursor.Current = Cursors.Default;
            }
        }

        private void BtnExportFile_Click(object sender, EventArgs e)
        {
            if (_dtExportPreview == null || _dtExportPreview.Rows.Count == 0)
            {
                BtnRefreshExport_Click(sender, e);
                if (_dtExportPreview == null || _dtExportPreview.Rows.Count == 0) return;
            }

            string table = Convert.ToString(_cmbExportTable.Value) ?? "ITEM";
            using (var dlg = new SaveFileDialog
            {
                Title = "Export Data",
                Filter = "Excel Workbook (*.xlsx)|*.xlsx|CSV File (*.csv)|*.csv",
                FileName = $"{table}_Export_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx"
            })
            {
                if (dlg.ShowDialog() != DialogResult.OK) return;
                if (dlg.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
                    WriteCsv(_dtExportPreview, dlg.FileName);
                else
                    WriteXlsx(_dtExportPreview, dlg.FileName, table);

                MessageBox.Show($"Exported {_dtExportPreview.Rows.Count} rows successfully!", "Export Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        #endregion

        #region File I/O & UI Helpers

        private DataTable ReadInputFile(string filePath, string sheetName)
        {
            if (filePath.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
                return ReadCsv(filePath);

            if (filePath.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
            {
                try { return ReadXlsx(filePath, sheetName); } catch { }
            }

            // Detect SpreadsheetML XML (.xls generated by Generate Sample Format / Export)
            try
            {
                using (var sr = new StreamReader(filePath, Encoding.UTF8, true))
                {
                    char[] buf = new char[256];
                    int n = sr.Read(buf, 0, buf.Length);
                    string head = new string(buf, 0, n).TrimStart();
                    if (head.StartsWith("<?xml", StringComparison.OrdinalIgnoreCase) ||
                        head.StartsWith("<Workbook", StringComparison.OrdinalIgnoreCase))
                    {
                        return ReadExcelXml(filePath, sheetName);
                    }
                }
            }
            catch { }

            string ext = Path.GetExtension(filePath).ToLowerInvariant();
            string connStr = ext == ".xls"
                ? $"Provider=Microsoft.Jet.OLEDB.4.0;Data Source={filePath};Extended Properties='Excel 8.0;HDR=YES;IMEX=1';"
                : $"Provider=Microsoft.ACE.OLEDB.12.0;Data Source={filePath};Extended Properties='Excel 12.0 Xml;HDR=YES;IMEX=1';";

            using (var conn = new OleDbConnection(connStr))
            {
                conn.Open();
                DataTable schema = conn.GetOleDbSchemaTable(OleDbSchemaGuid.Tables, null);
                if (schema == null || schema.Rows.Count == 0) return new DataTable();

                string targetSheet = null;
                if (!string.IsNullOrWhiteSpace(sheetName))
                {
                    string expected = sheetName.Trim().TrimEnd('$') + "$";
                    foreach (DataRow r in schema.Rows)
                    {
                        string s = Convert.ToString(r["TABLE_NAME"]).Trim('\'');
                        if (string.Equals(s, expected, StringComparison.OrdinalIgnoreCase))
                        {
                            targetSheet = Convert.ToString(r["TABLE_NAME"]);
                            break;
                        }
                    }
                }
                if (targetSheet == null)
                    targetSheet = Convert.ToString(schema.Rows[0]["TABLE_NAME"]);

                using (var da = new OleDbDataAdapter($"SELECT * FROM [{targetSheet}]", conn))
                {
                    var dt = new DataTable();
                    da.Fill(dt);
                    return dt;
                }
            }
        }

        private static DataTable ReadExcelXml(string filePath, string sheetName)
        {
            var dt = new DataTable();
            var doc = new System.Xml.XmlDocument();
            doc.Load(filePath);

            var nsmgr = new System.Xml.XmlNamespaceManager(doc.NameTable);
            nsmgr.AddNamespace("ss", "urn:schemas-microsoft-com:office:spreadsheet");

            System.Xml.XmlNode ws = null;
            if (!string.IsNullOrWhiteSpace(sheetName))
            {
                ws = doc.SelectSingleNode($"//ss:Worksheet[@ss:Name='{sheetName.Replace("'", "")}']", nsmgr);
            }
            if (ws == null)
            {
                ws = doc.SelectSingleNode("//ss:Worksheet", nsmgr);
            }
            if (ws == null) return dt;

            var rows = ws.SelectNodes(".//ss:Table/ss:Row", nsmgr);
            if (rows == null || rows.Count == 0) return dt;

            var headerCells = rows[0].SelectNodes("ss:Cell/ss:Data", nsmgr);
            if (headerCells == null || headerCells.Count == 0) return dt;

            foreach (System.Xml.XmlNode cell in headerCells)
            {
                string colName = string.IsNullOrWhiteSpace(cell.InnerText) ? $"Col{dt.Columns.Count + 1}" : cell.InnerText.Trim();
                dt.Columns.Add(colName, typeof(string));
            }

            for (int r = 1; r < rows.Count; r++)
            {
                var cells = rows[r].SelectNodes("ss:Cell", nsmgr);
                if (cells == null || cells.Count == 0) continue;

                DataRow dr = dt.NewRow();
                int colIdx = 0;
                foreach (System.Xml.XmlNode cell in cells)
                {
                    var idxAttr = cell.Attributes?["ss:Index"];
                    if (idxAttr != null && int.TryParse(idxAttr.Value, out int explicitIdx))
                    {
                        colIdx = explicitIdx - 1;
                    }
                    if (colIdx >= 0 && colIdx < dt.Columns.Count)
                    {
                        var dataNode = cell.SelectSingleNode("ss:Data", nsmgr);
                        dr[colIdx] = dataNode != null ? dataNode.InnerText : string.Empty;
                    }
                    colIdx++;
                }
                dt.Rows.Add(dr);
            }
            return dt;
        }

        private static DataTable ReadCsv(string path)
        {
            var dt = new DataTable();
            string[] lines = File.ReadAllLines(path, Encoding.UTF8);
            if (lines.Length == 0) return dt;

            string[] headers = ParseCsvLine(lines[0]);
            foreach (string h in headers)
                dt.Columns.Add(string.IsNullOrWhiteSpace(h) ? $"Col{dt.Columns.Count + 1}" : h.Trim(), typeof(string));

            for (int i = 1; i < lines.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(lines[i])) continue;
                string[] vals = ParseCsvLine(lines[i]);
                DataRow r = dt.NewRow();
                for (int c = 0; c < dt.Columns.Count; c++)
                    r[c] = c < vals.Length ? vals[c] : string.Empty;
                dt.Rows.Add(r);
            }
            return dt;
        }

        private static string[] ParseCsvLine(string line)
        {
            var result = new List<string>();
            var sb = new StringBuilder();
            bool inQuotes = false;
            for (int i = 0; i < line.Length; i++)
            {
                char ch = line[i];
                if (ch == '"')
                {
                    if (inQuotes && i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; }
                    else inQuotes = !inQuotes;
                }
                else if (ch == ',' && !inQuotes) { result.Add(sb.ToString()); sb.Clear(); }
                else sb.Append(ch);
            }
            result.Add(sb.ToString());
            return result.ToArray();
        }

        private static void WriteCsv(DataTable dt, string path)
        {
            var sb = new StringBuilder();
            sb.AppendLine(string.Join(",", dt.Columns.Cast<DataColumn>().Select(c => "\"" + c.ColumnName.Replace("\"", "\"\"") + "\"")));
            foreach (DataRow r in dt.Rows)
                sb.AppendLine(string.Join(",", dt.Columns.Cast<DataColumn>().Select(c => "\"" + Convert.ToString(r[c]).Replace("\"", "\"\"") + "\"")));
            File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
        }

        private static void WriteXlsx(DataTable dt, string path, string sheetName)
        {
            string safeSheet = SecurityElement.Escape(string.IsNullOrWhiteSpace(sheetName) ? "Sheet1" : sheetName);
            if (safeSheet.Length > 31) safeSheet = safeSheet.Substring(0, 31);

            if (File.Exists(path)) File.Delete(path);
            using (var fs = new FileStream(path, FileMode.Create, FileAccess.Write))
            using (var zip = new System.IO.Compression.ZipArchive(fs, System.IO.Compression.ZipArchiveMode.Create))
            {
                WriteZipEntry(zip, "[Content_Types].xml",
                    "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                    "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
                    "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>" +
                    "<Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
                    "<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>" +
                    "<Override PartName=\"/xl/worksheets/sheet1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>" +
                    "</Types>");

                WriteZipEntry(zip, "_rels/.rels",
                    "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                    "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
                    "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/>" +
                    "</Relationships>");

                WriteZipEntry(zip, "xl/_rels/workbook.xml.rels",
                    "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                    "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
                    "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet1.xml\"/>" +
                    "</Relationships>");

                WriteZipEntry(zip, "xl/workbook.xml",
                    "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                    "<workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">" +
                    $"<sheets><sheet name=\"{safeSheet}\" sheetId=\"1\" r:id=\"rId1\"/></sheets>" +
                    "</workbook>");

                var sb = new StringBuilder();
                sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
                sb.Append("<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\"><sheetData>");

                int rowNum = 1;
                sb.Append($"<row r=\"{rowNum}\">");
                for (int c = 0; c < dt.Columns.Count; c++)
                {
                    string cellRef = GetExcelColName(c) + rowNum;
                    string val = SecurityElement.Escape(dt.Columns[c].ColumnName ?? string.Empty);
                    sb.Append($"<c r=\"{cellRef}\" t=\"inlineStr\"><is><t>{val}</t></is></c>");
                }
                sb.Append("</row>");

                foreach (DataRow r in dt.Rows)
                {
                    rowNum++;
                    sb.Append($"<row r=\"{rowNum}\">");
                    for (int c = 0; c < dt.Columns.Count; c++)
                    {
                        string cellRef = GetExcelColName(c) + rowNum;
                        string raw = r[c] == DBNull.Value ? string.Empty : Convert.ToString(r[c]);
                        string val = SecurityElement.Escape(raw ?? string.Empty);
                        sb.Append($"<c r=\"{cellRef}\" t=\"inlineStr\"><is><t>{val}</t></is></c>");
                    }
                    sb.Append("</row>");
                }

                sb.Append("</sheetData></worksheet>");
                WriteZipEntry(zip, "xl/worksheets/sheet1.xml", sb.ToString());
            }
        }

        private static void WriteZipEntry(System.IO.Compression.ZipArchive zip, string entryName, string content)
        {
            var entry = zip.CreateEntry(entryName, System.IO.Compression.CompressionLevel.Fastest);
            using (var sw = new StreamWriter(entry.Open(), new UTF8Encoding(false)))
            {
                sw.Write(content);
            }
        }

        private static string GetExcelColName(int zeroBasedIndex)
        {
            string name = string.Empty;
            int n = zeroBasedIndex + 1;
            while (n > 0)
            {
                int rem = (n - 1) % 26;
                name = (char)('A' + rem) + name;
                n = (n - 1) / 26;
            }
            return name;
        }

        private static DataTable ReadXlsx(string filePath, string sheetName)
        {
            var dt = new DataTable();
            using (var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var zip = new System.IO.Compression.ZipArchive(fs, System.IO.Compression.ZipArchiveMode.Read))
            {
                // Load shared strings if present (Excel creates sharedStrings.xml when user saves the file in Excel)
                var sharedStrings = new List<string>();
                var ssEntry = zip.GetEntry("xl/sharedStrings.xml");
                if (ssEntry != null)
                {
                    var ssDoc = new System.Xml.XmlDocument();
                    using (var s = ssEntry.Open()) ssDoc.Load(s);
                    var nsmgr = new System.Xml.XmlNamespaceManager(ssDoc.NameTable);
                    nsmgr.AddNamespace("x", "http://schemas.openxmlformats.org/spreadsheetml/2006/main");
                    var sis = ssDoc.SelectNodes("//x:si", nsmgr);
                    if (sis != null)
                    {
                        foreach (System.Xml.XmlNode si in sis)
                            sharedStrings.Add(si.InnerText);
                    }
                }

                // Resolve target sheet entry (default sheet1.xml)
                string targetSheetPath = "xl/worksheets/sheet1.xml";
                var wbEntry = zip.GetEntry("xl/workbook.xml");
                var relEntry = zip.GetEntry("xl/_rels/workbook.xml.rels");
                if (wbEntry != null && relEntry != null && !string.IsNullOrWhiteSpace(sheetName))
                {
                    var wbDoc = new System.Xml.XmlDocument();
                    using (var s = wbEntry.Open()) wbDoc.Load(s);
                    var relDoc = new System.Xml.XmlDocument();
                    using (var s = relEntry.Open()) relDoc.Load(s);

                    var wbNs = new System.Xml.XmlNamespaceManager(wbDoc.NameTable);
                    wbNs.AddNamespace("x", "http://schemas.openxmlformats.org/spreadsheetml/2006/main");
                    wbNs.AddNamespace("r", "http://schemas.openxmlformats.org/officeDocument/2006/relationships");
                    var sheetNode = wbDoc.SelectSingleNode($"//x:sheet[@name='{sheetName.Replace("'", "")}']", wbNs);
                    string rId = sheetNode?.Attributes?["r:id"]?.Value;
                    if (!string.IsNullOrEmpty(rId))
                    {
                        var relNs = new System.Xml.XmlNamespaceManager(relDoc.NameTable);
                        relNs.AddNamespace("rel", "http://schemas.openxmlformats.org/package/2006/relationships");
                        var relNode = relDoc.SelectSingleNode($"//rel:Relationship[@Id='{rId}']", relNs);
                        string target = relNode?.Attributes?["Target"]?.Value;
                        if (!string.IsNullOrEmpty(target))
                            targetSheetPath = target.StartsWith("xl/", StringComparison.OrdinalIgnoreCase) ? target : "xl/" + target.TrimStart('/');
                    }
                }

                var sheetEntry = zip.GetEntry(targetSheetPath) ?? zip.Entries.FirstOrDefault(e => e.FullName.StartsWith("xl/worksheets/sheet", StringComparison.OrdinalIgnoreCase));
                if (sheetEntry == null) return dt;

                var doc = new System.Xml.XmlDocument();
                using (var s = sheetEntry.Open()) doc.Load(s);
                var ns = new System.Xml.XmlNamespaceManager(doc.NameTable);
                ns.AddNamespace("x", "http://schemas.openxmlformats.org/spreadsheetml/2006/main");

                var rows = doc.SelectNodes("//x:sheetData/x:row", ns);
                if (rows == null || rows.Count == 0) return dt;

                var parsedRows = new List<Dictionary<int, string>>();
                int maxCol = 0;

                foreach (System.Xml.XmlNode row in rows)
                {
                    var dict = new Dictionary<int, string>();
                    var cells = row.SelectNodes("x:c", ns);
                    if (cells == null) continue;
                    int fallbackIdx = 0;
                    foreach (System.Xml.XmlNode cell in cells)
                    {
                        string rRef = cell.Attributes?["r"]?.Value;
                        int colIdx = !string.IsNullOrEmpty(rRef) ? ParseColIndexFromRef(rRef) : fallbackIdx;
                        fallbackIdx = colIdx + 1;
                        if (colIdx > maxCol) maxCol = colIdx;

                        string tAttr = cell.Attributes?["t"]?.Value ?? string.Empty;
                        string val = string.Empty;
                        if (tAttr == "s")
                        {
                            string idxStr = cell.SelectSingleNode("x:v", ns)?.InnerText;
                            if (int.TryParse(idxStr, out int ssIdx) && ssIdx >= 0 && ssIdx < sharedStrings.Count)
                                val = sharedStrings[ssIdx];
                        }
                        else if (tAttr == "inlineStr")
                        {
                            val = cell.SelectSingleNode("x:is/x:t", ns)?.InnerText ?? cell.InnerText;
                        }
                        else
                        {
                            val = cell.SelectSingleNode("x:v", ns)?.InnerText ?? string.Empty;
                        }
                        dict[colIdx] = val;
                    }
                    parsedRows.Add(dict);
                }

                if (parsedRows.Count == 0) return dt;

                var headerRow = parsedRows[0];
                for (int c = 0; c <= maxCol; c++)
                {
                    string h = headerRow.TryGetValue(c, out string hv) ? hv?.Trim() : null;
                    dt.Columns.Add(string.IsNullOrWhiteSpace(h) ? $"Col{c + 1}" : h, typeof(string));
                }

                for (int r = 1; r < parsedRows.Count; r++)
                {
                    var rowDict = parsedRows[r];
                    if (rowDict.Values.All(string.IsNullOrWhiteSpace)) continue;
                    DataRow dr = dt.NewRow();
                    for (int c = 0; c <= maxCol; c++)
                        dr[c] = rowDict.TryGetValue(c, out string v) ? v : string.Empty;
                    dt.Rows.Add(dr);
                }
            }
            return dt;
        }

        private static int ParseColIndexFromRef(string cellRef)
        {
            int col = 0;
            foreach (char ch in cellRef)
            {
                if (char.IsLetter(ch))
                    col = col * 26 + (char.ToUpperInvariant(ch) - 'A' + 1);
                else
                    break;
            }
            return Math.Max(0, col - 1);
        }

        private static void WriteExcelXml(DataTable dt, string path, string sheetName)
        {
            string safeSheet = SecurityElement.Escape(string.IsNullOrWhiteSpace(sheetName) ? "Sheet1" : sheetName);
            var sb = new StringBuilder();
            sb.AppendLine("<?xml version=\"1.0\"?>");
            sb.AppendLine("<?mso-application progid=\"Excel.Sheet\"?>");
            sb.AppendLine("<Workbook xmlns=\"urn:schemas-microsoft-com:office:spreadsheet\" xmlns:ss=\"urn:schemas-microsoft-com:office:spreadsheet\">");
            sb.AppendLine($"  <Worksheet ss:Name=\"{safeSheet}\">");
            sb.AppendLine("    <Table>");
            sb.AppendLine("      <Row>");
            foreach (DataColumn c in dt.Columns)
                sb.AppendLine($"        <Cell><Data ss:Type=\"String\">{SecurityElement.Escape(c.ColumnName)}</Data></Cell>");
            sb.AppendLine("      </Row>");
            foreach (DataRow r in dt.Rows)
            {
                sb.AppendLine("      <Row>");
                foreach (DataColumn c in dt.Columns)
                    sb.AppendLine($"        <Cell><Data ss:Type=\"String\">{SecurityElement.Escape(Convert.ToString(r[c]))}</Data></Cell>");
                sb.AppendLine("      </Row>");
            }
            sb.AppendLine("    </Table>");
            sb.AppendLine("  </Worksheet>");
            sb.AppendLine("</Workbook>");
            File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
        }

        private static string GetColVal(DataRow dr, params string[] names)
        {
            foreach (string n in names)
            {
                foreach (DataColumn dc in dr.Table.Columns)
                {
                    if (string.Equals(dc.ColumnName.Trim(), n, StringComparison.OrdinalIgnoreCase))
                        return dr[dc] == DBNull.Value ? string.Empty : Convert.ToString(dr[dc]).Trim();
                }
            }
            return string.Empty;
        }

        private static double ParseDbl(string val, double def) =>
            double.TryParse(val, out double res) ? res : def;

        private static UltraLabel CreateLabel(string text, int x, int y)
        {
            var lbl = new UltraLabel { Text = text, Location = new Point(x, y), AutoSize = true };
            lbl.Appearance.BackColor = Color.Transparent;
            lbl.Appearance.ForeColor = ControlTextColor;
            return lbl;
        }

        private static UltraComboEditor CreateCombo(int x, int y, int w)
        {
            var cmb = new UltraComboEditor
            {
                Location = new Point(x, y),
                Size = new Size(w, 23),
                DropDownStyle = DropDownStyle.DropDownList,
                UseAppStyling = false,
                UseOsThemes = DefaultableBoolean.False,
                DisplayStyle = EmbeddableElementDisplayStyle.Office2013,
                BorderStyle = UIElementBorderStyle.Solid,
                ButtonStyle = UIElementButtonStyle.Office2003ToolbarButton
            };
            cmb.Appearance.BackColor = Color.White;
            cmb.Appearance.ForeColor = ControlTextColor;
            cmb.Appearance.BorderColor = BorderBlue;
            return cmb;
        }

        private static UltraTextEditor CreateTextBox(int x, int y, int w)
        {
            var txt = new UltraTextEditor
            {
                Location = new Point(x, y),
                Size = new Size(w, 23),
                UseAppStyling = false,
                UseOsThemes = DefaultableBoolean.False,
                DisplayStyle = EmbeddableElementDisplayStyle.Office2013,
                BorderStyle = UIElementBorderStyle.Solid
            };
            txt.Appearance.BackColor = Color.White;
            txt.Appearance.ForeColor = ControlTextColor;
            txt.Appearance.BorderColor = BorderBlue;
            return txt;
        }

        private static UltraButton CreateActionButton(string text, int x, int y, int w, int h)
        {
            var btn = new UltraButton
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(w, h),
                UseAppStyling = false,
                UseOsThemes = DefaultableBoolean.False,
                ButtonStyle = UIElementButtonStyle.Flat,
                UseFlatMode = DefaultableBoolean.False
            };
            btn.Appearance.BackColor = ButtonBlueTop;
            btn.Appearance.BackColor2 = ButtonBlueBottom;
            btn.Appearance.BackGradientStyle = GradientStyle.Vertical;
            btn.Appearance.ForeColor = ButtonTextBlue;
            btn.Appearance.BorderColor = ButtonLightOutline;
            btn.Appearance.TextHAlign = HAlign.Center;
            btn.Appearance.TextVAlign = VAlign.Middle;
            btn.HotTrackAppearance.BackColor = Color.FromArgb(241, 247, 254);
            btn.HotTrackAppearance.BackColor2 = Color.FromArgb(166, 195, 231);
            btn.HotTrackAppearance.BorderColor = Color.FromArgb(60, 120, 200);
            return btn;
        }

        private static void StyleGrid(UltraGrid grid)
        {
            grid.UseAppStyling = false;
            grid.UseOsThemes = DefaultableBoolean.False;
            grid.DisplayLayout.Appearance.BackColor = Color.White;
            grid.DisplayLayout.AutoFitStyle = AutoFitStyle.None;
            grid.DisplayLayout.Scrollbars = Scrollbars.Both;
            grid.DisplayLayout.BorderStyle = UIElementBorderStyle.Solid;
            grid.DisplayLayout.CaptionVisible = DefaultableBoolean.False;
            grid.DisplayLayout.GroupByBox.Hidden = true;

            var ov = grid.DisplayLayout.Override;
            ov.HeaderStyle = HeaderStyle.Standard;
            ov.AllowAddNew = AllowAddNew.No;
            ov.AllowDelete = DefaultableBoolean.False;
            ov.AllowUpdate = DefaultableBoolean.False;
            ov.AllowColSizing = AllowColSizing.Free;
            ov.RowSelectors = DefaultableBoolean.True;
            ov.RowSelectorWidth = 42;
            ov.RowSelectorNumberStyle = RowSelectorNumberStyle.VisibleIndex;
            ov.RowSelectorAppearance.TextHAlign = HAlign.Center;
            ov.RowSelectorAppearance.ForeColor = ControlTextColor;
            ov.MinRowHeight = 22;
            ov.DefaultRowHeight = 22;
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
            ov.HeaderAppearance.ThemedElementAlpha = Alpha.Transparent;
            ov.CellAppearance.BorderColor = GridRowLine;
            ov.CellAppearance.ForeColor = ControlTextColor;
        }

        #endregion
    }
}
