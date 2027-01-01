using ModelClass.Report;
using Repository.SettingsRepo;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;

namespace Repository.ReportRepository
{
    public class DailyOwnerDigestRepository : BaseRepostitory
    {
        private const string Category = "OwnerDigest";
        private readonly POSSettingsRepository _settingsRepo = new POSSettingsRepository();

        public DailyOwnerDigestSettings LoadSettings(int companyId, int branchId)
        {
            var settings = new DailyOwnerDigestSettings();
            try
            {
                settings.AutoSendOnDayEnd = ReadBool(companyId, branchId, "OwnerDigest_AutoSendOnDayEnd", false);
                settings.OwnerWhatsAppNumber = ReadString(companyId, branchId, "OwnerDigest_WhatsAppNumber", string.Empty);
                settings.OwnerEmail = ReadString(companyId, branchId, "OwnerDigest_OwnerEmail", string.Empty);
                settings.SmtpHost = ReadString(companyId, branchId, "OwnerDigest_SmtpHost", "smtp.gmail.com");
                settings.SmtpPort = ReadInt(companyId, branchId, "OwnerDigest_SmtpPort", 587);
                settings.SmtpUser = ReadString(companyId, branchId, "OwnerDigest_SmtpUser", string.Empty);
                settings.SmtpPassword = ReadString(companyId, branchId, "OwnerDigest_SmtpPassword", string.Empty);
                settings.SmtpUseSsl = ReadBool(companyId, branchId, "OwnerDigest_SmtpUseSsl", true);
                settings.FromEmail = ReadString(companyId, branchId, "OwnerDigest_FromEmail", string.Empty);
                settings.IncludeBlackItems = ReadBool(companyId, branchId, "OwnerDigest_IncludeBlackItems", false);
                decimal threshold = ReadDecimal(companyId, branchId, "OwnerDigest_LowStockThreshold", 5m);
                settings.LowStockThreshold = threshold > 0 ? threshold : 5m;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Error loading Owner Digest settings: " + ex.Message);
            }
            return settings;
        }

        public bool SaveSettings(int companyId, int branchId, DailyOwnerDigestSettings settings)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));

            bool ok = true;
            ok &= _settingsRepo.SaveSetting(companyId, branchId, "OwnerDigest_AutoSendOnDayEnd", settings.AutoSendOnDayEnd ? "true" : "false", "Boolean", "Auto-send Owner Daily Digest on Day End Closing", Category);
            ok &= _settingsRepo.SaveSetting(companyId, branchId, "OwnerDigest_WhatsAppNumber", (settings.OwnerWhatsAppNumber ?? string.Empty).Trim(), "String", "Owner WhatsApp number (with country code)", Category);
            ok &= _settingsRepo.SaveSetting(companyId, branchId, "OwnerDigest_OwnerEmail", (settings.OwnerEmail ?? string.Empty).Trim(), "String", "Owner email address for daily digest", Category);
            ok &= _settingsRepo.SaveSetting(companyId, branchId, "OwnerDigest_SmtpHost", (settings.SmtpHost ?? string.Empty).Trim(), "String", "SMTP server host", Category);
            ok &= _settingsRepo.SaveSetting(companyId, branchId, "OwnerDigest_SmtpPort", settings.SmtpPort.ToString(), "Integer", "SMTP server port", Category);
            ok &= _settingsRepo.SaveSetting(companyId, branchId, "OwnerDigest_SmtpUser", (settings.SmtpUser ?? string.Empty).Trim(), "String", "SMTP username", Category);
            ok &= _settingsRepo.SaveSetting(companyId, branchId, "OwnerDigest_SmtpPassword", settings.SmtpPassword ?? string.Empty, "String", "SMTP app password", Category);
            ok &= _settingsRepo.SaveSetting(companyId, branchId, "OwnerDigest_SmtpUseSsl", settings.SmtpUseSsl ? "true" : "false", "Boolean", "Enable SSL/TLS for SMTP", Category);
            ok &= _settingsRepo.SaveSetting(companyId, branchId, "OwnerDigest_FromEmail", (settings.FromEmail ?? string.Empty).Trim(), "String", "Sender email address", Category);
            ok &= _settingsRepo.SaveSetting(companyId, branchId, "OwnerDigest_IncludeBlackItems", settings.IncludeBlackItems ? "true" : "false", "Boolean", "Include black items in owner digest", Category);
            ok &= _settingsRepo.SaveSetting(companyId, branchId, "OwnerDigest_LowStockThreshold", settings.LowStockThreshold.ToString("0.##"), "String", "Default low stock threshold for owner digest", Category);
            return ok;
        }

        public DailyOwnerDigest GetDigest(
            int companyId,
            int branchId,
            int finYearId,
            DateTime digestDate,
            bool includeBlack = false,
            decimal lowStockThreshold = 5m,
            string reportType = "Day End Closing")
        {
            var digest = new DailyOwnerDigest
            {
                BranchId = branchId,
                DigestDate = digestDate.Date,
                GeneratedAt = DateTime.Now,
                ReportType = string.IsNullOrWhiteSpace(reportType) ? "Day End Closing" : reportType
            };

            DateTime start = digestDate.Date;
            DateTime endExclusive = start.AddDays(1);

            bool openedHere = false;
            try
            {
                if (DataConnection.State != ConnectionState.Open)
                {
                    DataConnection.Open();
                    openedHere = true;
                }

                var conn = (SqlConnection)DataConnection;

                // 1. Branch Name
                using (var cmd = new SqlCommand("SELECT TOP 1 BranchName FROM dbo.Branches WITH (NOLOCK) WHERE Id = @BranchId", conn))
                {
                    cmd.Parameters.AddWithValue("@BranchId", branchId);
                    var result = cmd.ExecuteScalar();
                    if (result != null && result != DBNull.Value)
                        digest.BranchName = result.ToString();
                }

                // 2. Sales Totals (SARGable date range, respects Black Item flag)
                string salesSql = @"
SELECT
    COUNT(DISTINCT sm.BillNo) AS TotalBills,
    ISNULL(SUM(ISNULL(sd.Amount, 0)), 0) AS GrossSales,
    ISNULL(SUM(ISNULL(sd.DiscountAmount, 0)), 0) AS TotalDiscount,
    ISNULL(SUM(ISNULL(sd.TaxAmt, 0)), 0) AS TotalTax,
    ISNULL(SUM(ISNULL(sd.TotalAmount, 0)), 0) AS NetSales,
    ISNULL(SUM(ISNULL(sd.MarginAmt, 0)), 0) AS EstimatedProfit
FROM dbo.SMaster sm WITH (NOLOCK)
INNER JOIN dbo.SDetails sd WITH (NOLOCK)
    ON sm.BillNo = sd.BillNo
   AND sm.BranchId = sd.BranchId
   AND sm.CompanyId = sd.CompanyId
   AND sm.FinYearId = sd.FinYearId
LEFT JOIN dbo.ItemMaster im WITH (NOLOCK) ON sd.ItemId = im.ItemId
WHERE sm.BillDate >= @StartDate
  AND sm.BillDate < @EndDate
  AND (@BranchId <= 0 OR sm.BranchId = @BranchId)
  AND (@CompanyId <= 0 OR sm.CompanyId = @CompanyId)
  AND (@FinYearId <= 0 OR sm.FinYearId = @FinYearId)
  AND ISNULL(sm.CancelFlag, 0) = 0
  AND ISNULL(sm.Status, '') NOT IN ('Hold', 'HOLD')
  AND (@IncludeBlack = 1 OR ISNULL(sd.IsBlackItem, ISNULL(im.IsBlackItem, 0)) = 0);";

                using (var cmd = new SqlCommand(salesSql, conn))
                {
                    cmd.CommandTimeout = 60;
                    AddCommonParams(cmd, companyId, branchId, finYearId, start, endExclusive, includeBlack);
                    using (var r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            digest.TotalBills = ToInt(r["TotalBills"]);
                            digest.GrossSales = ToDecimal(r["GrossSales"]);
                            digest.TotalDiscount = ToDecimal(r["TotalDiscount"]);
                            digest.TotalTax = ToDecimal(r["TotalTax"]);
                            digest.NetSales = ToDecimal(r["NetSales"]);
                            digest.EstimatedProfit = ToDecimal(r["EstimatedProfit"]);
                        }
                    }
                }

                // 3. Payment Breakdown (filtered to date range first to avoid full-table scan)
                string paymentSql = @"
;WITH DayBills AS (
    SELECT
        sm.BillNo,
        sm.CompanyId,
        sm.BranchId,
        sm.FinYearId,
        SUM(CASE WHEN @IncludeBlack = 1 OR ISNULL(sd.IsBlackItem, ISNULL(im.IsBlackItem, 0)) = 0 THEN ISNULL(sd.TotalAmount, 0) ELSE 0 END) AS IncludedTotal,
        SUM(ISNULL(sd.TotalAmount, 0)) AS AllTotal
    FROM dbo.SMaster sm WITH (NOLOCK)
    INNER JOIN dbo.SDetails sd WITH (NOLOCK)
        ON sm.BillNo = sd.BillNo
       AND sm.BranchId = sd.BranchId
       AND sm.CompanyId = sd.CompanyId
       AND sm.FinYearId = sd.FinYearId
    LEFT JOIN dbo.ItemMaster im WITH (NOLOCK) ON sd.ItemId = im.ItemId
    WHERE sm.BillDate >= @StartDate
      AND sm.BillDate < @EndDate
      AND (@BranchId <= 0 OR sm.BranchId = @BranchId)
      AND (@CompanyId <= 0 OR sm.CompanyId = @CompanyId)
      AND (@FinYearId <= 0 OR sm.FinYearId = @FinYearId)
      AND ISNULL(sm.CancelFlag, 0) = 0
      AND ISNULL(sm.Status, '') NOT IN ('Hold', 'HOLD')
    GROUP BY sm.BillNo, sm.CompanyId, sm.BranchId, sm.FinYearId
)
SELECT
    UPPER(ISNULL(pm.PayModeName, 'OTHER')) AS PayModeName,
    SUM(
        CASE
            WHEN db.IncludedTotal <= 0 THEN 0
            WHEN db.AllTotal > 0 AND db.IncludedTotal < db.AllTotal
                THEN ROUND(ISNULL(sp.Amount, 0) * (db.IncludedTotal / db.AllTotal), 2)
            ELSE ISNULL(sp.Amount, 0)
        END
    ) AS Amount
FROM dbo.SPaymentDetails sp WITH (NOLOCK)
INNER JOIN DayBills db
    ON sp.BillNo = db.BillNo
   AND sp.BranchId = db.BranchId
   AND sp.CompanyId = db.CompanyId
   AND sp.FinYearId = db.FinYearId
LEFT JOIN dbo.PayMode pm WITH (NOLOCK) ON sp.PaymodeId = pm.PayModeID
WHERE db.IncludedTotal > 0
GROUP BY UPPER(ISNULL(pm.PayModeName, 'OTHER'));";

                using (var cmd = new SqlCommand(paymentSql, conn))
                {
                    cmd.CommandTimeout = 60;
                    AddCommonParams(cmd, companyId, branchId, finYearId, start, endExclusive, includeBlack);
                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            string mode = r["PayModeName"]?.ToString() ?? "";
                            decimal amt = ToDecimal(r["Amount"]);
                            if (mode.Contains("CASH")) digest.CashSale += amt;
                            else if (mode.Contains("CARD")) digest.CardSale += amt;
                            else if (mode.Contains("UPI") || mode.Contains("QR") || mode.Contains("GPAY") || mode.Contains("PHONEPE") || mode.Contains("ONLINE")) digest.UpiSale += amt;
                            else if (mode.Contains("CREDIT")) digest.CreditSale += amt;
                            else digest.OtherSale += amt;
                        }
                    }
                }

                // 4. Top 5 Selling Items
                string topSql = @"
SELECT TOP 5
    ISNULL(NULLIF(sd.ItemName, ''), ISNULL(im.Description, 'Item')) AS ItemName,
    ISNULL(sd.Unit, '') AS Unit,
    SUM(ISNULL(sd.Qty, 0)) AS Qty,
    SUM(ISNULL(sd.TotalAmount, 0)) AS Amount
FROM dbo.SMaster sm WITH (NOLOCK)
INNER JOIN dbo.SDetails sd WITH (NOLOCK)
    ON sm.BillNo = sd.BillNo
   AND sm.BranchId = sd.BranchId
   AND sm.CompanyId = sd.CompanyId
   AND sm.FinYearId = sd.FinYearId
LEFT JOIN dbo.ItemMaster im WITH (NOLOCK) ON sd.ItemId = im.ItemId
WHERE sm.BillDate >= @StartDate
  AND sm.BillDate < @EndDate
  AND (@BranchId <= 0 OR sm.BranchId = @BranchId)
  AND (@CompanyId <= 0 OR sm.CompanyId = @CompanyId)
  AND (@FinYearId <= 0 OR sm.FinYearId = @FinYearId)
  AND ISNULL(sm.CancelFlag, 0) = 0
  AND ISNULL(sm.Status, '') NOT IN ('Hold', 'HOLD')
  AND (@IncludeBlack = 1 OR ISNULL(sd.IsBlackItem, ISNULL(im.IsBlackItem, 0)) = 0)
GROUP BY ISNULL(NULLIF(sd.ItemName, ''), ISNULL(im.Description, 'Item')), ISNULL(sd.Unit, '')
ORDER BY Amount DESC;";

                using (var cmd = new SqlCommand(topSql, conn))
                {
                    cmd.CommandTimeout = 60;
                    AddCommonParams(cmd, companyId, branchId, finYearId, start, endExclusive, includeBlack);
                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            digest.TopItems.Add(new DigestTopItem
                            {
                                ItemName = r["ItemName"]?.ToString() ?? string.Empty,
                                Unit = r["Unit"]?.ToString() ?? string.Empty,
                                Qty = ToDecimal(r["Qty"]),
                                Amount = ToDecimal(r["Amount"])
                            });
                        }
                    }
                }

                // 5. Stock Alerts (counts + top 5 lowest)
                string stockCountSql = @"
SELECT
    SUM(CASE WHEN ISNULL(ps.Stock, 0) < 0 THEN 1 ELSE 0 END) AS NegativeCount,
    SUM(CASE WHEN ISNULL(ps.Stock, 0) >= 0 AND ISNULL(ps.Stock, 0) <= CASE WHEN ISNULL(ps.ReOrder, 0) > 0 THEN ps.ReOrder ELSE @Threshold END THEN 1 ELSE 0 END) AS LowCount
FROM dbo.PriceSettings ps WITH (NOLOCK)
INNER JOIN dbo.ItemMaster im WITH (NOLOCK) ON im.ItemId = ps.ItemId
WHERE ISNULL(im.Active, 0) = 0
  AND ISNULL(ps.IsBaseUnit, 'Y') = 'Y'
  AND (@BranchId <= 0 OR ps.BranchId = @BranchId);";

                using (var cmd = new SqlCommand(stockCountSql, conn))
                {
                    cmd.CommandTimeout = 60;
                    cmd.Parameters.AddWithValue("@BranchId", branchId);
                    cmd.Parameters.AddWithValue("@Threshold", lowStockThreshold);
                    using (var r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            digest.NegativeStockCount = ToInt(r["NegativeCount"]);
                            digest.LowStockCount = ToInt(r["LowCount"]);
                        }
                    }
                }

                string stockListSql = @"
SELECT TOP 5
    ISNULL(im.Description, '') AS ItemName,
    ISNULL(ps.Stock, 0) AS CurrentStock,
    CASE WHEN ISNULL(ps.ReOrder, 0) > 0 THEN ps.ReOrder ELSE @Threshold END AS ReorderLevel,
    ISNULL(ps.Unit, '') AS Unit
FROM dbo.PriceSettings ps WITH (NOLOCK)
INNER JOIN dbo.ItemMaster im WITH (NOLOCK) ON im.ItemId = ps.ItemId
WHERE ISNULL(im.Active, 0) = 0
  AND ISNULL(ps.IsBaseUnit, 'Y') = 'Y'
  AND (@BranchId <= 0 OR ps.BranchId = @BranchId)
  AND ISNULL(ps.Stock, 0) <= CASE WHEN ISNULL(ps.ReOrder, 0) > 0 THEN ps.ReOrder ELSE @Threshold END
ORDER BY ps.Stock ASC, im.Description ASC;";

                using (var cmd = new SqlCommand(stockListSql, conn))
                {
                    cmd.CommandTimeout = 60;
                    cmd.Parameters.AddWithValue("@BranchId", branchId);
                    cmd.Parameters.AddWithValue("@Threshold", lowStockThreshold);
                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            digest.LowStockItems.Add(new DigestStockAlert
                            {
                                ItemName = r["ItemName"]?.ToString() ?? string.Empty,
                                CurrentStock = ToDecimal(r["CurrentStock"]),
                                ReorderLevel = ToDecimal(r["ReorderLevel"]),
                                Unit = r["Unit"]?.ToString() ?? string.Empty
                            });
                        }
                    }
                }
            }
            finally
            {
                if (openedHere && DataConnection.State == ConnectionState.Open)
                    DataConnection.Close();
            }

            return digest;
        }

        private static void AddCommonParams(SqlCommand cmd, int companyId, int branchId, int finYearId, DateTime start, DateTime endExclusive, bool includeBlack)
        {
            cmd.Parameters.AddWithValue("@CompanyId", companyId);
            cmd.Parameters.AddWithValue("@BranchId", branchId);
            cmd.Parameters.AddWithValue("@FinYearId", finYearId);
            cmd.Parameters.AddWithValue("@StartDate", start);
            cmd.Parameters.AddWithValue("@EndDate", endExclusive);
            cmd.Parameters.AddWithValue("@IncludeBlack", includeBlack ? 1 : 0);
        }

        private string ReadString(int companyId, int branchId, string key, string fallback)
        {
            string val = _settingsRepo.GetSettingValue(companyId, branchId, key);
            return string.IsNullOrEmpty(val) ? fallback : val;
        }

        private bool ReadBool(int companyId, int branchId, string key, bool fallback)
        {
            string val = _settingsRepo.GetSettingValue(companyId, branchId, key);
            if (string.IsNullOrWhiteSpace(val)) return fallback;
            val = val.Trim().ToLowerInvariant();
            return val == "true" || val == "1" || val == "yes" || val == "y";
        }

        private int ReadInt(int companyId, int branchId, string key, int fallback)
        {
            string val = _settingsRepo.GetSettingValue(companyId, branchId, key);
            return int.TryParse(val, out int parsed) ? parsed : fallback;
        }

        private decimal ReadDecimal(int companyId, int branchId, string key, decimal fallback)
        {
            string val = _settingsRepo.GetSettingValue(companyId, branchId, key);
            return decimal.TryParse(val, out decimal parsed) ? parsed : fallback;
        }

        private static int ToInt(object value)
        {
            if (value == null || value == DBNull.Value) return 0;
            return Convert.ToInt32(value);
        }

        private static decimal ToDecimal(object value)
        {
            if (value == null || value == DBNull.Value) return 0m;
            return Convert.ToDecimal(value);
        }
    }
}
