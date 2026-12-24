using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;

namespace Repository.ReportRepository
{
    public sealed class BlackItemSalesItemRow
    {
        public long ItemId { get; set; }
        public string Barcode { get; set; }
        public string ItemName { get; set; }
        public string Unit { get; set; }
        public decimal Qty { get; set; }
        public decimal AvgRate { get; set; }
        public decimal Amount { get; set; }
        public decimal DiscountAmt { get; set; }
        public decimal TaxAmt { get; set; }
        public decimal NetAmount { get; set; }
        public decimal Profit { get; set; }
    }

    public sealed class BlackItemSalesBillRow
    {
        public long BillNo { get; set; }
        public DateTime BillDate { get; set; }
        public string CustomerName { get; set; }
        public string PaymodeName { get; set; }
        public int BlackItemCount { get; set; }
        public decimal BlackQty { get; set; }
        public decimal BlackTotal { get; set; }
        public decimal NormalTotal { get; set; }
        public decimal GrandTotal { get; set; }
        public decimal Profit { get; set; }
    }

    public sealed class BlackItemSalesDetailRow
    {
        public long BillNo { get; set; }
        public int SlNo { get; set; }
        public string Barcode { get; set; }
        public string ItemName { get; set; }
        public string Unit { get; set; }
        public decimal Qty { get; set; }
        public decimal Rate { get; set; }
        public decimal Amount { get; set; }
        public decimal DiscountAmt { get; set; }
        public decimal TaxAmt { get; set; }
        public decimal NetAmount { get; set; }
        public decimal Profit { get; set; }
    }

    public sealed class BlackItemSalesReportResult
    {
        public List<BlackItemSalesItemRow> Items { get; set; } = new List<BlackItemSalesItemRow>();
        public List<BlackItemSalesBillRow> Bills { get; set; } = new List<BlackItemSalesBillRow>();
        public List<BlackItemSalesDetailRow> BillDetails { get; set; } = new List<BlackItemSalesDetailRow>();
    }

    public class BlackItemSalesReportRepository : BaseRepostitory
    {
        private static bool _schemaEnsured = false;

        private void EnsureColumns(SqlConnection conn)
        {
            if (_schemaEnsured)
                return;

            const string ddl = @"
IF OBJECT_ID(N'dbo.ItemMaster', 'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.ItemMaster') AND name = 'IsBlackItem')
    ALTER TABLE dbo.ItemMaster ADD IsBlackItem BIT NOT NULL DEFAULT 0;

IF OBJECT_ID(N'dbo.SDetails', 'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.SDetails') AND name = 'IsBlackItem')
    ALTER TABLE dbo.SDetails ADD IsBlackItem BIT NOT NULL DEFAULT 0;";

            using (var cmd = new SqlCommand(ddl, conn))
            {
                cmd.ExecuteNonQuery();
            }

            _schemaEnsured = true;
        }

        public BlackItemSalesReportResult GetReport(DateTime fromDate, DateTime toDate, int branchId, int companyId, int finYearId, string searchText)
        {
            var result = new BlackItemSalesReportResult();
            string cleanSearch = string.IsNullOrWhiteSpace(searchText) ? null : searchText.Trim();
            DateTime startDate = fromDate.Date;
            DateTime endDate = toDate.Date;

            using (var conn = new SqlConnection(((SqlConnection)DataConnection).ConnectionString))
            {
                conn.Open();
                EnsureColumns(conn);

                const string itemSql = @"
IF OBJECT_ID(N'dbo.SMaster', 'U') IS NOT NULL AND OBJECT_ID(N'dbo.SDetails', 'U') IS NOT NULL
BEGIN
    SELECT
        ISNULL(D.ItemId, 0) AS ItemId,
        ISNULL(MAX(NULLIF(D.Barcode, '')), ISNULL(MAX(IM.Barcode), '')) AS Barcode,
        ISNULL(D.ItemName, '') AS ItemName,
        ISNULL(D.Unit, '') AS Unit,
        CAST(SUM(ISNULL(D.Qty, 0)) AS DECIMAL(18,2)) AS Qty,
        CAST(CASE WHEN SUM(ISNULL(D.Qty, 0)) > 0
                  THEN SUM(ISNULL(D.Qty, 0) * ISNULL(D.UnitPrice, 0)) / SUM(ISNULL(D.Qty, 0))
                  ELSE MAX(ISNULL(D.UnitPrice, 0))
             END AS DECIMAL(18,2)) AS AvgRate,
        CAST(SUM(ISNULL(D.Amount, ISNULL(D.Qty, 0) * ISNULL(D.UnitPrice, 0))) AS DECIMAL(18,2)) AS Amount,
        CAST(SUM(ISNULL(D.DiscountAmount, 0)) AS DECIMAL(18,2)) AS DiscountAmt,
        CAST(SUM(ISNULL(D.TaxAmt, 0)) AS DECIMAL(18,2)) AS TaxAmt,
        CAST(SUM(ISNULL(D.TotalAmount, ISNULL(D.Amount, 0) + ISNULL(D.TaxAmt, 0))) AS DECIMAL(18,2)) AS NetAmount,
        CAST(SUM(ISNULL(D.MarginAmt, 0)) AS DECIMAL(18,2)) AS Profit
    FROM dbo.SMaster M WITH (NOLOCK)
    INNER JOIN dbo.SDetails D WITH (NOLOCK) ON M.BillNo = D.BillNo AND (@BranchId = 0 OR D.BranchID = @BranchId)
    LEFT JOIN dbo.ItemMaster IM WITH (NOLOCK) ON D.ItemId = IM.ItemId
    WHERE ISNULL(M.CancelFlag, 0) = 0
      AND ISNULL(D.IsBlackItem, ISNULL(IM.IsBlackItem, 0)) = 1
      AND CAST(M.BillDate AS DATE) >= @FromDate
      AND CAST(M.BillDate AS DATE) <= @ToDate
      AND (@CompanyId = 0 OR ISNULL(M.CompanyId, 0) = @CompanyId)
      AND (@BranchId = 0 OR ISNULL(M.BranchId, 0) = @BranchId)
      AND (@FinYearId = 0 OR ISNULL(M.FinYearId, 0) = @FinYearId)
      AND (
            @Search IS NULL
            OR D.ItemName LIKE '%' + @Search + '%'
            OR D.Barcode LIKE '%' + @Search + '%'
            OR CAST(M.BillNo AS NVARCHAR(50)) LIKE '%' + @Search + '%'
            OR M.CustomerName LIKE '%' + @Search + '%'
          )
    GROUP BY D.ItemId, D.ItemName, D.Unit
    ORDER BY NetAmount DESC, D.ItemName ASC;
END";

                using (var cmd = new SqlCommand(itemSql, conn))
                {
                    cmd.Parameters.AddWithValue("@FromDate", startDate);
                    cmd.Parameters.AddWithValue("@ToDate", endDate);
                    cmd.Parameters.AddWithValue("@CompanyId", companyId);
                    cmd.Parameters.AddWithValue("@BranchId", branchId);
                    cmd.Parameters.AddWithValue("@FinYearId", finYearId);
                    cmd.Parameters.AddWithValue("@Search", (object)cleanSearch ?? DBNull.Value);

                    using (var rdr = cmd.ExecuteReader())
                    {
                        while (rdr.Read())
                        {
                            result.Items.Add(new BlackItemSalesItemRow
                            {
                                ItemId = Convert.ToInt64(rdr["ItemId"]),
                                Barcode = Convert.ToString(rdr["Barcode"]),
                                ItemName = Convert.ToString(rdr["ItemName"]),
                                Unit = Convert.ToString(rdr["Unit"]),
                                Qty = Convert.ToDecimal(rdr["Qty"]),
                                AvgRate = Convert.ToDecimal(rdr["AvgRate"]),
                                Amount = Convert.ToDecimal(rdr["Amount"]),
                                DiscountAmt = Convert.ToDecimal(rdr["DiscountAmt"]),
                                TaxAmt = Convert.ToDecimal(rdr["TaxAmt"]),
                                NetAmount = Convert.ToDecimal(rdr["NetAmount"]),
                                Profit = Convert.ToDecimal(rdr["Profit"])
                            });
                        }
                    }
                }

                const string billSql = @"
IF OBJECT_ID(N'dbo.SMaster', 'U') IS NOT NULL AND OBJECT_ID(N'dbo.SDetails', 'U') IS NOT NULL
BEGIN
    SELECT
        M.BillNo,
        M.BillDate,
        ISNULL(NULLIF(M.CustomerName, ''), 'Cash Customer') AS CustomerName,
        ISNULL(M.PaymodeName, '') AS PaymodeName,
        SUM(CASE WHEN ISNULL(D.IsBlackItem, ISNULL(IM.IsBlackItem, 0)) = 1 THEN 1 ELSE 0 END) AS BlackItemCount,
        CAST(SUM(CASE WHEN ISNULL(D.IsBlackItem, ISNULL(IM.IsBlackItem, 0)) = 1 THEN ISNULL(D.Qty, 0) ELSE 0 END) AS DECIMAL(18,2)) AS BlackQty,
        CAST(SUM(CASE WHEN ISNULL(D.IsBlackItem, ISNULL(IM.IsBlackItem, 0)) = 1 THEN ISNULL(D.TotalAmount, 0) ELSE 0 END) AS DECIMAL(18,2)) AS BlackTotal,
        CAST(SUM(CASE WHEN ISNULL(D.IsBlackItem, ISNULL(IM.IsBlackItem, 0)) = 0 THEN ISNULL(D.TotalAmount, 0) ELSE 0 END) AS DECIMAL(18,2)) AS NormalTotal,
        CAST(SUM(ISNULL(D.TotalAmount, 0)) AS DECIMAL(18,2)) AS GrandTotal,
        CAST(SUM(CASE WHEN ISNULL(D.IsBlackItem, ISNULL(IM.IsBlackItem, 0)) = 1 THEN ISNULL(D.MarginAmt, 0) ELSE 0 END) AS DECIMAL(18,2)) AS Profit
    FROM dbo.SMaster M WITH (NOLOCK)
    INNER JOIN dbo.SDetails D WITH (NOLOCK) ON M.BillNo = D.BillNo AND (@BranchId = 0 OR D.BranchID = @BranchId)
    LEFT JOIN dbo.ItemMaster IM WITH (NOLOCK) ON D.ItemId = IM.ItemId
    WHERE ISNULL(M.CancelFlag, 0) = 0
      AND CAST(M.BillDate AS DATE) >= @FromDate
      AND CAST(M.BillDate AS DATE) <= @ToDate
      AND (@CompanyId = 0 OR ISNULL(M.CompanyId, 0) = @CompanyId)
      AND (@BranchId = 0 OR ISNULL(M.BranchId, 0) = @BranchId)
      AND (@FinYearId = 0 OR ISNULL(M.FinYearId, 0) = @FinYearId)
      AND (
            @Search IS NULL
            OR D.ItemName LIKE '%' + @Search + '%'
            OR D.Barcode LIKE '%' + @Search + '%'
            OR CAST(M.BillNo AS NVARCHAR(50)) LIKE '%' + @Search + '%'
            OR M.CustomerName LIKE '%' + @Search + '%'
          )
    GROUP BY M.BillNo, M.BillDate, M.CustomerName, M.PaymodeName
    HAVING SUM(CASE WHEN ISNULL(D.IsBlackItem, ISNULL(IM.IsBlackItem, 0)) = 1 THEN 1 ELSE 0 END) > 0
    ORDER BY M.BillDate DESC, M.BillNo DESC;
END";

                using (var cmd = new SqlCommand(billSql, conn))
                {
                    cmd.Parameters.AddWithValue("@FromDate", startDate);
                    cmd.Parameters.AddWithValue("@ToDate", endDate);
                    cmd.Parameters.AddWithValue("@CompanyId", companyId);
                    cmd.Parameters.AddWithValue("@BranchId", branchId);
                    cmd.Parameters.AddWithValue("@FinYearId", finYearId);
                    cmd.Parameters.AddWithValue("@Search", (object)cleanSearch ?? DBNull.Value);

                    using (var rdr = cmd.ExecuteReader())
                    {
                        while (rdr.Read())
                        {
                            result.Bills.Add(new BlackItemSalesBillRow
                            {
                                BillNo = Convert.ToInt64(rdr["BillNo"]),
                                BillDate = Convert.ToDateTime(rdr["BillDate"]),
                                CustomerName = Convert.ToString(rdr["CustomerName"]),
                                PaymodeName = Convert.ToString(rdr["PaymodeName"]),
                                BlackItemCount = Convert.ToInt32(rdr["BlackItemCount"]),
                                BlackQty = Convert.ToDecimal(rdr["BlackQty"]),
                                BlackTotal = Convert.ToDecimal(rdr["BlackTotal"]),
                                NormalTotal = Convert.ToDecimal(rdr["NormalTotal"]),
                                GrandTotal = Convert.ToDecimal(rdr["GrandTotal"]),
                                Profit = Convert.ToDecimal(rdr["Profit"])
                            });
                        }
                    }
                }

                const string detailSql = @"
IF OBJECT_ID(N'dbo.SMaster', 'U') IS NOT NULL AND OBJECT_ID(N'dbo.SDetails', 'U') IS NOT NULL
BEGIN
    SELECT
        M.BillNo,
        ISNULL(D.SlNO, 1) AS SlNo,
        ISNULL(NULLIF(D.Barcode, ''), ISNULL(IM.Barcode, '')) AS Barcode,
        ISNULL(D.ItemName, '') AS ItemName,
        ISNULL(D.Unit, '') AS Unit,
        CAST(ISNULL(D.Qty, 0) AS DECIMAL(18,2)) AS Qty,
        CAST(ISNULL(D.UnitPrice, 0) AS DECIMAL(18,2)) AS Rate,
        CAST(ISNULL(D.Amount, ISNULL(D.Qty, 0) * ISNULL(D.UnitPrice, 0)) AS DECIMAL(18,2)) AS Amount,
        CAST(ISNULL(D.DiscountAmount, 0) AS DECIMAL(18,2)) AS DiscountAmt,
        CAST(ISNULL(D.TaxAmt, 0) AS DECIMAL(18,2)) AS TaxAmt,
        CAST(ISNULL(D.TotalAmount, ISNULL(D.Amount, 0) + ISNULL(D.TaxAmt, 0)) AS DECIMAL(18,2)) AS NetAmount,
        CAST(ISNULL(D.MarginAmt, 0) AS DECIMAL(18,2)) AS Profit
    FROM dbo.SMaster M WITH (NOLOCK)
    INNER JOIN dbo.SDetails D WITH (NOLOCK) ON M.BillNo = D.BillNo AND (@BranchId = 0 OR D.BranchID = @BranchId)
    LEFT JOIN dbo.ItemMaster IM WITH (NOLOCK) ON D.ItemId = IM.ItemId
    WHERE ISNULL(M.CancelFlag, 0) = 0
      AND ISNULL(D.IsBlackItem, ISNULL(IM.IsBlackItem, 0)) = 1
      AND CAST(M.BillDate AS DATE) >= @FromDate
      AND CAST(M.BillDate AS DATE) <= @ToDate
      AND (@CompanyId = 0 OR ISNULL(M.CompanyId, 0) = @CompanyId)
      AND (@BranchId = 0 OR ISNULL(M.BranchId, 0) = @BranchId)
      AND (@FinYearId = 0 OR ISNULL(M.FinYearId, 0) = @FinYearId)
      AND (
            @Search IS NULL
            OR D.ItemName LIKE '%' + @Search + '%'
            OR D.Barcode LIKE '%' + @Search + '%'
            OR CAST(M.BillNo AS NVARCHAR(50)) LIKE '%' + @Search + '%'
            OR M.CustomerName LIKE '%' + @Search + '%'
          )
    ORDER BY M.BillNo DESC, D.SlNO ASC;
END";

                using (var cmd = new SqlCommand(detailSql, conn))
                {
                    cmd.Parameters.AddWithValue("@FromDate", startDate);
                    cmd.Parameters.AddWithValue("@ToDate", endDate);
                    cmd.Parameters.AddWithValue("@CompanyId", companyId);
                    cmd.Parameters.AddWithValue("@BranchId", branchId);
                    cmd.Parameters.AddWithValue("@FinYearId", finYearId);
                    cmd.Parameters.AddWithValue("@Search", (object)cleanSearch ?? DBNull.Value);

                    using (var rdr = cmd.ExecuteReader())
                    {
                        while (rdr.Read())
                        {
                            result.BillDetails.Add(new BlackItemSalesDetailRow
                            {
                                BillNo = Convert.ToInt64(rdr["BillNo"]),
                                SlNo = Convert.ToInt32(rdr["SlNo"]),
                                Barcode = Convert.ToString(rdr["Barcode"]),
                                ItemName = Convert.ToString(rdr["ItemName"]),
                                Unit = Convert.ToString(rdr["Unit"]),
                                Qty = Convert.ToDecimal(rdr["Qty"]),
                                Rate = Convert.ToDecimal(rdr["Rate"]),
                                Amount = Convert.ToDecimal(rdr["Amount"]),
                                DiscountAmt = Convert.ToDecimal(rdr["DiscountAmt"]),
                                TaxAmt = Convert.ToDecimal(rdr["TaxAmt"]),
                                NetAmount = Convert.ToDecimal(rdr["NetAmount"]),
                                Profit = Convert.ToDecimal(rdr["Profit"])
                            });
                        }
                    }
                }
            }

            return result;
        }
    }
}
