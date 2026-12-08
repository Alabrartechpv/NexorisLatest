using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Infragistics.Win;
using Infragistics.Win.UltraWinGrid;
using ModelClass;
using ModelClass.Accounts;
using ModelClass.Master;
using ModelClass.Report;
using PosBranch_Win.DialogBox;
using PosBranch_Win.Transaction;
using Repository;
using Repository.Accounts;
using Repository.TransactionRepository;

namespace PosBranch_Win.Accounts
{
    public partial class FrmPayment : Form
    {
        Dropdowns ObjDrop = new Dropdowns();
        private decimal totalPaymentAmount = 0;
        private bool isAdjusting = false;
        private bool isSaving = false;
        private VendorPaymentRepository paymentRepo;
        private int currentVendorLedgerId = 0;
        private int currentPaymentMasterId = 0;
        private const string PaymentStatusActive  = "Active";
        private const string PaymentStatusCancel  = "Cancel";

        private int currentCompanyId => GetCompanyId();
        private int currentBranchId => GetBranchId();
        private int currentUserId => GetUserId();

        private int GetCompanyId() => SessionContext.CompanyId > 0 ? SessionContext.CompanyId : (int.TryParse(DataBase.CompanyId, out int cid) && cid > 0 ? cid : 1);
        private int GetBranchId() => SessionContext.BranchId > 0 ? SessionContext.BranchId : (int.TryParse(DataBase.BranchId, out int bid) && bid > 0 ? bid : 1);
        private int GetUserId() => SessionContext.UserId > 0 ? SessionContext.UserId : (int.TryParse(DataBase.UserId, out int uid) && uid > 0 ? uid : 1);
        private int GetFinYearId() => SessionContext.FinYearId > 0 ? SessionContext.FinYearId : (int.TryParse(DataBase.FinyearId, out int fid) && fid > 0 ? fid : 1);
        private const string MsgSelectVendorFirst  = "Please select a vendor first before cancelling GRN payments.";
        private const string MsgSelectVendorTitle  = "Vendor Required";
        private const string GrnCancelledPrefix    = "Cancelled: ";
        private const string CashPayModeName       = "cash";   // lowercase for comparison

        // Remembers the user's chosen payment mode across ClearForm calls
        private object _userSelectedPayModeId = null;

        #region Grid Footer Summary Fields
        private Label _lblRecordCount;
        private readonly Dictionary<string, Label> _summaryLabels = new Dictionary<string, Label>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, string> _columnAggregations = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly string[] _summaryTypes = { "Sum", "Average", "Count", "Min", "Max", "None" };
        private readonly System.Windows.Forms.ToolTip _summaryToolTip = new System.Windows.Forms.ToolTip();
        #endregion

        public FrmPayment()
        {
            InitializeComponent();
            this.KeyPreview = true; // Enable form-level key events
            this.KeyDown += FrmPayment_KeyDown;
            this.Load += FrmPayment_Load; // Ensure Load event is wired
            ultraGrid1.InitializeLayout += UltraGrid1_InitializeLayout; // Ensure header captions always set
            ConfigureGrid();
            InitializeSummaryFooterPanel();
            SetupColumnChooserMenu();
            InitializeEventHandlers();
            paymentRepo = new VendorPaymentRepository();
            LoadPaymentMethods();
            InitializePaymentStatusCombo();

            // Ensure outstanding is selected by default
            rdbtnoutstanding.Checked = true;

            // Wire up picture box click events
            ultraPictureBox1.Click += (s, e) => ClearForm();
            ultraPictureBox2.Click += (s, e) => CloseFormFromTab();
            this.ultraPictureBox7.Click  += ultraPictureBox7_Click;
            this.ultraPictureBox11.Click += ultraPictureBox11_Click;

            // Save user's payment method choice so it persists after ClearForm
            CmboPayment.ValueChanged += (s, e) =>
            {
                if (CmboPayment.Value != null)
                    _userSelectedPayModeId = CmboPayment.Value;
            };
        }

        public FrmPayment(long voucherId) : this()
        {
            this.Load += (s, e) =>
            {
                try
                {
                    LoadPayment(voucherId);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Error loading payment #{voucherId}: {ex.Message}");
                }
            };
        }

        internal static FrmPayment ForVendorBill(VendorOutstandingReportRow bill)
        {
            var form = new FrmPayment();
            form.Load += (sender, e) => form.LoadBillFromReport(bill);
            return form;
        }

        internal void LoadBillFromReport(VendorOutstandingReportRow bill)
        {
            string billNo = bill.PurchaseNo.ToString();
            if (currentPaymentMasterId == 0 && currentVendorLedgerId == bill.LedgerID && ultraGrid1.Rows.Count == 1 &&
                string.Equals(Convert.ToString(ultraGrid1.Rows[0].Cells["BillNo"].Value), billNo, StringComparison.Ordinal) &&
                SafeToDateTime(ultraGrid1.Rows[0].Cells["BillDate"].Value).Date == bill.Date.Date)
                return;

            using (DataTable invoices = paymentRepo.GetAllInvoices(bill.LedgerID))
            using (DataTable normalized = NormalizeInvoiceTable(invoices))
            {
                var matches = normalized.AsEnumerable()
                    .Where(row => long.TryParse(row.Field<string>("BillNo"), out long number) && number == bill.PurchaseNo)
                    .ToList();
                string reference = bill.Reference?.Trim();
                if (matches.Count != 1 || (!string.IsNullOrEmpty(reference) &&
                    !string.Equals(matches[0].Field<string>("InvoiceNo")?.Trim(), reference, StringComparison.OrdinalIgnoreCase)))
                {
                    MessageBox.Show(this, "The selected purchase bill could not be uniquely matched in the current branch.",
                        "Vendor Payment", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                ClearForm();
                if (matches[0].Field<decimal>("Balance") <= 0)
                    radioBtnAllDocument.Checked = true;
                BindVendorInfo(bill.LedgerID, bill.Company);
                var selectedInvoice = normalized.Clone();
                selectedInvoice.ImportRow(matches[0]);
                if (bill.Date != DateTime.MinValue)
                    selectedInvoice.Rows[0]["BillDate"] = bill.Date;

                ultraGrid1.DataSource = selectedInvoice;
                ConfigureGridColumns();
                if (ultraGrid1.Rows.Count > 0)
                {
                    ultraGrid1.ActiveRow = ultraGrid1.Rows[0];
                    ultraGrid1.Rows[0].Selected = true;
                }
                UpdateRemainingAmount();
            }
        }

        internal static FrmPayment ForPaymentMaster(int paymentMasterId)
        {
            var form = new FrmPayment();
            form.Load += (sender, e) => form.LoadReportPayment(paymentMasterId);
            return form;
        }

        internal void LoadReportPayment(int paymentMasterId)
        {
            if (currentPaymentMasterId != paymentMasterId)
                LoadPayment(0, paymentMasterId);
        }

        private void ultraPictureBox7_Click(object sender, EventArgs e)
        {
            using (var dlg = new PosBranch_Win.DialogBox.frmSalesPersonDial())
            {
                dlg.OnSalesPersonSelected += (name) =>
                {
                    textBox2.Text = name;
                };
                dlg.ShowDialog(this);
            }
        }

        private void ultraPictureBox11_Click(object sender, EventArgs e)
        {
            if (currentVendorLedgerId <= 0)
            {
                MessageBox.Show(MsgSelectVendorFirst, MsgSelectVendorTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (var dlg = new PosBranch_Win.DialogBox.FrmGrnPaymentCancel(
                currentVendorLedgerId,
                txtVendorName.Text,
                currentBranchId,
                currentUserId,
                paymentRepo))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK && dlg.CancelledGrnNumbers.Count > 0)
                {
                    // Load the cancelled GRN numbers into ultraTextEditor3
                    ultraTextEditor3.Text = GrnCancelledPrefix +
                        string.Join(", ", dlg.CancelledGrnNumbers);

                    // Refresh the vendor invoices grid to reflect updated balances
                    LoadVendorInvoices();
                }
            }
        }

        private void UltraGrid1_InitializeLayout(object sender, Infragistics.Win.UltraWinGrid.InitializeLayoutEventArgs e)
        {
            UltraGridBand band = e.Layout.Bands[0];

            // Configure columns
            if (band.Columns.Exists("BillNo"))
            {
                band.Columns["BillNo"].Header.Caption = "Purchase No";
                band.Columns["BillNo"].Width = 100;
            }

            if (band.Columns.Exists("InvoiceNo"))
            {
                band.Columns["InvoiceNo"].Header.Caption = "Invoice No";
                band.Columns["InvoiceNo"].Width = 100;
            }

            if (band.Columns.Exists("InvoiceAmount"))
            {
                band.Columns["InvoiceAmount"].Header.Caption = "Invoice Amount";
                band.Columns["InvoiceAmount"].Width = 120;
                band.Columns["InvoiceAmount"].Format = "##,##0.00";
                band.Columns["InvoiceAmount"].CellActivation = Activation.NoEdit;
            }

            if (band.Columns.Exists("PayedAmount"))
            {
                band.Columns["PayedAmount"].Header.Caption = "Paid Amount";
                band.Columns["PayedAmount"].Width = 120;
                band.Columns["PayedAmount"].Format = "##,##0.00";
                band.Columns["PayedAmount"].CellActivation = Activation.NoEdit;
            }

            if (band.Columns.Exists("Balance"))
            {
                band.Columns["Balance"].Header.Caption = "Balance";
                band.Columns["Balance"].Width = 120;
                band.Columns["Balance"].Format = "##,##0.00";
                band.Columns["Balance"].CellActivation = Activation.NoEdit;
            }

            if (band.Columns.Exists("BillDate"))
            {
                band.Columns["BillDate"].Header.Caption = "Bill Date";
                band.Columns["BillDate"].Width = 100;
                band.Columns["BillDate"].CellActivation = Activation.NoEdit;
            }

            // Add checkbox column if not exists
            if (!band.Columns.Exists("Select"))
            {
                band.Columns.Add("Select", "Select");
                band.Columns["Select"].Style = Infragistics.Win.UltraWinGrid.ColumnStyle.CheckBox;
                band.Columns["Select"].Width = 50;
            }

            // Add Adjusted Amount column if not exists
            if (!band.Columns.Exists("AdjustedAmount"))
            {
                var col = band.Columns.Add("AdjustedAmount", "Adjusted Amount");
                col.DataType = typeof(decimal);
            }
            band.Columns["AdjustedAmount"].Header.Caption = "Adjusted Amount";
            band.Columns["AdjustedAmount"].Format = "##,##0.00";
            band.Columns["AdjustedAmount"].CellActivation = Activation.AllowEdit;
            band.Columns["AdjustedAmount"].CellAppearance.TextHAlign = Infragistics.Win.HAlign.Right;

            if (band.Columns.Exists("Paymode")) band.Columns["Paymode"].Hidden = true;
            if (band.Columns.Exists("PayMode")) band.Columns["PayMode"].Hidden = true;
            if (band.Columns.Exists("PaymodeID")) band.Columns["PaymodeID"].Hidden = true;
            if (band.Columns.Exists("PayModeId")) band.Columns["PayModeId"].Hidden = true;
            if (band.Columns.Exists("PayModeID")) band.Columns["PayModeID"].Hidden = true;
            if (band.Columns.Exists("PaymodeName")) band.Columns["PaymodeName"].Hidden = true;

            if (radioBtnAllDocument != null && radioBtnAllDocument.Checked)
            {
                if (band.Columns.Exists("Select")) band.Columns["Select"].Hidden = true;
                if (band.Columns.Exists("AdjustedAmount")) band.Columns["AdjustedAmount"].Hidden = true;
            }
            else
            {
                if (band.Columns.Exists("Select")) band.Columns["Select"].Hidden = false;
                if (band.Columns.Exists("AdjustedAmount")) band.Columns["AdjustedAmount"].Hidden = false;
            }
        }

        private void LoadPaymentMethods()
        {
            // Load payment methods from database
            var paymentMethods = ObjDrop.GetPaymode();
            CmboPayment.DataSource = paymentMethods.List;
            CmboPayment.DisplayMember = "PayModeName";
            CmboPayment.ValueMember = "PayModeID";
            // Set default to 'Cash' if available; also seed _userSelectedPayModeId
            if (paymentMethods.List != null)
            {
                foreach (var item in paymentMethods.List)
                {
                    var payModeNameProp = item.GetType().GetProperty("PayModeName");
                    var payModeIdProp   = item.GetType().GetProperty("PayModeID");
                    if (payModeNameProp != null && payModeIdProp != null)
                    {
                        string payModeName = payModeNameProp.GetValue(item)?.ToString();
                        if (!string.IsNullOrEmpty(payModeName) &&
                            payModeName.Trim().ToLower() == CashPayModeName)
                        {
                            var payModeId = payModeIdProp.GetValue(item);
                            CmboPayment.Value       = payModeId;
                            _userSelectedPayModeId  = payModeId;   // seed default
                            break;
                        }
                    }
                }
            }
        }

        private void InitializePaymentStatusCombo()
        {
            ultraTextEditor2.Items.Clear();
            ultraTextEditor2.Items.Add(PaymentStatusActive, PaymentStatusActive);
            ultraTextEditor2.Items.Add(PaymentStatusCancel, PaymentStatusCancel);
            ultraTextEditor2.DropDownStyle = Infragistics.Win.DropDownStyle.DropDownList;
            ultraTextEditor2.Value = PaymentStatusActive;
        }

        private void InitializeEventHandlers()
        {
            textBox1.TextChanged += TxtPaymentAmount_TextChanged;
            rdbtnoutstanding.CheckedChanged += RadioButton_CheckedChanged;
            radioBtnAllDocument.CheckedChanged += RadioButton_CheckedChanged;
            btnViewPayment.Click += btnViewPayment_Click;
            btnPurch.Click += btnPurch_Click;
            btnF11.Click += btnF11_Click;
            ultraPictureBox3.Click += UltraPictureBox3_Click; // Save (F8)
            ultraPictureBox4.Click += UltraPictureBox4_Click; // Update
            ultraPictureBox1.Click += UltraPictureBox1_Click; // Clear (F1)
            ultraPictureBox2.Click += UltraPictureBox2_Click; // Close (F4)
            // Grid event handlers
            ultraGrid1.AfterCellUpdate += UltraGrid1_AfterCellUpdate;
            ultraGrid1.BeforeCellUpdate += UltraGrid1_BeforeCellUpdate;
            ultraGrid1.CellChange += UltraGrid1_CellChange;
            // Add KeyDown event for textBox4 (vendor ID input)
            textBox4.KeyDown += textBox4_KeyDown;
            // Add click event for ultraPictureBox10
            ultraPictureBox10.Click += ultraPictureBox10_Click;
        }

        private void textBox4_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                int ledgerId;
                if (int.TryParse(textBox4.Text.Trim(), out ledgerId))
                {
                    // Use Dropdowns to get vendor list
                    var vendorList = ObjDrop.VendorDDL().List;
                    var vendor = vendorList.FirstOrDefault(v => v.LedgerID == ledgerId);
                    if (vendor != null)
                    {
                        SetVendorInfo(vendor.LedgerID, vendor.LedgerName);
                    }
                    else
                    {
                        MessageBox.Show("No vendor found for this ID.", "Not Found", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
                else
                {
                    MessageBox.Show("Please enter a valid numeric vendor ID.", "Invalid Input", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        private void ultraPictureBox10_Click(object sender, EventArgs e)
        {
            try
            {
                // Open the payment list history dialog using the OfficialReceiptList form in payment mode
                using (var paymentListForm = new PosBranch_Win.DialogBox.OfficialReceiptList(isPayment: true))
                {
                    if (paymentListForm.ShowDialog(this) == DialogResult.OK && paymentListForm.SelectedVoucherId > 0)
                    {
                        LoadPayment(paymentListForm.SelectedVoucherId);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error opening payment list: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void TxtPaymentAmount_TextChanged(object sender, EventArgs e)
        {
            if (decimal.TryParse(textBox1.Text, out decimal amount))
            {
                totalPaymentAmount = amount;
            }
            else
            {
                totalPaymentAmount = 0m;
            }
            UpdateAdjustedAmounts();
        }

        private void RadioButton_CheckedChanged(object sender, EventArgs e)
        {
            if (currentVendorLedgerId > 0)
            {
                LoadVendorInvoices();
            }
        }

        private static decimal SafeToDecimal(object value, decimal defaultValue = 0m)
        {
            if (value == null || value == DBNull.Value) return defaultValue;
            if (decimal.TryParse(value.ToString(), out decimal result))
                return Math.Round(result, 2, MidpointRounding.AwayFromZero);
            return defaultValue;
        }

        private static int SafeToInt(object value, int defaultValue = 0)
        {
            if (value == null || value == DBNull.Value) return defaultValue;
            if (int.TryParse(value.ToString(), out int result)) return result;
            return defaultValue;
        }

        private static DateTime SafeToDateTime(object value)
        {
            if (value == null || value == DBNull.Value) return DateTime.Now;
            if (DateTime.TryParse(value.ToString(), out DateTime result)) return result;
            return DateTime.Now;
        }

        private void LoadVendorInvoices()
        {
            try
            {
                DataTable invoices;
                if (rdbtnoutstanding.Checked)
                {
                    invoices = paymentRepo.GetOutstandingInvoices(currentVendorLedgerId);
                }
                else
                {
                    invoices = paymentRepo.GetAllInvoices(currentVendorLedgerId);
                }

                DataTable normalizedInvoices = NormalizeInvoiceTable(invoices);

                if (rdbtnoutstanding.Checked && normalizedInvoices != null && normalizedInvoices.Columns.Contains("Balance"))
                {
                    var rows = normalizedInvoices.AsEnumerable()
                        .Where(row => {
                            var val = row["Balance"];
                            decimal balance = SafeToDecimal(val);
                            return balance > 0;
                        })
                        .ToList();
                    if (rows.Count > 0)
                        normalizedInvoices = rows.CopyToDataTable();
                    else
                        normalizedInvoices = normalizedInvoices.Clone(); // Return empty table with same schema
                }

                ultraGrid1.DataSource = null;
                if (normalizedInvoices != null && normalizedInvoices.Rows.Count > 0)
                {
                    ultraGrid1.DataSource = normalizedInvoices;
                    ConfigureGridColumns();
                    // Set all checkboxes to false and AdjustedAmount to 0
                    foreach (UltraGridRow row in ultraGrid1.Rows)
                    {
                        if (row.Cells.Exists("Select")) row.Cells["Select"].Value = false;
                        if (row.Cells.Exists("AdjustedAmount")) row.Cells["AdjustedAmount"].Value = 0m;
                    }
                    // Set focus to grid and select first row
                    ultraGrid1.Focus();
                    if (ultraGrid1.Rows.Count > 0)
                    {
                        ultraGrid1.Rows[0].Activated = true;
                        ultraGrid1.Rows[0].Selected = true;
                        ultraGrid1.ActiveRow = ultraGrid1.Rows[0];
                    }
                }
                else
                {
                    MessageBox.Show("No invoices found for the selected vendor.", "Information",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                UpdateSummaryFooter();
                RefreshSummaryFooter();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading invoices: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ConfigureGridColumns()
        {
            // Modern grid appearance (copied/adapted from FrmReceipt)
            ultraGrid1.DisplayLayout.Override.AllowAddNew = Infragistics.Win.UltraWinGrid.AllowAddNew.No;
            ultraGrid1.DisplayLayout.Override.AllowDelete = Infragistics.Win.DefaultableBoolean.False;
            ultraGrid1.DisplayLayout.Override.AllowUpdate = Infragistics.Win.DefaultableBoolean.True;
            ultraGrid1.DisplayLayout.Override.RowSelectors = Infragistics.Win.DefaultableBoolean.True;
            ultraGrid1.DisplayLayout.Override.SelectTypeRow = Infragistics.Win.UltraWinGrid.SelectType.Single;
            ultraGrid1.DisplayLayout.Override.HeaderClickAction = Infragistics.Win.UltraWinGrid.HeaderClickAction.SortSingle;
            ultraGrid1.DisplayLayout.Override.CellClickAction = Infragistics.Win.UltraWinGrid.CellClickAction.EditAndSelectText;

            // Header gradient and font
            ultraGrid1.DisplayLayout.Override.HeaderStyle = Infragistics.Win.HeaderStyle.WindowsXPCommand;
            ultraGrid1.DisplayLayout.Override.HeaderAppearance.BackColor = System.Drawing.Color.FromArgb(0, 122, 204);
            ultraGrid1.DisplayLayout.Override.HeaderAppearance.BackColor2 = System.Drawing.Color.FromArgb(0, 102, 184);
            ultraGrid1.DisplayLayout.Override.HeaderAppearance.BackGradientStyle = Infragistics.Win.GradientStyle.Vertical;
            ultraGrid1.DisplayLayout.Override.HeaderAppearance.ForeColor = System.Drawing.Color.White;
            ultraGrid1.DisplayLayout.Override.HeaderAppearance.TextHAlign = Infragistics.Win.HAlign.Center;
            ultraGrid1.DisplayLayout.Override.HeaderAppearance.FontData.Bold = Infragistics.Win.DefaultableBoolean.True;
            ultraGrid1.DisplayLayout.Override.HeaderAppearance.FontData.SizeInPoints = 9;
            ultraGrid1.DisplayLayout.Override.HeaderAppearance.ThemedElementAlpha = Infragistics.Win.Alpha.Transparent;

            // Reset appearance
            ultraGrid1.DisplayLayout.Override.CellAppearance.Reset();
            ultraGrid1.DisplayLayout.Override.ActiveCellAppearance.Reset();
            ultraGrid1.DisplayLayout.Override.SelectedCellAppearance.Reset();
            ultraGrid1.DisplayLayout.Override.RowAppearance.Reset();
            ultraGrid1.DisplayLayout.Override.SelectedRowAppearance.Reset();
            ultraGrid1.DisplayLayout.Override.ActiveRowAppearance.Reset();

            // Selection and navigation
            ultraGrid1.DisplayLayout.Override.SelectTypeRow = Infragistics.Win.UltraWinGrid.SelectType.Single;
            ultraGrid1.DisplayLayout.Override.SelectTypeCell = Infragistics.Win.UltraWinGrid.SelectType.Single;
            ultraGrid1.DisplayLayout.Override.SelectTypeCol = Infragistics.Win.UltraWinGrid.SelectType.None;
            ultraGrid1.DisplayLayout.TabNavigation = Infragistics.Win.UltraWinGrid.TabNavigation.NextCell;

            // Row and active row appearance
            ultraGrid1.DisplayLayout.Override.RowAppearance.BackColor = System.Drawing.Color.White;
            ultraGrid1.DisplayLayout.Override.RowAlternateAppearance.BackColor = System.Drawing.Color.FromArgb(240, 248, 255); // Light blue for alternating rows
            ultraGrid1.DisplayLayout.Override.RowSelectorAppearance.BackColor = System.Drawing.Color.FromArgb(220, 230, 240);
            ultraGrid1.DisplayLayout.Override.RowSelectorAppearance.ForeColor = System.Drawing.Color.Black;
            ultraGrid1.DisplayLayout.Override.ActiveRowAppearance.BackColor = System.Drawing.Color.LightSkyBlue;
            ultraGrid1.DisplayLayout.Override.ActiveRowAppearance.BackGradientStyle = Infragistics.Win.GradientStyle.None;
            ultraGrid1.DisplayLayout.Override.ActiveRowAppearance.ForeColor = System.Drawing.Color.Black;
            ultraGrid1.DisplayLayout.Override.ActiveCellAppearance.BackColor = System.Drawing.Color.Empty;
            ultraGrid1.DisplayLayout.Override.ActiveCellAppearance.ForeColor = System.Drawing.Color.Black;
            ultraGrid1.DisplayLayout.Override.CellPadding = 4;
            ultraGrid1.DisplayLayout.Override.BorderStyleCell = Infragistics.Win.UIElementBorderStyle.Solid;
            ultraGrid1.DisplayLayout.Override.BorderStyleRow = Infragistics.Win.UIElementBorderStyle.Solid;

            // Scrolling and sizing
            ultraGrid1.DisplayLayout.ScrollBounds = Infragistics.Win.UltraWinGrid.ScrollBounds.ScrollToFill;
            ultraGrid1.DisplayLayout.AutoFitStyle = Infragistics.Win.UltraWinGrid.AutoFitStyle.None;

            if (ultraGrid1.DisplayLayout.Bands.Count > 0)
            {
                UltraGridBand band = ultraGrid1.DisplayLayout.Bands[0];

                // Configure columns
                if (band.Columns.Exists("BillNo"))
                {
                    band.Columns["BillNo"].Header.Caption = "Purchase No";
                    band.Columns["BillNo"].Width = 100;
                }

                if (band.Columns.Exists("InvoiceNo"))
                {
                    band.Columns["InvoiceNo"].Header.Caption = "Invoice No";
                    band.Columns["InvoiceNo"].Width = 100;
                }

                if (band.Columns.Exists("InvoiceAmount"))
                {
                    band.Columns["InvoiceAmount"].Header.Caption = "Invoice Amount";
                    band.Columns["InvoiceAmount"].Width = 120;
                    band.Columns["InvoiceAmount"].Format = "##,##0.00";
                    band.Columns["InvoiceAmount"].CellActivation = Activation.NoEdit;
                }

                if (band.Columns.Exists("PayedAmount"))
                {
                    band.Columns["PayedAmount"].Header.Caption = "Paid Amount";
                    band.Columns["PayedAmount"].Width = 120;
                    band.Columns["PayedAmount"].Format = "##,##0.00";
                    band.Columns["PayedAmount"].CellActivation = Activation.NoEdit;
                }

                if (band.Columns.Exists("ReturnedAmount"))
                {
                    band.Columns["ReturnedAmount"].Header.Caption = "Returned Amount";
                    band.Columns["ReturnedAmount"].Width = 120;
                    band.Columns["ReturnedAmount"].Format = "##,##0.00";
                    band.Columns["ReturnedAmount"].CellActivation = Activation.NoEdit;
                }

                if (band.Columns.Exists("Balance"))
                {
                    band.Columns["Balance"].Header.Caption = "Balance";
                    band.Columns["Balance"].Width = 120;
                    band.Columns["Balance"].Format = "##,##0.00";
                    band.Columns["Balance"].CellActivation = Activation.NoEdit;
                }

                if (band.Columns.Exists("BillDate"))
                {
                    band.Columns["BillDate"].Header.Caption = "Purchase Date";
                    band.Columns["BillDate"].Width = 100;
                    band.Columns["BillDate"].CellActivation = Activation.NoEdit;
                }

                // Add checkbox column if not exists
                if (!band.Columns.Exists("Select"))
                {
                    band.Columns.Add("Select", "Select");
                    band.Columns["Select"].Style = Infragistics.Win.UltraWinGrid.ColumnStyle.CheckBox;
                    band.Columns["Select"].Width = 50;
                }

                // Add Adjusted Amount column if not exists
                if (!band.Columns.Exists("AdjustedAmount"))
                {
                    var col = band.Columns.Add("AdjustedAmount", "Adjusted Amount");
                    col.DataType = typeof(decimal);
                }
                band.Columns["AdjustedAmount"].Header.Caption = "Adjusted Amount";
                band.Columns["AdjustedAmount"].Width = 120;
                band.Columns["AdjustedAmount"].Format = "##,##0.00";
                band.Columns["AdjustedAmount"].CellActivation = Activation.AllowEdit;
                band.Columns["AdjustedAmount"].CellAppearance.TextHAlign = Infragistics.Win.HAlign.Right;

                if (band.Columns.Exists("Paymode")) band.Columns["Paymode"].Hidden = true;
                if (band.Columns.Exists("PayMode")) band.Columns["PayMode"].Hidden = true;
                if (band.Columns.Exists("PaymodeID")) band.Columns["PaymodeID"].Hidden = true;
                if (band.Columns.Exists("PayModeId")) band.Columns["PayModeId"].Hidden = true;
                if (band.Columns.Exists("PayModeID")) band.Columns["PayModeID"].Hidden = true;
                if (band.Columns.Exists("PaymodeName")) band.Columns["PaymodeName"].Hidden = true;

                if (radioBtnAllDocument != null && radioBtnAllDocument.Checked)
                {
                    if (band.Columns.Exists("Select")) band.Columns["Select"].Hidden = true;
                    if (band.Columns.Exists("AdjustedAmount")) band.Columns["AdjustedAmount"].Hidden = true;
                }
                else
                {
                    if (band.Columns.Exists("Select")) band.Columns["Select"].Hidden = false;
                    if (band.Columns.Exists("AdjustedAmount")) band.Columns["AdjustedAmount"].Hidden = false;
                }
            }
            LoadColumnLayout();
            UpdateSummaryFooter();
            RefreshSummaryFooter();
        }

        #region Grid Footer Summary Implementation
        private void InitializeSummaryFooterPanel()
        {
            if (gridFooterPanel == null) return;

            gridFooterPanel.Height = 28;
            gridFooterPanel.Visible = true;
            gridFooterPanel.Appearance.BackColor = Color.FromArgb(0, 122, 204);
            gridFooterPanel.Appearance.BackColor2 = Color.FromArgb(0, 102, 184);
            gridFooterPanel.Appearance.BackGradientStyle = GradientStyle.Vertical;
            gridFooterPanel.Appearance.BorderColor = Color.FromArgb(0, 92, 164);
            gridFooterPanel.BorderStyle = UIElementBorderStyle.Solid;

            _columnAggregations["InvoiceAmount"] = "Sum";
            _columnAggregations["PayedAmount"] = "Sum";
            _columnAggregations["ReturnedAmount"] = "Sum";
            _columnAggregations["Balance"] = "Sum";
            _columnAggregations["AdjustedAmount"] = "Sum";

            gridFooterPanel.Paint += (s, e) => AlignSummaryLabels();
            gridFooterPanel.Resize += (s, e) => AlignSummaryLabels();
            ultraGrid1.SizeChanged += (s, e) => AlignSummaryLabels();
            ultraGrid1.AfterColPosChanged += (s, e) => AlignSummaryLabels();
            ultraGrid1.AfterSortChange += (s, e) => AlignSummaryLabels();
            ultraGrid1.AfterRowFilterChanged += (s, e) => RefreshSummaryFooter();
            ultraGrid1.AfterColRegionScroll += (s, e) => AlignSummaryLabels();

            var panelMenu = new ContextMenuStrip { Font = new Font("Segoe UI", 9F) };
            foreach (var type in _summaryTypes)
            {
                var item = new ToolStripMenuItem(type, null, (s, e) =>
                {
                    if (s is ToolStripMenuItem mi && mi.Tag is string t)
                    {
                        if (ultraGrid1.DisplayLayout?.Bands?.Count > 0)
                        {
                            foreach (var col in ultraGrid1.DisplayLayout.Bands[0].Columns.Cast<UltraGridColumn>())
                            {
                                if (!col.Hidden && IsNumericColumn(col))
                                    _columnAggregations[col.Key] = t;
                            }
                        }
                        UpdateSummaryFooter();
                        RefreshSummaryFooter();
                    }
                }) { Tag = type };
                panelMenu.Items.Add(item);
            }

            if (gridFooterPanel.ClientArea != null)
            {
                gridFooterPanel.ClientArea.ContextMenuStrip = panelMenu;
                gridFooterPanel.ClientArea.MouseUp += (s, e) =>
                {
                    if (e.Button == MouseButtons.Right)
                    {
                        var ctrl = gridFooterPanel.ClientArea.GetChildAtPoint(e.Location);
                        if (ctrl == null || !(ctrl is Label))
                            panelMenu.Show(gridFooterPanel.ClientArea, e.Location);
                    }
                };
            }
        }

        private ContextMenuStrip CreateFooterLabelMenu(string columnKey)
        {
            var menu = new ContextMenuStrip { Font = new Font("Segoe UI", 9F) };
            foreach (var type in _summaryTypes)
            {
                var item = new ToolStripMenuItem(type) { Tag = type };
                item.Click += (s, e) =>
                {
                    _columnAggregations[columnKey] = type;
                    RefreshSummaryFooter();
                };
                menu.Items.Add(item);
            }
            menu.Opening += (s, e) =>
            {
                string current = _columnAggregations.ContainsKey(columnKey) ? _columnAggregations[columnKey] : "None";
                foreach (ToolStripMenuItem mi in menu.Items)
                {
                    mi.Checked = string.Equals(mi.Tag as string, current, StringComparison.OrdinalIgnoreCase);
                }
            };
            return menu;
        }

        private void UpdateSummaryFooter()
        {
            if (gridFooterPanel?.ClientArea == null || ultraGrid1?.DisplayLayout == null || ultraGrid1.DisplayLayout.Bands.Count == 0)
                return;

            gridFooterPanel.ClientArea.SuspendLayout();
            gridFooterPanel.ClientArea.Controls.Clear();
            _summaryLabels.Clear();

            _lblRecordCount = new Label
            {
                Name = "lblSummary_RecordCount",
                AutoSize = true,
                TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = Color.White,
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                Text = "Invoices: 0",
                Top = 6,
                Left = 8,
                Padding = new Padding(0, 0, 8, 0)
            };
            _lblRecordCount.Paint += (s, e) =>
            {
                if (s is Control ctrl)
                {
                    using (var pen = new Pen(Color.FromArgb(130, 255, 255, 255), 1))
                    {
                        e.Graphics.DrawLine(pen, ctrl.Width - 1, 3, ctrl.Width - 1, ctrl.Height - 4);
                    }
                }
            };
            gridFooterPanel.ClientArea.Controls.Add(_lblRecordCount);

            var band = ultraGrid1.DisplayLayout.Bands[0];
            foreach (var col in band.Columns.Cast<UltraGridColumn>())
            {
                if (col.Hidden || !IsNumericColumn(col)) continue;
                if (!_columnAggregations.ContainsKey(col.Key) || _columnAggregations[col.Key] == "None") continue;

                Color foreColor = Color.White;
                if (col.Key.Equals("AdjustedAmount", StringComparison.OrdinalIgnoreCase) ||
                    col.Key.Equals("Adjusted Amount", StringComparison.OrdinalIgnoreCase))
                {
                    foreColor = Color.FromArgb(105, 240, 174); // Vibrant mint green
                }
                else if (col.Key.Equals("Balance", StringComparison.OrdinalIgnoreCase))
                {
                    foreColor = Color.FromArgb(255, 238, 88); // Warm soft gold
                }

                var lbl = new Label
                {
                    Name = $"lblSummary_{col.Key}",
                    AutoSize = false,
                    TextAlign = ContentAlignment.MiddleCenter,
                    ForeColor = foreColor,
                    BackColor = Color.Transparent,
                    Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                    Height = Math.Max(18, gridFooterPanel.Height - 4),
                    ContextMenuStrip = CreateFooterLabelMenu(col.Key),
                    Cursor = Cursors.Hand
                };

                lbl.Paint += (s, e) =>
                {
                    if (s is Control ctrl)
                    {
                        using (var pen = new Pen(Color.FromArgb(130, 255, 255, 255), 1))
                        {
                            // Always draw right separator
                            e.Graphics.DrawLine(pen, ctrl.Width - 1, 3, ctrl.Width - 1, ctrl.Height - 4);

                            // Draw left separator if this is the first summary label OR if there's a gap (like Select column) before it
                            bool needsLeftLine = true;
                            foreach (var other in _summaryLabels.Values)
                            {
                                if (other != ctrl && other.Visible)
                                {
                                    int otherRight = other.Left + other.Width;
                                    // If another visible summary label ends right next to this label's left edge (within 2px)
                                    if (Math.Abs(ctrl.Left - otherRight) <= 2)
                                    {
                                        needsLeftLine = false;
                                        break;
                                    }
                                }
                            }

                            if (needsLeftLine)
                            {
                                e.Graphics.DrawLine(pen, 0, 3, 0, ctrl.Height - 4);
                            }
                        }
                    }
                };

                gridFooterPanel.ClientArea.Controls.Add(lbl);
                _summaryLabels[col.Key] = lbl;
            }

            UpdateFooterValues();
            AlignSummaryLabels();
            gridFooterPanel.ClientArea.ResumeLayout();
        }

        private void UpdateFooterValues()
        {
            if (ultraGrid1 == null) return;

            int totalInvoices = 0;
            int selectedInvoices = 0;
            if (ultraGrid1.Rows != null)
            {
                foreach (var row in ultraGrid1.Rows)
                {
                    if (row.IsFilteredOut) continue;
                    totalInvoices++;
                    if (row.Cells.Exists("Select") && row.Cells["Select"].Value != null && Convert.ToBoolean(row.Cells["Select"].Value))
                    {
                        selectedInvoices++;
                    }
                }
            }

            if (_lblRecordCount != null)
            {
                _lblRecordCount.Text = totalInvoices > 0
                    ? $"Invoices: {totalInvoices} | Selected: {selectedInvoices}"
                    : "Invoices: 0";
            }

            foreach (var kvp in _summaryLabels)
            {
                string colKey = kvp.Key;
                Label lbl = kvp.Value;
                string agg = _columnAggregations.ContainsKey(colKey) ? _columnAggregations[colKey] : "None";

                var values = new List<decimal>();
                if (ultraGrid1.Rows != null)
                {
                    foreach (var row in ultraGrid1.Rows)
                    {
                        if (row.IsFilteredOut) continue;
                        if (row.Cells.Exists(colKey) && row.Cells[colKey].Value != null && row.Cells[colKey].Value != DBNull.Value)
                        {
                            values.Add(SafeToDecimal(row.Cells[colKey].Value));
                        }
                    }
                }

                string text;
                decimal calculatedValue = 0m;
                switch (agg)
                {
                    case "Sum":
                        calculatedValue = values.Sum();
                        text = $"₹ {calculatedValue:N2}";
                        break;
                    case "Average":
                        calculatedValue = values.Count > 0 ? values.Average() : 0m;
                        text = $"Avg: ₹ {calculatedValue:N2}";
                        break;
                    case "Min":
                        calculatedValue = values.Count > 0 ? values.Min() : 0m;
                        text = $"Min: ₹ {calculatedValue:N2}";
                        break;
                    case "Max":
                        calculatedValue = values.Count > 0 ? values.Max() : 0m;
                        text = $"Max: ₹ {calculatedValue:N2}";
                        break;
                    case "Count":
                        text = values.Count.ToString();
                        break;
                    default:
                        text = "-";
                        break;
                }

                lbl.Text = text;

                string headerCaption = colKey;
                if (ultraGrid1.DisplayLayout?.Bands?.Count > 0 && ultraGrid1.DisplayLayout.Bands[0].Columns.Exists(colKey))
                {
                    headerCaption = ultraGrid1.DisplayLayout.Bands[0].Columns[colKey].Header.Caption ?? colKey;
                }
                _summaryToolTip.SetToolTip(lbl, $"{headerCaption} ({agg}): {text} (Right-click to change)");
            }
        }

        private void AlignSummaryLabels()
        {
            if (gridFooterPanel?.ClientArea == null || ultraGrid1?.DisplayLayout == null || ultraGrid1.DisplayLayout.Bands.Count == 0)
                return;

            try
            {
                var band = ultraGrid1.DisplayLayout.Bands[0];
                Point panelScreenZero = gridFooterPanel.PointToScreen(Point.Empty);
                int panelWidth = gridFooterPanel.ClientSize.Width;
                int firstColLeft = panelWidth;

                foreach (var col in band.Columns.Cast<UltraGridColumn>())
                {
                    if (col.Hidden) continue;
                    if (!_summaryLabels.TryGetValue(col.Key, out var lbl)) continue;

                    var headerUI = col.Header?.GetUIElement();
                    if (headerUI != null)
                    {
                        var headerPoint = headerUI.Control.PointToScreen(headerUI.Rect.Location);
                        int colLeft = headerPoint.X - panelScreenZero.X;
                        int colWidth = headerUI.Rect.Width;

                        if (colLeft < firstColLeft) firstColLeft = colLeft;

                        if (colLeft + colWidth > 0 && colLeft < panelWidth)
                        {
                            lbl.Left = colLeft;
                            lbl.Width = colWidth;
                            lbl.Top = Math.Max(0, (gridFooterPanel.Height - lbl.Height) / 2);
                            lbl.Visible = true;
                            lbl.Invalidate();
                        }
                        else
                        {
                            lbl.Visible = false;
                        }
                    }
                    else
                    {
                        lbl.Visible = false;
                    }
                }

                if (_lblRecordCount != null)
                {
                    _lblRecordCount.Top = Math.Max(0, (gridFooterPanel.Height - _lblRecordCount.Height) / 2);
                    _lblRecordCount.Left = 8;
                    if (firstColLeft > 20)
                    {
                        _lblRecordCount.MaximumSize = new Size(Math.Max(50, firstColLeft - 15), gridFooterPanel.Height);
                    }
                    _lblRecordCount.Visible = true;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"AlignSummaryLabels error: {ex.Message}");
            }
        }

        private bool IsNumericColumn(UltraGridColumn col)
        {
            if (col == null) return false;
            var t = col.DataType;
            return t == typeof(int) || t == typeof(float) || t == typeof(double) ||
                   t == typeof(decimal) || t == typeof(long) || t == typeof(short);
        }

        private void RefreshSummaryFooter()
        {
            UpdateFooterValues();
            AlignSummaryLabels();
        }
        #endregion

        #region Column Chooser Implementation
        private Form columnChooserForm = null;
        private ListBox columnChooserListBox = null;
        private Point startPoint;
        private Infragistics.Win.UltraWinGrid.UltraGridColumn columnToMove = null;
        private bool isDraggingColumn = false;
        private readonly System.Windows.Forms.ToolTip columnToolTip = new System.Windows.Forms.ToolTip();

        private string HiddenColumnsConfigPath
        {
            get
            {
                try
                {
                    return System.IO.Path.Combine(Application.StartupPath, "PaymentGridHiddenColumns.cfg");
                }
                catch
                {
                    return System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PaymentGridHiddenColumns.cfg");
                }
            }
        }

        private void SetupColumnChooserMenu()
        {
            var gridContextMenu = new ContextMenuStrip { Font = new Font("Segoe UI", 9F) };

            var chooserItem = new ToolStripMenuItem("Field/Column Chooser", null, (s, e) => ShowColumnChooser());
            gridContextMenu.Items.Add(chooserItem);

            gridContextMenu.Items.Add(new ToolStripSeparator());

            var showAllItem = new ToolStripMenuItem("Show All Columns", null, (s, e) =>
            {
                if (ultraGrid1.DisplayLayout?.Bands?.Count > 0)
                {
                    var band = ultraGrid1.DisplayLayout.Bands[0];
                    foreach (var col in band.Columns.Cast<UltraGridColumn>())
                    {
                        if (!col.Key.StartsWith("Paymode", StringComparison.OrdinalIgnoreCase) &&
                            !col.Key.StartsWith("PayMode", StringComparison.OrdinalIgnoreCase) &&
                            !col.Key.Equals("SelectionOrder", StringComparison.OrdinalIgnoreCase))
                        {
                            col.Hidden = false;
                        }
                    }
                    if (System.IO.File.Exists(HiddenColumnsConfigPath))
                    {
                        try { System.IO.File.Delete(HiddenColumnsConfigPath); } catch { }
                    }
                    PopulateColumnChooserListBox();
                    UpdateSummaryFooter();
                    RefreshSummaryFooter();
                }
            });
            gridContextMenu.Items.Add(showAllItem);

            ultraGrid1.ContextMenuStrip = gridContextMenu;

            ultraGrid1.AllowDrop = true;
            ultraGrid1.MouseDown += UltraGrid1_MouseDown_ColumnChooser;
            ultraGrid1.MouseMove += UltraGrid1_MouseMove_ColumnChooser;
            ultraGrid1.MouseUp += UltraGrid1_MouseUp_ColumnChooser;
            ultraGrid1.DragOver += UltraGrid1_DragOver_ColumnChooser;
            ultraGrid1.DragDrop += UltraGrid1_DragDrop_ColumnChooser;

            ultraGrid1.DisplayLayout.Override.RowSelectorHeaderStyle = Infragistics.Win.UltraWinGrid.RowSelectorHeaderStyle.ColumnChooserButton;
            ultraGrid1.BeforeColumnChooserDisplayed += (s, e) =>
            {
                e.Cancel = true;
                ShowColumnChooser();
            };
        }

        private void CreateColumnChooserForm()
        {
            columnChooserForm = new Form
            {
                Text = "Customization",
                Size = new Size(220, 280),
                FormBorderStyle = FormBorderStyle.FixedSingle,
                StartPosition = FormStartPosition.Manual,
                TopMost = true,
                MaximizeBox = false,
                MinimizeBox = false,
                BackColor = Color.FromArgb(240, 240, 240),
                ShowIcon = false,
                ShowInTaskbar = false
            };
            columnChooserForm.FormClosing += (s, e) =>
            {
                if (e.CloseReason == CloseReason.UserClosing)
                {
                    e.Cancel = true;
                    columnChooserForm.Hide();
                }
            };
            columnChooserForm.Shown += (s, e) => PositionColumnChooserAtBottomRight();

            columnChooserListBox = new ListBox
            {
                Dock = DockStyle.Fill,
                AllowDrop = true,
                DrawMode = DrawMode.OwnerDrawFixed,
                BorderStyle = BorderStyle.None,
                BackColor = Color.FromArgb(240, 240, 240),
                ItemHeight = 32,
                IntegralHeight = false
            };

            columnChooserListBox.DrawItem += (s, evt) =>
            {
                if (evt.Index < 0 || evt.Index >= columnChooserListBox.Items.Count) return;
                if (columnChooserListBox.Items[evt.Index] is ColumnItem item)
                {
                    Rectangle rect = evt.Bounds;
                    rect.Inflate(-3, -3);
                    Color bgColor = Color.FromArgb(0, 122, 204);
                    using (SolidBrush bgBrush = new SolidBrush(bgColor))
                    {
                        using (var path = new System.Drawing.Drawing2D.GraphicsPath())
                        {
                            int radius = 4;
                            int diameter = radius * 2;
                            Rectangle arcRect = new Rectangle(rect.Location, new Size(diameter, diameter));
                            path.AddArc(arcRect, 180, 90);
                            arcRect.X = rect.Right - diameter;
                            path.AddArc(arcRect, 270, 90);
                            arcRect.Y = rect.Bottom - diameter;
                            path.AddArc(arcRect, 0, 90);
                            arcRect.X = rect.Left;
                            path.AddArc(arcRect, 90, 90);
                            path.CloseFigure();
                            evt.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                            evt.Graphics.FillPath(bgBrush, path);
                        }
                    }
                    using (SolidBrush textBrush = new SolidBrush(Color.White))
                    {
                        using (StringFormat sf = new StringFormat { LineAlignment = StringAlignment.Center, Alignment = StringAlignment.Center })
                        {
                            evt.Graphics.DrawString(item.DisplayText, evt.Font, textBrush, rect, sf);
                        }
                    }
                    if ((evt.State & DrawItemState.Selected) == DrawItemState.Selected)
                    {
                        using (Pen focusPen = new Pen(Color.White, 1.5f) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dot })
                        {
                            Rectangle focusRect = rect;
                            focusRect.Inflate(-2, -2);
                            evt.Graphics.DrawRectangle(focusPen, focusRect);
                        }
                    }
                }
            };

            columnChooserListBox.MouseDown += ColumnChooserListBox_MouseDown;
            columnChooserListBox.DragOver += ColumnChooserListBox_DragOver;
            columnChooserListBox.DragDrop += ColumnChooserListBox_DragDrop;
            columnChooserListBox.DoubleClick += (s, e) =>
            {
                if (columnChooserListBox.SelectedItem is ColumnItem item)
                {
                    if (ultraGrid1.DisplayLayout?.Bands?.Count > 0 && ultraGrid1.DisplayLayout.Bands[0].Columns.Exists(item.ColumnKey))
                    {
                        var column = ultraGrid1.DisplayLayout.Bands[0].Columns[item.ColumnKey];
                        column.Hidden = false;
                        columnChooserListBox.Items.Remove(item);
                        SaveColumnLayout();
                        UpdateSummaryFooter();
                        RefreshSummaryFooter();
                        columnToolTip.Show($"'{item.DisplayText}' restored", ultraGrid1, ultraGrid1.PointToClient(Cursor.Position), 1500);
                    }
                }
            };

            columnChooserForm.Controls.Add(columnChooserListBox);
            PopulateColumnChooserListBox();
        }

        private void PositionColumnChooserAtBottomRight()
        {
            if (columnChooserForm != null && !columnChooserForm.IsDisposed && columnChooserForm.Visible)
            {
                Point screenPos = this.PointToScreen(Point.Empty);
                columnChooserForm.Location = new Point(
                    Math.Max(10, screenPos.X + this.Width - columnChooserForm.Width - 30),
                    Math.Max(10, screenPos.Y + this.Height - columnChooserForm.Height - 50));
                columnChooserForm.TopMost = true;
                columnChooserForm.BringToFront();
            }
        }

        private void ShowColumnChooser()
        {
            PopulateColumnChooserListBox();
            if (columnChooserForm != null && !columnChooserForm.IsDisposed)
            {
                columnChooserForm.Show();
                PositionColumnChooserAtBottomRight();
                return;
            }
            CreateColumnChooserForm();
            columnChooserForm.Show(this);
            PositionColumnChooserAtBottomRight();
        }

        private void PopulateColumnChooserListBox()
        {
            if (columnChooserListBox == null) return;
            columnChooserListBox.Items.Clear();
            if (ultraGrid1.DisplayLayout?.Bands?.Count > 0)
            {
                foreach (UltraGridColumn col in ultraGrid1.DisplayLayout.Bands[0].Columns)
                {
                    if (col.Hidden)
                    {
                        if (!col.Key.StartsWith("Paymode", StringComparison.OrdinalIgnoreCase) &&
                            !col.Key.StartsWith("PayMode", StringComparison.OrdinalIgnoreCase) &&
                            !col.Key.Equals("SelectionOrder", StringComparison.OrdinalIgnoreCase))
                        {
                            string displayText = !string.IsNullOrEmpty(col.Header.Caption) ? col.Header.Caption : col.Key;
                            columnChooserListBox.Items.Add(new ColumnItem(col.Key, displayText));
                        }
                    }
                }
            }
        }

        private void UltraGrid1_MouseDown_ColumnChooser(object sender, MouseEventArgs e)
        {
            isDraggingColumn = false;
            columnToMove = null;
            startPoint = e.Location;

            if (e.Button == MouseButtons.Left && ultraGrid1.DisplayLayout?.Bands?.Count > 0)
            {
                var elem = ultraGrid1.DisplayLayout.UIElement?.ElementFromPoint(e.Location);
                var headerUI = elem?.GetAncestor(typeof(Infragistics.Win.UltraWinGrid.HeaderUIElement)) as Infragistics.Win.UltraWinGrid.HeaderUIElement;
                if (headerUI?.Header?.Column != null)
                {
                    var col = headerUI.Header.Column;
                    if (!col.Key.Equals("Select", StringComparison.OrdinalIgnoreCase) &&
                        !col.Key.Equals("AdjustedAmount", StringComparison.OrdinalIgnoreCase) &&
                        !col.Key.Equals("Adjusted Amount", StringComparison.OrdinalIgnoreCase))
                    {
                        columnToMove = col;
                        isDraggingColumn = true;
                    }
                }
            }
        }

        private void UltraGrid1_MouseMove_ColumnChooser(object sender, MouseEventArgs e)
        {
            if (isDraggingColumn && columnToMove != null && e.Button == MouseButtons.Left)
            {
                int deltaY = Math.Abs(e.Y - startPoint.Y);
                if (deltaY > 15 && e.Y > startPoint.Y)
                {
                    ultraGrid1.Cursor = Cursors.No;
                    string colCaption = !string.IsNullOrEmpty(columnToMove.Header.Caption) ? columnToMove.Header.Caption : columnToMove.Key;
                    columnToolTip.SetToolTip(ultraGrid1, $"Drag down to hide '{colCaption}' column");

                    if (e.Y - startPoint.Y > 45)
                    {
                        HideColumn(columnToMove);
                        columnToMove = null;
                        isDraggingColumn = false;
                        ultraGrid1.Cursor = Cursors.Default;
                        columnToolTip.SetToolTip(ultraGrid1, "");
                    }
                }
            }
        }

        private void UltraGrid1_MouseUp_ColumnChooser(object sender, MouseEventArgs e)
        {
            ultraGrid1.Cursor = Cursors.Default;
            columnToolTip.SetToolTip(ultraGrid1, "");
            isDraggingColumn = false;
            columnToMove = null;
        }

        private void HideColumn(UltraGridColumn column)
        {
            if (column != null && !column.Hidden)
            {
                if (column.Key.Equals("Select", StringComparison.OrdinalIgnoreCase) ||
                    column.Key.Equals("AdjustedAmount", StringComparison.OrdinalIgnoreCase) ||
                    column.Key.Equals("Adjusted Amount", StringComparison.OrdinalIgnoreCase))
                {
                    MessageBox.Show($"The '{column.Header.Caption}' column is required and cannot be hidden.", "Information", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                column.Hidden = true;
                SaveColumnLayout();
                UpdateSummaryFooter();
                RefreshSummaryFooter();

                if (columnChooserForm == null || columnChooserForm.IsDisposed)
                {
                    CreateColumnChooserForm();
                }
                PopulateColumnChooserListBox();
            }
        }

        private void ColumnChooserListBox_MouseDown(object sender, MouseEventArgs e)
        {
            int index = columnChooserListBox.IndexFromPoint(e.Location);
            if (index != ListBox.NoMatches)
            {
                if (columnChooserListBox.Items[index] is ColumnItem item)
                {
                    columnChooserListBox.DoDragDrop(item, DragDropEffects.Move);
                }
            }
        }

        private void ColumnChooserListBox_DragOver(object sender, DragEventArgs e)
        {
            e.Effect = e.Data.GetDataPresent(typeof(Infragistics.Win.UltraWinGrid.UltraGridColumn)) ? DragDropEffects.Move : DragDropEffects.None;
        }

        private void ColumnChooserListBox_DragDrop(object sender, DragEventArgs e)
        {
            if (e.Data.GetData(typeof(Infragistics.Win.UltraWinGrid.UltraGridColumn)) is Infragistics.Win.UltraWinGrid.UltraGridColumn column && !column.Hidden)
            {
                HideColumn(column);
            }
        }

        private void UltraGrid1_DragOver_ColumnChooser(object sender, DragEventArgs e)
        {
            e.Effect = e.Data.GetDataPresent(typeof(ColumnItem)) ? DragDropEffects.Move : DragDropEffects.None;
        }

        private void UltraGrid1_DragDrop_ColumnChooser(object sender, DragEventArgs e)
        {
            if (e.Data.GetData(typeof(ColumnItem)) is ColumnItem item)
            {
                if (ultraGrid1.DisplayLayout?.Bands?.Count > 0 && ultraGrid1.DisplayLayout.Bands[0].Columns.Exists(item.ColumnKey))
                {
                    var column = ultraGrid1.DisplayLayout.Bands[0].Columns[item.ColumnKey];
                    column.Hidden = false;
                    if (columnChooserListBox != null)
                    {
                        columnChooserListBox.Items.Remove(item);
                    }
                    SaveColumnLayout();
                    UpdateSummaryFooter();
                    RefreshSummaryFooter();
                    columnToolTip.Show($"'{item.DisplayText}' restored", ultraGrid1, ultraGrid1.PointToClient(Cursor.Position), 1500);
                }
            }
        }

        private void SaveColumnLayout()
        {
            try
            {
                if (ultraGrid1.DisplayLayout?.Bands?.Count > 0)
                {
                    var band = ultraGrid1.DisplayLayout.Bands[0];
                    var hiddenKeys = new List<string>();
                    foreach (var col in band.Columns.Cast<UltraGridColumn>())
                    {
                        if (col.Hidden && !col.Key.StartsWith("Paymode", StringComparison.OrdinalIgnoreCase)
                                       && !col.Key.StartsWith("PayMode", StringComparison.OrdinalIgnoreCase)
                                       && !col.Key.Equals("SelectionOrder", StringComparison.OrdinalIgnoreCase))
                        {
                            hiddenKeys.Add(col.Key);
                        }
                    }
                    System.IO.File.WriteAllLines(HiddenColumnsConfigPath, hiddenKeys);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"SaveColumnLayout error: {ex.Message}");
            }
        }

        private void LoadColumnLayout()
        {
            try
            {
                if (System.IO.File.Exists(HiddenColumnsConfigPath) && ultraGrid1.DisplayLayout?.Bands?.Count > 0)
                {
                    var hiddenKeys = new HashSet<string>(System.IO.File.ReadAllLines(HiddenColumnsConfigPath), StringComparer.OrdinalIgnoreCase);
                    var band = ultraGrid1.DisplayLayout.Bands[0];
                    foreach (var col in band.Columns.Cast<UltraGridColumn>())
                    {
                        if (hiddenKeys.Contains(col.Key))
                        {
                            if (!col.Key.Equals("Select", StringComparison.OrdinalIgnoreCase) &&
                                !col.Key.Equals("AdjustedAmount", StringComparison.OrdinalIgnoreCase) &&
                                !col.Key.Equals("Adjusted Amount", StringComparison.OrdinalIgnoreCase))
                            {
                                col.Hidden = true;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"LoadColumnLayout error: {ex.Message}");
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            SaveColumnLayout();
            if (columnChooserForm != null && !columnChooserForm.IsDisposed)
            {
                columnChooserForm.Close();
                columnChooserForm = null;
            }
        }

        private class ColumnItem
        {
            public string ColumnKey { get; set; }
            public string DisplayText { get; set; }
            public ColumnItem(string key, string text) { ColumnKey = key; DisplayText = text; }
            public override string ToString() => DisplayText;
        }
        #endregion

        public void SetVendorInfo(int ledgerId, string vendorName)
        {
            BindVendorInfo(ledgerId, vendorName);
            LoadVendorInvoices();
        }

        private void BindVendorInfo(int ledgerId, string vendorName)
        {
            // Ensure repository is initialized
            if (paymentRepo == null)
                paymentRepo = new VendorPaymentRepository();

            currentVendorLedgerId = ledgerId;
            txtVendorName.Text = vendorName;
            textBox4.Text = ledgerId.ToString();

            // Get and display the total outstanding amount
            try
            {
                decimal outstandingTotal = paymentRepo.GetVendorOutstandingTotal(ledgerId);
                txtOutstanding.Text = outstandingTotal.ToString("N2");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error fetching outstanding total: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                txtOutstanding.Text = "0.00";
            }
        }

        public void SetPaymentAmount(double amount)
        {
            // Set the total payment amount to textBox1
            if (textBox1 != null)
            {
                textBox1.Text = amount.ToString("N2");
                // Trigger the text changed event to update adjusted amounts
                if (decimal.TryParse(textBox1.Text, out decimal paymentAmount))
                {
                    totalPaymentAmount = paymentAmount;
                    UpdateAdjustedAmounts();
                }
            }
        }

        private void ConfigureGrid()
        {
            ultraGrid1.DisplayLayout.Override.AllowUpdate = DefaultableBoolean.True;
            ultraGrid1.DisplayLayout.Override.CellClickAction = CellClickAction.EditAndSelectText;
            if (ultraGrid1.DisplayLayout.Bands.Count == 0) return;
            UltraGridBand band = ultraGrid1.DisplayLayout.Bands[0];
            if (!band.Columns.Exists("Select"))
            {
                band.Columns.Add("Select", "Select");
                band.Columns["Select"].Style = Infragistics.Win.UltraWinGrid.ColumnStyle.CheckBox;
                band.Columns["Select"].Width = 50;
            }
            if (band.Columns.Exists("InvoiceAmount"))
            {
                band.Columns["InvoiceAmount"].Header.Caption = "Invoice Amount";
                band.Columns["InvoiceAmount"].CellActivation = Activation.NoEdit;
            }
            if (!band.Columns.Exists("AdjustedAmount"))
            {
                band.Columns.Add("AdjustedAmount", "Adjusted Amount");
                band.Columns["AdjustedAmount"].DataType = typeof(decimal);
                band.Columns["AdjustedAmount"].CellActivation = Activation.AllowEdit;
                band.Columns["AdjustedAmount"].Format = "##,##0.00";
            }
            if (!band.Columns.Exists("Balance"))
            {
                band.Columns.Add("Balance", "Balance");
                band.Columns["Balance"].DataType = typeof(decimal);
                band.Columns["Balance"].CellActivation = Activation.NoEdit;
                band.Columns["Balance"].Format = "##,##0.00";
            }
            // Event handlers
            ultraGrid1.AfterCellUpdate += UltraGrid1_AfterCellUpdate;
            ultraGrid1.BeforeCellUpdate += UltraGrid1_BeforeCellUpdate;
            ultraGrid1.CellChange += UltraGrid1_CellChange;
        }

        private void UltraGrid1_BeforeCellUpdate(object sender, BeforeCellUpdateEventArgs e)
        {
            if (isAdjusting) return;
            if (e.Cell.Column.Key == "AdjustedAmount")
            {
                if (!decimal.TryParse(e.NewValue?.ToString(), out decimal newAmount))
                {
                    e.Cancel = true;
                    return;
                }

                decimal invoiceAmount = SafeToDecimal(e.Cell.Row.Cells["InvoiceAmount"].Value);
                decimal paidAmount = SafeToDecimal(e.Cell.Row.Cells["PayedAmount"].Value);
                decimal returnedAmount = e.Cell.Row.Cells.Exists("ReturnedAmount") && e.Cell.Row.Cells["ReturnedAmount"].Value != null && e.Cell.Row.Cells["ReturnedAmount"].Value != DBNull.Value
                    ? SafeToDecimal(e.Cell.Row.Cells["ReturnedAmount"].Value)
                    : 0m;
                decimal originalBalance = invoiceAmount - paidAmount - returnedAmount;

                // For payments, handle negative balances (vendor overpaid) differently
                if (originalBalance < 0)
                {
                    // If balance is negative, allow adjustment up to the absolute value
                    decimal maxAdjustment = Math.Abs(originalBalance);
                    if (newAmount > maxAdjustment)
                    {
                        MessageBox.Show($"Adjusted amount cannot be greater than the overpayment amount ({maxAdjustment:N2})!", "Warning",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        e.Cancel = true;
                        return;
                    }
                }
                else
                {
                    // Normal case: positive balance
                    if (newAmount > originalBalance)
                    {
                        MessageBox.Show($"Adjusted amount cannot be greater than the outstanding balance ({originalBalance:N2})!", "Warning",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        e.Cancel = true;
                        return;
                    }
                }

                decimal totalAdjusted = GetTotalAdjustedAmount() - GetCurrentAdjustedAmount(e.Cell.Row);
                if (totalAdjusted + newAmount > totalPaymentAmount)
                {
                    MessageBox.Show("Total adjusted amount cannot exceed payment amount!", "Warning",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    e.Cancel = true;
                }
            }
        }

        private void UltraGrid1_AfterCellUpdate(object sender, CellEventArgs e)
        {
            if (isAdjusting) return;
            if (e.Cell.Column.Key == "Select")
            {
                var row = e.Cell.Row;
                bool isSelected = Convert.ToBoolean(row.Cells["Select"].Value);
                // Remove SelectionOrder logic
                UpdateAdjustedAmounts();
            }
            else if (e.Cell.Column.Key == "AdjustedAmount")
            {
                UpdateBalances();
                UpdateRemainingAmount();
            }
        }

        private void UpdateAdjustedAmounts()
        {
            isAdjusting = true;
            
            // Reset all rows first
            foreach (UltraGridRow row in ultraGrid1.Rows)
            {
                if (row.Cells.Exists("AdjustedAmount"))
                {
                    row.Cells["AdjustedAmount"].Value = 0m;
                }
                UpdateRowBalance(row);
            }

            decimal remainingAmount = totalPaymentAmount;
            // Get selected rows in selection order
            var selectedRows = ultraGrid1.Rows
                .Where(row => row.Cells.Exists("Select") &&
                              row.Cells["Select"].Value != null &&
                              Convert.ToBoolean(row.Cells["Select"].Value))
                .OrderBy(row => row.Index) // Use row.Index for simple top-to-bottom order
                .ToList();

            // Distribute amount to selected rows in order
            foreach (var row in selectedRows)
            {
                if (remainingAmount <= 0) break;
                decimal invoiceAmount = SafeToDecimal(row.Cells["InvoiceAmount"].Value);
                decimal paidAmount = SafeToDecimal(row.Cells["PayedAmount"].Value);
                decimal returnedAmount = row.Cells.Exists("ReturnedAmount") && row.Cells["ReturnedAmount"].Value != null && row.Cells["ReturnedAmount"].Value != DBNull.Value 
                    ? SafeToDecimal(row.Cells["ReturnedAmount"].Value) 
                    : 0m;
                decimal originalBalance = invoiceAmount - paidAmount - returnedAmount;
                decimal adjustedAmount;
                // Handle negative balances (vendor overpaid) for payments
                if (originalBalance < 0)
                {
                    // For negative balance, we can pay back up to the absolute value
                    decimal maxAdjustment = Math.Abs(originalBalance);
                    adjustedAmount = Math.Round(Math.Min(remainingAmount, maxAdjustment), 2, MidpointRounding.AwayFromZero);
                }
                else
                {
                    // Normal case: positive balance
                    adjustedAmount = Math.Round(Math.Min(remainingAmount, originalBalance), 2, MidpointRounding.AwayFromZero);
                }
                remainingAmount = Math.Round(remainingAmount - adjustedAmount, 2, MidpointRounding.AwayFromZero);
                row.Cells["AdjustedAmount"].Value = adjustedAmount;
                UpdateRowBalance(row);
            }
            isAdjusting = false;
            UpdateRemainingAmount();
        }

        private void UpdateBalances()
        {
            foreach (UltraGridRow row in ultraGrid1.Rows)
            {
                UpdateRowBalance(row);
            }
        }

        private void UpdateRowBalance(UltraGridRow row)
        {
            decimal invoiceAmount = SafeToDecimal(row.Cells["InvoiceAmount"].Value);
            decimal paidAmount = SafeToDecimal(row.Cells["PayedAmount"].Value);
            decimal returnedAmount = row.Cells.Exists("ReturnedAmount") && row.Cells["ReturnedAmount"].Value != null && row.Cells["ReturnedAmount"].Value != DBNull.Value 
                ? SafeToDecimal(row.Cells["ReturnedAmount"].Value) 
                : 0m;
            decimal adjustedAmount = SafeToDecimal(row.Cells["AdjustedAmount"].Value);

            // Calculate the new balance: Original outstanding balance - adjusted amount
            // Original outstanding balance = InvoiceAmount - PayedAmount - ReturnedAmount
            decimal originalOutstandingBalance = Math.Round(invoiceAmount - paidAmount - returnedAmount, 2, MidpointRounding.AwayFromZero);
            decimal newBalance = Math.Round(originalOutstandingBalance - adjustedAmount, 2, MidpointRounding.AwayFromZero);

            row.Cells["Balance"].Value = newBalance;
        }

        private decimal GetTotalAdjustedAmount()
        {
            return ultraGrid1.Rows.Sum(row => SafeToDecimal(row.Cells["AdjustedAmount"].Value));
        }

        private decimal GetCurrentAdjustedAmount(UltraGridRow row)
        {
            return SafeToDecimal(row.Cells["AdjustedAmount"].Value);
        }

        private void UpdateRemainingAmount()
        {
            decimal totalAdjusted = GetTotalAdjustedAmount();
            decimal remaining = totalPaymentAmount - totalAdjusted;
            ultraTextEditor1.Text = remaining.ToString("N2");
            RefreshSummaryFooter();
        }

        private DataTable CreateEmptyInvoiceTable()
        {
            var dt = new DataTable();
            dt.Columns.Add("BillNo", typeof(string));
            dt.Columns.Add("InvoiceNo", typeof(string));
            dt.Columns.Add("InvoiceAmount", typeof(decimal));
            dt.Columns.Add("PayedAmount", typeof(decimal)); // Match the stored procedure column name
            dt.Columns.Add("ReturnedAmount", typeof(decimal));
            dt.Columns.Add("Balance", typeof(decimal));
            dt.Columns.Add("Select", typeof(bool));
            dt.Columns.Add("AdjustedAmount", typeof(decimal));
            dt.Columns.Add("BillDate", typeof(DateTime));
            return dt;
        }

        private DataTable NormalizeInvoiceTable(DataTable dt)
        {
            if (dt == null) return CreateEmptyInvoiceTable();

            var newDt = CreateEmptyInvoiceTable();

            foreach (DataRow row in dt.Rows)
            {
                var newRow = newDt.NewRow();
                newRow["BillNo"] = dt.Columns.Contains("BillNo") && row["BillNo"] != DBNull.Value ? row["BillNo"].ToString() :
                                   dt.Columns.Contains("PurchaseNo") && row["PurchaseNo"] != DBNull.Value ? row["PurchaseNo"].ToString() : "0";
                newRow["InvoiceNo"] = dt.Columns.Contains("InvoiceNo") && row["InvoiceNo"] != DBNull.Value && !string.IsNullOrWhiteSpace(row["InvoiceNo"].ToString())
                                      ? row["InvoiceNo"].ToString()
                                      : newRow["BillNo"];

                decimal invoiceAmount = dt.Columns.Contains("InvoiceAmount") && row["InvoiceAmount"] != DBNull.Value ? SafeToDecimal(row["InvoiceAmount"]) :
                                        dt.Columns.Contains("GrandTotal") && row["GrandTotal"] != DBNull.Value ? SafeToDecimal(row["GrandTotal"]) :
                                        dt.Columns.Contains("DocAmt") && row["DocAmt"] != DBNull.Value ? SafeToDecimal(row["DocAmt"]) :
                                        dt.Columns.Contains("TotalAmount") && row["TotalAmount"] != DBNull.Value ? SafeToDecimal(row["TotalAmount"]) : 0m;

                decimal paidAmount = dt.Columns.Contains("PayedAmount") && row["PayedAmount"] != DBNull.Value ? SafeToDecimal(row["PayedAmount"]) :
                                     dt.Columns.Contains("PaidAmount") && row["PaidAmount"] != DBNull.Value ? SafeToDecimal(row["PaidAmount"]) :
                                     dt.Columns.Contains("PaymentAmount") && row["PaymentAmount"] != DBNull.Value ? SafeToDecimal(row["PaymentAmount"]) :
                                     dt.Columns.Contains("ReceivedAmount") && row["ReceivedAmount"] != DBNull.Value ? SafeToDecimal(row["ReceivedAmount"]) : 0m;

                decimal returnedAmount = dt.Columns.Contains("ReturnedAmount") && row["ReturnedAmount"] != DBNull.Value ? SafeToDecimal(row["ReturnedAmount"]) : 0m;

                decimal balance = dt.Columns.Contains("Balance") && row["Balance"] != DBNull.Value ? SafeToDecimal(row["Balance"]) : (invoiceAmount - paidAmount - returnedAmount);

                if (paidAmount == 0m && balance > 0m && balance < invoiceAmount && (invoiceAmount - balance - returnedAmount) > 0m)
                {
                    paidAmount = invoiceAmount - balance - returnedAmount;
                }

                decimal maxPaidAndReturned = paidAmount + returnedAmount;
                if (invoiceAmount > 0m && maxPaidAndReturned > invoiceAmount)
                {
                    if (paidAmount > invoiceAmount)
                    {
                        paidAmount = invoiceAmount;
                        returnedAmount = 0m;
                    }
                    else
                    {
                        returnedAmount = invoiceAmount - paidAmount;
                    }
                }

                balance = invoiceAmount - paidAmount - returnedAmount;
                if (balance < 0m) balance = 0m;

                newRow["InvoiceAmount"] = invoiceAmount;
                newRow["PayedAmount"] = paidAmount;
                newRow["ReturnedAmount"] = returnedAmount;
                newRow["Balance"] = balance;
                newRow["Select"] = false;
                newRow["AdjustedAmount"] = 0m;
                newRow["BillDate"] = dt.Columns.Contains("BillDate") && row["BillDate"] != DBNull.Value ? SafeToDateTime(row["BillDate"]) :
                                     dt.Columns.Contains("Date") && row["Date"] != DBNull.Value ? SafeToDateTime(row["Date"]) :
                                     dt.Columns.Contains("PurchaseDate") && row["PurchaseDate"] != DBNull.Value ? SafeToDateTime(row["PurchaseDate"]) : DateTime.Now;

                newDt.Rows.Add(newRow);
            }

            return newDt;
        }

        private void FrmPayment_Load(object sender, EventArgs e)
        {
            // Bind an empty table with all expected columns so grid style is visible on open
            ultraGrid1.DataSource = CreateEmptyInvoiceTable();
            ConfigureGridColumns();
            dtpPurchaseDate.Value = DateTime.Now;
        }

        private void btnF11_Click(object sender, EventArgs e)
        {
            using (var vendorDialog = new PosBranch_Win.DialogBox.frmVendorDig())
            {
                vendorDialog.Owner = this;
                if (vendorDialog.ShowDialog() == DialogResult.OK)
                {
                    int ledgerId = vendorDialog.SelectedVendorId;
                    string vendorName = vendorDialog.SelectedVendorName;
                    SetVendorInfo(ledgerId, vendorName);
                }
            }
            // After dialog closes, set focus to grid and select first row
            ultraGrid1.Focus();
            if (ultraGrid1.Rows.Count > 0)
            {
                ultraGrid1.Rows[0].Activated = true;
                ultraGrid1.Rows[0].Selected = true;
                ultraGrid1.ActiveRow = ultraGrid1.Rows[0];
            }
        }

        private void UltraPictureBox3_Click(object sender, EventArgs e)
        {
            btnSave_Click(sender, e); // Save logic
        }

        private void UltraPictureBox4_Click(object sender, EventArgs e)
        {
            if (IsCancelStatusSelected())
            {
                CancelLoadedPayment();
                return;
            }

            MessageBox.Show("Please select Cancel status to cancel/reverse a loaded vendor payment.",
                "Payment Status", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void UltraPictureBox1_Click(object sender, EventArgs e)
        {
            ClearForm();
        }

        private void UltraPictureBox2_Click(object sender, EventArgs e)
        {
            CloseFormFromTab();
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            if (isSaving) return;

            try
            {
                if (IsCancelStatusSelected())
                {
                    CancelLoadedPayment();
                    return;
                }

                if (!ValidatePayment())
                {
                    return;
                }

                // Generate a voucher number
                string voucherNo = GenerateVoucherNumber();
                int paymentMethodId = CmboPayment.Value != null ? Convert.ToInt32(CmboPayment.Value) : 1;
                DateTime voucherDate = Convert.ToDateTime(dtpPurchaseDate.Value).Date;
                int vendorLedgerId = currentVendorLedgerId > 0 ? currentVendorLedgerId : Convert.ToInt32(textBox4.Text);

                int companyId = GetCompanyId();
                int branchId = GetBranchId();
                int userId = GetUserId();

                // Create payment master
                var master = new VendorPaymentMaster
                {
                    CompanyId = companyId,
                    VendorLedgerId = vendorLedgerId,
                    VendorName = txtVendorName.Text,
                    PaymentMethod = CmboPayment.Text,
                    PaymentMethodLedgerId = paymentMethodId,
                    SalesPerson = textBox2.Text,
                    TotalPaymentAmount = totalPaymentAmount,
                    OutstandingAmount = Convert.ToDecimal(ultraTextEditor1.Text),
                    PaymentDate = voucherDate,
                    VoucherNo = voucherNo,
                    Remarks = richTextBox2.Text,
                    BranchId = branchId,
                    CreatedBy = userId
                };

                // Create payment details
                var details = new List<VendorPaymentDetails>();
                foreach (UltraGridRow row in ultraGrid1.Rows)
                {
                    bool isSelected = row.Cells.Exists("Select") && row.Cells["Select"].Value != null && Convert.ToBoolean(row.Cells["Select"].Value);
                    decimal adjustedAmt = row.Cells.Exists("AdjustedAmount") ? SafeToDecimal(row.Cells["AdjustedAmount"].Value) : 0m;

                    if (isSelected && adjustedAmt > 0)
                    {
                        var detail = new VendorPaymentDetails
                        {
                            BillNo = row.Cells.Exists("BillNo") ? (row.Cells["BillNo"].Value?.ToString() ?? "0") : "0",
                            InvoiceAmount = row.Cells.Exists("InvoiceAmount") ? SafeToDecimal(row.Cells["InvoiceAmount"].Value) : 0m,
                            AdjustedAmount = adjustedAmt,
                            Balance = row.Cells.Exists("Balance") ? SafeToDecimal(row.Cells["Balance"].Value) : 0m,
                            BillDate = row.Cells.Exists("BillDate") && row.Cells["BillDate"].Value != null && row.Cells["BillDate"].Value != DBNull.Value
                                ? SafeToDateTime(row.Cells["BillDate"].Value)
                                : Convert.ToDateTime(dtpPurchaseDate.Value),
                            CreatedBy = userId
                        };
                        details.Add(detail);
                    }
                }

                if (details.Count == 0)
                {
                    MessageBox.Show("Please select at least one invoice and adjust the amount.",
                        "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // Confirmation dialog before saving to prevent accidental/duplicate entry
                DialogResult dialogResult = MessageBox.Show("Do you want to save?", "Confirm Save", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (dialogResult != DialogResult.Yes)
                {
                    return;
                }

                isSaving = true;

                // Create voucher entries
                var vouchers = new List<VoucherEntry>();

                // Debit entry (Vendor account)
                vouchers.Add(new VoucherEntry
                {
                    VoucherNo = voucherNo,
                    LedgerId = vendorLedgerId,
                    LedgerName = txtVendorName.Text,
                    DebitAmount = totalPaymentAmount,
                    CreditAmount = 0,
                    VoucherDate = voucherDate,
                    Narration = $"Payment to {txtVendorName.Text}",
                    BranchId = branchId,
                    CreatedBy = userId
                });

                // Credit entry (Cash/Bank account)
                vouchers.Add(new VoucherEntry
                {
                    VoucherNo = voucherNo,
                    LedgerId = paymentMethodId,
                    LedgerName = CmboPayment.Text,
                    DebitAmount = 0,
                    CreditAmount = totalPaymentAmount,
                    VoucherDate = voucherDate,
                    Narration = $"Payment to {txtVendorName.Text}",
                    BranchId = branchId,
                    CreatedBy = userId
                });

                // Save to database using stored procedures
                int paymentMasterId = paymentRepo.SaveVendorPayment(master, details, vouchers);

                MessageBox.Show("Payment saved successfully!", "Success",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                ClearForm();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error saving payment: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                isSaving = false;
            }
        }

        private string GenerateVoucherNumber()
        {
            // Generate a unique voucher number
            return $"PAY{DateTime.Now:yyyyMMddHHmmss}";
        }

        private bool ValidatePayment()
        {
            if (radioBtnAllDocument != null && radioBtnAllDocument.Checked)
            {
                MessageBox.Show("Please switch to Outstanding mode to select invoices and process payments.", "Validation Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            if (string.IsNullOrEmpty(textBox4.Text))
            {
                MessageBox.Show("Please select a vendor", "Validation Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            if (string.IsNullOrEmpty(CmboPayment.Text))
            {
                MessageBox.Show("Please select payment method", "Validation Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            if (totalPaymentAmount <= 0)
            {
                MessageBox.Show("Please enter payment amount", "Validation Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            // Validate cash-in-hand balance when paying via Cash
            int paymentMethodId = CmboPayment.Value != null ? Convert.ToInt32(CmboPayment.Value) : 0;
            string paymentMethodName = (CmboPayment.Text ?? "").Trim();
            if (paymentRepo.IsCashPaymentMethod(paymentMethodId, paymentMethodName))
            {
                double availableCash = paymentRepo.GetAvailableCashBalance(GetBranchId());
                if ((double)totalPaymentAmount > availableCash)
                {
                    double shortfall = (double)totalPaymentAmount - availableCash;
                    MessageBox.Show(
                        $"Insufficient CASH-IN-HAND balance!\n\n" +
                        $"Current Cash-In-Hand Balance: {availableCash:N2}\n" +
                        $"Payment Amount: {totalPaymentAmount:N2}\n" +
                        $"Shortfall: {shortfall:N2}\n\n" +
                        "Transaction cannot be completed with Cash because drawer cash cannot be negative.\n" +
                        "Please record a Receipt first, or choose a Bank / Transfer payment method.",
                        "Insufficient Cash Balance",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    return false;
                }
            }

            var selectedRows = ultraGrid1.Rows.Where(row =>
                row.Cells.Exists("Select") && row.Cells["Select"].Value != null && Convert.ToBoolean(row.Cells["Select"].Value)).ToList();
            if (!selectedRows.Any())
            {
                MessageBox.Show("Please select at least one invoice", "Validation Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            // Check if total adjusted amount matches total payment amount
            decimal totalAdjusted = GetTotalAdjustedAmount();
            if (Math.Abs(totalAdjusted - totalPaymentAmount) > 0.01m)
            {
                MessageBox.Show($"The total adjusted amount ({totalAdjusted:N2}) does not match " +
                    $"the total payment amount ({totalPaymentAmount:N2}).", "Validation Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            return true;
        }

        private void ClearForm()
        {
            isAdjusting = true;
            try
            {
                txtVendorName.Text = "";
                textBox4.Text = "";
                txtPurchaseNo.Text = "";
                ultraTextEditor4.Text = "";
                currentVendorLedgerId = 0;
                currentPaymentMasterId = 0;
                // Restore the user's preferred payment method (defaults to Cash on first load)
                if (_userSelectedPayModeId != null)
                    CmboPayment.Value = _userSelectedPayModeId;
                else
                    CmboPayment.SelectedIndex = -1;
                textBox1.Text = "0";
                textBox2.Text = "";
                ultraTextEditor2.Value = PaymentStatusActive;
                richTextBox2.Text = "";
                dtpPurchaseDate.Value = DateTime.Now;
                rdbtnoutstanding.Checked = true;
                totalPaymentAmount = 0;
                ultraGrid1.DataSource = CreateEmptyInvoiceTable();
                ConfigureGridColumns();
                ultraTextEditor1.Text = "0.00";
                ultraTextEditor3.Text = string.Empty;    // clear cancelled GRN display
                txtOutstanding.Text = "0.00";
                // Re-initialize the repository to ensure connection string is set
                paymentRepo = new VendorPaymentRepository();
                UpdateSummaryFooter();
                RefreshSummaryFooter();
            }
            finally
            {
                isAdjusting = false;
            }
        }

        private bool IsCancelStatusSelected()
        {
            string status = Convert.ToString(ultraTextEditor2.Value ?? ultraTextEditor2.Text);
            return string.Equals(status, PaymentStatusCancel, StringComparison.OrdinalIgnoreCase);
        }

        private void CancelLoadedPayment()
        {
            try
            {
                if (currentPaymentMasterId <= 0)
                {
                    MessageBox.Show("Please load an existing vendor payment before selecting Cancel.",
                        "Payment Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    ultraTextEditor2.Value = PaymentStatusActive;
                    return;
                }

                string voucherText = string.IsNullOrWhiteSpace(txtPurchaseNo.Text) ? currentPaymentMasterId.ToString() : txtPurchaseNo.Text.Trim();
                DialogResult confirm = MessageBox.Show(
                    "Do you want to cancel/reverse vendor payment voucher " + voucherText + "?"
                    + Environment.NewLine + Environment.NewLine
                    + "All active bill allocations in this payment voucher will be reversed and the payment will be preserved as cancelled.",
                    "Cancel Vendor Payment",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (confirm != DialogResult.Yes)
                {
                    ultraTextEditor2.Value = PaymentStatusActive;
                    return;
                }

                VendorPaymentRepository.PurchasePaymentCancellationSummary cancelled =
                    paymentRepo.CancelVendorPayment(
                        currentPaymentMasterId,
                        currentBranchId,
                        currentUserId,
                        "Cancelled from Payment screen");

                MessageBox.Show(
                    "Vendor payment cancelled successfully."
                    + Environment.NewLine + "Cancelled voucher(s): " + cancelled.PaymentVoucherCount
                    + Environment.NewLine + "Reversed amount: " + cancelled.PaymentAmount.ToString("N2"),
                    "Payment Cancelled",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                ClearForm();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error cancelling payment: " + ex.Message,
                    "Payment Cancellation Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnViewPayment_Click(object sender, EventArgs e)
        {
            try
            {
                // Get the selected row from the grid - using ActiveRow instead of checking Selected property
                UltraGridRow selectedRow = ultraGrid1.ActiveRow;

                if (selectedRow == null)
                {
                    MessageBox.Show("Please select a bill to view payment history.", "Selection Required",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                // Get the BillNo from the selected row
                if (!selectedRow.Cells.Exists("BillNo") || selectedRow.Cells["BillNo"].Value == null)
                {
                    MessageBox.Show("Selected row does not contain a valid Bill Number.", "Invalid Selection",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                string billNo = selectedRow.Cells["BillNo"].Value.ToString();

                decimal originalBillAmount = 0m;
                if (selectedRow.Cells.Exists("InvoiceAmount") && selectedRow.Cells["InvoiceAmount"].Value != null)
                {
                    decimal.TryParse(selectedRow.Cells["InvoiceAmount"].Value.ToString(), out originalBillAmount);
                }

                // Open the payment history form using our FrmViewPayment class
                FrmViewPayment paymentHistoryForm = new FrmViewPayment(currentVendorLedgerId, billNo, originalBillAmount);
                paymentHistoryForm.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error viewing payment history: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnPurch_Click(object sender, EventArgs e)
        {
            try
            {
                // Get the selected row from the payment grid
                if (ultraGrid1.ActiveRow == null)
                {
                    MessageBox.Show("Please select a bill from the list first.", "No Bill Selected",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // Get the bill number from the selected row
                var billNoValue = ultraGrid1.ActiveRow.Cells["BillNo"].Value;
                if (billNoValue == null || billNoValue == DBNull.Value)
                {
                    MessageBox.Show("Invalid bill number in selected row.", "Invalid Data",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                string billNo = billNoValue.ToString();

                // Create and show the purchase form directly
                var purchaseForm = new PosBranch_Win.Transaction.FrmPurchase();

                // Open the purchase form in a new tab first
                OpenPurchaseInTab(purchaseForm, $"Purchase - Bill #{billNo}");

                // Wait a moment for the form to be fully embedded, then load the data
                System.Threading.Tasks.Task.Delay(100).ContinueWith(_ => {
                    this.Invoke(new Action(() => {
                        LoadPurchaseIntoSalesForm(purchaseForm, billNo);
                    }));
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error opening purchase: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }


        private void OpenPurchaseInTab(PosBranch_Win.Transaction.FrmPurchase purchaseForm, string tabName)
        {
            try
            {
                // Find the Home form (parent form with tab control)
                var homeForm = Application.OpenForms.OfType<Home>().FirstOrDefault();
                if (homeForm != null)
                {
                    // Use reflection to call the improved OpenFormInTab method
                    var openFormInTabMethod = homeForm.GetType().GetMethod("OpenFormInTab",
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

                    if (openFormInTabMethod != null)
                    {
                        // Call the improved OpenFormInTab method
                        openFormInTabMethod.Invoke(homeForm, new object[] { purchaseForm, tabName });
                        return;
                    }
                }

                // Fallback: show as regular form
                purchaseForm.Show();
                purchaseForm.BringToFront();
            }
            catch (Exception ex)
            {
                // Fallback: show as regular form
                purchaseForm.Show();
                purchaseForm.BringToFront();
                System.Diagnostics.Debug.WriteLine($"Error opening in tab, showing as regular form: {ex.Message}");
            }
        }

        private void LoadPurchaseIntoSalesForm(PosBranch_Win.Transaction.FrmPurchase purchaseForm, string billNo)
        {
            try
            {
                System.Diagnostics.Debug.WriteLine($"=== LOADING PURCHASE DATA FOR BILL #{billNo} ===");

                // Convert billNo to integer for the purchase number
                if (!int.TryParse(billNo, out int purchaseNo))
                {
                    MessageBox.Show("Invalid purchase number format: " + billNo, "Invalid Data",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                System.Diagnostics.Debug.WriteLine($"Purchase Number: {purchaseNo}");

                // Get the Pid from PurchaseNo
                int purchaseId = GetPidFromPurchaseNo(purchaseNo);
                if (purchaseId <= 0)
                {
                    MessageBox.Show($"Could not find purchase with number: {purchaseNo}", "Purchase Not Found",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                System.Diagnostics.Debug.WriteLine($"Purchase ID: {purchaseId}");

                // Load the purchase data using the LoadPurchaseData method
                purchaseForm.LoadPurchaseData(purchaseId);

                System.Diagnostics.Debug.WriteLine("=== PURCHASE DATA LOADING COMPLETE ===");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading purchase data: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Stack trace: {ex.StackTrace}");
                MessageBox.Show("Error loading purchase data: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private int GetPidFromPurchaseNo(int purchaseNo)
        {
            try
            {
                // Get connection string from the payment repository
                var paymentRepo = new Repository.Accounts.VendorPaymentRepository();
                using (var connection = new System.Data.SqlClient.SqlConnection(paymentRepo.DataConnection.ConnectionString))
                {
                    connection.Open();
                    using (var cmd = new System.Data.SqlClient.SqlCommand("SELECT Pid FROM PMaster WHERE PurchaseNo = @PurchaseNo AND BranchId = @BranchId", connection))
                    {
                        cmd.Parameters.AddWithValue("@PurchaseNo", purchaseNo);
                        cmd.Parameters.AddWithValue("@BranchId", currentBranchId); // Use the current branch ID

                        object result = cmd.ExecuteScalar();
                        if (result != null && result != DBNull.Value)
                        {
                            return Convert.ToInt32(result);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error getting Pid from PurchaseNo: {ex.Message}");
            }
            return 0;
        }

        private void UltraGrid1_CellChange(object sender, CellEventArgs e)
        {
            if (e.Cell.Column.Key == "Select")
            {
                ultraGrid1.UpdateData(); // Commit the cell value
                UpdateAdjustedAmounts();
            }
        }

        private void DistributeAdjustedAmounts()
        {
            decimal remaining = totalPaymentAmount;
            foreach (UltraGridRow row in ultraGrid1.Rows)
            {
                bool isSelected = false;
                if (row.Cells.Exists("Select") && row.Cells["Select"].Value != null)
                    isSelected = Convert.ToBoolean(row.Cells["Select"].Value);

                decimal invoiceAmount = row.Cells.Exists("InvoiceAmount") && row.Cells["InvoiceAmount"].Value != null ? SafeToDecimal(row.Cells["InvoiceAmount"].Value) : 0m;
                decimal paidAmount = row.Cells.Exists("PayedAmount") && row.Cells["PayedAmount"].Value != null ? SafeToDecimal(row.Cells["PayedAmount"].Value) : 0m;
                decimal returnedAmount = row.Cells.Exists("ReturnedAmount") && row.Cells["ReturnedAmount"].Value != null && row.Cells["ReturnedAmount"].Value != DBNull.Value 
                    ? SafeToDecimal(row.Cells["ReturnedAmount"].Value) 
                    : 0m;
                decimal originalBalance = invoiceAmount - paidAmount - returnedAmount;

                if (isSelected && remaining > 0)
                {
                    // For payments, handle negative balances (vendor overpaid) differently
                    if (originalBalance < 0)
                    {
                        // If balance is negative, allow adjustment up to the absolute value
                        decimal maxAdjustment = Math.Abs(originalBalance);
                        decimal adjusted = Math.Round(Math.Min(remaining, maxAdjustment), 2, MidpointRounding.AwayFromZero);
                        row.Cells["AdjustedAmount"].Value = adjusted;
                        remaining = Math.Round(remaining - adjusted, 2, MidpointRounding.AwayFromZero);
                    }
                    else
                    {
                        // Normal case: positive balance
                        decimal adjusted = Math.Round(Math.Min(originalBalance, remaining), 2, MidpointRounding.AwayFromZero);
                        row.Cells["AdjustedAmount"].Value = adjusted;
                        remaining = Math.Round(remaining - adjusted, 2, MidpointRounding.AwayFromZero);
                    }
                }
                else
                {
                    row.Cells["AdjustedAmount"].Value = 0m;
                }
                UpdateRowBalance(row);
            }
            UpdateRemainingAmount();
        }

        // KeyDown handler to open vendor dialog on F11
        private void FrmPayment_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.F8)
            {
                // Save
                btnSave_Click(sender, e);
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.F1)
            {
                // Clear
                ClearForm();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.F4)
            {
                // Close
                CloseFormFromTab();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.F11)
            {
                // Open vendor dialog (same as btnF11_Click)
                btnF11_Click(sender, e);
                e.Handled = true;
            }
        }

        private void LoadPayment(long voucherId, int? paymentMasterId = null)
        {
            try
            {
                using (DataSet ds = paymentMasterId.HasValue
                    ? paymentRepo.GetPaymentDataByMasterId(paymentMasterId.Value, currentCompanyId, currentBranchId)
                    : paymentRepo.GetPaymentDataByVoucherId(voucherId, currentBranchId))
                {
                    if (ds == null || ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
                    {
                        if (paymentMasterId.HasValue)
                            MessageBox.Show(this, "This payment is no longer available in the current branch.", "Vendor Payment",
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }

                    isAdjusting = true;
                    DataRow master = ds.Tables[0].Rows[0];

                    currentPaymentMasterId = master.Table.Columns.Contains("Id") && master["Id"] != DBNull.Value
                        ? Convert.ToInt32(master["Id"])
                        : 0;
                    txtPurchaseNo.Text = master["VoucherId"].ToString();
                    currentVendorLedgerId = Convert.ToInt32(master["VendorLedgerId"]);
                    textBox4.Text = currentVendorLedgerId.ToString();
                    ultraTextEditor2.Value = PaymentStatusActive;
                
                    // Get vendor name from the 3rd table if available (Vendor Info / Balance)
                    if (ds.Tables.Count > 2 && ds.Tables[2].Rows.Count > 0)
                    {
                        txtVendorName.Text = ds.Tables[2].Rows[0]["LedgerName"]?.ToString() ?? "";
                        txtOutstanding.Text = ds.Tables[2].Rows[0][1]?.ToString() ?? "0.00";
                    }
                    else
                    {
                        // Fallback to searching vendor name
                        var vendorList = ObjDrop.VendorDDL().List;
                        var vendor = vendorList.FirstOrDefault(v => v.LedgerID == currentVendorLedgerId);
                        if (vendor != null) txtVendorName.Text = vendor.LedgerName;
                    }

                    textBox1.Text = master["PaymentAmount"]?.ToString() ?? "0.00";
                    totalPaymentAmount = SafeToDecimal(master["PaymentAmount"]);
                
                    if (master["PaymentMethodLedgerId"] != DBNull.Value)
                        CmboPayment.Value = master["PaymentMethodLedgerId"];
                
                    if (master["VoucherDate"] != DBNull.Value)
                        dtpPurchaseDate.Value = Convert.ToDateTime(master["VoucherDate"]);

                    textBox2.Text = "";
                    richTextBox2.Text = master["Narration"]?.ToString() ?? "";

                    // Populate Grid
                    DataTable dtGrid = CreateEmptyInvoiceTable();
                    if (ds.Tables.Count > 1)
                    {
                        foreach (DataRow dr in ds.Tables[1].Rows)
                        {
                            DataRow newRow = dtGrid.NewRow();
                            newRow["BillNo"] = dr["BillNo"]?.ToString();
                            newRow["InvoiceNo"] = dr.Table.Columns.Contains("InvoiceNo") ? dr["InvoiceNo"]?.ToString() : dr["BillNo"]?.ToString();
                            newRow["InvoiceAmount"] = SafeToDecimal(dr["BillAmount"]);
                            newRow["PayedAmount"] = SafeToDecimal(dr["PayedAmount"]);
                            newRow["ReturnedAmount"] = dr.Table.Columns.Contains("ReturnedAmount") && dr["ReturnedAmount"] != DBNull.Value ? SafeToDecimal(dr["ReturnedAmount"]) : 0m;
                            newRow["Balance"] = SafeToDecimal(dr["BalanceAmount"]);
                            newRow["Select"] = true;
                            newRow["AdjustedAmount"] = SafeToDecimal(dr["PaymentAmount"]);
                            newRow["BillDate"] = dr.Table.Columns.Contains("BillDate") && dr["BillDate"] != DBNull.Value ? SafeToDateTime(dr["BillDate"]) : DateTime.Now;
                            dtGrid.Rows.Add(newRow);
                        }
                    }
                    ultraGrid1.DataSource = dtGrid;
                    ConfigureGridColumns();
                    if (!paymentMasterId.HasValue)
                        UpdateBalances();
                    UpdateRemainingAmount();
                    RefreshSummaryFooter();

                    isAdjusting = false;
                }
            }
            catch (Exception ex)
            {
                isAdjusting = false;
                MessageBox.Show("Error loading payment: " + ex.Message);
            }
        }

        // Helper to close the form, including from tab control if needed
        private void CloseFormFromTab()
        {
            SaveColumnLayout();
            if (columnChooserForm != null && !columnChooserForm.IsDisposed)
            {
                columnChooserForm.Close();
                columnChooserForm = null;
            }
            // Try to close the parent tab if inside a TabControl, else close the form
            if (this.Parent is TabPage tabPage && tabPage.Parent is TabControl tabControl)
            {
                tabControl.TabPages.Remove(tabPage);
            }
            this.Close();
        }
    }
}
