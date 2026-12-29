using ModelClass;
using ModelClass.Report;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Repository.ReportRepository
{
    public class SalesReportRepository : BaseRepostitory
    {
        private static double SafeDouble(object value)
        {
            if (value == null || value == DBNull.Value) return 0;
            return Convert.ToDouble(value);
        }

        private static int SafeInt(object value)
        {
            if (value == null || value == DBNull.Value) return 0;
            return Convert.ToInt32(value);
        }

        public List<Sales_Daily> getSales(Requestfrm request)
        {
            List<Sales_Daily> list = new List<Sales_Daily>();
            if (DataConnection.State != ConnectionState.Open)
                DataConnection.Open();
            try
            {
                using (SqlCommand cmd = new SqlCommand(STOREDPROCEDURE._POS_SALES_REPORT, (SqlConnection)DataConnection))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    DateTime effectiveToDate = request.ToDate.TimeOfDay == TimeSpan.Zero ? request.ToDate.Date.AddDays(1).AddMilliseconds(-3) : request.ToDate;
                    cmd.Parameters.AddWithValue("@FromDate", request.FromDate);
                    cmd.Parameters.AddWithValue("@ToDate", effectiveToDate);
                    cmd.Parameters.AddWithValue("@BranchId", request.BranchId);
                    cmd.Parameters.AddWithValue("@_Operation", "DAILYSALES");
                    using (SqlDataAdapter adapt = new SqlDataAdapter(cmd))
                    {
                        DataSet ds = new DataSet();
                        adapt.Fill(ds);
                        if ((ds != null) && (ds.Tables.Count > 0) && (ds.Tables[0] != null) && (ds.Tables[0].Rows.Count > 0))
                        {
                            list = ds.Tables[0].ToListOfObject<Sales_Daily>();
                        }
                    }
                }
            }
            catch
            {
                throw;
            }
            finally
            {
                if (DataConnection.State == ConnectionState.Open)
                    DataConnection.Close();
            }
            return list;
        }

        /// <summary>
        /// Get Sales Report Details for a specific Bill Number using the stored procedure
        /// </summary>
        /// <param name="billNo">Bill Number to get details for</param>
        /// <param name="fromDate">Start date for filtering</param>
        /// <param name="toDate">End date for filtering</param>
        /// <returns>SalesReportData containing master and detail information</returns>
        public SalesReportData GetSalesReportDetails(int billNo, DateTime fromDate, DateTime toDate, bool includeBlack = false)
        {
            SalesReportData reportData = new SalesReportData();
            if (DataConnection.State != ConnectionState.Open)
                DataConnection.Open();

            try
            {
                using (SqlCommand cmd = new SqlCommand(STOREDPROCEDURE._POS_Sales_Details_for_Report, (SqlConnection)DataConnection))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    DateTime effectiveToDate = toDate.TimeOfDay == TimeSpan.Zero ? toDate.Date.AddDays(1).AddMilliseconds(-3) : toDate;
                    cmd.Parameters.AddWithValue("@FromDate", fromDate);
                    cmd.Parameters.AddWithValue("@ToDate", effectiveToDate);
                    cmd.Parameters.AddWithValue("@BillNo", billNo);
                    cmd.Parameters.AddWithValue("@IncludeBlack", includeBlack ? 1 : 0);

                    using (SqlDataAdapter adapt = new SqlDataAdapter(cmd))
                    {
                        DataSet ds = new DataSet();
                        adapt.Fill(ds);

                        // First table contains master data (SMaster table)
                        if (ds.Tables.Count > 0 && ds.Tables[0] != null && ds.Tables[0].Rows.Count > 0)
                        {
                            var masterRow = ds.Tables[0].Rows[0];
                            reportData.Master = new SalesReportMaster
                            {
                                BillNo = Convert.ToInt32(masterRow["BillNo"]),
                                BillDate = Convert.ToDateTime(masterRow["BillDate"]),
                                CustomerName = masterRow["customername"]?.ToString(),
                                PaymodeName = masterRow["paymodename"]?.ToString(),
                                // TaxPer removed from master table in stored procedure
                                TaxPer = 0, // Not available in master
                                TaxAmt = SafeDouble(masterRow["TaxAmt"]),
                                SubTotal = SafeDouble(masterRow["SubTotal"]),
                                NetAmount = SafeDouble(masterRow["NetAmount"]),
                                Profit = SafeDouble(masterRow["Profit"])
                            };
                        }

                        // Second table contains detail data (SDetails table)
                        if (ds.Tables.Count > 1 && ds.Tables[1] != null && ds.Tables[1].Rows.Count > 0)
                        {
                            reportData.Details = new List<SalesReportDetail>();

                            foreach (DataRow detailRow in ds.Tables[1].Rows)
                            {
                                var detail = new SalesReportDetail
                                {
                                    BillNo = billNo, // Use the parameter value
                                    SlNo = SafeInt(detailRow["slno"]),
                                    ItemName = detailRow["ItemName"]?.ToString(),
                                    Barcode = detailRow["barcode"]?.ToString(),
                                    Unit = detailRow["Unit"]?.ToString(),
                                    Packing = detailRow["Packing"]?.ToString(),
                                    Qty = SafeDouble(detailRow["qty"]),
                                    UnitPrice = SafeDouble(detailRow["UnitPrice"]),
                                    Amount = SafeDouble(detailRow["amount"]),
                                    // Database stores percentage values as basis points (multiplied by 100)
                                    // e.g., 3000 = 30%, 1200 = 12%, 3750 = 37.5%
                                    // So we need to divide by 100 to get actual percentage
                                    MarginPer = SafeDouble(detailRow["MarginPer"]) / 100,
                                    Profit = SafeDouble(detailRow["MarginAmt"]),  // Renamed from MarginAmt to Profit
                                    TaxPer = SafeDouble(detailRow["TaxPer"]) / 100,
                                    TaxAmt = SafeDouble(detailRow["TaxAmt"]),
                                    TotalAmount = SafeDouble(detailRow["TotalAmount"]),
                                    GroupName = detailRow.Table.Columns.Contains("GroupName") ? detailRow["GroupName"]?.ToString() : (detailRow.Table.Columns.Contains("Group") ? detailRow["Group"]?.ToString() : string.Empty),
                                    CategoryName = detailRow.Table.Columns.Contains("CategoryName") ? detailRow["CategoryName"]?.ToString() : (detailRow.Table.Columns.Contains("Category") ? detailRow["Category"]?.ToString() : string.Empty)
                                };
                                reportData.Details.Add(detail);
                            }

                            // Link details to master
                            if (reportData.Master != null)
                            {
                                reportData.Master.Details = reportData.Details;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Error retrieving sales report details for Bill No: {billNo}. {ex.Message}", ex);
            }
            finally
            {
                DataConnection.Close();
            }

            return reportData;
        }

        /// <summary>
        /// Get all sales bills for a date range (for master grid) using stored procedure
        /// </summary>
        /// <param name="fromDate">Start date</param>
        /// <param name="toDate">End date</param>
        /// <param name="branchId">Branch ID</param>
        /// <returns>List of sales bills</returns>
        public List<SalesReportMaster> GetSalesBills(DateTime fromDate, DateTime toDate, int branchId = 0, bool includeBlack = false)
        {
            List<SalesReportMaster> bills = new List<SalesReportMaster>();
            if (DataConnection.State != ConnectionState.Open)
                DataConnection.Open();

            try
            {
                using (SqlCommand cmd = new SqlCommand(STOREDPROCEDURE._POS_Sales_Master_for_Report, (SqlConnection)DataConnection))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    DateTime effectiveToDate = toDate.TimeOfDay == TimeSpan.Zero ? toDate.Date.AddDays(1).AddMilliseconds(-3) : toDate;
                    cmd.Parameters.AddWithValue("@FromDate", fromDate);
                    cmd.Parameters.AddWithValue("@ToDate", effectiveToDate);

                    if (branchId > 0)
                    {
                        cmd.Parameters.AddWithValue("@BranchId", branchId);
                    }
                    cmd.Parameters.AddWithValue("@IncludeBlack", includeBlack ? 1 : 0);

                    using (SqlDataAdapter adapt = new SqlDataAdapter(cmd))
                    {
                        DataTable dt = new DataTable();
                        adapt.Fill(dt);

                        if (dt != null && dt.Rows.Count > 0)
                        {
                            // Manual mapping to handle case-sensitive column names
                            foreach (DataRow row in dt.Rows)
                            {
                                bills.Add(new SalesReportMaster
                                {
                                    BillNo = Convert.ToInt32(row["BillNo"]),
                                    BillDate = Convert.ToDateTime(row["BillDate"]),
                                    CustomerName = row["customername"]?.ToString() ?? "",
                                    PaymodeName = row["paymodename"]?.ToString() ?? "",
                            CashMode = row.Table.Columns.Contains("CashMode") ? (row["CashMode"]?.ToString() ?? "") : "",
                                    TaxAmt = SafeDouble(row["TaxAmt"]),
                                    SubTotal = SafeDouble(row["SubTotal"]),
                                    NetAmount = SafeDouble(row["NetAmount"]),
                                    Profit = SafeDouble(row["Profit"])
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Error retrieving sales bills. {ex.Message}", ex);
            }
            finally
            {
                DataConnection.Close();
            }

            return bills;
        }

        public sealed class SalesBillsWithDetailsResult
        {
            public List<SalesReportMaster> Bills { get; set; } = new List<SalesReportMaster>();
            public Dictionary<int, List<SalesReportDetail>> DetailsByBill { get; set; } = new Dictionary<int, List<SalesReportDetail>>();
        }

        public SalesBillsWithDetailsResult GetSalesBillsWithDetails(DateTime fromDate, DateTime toDate, int branchId = 0, bool includeBlack = false)
        {
            var result = new SalesBillsWithDetailsResult();
            var bills = result.Bills;
            var detailsByBill = result.DetailsByBill;
            if (DataConnection.State != ConnectionState.Open)
                DataConnection.Open();

            try
            {
                using (SqlCommand cmd = new SqlCommand("dbo.POS_SalesDetailsReport_Fast", (SqlConnection)DataConnection))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.CommandTimeout = 120;
                    DateTime effectiveToDate = toDate.TimeOfDay == TimeSpan.Zero ? toDate.Date.AddDays(1).AddMilliseconds(-3) : toDate;
                    cmd.Parameters.AddWithValue("@FromDate", fromDate);
                    cmd.Parameters.AddWithValue("@ToDate", effectiveToDate);
                    cmd.Parameters.AddWithValue("@BranchId", branchId);
                    cmd.Parameters.AddWithValue("@IncludeBlack", includeBlack ? 1 : 0);

                    using (SqlDataAdapter adapt = new SqlDataAdapter(cmd))
                    {
                        DataSet ds = new DataSet();
                        adapt.Fill(ds);

                        if (ds.Tables.Count > 0 && ds.Tables[0] != null)
                        {
                            foreach (DataRow row in ds.Tables[0].Rows)
                            {
                                bills.Add(new SalesReportMaster
                                {
                                    BillNo = Convert.ToInt32(row["BillNo"]),
                                    BillDate = Convert.ToDateTime(row["BillDate"]),
                                    CustomerName = row["customername"]?.ToString() ?? "",
                                    PaymodeName = row["paymodename"]?.ToString() ?? "",
                                    CashMode = row.Table.Columns.Contains("CashMode") ? (row["CashMode"]?.ToString() ?? "") : "",
                                    TaxAmt = SafeDouble(row["TaxAmt"]),
                                    SubTotal = SafeDouble(row["SubTotal"]),
                                    NetAmount = SafeDouble(row["NetAmount"]),
                                    Profit = SafeDouble(row["Profit"])
                                });
                            }
                        }

                        if (ds.Tables.Count > 1 && ds.Tables[1] != null)
                        {
                            foreach (DataRow detailRow in ds.Tables[1].Rows)
                            {
                                int bNo = Convert.ToInt32(detailRow["BillNo"]);
                                List<SalesReportDetail> list;
                                if (!detailsByBill.TryGetValue(bNo, out list))
                                {
                                    list = new List<SalesReportDetail>();
                                    detailsByBill[bNo] = list;
                                }

                                list.Add(new SalesReportDetail
                                {
                                    BillNo = bNo,
                                    SlNo = SafeInt(detailRow["slno"]),
                                    ItemName = detailRow["ItemName"]?.ToString() ?? "",
                                    Barcode = detailRow["barcode"]?.ToString() ?? "",
                                    Unit = detailRow["Unit"]?.ToString() ?? "",
                                    Packing = detailRow["Packing"]?.ToString() ?? "",
                                    Qty = SafeDouble(detailRow["qty"]),
                                    UnitPrice = SafeDouble(detailRow["UnitPrice"]),
                                    Amount = SafeDouble(detailRow["amount"]),
                                    MarginPer = SafeDouble(detailRow["MarginPer"]) / 100,
                                    Profit = SafeDouble(detailRow["MarginAmt"]),
                                    TaxPer = SafeDouble(detailRow["TaxPer"]) / 100,
                                    TaxAmt = SafeDouble(detailRow["TaxAmt"]),
                                    TotalAmount = SafeDouble(detailRow["TotalAmount"]),
                                    GroupName = detailRow.Table.Columns.Contains("GroupName") ? detailRow["GroupName"]?.ToString() ?? "" : "",
                                    CategoryName = detailRow.Table.Columns.Contains("CategoryName") ? detailRow["CategoryName"]?.ToString() ?? "" : ""
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Error retrieving fast sales details report. {ex.Message}", ex);
            }
            finally
            {
                if (DataConnection.State == ConnectionState.Open)
                    DataConnection.Close();
            }

            return result;
        }
    }
}
