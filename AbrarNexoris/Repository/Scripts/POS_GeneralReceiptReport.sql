-- General receipts are saved as posting lines in dbo.Vouchers.
IF OBJECT_ID(N'dbo.POS_GeneralReceiptReport', N'P') IS NULL
    EXEC(N'CREATE PROCEDURE dbo.POS_GeneralReceiptReport AS RETURN 0;');
GO

ALTER PROCEDURE dbo.POS_GeneralReceiptReport
    @CompanyId int,
    @BranchId int,
    @FromDate date = NULL,
    @ToDate date = NULL,
    @IncludeCancelled bit = 0
AS
BEGIN
    SET NOCOUNT ON;

    IF ISNULL(@CompanyId, 0) <= 0 OR ISNULL(@BranchId, 0) <= 0
        THROW 50001, 'Select a valid company and branch.', 1;
    IF @FromDate > @ToDate
        THROW 50002, 'The start date must be on or before the end date.', 1;

    DECLARE @ToExclusive datetime2 = DATEADD(day, 1, CONVERT(datetime2, NULLIF(@ToDate, '99991231')));

    SELECT DENSE_RANK() OVER (ORDER BY v.FinYearID, v.VoucherID, v.VoucherType, ISNULL(v.CancelFlag, 0)) AS ReportKey,
           v.FinYearID, v.VoucherID, v.VoucherType, v.VoucherDate, v.VoucherNumber, v.SlNo,
           v.LedgerID, COALESCE(NULLIF(LTRIM(RTRIM(v.LedgerName)), N''), ledger.LedgerName,
               CONVERT(nvarchar(20), v.LedgerID), N'') AS LedgerName,
           CONVERT(decimal(28,4), ISNULL(v.Debit, 0)) AS Debit,
           CONVERT(decimal(28,4), ISNULL(v.Credit, 0)) AS Credit,
           v.Narration, v.UserID, v.UserDate, v.UserName, ISNULL(v.CancelFlag, 0) AS IsCancelled
    INTO #ReceiptLines
    FROM dbo.Vouchers v
    OUTER APPLY
    (
        SELECT TOP (1) l.LedgerName
        FROM dbo.LedgerMaster l
        WHERE l.CompanyID = v.CompanyID AND l.BranchID = v.BranchID AND l.LedgerID = v.LedgerID
          AND NULLIF(LTRIM(RTRIM(v.LedgerName)), N'') IS NULL
        ORDER BY l.LedgerName
    ) ledger
    WHERE v.CompanyID = @CompanyId AND v.BranchID = @BranchId
      AND REPLACE(UPPER(LTRIM(RTRIM(v.VoucherType))), N' ', N'') IN (N'GENREC', N'GENRECEIPT', N'GENRECIEPT', N'GENERALRECEIPT', N'GENERALRECIEPT')
      AND (@IncludeCancelled = 1 OR ISNULL(v.CancelFlag, 0) = 0)
      AND (@FromDate IS NULL OR v.VoucherDate >= @FromDate)
      AND (@ToExclusive IS NULL OR v.VoucherDate < @ToExclusive);

    ;WITH Receipts AS
    (
        SELECT ReportKey, FinYearID, VoucherID, VoucherType, IsCancelled,
               MIN(VoucherDate) AS VoucherDate, MAX(NULLIF(VoucherNumber, N'')) AS VoucherNumber,
               CASE WHEN COUNT(DISTINCT CASE WHEN Debit > 0 THEN LedgerID END) > 1 THEN N'Multiple ledgers'
                    ELSE MAX(CASE WHEN Debit > 0 THEN LedgerName END) END AS ReceivedInto,
               CASE WHEN COUNT(DISTINCT CASE WHEN Credit > 0 THEN LedgerID END) > 1 THEN N'Multiple ledgers'
                    ELSE MAX(CASE WHEN Credit > 0 THEN LedgerName END) END AS ReceivedFrom,
               SUM(Debit) AS Amount, SUM(Debit) - SUM(Credit) AS Difference,
               COUNT(*) AS PostingCount,
               COALESCE(MAX(CASE WHEN Debit > 0 THEN NULLIF(Narration, N'') END),
                        MAX(NULLIF(Narration, N''))) AS Narration,
               MAX(UserDate) AS RecordedOn, MAX(NULLIF(UserName, N'')) AS UserName, MAX(UserID) AS UserID
        FROM #ReceiptLines
        GROUP BY ReportKey, FinYearID, VoucherID, VoucherType, IsCancelled
    )
    SELECT p.ReportKey, p.VoucherID AS VoucherId, p.FinYearID AS FinYearId, p.VoucherType, p.VoucherDate,
           COALESCE(p.VoucherNumber, N'GR' +
               REPLICATE(N'0', CASE WHEN LEN(number.Text) < 6 THEN 6 - LEN(number.Text) ELSE 0 END) + number.Text) AS VoucherNumber,
           ISNULL(p.ReceivedInto, N'') AS ReceivedInto, ISNULL(p.ReceivedFrom, N'') AS ReceivedFrom,
           p.Amount, p.Difference, p.PostingCount, ISNULL(p.Narration, N'') AS Narration, p.RecordedOn,
           COALESCE(p.UserName, CONVERT(nvarchar(20), p.UserID), N'') AS RecordedBy,
           COALESCE(branch.BranchName, CONVERT(nvarchar(20), @BranchId)) AS BranchName,
           CASE WHEN p.IsCancelled = 1 THEN N'Cancelled' ELSE N'Active' END AS Status
    FROM Receipts p
    CROSS APPLY (VALUES (CONVERT(nvarchar(20), p.VoucherID))) number(Text)
    OUTER APPLY
    (
        SELECT TOP (1) b.BranchName
        FROM dbo.Branches b
        WHERE b.CompanyId = @CompanyId AND b.Id = @BranchId
        ORDER BY b.BranchName
    ) branch
    ORDER BY p.VoucherDate DESC, p.FinYearID DESC, p.VoucherID DESC, p.ReportKey;

    SELECT ReportKey, SlNo AS [LineNo], LedgerID AS LedgerId, LedgerName,
           CASE WHEN Debit > 0 AND Credit = 0 THEN N'Received Into'
                WHEN Credit > 0 AND Debit = 0 THEN N'Received From' ELSE N'Posting' END AS PostingType,
           Debit, Credit, ISNULL(Narration, N'') AS Narration
    FROM #ReceiptLines
    ORDER BY ReportKey, SlNo, LedgerID, Debit, Credit;
END;
GO
