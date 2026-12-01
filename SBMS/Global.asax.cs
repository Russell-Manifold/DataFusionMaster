using SBMS.Classes;
using SBMS.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Security;
using System.Web.SessionState;
using System.Web.UI;

namespace SBMS
{
    public class Global : System.Web.HttpApplication
    {

        protected void Application_Start(object sender, EventArgs e)
        {

        }

        protected void Session_Start(object sender, EventArgs e)
        {

        }

        protected void Application_BeginRequest(object sender, EventArgs e)
        {

        }

        protected void Application_AuthenticateRequest(object sender, EventArgs e)
        {

        }

        protected void Application_Error(object sender, EventArgs e)
        {
            Exception ex = Server.GetLastError();
            bool clientGone = false;

            // Log EVERY unhandled exception, not just 500s, and before any redirect.
            // This was commented out, so crashes left no trace at all - a receipt that
            // died mid-finalise (see AsyncTimeout note on Receiving.aspx) produced an
            // empty error log and there was nothing to diagnose from.
            try
            {
                if (ex != null)
                {
                    string url = HttpContext.Current?.Request?.RawUrl ?? "(no url)";
                    // Behind Cloudflare the connection IP is Cloudflare's; the real caller is in CF-Connecting-IP.
                    string ip = " ip:" + (HttpContext.Current?.Request?.Headers?["CF-Connecting-IP"] ?? HttpContext.Current?.Request?.UserHostAddress ?? "?");
                    string who = "";
                    try
                    {
                        var u = HttpContext.Current?.Session?["UserDetails"] as SBMS.Classes.UserDetails;
                        if (u != null) who = $" [CoID:{u.CoID} {u.UserEmail ?? u.LoginName}]";
                    }
                    catch { }
                    string detail = ValidationDetail(ex);
                    // Tampered postbacks (vulnerability scanners, stale pages) are rejected by
                    // ASP.NET event validation. One line each, no stack - a scan on 2026-10-19
                    // wrote 19,000 of these with full traces and made the log 70 MB.
                    var inner = ex.InnerException ?? ex;
                    if (inner is ArgumentException && inner.Message.StartsWith("Invalid postback or callback argument"))
                    {
                        new SBMS.Classes.ApiUrlCall().LogErrorToFile(
                            "REJECTED POSTBACK on " + url + who + ip);
                    }
                    else if (inner is System.Web.UI.ViewStateException)
                    {
                        // The browser stopped sending before the whole form arrived (user clicked
                        // away / clicked again mid-save - Biz Afrika, Receiving, 26-29 Oct 2026).
                        // Nothing was processed. One line; and no redirect - the client is gone.
                        clientGone = ex.Message.IndexOf("client disconnected", StringComparison.OrdinalIgnoreCase) >= 0;
                        new SBMS.Classes.ApiUrlCall().LogErrorToFile(
                            (clientGone ? "CLIENT DISCONNECTED mid-post on " : "INVALID VIEWSTATE on ") + url + who + ip);
                    }
                    else if (HttpContext.Current?.Items["ErrorLogged"] == null)   // async postback handler already wrote it
                    new SBMS.Classes.ApiUrlCall().LogErrorToFile(
                        "UNHANDLED on " + url + who + ip + detail + " - " + ex.ToString());
                }
            }
            catch { }   // logging must never mask the original error

            // The app owns the crash redirect from here. It used to be left to Web.config
            // customErrors, and the live server's copy pointed at an index.aspx that does not
            // exist - users landed on a 404 and nobody knew. Local runs keep the full error page.
            if (ex != null && !clientGone && HttpContext.Current != null && !HttpContext.Current.Request.IsLocal
                && string.IsNullOrEmpty(HttpContext.Current.Request.Headers["X-MicrosoftAjax"]))   // UpdatePanel postbacks report through ScriptManager
            {
                Server.ClearError();
                string rawUrl = HttpContext.Current.Request.RawUrl ?? "";
                if (HttpContext.Current.Session == null || HttpContext.Current.Session["UserDetails"] == null)
                {
                    HttpContext.Current.Response.Redirect("~/Login.aspx?returnUrl=" + HttpUtility.UrlEncode(rawUrl), false);
                }
                else
                {
                    // Page name only (letters, digits, dot, underscore) - shown back to the user on the dashboard,
                    // with the root error message (kept in Session, read once by the dashboard).
                    string page = System.Text.RegularExpressions.Regex.Match(
                        System.IO.Path.GetFileName(rawUrl.Split('?')[0]), @"^[A-Za-z0-9_.]+").Value;
                    try { HttpContext.Current.Session["LastErrorMessage"] = ex.GetBaseException().Message; } catch { }
                    HttpContext.Current.Response.Redirect("~/Dashboard.aspx?err=" + page, false);
                }
                HttpContext.Current.ApplicationInstance.CompleteRequest();
            }
        }

        // EF validation failures name the field and rule only here - the stack trace does not.
        private static string ValidationDetail(Exception ex)
        {
            string detail = "";
            var ev = (ex as System.Data.Entity.Validation.DbEntityValidationException)
                  ?? (ex.InnerException as System.Data.Entity.Validation.DbEntityValidationException);
            if (ev != null)
                foreach (var en in ev.EntityValidationErrors)
                    foreach (var ve in en.ValidationErrors)
                        detail += $" [{en.Entry.Entity.GetType().Name}.{ve.PropertyName}: {ve.ErrorMessage}]";
            return detail;
        }

        protected void Session_End(object sender, EventArgs e)
        {
            try
            {
                if (Session["UserID"] != null && Guid.TryParse(Session["UserID"].ToString(), out Guid userId))
                {
                    using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
                    {
                        var user = _db.UsersMasters.SingleOrDefault(u => u.UserGUID == userId);
                        if (user != null)
                        {
                            user.IsLoggedIn = false;
                            _db.SaveChanges();
                        }
                    }
                }
            }
            catch
            {
                // Optional: log the error
            }
        }

        protected void Application_End(object sender, EventArgs e)
        {

        }

        protected void Application_PreRequestHandlerExecute(object sender, EventArgs e)
        {
            var ctx = HttpContext.Current;

            if (ctx?.Handler is Page page)
            {
                // An exception inside an UpdatePanel (async) postback is caught by ScriptManager, so
                // Application_Error never sees it - Biz Afrika's Receiving crash on 2026-11-06 left
                // only the customErrors 404 that followed. Log it here; normal postbacks are unchanged.
                if (!string.IsNullOrEmpty(ctx.Request.Headers["X-MicrosoftAjax"]))
                {
                    page.Error += (s, a) =>
                    {
                        try
                        {
                            Exception pex = ctx.Server.GetLastError();
                            if (pex == null) return;
                            // Dropped connection / stale or tampered post: Application_Error writes its one line.
                            var pin = pex.InnerException ?? pex;
                            if (pin is System.Web.UI.ViewStateException
                                || (pin is ArgumentException && pin.Message.StartsWith("Invalid postback or callback argument"))) return;
                            ctx.Items["ErrorLogged"] = true;   // Application_Error must not write the same stack again
                            string who = "";
                            try { if (ctx.Session?["UserDetails"] is UserDetails u) who = $" [CoID:{u.CoID} {u.UserEmail ?? u.LoginName}]"; } catch { }
                            string ip = " ip:" + (ctx.Request.Headers["CF-Connecting-IP"] ?? ctx.Request.UserHostAddress ?? "?");
                            new SBMS.Classes.ApiUrlCall().LogErrorToFile("UNHANDLED in async postback on " + ctx.Request.RawUrl + who + ip + ValidationDetail(pex) + " - " + pex.ToString());
                        }
                        catch { }
                    };
                }

                string path = ctx.Request.Url.AbsolutePath.ToLower();

                // Skip check for login or public pages
                if (!path.EndsWith("login.aspx") && !path.EndsWith("datafusiononboard.aspx")&& !path.EndsWith("datafusiononboardfinish.aspx")) // Add other public pages here
                {
                    // Ensure session exists and UserDetails is set
                    if (ctx.Session == null || ctx.Session["UserDetails"] == null)
                    {
                        string returnUrl = HttpUtility.UrlEncode(ctx.Request.RawUrl);
                        ctx.Response.Redirect("~/Login.aspx?returnUrl=" + returnUrl, false);
                        ctx.ApplicationInstance.CompleteRequest();
                    }
                    // Subscription ran out while logged in: end the session. Login refuses an expired
                    // company, so this is the only way an expired company can still have a session.
                    else if (ctx.Session["UserDetails"] is UserDetails ud && ud.ExpiryDate <= DateTime.Now)
                    {
                        ctx.Session.Clear();
                        ctx.Response.Redirect("~/Login.aspx?expired=1", false);
                        ctx.ApplicationInstance.CompleteRequest();
                    }
                }
            }
        }
    }
}