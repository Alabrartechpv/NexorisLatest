
using CrystalDecisions.CrystalReports.Engine;
using CrystalDecisions.Shared;
using ModelClass;
using ModelClass.Report;
using Repository;
using Repository.SettingsRepo;
using Repository.TransactionRepository;
using PosBranch_Win.Transaction;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Drawing.Printing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace PosBranch_Win
{
    public partial class ReportViewer : Form
    {
        public string ReportName { get; set; }
        SalesRepository sales = new SalesRepository();
        BaseRepostitory cn = new BaseRepostitory();
        private ReportDocument _rpt;
        private ReportDocument rpt
        {
            get
            {
                if (_rpt == null)
                {
                    _rpt = new ReportDocument();
                }
                return _rpt;
            }
        }
        public ReportViewer()
        {
            InitializeComponent();
        }

        public void setReportConnection(ReportDocument reportDoc)
        {
            // Read connection details from C:\Connection\Config.txt (same as BaseRepostitory)
            // Format: Data Source=SERVER;Initial Catalog=DB;User ID=user;Password=pass;
            string serverName = "";
            string databaseName = "";
            string userId = "";
            string password = "";

            try
            {
                string configPath = @"C:\Connection\Config.txt";
                if (File.Exists(configPath))
                {
                    string configLine = File.ReadAllText(configPath).Trim();
                    string[] parts = configLine.Split(';');
                    foreach (string part in parts)
                    {
                        string trimmed = part.Trim();
                        if (string.IsNullOrEmpty(trimmed)) continue;

                        string[] keyValue = trimmed.Split(new[] { '=' }, 2);
                        if (keyValue.Length < 2) continue;

                        string key = keyValue[0].Trim().ToLower();
                        string val = keyValue[1].Trim();

                        if (key == "data source")
                            serverName = val;
                        else if (key == "initial catalog")
                            databaseName = val;
                        else if (key == "user id")
                            userId = val;
                        else if (key == "password")
                            password = val;
                    }
                }
                else
                {
                    MessageBox.Show("Connection config file not found at C:\\Connection\\Config.txt.\nPlease create this file with your database connection details.\n\nFormat: Data Source=SERVER;Initial Catalog=DATABASE;User ID=USER;Password=PASS;",
                        "Config File Missing", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error reading Config.txt: {ex.Message}", "Config Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (string.IsNullOrEmpty(serverName) || string.IsNullOrEmpty(databaseName))
            {
                MessageBox.Show("Invalid connection details in C:\\Connection\\Config.txt.\nPlease ensure Data Source and Initial Catalog are specified.",
                    "Config Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            ConnectionInfo connectionInfo = new ConnectionInfo
            {
                ServerName = serverName,
                DatabaseName = databaseName,
                UserID = userId,
                Password = password
            };

            foreach (Table tbl in reportDoc.Database.Tables)
            {
                TableLogOnInfo tableLogOnInfo = tbl.LogOnInfo;
                tableLogOnInfo.ConnectionInfo = connectionInfo;
                tbl.ApplyLogOnInfo(tableLogOnInfo);
            }
        }

        public void PreviewReport(ReportDocument reportDoc, string title = "Print Preview")
        {
            if (reportDoc == null)
            {
                return;
            }

            setReportConnection(reportDoc);
            Text = title;
            WindowState = FormWindowState.Maximized;
            crystalReportViewer1.ReportSource = reportDoc;
            crystalReportViewer1.RefreshReport();
        }

        public bool PreviewBill(Int64 billNo)
        {
            string reportPath = ResolveReportPath("SalesInvoicePrint.rpt");
            if (reportPath == null)
            {
                return false;
            }

            try
            {
                rpt.Load(reportPath);

                DataTable dt = new DataTable();
                using (SqlCommand cmd = new SqlCommand(STOREDPROCEDURE._POS_GetBill, (SqlConnection)cn.DataConnection))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@BillNo", billNo);
                    cmd.Parameters.AddWithValue("@BranchId", SessionContext.BranchId);
                    cmd.Parameters.AddWithValue("@_Operations", "GETBILL");

                    using (SqlDataAdapter adapt = new SqlDataAdapter(cmd))
                    {
                        adapt.Fill(dt);
                    }
                }

                if (dt.Rows.Count == 0)
                {
                    return false;
                }

                var splitInfo = GetBillBlackSplitInfo(billNo);
                if (splitInfo.HasBlackItems)
                {
                    if (!splitInfo.HasNormalItems)
                    {
                        MessageBox.Show(
                            $"Bill {billNo} contains only black items.\nNormal Total: 0.00\nBlack Total: {splitInfo.BlackTotal:N2}\nGrand Total: {splitInfo.BlackTotal:N2}",
                            "Black Item Summary",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Information);
                        return true;
                    }

                    dt = FilterNormalRowsForPrint(dt, splitInfo);
                }

                rpt.SetDataSource(dt);
                setReportConnection(rpt);
                SetMainReportParameter(rpt, "@BillNo", billNo);
                SetMainReportParameter(rpt, "@BranchId", SessionContext.BranchId);
                SetMainReportParameter(rpt, "@_Operations", "GETBILL");
                HandleSubreportParameters(rpt, billNo, splitInfo.HasBlackItems ? splitInfo.NormalTotal : (double?)null);
                PreviewReport(rpt, $"Print Preview - Bill {billNo}");
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading report preview: {ex.Message}\n\nReport Path: {reportPath}", "Preview Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            finally
            {
                if (cn.DataConnection.State == ConnectionState.Open)
                {
                    cn.DataConnection.Close();
                }
            }
        }

        public bool PreviewPurchase(long purchaseNo, int finYearId = 0, int branchId = 0)
        {
            int reportBranchId = branchId > 0 ? branchId : SessionContext.BranchId;
            string reportPath = ResolveReportPath("CrystalReportPurcase.rpt");
            if (reportPath == null)
            {
                return false;
            }

            try
            {
                rpt.Load(reportPath);

                DataTable dt = new DataTable();
                using (SqlCommand cmd = new SqlCommand(STOREDPROCEDURE._POS_GetPurchasePrint, (SqlConnection)cn.DataConnection))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@PurchaseNo", purchaseNo);
                    cmd.Parameters.AddWithValue("@BranchId", reportBranchId);
                    cmd.Parameters.AddWithValue("@_Operations", "GETPURCHASE");
                    cmd.Parameters.AddWithValue("@FinYearId", finYearId > 0 ? finYearId : SessionContext.FinYearId);

                    using (SqlDataAdapter adapt = new SqlDataAdapter(cmd))
                    {
                        adapt.Fill(dt);
                        if (dt.Rows.Count == 0)
                        {
                            MessageBox.Show($"No data found for Purchase No: {purchaseNo}", "Purchase Report", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            return false;
                        }

                        BindPurchaseReport(rpt, dt);
                    }
                }

                SetPurchaseReportDetails(rpt, dt);
                setReportConnection(rpt);
                SetMainReportParameter(rpt, "@PurchaseNo", purchaseNo);
                SetMainReportParameter(rpt, "@BranchId", reportBranchId);
                SetMainReportParameter(rpt, "@_Operations", "GETPURCHASE");
                PreviewReport(rpt, $"Purchase Invoice - {purchaseNo}");
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading purchase report preview: {ex.Message}\n\nReport Path: {reportPath}", "Preview Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            finally
            {
                if (cn.DataConnection.State == ConnectionState.Open)
                {
                    cn.DataConnection.Close();
                }
            }
        }

        public void OpenStockListing(IReadOnlyList<StockReportItem> rows, string branchCaption, string filterCaption,
            bool print, IWin32Window owner)
        {
            string reportPath = ResolveReportPath("StockListingPortrait.rpt");
            if (reportPath == null)
                return;

            if (print)
            {
                PrintStockListing(reportPath, rows, branchCaption, filterCaption, owner);
                return;
            }

            rpt.Load(reportPath);
            BindStockListing(rpt, rows, branchCaption, filterCaption);

            Text = "Stock Listing - Print Preview";
            WindowState = FormWindowState.Maximized;
            crystalReportViewer1.ShowPrintButton = false;
            var printBar = new ToolStrip { Dock = DockStyle.Top, GripStyle = ToolStripGripStyle.Hidden };
            var printButton = new ToolStripButton("Print Stock Listing...");
            printButton.Click += (sender, e) => PrintStockListing(reportPath, rows, branchCaption, filterCaption, this);
            printBar.Items.Add(printButton);
            Controls.Add(printBar);
            crystalReportViewer1.ReportSource = rpt;
            ShowDialog(owner);
        }

        private void PrintStockListing(string reportPath, IReadOnlyList<StockReportItem> rows, string branchCaption,
            string filterCaption, IWin32Window owner)
        {
            try
            {
                using (var document = new PrintDocument())
                using (var dialog = new PrintDialog { Document = document, AllowSomePages = true, UseEXDialog = true })
                {
                    document.DefaultPageSettings.Landscape = false;
                    document.PrinterSettings.MinimumPage = 1;
                    document.PrinterSettings.MaximumPage = 9999;
                    // The Windows dialog validates this range even when All Pages is selected.
                    document.PrinterSettings.FromPage = 1;
                    document.PrinterSettings.ToPage = 1;
                    if (dialog.ShowDialog(owner) != DialogResult.OK)
                        return;

                    using (var report = new ReportDocument())
                    {
                        report.Load(reportPath);
                        BindStockListing(report, rows, branchCaption, filterCaption);
                        SendStockListingToPrinter(report, document.PrinterSettings, document.DefaultPageSettings);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(owner, "Unable to print the stock listing.\n" + ex.Message, "Stock Listing",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static void SendStockListingToPrinter(ReportDocument report, PrinterSettings printer, PageSettings page)
        {
            report.PrintOptions.PrinterDuplex = printer.Duplex == Duplex.Default
                ? PrinterDuplex.Default
                : (PrinterDuplex)printer.Duplex;
            var layout = new PrintLayoutSettings { Scaling = PrintLayoutSettings.PrintScaling.ShrinkOnly, Centered = true };
            report.PrintToPrinter(printer, page, false, layout);
        }

        private static void BindStockListing(ReportDocument report, IReadOnlyList<StockReportItem> rows,
            string branchCaption, string filterCaption)
        {
            var data = new DataTable("StockListing");
            foreach (string column in new[] { "Barcode", "ItemName", "Unit" })
                data.Columns.Add(column, typeof(string));
            foreach (string column in new[] { "Stock", "Hold", "Available", "UnitCost", "StockValue" })
                data.Columns.Add(column, typeof(decimal));
            foreach (var row in rows)
                data.Rows.Add(row.Barcode ?? "", row.ItemName ?? "", row.BaseUnitName ?? "", row.ClosingStock,
                    row.HoldQty, row.AvailableStock, row.Cost, row.StockValue);

            report.SetDataSource(data);
            var unitTotals = rows.GroupBy(row => (row.BaseUnitName ?? "").Trim(), StringComparer.OrdinalIgnoreCase)
                .OrderBy(group => group.Key, StringComparer.OrdinalIgnoreCase)
                .Select(group => new
                {
                    Unit = group.Key.Length == 0 ? "Unspecified UOM" : group.Key,
                    Stock = FormattableString.Invariant($"{group.Sum(row => row.ClosingStock):#,0.00########}"),
                    Hold = FormattableString.Invariant($"{group.Sum(row => row.HoldQty):#,0.00########}"),
                    Available = FormattableString.Invariant($"{group.Sum(row => row.AvailableStock):#,0.00########}")
                }).ToList();

            // On mixed-unit reports, show the overall value on its own line above the unit quantities.
            string unitTotalsOffset = unitTotals.Count > 1 ? Environment.NewLine : "";
            var objects = report.ReportDefinition.ReportObjects;
            ((TextObject)objects["StockReportBranch"]).Text = branchCaption;
            ((TextObject)objects["StockReportFilters"]).Text = filterCaption;
            ((TextObject)objects["StockReportTotals"]).Text = FormattableString.Invariant($"Total ({rows.Count:N0} items)");
            ((TextObject)objects["StockTotalUnit"]).Text = unitTotalsOffset + string.Join(Environment.NewLine, unitTotals.Select(total => total.Unit));
            ((TextObject)objects["StockTotalClosing"]).Text = unitTotalsOffset + string.Join(Environment.NewLine, unitTotals.Select(total => total.Stock));
            ((TextObject)objects["StockTotalHold"]).Text = unitTotalsOffset + string.Join(Environment.NewLine, unitTotals.Select(total => total.Hold));
            ((TextObject)objects["StockTotalAvailable"]).Text = unitTotalsOffset + string.Join(Environment.NewLine, unitTotals.Select(total => total.Available));
            ((TextObject)objects["StockTotalValue"]).Text = FormattableString.Invariant($"{rows.Sum(row => row.StockValue):N2}");
            ((TextObject)objects["StockGenerated"]).Text = $"Printed on: {DateTime.Now:dd-MMM-yyyy hh:mm tt}";
            ((TextObject)objects["StockPrintedBy"]).Text =
                $"Printed by: {(string.IsNullOrWhiteSpace(SessionContext.UserName) ? "Unavailable" : SessionContext.UserName.Trim())}";
        }

        public void PrintPurchase(long purchaseNo, int finYearId = 0)
        {
            DataTable dt = new DataTable();
            string reportPath = ResolveReportPath("CrystalReportPurcase.rpt");
            if (reportPath == null)
            {
                return;
            }

            try
            {
                rpt.Load(reportPath);

                using (SqlCommand cmd = new SqlCommand(STOREDPROCEDURE._POS_GetPurchasePrint, (SqlConnection)cn.DataConnection))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@PurchaseNo", purchaseNo);
                    cmd.Parameters.AddWithValue("@BranchId", SessionContext.BranchId);
                    cmd.Parameters.AddWithValue("@_Operations", "GETPURCHASE");
                    cmd.Parameters.AddWithValue("@FinYearId", finYearId > 0 ? finYearId : SessionContext.FinYearId);

                    using (SqlDataAdapter adapt = new SqlDataAdapter(cmd))
                    {
                        adapt.Fill(dt);
                        if (dt.Rows.Count == 0)
                        {
                            MessageBox.Show($"No data found for Purchase No: {purchaseNo}", "Purchase Report", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            return;
                        }
                        BindPurchaseReport(rpt, dt);
                    }
                }

                SetPurchaseReportDetails(rpt, dt);
                setReportConnection(rpt);
                SetMainReportParameter(rpt, "@PurchaseNo", purchaseNo);
                SetMainReportParameter(rpt, "@BranchId", SessionContext.BranchId);
                SetMainReportParameter(rpt, "@_Operations", "GETPURCHASE");

                // Prevent printing to barcode printers
                try
                {
                    string currentPrinter = rpt.PrintOptions.PrinterName;
                    if (string.IsNullOrEmpty(currentPrinter))
                    {
                        currentPrinter = new System.Drawing.Printing.PrinterSettings().PrinterName;
                    }

                    if (!string.IsNullOrEmpty(currentPrinter) &&
                       (currentPrinter.IndexOf("snbc", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        currentPrinter.IndexOf("lpneo", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        currentPrinter.IndexOf("tvse", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        currentPrinter.IndexOf("bple", StringComparison.OrdinalIgnoreCase) >= 0))
                    {
                        foreach (string printer in System.Drawing.Printing.PrinterSettings.InstalledPrinters)
                        {
                            if (printer.IndexOf("snbc", StringComparison.OrdinalIgnoreCase) < 0 &&
                                printer.IndexOf("lpneo", StringComparison.OrdinalIgnoreCase) < 0 &&
                                printer.IndexOf("tvse", StringComparison.OrdinalIgnoreCase) < 0 &&
                                printer.IndexOf("bple", StringComparison.OrdinalIgnoreCase) < 0)
                            {
                                rpt.PrintOptions.PrinterName = printer;
                                break;
                            }
                        }
                    }
                }
                catch (Exception)
                {
                    // Ignore printer enumeration errors
                }

                rpt.PrintToPrinter(1, false, 0, 0);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error printing purchase: {ex.Message}\n\nReport Path: {reportPath}", "Print Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (cn.DataConnection.State == ConnectionState.Open)
                    cn.DataConnection.Close();
            }
        }

        public void PrintBill(Int64 BillNo)
        {
            PrintBill(BillNo, null);
        }

        public void PrintBill(Int64 BillNo, Dictionary<string, ModelClass.TransactionModels.GSTSummaryItem> gstSummary)
        {
            DataTable dt = new DataTable();
            string reportPath = ResolveReportPath("SalesInvoicePrint.rpt");
            if (reportPath == null)
            {
                return;
            }

            try
            {
                rpt.Load(reportPath);

                using (SqlCommand cmd = new SqlCommand(STOREDPROCEDURE._POS_GetBill, (SqlConnection)cn.DataConnection))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@BillNo", BillNo);
                    cmd.Parameters.AddWithValue("@BranchId", SessionContext.BranchId);
                    cmd.Parameters.AddWithValue("@_Operations", "GETBILL");
                    using (SqlDataAdapter adapt = new SqlDataAdapter(cmd))
                    {
                        adapt.Fill(dt);
                    }
                }

                if (dt.Rows.Count == 0)
                {
                    return;
                }

                var splitInfo = GetBillBlackSplitInfo(BillNo);
                string selectedPrinter = ResolveInvoicePrinterName();

                if (!splitInfo.HasBlackItems || splitInfo.HasNormalItems)
                {
                    DataTable print1Dt = splitInfo.HasBlackItems ? FilterNormalRowsForPrint(dt, splitInfo) : dt;
                    rpt.SetDataSource(print1Dt);

                    setReportConnection(rpt);

                    // Set main report parameters
                    SetMainReportParameter(rpt, "@BillNo", BillNo);
                    SetMainReportParameter(rpt, "@BranchId", SessionContext.BranchId);
                    SetMainReportParameter(rpt, "@_Operations", "GETBILL");

                    // Handle subreport parameters
                    HandleSubreportParameters(rpt, BillNo, splitInfo.HasBlackItems ? splitInfo.NormalTotal : (double?)null);

                    if (!string.IsNullOrEmpty(selectedPrinter))
                    {
                        rpt.PrintOptions.PrinterName = selectedPrinter;
                    }

                    // Print directly (no need to set ReportSource for preview when printing)
                    rpt.PrintToPrinter(1, false, 0, 0);
                }

                if (splitInfo.HasBlackItems)
                {
                    using (PrintDocument slip = CreateBlackSummarySlip(BillNo, splitInfo, dt, selectedPrinter))
                    {
                        slip.Print();
                    }
                }
            }
            catch (TypeInitializationException tiEx)
            {
                MessageBox.Show(
                    "Crystal Reports Runtime Error:\n\n" +
                    "The Crystal Reports runtime is not properly installed on this computer.\n\n" +
                    "Please install 'SAP Crystal Reports runtime engine for .NET Framework' from:\n" +
                    "https://www.sap.com/products/technology-platform/crystal-reports/downloads.html\n\n" +
                    "Make sure to install the correct version (32-bit or 64-bit) matching your application.\n\n" +
                    $"Technical Details: {tiEx.Message}",
                    "Crystal Reports Runtime Missing",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                string inner = ex.InnerException != null ? $"\nDetails: {ex.InnerException.Message}" : string.Empty;
                MessageBox.Show($"Error loading report: {ex.Message}{inner}\n\nReport Path: {reportPath}", "Report Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (cn.DataConnection.State == ConnectionState.Open)
                    cn.DataConnection.Close();
            }
        }

        /// <summary>
        /// Handles subreport parameters to prevent "Missing parameter values" errors
        /// </summary>
        /// <param name="reportDoc">The main Crystal Report document</param>
        /// <param name="billNo">The bill number to pass to subreports</param>
        /// <summary>
        /// Handles subreport parameters to prevent "Missing parameter values" errors
        /// </summary>
        /// <param name="reportDoc">The main Crystal Report document</param>
        /// <param name="billNo">The bill number to pass to subreports</param>
        public void HandleSubreportParameters(ReportDocument reportDoc, Int64 billNo, double? normalOnlyCap = null)
        {
            try
            {
                // Iterate through all sections in the report
                foreach (Section section in reportDoc.ReportDefinition.Sections)
                {
                    // Iterate through all report objects in each section
                    foreach (ReportObject reportObject in section.ReportObjects)
                    {
                        // Check if the object is a subreport
                        if (reportObject.Kind == ReportObjectKind.SubreportObject)
                        {
                            SubreportObject subreportObject = (SubreportObject)reportObject;

                            try
                            {
                                ReportDocument subreportDoc = subreportObject.OpenSubreport(subreportObject.SubreportName);

                                // Set connection for subreport
                                setReportConnection(subreportDoc);

                                // Handle GST Summary subreport specifically
                                if (subreportObject.SubreportName.ToLower().Contains("gstsummary"))
                                {
                                    HandleGSTSummarySubreport(subreportDoc, billNo, normalOnlyCap.HasValue);
                                }
                                // Handle Payment Details subreport
                                else if (subreportObject.SubreportName.ToLower().Contains("payment"))
                                {
                                    HandlePaymentDetailsSubreport(subreportDoc, billNo, normalOnlyCap);
                                }
                                else
                                {
                                    // Handle other subreports with standard parameters
                                    HandleStandardSubreport(subreportDoc, billNo, subreportObject.SubreportName);
                                }
                            }
                            catch (Exception)
                            {
                                // Silently ignore subreport errors
                            }
                        }
                    }
                }
            }
            catch (Exception)
            {
                // Don't throw the exception - subreports are optional
            }
        }

        /// <summary>
        /// Handles GST Summary subreport with proper data source and parameters
        /// </summary>
        private void HandleGSTSummarySubreport(ReportDocument subreportDoc, Int64 billNo, bool excludeBlackItems = false)
        {
            try
            {
                // Always call _POS_GetGSTSummary so the DataTable has the exact schema expected by the subreport
                DataTable gstData = new DataTable();
                using (SqlCommand cmd = new SqlCommand("_POS_GetGSTSummary", (SqlConnection)cn.DataConnection))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@BillNo", billNo);
                    cmd.Parameters.AddWithValue("@BranchId", SessionContext.BranchId);

                    using (SqlDataAdapter adapt = new SqlDataAdapter(cmd))
                    {
                        adapt.Fill(gstData);
                    }
                }

                if (excludeBlackItems && gstData.Rows.Count > 0)
                {
                    // Compute normal-only totals per TaxPer from SDetails
                    var normalByTax = new Dictionary<double, double>();
                    var allByTax = new Dictionary<double, double>();
                    const string taxRatioSql = @"
IF OBJECT_ID('SDetails', 'U') IS NOT NULL
BEGIN
    SELECT
        ROUND(ISNULL(D.TaxPer, 0), 2) AS TaxPer,
        SUM(ISNULL(D.TotalAmount, 0)) AS AllTotal,
        SUM(CASE WHEN ISNULL(D.IsBlackItem, ISNULL(IM.IsBlackItem, 0)) = 0 THEN ISNULL(D.TotalAmount, 0) ELSE 0 END) AS NormalTotal
    FROM SDetails D WITH (NOLOCK)
    LEFT JOIN ItemMaster IM WITH (NOLOCK) ON D.ItemId = IM.ItemId
    WHERE D.BillNo = @BillNo
      AND (@BranchId = 0 OR D.BranchID = @BranchId)
    GROUP BY ROUND(ISNULL(D.TaxPer, 0), 2);
END";
                    using (var ratioRepository = new BaseRepostitory())
                    using (SqlCommand cmd = new SqlCommand(taxRatioSql, (SqlConnection)ratioRepository.DataConnection))
                    {
                        ratioRepository.DataConnection.Open();
                        cmd.Parameters.AddWithValue("@BillNo", billNo);
                        cmd.Parameters.AddWithValue("@BranchId", SessionContext.BranchId);
                        using (SqlDataReader rdr = cmd.ExecuteReader())
                        {
                            while (rdr.Read())
                            {
                                double tp = Math.Round(Convert.ToDouble(rdr["TaxPer"]), 2);
                                allByTax[tp] = Convert.ToDouble(rdr["AllTotal"]);
                                normalByTax[tp] = Convert.ToDouble(rdr["NormalTotal"]);
                            }
                        }
                    }

                    string taxCol = gstData.Columns.Contains("TaxPer") ? "TaxPer"
                        : (gstData.Columns.Contains("TaxPercentage") ? "TaxPercentage" : null);
                    if (taxCol != null)
                    {
                        for (int idx = gstData.Rows.Count - 1; idx >= 0; idx--)
                        {
                            DataRow row = gstData.Rows[idx];
                            if (row[taxCol] == DBNull.Value) continue;
                            double tp = Math.Round(Convert.ToDouble(row[taxCol]), 2);
                            if (!normalByTax.TryGetValue(tp, out double normTotal) || normTotal <= 0)
                            {
                                gstData.Rows.RemoveAt(idx);
                                continue;
                            }
                            double allTotal = allByTax.TryGetValue(tp, out double at) && at > 0 ? at : normTotal;
                            double ratio = normTotal / allTotal;
                            if (ratio < 0.9999)
                            {
                                foreach (DataColumn col in gstData.Columns)
                                {
                                    if (string.Equals(col.ColumnName, taxCol, StringComparison.OrdinalIgnoreCase)) continue;
                                    if (col.DataType == typeof(decimal) || col.DataType == typeof(double) || col.DataType == typeof(float))
                                    {
                                        if (row[col] != DBNull.Value)
                                            row[col] = Convert.ChangeType(Convert.ToDouble(row[col]) * ratio, col.DataType);
                                    }
                                }
                            }
                        }
                    }
                }

                // Set the data source for the subreport
                subreportDoc.SetDataSource(gstData);

                // Set parameters for the GST Summary subreport
                SetSubreportParameter(subreportDoc, "@BillNo", billNo);
                SetSubreportParameter(subreportDoc, "@BranchId", SessionContext.BranchId);
            }
            catch (Exception)
            {
                // Silently ignore subreport errors
            }
        }

        /// <summary>
        /// Handles Payment Details subreport with actual payment methods (UPI, Card, etc.)
        /// </summary>
        private void HandlePaymentDetailsSubreport(ReportDocument subreportDoc, Int64 billNo, double? normalOnlyCap = null)
        {
            try
            {
                // Create data source for Payment Details subreport
                DataTable paymentData = new DataTable();
                using (SqlCommand cmd = new SqlCommand("_POS_SPaymentDetails", (SqlConnection)cn.DataConnection))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@CompanyId", SessionContext.CompanyId);
                    cmd.Parameters.AddWithValue("@BranchId", SessionContext.BranchId);
                    cmd.Parameters.AddWithValue("@FinYearId", SessionContext.FinYearId);
                    cmd.Parameters.AddWithValue("@BillNo", billNo);
                    cmd.Parameters.AddWithValue("@_Operation", "GET_BY_BILLNO");

                    using (SqlDataAdapter adapt = new SqlDataAdapter(cmd))
                    {
                        adapt.Fill(paymentData);
                    }
                }

                if (normalOnlyCap.HasValue && paymentData.Rows.Count > 0)
                {
                    double remaining = normalOnlyCap.Value;
                    string[] amountCols = { "Amount", "PaidAmount", "TenderedAmount", "PaymentAmount" };
                    foreach (DataRow row in paymentData.Rows)
                    {
                        foreach (string col in amountCols)
                        {
                            if (paymentData.Columns.Contains(col) && row[col] != DBNull.Value)
                            {
                                double val = Convert.ToDouble(row[col]);
                                double capped = Math.Min(val, Math.Max(0, remaining));
                                row[col] = capped;
                            }
                        }
                        if (paymentData.Columns.Contains("Amount") && row["Amount"] != DBNull.Value)
                        {
                            remaining -= Convert.ToDouble(row["Amount"]);
                        }
                    }
                }

                // Set the data source for the subreport
                subreportDoc.SetDataSource(paymentData);
                SetSubreportParameter(subreportDoc, "@CompanyId", SessionContext.CompanyId);
                SetSubreportParameter(subreportDoc, "@BranchId", SessionContext.BranchId);
                SetSubreportParameter(subreportDoc, "@FinYearId", SessionContext.FinYearId);
                SetSubreportParameter(subreportDoc, "@BillNo", billNo);
                SetSubreportParameter(subreportDoc, "@PaymodeId", 0);
            }
            catch (Exception)
            {
                // Silently ignore report errors to prevent crashing print flow
            }
        }

        private sealed class BillBlackSplitInfo
        {
            public HashSet<int> BlackSlNos { get; } = new HashSet<int>();
            public HashSet<long> BlackItemIds { get; } = new HashSet<long>();
            public double NormalSubTotal { get; set; }
            public double NormalTaxAmt { get; set; }
            public double NormalTotal { get; set; }
            public double BlackTotal { get; set; }
            public DateTime BillDate { get; set; } = DateTime.Now;
            public bool HasBlackItems => BlackSlNos.Count > 0 || BlackItemIds.Count > 0;
            public bool HasNormalItems { get; set; }
        }

        private BillBlackSplitInfo GetBillBlackSplitInfo(long billNo)
        {
            var info = new BillBlackSplitInfo();
            try
            {
                const string sql = @"
IF OBJECT_ID('SDetails', 'U') IS NOT NULL
BEGIN
    SELECT
        D.SlNO,
        D.ItemId,
        D.BillDate,
        ISNULL(D.Amount, 0) AS Amount,
        ISNULL(D.TaxAmt, 0) AS TaxAmt,
        ISNULL(D.TotalAmount, 0) AS TotalAmount,
        ISNULL(D.IsBlackItem, ISNULL(IM.IsBlackItem, 0)) AS IsBlackItem
    FROM SDetails D WITH (NOLOCK)
    LEFT JOIN ItemMaster IM WITH (NOLOCK) ON D.ItemId = IM.ItemId
    WHERE D.BillNo = @BillNo
      AND (@BranchId = 0 OR D.BranchID = @BranchId);
END";
                using (var splitRepository = new BaseRepostitory())
                using (SqlCommand cmd = new SqlCommand(sql, (SqlConnection)splitRepository.DataConnection))
                {
                    cmd.Parameters.AddWithValue("@BillNo", billNo);
                    cmd.Parameters.AddWithValue("@BranchId", SessionContext.BranchId);
                    splitRepository.DataConnection.Open();

                    using (SqlDataReader rdr = cmd.ExecuteReader())
                    {
                        while (rdr.Read())
                        {
                            if (rdr["BillDate"] != DBNull.Value)
                                info.BillDate = Convert.ToDateTime(rdr["BillDate"]);

                            bool isBlack = rdr["IsBlackItem"] != DBNull.Value && Convert.ToBoolean(rdr["IsBlackItem"]);
                            double amt = Convert.ToDouble(rdr["Amount"]);
                            double tax = Convert.ToDouble(rdr["TaxAmt"]);
                            double total = Convert.ToDouble(rdr["TotalAmount"]);

                            if (isBlack)
                            {
                                if (rdr["SlNO"] != DBNull.Value)
                                    info.BlackSlNos.Add(Convert.ToInt32(rdr["SlNO"]));
                                if (rdr["ItemId"] != DBNull.Value)
                                    info.BlackItemIds.Add(Convert.ToInt64(rdr["ItemId"]));
                                info.BlackTotal += total;
                            }
                            else
                            {
                                info.HasNormalItems = true;
                                info.NormalSubTotal += amt;
                                info.NormalTaxAmt += tax;
                                info.NormalTotal += total;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"GetBillBlackSplitInfo warning: {ex.Message}");
            }

            return info;
        }

        private DataTable FilterNormalRowsForPrint(DataTable source, BillBlackSplitInfo splitInfo)
        {
            DataTable filtered = source.Clone();

            foreach (DataRow row in source.Rows)
            {
                if (!IsBlackBillRow(row, splitInfo))
                {
                    DataRow newRow = filtered.NewRow();
                    newRow.ItemArray = row.ItemArray;

                    // Update header/master total columns if present so Print 1 reflects only normal items
                    if (filtered.Columns.Contains("SubTotal")) newRow["SubTotal"] = splitInfo.NormalSubTotal;
                    if (filtered.Columns.Contains("TaxAmt")) newRow["TaxAmt"] = splitInfo.NormalTaxAmt;
                    if (filtered.Columns.Contains("NetAmount")) newRow["NetAmount"] = splitInfo.NormalTotal;
                    if (filtered.Columns.Contains("GrandTotal")) newRow["GrandTotal"] = splitInfo.NormalTotal;
                    if (filtered.Columns.Contains("TenderedAmount")) newRow["TenderedAmount"] = splitInfo.NormalTotal;
                    if (filtered.Columns.Contains("Balance")) newRow["Balance"] = 0;

                    filtered.Rows.Add(newRow);
                }
            }

            return filtered;
        }

        private static bool IsBlackBillRow(DataRow row, BillBlackSplitInfo splitInfo)
        {
            DataColumnCollection columns = row.Table.Columns;
            if (columns.Contains("SlNo") && row["SlNo"] != DBNull.Value)
            {
                return splitInfo.BlackSlNos.Contains(Convert.ToInt32(row["SlNo"]));
            }

            return columns.Contains("ItemId") && row["ItemId"] != DBNull.Value
                && splitInfo.BlackItemIds.Contains(Convert.ToInt64(row["ItemId"]));
        }

        private string ResolveInvoicePrinterName()
        {
            try
            {
                string currentPrinter = rpt.PrintOptions.PrinterName;
                if (string.IsNullOrEmpty(currentPrinter))
                {
                    currentPrinter = new PrinterSettings().PrinterName;
                }

                if (!string.IsNullOrEmpty(currentPrinter) &&
                   (currentPrinter.IndexOf("snbc", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    currentPrinter.IndexOf("lpneo", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    currentPrinter.IndexOf("tvse", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    currentPrinter.IndexOf("bple", StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    foreach (string printer in PrinterSettings.InstalledPrinters)
                    {
                        if (printer.IndexOf("snbc", StringComparison.OrdinalIgnoreCase) < 0 &&
                            printer.IndexOf("lpneo", StringComparison.OrdinalIgnoreCase) < 0 &&
                            printer.IndexOf("tvse", StringComparison.OrdinalIgnoreCase) < 0 &&
                            printer.IndexOf("bple", StringComparison.OrdinalIgnoreCase) < 0)
                        {
                            return printer;
                        }
                    }
                }

                return currentPrinter;
            }
            catch
            {
                return string.Empty;
            }
        }

        private PrintDocument CreateBlackSummarySlip(long billNo, BillBlackSplitInfo splitInfo, DataTable billRows, string printerName)
        {
            string[] headings = { "Qty", "Unit", "Unit price", "Amount" };
            var items = billRows.AsEnumerable()
                .Where(row => IsBlackBillRow(row, splitInfo))
                .Select(row => new
                {
                    Name = Convert.ToString(row["ItemName"]),
                    Values = new[]
                    {
                        string.Format("{0:0.####}", row["Qty"]),
                        Convert.ToString(row["Unit"]),
                        string.Format("{0:N2}", row["UnitPrice"]),
                        string.Format("{0:N2}", row["TotalAmount"])
                    }
                })
                .ToList();

            var document = new PrintDocument { DocumentName = $"Estimate_{billNo}" };
            if (!string.IsNullOrEmpty(printerName))
            {
                document.PrinterSettings.PrinterName = printerName;
            }

            int itemIndex = 0;
            document.BeginPrint += (sender, e) => itemIndex = 0;
            document.PrintPage += (sender, e) =>
            {
                Graphics graphics = e.Graphics;
                RectangleF printable = e.PageSettings.PrintableArea;
                const float left = 4f;
                const float columnGap = 4f;
                float width = Math.Min(printable.Width, 300f) - 2 * left;
                float y = 6f;

                using (var bodyFont = new Font("Segoe UI", 8f))
                using (var boldFont = new Font(bodyFont, FontStyle.Bold))
                using (var rightAlign = new StringFormat { Alignment = StringAlignment.Far, FormatFlags = StringFormatFlags.NoWrap })
                {
                    float lineHeight = (float)Math.Ceiling(bodyFont.GetHeight(graphics)) + 3f;
                    var columns = new RectangleF[headings.Length];
                    float columnRight = left + width;
                    for (int column = headings.Length - 1; column >= 0; column--)
                    {
                        float columnWidth = graphics.MeasureString(headings[column], boldFont).Width;
                        foreach (var item in items)
                        {
                            columnWidth = Math.Max(columnWidth, graphics.MeasureString(item.Values[column], bodyFont).Width);
                        }

                        columns[column] = new RectangleF(columnRight - columnWidth, 0f, columnWidth, lineHeight);
                        columnRight -= columnWidth + columnGap;
                    }
                    float nameWidth = columnRight - left;

                    graphics.DrawString($"Bill No  {billNo}", boldFont, Brushes.Black, left, y);
                    y += lineHeight;
                    graphics.DrawString($"Date  {splitInfo.BillDate:dd-MM-yyyy hh:mm tt}", bodyFont, Brushes.Black, left, y);
                    y += lineHeight + 4f;
                    graphics.DrawString("Item", boldFont, Brushes.Black, left, y);
                    DrawSlipColumns(graphics, boldFont, rightAlign, headings, columns, y);
                    y += lineHeight;
                    graphics.DrawLine(Pens.Black, left, y, left + width, y);
                    y += 4f;

                    float itemBottom = printable.Height - 3 * lineHeight - 14f;
                    int firstItemOnPage = itemIndex;
                    while (itemIndex < items.Count)
                    {
                        var item = items[itemIndex];
                        float rowHeight = Math.Max(lineHeight,
                            graphics.MeasureString(item.Name, bodyFont, new SizeF(nameWidth, float.MaxValue)).Height + 3f);
                        if (itemIndex > firstItemOnPage && y + rowHeight > itemBottom)
                        {
                            e.HasMorePages = true;
                            return;
                        }

                        rowHeight = Math.Min(rowHeight, Math.Max(lineHeight, itemBottom - y));
                        graphics.DrawString(item.Name, bodyFont, Brushes.Black, new RectangleF(left, y, nameWidth, rowHeight));
                        DrawSlipColumns(graphics, bodyFont, rightAlign, item.Values, columns, y);
                        y += rowHeight;
                        itemIndex++;
                    }

                    graphics.DrawLine(Pens.Black, left, y, left + width, y);
                    y += 4f;
                    DrawSlipTotal(graphics, bodyFont, rightAlign, "Normal Total", splitInfo.NormalTotal, new RectangleF(left, y, width, lineHeight));
                    y += lineHeight;
                    DrawSlipTotal(graphics, bodyFont, rightAlign, "Black Total", splitInfo.BlackTotal, new RectangleF(left, y, width, lineHeight));
                    y += lineHeight;
                    DrawSlipTotal(graphics, boldFont, rightAlign, "Grand Total", splitInfo.NormalTotal + splitInfo.BlackTotal, new RectangleF(left, y, width, lineHeight));
                }
            };

            return document;
        }

        private static void DrawSlipColumns(Graphics graphics, Font font, StringFormat alignment, string[] values, RectangleF[] columns, float y)
        {
            for (int column = 0; column < columns.Length; column++)
            {
                RectangleF bounds = columns[column];
                bounds.Y = y;
                graphics.DrawString(values[column], font, Brushes.Black, bounds, alignment);
            }
        }

        private static void DrawSlipTotal(Graphics graphics, Font font, StringFormat rightAlign, string text, double amount, RectangleF bounds)
        {
            graphics.DrawString(text, font, Brushes.Black, bounds.Location);
            graphics.DrawString($"{amount:N2}", font, Brushes.Black, bounds, rightAlign);
        }

        /// <summary>
        /// Handles standard subreports with common parameters
        /// </summary>
        private void HandleStandardSubreport(ReportDocument subreportDoc, Int64 billNo, string subreportName)
        {
            try
            {
                // Set standard parameters
                SetSubreportParameter(subreportDoc, "@BillNo", billNo);
                SetSubreportParameter(subreportDoc, "@BranchId", SessionContext.BranchId);
                SetSubreportParameter(subreportDoc, "@_Operations", "GETBILL");

                // Set data source for subreport
                try
                {
                    DataTable subreportData = sales.GetInvoicePrint(billNo);
                    subreportDoc.SetDataSource(subreportData);
                }
                catch (Exception)
                {
                    // Ignore data source errors
                }
            }
            catch (Exception)
            {
                // Ignore subreport setup errors
            }
        }

        private static void BindPurchaseReport(ReportDocument report, DataTable data)
        {
            int branchId = Convert.ToInt32(data.Rows[0]["BranchId"]);
            PurchasePrintBranding branding;
            using (var repository = new PurchasePrintBrandingRepository())
                branding = repository.Get(SessionContext.CompanyId, branchId);

            ApplyPurchaseBranding(report, data, branding);
        }

        private static void ApplyPurchaseBranding(ReportDocument report, DataTable data, PurchasePrintBranding branding)
        {
            if (branding != null)
            {
                var overrides = new Dictionary<string, string>
                {
                    ["CompanyName"] = branding.ShopName,
                    ["CompanyAddress1"] = branding.Address1,
                    ["CompanyAddress2"] = branding.Address2,
                    ["CompanyPhone"] = branding.Phone,
                    ["CompanyEmail"] = branding.Email
                };
                foreach (DataRow row in data.Rows)
                    foreach (var field in overrides)
                        if (!string.IsNullOrWhiteSpace(field.Value))
                            row[field.Key] = field.Value;
            }

            report.SetDataSource(data);
            if (branding != null && !branding.HideLogo)
                AddPurchaseLogo(report, branding.Logo ?? branding.CompanyLogo);
        }

        private static void AddPurchaseLogo(ReportDocument report, byte[] bytes)
        {
            if (bytes == null || bytes.Length == 0)
                return;

            string imagePath = Path.Combine(Path.GetTempPath(), $"nexoris-purchase-{Guid.NewGuid():N}.png");
            try
            {
                using (var stream = new MemoryStream(bytes))
                using (var source = Image.FromStream(stream, true, true))
                {
                    const int maximumWidth = 2700;
                    const int maximumHeight = 900;
                    const string pageFrameName = "PurchaseInvoiceFrame";
                    double scale = Math.Min((double)maximumWidth / source.Width, (double)maximumHeight / source.Height);
                    int width = Math.Max(1, (int)Math.Round(source.Width * scale));
                    int height = Math.Max(1, (int)Math.Round(source.Height * scale));

                    source.Save(imagePath, System.Drawing.Imaging.ImageFormat.Png);
                    var reportHeader = report.ReportDefinition.Sections["Section1"];
                    int originalHeaderHeight = reportHeader.Height;
                    var definition = report.ReportClientDocument.ReportDefController;
                    var title = definition.ReportDefinition.FindObjectByName("Text1");
                    int logoLeft = title.Left + (title.Width - width) / 2;
                    int logoTop = definition.ReportDefinition.FindObjectByName(pageFrameName) != null ? 145 : 0;
                    var controller = definition.ReportObjectController;
                    var section = definition.ReportDefinition.FindSectionByName("Section1");
                    var picture = controller.ImportPicture(imagePath, section, logoLeft, logoTop);
                    var resized = (CrystalDecisions.ReportAppServer.ReportDefModel.ISCRPictureObject)picture.Clone(true);
                    resized.Width = width;
                    resized.Height = height;
                    controller.Modify(picture, resized);

                    int offset = height + 125;
                    reportHeader = report.ReportDefinition.Sections["Section1"];
                    reportHeader.Height = Math.Max(reportHeader.Height, originalHeaderHeight + offset);
                    foreach (ReportObject entry in reportHeader.ReportObjects)
                        if (entry.Name != resized.Name && entry.Name != pageFrameName)
                            entry.Top += offset;
                    reportHeader.Height = originalHeaderHeight + offset;
                }
            }
            catch (ArgumentException ex)
            {
                System.Diagnostics.Debug.WriteLine($"Purchase print logo could not be decoded: {ex.Message}");
            }
            finally
            {
                try { File.Delete(imagePath); }
                catch (IOException ex) { System.Diagnostics.Debug.WriteLine(ex.Message); }
            }
        }

        private static void SetPurchaseReportDetails(ReportDocument report, DataTable data)
        {
            var header = data.Rows[0];
            string mode = Convert.ToString(header["Paymode"]).Trim();
            string order = data.Columns.Contains("PurchaseOrderNo")
                ? Convert.ToString(header["PurchaseOrderNo"]).Trim()
                : string.Empty;
            var rows = data.Rows.Cast<DataRow>().ToList();
            var unitQuantities = rows
                .GroupBy(row => Convert.ToString(row["Unit"]).Trim(), StringComparer.OrdinalIgnoreCase)
                .Select(group => $"{group.Sum(row => Convert.ToDecimal(row["Qty"])):#,0.##} " +
                    (string.IsNullOrWhiteSpace(group.Key) ? "unspecified unit" : group.Key));
            var summary = new List<string>
            {
                $"Item lines  {rows.Count:N0}",
                $"Total quantity  {string.Join("  |  ", unitQuantities)}"
            };

            var taxes = rows.Where(row => Convert.ToDecimal(row["ItemTaxAmt"]) != 0m)
                .GroupBy(row => Convert.ToDecimal(row["ItemTaxPer"]))
                .OrderBy(group => group.Key)
                .ToList();
            if (taxes.Count > 0)
            {
                summary.Add(string.Empty);
                summary.Add("Tax breakdown");
                foreach (var group in taxes)
                {
                    decimal taxableBase = group.Sum(row => Convert.ToDecimal(row["Amount"]) - Convert.ToDecimal(row["ItemTaxAmt"]));
                    decimal tax = group.Sum(row => Convert.ToDecimal(row["ItemTaxAmt"]));
                    summary.Add($"{group.Key:0.##}%  |  Taxable {taxableBase:N2}  |  Tax {tax:N2}");
                }
            }

            string generatedOn = $"Generated on  {DateTime.Now:dd-MM-yyyy hh:mm tt}";
            if (!string.IsNullOrWhiteSpace(SessionContext.UserName))
                generatedOn += $"  by {SessionContext.UserName.Trim()}";

            var text = new Dictionary<string, string>
            {
                ["PurchasePaymentLabel"] = string.IsNullOrWhiteSpace(mode) ? "" : "Payment Mode",
                ["PurchasePaymentMode"] = mode,
                ["PurchaseOrderLabel"] = string.IsNullOrWhiteSpace(order) ? "" : "PO No.",
                ["PurchaseOrderReference"] = order,
                ["PurchaseReceivingSummary"] = string.Join(Environment.NewLine, summary),
                ["PurchaseGeneratedOn"] = generatedOn
            };
            foreach (Section section in report.ReportDefinition.Sections)
            {
                foreach (ReportObject reportObject in section.ReportObjects)
                {
                    if (reportObject is TextObject field && text.TryGetValue(field.Name, out string value))
                        field.Text = value;
                }
            }
        }

        /// <summary>
        /// Sets a main report parameter when it exists in the template.
        /// </summary>
        private void SetMainReportParameter(ReportDocument reportDoc, string parameterName, object value)
        {
            try
            {
                reportDoc.SetParameterValue(parameterName, value);
            }
            catch (Exception)
            {
                // Parameter not found, ignore
            }
        }

        /// <summary>
        /// Helper method to safely set subreport parameters
        /// </summary>
        private void SetSubreportParameter(ReportDocument subreportDoc, string parameterName, object value)
        {
            try
            {
                subreportDoc.SetParameterValue(parameterName, value);
            }
            catch (Exception)
            {
                // Parameter not found, ignore
            }
        }

        public void printReport()
        {
            string reportFileName = "Sales_Daily.rpt";
            string reportPath = ResolveReportPath(reportFileName);
            if (reportPath == null)
            {
                return;
            }

            try
            {
                rpt.Load(reportPath);
                setReportConnection(rpt);
                crystalReportViewer1.ReportSource = rpt;

                // Prevent printing to barcode printers if Windows changed the default printer
                try
                {
                    string currentPrinter = rpt.PrintOptions.PrinterName;
                    if (string.IsNullOrEmpty(currentPrinter))
                    {
                        currentPrinter = new System.Drawing.Printing.PrinterSettings().PrinterName;
                    }

                    if (!string.IsNullOrEmpty(currentPrinter) &&
                       (currentPrinter.IndexOf("snbc", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        currentPrinter.IndexOf("lpneo", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        currentPrinter.IndexOf("tvse", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        currentPrinter.IndexOf("bple", StringComparison.OrdinalIgnoreCase) >= 0))
                    {
                        foreach (string printer in System.Drawing.Printing.PrinterSettings.InstalledPrinters)
                        {
                            if (printer.IndexOf("snbc", StringComparison.OrdinalIgnoreCase) < 0 &&
                                printer.IndexOf("lpneo", StringComparison.OrdinalIgnoreCase) < 0 &&
                                printer.IndexOf("tvse", StringComparison.OrdinalIgnoreCase) < 0 &&
                                printer.IndexOf("bple", StringComparison.OrdinalIgnoreCase) < 0)
                            {
                                rpt.PrintOptions.PrinterName = printer;
                                break;
                            }
                        }
                    }
                }
                catch (Exception)
                {
                    // Ignore printer enumeration errors
                }

                rpt.PrintToPrinter(1, false, 0, 0);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading report: {ex.Message}", "Report Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private string ResolveReportPath(string reportFileName)
        {
            List<string> possiblePaths = new List<string>
            {
                Path.Combine(Application.StartupPath, "Reports", reportFileName),
                Path.Combine(Application.StartupPath, reportFileName),
                Path.Combine(Application.StartupPath, "..", "Reportrpt", reportFileName),
                Path.Combine(Application.StartupPath, "..", "..", "Reportrpt", reportFileName),
                Path.Combine(Application.StartupPath, "..", "CrsReports", reportFileName),
                Path.Combine(Application.StartupPath, "..", "..", "CrsReports", reportFileName)
            };

            foreach (string path in possiblePaths)
            {
                if (File.Exists(path))
                {
                    return path;
                }
            }

            string pathsChecked = string.Join("\n", possiblePaths);
            MessageBox.Show($"Report file '{reportFileName}' not found in any of these locations:\n\n{pathsChecked}\n\nPlease ensure the file exists and the application has read permissions.", "Report Load Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return null;
        }
    }
}
