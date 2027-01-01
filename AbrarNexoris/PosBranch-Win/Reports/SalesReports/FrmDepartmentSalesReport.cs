using ModelClass;
using ModelClass.Report;
using Repository.ReportRepository;
using System;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace PosBranch_Win.Reports.SalesReports
{
    public class FrmDepartmentSalesReport : Form
    {
        private readonly DepartmentSalesSummaryRepository _repo = new DepartmentSalesSummaryRepository();
        private DepartmentSalesSummaryResult _lastResult;

        private ComboBox _cmbGroupBy;
        private ComboBox _cmbPreset;
        private DateTimePicker _dtpFrom;
        private DateTimePicker _dtpTo;
        private TextBox _txtSearch;
        private CheckBox _chkIncludeBlack;
        private Button _btnLoad;
        private Button _btnExport;
        private DataGridView _grid;
        private Label _lblNetSales;
        private Label _lblProfit;
        private Label _lblMargin;
        private Label _lblBillsQty;
        private Label _lblStatus;

        public FrmDepartmentSalesReport()
        {
            BuildUi();
            _chkIncludeBlack.Visible = IsAdminUser();
            _chkIncludeBlack.Checked = false;
            ApplyPreset("This Month");
            Load += (s, e) => LoadReport();
        }

        private bool IsAdminUser()
        {
            string level = SessionContext.UserLevel ?? string.Empty;
            return level.IndexOf("admin", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void BuildUi()
        {
            Text = "Category / Group / Brand Sales Report";
            Size = new Size(1160, 700);
            MinimumSize = new Size(980, 560);
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.FromArgb(241, 245, 249);
            Font = new Font("Segoe UI", 9F);

            // Header
            var pnlHeader = new Panel
            {
                Dock = DockStyle.Top,
                Height = 62,
                BackColor = Color.FromArgb(15, 23, 42),
                Padding = new Padding(20, 10, 20, 10)
            };

            pnlHeader.Controls.Add(new Label
            {
                Text = "Category / Group / Brand Sales Report",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(20, 9)
            });

            pnlHeader.Controls.Add(new Label
            {
                Text = "Compare department revenue, profit, margin %, and share %",
                ForeColor = Color.FromArgb(148, 163, 184),
                Font = new Font("Segoe UI", 8.75F),
                AutoSize = true,
                Location = new Point(22, 35)
            });

            // Filter Bar
            var pnlFilters = new Panel
            {
                Dock = DockStyle.Top,
                Height = 56,
                BackColor = Color.White
            };

            int x = 18;
            pnlFilters.Controls.Add(new Label { Text = "Group By:", Location = new Point(x, 19), AutoSize = true, ForeColor = Color.FromArgb(51, 65, 85) });
            x += 62;
            _cmbGroupBy = new ComboBox { Location = new Point(x, 15), Width = 110, DropDownStyle = ComboBoxStyle.DropDownList };
            _cmbGroupBy.Items.AddRange(new object[] { "Category", "Group", "Brand" });
            _cmbGroupBy.SelectedIndex = 0;
            pnlFilters.Controls.Add(_cmbGroupBy);
            x += 122;

            pnlFilters.Controls.Add(new Label { Text = "Period:", Location = new Point(x, 19), AutoSize = true, ForeColor = Color.FromArgb(51, 65, 85) });
            x += 48;
            _cmbPreset = new ComboBox { Location = new Point(x, 15), Width = 108, DropDownStyle = ComboBoxStyle.DropDownList };
            _cmbPreset.Items.AddRange(new object[] { "Today", "Yesterday", "This Week", "This Month", "Last Month", "Custom" });
            _cmbPreset.SelectedItem = "This Month";
            _cmbPreset.SelectedIndexChanged += (s, e) =>
            {
                if (_cmbPreset.SelectedItem != null && _cmbPreset.SelectedItem.ToString() != "Custom")
                    ApplyPreset(_cmbPreset.SelectedItem.ToString());
            };
            pnlFilters.Controls.Add(_cmbPreset);
            x += 118;

            pnlFilters.Controls.Add(new Label { Text = "From:", Location = new Point(x, 19), AutoSize = true, ForeColor = Color.FromArgb(51, 65, 85) });
            x += 38;
            _dtpFrom = new DateTimePicker { Location = new Point(x, 15), Width = 108, Format = DateTimePickerFormat.Short };
            pnlFilters.Controls.Add(_dtpFrom);
            x += 118;

            pnlFilters.Controls.Add(new Label { Text = "To:", Location = new Point(x, 19), AutoSize = true, ForeColor = Color.FromArgb(51, 65, 85) });
            x += 26;
            _dtpTo = new DateTimePicker { Location = new Point(x, 15), Width = 108, Format = DateTimePickerFormat.Short };
            pnlFilters.Controls.Add(_dtpTo);
            x += 118;

            pnlFilters.Controls.Add(new Label { Text = "Search:", Location = new Point(x, 19), AutoSize = true, ForeColor = Color.FromArgb(51, 65, 85) });
            x += 48;
            _txtSearch = new TextBox { Location = new Point(x, 15), Width = 140 };
            _txtSearch.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    LoadReport();
                }
            };
            pnlFilters.Controls.Add(_txtSearch);
            x += 150;

            _chkIncludeBlack = new CheckBox
            {
                Text = "Include Black",
                Location = new Point(x, 17),
                AutoSize = true,
                ForeColor = Color.FromArgb(71, 85, 105)
            };
            pnlFilters.Controls.Add(_chkIncludeBlack);

            _btnLoad = CreateButton("Load Report", Color.FromArgb(37, 99, 235), Color.White, 104);
            _btnLoad.Location = new Point(926, 12);
            _btnLoad.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnLoad.Click += (s, e) => LoadReport();
            pnlFilters.Controls.Add(_btnLoad);

            _btnExport = CreateButton("Export CSV", Color.FromArgb(22, 163, 74), Color.White, 100);
            _btnExport.Location = new Point(1038, 12);
            _btnExport.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnExport.Click += BtnExport_Click;
            pnlFilters.Controls.Add(_btnExport);

            // KPI Cards
            var pnlKpis = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 84,
                ColumnCount = 4,
                RowCount = 1,
                Padding = new Padding(14, 10, 14, 6),
                BackColor = Color.FromArgb(241, 245, 249)
            };
            for (int i = 0; i < 4; i++)
                pnlKpis.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));

            pnlKpis.Controls.Add(CreateKpiCard("TOTAL NET SALES", "₹0.00", Color.FromArgb(239, 246, 255), Color.FromArgb(29, 78, 216), out _lblNetSales), 0, 0);
            pnlKpis.Controls.Add(CreateKpiCard("TOTAL PROFIT", "₹0.00", Color.FromArgb(240, 253, 244), Color.FromArgb(21, 128, 61), out _lblProfit), 1, 0);
            pnlKpis.Controls.Add(CreateKpiCard("OVERALL MARGIN", "0.0%", Color.FromArgb(254, 249, 195), Color.FromArgb(161, 98, 7), out _lblMargin), 2, 0);
            pnlKpis.Controls.Add(CreateKpiCard("BILLS / QTY", "0 / 0", Color.FromArgb(248, 250, 252), Color.FromArgb(51, 65, 85), out _lblBillsQty), 3, 0);

            // Status Bar
            var pnlFooter = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 40,
                BackColor = Color.White,
                Padding = new Padding(18, 8, 18, 8)
            };
            _lblStatus = new Label
            {
                Text = "Ready",
                AutoSize = true,
                Location = new Point(18, 11),
                ForeColor = Color.FromArgb(100, 116, 139)
            };
            var btnClose = CreateButton("Close", Color.FromArgb(226, 232, 240), Color.FromArgb(15, 23, 42), 82);
            btnClose.Height = 28;
            btnClose.Location = new Point(1056, 6);
            btnClose.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnClose.Click += (s, e) => Close();
            pnlFooter.Controls.Add(_lblStatus);
            pnlFooter.Controls.Add(btnClose);

            // Data Grid
            var pnlGrid = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(18, 6, 18, 12)
            };

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                ReadOnly = true,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoGenerateColumns = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                EnableHeadersVisualStyles = false,
                ColumnHeadersHeight = 36,
                RowTemplate = { Height = 30 }
            };

            _grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(30, 41, 59);
            _grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            _grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            _grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
            _grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(219, 234, 254);
            _grid.DefaultCellStyle.SelectionForeColor = Color.FromArgb(15, 23, 42);

            AddColumn("Rank", "#", 45, DataGridViewContentAlignment.MiddleCenter, "N0");
            AddColumn("Name", "Category / Group / Brand", 220, DataGridViewContentAlignment.MiddleLeft, null);
            AddColumn("BillCount", "Bills", 65, DataGridViewContentAlignment.MiddleRight, "N0");
            AddColumn("ItemCount", "Items", 65, DataGridViewContentAlignment.MiddleRight, "N0");
            AddColumn("TotalQty", "Qty Sold", 85, DataGridViewContentAlignment.MiddleRight, "N2");
            AddColumn("GrossAmount", "Gross Sales", 110, DataGridViewContentAlignment.MiddleRight, "N2");
            AddColumn("DiscountAmount", "Discount", 90, DataGridViewContentAlignment.MiddleRight, "N2");
            AddColumn("TaxAmount", "GST / Tax", 95, DataGridViewContentAlignment.MiddleRight, "N2");
            AddColumn("NetSales", "Net Sales", 115, DataGridViewContentAlignment.MiddleRight, "N2");
            AddColumn("TotalCost", "Cost", 105, DataGridViewContentAlignment.MiddleRight, "N2");
            AddColumn("Profit", "Profit", 105, DataGridViewContentAlignment.MiddleRight, "N2");
            AddColumn("MarginPercent", "Margin %", 80, DataGridViewContentAlignment.MiddleRight, "0.00'%'");
            AddColumn("SharePercent", "Share %", 80, DataGridViewContentAlignment.MiddleRight, "0.00'%'");

            pnlGrid.Controls.Add(_grid);

            Controls.Add(pnlGrid);
            Controls.Add(pnlKpis);
            Controls.Add(pnlFilters);
            Controls.Add(pnlHeader);
            Controls.Add(pnlFooter);
        }

        private void AddColumn(string dataProperty, string header, int fillWeight, DataGridViewContentAlignment align, string format)
        {
            var col = new DataGridViewTextBoxColumn
            {
                DataPropertyName = dataProperty,
                HeaderText = header,
                FillWeight = fillWeight,
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    Alignment = align,
                    Format = format ?? string.Empty
                }
            };
            _grid.Columns.Add(col);
        }

        private static Panel CreateKpiCard(string title, string value, Color bg, Color fg, out Label lblValue)
        {
            var card = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = bg,
                Margin = new Padding(4, 0, 4, 0),
                Padding = new Padding(10, 8, 10, 8)
            };
            card.Controls.Add(new Label
            {
                Text = title,
                Dock = DockStyle.Top,
                Height = 16,
                Font = new Font("Segoe UI", 7.5F, FontStyle.Bold),
                ForeColor = fg
            });
            lblValue = new Label
            {
                Text = value,
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 13.5F, FontStyle.Bold),
                ForeColor = fg,
                TextAlign = ContentAlignment.MiddleLeft
            };
            card.Controls.Add(lblValue);
            return card;
        }

        private static Button CreateButton(string text, Color backColor, Color foreColor, int width)
        {
            var btn = new Button
            {
                Text = text,
                Width = width,
                Height = 32,
                BackColor = backColor,
                ForeColor = foreColor,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.75F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }

        private void ApplyPreset(string preset)
        {
            DateTime today = DateTime.Today;
            switch (preset)
            {
                case "Today":
                    _dtpFrom.Value = today;
                    _dtpTo.Value = today;
                    break;
                case "Yesterday":
                    _dtpFrom.Value = today.AddDays(-1);
                    _dtpTo.Value = today.AddDays(-1);
                    break;
                case "This Week":
                    int diff = (7 + (today.DayOfWeek - DayOfWeek.Monday)) % 7;
                    _dtpFrom.Value = today.AddDays(-diff);
                    _dtpTo.Value = today;
                    break;
                case "Last Month":
                    var firstLastMonth = new DateTime(today.Year, today.Month, 1).AddMonths(-1);
                    _dtpFrom.Value = firstLastMonth;
                    _dtpTo.Value = firstLastMonth.AddMonths(1).AddDays(-1);
                    break;
                default: // This Month
                    _dtpFrom.Value = new DateTime(today.Year, today.Month, 1);
                    _dtpTo.Value = today;
                    break;
            }
        }

        private void LoadReport()
        {
            if (_dtpFrom.Value.Date > _dtpTo.Value.Date)
            {
                MessageBox.Show("From Date cannot be later than To Date.", "Invalid Date Range", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                Cursor = Cursors.WaitCursor;
                _lblStatus.Text = "Loading report...";

                var groupBy = (DepartmentGroupBy)_cmbGroupBy.SelectedIndex;
                bool includeBlack = _chkIncludeBlack.Visible && _chkIncludeBlack.Checked;

                _lastResult = _repo.GetSummary(
                    groupBy,
                    _dtpFrom.Value.Date,
                    _dtpTo.Value.Date,
                    SessionContext.CompanyId,
                    SessionContext.BranchId,
                    SessionContext.FinYearId,
                    includeBlack,
                    _txtSearch.Text);

                _grid.Columns[1].HeaderText = groupBy.ToString();
                _grid.DataSource = _lastResult.Rows;

                _lblNetSales.Text = $"₹{_lastResult.TotalNetSales:N2}";
                _lblProfit.Text = $"₹{_lastResult.TotalProfit:N2}";
                _lblMargin.Text = $"{_lastResult.OverallMarginPercent:0.00}%";
                _lblBillsQty.Text = $"{_lastResult.TotalDistinctBills:N0} / {_lastResult.TotalQty:N2}";

                _lblStatus.Text = $"Showing {_lastResult.Rows.Count} {groupBy.ToString().ToLowerInvariant()} rows ({_lastResult.FromDate:dd MMM yyyy} - {_lastResult.ToDate:dd MMM yyyy})";
            }
            catch (Exception ex)
            {
                _lblStatus.Text = "Failed to load report.";
                MessageBox.Show($"Error loading report:\n{ex.Message}", "Report Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void BtnExport_Click(object sender, EventArgs e)
        {
            if (_lastResult == null || _lastResult.Rows.Count == 0)
            {
                MessageBox.Show("No data to export.", "Export", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (var sfd = new SaveFileDialog
            {
                Filter = "CSV Files (*.csv)|*.csv",
                FileName = $"{_lastResult.GroupBy}SalesReport_{_lastResult.FromDate:yyyyMMdd}_{_lastResult.ToDate:yyyyMMdd}.csv"
            })
            {
                if (sfd.ShowDialog(this) != DialogResult.OK) return;

                try
                {
                    var sb = new StringBuilder();
                    sb.AppendLine($"Rank,{_lastResult.GroupBy},Bills,Items,QtySold,GrossSales,Discount,Tax,NetSales,Cost,Profit,MarginPercent,SharePercent");
                    foreach (var r in _lastResult.Rows)
                    {
                        string safeName = (r.Name ?? string.Empty).Replace("\"", "\"\"");
                        sb.AppendLine($"{r.Rank},\"{safeName}\",{r.BillCount},{r.ItemCount},{r.TotalQty:0.##},{r.GrossAmount:0.00},{r.DiscountAmount:0.00},{r.TaxAmount:0.00},{r.NetSales:0.00},{r.TotalCost:0.00},{r.Profit:0.00},{r.MarginPercent:0.00},{r.SharePercent:0.00}");
                    }
                    File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.UTF8);
                    MessageBox.Show($"Exported successfully to:\n{sfd.FileName}", "Export Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Export failed:\n{ex.Message}", "Export Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    }
}
