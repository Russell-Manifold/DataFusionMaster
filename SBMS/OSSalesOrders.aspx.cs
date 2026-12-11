using Newtonsoft.Json.Linq;
using SBMS.Classes;
using SBMS.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Linq.Dynamic.Core;
using System.Web.Services.Description;
using System.Web.Hosting;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace SBMS
{
    public partial class OSSalesOrders : BasePage
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (CurrentUser == null)
            {
                Response.Redirect("~/Login.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }
            SessionValidator.ValidateUserSession(CurrentUser);

            if (CurrentUser.ExpiryDate <= DateTime.Now)
            {
                Response.Redirect("~/Dashboard.aspx?exp=true", false);
                return;
            }

            if (CurrentUser.UsePickSlipTracking != true) ibtnPickTrack.Style.Add("display", "none");
            string imgname = CurrentUser.CoID + ".png";
            string imgPath = $"~/images/CoImages/{imgname}";
            if (File.Exists(Server.MapPath(imgPath)))
            {
                imgCoImg.ImageUrl = ResolveUrl(imgPath);
            }
            else
            {
                imgCoImg.ImageUrl = ResolveUrl("~/images/CoImages/0000.png");
            }

            lblUsername.Text = $":.. {CurrentUser.UserName} ..:";

            if (!IsPostBack)
            {
                showhidebuttons();
                lblDir.Text = "ASC";

                // Use RegisterAsyncTask instead of await in async void
                RegisterAsyncTask(new PageAsyncTask(async () =>
                {
                    ApiUrlCall api = new ApiUrlCall();
                    JObject SOResult = await api.LoadSalesOrders(CurrentUser);
                    // Daily check of every open order against Sage runs in the background (one Sage
                    // call per order, paced) so this page never waits on it; results show next visit.
                    UserDetails forReconcile = CurrentUser;
                    HostingEnvironment.QueueBackgroundWorkItem(ct => new ApiUrlCall().ReconcileOpenSalesOrders(forReconcile, ct));
                    if (SOResult != null && SOResult["error"] != null)
                    {
                        // Sage's answer, shown to the user; not logged (slow calls / 429s are, by SageTimingHandler).
                        AlertHelper.ShowSweetAlert(this, SOResult["error"].ToString(), "error");
                    }
                    BindData();
                    LoadDD();
                }));
            }
        }
        public List<GetListOfDocHeadersByType_Result> GetSortedDocHeaders(string sortExpression, string sortDirection)
        {
            UserDetails userDetails = CurrentUser;
            using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
            {
                string findstr = txtfind.Text.ToString().ToLower();
                var query = _db.GetListOfDocHeadersByType(userDetails.CoID, 5).AsQueryable();
                
                if (txtfind.Text.ToString().Trim().Length > 1)
                {
                    query = query.Where(x => x.DocumentNumber.ToLower().Contains(findstr) || x.CustSupName.ToLower().Contains(findstr) || x.Reference.ToLower().Contains(findstr));
                } 
                if (!chkCompl.Checked) 
                {
                    query = query.Where(x => x.Complete == false);
                }
                if (chkActive.Checked) 
                {
                    query = query.Where(x => x.Active == true);
                }
                // Orders Sage no longer has: hidden from the normal list, shown only under "Missing in Sage".
                var missingIds = new HashSet<long>(_db.DocHeaders
                    .Where(x => x.CompanyID == userDetails.CoID && x.DocType == 5 && x.MissingInSage != null)
                    .Select(x => x.DocID));
                query = chkMissing.Checked ? query.Where(x => missingIds.Contains(x.DocID))
                                           : query.Where(x => !missingIds.Contains(x.DocID));
                if (DDSOStatus.SelectedIndex > 0)
                {
                    query = query.Where(x => x.Status == DDSOStatus.Text);
                }
                if (DDStatus.SelectedIndex > 0)
                {
                    query = query.Where(x => x.LinkedJCStatus == DDStatus.Text || x.LinkedPSStatus == DDStatus.Text);
                }
                if (DDueDate.SelectedIndex > 0)
                {
                    query = query.Where(x => x.DueDelDate < Convert.ToDateTime(DDueDate.SelectedValue.ToString()));
                }
                if (dlDelivery.SelectedIndex > 0)
                {
                    query = query.Where(x => x.DeliveryBy == dlDelivery.SelectedItem.ToString());
                }
                // Apply sorting using dynamic LINQ
                if (!string.IsNullOrEmpty(sortExpression))
                {
                    var sortQuery = $"{sortExpression} {(sortDirection == "ASC" ? "ascending" : "descending")}";
                    query = query.OrderBy(sortQuery);
                }
                return query.ToList();
            }
        }

        private void showhidebuttons()
        {
            if (CurrentUser.CanReceive != true) ibtmWorksOrders.Style.Add("display", "none");
            if (CurrentUser.CanViewPickSlips != true) ibtnPickSlips.Style.Add("display", "none");
            if (CurrentUser.CanTrackPickSlips != true) ibtnPickTrack.Style.Add("display", "none");
            if (CurrentUser.CanStockControl != true) ibtnStckCtl.Style.Add("display", "none");
            if (CurrentUser.UseModule2 == true)
            {
                if (CurrentUser.CanSalesForecast != true) ibtnFCasts.Style.Add("display", "none");
                if (CurrentUser.CanSeeFGDemands != true) ibtnmrp.Style.Add("display", "none");
                if (CurrentUser.CanTrackJobCards != true) ibtnJobTrack.Style.Add("display", "none");
            }
            else
            {
                ibtnFCasts.Style.Add("display", "none");
                ibtnmrp.Style.Add("display", "none");
                ibtnJobTrack.Style.Add("display", "none");
            }
            if (CurrentUser.UseModule3 == true)
            {
                if (CurrentUser.CanViewWorksOrders != true) ibtmWorksOrders.Style.Add("display", "none");
                if (CurrentUser.CanFillWorksOrders != true) ibtmWOrdMgment.Style.Add("display", "none");
                if (CurrentUser.CanViewRMD != true) ibtnRMD.Style.Add("display", "none");
            }
            else
            {
                ibtmWorksOrders.Style.Add("display", "none");
                ibtmWOrdMgment.Style.Add("display", "none");
                ibtnRMD.Style.Add("display", "none");
            }
        }
        private void BindData()

        {
            string sortExpression = ViewState["SortExpression"] as string ?? "DueDelDate"; // Replace "DefaultColumn" with your default column
            string sortDirection = ViewState["SortDirection"] as string ?? "ASC";

            var sortedData = GetSortedDocHeaders(sortExpression, sortDirection);   
            foreach (var dl in sortedData)
            {
                if (dl.LinkedJCStatus != null) dl.LinkedStatus = dl.LinkedJCStatus;
                if (dl.LinkedPSStatus != null) dl.LinkedStatus = dl.LinkedPSStatus;
            }
            sageSends = SageSend.ListMarks(CurrentUser.CoID);
            GridPOs.DataSource = sortedData;
            GridPOs.DataBind();
            lblpoqty.Text = " (" + GridPOs.Rows.Count + ")";
        }

        protected void myDataGrid_Sorting(object sender, GridViewSortEventArgs e)
        {
            string sortExpression = e.SortExpression;

            // ONE click must change the order.
            //
            // ViewState["SortDirection"] is empty until a header is clicked, so the old test
            // (null == "ASC") was false on the first click and set "ASC" - the same order the
            // grid already loaded in. Nothing moved, and it took a second click to see anything.
            // Default to the direction BindData actually used, so the first click flips it.
            //
            // Clicking a DIFFERENT column starts that column ascending rather than inheriting
            // the previous column's direction, which is what every other grid does.
            string prevExpression = ViewState["SortExpression"] as string ?? "DueDelDate";
            string prevDirection  = ViewState["SortDirection"] as string ?? "ASC";
            string sortDirection  = sortExpression == prevExpression
                                  ? (prevDirection == "ASC" ? "DESC" : "ASC")
                                  : "ASC";

            ViewState["SortExpression"] = sortExpression;
            ViewState["SortDirection"] = sortDirection;

            BindData();
        }
        //protected void GridPOs_SelectedIndexChanged(object sender, EventArgs e)
        //{
        //    long id = Convert.ToInt64(GridPOs.SelectedRow.Cells[0].Text.ToString());
        //    bool updt = false;
        //    CheckBox ckb = (CheckBox)(GridPOs.SelectedRow.FindControl("chkstarted"));
        //    if (ckb.Checked) updt = true;
        //    Response.Redirect("~/Receiving.aspx?docid=" + id.ToString() + "&updt=" + updt);
        //}

        // Orders whose latest send to Sage is still running or did not go through (Classes/SageSend.cs).
        private Dictionary<long, SageSend.Row> sageSends = new Dictionary<long, SageSend.Row>();

        protected void GridPOs_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            UserDetails userDetails = CurrentUser;
            e.Row.Cells[0].Visible = false;
          
            if (e.Row.RowType == DataControlRowType.Header || e.Row.RowType == DataControlRowType.DataRow)
            {
                if (userDetails.UseModule2 == false)
                {
                    e.Row.Cells[6].Visible = false;
                }  
                else if (userDetails.CanViewJobCards == false)
                {
                    e.Row.Cells[6].Visible = false;
                }
               
                if (e.Row.Cells[12].Text == "Invoiced")
                {
                    e.Row.Cells[12].BackColor = System.Drawing.Color.Red;
                    e.Row.Cells[12].ForeColor = System.Drawing.Color.White;
                }
                if (e.Row.Cells[7].Text == "Complete")
                {
                    e.Row.Cells[7].BackColor = System.Drawing.Color.Orange;
                    e.Row.Cells[7].ForeColor = System.Drawing.Color.White;
                }
                if (e.Row.RowType == DataControlRowType.DataRow
                    && sageSends.TryGetValue(Convert.ToInt64(DataBinder.Eval(e.Row.DataItem, "DocID")), out SageSend.Row send))
                {
                    bool sending = send.IsRunning();
                    e.Row.Cells[12].Text = sending ? "Sending to Sage" : "Sage send failed";
                    e.Row.Cells[12].BackColor = sending ? System.Drawing.ColorTranslator.FromHtml("#1565c0") : System.Drawing.ColorTranslator.FromHtml("#c62828");
                    e.Row.Cells[12].ForeColor = System.Drawing.Color.White;
                    e.Row.Cells[12].Font.Bold = true;
                    e.Row.Cells[12].ToolTip = sending ? "" : (send.Message ?? "The server restarted before Sage answered.");
                }
                if (chkMissing.Checked && e.Row.RowType == DataControlRowType.DataRow)
                {
                    e.Row.BackColor = System.Drawing.Color.MistyRose;
                    e.Row.ToolTip = "Not found in Sage. Open the order and delete it here if it was removed in Sage.";
                }
            }
        }

        protected void lbtnfind_Click(object sender, EventArgs e)
        {
            BindData();
        }

        protected void chkCompl_CheckedChanged(object sender, EventArgs e)
        {
            BindData();
        }

        protected void GridPOs_Sorting(object sender, GridViewSortEventArgs e)
        {
            string sortExpression = e.SortExpression;

            // ONE click must change the order.
            //
            // ViewState["SortDirection"] is empty until a header is clicked, so the old test
            // (null == "ASC") was false on the first click and set "ASC" - the same order the
            // grid already loaded in. Nothing moved, and it took a second click to see anything.
            // Default to the direction BindData actually used, so the first click flips it.
            //
            // Clicking a DIFFERENT column starts that column ascending rather than inheriting
            // the previous column's direction, which is what every other grid does.
            string prevExpression = ViewState["SortExpression"] as string ?? "DueDelDate";
            string prevDirection  = ViewState["SortDirection"] as string ?? "ASC";
            string sortDirection  = sortExpression == prevExpression
                                  ? (prevDirection == "ASC" ? "DESC" : "ASC")
                                  : "ASC";

            ViewState["SortExpression"] = sortExpression;
            ViewState["SortDirection"] = sortDirection;

            BindData();
        }

        protected void GridPOs_RowCommand(object sender, GridViewCommandEventArgs e)
        {
          if (e.CommandName == "lbtnSO")
            {
                try
                {
                    string id = e.CommandArgument.ToString();
                    Response.Redirect("~/SalesOrder.aspx?docid=" + id.ToString(), true);
                }
                catch { }
            }
            else
           if (e.CommandName == "lbtnPS")
            {
                try
                {
                    string ComArg = e.CommandArgument.ToString();
                    if (ComArg.Split('|')[1].ToString().Length > 1)
                    {
                        string id = ComArg.Split('|')[0].ToString();
                        Response.Redirect("~/PickingSlip.aspx?docid=" + id.ToString(), true);
                    }
                }
                catch { }
            }
            else
                if (e.CommandName == "lbtnJC")
            {
                try
                {
                    string ComArg = e.CommandArgument.ToString();
                    if (ComArg.Split('|')[1].ToString().Length > 1)
                    {
                        string id = ComArg.Split('|')[0].ToString();
                        Response.Redirect("~/JobCard.aspx?docid=" + id.ToString(), true);
                    }
                }
                catch { }
            }
        }

        protected void lbtnHome_Click(object sender, EventArgs e)
        {
            if (CurrentUser != null)
            {
                Response.Redirect("~/Dashboard.aspx?user=" + CurrentUser.UserGuiD, false);
            }
            else
            {
                Response.Redirect("~/Dashboard.aspx", true);
            }
        }

        protected void lbtnLogOut_Click(object sender, EventArgs e)
        {
            ApiUrlCall.LogOut(CurrentUser.UserGuiD); Response.Cookies["Login"].Expires = DateTime.Now.AddDays(-1);
            Session.Clear();
            Response.Redirect("~/Login.aspx", false); Context.ApplicationInstance.CompleteRequest();
        }

        protected void lbtnRefresh_Click(object sender, EventArgs e)
        {
            //string DS = ApiUrlCall.LoadSalesOrders(CurrentUser);
            BindData();
        }

        protected void LoadDD()
        {
            using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
            {
                var statuses = _db.DocHeaders
                                    .Where(d => d.DocType == 5 && d.CompanyID == CurrentUser.CoID)
                                    .OrderBy(d => d.Status)
                                    .Select(d => d.Status)
                                    .Distinct()
                                    .ToList();
                DDSOStatus.DataSource = statuses;
                DDSOStatus.DataBind();
                DDSOStatus.Items.Insert(0, "-Select-");

                var result = _db.DocHeaders
                    .Where(dh => dh.CompanyID == CurrentUser.CoID)  
                    .Select(dh => new
                    {
                        // LinkedStatus directly uses the null-coalescing operator to choose between JCStatus and PSStatus
                        LinkedStatus = (_db.JobCardsMasters
                                        .Where(jcm => jcm.JCID == dh.LinkedJCID && jcm.CustomerID == dh.CompanyID)
                                        .Select(jcm => jcm.JCStatus)
                                        .FirstOrDefault())
                                    ?? (_db.PickingSlipMasters
                                        .Where(psm => psm.PSID == dh.LinkedPSID && psm.CustomerID == dh.CompanyID)
                                        .Select(psm => psm.PSStatus)
                                        .FirstOrDefault())
                                    ?? ""  // Default to an empty string if both are null
                    })
                    .Distinct()
                    .ToList();

                DDStatus.DataSource = result;
                DDStatus.DataTextField = "LinkedStatus";
                DDStatus.DataBind();
                DDStatus.Items.Insert(0, "-Select-");

                var dueDelDates = _db.DocHeaders
                 .Where(d => d.DocType == 5
                          && d.CompanyID == CurrentUser.CoID
                          && d.DueDelDate.HasValue
                          && d.Active == true)
                 .Select(d => d.DueDelDate.Value)
                 .Distinct()
                 .OrderBy(d => d)
                 .ToList();

                DDueDate.DataSource = dueDelDates.Select(d => new
                {
                    Text = d.ToShortDateString(),
                    Value = d.ToString("yyyy-MM-dd")
                });

                DDueDate.DataTextField = "Text";
                DDueDate.DataValueField = "Value";
                DDueDate.DataBind();
                DDueDate.Items.Insert(0, "-Select-");

                var dldeliv = _db.DocHeaders
                .Where(d => d.DocType == 5
                         && d.CompanyID == CurrentUser.CoID
                         && d.DueDelDate.HasValue
                         && d.Active == true
                         && d.DeliveryBy != "" && d.DeliveryBy.Length > 2)
                .Select(d => d.DeliveryBy)
                .Distinct()
                .OrderBy(d => d)
                .ToList();

                dlDelivery.DataSource = dldeliv.Select(d => new
                {
                    Text = d.ToString(),
                    Value = d.ToString()
                });
                dlDelivery.DataTextField = "Text";
                dlDelivery.DataValueField = "Value";
                dlDelivery.DataBind();
                dlDelivery.Items.Insert(0, "-Select-");
            }
        }

        protected void DDSOStatus_SelectedIndexChanged(object sender, EventArgs e)
        {
            BindData();
        }

        protected void imgbRec_Click(object sender, EventArgs e)
        {
            if (CurrentUser != null)
            {
                Response.Redirect("~/OSPurchaseOrders.aspx?user=" + CurrentUser.UserGuiD, false);
            }
            else
            {
                Response.Redirect("~/Dashboard.aspx", true);
            }
        }

        protected void ibtnPickSlips_Click(object sender, EventArgs e)
        {
            if (CurrentUser != null)
            {
                Response.Redirect("~/OSSalesOrders.aspx?user=" + CurrentUser.UserGuiD, false);
            }
            else
            {
                Response.Redirect("~/Dashboard.aspx", true);
            }
        }

        protected void imgbTrf_Click(object sender, EventArgs e)
        {
            if (CurrentUser != null)
            {
                Response.Redirect("~/Transfer.aspx?user=" + CurrentUser.UserGuiD, false);
            }
            else
            {
                Response.Redirect("~/Dashboard.aspx", true);
            }
        }

        protected void ibtnPickTrack_Click(object sender, EventArgs e)
        {
            if (CurrentUser != null)
            {
                Response.Redirect("~/PickingSlipTracking.aspx?user=" + CurrentUser.UserGuiD, false);
            }
            else
            {
                Response.Redirect("~/Dashboard.aspx", true);
            }
        }

        protected void ibtnStckCtl_Click(object sender, EventArgs e)
        {
            if (CurrentUser != null)
            {
                Response.Redirect("~/StockControl.aspx?user=" + CurrentUser.UserGuiD, false);
            }
            else
            {
                Response.Redirect("~/Dashboard.aspx", true);
            }
        }

        protected void ibtnFCasts_Click(object sender, EventArgs e)
        {
            if (CurrentUser != null)
            {
                Response.Redirect("~/ForeCastHeaders.aspx?user=" + CurrentUser.UserGuiD, false);
            }
            else
            {
                Response.Redirect("~/Dashboard.aspx", true);
            }
        }

        protected void ibtnmrp_Click(object sender, EventArgs e)
        {
            if (CurrentUser != null)
            {
                Response.Redirect("~/FGDemands.aspx?user=" + CurrentUser.UserGuiD, false);
            }
            else
            {
                Response.Redirect("~/Dashboard.aspx", true);
            }
        }

        protected void ibtnJobTrack_Click(object sender, EventArgs e)
        {
            if (CurrentUser != null)
            {
                Response.Redirect("~/JobCards.aspx?user=" + CurrentUser.UserGuiD, false);
            }
            else
            {
                Response.Redirect("~/Dashboard.aspx", true);
            }
        }

        protected void ibtmWorksOrders_Click(object sender, EventArgs e)
        {
            if (CurrentUser != null)
            {
                Response.Redirect("~/WorksOrdersHeaders.aspx?user=" + CurrentUser.UserGuiD, false);
            }
            else
            {
                Response.Redirect("~/Dashboard.aspx", true);
            }
        }

        protected void ibtmWOrdMgment_Click(object sender, EventArgs e)
        {
            if (CurrentUser != null)
            {
                Response.Redirect("~/WorksOrdersManfHeaders.aspx?user=" + CurrentUser.UserGuiD, false);
            }
            else
            {
                Response.Redirect("~/Dashboard.aspx", true);
            }
        }

        protected void ibtnRMD_Click(object sender, EventArgs e)
        {
            if (CurrentUser != null)
            {
                Response.Redirect("~/ProductionRMD.aspx?user=" + CurrentUser.UserGuiD, false);
            }
            else
            {
                Response.Redirect("~/Dashboard.aspx", true);
            }
        }

        protected void imgdash_Click(object sender, EventArgs e)
        {
            Response.Redirect("~/Dashboard.aspx?user=" + CurrentUser.UserGuiD, false);
        }

        protected void lbtnSO_Click(object sender, EventArgs e)
        {
             LinkButton lbtnPO = (LinkButton)sender;
            GridViewRow row = (GridViewRow)lbtnPO.NamingContainer;

            string id = lbtnPO.CommandArgument;
            Response.Redirect("~/SalesOrder.aspx?docid=" + id.ToString(), true);
        }

        protected void lbtnDashSales_Click(object sender, EventArgs e)
        {
            Response.Redirect("~/DashboardSales.aspx?user=" + CurrentUser.UserGuiD, false);
        }

        protected void lbtnDownload_Click(object sender, EventArgs e)
        {
            if (GridPOs.Rows.Count > 0)
            {
                string sortExpression = ViewState["SortExpression"] as string ?? "DueDelDate"; // Replace "DefaultColumn" with your default column
                string sortDirection = ViewState["SortDirection"] as string ?? "ASC";

                var sortedData = GetSortedDocHeaders(sortExpression, sortDirection);
                foreach (var dl in sortedData)
                {
                    if (dl.LinkedJCStatus != null) dl.LinkedStatus = dl.LinkedJCStatus;
                    if (dl.LinkedPSStatus != null) dl.LinkedStatus = dl.LinkedPSStatus;
                }
                DataTable DtD = DataTableHelper.ConvertToDataTable(sortedData);

                if (DtD != null && DtD.Rows.Count > 0)
                {
                    string fileName = $"Sales_Orders__{DateTime.Now:yyyyMMdd_HHmmss}";
                    string wsName = "ItemsData";
                    DtD.Columns.Remove("DocGUID");
                    DtD.Columns.Remove("DocID");
                    DtD.Columns.Remove("LinkedJCID");
                    DtD.Columns.Remove("LinkedPSID");
                    DtD.Columns.Remove("SupplierInvNum");
                    ExcelHelper.ExportToExcel(DtD, fileName, wsName);
                }
                else
                {
                    string message = "No data available to export.";
                    AlertHelper.ShowSweetAlert(this, message, "error");
                }
            }
        }

    }
}