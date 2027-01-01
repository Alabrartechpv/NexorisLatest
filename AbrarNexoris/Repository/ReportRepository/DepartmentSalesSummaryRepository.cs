using ModelClass.Report;
using System;
using System.Data;
using System.Data.SqlClient;

namespace Repository.ReportRepository
{
    public class DepartmentSalesSummaryRepository : BaseRepostitory
    {
        public DepartmentSalesSummaryResult GetSummary(
            DepartmentGroupBy groupBy,
            DateTime fromDate,
            DateTime toDate,
            int companyId = 0,
            int branchId = 0,
            int finYearId = 0,
            bool includeBlack = false,
            string searchText = null)
        {
            var result = new DepartmentSalesSummaryResult
            {
                GroupBy = groupBy,
                FromDate = fromDate.Date,
                ToDate = toDate.Date
            };

            DateTime start = fromDate.Date;
            DateTime endExclusive = toDate.Date.AddDays(1);
            string cleanSearch = string.IsNullOrWhiteSpace(searchText) ? null : searchText.Trim();

            string joinSql;
            string idExpr;
            string nameExpr;

            switch (groupBy)
            {
                case DepartmentGroupBy.Group:
                    joinSql = "LEFT JOIN dbo.[Group] AS E WITH (NOLOCK) ON E.Id = IM.GroupId";
                    idExpr = "ISNULL(E.Id, 0)";
                    nameExpr = "ISNULL(NULLIF(LTRIM(RTRIM(E.GroupName)), ''), 'Unassigned Group')";
                    break;
                case DepartmentGroupBy.Brand:
                    joinSql = "LEFT JOIN dbo.Brands AS E WITH (NOLOCK) ON E.Id = IM.BrandId";
                    idExpr = "ISNULL(E.Id, 0)";
                    nameExpr = "ISNULL(NULLIF(LTRIM(RTRIM(E.BrandName)), ''), 'Unassigned Brand')";
                    break;
                default:
                    joinSql = "LEFT JOIN dbo.Category AS E WITH (NOLOCK) ON E.Id = IM.CategoryId";
                    idExpr = "ISNULL(E.Id, 0)";
                    nameExpr = "ISNULL(NULLIF(LTRIM(RTRIM(E.CategoryName)), ''), 'Unassigned Category')";
                    break;
            }

            string sql = $@"
SELECT
    {idExpr} AS EntityId,
    {nameExpr} AS EntityName,
    COUNT(DISTINCT SM.BillNo) AS BillCount,
    COUNT(DISTINCT SD.ItemId) AS ItemCount,
    SUM(ISNULL(SD.Qty, 0) * ISNULL(SD.Packing, 1)) AS TotalQty,
    SUM(ISNULL(SD.Amount, 0)) AS GrossAmount,
    SUM(ISNULL(SD.DiscountAmount, 0)) AS DiscountAmount,
    SUM(ISNULL(SD.TaxAmt, 0)) AS TaxAmount,
    SUM(ISNULL(SD.TotalAmount, 0)) AS NetSales,
    SUM(ISNULL(SD.Cost, 0) * ISNULL(SD.Qty, 0) * ISNULL(SD.Packing, 1)) AS TotalCost,
    SUM(ISNULL(SD.MarginAmt, 0)) AS Profit
FROM dbo.SMaster AS SM WITH (NOLOCK)
INNER JOIN dbo.SDetails AS SD WITH (NOLOCK)
    ON SM.BillNo = SD.BillNo
   AND SM.BranchId = SD.BranchId
   AND SM.CompanyId = SD.CompanyId
   AND SM.FinYearId = SD.FinYearId
LEFT JOIN dbo.ItemMaster AS IM WITH (NOLOCK) ON IM.ItemId = SD.ItemId
{joinSql}
WHERE SM.BillDate >= @StartDate
  AND SM.BillDate < @EndDate
  AND (@CompanyId <= 0 OR SM.CompanyId = @CompanyId)
  AND (@BranchId <= 0 OR SM.BranchId = @BranchId)
  AND (@FinYearId <= 0 OR SM.FinYearId = @FinYearId)
  AND ISNULL(SM.CancelFlag, 0) = 0
  AND ISNULL(SM.Status, '') NOT IN ('Hold', 'HOLD')
  AND (@IncludeBlack = 1 OR ISNULL(SD.IsBlackItem, ISNULL(IM.IsBlackItem, 0)) = 0)
  AND (@Search IS NULL OR {nameExpr} LIKE '%' + @Search + '%')
GROUP BY {idExpr}, {nameExpr}
ORDER BY NetSales DESC, EntityName ASC;

SELECT COUNT(DISTINCT SM.BillNo) AS TotalDistinctBills
FROM dbo.SMaster AS SM WITH (NOLOCK)
INNER JOIN dbo.SDetails AS SD WITH (NOLOCK)
    ON SM.BillNo = SD.BillNo
   AND SM.BranchId = SD.BranchId
   AND SM.CompanyId = SD.CompanyId
   AND SM.FinYearId = SD.FinYearId
LEFT JOIN dbo.ItemMaster AS IM WITH (NOLOCK) ON IM.ItemId = SD.ItemId
{joinSql}
WHERE SM.BillDate >= @StartDate
  AND SM.BillDate < @EndDate
  AND (@CompanyId <= 0 OR SM.CompanyId = @CompanyId)
  AND (@BranchId <= 0 OR SM.BranchId = @BranchId)
  AND (@FinYearId <= 0 OR SM.FinYearId = @FinYearId)
  AND ISNULL(SM.CancelFlag, 0) = 0
  AND ISNULL(SM.Status, '') NOT IN ('Hold', 'HOLD')
  AND (@IncludeBlack = 1 OR ISNULL(SD.IsBlackItem, ISNULL(IM.IsBlackItem, 0)) = 0)
  AND (@Search IS NULL OR {nameExpr} LIKE '%' + @Search + '%');";

            bool openedHere = false;
            try
            {
                if (DataConnection.State != ConnectionState.Open)
                {
                    DataConnection.Open();
                    openedHere = true;
                }

                using (var cmd = new SqlCommand(sql, (SqlConnection)DataConnection))
                {
                    cmd.CommandTimeout = 90;
                    cmd.Parameters.AddWithValue("@StartDate", start);
                    cmd.Parameters.AddWithValue("@EndDate", endExclusive);
                    cmd.Parameters.AddWithValue("@CompanyId", companyId);
                    cmd.Parameters.AddWithValue("@BranchId", branchId);
                    cmd.Parameters.AddWithValue("@FinYearId", finYearId);
                    cmd.Parameters.AddWithValue("@IncludeBlack", includeBlack ? 1 : 0);
                    cmd.Parameters.AddWithValue("@Search", (object)cleanSearch ?? DBNull.Value);

                    using (var adapter = new SqlDataAdapter(cmd))
                    {
                        var ds = new DataSet();
                        adapter.Fill(ds);

                        if (ds.Tables.Count > 0 && ds.Tables[0] != null)
                        {
                            int rank = 1;
                            foreach (DataRow row in ds.Tables[0].Rows)
                            {
                                decimal netSales = ToDecimal(row["NetSales"]);
                                decimal profit = ToDecimal(row["Profit"]);

                                var item = new DepartmentSalesRow
                                {
                                    Rank = rank++,
                                    EntityId = ToInt(row["EntityId"]),
                                    Name = row["EntityName"]?.ToString() ?? string.Empty,
                                    BillCount = ToInt(row["BillCount"]),
                                    ItemCount = ToInt(row["ItemCount"]),
                                    TotalQty = ToDecimal(row["TotalQty"]),
                                    GrossAmount = ToDecimal(row["GrossAmount"]),
                                    DiscountAmount = ToDecimal(row["DiscountAmount"]),
                                    TaxAmount = ToDecimal(row["TaxAmount"]),
                                    NetSales = netSales,
                                    TotalCost = ToDecimal(row["TotalCost"]),
                                    Profit = profit,
                                    MarginPercent = netSales > 0 ? Math.Round((profit / netSales) * 100m, 2) : 0m
                                };

                                result.Rows.Add(item);
                                result.TotalQty += item.TotalQty;
                                result.TotalGrossAmount += item.GrossAmount;
                                result.TotalDiscount += item.DiscountAmount;
                                result.TotalTax += item.TaxAmount;
                                result.TotalNetSales += item.NetSales;
                                result.TotalCost += item.TotalCost;
                                result.TotalProfit += item.Profit;
                            }

                            if (result.TotalNetSales > 0)
                            {
                                foreach (var item in result.Rows)
                                {
                                    item.SharePercent = Math.Round((item.NetSales / result.TotalNetSales) * 100m, 2);
                                }
                            }
                        }

                        if (ds.Tables.Count > 1 && ds.Tables[1] != null && ds.Tables[1].Rows.Count > 0)
                        {
                            result.TotalDistinctBills = ToInt(ds.Tables[1].Rows[0]["TotalDistinctBills"]);
                        }
                    }
                }
            }
            finally
            {
                if (openedHere && DataConnection.State == ConnectionState.Open)
                    DataConnection.Close();
            }

            return result;
        }

        private static int ToInt(object value)
        {
            if (value == null || value == DBNull.Value) return 0;
            return Convert.ToInt32(value);
        }

        private static decimal ToDecimal(object value)
        {
            if (value == null || value == DBNull.Value) return 0m;
            return Convert.ToDecimal(value);
        }
    }
}
