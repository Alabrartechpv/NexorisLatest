using System;
using System.Collections.Generic;

namespace ModelClass.Report
{
    public class AllTransactionsFilter
    {
        public int CompanyId { get; set; }
        public int BranchId { get; set; }
        public int FinYearId { get; set; }
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
    }

    public class AllTransactionCategorySummary
    {
        public int SlNo { get; set; }
        public string CategoryKey { get; set; }
        public string TransactionType { get; set; }
        public int DocCount { get; set; }
        public decimal SubTotal { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal NetAmount { get; set; }
        public decimal InflowAmount { get; set; }
        public decimal OutflowAmount { get; set; }
    }

    public class AllTransactionDetailRow
    {
        public long SlNo { get; set; }
        public string CategoryKey { get; set; }
        public string TransactionType { get; set; }
        public DateTime TxDate { get; set; }
        public string RefNo { get; set; }
        public string PartyOrLedger { get; set; }
        public string PaymentMode { get; set; }
        public decimal SubTotal { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal NetAmount { get; set; }
        public decimal InflowAmount { get; set; }
        public decimal OutflowAmount { get; set; }
        public string Remarks { get; set; }
        public string UserName { get; set; }
    }

    public class AllTransactionsReportResult
    {
        public List<AllTransactionCategorySummary> Categories { get; set; } = new List<AllTransactionCategorySummary>();
        public List<AllTransactionDetailRow> Details { get; set; } = new List<AllTransactionDetailRow>();
    }
}
