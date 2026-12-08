using System;
using System.Collections.Generic;

namespace ModelClass.Report
{
    public class VendorPaymentReportRow
    {
        public int PaymentMasterId { get; set; }
        public int BranchId { get; set; }
        public int VoucherId { get; set; }
        public DateTime VoucherDate { get; set; }
        public int VendorLedgerId { get; set; }
        public int PaymentMethodId { get; set; }
        public string VendorName { get; set; }
        public long PurchaseNo { get; set; }
        public decimal Amount { get; set; }
        public decimal Balance { get; set; }
        public string PaymentMode { get; set; }
        public string Remark { get; set; }
        public string Status { get; set; }
        public string PaymentReference { get; set; }
        public List<VendorPaymentReportDetail> PaymentDetails { get; set; } = new List<VendorPaymentReportDetail>();

        public string DocumentNo
        {
            get { return VoucherId > 0 ? "VP-" + VoucherId : (PurchaseNo > 0 ? PurchaseNo.ToString() : string.Empty); }
        }
    }

    public class VendorPaymentReportDetail
    {
        public string BillNo { get; set; }
        public DateTime? BillDate { get; set; }
        public decimal BillAmount { get; set; }
        public decimal PreviouslyPaid { get; set; }
        public decimal PaymentAmount { get; set; }
        public decimal BalanceAmount { get; set; }
    }

    public class VendorPaymentReportFilter
    {
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public int CompanyId { get; set; }
        public int BranchId { get; set; }
        public int VendorLedgerId { get; set; }
    }
}
