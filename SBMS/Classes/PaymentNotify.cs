using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Configuration;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Web;
using Newtonsoft.Json;
using SBMS.Classes;
using SBMS.Models;

namespace SBMS
{
    /// <summary>
    /// NestERP calls this when a subscription invoice is paid (custom_subscription/datafusion.py,
    /// "Data Fusion" Subscription App record). account_ids are Sage company IDs. Moves
    /// CompanyMaster.UseEndDate to the day after the paid period ends, never backwards, so a
    /// repeated or replayed call changes nothing. The body is signed with HMAC-SHA256 using
    /// PaymentWebhookSecret in the billingSettings section of Web.config.
    /// </summary>
    public class PaymentNotify : IHttpHandler
    {
        private class Payload
        {
            public string invoice { get; set; }
            public List<string> account_ids { get; set; }
            public string paid_to { get; set; }
        }

        public void ProcessRequest(HttpContext context)
        {
            context.Response.ContentType = "text/plain";
            context.Response.TrySkipIisCustomErrors = true;
            try
            {
                if (context.Request.HttpMethod != "POST") { Reply(context, 405, "POST only"); return; }

                var settings = ConfigurationManager.GetSection("billingSettings") as NameValueCollection;
                string secret = ConfigEncryptionHelper.DecryptValue(settings?["PaymentWebhookSecret"] ?? "");
                if (string.IsNullOrEmpty(secret)) { Reply(context, 503, "Not configured"); return; }

                byte[] raw;
                using (var ms = new MemoryStream())
                {
                    context.Request.InputStream.CopyTo(ms);
                    raw = ms.ToArray();
                }

                string expected;
                using (var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret)))
                    expected = BitConverter.ToString(hmac.ComputeHash(raw)).Replace("-", "").ToLowerInvariant();

                string given = (context.Request.Headers["X-Subscription-Signature"] ?? "").Trim().ToLowerInvariant();
                if (!SameText(expected, given))
                {
                    Log("PaymentNotify refused: bad signature, ip " + ClientIp(context));
                    Reply(context, 401, "Bad signature");
                    return;
                }

                Payload data = JsonConvert.DeserializeObject<Payload>(Encoding.UTF8.GetString(raw));
                DateTime paidTo;
                if (data?.account_ids == null || data.account_ids.Count == 0 ||
                    !DateTime.TryParseExact(data.paid_to, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out paidTo))
                {
                    Reply(context, 400, "Bad payload");
                    return;
                }

                // Login locks out once UseEndDate passes, so access runs to the end of the paid day.
                DateTime newEnd = paidTo.Date.AddDays(1);
                var missing = new List<string>();

                using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
                {
                    foreach (string id in data.account_ids)
                    {
                        long coId;
                        var rows = long.TryParse(id, NumberStyles.None, CultureInfo.InvariantCulture, out coId)
                            ? _db.CompanyMasters.Where(x => x.SBCACoID == coId).ToList()
                            : new List<CompanyMaster>();
                        if (rows.Count == 0) { missing.Add(id); continue; }

                        foreach (var co in rows)
                        {
                            if (co.UseEndDate.HasValue && co.UseEndDate.Value >= newEnd) continue;
                            co.UseEndDate = newEnd;
                        }
                    }
                    _db.SaveChanges();
                }

                if (missing.Count > 0) { Reply(context, 404, "Unknown company ID(s): " + string.Join(", ", missing)); return; }
                Reply(context, 200, "OK");
            }
            catch (Exception ex)
            {
                Log("PaymentNotify failed: " + ex);
                Reply(context, 500, "Server error");
            }
        }

        private static void Reply(HttpContext context, int status, string text)
        {
            context.Response.StatusCode = status;
            context.Response.Write(text);
        }

        // Constant-time compare, so the signature cannot be guessed byte by byte from response times.
        private static bool SameText(string a, string b)
        {
            if (a.Length != b.Length) return false;
            int diff = 0;
            for (int i = 0; i < a.Length; i++) diff |= a[i] ^ b[i];
            return diff == 0;
        }

        private static string ClientIp(HttpContext context) =>
            context.Request.Headers["CF-Connecting-IP"] ?? context.Request.UserHostAddress ?? "?";

        private static void Log(string message) => new ApiUrlCall().LogErrorToFile(message);

        public bool IsReusable => false;
    }
}
