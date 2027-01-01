using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;

namespace ModelClass.Report
{
    public class DigestTopItem
    {
        public string ItemName { get; set; }
        public decimal Qty { get; set; }
        public string Unit { get; set; }
        public decimal Amount { get; set; }
    }

    public class DigestStockAlert
    {
        public string ItemName { get; set; }
        public decimal CurrentStock { get; set; }
        public decimal ReorderLevel { get; set; }
        public string Unit { get; set; }
    }

    public class DailyOwnerDigestSettings
    {
        public bool AutoSendOnDayEnd { get; set; } = false;
        public string OwnerWhatsAppNumber { get; set; } = string.Empty;
        public string OwnerEmail { get; set; } = string.Empty;
        public string SmtpHost { get; set; } = "smtp.gmail.com";
        public int SmtpPort { get; set; } = 587;
        public string SmtpUser { get; set; } = string.Empty;
        public string SmtpPassword { get; set; } = string.Empty;
        public bool SmtpUseSsl { get; set; } = true;
        public string FromEmail { get; set; } = string.Empty;
        public bool IncludeBlackItems { get; set; } = false;
        public decimal LowStockThreshold { get; set; } = 5m;

        public bool IsEmailConfigured =>
            !string.IsNullOrWhiteSpace(OwnerEmail) &&
            !string.IsNullOrWhiteSpace(SmtpHost) &&
            SmtpPort > 0 &&
            !string.IsNullOrWhiteSpace(SmtpUser) &&
            !string.IsNullOrWhiteSpace(SmtpPassword);
    }

    public class DailyOwnerDigest
    {
        public int BranchId { get; set; }
        public string BranchName { get; set; } = "Main Branch";
        public DateTime DigestDate { get; set; } = DateTime.Today;
        public DateTime GeneratedAt { get; set; } = DateTime.Now;
        public string ReportType { get; set; } = "Day End Closing";

        // Sales summary
        public int TotalBills { get; set; }
        public decimal GrossSales { get; set; }
        public decimal TotalDiscount { get; set; }
        public decimal TotalReturns { get; set; }
        public decimal TotalTax { get; set; }
        public decimal NetSales { get; set; }
        public decimal EstimatedProfit { get; set; }

        // Payment breakdown
        public decimal CashSale { get; set; }
        public decimal CardSale { get; set; }
        public decimal UpiSale { get; set; }
        public decimal CreditSale { get; set; }
        public decimal OtherSale { get; set; }

        // Closing cash drawer (optional, populated when triggered from frmClosing)
        public bool HasClosingCashData { get; set; }
        public decimal ExpectedCash { get; set; }
        public decimal CountedCash { get; set; }
        public decimal CashDifference { get; set; }

        // Alerts & insights
        public int NegativeStockCount { get; set; }
        public int LowStockCount { get; set; }
        public List<DigestTopItem> TopItems { get; set; } = new List<DigestTopItem>();
        public List<DigestStockAlert> LowStockItems { get; set; } = new List<DigestStockAlert>();

        public decimal ProfitMarginPercent => NetSales > 0 ? Math.Round((EstimatedProfit / NetSales) * 100m, 1) : 0m;

        public string BuildPlainTextSummary(string currency = "₹")
        {
            var sb = new StringBuilder();
            sb.AppendLine($"*DAILY CLOSING SUMMARY - {BranchName}*");
            sb.AppendLine($"Date: {DigestDate:dd MMM yyyy} | {ReportType}");
            sb.AppendLine("-----------------------------");
            sb.AppendLine($"Net Sales: *{currency}{NetSales:N2}* ({TotalBills} bills)");
            sb.AppendLine($"Gross Sales: {currency}{GrossSales:N2}");
            if (TotalDiscount > 0) sb.AppendLine($"Discounts: -{currency}{TotalDiscount:N2}");
            if (TotalReturns > 0) sb.AppendLine($"Returns: -{currency}{TotalReturns:N2}");
            sb.AppendLine($"Tax (GST): {currency}{TotalTax:N2}");
            sb.AppendLine($"Est. Profit: *{currency}{EstimatedProfit:N2}* ({ProfitMarginPercent:0.0}%)");
            sb.AppendLine();
            sb.AppendLine("*PAYMENT BREAKDOWN*");
            sb.AppendLine($"Cash: {currency}{CashSale:N2}");
            sb.AppendLine($"Card: {currency}{CardSale:N2}");
            sb.AppendLine($"UPI: {currency}{UpiSale:N2}");
            if (CreditSale > 0) sb.AppendLine($"Credit: {currency}{CreditSale:N2}");
            if (OtherSale > 0) sb.AppendLine($"Other: {currency}{OtherSale:N2}");

            if (HasClosingCashData)
            {
                string diffTag = CashDifference == 0 ? "Matched" : (CashDifference > 0 ? "Excess" : "Short");
                sb.AppendLine();
                sb.AppendLine("*CASH DRAWER*");
                sb.AppendLine($"Expected: {currency}{ExpectedCash:N2}");
                sb.AppendLine($"Counted: {currency}{CountedCash:N2}");
                sb.AppendLine($"Difference: {currency}{CashDifference:N2} ({diffTag})");
            }

            if (TopItems != null && TopItems.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("*TOP 5 SELLING ITEMS*");
                int rank = 1;
                foreach (var item in TopItems.Take(5))
                {
                    sb.AppendLine($"{rank++}. {item.ItemName} - {item.Qty:0.##} {item.Unit} ({currency}{item.Amount:N2})");
                }
            }

            if (LowStockCount > 0 || NegativeStockCount > 0)
            {
                sb.AppendLine();
                sb.AppendLine("*STOCK ALERTS*");
                sb.AppendLine($"Low Stock Items: {LowStockCount} | Negative Stock: {NegativeStockCount}");
                foreach (var alert in LowStockItems.Take(5))
                {
                    sb.AppendLine($"- {alert.ItemName}: {alert.CurrentStock:0.##} {alert.Unit}");
                }
            }

            sb.AppendLine();
            sb.AppendLine($"Sent by NexorisPOS at {GeneratedAt:hh:mm tt}");
            return sb.ToString();
        }

        public string BuildHtmlSummary(string currency = "₹")
        {
            string Enc(string s) => WebUtility.HtmlEncode(s ?? string.Empty);
            string diffColor = CashDifference == 0 ? "#16a34a" : (CashDifference > 0 ? "#0284c7" : "#dc2626");
            string diffLabel = CashDifference == 0 ? "Matched" : (CashDifference > 0 ? "Excess" : "Short");

            var sb = new StringBuilder();
            sb.AppendLine("<!DOCTYPE html><html><head><meta charset='utf-8'><meta name='viewport' content='width=device-width,initial-scale=1'></head>");
            sb.AppendLine("<body style='margin:0;padding:16px;background:#f1f5f9;font-family:Segoe UI,Arial,sans-serif;color:#0f172a;'>");
            sb.AppendLine("<div style='max-width:560px;margin:0 auto;background:#ffffff;border-radius:12px;overflow:hidden;border:1px solid #e2e8f0;'>");

            // Header
            sb.AppendLine("<div style='background:#0f172a;color:#ffffff;padding:20px 24px;'>");
            sb.AppendLine($"<div style='font-size:12px;letter-spacing:1px;color:#94a3b8;text-transform:uppercase;'>{Enc(ReportType)}</div>");
            sb.AppendLine($"<div style='font-size:20px;font-weight:700;margin-top:4px;'>{Enc(BranchName)}</div>");
            sb.AppendLine($"<div style='font-size:13px;color:#cbd5e1;margin-top:2px;'>{DigestDate:dddd, dd MMMM yyyy}</div>");
            sb.AppendLine("</div>");

            // KPI row
            sb.AppendLine("<div style='padding:20px 24px 8px 24px;'>");
            sb.AppendLine("<table style='width:100%;border-collapse:separate;border-spacing:8px 0;'>");
            sb.AppendLine("<tr>");
            sb.AppendLine($"<td style='background:#eff6ff;border-radius:8px;padding:12px;text-align:center;'><div style='font-size:11px;color:#1d4ed8;text-transform:uppercase;'>Net Sales</div><div style='font-size:18px;font-weight:700;color:#1e3a8a;margin-top:4px;'>{Enc(currency)}{NetSales:N2}</div><div style='font-size:11px;color:#475569;'>{TotalBills} bills</div></td>");
            sb.AppendLine($"<td style='background:#f0fdf4;border-radius:8px;padding:12px;text-align:center;'><div style='font-size:11px;color:#15803d;text-transform:uppercase;'>Est. Profit</div><div style='font-size:18px;font-weight:700;color:#14532d;margin-top:4px;'>{Enc(currency)}{EstimatedProfit:N2}</div><div style='font-size:11px;color:#475569;'>{ProfitMarginPercent:0.0}% margin</div></td>");
            sb.AppendLine("</tr></table></div>");

            // Sales & Payments table
            sb.AppendLine("<div style='padding:12px 24px;'>");
            sb.AppendLine("<div style='font-size:13px;font-weight:700;color:#334155;margin-bottom:8px;'>PAYMENT BREAKDOWN</div>");
            sb.AppendLine("<table style='width:100%;border-collapse:collapse;font-size:13px;'>");
            AppendHtmlRow(sb, "Cash", $"{currency}{CashSale:N2}");
            AppendHtmlRow(sb, "Card", $"{currency}{CardSale:N2}");
            AppendHtmlRow(sb, "UPI", $"{currency}{UpiSale:N2}");
            if (CreditSale > 0) AppendHtmlRow(sb, "Credit", $"{currency}{CreditSale:N2}");
            if (OtherSale > 0) AppendHtmlRow(sb, "Other", $"{currency}{OtherSale:N2}");
            AppendHtmlRow(sb, "GST / Tax", $"{currency}{TotalTax:N2}");
            if (TotalDiscount > 0) AppendHtmlRow(sb, "Discounts", $"-{currency}{TotalDiscount:N2}");
            if (TotalReturns > 0) AppendHtmlRow(sb, "Returns", $"-{currency}{TotalReturns:N2}");
            sb.AppendLine("</table></div>");

            // Cash Drawer
            if (HasClosingCashData)
            {
                sb.AppendLine("<div style='padding:8px 24px 12px 24px;'>");
                sb.AppendLine("<div style='font-size:13px;font-weight:700;color:#334155;margin-bottom:8px;'>CASH DRAWER</div>");
                sb.AppendLine("<table style='width:100%;border-collapse:collapse;font-size:13px;'>");
                AppendHtmlRow(sb, "Expected Cash", $"{currency}{ExpectedCash:N2}");
                AppendHtmlRow(sb, "Counted Cash", $"{currency}{CountedCash:N2}");
                sb.AppendLine($"<tr><td style='padding:6px 0;border-bottom:1px solid #f1f5f9;font-weight:600;'>Difference ({diffLabel})</td><td style='padding:6px 0;border-bottom:1px solid #f1f5f9;text-align:right;font-weight:700;color:{diffColor};'>{Enc(currency)}{CashDifference:N2}</td></tr>");
                sb.AppendLine("</table></div>");
            }

            // Top items
            if (TopItems != null && TopItems.Count > 0)
            {
                sb.AppendLine("<div style='padding:8px 24px 12px 24px;'>");
                sb.AppendLine("<div style='font-size:13px;font-weight:700;color:#334155;margin-bottom:8px;'>TOP SELLING ITEMS</div>");
                sb.AppendLine("<table style='width:100%;border-collapse:collapse;font-size:13px;'>");
                foreach (var item in TopItems.Take(5))
                {
                    AppendHtmlRow(sb, $"{item.ItemName} ({item.Qty:0.##} {item.Unit})", $"{currency}{item.Amount:N2}");
                }
                sb.AppendLine("</table></div>");
            }

            // Stock alerts
            if (LowStockCount > 0 || NegativeStockCount > 0)
            {
                sb.AppendLine("<div style='margin:8px 24px 16px 24px;padding:12px 14px;background:#fef2f2;border:1px solid #fecaca;border-radius:8px;'>");
                sb.AppendLine($"<div style='font-size:13px;font-weight:700;color:#991b1b;'>Stock Alerts: {LowStockCount} Low | {NegativeStockCount} Negative</div>");
                if (LowStockItems != null && LowStockItems.Count > 0)
                {
                    sb.AppendLine("<ul style='margin:6px 0 0 18px;padding:0;font-size:12px;color:#7f1d1d;'>");
                    foreach (var alert in LowStockItems.Take(5))
                    {
                        sb.AppendLine($"<li>{Enc(alert.ItemName)}: <strong>{alert.CurrentStock:0.##} {Enc(alert.Unit)}</strong></li>");
                    }
                    sb.AppendLine("</ul>");
                }
                sb.AppendLine("</div>");
            }

            // Footer
            sb.AppendLine($"<div style='padding:12px 24px;background:#f8fafc;border-top:1px solid #e2e8f0;font-size:11px;color:#64748b;text-align:center;'>Generated by NexorisPOS on {GeneratedAt:dd MMM yyyy hh:mm tt}</div>");
            sb.AppendLine("</div></body></html>");
            return sb.ToString();
        }

        private static void AppendHtmlRow(StringBuilder sb, string label, string value)
        {
            sb.AppendLine($"<tr><td style='padding:6px 0;border-bottom:1px solid #f1f5f9;color:#475569;'>{WebUtility.HtmlEncode(label)}</td><td style='padding:6px 0;border-bottom:1px solid #f1f5f9;text-align:right;font-weight:600;color:#0f172a;'>{WebUtility.HtmlEncode(value)}</td></tr>");
        }
    }
}
