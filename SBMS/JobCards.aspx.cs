using SBMS.Classes;
using SBMS.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.UI.WebControls;

namespace SBMS
{
    /// <summary>
    /// Job Cards list (same as Fuse Essentials): every job card with its sales order, customer and
    /// current process. Opened from the Job Cards tile on the dashboard.
    /// </summary>
    public partial class JobCards : BasePage
    {
        public sealed class JobCardRow
        {
            public int JCID { get; set; }
            public string JCNumber { get; set; }
            public string Customer { get; set; }
            public string SONumber { get; set; }
            public string Reference { get; set; }
            public string Process { get; set; }
            public DateTime? Created { get; set; }
            public DateTime? Due { get; set; }
            public bool Started { get; set; }
            public bool Complete { get; set; }
            public bool Active { get; set; }
            public Guid? SOGuid { get; set; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (CurrentUser == null)
            {
                Response.Redirect("~/Login.aspx", false); Context.ApplicationInstance.CompleteRequest();
                return;
            }
            // Job cards are Module 2, the same as the Job Card Tracking tile.
            if (!CurrentUser.UseModule2 || !CurrentUser.CanTrackJobCards)
            {
                Response.Redirect("~/Dashboard.aspx?user=" + CurrentUser.UserGuiD, false); Context.ApplicationInstance.CompleteRequest();
                return;
            }

            string imgPath = $"~/images/CoImages/{CurrentUser.CoID}.png";
            imgCoImg.ImageUrl = ResolveUrl(File.Exists(Server.MapPath(imgPath)) ? imgPath : "~/images/CoImages/0000.png");

            if (!IsPostBack)
            {
                LoadDueDates();
                BindCards();
            }
        }

        // Due dates of the sales orders that have job cards, for the "Due Date <=" filter.
        private void LoadDueDates()
        {
            long coId = CurrentUser.CoID;
            List<DateTime> dates;
            using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
            {
                dates = _db.DocHeaders
                    .Where(d => d.CompanyID == coId && d.DocType == 5 && d.LinkedJCID != null && d.DueDelDate.HasValue)
                    .Select(d => d.DueDelDate.Value)
                    .Distinct()
                    .OrderBy(d => d)
                    .ToList();
            }
            DDueDate.DataSource = dates.Select(d => new { Text = d.ToShortDateString(), Value = d.ToString("yyyy-MM-dd") });
            DDueDate.DataTextField = "Text";
            DDueDate.DataValueField = "Value";
            DDueDate.DataBind();
            DDueDate.Items.Insert(0, "-Select-");
        }

        protected void Filter_Changed(object sender, EventArgs e)
        {
            BindCards();
        }

        protected void GridCards_Sorting(object sender, GridViewSortEventArgs e)
        {
            bool sameColumn = (ViewState["SortExpr"] as string) == e.SortExpression;
            ViewState["SortDir"] = sameColumn && (ViewState["SortDir"] as string) == "ASC" ? "DESC" : "ASC";
            ViewState["SortExpr"] = e.SortExpression;
            BindCards();
        }

        private void BindCards()
        {
            long coId = CurrentUser.CoID;
            List<JobCardRow> rows;

            using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
            {
                var cards = _db.JobCardsMasters
                    .Where(x => x.CustomerID == coId)
                    .Select(x => new { x.JCID, x.JCNumber, x.JCStatus, x.JCCreatedDate, x.JCStart, x.JCComplete, x.JCActive, x.JCExtReference })
                    .ToList();

                // The customer, order number and due date live on the sales order that points at the job card.
                var orders = _db.DocHeaders
                    .Where(d => d.CompanyID == coId && d.DocType == 5 && d.LinkedJCID != null)
                    .Select(d => new { d.LinkedJCID, d.DocumentNumber, d.CustSupName, d.Reference, d.DueDelDate, d.DocGUID })
                    .ToList();
                var orderByCard = orders.GroupBy(o => o.LinkedJCID.Value).ToDictionary(g => g.Key, g => g.First());

                rows = cards.Select(c =>
                {
                    var order = orderByCard.TryGetValue(c.JCID, out var o) ? o : null;
                    return new JobCardRow
                    {
                        JCID = c.JCID,
                        JCNumber = c.JCNumber,
                        Customer = order?.CustSupName,
                        SONumber = order?.DocumentNumber,
                        Reference = string.IsNullOrWhiteSpace(c.JCExtReference) ? order?.Reference : c.JCExtReference,
                        Process = c.JCStatus,
                        Created = c.JCCreatedDate,
                        Due = order?.DueDelDate,
                        Started = c.JCStart == true,
                        Complete = c.JCComplete == true,
                        Active = c.JCActive == true,
                        SOGuid = order?.DocGUID
                    };
                }).ToList();
            }

            switch (DDStatus.SelectedValue)
            {
                case "open": rows = rows.Where(r => r.Active && !r.Complete).ToList(); break;
                case "done": rows = rows.Where(r => r.Complete).ToList(); break;
            }

            if (DDueDate.SelectedIndex > 0)
            {
                DateTime dueBy = DateTime.ParseExact(DDueDate.SelectedValue, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
                rows = rows.Where(r => r.Due.HasValue && r.Due.Value.Date <= dueBy).ToList();
            }

            string find = txtFind.Text.Trim();
            if (find.Length > 0)
            {
                rows = rows.Where(r => new[] { r.JCNumber, r.Customer, r.SONumber, r.Reference }
                    .Any(v => v != null && v.IndexOf(find, StringComparison.OrdinalIgnoreCase) >= 0)).ToList();
            }

            string expr = ViewState["SortExpr"] as string;
            var prop = expr == null ? null : typeof(JobCardRow).GetProperty(expr);
            if (prop != null)
            {
                rows = (ViewState["SortDir"] as string) == "DESC"
                    ? rows.OrderByDescending(r => prop.GetValue(r)).ToList()
                    : rows.OrderBy(r => prop.GetValue(r)).ToList();
            }
            else
            {
                rows = rows.OrderBy(r => r.Due ?? DateTime.MaxValue).ThenBy(r => r.JCNumber).ToList();
            }

            lblQty.Text = "(" + rows.Count + ")";
            GridCards.DataSource = rows;
            GridCards.DataBind();
        }

        protected void lbtnLogOut_Click(object sender, EventArgs e)
        {
            ApiUrlCall.LogOut(CurrentUser.UserGuiD);
            Session.Clear();
            Response.Cookies["Login"].Expires = DateTime.Now.AddDays(-1);
            Response.Redirect("~/Login.aspx", false); Context.ApplicationInstance.CompleteRequest();
        }
    }
}
