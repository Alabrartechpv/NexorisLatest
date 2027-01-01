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

PRINT 'NexorisPOS report performance indexes ensured successfully.';
GO
