using Infragistics.Win;
using Infragistics.Win.Misc;
using Infragistics.Win.UltraWinEditors;
using Infragistics.Win.UltraWinGrid;
using ModelClass;
using ModelClass.TransactionModels;
using PosBranch_Win.DialogBox;
using Repository;
using Repository.TransactionRepository;
using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace PosBranch_Win.Transaction
{
    public partial class FrmSalesQuotation : Form
    {
        private readonly SalesQuotationRepository _repo = new SalesQuotationRepository();
        private readonly Dropdowns _dropdowns = new Dropdowns();

        private int _currentQuotationId = 0;
        public int CurrentQuotationId => _currentQuotationId;
        private int _currentQuotationSeq = 0;
        private int _selectedCustomerId = 0;
        private string _currentStatus = "Open";
        private long? _convertedBillNo = null;
        private bool _isSuppressingCellEvent = false;
        private bool _isLoadingData = false;

        private List<CustomerDDl> _customers = new List<CustomerDDl>();
        private List<SalesPersonDDl> _salesPersons = new List<SalesPersonDDl>();
        private DataTable _dtItems;
        private object _cashIcon;
        private object _creditIcon;

        private static readonly Color SkyBack = Color.FromArgb(169, 214, 240);
        private static readonly Color BarBack = Color.FromArgb(150, 202, 234);
        private static readonly Color BtnBlue = Color.FromArgb(18, 98, 175);

        private readonly Dictionary<string, Label> _summaryLabels = new Dictionary<string, Label>();
        private readonly string[] _summaryTypes = new[] { "Sum", "Min", "Max", "Average", "Count", "None" };
        private readonly Dictionary<string, string> _columnAggregations = new Dictionary<string, string>
        {
            { "Qty", "Sum" },
            { "DiscAmt", "Sum" },
            { "TaxAmt", "Sum" },
            { "LineTotal", "Sum" }
        };

        public FrmSalesQuotation()
        {
            InitializeComponent();
            WireUiEvents();
            LoadLookupCaches();
            InitItemsTable();
            ResetForm();
        }

        public FrmSalesQuotation(int quotationId) : this()
        {
            if (quotationId > 0)
                LoadQuotation(quotationId);
        }

        private void WireUiEvents()
        {
            _cmbTaxType.Items.Clear();
            _cmbTaxType.Items.Add("Incl");
            _cmbTaxType.Items.Add("Excl");
            _cmbTaxType.Items.Add("None");
            _cmbTaxType.SelectedIndex = 0;

            _cmbPriceLevel.Items.Clear();
            _cmbPriceLevel.Items.Add("RetailPrice");
            _cmbPriceLevel.Items.Add("WholeSalePrice");
            _cmbPriceLevel.Items.Add("MRP");
            _cmbPriceLevel.Items.Add("CreditPrice");
            _cmbPriceLevel.SelectedIndex = 0;

            _cmbPaymode.Items.Clear();
            try
            {
                var paymodes = _dropdowns.GetPaymode()?.List?.ToList();
                if (paymodes != null && paymodes.Count > 0)
                {
                    foreach (var pm in paymodes)
                        if (!string.IsNullOrWhiteSpace(pm.PayModeName))
                            _cmbPaymode.Items.Add(pm.PayModeName);
                }
            }
            catch { }
            if (_cmbPaymode.Items.Count == 0)
            {
                _cmbPaymode.Items.Add("CASH");
                _cmbPaymode.Items.Add("CREDIT");
            }
            _cmbPaymode.SelectedIndex = 0;
            LoadPaymodeIcons();
            _cmbPaymode.ValueChanged += (s, e) => { UpdatePaymodeIcon(); FocusBarcode(); };
            _pbxPaymode.Cursor = Cursors.Hand;
            _pbxPaymode.Click += (s, e) =>
            {
                string cur = Convert.ToString(_cmbPaymode.Value ?? _cmbPaymode.Text) ?? "CASH";
                string next = cur.IndexOf("CREDIT", StringComparison.OrdinalIgnoreCase) >= 0 ? "CASH" : "CREDIT";
                _cmbPaymode.Text = next;
                UpdatePaymodeIcon();
                FocusBarcode();
            };

            _txtCustomer.TextChanged += (s, e) => { if (!_isLoadingData && _selectedCustomerId > 0) _selectedCustomerId = 0; };
            _btnCustomerF11.Click += (s, e) => OpenCustomerPickerDialog();
            _btnSalesmanF6.Click += (s, e) => OpenSalesPersonPickerDialog();
            _btnSearchQuote.Click += (s, e) => OpenQuotationList();
            _cmbTaxType.ValueChanged += (s, e) => { RecalculateAllRows(); FocusBarcode(); };
            _cmbPriceLevel.ValueChanged += (s, e) => FocusBarcode();

            _txtBarcodeSearch.KeyDown += TxtBarcodeSearch_KeyDown;
            _btnItemLookup.Click += (s, e) => OpenItemSearchDialog("");
            _btnRemoveRow.Click += (s, e) => RemoveSelectedRow();

            _txtBillDiscPer.TextChanged += (s, e) => { if (!_isLoadingData) RecalculateGrandTotals(true); };
            _txtBillDiscAmt.TextChanged += (s, e) => { if (!_isLoadingData) RecalculateGrandTotals(false); };
            _txtRoundOff.TextChanged += (s, e) => { if (!_isLoadingData) RecalculateGrandTotals(false); };

            _btnPrintPdf.Click += (s, e) => ExportQuotationPdf();
            _btnConvertToInvoice.Click += (s, e) => ConvertToSalesInvoice();
            _btnCancelQuote.Click += (s, e) => CancelQuotation();

            StyleGrid(_grid);
            _grid.AfterCellUpdate += Grid_AfterCellUpdate;
            _grid.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Delete) RemoveSelectedRow();
            };
            InitializeSummaryFooterPanel();

            Action layoutHeader = () =>
            {
                int w = headerPanel.ClientSize.Width;
                if (w < 400) return;
                _lblStatusBadge.Location = new Point(w - _lblStatusBadge.Width - 12, 23);
            };

            Action layoutBottom = () =>
            {
                int w = bottomPanel.ClientSize.Width;
                if (w < 400) return;
                int rightX = w - netBox.Width - 12;
                netBox.Location = new Point(rightX, 36);
                _txtRoundOff.Location = new Point(rightX + 68, 7);
                _txtRoundOff.Width = netBox.Width - 68;
                lblRoundOff.Location = new Point(rightX - 4, 10);

                int midX = rightX - 106;
                _txtSubTotal.Location = new Point(midX, 7);
                lblSubTotal.Location = new Point(midX - 84, 10);
                _txtTaxTotal.Location = new Point(midX, 35);
                lblTaxAmt.Location = new Point(midX - 84, 38);
                _txtBillDiscPer.Location = new Point(midX, 63);
                _txtBillDiscAmt.Location = new Point(midX + 39, 63);
                lblDisc.Location = new Point(midX - 84, 66);
            };

            headerPanel.SizeChanged += (s, e) => layoutHeader();
            itemBar.SizeChanged += (s, e) => { if (itemBar.ClientSize.Width >= 400) _lblItemSummary.Location = new Point(itemBar.ClientSize.Width - _lblItemSummary.Width - 12, 10); };
            bottomPanel.SizeChanged += (s, e) => layoutBottom();
            Load += (s, e) => { layoutHeader(); layoutBottom(); if (itemBar.ClientSize.Width >= 400) _lblItemSummary.Location = new Point(itemBar.ClientSize.Width - _lblItemSummary.Width - 12, 10); FocusBarcode(); };
            Activated += (s, e) => FocusBarcode();
        }

        private void FocusBarcode()
        {
            if (_txtBarcodeSearch == null || IsDisposed) return;
            if (IsHandleCreated)
                BeginInvoke((Action)(() => { if (!_txtBarcodeSearch.IsDisposed) _txtBarcodeSearch.Focus(); }));
            else
                _txtBarcodeSearch.Focus();
        }

        private static UltraLabel MakeUltraLabel(string text, int x, int y, int width)
        {
            var lbl = new UltraLabel
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(width, 18),
                UseAppStyling = false,
                UseOsThemes = DefaultableBoolean.False
            };
            lbl.Appearance.ForeColor = Color.FromArgb(15, 40, 70);
            lbl.Appearance.FontData.Bold = DefaultableBoolean.True;
            lbl.Appearance.FontData.SizeInPoints = 9F;
            return lbl;
        }

        private static UltraTextEditor MakeUltraText(int x, int y, int width, bool readOnly)
        {
            var txt = new UltraTextEditor
            {
                Location = new Point(x, y),
                Size = new Size(width, 25),
                ReadOnly = readOnly,
                UseAppStyling = false,
                UseOsThemes = DefaultableBoolean.False
            };
            txt.Appearance.BackColor = readOnly ? Color.FromArgb(245, 249, 253) : Color.White;
            txt.Appearance.ForeColor = Color.FromArgb(15, 25, 40);
            txt.Appearance.BorderColor = Color.FromArgb(120, 165, 210);
            txt.Appearance.FontData.SizeInPoints = 9.5F;
            return txt;
        }

        private static UltraTextEditor MakeUltraNumeric(int x, int y, int width, bool readOnly)
        {
            var txt = MakeUltraText(x, y, width, readOnly);
            txt.Text = "0.00";
            txt.Appearance.TextHAlign = HAlign.Right;
            txt.Appearance.FontData.Bold = DefaultableBoolean.True;
            return txt;
        }

        private static UltraDateTimeEditor MakeUltraDate(int x, int y, int width)
        {
            var dt = new UltraDateTimeEditor
            {
                Location = new Point(x, y),
                Size = new Size(width, 25),
                FormatString = "dd-MM-yyyy",
                UseAppStyling = false,
                UseOsThemes = DefaultableBoolean.False
            };
            dt.Appearance.BackColor = Color.White;
            dt.Appearance.BorderColor = Color.FromArgb(120, 165, 210);
            return dt;
        }

        private static UltraComboEditor MakeUltraCombo(int x, int y, int width)
        {
            var cmb = new UltraComboEditor
            {
                Location = new Point(x, y),
                Size = new Size(width, 25),
                DropDownStyle = DropDownStyle.DropDownList,
                UseAppStyling = false,
                UseOsThemes = DefaultableBoolean.False
            };
            cmb.Appearance.BackColor = Color.White;
            cmb.Appearance.BorderColor = Color.FromArgb(120, 165, 210);
            return cmb;
        }

        private static UltraButton MakeActionButton(string text, int x, int y, int w, int h, Color backColor)
        {
            var btn = new UltraButton
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(w, h),
                UseAppStyling = false,
                UseOsThemes = DefaultableBoolean.False,
                ButtonStyle = UIElementButtonStyle.Flat,
                Cursor = Cursors.Hand
            };
            btn.Appearance.BackColor = backColor;
            btn.Appearance.ForeColor = Color.White;
            btn.Appearance.BorderColor = ControlPaint.Dark(backColor, 0.15f);
            btn.Appearance.FontData.Bold = DefaultableBoolean.True;
            btn.Appearance.FontData.SizeInPoints = 9F;
            btn.HotTrackAppearance.BackColor = ControlPaint.Light(backColor, 0.12f);
            btn.HotTrackAppearance.ForeColor = Color.White;
            return btn;
        }

        private static void StyleGrid(UltraGrid grid)
        {
            grid.DisplayLayout.Appearance.BackColor = Color.White;
            grid.DisplayLayout.GroupByBox.Hidden = true;
            grid.DisplayLayout.AutoFitStyle = AutoFitStyle.ResizeAllColumns;
            var ov = grid.DisplayLayout.Override;
            ov.HeaderStyle = HeaderStyle.Standard;
            ov.AllowAddNew = AllowAddNew.No;
            ov.AllowDelete = DefaultableBoolean.False;
            ov.AllowUpdate = DefaultableBoolean.True;
            ov.CellClickAction = CellClickAction.EditAndSelectText;
            ov.RowSelectors = DefaultableBoolean.True;
            ov.RowSelectorWidth = 40;
            ov.RowSelectorNumberStyle = RowSelectorNumberStyle.VisibleIndex;
            ov.RowSelectorAppearance.TextHAlign = HAlign.Center;
            ov.MinRowHeight = 24;
            ov.DefaultRowHeight = 24;
            ov.RowAlternateAppearance.BackColor = Color.FromArgb(246, 250, 255);
            ov.HeaderAppearance.BackColor = Color.FromArgb(20, 95, 175);
            ov.HeaderAppearance.ForeColor = Color.White;
            ov.HeaderAppearance.ThemedElementAlpha = Alpha.Transparent;
        }

        private void LoadPaymodeIcons()
        {
            try
            {
                var res = new System.ComponentModel.ComponentResourceManager(typeof(frmSalesInvoice));
                _cashIcon = res.GetObject("ultraPictureBox5.Image");
                _creditIcon = res.GetObject("ultraPictureBox6.Image");
                UpdatePaymodeIcon();
            }
            catch { }
        }

        private void UpdatePaymodeIcon()
        {
            if (_pbxPaymode == null) return;
            string cur = Convert.ToString(_cmbPaymode.Value ?? _cmbPaymode.Text) ?? "CASH";
            bool isCredit = cur.IndexOf("CREDIT", StringComparison.OrdinalIgnoreCase) >= 0;
            _pbxPaymode.Image = isCredit ? (_creditIcon ?? _cashIcon) : (_cashIcon ?? _creditIcon);
        }

        private void LoadLookupCaches()
        {
            try
            {
                _customers = _dropdowns.CustomerDDl()?.List?.ToList() ?? new List<CustomerDDl>();
                _salesPersons = _dropdowns.GetSalesPerson()?.List?.ToList() ?? new List<SalesPersonDDl>();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error loading quotation caches: {ex.Message}");
            }
        }

        public void SetCustomerInfo(string customerName, int ledgerId)
        {
            _isLoadingData = true;
            try
            {
                _selectedCustomerId = ledgerId;
                _txtCustomer.Text = string.IsNullOrWhiteSpace(customerName) ? "DEFAULT CUSTOMER" : customerName;
                if (ledgerId > 0)
                {
                    string phone = _repo.GetCustomerPhone(ledgerId);
                    if (!string.IsNullOrWhiteSpace(phone))
                        _txtPhone.Text = phone;
                }
            }
            finally
            {
                _isLoadingData = false;
            }
        }

        private void OpenCustomerPickerDialog()
        {
            using (var cust = new frmCustomerDialog("FrmSalesQuotation"))
            {
                cust.Owner = this;
                cust.StartPosition = FormStartPosition.CenterParent;
                cust.ShowDialog();
            }
            FocusBarcode();
        }

        private void OpenSalesPersonPickerDialog()
        {
            using (var sp = new frmSalesPersonDial())
            {
                sp.OnSalesPersonSelected += (name) =>
                {
                    _txtSalesman.Text = name ?? "";
                    _txtBarcodeSearch.Focus();
                };
                sp.StartPosition = FormStartPosition.CenterParent;
                sp.ShowDialog();
            }
        }

        private void InitItemsTable()
        {
            _dtItems = new DataTable();
            _dtItems.Columns.Add("SlNo", typeof(int));
            _dtItems.Columns.Add("ItemId", typeof(int));
            _dtItems.Columns.Add("Barcode", typeof(string));
            _dtItems.Columns.Add("ItemName", typeof(string));
            _dtItems.Columns.Add("UnitId", typeof(int));
            _dtItems.Columns.Add("UnitName", typeof(string));
            _dtItems.Columns.Add("Packing", typeof(decimal));
            _dtItems.Columns.Add("Stock", typeof(decimal));
            _dtItems.Columns.Add("Qty", typeof(decimal));
            _dtItems.Columns.Add("Rate", typeof(decimal));
            _dtItems.Columns.Add("DiscPer", typeof(decimal));
            _dtItems.Columns.Add("DiscAmt", typeof(decimal));
            _dtItems.Columns.Add("TaxPer", typeof(decimal));
            _dtItems.Columns.Add("TaxAmt", typeof(decimal));
            _dtItems.Columns.Add("LineTotal", typeof(decimal));
            _dtItems.Columns.Add("Cost", typeof(decimal));

            _grid.DataSource = _dtItems;
            if (_grid.DisplayLayout.Bands.Count > 0)
            {
                var cols = _grid.DisplayLayout.Bands[0].Columns;
                cols["SlNo"].Header.Caption = "SLNO";
                cols["SlNo"].Width = 48;
                cols["SlNo"].CellActivation = Activation.NoEdit;
                cols["ItemId"].Hidden = true;
                cols["UnitId"].Hidden = true;
                cols["Cost"].Hidden = true;

                cols["Barcode"].Width = 110;
                cols["Barcode"].CellActivation = Activation.NoEdit;
                cols["ItemName"].Header.Caption = "Item Name";
                cols["ItemName"].Width = 250;
                cols["ItemName"].CellActivation = Activation.NoEdit;
                cols["UnitName"].Header.Caption = "UOM";
                cols["UnitName"].Width = 60;
                cols["UnitName"].CellActivation = Activation.NoEdit;
                cols["Packing"].Width = 60;
                cols["Packing"].CellActivation = Activation.NoEdit;
                cols["Stock"].Header.Caption = "Stock (Ref)";
                cols["Stock"].Width = 78;
                cols["Stock"].CellActivation = Activation.NoEdit;
                cols["Stock"].Format = "N2";
                cols["Stock"].CellAppearance.TextHAlign = HAlign.Right;

                FormatEditableNum(cols["Qty"], "Qty", 72, "N2");
                FormatEditableNum(cols["Rate"], "Unit Price", 86, "N2");
                FormatEditableNum(cols["DiscPer"], "Disc %", 68, "N2");
                FormatNumReadOnly(cols["DiscAmt"], "Disc Amt", 78, "N2");
                FormatEditableNum(cols["TaxPer"], "Tax %", 64, "N2");
                FormatNumReadOnly(cols["TaxAmt"], "Tax Amt", 78, "N2");
                FormatNumReadOnly(cols["LineTotal"], "Total Amount", 102, "N2");
            }
            UpdateSummaryFooter();
        }

        private static void FormatEditableNum(UltraGridColumn col, string caption, int width, string fmt)
        {
            col.Header.Caption = caption;
            col.Width = width;
            col.Format = fmt;
            col.CellAppearance.TextHAlign = HAlign.Right;
            col.CellActivation = Activation.AllowEdit;
        }

        private static void FormatNumReadOnly(UltraGridColumn col, string caption, int width, string fmt)
        {
            col.Header.Caption = caption;
            col.Width = width;
            col.Format = fmt;
            col.CellAppearance.TextHAlign = HAlign.Right;
            col.CellActivation = Activation.NoEdit;
        }

        public void Clear() => ResetForm();

        public void ResetForm()
        {
            _isLoadingData = true;
            try
            {
                _currentQuotationId = 0;
                _currentStatus = "Open";
                _convertedBillNo = null;
                _selectedCustomerId = 0;

                var next = _repo.GetNextQuotationNo(SessionContext.CompanyId, SessionContext.BranchId, SessionContext.FinYearId);
                _currentQuotationSeq = next.NextSeq;
                _txtQuotationNo.Text = next.QuotationNo;
                _dtQuoteDate.DateTime = DateTime.Today;
                _dtValidUntil.DateTime = DateTime.Today.AddDays(15);
                _txtCustomer.Text = "DEFAULT CUSTOMER";
                _txtPhone.Text = "";
                _txtSalesman.Text = SessionContext.UserName ?? "";
                _cmbPaymode.SelectedIndex = 0;
                UpdatePaymodeIcon();
                _cmbTaxType.SelectedIndex = 0;
                _cmbPriceLevel.SelectedIndex = 0;
                _dtItems.Rows.Clear();
                _txtSubTotal.Text = "0.00";
                _txtBillDiscPer.Text = "0";
                _txtBillDiscAmt.Text = "0.00";
                _txtTaxTotal.Text = "0.00";
                _txtRoundOff.Text = "0.00";
                _lblNetTotalBig.Text = "0.00";
                UpdateStatusBadge("Open", null);
                RefreshSummaryFooter();
            }
            finally
            {
                _isLoadingData = false;
            }
            _txtBarcodeSearch.Focus();
        }

        private void UpdateStatusBadge(string status, long? convertedBillNo)
        {
            _currentStatus = status ?? "Open";
            _convertedBillNo = convertedBillNo;
            bool isConverted = string.Equals(_currentStatus, "Converted", StringComparison.OrdinalIgnoreCase);

            if (isConverted)
            {
                _lblStatusBadge.Appearance.BackColor = Color.FromArgb(25, 135, 84);
                _lblStatusBadge.Text = convertedBillNo.HasValue ? $"CONVERTED (#{convertedBillNo.Value})" : "STATUS: CONVERTED";
            }
            else if (string.Equals(_currentStatus, "Expired", StringComparison.OrdinalIgnoreCase))
            {
                _lblStatusBadge.Appearance.BackColor = Color.FromArgb(200, 120, 0);
                _lblStatusBadge.Text = "STATUS: EXPIRED";
            }
            else if (string.Equals(_currentStatus, "Cancelled", StringComparison.OrdinalIgnoreCase))
            {
                _lblStatusBadge.Appearance.BackColor = Color.FromArgb(190, 40, 40);
                _lblStatusBadge.Text = "STATUS: CANCELLED";
            }
            else
            {
                _lblStatusBadge.Appearance.BackColor = Color.FromArgb(28, 102, 185);
                _lblStatusBadge.Text = "STATUS: OPEN";
            }

            bool isCancelled = string.Equals(_currentStatus, "Cancelled", StringComparison.OrdinalIgnoreCase);
            bool isLocked = isConverted || isCancelled;

            _btnConvertToInvoice.Enabled = !isLocked;
            _btnRemoveRow.Enabled = !isLocked;
            _btnItemLookup.Enabled = !isLocked;
            _btnCustomerF11.Enabled = !isLocked;
            _btnSalesmanF6.Enabled = !isLocked;
            _cmbPaymode.Enabled = !isLocked;
            _cmbTaxType.Enabled = !isLocked;
            _cmbPriceLevel.Enabled = !isLocked;
            _dtQuoteDate.Enabled = !isLocked;
            _dtValidUntil.Enabled = !isLocked;
            _pbxPaymode.Enabled = !isLocked;
            _txtCustomer.ReadOnly = isLocked;
            _txtSalesman.ReadOnly = isLocked;
            _txtPhone.ReadOnly = isLocked;
            _txtBarcodeSearch.ReadOnly = isLocked;
            _txtBillDiscPer.ReadOnly = isLocked;
            _txtBillDiscAmt.ReadOnly = isLocked;
            _txtRoundOff.ReadOnly = isLocked;
            if (_grid?.DisplayLayout?.Override != null)
                _grid.DisplayLayout.Override.AllowUpdate = isLocked ? DefaultableBoolean.False : DefaultableBoolean.True;

            if (_currentQuotationId > 0 && isCancelled)
            {
                _btnCancelQuote.Text = "Reopen Quote";
                _btnCancelQuote.Appearance.BackColor = Color.FromArgb(25, 135, 84);
                _btnCancelQuote.Appearance.BackColor2 = Color.FromArgb(20, 110, 68);
                _btnCancelQuote.Visible = true;
                _btnCancelQuote.Enabled = true;
            }
            else if (_currentQuotationId > 0 && !isConverted)
            {
                _btnCancelQuote.Text = "Cancel Quote";
                _btnCancelQuote.Appearance.BackColor = Color.FromArgb(190, 40, 40);
                _btnCancelQuote.Appearance.BackColor2 = Color.FromArgb(160, 28, 28);
                _btnCancelQuote.Visible = true;
                _btnCancelQuote.Enabled = true;
            }
            else
            {
                _btnCancelQuote.Visible = false;
                _btnCancelQuote.Enabled = false;
            }
        }

        private void CancelQuotation()
        {
            if (_currentQuotationId <= 0) return;

            if (string.Equals(_currentStatus, "Cancelled", StringComparison.OrdinalIgnoreCase))
            {
                if (MessageBox.Show($"Reopen Quotation {_txtQuotationNo.Text} so it can be edited and converted?", "Confirm Reopen", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                    return;

                try
                {
                    _repo.Reopen(_currentQuotationId);
                    string effectiveStatus = _dtValidUntil.DateTime.Date < DateTime.Today ? "Expired" : "Open";
                    UpdateStatusBadge(effectiveStatus, null);
                    MessageBox.Show($"Quotation {_txtQuotationNo.Text} reopened.", "Reopened", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    FocusBarcode();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error reopening quotation: {ex.Message}", "Reopen Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                return;
            }

            if (MessageBox.Show($"Cancel Quotation {_txtQuotationNo.Text}?", "Confirm Cancel", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            try
            {
                _repo.Cancel(_currentQuotationId);
                UpdateStatusBadge("Cancelled", null);
                MessageBox.Show($"Quotation {_txtQuotationNo.Text} marked as Cancelled.", "Cancelled", MessageBoxButtons.OK, MessageBoxIcon.Information);
                FocusBarcode();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error cancelling quotation: {ex.Message}", "Cancel Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        public void Save()
        {
            if (string.Equals(_currentStatus, "Converted", StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show("Converted quotation cannot be modified.", "Sales Quotation", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (string.Equals(_currentStatus, "Cancelled", StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show("Cancelled quotation cannot be modified. Click 'Reopen Quote' first.", "Sales Quotation", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            SaveQuotation();
        }

        public void Delete()
        {
            if (_currentQuotationId <= 0)
            {
                MessageBox.Show("Please load a saved quotation first.", "Delete Quotation", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (string.Equals(_currentStatus, "Converted", StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show("Converted quotation cannot be deleted.", "Delete Quotation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            DeleteQuotation();
        }

        private void TxtBarcodeSearch_KeyDown(object sender, KeyEventArgs e)
        {
            if (_txtBarcodeSearch.ReadOnly) return;
            if ((e.KeyCode == Keys.Up || e.KeyCode == Keys.Down) && _grid.Rows.Count > 0)
            {
                int cur = _grid.ActiveRow != null ? _grid.ActiveRow.Index : 0;
                int next = cur;
                if (e.KeyCode == Keys.Up && cur > 0) next = cur - 1;
                else if (e.KeyCode == Keys.Down && cur < _grid.Rows.Count - 1) next = cur + 1;
                SelectGridRow(next);
                e.Handled = true;
                return;
            }

            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            string input = _txtBarcodeSearch.Text.Trim();
            if (string.IsNullOrEmpty(input))
            {
                OpenItemSearchDialog("");
                return;
            }

            try
            {
                if (input.Equals("u", StringComparison.OrdinalIgnoreCase) && _dtItems.Rows.Count > 0)
                {
                    ChangeUnit();
                    _txtBarcodeSearch.Text = "";
                    FocusBarcode();
                    return;
                }
                else if (input.StartsWith("*") && input.Length > 1 && !input.Contains("-") && _dtItems.Rows.Count > 0)
                {
                    if (decimal.TryParse(input.Substring(1), out decimal qty) && qty > 0)
                    {
                        var row = GetTargetItemRow();
                        if (row != null)
                        {
                            row["Qty"] = qty;
                            RecalculateRow(row);
                            RecalculateGrandTotals(true);
                        }
                    }
                    _txtBarcodeSearch.Text = "";
                    _txtBarcodeSearch.Focus();
                    return;
                }
                else if (input.StartsWith("..") && input.Length > 2 && _dtItems.Rows.Count > 0)
                {
                    if (decimal.TryParse(input.Substring(2), out decimal targetNet) && targetNet >= 0)
                    {
                        decimal sub = ParseDec(_txtSubTotal.Text);
                        decimal disc = Math.Max(0m, Math.Round(sub - targetNet, 2));
                        _isLoadingData = true;
                        _txtBillDiscPer.Text = "0";
                        _txtBillDiscAmt.Text = disc.ToString("N2");
                        _isLoadingData = false;
                        RecalculateGrandTotals(false);
                    }
                    _txtBarcodeSearch.Text = "";
                    _txtBarcodeSearch.Focus();
                    return;
                }
                else if (input.StartsWith(".") && input.Length > 1 && _dtItems.Rows.Count > 0)
                {
                    if (decimal.TryParse(input.Substring(1), out decimal newRate) && newRate >= 0)
                    {
                        var row = GetTargetItemRow();
                        if (row != null)
                        {
                            row["Rate"] = newRate;
                            RecalculateRow(row);
                            RecalculateGrandTotals(true);
                        }
                    }
                    _txtBarcodeSearch.Text = "";
                    _txtBarcodeSearch.Focus();
                    return;
                }
                else if (input.StartsWith("//") && input.Length > 2 && _dtItems.Rows.Count > 0)
                {
                    if (decimal.TryParse(input.Substring(2), out decimal discPer) && discPer >= 0 && discPer <= 100)
                    {
                        foreach (DataRow r in _dtItems.Rows)
                        {
                            r["DiscPer"] = discPer;
                            RecalculateRow(r);
                        }
                        RecalculateGrandTotals(true);
                    }
                    _txtBarcodeSearch.Text = "";
                    _txtBarcodeSearch.Focus();
                    return;
                }
                else if (input.StartsWith("/") && input.Length > 1 && _dtItems.Rows.Count > 0)
                {
                    if (decimal.TryParse(input.Substring(1), out decimal discPer) && discPer >= 0 && discPer <= 100)
                    {
                        var row = GetTargetItemRow();
                        if (row != null)
                        {
                            row["DiscPer"] = discPer;
                            RecalculateRow(row);
                            RecalculateGrandTotals(true);
                        }
                    }
                    _txtBarcodeSearch.Text = "";
                    _txtBarcodeSearch.Focus();
                    return;
                }
                else if (input.StartsWith("-"))
                {
                    if (input.Length == 1)
                    {
                        RemoveSelectedRow();
                    }
                    else if (int.TryParse(input.Substring(1), out int slNo) && slNo >= 1 && slNo <= _dtItems.Rows.Count)
                    {
                        _dtItems.Rows.RemoveAt(slNo - 1);
                        for (int i = 0; i < _dtItems.Rows.Count; i++)
                            _dtItems.Rows[i]["SlNo"] = i + 1;
                        RecalculateGrandTotals(true);
                    }
                    _txtBarcodeSearch.Text = "";
                    _txtBarcodeSearch.Focus();
                    return;
                }
                else if (input.Contains("*"))
                {
                    var parts = input.Split('*');
                    if (parts.Length == 2 && int.TryParse(parts[0], out int qVal) && qVal > 0 && !string.IsNullOrWhiteSpace(parts[1]))
                    {
                        DataBase.Operations = "GETITEMBYBARCODE";
                        var qRes = _dropdowns.itemDDlGrid(parts[1].Trim(), null);
                        var qList = qRes?.List?.Where(x => !x.BlockSale).ToList() ?? new List<ItemDDl>();
                        if (qList.Count == 1)
                        {
                            AddItemToGrid(qList[0], qVal);
                            _txtBarcodeSearch.Text = "";
                            _txtBarcodeSearch.Focus();
                            return;
                        }
                    }
                }

                DataBase.Operations = "GETITEMBYBARCODE";
                var res = _dropdowns.itemDDlGrid(input, null);
                var list = res?.List?.Where(x => !x.BlockSale).ToList() ?? new List<ItemDDl>();
                if (list.Count == 1)
                {
                    AddItemToGrid(list[0], 1);
                    _txtBarcodeSearch.Text = "";
                    _txtBarcodeSearch.Focus();
                }
                else
                {
                    OpenItemSearchDialog(input);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error looking up item: {ex.Message}", "Item Lookup", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OpenItemSearchDialog(string initialSearch)
        {
            using (var dialog = new frmdialForItemMaster("FrmSalesQuotation"))
            {
                dialog.SelectedPriceLevel = Convert.ToString(_cmbPriceLevel.Value ?? _cmbPriceLevel.Text) ?? "RetailPrice";
                dialog.Owner = this;
                dialog.StartPosition = FormStartPosition.CenterParent;
                dialog.ShowDialog();
            }
            _txtBarcodeSearch.Text = "";
            _txtBarcodeSearch.Focus();
        }

        public void AddItemToGrid(string itemId, string itemName, string barcode, string unit, decimal unitPrice, int qty, decimal amount, float packing = 1f)
        {
            int parsedId = int.TryParse(itemId, out int idVal) ? idVal : 0;
            decimal taxPer = 0m;
            decimal cost = 0m;
            decimal stock = 0m;
            int unitId = 0;

            try
            {
                DataBase.Operations = "GETITEMBYBARCODE";
                var res = !string.IsNullOrWhiteSpace(barcode) ? _dropdowns.itemDDlGrid(barcode, null) : null;
                var match = res?.List?.FirstOrDefault(x => x.ItemId == parsedId || string.Equals(x.BarCode, barcode, StringComparison.OrdinalIgnoreCase));
                if (match != null)
                {
                    taxPer = Convert.ToDecimal(match.TaxPer);
                    cost = Convert.ToDecimal(match.Cost);
                    stock = Convert.ToDecimal(match.Stock);
                    unitId = match.UnitId;
                    if (packing <= 1f && match.Packing > 0) packing = (float)match.Packing;
                }
            }
            catch { }

            foreach (DataRow existing in _dtItems.Rows)
            {
                if (Convert.ToInt32(existing["ItemId"]) == parsedId &&
                    string.Equals(Convert.ToString(existing["UnitName"]), unit ?? "", StringComparison.OrdinalIgnoreCase))
                {
                    existing["Qty"] = Convert.ToDecimal(existing["Qty"]) + Math.Max(1, qty);
                    RecalculateRow(existing);
                    RecalculateGrandTotals(true);
                    return;
                }
            }

            DataRow row = _dtItems.NewRow();
            row["SlNo"] = _dtItems.Rows.Count + 1;
            row["ItemId"] = parsedId;
            row["Barcode"] = barcode ?? "";
            row["ItemName"] = itemName ?? "";
            row["UnitId"] = unitId;
            row["UnitName"] = unit ?? "";
            row["Packing"] = Convert.ToDecimal(packing > 0 ? packing : 1f);
            row["Stock"] = stock;
            row["Qty"] = Math.Max(1, qty);
            row["Rate"] = unitPrice;
            row["DiscPer"] = 0m;
            row["DiscAmt"] = 0m;
            row["TaxPer"] = taxPer;
            row["TaxAmt"] = 0m;
            row["LineTotal"] = 0m;
            row["Cost"] = cost;
            _dtItems.Rows.Add(row);

            RecalculateRow(row);
            RecalculateGrandTotals(true);
            SelectGridRow(_dtItems.Rows.Count - 1);
            FocusBarcode();
        }

        private void SelectGridRow(int index)
        {
            if (_grid?.Rows == null || index < 0 || index >= _grid.Rows.Count) return;
            _grid.ActiveRow = _grid.Rows[index];
            _grid.Selected.Rows.Clear();
            _grid.Selected.Rows.Add(_grid.Rows[index]);
            _grid.ActiveRowScrollRegion.ScrollRowIntoView(_grid.ActiveRow);
        }

        private DataRow GetTargetItemRow()
        {
            if (_dtItems == null || _dtItems.Rows.Count == 0) return null;
            if (_grid.ActiveRow != null && _grid.ActiveRow.IsDataRow)
            {
                int idx = _grid.ActiveRow.ListIndex;
                if (idx >= 0 && idx < _dtItems.Rows.Count)
                    return _dtItems.Rows[idx];
            }
            return _dtItems.Rows[_dtItems.Rows.Count - 1];
        }

        private void ChangeUnit()
        {
            var row = GetTargetItemRow();
            if (row == null) return;
            int itemId = Convert.ToInt32(row["ItemId"]);
            if (itemId <= 0) return;

            using (var unitDialog = new frmUnitDialog("frmSalesInvoice", itemId))
            {
                unitDialog.StartPosition = FormStartPosition.CenterParent;
                if (unitDialog.ShowDialog() == DialogResult.OK && unitDialog.Tag != null)
                {
                    string selectedUnit = unitDialog.Tag.ToString();
                    string currentUnit = Convert.ToString(row["UnitName"]) ?? "";
                    if (!string.Equals(selectedUnit, currentUnit, StringComparison.OrdinalIgnoreCase))
                    {
                        var unitData = _dropdowns.GetItemUnits(itemId);
                        var match = unitData?.List?.FirstOrDefault(u => u.Unit != null && u.Unit.Equals(selectedUnit, StringComparison.OrdinalIgnoreCase));
                        if (match != null)
                        {
                            row["UnitId"] = match.UnitId;
                            row["UnitName"] = match.Unit;
                            row["Packing"] = Convert.ToDecimal(match.Packing > 0 ? match.Packing : 1);
                            row["Cost"] = Convert.ToDecimal(match.Cost);
                            decimal newRate = GetPriceByLevel(match);
                            if (newRate > 0) row["Rate"] = newRate;
                            if (!string.IsNullOrWhiteSpace(match.BarCode)) row["Barcode"] = match.BarCode;
                        }
                        else
                        {
                            row["UnitName"] = selectedUnit;
                        }
                        RecalculateRow(row);
                        RecalculateGrandTotals(true);
                    }
                }
            }
        }

        private static void ShowCol(ColumnsCollection cols, string key, string caption, int width, string fmt = null)
        {
            if (!cols.Exists(key)) return;
            cols[key].Hidden = false;
            cols[key].Header.Caption = caption;
            cols[key].Width = width;
            if (!string.IsNullOrEmpty(fmt))
            {
                cols[key].Format = fmt;
                cols[key].CellAppearance.TextHAlign = HAlign.Right;
            }
        }

        private decimal GetPriceByLevel(ItemDDl item)
        {
            string level = Convert.ToString(_cmbPriceLevel.Value ?? _cmbPriceLevel.Text) ?? "RetailPrice";
            switch (level)
            {
                case "WholeSalePrice": return Convert.ToDecimal(item.WholeSalePrice > 0 ? item.WholeSalePrice : item.RetailPrice);
                case "MRP": return Convert.ToDecimal(item.MRP > 0 ? item.MRP : item.RetailPrice);
                case "CreditPrice": return Convert.ToDecimal(item.CreditPrice > 0 ? item.CreditPrice : item.RetailPrice);
                default: return Convert.ToDecimal(item.RetailPrice);
            }
        }

        private void AddItemToGrid(ItemDDl item, decimal addQty = 1m)
        {
            if (item == null) return;
            if (addQty <= 0) addQty = 1m;

            foreach (DataRow existing in _dtItems.Rows)
            {
                if (Convert.ToInt32(existing["ItemId"]) == item.ItemId &&
                    Convert.ToInt32(existing["UnitId"]) == item.UnitId)
                {
                    existing["Qty"] = Convert.ToDecimal(existing["Qty"]) + addQty;
                    RecalculateRow(existing);
                    RecalculateGrandTotals(true);
                    SelectGridRow(_dtItems.Rows.IndexOf(existing));
                    return;
                }
            }

            DataRow row = _dtItems.NewRow();
            row["SlNo"] = _dtItems.Rows.Count + 1;
            row["ItemId"] = item.ItemId;
            row["Barcode"] = item.BarCode ?? "";
            row["ItemName"] = item.Description ?? "";
            row["UnitId"] = item.UnitId;
            row["UnitName"] = item.Unit ?? "";
            row["Packing"] = Convert.ToDecimal(item.Packing > 0 ? item.Packing : 1);
            row["Stock"] = Convert.ToDecimal(item.Stock);
            row["Qty"] = addQty;
            row["Rate"] = GetPriceByLevel(item);
            row["DiscPer"] = 0m;
            row["DiscAmt"] = 0m;
            row["TaxPer"] = Convert.ToDecimal(item.TaxPer);
            row["TaxAmt"] = 0m;
            row["LineTotal"] = 0m;
            row["Cost"] = Convert.ToDecimal(item.Cost);
            _dtItems.Rows.Add(row);

            RecalculateRow(row);
            RecalculateGrandTotals(true);
            SelectGridRow(_dtItems.Rows.Count - 1);
            FocusBarcode();
        }

        private void RemoveSelectedRow()
        {
            if (string.Equals(_currentStatus, "Converted", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(_currentStatus, "Cancelled", StringComparison.OrdinalIgnoreCase))
                return;
            if (_grid.ActiveRow == null || !_grid.ActiveRow.IsDataRow) return;
            int idx = _grid.ActiveRow.ListIndex;
            if (idx >= 0 && idx < _dtItems.Rows.Count)
            {
                _dtItems.Rows.RemoveAt(idx);
                for (int i = 0; i < _dtItems.Rows.Count; i++)
                    _dtItems.Rows[i]["SlNo"] = i + 1;
                RecalculateGrandTotals(true);
            }
            FocusBarcode();
        }

        private void Grid_AfterCellUpdate(object sender, CellEventArgs e)
        {
            if (_isSuppressingCellEvent || _isLoadingData || e.Cell?.Row == null || !e.Cell.Row.IsDataRow) return;
            int idx = e.Cell.Row.ListIndex;
            if (idx < 0 || idx >= _dtItems.Rows.Count) return;

            _isSuppressingCellEvent = true;
            try
            {
                RecalculateRow(_dtItems.Rows[idx]);
                RecalculateGrandTotals(true);
            }
            finally
            {
                _isSuppressingCellEvent = false;
            }
        }

        private void RecalculateAllRows()
        {
            if (_dtItems == null) return;
            _isSuppressingCellEvent = true;
            try
            {
                foreach (DataRow r in _dtItems.Rows)
                    RecalculateRow(r);
                RecalculateGrandTotals(true);
            }
            finally
            {
                _isSuppressingCellEvent = false;
            }
        }

        private void RecalculateRow(DataRow r)
        {
            decimal qty = SafeDec(r["Qty"]);
            decimal rate = SafeDec(r["Rate"]);
            decimal discPer = SafeDec(r["DiscPer"]);
            decimal taxPer = SafeDec(r["TaxPer"]);
            string taxType = Convert.ToString(_cmbTaxType.Value ?? _cmbTaxType.Text) ?? "Incl";

            decimal gross = Math.Round(qty * rate, 2);
            decimal discAmt = Math.Round(gross * (discPer / 100m), 2);
            decimal afterDisc = gross - discAmt;
            decimal taxAmt = 0m;
            decimal lineTotal = afterDisc;

            if (string.Equals(taxType, "Excl", StringComparison.OrdinalIgnoreCase) && taxPer > 0)
            {
                taxAmt = Math.Round(afterDisc * (taxPer / 100m), 2);
                lineTotal = afterDisc + taxAmt;
            }
            else if (string.Equals(taxType, "Incl", StringComparison.OrdinalIgnoreCase) && taxPer > 0)
            {
                taxAmt = Math.Round(afterDisc - (afterDisc / (1m + (taxPer / 100m))), 2);
                lineTotal = afterDisc;
            }

            r["DiscAmt"] = discAmt;
            r["TaxAmt"] = taxAmt;
            r["LineTotal"] = Math.Round(lineTotal, 2);
        }

        private void RecalculateGrandTotals(bool recalcBillDiscFromPer)
        {
            if (_dtItems == null) return;
            decimal subTotal = 0m;
            decimal lineTax = 0m;
            decimal totalQty = 0m;
            foreach (DataRow r in _dtItems.Rows)
            {
                subTotal += SafeDec(r["LineTotal"]);
                lineTax += SafeDec(r["TaxAmt"]);
                totalQty += SafeDec(r["Qty"]);
            }
            if (_lblItemSummary != null)
                _lblItemSummary.Text = $"Items: {_dtItems.Rows.Count}  |  Qty: {totalQty:N2}";

            decimal discPer = ParseDec(_txtBillDiscPer.Text);
            decimal discAmt = ParseDec(_txtBillDiscAmt.Text);
            if (recalcBillDiscFromPer)
            {
                discAmt = Math.Round(subTotal * (discPer / 100m), 2);
                _isLoadingData = true;
                _txtBillDiscAmt.Text = discAmt.ToString("N2");
                _isLoadingData = false;
            }

            decimal roundOff = ParseDec(_txtRoundOff.Text);
            decimal net = Math.Round(subTotal - discAmt + roundOff, 2);

            _txtSubTotal.Text = subTotal.ToString("N2");
            _txtTaxTotal.Text = lineTax.ToString("N2");
            _lblNetTotalBig.Text = net.ToString("N2");
            RefreshSummaryFooter();
        }

        #region Summary Footer Panel Logic

        private void InitializeSummaryFooterPanel()
        {
            if (gridFooterPanel == null) return;
            gridFooterPanel.Paint += (s, e) => AlignSummaryLabels();
            gridFooterPanel.Resize += (s, e) => AlignSummaryLabels();
            _grid.AfterColPosChanged += (s, e) => AlignSummaryLabels();
            _grid.AfterSortChange += (s, e) => AlignSummaryLabels();
            _grid.AfterRowFilterChanged += (s, e) => AlignSummaryLabels();
            _grid.InitializeLayout += (s, e) => AlignSummaryLabels();
            _grid.SizeChanged += (s, e) => AlignSummaryLabels();
            _grid.AfterColRegionScroll += (s, e) => AlignSummaryLabels();

            var panelMenu = new ContextMenuStrip();
            foreach (var type in _summaryTypes)
            {
                var item = new ToolStripMenuItem(type, null, OnPanelSummaryTypeSelected) { Tag = type };
                panelMenu.Items.Add(item);
            }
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

        private ContextMenuStrip CreateFooterLabelMenu(string colKey)
        {
            var menu = new ContextMenuStrip();
            foreach (var type in _summaryTypes)
            {
                var item = new ToolStripMenuItem(type)
                {
                    Checked = _columnAggregations.ContainsKey(colKey) && _columnAggregations[colKey] == type
                };
                string selectedType = type;
                item.Click += (s, e) =>
                {
                    _columnAggregations[colKey] = selectedType;
                    UpdateSummaryFooter();
                };
                menu.Items.Add(item);
            }
            return menu;
        }

        private void OnPanelSummaryTypeSelected(object sender, EventArgs e)
        {
            if (!(sender is ToolStripMenuItem item) || item.Tag == null) return;
            string selectedType = item.Tag.ToString();
            if (_grid == null || _grid.DisplayLayout == null || _grid.DisplayLayout.Bands.Count == 0) return;

            foreach (UltraGridColumn col in _grid.DisplayLayout.Bands[0].Columns)
            {
                if (!col.Hidden && IsNumericColumn(col))
                    _columnAggregations[col.Key] = selectedType;
            }
            UpdateSummaryFooter();
        }

        private void UpdateSummaryFooter()
        {
            if (gridFooterPanel == null || _grid == null || _grid.DisplayLayout == null || _grid.DisplayLayout.Bands.Count == 0)
                return;

            gridFooterPanel.ClientArea.SuspendLayout();
            gridFooterPanel.ClientArea.Controls.Clear();
            _summaryLabels.Clear();

            var band = _grid.DisplayLayout.Bands[0];
            foreach (UltraGridColumn col in band.Columns)
            {
                if (col.Hidden || !IsNumericColumn(col)) continue;
                if (string.Equals(col.Key, "SlNo", StringComparison.OrdinalIgnoreCase)) continue;

                if (!_columnAggregations.ContainsKey(col.Key))
                    _columnAggregations[col.Key] = "None";

                var lbl = new Label
                {
                    AutoSize = false,
                    TextAlign = ContentAlignment.MiddleRight,
                    ForeColor = Color.White,
                    BackColor = Color.Transparent,
                    Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                    Tag = col.Key,
                    ContextMenuStrip = CreateFooterLabelMenu(col.Key)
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
            if (_grid == null || _dtItems == null) return;

            foreach (var kvp in _summaryLabels)
            {
                string colKey = kvp.Key;
                Label lbl = kvp.Value;
                string agg = _columnAggregations.ContainsKey(colKey) ? _columnAggregations[colKey] : "None";
                if (agg == "None")
                {
                    lbl.Text = "";
                    continue;
                }

                var vals = _dtItems.AsEnumerable()
                    .Select(r => r[colKey])
                    .Where(v => v != DBNull.Value && decimal.TryParse(Convert.ToString(v), out _))
                    .Select(v => Convert.ToDecimal(v))
                    .ToList();

                string prefix = agg == "Sum" ? "" : agg + ": ";
                if (agg == "Count")
                {
                    lbl.Text = $"Count: {vals.Count}";
                }
                else if (vals.Count == 0)
                {
                    lbl.Text = prefix + "0.00";
                }
                else if (agg == "Sum")
                {
                    lbl.Text = vals.Sum().ToString("N2");
                }
                else if (agg == "Min")
                {
                    lbl.Text = prefix + vals.Min().ToString("N2");
                }
                else if (agg == "Max")
                {
                    lbl.Text = prefix + vals.Max().ToString("N2");
                }
                else if (agg == "Average")
                {
                    lbl.Text = prefix + vals.Average().ToString("N2");
                }
            }
        }

        private void AlignSummaryLabels()
        {
            if (gridFooterPanel == null || gridFooterPanel.ClientArea == null || _grid == null || _grid.DisplayLayout == null || _grid.DisplayLayout.Bands.Count == 0)
                return;

            var band = _grid.DisplayLayout.Bands[0];
            foreach (UltraGridColumn col in band.Columns)
            {
                if (col.Hidden || !_summaryLabels.TryGetValue(col.Key, out var lbl)) continue;
                var headerUI = col.Header?.GetUIElement();
                if (headerUI != null && headerUI.Control != null)
                {
                    int colLeft = headerUI.Control.PointToScreen(headerUI.Rect.Location).X - gridFooterPanel.PointToScreen(Point.Empty).X;
                    int colWidth = headerUI.Rect.Width;
                    lbl.Left = colLeft;
                    lbl.Width = colWidth;
                    lbl.Top = 2;
                    lbl.Height = gridFooterPanel.Height - 4;
                    lbl.Visible = colWidth > 4;
                }
            }
        }

        private static bool IsNumericColumn(UltraGridColumn col)
        {
            var t = col.DataType;
            return t == typeof(int) || t == typeof(float) || t == typeof(double) || t == typeof(decimal) || t == typeof(long) || t == typeof(short);
        }

        private void RefreshSummaryFooter()
        {
            UpdateFooterValues();
            AlignSummaryLabels();
        }

        #endregion

        private bool SaveQuotation(bool silentOnSuccess = false)
        {
            _grid.UpdateData();
            if (_dtItems.Rows.Count == 0)
            {
                MessageBox.Show("Please add at least one item to the quotation.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            if (_dtValidUntil.DateTime.Date < _dtQuoteDate.DateTime.Date)
            {
                MessageBox.Show("Valid Until date cannot be earlier than Quotation Date.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            foreach (DataRow r in _dtItems.Rows)
            {
                if (SafeDec(r["Qty"]) <= 0)
                {
                    MessageBox.Show($"Quantity must be greater than zero for '{Convert.ToString(r["ItemName"])}'.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return false;
                }
                if (SafeDec(r["Rate"]) < 0)
                {
                    MessageBox.Show($"Unit Price cannot be negative for '{Convert.ToString(r["ItemName"])}'.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return false;
                }
            }

            try
            {
                string customerName = _txtCustomer.Text.Trim();
                if (string.IsNullOrWhiteSpace(customerName))
                    customerName = "DEFAULT CUSTOMER";

                var master = new SQMaster
                {
                    QuotationId = _currentQuotationId,
                    QuotationNo = _txtQuotationNo.Text.Trim(),
                    QuotationSeq = _currentQuotationSeq,
                    QuotationDate = _dtQuoteDate.DateTime.Date,
                    ValidUntilDate = _dtValidUntil.DateTime.Date,
                    CustomerId = _selectedCustomerId,
                    CustomerName = customerName,
                    CustomerPhone = _txtPhone.Text.Trim(),
                    CustomerAddress = "",
                    SalesmanName = _txtSalesman.Text.Trim(),
                    Paymode = Convert.ToString(_cmbPaymode.Value ?? _cmbPaymode.Text) ?? "CASH",
                    TaxType = Convert.ToString(_cmbTaxType.Value ?? _cmbTaxType.Text) ?? "Incl",
                    SubTotal = ParseDec(_txtSubTotal.Text),
                    DiscountPer = ParseDec(_txtBillDiscPer.Text),
                    DiscountAmt = ParseDec(_txtBillDiscAmt.Text),
                    TaxAmt = ParseDec(_txtTaxTotal.Text),
                    RoundOff = ParseDec(_txtRoundOff.Text),
                    NetAmount = ParseDec(_lblNetTotalBig.Text),
                    Remarks = "",
                    TermsAndConditions = "1. Prices are valid until the Valid Until date.",
                    CompanyId = SessionContext.CompanyId,
                    BranchId = SessionContext.BranchId,
                    FinYearId = SessionContext.FinYearId,
                    UserId = SessionContext.UserId,
                    UserName = SessionContext.UserName ?? ""
                };

                var details = new List<SQDetail>();
                int sl = 1;
                foreach (DataRow r in _dtItems.Rows)
                {
                    details.Add(new SQDetail
                    {
                        SlNo = sl++,
                        ItemId = Convert.ToInt32(r["ItemId"]),
                        Barcode = Convert.ToString(r["Barcode"]),
                        ItemName = Convert.ToString(r["ItemName"]),
                        UnitId = Convert.ToInt32(r["UnitId"]),
                        UnitName = Convert.ToString(r["UnitName"]),
                        Packing = SafeDec(r["Packing"]),
                        Qty = SafeDec(r["Qty"]),
                        Rate = SafeDec(r["Rate"]),
                        Cost = SafeDec(r["Cost"]),
                        DiscountPer = SafeDec(r["DiscPer"]),
                        DiscountAmt = SafeDec(r["DiscAmt"]),
                        TaxPer = SafeDec(r["TaxPer"]),
                        TaxAmt = SafeDec(r["TaxAmt"]),
                        LineTotal = SafeDec(r["LineTotal"])
                    });
                }

                bool isUpdate = _currentQuotationId > 0;
                var saved = _repo.SaveOrUpdate(master, details, isUpdate);
                _currentQuotationId = saved.QuotationId;
                _txtQuotationNo.Text = saved.QuotationNo;
                string effectiveStatus = _dtValidUntil.DateTime.Date < DateTime.Today ? "Expired" : "Open";
                UpdateStatusBadge(effectiveStatus, null);

                if (!silentOnSuccess)
                {
                    MessageBox.Show($"Sales Quotation {saved.QuotationNo} {(isUpdate ? "updated" : "saved")} successfully.", "Sales Quotation", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    ShowQuotationPrintPreview();
                    ResetForm();
                }
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error saving quotation: {ex.Message}", "Save Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        private void DeleteQuotation()
        {
            if (_currentQuotationId <= 0) return;
            if (MessageBox.Show($"Delete Quotation {_txtQuotationNo.Text}?", "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            try
            {
                _repo.Delete(_currentQuotationId);
                MessageBox.Show("Quotation deleted.", "Deleted", MessageBoxButtons.OK, MessageBoxIcon.Information);
                ResetForm();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error deleting quotation: {ex.Message}", "Delete Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OpenQuotationList()
        {
            using (var dlg = new FrmQuotationListDialog(false))
            {
                if (dlg.ShowDialog() == DialogResult.OK && dlg.SelectedQuotationId > 0)
                    LoadQuotation(dlg.SelectedQuotationId);
            }
        }

        public void LoadQuotation(int quotationId)
        {
            try
            {
                var data = _repo.GetById(quotationId);
                if (data?.Master == null || data.Master.QuotationId <= 0)
                {
                    MessageBox.Show("Quotation not found.", "Load Quotation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                _isLoadingData = true;
                try
                {
                    var m = data.Master;
                    _currentQuotationId = m.QuotationId;
                    _currentQuotationSeq = m.QuotationSeq;
                    _selectedCustomerId = m.CustomerId;
                    _txtQuotationNo.Text = m.QuotationNo;
                    _dtQuoteDate.DateTime = m.QuotationDate;
                    _dtValidUntil.DateTime = m.ValidUntilDate;
                    _txtCustomer.Text = string.IsNullOrWhiteSpace(m.CustomerName) ? "DEFAULT CUSTOMER" : m.CustomerName;
                    _txtPhone.Text = m.CustomerPhone ?? "";
                    _txtSalesman.Text = m.SalesmanName ?? "";
                    _cmbPaymode.Text = string.IsNullOrWhiteSpace(m.Paymode) ? "CASH" : m.Paymode;
                    UpdatePaymodeIcon();
                    _cmbTaxType.Text = string.IsNullOrWhiteSpace(m.TaxType) ? "Incl" : m.TaxType;
                    _txtBillDiscPer.Text = m.DiscountPer.ToString("N2");
                    _txtBillDiscAmt.Text = m.DiscountAmt.ToString("N2");
                    _txtRoundOff.Text = m.RoundOff.ToString("N2");

                    _dtItems.Rows.Clear();
                    foreach (var d in data.Details)
                    {
                        _dtItems.Rows.Add(
                            d.SlNo, d.ItemId, d.Barcode, d.ItemName, d.UnitId, d.UnitName,
                            d.Packing, 0m, d.Qty, d.Rate, d.DiscountPer, d.DiscountAmt,
                            d.TaxPer, d.TaxAmt, d.LineTotal, d.Cost);
                    }

                    RecalculateGrandTotals(false);
                    UpdateStatusBadge(string.IsNullOrWhiteSpace(m.EffectiveStatus) ? m.Status : m.EffectiveStatus, m.ConvertedBillNo);
                }
                finally
                {
                    _isLoadingData = false;
                }
                FocusBarcode();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading quotation: {ex.Message}", "Load Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ConvertToSalesInvoice()
        {
            if (string.Equals(_currentStatus, "Converted", StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show($"Quotation {_txtQuotationNo.Text} is already converted.", "Convert", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (string.Equals(_currentStatus, "Cancelled", StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show("Cancelled quotation cannot be converted. Click 'Reopen Quote' first.", "Convert", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (string.Equals(_currentStatus, "Expired", StringComparison.OrdinalIgnoreCase))
            {
                if (MessageBox.Show($"Quotation {_txtQuotationNo.Text} expired on {_dtValidUntil.DateTime:dd-MMM-yyyy}. Do you still want to convert it to a Sales Invoice?", "Expired Quotation", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                    return;
            }
            if (_dtItems.Rows.Count == 0)
            {
                MessageBox.Show("Please add items before converting to Sales Invoice.", "Convert", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!SaveQuotation(silentOnSuccess: true))
                return;

            try
            {
                var homeForm = Application.OpenForms.OfType<Home>().FirstOrDefault();
                if (homeForm != null)
                {
                    homeForm.OpenSalesInvoiceFromQuotation(_currentQuotationId);
                }
                else
                {
                    var invoiceForm = new frmSalesInvoice();
                    invoiceForm.Show();
                    invoiceForm.LoadFromQuotation(_currentQuotationId);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error opening Sales Invoice: {ex.Message}", "Convert Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ShowQuotationPrintPreview()
        {
            if (_dtItems == null || _dtItems.Rows.Count == 0) return;

            var doc = new System.Drawing.Printing.PrintDocument();
            doc.DocumentName = $"Quotation_{_txtQuotationNo.Text.Trim()}";
            int currentRow = 0;

            doc.PrintPage += (s, ev) =>
            {
                Graphics g = ev.Graphics;
                int left = 45;
                int right = ev.PageBounds.Width - 45;
                int width = right - left;
                int y = 45;

                using (var fCompany = new Font("Segoe UI", 14F, FontStyle.Bold))
                using (var fSub = new Font("Segoe UI", 9F))
                using (var fTitle = new Font("Segoe UI", 12F, FontStyle.Bold))
                using (var fBold = new Font("Segoe UI", 9F, FontStyle.Bold))
                using (var fNorm = new Font("Segoe UI", 9F))
                using (var fSmall = new Font("Segoe UI", 8.5F))
                using (var pen = new Pen(Color.Black, 1f))
                using (var sfCenter = new StringFormat { Alignment = StringAlignment.Center })
                using (var sfRight = new StringFormat { Alignment = StringAlignment.Far })
                {
                    string company = !string.IsNullOrWhiteSpace(SessionContext.CompanyName) ? SessionContext.CompanyName : "NEXORIS POS";
                    string branch = !string.IsNullOrWhiteSpace(SessionContext.BranchName) ? SessionContext.BranchName : "";
                    g.DrawString(company, fCompany, Brushes.Black, new RectangleF(left, y, width, 24), sfCenter);
                    y += 24;
                    if (!string.IsNullOrWhiteSpace(branch))
                    {
                        g.DrawString(branch, fSub, Brushes.Black, new RectangleF(left, y, width, 18), sfCenter);
                        y += 18;
                    }
                    g.DrawString("QUOTATION", fTitle, Brushes.Black, new RectangleF(left, y, width, 22), sfCenter);
                    y += 28;

                    // Left Customer Box & Right Quote Details Box (IRS POS style)
                    int boxH = 82;
                    int leftW = (int)(width * 0.50) - 6;
                    int rightX = left + leftW + 12;
                    int rightW = width - leftW - 12;

                    g.DrawRectangle(pen, left, y, leftW, boxH);
                    g.DrawRectangle(pen, rightX, y, rightW, boxH);

                    g.DrawString(_txtCustomer.Text.Trim(), fBold, Brushes.Black, left + 8, y + 8);
                    if (!string.IsNullOrWhiteSpace(_txtPhone.Text))
                        g.DrawString("Tel: " + _txtPhone.Text.Trim(), fNorm, Brushes.Black, left + 8, y + 28);

                    int rx1 = rightX + 8;
                    int rx2 = rightX + 108;
                    g.DrawString("QT NO", fBold, Brushes.Black, rx1, y + 6);
                    g.DrawString(": " + _txtQuotationNo.Text.Trim(), fNorm, Brushes.Black, rx2, y + 6);
                    g.DrawString("DATE", fBold, Brushes.Black, rx1, y + 23);
                    g.DrawString(": " + _dtQuoteDate.DateTime.ToString("dd/MMM/yyyy"), fNorm, Brushes.Black, rx2, y + 23);
                    g.DrawString("VALID UNTIL", fBold, Brushes.Black, rx1, y + 40);
                    g.DrawString(": " + _dtValidUntil.DateTime.ToString("dd/MMM/yyyy"), fNorm, Brushes.Black, rx2, y + 40);
                    g.DrawString("SALESPERSON", fBold, Brushes.Black, rx1, y + 57);
                    g.DrawString(": " + _txtSalesman.Text.Trim(), fNorm, Brushes.Black, rx2, y + 57);

                    y += boxH + 14;

                    // Table Header
                    int cNo = left;
                    int cCode = left + 32;
                    int cDesc = left + 125;
                    int cQty = right - 260;
                    int cUom = right - 242;
                    int cRate = right - 105;
                    int cAmt = right;

                    g.DrawLine(pen, left, y, right, y);
                    y += 4;
                    g.DrawString("NO", fBold, Brushes.Black, cNo, y);
                    g.DrawString("ITEM CODE", fBold, Brushes.Black, cCode, y);
                    g.DrawString("DESCRIPTION", fBold, Brushes.Black, cDesc, y);
                    g.DrawString("QTY", fBold, Brushes.Black, cQty, y, sfRight);
                    g.DrawString("UOM", fBold, Brushes.Black, cUom, y);
                    g.DrawString("UNIT PRICE", fBold, Brushes.Black, cRate, y, sfRight);
                    g.DrawString("AMOUNT", fBold, Brushes.Black, cAmt, y, sfRight);
                    y += 20;
                    g.DrawLine(pen, left, y, right, y);
                    y += 6;

                    int maxY = ev.PageBounds.Height - 135;
                    while (currentRow < _dtItems.Rows.Count)
                    {
                        if (y > maxY)
                        {
                            ev.HasMorePages = true;
                            return;
                        }
                        DataRow r = _dtItems.Rows[currentRow];
                        string desc = Convert.ToString(r["ItemName"]);
                        if (desc.Length > 34) desc = desc.Substring(0, 34);

                        g.DrawString(Convert.ToString(r["SlNo"]), fNorm, Brushes.Black, cNo, y);
                        g.DrawString(Convert.ToString(r["Barcode"]), fNorm, Brushes.Black, cCode, y);
                        g.DrawString(desc, fNorm, Brushes.Black, cDesc, y);
                        g.DrawString(SafeDec(r["Qty"]).ToString("N2"), fNorm, Brushes.Black, cQty, y, sfRight);
                        g.DrawString(Convert.ToString(r["UnitName"]), fNorm, Brushes.Black, cUom, y);
                        g.DrawString(SafeDec(r["Rate"]).ToString("N2"), fNorm, Brushes.Black, cRate, y, sfRight);
                        g.DrawString(SafeDec(r["LineTotal"]).ToString("N2"), fNorm, Brushes.Black, cAmt, y, sfRight);
                        y += 18;
                        currentRow++;
                    }

                    y = Math.Max(y + 10, ev.PageBounds.Height - 130);
                    g.DrawLine(pen, left, y, right, y);
                    y += 8;

                    g.DrawString("Payment Term: " + (Convert.ToString(_cmbPaymode.Value ?? _cmbPaymode.Text) ?? "CASH"), fSmall, Brushes.Black, left, y);
                    g.DrawString("1. Prices are valid until the Valid Until date.", fSmall, Brushes.Black, left, y + 16);

                    g.DrawString("Sub Total:", fNorm, Brushes.Black, right - 105, y, sfRight);
                    g.DrawString(_txtSubTotal.Text, fNorm, Brushes.Black, right, y, sfRight);
                    g.DrawString("Discount:", fNorm, Brushes.Black, right - 105, y + 17, sfRight);
                    g.DrawString(_txtBillDiscAmt.Text, fNorm, Brushes.Black, right, y + 17, sfRight);
                    g.DrawString("Tax:", fNorm, Brushes.Black, right - 105, y + 34, sfRight);
                    g.DrawString(_txtTaxTotal.Text, fNorm, Brushes.Black, right, y + 34, sfRight);
                    g.DrawString("NET TOTAL:", fBold, Brushes.Black, right - 105, y + 54, sfRight);
                    g.DrawString(_lblNetTotalBig.Text, fBold, Brushes.Black, right, y + 54, sfRight);

                    ev.HasMorePages = false;
                }
            };

            using (var preview = new PrintPreviewDialog
            {
                Document = doc,
                Width = 980,
                Height = 700,
                StartPosition = FormStartPosition.CenterScreen,
                Text = $"Quotation Preview - {_txtQuotationNo.Text.Trim()}"
            })
            {
                preview.ShowDialog();
            }
        }

        private void ExportQuotationPdf()
        {
            if (_dtItems.Rows.Count == 0)
            {
                MessageBox.Show("Add at least one item before generating PDF.", "PDF Export", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (var dlg = new SaveFileDialog
            {
                Title = "Save Quotation PDF",
                Filter = "PDF Document (*.pdf)|*.pdf",
                FileName = $"{_txtQuotationNo.Text.Trim()}_{DateTime.Now:yyyyMMdd}.pdf"
            })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                WriteQuotationPdf(dlg.FileName);
                if (MessageBox.Show("Quotation PDF saved. Open it now?", "PDF Ready", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                {
                    Process.Start(new ProcessStartInfo(dlg.FileName) { UseShellExecute = true });
                }
            }
        }

        private void WriteQuotationPdf(string filePath)
        {
            string company = !string.IsNullOrWhiteSpace(SessionContext.CompanyName) ? SessionContext.CompanyName : "NexorisPOS";
            string branch = !string.IsNullOrWhiteSpace(SessionContext.BranchName) ? SessionContext.BranchName : "";

            var sb = new StringBuilder();
            sb.AppendLine("BT");
            sb.AppendLine("/F2 16 Tf 40 800 Td (" + EscPdf(company + (string.IsNullOrEmpty(branch) ? "" : " - " + branch)) + ") Tj");
            sb.AppendLine("/F2 13 Tf 430 800 Td (SALES QUOTATION) Tj");
            sb.AppendLine("ET");

            sb.AppendLine("0.8 w 40 788 m 555 788 l S");
            sb.AppendLine("BT");
            sb.AppendLine("/F1 9.5 Tf 40 770 Td (Quote No: " + EscPdf(_txtQuotationNo.Text) + ") Tj");
            sb.AppendLine("/F1 9.5 Tf 240 770 Td (Date: " + _dtQuoteDate.DateTime.ToString("dd-MMM-yyyy") + ") Tj");
            sb.AppendLine("/F1 9.5 Tf 410 770 Td (Valid Until: " + _dtValidUntil.DateTime.ToString("dd-MMM-yyyy") + ") Tj");
            sb.AppendLine("/F1 9.5 Tf 40 754 Td (Customer: " + EscPdf(_txtCustomer.Text) + ") Tj");
            sb.AppendLine("/F1 9.5 Tf 350 754 Td (Phone: " + EscPdf(_txtPhone.Text) + ") Tj");
            sb.AppendLine("ET");

            sb.AppendLine("0.5 w 40 724 m 555 724 l S");
            sb.AppendLine("BT");
            sb.AppendLine("/F2 9 Tf 42 710 Td (SNo) Tj 72 710 Td (Item Description) Tj 305 710 Td (Unit) Tj 350 710 Td (Qty) Tj 405 710 Td (Rate) Tj 460 710 Td (Tax) Tj 505 710 Td (Amount) Tj");
            sb.AppendLine("ET");
            sb.AppendLine("0.5 w 40 704 m 555 704 l S");

            int y = 688;
            foreach (DataRow r in _dtItems.Rows)
            {
                if (y < 140) break;
                string name = Convert.ToString(r["ItemName"]);
                if (name.Length > 38) name = name.Substring(0, 38);
                sb.AppendLine("BT");
                sb.AppendLine($"/F1 8.5 Tf 42 {y} Td ({Convert.ToInt32(r["SlNo"])}) Tj");
                sb.AppendLine($"72 {y} Td ({EscPdf(name)}) Tj");
                sb.AppendLine($"305 {y} Td ({EscPdf(Convert.ToString(r["UnitName"]))}) Tj");
                sb.AppendLine($"350 {y} Td ({SafeDec(r["Qty"]):N2}) Tj");
                sb.AppendLine($"405 {y} Td ({SafeDec(r["Rate"]):N2}) Tj");
                sb.AppendLine($"460 {y} Td ({SafeDec(r["TaxAmt"]):N2}) Tj");
                sb.AppendLine($"505 {y} Td ({SafeDec(r["LineTotal"]):N2}) Tj");
                sb.AppendLine("ET");
                y -= 16;
            }

            sb.AppendLine("0.5 w 40 130 m 555 130 l S");
            sb.AppendLine("BT");
            sb.AppendLine("/F1 9.5 Tf 380 112 Td (Sub Total: " + EscPdf(_txtSubTotal.Text) + ") Tj");
            sb.AppendLine("/F1 9.5 Tf 380 96 Td (Discount: " + EscPdf(_txtBillDiscAmt.Text) + ") Tj");
            sb.AppendLine("/F1 9.5 Tf 380 80 Td (Tax: " + EscPdf(_txtTaxTotal.Text) + ") Tj");
            sb.AppendLine("/F2 11 Tf 380 62 Td (Net Total: " + EscPdf(_lblNetTotalBig.Text) + ") Tj");
            sb.AppendLine("/F1 8.5 Tf 40 112 Td (Terms & Conditions:) Tj");
            sb.AppendLine("/F1 8 Tf 40 98 Td (1. Prices are valid until the Valid Until date.) Tj");
            sb.AppendLine("/F1 8.5 Tf 420 28 Td (Authorized Signature) Tj");
            sb.AppendLine("ET");

            byte[] contentBytes = Encoding.ASCII.GetBytes(sb.ToString());
            using (var fs = new FileStream(filePath, FileMode.Create, FileAccess.Write))
            using (var bw = new BinaryWriter(fs, Encoding.ASCII))
            {
                var offsets = new List<long>();
                bw.Write(Encoding.ASCII.GetBytes("%PDF-1.4\n"));

                Action<string> writeObj = s =>
                {
                    offsets.Add(fs.Position);
                    bw.Write(Encoding.ASCII.GetBytes(s));
                };

                writeObj("1 0 obj << /Type /Catalog /Pages 2 0 R >> endobj\n");
                writeObj("2 0 obj << /Type /Pages /Kids [3 0 R] /Count 1 >> endobj\n");
                writeObj("3 0 obj << /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 4 0 R /F2 5 0 R >> >> /Contents 6 0 R >> endobj\n");
                writeObj("4 0 obj << /Type /Font /Subtype /Type1 /BaseFont /Helvetica >> endobj\n");
                writeObj("5 0 obj << /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold >> endobj\n");

                offsets.Add(fs.Position);
                bw.Write(Encoding.ASCII.GetBytes($"6 0 obj << /Length {contentBytes.Length} >> stream\n"));
                bw.Write(contentBytes);
                bw.Write(Encoding.ASCII.GetBytes("\nendstream endobj\n"));

                long xrefPos = fs.Position;
                bw.Write(Encoding.ASCII.GetBytes($"xref\n0 {offsets.Count + 1}\n0000000000 65535 f \n"));
                foreach (long off in offsets)
                    bw.Write(Encoding.ASCII.GetBytes($"{off:D10} 00000 n \n"));
                bw.Write(Encoding.ASCII.GetBytes($"trailer << /Size {offsets.Count + 1} /Root 1 0 R >>\nstartxref\n{xrefPos}\n%%EOF"));
            }
        }

        private static string EscPdf(string s) =>
            (s ?? "").Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)").Replace("\r", " ").Replace("\n", " ");

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            switch (keyData)
            {
                case Keys.F1:
                    ResetForm();
                    return true;
                case Keys.F3:
                case Keys.F5:
                    OpenQuotationList();
                    return true;
                case Keys.F6:
                    OpenSalesPersonPickerDialog();
                    return true;
                case Keys.F7:
                    OpenItemSearchDialog("");
                    return true;
                case Keys.F8:
                    Save();
                    return true;
                case Keys.F11:
                    OpenCustomerPickerDialog();
                    return true;
                case Keys.F12:
                    Delete();
                    return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private static decimal SafeDec(object val) =>
            val != null && val != DBNull.Value && decimal.TryParse(Convert.ToString(val), out decimal d) ? d : 0m;

        private static decimal ParseDec(string text) =>
            decimal.TryParse((text ?? "").Replace(",", ""), NumberStyles.Any, CultureInfo.CurrentCulture, out decimal d) ? d : 0m;
    }
}
