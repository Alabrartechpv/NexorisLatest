/* =========================================================================
   BLACK ITEM FEATURE - DATABASE & STORED PROCEDURES DEPLOYMENT SCRIPT
   Run this entire script once on Dev DB and on every Client PC DB.
   Safe & idempotent: can be re-run without errors.

   Updated / Created Objects:
     Tables (column added):
       1. dbo.ItemMaster          (IsBlackItem BIT NOT NULL DEFAULT 0)
       2. dbo.SDetails            (IsBlackItem BIT NOT NULL DEFAULT 0)
     Stored Procedures (ALTER):
       1. dbo._POS_ItemMaster
       2. dbo._POS_SDetails_Win
       3. dbo._POS_GetBill
       4. dbo._POS_GetGSTSummary
       5. dbo._POS_Sales_Master_for_Report
       6. dbo._POS_Sales_Details_for_Report
       7. dbo._POS_SALES_REPORT
       8. dbo.POS_ItemwiseSalesSummaryReport
       9. dbo.POS_CustomerwiseSalesSummaryReport
      10. dbo.POS_SalesmanwiseSalesSummaryReport
     Stored Procedures (CREATE/ALTER):
      11. dbo.POS_BlackItemSalesReport
   (Plus dbo.POS_DatewiseSalesReport is already auto-updated by app.)
   ========================================================================= */

-- 0. Ensure Columns Exist
IF OBJECT_ID(N'dbo.ItemMaster', 'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.ItemMaster') AND name = 'IsBlackItem')
BEGIN
    ALTER TABLE dbo.ItemMaster ADD IsBlackItem BIT NOT NULL DEFAULT 0;
END
GO

IF OBJECT_ID(N'dbo.SDetails', 'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.SDetails') AND name = 'IsBlackItem')
BEGIN
    ALTER TABLE dbo.SDetails ADD IsBlackItem BIT NOT NULL DEFAULT 0;
END
GO

IF OBJECT_ID(N'dbo.SDetails', 'U') IS NOT NULL
   AND EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.SDetails') AND name = 'IsBlackItem')
BEGIN
    UPDATE sd
    SET sd.IsBlackItem = ISNULL(im.IsBlackItem, 0)
    FROM dbo.SDetails sd
    INNER JOIN dbo.ItemMaster im ON im.ItemId = sd.ItemId
    WHERE ISNULL(sd.IsBlackItem, 0) <> ISNULL(im.IsBlackItem, 0);
END
GO

/* =========================================================================
   1. dbo._POS_ItemMaster
   ========================================================================= */
ALTER PROC [dbo].[_POS_ItemMaster]
(
    @CompanyId int,
    @BranchId int,
    @FinYearId int,
    @ItemId int = null,
    @ItemNo varchar(50) = null,
    @Description varchar(50) = null,
    @Barcode varchar(50) = null,
    @AliasBarcode varchar(100) = null,
    @ItemTypeId int = null,
    @VendorId int = null,
    @BrandId int = null,
    @GroupId int = null,
    @CategoryId int = null,
    @BaseUnitId int = null,
    @ForCustomerType varchar(50) = null,
    @NameInLocalLanguage varchar(50) = null,
    @HSNCode varchar(50) = null,
    @Order_Cycle_Days int = 7,
    @Box_Quantity int = 1,
    @Is_Perishable bit = 0,
    @IsBlackItem bit = 0,
    @NavigationType varchar(20) = null,
    @CurrentItemNo int = null,
    @_Operation varchar(50) = null
)
AS
BEGIN
    SET NOCOUNT ON;

    IF(@_Operation = 'CREATE')
    BEGIN
        IF EXISTS (SELECT 1 FROM ItemMaster WHERE [Description] = @Description)
        BEGIN
            SELECT 'Already Exist'
        END
        ELSE
        BEGIN
            SET @ItemId = (SELECT ISNULL(MAX(ItemId) + 1, 1) FROM ItemMaster)

            INSERT INTO ItemMaster
            (
                CompanyId, BranchId, FinYearId, ItemId, ItemNo, [Description], BarCode,
                ItemTypeId, VendorId, BrandId, GroupId, CategoryId, BaseUnitId,
                ForCustomerType, NameInLocalLanguage, HSNCode, Active,
                Order_Cycle_Days, Box_Quantity, Is_Perishable, IsBlackItem
            )
            VALUES
            (
                @CompanyId, @BranchId, @FinYearId, @ItemId, CAST(@ItemId AS varchar(50)),
                @Description, @BarCode, @ItemTypeId,
                @VendorId, @BrandId, @GroupId, @CategoryId, @BaseUnitId,
                @ForCustomerType, @NameInLocalLanguage, @HSNCode, 0,
                @Order_Cycle_Days, @Box_Quantity, @Is_Perishable, ISNULL(@IsBlackItem, 0)
            )

            SELECT @ItemId AS ItemId
        END
    END
    ELSE IF(@_Operation = 'GETNEXTITEMNO')
    BEGIN
        SELECT ISNULL(MAX(ItemId) + 1, 1) AS ItemNo
        FROM ItemMaster
    END
    ELSE IF(@_Operation = 'NAVIGATE')
    BEGIN
        IF(@NavigationType = 'FIRST')
        BEGIN
            SELECT TOP 1 ItemId
            FROM ItemMaster
            WHERE Active = 0
            ORDER BY TRY_CONVERT(int, ItemNo), ItemId
        END
        ELSE IF(@NavigationType = 'LAST')
        BEGIN
            SELECT TOP 1 ItemId
            FROM ItemMaster
            WHERE Active = 0
            ORDER BY TRY_CONVERT(int, ItemNo) DESC, ItemId DESC
        END
        ELSE IF(@NavigationType = 'NEXT')
        BEGIN
            SELECT TOP 1 ItemId
            FROM ItemMaster
            WHERE Active = 0
              AND TRY_CONVERT(int, ItemNo) > ISNULL(@CurrentItemNo, 0)
            ORDER BY TRY_CONVERT(int, ItemNo), ItemId
        END
        ELSE IF(@NavigationType = 'PREVIOUS')
        BEGIN
            SELECT TOP 1 ItemId
            FROM ItemMaster
            WHERE Active = 0
              AND TRY_CONVERT(int, ItemNo) < ISNULL(@CurrentItemNo, 0)
            ORDER BY TRY_CONVERT(int, ItemNo) DESC, ItemId DESC
        END
    END
    ELSE IF(@_Operation = 'GETALL')
    BEGIN
        SELECT CompanyId, BranchId, FinYearId, ItemId,
               TRY_CONVERT(int, ItemNo) AS ItemNo,
               [Description], Barcode, ItemTypeId, VendorId, BrandId, GroupId,
               CategoryId, BaseUnitId, ForCustomerType, NameInLocalLanguage,
               HSNCode, Order_Cycle_Days, Box_Quantity, Is_Perishable,
               ISNULL(IsBlackItem, 0) AS IsBlackItem
        FROM ItemMaster
        WHERE Active = 0
        ORDER BY TRY_CONVERT(int, ItemNo), ItemId
    END
    ELSE IF(@_Operation = 'GETBYID')
    BEGIN
        SELECT Description, NameInLocalLanguage, ItemTypeId, ForCustomerType,
               BaseUnitId, IM.GroupId, CategoryId, BrandId, ItemId,
               ISNULL(IM.IsBlackItem, 0) AS IsBlackItem
        FROM ItemMaster AS IM
        WHERE ItemId = @ItemId
    END
    ELSE IF(@_Operation = 'GETITEM')
    BEGIN
        SELECT IM.ItemId, ItemNo, [Description], NameInLocalLanguage, ItemTypeId,
               IMT.ItemType, BR.BrandName, UM.UnitName, PS.PriceLevel,
               GP.GroupName, CG.CategoryName, ForCustomerType, BaseUnitId,
               IM.GroupId, CategoryId, BrandId,
               ISNULL(SalH.HoldQty, 0) AS HoldQty,
               IM.Barcode, IM.HSNCode, IM.Order_Cycle_Days, IM.Box_Quantity,
               IM.Is_Perishable, ISNULL(IM.IsBlackItem, 0) AS IsBlackItem
        FROM ItemMaster AS IM
        LEFT JOIN Brands AS BR ON IM.BrandId = BR.Id
        LEFT JOIN ItemTypes AS IMT ON IM.ItemTypeId = IMT.Id
        LEFT JOIN UnitMaster AS UM ON IM.BaseUnitId = UM.UnitID
        LEFT JOIN [Group] AS GP ON IM.GroupId = GP.Id
        LEFT JOIN Category AS CG ON IM.CategoryId = CG.Id
        LEFT JOIN PriceLevels AS PS ON IM.ForCustomerType = PS.PriceLevel
        LEFT JOIN
        (
            SELECT Sd.ItemId, SUM(Sd.qty) AS HoldQty
            FROM SMaster AS Sm
            INNER JOIN SDetails AS Sd ON Sm.BillNo = Sd.BillNo AND Sm.BranchId = Sd.BranchId AND Sm.CompanyId = Sd.CompanyId AND Sm.FinYearId = Sd.FinYearId
            WHERE Sm.Status = 'Hold' AND Sd.ItemId = @ItemId AND Sm.BranchId = @BranchId AND Sm.CompanyId = @CompanyId AND Sm.FinYearId = @FinYearId
            GROUP BY Sd.ItemId
        ) AS SalH ON SalH.ItemId = IM.ItemId
        WHERE IM.ItemId = @ItemId

        SELECT CompanyId, BranchId, BranchName, FinYearId, ItemId, UnitId, Unit,
               Packing, Cost, MarginPer, MarginAmt, RetailPrice, WholeSalePrice,
               CreditPrice, CardPrice, MRP, StaffPrice, MinPrice,
               Stock, OrderedStock, StockValue, ReOrder, BarCode, AliasBarcode,
               OpnStk, TaxType, TaxPer, TaxAmt, Photo,
               MDWalkinPrice, MDRetailPrice, MDCreditPrice, MDMrpPrice,
               MDCardPrice, MDStaffPrice, MDMinPrice
        FROM PriceSettings
        WHERE ItemId = @ItemId
        ORDER BY Packing ASC

        SELECT Pm.LedgerID, Pm.VendorName, Pd.Cost, Pd.Unit,
               Pm.InvoiceDate, Pm.PurchaseNo, Pm.InvoiceNo
        FROM PMaster AS Pm
        LEFT JOIN PDetails AS Pd ON Pm.PurchaseNo = Pd.PurchaseNo
        WHERE Pd.ItemID = @ItemId

        SELECT Id, ItemId, Barcode
        FROM ItemAlternativeBarcode
        WHERE ItemId = @ItemId
    END
    ELSE IF(@_Operation = 'UPDATE')
    BEGIN
        IF EXISTS (SELECT 1 FROM ItemMaster WHERE [Description] = @Description AND ItemId <> @ItemId)
        BEGIN
            SELECT 'NAME EXISTS1'
        END
        ELSE
        BEGIN
            IF EXISTS(SELECT 1 FROM ItemMaster WHERE [Description] = @Description AND Active = 0 AND ItemId <> @ItemId)
            BEGIN
                SELECT 'NAME EXISTS2'
            END
            ELSE IF EXISTS(SELECT 1 FROM ItemMaster WHERE Active = 1 AND ItemId = @ItemId)
            BEGIN
                SELECT 'CANNOT UPDATE DELETED ITEM.'
            END
            ELSE
            BEGIN
                UPDATE ItemMaster SET
                    [Description] = @Description,
                    BarCode = @BarCode,
                    ItemTypeId = @ItemTypeId,
                    VendorId = @VendorId,
                    BrandId = @BrandId,
                    GroupId = @GroupId,
                    CategoryId = @CategoryId,
                    BaseUnitId = @BaseUnitId,
                    ForCustomerType = @ForCustomerType,
                    NameInLocalLanguage = @NameInLocalLanguage,
                    HSNCode = @HSNCode,
                    Order_Cycle_Days = @Order_Cycle_Days,
                    Box_Quantity = @Box_Quantity,
                    Is_Perishable = @Is_Perishable,
                    IsBlackItem = ISNULL(@IsBlackItem, 0)
                WHERE ItemId = @ItemId

                SELECT 'SUCCESS'
            END
        END
    END
    ELSE IF(@_Operation = 'CHECKBARCODE')
    BEGIN
        SELECT ItemId FROM ItemMaster WHERE Barcode = @Barcode
        UNION
        SELECT ItemId FROM PriceSettings WHERE BarCode = @Barcode
        UNION
        SELECT ItemId FROM PriceSettings WHERE AliasBarcode = @Barcode AND AliasBarcode IS NOT NULL AND AliasBarcode != ''
        UNION
        SELECT ItemId FROM ItemAlternativeBarcode WHERE Barcode = @Barcode
    END
    ELSE IF(@_Operation = 'GETITEMUOMS')
    BEGIN
        SELECT DISTINCT
            PS.UnitId AS UnitID,
            PS.Unit AS UnitName,
            PS.Packing AS Packing
        FROM PriceSettings PS
        WHERE PS.ItemId = @ItemId
          AND PS.UnitId IS NOT NULL
          AND PS.CompanyId = @CompanyId
          AND PS.BranchId = @BranchId
        ORDER BY PS.Packing
    END
    ELSE IF(@_Operation = 'HoldItem')
    BEGIN
        SELECT Sm.BillNo, Sm.LedgerID, Sm.CustomerName, Sd.Qty AS HoldQty, Sd.Unit
        FROM SMaster AS Sm
        INNER JOIN SDetails AS Sd ON Sm.BillNo = Sd.BillNo AND Sm.BranchId = Sd.BranchId AND Sm.CompanyId = Sd.CompanyId AND Sm.FinYearId = Sd.FinYearId
        WHERE Sm.Status = 'Hold' AND Sd.ItemId = @ItemId AND Sm.BranchId = @BranchId AND Sm.CompanyId = @CompanyId AND Sm.FinYearId = @FinYearId
    END
END
GO

/* =========================================================================
   2. dbo._POS_SDetails_Win
   ========================================================================= */
ALTER PROC [dbo].[_POS_SDetails_Win]
(
    @CompanyId int = NULL,
    @FinYearId int = NULL, 
    @CounterId int = NULL,
    @BranchID int = NULL,
    @BillNo int = NULL, 
    @BillDate datetime = NULL,
    @SlNO int = NULL,
    @ItemId int = NULL,
    @ItemName varchar(100) = NULL,
    @UnitId int = NULL,
    @Unit varchar(50) = NULL,
    @Expiry datetime = NULL, 
    @Qty float = NULL,
    @Packing float = Null,
    @UnitPrice float = NULL,
    @Amount float = NULL,
    @DiscountPer float = NULL,
    @DiscountAmount float = NULL,
    @MarginPer float = NULL,
    @MarginAmt float = NULL,
    @TaxPer float = NULL,
    @TaxAmt float = NULL,
    @TaxType varchar(50) = NULL,
    @BaseAmount float = NULL,
    @TotalAmount float = NULL,
    @Cost float = NULL, 
    @BaseUnit varchar(50) = NULL,
    @MRP float = NULL, 
    @Barcode varchar(50) = Null,
    @IsBlackItem bit = NULL,
    @_Operation varchar(50) = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    IF(@_Operation = 'CREATE') 
    BEGIN
        DECLARE @BatchNo_Internal varchar(50) = NULL; 
        DECLARE @CessPer_Internal float = 0;
        DECLARE @CessAmt_Internal float = 0;
        DECLARE @KFCessPer_Internal float = 0;
        DECLARE @KFCessAmt_Internal float = 0;
        DECLARE @CancelFlag_Internal bit = 0;
        DECLARE @OldQty_Internal float = NULL;
        DECLARE @BatchId_Internal int = NULL;

        IF @TaxPer IS NULL SET @TaxPer = 0;
        IF @TaxAmt IS NULL SET @TaxAmt = 0;
        IF @TaxType IS NULL SET @TaxType = 'incl';

        IF @IsBlackItem IS NULL
        BEGIN
            SET @IsBlackItem = ISNULL((SELECT TOP 1 IsBlackItem FROM ItemMaster WHERE ItemId = @ItemId), 0);
        END

        IF @ItemName IS NULL OR LTRIM(RTRIM(@ItemName)) = ''
        BEGIN
            SET @ItemName = (SELECT TOP 1 Description FROM ItemMaster 
                           WHERE ItemId = @ItemId AND CompanyId = @CompanyId);
        END

        IF @MRP IS NULL 
        BEGIN
            SET @MRP = (SELECT TOP 1 MRP FROM PriceSettings 
                       WHERE ItemId = @ItemID AND UnitID = @UnitId 
                       AND BranchId = @BranchID AND CompanyId = @CompanyId);
        END

        IF @Cost IS NULL 
        BEGIN
            SET @Cost = (SELECT TOP 1 Cost FROM PriceSettings 
                        WHERE ItemId = @ItemID AND UnitID = @UnitId 
                        AND BranchId = @BranchID AND CompanyId = @CompanyId);
        END

        IF @Packing IS NULL SET @Packing = 1;
        IF @BaseUnit IS NULL SET @BaseUnit = '';
        IF @MarginPer IS NULL SET @MarginPer = 0;
        IF @DiscountPer IS NULL SET @DiscountPer = 0;
        IF @DiscountAmount IS NULL SET @DiscountAmount = 0;
        IF @Expiry IS NULL SET @Expiry = GETDATE(); 

        IF @Amount IS NOT NULL AND @MarginPer IS NOT NULL
        BEGIN
            SET @MarginAmt = (@Amount * @MarginPer) / 100.0;
        END
        ELSE
        BEGIN
            SET @MarginAmt = 0;
        END

        INSERT INTO SDetails
        (
            CompanyId, BranchId, FinYearId, CounterId, BillNo, BillDate, SlNo,
            ItemId, ItemName, UnitId, Unit, BatchNo, Expiry, Qty, Packing,
            UnitPrice, Amount, DiscountPer, DiscountAmount, MarginPer, MarginAmt,
            TaxPer, TaxAmt, CessPer, CessAmt, KFCessPer, KFCessAmt, TotalAmount,
            CancelFlag, OldQty, BatchId, TaxType, Cost, BaseUnit, MRP, Barcode, BaseAmount, IsBlackItem
        )
        VALUES
        (
            @CompanyId, @BranchID, @FinYearId, @CounterId, @BillNo, @BillDate, @SlNO,
            @ItemId, @ItemName, @UnitId, @Unit, @BatchNo_Internal, @Expiry, @Qty, @Packing,
            @UnitPrice, @Amount, @DiscountPer, @DiscountAmount, @MarginPer, @MarginAmt,
            @TaxPer, @TaxAmt, @CessPer_Internal, @CessAmt_Internal, @KFCessPer_Internal, 
            @KFCessAmt_Internal, @TotalAmount, @CancelFlag_Internal, @OldQty_Internal, 
            @BatchId_Internal, @TaxType, @Cost, @BaseUnit, @MRP, @Barcode, @BaseAmount, ISNULL(@IsBlackItem, 0)
        );

        SELECT 'SUCCESS' AS Result;
    END

    ELSE IF(@_Operation = 'GETBYBILLNO')
    BEGIN
        SELECT SlNo, ItemId, ItemName, UnitId, Unit, Qty, Packing, UnitPrice, Amount,
               DiscountPer, DiscountAmount, MarginPer, MarginAmt, TaxPer, TaxAmt, TaxType,
               TotalAmount, Cost, BaseUnit, MRP, Barcode, BaseAmount,
               ISNULL(IsBlackItem, 0) AS IsBlackItem
        FROM SDetails
        WHERE BillNo = @BillNo
          AND BranchID = @BranchID
          AND CompanyId = @CompanyId
          AND FinYearId = @FinYearId
        ORDER BY SlNo;
    END

    ELSE IF(@_Operation = 'GETBYITEMID')
    BEGIN
        SELECT SlNo, ItemId, ItemName, UnitId, Unit, Qty, Packing, UnitPrice, Amount,
               DiscountPer, DiscountAmount, MarginPer, MarginAmt, TaxPer, TaxAmt, TaxType,
               TotalAmount, Cost, BaseUnit, MRP, Barcode, BaseAmount,
               ISNULL(IsBlackItem, 0) AS IsBlackItem
        FROM SDetails
        WHERE ItemId = @ItemId
          AND BranchID = @BranchID
          AND CompanyId = @CompanyId
          AND FinYearId = @FinYearId
        ORDER BY SlNo;
    END

    ELSE IF(@_Operation = 'DELETE_BY_BILLNO')
    BEGIN
        DECLARE @ItemsToRestore TABLE (
            ItemId INT,
            UnitId INT,
            Qty FLOAT,
            Packing FLOAT
        );

        INSERT INTO @ItemsToRestore (ItemId, UnitId, Qty, Packing)
        SELECT ItemId, UnitId, Qty, ISNULL(Packing, 1)
        FROM SDetails
        WHERE BillNo = @BillNo
          AND BranchID = @BranchID
          AND CompanyId = @CompanyId
          AND FinYearId = @FinYearId;

        UPDATE PS
        SET PS.Stock      = ROUND(PS.Stock + (IR.Qty * IR.Packing), 3),
            PS.StockValue = ROUND(PS.Cost  * (PS.Stock + (IR.Qty * IR.Packing)), 5)
        FROM PriceSettings PS
        INNER JOIN @ItemsToRestore IR ON PS.ItemId = IR.ItemId
        WHERE PS.BranchId  = @BranchID
          AND PS.Costing    = 'AVERAGE'
          AND PS.IsBaseUnit = 'Y';

        DELETE FROM SDetails
        WHERE BillNo    = @BillNo
          AND BranchID  = @BranchID
          AND CompanyId = @CompanyId
          AND FinYearId = @FinYearId;

        SELECT 'SUCCESS' AS Result, 
               CAST(@@ROWCOUNT AS varchar(10)) + ' details deleted.' AS Message;
    END

    ELSE IF(@_Operation = 'DELETE_HOLD')
    BEGIN
        DELETE FROM SDetails
        WHERE BillNo    = @BillNo
          AND BranchID  = @BranchID
          AND CompanyId = @CompanyId
          AND FinYearId = @FinYearId;

        SELECT 'SUCCESS' AS Result, 
               CAST(@@ROWCOUNT AS varchar(10)) + ' details deleted.' AS Message;
    END

    ELSE IF(@_Operation = 'SOLDITEMHISTORY')
    BEGIN
        SELECT 
            sm.BillNo, sm.BillDate, sm.CustomerName, sm.PaymodeName,
            sm.TaxAmt, sm.SubTotal, sm.NetAmount, sm.ReceivedAmount,
            sd.ItemId, sd.ItemName,
            ISNULL(sd.Barcode, '')    AS Barcode,
            ISNULL(sd.Unit, 'PCS')   AS Unit,
            sd.UnitId, sd.Qty, sd.UnitPrice,
            ISNULL(sd.TaxPer, 0)     AS TaxPer,
            ISNULL(sd.TaxAmt, 0)     AS TaxAmt,
            ISNULL(sd.TaxType,'incl')AS TaxType,
            ISNULL(sd.Cost, 0)       AS Cost,
            ISNULL(sd.MRP, 0)        AS MRP,
            ISNULL(sd.MarginPer, 0)  AS MarginPer,
            ISNULL(sd.DiscountPer, 0)AS DiscountPer,
            ISNULL(sd.Packing, 1)    AS Packing,
            ISNULL(sd.IsBlackItem, 0) AS IsBlackItem
        FROM SMaster AS Sm
        INNER JOIN SDetails AS Sd 
            ON Sm.BillNo    = Sd.BillNo 
           AND Sm.CompanyId = Sd.CompanyId 
           AND Sm.BranchId  = Sd.BranchId
        WHERE sd.ItemId = @ItemId
        ORDER BY sm.BillDate DESC, sm.BillNo DESC;
    END

    ELSE
    BEGIN
        SELECT 'UNKNOWN_OPERATION' AS Result, 
               'Operation not supported by _POS_SDetails_Win' AS Message;
    END
END
GO

/* =========================================================================
   3. dbo._POS_GetBill
   ========================================================================= */
ALTER PROC [dbo].[_POS_GetBill]
(
    @BillNo bigint = null,
    @BranchId int = null,
    @_Operations varchar(50) = null
)
AS
BEGIN
    IF(@_Operations = 'GETBILL')
    BEGIN
        SELECT SD.BillNo,
               SD.BillDate,
               SM.CustomerName,
               SD.SlNo,
               SD.ItemName,
               SD.Unit,
               SD.Qty,
               SD.UnitPrice,
               SD.Amount,
               SM.DiscountAmt,
               SD.TaxAmt,
               SD.TaxPer,
               SD.Barcode,
               SM.TenderedAmount,       
               SM.Balance,              
               U.UserName AS CashierName,
               SM.SubTotal,
               SM.RoundAmount,
               SM.NetAmount,
               SD.TotalAmount,
               C.CompanyName,
               C.Address1,
               C.Address2,
               C.Address3,
               C.Address4,
               C.Phone,
               C.Email,
               SM.CounterId,
               ISNULL(CM.CounterName, 'N/A') AS CounterName,
               ISNULL(SD.IsBlackItem, ISNULL(IM.IsBlackItem, 0)) AS IsBlackItem
        FROM SDetails AS SD
        INNER JOIN SMaster AS SM ON SM.BillNo = SD.BillNo 
                                AND SM.BranchId = SD.BranchId 
                                AND SM.CompanyId = SD.CompanyId 
                                AND SM.FinYearId = SD.FinYearId
        LEFT JOIN ItemMaster IM ON SD.ItemId = IM.ItemId
        LEFT JOIN Users U ON SM.UserId = U.UserId
        LEFT JOIN branches B ON SM.BranchId = B.Id
        LEFT JOIN CompanyInfo C ON B.CompanyId = C.CompanyID
        LEFT JOIN CounterMaster CM ON SM.CounterId = CM.CounterID
        WHERE SD.BillNo = @BillNo 
          AND SD.BranchId = @BranchId
          AND SM.CancelFlag = 0
    END
END
GO

/* =========================================================================
   4. dbo._POS_GetGSTSummary
   ========================================================================= */
ALTER PROCEDURE [dbo].[_POS_GetGSTSummary] 
	@BillNo bigint = null,
	@BranchId int = null,
	@ExcludeBlack bit = 0
AS
BEGIN
	SET NOCOUNT ON;

    SELECT 
        @BillNo AS BillNo,
        CASE 
            WHEN SD.TaxPer > 0 THEN CAST(SD.TaxPer AS VARCHAR(10)) + '%'
            ELSE '0%'
        END AS TaxPercentage,
        SUM(SD.Qty * SD.UnitPrice) AS BaseAmount,
        SUM(SD.TaxAmt) AS TotalTaxAmount,
        SUM(SD.TaxAmt) / 2 AS CGSTAmount,
        SUM(SD.TaxAmt) / 2 AS SGSTAmount,
        SUM(SD.Amount) AS TotalWithGST,
        SD.TaxPer
    FROM SDetails AS SD
    INNER JOIN SMaster AS SM ON SM.BillNo = SD.BillNo 
                            AND SM.BranchId = SD.BranchId 
                            AND SM.CompanyId = SD.CompanyId 
                            AND SM.FinYearId = SD.FinYearId
    LEFT JOIN ItemMaster AS IM ON SD.ItemId = IM.ItemId
    WHERE SD.BillNo = @BillNo 
        AND SD.BranchId = @BranchId
        AND SM.CancelFlag = 0
        AND SM.BranchId = @BranchId
        AND (@ExcludeBlack = 0 OR ISNULL(SD.IsBlackItem, ISNULL(IM.IsBlackItem, 0)) = 0)
    GROUP BY SD.TaxPer
    ORDER BY SD.TaxPer
END
GO

/* =========================================================================
   5. dbo._POS_Sales_Master_for_Report
   ========================================================================= */
ALTER PROCEDURE [dbo].[_POS_Sales_Master_for_Report]
(
    @FromDate DATETIME,
    @ToDate DATETIME,
    @BranchId INT = 0,
    @IncludeBlack BIT = 0
)
AS
SET NOCOUNT ON
BEGIN
    IF CONVERT(TIME, @ToDate) = '00:00:00'
    BEGIN
        SET @ToDate = DATEADD(MILLISECOND, -3, DATEADD(DAY, 1, CAST(CAST(@ToDate AS DATE) AS DATETIME)))
    END

    SELECT 
        sm.BillNo,
        sm.BillDate,
        sm.customername,
        sm.paymodename,
        ISNULL(
            STUFF((
                SELECT DISTINCT ', ' + pm.PayModeName
                FROM SPaymentDetails spd
                INNER JOIN PayMode pm ON spd.PayModeId = pm.PayModeID
                WHERE spd.BillNo = sm.BillNo
                FOR XML PATH(''), TYPE
            ).value('.', 'NVARCHAR(MAX)'), 1, 2, ''),
            ''
        ) AS CashMode,
        SUM(ISNULL(sd.TaxAmt, 0)) AS TaxAmt,
        SUM(ISNULL(sd.Amount, 0)) AS SubTotal,
        SUM(ISNULL(sd.TotalAmount, 0)) AS NetAmount,
        SUM(ISNULL(sd.MarginAmt, 0)) AS Profit
    FROM SMaster sm
    INNER JOIN SDetails sd
        ON sm.BillNo = sd.BillNo
       AND sm.BranchId = sd.BranchId
       AND sm.CompanyId = sd.CompanyId
       AND sm.FinYearId = sd.FinYearId
    LEFT JOIN ItemMaster im ON sd.ItemId = im.ItemId
    WHERE sm.BillDate BETWEEN @FromDate AND @ToDate
        AND (@BranchId <= 0 OR sm.BranchId = @BranchId)
        AND ISNULL(sm.CancelFlag, 0) = 0
        AND ISNULL(sm.Status, '') NOT IN ('Hold', 'HOLD')
        AND (@IncludeBlack = 1 OR ISNULL(sd.IsBlackItem, ISNULL(im.IsBlackItem, 0)) = 0)
    GROUP BY sm.BillNo, sm.BillDate, sm.customername, sm.paymodename
    HAVING COUNT(sd.ItemId) > 0
    ORDER BY sm.BillDate DESC, sm.BillNo DESC
END
GO

/* =========================================================================
   6. dbo._POS_Sales_Details_for_Report
   ========================================================================= */
ALTER proc [dbo].[_POS_Sales_Details_for_Report]
(
    @FromDate DATETIME,
    @ToDate DATETIME,
    @BillNo INT,
    @IncludeBlack BIT = 0
)
AS
SET NOCOUNT ON
BEGIN
    -- First result set: Master data (recalculated from normal items unless @IncludeBlack = 1)
    SELECT 
        sm.BillNo,
        sm.BillDate,
        sm.customername,
        sm.paymodename,
        SUM(ISNULL(sd.TaxAmt, 0)) AS TaxAmt,
        SUM(ISNULL(sd.Amount, 0)) AS SubTotal,
        SUM(ISNULL(sd.TotalAmount, 0)) AS NetAmount,
        SUM(ISNULL(sd.MarginAmt, 0)) AS Profit
    FROM SMaster sm
    INNER JOIN SDetails sd
        ON sm.BillNo = sd.BillNo
       AND sm.BranchId = sd.BranchId
       AND sm.CompanyId = sd.CompanyId
       AND sm.FinYearId = sd.FinYearId
    LEFT JOIN ItemMaster im ON sd.ItemId = im.ItemId
    WHERE sm.BillNo = @BillNo
      AND CAST(sm.BillDate AS date) BETWEEN CAST(@FromDate AS date) AND CAST(@ToDate AS date)
      AND (@IncludeBlack = 1 OR ISNULL(sd.IsBlackItem, ISNULL(im.IsBlackItem, 0)) = 0)
    GROUP BY sm.BillNo, sm.BillDate, sm.customername, sm.paymodename
    HAVING COUNT(sd.ItemId) > 0
    
    -- Second result set: Detail rows (normal items only unless @IncludeBlack = 1)
    SELECT 
        sd.slno,
        sd.ItemName,
        sd.barcode,
        sd.Unit,
        sd.Packing,
        sd.qty,
        sd.UnitPrice,
        sd.amount,
        sd.MarginPer,
        sd.MarginAmt,
        sd.TaxPer,
        sd.TaxAmt,
        sd.TotalAmount
    FROM SDetails sd
    LEFT JOIN ItemMaster im ON sd.ItemId = im.ItemId
    WHERE sd.BillNo = @BillNo
      AND CAST(sd.BillDate AS date) BETWEEN CAST(@FromDate AS date) AND CAST(@ToDate AS date)
      AND (@IncludeBlack = 1 OR ISNULL(sd.IsBlackItem, ISNULL(im.IsBlackItem, 0)) = 0)
    ORDER BY sd.slno
END
GO

/* =========================================================================
   7. dbo._POS_SALES_REPORT
   ========================================================================= */
ALTER PROC [dbo].[_POS_SALES_REPORT]
(
    @BranchId int = null,
    @FromDate datetime = null,
    @ToDate datetime = null,
    @CompanyId int = null,
    @FinYearId int = null,
    @_Operation varchar(50) = null
)
AS
BEGIN
    IF CONVERT(TIME, @ToDate) = '00:00:00'
    BEGIN
        SET @ToDate = DATEADD(MILLISECOND, -3, DATEADD(DAY, 1, CAST(CAST(@ToDate AS DATE) AS DATETIME)))
    END

    IF(@_Operation = 'DAILYSALES')
    BEGIN
        SELECT
            sm.BillNo,
            sm.BillDate,
            sm.CustomerName,
            sm.PaymodeName,
            SUM(ISNULL(sd.Amount, 0)) AS SubTotal,
            SUM(ISNULL(sd.TotalAmount, 0)) AS NetAmount,
            CASE WHEN sm.ReceivedAmount > SUM(ISNULL(sd.TotalAmount, 0))
                 THEN SUM(ISNULL(sd.TotalAmount, 0))
                 ELSE sm.ReceivedAmount END AS ReceivedAmount,
            sm.[Status]
        FROM SMaster sm WITH (NOLOCK)
        INNER JOIN SDetails sd WITH (NOLOCK)
            ON sm.BillNo = sd.BillNo
           AND sm.BranchId = sd.BranchId
           AND sm.CompanyId = sd.CompanyId
           AND sm.FinYearId = sd.FinYearId
        LEFT JOIN ItemMaster im WITH (NOLOCK) ON sd.ItemId = im.ItemId
        WHERE sm.BillDate BETWEEN @FromDate AND @ToDate
          AND (@BranchId IS NULL OR @BranchId = 0 OR sm.BranchId = @BranchId)
          AND ISNULL(sm.CancelFlag, 0) = 0
          AND ISNULL(sm.Status, '') NOT IN ('Hold', 'HOLD')
          AND ISNULL(sd.IsBlackItem, ISNULL(im.IsBlackItem, 0)) = 0
        GROUP BY sm.BillNo, sm.BillDate, sm.CustomerName, sm.PaymodeName, sm.ReceivedAmount, sm.[Status]
        HAVING COUNT(sd.ItemId) > 0
    END
    
    ELSE IF(@_Operation = 'PAYMENT_SUMMARY')
    BEGIN
        DECLARE @PayStart DATETIME = CAST(CAST(@FromDate AS DATE) AS DATETIME);
        DECLARE @PayEnd   DATETIME = DATEADD(DAY, 1, CAST(CAST(@ToDate AS DATE) AS DATETIME));

        ;WITH BillNormalTotals AS (
            SELECT
                sd.BillNo,
                sd.CompanyId,
                sd.BranchId,
                sd.FinYearId,
                SUM(CASE WHEN ISNULL(sd.IsBlackItem, ISNULL(im.IsBlackItem, 0)) = 0 THEN ISNULL(sd.TotalAmount, 0) ELSE 0 END) AS NormalTotal,
                SUM(ISNULL(sd.TotalAmount, 0)) AS AllTotal
            FROM SMaster sm WITH (NOLOCK)
            INNER JOIN SDetails sd WITH (NOLOCK)
                ON sm.BillNo = sd.BillNo
               AND sm.CompanyId = sd.CompanyId
               AND sm.BranchId = sd.BranchId
               AND sm.FinYearId = sd.FinYearId
            LEFT JOIN ItemMaster im WITH (NOLOCK) ON sd.ItemId = im.ItemId
            WHERE sm.CompanyId = @CompanyId
              AND sm.FinYearId = @FinYearId
              AND (@BranchId IS NULL OR @BranchId = 0 OR sm.BranchId = @BranchId)
              AND sm.BillDate >= @PayStart
              AND sm.BillDate < @PayEnd
              AND ISNULL(sm.CancelFlag, 0) = 0
              AND ISNULL(sm.Status, '') NOT IN ('Hold', 'HOLD')
            GROUP BY sd.BillNo, sd.CompanyId, sd.BranchId, sd.FinYearId
        )
        SELECT 
            pm.PayModeName,
            SUM(
                CASE
                    WHEN bn.NormalTotal <= 0 THEN 0
                    WHEN bn.AllTotal > 0 AND bn.NormalTotal < bn.AllTotal
                        THEN ROUND(sp.Amount * (bn.NormalTotal / bn.AllTotal), 2)
                    ELSE sp.Amount
                END
            ) AS TotalAmount,
            COUNT(sp.SPaymentId) AS TransactionCount
        FROM SPaymentDetails sp WITH (NOLOCK)
        INNER JOIN PayMode pm WITH (NOLOCK) ON sp.PaymodeId = pm.PayModeID
        INNER JOIN BillNormalTotals bn
            ON bn.BillNo = sp.BillNo
           AND bn.CompanyId = sp.CompanyId
           AND bn.BranchId = sp.BranchId
           AND bn.FinYearId = sp.FinYearId
        WHERE bn.NormalTotal > 0
        GROUP BY pm.PayModeName
        ORDER BY TotalAmount DESC
    END
END
GO

/* =========================================================================
   8. dbo.POS_ItemwiseSalesSummaryReport
   ========================================================================= */
ALTER PROCEDURE [dbo].[POS_ItemwiseSalesSummaryReport]
    @CompanyId          INT,
    @BranchId           INT,
    @FinYearId          INT,
    @FromDate           DATE,
    @ToDate             DATE,
    @GroupId            INT = NULL,
    @CategoryId         INT = NULL,
    @BarcodeContains    VARCHAR(50) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @FromStart DATETIME = CAST(@FromDate AS DATETIME);
    DECLARE @ToEnd     DATETIME = DATEADD(SECOND, -1, DATEADD(DAY, 1, CAST(@ToDate AS DATETIME)));

    SELECT 
        SD.ItemId,
        MAX(PS.BarCode)                                         AS Barcode,
        MAX(IM.Description)                                     AS ItemName,
        MAX(G.GroupName)                                        AS GroupName,
        MAX(C.CategoryName)                                     AS CategoryName,
        MAX(UM.UnitName)                                        AS BaseUnitName,
        SUM(SD.Qty * ISNULL(SD.Packing, 1))                     AS TotalQtySold,
        SUM(SD.Cost * SD.Qty * ISNULL(SD.Packing, 1))           AS TotalCostValue,
        SUM(SD.TotalAmount)                                     AS TotalSalesAmount,
        SUM(SD.MarginAmt)                                       AS TotalMarginProfit,
        CASE WHEN SUM(SD.Qty * ISNULL(SD.Packing, 1)) > 0 
             THEN SUM(SD.TotalAmount) / SUM(SD.Qty * ISNULL(SD.Packing, 1)) 
             ELSE 0 END AS AvgUnitPrice
    FROM SDetails AS SD
    INNER JOIN SMaster AS SM 
            ON SM.BillNo = SD.BillNo 
           AND SM.BranchId = SD.BranchId 
           AND SM.FinYearId = SD.FinYearId
    LEFT JOIN ItemMaster AS IM ON IM.ItemId = SD.ItemId
    LEFT JOIN PriceSettings AS PS 
           ON PS.ItemId = SD.ItemId 
          AND PS.IsBaseUnit = 'Y' 
          AND PS.BranchId = SM.BranchId
    LEFT JOIN [Group] AS G ON G.Id = IM.GroupId
    LEFT JOIN Category AS C ON C.Id = IM.CategoryId
    LEFT JOIN UnitMaster AS UM ON UM.UnitId = PS.UnitId
    WHERE SM.CancelFlag = 0
      AND SM.CompanyId  = @CompanyId
      AND SM.BranchId   = @BranchId
      AND SM.FinYearId  = @FinYearId
      AND SM.BillDate  >= @FromStart
      AND SM.BillDate  <= @ToEnd
      AND ISNULL(SD.IsBlackItem, ISNULL(IM.IsBlackItem, 0)) = 0
      AND (PS.BarCode LIKE '%' + @BarcodeContains + '%' OR @BarcodeContains IS NULL OR @BarcodeContains = '')
      AND (ISNULL(@GroupId, 0) = 0 OR IM.GroupId = @GroupId)
      AND (ISNULL(@CategoryId, 0) = 0 OR IM.CategoryId = @CategoryId)
    GROUP BY SD.ItemId
    ORDER BY TotalMarginProfit DESC;
END
GO

/* =========================================================================
   9. dbo.POS_CustomerwiseSalesSummaryReport
   ========================================================================= */
ALTER PROCEDURE [dbo].[POS_CustomerwiseSalesSummaryReport]
    @CompanyId      INT,
    @BranchId       INT,
    @FinYearId      INT,
    @FromDate       DATE,
    @ToDate         DATE,
    @CustomerId     INT = NULL,
    @GroupId        INT = NULL,
    @CategoryId     INT = NULL,
    @SearchQuery    VARCHAR(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @FromStart DATETIME = CAST(@FromDate AS DATETIME);
    DECLARE @ToEnd     DATETIME = DATEADD(SECOND, -1, DATEADD(DAY, 1, CAST(@ToDate AS DATETIME)));

    SELECT 
        ROW_NUMBER() OVER(ORDER BY SM.BillDate DESC, ISNULL(NULLIF(SM.CustomerName, ''), 'Walk-in Customer') ASC) AS SlNo,
        SM.BillDate                                             AS BillDate,
        SM.LedgerID                                             AS CustomerId,
        ISNULL(NULLIF(SM.CustomerName, ''), 'Walk-in Customer') AS CustomerName,
        ISNULL(CD.Phone, '')                                    AS Phone,
        SD.ItemId,
        MAX(PS.BarCode)                                         AS Barcode,
        MAX(IM.Description)                                     AS ItemName,
        MAX(G.GroupName)                                        AS GroupName,
        MAX(C.CategoryName)                                     AS CategoryName,
        MAX(UM.UnitName)                                        AS BaseUnitName,
        SUM(SD.Qty * ISNULL(SD.Packing, 1))                     AS TotalQtySold,
        SUM(SD.TotalAmount)                                     AS TotalSalesAmount
    FROM SDetails AS SD
    INNER JOIN SMaster AS SM 
            ON SM.BillNo = SD.BillNo 
           AND SM.BranchId = SD.BranchId 
           AND SM.FinYearId = SD.FinYearId
    LEFT JOIN LedgerMaster AS LM ON LM.LedgerID = SM.LedgerID
    LEFT JOIN ContactDetails AS CD ON CD.LedgerID = LM.LedgerID
    LEFT JOIN ItemMaster AS IM ON IM.ItemId = SD.ItemId
    LEFT JOIN PriceSettings AS PS 
           ON PS.ItemId = SD.ItemId 
          AND PS.IsBaseUnit = 'Y' 
          AND PS.BranchId = SM.BranchId
    LEFT JOIN [Group] AS G ON G.Id = IM.GroupId
    LEFT JOIN Category AS C ON C.Id = IM.CategoryId
    LEFT JOIN UnitMaster AS UM ON UM.UnitId = PS.UnitId
    WHERE SM.CancelFlag = 0
      AND SM.CompanyId  = @CompanyId
      AND SM.BranchId   = @BranchId
      AND SM.FinYearId  = @FinYearId
      AND SM.BillDate  >= @FromStart
      AND SM.BillDate  <= @ToEnd
      AND ISNULL(SD.IsBlackItem, ISNULL(IM.IsBlackItem, 0)) = 0
      AND (ISNULL(@CustomerId, 0) = 0 OR SM.LedgerID = @CustomerId)
      AND (ISNULL(@GroupId, 0) = 0 OR IM.GroupId = @GroupId)
      AND (ISNULL(@CategoryId, 0) = 0 OR IM.CategoryId = @CategoryId)
      AND (
          @SearchQuery IS NULL OR @SearchQuery = '' OR
          SM.CustomerName LIKE '%' + @SearchQuery + '%' OR
          CD.Phone LIKE '%' + @SearchQuery + '%' OR
          IM.Description LIKE '%' + @SearchQuery + '%' OR
          PS.BarCode LIKE '%' + @SearchQuery + '%'
      )
    GROUP BY SM.BillDate, SM.LedgerID, SM.CustomerName, CD.Phone, SD.ItemId
    ORDER BY BillDate DESC, CustomerName ASC;
END
GO

/* =========================================================================
   10. dbo.POS_SalesmanwiseSalesSummaryReport
   ========================================================================= */
ALTER PROCEDURE [dbo].[POS_SalesmanwiseSalesSummaryReport]
    @CompanyId      INT,
    @BranchId       INT,
    @FinYearId      INT,
    @FromDate       DATE,
    @ToDate         DATE,
    @SalesmanId     INT = NULL,
    @SearchQuery    VARCHAR(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @FromStart DATETIME = CAST(@FromDate AS DATETIME);
    DECLARE @ToEnd     DATETIME = DATEADD(SECOND, -1, DATEADD(DAY, 1, CAST(@ToDate AS DATETIME)));

    SELECT 
        ROW_NUMBER() OVER(ORDER BY ISNULL(SP.UserName, 'UNKNOWN SALESMAN') ASC) AS SlNo,
        SM.EmpID                                                AS SalesmanId,
        ISNULL(SP.UserName, 'UNKNOWN SALESMAN')                 AS SalesmanName,
        ISNULL(SP.Email, '')                                    AS Email,
        COUNT(DISTINCT SM.BillNo)                               AS InvoiceCount,
        SUM(SD.Qty * ISNULL(SD.Packing, 1))                     AS TotalQtySold,
        SUM(SD.TotalAmount)                                     AS TotalSalesAmount
    FROM SDetails AS SD
    INNER JOIN SMaster AS SM 
            ON SM.BillNo = SD.BillNo 
           AND SM.BranchId = SD.BranchId 
           AND SM.FinYearId = SD.FinYearId
    LEFT JOIN ItemMaster AS IM ON IM.ItemId = SD.ItemId
    LEFT JOIN Users AS SP ON SP.UserID = SM.EmpID
    WHERE SM.CancelFlag = 0
      AND SM.CompanyId  = @CompanyId
      AND SM.BranchId   = @BranchId
      AND SM.FinYearId  = @FinYearId
      AND SM.BillDate  >= @FromStart
      AND SM.BillDate  <= @ToEnd
      AND ISNULL(SD.IsBlackItem, ISNULL(IM.IsBlackItem, 0)) = 0
      AND (ISNULL(@SalesmanId, 0) = 0 OR SM.EmpID = @SalesmanId)
      AND (
          @SearchQuery IS NULL OR @SearchQuery = '' OR
          SP.UserName LIKE '%' + @SearchQuery + '%' OR
          SP.Email LIKE '%' + @SearchQuery + '%'
      )
    GROUP BY SM.EmpID, SP.UserName, SP.Email
    ORDER BY SalesmanName ASC;
END
GO

/* =========================================================================
   11. dbo.POS_BlackItemSalesReport (NEW - Admin Only Report)
   ========================================================================= */
IF OBJECT_ID(N'dbo.POS_BlackItemSalesReport', 'P') IS NULL
    EXEC('CREATE PROCEDURE dbo.POS_BlackItemSalesReport AS BEGIN SET NOCOUNT ON; END');
GO

ALTER PROCEDURE [dbo].[POS_BlackItemSalesReport]
    @FromDate   DATE,
    @ToDate     DATE,
    @BranchId   INT = 0,
    @CompanyId  INT = 0,
    @FinYearId  INT = 0,
    @Search     NVARCHAR(200) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @CleanSearch NVARCHAR(200) = NULLIF(LTRIM(RTRIM(@Search)), '');

    -- Result Set 1: Item-wise black item sales
    SELECT
        ISNULL(D.ItemId, 0) AS ItemId,
        ISNULL(MAX(NULLIF(D.Barcode, '')), ISNULL(MAX(IM.Barcode), '')) AS Barcode,
        ISNULL(D.ItemName, '') AS ItemName,
        ISNULL(D.Unit, '') AS Unit,
        CAST(SUM(ISNULL(D.Qty, 0)) AS DECIMAL(18,2)) AS Qty,
        CAST(CASE WHEN SUM(ISNULL(D.Qty, 0)) > 0
                  THEN SUM(ISNULL(D.Qty, 0) * ISNULL(D.UnitPrice, 0)) / SUM(ISNULL(D.Qty, 0))
                  ELSE MAX(ISNULL(D.UnitPrice, 0))
             END AS DECIMAL(18,2)) AS AvgRate,
        CAST(SUM(ISNULL(D.Amount, ISNULL(D.Qty, 0) * ISNULL(D.UnitPrice, 0))) AS DECIMAL(18,2)) AS Amount,
        CAST(SUM(ISNULL(D.DiscountAmount, 0)) AS DECIMAL(18,2)) AS DiscountAmt,
        CAST(SUM(ISNULL(D.TaxAmt, 0)) AS DECIMAL(18,2)) AS TaxAmt,
        CAST(SUM(ISNULL(D.TotalAmount, ISNULL(D.Amount, 0) + ISNULL(D.TaxAmt, 0))) AS DECIMAL(18,2)) AS NetAmount,
        CAST(SUM(ISNULL(D.MarginAmt, 0)) AS DECIMAL(18,2)) AS Profit
    FROM dbo.SMaster M WITH (NOLOCK)
    INNER JOIN dbo.SDetails D WITH (NOLOCK) ON M.BillNo = D.BillNo AND (@BranchId = 0 OR D.BranchID = @BranchId)
    LEFT JOIN dbo.ItemMaster IM WITH (NOLOCK) ON D.ItemId = IM.ItemId
    WHERE ISNULL(M.CancelFlag, 0) = 0
      AND ISNULL(D.IsBlackItem, ISNULL(IM.IsBlackItem, 0)) = 1
      AND CAST(M.BillDate AS DATE) >= @FromDate
      AND CAST(M.BillDate AS DATE) <= @ToDate
      AND (@CompanyId = 0 OR ISNULL(M.CompanyId, 0) = @CompanyId)
      AND (@BranchId = 0 OR ISNULL(M.BranchId, 0) = @BranchId)
      AND (@FinYearId = 0 OR ISNULL(M.FinYearId, 0) = @FinYearId)
      AND (
            @CleanSearch IS NULL
            OR D.ItemName LIKE '%' + @CleanSearch + '%'
            OR D.Barcode LIKE '%' + @CleanSearch + '%'
            OR CAST(M.BillNo AS NVARCHAR(50)) LIKE '%' + @CleanSearch + '%'
            OR M.CustomerName LIKE '%' + @CleanSearch + '%'
          )
    GROUP BY D.ItemId, D.ItemName, D.Unit
    ORDER BY NetAmount DESC, D.ItemName ASC;

    -- Result Set 2: Bill-wise summary (bills containing at least 1 black item)
    SELECT
        M.BillNo,
        M.BillDate,
        ISNULL(NULLIF(M.CustomerName, ''), 'Cash Customer') AS CustomerName,
        ISNULL(M.PaymodeName, '') AS PaymodeName,
        SUM(CASE WHEN ISNULL(D.IsBlackItem, ISNULL(IM.IsBlackItem, 0)) = 1 THEN 1 ELSE 0 END) AS BlackItemCount,
        CAST(SUM(CASE WHEN ISNULL(D.IsBlackItem, ISNULL(IM.IsBlackItem, 0)) = 1 THEN ISNULL(D.Qty, 0) ELSE 0 END) AS DECIMAL(18,2)) AS BlackQty,
        CAST(SUM(CASE WHEN ISNULL(D.IsBlackItem, ISNULL(IM.IsBlackItem, 0)) = 1 THEN ISNULL(D.TotalAmount, 0) ELSE 0 END) AS DECIMAL(18,2)) AS BlackTotal,
        CAST(SUM(CASE WHEN ISNULL(D.IsBlackItem, ISNULL(IM.IsBlackItem, 0)) = 0 THEN ISNULL(D.TotalAmount, 0) ELSE 0 END) AS DECIMAL(18,2)) AS NormalTotal,
        CAST(SUM(ISNULL(D.TotalAmount, 0)) AS DECIMAL(18,2)) AS GrandTotal,
        CAST(SUM(CASE WHEN ISNULL(D.IsBlackItem, ISNULL(IM.IsBlackItem, 0)) = 1 THEN ISNULL(D.MarginAmt, 0) ELSE 0 END) AS DECIMAL(18,2)) AS Profit
    FROM dbo.SMaster M WITH (NOLOCK)
    INNER JOIN dbo.SDetails D WITH (NOLOCK) ON M.BillNo = D.BillNo AND (@BranchId = 0 OR D.BranchID = @BranchId)
    LEFT JOIN dbo.ItemMaster IM WITH (NOLOCK) ON D.ItemId = IM.ItemId
    WHERE ISNULL(M.CancelFlag, 0) = 0
      AND CAST(M.BillDate AS DATE) >= @FromDate
      AND CAST(M.BillDate AS DATE) <= @ToDate
      AND (@CompanyId = 0 OR ISNULL(M.CompanyId, 0) = @CompanyId)
      AND (@BranchId = 0 OR ISNULL(M.BranchId, 0) = @BranchId)
      AND (@FinYearId = 0 OR ISNULL(M.FinYearId, 0) = @FinYearId)
      AND (
            @CleanSearch IS NULL
            OR D.ItemName LIKE '%' + @CleanSearch + '%'
            OR D.Barcode LIKE '%' + @CleanSearch + '%'
            OR CAST(M.BillNo AS NVARCHAR(50)) LIKE '%' + @CleanSearch + '%'
            OR M.CustomerName LIKE '%' + @CleanSearch + '%'
          )
    GROUP BY M.BillNo, M.BillDate, M.CustomerName, M.PaymodeName
    HAVING SUM(CASE WHEN ISNULL(D.IsBlackItem, ISNULL(IM.IsBlackItem, 0)) = 1 THEN 1 ELSE 0 END) > 0
    ORDER BY M.BillDate DESC, M.BillNo DESC;

    -- Result Set 3: Bill detail lines (for + expand in Bill-wise mode)
    SELECT
        M.BillNo,
        ISNULL(D.SlNO, 1) AS SlNo,
        ISNULL(NULLIF(D.Barcode, ''), ISNULL(IM.Barcode, '')) AS Barcode,
        ISNULL(D.ItemName, '') AS ItemName,
        ISNULL(D.Unit, '') AS Unit,
        CAST(ISNULL(D.Qty, 0) AS DECIMAL(18,2)) AS Qty,
        CAST(ISNULL(D.UnitPrice, 0) AS DECIMAL(18,2)) AS Rate,
        CAST(ISNULL(D.Amount, ISNULL(D.Qty, 0) * ISNULL(D.UnitPrice, 0)) AS DECIMAL(18,2)) AS Amount,
        CAST(ISNULL(D.DiscountAmount, 0) AS DECIMAL(18,2)) AS DiscountAmt,
        CAST(ISNULL(D.TaxAmt, 0) AS DECIMAL(18,2)) AS TaxAmt,
        CAST(ISNULL(D.TotalAmount, ISNULL(D.Amount, 0) + ISNULL(D.TaxAmt, 0)) AS DECIMAL(18,2)) AS NetAmount,
        CAST(ISNULL(D.MarginAmt, 0) AS DECIMAL(18,2)) AS Profit
    FROM dbo.SMaster M WITH (NOLOCK)
    INNER JOIN dbo.SDetails D WITH (NOLOCK) ON M.BillNo = D.BillNo AND (@BranchId = 0 OR D.BranchID = @BranchId)
    LEFT JOIN dbo.ItemMaster IM WITH (NOLOCK) ON D.ItemId = IM.ItemId
    WHERE ISNULL(M.CancelFlag, 0) = 0
      AND ISNULL(D.IsBlackItem, ISNULL(IM.IsBlackItem, 0)) = 1
      AND CAST(M.BillDate AS DATE) >= @FromDate
      AND CAST(M.BillDate AS DATE) <= @ToDate
      AND (@CompanyId = 0 OR ISNULL(M.CompanyId, 0) = @CompanyId)
      AND (@BranchId = 0 OR ISNULL(M.BranchId, 0) = @BranchId)
      AND (@FinYearId = 0 OR ISNULL(M.FinYearId, 0) = @FinYearId)
      AND (
            @CleanSearch IS NULL
            OR D.ItemName LIKE '%' + @CleanSearch + '%'
            OR D.Barcode LIKE '%' + @CleanSearch + '%'
            OR CAST(M.BillNo AS NVARCHAR(50)) LIKE '%' + @CleanSearch + '%'
            OR M.CustomerName LIKE '%' + @CleanSearch + '%'
          )
    ORDER BY M.BillNo DESC, D.SlNO ASC;
END
GO

/* =========================================================================
   12. dbo.POS_SalesDetailsReport_Fast (NEW - 1-Call Master + Details)
   ========================================================================= */
IF OBJECT_ID(N'dbo.POS_SalesDetailsReport_Fast', 'P') IS NULL
    EXEC('CREATE PROCEDURE dbo.POS_SalesDetailsReport_Fast AS BEGIN SET NOCOUNT ON; END');
GO

ALTER PROCEDURE [dbo].[POS_SalesDetailsReport_Fast]
    @FromDate     DATETIME,
    @ToDate       DATETIME,
    @BranchId     INT = 0,
    @IncludeBlack BIT = 0
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @FromStart DATETIME = CAST(CAST(@FromDate AS DATE) AS DATETIME);
    DECLARE @ToEnd     DATETIME = DATEADD(DAY, 1, CAST(CAST(@ToDate AS DATE) AS DATETIME));

    -- Result Set 1: Master bills
    IF @IncludeBlack = 1
    BEGIN
        SELECT
            sm.BillNo,
            sm.BillDate,
            sm.CustomerName AS customername,
            sm.PaymodeName AS paymodename,
            ISNULL(
                STUFF((
                    SELECT DISTINCT ', ' + pm.PayModeName
                    FROM SPaymentDetails spd WITH (NOLOCK)
                    INNER JOIN PayMode pm WITH (NOLOCK) ON spd.PayModeId = pm.PayModeID
                    WHERE spd.BillNo = sm.BillNo
                    FOR XML PATH(''), TYPE
                ).value('.', 'NVARCHAR(MAX)'), 1, 2, ''),
                ''
            ) AS CashMode,
            ISNULL(sm.TaxAmt, 0) AS TaxAmt,
            ISNULL(sm.SubTotal, 0) AS SubTotal,
            ISNULL(sm.NetAmount, 0) AS NetAmount,
            ISNULL(sm.NetAmount, 0) - ISNULL(sm.BillCost, 0) AS Profit
        FROM SMaster sm WITH (NOLOCK)
        WHERE sm.BillDate >= @FromStart
          AND sm.BillDate <  @ToEnd
          AND (@BranchId <= 0 OR sm.BranchId = @BranchId)
          AND ISNULL(sm.CancelFlag, 0) = 0
          AND ISNULL(sm.Status, '') NOT IN ('Hold', 'HOLD')
        ORDER BY sm.BillDate DESC, sm.BillNo DESC;
    END
    ELSE
    BEGIN
        SELECT
            sm.BillNo,
            sm.BillDate,
            sm.CustomerName AS customername,
            sm.PaymodeName AS paymodename,
            ISNULL(
                STUFF((
                    SELECT DISTINCT ', ' + pm.PayModeName
                    FROM SPaymentDetails spd WITH (NOLOCK)
                    INNER JOIN PayMode pm WITH (NOLOCK) ON spd.PayModeId = pm.PayModeID
                    WHERE spd.BillNo = sm.BillNo
                    FOR XML PATH(''), TYPE
                ).value('.', 'NVARCHAR(MAX)'), 1, 2, ''),
                ''
            ) AS CashMode,
            SUM(ISNULL(sd.TaxAmt, 0)) AS TaxAmt,
            SUM(ISNULL(sd.Amount, 0)) AS SubTotal,
            SUM(ISNULL(sd.TotalAmount, 0)) AS NetAmount,
            SUM(ISNULL(sd.MarginAmt, 0)) AS Profit
        FROM SMaster sm WITH (NOLOCK)
        INNER JOIN SDetails sd WITH (NOLOCK)
            ON sm.BillNo = sd.BillNo
           AND sm.BranchId = sd.BranchId
           AND sm.CompanyId = sd.CompanyId
           AND sm.FinYearId = sd.FinYearId
        WHERE sm.BillDate >= @FromStart
          AND sm.BillDate <  @ToEnd
          AND (@BranchId <= 0 OR sm.BranchId = @BranchId)
          AND ISNULL(sm.CancelFlag, 0) = 0
          AND ISNULL(sm.Status, '') NOT IN ('Hold', 'HOLD')
          AND ISNULL(sd.IsBlackItem, 0) = 0
        GROUP BY sm.BillNo, sm.BillDate, sm.CustomerName, sm.PaymodeName
        HAVING COUNT(sd.ItemId) > 0
        ORDER BY sm.BillDate DESC, sm.BillNo DESC;
    END

    -- Result Set 2: All detail rows for the matching bills in 1 pass
    SELECT
        sd.BillNo,
        sd.SlNO AS slno,
        sd.ItemName,
        sd.Barcode AS barcode,
        sd.Unit,
        sd.Packing,
        sd.Qty AS qty,
        sd.UnitPrice,
        sd.Amount AS amount,
        sd.MarginPer,
        sd.MarginAmt,
        sd.TaxPer,
        sd.TaxAmt,
        sd.TotalAmount,
        ISNULL(g.GroupName, '') AS GroupName,
        ISNULL(c.CategoryName, '') AS CategoryName
    FROM SDetails sd WITH (NOLOCK)
    INNER JOIN SMaster sm WITH (NOLOCK)
        ON sm.BillNo = sd.BillNo
       AND sm.BranchId = sd.BranchId
       AND sm.CompanyId = sd.CompanyId
       AND sm.FinYearId = sd.FinYearId
    LEFT JOIN ItemMaster im WITH (NOLOCK) ON sd.ItemId = im.ItemId
    LEFT JOIN [Group] g WITH (NOLOCK) ON im.GroupId = g.Id
    LEFT JOIN Category c WITH (NOLOCK) ON im.CategoryId = c.Id
    WHERE sm.BillDate >= @FromStart
      AND sm.BillDate <  @ToEnd
      AND (@BranchId <= 0 OR sm.BranchId = @BranchId)
      AND ISNULL(sm.CancelFlag, 0) = 0
      AND ISNULL(sm.Status, '') NOT IN ('Hold', 'HOLD')
      AND (@IncludeBlack = 1 OR ISNULL(sd.IsBlackItem, 0) = 0)
    ORDER BY sd.BillNo DESC, sd.SlNO ASC;
END
GO
