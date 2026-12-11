using DocumentFormat.OpenXml.Math;
using DocumentFormat.OpenXml.Spreadsheet;
using SBMS.Classes;
using SBMS.Models;
using System;
using System.IO;
using System.Linq;

namespace SBMS
{
    public partial class Dashboard : BasePage
    {
       UserDetails userDets;
        Guid userGuid;

        // Every Sage area Data Fusion reads or saves (key = the API name in the URL), for the "Sage access needed" alert.
        // Company/GET is left out: it runs at login, so a user who got this far already has it.
        static readonly System.Collections.Generic.Dictionary<string, string> SageAreaNames = new System.Collections.Generic.Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Account"] = "Accounts", ["TaxType"] = "Tax Types", ["Customer"] = "Customers", ["CustomerReturn"] = "Customer Returns",
            ["CustomerAdjustment"] = "Customer Adjustments", ["Item"] = "Items", ["ItemBundle"] = "Item Bundles", ["ItemAdjustment"] = "Item Adjustments",
            ["SalesOrder"] = "Sales Orders", ["TaxInvoice"] = "Tax Invoices", ["DocumentHeaderNote"] = "Document Notes",
            ["PurchaseOrder"] = "Purchase Orders", ["PurchaseOrderAttachment"] = "Purchase Order Attachments",
            ["SupplierInvoice"] = "Supplier Invoices", ["SupplierAdjustment"] = "Supplier Adjustments", ["JournalEntry"] = "Journal Entries"
        };
        protected void Page_Load(object sender, EventArgs e)
        {
            userDets = Session["UserDetails"] as UserDetails;
            SessionValidator.ValidateUserSession(userDets);
            if (userDets == null)
            {
                Response.Redirect("~/Login.aspx", false); Context.ApplicationInstance.CompleteRequest();
                return;
            }
            SupportTickets.RetryUnsentSoon();  // Help-screen tickets Nest didn't take yet; background, max every 5 min
            lblUserName.Text = $":.. { userDets.UserName} ..:";
            string expUrl = Request.QueryString["exp"];
            if (expUrl != null) if (expUrl.ToString() == "true") AlertHelper.ShowSweetAlert(this, "Your subscription has expired, please contact support.", "error", "Subscription Expired");
            // Sent here by Global.asax after a crash on another page (err = that page's name, letters/digits/dot only).
            string errPage = Request.QueryString["err"];
            if (!string.IsNullOrEmpty(errPage))
            {
                errPage = System.Text.RegularExpressions.Regex.Match(errPage, @"^[A-Za-z0-9_.]+").Value;
                string errMsg = Session["LastErrorMessage"] as string ?? "";
                Session.Remove("LastErrorMessage");
                // One line, no quotes/backslashes (it goes into a script string), at most 300 characters.
                errMsg = new string(errMsg.Select(c => c == '"' || c == '\\' || char.IsControl(c) ? ' ' : c).ToArray()).Trim();
                if (errMsg.Length > 300) errMsg = errMsg.Substring(0, 300) + "...";
                AlertHelper.ShowSweetAlert(this,
                    $"Something went wrong on {errPage}: {errMsg}",
                    "warning", "Page Error");
            }

            if (!IsPostBack)
            {
                string imgname = userDets.CoID + ".png";
                string imgPath = $"~/images/CoImages/{imgname}";
                if (File.Exists(Server.MapPath(imgPath)))
                {
                    imgCoImg.ImageUrl = ResolveUrl(imgPath);
                }
                else
                {
                    imgCoImg.ImageUrl = ResolveUrl("~/images/CoImages/0000.png");
                }

                using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
                {
                    try
                    {
                        lblCoName.Text = _db.CompanyMasters.FirstOrDefault(x => x.SBCACoID == userDets.CoID).CompanyName.ToString();
                    }
                    catch
                    {
                        lblCoName.Text = "Company Name or User Not Found";
                    }
                }
                showhidebuttons();
                // Sage refused one or more areas with 403: the fix is in Sage. List the refused areas, then the ones
                // not called yet, so the customer fixes their Sage user rights in one go instead of one at a time.
                if (ApiUrlCall.SageAccess.TryGetValue(userDets.CoID, out var access) && access.Values.Contains(false))
                {
                    string refused = string.Join(", ", access.Where(a => !a.Value).Select(a => SageAreaNames.TryGetValue(a.Key, out string n) ? n : a.Key));
                    string notYet = string.Join(", ", SageAreaNames.Where(a => !access.ContainsKey(a.Key)).Select(a => a.Value));
                    AlertHelper.ShowSweetAlert(this,
                        "Sage is not allowing your Sage login to use: " + refused + " (Sage says: This user is not authorised to use this method). " +
                        "Please ask the administrator of your Sage company to give your Sage user view and save access to these" +
                        (notYet.Length > 0 ? ", and also to: " + notYet + " (Data Fusion has not used these yet)" : "") +
                        ". Data Fusion picks the change up automatically within about 30 minutes.",
                        "warning", "Sage access needed");
                }
                if (userDets.ExpiryDate < DateTime.Now)
                {
                    AlertHelper.ShowSweetAlert(this, "Your subscription has expired, unable to continue. Please contact support for renewal", "error", "Login Error");
                    return;
                }
                // ExpiryDate = paid-up date + GraceDays. Warn from 7 days before the paid-up date (when
                // NestERP emails the next invoice; 60 showed monthly payers the warning all month) through the grace days.
                DateTime paidUntil = userDets.ExpiryDate.AddDays(-UserDetails.GraceDays);
                if (paidUntil <= DateTime.Now.AddDays(7))
                 {

                    lblWarn.Text = paidUntil <= DateTime.Now
                        ? $"Payment for your subscription has not been received. Access stops on {userDets.ExpiryDate:dd MMM yyyy}. If you have already paid, please contact support."
                        : $"Your subscription expires in {(paidUntil - DateTime.Now).Days} days. Please contact support to renew";
                    lblWarn.Style.Add("display", "inline-block");
                    return;
                }
            }
        }

        private void showhidebuttons()
        {
            chkMobile.Visible = userDets.MobileModule;
            if (userDets.UATMode == false) lbluat.Style.Add("display", "none");
            // Item sync rebuilt 2026-11-08 (every company re-pulls its full item list once) - notice runs 7 days.
            divSyncNotice.Visible = DateTime.Today <= new DateTime(2026, 11, 15);
            if (userDets.CanReceive != true) ibtmWorksOrders.Style.Add("display", "none");
            if (userDets.CanViewPickSlips != true) ibtnPickSlips.Style.Add("display", "none");
            if (userDets.CanTrackPickSlips != true) ibtnPickTrack.Style.Add("display", "none");
            if (userDets.CanStockControl != true) ibtnStckCtl.Style.Add("display", "none");
            if (userDets.UsePickSlipTracking != true)
            {
                ibtnPickTrack.Style.Add("display", "none");
                DDProgBoard.Style.Add("display", "none");
            }

            if (userDets.UseModule2 == true)
            {
                ibtnmrp2.Style.Add("display", "none");
                if (userDets.CanSalesForecast != true) ibtnFCasts.Style.Add("display", "none");
                if (userDets.CanSeeFGDemands != true) ibtnmrp.Style.Add("display", "none");
                if (userDets.CanTrackJobCards != true) ibtnJobCards.Style.Add("display", "none");
            }
            else
            {
                DDProgBoard.Items.Remove("Job Cards");
                PnlForecast.Style.Add("display", "none");
             }
            if (userDets.UseModule3 == true)
            {
                if (userDets.CanViewWorksOrders != true) ibtmWorksOrders.Style.Add("display", "none");
                if (userDets.CanFillWorksOrders != true) ibtmWOrdMgment.Style.Add("display", "none");
                if (userDets.CanViewRMD != true) ibtnRMD.Style.Add("display", "none");
                DDProgBoard.Items.Remove("Production");
            }
            else
            {
                DDProgBoard.Items.Remove("Production");
                PnlProduction.Style.Add("display", "none");
            }

            // Finished goods and raw materials demands are one page now (Item Demands), opened from
            // Stock Control. The old buttons are hidden, not removed.
            ibtnmrp.Visible = ibtnmrp2.Visible = ibtnRMD.Visible = false;

            // Slim manufacturing: Works Orders only - everything else lives in Sage.
            if (userDets.SageStockOnly)
            {
                headmod1.Visible = false;
                imgbRec.Visible = ibtnPickSlips.Visible = ibtnPickTrack.Visible = ibtnStckCtl.Visible = ibtnmrp2.Visible = false;
                PnlForecast.Visible = false;
                ibtnRMD.Visible = false;
                DDProgBoard.Visible = false;
            }
        }

        protected void lbtnLogOut_Click(object sender, EventArgs e)
        {
            ApiUrlCall.LogOut(userGuid);
            Session.Clear();
            Response.Cookies["Login"].Expires = DateTime.Now.AddDays(-1);
            Response.Redirect("~/Login.aspx", false); Context.ApplicationInstance.CompleteRequest();
        }

        protected void lbtnHelper_Click(object sender, EventArgs e)
        {
            Response.Redirect("~/Helper.aspx", false);
            Context.ApplicationInstance.CompleteRequest();
        }

        protected void DDProgBoard_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (DDProgBoard.SelectedIndex == 1)
            {
                Response.Redirect("~/PickingSlipTrackStatic.aspx", true);
            }
            else
                if (DDProgBoard.SelectedIndex == 2)
                {
                    Response.Redirect("~/JobTrackingStatic.aspx", true);
                }
             else
                if (DDProgBoard.SelectedIndex == 3)
                {
                    Response.Redirect("~/ProductionTrackingStatic.aspx", true);
                }
        }

        protected async void LinkButton1_Click(object sender, EventArgs e)
        {
            UserDetails userDets = Session["UserDetails"] as UserDetails;
            //string requestUrl = $"https://resellers.accounting.sageone.co.za/api/2.0.0/PurchaseOrderAttachment/Download/544dd577-d6dd-406b-ac18-38befa54468e?apikey=934D4C3F-FF4D-4311-9380-F21ACB54DCBB&CompanyID=15240";
            string requestUrl = $"https://resellers.accounting.sageone.co.za/api/2.0.0/PurchaseOrderAttachment/Download/e8147ffa-da5b-4652-9e32-8bb3222de0da?apikey=934D4C3F-FF4D-4311-9380-F21ACB54DCBB&CompanyID=15240";
            // JObject parsedJSON = ApiUrlCall.ApiCall(requestUrl, userDets);
            //string requestUrl = "https://example.com/api/download-pdf";
            ApiUrlCall Api = new ApiUrlCall();
            byte[] pdfContent = await Api.DownloadPdfAsync(requestUrl, userDets);

            if (pdfContent != null)
            {
                // Serve the PDF to the user
                Response.ContentType = "application/pdf";
                Response.AddHeader("content-disposition", "attachment;filename=document.pdf");
                Response.BinaryWrite(pdfContent);
                Response.End();
            }
            else
            {
                // Handle error, e.g., display a message to the user
                Response.Write("Failed to download the PDF.");
            }

        }

        protected void imgbRec_Click(object sender, EventArgs e)
        {
            if (userDets != null)
            {
                if (userDets.ExpiryDate <= DateTime.Now)
                {
                    AlertHelper.ShowSweetAlert(this, "Your subscription has expired, unable to continue. Please contact support for renewal", "error", "Login Error");
                    return;
                }
                Response.Redirect("~/OSPurchaseOrders.aspx?user=" + userDets.UserGuiD, false);
            }
            else
            {
                Response.Redirect("~/Dashboard.aspx", true);
            }
        }

        protected void ibtnPickSlips_Click(object sender, EventArgs e)
        {
            if (userDets != null)
            {
                if (userDets.ExpiryDate <= DateTime.Now)
                {
                    AlertHelper.ShowSweetAlert(this, "Your subscription has expired, unable to continue. Please contact support for renewal", "error", "Login Error");
                    return;
                }
                Response.Redirect("~/OSSalesOrders.aspx?user=" + userDets.UserGuiD, false);
            }
            else
            {
                Response.Redirect("~/Dashboard.aspx", true);
            }
        }
        protected void ibtnPickTrack_Click(object sender, EventArgs e)
        {
            if (userDets != null)
            {
                if (userDets.ExpiryDate <= DateTime.Now)
                {
                    AlertHelper.ShowSweetAlert(this, "Your subscription has expired, unable to continue. Please contact support for renewal", "error", "Login Error");
                    return;
                }
                Response.Redirect("~/PickingSlipTracking.aspx?user=" + userDets.UserGuiD, false);
            }
            else
            {
                Response.Redirect("~/Dashboard.aspx", true);
            }
        }

        protected void ibtnStckCtl_Click(object sender, EventArgs e)
        {
            if (userDets != null)
            {
                if (userDets.ExpiryDate <= DateTime.Now)
                {
                    AlertHelper.ShowSweetAlert(this, "Your subscription has expired, unable to continue. Please contact support for renewal", "error", "Login Error");
                    return;
                }
                Response.Redirect("~/StockControl.aspx?user=" + userDets.UserGuiD, false);
            }
            else
            {
                Response.Redirect("~/Dashboard.aspx", true);
            }
        }

        protected void ibtnmrp2_Click(object sender, EventArgs e)
        {
            if (userDets != null)
            {
                if (userDets.ExpiryDate <= DateTime.Now)
                {
                    AlertHelper.ShowSweetAlert(this, "Your subscription has expired, unable to continue. Please contact support for renewal", "error", "Login Error");
                    return;
                }
                Response.Redirect("~/FGDemands.aspx?user=" + userDets.UserGuiD, false);
            }
            else
            {
                Response.Redirect("~/Dashboard.aspx", true);
            }
        }

        protected void ibtnFCasts_Click(object sender, EventArgs e)
        {
            if (userDets != null)
            {
                if (userDets.ExpiryDate <= DateTime.Now)
                {
                    AlertHelper.ShowSweetAlert(this, "Your subscription has expired, unable to continue. Please contact support for renewal", "error", "Login Error");
                    return;
                }
                Response.Redirect("~/ForeCastHeaders.aspx?user=" + userDets.UserGuiD, false);
            }
            else
            {
                Response.Redirect("~/Dashboard.aspx", true);
            }
        }

        protected void ibtnJobCards_Click(object sender, EventArgs e)
        {
            if (userDets != null)
            {
                if (userDets.ExpiryDate <= DateTime.Now)
                {
                    AlertHelper.ShowSweetAlert(this, "Your subscription has expired, unable to continue. Please contact support for renewal", "error", "Login Error");
                    return;
                }
                Response.Redirect("~/JobCards.aspx?user=" + userDets.UserGuiD, false);
            }
            else
            {
                Response.Redirect("~/Dashboard.aspx", true);
            }
        }

        protected void ibtmWorksOrders_Click(object sender, EventArgs e)
        {
            if (userDets != null)
            {
                if (userDets.ExpiryDate <= DateTime.Now)
                {
                    AlertHelper.ShowSweetAlert(this, "Your subscription has expired, unable to continue. Please contact support for renewal", "error", "Login Error");
                    return;
                }
                Response.Redirect("~/WorksOrdersHeaders.aspx?user=" + userDets.UserGuiD, false);
            }
            else
            {
                Response.Redirect("~/Dashboard.aspx", true);
            }
        }

        protected void ibtmWOrdMgment_Click(object sender, EventArgs e)
        {
            if (userDets != null)
            {
                if (userDets.ExpiryDate <= DateTime.Now)
                {
                    AlertHelper.ShowSweetAlert(this, "Your subscription has expired, unable to continue. Please contact support for renewal", "error", "Login Error");
                    return;
                }
                Response.Redirect("~/WorksOrdersManfHeaders.aspx?user=" + userDets.UserGuiD, false);
            }
            else
            {
                Response.Redirect("~/Dashboard.aspx", true);
            }
        }

        protected void ibtnRMD_Click(object sender, EventArgs e)
        {
            if (userDets != null)
            {
                if (userDets.ExpiryDate <= DateTime.Now)
                {
                    AlertHelper.ShowSweetAlert(this, "Your subscription has expired, unable to continue. Please contact support for renewal", "error", "Login Error");
                    return;
                }
                Response.Redirect("~/ProductionRMD.aspx?user=" + userDets.UserGuiD, false);
            }
            else
            {
                Response.Redirect("~/Dashboard.aspx", true);
            }
        }

        protected void CheckBox1_CheckedChanged(object sender, EventArgs e)
        {

        }

        protected void chkMobile_CheckedChanged(object sender, EventArgs e)
        {
            if (userDets != null)
            {
                if (userDets.ExpiryDate <= DateTime.Now)
                {
                    AlertHelper.ShowSweetAlert(this, "Your subscription has expired, unable to continue. Please contact support for renewal", "error", "Login Error");
                    return;
                }
                Response.Redirect("~/SBMSMobile/DashboardM.aspx?user=" + userDets.UserGuiD, false);
            }
            else
            {
                Response.Redirect("~/Dashboard.aspx", true);
            }
        }
    }
}
