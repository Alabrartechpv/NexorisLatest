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
        public BlackItemSalesReportResult GetReport(DateTime fromDate, DateTime toDate, int branchId, int companyId, int finYearId, string searchText)
        {
            var result = new BlackItemSalesReportResult();
            string cleanSearch = string.IsNullOrWhiteSpace(searchText) ? null : searchText.Trim();

            using (var conn = new SqlConnection(((SqlConnection)DataConnection).ConnectionString))
            using (var cmd = new SqlCommand("dbo.POS_BlackItemSalesReport", conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@FromDate", fromDate.Date);
                cmd.Parameters.AddWithValue("@ToDate", toDate.Date);
                cmd.Parameters.AddWithValue("@BranchId", branchId);
                cmd.Parameters.AddWithValue("@CompanyId", companyId);
                cmd.Parameters.AddWithValue("@FinYearId", finYearId);
                cmd.Parameters.AddWithValue("@Search", (object)cleanSearch ?? DBNull.Value);

                var ds = new DataSet();
                using (var adapter = new SqlDataAdapter(cmd))
                {
                    adapter.Fill(ds);
                }

                if (ds.Tables.Count > 0)
                {
                    foreach (DataRow row in ds.Tables[0].Rows)
                    {
                        result.Items.Add(new BlackItemSalesItemRow
                        {
                            ItemId = Convert.ToInt64(row["ItemId"]),
                            Barcode = Convert.ToString(row["Barcode"]),
                            ItemName = Convert.ToString(row["ItemName"]),
                            Unit = Convert.ToString(row["Unit"]),
                            Qty = Convert.ToDecimal(row["Qty"]),
                            AvgRate = Convert.ToDecimal(row["AvgRate"]),
                            Amount = Convert.ToDecimal(row["Amount"]),
                            DiscountAmt = Convert.ToDecimal(row["DiscountAmt"]),
                            TaxAmt = Convert.ToDecimal(row["TaxAmt"]),
                            NetAmount = Convert.ToDecimal(row["NetAmount"]),
                            Profit = Convert.ToDecimal(row["Profit"])
                        });
                    }
                }

                if (ds.Tables.Count > 1)
                {
                    foreach (DataRow row in ds.Tables[1].Rows)
                    {
                        result.Bills.Add(new BlackItemSalesBillRow
                        {
                            BillNo = Convert.ToInt64(row["BillNo"]),
                            BillDate = Convert.ToDateTime(row["BillDate"]),
                            CustomerName = Convert.ToString(row["CustomerName"]),
                            PaymodeName = Convert.ToString(row["PaymodeName"]),
                            BlackItemCount = Convert.ToInt32(row["BlackItemCount"]),
                            BlackQty = Convert.ToDecimal(row["BlackQty"]),
                            BlackTotal = Convert.ToDecimal(row["BlackTotal"]),
                            NormalTotal = Convert.ToDecimal(row["NormalTotal"]),
                            GrandTotal = Convert.ToDecimal(row["GrandTotal"]),
                            Profit = Convert.ToDecimal(row["Profit"])
                        });
                    }
                }

                if (ds.Tables.Count > 2)
                {
                    foreach (DataRow row in ds.Tables[2].Rows)
                    {
                        result.BillDetails.Add(new BlackItemSalesDetailRow
                        {
                            BillNo = Convert.ToInt64(row["BillNo"]),
                            SlNo = Convert.ToInt32(row["SlNo"]),
                            Barcode = Convert.ToString(row["Barcode"]),
                            ItemName = Convert.ToString(row["ItemName"]),
                            Unit = Convert.ToString(row["Unit"]),
                            Qty = Convert.ToDecimal(row["Qty"]),
                            Rate = Convert.ToDecimal(row["Rate"]),
                            Amount = Convert.ToDecimal(row["Amount"]),
                            DiscountAmt = Convert.ToDecimal(row["DiscountAmt"]),
                            TaxAmt = Convert.ToDecimal(row["TaxAmt"]),
                            NetAmount = Convert.ToDecimal(row["NetAmount"]),
                            Profit = Convert.ToDecimal(row["Profit"])
                        });
                    }
                }
            }

            return result;
        }
    }
}
