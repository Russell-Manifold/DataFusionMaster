using SBMS.Classes;
using SBMS.Models;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.UI.WebControls;

namespace SBMS
{
    public partial class Helper : BasePage
    {
        private HelpService _helpService;
        private HelpService HelpSvc => _helpService ?? (_helpService = new HelpService());

        protected void Page_Load(object sender, EventArgs e)
        {
            if (CurrentUser == null)
            {
                Response.Redirect("~/Login.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            SessionValidator.ValidateUserSession(CurrentUser);

            if (!IsPostBack)
            {
                pnlAdmin.Visible = CurrentUser.isSuperUser;
                ViewState["From"] = Request.UrlReferrer?.AbsolutePath ?? "";  // postbacks only ever see Helper.aspx
                lbtnLogTicket.Visible = SupportTickets.Enabled;
                SupportTickets.RetryUnsentSoon();
                if (SupportTickets.Enabled) BindTickets();
            }
        }

        // ── Log a ticket ───────────────────────────────────────────────────

        protected void lbtnLogTicket_Click(object sender, EventArgs e)
        {
            pnlEmpty.Visible = pnlAnswer.Visible = pnlTicketDone.Visible = false;
            pnlTicket.Visible = true;
            if (txtTicketSubject.Text.Trim() == "")
            {
                string q = (txtQuestion.Text ?? "").Trim();
                txtTicketSubject.Text = q.Length > 140 ? q.Substring(0, 140) : q;
            }
            if (txtTicketEmail.Text.Trim() == "") txtTicketEmail.Text = CurrentUser.UserEmail ?? "";
        }

        protected void lbtnBackToHelp_Click(object sender, EventArgs e)
        {
            pnlTicket.Visible = pnlTicketDone.Visible = pnlAnswer.Visible = false;
            pnlEmpty.Visible = true;
        }

        protected async void lbtnSendTicket_Click(object sender, EventArgs e)
        {
            if (!SupportTickets.Enabled) return;   // switched off: never trust the hidden button
            string type = ddlTicketType.SelectedValue;
            string subject = (txtTicketSubject.Text ?? "").Trim();
            string body = (txtTicketBody.Text ?? "").Trim();
            string email = (txtTicketEmail.Text ?? "").Trim();

            if (!SupportTickets.Priority.ContainsKey(type) || subject.Length == 0 || subject.Length > 140
                || body.Length == 0 || body.Length > 20000 || !IsEmail(email))
            {
                AlertHelper.ShowSweetAlert(this, "Please fill in a subject (up to 140 characters), what happened, and a valid reply-to email.", "warning");
                return;
            }

            string ticketNo;
            try
            {
                ticketNo = await SupportTickets.SaveAndSendAsync(CurrentUser, type, subject, body, email,
                                                                 ViewState["From"] as string, Request.Url.Host);
            }
            catch (Exception ex)
            {
                // Only reached when the ticket couldn't even be saved here.
                try { new ApiUrlCall().LogErrorToFile($"CoID:{CurrentUser?.CoID} Helper lbtnSendTicket_Click – {ex}"); } catch { }
                AlertHelper.ShowSweetAlert(this, "Ticket not sent. Please try again, or email support@syncflo.co.za.", "error");
                return;
            }

            string enc = HttpUtility.HtmlEncode(email);
            pnlTicket.Visible = false;
            pnlTicketDone.Visible = true;
            lblTicketDone.Text = ticketNo != null
                ? "Ticket " + HttpUtility.HtmlEncode(ticketNo) + " logged. Replies will come to " + enc + "."
                : "Ticket saved. Support couldn't be reached just now, so it will be sent automatically. Replies will come to " + enc + ".";
            txtTicketSubject.Text = txtTicketBody.Text = "";
            BindTickets();
        }

        private void BindTickets()
        {
            try
            {
                var rows = SupportTickets.ForCompany(CurrentUser.CoID);
                rptTickets.DataSource = rows;
                rptTickets.DataBind();
                pnlTickets.Visible = rows.Count > 0;
            }
            catch (Exception ex)
            {
                pnlTickets.Visible = false;  // e.g. table not created yet: Help still works
                try { new ApiUrlCall().LogErrorToFile($"CoID:{CurrentUser?.CoID} Helper BindTickets – {ex}"); } catch { }
            }
        }

        protected string TicketStatus(object nestTicket, object createdAt) =>
            nestTicket is string no && no != "" ? no
            : (DateTime)createdAt < DateTime.Now.AddDays(-SupportTickets.GiveUpDays) ? "Not sent - please email support" : "Waiting to send";

        private static bool IsEmail(string email)
        {
            try { return email.Length <= 140 && new System.Net.Mail.MailAddress(email).Address == email; }
            catch { return false; }
        }

        protected async void lbtnAsk_Click(object sender, EventArgs e)
        {
            try
            {
                string question = (txtQuestion.Text ?? "").Trim();
                if (question.Length < 3)
                {
                    AlertHelper.ShowSweetAlert(this, "Please enter a question (at least 3 characters).", "warning");
                    return;
                }

                pnlEmpty.Visible = false;
                pnlAnswer.Visible = false;
                pnlTicket.Visible = pnlTicketDone.Visible = false;

                // ── Tier 1: Check cache ──────────────────────────────────────
                string currentModule = GetModuleFromReferrer();
                var cached = HelpSvc.Search(question, currentModule, CurrentUser.CoID, maxResults: 1);

                if (cached.Count > 0 && cached[0].UsageCount > 0)
                {
                    // Found a published match
                    var match = cached[0];
                    HelpSvc.IncrementUsage(match.Id);
                    DisplayAnswer(question, match.Answer, "cached &bull; matched: " + match.Question);
                    return;
                }

                // ── Tier 2: Check unpublished (exact match) ─────────────────
                var allResults = HelpSvc.Search(question, currentModule, CurrentUser.CoID, maxResults: 3);
                if (allResults.Count > 0)
                {
                    var best = allResults[0];
                    HelpSvc.IncrementUsage(best.Id);
                    DisplayAnswer(question, best.Answer, "library &bull; matched: " + best.Question);
                    return;
                }

                // ── Tier 3: Call Claude ─────────────────────────────────────
                pnlAnswer.Visible = true;
                lblAnswerQuestion.Text = question;
                litAnswer.Text = "<div class='help-answer-loading'>&#128640; Thinking&hellip;</div>";
                lblSource.Text = "";

                var chatSvc = new ChatService();
                string aiAnswer = await chatSvc.AskAsync(question);

                // Save as unpublished for admin review
                try
                {
                    HelpSvc.Insert(new HelpArticle
                    {
                        Question    = question,
                        Answer      = aiAnswer,
                        Keywords    = GenerateKeywords(question),
                        Module      = currentModule,
                        PageUrl     = Request.UrlReferrer?.AbsolutePath ?? "",
                        UsageCount  = 1,
                        CreatedBy   = CurrentUser.UserName,
                        CreatedDate = DateTime.Now,
                        Published   = false,
                        CompanyID   = CurrentUser.CoID
                    });
                }
                catch { }

                DisplayAnswer(question, aiAnswer, "Claude AI &bull; awaiting review");
            }
            catch (Exception ex)
            {
                try { new ApiUrlCall().LogErrorToFile($"CoID:{CurrentUser?.CoID} Helper lbtnAsk_Click – {ex}"); } catch { }
                AlertHelper.ShowSweetAlert(this, "Sorry, something went wrong getting your answer. Please try again.", "error");
            }
        }

        protected void lbtnHome_Click(object sender, EventArgs e)
        {
            Response.Redirect("~/Dashboard.aspx", false);
            Context.ApplicationInstance.CompleteRequest();
        }

        protected void lbtnLogOut_Click(object sender, EventArgs e)
        {
            ApiUrlCall.LogOut(CurrentUser.UserGuiD);
            Response.Cookies["Login"].Expires = DateTime.Now.AddDays(-1);
            Session.Clear();
            Response.Redirect("~/Login.aspx", false);
            Context.ApplicationInstance.CompleteRequest();
        }

        // ── Admin ──────────────────────────────────────────────────────────

        protected void lbtnToggleAdmin_Click(object sender, EventArgs e)
        {
            pnlAdminContent.Visible = !pnlAdminContent.Visible;
            if (pnlAdminContent.Visible) LoadAdminPanels();
        }

        protected void rptUnpublished_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (!int.TryParse(e.CommandArgument?.ToString(), out int id)) return;

            switch (e.CommandName)
            {
                case "Publish":
                    var article = HelpSvc.GetById(id);
                    if (article != null)
                    {
                        article.Published = true;
                        HelpSvc.Update(article);
                    }
                    break;
                case "Delete":
                    HelpSvc.Delete(id);
                    break;
            }
            LoadAdminPanels();
        }

        protected void rptPublished_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (!int.TryParse(e.CommandArgument?.ToString(), out int id)) return;

            switch (e.CommandName)
            {
                case "Unpublish":
                    var article = HelpSvc.GetById(id);
                    if (article != null)
                    {
                        article.Published = false;
                        HelpSvc.Update(article);
                    }
                    break;
            }
            LoadAdminPanels();
        }

        private void LoadAdminPanels()
        {
            var unpub = HelpSvc.GetUnpublished();
            rptUnpublished.DataSource = unpub;
            rptUnpublished.DataBind();

            var pub = HelpSvc.GetAllPublished();
            rptPublished.DataSource = pub;
            rptPublished.DataBind();
        }

        // ── Helpers ──────────────────────────────────────────────────────────

        private void DisplayAnswer(string question, string answer, string source)
        {
            pnlAnswer.Visible    = true;
            lblAnswerQuestion.Text = question;
            litAnswer.Text       = FormatAnswer(answer);
            lblSource.Text        = "Source: " + source;
        }

        private string FormatAnswer(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return raw;

            // Basic markdown-like formatting: **bold**, bullet points, numbered lists
            raw = System.Web.HttpUtility.HtmlEncode(raw);
            raw = System.Text.RegularExpressions.Regex.Replace(raw, @"\*\*(.+?)\*\*", "<strong>$1</strong>");
            raw = raw.Replace("\n- ", "\n&bull; ");
            raw = raw.Replace("\r\n", "<br />").Replace("\n", "<br />");
            return raw;
        }

        private string GetModuleFromReferrer()
        {
            string path = (Request.UrlReferrer?.AbsolutePath ?? "").ToLower();
            if (path.Contains("receiving"))     return "Receiving";
            if (path.Contains("pickingslip"))   return "PickingSlips";
            if (path.Contains("stockcount"))    return "StockCounts";
            if (path.Contains("transfer"))      return "Transfers";
            if (path.Contains("bom"))           return "BOM";
            if (path.Contains("kit"))           return "Kits";
            if (path.Contains("production"))    return "Production";
            if (path.Contains("worksorder"))    return "WorksOrders";
            if (path.Contains("salesorder"))    return "SalesOrders";
            if (path.Contains("jobcard"))       return "JobCards";
            if (path.Contains("dashboard"))     return "Dashboard";
            return "";
        }

        private string GenerateKeywords(string question)
        {
            var words = question.ToLower()
                .Replace("?", "").Replace(".", "").Replace(",", "")
                .Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var meaningful = words.Where(w => w.Length > 3);
            return string.Join(", ", meaningful);
        }
    }
}
