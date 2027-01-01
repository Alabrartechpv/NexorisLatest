/* =====================================================================
   NexorisPOS - Report Performance Covering Indexes
   NO stored procedures created. Pure idempotent index script.
   Safe to run multiple times on Dev DB and Client PCs.
   ===================================================================== */

SET NOCOUNT ON;
GO

-- 1. SMaster: fast date-range & branch scans for Sales, Profit, GST & Digest reports
IF OBJECT_ID('dbo.SMaster', 'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_SMaster_Branch_BillDate_Cancel' AND object_id = OBJECT_ID('dbo.SMaster'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_SMaster_Branch_BillDate_Cancel
    ON dbo.SMaster (BranchId, BillDate, CancelFlag)
    INCLUDE (BillNo, CompanyId, FinYearId, CustomerName, PaymodeName, [Status], SubTotal, TaxAmt, NetAmount, BillCost);
END
GO

-- 2. SDetails: fast joins from SMaster -> SDetails for all sales & black-item reports
IF OBJECT_ID('dbo.SDetails', 'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_SDetails_Key_BillNo' AND object_id = OBJECT_ID('dbo.SDetails'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_SDetails_Key_BillNo
    ON dbo.SDetails (BranchId, CompanyId, FinYearId, BillNo)
    INCLUDE (SlNo, ItemId, ItemName, Barcode, Unit, Packing, Qty, UnitPrice, Amount, DiscountAmount, MarginAmt, TaxPer, TaxAmt, TotalAmount, Cost, IsBlackItem);
END
GO

-- 3. SPaymentDetails: eliminates slow scans in PAYMENT_SUMMARY & CashMode subqueries
IF OBJECT_ID('dbo.SPaymentDetails', 'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_SPaymentDetails_Branch_BillNo' AND object_id = OBJECT_ID('dbo.SPaymentDetails'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_SPaymentDetails_Branch_BillNo
    ON dbo.SPaymentDetails (BranchId, CompanyId, FinYearId, BillNo)
    INCLUDE (PaymodeId, Amount, SPaymentId);
END
GO

-- 4. PMaster: fast date-range & branch scans for all Purchase reports
IF OBJECT_ID('dbo.PMaster', 'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_PMaster_Branch_PurchaseDate_Cancel' AND object_id = OBJECT_ID('dbo.PMaster'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_PMaster_Branch_PurchaseDate_Cancel
    ON dbo.PMaster (BranchId, PurchaseDate, CancelFlag)
    INCLUDE (PurchaseNo, CompanyId, FinYearId, InvoiceNo, InvoiceDate, VendorName, LedgerID, Paymode, SubTotal, GrandTotal, PayedAmount, BilledBy);
END
GO

-- 5. PDetails: fast joins from PMaster -> PDetails for all Purchase & Black-Item reports
IF OBJECT_ID('dbo.PDetails', 'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_PDetails_Branch_PurchaseNo' AND object_id = OBJECT_ID('dbo.PDetails'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_PDetails_Branch_PurchaseNo
    ON dbo.PDetails (BranchID, PurchaseNo)
    INCLUDE (CompanyId, FinYearId, SlNo, ItemID, ItemName, UnitId, Unit, Packing, Qty, Free, Cost, TaxType, TaxAmt, CessAmt, IsBlackItem);
END
GO

-- 6. PriceSettings: speeds up OUTER APPLY barcode lookups & stock alerts
IF OBJECT_ID('dbo.PriceSettings', 'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_PriceSettings_Item_Branch_Unit' AND object_id = OBJECT_ID('dbo.PriceSettings'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_PriceSettings_Item_Branch_Unit
    ON dbo.PriceSettings (ItemId, BranchId, UnitId)
    INCLUDE (BarCode, Packing, IsBaseUnit, Stock, ReOrder, Unit);
END
GO

-- 7. PReturnMaster: fast date-range & branch scans for all Purchase Return reports
IF OBJECT_ID('dbo.PReturnMaster', 'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_PReturnMaster_Branch_PReturnDate_Cancel' AND object_id = OBJECT_ID('dbo.PReturnMaster'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_PReturnMaster_Branch_PReturnDate_Cancel
    ON dbo.PReturnMaster (BranchId, PReturnDate, CancelFlag)
    INCLUDE (PReturnNo, CompanyId, FinYearId, InvoiceNo, InvoiceDate, VendorName, LedgerID, Paymode, SubTotal, GrandTotal, UserName);
END
GO

-- 8. PReturnDetails: fast joins from PReturnMaster -> PReturnDetails for all Purchase Return reports
IF OBJECT_ID('dbo.PReturnDetails', 'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_PReturnDetails_Branch_PReturnNo' AND object_id = OBJECT_ID('dbo.PReturnDetails'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_PReturnDetails_Branch_PReturnNo
    ON dbo.PReturnDetails (BranchID, PReturnNo)
    INCLUDE (SlNo, ItemID, ItemName, UnitId, Unit, Packing, Qty, Returned, Returnqty, Free, Cost, DisAmt, TaxPer, TaxAmt, Amount, TotalSP, Reason);
END
GO

-- 9. SReturnMaster: fast date-range & branch scans for all Sales Return reports
IF OBJECT_ID('dbo.SReturnMaster', 'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_SReturnMaster_Branch_SReturnDate_Cancel' AND object_id = OBJECT_ID('dbo.SReturnMaster'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_SReturnMaster_Branch_SReturnDate_Cancel
    ON dbo.SReturnMaster (BranchId, SReturnDate, CancelFlag)
    INCLUDE (SReturnNo, CompanyId, FinYearId, InvoiceNo, InvoiceDate, CustomerName, LedgerID, Paymode, SubTotal, GrandTotal, UserName);
END
GO

-- 10. SReturnDetails: fast joins from SReturnMaster -> SReturnDetails for all Sales Return reports
IF OBJECT_ID('dbo.SReturnDetails', 'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_SReturnDetails_Branch_SReturnNo' AND object_id = OBJECT_ID('dbo.SReturnDetails'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_SReturnDetails_Branch_SReturnNo
    ON dbo.SReturnDetails (BranchID, SReturnNo)
    INCLUDE (SlNo, ItemID, ItemName, UnitId, Unit, Packing, Qty, ReturnQty, ReturnedQty, Free, SalesPrice, DisAmt, TaxPer, TaxAmt, Amount, TotalSP, Reason);
END
GO

-- 11. Vouchers: speeds up General Ledger, Bank Statement, Day Book, Trial Balance & Cash/Bank Book
IF OBJECT_ID('dbo.Vouchers', 'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Vouchers_Branch_Ledger_Date' AND object_id = OBJECT_ID('dbo.Vouchers'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_Vouchers_Branch_Ledger_Date
    ON dbo.Vouchers (BranchID, LedgerID, VoucherDate, CancelFlag)
    INCLUDE (CompanyID, FinYearID, VoucherID, VoucherNumber, VoucherType, Debit, Credit, Mode, Narration);
END
GO

-- 12. StockAdjustmentMaster & Details: speeds up Datewise & regular Stock Adjustment reports
IF OBJECT_ID('dbo.StockAdjustmentMaster', 'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_StockAdjustmentMaster_Branch_Date_Cancel' AND object_id = OBJECT_ID('dbo.StockAdjustmentMaster'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_StockAdjustmentMaster_Branch_Date_Cancel
    ON dbo.StockAdjustmentMaster (BranchId, StockAdjustmentDate, CancelFlag)
    INCLUDE (Id, CompanyId, FinYearId, StockAdjustmentNo, LedgerId, UserId, Comments);
END
GO

IF OBJECT_ID('dbo.StockAdjustmentDetails', 'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_StockAdjustmentDetails_MasterId' AND object_id = OBJECT_ID('dbo.StockAdjustmentDetails'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_StockAdjustmentDetails_MasterId
    ON dbo.StockAdjustmentDetails (StockAdjustmentMasterId, CancelFlag)
    INCLUDE (SlNo, ItemId, UnitId, SystemStock, PhysicalStock, QtyDifference, Cost, Reason);
END
GO

PRINT 'NexorisPOS report performance indexes ensured successfully.';
GO
