/* =====================================================================
   NexorisPOS - Black Item Support for Purchase
   Run this script on client databases after POS_BlackItem_StoredProcedures.sql.
   Safe to run multiple times (idempotent).
   ===================================================================== */

-- 1. Add IsBlackItem snapshot column to dbo.PDetails
IF COL_LENGTH('dbo.PDetails', 'IsBlackItem') IS NULL
BEGIN
    ALTER TABLE dbo.PDetails ADD IsBlackItem BIT NOT NULL DEFAULT 0;
END
GO

-- 2. Backfill existing PDetails rows from ItemMaster
UPDATE pd
SET pd.IsBlackItem = ISNULL(im.IsBlackItem, 0)
FROM dbo.PDetails pd
INNER JOIN dbo.ItemMaster im ON im.ItemId = pd.ItemID
WHERE ISNULL(pd.IsBlackItem, 0) <> ISNULL(im.IsBlackItem, 0);
GO

-- 3. Stamp IsBlackItem into PDetails whenever a Purchase detail is saved
ALTER PROC [dbo].[POS_Purchase_Details]
(
@CompanyId int = NULL,
@FinYearId int = NULL,
@BranchID int = NULL,
@BranchName varchar(50)  = NULL,
@PurchaseNo int = NULL,
@PurchaseDate datetime = NULL,
@InvoiceNo varchar(50) = NULL,
@SlNo int  = NULL,
@ItemID int = NULL,
@Barcode varchar(50)=Null,
@ItemName varchar(100)  = NULL,
@UnitId int = NULL,
@Unit varchar(50) = NULL,
@BaseUnit varchar(10) = NULL,
@Packing float = NULL,
@Qty float = NULL,
@Free float = NULL,
@Cost float = NULL,
@DisPer float = NULL,
@DisAmt float = NULL,
@SalesPrice float = NULL,
@TaxPer float = NULL,
@TaxAmt float = NULL,
@TotalSP float = NULL,
@OriginalCost float = NULL,
@OriginalSP float = NULL,
@IsExpiry bit = NULL,
@TaxType varchar(2) = NULL,
@SeriesID int  = NULL,
@CessAmt float  = NULL,
@CessPer float  = NULL,
@BatchNo varchar(50) = NULL,
@Expiry datetime = NULL,
@TrnsNo int = NULL,
@TrnsType varchar(50) = NULL,
@VoucherId int = NULL,
@VendorId int = NULL,
@IsSyncd bit =null,
@CreditPrice float=null,
@OldQty float=null,
@RetailPrice float=null,
@WholeSalePrice float=null,
@SingleItemCost float =null,
@TransactionGuid uniqueidentifier = NULL,
@_Operation varchar(50) = NULL
)
as
set nocount on
BEGIN
  IF (@_Operation='CREATE' OR @_Operation='UPDATE')
  BEGIN
    DECLARE @IsBlackItem bit = 0;
    SELECT @IsBlackItem = ISNULL(IsBlackItem, 0) FROM ItemMaster WHERE ItemId = @ItemID;

    SET @BranchName=(select BranchName from Branches where id=@BranchID)
	SET @ItemName=(select Description from ItemMaster where ItemId=@ItemID)
	SET @Unit=(select UnitName from UnitMaster where UnitID=@UnitId)
	SET @OriginalCost=(select Cost from PriceSettings where BranchId=@BranchID and ItemId=@ItemID and UnitId=@UnitId)

	IF (@IsExpiry=1)
	BEGIN
	  IF EXISTS(select * from ItemBatch where CompanyId=@CompanyId and BranchId=@BranchID and  ItemId=@ItemID and UnitId=@UnitId and BatchNo=@BatchNo and Expiry=@Expiry)
	    BEGIN
		  	INSERT INTO PDetails(CompanyId, FinYearId, BranchID, BranchName, PurchaseNo, PurchaseDate, InvoiceNo, 
									 SlNo, ItemID, ItemName, UnitId, Unit, BaseUnit, Packing, Qty, Free, Cost, DisPer, 
									 DisAmt, SalesPrice, TaxPer, TaxAmt, TotalSP, OriginalCost, OriginalSP, IsExpiry,
									 TaxType, SeriesID, CessAmt, CessPer, TransactionGuid, IsBlackItem)
					VALUES (@CompanyId, @FinYearId, @BranchID, @BranchName, @PurchaseNo, @PurchaseDate, @InvoiceNo, 
							@SlNo, @ItemID, @ItemName, @UnitId, @Unit, @BaseUnit, @Packing, @Qty, @Free, @Cost, @DisPer, 
							@DisAmt, @SalesPrice, @TaxPer, @TaxAmt, @TotalSP, @OriginalCost, @OriginalSP, @IsExpiry,
							@TaxType, @SeriesID, @CessAmt, @CessPer, @TransactionGuid, @IsBlackItem)
             
			 UPDATE ItemBatch SET Cost = Cost + @Cost,
					 				 Qty = Qty + @Qty
								WHERE CompanyId = @CompanyId AND
									  BranchId = @BranchId AND
									  FinYearId = @FinYearId AND
									  ItemId = @ItemId AND
									  UnitId = @UnitId AND
									  Expiry = @Expiry AND
									  TrnsNo = @TrnsNo AND
									  TrnsType = @TrnsType
									  
				SELECT 'SUCCESS'
		END
		ELSE
		BEGIN
		 IF EXISTS(select * from ItemBatch where CompanyId=@CompanyId and BranchId=@BranchID and ItemId=@ItemID and UnitId=@UnitId and BatchNo=@BatchNo and Expiry=@Expiry)
		  BEGIN
		    SELECT 'BATCH NO OR EXPIRY DATE EXISTS'
		  END
		  ELSE
		  BEGIN
		      	INSERT INTO PDetails(CompanyId, FinYearId, BranchID, BranchName, PurchaseNo, PurchaseDate, InvoiceNo, 
										 SlNo, ItemID, ItemName, UnitId, Unit, BaseUnit, Packing, Qty, Free, Cost, DisPer, 
										 DisAmt, SalesPrice, TaxPer, TaxAmt, TotalSP, OriginalCost, OriginalSP, IsExpiry,
										 TaxType, SeriesID, CessAmt, CessPer, TransactionGuid, IsBlackItem)
						VALUES (@CompanyId, @FinYearId, @BranchID, @BranchName, @PurchaseNo, @PurchaseDate, @InvoiceNo, 
								@SlNo, @ItemID, @ItemName, @UnitId, @Unit, @BaseUnit, @Packing, @Qty, @Free, @Cost, @DisPer, 
								@DisAmt, @SalesPrice, @TaxPer, @TaxAmt, @TotalSP, @OriginalCost, @OriginalSP, @IsExpiry,
								@TaxType, @SeriesID, @CessAmt, @CessPer, @TransactionGuid, @IsBlackItem)

                 
				 INSERT INTO ItemBatch(CompanyId, BranchId, FinYearId, ItemId, UnitId, Unit, Cost, RetailPrice, WholeSalePrice,
										  CardPrice, BatchNo, Expiry, Qty, [Status], PBarCode, EBarCode, TrnsNo, TrnsType, SlNo)
						VALUES (@CompanyId, @BranchID, @FinYearId, @ItemId, @UnitId, @Unit, @Cost, @SalesPrice, @SalesPrice,
								@SalesPrice, @BatchNo, @Expiry, @Qty, 'O', '', '', @TrnsNo, @TrnsType, @SlNo)
							
					SELECT 'SUCCESS'
		  END
		END
	END
	ELSE
	BEGIN
	 	INSERT INTO PDetails(CompanyId, FinYearId, BranchID, BranchName, PurchaseNo, PurchaseDate, InvoiceNo, 
								 SlNo, ItemID, ItemName, UnitId, Unit, BaseUnit, Packing, Qty, Free, Cost, DisPer, 
								 DisAmt, SalesPrice, TaxPer, TaxAmt, TotalSP, OriginalCost, OriginalSP, IsExpiry,
								 TaxType, SeriesID, CessAmt, CessPer, TransactionGuid, IsBlackItem)
				VALUES (@CompanyId, @FinYearId, @BranchID, @BranchName, @PurchaseNo, @PurchaseDate, @InvoiceNo, 
						@SlNo, @ItemID, @ItemName, @UnitId, @Unit, @BaseUnit, @Packing, @Qty, @Free, @Cost, @DisPer, 
						@DisAmt, @SalesPrice, @TaxPer, @TaxAmt, @TotalSP, @OriginalCost, @OriginalSP, @IsExpiry,
						@TaxType, @SeriesID, @CessAmt, @CessPer, @TransactionGuid, @IsBlackItem)

			SELECT 'SUCCESS'
	END
	IF((select cost/Packing from PriceSettings where BranchId=@BranchID and ItemId=@ItemID and UnitId=@UnitId)>=@Cost/@Packing)
	BEGIN
	  UPDATE ItemMaster set VendorId=@VendorId where ItemId=@ItemID
	END

  END
END
GO

-- 4. Purchase Master Report (hides black-only bills & subtracts black line totals from mixed bills when @IncludeBlack = 0)
ALTER PROCEDURE [dbo].[_POS_Purchase_Master_for_Report]
(
    @FromDate DATETIME,
    @ToDate DATETIME,
    @BranchId INT = 0,
    @IncludeBlack BIT = 0
)
AS
SET NOCOUNT ON
BEGIN
    SELECT 
        pm.PurchaseNo,
        pm.PurchaseDate,
        ISNULL(pm.InvoiceNo, '') AS InvoiceNo,
        ISNULL(pm.InvoiceDate, pm.PurchaseDate) AS InvoiceDate,
        ISNULL(pm.VendorName, '') AS VendorName,
        ISNULL(pm.Paymode, '') AS Paymode,
        CAST(CASE WHEN @IncludeBlack = 1 THEN ISNULL(pm.SubTotal, 0)
                  ELSE CASE WHEN ISNULL(pm.SubTotal, 0) - ISNULL(blk.BlackAmt, 0) < 0 THEN 0
                            ELSE ISNULL(pm.SubTotal, 0) - ISNULL(blk.BlackAmt, 0) END
             END AS FLOAT) AS SubTotal,
        CAST(CASE WHEN @IncludeBlack = 1 THEN ISNULL(pm.GrandTotal, 0)
                  ELSE CASE WHEN ISNULL(pm.GrandTotal, 0) - ISNULL(blk.BlackAmt, 0) - ISNULL(blk.BlackTax, 0) < 0 THEN 0
                            ELSE ISNULL(pm.GrandTotal, 0) - ISNULL(blk.BlackAmt, 0) - ISNULL(blk.BlackTax, 0) END
             END AS FLOAT) AS GrandTotal,
        ISNULL(pm.PayedAmount, 0) AS PayedAmount,
        ISNULL(pm.BilledBy, '') AS BilledBy
    FROM PMaster pm
    OUTER APPLY (
        SELECT
            SUM(CASE WHEN ISNULL(pd.IsBlackItem, 0) = 1 THEN 0 ELSE 1 END) AS NormalCount,
            SUM(CASE WHEN ISNULL(pd.IsBlackItem, 0) = 1 THEN ISNULL(pd.Qty, 0) * ISNULL(pd.Packing, 1) * ISNULL(pd.Cost, 0) ELSE 0 END) AS BlackAmt,
            SUM(CASE WHEN ISNULL(pd.IsBlackItem, 0) = 1 AND ISNULL(pd.TaxType, '') <> 'I' THEN ISNULL(pd.TaxAmt, 0) + ISNULL(pd.CessAmt, 0) ELSE 0 END) AS BlackTax
        FROM PDetails pd
        WHERE pd.PurchaseNo = pm.PurchaseNo
          AND pd.BranchID = pm.BranchId
    ) blk
    WHERE (pm.PurchaseDate >= @FromDate AND pm.PurchaseDate <= @ToDate) 
      AND (@BranchId <= 0 OR pm.BranchId = @BranchId) 
      AND ISNULL(pm.CancelFlag, 0) = 0
      AND (@IncludeBlack = 1 OR ISNULL(blk.NormalCount, 0) > 0)
    ORDER BY pm.PurchaseDate DESC, pm.PurchaseNo DESC;
END
GO

-- 5. Purchase Details Report (filters black lines when @IncludeBlack = 0)
ALTER PROC [dbo].[_POS_Purchase_Details_for_Report]
(
    @PurchaseNo INT,
    @IncludeBlack BIT = 0
)
AS
SET NOCOUNT ON
BEGIN
    SELECT 
        pm.PurchaseNo,
        pm.PurchaseDate,
        pm.InvoiceNo,
        pm.InvoiceDate,
        pm.VendorName,
        pm.Paymode,
        CAST(CASE WHEN @IncludeBlack = 1 THEN ISNULL(pm.SubTotal, 0)
                  ELSE CASE WHEN ISNULL(pm.SubTotal, 0) - ISNULL(blk.BlackAmt, 0) < 0 THEN 0
                            ELSE ISNULL(pm.SubTotal, 0) - ISNULL(blk.BlackAmt, 0) END
             END AS FLOAT) AS SubTotal,
        CAST(CASE WHEN @IncludeBlack = 1 THEN ISNULL(pm.GrandTotal, 0)
                  ELSE CASE WHEN ISNULL(pm.GrandTotal, 0) - ISNULL(blk.BlackAmt, 0) - ISNULL(blk.BlackTax, 0) < 0 THEN 0
                            ELSE ISNULL(pm.GrandTotal, 0) - ISNULL(blk.BlackAmt, 0) - ISNULL(blk.BlackTax, 0) END
             END AS FLOAT) AS GrandTotal,
        pm.PayedAmount,
        pm.BilledBy
    FROM PMaster pm
    OUTER APPLY (
        SELECT
            SUM(CASE WHEN ISNULL(pd.IsBlackItem, 0) = 1 THEN ISNULL(pd.Qty, 0) * ISNULL(pd.Packing, 1) * ISNULL(pd.Cost, 0) ELSE 0 END) AS BlackAmt,
            SUM(CASE WHEN ISNULL(pd.IsBlackItem, 0) = 1 AND ISNULL(pd.TaxType, '') <> 'I' THEN ISNULL(pd.TaxAmt, 0) + ISNULL(pd.CessAmt, 0) ELSE 0 END) AS BlackTax
        FROM PDetails pd
        WHERE pd.PurchaseNo = pm.PurchaseNo
          AND pd.BranchID = pm.BranchId
    ) blk
    WHERE pm.PurchaseNo = @PurchaseNo;

    SELECT 
        pd.SlNo,
        pd.ItemName,
        ps.BarCode,
        pd.Unit,
        pd.Packing,
        pd.qty,
        pd.Cost,
        (pd.Qty * pd.Packing * pd.Cost) AS Amount,
        pd.Free
    FROM PDetails AS pd
    LEFT JOIN ItemMaster AS im ON pd.ItemID = im.ItemId
    LEFT JOIN PriceSettings AS ps ON pd.ItemID = ps.ItemId AND pd.UnitId = ps.UnitId AND pd.Packing = ps.Packing
    WHERE pd.PurchaseNo = @PurchaseNo
      AND (@IncludeBlack = 1 OR ISNULL(pd.IsBlackItem, 0) = 0);
END
GO

-- 6. Date-wise Purchase Report
ALTER PROCEDURE [dbo].[POS_DatewisePurchaseReport]
    @FromDate        DATE          = NULL,
    @ToDate          DATE          = NULL,
    @PeriodMode      VARCHAR(20)   = 'ALL',
    @Month           INT           = 0,
    @Year            INT           = 0,
    @CompanyId       INT           = 0,
    @BranchId        INT           = 0,
    @FinYearId       INT           = 0,
    @VendorLedgerId  INT           = 0,
    @ItemSearch      NVARCHAR(200) = NULL,
    @ViewMode        VARCHAR(30)   = 'DETAILED',
    @IncludeBlack    BIT           = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Mode VARCHAR(20) = UPPER(LTRIM(RTRIM(ISNULL(@PeriodMode, 'ALL'))));
    DECLARE @View VARCHAR(30) = UPPER(LTRIM(RTRIM(ISNULL(@ViewMode, 'DETAILED'))));
    DECLARE @CleanSearch NVARCHAR(200) = NULLIF(LTRIM(RTRIM(@ItemSearch)), '');

    DECLARE @StartDate DATE = @FromDate;
    DECLARE @EndDate DATE = @ToDate;

    IF @Mode = 'MONTH_WISE'
    BEGIN
        IF @Year > 0 AND @Month > 0
        BEGIN
            SET @StartDate = DATEFROMPARTS(@Year, @Month, 1);
            SET @EndDate = EOMONTH(@StartDate);
        END
        ELSE IF @Year > 0 AND (@Month = 0 OR @Month IS NULL)
        BEGIN
            SET @StartDate = DATEFROMPARTS(@Year, 1, 1);
            SET @EndDate = DATEFROMPARTS(@Year, 12, 31);
        END
    END
    ELSE IF @Mode = 'YEAR_WISE'
    BEGIN
        IF @Year > 0
        BEGIN
            SET @StartDate = DATEFROMPARTS(@Year, 1, 1);
            SET @EndDate = DATEFROMPARTS(@Year, 12, 31);
        END
    END

    IF @View = 'DETAILED'
    BEGIN
        SELECT 
            M.PurchaseDate,
            M.PurchaseNo,
            ISNULL(M.InvoiceNo, '') AS InvoiceNo,
            ISNULL(M.InvoiceDate, M.PurchaseDate) AS InvoiceDate,
            ISNULL(NULLIF(M.VendorName, ''), 'Unknown Vendor') AS VendorName,
            ISNULL(M.LedgerID, 0) AS VendorLedgerId,
            ISNULL(D.SlNo, 1) AS SlNo,
            ISNULL(D.ItemID, 0) AS ItemID,
            ISNULL(PS.BarCode, '') AS BarCode,
            ISNULL(D.ItemName, '') AS ItemName,
            ISNULL(D.Unit, '') AS Unit,
            CAST(ISNULL(D.Packing, '1') AS NVARCHAR(50)) AS Packing,
            CAST(ISNULL(D.Qty, 0) AS DECIMAL(18,2)) AS Qty,
            CAST(ISNULL(D.Free, 0) AS DECIMAL(18,2)) AS Free,
            CAST((ISNULL(D.Qty, 0) + ISNULL(D.Free, 0)) AS DECIMAL(18,2)) AS TotalQty,
            CAST(ISNULL(D.Cost, 0) AS DECIMAL(18,2)) AS Cost,
            CAST(ISNULL(D.Qty, 0) * ISNULL(D.Cost, 0) AS DECIMAL(18,2)) AS Amount,
            CAST(ISNULL(D.TaxAmt, 0) AS DECIMAL(18,2)) AS TaxAmt,
            CAST((ISNULL(D.Qty, 0) * ISNULL(D.Cost, 0)) + ISNULL(D.TaxAmt, 0) AS DECIMAL(18,2)) AS NetAmount,
            ISNULL(M.Paymode, '') AS Paymode,
            ISNULL(M.BilledBy, '') AS BilledBy
        FROM dbo.PMaster M WITH (NOLOCK)
        INNER JOIN dbo.PDetails D WITH (NOLOCK)
            ON M.PurchaseNo = D.PurchaseNo
           AND M.BranchId = D.BranchID
           AND M.CompanyId = D.CompanyId
           AND M.FinYearId = D.FinYearId
        OUTER APPLY (
            SELECT TOP 1 ps.BarCode
            FROM dbo.PriceSettings ps WITH (NOLOCK)
            WHERE ps.ItemId = D.ItemID
              AND (@BranchId = 0 OR ps.BranchId = @BranchId)
            ORDER BY CASE WHEN ps.UnitId = D.UnitId THEN 0 WHEN ps.IsBaseUnit = 'Y' THEN 1 ELSE 2 END
        ) PS
        WHERE ISNULL(M.CancelFlag, 0) = 0
          AND (@IncludeBlack = 1 OR ISNULL(D.IsBlackItem, 0) = 0)
          AND (@CompanyId = 0 OR ISNULL(M.CompanyId, 0) = @CompanyId)
          AND (@BranchId = 0 OR ISNULL(M.BranchId, 0) = @BranchId)
          AND (@FinYearId = 0 OR ISNULL(M.FinYearId, 0) = @FinYearId)
          AND (@VendorLedgerId = 0 OR ISNULL(M.LedgerID, 0) = @VendorLedgerId)
          AND (@CleanSearch IS NULL OR D.ItemName LIKE '%' + @CleanSearch + '%' OR PS.BarCode LIKE '%' + @CleanSearch + '%')
          AND (
                @Mode = 'ALL'
                OR (@Mode = 'DATE_RANGE' AND @StartDate IS NOT NULL AND @EndDate IS NOT NULL
                    AND M.PurchaseDate >= CAST(@StartDate AS DATETIME)
                    AND M.PurchaseDate < DATEADD(DAY, 1, CAST(@EndDate AS DATETIME)))
                OR (@Mode = 'MONTH_WISE' AND (@Year <= 0 OR (M.PurchaseDate >= DATEFROMPARTS(CASE WHEN @Year > 0 THEN @Year ELSE 1900 END, CASE WHEN @Month > 0 THEN @Month ELSE 1 END, 1)
                    AND M.PurchaseDate < CASE WHEN @Month > 0 THEN DATEADD(MONTH, 1, DATEFROMPARTS(CASE WHEN @Year > 0 THEN @Year ELSE 1900 END, @Month, 1)) ELSE DATEFROMPARTS(CASE WHEN @Year > 0 THEN @Year + 1 ELSE 9999 END, 1, 1) END)))
                OR (@Mode = 'YEAR_WISE' AND (@Year <= 0 OR (M.PurchaseDate >= DATEFROMPARTS(CASE WHEN @Year > 0 THEN @Year ELSE 1900 END, 1, 1) AND M.PurchaseDate < DATEFROMPARTS(CASE WHEN @Year > 0 THEN @Year + 1 ELSE 9999 END, 1, 1))))
              )
        ORDER BY M.PurchaseDate DESC, M.PurchaseNo DESC, D.SlNo ASC;
    END
    ELSE IF @View = 'DATE_ITEM_SUMMARY' OR @View = 'DATE_MATRIX'
    BEGIN
        SELECT 
            CAST(M.PurchaseDate AS DATE) AS PurchaseDate,
            CAST(0 AS BIGINT) AS PurchaseNo,
            'Daily Summary' AS InvoiceNo,
            CAST(M.PurchaseDate AS DATE) AS InvoiceDate,
            'Multiple Vendors' AS VendorName,
            0 AS VendorLedgerId,
            ROW_NUMBER() OVER(PARTITION BY CAST(M.PurchaseDate AS DATE) ORDER BY D.ItemName) AS SlNo,
            ISNULL(D.ItemID, 0) AS ItemID,
            ISNULL(MAX(PS.BarCode), '') AS BarCode,
            ISNULL(D.ItemName, '') AS ItemName,
            ISNULL(D.Unit, '') AS Unit,
            '1' AS Packing,
            CAST(SUM(ISNULL(D.Qty, 0)) AS DECIMAL(18,2)) AS Qty,
            CAST(SUM(ISNULL(D.Free, 0)) AS DECIMAL(18,2)) AS Free,
            CAST(SUM(ISNULL(D.Qty, 0) + ISNULL(D.Free, 0)) AS DECIMAL(18,2)) AS TotalQty,
            CAST(CASE WHEN SUM(ISNULL(D.Qty, 0)) > 0 
                      THEN SUM(ISNULL(D.Qty, 0) * ISNULL(D.Cost, 0)) / SUM(ISNULL(D.Qty, 0)) 
                      ELSE MAX(ISNULL(D.Cost, 0)) 
                 END AS DECIMAL(18,2)) AS Cost,
            CAST(SUM(ISNULL(D.Qty, 0) * ISNULL(D.Cost, 0)) AS DECIMAL(18,2)) AS Amount,
            CAST(SUM(ISNULL(D.TaxAmt, 0)) AS DECIMAL(18,2)) AS TaxAmt,
            CAST(SUM((ISNULL(D.Qty, 0) * ISNULL(D.Cost, 0)) + ISNULL(D.TaxAmt, 0)) AS DECIMAL(18,2)) AS NetAmount,
            '' AS Paymode,
            '' AS BilledBy
        FROM dbo.PMaster M WITH (NOLOCK)
        INNER JOIN dbo.PDetails D WITH (NOLOCK)
            ON M.PurchaseNo = D.PurchaseNo
           AND M.BranchId = D.BranchID
           AND M.CompanyId = D.CompanyId
           AND M.FinYearId = D.FinYearId
        OUTER APPLY (
            SELECT TOP 1 ps.BarCode
            FROM dbo.PriceSettings ps WITH (NOLOCK)
            WHERE ps.ItemId = D.ItemID
              AND (@BranchId = 0 OR ps.BranchId = @BranchId)
            ORDER BY CASE WHEN ps.UnitId = D.UnitId THEN 0 WHEN ps.IsBaseUnit = 'Y' THEN 1 ELSE 2 END
        ) PS
        WHERE ISNULL(M.CancelFlag, 0) = 0
          AND (@IncludeBlack = 1 OR ISNULL(D.IsBlackItem, 0) = 0)
          AND (@CompanyId = 0 OR ISNULL(M.CompanyId, 0) = @CompanyId)
          AND (@BranchId = 0 OR ISNULL(M.BranchId, 0) = @BranchId)
          AND (@FinYearId = 0 OR ISNULL(M.FinYearId, 0) = @FinYearId)
          AND (@VendorLedgerId = 0 OR ISNULL(M.LedgerID, 0) = @VendorLedgerId)
          AND (@CleanSearch IS NULL OR D.ItemName LIKE '%' + @CleanSearch + '%' OR PS.BarCode LIKE '%' + @CleanSearch + '%')
          AND (
                @Mode = 'ALL'
                OR (@Mode = 'DATE_RANGE' AND @StartDate IS NOT NULL AND @EndDate IS NOT NULL
                    AND M.PurchaseDate >= CAST(@StartDate AS DATETIME)
                    AND M.PurchaseDate < DATEADD(DAY, 1, CAST(@EndDate AS DATETIME)))
                OR (@Mode = 'MONTH_WISE' AND (@Year <= 0 OR (M.PurchaseDate >= DATEFROMPARTS(CASE WHEN @Year > 0 THEN @Year ELSE 1900 END, CASE WHEN @Month > 0 THEN @Month ELSE 1 END, 1)
                    AND M.PurchaseDate < CASE WHEN @Month > 0 THEN DATEADD(MONTH, 1, DATEFROMPARTS(CASE WHEN @Year > 0 THEN @Year ELSE 1900 END, @Month, 1)) ELSE DATEFROMPARTS(CASE WHEN @Year > 0 THEN @Year + 1 ELSE 9999 END, 1, 1) END)))
                OR (@Mode = 'YEAR_WISE' AND (@Year <= 0 OR (M.PurchaseDate >= DATEFROMPARTS(CASE WHEN @Year > 0 THEN @Year ELSE 1900 END, 1, 1) AND M.PurchaseDate < DATEFROMPARTS(CASE WHEN @Year > 0 THEN @Year + 1 ELSE 9999 END, 1, 1))))
              )
        GROUP BY CAST(M.PurchaseDate AS DATE), D.ItemID, D.ItemName, D.Unit
        ORDER BY CAST(M.PurchaseDate AS DATE) DESC, D.ItemName ASC;
    END
    ELSE
    BEGIN
        SELECT 
            MAX(M.PurchaseDate) AS PurchaseDate,
            CAST(0 AS BIGINT) AS PurchaseNo,
            'Item Summary' AS InvoiceNo,
            MAX(M.PurchaseDate) AS InvoiceDate,
            'Multiple Vendors' AS VendorName,
            0 AS VendorLedgerId,
            ROW_NUMBER() OVER(ORDER BY D.ItemName) AS SlNo,
            ISNULL(D.ItemID, 0) AS ItemID,
            ISNULL(MAX(PS.BarCode), '') AS BarCode,
            ISNULL(D.ItemName, '') AS ItemName,
            ISNULL(D.Unit, '') AS Unit,
            '1' AS Packing,
            CAST(SUM(ISNULL(D.Qty, 0)) AS DECIMAL(18,2)) AS Qty,
            CAST(SUM(ISNULL(D.Free, 0)) AS DECIMAL(18,2)) AS Free,
            CAST(SUM(ISNULL(D.Qty, 0) + ISNULL(D.Free, 0)) AS DECIMAL(18,2)) AS TotalQty,
            CAST(CASE WHEN SUM(ISNULL(D.Qty, 0)) > 0 
                      THEN SUM(ISNULL(D.Qty, 0) * ISNULL(D.Cost, 0)) / SUM(ISNULL(D.Qty, 0)) 
                      ELSE MAX(ISNULL(D.Cost, 0)) 
                 END AS DECIMAL(18,2)) AS Cost,
            CAST(SUM(ISNULL(D.Qty, 0) * ISNULL(D.Cost, 0)) AS DECIMAL(18,2)) AS Amount,
            CAST(SUM(ISNULL(D.TaxAmt, 0)) AS DECIMAL(18,2)) AS TaxAmt,
            CAST(SUM((ISNULL(D.Qty, 0) * ISNULL(D.Cost, 0)) + ISNULL(D.TaxAmt, 0)) AS DECIMAL(18,2)) AS NetAmount,
            '' AS Paymode,
            '' AS BilledBy
        FROM dbo.PMaster M WITH (NOLOCK)
        INNER JOIN dbo.PDetails D WITH (NOLOCK)
            ON M.PurchaseNo = D.PurchaseNo
           AND M.BranchId = D.BranchID
           AND M.CompanyId = D.CompanyId
           AND M.FinYearId = D.FinYearId
        OUTER APPLY (
            SELECT TOP 1 ps.BarCode
            FROM dbo.PriceSettings ps WITH (NOLOCK)
            WHERE ps.ItemId = D.ItemID
              AND (@BranchId = 0 OR ps.BranchId = @BranchId)
            ORDER BY CASE WHEN ps.UnitId = D.UnitId THEN 0 WHEN ps.IsBaseUnit = 'Y' THEN 1 ELSE 2 END
        ) PS
        WHERE ISNULL(M.CancelFlag, 0) = 0
          AND (@IncludeBlack = 1 OR ISNULL(D.IsBlackItem, 0) = 0)
          AND (@CompanyId = 0 OR ISNULL(M.CompanyId, 0) = @CompanyId)
          AND (@BranchId = 0 OR ISNULL(M.BranchId, 0) = @BranchId)
          AND (@FinYearId = 0 OR ISNULL(M.FinYearId, 0) = @FinYearId)
          AND (@VendorLedgerId = 0 OR ISNULL(M.LedgerID, 0) = @VendorLedgerId)
          AND (@CleanSearch IS NULL OR D.ItemName LIKE '%' + @CleanSearch + '%' OR PS.BarCode LIKE '%' + @CleanSearch + '%')
          AND (
                @Mode = 'ALL'
                OR (@Mode = 'DATE_RANGE' AND @StartDate IS NOT NULL AND @EndDate IS NOT NULL
                    AND M.PurchaseDate >= CAST(@StartDate AS DATETIME)
                    AND M.PurchaseDate < DATEADD(DAY, 1, CAST(@EndDate AS DATETIME)))
                OR (@Mode = 'MONTH_WISE' AND (@Year <= 0 OR (M.PurchaseDate >= DATEFROMPARTS(CASE WHEN @Year > 0 THEN @Year ELSE 1900 END, CASE WHEN @Month > 0 THEN @Month ELSE 1 END, 1)
                    AND M.PurchaseDate < CASE WHEN @Month > 0 THEN DATEADD(MONTH, 1, DATEFROMPARTS(CASE WHEN @Year > 0 THEN @Year ELSE 1900 END, @Month, 1)) ELSE DATEFROMPARTS(CASE WHEN @Year > 0 THEN @Year + 1 ELSE 9999 END, 1, 1) END)))
                OR (@Mode = 'YEAR_WISE' AND (@Year <= 0 OR (M.PurchaseDate >= DATEFROMPARTS(CASE WHEN @Year > 0 THEN @Year ELSE 1900 END, 1, 1) AND M.PurchaseDate < DATEFROMPARTS(CASE WHEN @Year > 0 THEN @Year + 1 ELSE 9999 END, 1, 1))))
              )
        GROUP BY D.ItemID, D.ItemName, D.Unit
        ORDER BY D.ItemName ASC;
    END
END
GO

-- 7. Vendor Purchase Report
ALTER PROC [dbo].[POS_VendorPurchaseReport]
(
    @Mode varchar(20) = 'VENDOR',
    @FromDate datetime,
    @ToDate datetime,
    @VendorLedgerId int = 0,
    @ItemId int = 0,
    @CompanyId int = 0,
    @BranchId int = 0,
    @FinYearId int = 0,
    @IncludeBlack bit = 0
)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @ExclusiveToDate datetime = DATEADD(DAY, 1, CAST(@ToDate AS date));
    DECLARE @ReportMode varchar(20) = UPPER(ISNULL(@Mode, 'VENDOR'));

    IF (@ReportMode = 'ITEM')
    BEGIN
        SELECT
            ROW_NUMBER() OVER (ORDER BY PM.PurchaseDate DESC, PM.PurchaseNo DESC, PD.SlNo DESC) AS [Rank],
            PM.VendorName AS Vendor,
            PM.PurchaseDate,
            PM.InvoiceDate,
            PM.PurchaseNo,
            'GRN-' + CONVERT(varchar(30), PM.PurchaseNo) AS GRNNumber,
            ISNULL(NULLIF(PD.ItemName, ''), IM.Description) AS ItemName,
            CAST(ISNULL(PD.Qty, 0) AS decimal(18, 2)) AS Qty,
            CAST(ISNULL(PD.Cost, 0) AS decimal(18, 2)) AS Price,
            CAST(CASE WHEN PD.TaxType = 'I'
                THEN (ISNULL(PD.Cost, 0) * ISNULL(PD.Qty, 0)) - ISNULL(PD.TaxAmt, 0) - ISNULL(PD.CessAmt, 0)
                ELSE ISNULL(PD.Cost, 0) * ISNULL(PD.Qty, 0)
            END AS decimal(18, 2)) AS Amount
        FROM PMaster PM
        INNER JOIN PDetails PD ON PD.PurchaseNo = PM.PurchaseNo
            AND PD.CompanyId = PM.CompanyId
            AND PD.BranchID = PM.BranchId
            AND PD.FinYearId = PM.FinYearId
        LEFT JOIN ItemMaster IM ON IM.ItemId = PD.ItemID
        WHERE ISNULL(PM.CancelFlag, 0) = 0
          AND (@IncludeBlack = 1 OR ISNULL(PD.IsBlackItem, 0) = 0)
          AND (@CompanyId = 0 OR PM.CompanyId = @CompanyId)
          AND (@BranchId = 0 OR PM.BranchId = @BranchId)
          AND (@FinYearId = 0 OR PM.FinYearId = @FinYearId)
          AND (@VendorLedgerId = 0 OR PM.LedgerID = @VendorLedgerId)
          AND (@ItemId = 0 OR PD.ItemID = @ItemId)
          AND PM.PurchaseDate >= CAST(@FromDate AS date)
          AND PM.PurchaseDate < @ExclusiveToDate
        ORDER BY PM.PurchaseDate DESC, PM.PurchaseNo DESC, PD.SlNo DESC;

        RETURN;
    END

    SELECT
        ROW_NUMBER() OVER (ORDER BY PM.PurchaseDate DESC, PM.PurchaseNo DESC, PD.SlNo DESC) AS [Rank],
        PM.PurchaseDate,
        PM.InvoiceDate,
        PM.PurchaseNo,
        'GRN-' + CONVERT(varchar(30), PM.PurchaseNo) AS GRNNumber,
        PM.InvoiceNo,
        PM.VendorName AS Vendor,
        ISNULL(NULLIF(PD.ItemName, ''), IM.Description) AS ItemName,
        CAST(ISNULL(PD.Qty, 0) AS decimal(18, 2)) AS Qty,
        CAST(ISNULL(PD.Cost, 0) AS decimal(18, 2)) AS Price,
        CAST(CASE WHEN PD.TaxType = 'I'
            THEN (ISNULL(PD.Cost, 0) * ISNULL(PD.Qty, 0)) - ISNULL(PD.TaxAmt, 0) - ISNULL(PD.CessAmt, 0)
            ELSE ISNULL(PD.Cost, 0) * ISNULL(PD.Qty, 0)
        END AS decimal(18, 2)) AS TotalAmount
    FROM PMaster PM
    INNER JOIN PDetails PD ON PD.PurchaseNo = PM.PurchaseNo
        AND PD.CompanyId = PM.CompanyId
        AND PD.BranchID = PM.BranchId
        AND PD.FinYearId = PM.FinYearId
    LEFT JOIN ItemMaster IM ON IM.ItemId = PD.ItemID
    WHERE ISNULL(PM.CancelFlag, 0) = 0
      AND (@IncludeBlack = 1 OR ISNULL(PD.IsBlackItem, 0) = 0)
      AND (@CompanyId = 0 OR PM.CompanyId = @CompanyId)
      AND (@BranchId = 0 OR PM.BranchId = @BranchId)
      AND (@FinYearId = 0 OR PM.FinYearId = @FinYearId)
      AND (@VendorLedgerId = 0 OR PM.LedgerID = @VendorLedgerId)
      AND (@ItemId = 0 OR PD.ItemID = @ItemId)
      AND PM.PurchaseDate >= CAST(@FromDate AS date)
      AND PM.PurchaseDate < @ExclusiveToDate
    ORDER BY PM.PurchaseDate DESC, PM.PurchaseNo DESC, PD.SlNo DESC;
END
GO

-- 8. Purchase Audit Reports
ALTER PROC [dbo].[_Purchase_Audit_Reports]
(
@BranchId int  = NULL,
@Fromdate date  = NULL,
@Todate date  = NULL,
@FinYearId int = NULL,
@CompanyId int = NULL,
@_Operation varchar(50) = NULL,
@IncludeBlack bit = 0
)
AS
BEGIN
IF(@_Operation = 'GetVendorPurchase')
	BEGIN 
			SELECT  PM.PurchaseDate,PM.PurchaseNo,PM.InvoiceNo,VendorName,COUNT(PD.ItemName)  AS  PurchasedItemCount,PayMode,GrandTotal,PayedAmount FROM PMaster AS PM 
			LEFT JOIN PDetails AS PD ON PM.PurchaseNo = PD.PurchaseNo
			WHERE CAST(PM.PurchaseDate AS date) between CAST(@Fromdate as date ) and cast(@Todate AS date)
			  AND (@IncludeBlack = 1 OR ISNULL(PD.IsBlackItem, 0) = 0)
			GROUP BY PM.PurchaseDate,PM.PurchaseNo,VendorName,PayMode,PayedAmount,PM.InvoiceNo,GrandTotal
	END
ELSE IF(@_Operation='VendorBasedItem')	
BEGIN	
SELECT
	pd.PurchaseNo as PurchaseNo ,
	Pd.PurchaseDate as PurchaseDate ,
	Gp.GroupName as GroupName,
	Cat.CategoryName as CategoryName ,
	Pd.ItemName as ItemName ,
	isnull(ps.BarCode,'') as BarCode,
	pd.Unit as Unit,
	pd.qty as Qty,
	pd.Cost as Cost,
	pm.InvoiceNo as InvoiceNo,
	pm.VendorName as VendorName ,
	pm.Paymode as Paymode ,
	Pm.GrandTotal as GrandTotal,
	Pm.PayedAmount as PayedAmount
	FROM PMaster as Pm
	left join PDetails as Pd on(Pm.PurchaseNo=Pd.PurchaseNo)
	left join ItemMaster as Im on(Pd.ItemID=Im.ItemId)
	left join [Group] as Gp on(Im.GroupId=Gp.Id)
	left join Category as Cat on(Im.CategoryId=Cat.Id)
	left join pricesettings as ps on(Pd.ItemID=ps.ItemId)and (pd.UnitId=ps.UnitId)
	where cast(Pd.PurchaseDate as date) between cast(@Fromdate as date) and cast(@Todate as date) and pm.CancelFlag=0
	  AND (@IncludeBlack = 1 OR ISNULL(pd.IsBlackItem, 0) = 0)
	order by pd.PurchaseDate
END
ELSE IF(@_Operation='PurchaseGroupWise')
BEGIN
	select 
	isnull(Gp.GroupName,'') as GroupName ,
	isnull(Cat.CategoryName,'') as CategoryName ,
	isnull(Brnd.BrandName,'') as BrandName,
	isnull(Pd.PurchaseDate,'') as PurchaseDate ,
	isnull(pd.PurchaseNo,0) as PurchaseNo ,
	isnull(pd.InvoiceNo,'') as InvoiceNo,
	isnull(pd.ItemID,0) as ItemID,
	isnull(ps.BarCode,'') as BarCode,
	isnull(pd.ItemName,'') as ItemName ,
	isnull(pd.Unit,'') as Unit ,
	isnull(pd.Packing,0) as Packing ,
	isnull(pd.Qty,0) as Qty,
	isnull(pd.Cost,0) as Cost,
	isnull(isnull(pd.Qty,0)*isnull(pd.Cost,0),0) as TotalAmount
	from PDetails as Pd
	left join PMaster as Pm on(Pd.PurchaseNo=Pm.PurchaseNo)
	left join ItemMaster as Im on(Pd.ItemID=Im.ItemId)
	left join [Group] as Gp on(Im.GroupId=Gp.Id)
	left join Category as Cat on(Im.CategoryId=Cat.Id)
	left join Brands as Brnd on(Im.BrandId=Brnd.Id)
	left join pricesettings as ps on(Pd.ItemID=ps.ItemId)and (pd.UnitId=ps.UnitId)
	where cast(Pd.PurchaseDate as date) between cast(@Fromdate as date) and cast(@Todate as date) and Pm.CancelFlag=0
	  AND (@IncludeBlack = 1 OR ISNULL(pd.IsBlackItem, 0) = 0)
	order by Pd.PurchaseDate
END
ELSE IF(@_Operation='PurchaseSummary')
BEGIN
	select 
	Pm.PurchaseNo as PurchaseNo,
	Pm.PurchaseDate as PurchaseDate,
	Pm.InvoiceNo as InoviceNo,
	Pm.InvoiceDate as InoviceDate,
	pm.VendorName as VendorName,
	pm.Paymode as PayMode,
	Pm.GrandTotal as GrandTotal,
	Pm.PayedAmount as PayedAmount,
	Pm.BilledBy as BilledBy 
	from PMaster  as Pm
	left join PDetails as Pd on(Pm.PurchaseNo=Pd.PurchaseNo AND Pm.BranchId=Pd.BranchID)
	where pm.PurchaseDate >= CAST(@Fromdate AS DATETIME) AND pm.PurchaseDate < DATEADD(DAY, 1, CAST(@Todate AS DATETIME))
	  AND (@BranchId IS NULL OR @BranchId <= 0 OR pm.BranchId = @BranchId)
	  AND pm.CancelFlag=0
	  AND (@IncludeBlack = 1 OR ISNULL(pd.IsBlackItem, 0) = 0)
END
END
GO

-- 9. Fast 1-call Purchase Details Report (eliminates N+1 per-bill queries)
IF OBJECT_ID('dbo.POS_PurchaseDetailsReport_Fast', 'P') IS NULL
    EXEC('CREATE PROCEDURE dbo.POS_PurchaseDetailsReport_Fast AS BEGIN SET NOCOUNT ON; END');
GO

ALTER PROCEDURE [dbo].[POS_PurchaseDetailsReport_Fast]
(
    @FromDate DATETIME,
    @ToDate DATETIME,
    @BranchId INT = 0,
    @IncludeBlack BIT = 0
)
AS
BEGIN
    SET NOCOUNT ON;

    -- 1. Master bills in date range
    SELECT
        pm.PurchaseNo,
        pm.PurchaseDate,
        ISNULL(pm.InvoiceNo, '') AS InvoiceNo,
        ISNULL(pm.InvoiceDate, pm.PurchaseDate) AS InvoiceDate,
        ISNULL(pm.VendorName, '') AS VendorName,
        ISNULL(pm.Paymode, '') AS Paymode,
        CAST(CASE WHEN @IncludeBlack = 1 THEN ISNULL(pm.SubTotal, 0)
                  ELSE CASE WHEN ISNULL(pm.SubTotal, 0) - ISNULL(blk.BlackAmt, 0) < 0 THEN 0
                            ELSE ISNULL(pm.SubTotal, 0) - ISNULL(blk.BlackAmt, 0) END
             END AS FLOAT) AS SubTotal,
        CAST(CASE WHEN @IncludeBlack = 1 THEN ISNULL(pm.GrandTotal, 0)
                  ELSE CASE WHEN ISNULL(pm.GrandTotal, 0) - ISNULL(blk.BlackAmt, 0) - ISNULL(blk.BlackTax, 0) < 0 THEN 0
                            ELSE ISNULL(pm.GrandTotal, 0) - ISNULL(blk.BlackAmt, 0) - ISNULL(blk.BlackTax, 0) END
             END AS FLOAT) AS GrandTotal,
        ISNULL(pm.PayedAmount, 0) AS PayedAmount,
        ISNULL(pm.BilledBy, '') AS BilledBy
    INTO #PMasterFiltered
    FROM dbo.PMaster pm WITH (NOLOCK)
    OUTER APPLY (
        SELECT
            SUM(CASE WHEN ISNULL(pd.IsBlackItem, 0) = 1 THEN 0 ELSE 1 END) AS NormalCount,
            SUM(CASE WHEN ISNULL(pd.IsBlackItem, 0) = 1 THEN ISNULL(pd.Qty, 0) * ISNULL(pd.Packing, 1) * ISNULL(pd.Cost, 0) ELSE 0 END) AS BlackAmt,
            SUM(CASE WHEN ISNULL(pd.IsBlackItem, 0) = 1 AND ISNULL(pd.TaxType, '') <> 'I' THEN ISNULL(pd.TaxAmt, 0) + ISNULL(pd.CessAmt, 0) ELSE 0 END) AS BlackTax
        FROM dbo.PDetails pd WITH (NOLOCK)
        WHERE pd.PurchaseNo = pm.PurchaseNo
          AND pd.BranchID = pm.BranchId
    ) blk
    WHERE pm.PurchaseDate >= @FromDate
      AND pm.PurchaseDate <= @ToDate
      AND (@BranchId <= 0 OR pm.BranchId = @BranchId)
      AND ISNULL(pm.CancelFlag, 0) = 0
      AND (@IncludeBlack = 1 OR ISNULL(blk.NormalCount, 0) > 0);

    SELECT * FROM #PMasterFiltered ORDER BY PurchaseDate DESC, PurchaseNo DESC;

    -- 2. All detail lines for those bills in ONE query
    SELECT
        pd.PurchaseNo,
        pd.SlNo,
        ISNULL(pd.ItemName, '') AS ItemName,
        ISNULL(ps.BarCode, '') AS BarCode,
        ISNULL(pd.Unit, '') AS Unit,
        CAST(ISNULL(pd.Packing, 1) AS VARCHAR(50)) AS Packing,
        ISNULL(pd.Qty, 0) AS Qty,
        ISNULL(pd.Cost, 0) AS Cost,
        (ISNULL(pd.Qty, 0) * ISNULL(pd.Packing, 1) * ISNULL(pd.Cost, 0)) AS Amount,
        ISNULL(pd.Free, 0) AS Free
    FROM dbo.PDetails pd WITH (NOLOCK)
    INNER JOIN #PMasterFiltered m ON m.PurchaseNo = pd.PurchaseNo
    OUTER APPLY (
        SELECT TOP 1 BarCode
        FROM dbo.PriceSettings WITH (NOLOCK)
        WHERE ItemId = pd.ItemID
          AND UnitId = pd.UnitId
          AND (@BranchId <= 0 OR BranchId = @BranchId)
    ) ps
    WHERE (@IncludeBlack = 1 OR ISNULL(pd.IsBlackItem, 0) = 0)
    ORDER BY pd.PurchaseNo DESC, pd.SlNo ASC;

    DROP TABLE #PMasterFiltered;
END
GO
