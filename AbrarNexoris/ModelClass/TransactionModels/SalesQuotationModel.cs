using System;
using System.Collections.Generic;

namespace ModelClass.TransactionModels
{
    public class SQMaster
    {
        public int QuotationId { get; set; }
        public string QuotationNo { get; set; }
        public int QuotationSeq { get; set; }
        public DateTime QuotationDate { get; set; }
        public DateTime ValidUntilDate { get; set; }
        public int CustomerId { get; set; }
        public string CustomerName { get; set; }
        public string CustomerPhone { get; set; }
        public string CustomerAddress { get; set; }
        public int SalesmanId { get; set; }
        public string SalesmanName { get; set; }
        public string Paymode { get; set; } = "CASH";
        public string TaxType { get; set; } = "Incl";
        public decimal SubTotal { get; set; }
        public decimal DiscountPer { get; set; }
        public decimal DiscountAmt { get; set; }
        public decimal TaxAmt { get; set; }
        public decimal RoundOff { get; set; }
        public decimal NetAmount { get; set; }
        public string Status { get; set; } = "Open";
        public string EffectiveStatus { get; set; } = "Open";
        public long? ConvertedBillNo { get; set; }
        public DateTime? ConvertedDate { get; set; }
        public string Remarks { get; set; }
        public string TermsAndConditions { get; set; }
        public int CompanyId { get; set; }
        public int BranchId { get; set; }
        public int FinYearId { get; set; }
        public int UserId { get; set; }
        public string UserName { get; set; }
        public DateTime CreatedDate { get; set; }
    }

    public class SQDetail
    {
        public int QuotationDetailId { get; set; }
        public int QuotationId { get; set; }
        public int SlNo { get; set; }
        public int ItemId { get; set; }
        public string Barcode { get; set; }
        public string ItemName { get; set; }
        public int UnitId { get; set; }
        public string UnitName { get; set; }
        public decimal Packing { get; set; } = 1m;
        public decimal Qty { get; set; }
        public decimal Rate { get; set; }
        public decimal Cost { get; set; }
        public decimal DiscountPer { get; set; }
        public decimal DiscountAmt { get; set; }
        public decimal TaxPer { get; set; }
        public decimal TaxAmt { get; set; }
        public decimal LineTotal { get; set; }
    }

    public class SQData
    {
        public SQMaster Master { get; set; } = new SQMaster();
        public List<SQDetail> Details { get; set; } = new List<SQDetail>();
    }

    public class SQNextNoResult
    {
        public int NextSeq { get; set; }
        public string QuotationNo { get; set; }
    }

    public class SQSaveResult
    {
        public int QuotationId { get; set; }
        public string QuotationNo { get; set; }
    }

    public class SQListItem
    {
        public int QuotationId { get; set; }
        public string QuotationNo { get; set; }
        public int QuotationSeq { get; set; }
        public DateTime QuotationDate { get; set; }
        public DateTime ValidUntilDate { get; set; }
        public int CustomerId { get; set; }
        public string CustomerName { get; set; }
        public string CustomerPhone { get; set; }
        public int SalesmanId { get; set; }
        public string SalesmanName { get; set; }
        public string Paymode { get; set; }
        public decimal SubTotal { get; set; }
        public decimal DiscountAmt { get; set; }
        public decimal TaxAmt { get; set; }
        public decimal NetAmount { get; set; }
        public string Status { get; set; }
        public long? ConvertedBillNo { get; set; }
        public DateTime? ConvertedDate { get; set; }
        public string UserName { get; set; }
        public int ItemCount { get; set; }
    }
}
