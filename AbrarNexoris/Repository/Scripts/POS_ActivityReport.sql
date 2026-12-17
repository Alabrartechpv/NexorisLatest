-- Install POS_ActivityCapture.sql and POS_ActivityReportGrouping.sql before this procedure.
IF OBJECT_ID(N'dbo.POS_RequireActivityAdministrator', N'P') IS NULL
    EXEC(N'CREATE PROCEDURE dbo.POS_RequireActivityAdministrator AS RETURN 0;');
GO
ALTER PROCEDURE dbo.POS_RequireActivityAdministrator @CompanyId int
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Context varbinary(128) = CONTEXT_INFO();
    IF SUBSTRING(@Context, 1, 4) = 0x504F5341
       AND CONVERT(int, SUBSTRING(@Context, 5, 4)) = @CompanyId
       AND EXISTS
       (
           SELECT 1 FROM dbo.Users u
           WHERE u.UserId = CONVERT(int, SUBSTRING(@Context, 17, 4))
             AND u.CompanyId = @CompanyId AND ISNULL(u.IsDelete, 0) = 0
             AND (EXISTS (SELECT 1 FROM dbo.Roles r WHERE r.UserLevelId = u.UserLevelId
                            AND r.IsActive = 1 AND r.RoleName IN (N'Admin', N'Administrator'))
                  OR EXISTS (SELECT 1 FROM dbo.UserLevel l WHERE l.UserLevelId = u.UserLevelId
                               AND l.UserLevel IN (N'Admin', N'Administrator')))
       )
        RETURN 0;
    RAISERROR('The Activity Report requires an administrator for the current company.', 16, 1);
    RETURN 1;
END;
GO

IF OBJECT_ID(N'dbo.POS_ActivityReport', N'P') IS NULL
    EXEC(N'CREATE PROCEDURE dbo.POS_ActivityReport AS RETURN 0;');
GO
ALTER PROCEDURE dbo.POS_ActivityReport
    @CompanyId int,
    @FromDate date,
    @ToDate date,
    @BranchId int = NULL,
    @UserName nvarchar(128) = NULL,
    @CounterName nvarchar(128) = NULL,
    @Category nvarchar(24) = NULL,
    @Search nvarchar(200) = NULL,
    @ActionType nvarchar(100) = NULL,
    @AsOfNow bit = 0,
    @IncludeDetailKeys bit = 0,
    @IncludeGroupedDetails bit = 0,
    @CompactSnapshots bit = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Access int;
    EXEC @Access = dbo.POS_RequireActivityAdministrator @CompanyId;
    IF @Access <> 0 RETURN;
    IF ISNULL(@CompanyId, 0) <= 0 OR @FromDate IS NULL OR @ToDate IS NULL OR @ToDate < @FromDate
    BEGIN
        RAISERROR('Select a valid company and date range.',16,1);
        RETURN;
    END;

    DECLARE @ToExclusive datetime2(3) = CASE WHEN @ToDate < '99991231'
        THEN DATEADD(day, 1, CONVERT(datetime2(3), @ToDate)) ELSE CONVERT(datetime2(3), '9999-12-31T23:59:59.999') END;
    DECLARE @Now datetime2(3) = SYSDATETIME();
    IF @AsOfNow = 1 AND @Now < @ToExclusive
        SET @ToExclusive = @Now;

    DECLARE @LegacyTo datetime2(3) = @ToExclusive;
    SELECT @LegacyTo = CASE WHEN InstalledOn < @ToExclusive THEN InstalledOn ELSE @ToExclusive END
        FROM dbo.POS_ActivityCaptureInstallation;
    DECLARE @Filter nvarchar(410) = N'%' + REPLACE(REPLACE(REPLACE(REPLACE(@Search, N'~', N'~~'),
        N'%', N'~%'), N'_', N'~_'), N'[', N'~[') + N'%';

    -- Startup rewrites the form and role catalogs. Discard unchanged images
    -- before matching statements across the requested date range.
    SELECT a.*, a.EventId AS AnchorId
    INTO #ActivityImages
    FROM dbo.POS_ActivityChange a
    WHERE a.ActivityDate >= @FromDate AND a.ActivityDate < @ToExclusive
      AND a.Category IN (N'Transaction',N'Payment',N'Master',N'Detail',N'User',N'Counter')
      AND a.SourceTable<>N'CounterSessions'
      AND (@BranchId IS NULL OR a.BranchId = @BranchId)
      AND (a.CompanyId = @CompanyId OR (a.CompanyId IS NULL AND
            (a.BranchId IS NULL OR EXISTS (SELECT 1 FROM dbo.Branches b WHERE b.Id = a.BranchId AND b.CompanyId = @CompanyId))));
    CREATE UNIQUE CLUSTERED INDEX IX_ActivityImages_Event ON #ActivityImages(EventId);
    CREATE INDEX IX_ActivityImages_Statement ON #ActivityImages(SourceTable, WriteStatementId, ActivityDate, DocumentNo, RowVersion);

    DELETE a
    FROM #ActivityImages a
    WHERE a.SourceTable IN (N'Forms', N'Roles') AND a.ActionType=N'UPDATE'
      AND EXISTS
      (
          SELECT 1 FROM #ActivityImages paired
          WHERE paired.SourceTable=a.SourceTable AND paired.ActivityDate=a.ActivityDate
            AND paired.DocumentNo=a.DocumentNo AND paired.ActionType=a.ActionType
            AND (paired.WriteStatementId=a.WriteStatementId OR
                 (paired.WriteStatementId IS NULL AND a.WriteStatementId IS NULL))
            AND paired.RowVersion<>a.RowVersion
            AND paired.Details COLLATE Latin1_General_100_BIN2=a.Details COLLATE Latin1_General_100_BIN2
      );

    EXEC dbo.POS_GroupActivityReportChanges;
    CREATE INDEX IX_ActivityImages_Anchor ON #ActivityImages(AnchorId, SourceTable, RowVersion);

    ;WITH Events (ActivityDate, CompanyId, BranchId, FinYearId, UserId, UserName, CounterId, CounterName,
        Category, Module, ActionType, DocumentNo, RowVersion, Amount, Source, Details) AS
    (
    SELECT CreatedOn, CompanyId, BranchId, FinYearId, UserId, UserName, CounterId, CounterName,
        N'Transaction', CONVERT(nvarchar(100), N'Sales Invoice'), ActivityType, CONVERT(nvarchar(100), TransactionNo), CAST(NULL AS varchar(6)),
        NetAmount, CONVERT(nvarchar(128), N'Activity log'), CONCAT(NULLIF(InvoiceNo, ''), CASE WHEN NULLIF(PartyName, '') IS NOT NULL THEN N' | ' + PartyName END,
            CASE WHEN NULLIF(PaymentMode, '') IS NOT NULL THEN N' | ' + PaymentMode END,
            CASE WHEN NULLIF(ActivityDetails, '') IS NOT NULL THEN N' | ' + CONVERT(nvarchar(max), ActivityDetails) END)
    FROM dbo.SalesActivityLog WHERE CompanyId = @CompanyId AND CreatedOn >= @FromDate AND CreatedOn < @ToExclusive
    UNION ALL
    SELECT CreatedOn, CompanyId, BranchId, FinYearId, UserId, UserName, CounterId, CounterName,
        N'Transaction', N'Purchase Invoice', ActivityType, CONVERT(nvarchar(100), TransactionNo), NULL,
        NetAmount, N'Activity log', CONCAT(NULLIF(InvoiceNo, ''), CASE WHEN NULLIF(PartyName, '') IS NOT NULL THEN N' | ' + PartyName END,
            CASE WHEN NULLIF(PaymentMode, '') IS NOT NULL THEN N' | ' + PaymentMode END,
            CASE WHEN NULLIF(ActivityDetails, '') IS NOT NULL THEN N' | ' + CONVERT(nvarchar(max), ActivityDetails) END)
    FROM dbo.PurchaseActivityLog WHERE CompanyId = @CompanyId AND CreatedOn >= @FromDate AND CreatedOn < @ToExclusive
    UNION ALL
    SELECT CreatedOn, CompanyId, BranchId, FinYearId, UserId, UserName, CounterId, CounterName,
        N'Transaction', N'Sales Return', ActivityType, CONVERT(nvarchar(100), TransactionNo), NULL,
        NetAmount, N'Activity log', CONCAT(NULLIF(InvoiceNo, ''), CASE WHEN NULLIF(PartyName, '') IS NOT NULL THEN N' | ' + PartyName END,
            CASE WHEN NULLIF(PaymentMode, '') IS NOT NULL THEN N' | ' + PaymentMode END,
            CASE WHEN NULLIF(ActivityDetails, '') IS NOT NULL THEN N' | ' + CONVERT(nvarchar(max), ActivityDetails) END)
    FROM dbo.SalesReturnActivityLog WHERE CompanyId = @CompanyId AND CreatedOn >= @FromDate AND CreatedOn < @ToExclusive
    UNION ALL
    SELECT CreatedOn, CompanyId, BranchId, FinYearId, UserId, UserName, CounterId, CounterName,
        N'Transaction', N'Purchase Return', ActivityType, CONVERT(nvarchar(100), TransactionNo), NULL,
        NetAmount, N'Activity log', CONCAT(NULLIF(InvoiceNo, ''), CASE WHEN NULLIF(PartyName, '') IS NOT NULL THEN N' | ' + PartyName END,
            CASE WHEN NULLIF(PaymentMode, '') IS NOT NULL THEN N' | ' + PaymentMode END,
            CASE WHEN NULLIF(ActivityDetails, '') IS NOT NULL THEN N' | ' + CONVERT(nvarchar(max), ActivityDetails) END)
    FROM dbo.PurchaseReturnActivityLog WHERE CompanyId = @CompanyId AND CreatedOn >= @FromDate AND CreatedOn < @ToExclusive
    UNION ALL
    SELECT CreatedOn, CompanyId, BranchId, FinYearId, UserId, UserName, CounterId, CounterName,
        N'Transaction', N'Stock Adjustment', ActivityType, CONVERT(nvarchar(100), TransactionNo), NULL,
        NetAmount, N'Activity log', CONCAT(NULLIF(InvoiceNo, ''), CASE WHEN NULLIF(PartyName, '') IS NOT NULL THEN N' | ' + PartyName END,
            CASE WHEN NULLIF(PaymentMode, '') IS NOT NULL THEN N' | ' + PaymentMode END,
            CASE WHEN NULLIF(ActivityDetails, '') IS NOT NULL THEN N' | ' + CONVERT(nvarchar(max), ActivityDetails) END)
    FROM dbo.StockAdjustmentActivityLog WHERE CompanyId = @CompanyId AND CreatedOn >= @FromDate AND CreatedOn < @ToExclusive
    UNION ALL
    SELECT CreatedOn, CompanyId, BranchId, FinYearId, UserId, UserName, CounterId, CounterName,
        N'Master', N'Item Master', ActivityType, CONVERT(nvarchar(100), ItemNo), NULL, NULL,
        N'Item activity log', CONCAT(ItemName, CASE WHEN NULLIF(Barcode, '') IS NOT NULL THEN N' | ' + Barcode END,
            CASE WHEN NULLIF(ActivityDetails, '') IS NOT NULL THEN N' | ' + CONVERT(nvarchar(max), ActivityDetails) END)
    FROM dbo.ItemActivityLog WHERE CompanyId = @CompanyId AND CreatedOn >= @FromDate AND CreatedOn < @ToExclusive
    UNION ALL
    SELECT CreatedOn, CompanyId, BranchId, FinYearId, UserId, UserName, CounterId, CounterName,
        N'User', COALESCE(NULLIF(FormName, ''), N'User Session'), ActivityType,
        CONVERT(nvarchar(100), SessionId), NULL, NULL, N'User activity log', LEFT(ActivityDetails, 4000)
    FROM dbo.UserActivityLog WHERE CompanyId = @CompanyId AND CreatedOn >= @FromDate AND CreatedOn < @ToExclusive
      AND (ActivityType IN (N'FormEntry',N'Login',N'Logout') OR COALESCE(FormName,N'') NOT IN
          (N'frmItemMasterNew',N'FrmPurchase',N'frmSalesInvoice',N'frmPurchaseReturn',N'frmSalesReturn',N'Transaction'))
    UNION ALL
    SELECT ActionDate, u.CompanyID, u.BranchID, NULL, u.UserID, u.UserName, NULL, NULL,
        N'User', FormName, ActionType, DocumentNo, NULL, NULL, N'Audit trail', LEFT(Remarks, 4000)
    FROM dbo.tblAuditTrail t JOIN dbo.Users u ON u.UserID = t.UserID
    WHERE u.CompanyID = @CompanyId AND ActionDate >= @FromDate AND ActionDate < @ToExclusive
    UNION ALL
    SELECT DeletedDate, CompanyId, BranchId, FinYearId, NULL, DeletedBy, NULL, Counter,
        N'Payment', CASE UPPER(LTRIM(RTRIM(VoucherType)))
            WHEN 'GENPAY' THEN N'General Payment' WHEN 'GERPAY' THEN N'General Payment'
            WHEN 'GENREC' THEN N'General Receipt' WHEN 'GENRECEIPT' THEN N'General Receipt'
            WHEN 'GENRECIEPT' THEN N'General Receipt' WHEN 'VENDPAY' THEN N'Vendor Payment'
            WHEN 'CUSTRCPT' THEN N'Customer Receipt' ELSE VoucherType END,
        N'DELETE', CONVERT(nvarchar(100), VoucherId), NULL, Amount, N'Voucher deletion audit',
        CONCAT(RefNo, CASE WHEN NULLIF(PartyName, '') IS NOT NULL THEN N' | ' + PartyName END,
            CASE WHEN DocDate IS NOT NULL THEN N' | Document date: ' + CONVERT(nvarchar(24), DocDate, 120) END,
            CASE WHEN NULLIF(Narration, '') IS NOT NULL THEN N' | ' + CONVERT(nvarchar(max), Narration) END)
    FROM dbo.VoucherDeletionAudit WHERE CompanyId = @CompanyId AND DeletedDate >= @FromDate AND DeletedDate < @ToExclusive
    UNION ALL
    SELECT d.ActivityDate, CompanyID, BranchID, NULL, NULL, DeletedBy, NULL, NULL,
        N'Master', N'Ledger Master', N'DELETE', CONVERT(nvarchar(100), LedgerID), NULL, NULL,
        N'Ledger deletion archive', LedgerName
    FROM dbo.LedgerDeletionArchive a
    CROSS APPLY (VALUES (DATEADD(minute, DATEDIFF(minute, GETUTCDATE(), GETDATE()), a.DeletedAtUtc))) d(ActivityDate)
    WHERE CompanyID = @CompanyId AND d.ActivityDate >= @FromDate AND d.ActivityDate < @ToExclusive
    UNION ALL
    SELECT MAX(COALESCE(v.UserDate, v.VoucherDate)), v.CompanyId, v.BranchId, v.FinYearId,
        MAX(v.UserId), MAX(v.UserName), MAX(v.CounterId), NULL, N'Payment', m.Module,
        N'ON FILE', CONVERT(nvarchar(100), v.VoucherId), NULL,
        CASE WHEN SUM(COALESCE(v.Debit,0)) <> 0 THEN SUM(COALESCE(v.Debit,0)) ELSE SUM(COALESCE(v.Credit,0)) END,
        N'Voucher posting record', CONCAT(MAX(v.VoucherNumber), ' | ', MAX(v.Mode),
            CASE WHEN MAX(CONVERT(int,v.CancelFlag)) = 1 THEN ' | Currently cancelled' ELSE '' END)
    FROM dbo.Vouchers v
    CROSS APPLY (VALUES (CASE UPPER(LTRIM(RTRIM(v.VoucherType)))
        WHEN 'GENPAY' THEN N'General Payment' WHEN 'GERPAY' THEN N'General Payment'
        WHEN 'GENREC' THEN N'General Receipt' WHEN 'GENRECEIPT' THEN N'General Receipt'
        WHEN 'GENRECIEPT' THEN N'General Receipt' WHEN 'VENDPAY' THEN N'Vendor Payment'
        WHEN 'CUSTRCPT' THEN N'Customer Receipt' WHEN 'CUSTREC' THEN N'Customer Receipt'
        WHEN 'PURCHASE' THEN NULL WHEN 'SALES' THEN NULL WHEN 'PHYSICALSTOCK' THEN NULL
        ELSE NULLIF(v.VoucherType, '') END)) m(Module)
    WHERE v.CompanyId = @CompanyId AND m.Module IS NOT NULL
    GROUP BY v.CompanyId, v.BranchId, v.FinYearId, v.VoucherId, m.Module
    HAVING MAX(COALESCE(v.UserDate, v.VoucherDate)) >= @FromDate
       AND MAX(COALESCE(v.UserDate, v.VoucherDate)) < @LegacyTo
    UNION ALL
    SELECT BillDate, CompanyId, BranchId, FinYearId, UserId, NULL, CounterId, NULL,
        N'Transaction', N'Sales Invoice', N'ON FILE', CONVERT(nvarchar(100), BillNo), NULL,
        NetAmount, N'Document record', CONCAT(N'Bill date: ', CONVERT(nvarchar(24), BillDate, 120),
            CASE WHEN NULLIF(CustomerName, '') IS NOT NULL THEN N' | Customer: ' + CustomerName END,
            CASE WHEN NULLIF(PaymodeName, '') IS NOT NULL THEN N' | Payment: ' + PaymodeName END,
            CASE WHEN CancelFlag = 1 THEN N' | Currently cancelled' END)
    FROM dbo.SMaster m WHERE CompanyId = @CompanyId AND BillDate >= @FromDate AND BillDate < @LegacyTo
      AND NOT EXISTS (SELECT 1 FROM dbo.SalesActivityLog a
          WHERE a.CompanyId = m.CompanyId AND a.BranchId = m.BranchId AND a.FinYearId = m.FinYearId
            AND a.TransactionNo = m.BillNo AND a.ActivityType = 'SAVE')
    UNION ALL
    SELECT PurchaseDate, CompanyId, BranchId, FinYearId, UserId, UserName, NULL, NULL,
        N'Transaction', N'Purchase Invoice', N'ON FILE', CONVERT(nvarchar(100), PurchaseNo), NULL,
        GrandTotal, N'Document record', CONCAT(N'Purchase date: ', CONVERT(nvarchar(24), PurchaseDate, 120),
            CASE WHEN NULLIF(InvoiceNo, '') IS NOT NULL THEN N' | Invoice: ' + CONVERT(nvarchar(100), InvoiceNo) END,
            CASE WHEN NULLIF(VendorName, '') IS NOT NULL THEN N' | Vendor: ' + VendorName END,
            CASE WHEN CancelFlag = 1 THEN N' | Currently cancelled' END)
    FROM dbo.PMaster m WHERE CompanyId = @CompanyId AND PurchaseDate >= @FromDate AND PurchaseDate < @LegacyTo
      AND NOT EXISTS (SELECT 1 FROM dbo.PurchaseActivityLog a
          WHERE a.CompanyId = m.CompanyId AND a.BranchId = m.BranchId AND a.FinYearId = m.FinYearId
            AND a.TransactionNo = m.PurchaseNo AND a.ActivityType = 'SAVE')
    UNION ALL
    SELECT SReturnDate, CompanyId, BranchId, FinYearId, UserId, UserName, NULL, NULL,
        N'Transaction', N'Sales Return', N'ON FILE', CONVERT(nvarchar(100), SReturnNo), NULL,
        GrandTotal, N'Document record', CASE WHEN CancelFlag = 1 THEN N'Currently cancelled' END
    FROM dbo.SReturnMaster m WHERE CompanyId = @CompanyId AND SReturnDate >= @FromDate AND SReturnDate < @LegacyTo
      AND NOT EXISTS (SELECT 1 FROM dbo.SalesReturnActivityLog a
          WHERE a.CompanyId = m.CompanyId AND a.BranchId = m.BranchId AND a.FinYearId = m.FinYearId
            AND a.TransactionNo = m.SReturnNo AND a.ActivityType = 'SAVE')
    UNION ALL
    SELECT PReturnDate, CompanyId, BranchId, FinYearId, UserId, UserName, NULL, NULL,
        N'Transaction', N'Purchase Return', N'ON FILE', CONVERT(nvarchar(100), PReturnNo), NULL,
        GrandTotal, N'Document record', CASE WHEN CancelFlag = 1 THEN N'Currently cancelled' END
    FROM dbo.PReturnMaster m WHERE CompanyId = @CompanyId AND PReturnDate >= @FromDate AND PReturnDate < @LegacyTo
      AND NOT EXISTS (SELECT 1 FROM dbo.PurchaseReturnActivityLog a
          WHERE a.CompanyId = m.CompanyId AND a.BranchId = m.BranchId AND a.FinYearId = m.FinYearId
            AND a.TransactionNo = m.PReturnNo AND a.ActivityType = 'SAVE')
    UNION ALL
    SELECT StockAdjustmentDate, CompanyId, BranchId, FinYearId, UserId, NULL, NULL, NULL,
        N'Transaction', N'Stock Adjustment', N'ON FILE', CONVERT(nvarchar(100), StockAdjustmentNo), NULL,
        NULL, N'Document record', CASE WHEN CancelFlag = 1 THEN N'Currently cancelled' END
    FROM dbo.StockAdjustmentMaster m WHERE CompanyId = @CompanyId AND StockAdjustmentDate >= @FromDate AND StockAdjustmentDate < @LegacyTo
      AND NOT EXISTS (SELECT 1 FROM dbo.StockAdjustmentActivityLog a
          WHERE a.CompanyId = m.CompanyId AND a.BranchId = m.BranchId AND a.FinYearId = m.FinYearId
            AND a.TransactionNo = m.StockAdjustmentNo AND a.ActivityType = 'SAVE')
    UNION ALL
    SELECT VoucherDate, CompanyId, BranchId, NULL, UserId, NULL, NULL, NULL, N'Payment',
        N'Vendor Payment', N'ON FILE', CONVERT(nvarchar(100), COALESCE(NULLIF(VoucherId, 0), Id)),
        NULL, PaymentAmount, N'Document record', CASE WHEN CancelFlag = 1 THEN N'Currently cancelled' END
    FROM dbo.VendorPaymentMaster m WHERE CompanyId = @CompanyId AND VoucherDate >= @FromDate AND VoucherDate < @LegacyTo
      AND NOT EXISTS (SELECT 1 FROM dbo.Vouchers v
          WHERE v.CompanyId = m.CompanyId AND v.BranchId = m.BranchId AND v.VoucherId = m.VoucherId
            AND UPPER(LTRIM(RTRIM(v.VoucherType))) IN ('VENDPAY', 'VENDOR PAYMENT'))
    UNION ALL
    SELECT VoucherDate, CompanyId, BranchId, NULL, UserId, NULL, NULL, NULL, N'Payment',
        N'Customer Receipt', N'ON FILE', CONVERT(nvarchar(100), COALESCE(NULLIF(VoucherId, 0), Id)),
        NULL, ReceiptAmount, N'Document record', CASE WHEN CancelFlag = 1 THEN N'Currently cancelled' END
    FROM dbo.CustomerReceiptMaster m WHERE CompanyId = @CompanyId AND VoucherDate >= @FromDate AND VoucherDate < @LegacyTo
      AND NOT EXISTS (SELECT 1 FROM dbo.Vouchers v
          WHERE v.CompanyId = m.CompanyId AND v.BranchId = m.BranchId AND v.VoucherId = m.VoucherId
            AND UPPER(LTRIM(RTRIM(v.VoucherType))) IN ('CUSTRCPT', 'CUSTREC', 'CUSTOMER RECEIPT'))
    UNION ALL
    SELECT VoucherDate, CompanyId, BranchId, NULL, UserId, NULL, NULL, NULL, N'Payment',
        N'Credit Note', N'ON FILE', CONVERT(nvarchar(100), COALESCE(NULLIF(VoucherId, 0), Id)),
        NULL, CreditAmount, N'Document record', CASE WHEN CancelFlag = 1 THEN N'Currently cancelled' END
    FROM dbo.CreditNoteMaster m WHERE CompanyId = @CompanyId AND VoucherDate >= @FromDate AND VoucherDate < @LegacyTo
      AND NOT EXISTS (SELECT 1 FROM dbo.Vouchers v
          WHERE v.CompanyId = m.CompanyId AND v.BranchId = m.BranchId AND v.VoucherId = m.VoucherId
            AND UPPER(LTRIM(RTRIM(v.VoucherType))) IN ('CREDIT NOTE', 'CREDITNOTE'))
    UNION ALL
    SELECT VoucherDate, CompanyId, BranchId, NULL, UserId, NULL, NULL, NULL, N'Payment',
        N'Debit Note', N'ON FILE', CONVERT(nvarchar(100), COALESCE(NULLIF(VoucherId, 0), Id)),
        NULL, DebitAmount, N'Document record', CASE WHEN CancelFlag = 1 THEN N'Currently cancelled' END
    FROM dbo.DebitNoteMaster m WHERE CompanyId = @CompanyId AND VoucherDate >= @FromDate AND VoucherDate < @LegacyTo
      AND NOT EXISTS (SELECT 1 FROM dbo.Vouchers v
          WHERE v.CompanyId = m.CompanyId AND v.BranchId = m.BranchId AND v.VoucherId = m.VoucherId
            AND UPPER(LTRIM(RTRIM(v.VoucherType))) IN ('DEBIT NOTE', 'DEBITNOTE'))
    UNION ALL
    SELECT VoucherDate, CompanyId, BranchId, NULL, UserId, NULL, NULL, NULL, N'Payment',
        N'Transporter Receipt', N'ON FILE', CONVERT(nvarchar(100), Id), NULL, ReceiptAmount,
        N'Document record', CASE WHEN CancelFlag = 1 THEN N'Currently cancelled' END
    FROM dbo.TransporterReceiptMaster WHERE CompanyId = @CompanyId AND VoucherDate >= @FromDate AND VoucherDate < @LegacyTo
    UNION ALL
    SELECT ulog.DateAndTime, u.CompanyId, ulog.BranchId, NULL, ulog.UserId, u.UserName, NULL, NULL,
        N'User', N'User Log', ulog.Title, NULL, NULL, NULL, N'User log', LEFT(ulog.Message, 4000)
    FROM dbo.UserLog ulog JOIN dbo.Users u ON u.UserId = ulog.UserId
    WHERE u.CompanyId = @CompanyId AND ulog.DateAndTime >= @FromDate AND ulog.DateAndTime < @ToExclusive
    UNION ALL
    SELECT PODate, CompanyId, BranchId, FinYearId, TRY_CONVERT(int, UserId), UserName,
        NULL, NULL, N'Transaction', N'Purchase Order', N'ON FILE', CONVERT(nvarchar(100), PONo), NULL,
        GrandTotal, N'Document record', CASE WHEN CancelFlag = 1 THEN N'Currently cancelled or deleted' END
    FROM dbo.POrderMaster WHERE CompanyId = @CompanyId AND PODate >= @FromDate AND PODate < @LegacyTo
    UNION ALL
    SELECT OrderDate, CompanyId, BranchId, FinYearId, TRY_CONVERT(int, UserId), NULL,
        CounterId, NULL, N'Transaction', N'Sales Order', N'ON FILE', CONVERT(nvarchar(100), OrderNo), NULL,
        NetAmount, N'Document record', CASE WHEN CancelFlag = 1 THEN N'Currently cancelled or deleted' END
    FROM dbo.SOrderMaster WHERE CompanyId = @CompanyId AND OrderDate >= @FromDate AND OrderDate < @LegacyTo
    UNION ALL
    SELECT QuotationDate, CompanyId, BranchId, FinYearId, TRY_CONVERT(int, NULL), NULL,
        CounterId, NULL, N'Transaction', N'Quotation', N'ON FILE', CONVERT(nvarchar(100), QuotationNo), NULL,
        NetAmount, N'Document record', CASE WHEN CancelFlag = 1 THEN N'Currently cancelled or deleted' END
    FROM dbo.QuotationMaster WHERE CompanyId = @CompanyId AND QuotationDate >= @FromDate AND QuotationDate < @LegacyTo
    UNION ALL
    SELECT DeliveryDate, CompanyId, BranchId, FinYearId, TRY_CONVERT(int, NULL), NULL,
        CounterId, NULL, N'Transaction', N'Delivery Order', N'ON FILE', CONVERT(nvarchar(100), DeliveryNo), NULL,
        NetAmount, N'Document record', CASE WHEN CancelFlag = 1 THEN N'Currently cancelled or deleted' END
    FROM dbo.DeliveryOrderMaster WHERE CompanyId = @CompanyId AND DeliveryDate >= @FromDate AND DeliveryDate < @LegacyTo
    UNION ALL
    SELECT TransferDate, CompanyId, SourceId, FinYearId, TRY_CONVERT(int, UserId), NULL,
        NULL, NULL, N'Transaction', N'Stock Transfer', N'ON FILE', CONVERT(nvarchar(100), StkTrNo), NULL,
        TotalAmount, N'Document record', CASE WHEN CancelFlag = 1 THEN N'Currently cancelled or deleted' END
    FROM dbo.StockTransferMaster WHERE CompanyId = @CompanyId AND TransferDate >= @FromDate AND TransferDate < @LegacyTo
    UNION ALL
    SELECT BillDate, CompanyId, BranchId, FinYearId, TRY_CONVERT(int, NULL), NULL,
        CounterId, NULL, N'Transaction', N'Held Bill', N'ON FILE', CONVERT(nvarchar(100), BillNo), NULL,
        NetAmount, N'Document record', CASE WHEN CancelFlag = 1 THEN N'Currently cancelled or deleted' END
    FROM dbo.SMasterHold WHERE CompanyId = @CompanyId AND BillDate >= @FromDate AND BillDate < @LegacyTo
    UNION ALL
    SELECT RequestedOnDate, CompanyId, RequestedByBranchId, FinYearId, TRY_CONVERT(int, RequestedByUserId), NULL,
        NULL, NULL, N'Transaction', N'Office Supplies', N'ON FILE', CONVERT(nvarchar(100), OfficeSupplyNo), NULL,
        TotalAmount, N'Document record', CASE WHEN CancelFlag = 1 THEN N'Currently cancelled or deleted' END
    FROM dbo.OfficeSuppliesMaster WHERE CompanyId = @CompanyId AND RequestedOnDate >= @FromDate AND RequestedOnDate < @LegacyTo
    UNION ALL
    SELECT [Date], CompanyId, BranchId, FinYearId, TRY_CONVERT(int, UserId), NULL,
        NULL, NULL, N'Transaction', N'Office Supplies Withdrawal', N'ON FILE', CONVERT(nvarchar(100), OfficeSupplyNo), NULL,
        TotalAmount, N'Document record', CASE WHEN CancelFlag = 1 THEN N'Currently cancelled or deleted' END
    FROM dbo.OfficeSuppliesWithdrawMaster WHERE CompanyId = @CompanyId AND [Date] >= @FromDate AND [Date] < @LegacyTo
    UNION ALL
    SELECT CreatedDate, CompanyId, BranchId, FinYearId, TRY_CONVERT(int, CreatedBy), NULL,
        NULL, NULL, N'Payment', N'Manual Party Balance', N'ON FILE', CONVERT(nvarchar(100), Id), NULL,
        Amount, N'Document record', CASE WHEN IsDeleted = 1 THEN N'Currently cancelled or deleted' END
    FROM dbo.ManualPartyBalance WHERE CompanyId = @CompanyId AND CreatedDate >= @FromDate AND CreatedDate < @LegacyTo
    UNION ALL
    SELECT CreatedDate, CompanyId, BranchId, FinYearId, TRY_CONVERT(int, NULL), NULL,
        NULL, NULL, N'Payment', N'Bank Reconciliation', N'ON FILE', CONVERT(nvarchar(100), VoucherId), NULL,
        NULL, N'Document record', CASE WHEN 0 = 1 THEN N'Currently cancelled or deleted' END
    FROM dbo.BankReconciliation WHERE CompanyId = @CompanyId AND CreatedDate >= @FromDate AND CreatedDate < @LegacyTo
    UNION ALL
    SELECT CreatedDate, CompanyId, BranchId, FinYearId, TRY_CONVERT(int, UserId), NULL,
        NULL, NULL, N'Counter', N'Shift Closing', N'ON FILE', CONVERT(nvarchar(100), DocNo), NULL,
        TotalCollection, N'Document record', CASE WHEN IsDelete = 1 THEN N'Currently cancelled or deleted' END
    FROM dbo.ShiftClosing WHERE CompanyId = @CompanyId AND CreatedDate >= @FromDate AND CreatedDate < @LegacyTo
    UNION ALL
    SELECT DateTimeFrom, CompanyId, BranchId, FinYearId, TRY_CONVERT(int, OpenedByUserId), NULL,
        NULL, NULL, N'Counter', N'Day Opening', N'ON FILE', CONVERT(nvarchar(100), Id), NULL,
        OpeningCash, N'Document record', CASE WHEN IsDelete = 1 THEN N'Currently cancelled or deleted' END
    FROM dbo.DayOpenings WHERE CompanyId = @CompanyId AND DateTimeFrom >= @FromDate AND DateTimeFrom < @LegacyTo
    )
    SELECT IDENTITY(int,1,1) AS ReportRowId, CONVERT(datetime2(3),e.ActivityDate) AS ActivityDate,
        e.CompanyId, e.BranchId, e.FinYearId, e.UserId, e.UserName, e.CounterId, e.CounterName,
        e.Category, e.Module, e.ActionType, e.DocumentNo, e.RowVersion, e.Amount, e.Source, e.Details,
        CONVERT(uniqueidentifier,NULL) AS AuditGroupId
    INTO #Events FROM Events e WHERE e.Category IN (N'Transaction',N'Payment',N'Master',N'User',N'Counter');

    -- Assignment and settlement operations have their own persistent transaction records.
    IF OBJECT_ID(N'dbo.SalesmanStockAssignmentMaster',N'U') IS NOT NULL
    BEGIN
        EXEC sys.sp_executesql N'
        INSERT #Events(ActivityDate,CompanyId,BranchId,FinYearId,UserId,UserName,CounterId,CounterName,
          Category,Module,ActionType,DocumentNo,RowVersion,Amount,Source,Details,AuditGroupId)
        SELECT h.CreatedOn,h.CompanyId,h.BranchId,h.FinYearId,h.UserId,NULL,NULL,NULL,
          N''Transaction'',N''Salesman Stock Assignment'',N''SAVE'',CONVERT(nvarchar(100),h.AssignmentId),NULL,NULL,N''Salesman stock ledger'',
          CONCAT(COALESCE(f.SalesmanName,N''General Stock''),N'' → '',COALESCE(t.SalesmanName,N''General Stock''),
             N'' · '',im.Description,N'' · Qty '',d.Qty,N'' · Cost '',d.UnitCost,N'' · '',h.Remarks),NULL
        FROM dbo.SalesmanStockAssignmentMaster h JOIN dbo.SalesmanStockAssignmentDetails d ON d.AssignmentId=h.AssignmentId
          LEFT JOIN dbo.SalesmanMaster f ON f.SalesmanId=h.FromSalesmanId
          LEFT JOIN dbo.SalesmanMaster t ON t.SalesmanId=h.ToSalesmanId
          LEFT JOIN dbo.ItemMaster im ON im.ItemId=d.ItemId
        WHERE h.CompanyId=@CompanyId AND h.CreatedOn>=@FromDate AND h.CreatedOn<@ToExclusive
          AND (@BranchId IS NULL OR h.BranchId=@BranchId)
        UNION ALL
        SELECT h.CreatedOn,h.CompanyId,h.BranchId,h.FinYearId,h.UserId,NULL,NULL,NULL,
          N''Transaction'',N''Salesman Settlement'',N''SAVE'',CONVERT(nvarchar(100),h.SettlementId),NULL,NULL,N''Salesman stock ledger'',
          CONCAT(sm.SalesmanName,N'' · '',im.Description,N'' · System '',h.SystemQty,N'' · Physical '',h.PhysicalQty,
             N'' · Difference '',h.PhysicalQty-h.SystemQty,N'' · '',h.Remarks),NULL
        FROM dbo.SalesmanSettlement h JOIN dbo.SalesmanMaster sm ON sm.SalesmanId=h.SalesmanId
          LEFT JOIN dbo.ItemMaster im ON im.ItemId=h.ItemId
        WHERE h.CompanyId=@CompanyId AND h.CreatedOn>=@FromDate AND h.CreatedOn<@ToExclusive
          AND (@BranchId IS NULL OR h.BranchId=@BranchId)',
          N'@CompanyId int,@BranchId int,@FromDate date,@ToExclusive datetime2(3)',
          @CompanyId,@BranchId,@FromDate,@ToExclusive;
    END;

    -- Report real state transitions, even if an older client did not record an operator.
    -- Grouping keeps the bill allocations and ledger postings with their parent.
    SELECT header.EventId, CASE WHEN MAX(state.AfterCancelled)=1 THEN N'DELETE' ELSE N'REACTIVATE' END AS ActionType
    INTO #DocumentStateChanges
    FROM #ActivityImages header
    JOIN #ActivityImages afterImage ON afterImage.AnchorId=header.EventId
        AND afterImage.SourceTable=header.SourceTable AND afterImage.Module=header.Module
        AND afterImage.DocumentNo=header.DocumentNo AND afterImage.RowVersion='After'
    JOIN #ActivityImages beforeImage ON beforeImage.AnchorId=header.EventId
        AND beforeImage.SourceTable=afterImage.SourceTable AND beforeImage.Module=afterImage.Module
        AND beforeImage.DocumentNo=afterImage.DocumentNo AND beforeImage.RowVersion='Before'
        AND (beforeImage.WriteStatementId=afterImage.WriteStatementId OR
             (beforeImage.WriteStatementId IS NULL AND afterImage.WriteStatementId IS NULL
              AND beforeImage.ActivityDate=afterImage.ActivityDate))
    CROSS APPLY (VALUES
    (
        CASE
            WHEN CHARINDEX(N' | CancelFlag=1 | ', N' | '+beforeImage.Details+N' | ')>0
              OR CHARINDEX(N' | IsDelete=1 | ', N' | '+beforeImage.Details+N' | ')>0 THEN 1
            WHEN CHARINDEX(N' | CancelFlag=0 | ', N' | '+beforeImage.Details+N' | ')>0
              OR CHARINDEX(N' | CancelFlag=(null) | ', N' | '+beforeImage.Details+N' | ')>0
              OR CHARINDEX(N' | IsDelete=0 | ', N' | '+beforeImage.Details+N' | ')>0
              OR CHARINDEX(N' | IsDelete=(null) | ', N' | '+beforeImage.Details+N' | ')>0 THEN 0
        END,
        CASE
            WHEN CHARINDEX(N' | CancelFlag=1 | ', N' | '+afterImage.Details+N' | ')>0
              OR CHARINDEX(N' | IsDelete=1 | ', N' | '+afterImage.Details+N' | ')>0 THEN 1
            WHEN CHARINDEX(N' | CancelFlag=0 | ', N' | '+afterImage.Details+N' | ')>0
              OR CHARINDEX(N' | CancelFlag=(null) | ', N' | '+afterImage.Details+N' | ')>0
              OR CHARINDEX(N' | IsDelete=0 | ', N' | '+afterImage.Details+N' | ')>0
              OR CHARINDEX(N' | IsDelete=(null) | ', N' | '+afterImage.Details+N' | ')>0 THEN 0
        END
    )) state(BeforeCancelled, AfterCancelled)
    WHERE header.EventId=header.AnchorId AND header.ActionType='UPDATE'
      AND header.DirectVoucherEditId IS NULL
      AND (header.Category IN (N'Master',N'User',N'Counter') OR header.SourceTable IN (N'VendorPaymentMaster',N'CustomerReceiptMaster',N'CreditNoteMaster',N'DebitNoteMaster',
          N'TransporterReceiptMaster',N'Vouchers',N'SMaster',N'SMasterHold',N'PMaster',N'SReturnMaster',N'PReturnMaster',
          N'StockAdjustmentMaster',N'StockTransferMaster',N'POrderMaster',N'SOrderMaster',N'QuotationMaster',
          N'DeliveryOrderMaster',N'OfficeSuppliesMaster',N'OfficeSuppliesWithdrawMaster'))
      AND state.BeforeCancelled<>state.AfterCancelled
      AND (header.SourceTable<>N'Vouchers' OR
           (header.Module NOT IN (N'Purchase Posting',N'Sales Posting',N'Vendor Payment Posting',N'Customer Receipt Posting',
                                   N'Credit Note Posting',N'Debit Note Posting',N'PhysicalStock Posting')))
    GROUP BY header.EventId;
    CREATE UNIQUE CLUSTERED INDEX IX_DocumentStateChanges ON #DocumentStateChanges(EventId);

    -- Prefer the application snapshot when it describes the same captured operation.
    -- A one-to-one match leaves separate rapid saves or ambiguous events visible.
    ;WITH LogMatches AS
    (
        SELECT e.ReportRowId, a.EventId,
            COUNT(*) OVER (PARTITION BY e.ReportRowId) AS Captures,
            COUNT(*) OVER (PARTITION BY a.EventId) AS Logs
        FROM #Events e
        JOIN #ActivityImages a ON a.EventId=a.AnchorId AND a.Module=e.Module
          AND a.BranchId=e.BranchId AND a.FinYearId=e.FinYearId
          AND (a.UserId=e.UserId OR (a.UserId IS NULL AND e.UserId IS NULL))
          AND (a.CounterId=e.CounterId OR (a.CounterId IS NULL AND e.CounterId IS NULL))
          AND a.ActivityDate BETWEEN DATEADD(second,-2,e.ActivityDate) AND DATEADD(second,1,e.ActivityDate)
        LEFT JOIN #DocumentStateChanges state ON state.EventId=a.EventId
        CROSS APPLY (VALUES (UPPER(LTRIM(RTRIM(e.ActionType))))) formAction(ActionType)
        WHERE (a.ActionType=formAction.ActionType AND state.EventId IS NULL
               OR formAction.ActionType=N'HOLD' AND a.SourceTable=N'SMaster'
                  AND a.ActionType IN (N'SAVE',N'UPDATE') AND a.RowVersion=N'After'
                  AND state.EventId IS NULL
                  AND CHARINDEX(N' | Status=Hold | ', N' | '+a.Details+N' | ')>0
               OR state.ActionType=N'DELETE' AND formAction.ActionType IN (N'DELETE',N'DELETED',N'CANCEL',N'CANCELLED')
               OR state.ActionType=N'REACTIVATE' AND formAction.ActionType=N'REACTIVATE')
          AND ((e.Source=N'Activity log' AND a.DocumentNo=e.DocumentNo)
           OR (e.Source=N'Item activity log' AND EXISTS
               (SELECT 1 FROM dbo.ItemActivityLog l
                WHERE l.CompanyId=@CompanyId AND l.BranchId=e.BranchId AND l.FinYearId=e.FinYearId
                  AND l.CreatedOn=CONVERT(datetime,e.ActivityDate) AND l.ItemNo=e.DocumentNo
                  AND CONVERT(nvarchar(100),l.ItemId)=a.DocumentNo)))
    )
    SELECT ReportRowId, EventId INTO #MatchedLogs FROM LogMatches WHERE Captures=1 AND Logs=1;
    CREATE UNIQUE CLUSTERED INDEX IX_MatchedLogs_Row ON #MatchedLogs(ReportRowId);
    CREATE UNIQUE INDEX IX_MatchedLogs_Event ON #MatchedLogs(EventId);

    -- A general voucher deletion writes the archive and captures the removed
    -- postings in the same operation. Keep the archive row and attach its postings.
    ;WITH VoucherDeleteMatches AS
    (
        SELECT e.ReportRowId, a.EventId,
            COUNT(*) OVER (PARTITION BY e.ReportRowId) AS Captures,
            COUNT(*) OVER (PARTITION BY a.EventId) AS Archives
        FROM #Events e
        JOIN #ActivityImages a ON a.EventId=a.AnchorId AND a.SourceTable=N'Vouchers'
          AND a.ActionType=N'DELETE' AND a.Module=e.Module AND a.DocumentNo=e.DocumentNo
          AND a.CompanyId=e.CompanyId AND a.BranchId=e.BranchId AND a.FinYearId=e.FinYearId
          AND a.ActivityDate BETWEEN DATEADD(second,-2,e.ActivityDate) AND DATEADD(second,1,e.ActivityDate)
        WHERE e.Source=N'Voucher deletion audit' AND e.Module IN (N'General Payment',N'General Receipt')
          AND NOT EXISTS (SELECT 1 FROM #MatchedLogs m WHERE m.EventId=a.EventId)
    )
    INSERT #MatchedLogs (ReportRowId, EventId)
    SELECT ReportRowId, EventId FROM VoucherDeleteMatches WHERE Captures=1 AND Archives=1;

    INSERT #Events (ActivityDate, CompanyId, BranchId, FinYearId, UserId, UserName, CounterId, CounterName,
                    Category, Module, ActionType, DocumentNo, RowVersion, Amount, Source, Details, AuditGroupId)
    SELECT a.ActivityDate, a.CompanyId, a.BranchId, a.FinYearId, a.UserId, NULL, a.CounterId, NULL,
        a.Category, CASE
            WHEN a.SourceTable=N'POS_ItemMasterStatusRules' THEN N'Item Master'
            WHEN a.SourceTable=N'Vouchers' AND a.Module=N'Journal Posting' THEN N'Journal'
            WHEN a.SourceTable=N'Vouchers' AND a.Module=N'Contra Posting' THEN N'Contra'
            ELSE a.Module END,
        COALESCE(state.ActionType, CASE
            WHEN a.SourceTable=N'SMaster' AND a.ActionType=N'SAVE' AND a.RowVersion=N'After'
              AND CHARINDEX(N' | Status=Hold | ', N' | '+a.Details+N' | ')>0 THEN N'HOLD'
            ELSE a.ActionType END),
        a.DocumentNo, a.RowVersion, a.Amount, a.SourceTable, a.Details, a.EventId
    FROM #ActivityImages a
    LEFT JOIN #DocumentStateChanges state ON state.EventId=a.EventId
    WHERE a.EventId=a.AnchorId AND a.Category IN (N'Transaction',N'Payment',N'Master',N'User',N'Counter')
      AND a.SourceTable<>N'SPaymentDetails'
      AND (a.SourceTable<>N'Vouchers' OR a.Module NOT LIKE N'% Posting'            OR a.Module IN (N'Journal Posting',N'Contra Posting'))
      AND
      (
          a.ActionType<>N'UPDATE' OR a.DirectVoucherEditId IS NOT NULL OR state.EventId IS NOT NULL
          OR
          (
              a.Category IN (N'Master',N'User',N'Counter')
              AND a.SourceTable NOT IN (N'ItemMaster',N'PriceSettings',N'POS_ItemMasterStatusRules',
                                        N'ItemBatch',N'CounterSessions')
              AND EXISTS
              (
                  SELECT image.RowVersion, image.Details
                  FROM #ActivityImages image
                  WHERE image.AnchorId=a.EventId AND image.RowVersion IN (N'Before',N'After')
                    AND NOT EXISTS
                    (
                        SELECT 1 FROM #ActivityImages other
                        WHERE other.AnchorId=image.AnchorId AND other.SourceTable=image.SourceTable
                          AND other.RowVersion<>image.RowVersion
                          AND other.Details COLLATE Latin1_General_100_BIN2=image.Details COLLATE Latin1_General_100_BIN2
                    )
              )
          )
      )
      AND NOT EXISTS (SELECT 1 FROM #MatchedLogs m WHERE m.EventId=a.EventId)
      AND NOT EXISTS
      (
          SELECT 1 FROM #Events archive
          WHERE a.SourceTable=N'LedgerMaster' AND COALESCE(state.ActionType,a.ActionType)=N'DELETE'
            AND archive.Source=N'Ledger deletion archive' AND archive.DocumentNo=a.DocumentNo
            AND archive.BranchId=a.BranchId
            AND archive.ActivityDate BETWEEN DATEADD(second,-2,a.ActivityDate) AND DATEADD(second,2,a.ActivityDate)
      );

    SELECT e.ActivityDate, COALESCE(NULLIF(b.BranchName, ''), CONVERT(nvarchar(20), e.BranchId), N'Shared / Unassigned') AS BranchName,
        e.Category, e.Module, activity.ActionType, e.DocumentNo,
        actor.UserName, actor.CounterName, e.RowVersion, TRY_CONVERT(decimal(28,4), e.Amount) AS Amount, e.Source, e.Details,
        e.BranchId AS EventBranchId, e.FinYearId AS EventFinYearId, e.CounterId AS EventCounterId,
        COALESCE(log.EventId, e.AuditGroupId) AS AuditGroupId,
        CASE WHEN e.Category=N'Payment' THEN
            CASE WHEN activity.ActionType=N'REACTIVATE' THEN N'Active'
                 WHEN activity.ActionType=N'DELETE' THEN
                    CASE WHEN state.ActionType=N'DELETE' OR e.Source=N'Voucher deletion audit'
                                   OR e.ActionType IN (N'CANCEL',N'CANCELLED') THEN N'Cancelled' ELSE N'Deleted' END
                 WHEN CHARINDEX(N' | CancelFlag=1 | ',N' | '+e.Details+N' | ')>0
                      OR (activity.ActionType=N'ON FILE' AND e.Details LIKE N'%Currently cancelled%') THEN N'Cancelled'
                 WHEN CHARINDEX(N' | CancelFlag=0 | ',N' | '+e.Details+N' | ')>0
                      OR CHARINDEX(N' | CancelFlag=(null) | ',N' | '+e.Details+N' | ')>0
                      OR e.Source=N'Voucher posting record'
                      OR (e.Source=N'Document record' AND e.Module IN
                          (N'Vendor Payment',N'Customer Receipt',N'Credit Note',N'Debit Note',N'Transporter Receipt'))
                      THEN N'Active' END
        END AS DocumentStatus
    INTO #ReportRows
    FROM #Events e
    LEFT JOIN #MatchedLogs log ON log.ReportRowId=e.ReportRowId
    LEFT JOIN #DocumentStateChanges state ON state.EventId=COALESCE(log.EventId,e.AuditGroupId)
    LEFT JOIN dbo.Branches b ON b.CompanyId = @CompanyId AND b.Id = e.BranchId
    LEFT JOIN dbo.Users u ON u.CompanyId = @CompanyId AND u.UserId = e.UserId
    LEFT JOIN dbo.CounterMaster c ON c.CounterId = e.CounterId
    CROSS APPLY (VALUES (COALESCE(NULLIF(e.UserName,''), NULLIF(u.UserName,''), CONVERT(nvarchar(20),e.UserId), N'Unrecorded'),
        COALESCE(NULLIF(e.CounterName,''), NULLIF(c.CounterName,''), CONVERT(nvarchar(20),e.CounterId), N'Unrecorded'))) actor(UserName, CounterName)
    CROSS APPLY (VALUES (CASE UPPER(LTRIM(RTRIM(e.ActionType)))
        WHEN N'CANCEL' THEN N'DELETE' WHEN N'CANCELLED' THEN N'DELETE' WHEN N'DELETED' THEN N'DELETE'
        ELSE UPPER(LTRIM(RTRIM(e.ActionType))) END)) activity(ActionType)
    WHERE (activity.ActionType IS NULL OR REPLACE(REPLACE(REPLACE(activity.ActionType,N' ',N''),N'_',N''),N'-',N'')
           NOT IN (N'FORMENTRY',N'LOGIN',N'LOGOUT'))
      AND REPLACE(REPLACE(REPLACE(UPPER(COALESCE(e.Module,N'')),N' ',N''),N'_',N''),N'-',N'')
          NOT IN (N'COUNTERSESSION',N'COUNTERSESSIONS',N'USERSESSION',N'USERSESSIONS')
      AND (@BranchId IS NULL OR e.BranchId = @BranchId)
      AND (@UserName IS NULL OR actor.UserName = @UserName)
      AND (@CounterName IS NULL OR actor.CounterName = @CounterName)
      AND (@Category IS NULL OR e.Category = @Category)
      AND (@ActionType IS NULL OR activity.ActionType = UPPER(LTRIM(RTRIM(@ActionType))))
      AND (@Filter IS NULL OR e.Module LIKE @Filter ESCAPE N'~' OR e.DocumentNo LIKE @Filter ESCAPE N'~'
           OR e.ActionType LIKE @Filter ESCAPE N'~' OR e.Details LIKE @Filter ESCAPE N'~'
           OR e.Source LIKE @Filter ESCAPE N'~' OR actor.UserName LIKE @Filter ESCAPE N'~'
           OR actor.CounterName LIKE @Filter ESCAPE N'~'
           OR EXISTS (SELECT 1 FROM #ActivityImages child WHERE child.AnchorId=COALESCE(log.EventId,e.AuditGroupId)
                      AND (child.Details LIKE @Filter ESCAPE N'~' OR child.DocumentNo LIKE @Filter ESCAPE N'~'
                           OR (child.SourceTable=N'ShiftClosingDenominations' AND child.Module LIKE @Filter ESCAPE N'~'))))
    OPTION (RECOMPILE);

    IF @IncludeGroupedDetails = 1
    BEGIN
        SELECT ActivityDate, BranchName, Category, Module, ActionType, DocumentNo, UserName, CounterName,
            RowVersion, Amount, Source, Details, EventBranchId, EventFinYearId, EventCounterId, AuditGroupId, DocumentStatus
        FROM #ReportRows ORDER BY ActivityDate DESC, Category, Module, DocumentNo, RowVersion DESC, Source;

        SELECT a.AnchorId, a.Module, a.DocumentNo, a.ActionType, a.RowVersion, a.Details, a.ActivityDate, a.WriteStatementId, a.WriteTransactionId
        FROM #ActivityImages a
        WHERE EXISTS
        (
            SELECT 1 FROM #ReportRows r
            WHERE r.AuditGroupId=a.AnchorId
              AND (@CompactSnapshots=0 OR r.ActionType IN (N'UPDATE',N'DELETE',N'REACTIVATE')
                   OR (r.Module=N'Sales Invoice' AND r.ActionType=N'HOLD'
                       AND a.RowVersion=N'After' AND a.SourceTable IN (N'SMaster',N'SDetails'))
                   OR (r.ActionType=N'SAVE' AND a.RowVersion=N'After' AND
                       ((r.Module=N'Sales Invoice' AND a.SourceTable IN (N'SMaster',N'SDetails'))
                        OR (r.Module=N'Purchase Invoice' AND a.SourceTable IN (N'PMaster',N'PDetails'))
                        OR (r.Module=N'Sales Return' AND a.SourceTable IN (N'SReturnMaster',N'SReturnDetails'))
                        OR (r.Module=N'Shift Closing' AND a.SourceTable=N'ShiftClosingDenominations'
                            AND a.ActionType=N'SAVE')
                        OR (r.Module IN (N'General Payment',N'General Receipt') AND a.Module=r.Module
                            AND a.SourceTable=N'Vouchers' AND a.ActionType=N'SAVE')
                        OR (r.Module=N'Journal' AND a.SourceTable=N'Vouchers' AND a.Module=N'Journal Posting'
                            AND a.ActionType=N'SAVE'))))
        )
        ORDER BY a.AnchorId, a.ActivityDate, a.SourceTable,
                 CASE WHEN a.RowVersion='Before' THEN 0 ELSE 1 END, a.EventId;
    END
    ELSE IF @IncludeDetailKeys = 1
        SELECT ActivityDate, BranchName, Category, Module, ActionType, DocumentNo, UserName, CounterName,
            RowVersion, Amount, Source, Details, EventBranchId, EventFinYearId, EventCounterId
        FROM #ReportRows ORDER BY ActivityDate DESC, Category, Module, DocumentNo, RowVersion DESC, Source;
    ELSE
        SELECT ActivityDate, BranchName, Category, Module, ActionType, DocumentNo, UserName, CounterName,
            RowVersion, Amount, Source, Details
        FROM #ReportRows ORDER BY ActivityDate DESC, Category, Module, DocumentNo, RowVersion DESC, Source;
END;
GO

IF OBJECT_ID(N'dbo.POS_ActivityReportFilters', N'P') IS NULL
    EXEC(N'CREATE PROCEDURE dbo.POS_ActivityReportFilters AS RETURN 0;');
GO
ALTER PROCEDURE dbo.POS_ActivityReportFilters @CompanyId int
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Access int;
    EXEC @Access = dbo.POS_RequireActivityAdministrator @CompanyId;
    IF @Access <> 0 RETURN;

    SELECT Id, BranchName FROM dbo.Branches WHERE CompanyId = @CompanyId ORDER BY BranchName, Id;

    SELECT UserName FROM
    (
        SELECT UserName FROM dbo.Users WHERE CompanyId = @CompanyId
        UNION SELECT UserName FROM dbo.UserActivityLog WHERE CompanyId = @CompanyId
        UNION SELECT DeletedBy FROM dbo.VoucherDeletionAudit WHERE CompanyId = @CompanyId
        UNION SELECT DeletedBy FROM dbo.LedgerDeletionArchive WHERE CompanyId = @CompanyId
        UNION SELECT N'Unrecorded'
    ) u WHERE NULLIF(UserName, '') IS NOT NULL ORDER BY UserName;

    SELECT CounterName FROM
    (
        SELECT c.CounterName FROM dbo.CounterMaster c
        WHERE EXISTS (SELECT 1 FROM dbo.Branches b WHERE b.CompanyId = @CompanyId AND b.Id = c.BranchId)
        UNION SELECT CounterName FROM dbo.UserActivityLog WHERE CompanyId = @CompanyId
        UNION SELECT Counter FROM dbo.VoucherDeletionAudit WHERE CompanyId = @CompanyId
        UNION SELECT N'Unrecorded'
    ) c WHERE NULLIF(CounterName, '') IS NOT NULL ORDER BY CounterName;

    SELECT DISTINCT UPPER(LTRIM(RTRIM(a.ActionType))) AS ActionType
    FROM
    (
        SELECT ActionType FROM (VALUES (N'SAVE'), (N'UPDATE'), (N'DELETE'), (N'REACTIVATE'), (N'ON FILE')) standard(ActionType)
        UNION ALL SELECT ActionType FROM dbo.POS_ActivityChange
            WHERE CompanyId = @CompanyId AND Category IN (N'Transaction', N'Payment', N'Master', N'User', N'Counter')
        UNION ALL SELECT ActivityType FROM dbo.SalesActivityLog WHERE CompanyId = @CompanyId
        UNION ALL SELECT ActivityType FROM dbo.PurchaseActivityLog WHERE CompanyId = @CompanyId
        UNION ALL SELECT ActivityType FROM dbo.SalesReturnActivityLog WHERE CompanyId = @CompanyId
        UNION ALL SELECT ActivityType FROM dbo.PurchaseReturnActivityLog WHERE CompanyId = @CompanyId
        UNION ALL SELECT ActivityType FROM dbo.StockAdjustmentActivityLog WHERE CompanyId = @CompanyId
        UNION ALL SELECT ActivityType FROM dbo.ItemActivityLog WHERE CompanyId = @CompanyId
    ) a
    WHERE NULLIF(LTRIM(RTRIM(a.ActionType)), N'') IS NOT NULL
      AND UPPER(LTRIM(RTRIM(a.ActionType))) NOT IN (N'CANCEL',N'CANCELLED',N'DELETED')
      AND UPPER(REPLACE(REPLACE(REPLACE(a.ActionType,N' ',N''),N'_',N''),N'-',N''))
          NOT IN (N'FORMENTRY',N'LOGIN',N'LOGOUT')
    ORDER BY ActionType;
END;
GO
