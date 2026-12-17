namespace PosBranch_Win.Master
{
    public sealed class frmSalesmanStockReport : frmSalesmanMaster
    {
        public frmSalesmanStockReport() : base(null, true) { }
        internal frmSalesmanStockReport(long itemId) : base(itemId, true) { }
    }
}
