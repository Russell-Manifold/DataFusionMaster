using Newtonsoft.Json;
using SBMS.Classes;
using SBMS.Models;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using System.Web.Hosting;
using System.Web.SessionState;
using System.Web.UI;

namespace SBMS.Classes
{
    /// <summary>
    /// Sales Order "Update Sage SO" and "Create Sage Tax Invoice" run here, in the background, so a slow
    /// Sage never hangs the page (KingPak, Dec 2026). The page waits up to 20 s for the result; after that
    /// the user may leave, and the person who started it gets a pop-up on whatever screen they are on when
    /// it ends. One row per send in dbo.SageSends (SQL/Add_SageSends.sql).
    /// </summary>
    public static class SageSend
    {
        public const string Update = "Update", Invoice = "Invoice";

        // A send left unfinished by an earlier process (restart, deploy) never finishes. Its row reads as
        // stopped once this process has run 2 minutes; the old process has been shut down by then.
        // shortcut: assumes one worker process per site (the IIS default); a web garden would need a lock in SQL.
        private static readonly DateTime ProcessStarted = DateTime.Now;
        private static DateTime AliveSince => DateTime.Now < ProcessStarted.AddMinutes(2) ? new DateTime(1900, 1, 1) : ProcessStarted;

        // One send at a time per company: Sage allows 100 calls a minute, and going over blocks the server's IP.
        private static readonly ConcurrentDictionary<long, SemaphoreSlim> CompanyGate = new ConcurrentDictionary<long, SemaphoreSlim>();

        private static int popupErrorsLogged;

        public class Row
        {
            public int SendID { get; set; }
            public long DocID { get; set; }
            public string DocNumber { get; set; }
            public Guid? DocGUID { get; set; }
            public string Job { get; set; }
            public Guid UserGUID { get; set; }
            public DateTime StartedAt { get; set; }
            public DateTime? FinishedAt { get; set; }
            public bool? Ok { get; set; }
            public string Message { get; set; }
            public bool Seen { get; set; }

            public bool IsRunning() => FinishedAt == null && StartedAt >= AliveSince;
            public bool IsStopped() => FinishedAt == null && !IsRunning();
        }

        private const string Columns = "SendID, DocID, DocNumber, DocGUID, Job, UserGUID, StartedAt, FinishedAt, Ok, Message, Seen";

        /// <summary>Starts the send in the background. Returns null when this order is already being sent
        /// (a refresh, a second click, another user); otherwise a task that completes when the send ends.</summary>
        public static Task Start(UserDetails user, long docId, string docNumber, Guid docGuid, string job,
                                 Func<Task<(bool Ok, string Message)>> work)
        {
            int sendId;
            using (var db = new SBMSEntities(Config.GetConnectionString()))
                // One statement: the range lock makes "not already sending" and the insert a single step.
                sendId = db.Database.SqlQuery<int>(
                    "INSERT INTO dbo.SageSends (CompanyID, DocID, DocNumber, DocGUID, Job, UserGUID, StartedAt) " +
                    "OUTPUT inserted.SendID " +
                    "SELECT @p0, @p1, @p2, @p3, @p4, @p5, @p6 WHERE NOT EXISTS (" +
                    "SELECT 1 FROM dbo.SageSends WITH (UPDLOCK, HOLDLOCK) " +
                    "WHERE CompanyID = @p0 AND DocID = @p1 AND FinishedAt IS NULL AND StartedAt >= @p7)",
                    user.CoID, docId, docNumber ?? "", docGuid, job, user.UserGuiD, DateTime.Now, AliveSince).FirstOrDefault();
            if (sendId == 0) return null;

            var done = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            try
            {
                HostingEnvironment.QueueBackgroundWorkItem(async ct =>
                {
                    try { await Run(sendId, user, work); }
                    finally { done.TrySetResult(true); }
                });
            }
            catch (InvalidOperationException)
            {
                // The site is shutting down: nothing was sent. Close the row so the order isn't stuck on "Sending".
                Finish(sendId, user.CoID, false, "The server was restarting, so nothing was sent. Please try again.");
                return Task.CompletedTask;
            }
            return done.Task;
        }

        private static async Task Run(int sendId, UserDetails user, Func<Task<(bool Ok, string Message)>> work)
        {
            (bool Ok, string Message) result;
            SemaphoreSlim gate = CompanyGate.GetOrAdd(user.CoID, _ => new SemaphoreSlim(1, 1));
            await gate.WaitAsync();
            try
            {
                result = await work();
            }
            catch (Exception ex)
            {
                new ApiUrlCall().LogErrorToFile($"CoID:{user.CoID} SageSend {sendId} - {ex}");
                result = (false, "Error: " + ex.Message);
            }
            finally
            {
                gate.Release();
            }

            Finish(sendId, user.CoID, result.Ok, result.Message);
        }

        private static void Finish(int sendId, long coId, bool ok, string msg)
        {
            msg = msg ?? "";
            if (msg.Length > 1000) msg = msg.Substring(0, 1000);
            try
            {
                using (var db = new SBMSEntities(Config.GetConnectionString()))
                    db.Database.ExecuteSqlCommand(
                        "UPDATE dbo.SageSends SET FinishedAt = @p1, Ok = @p2, Message = @p3 WHERE SendID = @p0",
                        sendId, DateTime.Now, ok, msg);
            }
            catch (Exception ex)
            {
                // The send itself is done; only its status could not be saved (it reads as stopped after a restart).
                new ApiUrlCall().LogErrorToFile($"CoID:{coId} SageSend {sendId} result not saved ({ok}: {msg}) - {ex}");
            }
        }

        /// <summary>The order's latest send, or null if it was never sent this way.</summary>
        public static Row Latest(long coId, long docId)
        {
            using (var db = new SBMSEntities(Config.GetConnectionString()))
                return db.Database.SqlQuery<Row>(
                    "SELECT TOP 1 " + Columns + " FROM dbo.SageSends WHERE CompanyID = @p0 AND DocID = @p1 ORDER BY SendID DESC",
                    coId, docId).FirstOrDefault();
        }

        public static bool IsRunning(long coId, long docId) => Latest(coId, docId)?.IsRunning() == true;

        public static void MarkSeen(int sendId, Guid userGuid)
        {
            using (var db = new SBMSEntities(Config.GetConnectionString()))
                db.Database.ExecuteSqlCommand("UPDATE dbo.SageSends SET Seen = 1 WHERE SendID = @p0 AND UserGUID = @p1", sendId, userGuid);
        }

        /// <summary>The Sales Order screen is showing this send's result: no pop-up for it on this page, and it
        /// counts as seen once the browser has shown it - not if they left during the wait (then the pop-up tells them).</summary>
        public static void ShownOnPage(Page page, Row s)
        {
            page.Items["SageSendShown"] = s.SendID;
            string url = VirtualPathUtility.ToAbsolute("~/SageSendStatus.ashx") + "?seen=" + s.SendID;
            // After 2 s: a page they already left still gets this response (the next page waits for it), but is
            // replaced before the timer fires, so the next page shows the pop-up instead.
            ScriptManager.RegisterStartupScript(page, typeof(SageSend), "seen" + s.SendID,
                "setTimeout(function () { fetch(" + JsonConvert.SerializeObject(url, Safe) + ", { method: 'POST', credentials: 'same-origin' }); }, 2000);", true);
        }

        /// <summary>Outstanding Sales Orders list: orders whose latest send is still running or did not go through.</summary>
        public static Dictionary<long, Row> ListMarks(long coId)
        {
            using (var db = new SBMSEntities(Config.GetConnectionString()))
                return db.Database.SqlQuery<Row>(
                    "SELECT " + Columns + " FROM (SELECT " + Columns + ", ROW_NUMBER() OVER (PARTITION BY DocID ORDER BY SendID DESC) AS rn " +
                    "FROM dbo.SageSends WHERE CompanyID = @p0) x WHERE rn = 1 AND (Ok IS NULL OR Ok = 0)", coId)
                    .ToDictionary(r => r.DocID);
        }

        /// <summary>Registers the pop-ups for the user's ended sends, and a check every 30 s while one of theirs
        /// is still running. watchDocId: the Sales Order screen watching its own order - checked every 10 s and
        /// reloaded when it ends. Once per page; never breaks the page.</summary>
        public static void RegisterPopups(Page page, UserDetails user, long watchDocId = 0)
        {
            if (page.Items["SageSendPopups"] != null) return;
            page.Items["SageSendPopups"] = true;
            try
            {
                string state = Poll(user, watchDocId, out bool anything, page.Items["SageSendShown"] as int? ?? 0);
                if (!anything) return;

                string handler = VirtualPathUtility.ToAbsolute("~/SageSendStatus.ashx") + (watchDocId > 0 ? "?doc=" + watchDocId : "");
                string reload = page.Request.Url.AbsolutePath + "?docid=" + HttpUtility.UrlEncode(page.Request.QueryString["docid"] ?? "");
                // ScriptManager: also runs after a partial (UpdatePanel) postback, e.g. the Sales Order buttons.
                ScriptManager.RegisterStartupScript(page, typeof(SageSend), "popups",
                    Script.Replace("__URL__", JsonConvert.SerializeObject(handler, Safe))
                          .Replace("__KEY__", watchDocId > 0 ? "'watch'" : "'user'")
                          .Replace("__RELOAD__", JsonConvert.SerializeObject(reload, Safe))
                          .Replace("__WAIT__", watchDocId > 0 ? "10000" : "30000")
                          .Replace("__STATE__", state), true);
            }
            catch (Exception ex)
            {
                // e.g. SQL/Add_SageSends.sql not run on this database: no pop-ups, but every page still works.
                if (Interlocked.Increment(ref popupErrorsLogged) <= 3)
                    new ApiUrlCall().LogErrorToFile($"CoID:{user.CoID} SageSend pop-ups - {ex.Message}");
            }
        }

        /// <summary>JSON for the pop-up script: the user's ended sends not shown yet (taken, so each shows once),
        /// whether one of theirs is still running, and reload=true when the watched order's send has ended.
        /// anything: false when there is nothing to show and nothing to wait for.</summary>
        public static string Poll(UserDetails user, long watchDocId, out bool anything, int shownSendId = 0)
        {
            bool running = false;
            anything = true;
            if (watchDocId > 0)
            {
                Row w = Latest(user.CoID, watchDocId);
                if (w == null || !w.IsRunning()) return "{\"reload\":true}";
                running = true;
            }

            var rows = new List<Row>();
            using (var db = new SBMSEntities(Config.GetConnectionString()))
            {
                // Cheap check first: nearly every page load has nothing waiting.
                int pending = db.Database.SqlQuery<int>(
                    "SELECT COUNT(*) FROM dbo.SageSends WHERE UserGUID = @p0 AND Seen = 0 AND SendID <> @p1", user.UserGuiD, shownSendId).First();
                if (pending > 0)
                {
                    // Ended (or stopped by a restart) and not shown yet: mark shown and take them in one statement.
                    rows = db.Database.SqlQuery<Row>(
                        "UPDATE dbo.SageSends SET Seen = 1 OUTPUT " + string.Join(", ", Columns.Split(',').Select(c => "inserted." + c.Trim())) +
                        " WHERE UserGUID = @p0 AND Seen = 0 AND SendID <> @p2 AND (FinishedAt IS NOT NULL OR StartedAt < @p1)",
                        user.UserGuiD, AliveSince, shownSendId).ToList();
                    running = running || pending > rows.Count;
                }
            }
            anything = running || rows.Count > 0;
            return Json(rows, running);
        }

        private static string Json(List<Row> rows, bool running)
        {
            string salesOrder = VirtualPathUtility.ToAbsolute("~/SalesOrder.aspx");
            return JsonConvert.SerializeObject(new
            {
                reload = false,
                running,
                done = rows.OrderBy(r => r.SendID).Select(r => new
                {
                    ok = r.Ok == true,
                    text = r.Ok == true ? r.DocNumber + ": " + r.Message
                         : r.FinishedAt == null ? "Sage send STOPPED for " + r.DocNumber + ": the server restarted before Sage answered. Open the order and click "
                                                  + (r.Job == Invoice ? "Create Sage Tax Invoice" : "Update Sage SO") + " again."
                         : "Sage send FAILED for " + r.DocNumber + ": " + r.Message,
                    url = salesOrder + "?docid=" + r.DocGUID
                })
            }, Safe);
        }

        // Escapes < > & ' so the JSON can sit inside a <script> block.
        private static readonly JsonSerializerSettings Safe = new JsonSerializerSettings { StringEscapeHandling = StringEscapeHandling.EscapeHtml };

        // Plain JS + inline styles: many screens load neither jQuery nor SweetAlert. Text goes in with
        // textContent, never as HTML (Sage's error text is shown as it came).
        private const string Script = @"(function () {
  // Registered again by each partial postback: one check loop per kind ('user' / 'watch') at a time.
  var url = __URL__, back = __RELOAD__, wait = __WAIT__, key = 'sageSendLoop_' + __KEY__;
  function show(t) {
    var box = document.getElementById('sageSendBox');
    if (!box) {
      box = document.createElement('div');
      box.id = 'sageSendBox';
      box.style.cssText = 'position:fixed;right:16px;bottom:16px;z-index:2147483647;display:flex;flex-direction:column;gap:8px;max-width:420px;font:14px Arial,sans-serif';
      document.body.appendChild(box);
    }
    var d = document.createElement('div');
    d.setAttribute('role', t.ok ? 'status' : 'alert');
    d.style.cssText = 'padding:12px 14px;border-radius:6px;color:#fff;box-shadow:0 2px 10px rgba(0,0,0,.35);background:' + (t.ok ? '#2e7d32' : '#c62828;font-weight:bold;border:3px solid #ffeb3b');
    var p = document.createElement('div');
    p.style.color = '#fff';   // main.css gives every div its own grey text
    p.textContent = (t.ok ? '✔ ' : '⚠ ') + t.text;
    d.appendChild(p);
    if (t.ok) {
      setTimeout(function () { d.parentNode && d.parentNode.removeChild(d); }, 5000);
    } else {
      var b = document.createElement('div');
      b.style.marginTop = '10px';
      [['Open order', function () { location.href = t.url; }], ['OK', function () { d.parentNode.removeChild(d); }]].forEach(function (x) {
        var k = document.createElement('button');
        k.type = 'button';
        k.textContent = x[0];
        k.onclick = x[1];
        k.style.cssText = 'margin-right:8px;padding:5px 14px;border:0;border-radius:4px;background:#fff;color:#c62828;font-weight:bold;cursor:pointer';
        b.appendChild(k);
      });
      d.appendChild(b);
    }
    box.appendChild(d);
  }
  function handle(s) {
    if (s.reload) { location.href = back; return; }
    (s.done || []).forEach(show);
    if (s.running) setTimeout(check, wait); else window[key] = false;
  }
  function check() {
    fetch(url, { credentials: 'same-origin', cache: 'no-store' })
      .then(function (r) { if (r.status === 401) return {}; if (!r.ok) throw r; return r.json(); })
      .then(handle)
      .catch(function () { setTimeout(check, wait); });
  }
  var first = __STATE__;
  if (first.running && window[key]) { (first.done || []).forEach(show); return; }   // a loop is already checking
  if (first.running) window[key] = true;
  handle(first);
})();";
    }
}

namespace SBMS
{
    /// <summary>Pop-up check for sends to Sage (Classes/SageSend.cs): only ever the session user's own sends.</summary>
    public class SageSendStatus : IHttpHandler, IReadOnlySessionState
    {
        public void ProcessRequest(HttpContext context)
        {
            // Per user: never cached by the browser or Cloudflare.
            context.Response.Cache.SetCacheability(HttpCacheability.NoCache);
            context.Response.Cache.SetNoStore();
            context.Response.ContentType = "application/json";
            var user = context.Session?["UserDetails"] as UserDetails;
            if (user == null) { context.Response.StatusCode = 401; return; }
            // The Sales Order screen has shown this result (SageSend.ShownOnPage). Own sends only.
            if (context.Request.HttpMethod == "POST" && int.TryParse(context.Request.QueryString["seen"], out int seen))
            {
                SageSend.MarkSeen(seen, user.UserGuiD);
                context.Response.StatusCode = 204;
                return;
            }
            long.TryParse(context.Request.QueryString["doc"], out long watch);
            context.Response.Write(SageSend.Poll(user, watch, out _));
        }

        public bool IsReusable => false;
    }
}
