using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SBMS.Models;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using System.Web.Hosting;

namespace SBMS.Classes
{
    /// <summary>
    /// "Log a ticket" (Help screen). A ticket is saved in dbo.SupportTickets first, then sent to the
    /// NestErp helpdesk as an HD Ticket with Platform = Data Fusion (that field drives the assignment
    /// rules and the hourly ticket job). Sent with the shared "Ticket Logger" login, which can only
    /// create tickets; its URL + key live in NestErp.config, kept out of git. A ticket Nest didn't
    /// take is retried from page loads (RetryUnsentSoon), so nothing is lost while Nest is down.
    /// </summary>
    public static class SupportTickets
    {
        public static readonly Dictionary<string, string> Priority = new Dictionary<string, string>
        {
            { "Question", "Medium" }, { "Bug", "High" }, { "Improvement", "Medium" }
        };
        public const int GiveUpDays = 7;  // an unsent ticket older than this is no longer retried
        private const int MaxPerHour = 5;  // per company

        /// <summary>Off until NestErp.config gives the helpdesk URL: no button, no background retries.</summary>
        public static bool Enabled => !string.IsNullOrEmpty(ConfigurationManager.AppSettings["NestErpUrl"]);

        private static readonly HttpClient Client = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
        private static long lastRetryTicks;

        public class Row
        {
            public int TicketID { get; set; }
            public string NestTicket { get; set; }
            public DateTime CreatedAt { get; set; }
            public string TicketType { get; set; }
            public string Subject { get; set; }
            public string LoggedBy { get; set; }
        }

        private class Pending
        {
            public long CoID { get; set; }
            public string ReplyTo { get; set; }
            public string TicketType { get; set; }
            public string Priority { get; set; }
            public string Subject { get; set; }
            public string Description { get; set; }
        }

        /// <summary>Saves the ticket, then sends it. Returns the Nest ticket number, or null when it is
        /// saved but Nest didn't take it yet (it is retried later). Throws only if it can't be saved.</summary>
        public static async Task<string> SaveAndSendAsync(UserDetails user, string type, string subject, string body,
                                                         string email, string screen, string host)
        {
            Func<string, string> enc = HttpUtility.HtmlEncode;
            int id;
            using (var db = new SBMSEntities(Config.GetConnectionString()))
            {
                string company = db.CompanyMasters.Where(x => x.SBCACoID == user.CoID).Select(x => x.CompanyName).FirstOrDefault() ?? "";

                // Same footer as nest_support, so agents and the ticket job read every platform alike.
                string description =
                    "<p>" + enc(body).Replace("\r\n", "\n").Replace("\n", "<br>") + "</p><hr><p>" +
                    "<b>Reported by:</b> " + enc(user.UserName ?? "") + " (" + enc(email) + "), login " + enc(user.LoginName ?? "") +
                        (user.UseGenericLogin ? " (shared login)" : "") + ", role " + enc(user.RoleName ?? "") + "<br>" +
                    "<b>Company:</b> " + enc(company) + " (Sage company ID " + user.CoID + ")<br>" +
                    "<b>Site:</b> Data Fusion (" + enc(host ?? "") + ")<br>" +
                    "<b>Screen:</b> " + enc(screen ?? "") + "</p>";

                // Attempts 1 + LastTry now = this send is under way, so the background retry leaves it alone.
                // The WHERE caps a company at MaxPerHour, so a scripted login can't flood Nest (and the
                // ticket job) or use its acknowledgement emails to spam the reply-to addresses.
                int? newId = db.Database.SqlQuery<int?>(
                    "INSERT INTO dbo.SupportTickets (CoID, LoggedBy, ReplyTo, TicketType, Priority, Subject, Description, Attempts, LastTry) " +
                    "OUTPUT INSERTED.TicketID SELECT @p0, @p1, @p2, @p3, @p4, @p5, @p6, 1, GETDATE() " +
                    "WHERE (SELECT COUNT(*) FROM dbo.SupportTickets WHERE CoID = @p0 AND CreatedAt > DATEADD(HOUR, -1, GETDATE())) < @p7",
                    user.CoID, Cut(user.LoginName ?? user.UserName ?? "", 100), email, type, Priority[type], subject, description, MaxPerHour)
                    .SingleOrDefault();
                id = newId ?? throw new InvalidOperationException($"Ticket limit reached: {MaxPerHour} an hour for this company");
            }
            return await SendAsync(id);
        }

        /// <summary>This company's tickets, newest first.</summary>
        public static List<Row> ForCompany(long coId)
        {
            using (var db = new SBMSEntities(Config.GetConnectionString()))
                return db.Database.SqlQuery<Row>(
                    "SELECT TOP 50 TicketID, NestTicket, CreatedAt, TicketType, Subject, LoggedBy " +
                    "FROM dbo.SupportTickets WHERE CoID = @p0 ORDER BY TicketID DESC", coId).ToList();
        }

        /// <summary>From page loads: sends tickets Nest didn't take, in the background so the page never
        /// waits; at most once every 5 minutes per app.</summary>
        public static void RetryUnsentSoon()
        {
            if (!Enabled) return;
            long now = DateTime.UtcNow.Ticks, last = Interlocked.Read(ref lastRetryTicks);
            if (now - last < TimeSpan.FromMinutes(5).Ticks || Interlocked.CompareExchange(ref lastRetryTicks, now, last) != last) return;

            HostingEnvironment.QueueBackgroundWorkItem(async ct =>
            {
                try
                {
                    // Oldest first, one at a time: the UPDATE claims the row, so a second server or app pool
                    // can't send the same ticket, and only rows really tried are stamped.
                    for (int n = 0; n < 10; n++)
                    {
                        int? id;
                        using (var db = new SBMSEntities(Config.GetConnectionString()))
                            id = db.Database.SqlQuery<int?>(
                                "WITH c AS (SELECT TOP (1) * FROM dbo.SupportTickets WHERE NestTicket IS NULL " +
                                "AND CreatedAt > DATEADD(DAY, -@p0, GETDATE()) AND LastTry < DATEADD(MINUTE, -4, GETDATE()) ORDER BY TicketID) " +
                                "UPDATE c SET Attempts = Attempts + 1, LastTry = GETDATE() OUTPUT INSERTED.TicketID", GiveUpDays).FirstOrDefault();
                        if (id == null || await SendAsync(id.Value) == null) break;  // none left, or Nest still down
                    }
                }
                catch (Exception ex)
                {
                    try { new ApiUrlCall().LogErrorToFile("SupportTickets retry – " + ex); } catch { }
                }
            });
        }

        // shortcut: a send that times out AFTER Nest saved the ticket is sent again later (duplicate on Nest);
        // checking first would need the shared login to read tickets, which it deliberately can't.
        private static async Task<string> SendAsync(int id)
        {
            Pending t;
            string ticketNo;
            using (var db = new SBMSEntities(Config.GetConnectionString()))
                t = db.Database.SqlQuery<Pending>(
                    "SELECT CoID, ReplyTo, TicketType, Priority, Subject, Description FROM dbo.SupportTickets WHERE TicketID = @p0", id).Single();
            try
            {
                string url = ConfigurationManager.AppSettings["NestErpUrl"];
                string key = ConfigurationManager.AppSettings["NestErpApiKey"];
                string secret = ConfigurationManager.AppSettings["NestErpApiSecret"];
                if (string.IsNullOrWhiteSpace(url) || string.IsNullOrWhiteSpace(key) || string.IsNullOrWhiteSpace(secret))
                    throw new InvalidOperationException("NestErp ticket settings missing (NestErp.config)");

                var ticket = new
                {
                    subject = t.Subject,
                    description = t.Description,
                    raised_by = t.ReplyTo,
                    ticket_type = t.TicketType,
                    priority = t.Priority,
                    custom_platform = "Data Fusion",
                    custom_sage_company_id = t.CoID.ToString()
                };
                using (var req = new HttpRequestMessage(HttpMethod.Post, url.TrimEnd('/') + "/api/resource/HD%20Ticket"))
                {
                    req.Headers.TryAddWithoutValidation("Authorization", "token " + key + ":" + secret);
                    req.Content = new StringContent(JsonConvert.SerializeObject(ticket), Encoding.UTF8, "application/json");
                    using (var resp = await Client.SendAsync(req).ConfigureAwait(false))
                    {
                        string text = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                        if (!resp.IsSuccessStatusCode)
                            throw new HttpRequestException("Nest refused the ticket: " + (int)resp.StatusCode + " " + Cut(text, 400));
                        ticketNo = (string)JObject.Parse(text)["data"]?["name"];
                        if (string.IsNullOrEmpty(ticketNo)) throw new HttpRequestException("Nest returned no ticket number: " + Cut(text, 400));
                    }
                }
            }
            catch (Exception ex)
            {
                try
                {
                    using (var db = new SBMSEntities(Config.GetConnectionString()))
                        db.Database.ExecuteSqlCommand("UPDATE dbo.SupportTickets SET LastError = @p0 WHERE TicketID = @p1", Cut(ex.Message, 500), id);
                    new ApiUrlCall().LogErrorToFile($"CoID:{t.CoID} SupportTickets send #{id} – {ex}");
                }
                catch { }
                return null;
            }

            try
            {
                using (var db = new SBMSEntities(Config.GetConnectionString()))
                    db.Database.ExecuteSqlCommand(
                        "UPDATE dbo.SupportTickets SET NestTicket = @p0, SentAt = GETDATE(), LastError = NULL WHERE TicketID = @p1",
                        Cut(ticketNo, 20), id);
            }
            catch (Exception ex)
            {
                try { new ApiUrlCall().LogErrorToFile($"CoID:{t.CoID} SupportTickets #{id} accepted by Nest as {ticketNo} but not recorded here (may be sent again) – {ex}"); } catch { }
            }
            return ticketNo;
        }

        private static string Cut(string s, int max) => s == null || s.Length <= max ? s : s.Substring(0, max);
    }
}
