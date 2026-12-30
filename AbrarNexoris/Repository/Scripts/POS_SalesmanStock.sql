-- Salesman stock is a subdivision of branch stock. Quantities use the item base unit.
SET XACT_ABORT ON;
IF OBJECT_ID(N'dbo.SalesmanMaster', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SalesmanMaster
    (
        SalesmanId int IDENTITY PRIMARY KEY,
        CompanyId int NOT NULL, BranchId int NOT NULL,
        SalesmanName nvarchar(150) NOT NULL, UserId int NULL,
        Phone nvarchar(50) NULL, JoiningDate date NOT NULL,
        CommissionPercent decimal(9,4) NOT NULL CHECK (CommissionPercent BETWEEN 0 AND 100),
        IncentivePercent decimal(9,4) NOT NULL CHECK (IncentivePercent BETWEEN 0 AND 100),
        SalesTarget decimal(19,4) NOT NULL CHECK (SalesTarget >= 0),
        IsActive bit NOT NULL DEFAULT 1,
        CancelFlag bit NOT NULL DEFAULT 0,
        CONSTRAINT UQ_SalesmanMaster_Name UNIQUE (CompanyId,BranchId,SalesmanName)
    );
END;
IF COL_LENGTH(N'dbo.SalesmanMaster',N'CancelFlag') IS NULL
    ALTER TABLE dbo.SalesmanMaster ADD CancelFlag bit NOT NULL CONSTRAINT DF_SalesmanMaster_CancelFlag DEFAULT 0;
IF OBJECT_ID(N'dbo.SalesmanStockAssignmentMaster', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SalesmanStockAssignmentMaster
    (
        AssignmentId bigint IDENTITY PRIMARY KEY, CompanyId int NOT NULL, BranchId int NOT NULL,
        FinYearId int NOT NULL, FromSalesmanId int NOT NULL, ToSalesmanId int NOT NULL,
        UserId int NOT NULL, CreatedOn datetime2(3) NOT NULL DEFAULT SYSDATETIME(),
        Remarks nvarchar(500) NOT NULL, RequestId uniqueidentifier NOT NULL UNIQUE
    );
    CREATE TABLE dbo.SalesmanStockAssignmentDetails
    (
        AssignmentId bigint NOT NULL REFERENCES dbo.SalesmanStockAssignmentMaster(AssignmentId),
        ItemId bigint NOT NULL, Qty decimal(19,4) NOT NULL CHECK (Qty>0),
        UnitCost decimal(19,4) NOT NULL CHECK (UnitCost>=0),
        PRIMARY KEY(AssignmentId,ItemId)
    );
END;
IF OBJECT_ID(N'dbo.SalesmanStockMovement', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SalesmanStockMovement
    (
        MovementId bigint IDENTITY PRIMARY KEY, CompanyId int NOT NULL, BranchId int NOT NULL,
        FinYearId int NOT NULL, SalesmanId int NOT NULL, ItemId bigint NOT NULL,
        SourceType varchar(20) NOT NULL, DocumentId bigint NOT NULL, [LineNo] int NOT NULL,
        QtyDelta decimal(19,4) NOT NULL, ReservedDelta decimal(19,4) NOT NULL,
        UnitCost decimal(19,4) NOT NULL, SalesValue decimal(19,4) NOT NULL,
        CostValue decimal(19,4) NOT NULL, Commission decimal(19,4) NOT NULL,
        Incentive decimal(19,4) NOT NULL, Reason nvarchar(500) NULL,
        UserId int NOT NULL, CreatedOn datetime2(3) NOT NULL DEFAULT SYSDATETIME(),
        ReversesMovementId bigint NULL REFERENCES dbo.SalesmanStockMovement(MovementId),
        BalanceAfter decimal(19,4) NOT NULL DEFAULT 0
    );
    CREATE INDEX IX_SalesmanStockMovement_Balance ON dbo.SalesmanStockMovement(CompanyId,BranchId,ItemId,SalesmanId);
    CREATE INDEX IX_SalesmanStockMovement_Document ON dbo.SalesmanStockMovement(CompanyId,BranchId,FinYearId,SourceType,DocumentId);
    CREATE UNIQUE INDEX UX_SalesmanStockMovement_Reversal ON dbo.SalesmanStockMovement(ReversesMovementId) WHERE ReversesMovementId IS NOT NULL;
END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.SalesmanStockMovement') AND name=N'IX_SalesmanStockMovement_SalesmanDate')
    CREATE INDEX IX_SalesmanStockMovement_SalesmanDate ON dbo.SalesmanStockMovement(CompanyId,BranchId,SalesmanId,CreatedOn,ItemId)
    INCLUDE(QtyDelta,ReservedDelta,SourceType,SalesValue,CostValue,Commission,Incentive);
IF OBJECT_ID(N'dbo.SalesmanDocumentLine', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SalesmanDocumentLine
    (
        CompanyId int NOT NULL, BranchId int NOT NULL, FinYearId int NOT NULL,
        SourceType varchar(20) NOT NULL, DocumentId bigint NOT NULL, [LineNo] int NOT NULL,
        SalesmanId int NOT NULL, ItemId bigint NOT NULL, QtyDelta decimal(19,4) NOT NULL,
        ReservedDelta decimal(19,4) NOT NULL, UnitCost decimal(19,4) NOT NULL,
        SalesValue decimal(19,4) NOT NULL, CostValue decimal(19,4) NOT NULL,
        Commission decimal(19,4) NOT NULL, Incentive decimal(19,4) NOT NULL,
        MovementId bigint NOT NULL REFERENCES dbo.SalesmanStockMovement(MovementId),
        PRIMARY KEY(CompanyId,BranchId,FinYearId,SourceType,DocumentId,[LineNo])
    );
END;
IF COL_LENGTH(N'dbo.SalesmanStockMovement',N'CounterId') IS NULL
    ALTER TABLE dbo.SalesmanStockMovement ADD CounterId int NULL,ActivityAction nvarchar(30) NULL;
IF COL_LENGTH(N'dbo.SalesmanStockMovement',N'TaxAmt') IS NULL
    ALTER TABLE dbo.SalesmanStockMovement ADD TaxPercent decimal(9,4) NULL,TaxAmt decimal(19,4) NULL,TaxType nvarchar(40) NULL,OtherTaxAmt decimal(19,4) NULL;
IF COL_LENGTH(N'dbo.SalesmanDocumentLine',N'TaxAmt') IS NULL
    ALTER TABLE dbo.SalesmanDocumentLine ADD TaxPercent decimal(9,4) NULL,TaxAmt decimal(19,4) NULL,TaxType nvarchar(40) NULL,OtherTaxAmt decimal(19,4) NULL;
IF OBJECT_ID(N'dbo.SalesmanSettlement', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SalesmanSettlement
    (
        SettlementId bigint IDENTITY PRIMARY KEY, CompanyId int NOT NULL, BranchId int NOT NULL,
        FinYearId int NOT NULL, SalesmanId int NOT NULL, ItemId bigint NOT NULL,
        SystemQty decimal(19,4) NOT NULL, PhysicalQty decimal(19,4) NOT NULL CHECK(PhysicalQty>=0),
        Remarks nvarchar(500) NOT NULL, UserId int NOT NULL,
        CreatedOn datetime2(3) NOT NULL DEFAULT SYSDATETIME()
    );
END;
IF OBJECT_ID(N'dbo.SalesmanEarningRule',N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SalesmanEarningRule
    (
        RuleId int IDENTITY PRIMARY KEY, SalesmanId int NOT NULL REFERENCES dbo.SalesmanMaster(SalesmanId),
        ItemId bigint NULL, CategoryId int NULL,
        CommissionPercent decimal(9,4) NOT NULL CHECK(CommissionPercent BETWEEN 0 AND 100),
        IncentivePercent decimal(9,4) NOT NULL CHECK(IncentivePercent BETWEEN 0 AND 100),
        IsActive bit NOT NULL DEFAULT 1,
        CHECK ((ItemId IS NOT NULL AND CategoryId IS NULL) OR (ItemId IS NULL AND CategoryId IS NOT NULL))
    );
    CREATE UNIQUE INDEX UX_SalesmanEarningRule_Item ON dbo.SalesmanEarningRule(SalesmanId,ItemId) WHERE ItemId IS NOT NULL;
    CREATE UNIQUE INDEX UX_SalesmanEarningRule_Category ON dbo.SalesmanEarningRule(SalesmanId,CategoryId) WHERE CategoryId IS NOT NULL;
END;
GO
IF OBJECT_ID(N'dbo.SalesmanStockBalance', N'V') IS NULL EXEC(N'CREATE VIEW dbo.SalesmanStockBalance AS SELECT 1 AS Placeholder');
GO
ALTER VIEW dbo.SalesmanStockBalance AS
SELECT CompanyId,BranchId,SalesmanId,ItemId,SUM(QtyDelta) AS StockQty,SUM(ReservedDelta) AS ReservedQty
FROM dbo.SalesmanStockMovement GROUP BY CompanyId,BranchId,SalesmanId,ItemId;
GO
IF OBJECT_ID(N'dbo.SalesmanLegacyHoldBalance',N'V') IS NULL EXEC(N'CREATE VIEW dbo.SalesmanLegacyHoldBalance AS SELECT 1 AS Placeholder');
GO
ALTER VIEW dbo.SalesmanLegacyHoldBalance AS
WITH HeldLines AS
(
    SELECT h.CompanyId,h.BranchId,h.FinYearId,h.BillNo,d.ItemId,d.Qty,d.Packing
    FROM dbo.SMaster h JOIN dbo.SDetails d ON d.CompanyId=h.CompanyId AND d.BranchId=h.BranchId AND d.FinYearId=h.FinYearId AND d.BillNo=h.BillNo
    WHERE h.Status='Hold' AND ISNULL(h.CancelFlag,0)=0 AND ISNULL(d.CancelFlag,0)=0
    UNION ALL
    SELECT h.CompanyId,h.BranchId,h.FinYearId,h.BillNo,d.ItemId,d.Qty,d.Packing
    FROM dbo.SMasterHold h JOIN dbo.SDetailsHold d ON d.CompanyId=h.CompanyId AND d.BranchId=h.BranchId AND d.FinYearId=h.FinYearId AND d.BillNo=h.BillNo
    WHERE ISNULL(h.Status,'Hold')='Hold' AND ISNULL(h.CancelFlag,0)=0 AND ISNULL(d.CancelFlag,0)=0
      AND NOT EXISTS(SELECT 1 FROM dbo.SMaster active WHERE active.CompanyId=h.CompanyId AND active.BranchId=h.BranchId AND active.FinYearId=h.FinYearId AND active.BillNo=h.BillNo)
)
SELECT h.CompanyId,h.BranchId,h.ItemId,SUM(CONVERT(decimal(19,4),h.Qty*CASE WHEN ISNULL(h.Packing,0)>0 THEN h.Packing ELSE 1 END)) Qty
FROM HeldLines h
WHERE NOT EXISTS(SELECT 1 FROM dbo.SalesmanDocumentLine l WHERE l.CompanyId=h.CompanyId AND l.BranchId=h.BranchId
    AND l.FinYearId=h.FinYearId AND l.SourceType='SALE' AND l.DocumentId=h.BillNo)
GROUP BY h.CompanyId,h.BranchId,h.ItemId;
GO
IF OBJECT_ID(N'dbo.POS_SalesmanLock', N'P') IS NULL EXEC(N'CREATE PROCEDURE dbo.POS_SalesmanLock AS RETURN 0');
GO
ALTER PROCEDURE dbo.POS_SalesmanLock @CompanyId int
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @LockResult int,@Resource nvarchar(255)=CONCAT('SalesmanStock:',@CompanyId);
    EXEC @LockResult=sys.sp_getapplock @Resource=@Resource,@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=15000;
    IF @LockResult<0 THROW 51000,'Could not lock salesman stock. Please retry.',1;
END;
GO
IF OBJECT_ID(N'dbo.POS_SalesmanValidateStock',N'P') IS NULL EXEC(N'CREATE PROCEDURE dbo.POS_SalesmanValidateStock AS RETURN 0');
GO
ALTER PROCEDURE dbo.POS_SalesmanValidateStock @CompanyId int
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS(SELECT 1 FROM dbo.SalesmanStockBalance WHERE CompanyId=@CompanyId AND
        (ReservedQty<0 OR (SalesmanId>0 AND (StockQty<0 OR ReservedQty>StockQty))))
        THROW 51001,'Insufficient assigned or available salesman stock.',1;
    IF EXISTS(SELECT 1 FROM dbo.SalesmanStockBalance WHERE CompanyId=@CompanyId AND SalesmanId>0
        AND (StockQty>0 OR ReservedQty>0) GROUP BY BranchId,ItemId HAVING COUNT(*)>1)
        THROW 51020,'This item already belongs to another salesman. Return or transfer all existing assigned stock first.',1;
    IF EXISTS(
        SELECT 1 FROM (
            SELECT CompanyId,BranchId,ItemId,SUM(CASE WHEN SalesmanId>0 THEN StockQty ELSE ReservedQty END) RequiredStock
            FROM dbo.SalesmanStockBalance WHERE CompanyId=@CompanyId GROUP BY CompanyId,BranchId,ItemId
        ) b
        OUTER APPLY(SELECT SUM(CONVERT(decimal(19,4),ps.Stock)) PhysicalStock FROM dbo.PriceSettings ps
          JOIN dbo.ItemMaster im ON im.ItemId=ps.ItemId AND im.BaseUnitId=ps.UnitId
          WHERE ps.CompanyId=b.CompanyId AND ps.BranchId=b.BranchId AND ps.ItemId=b.ItemId) p
        LEFT JOIN dbo.SalesmanLegacyHoldBalance legacy ON legacy.CompanyId=b.CompanyId AND legacy.BranchId=b.BranchId AND legacy.ItemId=b.ItemId
        WHERE b.RequiredStock>0 AND b.RequiredStock+ISNULL(legacy.Qty,0)>ISNULL(p.PhysicalStock,0))
        THROW 51002,'Insufficient general stock. Return assigned stock or release held bills before reducing company stock.',1;
END;
GO
IF OBJECT_ID(N'dbo.POS_SalesmanMaster',N'P') IS NULL EXEC(N'CREATE PROCEDURE dbo.POS_SalesmanMaster AS RETURN 0');
GO
ALTER PROCEDURE dbo.POS_SalesmanMaster
    @CompanyId int,@BranchId int,@Operation varchar(10)='GET',@SalesmanId int=0,
    @Name nvarchar(150)=NULL,@UserId int=NULL,@Phone nvarchar(50)=NULL,@JoiningDate date=NULL,
    @Commission decimal(9,4)=0,@Incentive decimal(9,4)=0,@Target decimal(19,4)=0,@Active bit=1,@IncludeCancelled bit=0
AS
BEGIN
    SET NOCOUNT ON; SET XACT_ABORT ON;
    IF @Operation='GET'
    BEGIN
        SELECT * FROM dbo.SalesmanMaster WHERE CompanyId=@CompanyId AND BranchId=@BranchId
          AND (@IncludeCancelled=1 OR CancelFlag=0) ORDER BY SalesmanName;
        RETURN;
    END;
    IF @Operation='DELETE'
    BEGIN
        BEGIN TRANSACTION;
        EXEC dbo.POS_SalesmanLock @CompanyId;
        IF NOT EXISTS(SELECT 1 FROM dbo.SalesmanMaster WHERE CompanyId=@CompanyId AND BranchId=@BranchId AND SalesmanId=@SalesmanId AND CancelFlag=0)
            THROW 51005,'Salesman was not found or has already been cancelled.',1;
        IF EXISTS(SELECT 1 FROM dbo.SalesmanStockBalance WHERE CompanyId=@CompanyId AND BranchId=@BranchId
            AND SalesmanId=@SalesmanId AND (StockQty<>0 OR ReservedQty<>0))
            THROW 51004,'Return all stock and release held bills before deleting this salesman.',1;
        UPDATE dbo.SalesmanMaster SET CancelFlag=1,IsActive=0
        WHERE CompanyId=@CompanyId AND BranchId=@BranchId AND SalesmanId=@SalesmanId;
        COMMIT;
        RETURN;
    END;
    IF @Operation<>'SAVE' OR NULLIF(LTRIM(RTRIM(@Name)),N'') IS NULL THROW 51003,'Enter the salesman name.',1;
    IF @UserId IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.Users WHERE CompanyId=@CompanyId AND UserId=@UserId AND ISNULL(IsDelete,0)=0)
        THROW 51019,'The linked user does not exist in this company.',1;
    BEGIN TRANSACTION;
    EXEC dbo.POS_SalesmanLock @CompanyId;
    IF @SalesmanId=0
    BEGIN
        INSERT dbo.SalesmanMaster(CompanyId,BranchId,SalesmanName,UserId,Phone,JoiningDate,CommissionPercent,IncentivePercent,SalesTarget,IsActive)
        VALUES(@CompanyId,@BranchId,@Name,@UserId,@Phone,@JoiningDate,@Commission,@Incentive,@Target,@Active);
        SET @SalesmanId=SCOPE_IDENTITY();
    END
    ELSE
    BEGIN
        IF @Active=0 AND EXISTS(SELECT 1 FROM dbo.SalesmanStockBalance WHERE CompanyId=@CompanyId AND BranchId=@BranchId
            AND SalesmanId=@SalesmanId AND (StockQty<>0 OR ReservedQty<>0))
            THROW 51004,'Return all stock and release held bills before deactivating this salesman.',1;
        UPDATE dbo.SalesmanMaster SET SalesmanName=@Name,UserId=@UserId,Phone=@Phone,JoiningDate=@JoiningDate,
          CommissionPercent=@Commission,IncentivePercent=@Incentive,SalesTarget=@Target,IsActive=@Active
        WHERE CompanyId=@CompanyId AND BranchId=@BranchId AND SalesmanId=@SalesmanId AND CancelFlag=0;
        IF @@ROWCOUNT<>1 THROW 51005,'Salesman was not found.',1;
    END;
    COMMIT;
    SELECT @SalesmanId;
END;
GO
IF OBJECT_ID(N'dbo.POS_SalesmanStockAssignment',N'P') IS NULL EXEC(N'CREATE PROCEDURE dbo.POS_SalesmanStockAssignment AS RETURN 0');
GO
ALTER PROCEDURE dbo.POS_SalesmanStockAssignment
    @CompanyId int,@BranchId int,@FinYearId int,@UserId int,@FromSalesmanId int,@ToSalesmanId int,
    @ItemId bigint,@Qty decimal(19,4),@Remarks nvarchar(500),@RequestId uniqueidentifier,@RemoveAll bit=0,@CounterId int=NULL,@ActivityAction nvarchar(30)=NULL
AS
BEGIN
    SET NOCOUNT ON; SET XACT_ABORT ON;
    IF (@RemoveAll=0 AND @Qty<=0) OR @FromSalesmanId=@ToSalesmanId OR @FromSalesmanId<0 OR @ToSalesmanId<0
        THROW 51006,'Enter a positive quantity and distinct stock accounts.',1;
    BEGIN TRANSACTION;
    EXEC dbo.POS_SalesmanLock @CompanyId;
    IF EXISTS(SELECT 1 FROM dbo.SalesmanStockAssignmentMaster WHERE RequestId=@RequestId)
    BEGIN COMMIT; RETURN; END;
    IF EXISTS(SELECT 1 FROM (VALUES(@FromSalesmanId),(@ToSalesmanId)) v(Id)
        WHERE Id>0 AND NOT EXISTS(SELECT 1 FROM dbo.SalesmanMaster m WHERE m.SalesmanId=v.Id
          AND m.CompanyId=@CompanyId AND m.BranchId=@BranchId AND (m.IsActive=1 OR v.Id=@FromSalesmanId)))
        THROW 51007,'Invalid salesman stock account.',1;
    IF @RemoveAll=1
    BEGIN
        IF @FromSalesmanId<=0 OR @ToSalesmanId<>0
            THROW 51006,'Remove item requires a return to general stock.',1;
        DECLARE @Held decimal(19,4);
        SELECT @Qty=StockQty,@Held=ReservedQty FROM dbo.SalesmanStockBalance
        WHERE CompanyId=@CompanyId AND BranchId=@BranchId AND SalesmanId=@FromSalesmanId AND ItemId=@ItemId;
        IF ISNULL(@Held,0)<>0 THROW 51004,'Release held bills before removing this item.',1;
        IF ISNULL(@Qty,0)<=0 THROW 51006,'No assigned stock remains for this item.',1;
    END;
    -- A full transfer releases the previous account; a partial transfer would split ownership.
    IF @ToSalesmanId>0 AND EXISTS(
        SELECT 1 FROM dbo.SalesmanStockBalance b
        WHERE b.CompanyId=@CompanyId AND b.BranchId=@BranchId AND b.ItemId=@ItemId
          AND b.SalesmanId>0 AND b.SalesmanId<>@ToSalesmanId AND (b.StockQty>0 OR b.ReservedQty>0)
          AND NOT(b.SalesmanId=@FromSalesmanId AND b.StockQty=@Qty AND b.ReservedQty=0))
        THROW 51020,'This item already belongs to another salesman. Return or transfer all existing assigned stock first.',1;
    DECLARE @Cost decimal(19,4),@AssignmentId bigint;
    SELECT @Cost=CONVERT(decimal(19,4),ps.Cost) FROM dbo.PriceSettings ps
        JOIN dbo.ItemMaster im ON im.ItemId=ps.ItemId AND im.BaseUnitId=ps.UnitId
        WHERE ps.CompanyId=@CompanyId AND ps.BranchId=@BranchId AND ps.ItemId=@ItemId;
    IF @Cost IS NULL THROW 51008,'Item base unit stock was not found.',1;
    INSERT dbo.SalesmanStockAssignmentMaster(CompanyId,BranchId,FinYearId,FromSalesmanId,ToSalesmanId,UserId,Remarks,RequestId)
    VALUES(@CompanyId,@BranchId,@FinYearId,@FromSalesmanId,@ToSalesmanId,@UserId,ISNULL(@Remarks,''),@RequestId);
    SET @AssignmentId=SCOPE_IDENTITY();
    INSERT dbo.SalesmanStockAssignmentDetails VALUES(@AssignmentId,@ItemId,@Qty,@Cost);
    INSERT dbo.SalesmanStockMovement(CompanyId,BranchId,FinYearId,SalesmanId,ItemId,SourceType,DocumentId,[LineNo],
        QtyDelta,ReservedDelta,UnitCost,SalesValue,CostValue,Commission,Incentive,Reason,UserId,CounterId,ActivityAction)
    SELECT @CompanyId,@BranchId,@FinYearId,v.Id,@ItemId,'TRANSFER',@AssignmentId,1,v.Qty,0,@Cost,0,0,0,0,@Remarks,@UserId,NULLIF(@CounterId,0),
      COALESCE(@ActivityAction,CASE WHEN @RemoveAll=1 THEN N'Removed' WHEN @FromSalesmanId=0 THEN N'Assigned'
          WHEN @ToSalesmanId=0 THEN N'Returned to General' ELSE N'Transferred' END)
    FROM (VALUES(@FromSalesmanId,-@Qty),(@ToSalesmanId,@Qty)) v(Id,Qty) WHERE v.Id>0;
    UPDATE m SET BalanceAfter=b.StockQty FROM dbo.SalesmanStockMovement m
    JOIN dbo.SalesmanStockBalance b ON b.CompanyId=m.CompanyId AND b.BranchId=m.BranchId AND b.SalesmanId=m.SalesmanId AND b.ItemId=m.ItemId
    WHERE m.CompanyId=@CompanyId AND m.BranchId=@BranchId AND m.SourceType='TRANSFER' AND m.DocumentId=@AssignmentId;
    EXEC dbo.POS_SalesmanValidateStock @CompanyId;
    COMMIT;
END;
GO
IF OBJECT_ID(N'dbo.POS_SalesmanSetAssignedQty',N'P') IS NULL EXEC(N'CREATE PROCEDURE dbo.POS_SalesmanSetAssignedQty AS RETURN 0');
GO
ALTER PROCEDURE dbo.POS_SalesmanSetAssignedQty @CompanyId int,@BranchId int,@FinYearId int,@UserId int,
    @SalesmanId int,@ItemId bigint,@Quantity decimal(19,4),@Add bit=0,@Remarks nvarchar(500),@RequestId uniqueidentifier,@CounterId int=NULL
AS
BEGIN
    SET NOCOUNT ON; SET XACT_ABORT ON;
    IF @Quantity<0 OR (@Add=1 AND @Quantity=0) OR @SalesmanId<=0
        THROW 51006,'Enter a valid quantity.',1;
    BEGIN TRANSACTION;
    EXEC dbo.POS_SalesmanLock @CompanyId;
    IF EXISTS(SELECT 1 FROM dbo.SalesmanStockAssignmentMaster WHERE RequestId=@RequestId)
    BEGIN COMMIT; RETURN; END;
    DECLARE @Stock decimal(19,4),@Held decimal(19,4),@Delta decimal(19,4);
    SELECT @Stock=StockQty,@Held=ReservedQty FROM dbo.SalesmanStockBalance
    WHERE CompanyId=@CompanyId AND BranchId=@BranchId AND SalesmanId=@SalesmanId AND ItemId=@ItemId;
    IF ISNULL(@Stock,0)<=0 THROW 51006,'This item has no remaining assigned stock. Refresh the grid.',1;
    SET @Delta=CASE WHEN @Add=1 THEN @Quantity ELSE @Quantity-@Stock END;
    IF @Stock+@Delta<@Held THROW 51004,'Release held bills before reducing assigned stock below its reserved quantity.',1;
    DECLARE @ActivityAction nvarchar(30)=CASE WHEN @Add=1 THEN N'Quantity Added' WHEN @Quantity=0 THEN N'Removed' ELSE N'Quantity Edited' END;
    IF @Delta>0
        EXEC dbo.POS_SalesmanStockAssignment @CompanyId,@BranchId,@FinYearId,@UserId,0,@SalesmanId,@ItemId,@Delta,@Remarks,@RequestId,
            @CounterId=@CounterId,@ActivityAction=@ActivityAction;
    IF @Delta<0
    BEGIN
        SET @Delta=-@Delta;
        EXEC dbo.POS_SalesmanStockAssignment @CompanyId,@BranchId,@FinYearId,@UserId,@SalesmanId,0,@ItemId,@Delta,@Remarks,@RequestId,
            @CounterId=@CounterId,@ActivityAction=@ActivityAction;
    END;
    COMMIT;
END;
GO
IF OBJECT_ID(N'dbo.POS_SalesmanStockReport',N'P') IS NULL EXEC(N'CREATE PROCEDURE dbo.POS_SalesmanStockReport AS RETURN 0');
GO
ALTER PROCEDURE dbo.POS_SalesmanStockReport @CompanyId int,@BranchId int,@SalesmanId int,@FromDate date=NULL,@ToDate date=NULL,
    @ItemId bigint=NULL,@IncludeHeldDetails bit=0,@IncludeAdjustmentDetails bit=0
AS
BEGIN
    SET NOCOUNT ON;
    SELECT im.ItemId,im.Description AS ItemName,ISNULL(mv.Profit,0) AS Profit,im.Barcode,ps.Unit,
       CONVERT(decimal(19,4),ps.Stock) AS BranchStock,
       CONVERT(decimal(19,4),ps.Stock)-ISNULL(a.AssignedQty,0) AS GeneralStock,
       ISNULL(mv.AssignedIn,0) AS AssignedQty,ISNULL(mv.SoldQty,0) AS SoldQty,
       ISNULL(mv.ReturnedQty,0) AS ReturnedQty,ISNULL(mv.AdjustedQty,0) AS AdjustmentQty,
       ISNULL(b.StockQty,0) AS AssignedStock,ISNULL(b.ReservedQty,0) AS HeldQty,
       ISNULL(b.StockQty,0)-ISNULL(b.ReservedQty,0) AS AvailableQty,
       CASE WHEN ISNULL(mv.SoldQty,0)>0 THEN N'Moving' WHEN ISNULL(b.StockQty,0)>0 THEN N'No sales in period' ELSE N'No stock' END AS MovementStatus,
       CONVERT(decimal(19,4),ps.Cost) AS UnitCost,
       CONVERT(decimal(19,4),ISNULL(b.StockQty,0)*ISNULL(ps.Cost,0)) AS StockValue
    FROM dbo.ItemMaster im JOIN dbo.PriceSettings ps ON ps.ItemId=im.ItemId AND ps.UnitId=im.BaseUnitId
    OUTER APPLY(SELECT SUM(StockQty) AssignedQty FROM dbo.SalesmanStockBalance
      WHERE CompanyId=@CompanyId AND BranchId=@BranchId AND ItemId=im.ItemId AND SalesmanId>0) a
    LEFT JOIN dbo.SalesmanStockBalance b ON b.CompanyId=ps.CompanyId AND b.BranchId=ps.BranchId AND b.ItemId=im.ItemId AND b.SalesmanId=@SalesmanId
    OUTER APPLY(SELECT
          SUM(CASE WHEN SourceType='TRANSFER' AND QtyDelta>0 THEN QtyDelta ELSE 0 END) AssignedIn,
          -SUM(CASE WHEN SourceType='SALE' THEN QtyDelta ELSE 0 END) SoldQty,
          SUM(CASE WHEN SourceType='RETURN' THEN QtyDelta ELSE 0 END) ReturnedQty,
          SUM(CASE WHEN SourceType='ADJUSTMENT' THEN QtyDelta ELSE 0 END) AdjustedQty,
          SUM(SalesValue-CostValue) Profit
          FROM dbo.SalesmanStockMovement m WHERE m.CompanyId=@CompanyId AND m.BranchId=@BranchId AND m.SalesmanId=@SalesmanId
           AND m.ItemId=im.ItemId AND (@FromDate IS NULL OR m.CreatedOn>=@FromDate) AND (@ToDate IS NULL OR m.CreatedOn<DATEADD(day,1,@ToDate))) mv
    WHERE ps.CompanyId=@CompanyId AND ps.BranchId=@BranchId AND (@ItemId IS NULL OR im.ItemId=@ItemId)
      AND (@SalesmanId=0 OR @ItemId IS NOT NULL OR b.ItemId IS NOT NULL)
    ORDER BY im.Description OPTION(RECOMPILE);
    SELECT m.MovementId AS ActivityMovementId,m.CreatedOn,m.SourceType,
      COALESCE(m.ActivityAction,CASE WHEN m.ReversesMovementId IS NOT NULL THEN N'Reversed'
          WHEN m.SourceType='TRANSFER' AND m.QtyDelta>0 THEN N'Stock In' WHEN m.SourceType='TRANSFER' THEN N'Stock Out'
          WHEN m.ReservedDelta>0 THEN N'Held' ELSE N'Recorded' END) ActivityAction,
      COALESCE(NULLIF(u.UserName,''),CONVERT(nvarchar(20),m.UserId),N'Unrecorded') UserName,
      COALESCE(NULLIF(c.CounterName,''),CONVERT(nvarchar(20),m.CounterId),N'Unrecorded') CounterName,
      m.DocumentId,m.[LineNo],m.FinYearId,m.ItemId,im.Description ItemName,
      m.SalesmanId,CASE WHEN m.SalesmanId=0 THEN N'General Stock' ELSE sm.SalesmanName END SalesmanName,CASE WHEN m.QtyDelta>0 THEN m.QtyDelta ELSE 0 END StockIn,
      CASE WHEN m.QtyDelta<0 THEN -m.QtyDelta ELSE 0 END StockOut,m.ReservedDelta,CASE WHEN m.SalesmanId=0 AND @SalesmanId>0 THEN NULL ELSE m.BalanceAfter END BalanceAfter,
      m.UnitCost,m.SalesValue,m.TaxPercent,m.TaxAmt,CASE WHEN LOWER(m.TaxType)='incl' THEN 'Inclusive' WHEN LOWER(m.TaxType)='excl' THEN 'Exclusive' ELSE m.TaxType END TaxType,
      CASE WHEN m.TaxAmt IS NOT NULL THEN m.SalesValue+m.TaxAmt+ISNULL(m.OtherTaxAmt,0) END TotalSales,
      m.CostValue,m.SalesValue-m.CostValue AS Profit,m.Commission,m.Incentive,m.Reason,m.UserId,m.CounterId,m.ReversesMovementId
    INTO #ActivityRows
    FROM dbo.SalesmanStockMovement m LEFT JOIN dbo.ItemMaster im ON im.ItemId=m.ItemId
    LEFT JOIN dbo.SalesmanMaster sm ON sm.SalesmanId=m.SalesmanId
    LEFT JOIN dbo.Users u ON u.CompanyId=m.CompanyId AND u.UserId=m.UserId
    LEFT JOIN dbo.CounterMaster c ON c.CounterId=m.CounterId
    WHERE m.CompanyId=@CompanyId AND m.BranchId=@BranchId AND
      (@SalesmanId=0 OR m.SalesmanId=@SalesmanId OR (@IncludeAdjustmentDetails=1 AND m.SalesmanId=0 AND m.SourceType='ADJUSTMENT'
       AND @SalesmanId>0 AND EXISTS(SELECT 1 FROM dbo.SalesmanStockMovement prior
           WHERE prior.CompanyId=m.CompanyId AND prior.BranchId=m.BranchId AND prior.SalesmanId=@SalesmanId
             AND prior.ItemId=m.ItemId AND prior.MovementId<m.MovementId
           GROUP BY prior.ItemId HAVING SUM(prior.QtyDelta)>0 OR SUM(prior.ReservedDelta)>0)))
      AND (@ItemId IS NULL OR m.ItemId=@ItemId) AND (@FromDate IS NULL OR m.CreatedOn>=@FromDate)
      AND (@ToDate IS NULL OR m.CreatedOn<DATEADD(day,1,@ToDate))
    OPTION(RECOMPILE);
    SELECT * FROM #ActivityRows WHERE @SalesmanId=0 OR SalesmanId=@SalesmanId ORDER BY ActivityMovementId DESC;
    SELECT ISNULL(SUM(SalesValue),0) NetSales,ISNULL(SUM(CostValue),0) CostOfSales,
      ISNULL(SUM(SalesValue-CostValue),0) GrossProfit,ISNULL(SUM(Commission),0) Commission,
      ISNULL(SUM(Incentive),0) Incentive
    FROM dbo.SalesmanStockMovement WHERE CompanyId=@CompanyId AND BranchId=@BranchId AND SalesmanId=@SalesmanId
      AND (@FromDate IS NULL OR CreatedOn>=@FromDate) AND (@ToDate IS NULL OR CreatedOn<DATEADD(day,1,@ToDate));
    SELECT s.*,im.Description AS ItemName,COALESCE(NULLIF(u.UserName,''),N'Unrecorded') AS UserName
    FROM dbo.SalesmanSettlement s
    LEFT JOIN dbo.ItemMaster im ON im.ItemId=s.ItemId
    LEFT JOIN dbo.Users u ON u.CompanyId=s.CompanyId AND u.UserId=s.UserId
    WHERE s.CompanyId=@CompanyId AND s.BranchId=@BranchId AND s.SalesmanId=@SalesmanId ORDER BY s.SettlementId DESC;
    SELECT sm.SalesmanName,b.StockQty,b.ReservedQty,b.StockQty-b.ReservedQty AvailableQty
    FROM dbo.SalesmanStockBalance b JOIN dbo.SalesmanMaster sm ON sm.SalesmanId=b.SalesmanId
    WHERE b.CompanyId=@CompanyId AND b.BranchId=@BranchId AND b.ItemId=@ItemId AND b.SalesmanId>0
    UNION ALL
    SELECT N'General Stock',
      ISNULL(p.Stock,0)-ISNULL(a.Stock,0),ISNULL(a.GeneralHeld,0)+ISNULL(legacy.Qty,0),ISNULL(p.Stock,0)-ISNULL(a.Stock,0)-ISNULL(a.GeneralHeld,0)-ISNULL(legacy.Qty,0)
    FROM (SELECT SUM(CONVERT(decimal(19,4),ps.Stock)) Stock FROM dbo.PriceSettings ps JOIN dbo.ItemMaster im ON im.ItemId=ps.ItemId AND im.BaseUnitId=ps.UnitId
      WHERE ps.CompanyId=@CompanyId AND ps.BranchId=@BranchId AND ps.ItemId=@ItemId) p
    CROSS JOIN (SELECT SUM(CASE WHEN SalesmanId>0 THEN StockQty ELSE 0 END) Stock,SUM(CASE WHEN SalesmanId=0 THEN ReservedQty ELSE 0 END) GeneralHeld
      FROM dbo.SalesmanStockBalance WHERE CompanyId=@CompanyId AND BranchId=@BranchId AND ItemId=@ItemId) a
    LEFT JOIN dbo.SalesmanLegacyHoldBalance legacy ON legacy.CompanyId=@CompanyId AND legacy.BranchId=@BranchId AND legacy.ItemId=@ItemId
    WHERE @ItemId IS NOT NULL;

    IF @IncludeHeldDetails=1
        SELECT l.DocumentId,m.CreatedOn AS HeldOn,im.Description AS ItemName,im.Barcode,l.ReservedDelta AS HeldQty,
            l.ItemId,l.FinYearId,l.SourceType
        FROM dbo.SalesmanDocumentLine l
        JOIN dbo.SalesmanStockMovement m ON m.MovementId=l.MovementId
        LEFT JOIN dbo.ItemMaster im ON im.ItemId=l.ItemId
        WHERE l.CompanyId=@CompanyId AND l.BranchId=@BranchId AND l.SalesmanId=@SalesmanId
            AND l.SourceType='SALE' AND l.ReservedDelta>0 AND (@ItemId IS NULL OR l.ItemId=@ItemId)
        ORDER BY m.CreatedOn DESC,l.DocumentId,l.[LineNo];
    IF @IncludeAdjustmentDetails=1
        SELECT * FROM #ActivityRows WHERE SourceType='ADJUSTMENT' ORDER BY ActivityMovementId DESC;

END;
GO
IF NOT EXISTS(SELECT 1 FROM sys.extended_properties WHERE class=1 AND major_id=OBJECT_ID(N'dbo.POS_SalesmanStockReport')
    AND minor_id=0 AND name=N'SettlementDisplayNames')
    EXEC sys.sp_addextendedproperty @name=N'SettlementDisplayNames',@value=N'1',@level0type=N'SCHEMA',@level0name=N'dbo',
        @level1type=N'PROCEDURE',@level1name=N'POS_SalesmanStockReport';
GO
IF OBJECT_ID(N'dbo.POS_SalesmanGroupItemReport',N'P') IS NULL EXEC(N'CREATE PROCEDURE dbo.POS_SalesmanGroupItemReport AS RETURN 0');
GO
ALTER PROCEDURE dbo.POS_SalesmanGroupItemReport @CompanyId int,@BranchId int,@SalesmanId int=0,@FromDate date,@ToDate date
AS
BEGIN
    SET NOCOUNT ON;
    IF @FromDate>@ToDate THROW 51006,'Invalid report date range.',1;
    -- Period activity and current stock are separate facts, so stock is never multiplied by invoice lines.
    SELECT m.SalesmanId,NULLIF(m.ItemId,CONVERT(bigint,0)) ItemId,ISNULL(im.GroupId,0) GroupId,
      CASE WHEN m.SourceType='SALE' THEN -m.QtyDelta ELSE CONVERT(decimal(19,4),0) END SoldQty,
      CASE WHEN m.SourceType='RETURN' THEN m.QtyDelta ELSE 0 END ReturnedQty,
      CASE WHEN m.SourceType='TRANSFER' THEN m.QtyDelta ELSE 0 END NetAssignedQty,
      CASE WHEN m.SourceType='ADJUSTMENT' THEN m.QtyDelta ELSE 0 END AdjustmentQty,
      CASE WHEN m.QtyDelta>0 THEN m.QtyDelta ELSE 0 END StockIn,
      CASE WHEN m.QtyDelta<0 THEN -m.QtyDelta ELSE 0 END StockOut,
      CASE WHEN m.SourceType='SALE' THEN m.SalesValue ELSE 0 END SalesValue,
      CASE WHEN m.SourceType='RETURN' THEN -m.SalesValue ELSE 0 END ReturnValue,
      m.SalesValue NetSales,m.CostValue CostValue,m.Commission,m.Incentive,
      CONVERT(decimal(19,4),0) CurrentStock,CONVERT(decimal(19,4),0) HeldQty,CONVERT(decimal(19,4),0) StockValue,
      CASE WHEN m.SourceType='SALE' AND m.QtyDelta<0 AND l.MovementId IS NOT NULL THEN CONCAT(m.FinYearId,':',m.DocumentId) END SaleDoc
    INTO #Facts
    FROM dbo.SalesmanStockMovement m
    LEFT JOIN dbo.ItemMaster im ON im.ItemId=m.ItemId
    LEFT JOIN dbo.SalesmanDocumentLine l ON l.MovementId=m.MovementId
    WHERE m.CompanyId=@CompanyId AND m.BranchId=@BranchId AND m.SalesmanId>0
      AND (@SalesmanId=0 OR m.SalesmanId=@SalesmanId)
      AND m.CreatedOn>=@FromDate AND m.CreatedOn<DATEADD(day,1,@ToDate);

    INSERT #Facts
    SELECT b.SalesmanId,b.ItemId,ISNULL(im.GroupId,0),0,0,0,0,0,0,0,0,0,0,0,0,
      b.StockQty,b.ReservedQty,b.StockQty*ISNULL(p.Cost,0),NULL
    FROM dbo.SalesmanStockBalance b
    LEFT JOIN dbo.ItemMaster im ON im.ItemId=b.ItemId
    OUTER APPLY(SELECT MAX(CONVERT(decimal(19,4),ps.Cost)) Cost FROM dbo.PriceSettings ps
      WHERE ps.CompanyId=b.CompanyId AND ps.BranchId=b.BranchId AND ps.ItemId=b.ItemId AND ps.UnitId=im.BaseUnitId) p
    WHERE b.CompanyId=@CompanyId AND b.BranchId=@BranchId AND b.SalesmanId>0
      AND (@SalesmanId=0 OR b.SalesmanId=@SalesmanId) AND (b.StockQty<>0 OR b.ReservedQty<>0)
      AND EXISTS(SELECT 1 FROM #Facts f WHERE f.SalesmanId=b.SalesmanId AND f.ItemId=b.ItemId);

    SELECT GROUPING_ID(GroupId,ItemId) ReportLevel,SalesmanId,ISNULL(GroupId,0) GroupId,ISNULL(ItemId,0) ItemId,
      COUNT(DISTINCT SaleDoc) SalesCount,SUM(SoldQty) SoldQty,SUM(ReturnedQty) ReturnedQty,
      SUM(SoldQty-ReturnedQty) NetSoldQty,SUM(SalesValue) SalesValue,SUM(ReturnValue) ReturnValue,SUM(NetSales) NetSales,
      SUM(CostValue) CostValue,SUM(NetSales-CostValue) Profit,SUM(Commission) Commission,SUM(Incentive) Incentive,
      SUM(NetAssignedQty) NetAssignedQty,SUM(AdjustmentQty) AdjustmentQty,SUM(StockIn) StockIn,SUM(StockOut) StockOut,
      SUM(CurrentStock) CurrentStock,SUM(HeldQty) HeldQty,SUM(CurrentStock-HeldQty) AvailableQty,SUM(StockValue) StockValue
    INTO #Totals
    FROM #Facts GROUP BY GROUPING SETS ((SalesmanId),(SalesmanId,GroupId),(SalesmanId,GroupId,ItemId))
    HAVING GROUPING(ItemId)=1 OR ItemId IS NOT NULL;

    SELECT t.*, sm.SalesmanName,sm.Phone,sm.JoiningDate,sm.IsActive,sm.CancelFlag,
      sm.CommissionPercent,sm.IncentivePercent,sm.SalesTarget,
      ISNULL(g.GroupName,N'Unclassified') GroupName,ISNULL(im.Description,N'') ItemName,im.Barcode,
      ISNULL(p.Unit,'') Unit,p.Cost UnitCost
    INTO #Report FROM #Totals t JOIN dbo.SalesmanMaster sm ON sm.SalesmanId=t.SalesmanId
    LEFT JOIN dbo.[Group] g ON g.Id=t.GroupId
    LEFT JOIN dbo.ItemMaster im ON im.ItemId=t.ItemId
    OUTER APPLY(SELECT TOP 1 ps.Unit,CONVERT(decimal(19,4),ps.Cost) Cost FROM dbo.PriceSettings ps
        WHERE ps.CompanyId=@CompanyId AND ps.BranchId=@BranchId AND ps.ItemId=t.ItemId AND ps.UnitId=im.BaseUnitId) p;

    SELECT * FROM #Report WHERE ReportLevel=3 ORDER BY SalesmanName;
    SELECT r.* FROM #Report r WHERE ReportLevel=1 AND EXISTS(SELECT 1 FROM #Report i WHERE i.ReportLevel=0 AND i.SalesmanId=r.SalesmanId AND i.GroupId=r.GroupId)
      ORDER BY SalesmanName,GroupName;
    SELECT * FROM #Report WHERE ReportLevel=0 ORDER BY SalesmanName,GroupName,ItemName;
END;
GO
IF NOT EXISTS(SELECT 1 FROM sys.extended_properties WHERE class=1 AND major_id=OBJECT_ID(N'dbo.POS_SalesmanGroupItemReport')
    AND minor_id=0 AND name=N'PeriodActivityOnly')
    EXEC sys.sp_addextendedproperty @name=N'PeriodActivityOnly',@value=N'1',@level0type=N'SCHEMA',@level0name=N'dbo',
        @level1type=N'PROCEDURE',@level1name=N'POS_SalesmanGroupItemReport';
GO
IF OBJECT_ID(N'dbo.POS_SalesmanAssignmentItems',N'P') IS NULL EXEC(N'CREATE PROCEDURE dbo.POS_SalesmanAssignmentItems AS RETURN 0');
GO
ALTER PROCEDURE dbo.POS_SalesmanAssignmentItems @CompanyId int,@BranchId int
AS
BEGIN
    SET NOCOUNT ON;
    SELECT im.ItemId,im.Description ItemName,im.Barcode,ps.Unit,ISNULL(im.GroupId,0) GroupId,
      ISNULL(g.GroupName,'') GroupName,ISNULL(im.CategoryId,0) CategoryId,ISNULL(c.CategoryName,'') CategoryName,
      CONVERT(decimal(19,4),ps.Cost) UnitCost,CONVERT(decimal(19,4),ps.Stock) BranchStock,
      CONVERT(decimal(19,4),ps.Stock)-ISNULL(a.Required,0)-ISNULL(h.Qty,0) AvailableGeneral,
      ISNULL(a.OwnerId,0) OwnerId,ISNULL(sm.SalesmanName,'') AssignedTo,
      CONVERT(decimal(19,4),0) AssignQty
    FROM dbo.ItemMaster im
    JOIN dbo.PriceSettings ps ON ps.ItemId=im.ItemId AND ps.UnitId=im.BaseUnitId
    LEFT JOIN dbo.[Group] g ON g.Id=im.GroupId
    LEFT JOIN dbo.Category c ON c.Id=im.CategoryId
    OUTER APPLY(SELECT SUM(CASE WHEN b.SalesmanId>0 THEN b.StockQty ELSE b.ReservedQty END) Required,
      MAX(CASE WHEN b.SalesmanId>0 AND (b.StockQty>0 OR b.ReservedQty>0) THEN b.SalesmanId END) OwnerId
      FROM dbo.SalesmanStockBalance b WHERE b.CompanyId=@CompanyId AND b.BranchId=@BranchId AND b.ItemId=im.ItemId) a
    LEFT JOIN dbo.SalesmanLegacyHoldBalance h ON h.CompanyId=@CompanyId AND h.BranchId=@BranchId AND h.ItemId=im.ItemId
    LEFT JOIN dbo.SalesmanMaster sm ON sm.SalesmanId=a.OwnerId
    WHERE ps.CompanyId=@CompanyId AND ps.BranchId=@BranchId AND ISNULL(im.Hide,0)=0
    ORDER BY im.Description;
END;
GO
IF OBJECT_ID(N'dbo.POS_SalesmanSettlement',N'P') IS NULL EXEC(N'CREATE PROCEDURE dbo.POS_SalesmanSettlement AS RETURN 0');
GO
ALTER PROCEDURE dbo.POS_SalesmanSettlement @CompanyId int,@BranchId int,@FinYearId int,@SalesmanId int,@ItemId bigint,
    @PhysicalQty decimal(19,4),@Remarks nvarchar(500),@UserId int
AS
BEGIN
    SET NOCOUNT ON; SET XACT_ABORT ON;
    BEGIN TRANSACTION;
    EXEC dbo.POS_SalesmanLock @CompanyId;
    IF NOT EXISTS(SELECT 1 FROM dbo.SalesmanMaster WHERE CompanyId=@CompanyId AND BranchId=@BranchId AND SalesmanId=@SalesmanId)
       THROW 51009,'Invalid salesman.',1;
    INSERT dbo.SalesmanSettlement(CompanyId,BranchId,FinYearId,SalesmanId,ItemId,SystemQty,PhysicalQty,Remarks,UserId)
    SELECT @CompanyId,@BranchId,@FinYearId,@SalesmanId,@ItemId,ISNULL(SUM(StockQty),0),@PhysicalQty,ISNULL(@Remarks,''),@UserId
    FROM dbo.SalesmanStockBalance WHERE CompanyId=@CompanyId AND BranchId=@BranchId AND SalesmanId=@SalesmanId AND ItemId=@ItemId;
    COMMIT;
END;
GO
IF OBJECT_ID(N'dbo.POS_SalesmanEarningRules',N'P') IS NULL EXEC(N'CREATE PROCEDURE dbo.POS_SalesmanEarningRules AS RETURN 0');
GO
ALTER PROCEDURE dbo.POS_SalesmanEarningRules @CompanyId int,@BranchId int,@SalesmanId int,@Operation varchar(10)='GET',
    @ItemId bigint=NULL,@CategoryId int=NULL,@Commission decimal(9,4)=0,@Incentive decimal(9,4)=0,@Active bit=1,@RuleId int=NULL
AS
BEGIN
    SET NOCOUNT ON; SET XACT_ABORT ON;
    IF NOT EXISTS(SELECT 1 FROM dbo.SalesmanMaster WHERE CompanyId=@CompanyId AND BranchId=@BranchId AND SalesmanId=@SalesmanId)
       THROW 51015,'Invalid salesman.',1;
    IF @Operation='GET'
    BEGIN
        SELECT r.RuleId,r.ItemId,im.Description AS ItemName,r.CategoryId,r.CommissionPercent,r.IncentivePercent,r.IsActive
        FROM dbo.SalesmanEarningRule r LEFT JOIN dbo.ItemMaster im ON im.ItemId=r.ItemId WHERE r.SalesmanId=@SalesmanId;
        RETURN;
    END;
    IF @Operation='DELETE'
    BEGIN
        BEGIN TRANSACTION;
        EXEC dbo.POS_SalesmanLock @CompanyId;
        DELETE dbo.SalesmanEarningRule WHERE SalesmanId=@SalesmanId AND RuleId=@RuleId;
        IF @@ROWCOUNT<>1 THROW 51016,'Earning rule was not found.',1;
        COMMIT;
        RETURN;
    END;
    IF @Operation<>'SAVE' OR (@ItemId IS NULL AND @CategoryId IS NULL) OR (@ItemId IS NOT NULL AND @CategoryId IS NOT NULL)
        THROW 51016,'Select one item or category for the rule.',1;
    BEGIN TRANSACTION;
    EXEC dbo.POS_SalesmanLock @CompanyId;
    IF EXISTS(SELECT 1 FROM dbo.SalesmanMaster WHERE CompanyId=@CompanyId AND BranchId=@BranchId AND SalesmanId=@SalesmanId AND CancelFlag=1)
        THROW 51015,'This salesman has been cancelled.',1;
    UPDATE dbo.SalesmanEarningRule SET CommissionPercent=@Commission,IncentivePercent=@Incentive,IsActive=@Active
    WHERE SalesmanId=@SalesmanId AND (ItemId=@ItemId OR CategoryId=@CategoryId);
    IF @@ROWCOUNT=0 INSERT dbo.SalesmanEarningRule(SalesmanId,ItemId,CategoryId,CommissionPercent,IncentivePercent,IsActive)
      VALUES(@SalesmanId,@ItemId,@CategoryId,@Commission,@Incentive,@Active);
    COMMIT;
END;
GO
IF OBJECT_ID(N'dbo.POS_SalesmanPostDocument',N'P') IS NULL EXEC(N'CREATE PROCEDURE dbo.POS_SalesmanPostDocument AS RETURN 0');
GO
ALTER PROCEDURE dbo.POS_SalesmanPostDocument
    @CompanyId int,@BranchId int,@FinYearId int,@UserId int,
    @SourceType varchar(20),@DocumentId bigint,@Sources xml=NULL,@Delete bit=0,@Hold bit=0,@CounterId int=NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF @@TRANCOUNT=0 THROW 51010,'Salesman document posting requires the original transaction.',1;
    EXEC dbo.POS_SalesmanLock @CompanyId;
    DECLARE @Selection TABLE([LineNo] int PRIMARY KEY,SalesmanId int NOT NULL);
    INSERT @Selection SELECT n.value('@line','int'),n.value('@owner','int') FROM @Sources.nodes('/lines/line') x(n);
    DECLARE @Desired TABLE([LineNo] int PRIMARY KEY,SalesmanId int,ItemId bigint,QtyDelta decimal(19,4),ReservedDelta decimal(19,4),
        UnitCost decimal(19,4),SalesValue decimal(19,4),CostValue decimal(19,4),Commission decimal(19,4),Incentive decimal(19,4),
        Reason nvarchar(500),TaxPercent decimal(9,4),TaxAmt decimal(19,4),TaxType nvarchar(40),OtherTaxAmt decimal(19,4));
    IF @Delete=0 AND @SourceType='SALE'
    BEGIN
        -- A hold reserves units; completion consumes them. The saved detail quantities are authoritative.
        ;WITH Lines AS
        (
            SELECT SlNo,ItemId,Qty,Packing,Cost,TotalAmount,TaxAmt,TaxPer,TaxType,ISNULL(CessAmt,0)+ISNULL(KFCessAmt,0) OtherTaxAmt FROM dbo.SDetails
            WHERE CompanyId=@CompanyId AND BranchId=@BranchId AND FinYearId=@FinYearId AND BillNo=@DocumentId
              AND ISNULL(CancelFlag,0)=0
            UNION ALL
            SELECT SlNo,ItemId,Qty,Packing,Cost,TotalAmount,TaxAmt,TaxPer,TaxType,0 OtherTaxAmt FROM dbo.SDetailsHold h
            WHERE @Hold=1 AND CompanyId=@CompanyId AND BranchId=@BranchId AND FinYearId=@FinYearId AND BillNo=@DocumentId
              AND NOT EXISTS(SELECT 1 FROM dbo.SDetails d WHERE d.CompanyId=h.CompanyId AND d.BranchId=h.BranchId AND d.FinYearId=h.FinYearId AND d.BillNo=h.BillNo)
        )
        INSERT @Desired
        SELECT d.SlNo,COALESCE(old.SalesmanId,assigned.SalesmanId,0),d.ItemId,
          CASE WHEN @Hold=1 THEN 0 ELSE -q.BaseQty END,CASE WHEN @Hold=1 THEN q.BaseQty ELSE 0 END,
          ISNULL(d.Cost,0)/p.Packing,CASE WHEN @Hold=1 THEN 0 ELSE ISNULL(d.TotalAmount,0)-ISNULL(d.TaxAmt,0) END,
          CASE WHEN @Hold=1 THEN 0 ELSE ISNULL(d.Qty,0)*ISNULL(d.Cost,0) END,0,0,
          CASE WHEN @Hold=1 THEN N'Held bill' ELSE N'Sales invoice' END,
          ISNULL(d.TaxPer,0),CASE WHEN @Hold=1 THEN 0 ELSE ISNULL(d.TaxAmt,0) END,d.TaxType,
          CASE WHEN @Hold=1 THEN 0 ELSE d.OtherTaxAmt END
        FROM Lines d
        LEFT JOIN dbo.SalesmanDocumentLine old ON old.CompanyId=@CompanyId AND old.BranchId=@BranchId AND old.FinYearId=@FinYearId
          AND old.SourceType='SALE' AND old.DocumentId=@DocumentId AND old.[LineNo]=d.SlNo AND old.ItemId=d.ItemId
        OUTER APPLY(SELECT MIN(b.SalesmanId) SalesmanId FROM dbo.SalesmanStockBalance b
          WHERE b.CompanyId=@CompanyId AND b.BranchId=@BranchId AND b.ItemId=d.ItemId AND b.SalesmanId>0
            AND (b.StockQty>0 OR b.ReservedQty>0)) assigned
        CROSS APPLY(VALUES(CASE WHEN ISNULL(d.Packing,0)>0 THEN d.Packing ELSE 1 END)) p(Packing)
        CROSS APPLY(VALUES(CONVERT(decimal(19,4),ISNULL(d.Qty,0)*p.Packing))) q(BaseQty)
        WHERE q.BaseQty>0;
        DECLARE @LineNet decimal(19,4)=(SELECT SUM(SalesValue) FROM @Desired),@HeaderNet decimal(19,4);
        IF @Hold=0 AND @LineNet>0
        BEGIN
            SELECT @HeaderNet=CONVERT(decimal(19,4),ISNULL(NetAmount,0)-ISNULL(TaxAmt,0)-ISNULL(CessAmt,0)-ISNULL(KFCessAmt,0)-ISNULL(Freight,0))
            FROM dbo.SMaster WHERE CompanyId=@CompanyId AND BranchId=@BranchId AND FinYearId=@FinYearId AND BillNo=@DocumentId;
            IF @HeaderNet IS NOT NULL AND @HeaderNet>=0
                UPDATE @Desired SET SalesValue=ROUND(SalesValue*@HeaderNet/@LineNet,4);
        END;
        UPDATE d SET Commission=ROUND(d.SalesValue*COALESCE(old.Commission/NULLIF(old.SalesValue,0)*100,earningRule.CommissionPercent,m.CommissionPercent)/100,4),
          Incentive=ROUND(d.SalesValue*COALESCE(ROUND(old.Incentive/NULLIF(old.SalesValue,0)*100,4),
            earningRule.IncentivePercent,m.IncentivePercent)/100,4)
        FROM @Desired d JOIN dbo.SalesmanMaster m ON m.SalesmanId=d.SalesmanId
        JOIN dbo.ItemMaster im ON im.ItemId=d.ItemId
        LEFT JOIN dbo.SalesmanDocumentLine old ON old.CompanyId=@CompanyId AND old.BranchId=@BranchId AND old.FinYearId=@FinYearId
          AND old.SourceType='SALE' AND old.DocumentId=@DocumentId AND old.[LineNo]=d.[LineNo] AND old.ItemId=d.ItemId AND old.SalesmanId=d.SalesmanId
          AND old.QtyDelta<0
        OUTER APPLY(SELECT TOP 1 r.CommissionPercent,r.IncentivePercent FROM dbo.SalesmanEarningRule r
          WHERE r.SalesmanId=d.SalesmanId AND r.IsActive=1 AND (r.ItemId=d.ItemId OR r.CategoryId=im.CategoryId)
          ORDER BY CASE WHEN r.ItemId IS NOT NULL THEN 0 ELSE 1 END,r.RuleId) earningRule;
    END
    ELSE IF @Delete=0 AND @SourceType='RETURN'
    BEGIN
        -- Restore to the stock owner of the original invoice. If the same item
        -- was split across stock accounts, require an explicit source for the return line.
        IF EXISTS(
            SELECT 1 FROM dbo.SReturnMaster h JOIN dbo.SReturnDetails d ON d.CompanyId=h.CompanyId AND d.BranchId=h.BranchId
              AND d.FinYearId=h.FinYearId AND d.SReturnNo=h.SReturnNo
            WHERE h.CompanyId=@CompanyId AND h.BranchId=@BranchId AND h.FinYearId=@FinYearId AND h.SReturnNo=@DocumentId
              AND (SELECT COUNT(DISTINCT l.SalesmanId) FROM dbo.SalesmanDocumentLine l WHERE l.CompanyId=h.CompanyId AND l.BranchId=h.BranchId
                   AND l.FinYearId=h.FinYearId AND l.SourceType='SALE' AND l.DocumentId=TRY_CONVERT(bigint,h.InvoiceNo) AND l.ItemId=d.ItemId AND l.QtyDelta<0)>1
              AND NOT EXISTS(SELECT 1 FROM @Selection s WHERE s.[LineNo]=d.SlNo))
            THROW 51011,'This returned item was sold from multiple stock accounts. Select the original stock source for each return line.',1;
        INSERT @Desired
        SELECT d.SlNo,COALESCE(original.Owner,s.SalesmanId,0),d.ItemId,q.BaseQty,0,
          ISNULL(original.UnitCost,ISNULL(d.Cost,0)/p.Packing),
          -ISNULL(original.RevenuePerUnit,0)*q.BaseQty,-ISNULL(original.UnitCost,0)*q.BaseQty,
          -ISNULL(original.CommissionPerUnit,0)*q.BaseQty,-ISNULL(original.IncentivePerUnit,0)*q.BaseQty,N'Sales return',
          ISNULL(d.TaxPer,0),-ABS(ISNULL(d.TaxAmt,0)),d.TaxType,-ABS(ISNULL(d.CessAmt,0)+ISNULL(d.KFCessAmt,0))
        FROM dbo.SReturnMaster h JOIN dbo.SReturnDetails d ON d.CompanyId=h.CompanyId AND d.BranchId=h.BranchId AND d.FinYearId=h.FinYearId AND d.SReturnNo=h.SReturnNo
        LEFT JOIN @Selection s ON s.[LineNo]=d.SlNo
        CROSS APPLY(VALUES(CASE WHEN ISNULL(d.Packing,0)>0 THEN d.Packing ELSE 1 END)) p(Packing)
        CROSS APPLY(VALUES(CONVERT(decimal(19,4),ISNULL(d.ReturnQty,0)*p.Packing))) q(BaseQty)
        OUTER APPLY(SELECT COUNT(DISTINCT l.SalesmanId) OwnerCount FROM dbo.SalesmanDocumentLine l
          WHERE l.CompanyId=h.CompanyId AND l.BranchId=h.BranchId AND l.FinYearId=h.FinYearId
            AND l.SourceType='SALE' AND l.DocumentId=TRY_CONVERT(bigint,h.InvoiceNo) AND l.ItemId=d.ItemId AND l.QtyDelta<0) ownership
        OUTER APPLY(SELECT MIN(l.SalesmanId) Owner,SUM(l.CostValue)/NULLIF(-SUM(l.QtyDelta),0) UnitCost,
          SUM(l.SalesValue)/NULLIF(-SUM(l.QtyDelta),0) RevenuePerUnit,
          SUM(l.Commission)/NULLIF(-SUM(l.QtyDelta),0) CommissionPerUnit,SUM(l.Incentive)/NULLIF(-SUM(l.QtyDelta),0) IncentivePerUnit
          FROM dbo.SalesmanDocumentLine l WHERE l.CompanyId=h.CompanyId AND l.BranchId=h.BranchId AND l.FinYearId=h.FinYearId
            AND l.SourceType='SALE' AND l.DocumentId=TRY_CONVERT(bigint,h.InvoiceNo) AND l.ItemId=d.ItemId AND l.QtyDelta<0
            AND (ownership.OwnerCount=1 OR s.SalesmanId IS NULL OR l.SalesmanId=s.SalesmanId)) original
        WHERE h.CompanyId=@CompanyId AND h.BranchId=@BranchId AND h.FinYearId=@FinYearId AND h.SReturnNo=@DocumentId
          AND q.BaseQty>0 AND ISNULL(h.CancelFlag,0)=0;
    END
    IF @Delete=0 AND @SourceType='RETURN'
    BEGIN
        IF EXISTS(
            SELECT 1 FROM @Desired d CROSS JOIN dbo.SReturnMaster h
            WHERE h.CompanyId=@CompanyId AND h.BranchId=@BranchId AND h.FinYearId=@FinYearId AND h.SReturnNo=@DocumentId
              AND (d.SalesmanId>0 OR EXISTS(SELECT 1 FROM dbo.SalesmanDocumentLine l WHERE l.CompanyId=@CompanyId AND l.BranchId=@BranchId AND l.FinYearId=@FinYearId AND l.SourceType='SALE' AND l.DocumentId=TRY_CONVERT(bigint,h.InvoiceNo) AND l.ItemId=d.ItemId AND l.QtyDelta<0))
              AND NOT EXISTS(SELECT 1 FROM dbo.SalesmanDocumentLine l WHERE l.CompanyId=@CompanyId AND l.BranchId=@BranchId
                AND l.FinYearId=@FinYearId AND l.SourceType='SALE' AND l.DocumentId=TRY_CONVERT(bigint,h.InvoiceNo)
                AND l.ItemId=d.ItemId AND l.SalesmanId=d.SalesmanId AND l.QtyDelta<0))
            THROW 51013,'Return stock source must match the original sales invoice.',1;
        IF EXISTS(
            SELECT 1 FROM (SELECT ItemId,SalesmanId,SUM(QtyDelta) Qty FROM @Desired GROUP BY ItemId,SalesmanId) d
            CROSS JOIN dbo.SReturnMaster h
            OUTER APPLY(SELECT -SUM(l.QtyDelta) Sold FROM dbo.SalesmanDocumentLine l WHERE l.CompanyId=@CompanyId AND l.BranchId=@BranchId
              AND l.FinYearId=@FinYearId AND l.SourceType='SALE' AND l.DocumentId=TRY_CONVERT(bigint,h.InvoiceNo)
              AND l.ItemId=d.ItemId AND l.SalesmanId=d.SalesmanId) original
            OUTER APPLY(SELECT SUM(l.QtyDelta) Returned FROM dbo.SalesmanDocumentLine l JOIN dbo.SReturnMaster other
              ON other.CompanyId=l.CompanyId AND other.BranchId=l.BranchId AND other.FinYearId=l.FinYearId AND other.SReturnNo=l.DocumentId
              WHERE l.CompanyId=@CompanyId AND l.BranchId=@BranchId AND l.FinYearId=@FinYearId AND l.SourceType='RETURN'
                AND l.DocumentId<>@DocumentId AND other.InvoiceNo=h.InvoiceNo AND l.ItemId=d.ItemId AND l.SalesmanId=d.SalesmanId) prior
            WHERE h.CompanyId=@CompanyId AND h.BranchId=@BranchId AND h.FinYearId=@FinYearId AND h.SReturnNo=@DocumentId
              AND (d.SalesmanId>0 OR original.Sold IS NOT NULL) AND d.Qty+ISNULL(prior.Returned,0)>ISNULL(original.Sold,0))
            THROW 51014,'Return quantity exceeds the quantity sold from the selected stock source.',1;
    END
    ELSE IF @Delete=0 AND @SourceType='ADJUSTMENT'
    BEGIN
        INSERT @Desired
        SELECT d.SlNo,COALESCE(s.SalesmanId,old.SalesmanId,assigned.SalesmanId,0),d.ItemId,CONVERT(decimal(19,4),d.QtyDifference*CASE WHEN ISNULL(d.Packing,0)>0 THEN d.Packing ELSE 1 END),
          0,ISNULL(d.Cost,0),0,0,0,0,COALESCE(NULLIF(d.Reason,''),h.Comments,'Stock adjustment'),NULL,NULL,NULL,NULL
        FROM dbo.StockAdjustmentMaster h JOIN dbo.StockAdjustmentDetails d ON d.StockAdjustmentMasterId=h.Id
        LEFT JOIN @Selection s ON s.[LineNo]=d.SlNo
        LEFT JOIN dbo.SalesmanDocumentLine old ON old.CompanyId=@CompanyId AND old.BranchId=@BranchId AND old.FinYearId=@FinYearId
          AND old.SourceType='ADJUSTMENT' AND old.DocumentId=@DocumentId AND old.[LineNo]=d.SlNo AND old.ItemId=d.ItemId
        OUTER APPLY(SELECT MIN(b.SalesmanId) SalesmanId FROM dbo.SalesmanStockBalance b
          WHERE b.CompanyId=@CompanyId AND b.BranchId=@BranchId AND b.ItemId=d.ItemId AND b.SalesmanId>0
            AND (b.StockQty>0 OR b.ReservedQty>0)) assigned
        WHERE h.CompanyId=@CompanyId AND h.BranchId=@BranchId AND h.FinYearId=@FinYearId AND h.Id=@DocumentId AND ISNULL(h.CancelFlag,0)=0;
    END;
    IF @Delete=0 AND @SourceType<>'SALE' AND EXISTS(SELECT 1 FROM @Selection s WHERE s.SalesmanId>0 AND NOT EXISTS(SELECT 1 FROM @Desired d WHERE d.[LineNo]=s.[LineNo]))
        THROW 51017,'Selected stock source does not match a saved document line.',1;
    IF @SourceType='SALE' AND EXISTS(
       SELECT 1 FROM (
          SELECT l.ItemId,l.SalesmanId,SUM(l.QtyDelta) Returned
          FROM dbo.SalesmanDocumentLine l JOIN dbo.SReturnMaster r ON r.CompanyId=l.CompanyId AND r.BranchId=l.BranchId
            AND r.FinYearId=l.FinYearId AND r.SReturnNo=l.DocumentId
          WHERE l.CompanyId=@CompanyId AND l.BranchId=@BranchId AND l.FinYearId=@FinYearId AND l.SourceType='RETURN'
            AND TRY_CONVERT(bigint,r.InvoiceNo)=@DocumentId
          GROUP BY l.ItemId,l.SalesmanId) returned
       OUTER APPLY(SELECT -SUM(d.QtyDelta) Sold FROM @Desired d WHERE d.ItemId=returned.ItemId AND d.SalesmanId=returned.SalesmanId) desired
       WHERE returned.Returned>ISNULL(desired.Sold,0))
       THROW 51018,'Reverse linked sales returns before changing the original stock allocation.',1;
    IF EXISTS(SELECT 1 FROM @Desired d LEFT JOIN dbo.SalesmanMaster m ON m.SalesmanId=d.SalesmanId AND m.CompanyId=@CompanyId AND m.BranchId=@BranchId
        WHERE d.SalesmanId<0 OR (d.SalesmanId>0 AND (m.SalesmanId IS NULL OR (m.IsActive=0 AND (d.QtyDelta<0 OR d.ReservedDelta>0)))))
        THROW 51012,'The selected salesman is unavailable in this branch.',1;

    IF NOT EXISTS(
        SELECT [LineNo],SalesmanId,ItemId,QtyDelta,ReservedDelta,UnitCost,SalesValue,CostValue,Commission,Incentive,TaxPercent,TaxAmt,TaxType,OtherTaxAmt FROM @Desired
        EXCEPT SELECT [LineNo],SalesmanId,ItemId,QtyDelta,ReservedDelta,UnitCost,SalesValue,CostValue,Commission,Incentive,TaxPercent,TaxAmt,TaxType,OtherTaxAmt
        FROM dbo.SalesmanDocumentLine WHERE CompanyId=@CompanyId AND BranchId=@BranchId AND FinYearId=@FinYearId AND SourceType=@SourceType AND DocumentId=@DocumentId)
       AND NOT EXISTS(
        SELECT [LineNo],SalesmanId,ItemId,QtyDelta,ReservedDelta,UnitCost,SalesValue,CostValue,Commission,Incentive,TaxPercent,TaxAmt,TaxType,OtherTaxAmt
        FROM dbo.SalesmanDocumentLine WHERE CompanyId=@CompanyId AND BranchId=@BranchId AND FinYearId=@FinYearId AND SourceType=@SourceType AND DocumentId=@DocumentId
        EXCEPT SELECT [LineNo],SalesmanId,ItemId,QtyDelta,ReservedDelta,UnitCost,SalesValue,CostValue,Commission,Incentive,TaxPercent,TaxAmt,TaxType,OtherTaxAmt FROM @Desired)
    BEGIN
        EXEC dbo.POS_SalesmanValidateStock @CompanyId;
        RETURN;
    END;
    DECLARE @ActivityAction nvarchar(30)=CASE WHEN @Hold=1 THEN N'Held'
      WHEN EXISTS(SELECT 1 FROM dbo.SalesmanDocumentLine WHERE CompanyId=@CompanyId AND BranchId=@BranchId
        AND FinYearId=@FinYearId AND SourceType=@SourceType AND DocumentId=@DocumentId AND ReservedDelta>0) THEN N'Completed'
      WHEN EXISTS(SELECT 1 FROM dbo.SalesmanDocumentLine WHERE CompanyId=@CompanyId AND BranchId=@BranchId
        AND FinYearId=@FinYearId AND SourceType=@SourceType AND DocumentId=@DocumentId) THEN N'Updated' ELSE N'Saved' END;
    DECLARE @FirstMovement bigint=ISNULL((SELECT MAX(MovementId) FROM dbo.SalesmanStockMovement),0);
    -- Reverse only prior active effects. Keep an immutable audit trail.
    INSERT dbo.SalesmanStockMovement(CompanyId,BranchId,FinYearId,SalesmanId,ItemId,SourceType,DocumentId,[LineNo],
      QtyDelta,ReservedDelta,UnitCost,SalesValue,CostValue,Commission,Incentive,Reason,UserId,ReversesMovementId,TaxPercent,TaxAmt,TaxType,OtherTaxAmt,CounterId,ActivityAction)
    SELECT CompanyId,BranchId,FinYearId,SalesmanId,ItemId,SourceType,DocumentId,[LineNo],
      -QtyDelta,-ReservedDelta,UnitCost,-SalesValue,-CostValue,-Commission,-Incentive,CASE WHEN @Delete=1 THEN N'Document deleted' ELSE N'Document reversal' END,@UserId,MovementId,TaxPercent,-TaxAmt,TaxType,-OtherTaxAmt,
      NULLIF(@CounterId,0),CASE WHEN @Delete=1 THEN N'Deleted' ELSE N'Update reversal' END
    FROM dbo.SalesmanDocumentLine WHERE CompanyId=@CompanyId AND BranchId=@BranchId AND FinYearId=@FinYearId AND SourceType=@SourceType AND DocumentId=@DocumentId;
    DELETE dbo.SalesmanDocumentLine WHERE CompanyId=@CompanyId AND BranchId=@BranchId AND FinYearId=@FinYearId AND SourceType=@SourceType AND DocumentId=@DocumentId;
    INSERT dbo.SalesmanStockMovement(CompanyId,BranchId,FinYearId,SalesmanId,ItemId,SourceType,DocumentId,[LineNo],
      QtyDelta,ReservedDelta,UnitCost,SalesValue,CostValue,Commission,Incentive,Reason,UserId,TaxPercent,TaxAmt,TaxType,OtherTaxAmt,CounterId,ActivityAction)
    SELECT @CompanyId,@BranchId,@FinYearId,SalesmanId,ItemId,@SourceType,@DocumentId,[LineNo],
      QtyDelta,ReservedDelta,UnitCost,SalesValue,CostValue,Commission,Incentive,Reason,@UserId,TaxPercent,TaxAmt,TaxType,OtherTaxAmt,NULLIF(@CounterId,0),@ActivityAction FROM @Desired;
    INSERT dbo.SalesmanDocumentLine(CompanyId,BranchId,FinYearId,SourceType,DocumentId,[LineNo],SalesmanId,ItemId,QtyDelta,ReservedDelta,
      UnitCost,SalesValue,CostValue,Commission,Incentive,MovementId,TaxPercent,TaxAmt,TaxType,OtherTaxAmt)
    SELECT CompanyId,BranchId,FinYearId,SourceType,DocumentId,[LineNo],SalesmanId,ItemId,QtyDelta,ReservedDelta,
      UnitCost,SalesValue,CostValue,Commission,Incentive,MovementId,TaxPercent,TaxAmt,TaxType,OtherTaxAmt
    FROM dbo.SalesmanStockMovement WHERE MovementId>@FirstMovement AND CompanyId=@CompanyId AND BranchId=@BranchId
      AND FinYearId=@FinYearId AND SourceType=@SourceType AND DocumentId=@DocumentId AND ReversesMovementId IS NULL;
    UPDATE m SET BalanceAfter=ISNULL(b.StockQty,0) FROM dbo.SalesmanStockMovement m
    OUTER APPLY(SELECT SUM(QtyDelta) StockQty FROM dbo.SalesmanStockMovement h
      WHERE h.CompanyId=m.CompanyId AND h.BranchId=m.BranchId AND h.ItemId=m.ItemId AND h.SalesmanId=m.SalesmanId AND h.MovementId<=m.MovementId) b
    WHERE m.MovementId>@FirstMovement AND m.CompanyId=@CompanyId AND m.BranchId=@BranchId;
    EXEC dbo.POS_SalesmanValidateStock @CompanyId;
END;
GO
-- Recover older audit details only from unambiguous document events recorded for the same user.
IF OBJECT_ID(N'dbo.POS_ActivityChange',N'U') IS NOT NULL
    EXEC(N'
    UPDATE m SET CounterId=CASE WHEN a.CounterCount=1 THEN a.CounterId END,
        ActivityAction=CASE WHEN a.ActionCount=1 THEN
            CASE WHEN m.ReversesMovementId IS NOT NULL AND a.AuditAction=''DELETE'' THEN N''Deleted''
                 WHEN m.ReversesMovementId IS NOT NULL AND a.AuditAction=''UPDATE'' THEN N''Update reversal''
                 WHEN m.ReversesMovementId IS NULL AND m.ReservedDelta>0 THEN N''Held''
                 WHEN m.ReversesMovementId IS NULL AND a.AuditAction=''UPDATE'' THEN N''Updated''
                 WHEN m.ReversesMovementId IS NULL AND a.AuditAction=''SAVE'' THEN N''Saved'' END END
    FROM dbo.SalesmanStockMovement m
    CROSS APPLY(SELECT COUNT(DISTINCT NULLIF(a.CounterId,0)) CounterCount,MAX(NULLIF(a.CounterId,0)) CounterId,
        COUNT(DISTINCT a.ActionType) ActionCount,MAX(a.ActionType) AuditAction
        FROM dbo.POS_ActivityChange a WHERE a.CompanyId=m.CompanyId AND a.BranchId=m.BranchId AND a.FinYearId=m.FinYearId
          AND a.UserId=m.UserId AND a.DocumentNo=CONVERT(nvarchar(100),m.DocumentId)
          AND a.ActivityDate BETWEEN DATEADD(second,-10,m.CreatedOn) AND DATEADD(second,10,m.CreatedOn)
          AND ((m.SourceType=''SALE'' AND a.SourceTable IN (''SMaster'',''SMasterHold''))
            OR (m.SourceType=''RETURN'' AND a.SourceTable=''SReturnMaster'')
            OR (m.SourceType=''ADJUSTMENT'' AND a.SourceTable=''StockAdjustmentMaster''))) a
    WHERE m.CounterId IS NULL AND m.ActivityAction IS NULL AND a.ActionCount>0;');
GO
-- Backfill tax snapshots from the matching active saved invoice or return line.
UPDATE l SET TaxPercent=ISNULL(d.TaxPer,0),TaxAmt=CASE WHEN l.ReservedDelta>0 THEN 0 ELSE ISNULL(d.TaxAmt,0) END,
    TaxType=d.TaxType,OtherTaxAmt=CASE WHEN l.ReservedDelta>0 THEN 0 ELSE ISNULL(d.CessAmt,0)+ISNULL(d.KFCessAmt,0) END
FROM dbo.SalesmanDocumentLine l JOIN dbo.SDetails d ON d.CompanyId=l.CompanyId AND d.BranchId=l.BranchId AND d.FinYearId=l.FinYearId
    AND d.BillNo=l.DocumentId AND d.SlNo=l.[LineNo] AND d.ItemId=l.ItemId
WHERE l.SourceType='SALE' AND l.TaxAmt IS NULL AND ISNULL(d.CancelFlag,0)=0;
UPDATE l SET TaxPercent=ISNULL(d.TaxPer,0),TaxAmt=0,TaxType=d.TaxType,OtherTaxAmt=0
FROM dbo.SalesmanDocumentLine l JOIN dbo.SDetailsHold d ON d.CompanyId=l.CompanyId AND d.BranchId=l.BranchId AND d.FinYearId=l.FinYearId
    AND d.BillNo=l.DocumentId AND d.SlNo=l.[LineNo] AND d.ItemId=l.ItemId
WHERE l.SourceType='SALE' AND l.TaxAmt IS NULL AND l.ReservedDelta>0;
UPDATE l SET TaxPercent=ISNULL(d.TaxPer,0),TaxAmt=-ABS(ISNULL(d.TaxAmt,0)),TaxType=d.TaxType,
    OtherTaxAmt=-ABS(ISNULL(d.CessAmt,0)+ISNULL(d.KFCessAmt,0))
FROM dbo.SalesmanDocumentLine l JOIN dbo.SReturnDetails d ON d.CompanyId=l.CompanyId AND d.BranchId=l.BranchId AND d.FinYearId=l.FinYearId
    AND d.SReturnNo=l.DocumentId AND d.SlNo=l.[LineNo] AND d.ItemId=l.ItemId
WHERE l.SourceType='RETURN' AND l.TaxAmt IS NULL;
UPDATE m SET TaxPercent=l.TaxPercent,TaxAmt=l.TaxAmt,TaxType=l.TaxType,OtherTaxAmt=l.OtherTaxAmt
FROM dbo.SalesmanStockMovement m JOIN dbo.SalesmanDocumentLine l ON l.MovementId=m.MovementId
WHERE m.TaxAmt IS NULL AND l.TaxAmt IS NOT NULL;
GO
-- Convert incentives recorded under the former gross-profit calculation exactly once.
-- Recover the historical rate where the original margin allows it; otherwise use the saved rules.
IF NOT EXISTS(SELECT 1 FROM sys.extended_properties WHERE class=1
    AND major_id=OBJECT_ID(N'dbo.SalesmanStockMovement') AND minor_id=0 AND name=N'IncentiveSalesValueBasis')
BEGIN
    BEGIN TRANSACTION;
    DECLARE @CompanyId int;
    DECLARE incentiveCompanies CURSOR LOCAL FAST_FORWARD FOR SELECT DISTINCT CompanyId FROM dbo.SalesmanMaster ORDER BY CompanyId;
    OPEN incentiveCompanies;
    FETCH NEXT FROM incentiveCompanies INTO @CompanyId;
    WHILE @@FETCH_STATUS=0
    BEGIN
        EXEC dbo.POS_SalesmanLock @CompanyId;
        FETCH NEXT FROM incentiveCompanies INTO @CompanyId;
    END;
    CLOSE incentiveCompanies;
    DEALLOCATE incentiveCompanies;
    IF NOT EXISTS(SELECT 1 FROM sys.extended_properties WHERE class=1
        AND major_id=OBJECT_ID(N'dbo.SalesmanStockMovement') AND minor_id=0 AND name=N'IncentiveSalesValueBasis')
    BEGIN
        UPDATE movement SET Incentive=ROUND(movement.SalesValue*r.Rate/100,4)
        FROM dbo.SalesmanStockMovement movement
        JOIN dbo.SalesmanMaster sm ON sm.SalesmanId=movement.SalesmanId
        LEFT JOIN dbo.ItemMaster im ON im.ItemId=movement.ItemId
        OUTER APPLY(SELECT TOP 1 er.IncentivePercent FROM dbo.SalesmanEarningRule er
          WHERE er.SalesmanId=movement.SalesmanId AND er.IsActive=1
            AND (er.ItemId=movement.ItemId OR er.CategoryId=im.CategoryId)
          ORDER BY CASE WHEN er.ItemId IS NOT NULL THEN 0 ELSE 1 END,er.RuleId) earningRule
        CROSS APPLY(SELECT CASE WHEN SIGN(movement.SalesValue)=SIGN(movement.SalesValue-movement.CostValue)
          THEN ROUND(movement.Incentive/NULLIF(movement.SalesValue-movement.CostValue,0)*100,4)
          ELSE COALESCE(earningRule.IncentivePercent,sm.IncentivePercent) END Rate) r
        WHERE movement.SourceType IN ('SALE','RETURN') AND movement.SalesValue<>0;
        UPDATE line SET Incentive=movement.Incentive
        FROM dbo.SalesmanDocumentLine line JOIN dbo.SalesmanStockMovement movement ON movement.MovementId=line.MovementId
        WHERE line.SourceType IN ('SALE','RETURN') AND line.Incentive<>movement.Incentive;
        EXEC sys.sp_addextendedproperty @name=N'IncentiveSalesValueBasis',@value=N'1',
          @level0type=N'SCHEMA',@level0name=N'dbo',@level1type=N'TABLE',@level1name=N'SalesmanStockMovement';
    END;
    COMMIT;
END;
GO
IF OBJECT_ID(N'dbo.TR_PriceSettings_SalesmanStock',N'TR') IS NULL
    EXEC(N'CREATE TRIGGER dbo.TR_PriceSettings_SalesmanStock ON dbo.PriceSettings AFTER UPDATE AS RETURN');
GO
ALTER TRIGGER dbo.TR_PriceSettings_SalesmanStock ON dbo.PriceSettings AFTER INSERT,UPDATE,DELETE
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @CompanyId int,@Resource nvarchar(255);
    DECLARE affected CURSOR LOCAL FAST_FORWARD FOR
       SELECT CompanyId FROM inserted UNION SELECT CompanyId FROM deleted;
    OPEN affected;
    FETCH NEXT FROM affected INTO @CompanyId;
    WHILE @@FETCH_STATUS=0
    BEGIN
        SET @Resource=CONCAT('SalesmanStock:',@CompanyId);
        IF EXISTS(SELECT 1 FROM dbo.SalesmanStockBalance WHERE CompanyId=@CompanyId AND SalesmanId>0 AND StockQty>0)
           AND APPLOCK_MODE('public',@Resource,'Transaction')<>'Exclusive'
        BEGIN
            EXEC dbo.POS_SalesmanLock @CompanyId;
            EXEC dbo.POS_SalesmanValidateStock @CompanyId;
        END;
        FETCH NEXT FROM affected INTO @CompanyId;
    END;
    CLOSE affected;
    DEALLOCATE affected;
END;
GO
IF OBJECT_ID(N'dbo.TR_SMaster_SalesmanStock',N'TR') IS NULL
    EXEC(N'CREATE TRIGGER dbo.TR_SMaster_SalesmanStock ON dbo.SMaster AFTER UPDATE AS RETURN');
GO
ALTER TRIGGER dbo.TR_SMaster_SalesmanStock ON dbo.SMaster AFTER INSERT,UPDATE,DELETE
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @CompanyId int,@Resource nvarchar(255);
    DECLARE affected CURSOR LOCAL FAST_FORWARD FOR
       SELECT CompanyId FROM inserted UNION SELECT CompanyId FROM deleted;
    OPEN affected;
    FETCH NEXT FROM affected INTO @CompanyId;
    WHILE @@FETCH_STATUS=0
    BEGIN
        SET @Resource=CONCAT('SalesmanStock:',@CompanyId);
        IF EXISTS(SELECT 1 FROM dbo.SalesmanStockBalance WHERE CompanyId=@CompanyId AND SalesmanId>0 AND StockQty>0)
           AND APPLOCK_MODE('public',@Resource,'Transaction')<>'Exclusive'
        BEGIN
            EXEC dbo.POS_SalesmanLock @CompanyId;
            EXEC dbo.POS_SalesmanValidateStock @CompanyId;
        END;
        FETCH NEXT FROM affected INTO @CompanyId;
    END;
    CLOSE affected;
    DEALLOCATE affected;
END;
GO
IF OBJECT_ID(N'dbo.TR_SDetails_SalesmanStock',N'TR') IS NULL
    EXEC(N'CREATE TRIGGER dbo.TR_SDetails_SalesmanStock ON dbo.SDetails AFTER UPDATE AS RETURN');
GO
ALTER TRIGGER dbo.TR_SDetails_SalesmanStock ON dbo.SDetails AFTER INSERT,UPDATE,DELETE
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @CompanyId int,@Resource nvarchar(255);
    DECLARE affected CURSOR LOCAL FAST_FORWARD FOR
       SELECT CompanyId FROM inserted UNION SELECT CompanyId FROM deleted;
    OPEN affected;
    FETCH NEXT FROM affected INTO @CompanyId;
    WHILE @@FETCH_STATUS=0
    BEGIN
        SET @Resource=CONCAT('SalesmanStock:',@CompanyId);
        IF EXISTS(SELECT 1 FROM dbo.SalesmanStockBalance WHERE CompanyId=@CompanyId AND SalesmanId>0 AND StockQty>0)
           AND APPLOCK_MODE('public',@Resource,'Transaction')<>'Exclusive'
        BEGIN
            EXEC dbo.POS_SalesmanLock @CompanyId;
            EXEC dbo.POS_SalesmanValidateStock @CompanyId;
        END;
        FETCH NEXT FROM affected INTO @CompanyId;
    END;
    CLOSE affected;
    DEALLOCATE affected;
END;
GO
IF OBJECT_ID(N'dbo.TR_SMasterHold_SalesmanStock',N'TR') IS NULL
    EXEC(N'CREATE TRIGGER dbo.TR_SMasterHold_SalesmanStock ON dbo.SMasterHold AFTER UPDATE AS RETURN');
GO
ALTER TRIGGER dbo.TR_SMasterHold_SalesmanStock ON dbo.SMasterHold AFTER INSERT,UPDATE,DELETE
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @CompanyId int,@Resource nvarchar(255);
    DECLARE affected CURSOR LOCAL FAST_FORWARD FOR
       SELECT CompanyId FROM inserted UNION SELECT CompanyId FROM deleted;
    OPEN affected;
    FETCH NEXT FROM affected INTO @CompanyId;
    WHILE @@FETCH_STATUS=0
    BEGIN
        SET @Resource=CONCAT('SalesmanStock:',@CompanyId);
        IF EXISTS(SELECT 1 FROM dbo.SalesmanStockBalance WHERE CompanyId=@CompanyId AND SalesmanId>0 AND StockQty>0)
           AND APPLOCK_MODE('public',@Resource,'Transaction')<>'Exclusive'
        BEGIN
            EXEC dbo.POS_SalesmanLock @CompanyId;
            EXEC dbo.POS_SalesmanValidateStock @CompanyId;
        END;
        FETCH NEXT FROM affected INTO @CompanyId;
    END;
    CLOSE affected;
    DEALLOCATE affected;
END;
GO
IF OBJECT_ID(N'dbo.TR_SDetailsHold_SalesmanStock',N'TR') IS NULL
    EXEC(N'CREATE TRIGGER dbo.TR_SDetailsHold_SalesmanStock ON dbo.SDetailsHold AFTER UPDATE AS RETURN');
GO
ALTER TRIGGER dbo.TR_SDetailsHold_SalesmanStock ON dbo.SDetailsHold AFTER INSERT,UPDATE,DELETE
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @CompanyId int,@Resource nvarchar(255);
    DECLARE affected CURSOR LOCAL FAST_FORWARD FOR
       SELECT CompanyId FROM inserted UNION SELECT CompanyId FROM deleted;
    OPEN affected;
    FETCH NEXT FROM affected INTO @CompanyId;
    WHILE @@FETCH_STATUS=0
    BEGIN
        SET @Resource=CONCAT('SalesmanStock:',@CompanyId);
        IF EXISTS(SELECT 1 FROM dbo.SalesmanStockBalance WHERE CompanyId=@CompanyId AND SalesmanId>0 AND StockQty>0)
           AND APPLOCK_MODE('public',@Resource,'Transaction')<>'Exclusive'
        BEGIN
            EXEC dbo.POS_SalesmanLock @CompanyId;
            EXEC dbo.POS_SalesmanValidateStock @CompanyId;
        END;
        FETCH NEXT FROM affected INTO @CompanyId;
    END;
    CLOSE affected;
    DEALLOCATE affected;
END;
GO
