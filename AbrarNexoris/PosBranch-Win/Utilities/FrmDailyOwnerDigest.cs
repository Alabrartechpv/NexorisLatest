using ModelClass;
using ModelClass.Report;
using Repository.ReportRepository;
using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace PosBranch_Win.Utilities
{
    public class FrmDailyOwnerDigest : Form
    {
        private readonly DailyOwnerDigestRepository _repo = new DailyOwnerDigestRepository();
        private DailyOwnerDigestSettings _settings;
        private DailyOwnerDigest _digest;
        private readonly ClosingModel _closingContext;

        private DateTimePicker _dtpDate;
        private CheckBox _chkIncludeBlack;
        private RichTextBox _rtbPreview;
        private Label _lblNetSales;
        private Label _lblProfit;
        private Label _lblBills;
        private Label _lblCashDiff;
        private Label _lblStatus;
        private Button _btnRefresh;
        private Button _btnWhatsApp;
        private Button _btnEmail;
        private Button _btnCopy;
        private Button _btnSettings;

        public FrmDailyOwnerDigest(ClosingModel closingContext = null)
        {
            _closingContext = closingContext;
            _settings = _repo.LoadSettings(SessionContext.CompanyId, SessionContext.BranchId);

            BuildUi();
            if (_closingContext != null && _closingContext.TransactionDate > DateTime.MinValue)
            {
                _dtpDate.Value = _closingContext.TransactionDate.Date;
            }
            _chkIncludeBlack.Checked = _settings.IncludeBlackItems && IsAdminUser();
            _chkIncludeBlack.Visible = IsAdminUser();

            Load += (s, e) => RefreshDigest();
        }

        private bool IsAdminUser()
        {
            string level = SessionContext.UserLevel ?? string.Empty;
            return level.IndexOf("admin", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void BuildUi()
        {
            Text = "Owner's Daily Closing Digest";
            Size = new Size(820, 650);
            MinimumSize = new Size(760, 560);
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.FromArgb(241, 245, 249);
            Font = new Font("Segoe UI", 9.5F);

            // Header Panel
            var pnlHeader = new Panel
            {
                Dock = DockStyle.Top,
                Height = 68,
                BackColor = Color.FromArgb(15, 23, 42),
                Padding = new Padding(20, 12, 20, 10)
            };

            var lblTitle = new Label
            {
                Text = "Owner's Daily Closing Digest",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(20, 10)
            };

            var lblSubtitle = new Label
            {
                Text = "Instant phone-ready summary via WhatsApp or Email",
                ForeColor = Color.FromArgb(148, 163, 184),
                Font = new Font("Segoe UI", 9F),
                AutoSize = true,
                Location = new Point(22, 38)
            };

            pnlHeader.Controls.Add(lblTitle);
            pnlHeader.Controls.Add(lblSubtitle);

            // Controls Bar
            var pnlToolbar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 48,
                BackColor = Color.White,
                Padding = new Padding(20, 8, 20, 8)
            };

            var lblDate = new Label
            {
                Text = "Date:",
                AutoSize = true,
                Location = new Point(20, 14),
                ForeColor = Color.FromArgb(51, 65, 85)
            };

            _dtpDate = new DateTimePicker
            {
                Format = DateTimePickerFormat.Short,
                Width = 120,
                Location = new Point(62, 11),
                Value = DateTime.Today
            };

            _chkIncludeBlack = new CheckBox
            {
                Text = "Include Black Items",
                AutoSize = true,
                Location = new Point(198, 13),
                ForeColor = Color.FromArgb(71, 85, 105)
            };

            _btnRefresh = CreateButton("Refresh", Color.FromArgb(226, 232, 240), Color.FromArgb(15, 23, 42), 92);
            _btnRefresh.Location = new Point(590, 8);
            _btnRefresh.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnRefresh.Click += (s, e) => RefreshDigest();

            _btnSettings = CreateButton("Settings", Color.FromArgb(51, 65, 85), Color.White, 92);
            _btnSettings.Location = new Point(690, 8);
            _btnSettings.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnSettings.Click += (s, e) => OpenSettingsDialog();

            pnlToolbar.Controls.Add(lblDate);
            pnlToolbar.Controls.Add(_dtpDate);
            pnlToolbar.Controls.Add(_chkIncludeBlack);
            pnlToolbar.Controls.Add(_btnRefresh);
            pnlToolbar.Controls.Add(_btnSettings);

            // KPI Cards Panel
            var pnlKpis = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 86,
                ColumnCount = 4,
                RowCount = 1,
                Padding = new Padding(16, 12, 16, 8),
                BackColor = Color.FromArgb(241, 245, 249)
            };
            for (int i = 0; i < 4; i++)
                pnlKpis.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));

            pnlKpis.Controls.Add(CreateKpiCard("NET SALES", "₹0.00", Color.FromArgb(239, 246, 255), Color.FromArgb(29, 78, 216), out _lblNetSales), 0, 0);
            pnlKpis.Controls.Add(CreateKpiCard("EST. PROFIT", "₹0.00", Color.FromArgb(240, 253, 244), Color.FromArgb(21, 128, 61), out _lblProfit), 1, 0);
            pnlKpis.Controls.Add(CreateKpiCard("TOTAL BILLS", "0", Color.FromArgb(254, 249, 195), Color.FromArgb(161, 98, 7), out _lblBills), 2, 0);
            pnlKpis.Controls.Add(CreateKpiCard("CASH DIFF", "—", Color.FromArgb(248, 250, 252), Color.FromArgb(51, 65, 85), out _lblCashDiff), 3, 0);

            // Bottom Action Bar
            var pnlActions = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 62,
                BackColor = Color.White,
                Padding = new Padding(20, 12, 20, 12)
            };

            _lblStatus = new Label
            {
                Text = string.Empty,
                AutoSize = true,
                Location = new Point(20, 21),
                ForeColor = Color.FromArgb(100, 116, 139),
                Font = new Font("Segoe UI", 8.75F)
            };

            _btnCopy = CreateButton("Copy Text", Color.FromArgb(226, 232, 240), Color.FromArgb(15, 23, 42), 100);
            _btnCopy.Location = new Point(416, 13);
            _btnCopy.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            _btnCopy.Click += BtnCopy_Click;

            _btnEmail = CreateButton("Send Email", Color.FromArgb(37, 99, 235), Color.White, 120);
            _btnEmail.Location = new Point(526, 13);
            _btnEmail.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            _btnEmail.Click += async (s, e) => await BtnEmail_ClickAsync();

            _btnWhatsApp = CreateButton("Send WhatsApp", Color.FromArgb(22, 163, 74), Color.White, 132);
            _btnWhatsApp.Location = new Point(656, 13);
            _btnWhatsApp.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            _btnWhatsApp.Click += BtnWhatsApp_Click;

            pnlActions.Controls.Add(_lblStatus);
            pnlActions.Controls.Add(_btnCopy);
            pnlActions.Controls.Add(_btnEmail);
            pnlActions.Controls.Add(_btnWhatsApp);

            // Preview Panel
            var pnlBody = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(20, 6, 20, 14)
            };

            _rtbPreview = new RichTextBox
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                BackColor = Color.White,
                ForeColor = Color.FromArgb(15, 23, 42),
                Font = new Font("Consolas", 10F),
                BorderStyle = BorderStyle.FixedSingle,
                ScrollBars = RichTextBoxScrollBars.Vertical
            };

            pnlBody.Controls.Add(_rtbPreview);

            // Dock order matters in WinForms
            Controls.Add(pnlBody);
            Controls.Add(pnlKpis);
            Controls.Add(pnlToolbar);
            Controls.Add(pnlHeader);
            Controls.Add(pnlActions);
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

            var lblTitle = new Label
            {
                Text = title,
                Dock = DockStyle.Top,
                Height = 16,
                Font = new Font("Segoe UI", 7.5F, FontStyle.Bold),
                ForeColor = fg
            };

            lblValue = new Label
            {
                Text = value,
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 13.5F, FontStyle.Bold),
                ForeColor = fg,
                TextAlign = ContentAlignment.MiddleLeft
            };

            card.Controls.Add(lblValue);
            card.Controls.Add(lblTitle);
            return card;
        }

        private static Button CreateButton(string text, Color backColor, Color foreColor, int width)
        {
            var btn = new Button
            {
                Text = text,
                Width = width,
                Height = 34,
                BackColor = backColor,
                ForeColor = foreColor,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }

        private void RefreshDigest()
        {
            try
            {
                Cursor = Cursors.WaitCursor;
                _lblStatus.Text = "Loading daily summary...";

                bool includeBlack = _chkIncludeBlack.Visible && _chkIncludeBlack.Checked;
                _digest = _repo.GetDigest(
                    SessionContext.CompanyId,
                    SessionContext.BranchId,
                    SessionContext.FinYearId,
                    _dtpDate.Value.Date,
                    includeBlack,
                    _settings.LowStockThreshold,
                    _closingContext?.ReportSelection ?? "Day End Closing");

                if (_closingContext != null && _closingContext.TransactionDate.Date == _dtpDate.Value.Date)
                {
                    _digest.HasClosingCashData = true;
                    _digest.ExpectedCash = _closingContext.SystemExpectedCash;
                    _digest.CountedCash = _closingContext.PhysicalCashCounted;
                    _digest.CashDifference = _closingContext.CashDifference;
                    _digest.TotalReturns = _closingContext.TotalReturn;
                }

                _lblNetSales.Text = $"₹{_digest.NetSales:N2}";
                _lblProfit.Text = $"₹{_digest.EstimatedProfit:N2}";
                _lblBills.Text = _digest.TotalBills.ToString();
                _lblCashDiff.Text = _digest.HasClosingCashData ? $"₹{_digest.CashDifference:N2}" : "—";

                _rtbPreview.Text = _digest.BuildPlainTextSummary();
                _lblStatus.Text = $"Ready • Updated {_digest.GeneratedAt:hh:mm:ss tt}";
            }
            catch (Exception ex)
            {
                _lblStatus.Text = "Failed to load digest.";
                MessageBox.Show($"Could not load daily digest:\n{ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void BtnCopy_Click(object sender, EventArgs e)
        {
            if (_digest == null) return;
            DailyOwnerDigestService.CopyToClipboard(_digest);
            _lblStatus.Text = "Summary copied to clipboard!";
        }

        private void BtnWhatsApp_Click(object sender, EventArgs e)
        {
            if (_digest == null) return;
            try
            {
                DailyOwnerDigestService.OpenWhatsApp(_digest, _settings.OwnerWhatsAppNumber);
                _lblStatus.Text = "Opened WhatsApp with daily summary.";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Could not open WhatsApp:\n{ex.Message}", "WhatsApp Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async Task BtnEmail_ClickAsync()
        {
            if (_digest == null) return;

            if (!_settings.IsEmailConfigured)
            {
                var choice = MessageBox.Show(
                    "Email SMTP settings are not configured yet.\nWould you like to configure them now?",
                    "Email Setup Required",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Information);
                if (choice == DialogResult.Yes)
                {
                    OpenSettingsDialog();
                }
                return;
            }

            try
            {
                _btnEmail.Enabled = false;
                _lblStatus.Text = "Sending email to owner...";
                await DailyOwnerDigestService.SendEmailAsync(_digest, _settings);
                _lblStatus.Text = $"Email sent to {_settings.OwnerEmail}";
                MessageBox.Show($"Daily Closing Digest emailed successfully to:\n{_settings.OwnerEmail}", "Email Sent", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                _lblStatus.Text = "Email send failed.";
                MessageBox.Show($"Failed to send email:\n{ex.Message}", "Email Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _btnEmail.Enabled = true;
            }
        }

        private void OpenSettingsDialog()
        {
            using (var dlg = new FrmOwnerDigestSettingsDialog(_settings, IsAdminUser()))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    try
                    {
                        _settings = dlg.UpdatedSettings;
                        bool saved = _repo.SaveSettings(SessionContext.CompanyId, SessionContext.BranchId, _settings);
                        if (!saved)
                        {
                            _lblStatus.Text = "Warning: one or more settings failed to save.";
                            MessageBox.Show("One or more digest settings could not be saved to the database. Please verify POS_Setting stored procedure.", "Save Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        }
                        else
                        {
                            _lblStatus.Text = "Digest settings saved.";
                        }
                        RefreshDigest();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Could not save settings:\n{ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }
    }

    internal class FrmOwnerDigestSettingsDialog : Form
    {
        public DailyOwnerDigestSettings UpdatedSettings { get; private set; }

        private TextBox _txtWhatsApp;
        private TextBox _txtOwnerEmail;
        private TextBox _txtSmtpHost;
        private NumericUpDown _nudSmtpPort;
        private TextBox _txtSmtpUser;
        private TextBox _txtSmtpPassword;
        private TextBox _txtFromEmail;
        private CheckBox _chkSsl;
        private CheckBox _chkAutoSend;
        private CheckBox _chkIncludeBlack;
        private NumericUpDown _nudThreshold;

        public FrmOwnerDigestSettingsDialog(DailyOwnerDigestSettings current, bool isAdmin)
        {
            Text = "Owner Daily Digest Settings";
            Size = new Size(460, 490);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.White;
            Font = new Font("Segoe UI", 9F);

            int y = 18;
            AddLabelAndText("Owner WhatsApp (with code):", current.OwnerWhatsAppNumber, ref y, out _txtWhatsApp);
            AddLabelAndText("Owner Email (comma-separated):", current.OwnerEmail, ref y, out _txtOwnerEmail);
            AddLabelAndText("SMTP Host (e.g. smtp.gmail.com):", current.SmtpHost, ref y, out _txtSmtpHost);

            var lblPort = new Label { Text = "SMTP Port:", Location = new Point(20, y + 3), AutoSize = true };
            _nudSmtpPort = new NumericUpDown { Minimum = 1, Maximum = 65535, Value = current.SmtpPort > 0 ? current.SmtpPort : 587, Location = new Point(230, y), Width = 90 };
            _chkSsl = new CheckBox { Text = "Use SSL/TLS", Checked = current.SmtpUseSsl, Location = new Point(332, y + 2), AutoSize = true };
            Controls.Add(lblPort);
            Controls.Add(_nudSmtpPort);
            Controls.Add(_chkSsl);
            y += 36;

            AddLabelAndText("SMTP Username:", current.SmtpUser, ref y, out _txtSmtpUser);
            AddLabelAndText("SMTP App Password:", current.SmtpPassword, ref y, out _txtSmtpPassword);
            _txtSmtpPassword.UseSystemPasswordChar = true;
            AddLabelAndText("From Email (optional):", current.FromEmail, ref y, out _txtFromEmail);

            var lblThresh = new Label { Text = "Default Low Stock Threshold:", Location = new Point(20, y + 3), AutoSize = true };
            _nudThreshold = new NumericUpDown { Minimum = 1, Maximum = 10000, Value = Math.Max(1, current.LowStockThreshold), Location = new Point(230, y), Width = 90 };
            Controls.Add(lblThresh);
            Controls.Add(_nudThreshold);
            y += 36;

            _chkAutoSend = new CheckBox { Text = "Auto-send Email on Day End Closing", Checked = current.AutoSendOnDayEnd, Location = new Point(20, y), AutoSize = true };
            Controls.Add(_chkAutoSend);
            y += 28;

            _chkIncludeBlack = new CheckBox { Text = "Include Black Items (Admin only)", Checked = current.IncludeBlackItems && isAdmin, Enabled = isAdmin, Visible = isAdmin, Location = new Point(20, y), AutoSize = true };
            Controls.Add(_chkIncludeBlack);
            y += 38;

            var btnSave = new Button
            {
                Text = "Save Settings",
                BackColor = Color.FromArgb(37, 99, 235),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(120, 34),
                Location = new Point(200, y),
                DialogResult = DialogResult.OK
            };
            btnSave.FlatAppearance.BorderSize = 0;
            btnSave.Click += (s, e) =>
            {
                UpdatedSettings = new DailyOwnerDigestSettings
                {
                    OwnerWhatsAppNumber = _txtWhatsApp.Text.Trim(),
                    OwnerEmail = _txtOwnerEmail.Text.Trim(),
                    SmtpHost = _txtSmtpHost.Text.Trim(),
                    SmtpPort = (int)_nudSmtpPort.Value,
                    SmtpUseSsl = _chkSsl.Checked,
                    SmtpUser = _txtSmtpUser.Text.Trim(),
                    SmtpPassword = _txtSmtpPassword.Text,
                    FromEmail = _txtFromEmail.Text.Trim(),
                    LowStockThreshold = _nudThreshold.Value,
                    AutoSendOnDayEnd = _chkAutoSend.Checked,
                    IncludeBlackItems = isAdmin && _chkIncludeBlack.Checked
                };
            };

            var btnCancel = new Button
            {
                Text = "Cancel",
                BackColor = Color.FromArgb(226, 232, 240),
                ForeColor = Color.FromArgb(15, 23, 42),
                FlatStyle = FlatStyle.Flat,
                Size = new Size(90, 34),
                Location = new Point(330, y),
                DialogResult = DialogResult.Cancel
            };
            btnCancel.FlatAppearance.BorderSize = 0;

            Controls.Add(btnSave);
            Controls.Add(btnCancel);
            AcceptButton = btnSave;
            CancelButton = btnCancel;
        }

        private void AddLabelAndText(string label, string value, ref int y, out TextBox textBox)
        {
            var lbl = new Label { Text = label, Location = new Point(20, y + 3), AutoSize = true };
            textBox = new TextBox { Text = value ?? string.Empty, Location = new Point(230, y), Width = 190 };
            Controls.Add(lbl);
            Controls.Add(textBox);
            y += 34;
        }
    }
}
