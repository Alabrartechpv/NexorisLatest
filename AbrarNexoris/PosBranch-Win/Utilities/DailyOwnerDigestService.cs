using ModelClass.Report;
using System;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Mail;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace PosBranch_Win.Utilities
{
    public static class DailyOwnerDigestService
    {
        public static async Task SendEmailAsync(DailyOwnerDigest digest, DailyOwnerDigestSettings settings, string currency = "₹")
        {
            if (digest == null) throw new ArgumentNullException(nameof(digest));
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            if (!settings.IsEmailConfigured)
                throw new InvalidOperationException("Email settings are incomplete. Please configure Owner Email and SMTP details in Settings.");

            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;

            string fromAddress = string.IsNullOrWhiteSpace(settings.FromEmail) ? settings.SmtpUser : settings.FromEmail;
            string subject = $"Daily Closing Summary - {digest.BranchName} ({digest.DigestDate:dd MMM yyyy}) | Net Sales {currency}{digest.NetSales:N2}";

            using (var message = new MailMessage())
            {
                message.From = new MailAddress(fromAddress, "NexorisPOS");
                foreach (var recipient in settings.OwnerEmail.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    message.To.Add(recipient.Trim());
                }

                message.Subject = subject;
                message.SubjectEncoding = Encoding.UTF8;
                message.BodyEncoding = Encoding.UTF8;
                message.IsBodyHtml = true;
                message.Body = digest.BuildHtmlSummary(currency);

                using (var smtp = new SmtpClient(settings.SmtpHost.Trim(), settings.SmtpPort))
                {
                    smtp.EnableSsl = settings.SmtpUseSsl;
                    smtp.DeliveryMethod = SmtpDeliveryMethod.Network;
                    smtp.UseDefaultCredentials = false;
                    smtp.Credentials = new NetworkCredential(settings.SmtpUser.Trim(), settings.SmtpPassword);
                    smtp.Timeout = 20000;

                    await smtp.SendMailAsync(message).ConfigureAwait(false);
                }
            }
        }

        public static string NormalizePhoneNumber(string phone)
        {
            if (string.IsNullOrWhiteSpace(phone)) return string.Empty;
            string digits = new string(phone.Where(char.IsDigit).ToArray());
            if (digits.Length == 10)
            {
                // Default Indian country code if 10-digit mobile number is entered
                digits = "91" + digits;
            }
            return digits;
        }

        public static void OpenWhatsApp(DailyOwnerDigest digest, string phoneNumber, string currency = "₹")
        {
            if (digest == null) throw new ArgumentNullException(nameof(digest));

            string text = Uri.EscapeDataString(digest.BuildPlainTextSummary(currency));
            string normalizedPhone = NormalizePhoneNumber(phoneNumber);
            string url = string.IsNullOrEmpty(normalizedPhone)
                ? $"https://wa.me/?text={text}"
                : $"https://wa.me/{normalizedPhone}?text={text}";

            Process.Start(new ProcessStartInfo
            {
                FileName = url,
                UseShellExecute = true
            });
        }

        public static void CopyToClipboard(DailyOwnerDigest digest, string currency = "₹")
        {
            if (digest == null) return;
            Clipboard.SetText(digest.BuildPlainTextSummary(currency));
        }
    }
}
