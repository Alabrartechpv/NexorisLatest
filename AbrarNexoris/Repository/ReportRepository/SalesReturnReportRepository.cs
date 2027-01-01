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
    public class SalesReturnBillsWithDetailsResult
    {
        public List<SalesReturnReportMaster> Masters { get; set; } = new List<SalesReturnReportMaster>();
        public List<SalesReturnReportDetail> Details { get; set; } = new List<SalesReturnReportDetail>();
    }

    public class SalesReturnReportRepository : BaseRepostitory
    {
        /// <summary>
        /// Get Sales Return Report Details for a specific Return Number using the stored procedure
        /// </summary>
        /// <param name="sReturnNo">Sales Return Number to get details for</param>
        /// <returns>SalesReturnReportData containing master and detail information</returns>
        public SalesReturnReportData GetSalesReturnReportDetails(int sReturnNo)
        {
            SalesReturnReportData reportData = new SalesReturnReportData();
            DataConnection.Open();

            try
            {
                using (SqlCommand cmd = new SqlCommand(STOREDPROCEDURE._POS_SalesReturn_Details_for_Report, (SqlConnection)DataConnection))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@SReturnNo", sReturnNo);

                    using (SqlDataAdapter adapt = new SqlDataAdapter(cmd))
                    {
                        DataSet ds = new DataSet();
                        adapt.Fill(ds);

                        // First table contains master data (SReturnMaster table)
                        if (ds.Tables.Count > 0 && ds.Tables[0] != null && ds.Tables[0].Rows.Count > 0)
                        {
                            var masterRow = ds.Tables[0].Rows[0];
                            reportData.Master = new SalesReturnReportMaster
                            {
                                SReturnNo = Convert.ToInt32(masterRow["SReturnNo"]),
                                SReturnDate = Convert.ToDateTime(masterRow["SReturnDate"]),
                                InvoiceNo = masterRow["InvoiceNo"]?.ToString(),
                                InvoiceDate = Convert.ToDateTime(masterRow["InvoiceDate"]),
                                CustomerName = masterRow["CustomerName"]?.ToString(),
                                Paymode = masterRow["Paymode"]?.ToString(),
                                SubTotal = Convert.ToDouble(masterRow["SubTotal"]),
                                GrandTotal = Convert.ToDouble(masterRow["GrandTotal"])
                            };
                        }

                        // Second table contains detail data (SReturnDetails table)
                        if (ds.Tables.Count > 1 && ds.Tables[1] != null && ds.Tables[1].Rows.Count > 0)
                        {
                            reportData.Details = new List<SalesReturnReportDetail>();

                            foreach (DataRow detailRow in ds.Tables[1].Rows)
                            {
                                var detail = new SalesReturnReportDetail
                                {
                                    SReturnNo = sReturnNo,
                                    SlNo = Convert.ToInt32(detailRow["SlNo"]),
                                    ItemName = detailRow["ItemName"]?.ToString(),
                                    Unit = detailRow["Unit"]?.ToString(),
                                    Packing = detailRow["Packing"]?.ToString(),
                                    Qty = Convert.ToDouble(detailRow["Qty"]),
                                    SalesPrice = Convert.ToDouble(detailRow["SalesPrice"]),
                                    // Database stores percentage values as basis points (multiplied by 100)
                                    TaxPer = Convert.ToDouble(detailRow["TaxPer"]) / 100,
                                    TaxAmt = Convert.ToDouble(detailRow["TaxAmt"]),
                                    Amount = Convert.ToDouble(detailRow["Amount"]),
                                    Reason = detailRow["Reason"]?.ToString()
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
                throw new Exception($"Error retrieving sales return report details for Return No: {sReturnNo}. {ex.Message}", ex);
            }
            finally
            {
                DataConnection.Close();
            }

            return reportData;
        }

        /// <summary>
        /// Get all sales return records for a date range (for master grid) using stored procedure
        /// </summary>
        /// <param name="fromDate">Start date</param>
        /// <param name="toDate">End date</param>
        /// <param name="branchId">Branch ID</param>
        /// <returns>List of sales return records</returns>
        public List<SalesReturnReportMaster> GetSalesReturnRecords(DateTime fromDate, DateTime toDate, int branchId = 0)
        {
            List<SalesReturnReportMaster> returns = new List<SalesReturnReportMaster>();
            DataConnection.Open();

            try
            {
                using (SqlCommand cmd = new SqlCommand(STOREDPROCEDURE._POS_SalesReturn_Master_for_Report, (SqlConnection)DataConnection))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@FromDate", fromDate);
                    cmd.Parameters.AddWithValue("@ToDate", toDate);
                    cmd.Parameters.AddWithValue("@BranchId", branchId); // Always pass BranchId

                    using (SqlDataAdapter adapt = new SqlDataAdapter(cmd))
                    {
                        DataTable dt = new DataTable();
                        adapt.Fill(dt);

                        if (dt != null && dt.Rows.Count > 0)
                        {
                            // Manual mapping to handle case-sensitive column names
                            foreach (DataRow row in dt.Rows)
                            {
                                returns.Add(new SalesReturnReportMaster
                                {
                                    SReturnNo = Convert.ToInt32(row["SReturnNo"]),
                                    SReturnDate = Convert.ToDateTime(row["SReturnDate"]),
                                    InvoiceNo = row["InvoiceNo"]?.ToString() ?? "",
                                    InvoiceDate = Convert.ToDateTime(row["InvoiceDate"]),
                                    CustomerName = row["CustomerName"]?.ToString() ?? "",
                                    Paymode = row["Paymode"]?.ToString() ?? "",
                                    SubTotal = Convert.ToDouble(row["SubTotal"]),
                                    GrandTotal = Convert.ToDouble(row["GrandTotal"])
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Error retrieving sales return records. {ex.Message}", ex);
            }
            finally
            {
                DataConnection.Close();
            }

            return returns;
        }

        /// <summary>
        /// Fast 1-call loader: returns both sales return master bills and all detail lines in ONE round-trip
        /// (eliminates N+1 per-return stored procedure calls).
        /// </summary>
        public SalesReturnBillsWithDetailsResult GetSalesReturnBillsWithDetails(DateTime fromDate, DateTime toDate, int branchId = 0)
        {
            var result = new SalesReturnBillsWithDetailsResult();
            bool openedHere = false;

            try
            {
                if (DataConnection.State != ConnectionState.Open)
                {
                    DataConnection.Open();
                    openedHere = true;
                }

                string sql = @"
SELECT
    srm.SReturnNo,
    srm.SReturnDate,
    ISNULL(srm.InvoiceNo, '') AS InvoiceNo,
    ISNULL(srm.InvoiceDate, srm.SReturnDate) AS InvoiceDate,
    ISNULL(srm.CustomerName, '') AS CustomerName,
    ISNULL(srm.Paymode, '') AS Paymode,
    CAST(ISNULL(srm.SubTotal, 0) AS FLOAT) AS SubTotal,
    CAST(ISNULL(srm.GrandTotal, 0) AS FLOAT) AS GrandTotal
INTO #SReturnMasterFiltered
FROM dbo.SReturnMaster srm WITH (NOLOCK)
WHERE srm.SReturnDate >= @FromDate
  AND srm.SReturnDate < DATEADD(DAY, 1, @ToDate)
  AND (@BranchId <= 0 OR srm.BranchId = @BranchId)
  AND ISNULL(srm.CancelFlag, 0) = 0
OPTION (RECOMPILE);

SELECT SReturnNo, SReturnDate, InvoiceNo, InvoiceDate, CustomerName, Paymode, SubTotal, GrandTotal
FROM #SReturnMasterFiltered
ORDER BY SReturnDate DESC, SReturnNo DESC;

SELECT
    srd.SReturnNo,
    ISNULL(srd.SlNo, 0) AS SlNo,
    ISNULL(srd.ItemName, '') AS ItemName,
    ISNULL(srd.Unit, '') AS Unit,
    CAST(ISNULL(srd.Packing, 1) AS VARCHAR(50)) AS Packing,
    CAST(ISNULL(srd.Qty, 0) AS FLOAT) AS Qty,
    CAST(ISNULL(srd.SalesPrice, 0) AS FLOAT) AS SalesPrice,
    CAST(ISNULL(srd.TaxPer, 0) AS FLOAT) AS TaxPer,
    CAST(ISNULL(srd.TaxAmt, 0) AS FLOAT) AS TaxAmt,
    CAST(ISNULL(srd.Amount, 0) AS FLOAT) AS Amount,
    ISNULL(srd.Reason, '') AS Reason
FROM dbo.SReturnDetails srd WITH (NOLOCK)
INNER JOIN #SReturnMasterFiltered m ON m.SReturnNo = srd.SReturnNo
WHERE (@BranchId <= 0 OR srd.BranchID = @BranchId)
ORDER BY srd.SReturnNo DESC, srd.SlNo ASC
OPTION (RECOMPILE);

DROP TABLE #SReturnMasterFiltered;";

                using (SqlCommand cmd = new SqlCommand(sql, (SqlConnection)DataConnection))
                {
                    cmd.CommandTimeout = 60;
                    cmd.Parameters.Add("@FromDate", SqlDbType.DateTime).Value = fromDate.Date;
                    cmd.Parameters.Add("@ToDate", SqlDbType.DateTime).Value = toDate.Date;
                    cmd.Parameters.Add("@BranchId", SqlDbType.Int).Value = branchId;

                    using (SqlDataAdapter adapt = new SqlDataAdapter(cmd))
                    {
                        DataSet ds = new DataSet();
                        adapt.Fill(ds);

                        if (ds.Tables.Count > 0 && ds.Tables[0] != null)
                        {
                            foreach (DataRow row in ds.Tables[0].Rows)
                            {
                                result.Masters.Add(new SalesReturnReportMaster
                                {
                                    SReturnNo = row["SReturnNo"] != DBNull.Value ? Convert.ToInt32(row["SReturnNo"]) : 0,
                                    SReturnDate = row["SReturnDate"] != DBNull.Value ? Convert.ToDateTime(row["SReturnDate"]) : DateTime.MinValue,
                                    InvoiceNo = row["InvoiceNo"] != DBNull.Value ? row["InvoiceNo"].ToString() : "",
                                    InvoiceDate = row["InvoiceDate"] != DBNull.Value ? Convert.ToDateTime(row["InvoiceDate"]) : DateTime.MinValue,
                                    CustomerName = row["CustomerName"] != DBNull.Value ? row["CustomerName"].ToString() : "",
                                    Paymode = row["Paymode"] != DBNull.Value ? row["Paymode"].ToString() : "",
                                    SubTotal = row["SubTotal"] != DBNull.Value ? Convert.ToDouble(row["SubTotal"]) : 0.0,
                                    GrandTotal = row["GrandTotal"] != DBNull.Value ? Convert.ToDouble(row["GrandTotal"]) : 0.0
                                });
                            }
                        }

                        if (ds.Tables.Count > 1 && ds.Tables[1] != null)
                        {
                            foreach (DataRow detailRow in ds.Tables[1].Rows)
                            {
                                result.Details.Add(new SalesReturnReportDetail
                                {
                                    SReturnNo = detailRow["SReturnNo"] != DBNull.Value ? Convert.ToInt32(detailRow["SReturnNo"]) : 0,
                                    SlNo = detailRow["SlNo"] != DBNull.Value ? Convert.ToInt32(detailRow["SlNo"]) : 0,
                                    ItemName = detailRow["ItemName"] != DBNull.Value ? detailRow["ItemName"].ToString() : "",
                                    Unit = detailRow["Unit"] != DBNull.Value ? detailRow["Unit"].ToString() : "",
                                    Packing = detailRow["Packing"] != DBNull.Value ? detailRow["Packing"].ToString() : "",
                                    Qty = detailRow["Qty"] != DBNull.Value ? Convert.ToDouble(detailRow["Qty"]) : 0.0,
                                    SalesPrice = detailRow["SalesPrice"] != DBNull.Value ? Convert.ToDouble(detailRow["SalesPrice"]) : 0.0,
                                    TaxPer = detailRow["TaxPer"] != DBNull.Value ? Convert.ToDouble(detailRow["TaxPer"]) / 100 : 0.0,
                                    TaxAmt = detailRow["TaxAmt"] != DBNull.Value ? Convert.ToDouble(detailRow["TaxAmt"]) : 0.0,
                                    Amount = detailRow["Amount"] != DBNull.Value ? Convert.ToDouble(detailRow["Amount"]) : 0.0,
                                    Reason = detailRow["Reason"] != DBNull.Value ? detailRow["Reason"].ToString() : ""
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Error retrieving sales return report with details. {ex.Message}", ex);
            }
            finally
            {
                if (openedHere && DataConnection.State == ConnectionState.Open)
                {
                    DataConnection.Close();
                }
            }

            return result;
        }
    }
}
