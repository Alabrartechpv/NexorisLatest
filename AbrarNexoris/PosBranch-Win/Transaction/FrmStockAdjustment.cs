using System.Data.SqlClient;
using ModelClass;
using ModelClass.TransactionModels;
using PosBranch_Win.DialogBox;
using Repository;
using Repository.SettingsRepo;
using Repository.TransactionRepository;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Infragistics.Win;
using Infragistics.Win.UltraWinGrid;

namespace PosBranch_Win.Transaction
{
    public partial class FrmStockAdjustment : Form
    {
        StockAdjustmentDetails StockAdjDetails = new StockAdjustmentDetails();
        Dropdowns dp = new Dropdowns();
        StockAdjMaster stockadjsmaster = new StockAdjMaster();
        StockAdjPriceDetails stockadjsdetails = new StockAdjPriceDetails();
        StockAdjustmentRepository stockrepos = new StockAdjustmentRepository();

        // DataTable to hold the grid data
        private DataTable stockAdjustmentTable;
        private Dictionary<long, int> assignedStockOwners = new Dictionary<long, int>();
        private bool _isSaving = false;

        // Column state persistence
        private const string GRID_LAYOUT_FILE = "StockAdjustmentGridLayout.xml";
        private string GridLayoutPath => Path.Combine(Application.StartupPath, GRID_LAYOUT_FILE);

        public FrmStockAdjustment()
        {
            InitializeComponent();
            SalesmanStockSource.Attach(ultraGrid1);
        }

        private bool activityView;

        internal void LoadActivityAdjustment(int documentNo, int branchId, int finYearId)
        {
            activityView = true;
            using (var repository = new BaseRepostitory())
            using (var command = new SqlCommand(@"
SELECT m.StockAdjustmentDate, m.Comments, l.LedgerName AS Reason,
       d.SlNo, d.ItemId, im.Barcode, im.Description, u.UnitName,
       d.SystemStock, d.PhysicalStock, d.QtyDifference
FROM dbo.StockAdjustmentMaster m
LEFT JOIN dbo.StockAdjustmentDetails d ON d.StockAdjustmentMasterId = m.Id
    AND d.CompanyId = m.CompanyId AND d.BranchId = m.BranchId AND d.FinYearId = m.FinYearId
LEFT JOIN dbo.ItemMaster im ON im.ItemId = d.ItemId
LEFT JOIN dbo.UnitMaster u ON u.UnitId = d.UnitId
LEFT JOIN dbo.LedgerMaster l ON l.LedgerId = m.LedgerId AND l.CompanyId = m.CompanyId AND l.BranchId = m.BranchId
WHERE m.CompanyId = @CompanyId AND m.BranchId = @BranchId
    AND m.FinYearId = @FinYearId AND m.StockAdjustmentNo = @DocumentNo
ORDER BY d.SlNo;", (SqlConnection)repository.DataConnection))
            using (var adapter = new SqlDataAdapter(command))
            using (var details = new DataTable())
            {
                command.Parameters.Add("@CompanyId", SqlDbType.Int).Value = SessionContext.CompanyId;
                command.Parameters.Add("@BranchId", SqlDbType.Int).Value = branchId;
                command.Parameters.Add("@FinYearId", SqlDbType.Int).Value = finYearId;
                command.Parameters.Add("@DocumentNo", SqlDbType.Int).Value = documentNo;
                adapter.Fill(details);
                if (details.Rows.Count == 0)
                    throw new InvalidOperationException("The stock adjustment could not be found.");

                DataRow header = details.Rows[0];
                txt_Adjno.Text = documentNo.ToString();
                dateTimePicker1.Value = Convert.ToDateTime(header["StockAdjustmentDate"]);
                txtb_reason.Text = Convert.ToString(header["Reason"]);
                txteditor_remark.Text = Convert.ToString(header["Comments"]);

                var lines = stockAdjustmentTable.Clone();
                foreach (string column in new[] { "Qty On Hand", "Adjustment Qty", "New Balance", "Qty Difference" })
                    lines.Columns[column].DataType = typeof(decimal);
                foreach (DataRow line in details.Rows)
                {
                    if (line.IsNull("ItemId"))
                        continue;

                    lines.Rows.Add(line["SlNo"], line["Barcode"], line["ItemId"], line["Description"], line["UnitName"],
                        line["SystemStock"], line["QtyDifference"], line["PhysicalStock"], line["QtyDifference"], DBNull.Value);
                }

                stockAdjustmentTable = lines;
                ultraGrid1.DataSource = lines;
                using (var salesmanRepository = new Repository.MasterRepositry.SalesmanRepository())
                {
                    long id = salesmanRepository.GetAdjustmentId(documentNo);
                    if (id > 0) SalesmanStockSource.Restore(ultraGrid1, "ADJUSTMENT", id);
                }
                ultraGrid1.DisplayLayout.Override.AllowUpdate = DefaultableBoolean.False;
                ultraGrid1.AfterCellUpdate -= UltraGrid1_AfterCellUpdate;
                ultraGrid1.DoubleClickCell -= UltraGrid1_DoubleClickCell;
                ultraGrid1.ClickCell -= UltraGrid1_ClickCell;
                ultraGrid1.KeyDown -= UltraGrid1_KeyDown;
                foreach (Control control in new Control[] { txtb_barcode, txt_Adjno, dateTimePicker1, txtb_reason, txteditor_remark, btn_ItemLoad })
                    control.Enabled = false;
                KeyPreview = false;
            }
        }

        internal void LoadSalesmanStockItem(int itemId, string barcode, string description, string unit, decimal branchStock, int salesmanId)
        {
            int rowIndex = AddItemToGrid(itemId, barcode, description, unit, branchStock);
            if (rowIndex >= 0 && ultraGrid1.Rows[rowIndex].Cells.Exists(SalesmanStockSource.Column))
                ultraGrid1.Rows[rowIndex].Cells[SalesmanStockSource.Column].Value = salesmanId;
        }

        public void ReturnTable()
        {
            using (var repository = new Repository.MasterRepositry.SalesmanRepository())
                assignedStockOwners = repository.AssignedOwners();
            // Create DataTable for UltraGrid
            stockAdjustmentTable = new DataTable();
            stockAdjustmentTable.Columns.Add("NO", typeof(int));
            stockAdjustmentTable.Columns.Add("BarCode", typeof(string));
            stockAdjustmentTable.Columns.Add("ItemNo", typeof(int));
            stockAdjustmentTable.Columns.Add("Description", typeof(string));
            stockAdjustmentTable.Columns.Add("UOM", typeof(string));
            stockAdjustmentTable.Columns.Add("Qty On Hand", typeof(int));
            stockAdjustmentTable.Columns.Add("Adjustment Qty", typeof(int)); // Amount to add/subtract
            stockAdjustmentTable.Columns.Add("New Balance", typeof(int));
            stockAdjustmentTable.Columns.Add("Qty Difference", typeof(int));
            stockAdjustmentTable.Columns.Add("Status", typeof(string));
            stockAdjustmentTable.Columns.Add(SalesmanStockSource.Column, typeof(int));

            // Set the DataTable as the grid's data source
            ultraGrid1.DataSource = stockAdjustmentTable;
        }

        private void StyleGrid()
        {
            // Configure grid appearance and behavior
            ultraGrid1.DisplayLayout.Override.AllowAddNew = AllowAddNew.No;
            ultraGrid1.DisplayLayout.Override.AllowDelete = DefaultableBoolean.False;
            ultraGrid1.DisplayLayout.Override.AllowUpdate = DefaultableBoolean.True;
            ultraGrid1.DisplayLayout.Override.CellClickAction = CellClickAction.EditAndSelectText;
            ultraGrid1.DisplayLayout.Override.SelectTypeRow = SelectType.Single;

            // Enhanced modern styling
            ultraGrid1.DisplayLayout.BorderStyle = UIElementBorderStyle.Solid;
            ultraGrid1.DisplayLayout.Override.BorderStyleHeader = UIElementBorderStyle.Solid;
            ultraGrid1.DisplayLayout.Override.BorderStyleRow = UIElementBorderStyle.None;

            // Set alternating row appearance for a professional look
            Infragistics.Win.Appearance altRowAppearance = new Infragistics.Win.Appearance();
            altRowAppearance.BackColor = Color.FromArgb(240, 249, 255);
            altRowAppearance.BorderColor = Color.FromArgb(236, 240, 241);
            ultraGrid1.DisplayLayout.Override.RowAlternateAppearance = altRowAppearance;

            // Configure column properties
            foreach (UltraGridColumn col in ultraGrid1.DisplayLayout.Bands[0].Columns)
            {
                col.CellAppearance.TextHAlign = HAlign.Left;
                col.Header.Appearance.TextHAlign = HAlign.Center;
                col.Header.Appearance.FontData.Bold = DefaultableBoolean.True;
                col.Header.Appearance.BackColor = Color.FromArgb(52, 152, 219);
                col.Header.Appearance.BackColor2 = Color.FromArgb(41, 128, 185);
                col.Header.Appearance.BackGradientStyle = GradientStyle.Vertical;
                col.Header.Appearance.ForeColor = Color.White;
                col.Header.Appearance.BorderColor = Color.FromArgb(44, 62, 80);
            }

            // Set specific column properties
            UltraGridColumn noCol = ultraGrid1.DisplayLayout.Bands[0].Columns["NO"];
            if (noCol != null)
            {
                noCol.Width = 50;
                noCol.CellAppearance.TextHAlign = HAlign.Center;
            }

            UltraGridColumn barcodeCol = ultraGrid1.DisplayLayout.Bands[0].Columns["BarCode"];
            if (barcodeCol != null)
            {
                barcodeCol.Width = 110;
            }

            UltraGridColumn itemNoCol = ultraGrid1.DisplayLayout.Bands[0].Columns["ItemNo"];
            if (itemNoCol != null)
            {
                itemNoCol.Width = 70;
                itemNoCol.CellAppearance.TextHAlign = HAlign.Center;
                itemNoCol.Hidden = true; // Hide to reduce clutter
            }

            UltraGridColumn descCol = ultraGrid1.DisplayLayout.Bands[0].Columns["Description"];
            if (descCol != null)
            {
                descCol.Width = 200;
            }

            UltraGridColumn uomCol = ultraGrid1.DisplayLayout.Bands[0].Columns["UOM"];
            if (uomCol != null)
            {
                uomCol.Width = 80;
                uomCol.CellAppearance.TextHAlign = HAlign.Center;
            }

            UltraGridColumn qtyOnHandCol = ultraGrid1.DisplayLayout.Bands[0].Columns["Qty On Hand"];
            if (qtyOnHandCol != null)
            {
                qtyOnHandCol.Width = 110;
                qtyOnHandCol.CellAppearance.TextHAlign = HAlign.Right;
                qtyOnHandCol.Header.Caption = "Current Stock";
            }

            UltraGridColumn adjQtyCol = ultraGrid1.DisplayLayout.Bands[0].Columns["Adjustment Qty"];
            if (adjQtyCol != null)
            {
                adjQtyCol.Width = 100;
                adjQtyCol.CellAppearance.TextHAlign = HAlign.Right;
                adjQtyCol.CellAppearance.BackColor = Color.FromArgb(240, 248, 255);
                adjQtyCol.Header.Caption = "Adjustment Qty";
                // The header color is now set in the foreach loop above to ensure consistency
            }

            UltraGridColumn newBalCol = ultraGrid1.DisplayLayout.Bands[0].Columns["New Balance"];
            if (newBalCol != null)
            {
                newBalCol.Width = 110;
                newBalCol.CellAppearance.TextHAlign = HAlign.Right;
            }

            UltraGridColumn qtyDiffCol = ultraGrid1.DisplayLayout.Bands[0].Columns["Qty Difference"];
            if (qtyDiffCol != null)
            {
                qtyDiffCol.Width = 120;
                qtyDiffCol.CellAppearance.TextHAlign = HAlign.Right;
                qtyDiffCol.Header.Appearance.BackColor = Color.FromArgb(41, 128, 185);
                qtyDiffCol.Header.Appearance.FontData.Bold = DefaultableBoolean.True;
                qtyDiffCol.CellAppearance.BackColor = Color.FromArgb(235, 245, 251);
            }

            UltraGridColumn statusCol = ultraGrid1.DisplayLayout.Bands[0].Columns["Status"];
            if (statusCol != null)
            {
                statusCol.Width = 120;
                statusCol.CellAppearance.TextHAlign = HAlign.Center;
            }

            // Remove the button column for delete functionality - Delete key will be used instead

            // Configure cell activation and editing behavior
            ultraGrid1.DisplayLayout.Override.CellClickAction = CellClickAction.EditAndSelectText;
            ultraGrid1.DisplayLayout.Override.RowSizing = RowSizing.AutoFree;
            ultraGrid1.DisplayLayout.Override.DefaultRowHeight = 32;
            ultraGrid1.DisplayLayout.Override.MinRowHeight = 32;

            // Set row selectors (row numbering)
            ultraGrid1.DisplayLayout.Override.RowSelectors = DefaultableBoolean.True;
            ultraGrid1.DisplayLayout.Override.RowSelectorWidth = 30;
            ultraGrid1.DisplayLayout.Override.RowSelectorAppearance.BackColor = Color.FromArgb(52, 152, 219);
            ultraGrid1.DisplayLayout.Override.RowSelectorAppearance.ForeColor = Color.White;
            ultraGrid1.DisplayLayout.Override.RowSelectorHeaderStyle = RowSelectorHeaderStyle.ColumnChooserButton;

            // Configure auto-fit behavior
            ultraGrid1.DisplayLayout.AutoFitStyle = AutoFitStyle.ResizeAllColumns;

            // Set fonts for the entire grid
            ultraGrid1.Font = new Font("Segoe UI", 9F);

            // Make the current cell stand out more
            ultraGrid1.DisplayLayout.Override.ActiveCellAppearance.BackColor = Color.FromArgb(215, 230, 245);
            ultraGrid1.DisplayLayout.Override.ActiveCellAppearance.ForeColor = Color.Black;
            ultraGrid1.DisplayLayout.Override.ActiveCellAppearance.FontData.Bold = DefaultableBoolean.True;
        }

        private void FrmStockAdjustment_Load(object sender, EventArgs e)
        {
            try
            {
                this.ReturnTable();

                // Load saved grid layout if exists FIRST
                LoadGridLayout();

                // Apply styling AFTER loading layout to ensure styles are not overwritten
                StyleGrid();

                // Register UltraGrid event handlers
                ultraGrid1.AfterCellUpdate += UltraGrid1_AfterCellUpdate;
                ultraGrid1.ClickCell += UltraGrid1_ClickCell;
                ultraGrid1.KeyDown += UltraGrid1_KeyDown;

                // Add double click event handler for UOM column
                ultraGrid1.DoubleClickCell += UltraGrid1_DoubleClickCell;

                // Ensure the btn_ItemLoad click event is connected
                if (btn_ItemLoad != null)
                {
                    // Remove any existing event handlers to avoid duplicates
                    btn_ItemLoad.Click -= btn_ItemLoad_Click;
                    // Add our event handler
                    btn_ItemLoad.Click += btn_ItemLoad_Click;
                }

                KeyPreview = true;

                // Ensure KeyDown event is connected
                this.KeyDown -= FrmStockAdjustment_KeyDown;
                this.KeyDown += FrmStockAdjustment_KeyDown;

                ultraRadioButton1.Checked = true;

                // Generate adjustment number
                int AdjNo = stockrepos.GenerateAdjustNo();
                txt_Adjno.Text = (AdjNo > 0 ? AdjNo : 1).ToString();



                // In the constructor or FrmStockAdjustment_Load, ensure this event is connected:
                txtb_barcode.KeyDown += txtb_barcode_KeyDown;

                // Setup picture box click events
                btnSave.Click += UltraPictureBox6_Click; // Save (F8)
                ultraPictureBox7.Click += UltraPictureBox7_Click; // Update
                ultraPictureBox5.Click += UltraPictureBox5_Click; // Clear (F1)
                pbxExit.Click += PbxExit_Click; // Close (F4)

                // Hide the side panel — Save/Clear/Exit are handled via the ribbon
                ultraPanel6.Visible = false;

                // Register events so barcode textbox always gets focus
                this.Activated += FrmStockAdjustment_Activated;
                this.Shown += (s, args) => barcodeFocus();
                this.Enter += (s, args) => barcodeFocus();
                this.VisibleChanged += (s, args) => { if (this.Visible) barcodeFocus(); };

                if (ultraPanel2 != null)
                {
                    ultraPanel2.Click += (s, args) => barcodeFocus();
                    if (ultraPanel2.ClientArea != null) ultraPanel2.ClientArea.Click += (s, args) => barcodeFocus();
                }

                btnSave.Visible = true;
                ultraPictureBox7.Visible = false;

                // Set initial focus to barcode field
                barcodeFocus();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error during form load: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Activated event: return focus to barcode textbox whenever the form is activated
        private void FrmStockAdjustment_Activated(object sender, EventArgs e)
        {
            barcodeFocus();
        }

        // Add method to load grid layout
        private void LoadGridLayout()
        {
            try
            {
                if (File.Exists(GridLayoutPath))
                {
                    ultraGrid1.DisplayLayout.LoadFromXml(GridLayoutPath);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading grid layout: {ex.Message}");
                // Silently fail - don't disrupt the user if layout can't be loaded
            }
        }

        // Add method to save grid layout
        private void SaveGridLayout()
        {
            try
            {
                ultraGrid1.DisplayLayout.SaveAsXml(GridLayoutPath);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error saving grid layout: {ex.Message}");
                // Silently fail - don't disrupt the user if layout can't be saved
            }
        }

        // Override form closing to save grid layout
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            SaveGridLayout();
            base.OnFormClosing(e);
        }

        private void FrmStockAdjustment_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                this.Close();
                e.Handled = true;
                return;
            }

            if (e.KeyCode == Keys.F7)
            {
                try
                {
                    string Params1 = "FrmStockAdjustment";
                    frmdialForItemMaster itemDialog = new frmdialForItemMaster(Params1);
                    itemDialog.Owner = this; // Set owner for communication
                    itemDialog.ShowDialog();

                    // Return focus to barcode textbox after dialog closes
                    barcodeFocus();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error opening item dialog: " + ex.Message, "Error",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void btnClose_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void btn_Dial_Reason_Click(object sender, EventArgs e)
        {
            frmReasonDialog reasonDialog = new frmReasonDialog();
            reasonDialog.ShowDialog();
            barcodeFocus();
        }

        private void btn_Dial_Categ_Click(object sender, EventArgs e)
        {
            string Params = "FrmStockAdjustment";
            frmCategoryDialog category = new frmCategoryDialog(Params);
            category.ShowDialog();
            barcodeFocus();
        }

        private void btn_ItemLoad_Click(object sender, EventArgs e)
        {
            try
            {
                // Log that we've entered the click event handler
                System.Diagnostics.Debug.WriteLine("btn_ItemLoad_Click event triggered");

                string Params1 = "FrmStockAdjustment";
                frmdialForItemMaster itemDialog = new frmdialForItemMaster(Params1);

                // Set the owner so the dialog can communicate back to this form
                itemDialog.Owner = this;

                // Show the dialog
                itemDialog.ShowDialog();

                // Log after dialog is closed
                System.Diagnostics.Debug.WriteLine("Item dialog closed");

                // Return focus to barcode textbox after dialog closes
                barcodeFocus();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error opening item dialog: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"Error in btn_ItemLoad_Click: {ex.Message}");
            }
        }

        // Handle cell editing logic
        private void UltraGrid1_AfterCellUpdate(object sender, CellEventArgs e)
        {
            try
            {
                if (e.Cell.Column.Key != "Adjustment Qty") return;

                UltraGridRow row    = e.Cell.Row;
                var adjQtyCell      = row.Cells["Adjustment Qty"];
                var qtyOnHandCell   = row.Cells["Qty On Hand"];
                var newBalanceCell  = row.Cells["New Balance"];
                var qtyDiffCell     = row.Cells["Qty Difference"];

                if (adjQtyCell?.Value == null || qtyOnHandCell?.Value == null) return;

                int adjQty       = Convert.ToInt32(adjQtyCell.Value);
                int currentStock = Convert.ToInt32(qtyOnHandCell.Value);

                var (newBalance, difference) = CalculateBalance(currentStock, adjQty);
                newBalanceCell.Value = newBalance;
                qtyDiffCell.Value    = difference;
                newBalanceCell.Appearance.BackColor = Color.FromArgb(245, 245, 245);
                ApplyColorFormatting(row, difference);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error processing cell edit: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Handle the delete button click (replaces dgv_stockadjustment_CellContentClick)
        private void UltraGrid1_ClickCell(object sender, ClickCellEventArgs e)
        {
            try
            {
                if (e.Cell != null && e.Cell.Column.Key == "DeleteButton")
                {
                    string itemName = e.Cell.Row.Cells["Description"]?.Value?.ToString() ?? "this item";
                    DialogResult result = MessageBox.Show($"Delete '{itemName}' from the adjustment?",
                        "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

                    if (result == DialogResult.Yes)
                    {
                        DataTable dt = (DataTable)ultraGrid1.DataSource;
                        dt.Rows.RemoveAt(e.Cell.Row.Index);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error deleting row: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Handle keyboard events for the grid
        private void UltraGrid1_KeyDown(object sender, KeyEventArgs e)
        {
            try
            {
                // Handle Enter key to commit cell changes immediately
                if (e.KeyCode == Keys.Enter)
                {
                    if (ultraGrid1.ActiveRow == null) return;

                    // If in edit mode, exit it first
                    if (ultraGrid1.ActiveCell != null && ultraGrid1.ActiveCell.IsInEditMode)
                    {
                        ultraGrid1.PerformAction(UltraGridAction.ExitEditMode);
                    }

                    int rowIndex = ultraGrid1.ActiveRow.Index;

                    // Move to next row
                    if (rowIndex + 1 < ultraGrid1.Rows.Count)
                    {
                        ultraGrid1.ActiveRow = ultraGrid1.Rows[rowIndex + 1];
                        // Ensure Adjustment Qty is the active cell and entered into edit mode
                        if (ultraGrid1.ActiveRow.Cells.Exists("Adjustment Qty"))
                        {
                            ultraGrid1.ActiveCell = ultraGrid1.ActiveRow.Cells["Adjustment Qty"];
                            ultraGrid1.PerformAction(UltraGridAction.EnterEditMode);
                        }
                    }
                    else
                    {
                        // On the last row, return focus to barcode textbox for scanning the next item
                        barcodeFocus();
                    }

                    e.Handled = true;
                    return;
                }

                // Handle Escape key to return focus to barcode textbox
                if (e.KeyCode == Keys.Escape)
                {
                    if (ultraGrid1.ActiveCell != null && ultraGrid1.ActiveCell.IsInEditMode)
                    {
                        ultraGrid1.PerformAction(UltraGridAction.ExitEditMode);
                    }
                    barcodeFocus();
                    e.Handled = true;
                    return;
                }

                // Handle Up Arrow navigation
                if (e.KeyCode == Keys.Up)
                {
                    if (ultraGrid1.ActiveRow == null) return;

                    int rowIndex = ultraGrid1.ActiveRow.Index;
                    if (rowIndex > 0)
                    {
                        // Exit edit mode on current cell
                        if (ultraGrid1.ActiveCell != null && ultraGrid1.ActiveCell.IsInEditMode)
                        {
                            ultraGrid1.PerformAction(UltraGridAction.ExitEditMode);
                        }

                        // Move to previous row
                        ultraGrid1.ActiveRow = ultraGrid1.Rows[rowIndex - 1];

                        // Force edit mode on Adjustment Qty
                        if (ultraGrid1.ActiveRow.Cells.Exists("Adjustment Qty"))
                        {
                            ultraGrid1.ActiveCell = ultraGrid1.ActiveRow.Cells["Adjustment Qty"];
                            ultraGrid1.PerformAction(UltraGridAction.EnterEditMode);
                        }

                        e.Handled = true;
                    }
                    return;
                }

                // Handle Down Arrow navigation
                if (e.KeyCode == Keys.Down)
                {
                    if (ultraGrid1.ActiveRow == null) return;

                    int rowIndex = ultraGrid1.ActiveRow.Index;
                    if (rowIndex + 1 < ultraGrid1.Rows.Count)
                    {
                        // Exit edit mode on current cell
                        if (ultraGrid1.ActiveCell != null && ultraGrid1.ActiveCell.IsInEditMode)
                        {
                            ultraGrid1.PerformAction(UltraGridAction.ExitEditMode);
                        }

                        // Move to next row
                        ultraGrid1.ActiveRow = ultraGrid1.Rows[rowIndex + 1];

                        // Force edit mode on Adjustment Qty
                        if (ultraGrid1.ActiveRow.Cells.Exists("Adjustment Qty"))
                        {
                            ultraGrid1.ActiveCell = ultraGrid1.ActiveRow.Cells["Adjustment Qty"];
                            ultraGrid1.PerformAction(UltraGridAction.EnterEditMode);
                        }

                        e.Handled = true;
                    }
                    return;
                }

                // Handle F8 to save
                if (e.KeyCode == Keys.F8)
                {
                    btnSave_Click(this, EventArgs.Empty);
                    e.Handled = true;
                    return;
                }

                // Handle delete key press
                if (e.KeyCode == Keys.Delete && ultraGrid1.ActiveRow != null)
                {
                    string itemName = ultraGrid1.ActiveRow.Cells["Description"]?.Value?.ToString() ?? "this item";
                    DialogResult result = MessageBox.Show($"Delete '{itemName}' from the adjustment?",
                        "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

                    if (result == DialogResult.Yes)
                    {
                        DataTable dt = (DataTable)ultraGrid1.DataSource;
                        dt.Rows.RemoveAt(ultraGrid1.ActiveRow.Index);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error handling keyboard input: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ultraRadioButton1_CheckedChanged(object sender, EventArgs e)
        {
            if (ultraRadioButton1.Checked)
            {
                RefreshGridCalculations();
                barcodeFocus();
            }
        }

        private void ultraRadioButton2_CheckedChanged(object sender, EventArgs e)
        {
            if (ultraRadioButton2.Checked)
            {
                RefreshGridCalculations();
                barcodeFocus();
            }
        }

        /// <summary>
        /// Recalculates all grid row values when the adjustment mode radio button changes.
        /// Adjustment IN/OUT: NewBalance = CurrentStock + AdjQty,  Difference = AdjQty
        /// Actual Qty:        NewBalance = AdjQty (physical count), Difference = AdjQty - CurrentStock
        /// </summary>
        private void RefreshGridCalculations()
        {
            foreach (UltraGridRow row in ultraGrid1.Rows)
            {
                if (row.Cells["Adjustment Qty"].Value == null || row.Cells["Qty On Hand"].Value == null)
                    continue;

                int adjQty       = Convert.ToInt32(row.Cells["Adjustment Qty"].Value);
                int currentStock = Convert.ToInt32(row.Cells["Qty On Hand"].Value);

                var (newBalance, difference) = CalculateBalance(currentStock, adjQty);

                row.Cells["New Balance"].Value    = newBalance;
                row.Cells["Qty Difference"].Value = difference;
                ApplyColorFormatting(row, difference);
            }
        }

        /// <summary>
        /// Returns (newBalance, difference) based on the active adjustment mode.
        /// Adjustment IN/OUT: user enters delta (+/-). Actual Qty: user enters physical count.
        /// </summary>
        private (int newBalance, int difference) CalculateBalance(int currentStock, int adjQty)
        {
            if (ultraRadioButton2.Checked) // Actual Qty mode
                return (adjQty, adjQty - currentStock);
            // Adjustment IN/OUT mode (default)
            return (currentStock + adjQty, adjQty);
        }

        /// <summary>
        /// Applies consistent rich color formatting to Adjustment Qty, Qty Difference, New Balance, and Status cells.
        /// </summary>
        private void ApplyColorFormatting(UltraGridRow row, int difference)
        {
            var diffCell       = row.Cells["Qty Difference"];
            var adjCell        = row.Cells["Adjustment Qty"];
            var newBalanceCell = row.Cells["New Balance"];
            var statusCell     = row.Cells["Status"];

            int newBalance = newBalanceCell?.Value != null ? Convert.ToInt32(newBalanceCell.Value) : 0;

            if (newBalance < 0)
            {
                if (newBalanceCell != null)
                {
                    newBalanceCell.Appearance.ForeColor = Color.White;
                    newBalanceCell.Appearance.BackColor = Color.FromArgb(231, 76, 60);
                    newBalanceCell.Appearance.FontData.Bold = DefaultableBoolean.True;
                }
                if (statusCell != null)
                {
                    statusCell.Value = "INVALID (< 0)";
                    statusCell.Appearance.ForeColor = Color.Red;
                    statusCell.Appearance.FontData.Bold = DefaultableBoolean.True;
                }
            }
            else
            {
                if (newBalanceCell != null)
                {
                    newBalanceCell.Appearance.ForeColor = Color.FromArgb(44, 62, 80);
                    newBalanceCell.Appearance.BackColor = Color.FromArgb(245, 245, 245);
                    newBalanceCell.Appearance.ResetFontData();
                }
                if (statusCell != null)
                {
                    statusCell.Appearance.ResetForeColor();
                    statusCell.Appearance.ResetFontData();
                }
            }

            if (difference < 0)
            {
                diffCell.Appearance.ForeColor = Color.White;
                diffCell.Appearance.BackColor = Color.FromArgb(231, 76, 60);
                diffCell.Appearance.BackColor2 = Color.FromArgb(192, 57, 43);
                diffCell.Appearance.BackGradientStyle = GradientStyle.Vertical;
                diffCell.Appearance.FontData.Bold = DefaultableBoolean.True;

                adjCell.Appearance.ForeColor = Color.FromArgb(192, 57, 43);
                adjCell.Appearance.BackColor = Color.FromArgb(255, 235, 235);
                adjCell.Appearance.FontData.Bold = DefaultableBoolean.True;

                if (statusCell != null && newBalance >= 0) statusCell.Value = "Stock OUT";
            }
            else if (difference > 0)
            {
                diffCell.Appearance.ForeColor = Color.White;
                diffCell.Appearance.BackColor = Color.FromArgb(46, 204, 113);
                diffCell.Appearance.BackColor2 = Color.FromArgb(39, 174, 96);
                diffCell.Appearance.BackGradientStyle = GradientStyle.Vertical;
                diffCell.Appearance.FontData.Bold = DefaultableBoolean.True;

                adjCell.Appearance.ForeColor = Color.FromArgb(39, 174, 96);
                adjCell.Appearance.BackColor = Color.FromArgb(235, 255, 235);
                adjCell.Appearance.FontData.Bold = DefaultableBoolean.True;

                if (statusCell != null && newBalance >= 0) statusCell.Value = "Stock IN";
            }
            else
            {
                diffCell.Appearance.ForeColor = Color.FromArgb(52, 73, 94);
                diffCell.Appearance.BackColor = Color.FromArgb(245, 245, 245);
                diffCell.Appearance.BackGradientStyle = GradientStyle.None;
                diffCell.Appearance.ResetFontData();

                adjCell.Appearance.ForeColor = Color.FromArgb(52, 73, 94);
                adjCell.Appearance.BackColor = Color.FromArgb(248, 248, 248);
                adjCell.Appearance.ResetFontData();

                if (statusCell != null && newBalance >= 0) statusCell.Value = "No Change";
            }
        }

        private void NavigateGridRow(bool moveDown)
        {
            if (ultraGrid1 == null || ultraGrid1.Rows.Count == 0) return;

            int currentRow = ultraGrid1.ActiveRow != null ? ultraGrid1.ActiveRow.Index : -1;
            int targetRow = currentRow;

            if (moveDown)
            {
                if (currentRow < 0)
                    targetRow = 0;
                else if (currentRow < ultraGrid1.Rows.Count - 1)
                    targetRow = currentRow + 1;
            }
            else
            {
                if (currentRow < 0)
                    targetRow = 0;
                else if (currentRow > 0)
                    targetRow = currentRow - 1;
            }

            if (targetRow >= 0 && targetRow < ultraGrid1.Rows.Count)
            {
                ultraGrid1.ActiveRow = ultraGrid1.Rows[targetRow];
                ultraGrid1.Selected.Rows.Clear();
                ultraGrid1.Rows[targetRow].Selected = true;
                ultraGrid1.ActiveRowScrollRegion?.ScrollRowIntoView(ultraGrid1.Rows[targetRow]);
            }

            // Maintain focus in barcode textbox so user can seamlessly type e.g. *10
            if (txtb_barcode != null && !txtb_barcode.IsDisposed)
            {
                if (this.ActiveControl != txtb_barcode)
                {
                    txtb_barcode.Focus();
                }
                txtb_barcode.SelectionStart = txtb_barcode.Text.Length;
                txtb_barcode.SelectionLength = 0;
            }
        }

        private void txtb_barcode_KeyDown(object sender, KeyEventArgs e)
        {
            // Up and Down arrow navigation while keeping focus in barcode textbox
            if (e.KeyCode == Keys.Down || e.KeyCode == Keys.Up)
            {
                NavigateGridRow(e.KeyCode == Keys.Down);
                e.Handled = true;
                e.SuppressKeyPress = true;
                return;
            }

            if (e.KeyCode == Keys.Enter)
            {
                string input = txtb_barcode.Text.Trim();
                if (string.IsNullOrEmpty(input)) return;

                // Special handling for quantity change (*5, *-5, 10*, *10)
                int quantity = 0;
                bool isQtyInput = false;

                if (input.StartsWith("*") && input.Length > 1)
                {
                    string quantityText = input.Substring(1).Trim();
                    isQtyInput = int.TryParse(quantityText, out quantity);
                }
                else if (input.EndsWith("*") && input.Length > 1)
                {
                    string quantityText = input.Substring(0, input.Length - 1).Trim();
                    isQtyInput = int.TryParse(quantityText, out quantity);
                }

                if (isQtyInput)
                {
                    // If no row is active yet, default to the currently selected row or the last row
                    if (ultraGrid1.ActiveRow == null && ultraGrid1.Rows.Count > 0)
                    {
                        if (ultraGrid1.Selected.Rows.Count > 0)
                        {
                            ultraGrid1.ActiveRow = ultraGrid1.Selected.Rows[0];
                        }
                        else
                        {
                            ultraGrid1.ActiveRow = ultraGrid1.Rows[ultraGrid1.Rows.Count - 1];
                        }
                    }

                    // If we have an active row, update its Adjustment Qty
                    if (ultraGrid1.ActiveRow != null)
                    {
                        ultraGrid1.ActiveRow.Cells["Adjustment Qty"].Value = quantity;

                        // Update calculations directly without creating a new event
                        int rowIndex = ultraGrid1.ActiveRow.Index;
                        var row = ultraGrid1.Rows[rowIndex];

                        // Get cell values with validation
                        var adjQtyCell = row.Cells["Adjustment Qty"];
                        var qtyOnHandCell = row.Cells["Qty On Hand"];
                        var qtyDifferenceCell = row.Cells["Qty Difference"];
                        var newBalanceCell = row.Cells["New Balance"];

                        if (adjQtyCell?.Value != null && qtyOnHandCell?.Value != null)
                        {
                            int adjQty       = Convert.ToInt32(adjQtyCell.Value);
                            int currentStock = Convert.ToInt32(qtyOnHandCell.Value);

                            var (newBalance, difference) = CalculateBalance(currentStock, adjQty);
                            newBalanceCell.Value    = newBalance;
                            qtyDifferenceCell.Value = difference;
                            ApplyColorFormatting(row, difference);
                        }
                    }
                    else
                    {
                        MessageBox.Show("Please select a row first before changing quantity.",
                            "No Row Selected", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    barcodeFocus();
                    return;
                }

                // Special handling for unit dialog ('u')
                if (input.ToLower() == "u")
                {
                    if (ultraGrid1.ActiveRow != null && ultraGrid1.ActiveRow.Cells["ItemNo"].Value != null)
                    {
                        int itemId = Convert.ToInt32(ultraGrid1.ActiveRow.Cells["ItemNo"].Value);
                        int rowIndex = ultraGrid1.ActiveRow.Index;
                        frmUnitDialog unitDialog = new frmUnitDialog("FrmStockAdjustment", itemId);
                        if (unitDialog.ShowDialog() == DialogResult.OK && unitDialog.Tag != null)
                        {
                            ultraGrid1.Rows[rowIndex].Cells["UOM"].Value = unitDialog.Tag.ToString();
                        }
                    }
                    else
                    {
                        MessageBox.Show("Please select a row first before changing unit.",
                            "No Row Selected", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    barcodeFocus();
                    return;
                }

                // Check for duplicate
                foreach (UltraGridRow row in ultraGrid1.Rows)
                {
                    if (row.Cells["BarCode"].Value?.ToString() == input)
                    {
                        MessageBox.Show("Item already added.");
                        barcodeFocus();
                        return;
                    }
                }

                // Use the same lookup logic as frmdialForItemMaster dialog
                DataBase.Operations = "BARCODEPURCHASE";
                ItemDDlGrid itemDDLG = dp.itemDDlGrid(input, null);

                if (itemDDLG == null || itemDDLG.List == null || !itemDDLG.List.Any())
                {
                    MessageBox.Show("Item not found with barcode: " + input, "Item Not Found",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    barcodeFocus();
                    return;
                }

                // Add the first item found to the grid
                // If multiple items have the same barcode, take the first one
                if (itemDDLG.List.Count() >= 1)
                {
                    var item = itemDDLG.List.First();
                    AddItemToGrid(
                        item.ItemId.ToString(),
                        item.BarCode,
                        item.Description,
                        item.Unit,
                        item.Stock.ToString(),
                        0 // Default adjustment quantity (0 = no change)
                    );
                }

                barcodeFocus();
            }
        }

        public void CheckBarcode(string barcode)
        {
            if (ultraGrid1.Rows.Count > 0)
            {
                foreach (UltraGridRow row in ultraGrid1.Rows)
                {
                    if (row.Cells["BarCode"].Value?.ToString() == barcode)
                    {
                        MessageBox.Show("Item already selected");
                        this.barcodeFocus();
                    }
                }
            }
        }

        public void barcodeFocus(bool clearText = true)
        {
            try
            {
                if (txtb_barcode != null && !txtb_barcode.IsDisposed)
                {
                    Action setFocus = () =>
                    {
                        if (txtb_barcode != null && !txtb_barcode.IsDisposed && txtb_barcode.CanFocus)
                        {
                            if (clearText)
                            {
                                txtb_barcode.Text = string.Empty;
                            }
                            this.ActiveControl = txtb_barcode;
                            txtb_barcode.Focus();
                            txtb_barcode.Select();
                            txtb_barcode.SelectAll();
                        }
                    };

                    if (this.IsHandleCreated)
                    {
                        this.BeginInvoke(setFocus);
                    }
                    else
                    {
                        setFocus();
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Error setting barcode focus: " + ex.Message);
            }
        }

        private void btnClear_Click(object sender, EventArgs e)
        {
            if (activityView) return;

            try
            {
                txtb_reason.Clear();
                // Use Text = string.Empty instead of Clear() for UltraFormattedTextEditor
                txteditor_remark.Text = string.Empty;
                txtb_category.Clear();
                txtb_barcode.Clear();

                // Generate new adjustment number
                int AdjNo = stockrepos.GenerateAdjustNo();
                txt_Adjno.Text = (AdjNo > 0 ? AdjNo : 1).ToString();

                // Clear ultralblId if it exists
                if (ultralblId != null)
                    ultralblId.Text = "0";

                // Reset ledger id
                if (ultlbl_ledgerid != null)
                    ultlbl_ledgerid.Text = "0";

                // Reset category id
                if (ultlbl_catid != null)
                    ultlbl_catid.Text = "0";

                // Reset date picker to current date
                dateTimePicker1.Value = DateTime.Now;

                // Reset button states for a new entry
                btnSave.Visible = true;
                btnSave.Enabled = true;
                ultraPictureBox7.Visible = false;
                ultraPictureBox7.Enabled = true;
                _isUpdateMode = false; // Reset to save mode

                // Clear the DataTable
                if (stockAdjustmentTable != null)
                {
                    stockAdjustmentTable.Clear();
                }

                // Set focus to barcode field
                barcodeFocus();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error clearing form: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Validates common inputs before Save or Update.
        /// Returns null on success; an error message string on failure.
        /// </summary>
        private string ValidateInputs()
        {
            if (string.IsNullOrWhiteSpace(txtb_reason.Text))
                return "Please select a reason for the adjustment.";

            if (txtb_reason.Text.Trim().Equals(DefaultLedgers.BEGINSTOCK, StringComparison.OrdinalIgnoreCase))
                return "The primary Stock In Hand ledger cannot be selected as the adjustment reason.";

            if (ultraGrid1.Rows.Count == 0)
                return "Please add at least one item to adjust.";

            // Strict Prevention: Check for any item that results in negative stock
            var negativeStockItems = new List<string>();
            foreach (UltraGridRow r in ultraGrid1.Rows)
            {
                if (r.Cells["NO"].Value == null || string.IsNullOrWhiteSpace(r.Cells["NO"].Value.ToString()))
                    continue;

                string desc = r.Cells["Description"]?.Value?.ToString() ?? "Item";
                int currentStock = r.Cells["Qty On Hand"]?.Value != null ? Convert.ToInt32(r.Cells["Qty On Hand"].Value) : 0;
                int adjQty = r.Cells["Adjustment Qty"]?.Value != null ? Convert.ToInt32(r.Cells["Adjustment Qty"].Value) : 0;
                int newBalance = r.Cells["New Balance"]?.Value != null ? Convert.ToInt32(r.Cells["New Balance"].Value) : (currentStock + adjQty);

                if (ultraRadioButton2.Checked && adjQty < 0)
                {
                    negativeStockItems.Add($"• {desc}: Physical count cannot be negative ({adjQty})");
                }
                else if (newBalance < 0)
                {
                    negativeStockItems.Add($"• {desc}: Current Stock = {currentStock}, Adjustment = {adjQty:+#;-#;0}, Resulting Stock = {newBalance}");
                }
            }

            if (negativeStockItems.Count > 0)
            {
                return "Cannot save stock adjustment! The following item(s) would result in negative stock:\n\n" +
                       string.Join("\n", negativeStockItems) +
                       "\n\nStock cannot be reduced below 0. Please correct the quantities before saving.";
            }

            // Ensure at least one item actually has a stock change (prevents saving a no-op adjustment)
            bool hasChange = ultraGrid1.Rows.Cast<UltraGridRow>()
                .Any(r => r.Cells["Qty Difference"].Value != null &&
                          Convert.ToInt32(r.Cells["Qty Difference"].Value) != 0);

            if (!hasChange)
                return "No stock changes detected. Please enter a non-zero quantity for at least one item before saving.";

            return null;
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            if (activityView) return;

            if (_isSaving) return;

            try
            {
                if (!ShiftSessionGuard.CanDoTransaction(out string transactionError))
                {
                    MessageBox.Show(transactionError, "Shift Closing Required",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // 1. Validate inputs
                string validationError = ValidateInputs();
                if (validationError != null)
                {
                    MessageBox.Show(validationError, "Validation Error",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                int totalItems = ultraGrid1.Rows != null ? ultraGrid1.Rows.Count : 0;
                int totalAdjQty = 0;
                if (ultraGrid1.Rows != null && ultraGrid1.Rows.Count > 0)
                {
                    totalAdjQty = ultraGrid1.Rows.Cast<UltraGridRow>()
                        .Sum(r => r.Cells["Adjustment Qty"].Value != null ? Convert.ToInt32(r.Cells["Adjustment Qty"].Value) : 0);
                }

                string confirmMsg = $"Do you want to save this stock adjustment?\n\nTotal Items: {totalItems}\nTotal Adjustment Qty: {totalAdjQty:+#;-#;0}";
                if (MessageBox.Show(confirmMsg, "Confirm Stock Adjustment",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                {
                    return;
                }

                _isSaving = true;
                btnSave.Enabled = false;

                // 2. Prepare master record data
                stockadjsmaster.LedgerName = txtb_reason.Text;

                int ledgerId = 0;
                if (ultlbl_ledgerid != null && int.TryParse(ultlbl_ledgerid.Text, out int lid))
                {
                    ledgerId = lid;
                }
                stockadjsmaster.LedgerId = ledgerId;

                stockadjsmaster.Comments = txteditor_remark.Text;

                int stockAdjNo = 0;
                if (int.TryParse(txt_Adjno.Text, out int adjNo))
                {
                    stockAdjNo = adjNo;
                }
                stockadjsmaster.StockAdjustmentNo = stockAdjNo;

                stockadjsmaster.StockAdjustmentDate = dateTimePicker1.Value;

                int categoryId = 0;
                if (ultlbl_catid != null && int.TryParse(ultlbl_catid.Text, out int catId))
                {
                    categoryId = catId;
                }
                stockadjsmaster.CategoryId = categoryId;
                stockadjsmaster.CounterId = SessionContext.CounterId;

                // 3. Show processing indicator
                Cursor.Current = Cursors.WaitCursor;

                // 4. Prepare data for repository
                DataGridView tempGridView = CreateDataGridForRepository();
                PopulateRepositoryGrid(tempGridView);
                SalesmanStockSource.Copy(ultraGrid1, tempGridView);

                // 5. Save data through repository
                stockadjsdetails.LedgerId = ledgerId;

                System.Diagnostics.Debug.WriteLine($"Calling saveStock with MasterId: {stockadjsmaster.Id}, LedgerId: {stockadjsmaster.LedgerId}");
                string result = stockrepos.saveStock(stockadjsmaster, stockadjsdetails, tempGridView);
                System.Diagnostics.Debug.WriteLine($"SaveStock result: {result}");

                // 6. Handle results
                if (result == "success")
                {
                    SaveStockAdjustmentActivityLog("SAVE", stockadjsmaster);

                    string adjBarcode = txtb_barcode != null && !string.IsNullOrWhiteSpace(txtb_barcode.Text)
                        ? txtb_barcode.Text.Trim()
                        : ("ADJ-" + stockadjsmaster.StockAdjustmentNo.ToString("D5"));

                    var details = new Dictionary<string, string>
                    {
                        { "Barcode", adjBarcode },
                        { "Reason", txtb_reason != null ? txtb_reason.Text : "" },
                        { "Remark", txteditor_remark != null ? txteditor_remark.Text : "" },
                        { "Date", dateTimePicker1 != null ? dateTimePicker1.Value.ToString("dd-MMM-yyyy") : DateTime.Now.ToString("dd-MMM-yyyy") },
                        { "Adjusted Qty", totalAdjQty.ToString() }
                    };

                    frmSuccesMsg success = new frmSuccesMsg(
                        "Stock adjustment saved successfully.",
                        "The stock adjustment has been saved.",
                        details
                    );
                    success.FormClosed += (s, args) =>
                    {
                        // Call clear method when success message is closed
                        btnClear_Click(this, EventArgs.Empty);
                    };
                    success.ShowDialog();
                }
                else
                {
                    string errorDetails = result.StartsWith("Failed:") ? result : $"Failed to save stock adjustment: {result}";
                    MessageBox.Show(errorDetails, "Save Error",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error saving stock adjustment: {ex.Message}\n\nStack Trace: {ex.StackTrace}",
                    "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _isSaving = false;
                btnSave.Enabled = true;
                Cursor.Current = Cursors.Default;
            }
        }

        private void SaveStockAdjustmentActivityLog(string activityType, StockAdjMaster stockAdjustment)
        {
            try
            {
                using (var repo = new TransactionActivityLogRepository())
                {
                    repo.SaveStockAdjustmentActivity(
                        stockAdjustment.StockAdjustmentNo,
                        Convert.ToString(stockAdjustment.StockAdjustmentNo),
                        stockAdjustment.LedgerName,
                        "PhysicalStock",
                        0,
                        activityType,
                        $"Stock Adjustment No: {stockAdjustment.StockAdjustmentNo}, Reason: {stockAdjustment.LedgerName}, Remarks: {stockAdjustment.Comments}");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Stock adjustment activity log save failed: {ex.Message}");
            }
        }

        /// <summary>
        /// Creates a DataGridView with columns required by the repository
        /// </summary>
        private DataGridView CreateDataGridForRepository()
        {
            DataGridView dgv = new DataGridView();

            // Add columns to match the repository expectations
            dgv.Columns.Add("No", "No");
            dgv.Columns.Add("ItemNo", "ItemNo");
            dgv.Columns.Add("BarCode", "BarCode");
            dgv.Columns.Add("Description", "Description");
            dgv.Columns.Add("UOM", "UOM");
            dgv.Columns.Add("Qty On Hand", "Qty On Hand");
            dgv.Columns.Add("Adjustment Qty", "Adjustment Qty"); // Amount to add/subtract
            dgv.Columns.Add("New Balance", "New Balance");
            dgv.Columns.Add("Qty Difference", "Qty Difference");

            return dgv;
        }

        /// <summary>
        /// Populates the repository grid with data from the UltraGrid
        /// </summary>
        private void PopulateRepositoryGrid(DataGridView repositoryGrid)
        {
            System.Diagnostics.Debug.WriteLine($"PopulateRepositoryGrid: Processing {ultraGrid1.Rows.Count} rows");

            foreach (UltraGridRow row in ultraGrid1.Rows)
            {
                try
                {
                    // Skip empty or invalid rows
                    if (row.Cells["NO"].Value == null || row.Cells["ItemNo"].Value == null ||
                        string.IsNullOrWhiteSpace(row.Cells["NO"].Value.ToString()) ||
                        string.IsNullOrWhiteSpace(row.Cells["ItemNo"].Value.ToString()))
                    {
                        System.Diagnostics.Debug.WriteLine($"  Skipping row - NO or ItemNo is null/empty");
                        continue;
                    }

                    int rowIndex = repositoryGrid.Rows.Add();

                    // Map UltraGrid values to DataGridView cells
                    repositoryGrid.Rows[rowIndex].Cells["No"].Value = row.Cells["NO"].Value;
                    repositoryGrid.Rows[rowIndex].Cells["ItemNo"].Value = row.Cells["ItemNo"].Value;
                    repositoryGrid.Rows[rowIndex].Cells["BarCode"].Value = row.Cells["BarCode"].Value;
                    repositoryGrid.Rows[rowIndex].Cells["Description"].Value = row.Cells["Description"].Value;
                    repositoryGrid.Rows[rowIndex].Cells["UOM"].Value = row.Cells["UOM"].Value;
                    repositoryGrid.Rows[rowIndex].Cells["Qty On Hand"].Value = row.Cells["Qty On Hand"].Value ?? 0;
                    repositoryGrid.Rows[rowIndex].Cells["Adjustment Qty"].Value = row.Cells["Adjustment Qty"].Value ?? 0;
                    repositoryGrid.Rows[rowIndex].Cells["New Balance"].Value = row.Cells["New Balance"].Value ?? 0;
                    repositoryGrid.Rows[rowIndex].Cells["Qty Difference"].Value = row.Cells["Qty Difference"].Value ?? 0;

                    System.Diagnostics.Debug.WriteLine($"  Added row {rowIndex}: ItemNo={repositoryGrid.Rows[rowIndex].Cells["ItemNo"].Value}, " +
                        $"BarCode={repositoryGrid.Rows[rowIndex].Cells["BarCode"].Value}, " +
                        $"QtyOnHand={repositoryGrid.Rows[rowIndex].Cells["Qty On Hand"].Value}, " +
                        $"AdjustmentQty={repositoryGrid.Rows[rowIndex].Cells["Adjustment Qty"].Value}");
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"  ERROR adding row: {ex.Message}");
                    throw;
                }
            }

            System.Diagnostics.Debug.WriteLine($"PopulateRepositoryGrid: Total rows added to DataGridView: {repositoryGrid.Rows.Count}");
        }

        private void docBtn_Click(object sender, EventArgs e)
        {
            frmDocDialog docdialo = new frmDocDialog(this);
            if (docdialo.ShowDialog() == DialogResult.OK)
            {
                SetUpdateMode();
            }
            barcodeFocus();
        }

        private void btn_update_Click(object sender, EventArgs e)
        {
            if (activityView) return;

            if (_isSaving) return;

            try
            {
                // 1. Validate inputs
                string validationError = ValidateInputs();
                if (validationError != null)
                {
                    MessageBox.Show(validationError, "Validation Error",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                int totalItems = ultraGrid1.Rows != null ? ultraGrid1.Rows.Count : 0;
                int totalAdjQty = 0;
                if (ultraGrid1.Rows != null && ultraGrid1.Rows.Count > 0)
                {
                    totalAdjQty = ultraGrid1.Rows.Cast<UltraGridRow>()
                        .Sum(r => r.Cells["Adjustment Qty"].Value != null ? Convert.ToInt32(r.Cells["Adjustment Qty"].Value) : 0);
                }

                string confirmMsg = $"Do you want to update this stock adjustment?\n\nTotal Items: {totalItems}\nTotal Adjustment Qty: {totalAdjQty:+#;-#;0}";
                if (MessageBox.Show(confirmMsg, "Confirm Stock Adjustment Update",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                {
                    return;
                }

                _isSaving = true;
                ultraPictureBox7.Enabled = false;

                // 2. Prepare master record data
                stockadjsmaster.LedgerName = txtb_reason.Text;
                stockadjsmaster.LedgerId = Convert.ToInt32(ultlbl_ledgerid.Text);
                stockadjsmaster.Comments = txteditor_remark.Text;
                stockadjsmaster.StockAdjustmentNo = Convert.ToInt32(txt_Adjno.Text);
                stockadjsmaster.StockAdjustmentDate = dateTimePicker1.Value;
                stockadjsmaster.Id = Convert.ToInt32(ultralblId.Text);
                stockadjsmaster.CategoryId = (ultlbl_catid != null && !string.IsNullOrWhiteSpace(ultlbl_catid.Text))
                    ? Convert.ToInt32(ultlbl_catid.Text) : 0;
                stockadjsmaster.CounterId = SessionContext.CounterId;

                // 3. Show processing indicator
                Cursor.Current = Cursors.WaitCursor;

                // 4. Prepare data for repository
                DataGridView tempGridView = CreateDataGridForRepository();
                PopulateRepositoryGrid(tempGridView);
                SalesmanStockSource.Copy(ultraGrid1, tempGridView);

                // 5. Save data through repository
                stockadjsdetails.LedgerId = Convert.ToInt32(ultlbl_ledgerid.Text);
                stockadjsdetails.StockAdjustmentMasterId = Convert.ToInt32(ultralblId.Text);

                System.Diagnostics.Debug.WriteLine($"Calling updateStock with MasterId: {stockadjsmaster.Id}, LedgerId: {stockadjsmaster.LedgerId}");
                string result = stockrepos.updateStock(stockadjsmaster, stockadjsdetails, tempGridView);
                System.Diagnostics.Debug.WriteLine($"UpdateStock result: {result}");

                // 6. Handle results
                if (result == "success")
                {
                    SaveStockAdjustmentActivityLog("UPDATE", stockadjsmaster);

                    string adjBarcode = txtb_barcode != null && !string.IsNullOrWhiteSpace(txtb_barcode.Text)
                        ? txtb_barcode.Text.Trim()
                        : ("ADJ-" + stockadjsmaster.StockAdjustmentNo.ToString("D5"));

                    var details = new Dictionary<string, string>
                    {
                        { "Barcode", adjBarcode },
                        { "Reason", txtb_reason != null ? txtb_reason.Text : "" },
                        { "Remark", txteditor_remark != null ? txteditor_remark.Text : "" },
                        { "Date", dateTimePicker1 != null ? dateTimePicker1.Value.ToString("dd-MMM-yyyy") : DateTime.Now.ToString("dd-MMM-yyyy") },
                        { "Adjusted Qty", totalAdjQty.ToString() }
                    };

                    frmSuccesMsg success = new frmSuccesMsg(
                        "Stock adjustment updated successfully.",
                        "The stock adjustment has been updated.",
                        details
                    );
                    success.FormClosed += (s, args) =>
                    {
                        // Call clear method when success message is closed
                        btnClear_Click(this, EventArgs.Empty);
                    };
                    success.ShowDialog();
                }
                else
                {
                    string errorDetails = result.StartsWith("Failed:") ? result : $"Failed to update stock adjustment: {result}";
                    MessageBox.Show(errorDetails, "Update Error",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error updating stock adjustment: {ex.Message}\n\nStack Trace: {ex.StackTrace}",
                    "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _isSaving = false;
                ultraPictureBox7.Enabled = true;
                Cursor.Current = Cursors.Default;
            }
        }

        // Add a new method to handle the DataGridView row addition
        private void AfterRowAdded()
        {
            try
            {
                // Automatically scroll to the last row while keeping focus in barcode textbox
                if (ultraGrid1.Rows.Count > 0)
                {
                    int lastRowIndex = ultraGrid1.Rows.Count - 1;
                    ultraGrid1.ActiveRow = ultraGrid1.Rows[lastRowIndex];
                    ultraGrid1.ActiveRowScrollRegion.ScrollRowIntoView(ultraGrid1.ActiveRow);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Error in AfterRowAdded: " + ex.Message);
            }
        }

        // Override the form KeyDown to provide additional shortcuts
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            try
            {
                // Handle Up/Down arrow navigation while in barcode textbox
                if ((keyData == Keys.Up || keyData == Keys.Down) && ultraGrid1 != null && ultraGrid1.Rows.Count > 0)
                {
                    if (this.ActiveControl == txtb_barcode || (txtb_barcode != null && txtb_barcode.Focused))
                    {
                        NavigateGridRow(keyData == Keys.Down);
                        return true;
                    }
                }

                // F1 to clear the form (previously F5)
                if (keyData == Keys.F1)
                {
                    btnClear_Click(this, EventArgs.Empty);
                    return true;
                }

                // F4 to close the form
                if (keyData == Keys.F4)
                {
                    btnClose_Click(this, EventArgs.Empty);
                    return true;
                }

                // F7 to open frmdialForItemMaster
                if (keyData == Keys.F7)
                {
                    string Params1 = "FrmStockAdjustment";
                    frmdialForItemMaster itemDialog = new frmdialForItemMaster(Params1);
                    itemDialog.Owner = this; // Set owner for communication
                    itemDialog.ShowDialog();
                    barcodeFocus();
                    return true;
                }

                // F8 to save
                if (keyData == Keys.F8)
                {
                    btnSave_Click(this, EventArgs.Empty);
                    return true;
                }

                // Ctrl+S to save (keeping this for backward compatibility)
                if (keyData == (Keys.Control | Keys.S))
                {
                    btnSave_Click(this, EventArgs.Empty);
                    return true;
                }

                // Ctrl+U to update (keeping this for backward compatibility)
                if (keyData == (Keys.Control | Keys.U))
                {
                    btn_update_Click(this, EventArgs.Empty);
                    return true;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Error processing keyboard command: " + ex.Message);
                // Continue with normal processing if there's an error
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }

        // Picture box click events
        private void UltraPictureBox6_Click(object sender, EventArgs e)
        {
            // Save - F8
            btnSave_Click(this, EventArgs.Empty);
        }

        private void UltraPictureBox7_Click(object sender, EventArgs e)
        {
            // Update
            {
                btn_update_Click(this, EventArgs.Empty);
            }
        }

        private void UltraPictureBox5_Click(object sender, EventArgs e)
        {
            // Clear - F1
            btnClear_Click(this, EventArgs.Empty);
        }

        private void PbxExit_Click(object sender, EventArgs e)
        {
            // Close - F4
            btnClose_Click(this, EventArgs.Empty);
        }

        // Public method to add items to the UltraGrid from dialog classes
        public int AddItemToGrid(string itemId, string barcode, string description, string uom, string qtyOnHand, int adjQty = 0)
        {
            if (!int.TryParse(itemId, out int numericItemId) || numericItemId <= 0)
            {
                MessageBox.Show(this, "The selected item has an invalid item ID.", "Stock Adjustment",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return -1;
            }

            decimal stock = 0m;
            if (!string.IsNullOrWhiteSpace(qtyOnHand) && !decimal.TryParse(qtyOnHand, out stock))
            {
                MessageBox.Show(this, "The current stock quantity is not a valid number.", "Stock Adjustment",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return -1;
            }

            return AddItemToGrid(numericItemId, barcode, description, uom, stock, adjQty);
        }

        internal int AddItemToGrid(int itemId, string barcode, string description, string uom, decimal qtyOnHand, int adjQty = 0)
        {
            try
            {
                // Check if this item already exists in the grid
                if (!string.IsNullOrWhiteSpace(barcode))
                {
                    foreach (UltraGridRow existingRow in ultraGrid1.Rows)
                    {
                        if (existingRow.Cells["BarCode"].Value != null &&
                            string.Equals(existingRow.Cells["BarCode"].Value.ToString().Trim(), barcode.Trim(), StringComparison.OrdinalIgnoreCase))
                        {
                            MessageBox.Show("Item already selected");
                            this.barcodeFocus();
                            return -1;
                        }
                    }
                }
                else
                {
                    foreach (UltraGridRow existingRow in ultraGrid1.Rows)
                    {
                        if (Equals(existingRow.Cells["ItemNo"].Value, itemId))
                        {
                            MessageBox.Show("Item already selected");
                            this.barcodeFocus();
                            return -1;
                        }
                    }
                }

                int currentStock = Convert.ToInt32(qtyOnHand);

                // In Actual Qty mode, default the Adjustment Qty to the current stock so the
                // difference starts at zero — the user types the physical count to adjust from there.
                int initialAdjQty = (adjQty == 0 && ultraRadioButton2.Checked) ? currentStock : adjQty;

                var (newBalance, difference) = CalculateBalance(currentStock, initialAdjQty);

                // Add a new row to the DataTable
                DataRow newRow = stockAdjustmentTable.NewRow();
                newRow["NO"]             = stockAdjustmentTable.Rows.Count + 1;
                newRow["ItemNo"]         = itemId;
                newRow["BarCode"]        = barcode;
                newRow["Description"]    = description;
                newRow["UOM"]            = uom;
                newRow["Qty On Hand"]    = currentStock;
                newRow["Adjustment Qty"] = initialAdjQty;
                newRow["New Balance"]    = newBalance;
                newRow["Qty Difference"] = difference;
                newRow["Status"]         = "No Change";
                if (assignedStockOwners.TryGetValue(itemId, out int owner))
                    newRow[SalesmanStockSource.Column] = owner;
                stockAdjustmentTable.Rows.Add(newRow);

                // Apply color formatting to the newly added grid row
                int lastRowIndex = ultraGrid1.Rows.Count - 1;
                UltraGridRow newGridRow = ultraGrid1.Rows[lastRowIndex];
                ApplyColorFormatting(newGridRow, difference);

                // Handle after-add tasks
                AfterRowAdded();

                // Focus the barcode field for the next entry
                barcodeFocus();

                // Return the index of the newly added row
                return lastRowIndex;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error adding item to grid: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return -1;
            }
        }

        public void ClearGrid()
        {
            if (stockAdjustmentTable != null)
            {
                stockAdjustmentTable.Clear();
            }
        }

        // Track whether we're in save mode (new) or update mode (edit existing)
        private bool _isUpdateMode = false;

        // Public method called by Home.cs universal ribbon Save
        // NOTE: btnSave is inside ultraPanel6 which is hidden (ribbon replaces it),
        // so we cannot rely on btnSave.Visible. Use _isUpdateMode flag instead.
        public void Save()
        {
            if (activityView) return;

            if (_isUpdateMode)
            {
                btn_update_Click(this, EventArgs.Empty);
            }
            else
            {
                btnSave_Click(this, EventArgs.Empty);
            }
        }

        public void SetUpdateMode()
        {
            btnSave.Visible = false;
            ultraPictureBox7.Visible = true;
            _isUpdateMode = true;  // Tell ribbon Save to call update instead
        }



        // The Remark column has been removed; kept as a no-op stub for compatibility.
        public void SetRemarkForLastRow(string remark) { }

        // Update double click handler to use the new method
        private void UltraGrid1_DoubleClickCell(object sender, DoubleClickCellEventArgs e)
        {
            // Check if the double-clicked cell is in the UOM column
            if (e.Cell.Column.Key == "UOM")
            {
                int rowIndex = e.Cell.Row.Index;
                if (e.Cell.Row.Cells["ItemNo"].Value != null)
                {
                    int itemId = Convert.ToInt32(e.Cell.Row.Cells["ItemNo"].Value);
                    frmUnitDialog unitDialog = new frmUnitDialog("FrmStockAdjustment", itemId);
                    if (unitDialog.ShowDialog() == DialogResult.OK && unitDialog.Tag != null)
                    {
                        ultraGrid1.Rows[rowIndex].Cells["UOM"].Value = unitDialog.Tag.ToString();
                    }
                }
            }
        }
    }
}

