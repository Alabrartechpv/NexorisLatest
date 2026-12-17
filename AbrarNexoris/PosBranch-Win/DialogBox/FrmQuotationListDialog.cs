using Infragistics.Win;
using Infragistics.Win.Misc;
using Infragistics.Win.UltraWinEditors;
using Infragistics.Win.UltraWinGrid;
using ModelClass;
using ModelClass.TransactionModels;
using Repository.TransactionRepository;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace PosBranch_Win.DialogBox
{
    public class FrmQuotationListDialog : Form
    {
        private readonly bool _openOnly;
        private readonly SalesQuotationRepository _repo = new SalesQuotationRepository();

        private UltraDateTimeEditor _dtFrom;
        private UltraDateTimeEditor _dtTo;
        private UltraComboEditor _cmbStatus;
        private UltraTextEditor _txtSearch;
        private UltraButton _btnSearch;
        private UltraGrid _grid;
        private UltraButton _btnSelect;
        private UltraButton _btnCancel;
        private UltraLabel _lblCount;

        public int SelectedQuotationId { get; private set; }

        public FrmQuotationListDialog(bool openOnly = false)
        {
            _openOnly = openOnly;
            InitializeUi();
            LoadQuotations();
        }

        private void InitializeUi()
        {
            Text = _openOnly ? "Load Open Sales Quotation" : "Sales Quotation List";
            Size = new Size(940, 540);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = Color.WhiteSmoke;
            Font = new Font("Segoe UI", 9F);
            KeyPreview = true;

            var topPanel = new UltraPanel
            {
                Dock = DockStyle.Top,
                Height = 48,
                UseAppStyling = false,
                UseOsThemes = DefaultableBoolean.False,
                BorderStyle = UIElementBorderStyle.Solid
            };
            topPanel.Appearance.BackColor = Color.White;
            topPanel.Appearance.BackColor2 = Color.FromArgb(235, 242, 250);
            topPanel.Appearance.BackGradientStyle = GradientStyle.Vertical;
            topPanel.Appearance.BorderColor = Color.FromArgb(180, 200, 225);

            topPanel.ClientArea.Controls.Add(MakeLbl("From:", 10, 15, 42));
            _dtFrom = new UltraDateTimeEditor
            {
                Location = new Point(54, 11),
                Size = new Size(105, 25),
                FormatString = "dd-MM-yyyy",
                DateTime = DateTime.Today.AddMonths(-1),
                UseAppStyling = false,
                UseOsThemes = DefaultableBoolean.False
            };

            topPanel.ClientArea.Controls.Add(MakeLbl("To:", 168, 15, 28));
            _dtTo = new UltraDateTimeEditor
            {
                Location = new Point(198, 11),
                Size = new Size(105, 25),
                FormatString = "dd-MM-yyyy",
                DateTime = DateTime.Today,
                UseAppStyling = false,
                UseOsThemes = DefaultableBoolean.False
            };

            topPanel.ClientArea.Controls.Add(MakeLbl("Status:", 312, 15, 48));
            _cmbStatus = new UltraComboEditor
            {
                Location = new Point(362, 11),
                Size = new Size(105, 25),
                DropDownStyle = DropDownStyle.DropDownList,
                UseAppStyling = false,
                UseOsThemes = DefaultableBoolean.False
            };
            _cmbStatus.Items.Add("All");
            _cmbStatus.Items.Add("Open");
            _cmbStatus.Items.Add("Converted");
            _cmbStatus.Items.Add("Expired");
            _cmbStatus.Items.Add("Cancelled");
            _cmbStatus.SelectedIndex = _openOnly ? 1 : 0;
            _cmbStatus.Enabled = !_openOnly;
            _cmbStatus.ValueChanged += (s, e) => LoadQuotations();

            topPanel.ClientArea.Controls.Add(MakeLbl("Search:", 476, 15, 52));
            _txtSearch = new UltraTextEditor
            {
                Location = new Point(530, 11),
                Size = new Size(295, 25),
                UseAppStyling = false,
                UseOsThemes = DefaultableBoolean.False
            };
            _txtSearch.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    LoadQuotations();
                }
                else if (e.KeyCode == Keys.Down && _grid.Rows.Count > 0)
                {
                    _grid.Focus();
                    _grid.ActiveRow = _grid.Rows[0];
                }
            };

            _btnSearch = MakeStyledButton("Find", 834, 10, 82, 27, Color.FromArgb(0, 95, 175));
            _btnSearch.Click += (s, e) => LoadQuotations();

            topPanel.ClientArea.Controls.AddRange(new Control[]
            {
                _dtFrom, _dtTo, _cmbStatus, _txtSearch, _btnSearch
            });

            var bottomPanel = new UltraPanel
            {
                Dock = DockStyle.Bottom,
                Height = 48,
                UseAppStyling = false,
                UseOsThemes = DefaultableBoolean.False,
                BorderStyle = UIElementBorderStyle.Solid
            };
            bottomPanel.Appearance.BackColor = Color.FromArgb(235, 242, 250);
            bottomPanel.Appearance.BackColor2 = Color.White;
            bottomPanel.Appearance.BackGradientStyle = GradientStyle.Vertical;
            bottomPanel.Appearance.BorderColor = Color.FromArgb(180, 200, 225);

            _lblCount = MakeLbl("", 12, 15, 280);
            _lblCount.Appearance.ForeColor = Color.FromArgb(15, 45, 85);

            _btnSelect = MakeStyledButton(_openOnly ? "Load into Invoice" : "OK", 660, 9, 140, 30, Color.FromArgb(25, 135, 84));
            _btnSelect.Click += (s, e) => ConfirmSelection();

            _btnCancel = MakeStyledButton("Cancel", 810, 9, 100, 30, Color.FromArgb(185, 50, 50));
            _btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            bottomPanel.ClientArea.Controls.AddRange(new Control[] { _lblCount, _btnSelect, _btnCancel });

            Action layoutBottom = () =>
            {
                int w = bottomPanel.ClientSize.Width;
                if (w < 300) return;
                _btnCancel.Location = new Point(w - _btnCancel.Width - 12, 9);
                _btnSelect.Location = new Point(_btnCancel.Left - _btnSelect.Width - 10, 9);
            };
            bottomPanel.SizeChanged += (s, e) => layoutBottom();
            Load += (s, e) => layoutBottom();

            _grid = new UltraGrid
            {
                Dock = DockStyle.Fill,
                UseAppStyling = false,
                UseOsThemes = DefaultableBoolean.False
            };
            _grid.DisplayLayout.Appearance.BackColor = Color.White;
            _grid.DisplayLayout.GroupByBox.Hidden = true;
            _grid.DisplayLayout.AutoFitStyle = AutoFitStyle.ResizeAllColumns;
            _grid.DisplayLayout.Override.AllowUpdate = DefaultableBoolean.False;
            _grid.DisplayLayout.Override.AllowAddNew = AllowAddNew.No;
            _grid.DisplayLayout.Override.AllowDelete = DefaultableBoolean.False;
            _grid.DisplayLayout.Override.CellClickAction = CellClickAction.RowSelect;
            _grid.DisplayLayout.Override.SelectTypeRow = SelectType.Single;
            _grid.DisplayLayout.Override.RowSelectors = DefaultableBoolean.True;
            _grid.DisplayLayout.Override.RowSelectorWidth = 38;
            _grid.DisplayLayout.Override.RowSelectorNumberStyle = RowSelectorNumberStyle.VisibleIndex;
            _grid.DisplayLayout.Override.MinRowHeight = 24;
            _grid.DisplayLayout.Override.DefaultRowHeight = 24;
            _grid.DisplayLayout.Override.RowAlternateAppearance.BackColor = Color.FromArgb(245, 249, 255);
            _grid.DisplayLayout.Override.ActiveRowAppearance.BackColor = Color.FromArgb(204, 228, 252);
            _grid.DisplayLayout.Override.ActiveRowAppearance.ForeColor = Color.Black;
            _grid.DisplayLayout.Override.SelectedRowAppearance.BackColor = Color.FromArgb(204, 228, 252);
            _grid.DisplayLayout.Override.SelectedRowAppearance.ForeColor = Color.Black;
            _grid.DisplayLayout.Override.HeaderAppearance.BackColor = Color.FromArgb(0, 95, 175);
            _grid.DisplayLayout.Override.HeaderAppearance.ForeColor = Color.White;
            _grid.DisplayLayout.Override.HeaderAppearance.ThemedElementAlpha = Alpha.Transparent;
            _grid.DoubleClickRow += (s, e) => ConfirmSelection();
            _grid.InitializeRow += Grid_InitializeRow;

            Controls.Add(_grid);
            Controls.Add(topPanel);
            Controls.Add(bottomPanel);

            KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Escape) Close();
                else if (e.KeyCode == Keys.Enter && _grid.Focused) ConfirmSelection();
            };
        }

        private static UltraLabel MakeLbl(string text, int x, int y, int width)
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
            return lbl;
        }

        private static UltraButton MakeStyledButton(string text, int x, int y, int w, int h, Color backColor)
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
            return btn;
        }

        private void LoadQuotations()
        {
            try
            {
                string status = Convert.ToString(_cmbStatus.Value ?? _cmbStatus.Text) ?? "All";
                List<SQListItem> items = _repo.GetList(
                    SessionContext.CompanyId,
                    SessionContext.BranchId,
                    _dtFrom.DateTime.Date,
                    _dtTo.DateTime.Date,
                    status,
                    _txtSearch.Text);

                _grid.DataSource = items;
                if (_grid.DisplayLayout.Bands.Count > 0)
                {
                    var cols = _grid.DisplayLayout.Bands[0].Columns;
                    HideCol(cols, "QuotationId");
                    HideCol(cols, "QuotationSeq");
                    HideCol(cols, "CustomerId");
                    HideCol(cols, "SalesmanId");
                    HideCol(cols, "ConvertedDate");
                    HideCol(cols, "Phone");
                    HideCol(cols, "CustomerPhone");

                    FormatCol(cols, "QuotationNo", "Quote No", 85);
                    FormatCol(cols, "QuotationDate", "Date", 88, "dd-MMM-yyyy");
                    FormatCol(cols, "ValidUntilDate", "Valid Until", 88, "dd-MMM-yyyy");
                    FormatCol(cols, "CustomerName", "Customer", 170);
                    FormatCol(cols, "SalesmanName", "Salesman", 90);
                    FormatCol(cols, "Paymode", "Term", 65);
                    FormatCol(cols, "ItemCount", "Items", 50);
                    FormatCol(cols, "SubTotal", "Sub Total", 80, "N2");
                    FormatCol(cols, "DiscountAmt", "Disc", 65, "N2");
                    FormatCol(cols, "TaxAmt", "Tax", 65, "N2");
                    FormatCol(cols, "NetAmount", "Net Amount", 92, "N2");
                    FormatCol(cols, "Status", "Status", 78);
                    FormatCol(cols, "ConvertedBillNo", "Bill No", 65);
                    FormatCol(cols, "UserName", "User", 75);
                }

                _lblCount.Text = $"Records: {items.Count}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading quotations: {ex.Message}", "Quotations", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static void HideCol(ColumnsCollection cols, string key)
        {
            if (cols.Exists(key)) cols[key].Hidden = true;
        }

        private static void FormatCol(ColumnsCollection cols, string key, string caption, int width, string format = null)
        {
            if (!cols.Exists(key)) return;
            cols[key].Header.Caption = caption;
            cols[key].Width = width;
            if (!string.IsNullOrEmpty(format))
            {
                cols[key].Format = format;
                if (format == "N2")
                    cols[key].CellAppearance.TextHAlign = HAlign.Right;
            }
        }

        private void Grid_InitializeRow(object sender, InitializeRowEventArgs e)
        {
            if (!e.Row.Cells.Exists("Status")) return;
            string st = Convert.ToString(e.Row.Cells["Status"].Value);
            if (string.Equals(st, "Converted", StringComparison.OrdinalIgnoreCase))
            {
                e.Row.Cells["Status"].Appearance.ForeColor = Color.FromArgb(20, 120, 60);
                e.Row.Cells["Status"].Appearance.FontData.Bold = DefaultableBoolean.True;
            }
            else if (string.Equals(st, "Expired", StringComparison.OrdinalIgnoreCase))
            {
                e.Row.Cells["Status"].Appearance.ForeColor = Color.FromArgb(190, 110, 0);
                e.Row.Cells["Status"].Appearance.FontData.Bold = DefaultableBoolean.True;
            }
            else if (string.Equals(st, "Cancelled", StringComparison.OrdinalIgnoreCase))
            {
                e.Row.Cells["Status"].Appearance.ForeColor = Color.FromArgb(190, 40, 40);
                e.Row.Cells["Status"].Appearance.FontData.Bold = DefaultableBoolean.True;
            }
            else
            {
                e.Row.Cells["Status"].Appearance.ForeColor = Color.FromArgb(25, 95, 185);
                e.Row.Cells["Status"].Appearance.FontData.Bold = DefaultableBoolean.True;
            }
        }

        private void ConfirmSelection()
        {
            if (_grid.ActiveRow == null || !_grid.ActiveRow.IsDataRow) return;
            if (_grid.ActiveRow.Cells.Exists("QuotationId"))
            {
                SelectedQuotationId = Convert.ToInt32(_grid.ActiveRow.Cells["QuotationId"].Value);
                DialogResult = DialogResult.OK;
                Close();
            }
        }
    }
}
