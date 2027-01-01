using System;
using System.Collections.Generic;

namespace ModelClass.Report
{
    public enum DepartmentGroupBy
    {
        Category = 0,
        Group = 1,
        Brand = 2
    }

    public class DepartmentSalesRow
    {
        public int Rank { get; set; }
        public int EntityId { get; set; }
        public string Name { get; set; } = string.Empty;
        public int BillCount { get; set; }
        public int ItemCount { get; set; }
        public decimal TotalQty { get; set; }
        public decimal GrossAmount { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal NetSales { get; set; }
        public decimal TotalCost { get; set; }
        public decimal Profit { get; set; }
        public decimal MarginPercent { get; set; }
        public decimal SharePercent { get; set; }
    }

    public class DepartmentSalesSummaryResult
    {
        public DepartmentGroupBy GroupBy { get; set; }
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public List<DepartmentSalesRow> Rows { get; set; } = new List<DepartmentSalesRow>();

        public int TotalDistinctBills { get; set; }
        public decimal TotalQty { get; set; }
        public decimal TotalGrossAmount { get; set; }
        public decimal TotalDiscount { get; set; }
        public decimal TotalTax { get; set; }
        public decimal TotalNetSales { get; set; }
        public decimal TotalCost { get; set; }
        public decimal TotalProfit { get; set; }
        public decimal OverallMarginPercent =>
            TotalNetSales > 0 ? Math.Round((TotalProfit / TotalNetSales) * 100m, 2) : 0m;
    }
}
