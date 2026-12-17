namespace PosBranch_Win.Transaction
{
    partial class FrmSalesQuotation
    {
        private System.ComponentModel.IContainer components = null;

        private Infragistics.Win.Misc.UltraPanel headerPanel;
        private Infragistics.Win.Misc.UltraPanel itemBar;
        private Infragistics.Win.Misc.UltraPanel bottomPanel;
        private Infragistics.Win.Misc.UltraPanel netBox;
        private Infragistics.Win.Misc.UltraPanel netBoxInner;

        private Infragistics.Win.Misc.UltraLabel lblCustomer;
        private Infragistics.Win.Misc.UltraLabel lblSalesPerson;
        private Infragistics.Win.Misc.UltraLabel lblPaymode;
        private Infragistics.Win.Misc.UltraLabel lblQuoteNo;
        private Infragistics.Win.Misc.UltraLabel lblDate;
        private Infragistics.Win.Misc.UltraLabel lblValidUntil;
        private Infragistics.Win.Misc.UltraLabel lblTax;
        private Infragistics.Win.Misc.UltraLabel lblPriceLevel;
        private Infragistics.Win.Misc.UltraLabel lblBarcode;
        private Infragistics.Win.Misc.UltraLabel lblPhone;
        private Infragistics.Win.Misc.UltraLabel _lblItemSummary;
        private Infragistics.Win.Misc.UltraLabel lblSubTotal;
        private Infragistics.Win.Misc.UltraLabel lblDisc;
        private Infragistics.Win.Misc.UltraLabel lblTaxAmt;
        private Infragistics.Win.Misc.UltraLabel lblRoundOff;
        private Infragistics.Win.Misc.UltraLabel _lblStatusBadge;
        private Infragistics.Win.Misc.UltraLabel _lblNetTotalBig;

        private Infragistics.Win.UltraWinEditors.UltraTextEditor _txtCustomer;
        private Infragistics.Win.Misc.UltraButton _btnCustomerF11;
        private Infragistics.Win.UltraWinEditors.UltraTextEditor _txtSalesman;
        private Infragistics.Win.Misc.UltraButton _btnSalesmanF6;
        private Infragistics.Win.UltraWinEditors.UltraComboEditor _cmbPaymode;
        private Infragistics.Win.UltraWinEditors.UltraPictureBox _pbxPaymode;
        private Infragistics.Win.UltraWinEditors.UltraTextEditor _txtQuotationNo;
        private Infragistics.Win.Misc.UltraButton _btnSearchQuote;
        private Infragistics.Win.UltraWinEditors.UltraDateTimeEditor _dtQuoteDate;
        private Infragistics.Win.UltraWinEditors.UltraDateTimeEditor _dtValidUntil;
        private Infragistics.Win.UltraWinEditors.UltraTextEditor _txtPhone;
        private Infragistics.Win.UltraWinEditors.UltraComboEditor _cmbTaxType;
        private Infragistics.Win.UltraWinEditors.UltraComboEditor _cmbPriceLevel;

        private Infragistics.Win.UltraWinEditors.UltraTextEditor _txtBarcodeSearch;
        private Infragistics.Win.Misc.UltraButton _btnItemLookup;
        private Infragistics.Win.Misc.UltraButton _btnRemoveRow;

        private Infragistics.Win.UltraWinGrid.UltraGrid _grid;
        private Infragistics.Win.Misc.UltraPanel gridFooterPanel;

        private Infragistics.Win.UltraWinEditors.UltraTextEditor _txtSubTotal;
        private Infragistics.Win.UltraWinEditors.UltraTextEditor _txtBillDiscPer;
        private Infragistics.Win.UltraWinEditors.UltraTextEditor _txtBillDiscAmt;
        private Infragistics.Win.UltraWinEditors.UltraTextEditor _txtTaxTotal;
        private Infragistics.Win.UltraWinEditors.UltraTextEditor _txtRoundOff;

        private Infragistics.Win.Misc.UltraButton _btnPrintPdf;
        private Infragistics.Win.Misc.UltraButton _btnConvertToInvoice;
        private Infragistics.Win.Misc.UltraButton _btnCancelQuote;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.headerPanel = new Infragistics.Win.Misc.UltraPanel();
            this.lblCustomer = new Infragistics.Win.Misc.UltraLabel();
            this._txtCustomer = new Infragistics.Win.UltraWinEditors.UltraTextEditor();
            this._btnCustomerF11 = new Infragistics.Win.Misc.UltraButton();
            this.lblSalesPerson = new Infragistics.Win.Misc.UltraLabel();
            this._txtSalesman = new Infragistics.Win.UltraWinEditors.UltraTextEditor();
            this._btnSalesmanF6 = new Infragistics.Win.Misc.UltraButton();
            this.lblPaymode = new Infragistics.Win.Misc.UltraLabel();
            this._cmbPaymode = new Infragistics.Win.UltraWinEditors.UltraComboEditor();
            this._pbxPaymode = new Infragistics.Win.UltraWinEditors.UltraPictureBox();
            this.lblDate = new Infragistics.Win.Misc.UltraLabel();
            this._dtQuoteDate = new Infragistics.Win.UltraWinEditors.UltraDateTimeEditor();
            this.lblValidUntil = new Infragistics.Win.Misc.UltraLabel();
            this._dtValidUntil = new Infragistics.Win.UltraWinEditors.UltraDateTimeEditor();
            this.lblTax = new Infragistics.Win.Misc.UltraLabel();
            this._cmbTaxType = new Infragistics.Win.UltraWinEditors.UltraComboEditor();
            this._lblStatusBadge = new Infragistics.Win.Misc.UltraLabel();

            this.itemBar = new Infragistics.Win.Misc.UltraPanel();
            this.lblBarcode = new Infragistics.Win.Misc.UltraLabel();
            this._txtBarcodeSearch = new Infragistics.Win.UltraWinEditors.UltraTextEditor();
            this._btnItemLookup = new Infragistics.Win.Misc.UltraButton();
            this._btnRemoveRow = new Infragistics.Win.Misc.UltraButton();
            this.lblPhone = new Infragistics.Win.Misc.UltraLabel();
            this._txtPhone = new Infragistics.Win.UltraWinEditors.UltraTextEditor();
            this._lblItemSummary = new Infragistics.Win.Misc.UltraLabel();

            this.bottomPanel = new Infragistics.Win.Misc.UltraPanel();
            this.lblQuoteNo = new Infragistics.Win.Misc.UltraLabel();
            this._txtQuotationNo = new Infragistics.Win.UltraWinEditors.UltraTextEditor();
            this._btnSearchQuote = new Infragistics.Win.Misc.UltraButton();
            this.lblPriceLevel = new Infragistics.Win.Misc.UltraLabel();
            this._cmbPriceLevel = new Infragistics.Win.UltraWinEditors.UltraComboEditor();
            this._btnPrintPdf = new Infragistics.Win.Misc.UltraButton();
            this._btnConvertToInvoice = new Infragistics.Win.Misc.UltraButton();
            this._btnCancelQuote = new Infragistics.Win.Misc.UltraButton();
            this.lblSubTotal = new Infragistics.Win.Misc.UltraLabel();
            this._txtSubTotal = new Infragistics.Win.UltraWinEditors.UltraTextEditor();
            this.lblTaxAmt = new Infragistics.Win.Misc.UltraLabel();
            this._txtTaxTotal = new Infragistics.Win.UltraWinEditors.UltraTextEditor();
            this.lblDisc = new Infragistics.Win.Misc.UltraLabel();
            this._txtBillDiscPer = new Infragistics.Win.UltraWinEditors.UltraTextEditor();
            this._txtBillDiscAmt = new Infragistics.Win.UltraWinEditors.UltraTextEditor();
            this.lblRoundOff = new Infragistics.Win.Misc.UltraLabel();
            this._txtRoundOff = new Infragistics.Win.UltraWinEditors.UltraTextEditor();
            this.netBox = new Infragistics.Win.Misc.UltraPanel();
            this.netBoxInner = new Infragistics.Win.Misc.UltraPanel();
            this._lblNetTotalBig = new Infragistics.Win.Misc.UltraLabel();

            this._grid = new Infragistics.Win.UltraWinGrid.UltraGrid();
            this.gridFooterPanel = new Infragistics.Win.Misc.UltraPanel();

            this.headerPanel.ClientArea.SuspendLayout();
            this.headerPanel.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this._txtCustomer)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this._txtSalesman)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this._cmbPaymode)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this._dtQuoteDate)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this._dtValidUntil)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this._cmbTaxType)).BeginInit();
            this.itemBar.ClientArea.SuspendLayout();
            this.itemBar.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this._txtBarcodeSearch)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this._txtPhone)).BeginInit();
            this.bottomPanel.ClientArea.SuspendLayout();
            this.bottomPanel.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this._txtQuotationNo)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this._cmbPriceLevel)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this._txtSubTotal)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this._txtTaxTotal)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this._txtBillDiscPer)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this._txtBillDiscAmt)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this._txtRoundOff)).BeginInit();
            this.netBox.ClientArea.SuspendLayout();
            this.netBox.SuspendLayout();
            this.netBoxInner.ClientArea.SuspendLayout();
            this.netBoxInner.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this._grid)).BeginInit();
            this.gridFooterPanel.ClientArea.SuspendLayout();
            this.gridFooterPanel.SuspendLayout();
            this.SuspendLayout();

            // 
            // headerPanel (IRS POS single-row clean header)
            // 
            this.headerPanel.Appearance.BackColor = System.Drawing.Color.FromArgb(169, 214, 240);
            this.headerPanel.Appearance.BackColor2 = System.Drawing.Color.FromArgb(150, 202, 234);
            this.headerPanel.Appearance.BackGradientStyle = Infragistics.Win.GradientStyle.Vertical;
            this.headerPanel.ClientArea.Controls.Add(this.lblCustomer);
            this.headerPanel.ClientArea.Controls.Add(this._txtCustomer);
            this.headerPanel.ClientArea.Controls.Add(this._btnCustomerF11);
            this.headerPanel.ClientArea.Controls.Add(this.lblSalesPerson);
            this.headerPanel.ClientArea.Controls.Add(this._txtSalesman);
            this.headerPanel.ClientArea.Controls.Add(this._btnSalesmanF6);
            this.headerPanel.ClientArea.Controls.Add(this.lblPaymode);
            this.headerPanel.ClientArea.Controls.Add(this._cmbPaymode);
            this.headerPanel.ClientArea.Controls.Add(this._pbxPaymode);
            this.headerPanel.ClientArea.Controls.Add(this.lblDate);
            this.headerPanel.ClientArea.Controls.Add(this._dtQuoteDate);
            this.headerPanel.ClientArea.Controls.Add(this.lblValidUntil);
            this.headerPanel.ClientArea.Controls.Add(this._dtValidUntil);
            this.headerPanel.ClientArea.Controls.Add(this.lblTax);
            this.headerPanel.ClientArea.Controls.Add(this._cmbTaxType);
            this.headerPanel.ClientArea.Controls.Add(this._lblStatusBadge);
            this.headerPanel.Dock = System.Windows.Forms.DockStyle.Top;
            this.headerPanel.Location = new System.Drawing.Point(0, 0);
            this.headerPanel.Name = "headerPanel";
            this.headerPanel.Size = new System.Drawing.Size(1000, 58);
            this.headerPanel.TabIndex = 0;
            this.headerPanel.UseAppStyling = false;
            this.headerPanel.UseOsThemes = Infragistics.Win.DefaultableBoolean.False;

            // lblCustomer ("Account" in IRS POS)
            this.lblCustomer.Appearance.FontData.BoldAsString = "True";
            this.lblCustomer.Appearance.ForeColor = System.Drawing.Color.FromArgb(15, 40, 70);
            this.lblCustomer.Location = new System.Drawing.Point(12, 6);
            this.lblCustomer.Name = "lblCustomer";
            this.lblCustomer.Size = new System.Drawing.Size(145, 17);
            this.lblCustomer.Text = "Account / Customer";
            this.lblCustomer.UseAppStyling = false;
            this.lblCustomer.UseOsThemes = Infragistics.Win.DefaultableBoolean.False;

            this._txtCustomer.Appearance.BackColor = System.Drawing.Color.White;
            this._txtCustomer.Appearance.BorderColor = System.Drawing.Color.FromArgb(120, 165, 210);
            this._txtCustomer.Location = new System.Drawing.Point(12, 24);
            this._txtCustomer.Name = "_txtCustomer";
            this._txtCustomer.Size = new System.Drawing.Size(158, 24);
            this._txtCustomer.TabIndex = 1;
            this._txtCustomer.Text = "DEFAULT CUSTOMER";
            this._txtCustomer.UseAppStyling = false;
            this._txtCustomer.UseOsThemes = Infragistics.Win.DefaultableBoolean.False;

            this._btnCustomerF11.Appearance.BackColor = System.Drawing.Color.FromArgb(18, 98, 175);
            this._btnCustomerF11.Appearance.FontData.BoldAsString = "True";
            this._btnCustomerF11.Appearance.ForeColor = System.Drawing.Color.White;
            this._btnCustomerF11.ButtonStyle = Infragistics.Win.UIElementButtonStyle.Flat;
            this._btnCustomerF11.Location = new System.Drawing.Point(173, 24);
            this._btnCustomerF11.Name = "_btnCustomerF11";
            this._btnCustomerF11.Size = new System.Drawing.Size(34, 24);
            this._btnCustomerF11.TabIndex = 2;
            this._btnCustomerF11.Text = "F11";
            this._btnCustomerF11.UseAppStyling = false;
            this._btnCustomerF11.UseOsThemes = Infragistics.Win.DefaultableBoolean.False;

            // Salesperson
            this.lblSalesPerson.Appearance.FontData.BoldAsString = "True";
            this.lblSalesPerson.Appearance.ForeColor = System.Drawing.Color.FromArgb(15, 40, 70);
            this.lblSalesPerson.Location = new System.Drawing.Point(216, 6);
            this.lblSalesPerson.Name = "lblSalesPerson";
            this.lblSalesPerson.Size = new System.Drawing.Size(85, 17);
            this.lblSalesPerson.Text = "Salesperson";
            this.lblSalesPerson.UseAppStyling = false;
            this.lblSalesPerson.UseOsThemes = Infragistics.Win.DefaultableBoolean.False;

            this._txtSalesman.Appearance.BackColor = System.Drawing.Color.White;
            this._txtSalesman.Appearance.BorderColor = System.Drawing.Color.FromArgb(120, 165, 210);
            this._txtSalesman.Location = new System.Drawing.Point(216, 24);
            this._txtSalesman.Name = "_txtSalesman";
            this._txtSalesman.ReadOnly = true;
            this._txtSalesman.Size = new System.Drawing.Size(102, 24);
            this._txtSalesman.TabIndex = 3;
            this._txtSalesman.UseAppStyling = false;
            this._txtSalesman.UseOsThemes = Infragistics.Win.DefaultableBoolean.False;

            this._btnSalesmanF6.Appearance.BackColor = System.Drawing.Color.FromArgb(18, 98, 175);
            this._btnSalesmanF6.Appearance.FontData.BoldAsString = "True";
            this._btnSalesmanF6.Appearance.ForeColor = System.Drawing.Color.White;
            this._btnSalesmanF6.ButtonStyle = Infragistics.Win.UIElementButtonStyle.Flat;
            this._btnSalesmanF6.Location = new System.Drawing.Point(321, 24);
            this._btnSalesmanF6.Name = "_btnSalesmanF6";
            this._btnSalesmanF6.Size = new System.Drawing.Size(32, 24);
            this._btnSalesmanF6.TabIndex = 4;
            this._btnSalesmanF6.Text = "F6";
            this._btnSalesmanF6.UseAppStyling = false;
            this._btnSalesmanF6.UseOsThemes = Infragistics.Win.DefaultableBoolean.False;

            // Payment Term (Cash / Credit)
            this.lblPaymode.Appearance.FontData.BoldAsString = "True";
            this.lblPaymode.Appearance.ForeColor = System.Drawing.Color.FromArgb(15, 40, 70);
            this.lblPaymode.Location = new System.Drawing.Point(362, 6);
            this.lblPaymode.Name = "lblPaymode";
            this.lblPaymode.Size = new System.Drawing.Size(96, 17);
            this.lblPaymode.Text = "Payment Term";
            this.lblPaymode.UseAppStyling = false;
            this.lblPaymode.UseOsThemes = Infragistics.Win.DefaultableBoolean.False;

            this._cmbPaymode.Appearance.BackColor = System.Drawing.Color.White;
            this._cmbPaymode.Appearance.BorderColor = System.Drawing.Color.FromArgb(120, 165, 210);
            this._cmbPaymode.DropDownStyle = Infragistics.Win.DropDownStyle.DropDownList;
            this._cmbPaymode.Location = new System.Drawing.Point(362, 24);
            this._cmbPaymode.Name = "_cmbPaymode";
            this._cmbPaymode.Size = new System.Drawing.Size(96, 24);
            this._cmbPaymode.TabIndex = 5;
            this._cmbPaymode.UseAppStyling = false;
            this._cmbPaymode.UseOsThemes = Infragistics.Win.DefaultableBoolean.False;

            // _pbxPaymode (Cash / Credit icon)
            this._pbxPaymode.BackColor = System.Drawing.Color.Transparent;
            this._pbxPaymode.BackColorInternal = System.Drawing.Color.Transparent;
            this._pbxPaymode.BorderShadowColor = System.Drawing.Color.Empty;
            this._pbxPaymode.Location = new System.Drawing.Point(464, 4);
            this._pbxPaymode.Name = "_pbxPaymode";
            this._pbxPaymode.Size = new System.Drawing.Size(50, 50);
            this._pbxPaymode.TabIndex = 12;

            // Quote Date
            this.lblDate.Appearance.FontData.BoldAsString = "True";
            this.lblDate.Appearance.ForeColor = System.Drawing.Color.FromArgb(15, 40, 70);
            this.lblDate.Location = new System.Drawing.Point(522, 6);
            this.lblDate.Name = "lblDate";
            this.lblDate.Size = new System.Drawing.Size(85, 17);
            this.lblDate.Text = "Quote Date";
            this.lblDate.UseAppStyling = false;
            this.lblDate.UseOsThemes = Infragistics.Win.DefaultableBoolean.False;

            this._dtQuoteDate.Appearance.BackColor = System.Drawing.Color.White;
            this._dtQuoteDate.Appearance.BorderColor = System.Drawing.Color.FromArgb(120, 165, 210);
            this._dtQuoteDate.FormatString = "dd-MM-yyyy";
            this._dtQuoteDate.Location = new System.Drawing.Point(522, 24);
            this._dtQuoteDate.Name = "_dtQuoteDate";
            this._dtQuoteDate.Size = new System.Drawing.Size(94, 24);
            this._dtQuoteDate.TabIndex = 6;
            this._dtQuoteDate.UseAppStyling = false;
            this._dtQuoteDate.UseOsThemes = Infragistics.Win.DefaultableBoolean.False;

            // Valid Until
            this.lblValidUntil.Appearance.FontData.BoldAsString = "True";
            this.lblValidUntil.Appearance.ForeColor = System.Drawing.Color.FromArgb(15, 40, 70);
            this.lblValidUntil.Location = new System.Drawing.Point(622, 6);
            this.lblValidUntil.Name = "lblValidUntil";
            this.lblValidUntil.Size = new System.Drawing.Size(75, 17);
            this.lblValidUntil.Text = "Valid Until";
            this.lblValidUntil.UseAppStyling = false;
            this.lblValidUntil.UseOsThemes = Infragistics.Win.DefaultableBoolean.False;

            this._dtValidUntil.Appearance.BackColor = System.Drawing.Color.White;
            this._dtValidUntil.Appearance.BorderColor = System.Drawing.Color.FromArgb(120, 165, 210);
            this._dtValidUntil.FormatString = "dd-MM-yyyy";
            this._dtValidUntil.Location = new System.Drawing.Point(622, 24);
            this._dtValidUntil.Name = "_dtValidUntil";
            this._dtValidUntil.Size = new System.Drawing.Size(94, 24);
            this._dtValidUntil.TabIndex = 7;
            this._dtValidUntil.UseAppStyling = false;
            this._dtValidUntil.UseOsThemes = Infragistics.Win.DefaultableBoolean.False;

            // Tax Mode
            this.lblTax.Appearance.FontData.BoldAsString = "True";
            this.lblTax.Appearance.ForeColor = System.Drawing.Color.FromArgb(15, 40, 70);
            this.lblTax.Location = new System.Drawing.Point(722, 6);
            this.lblTax.Name = "lblTax";
            this.lblTax.Size = new System.Drawing.Size(65, 17);
            this.lblTax.Text = "Tax Mode";
            this.lblTax.UseAppStyling = false;
            this.lblTax.UseOsThemes = Infragistics.Win.DefaultableBoolean.False;

            this._cmbTaxType.Appearance.BackColor = System.Drawing.Color.White;
            this._cmbTaxType.Appearance.BorderColor = System.Drawing.Color.FromArgb(120, 165, 210);
            this._cmbTaxType.DropDownStyle = Infragistics.Win.DropDownStyle.DropDownList;
            this._cmbTaxType.Location = new System.Drawing.Point(722, 24);
            this._cmbTaxType.Name = "_cmbTaxType";
            this._cmbTaxType.Size = new System.Drawing.Size(72, 24);
            this._cmbTaxType.TabIndex = 8;
            this._cmbTaxType.UseAppStyling = false;
            this._cmbTaxType.UseOsThemes = Infragistics.Win.DefaultableBoolean.False;

            // Status Badge
            this._lblStatusBadge.Appearance.BackColor = System.Drawing.Color.FromArgb(28, 102, 185);
            this._lblStatusBadge.Appearance.FontData.BoldAsString = "True";
            this._lblStatusBadge.Appearance.ForeColor = System.Drawing.Color.White;
            this._lblStatusBadge.Appearance.TextHAlign = Infragistics.Win.HAlign.Center;
            this._lblStatusBadge.Appearance.TextVAlign = Infragistics.Win.VAlign.Middle;
            this._lblStatusBadge.Location = new System.Drawing.Point(842, 23);
            this._lblStatusBadge.Name = "_lblStatusBadge";
            this._lblStatusBadge.Size = new System.Drawing.Size(146, 25);
            this._lblStatusBadge.Text = "STATUS: OPEN";
            this._lblStatusBadge.UseAppStyling = false;
            this._lblStatusBadge.UseOsThemes = Infragistics.Win.DefaultableBoolean.False;

            // 
            // itemBar (Barcode + F7 + Remove + Phone)
            // 
            this.itemBar.Appearance.BackColor = System.Drawing.Color.FromArgb(150, 202, 234);
            this.itemBar.ClientArea.Controls.Add(this.lblBarcode);
            this.itemBar.ClientArea.Controls.Add(this._txtBarcodeSearch);
            this.itemBar.ClientArea.Controls.Add(this._btnItemLookup);
            this.itemBar.ClientArea.Controls.Add(this._btnRemoveRow);
            this.itemBar.ClientArea.Controls.Add(this.lblPhone);
            this.itemBar.ClientArea.Controls.Add(this._txtPhone);
            this.itemBar.ClientArea.Controls.Add(this._lblItemSummary);
            this.itemBar.Dock = System.Windows.Forms.DockStyle.Top;
            this.itemBar.Location = new System.Drawing.Point(0, 58);
            this.itemBar.Name = "itemBar";
            this.itemBar.Size = new System.Drawing.Size(1000, 38);
            this.itemBar.TabIndex = 1;
            this.itemBar.UseAppStyling = false;
            this.itemBar.UseOsThemes = Infragistics.Win.DefaultableBoolean.False;

            this.lblBarcode.Appearance.FontData.BoldAsString = "True";
            this.lblBarcode.Appearance.FontData.SizeInPoints = 10F;
            this.lblBarcode.Appearance.ForeColor = System.Drawing.Color.FromArgb(15, 40, 70);
            this.lblBarcode.Location = new System.Drawing.Point(12, 10);
            this.lblBarcode.Name = "lblBarcode";
            this.lblBarcode.Size = new System.Drawing.Size(65, 18);
            this.lblBarcode.Text = "Barcode";
            this.lblBarcode.UseAppStyling = false;
            this.lblBarcode.UseOsThemes = Infragistics.Win.DefaultableBoolean.False;

            this._txtBarcodeSearch.Appearance.BackColor = System.Drawing.Color.FromArgb(255, 252, 235);
            this._txtBarcodeSearch.Appearance.BorderColor = System.Drawing.Color.FromArgb(120, 165, 210);
            this._txtBarcodeSearch.Location = new System.Drawing.Point(82, 7);
            this._txtBarcodeSearch.Name = "_txtBarcodeSearch";
            this._txtBarcodeSearch.Size = new System.Drawing.Size(260, 24);
            this._txtBarcodeSearch.TabIndex = 0;
            this._txtBarcodeSearch.UseAppStyling = false;
            this._txtBarcodeSearch.UseOsThemes = Infragistics.Win.DefaultableBoolean.False;

            this._btnItemLookup.Appearance.BackColor = System.Drawing.Color.FromArgb(18, 98, 175);
            this._btnItemLookup.Appearance.FontData.BoldAsString = "True";
            this._btnItemLookup.Appearance.ForeColor = System.Drawing.Color.White;
            this._btnItemLookup.ButtonStyle = Infragistics.Win.UIElementButtonStyle.Flat;
            this._btnItemLookup.Location = new System.Drawing.Point(346, 7);
            this._btnItemLookup.Name = "_btnItemLookup";
            this._btnItemLookup.Size = new System.Drawing.Size(38, 24);
            this._btnItemLookup.TabIndex = 1;
            this._btnItemLookup.Text = "F7";
            this._btnItemLookup.UseAppStyling = false;
            this._btnItemLookup.UseOsThemes = Infragistics.Win.DefaultableBoolean.False;

            this._btnRemoveRow.Appearance.BackColor = System.Drawing.Color.FromArgb(185, 50, 50);
            this._btnRemoveRow.Appearance.FontData.BoldAsString = "True";
            this._btnRemoveRow.Appearance.ForeColor = System.Drawing.Color.White;
            this._btnRemoveRow.ButtonStyle = Infragistics.Win.UIElementButtonStyle.Flat;
            this._btnRemoveRow.Location = new System.Drawing.Point(392, 7);
            this._btnRemoveRow.Name = "_btnRemoveRow";
            this._btnRemoveRow.Size = new System.Drawing.Size(96, 24);
            this._btnRemoveRow.TabIndex = 2;
            this._btnRemoveRow.Text = "Remove Row";
            this._btnRemoveRow.UseAppStyling = false;
            this._btnRemoveRow.UseOsThemes = Infragistics.Win.DefaultableBoolean.False;

            this.lblPhone.Appearance.FontData.BoldAsString = "True";
            this.lblPhone.Appearance.ForeColor = System.Drawing.Color.FromArgb(15, 40, 70);
            this.lblPhone.Location = new System.Drawing.Point(502, 10);
            this.lblPhone.Name = "lblPhone";
            this.lblPhone.Size = new System.Drawing.Size(48, 18);
            this.lblPhone.Text = "Phone:";
            this.lblPhone.UseAppStyling = false;
            this.lblPhone.UseOsThemes = Infragistics.Win.DefaultableBoolean.False;

            this._txtPhone.Appearance.BackColor = System.Drawing.Color.White;
            this._txtPhone.Appearance.BorderColor = System.Drawing.Color.FromArgb(120, 165, 210);
            this._txtPhone.Location = new System.Drawing.Point(552, 7);
            this._txtPhone.Name = "_txtPhone";
            this._txtPhone.Size = new System.Drawing.Size(140, 24);
            this._txtPhone.TabIndex = 3;
            this._txtPhone.UseAppStyling = false;
            this._txtPhone.UseOsThemes = Infragistics.Win.DefaultableBoolean.False;

            this._lblItemSummary.Appearance.FontData.BoldAsString = "True";
            this._lblItemSummary.Appearance.ForeColor = System.Drawing.Color.FromArgb(15, 45, 85);
            this._lblItemSummary.Appearance.TextHAlign = Infragistics.Win.HAlign.Right;
            this._lblItemSummary.Location = new System.Drawing.Point(750, 10);
            this._lblItemSummary.Name = "_lblItemSummary";
            this._lblItemSummary.Size = new System.Drawing.Size(238, 18);
            this._lblItemSummary.Text = "Items: 0  |  Qty: 0.00";
            this._lblItemSummary.UseAppStyling = false;
            this._lblItemSummary.UseOsThemes = Infragistics.Win.DefaultableBoolean.False;

            // 
            // bottomPanel (IRS POS footer: Quotation No + F3, Price Level, Totals, Red LCD Net Total)
            // 
            this.bottomPanel.Appearance.BackColor = System.Drawing.Color.FromArgb(150, 202, 234);
            this.bottomPanel.Appearance.BackColor2 = System.Drawing.Color.FromArgb(169, 214, 240);
            this.bottomPanel.Appearance.BackGradientStyle = Infragistics.Win.GradientStyle.Vertical;
            this.bottomPanel.ClientArea.Controls.Add(this.lblQuoteNo);
            this.bottomPanel.ClientArea.Controls.Add(this._txtQuotationNo);
            this.bottomPanel.ClientArea.Controls.Add(this._btnSearchQuote);
            this.bottomPanel.ClientArea.Controls.Add(this.lblPriceLevel);
            this.bottomPanel.ClientArea.Controls.Add(this._cmbPriceLevel);
            this.bottomPanel.ClientArea.Controls.Add(this._btnPrintPdf);
            this.bottomPanel.ClientArea.Controls.Add(this._btnConvertToInvoice);
            this.bottomPanel.ClientArea.Controls.Add(this._btnCancelQuote);
            this.bottomPanel.ClientArea.Controls.Add(this.lblSubTotal);
            this.bottomPanel.ClientArea.Controls.Add(this._txtSubTotal);
            this.bottomPanel.ClientArea.Controls.Add(this.lblTaxAmt);
            this.bottomPanel.ClientArea.Controls.Add(this._txtTaxTotal);
            this.bottomPanel.ClientArea.Controls.Add(this.lblDisc);
            this.bottomPanel.ClientArea.Controls.Add(this._txtBillDiscPer);
            this.bottomPanel.ClientArea.Controls.Add(this._txtBillDiscAmt);
            this.bottomPanel.ClientArea.Controls.Add(this.lblRoundOff);
            this.bottomPanel.ClientArea.Controls.Add(this._txtRoundOff);
            this.bottomPanel.ClientArea.Controls.Add(this.netBox);
            this.bottomPanel.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.bottomPanel.Location = new System.Drawing.Point(0, 442);
            this.bottomPanel.Name = "bottomPanel";
            this.bottomPanel.Size = new System.Drawing.Size(1000, 98);
            this.bottomPanel.TabIndex = 2;
            this.bottomPanel.UseAppStyling = false;
            this.bottomPanel.UseOsThemes = Infragistics.Win.DefaultableBoolean.False;

            // Left: Quotation No + F3, Price Level, Action buttons
            this.lblQuoteNo.Appearance.FontData.BoldAsString = "True";
            this.lblQuoteNo.Appearance.ForeColor = System.Drawing.Color.FromArgb(15, 40, 70);
            this.lblQuoteNo.Location = new System.Drawing.Point(12, 8);
            this.lblQuoteNo.Name = "lblQuoteNo";
            this.lblQuoteNo.Size = new System.Drawing.Size(95, 17);
            this.lblQuoteNo.Text = "Quotation No.";
            this.lblQuoteNo.UseAppStyling = false;
            this.lblQuoteNo.UseOsThemes = Infragistics.Win.DefaultableBoolean.False;

            this._txtQuotationNo.Appearance.BackColor = System.Drawing.Color.FromArgb(255, 250, 225);
            this._txtQuotationNo.Appearance.BorderColor = System.Drawing.Color.FromArgb(120, 165, 210);
            this._txtQuotationNo.Appearance.FontData.BoldAsString = "True";
            this._txtQuotationNo.Location = new System.Drawing.Point(12, 27);
            this._txtQuotationNo.Name = "_txtQuotationNo";
            this._txtQuotationNo.ReadOnly = true;
            this._txtQuotationNo.Size = new System.Drawing.Size(92, 24);
            this._txtQuotationNo.Text = "QT-1";
            this._txtQuotationNo.UseAppStyling = false;
            this._txtQuotationNo.UseOsThemes = Infragistics.Win.DefaultableBoolean.False;

            this._btnSearchQuote.Appearance.BackColor = System.Drawing.Color.FromArgb(18, 98, 175);
            this._btnSearchQuote.Appearance.FontData.BoldAsString = "True";
            this._btnSearchQuote.Appearance.ForeColor = System.Drawing.Color.White;
            this._btnSearchQuote.ButtonStyle = Infragistics.Win.UIElementButtonStyle.Flat;
            this._btnSearchQuote.Location = new System.Drawing.Point(107, 27);
            this._btnSearchQuote.Name = "_btnSearchQuote";
            this._btnSearchQuote.Size = new System.Drawing.Size(34, 24);
            this._btnSearchQuote.Text = "F3";
            this._btnSearchQuote.UseAppStyling = false;
            this._btnSearchQuote.UseOsThemes = Infragistics.Win.DefaultableBoolean.False;

            this.lblPriceLevel.Appearance.FontData.BoldAsString = "True";
            this.lblPriceLevel.Appearance.ForeColor = System.Drawing.Color.FromArgb(15, 40, 70);
            this.lblPriceLevel.Location = new System.Drawing.Point(156, 8);
            this.lblPriceLevel.Name = "lblPriceLevel";
            this.lblPriceLevel.Size = new System.Drawing.Size(80, 17);
            this.lblPriceLevel.Text = "Price Level";
            this.lblPriceLevel.UseAppStyling = false;
            this.lblPriceLevel.UseOsThemes = Infragistics.Win.DefaultableBoolean.False;

            this._cmbPriceLevel.Appearance.BackColor = System.Drawing.Color.White;
            this._cmbPriceLevel.Appearance.BorderColor = System.Drawing.Color.FromArgb(120, 165, 210);
            this._cmbPriceLevel.DropDownStyle = Infragistics.Win.DropDownStyle.DropDownList;
            this._cmbPriceLevel.Location = new System.Drawing.Point(156, 27);
            this._cmbPriceLevel.Name = "_cmbPriceLevel";
            this._cmbPriceLevel.Size = new System.Drawing.Size(128, 24);
            this._cmbPriceLevel.UseAppStyling = false;
            this._cmbPriceLevel.UseOsThemes = Infragistics.Win.DefaultableBoolean.False;

            this._btnPrintPdf.Appearance.BackColor = System.Drawing.Color.FromArgb(18, 98, 175);
            this._btnPrintPdf.Appearance.FontData.BoldAsString = "True";
            this._btnPrintPdf.Appearance.ForeColor = System.Drawing.Color.White;
            this._btnPrintPdf.ButtonStyle = Infragistics.Win.UIElementButtonStyle.Flat;
            this._btnPrintPdf.Location = new System.Drawing.Point(12, 60);
            this._btnPrintPdf.Name = "_btnPrintPdf";
            this._btnPrintPdf.Size = new System.Drawing.Size(110, 28);
            this._btnPrintPdf.Text = "Print / PDF";
            this._btnPrintPdf.UseAppStyling = false;
            this._btnPrintPdf.UseOsThemes = Infragistics.Win.DefaultableBoolean.False;

            this._btnConvertToInvoice.Appearance.BackColor = System.Drawing.Color.FromArgb(210, 105, 15);
            this._btnConvertToInvoice.Appearance.FontData.BoldAsString = "True";
            this._btnConvertToInvoice.Appearance.ForeColor = System.Drawing.Color.White;
            this._btnConvertToInvoice.ButtonStyle = Infragistics.Win.UIElementButtonStyle.Flat;
            this._btnConvertToInvoice.Location = new System.Drawing.Point(128, 60);
            this._btnConvertToInvoice.Name = "_btnConvertToInvoice";
            this._btnConvertToInvoice.Size = new System.Drawing.Size(148, 28);
            this._btnConvertToInvoice.Text = "Convert to Invoice";
            this._btnConvertToInvoice.UseAppStyling = false;
            this._btnConvertToInvoice.UseOsThemes = Infragistics.Win.DefaultableBoolean.False;

            this._btnCancelQuote.Appearance.BackColor = System.Drawing.Color.FromArgb(180, 45, 45);
            this._btnCancelQuote.Appearance.FontData.BoldAsString = "True";
            this._btnCancelQuote.Appearance.ForeColor = System.Drawing.Color.White;
            this._btnCancelQuote.ButtonStyle = Infragistics.Win.UIElementButtonStyle.Flat;
            this._btnCancelQuote.Location = new System.Drawing.Point(282, 60);
            this._btnCancelQuote.Name = "_btnCancelQuote";
            this._btnCancelQuote.Size = new System.Drawing.Size(108, 28);
            this._btnCancelQuote.Text = "Cancel Quote";
            this._btnCancelQuote.UseAppStyling = false;
            this._btnCancelQuote.UseOsThemes = Infragistics.Win.DefaultableBoolean.False;

            // Right side: Subtotal / Tax / Disc$ / Rounding + Red LCD Net Box
            this.lblSubTotal.Appearance.FontData.BoldAsString = "True";
            this.lblSubTotal.Appearance.ForeColor = System.Drawing.Color.FromArgb(15, 40, 70);
            this.lblSubTotal.Appearance.TextHAlign = Infragistics.Win.HAlign.Right;
            this.lblSubTotal.Location = new System.Drawing.Point(568, 10);
            this.lblSubTotal.Name = "lblSubTotal";
            this.lblSubTotal.Size = new System.Drawing.Size(80, 18);
            this.lblSubTotal.Text = "Subtotal(EX)";
            this.lblSubTotal.UseAppStyling = false;
            this.lblSubTotal.UseOsThemes = Infragistics.Win.DefaultableBoolean.False;

            this._txtSubTotal.Appearance.BackColor = System.Drawing.Color.White;
            this._txtSubTotal.Appearance.BorderColor = System.Drawing.Color.FromArgb(120, 165, 210);
            this._txtSubTotal.Appearance.FontData.BoldAsString = "True";
            this._txtSubTotal.Appearance.TextHAlign = Infragistics.Win.HAlign.Right;
            this._txtSubTotal.Location = new System.Drawing.Point(652, 7);
            this._txtSubTotal.Name = "_txtSubTotal";
            this._txtSubTotal.ReadOnly = true;
            this._txtSubTotal.Size = new System.Drawing.Size(96, 24);
            this._txtSubTotal.Text = "0.00";
            this._txtSubTotal.UseAppStyling = false;
            this._txtSubTotal.UseOsThemes = Infragistics.Win.DefaultableBoolean.False;

            this.lblTaxAmt.Appearance.FontData.BoldAsString = "True";
            this.lblTaxAmt.Appearance.ForeColor = System.Drawing.Color.FromArgb(15, 40, 70);
            this.lblTaxAmt.Appearance.TextHAlign = Infragistics.Win.HAlign.Right;
            this.lblTaxAmt.Location = new System.Drawing.Point(568, 38);
            this.lblTaxAmt.Name = "lblTaxAmt";
            this.lblTaxAmt.Size = new System.Drawing.Size(80, 18);
            this.lblTaxAmt.Text = "Tax";
            this.lblTaxAmt.UseAppStyling = false;
            this.lblTaxAmt.UseOsThemes = Infragistics.Win.DefaultableBoolean.False;

            this._txtTaxTotal.Appearance.BackColor = System.Drawing.Color.White;
            this._txtTaxTotal.Appearance.BorderColor = System.Drawing.Color.FromArgb(120, 165, 210);
            this._txtTaxTotal.Appearance.FontData.BoldAsString = "True";
            this._txtTaxTotal.Appearance.TextHAlign = Infragistics.Win.HAlign.Right;
            this._txtTaxTotal.Location = new System.Drawing.Point(652, 35);
            this._txtTaxTotal.Name = "_txtTaxTotal";
            this._txtTaxTotal.ReadOnly = true;
            this._txtTaxTotal.Size = new System.Drawing.Size(96, 24);
            this._txtTaxTotal.Text = "0.00";
            this._txtTaxTotal.UseAppStyling = false;
            this._txtTaxTotal.UseOsThemes = Infragistics.Win.DefaultableBoolean.False;

            this.lblDisc.Appearance.FontData.BoldAsString = "True";
            this.lblDisc.Appearance.ForeColor = System.Drawing.Color.FromArgb(15, 40, 70);
            this.lblDisc.Appearance.TextHAlign = Infragistics.Win.HAlign.Right;
            this.lblDisc.Location = new System.Drawing.Point(568, 66);
            this.lblDisc.Name = "lblDisc";
            this.lblDisc.Size = new System.Drawing.Size(80, 18);
            this.lblDisc.Text = "Disc%";
            this.lblDisc.UseAppStyling = false;
            this.lblDisc.UseOsThemes = Infragistics.Win.DefaultableBoolean.False;

            this._txtBillDiscPer.Appearance.BackColor = System.Drawing.Color.White;
            this._txtBillDiscPer.Appearance.BorderColor = System.Drawing.Color.FromArgb(120, 165, 210);
            this._txtBillDiscPer.Appearance.FontData.BoldAsString = "True";
            this._txtBillDiscPer.Appearance.TextHAlign = Infragistics.Win.HAlign.Right;
            this._txtBillDiscPer.Location = new System.Drawing.Point(652, 63);
            this._txtBillDiscPer.Name = "_txtBillDiscPer";
            this._txtBillDiscPer.Size = new System.Drawing.Size(36, 24);
            this._txtBillDiscPer.Text = "0";
            this._txtBillDiscPer.UseAppStyling = false;
            this._txtBillDiscPer.UseOsThemes = Infragistics.Win.DefaultableBoolean.False;

            this._txtBillDiscAmt.Appearance.BackColor = System.Drawing.Color.White;
            this._txtBillDiscAmt.Appearance.BorderColor = System.Drawing.Color.FromArgb(120, 165, 210);
            this._txtBillDiscAmt.Appearance.FontData.BoldAsString = "True";
            this._txtBillDiscAmt.Appearance.TextHAlign = Infragistics.Win.HAlign.Right;
            this._txtBillDiscAmt.Location = new System.Drawing.Point(691, 63);
            this._txtBillDiscAmt.Name = "_txtBillDiscAmt";
            this._txtBillDiscAmt.Size = new System.Drawing.Size(57, 24);
            this._txtBillDiscAmt.Text = "0.00";
            this._txtBillDiscAmt.UseAppStyling = false;
            this._txtBillDiscAmt.UseOsThemes = Infragistics.Win.DefaultableBoolean.False;

            this.lblRoundOff.Appearance.FontData.BoldAsString = "True";
            this.lblRoundOff.Appearance.ForeColor = System.Drawing.Color.FromArgb(15, 40, 70);
            this.lblRoundOff.Appearance.TextHAlign = Infragistics.Win.HAlign.Right;
            this.lblRoundOff.Location = new System.Drawing.Point(758, 10);
            this.lblRoundOff.Name = "lblRoundOff";
            this.lblRoundOff.Size = new System.Drawing.Size(64, 18);
            this.lblRoundOff.Text = "Rounding";
            this.lblRoundOff.UseAppStyling = false;
            this.lblRoundOff.UseOsThemes = Infragistics.Win.DefaultableBoolean.False;

            this._txtRoundOff.Appearance.BackColor = System.Drawing.Color.White;
            this._txtRoundOff.Appearance.BorderColor = System.Drawing.Color.FromArgb(120, 165, 210);
            this._txtRoundOff.Appearance.FontData.BoldAsString = "True";
            this._txtRoundOff.Appearance.TextHAlign = Infragistics.Win.HAlign.Right;
            this._txtRoundOff.Location = new System.Drawing.Point(826, 7);
            this._txtRoundOff.Name = "_txtRoundOff";
            this._txtRoundOff.Size = new System.Drawing.Size(162, 24);
            this._txtRoundOff.Text = "0.00";
            this._txtRoundOff.UseAppStyling = false;
            this._txtRoundOff.UseOsThemes = Infragistics.Win.DefaultableBoolean.False;

            // netBox (exact Sales Invoice LCD style)
            this.netBox.Appearance.ForeColor = System.Drawing.Color.Black;
            this.netBox.BorderStyle = Infragistics.Win.UIElementBorderStyle.Rounded3;
            this.netBox.ClientArea.Controls.Add(this.netBoxInner);
            this.netBox.Location = new System.Drawing.Point(754, 34);
            this.netBox.Name = "netBox";
            this.netBox.Size = new System.Drawing.Size(234, 58);
            this.netBox.UseAppStyling = false;
            this.netBox.UseOsThemes = Infragistics.Win.DefaultableBoolean.False;

            this.netBoxInner.Appearance.BackColor = System.Drawing.Color.Maroon;
            this.netBoxInner.Appearance.BackColor2 = System.Drawing.Color.FromArgb(255, 128, 0);
            this.netBoxInner.Appearance.BackGradientStyle = Infragistics.Win.GradientStyle.GlassTop50;
            this.netBoxInner.Appearance.BorderColor = System.Drawing.Color.White;
            this.netBoxInner.Appearance.ForegroundAlpha = Infragistics.Win.Alpha.UseAlphaLevel;
            this.netBoxInner.BorderStyle = Infragistics.Win.UIElementBorderStyle.Solid;
            this.netBoxInner.ClientArea.Controls.Add(this._lblNetTotalBig);
            this.netBoxInner.Dock = System.Windows.Forms.DockStyle.Fill;
            this.netBoxInner.ForeColor = System.Drawing.Color.Beige;
            this.netBoxInner.Location = new System.Drawing.Point(0, 0);
            this.netBoxInner.Name = "netBoxInner";
            this.netBoxInner.Size = new System.Drawing.Size(230, 54);
            this.netBoxInner.UseAppStyling = false;
            this.netBoxInner.UseOsThemes = Infragistics.Win.DefaultableBoolean.False;

            this._lblNetTotalBig.Appearance.BackColor = System.Drawing.Color.Transparent;
            this._lblNetTotalBig.Appearance.ForeColor = System.Drawing.Color.Beige;
            this._lblNetTotalBig.Appearance.TextHAlign = Infragistics.Win.HAlign.Center;
            this._lblNetTotalBig.Appearance.TextVAlign = Infragistics.Win.VAlign.Middle;
            this._lblNetTotalBig.Dock = System.Windows.Forms.DockStyle.Fill;
            this._lblNetTotalBig.Font = new System.Drawing.Font("DS-Digital", 32F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this._lblNetTotalBig.Location = new System.Drawing.Point(0, 0);
            this._lblNetTotalBig.Name = "_lblNetTotalBig";
            this._lblNetTotalBig.Size = new System.Drawing.Size(228, 52);
            this._lblNetTotalBig.Text = "0.00";
            this._lblNetTotalBig.UseAppStyling = false;
            this._lblNetTotalBig.UseOsThemes = Infragistics.Win.DefaultableBoolean.False;

            // 
            // _grid
            // 
            this._grid.Dock = System.Windows.Forms.DockStyle.Fill;
            this._grid.Location = new System.Drawing.Point(0, 96);
            this._grid.Name = "_grid";
            this._grid.Size = new System.Drawing.Size(1000, 346);
            this._grid.TabIndex = 3;
            this._grid.UseAppStyling = false;
            this._grid.UseOsThemes = Infragistics.Win.DefaultableBoolean.False;

            // 
            // gridFooterPanel
            // 
            this.gridFooterPanel.Appearance.BackColor = System.Drawing.Color.FromArgb(0, 122, 204);
            this.gridFooterPanel.Appearance.BackColor2 = System.Drawing.Color.FromArgb(0, 102, 184);
            this.gridFooterPanel.Appearance.BackGradientStyle = Infragistics.Win.GradientStyle.Vertical;
            this.gridFooterPanel.Appearance.FontData.BoldAsString = "True";
            this.gridFooterPanel.Appearance.ForeColor = System.Drawing.Color.White;
            this.gridFooterPanel.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.gridFooterPanel.Location = new System.Drawing.Point(0, 408);
            this.gridFooterPanel.Name = "gridFooterPanel";
            this.gridFooterPanel.Size = new System.Drawing.Size(1000, 26);
            this.gridFooterPanel.TabIndex = 4;
            this.gridFooterPanel.UseAppStyling = false;
            this.gridFooterPanel.UseOsThemes = Infragistics.Win.DefaultableBoolean.False;

            // 
            // FrmSalesQuotation
            // 
            this.BackColor = System.Drawing.Color.FromArgb(169, 214, 240);
            this.ClientSize = new System.Drawing.Size(1000, 540);
            this.Controls.Add(this._grid);
            this.Controls.Add(this.gridFooterPanel);
            this.Controls.Add(this.itemBar);
            this.Controls.Add(this.headerPanel);
            this.Controls.Add(this.bottomPanel);
            this.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.KeyPreview = true;
            this.Name = "FrmSalesQuotation";
            this.Text = "Sales Quotation";

            this.headerPanel.ClientArea.ResumeLayout(false);
            this.headerPanel.ClientArea.PerformLayout();
            this.headerPanel.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this._txtCustomer)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this._txtSalesman)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this._cmbPaymode)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this._dtQuoteDate)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this._dtValidUntil)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this._cmbTaxType)).EndInit();
            this.itemBar.ClientArea.ResumeLayout(false);
            this.itemBar.ClientArea.PerformLayout();
            this.itemBar.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this._txtBarcodeSearch)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this._txtPhone)).EndInit();
            this.bottomPanel.ClientArea.ResumeLayout(false);
            this.bottomPanel.ClientArea.PerformLayout();
            this.bottomPanel.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this._txtQuotationNo)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this._cmbPriceLevel)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this._txtSubTotal)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this._txtTaxTotal)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this._txtBillDiscPer)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this._txtBillDiscAmt)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this._txtRoundOff)).EndInit();
            this.netBoxInner.ClientArea.ResumeLayout(false);
            this.netBoxInner.ResumeLayout(false);
            this.netBox.ClientArea.ResumeLayout(false);
            this.netBox.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this._grid)).EndInit();
            this.gridFooterPanel.ClientArea.ResumeLayout(false);
            this.gridFooterPanel.ResumeLayout(false);
            this.ResumeLayout(false);
        }
    }
}
