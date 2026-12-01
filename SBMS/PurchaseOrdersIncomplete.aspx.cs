using ClosedXML.Excel;
using SBMS.Classes;
using SBMS.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.IO;
using System.Threading.Tasks;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace SBMS
{
    public partial class PurchaseOrdersIncomplete : BasePage
    {
        // Per-session, NOT static: a static DataTable is shared across every user in
        // the app domain, so two tenants saw/exported each other's PO data (last load
        // wins). Session-scoping keeps each user's grid data private.
        private DataTable MainDtbl
        {
            get { return Session["POIncompleteMainDtbl"] as DataTable; }
            set { Session["POIncompleteMainDtbl"] = value; }
        }
        private string filtstr = string.Empty;
        private string rowSort = string.Empty;
        public static byte[] key = { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24 };
        public static byte[] iv = { 8, 7, 6, 5, 4, 3, 2, 1 };

        protected async void Page_Load(object sender, EventArgs e)
        {
            if (CurrentUser == null)
            {
                Response.Redirect("~/Login.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }
            if (!IsPostBack)
            {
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
                if (ApiUrlCall.CheckForInternetConnection())
                {
                     filtstr = string.Empty;
                    rowSort = string.Empty;
                    lblDir.Text = "ASC";
                    showhidebuttons();
                    // Bring DocHeader / DocLines up to date from Sage (incremental since the last sync).
                    // Was LoadSuppPurchaseOrders, which copied every PO into DITransactionsTbl - being retired.
                    await new ApiUrlCall().LoadPurchaseOrders(CurrentUser);
                    CollectData();
                    loadgrid(MainDtbl);
                }
                else
                {
                    ShowMessage(sender, EventArgs.Empty, "No internet connection, Unable to continue");
                }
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

        // Open POs, one row per line, from DocHeader / DocLines (kept current by the PO sync).
        // Used to read DITransactionsTbl, which is being retired. Same columns, same order -
        // loadgrid and the Excel export address them by position.
        private void CollectData()
        {
            long co = CurrentUser.CoID;
            string[] open = { "Pending", "Overdue", "Confirmed" };

            DataTable t = new DataTable();
            t.Columns.Add("Number", typeof(string));
            t.Columns.Add("PO_Date", typeof(DateTime));
            t.Columns.Add("Customer_Name", typeof(string));
            t.Columns.Add("Reference", typeof(string));
            t.Columns.Add("Item", typeof(string));
            t.Columns.Add("Description", typeof(string));
            t.Columns.Add("PO_Qty", typeof(decimal));
            t.Columns.Add("Nett_Line_Value", typeof(decimal));
            t.Columns.Add("Due_Date", typeof(DateTime));
            t.Columns.Add("Unit_Price_Excl", typeof(decimal));
            t.Columns.Add("DocumentMessage", typeof(string));
            t.Columns.Add("LineMessage", typeof(string));
            t.Columns.Add("Status", typeof(string));

            using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
            {
                var rows = (from h in _db.DocHeaders
                            join l in _db.DocLines on h.DocID equals l.DocID
                            where h.CompanyID == co && h.DocType == 1
                               && l.CompanyID == co && l.RemovedFromPO != true
                               // Sage flips a PO to "Invoiced" on a PARTIAL supplier invoice, so a part-received
                               // line (some received here, some still to come) stays on the list.
                               && (open.Contains(h.Status)
                                   || (h.Status == "Invoiced" && h.Complete != true && l.QtyLeft > 0 && l.QtyLeft < l.Quantity))
                            orderby h.DocumentNumber, l.LineID
                            select new
                            {
                                h.DocumentNumber, h.DocDate, h.CustSupName, h.Reference, l.ItemCode, l.ItemDescription,
                                l.Quantity, l.Exclusive, h.DueDelDate, l.UnitPriceExclusive,
                                h.Message, l.Comments, h.Status
                            }).ToList();

                foreach (var r in rows)
                {
                    decimal nett = r.Exclusive ?? 0m;   // line excl; a document-level discount is not applied
                    t.Rows.Add(r.DocumentNumber, (object)r.DocDate ?? DBNull.Value, r.CustSupName, r.Reference, r.ItemCode,
                               r.ItemDescription, r.Quantity ?? 0m, nett, (object)r.DueDelDate ?? DBNull.Value,
                               r.UnitPriceExclusive ?? 0m, r.Message, r.Comments,
                               r.Status == "Invoiced" ? "Part Received" : r.Status);
                }
            }
            MainDtbl = t;
        }

        protected void lbtnHome_Click(object sender, EventArgs e)
        {
            Response.Redirect("~/Dashboard.aspx?userid=" + CurrentUser.UserGuiD + "", false);
        }

        private void loadgrid(DataTable DtblMain)
        {
            string numfilt = string.Empty, reffilt = string.Empty, itemstr = string.Empty, custfilt = string.Empty, countInvFilt = string.Empty, filledfilt = string.Empty, partfilt = string.Empty, statFilt = "";

            if (txtNumber.Text.ToString().Length > 0)
            {
                numfilt = "[Number] Like '%" + txtNumber.Text.Trim() + "%'";
                if (filtstr == string.Empty)
                {
                    filtstr = numfilt;
                }
                else
                {
                    filtstr = filtstr + " AND " + numfilt;
                }
            }

            if (txtReference.Text.ToString().Length > 0)
            {
                reffilt = "[Reference] Like '%" + txtReference.Text.Trim() + "%'";
                if (filtstr == string.Empty)
                {
                    filtstr = reffilt;
                }
                else
                {
                    filtstr = filtstr + " AND " + reffilt;
                }
            }

            if (txtItem.Text.ToString().Length > 0)
            {
                itemstr = "[Description] Like '%" + txtItem.Text.Trim() + "%' OR [Item] Like '%" + txtItem.Text.Trim() + "%'";
                if (filtstr == string.Empty)
                {
                    filtstr = itemstr;
                }
                else
                {
                    filtstr = filtstr + " AND " + itemstr;
                }
            }
            if (txtCustomer.Text.ToString().Length > 0)
            {
                custfilt = "[Customer_Name] Like '%" + txtCustomer.Text.Trim() + "%'";
                if (filtstr == string.Empty)
                {
                    filtstr = custfilt;
                }
                else
                {
                    filtstr = filtstr + " AND " + custfilt;
                }
            }

            if (DDStatus.SelectedIndex > 0)
            {
                statFilt = "[Status] = '" + DDStatus.Text.Trim() + "'";
                if (filtstr == string.Empty)
                {
                    filtstr = statFilt;
                }
                else
                {
                    filtstr = filtstr + " AND " + statFilt;
                }
            }

            if (MainDtbl != null)
            {
                if (MainDtbl.Rows.Count > 0)
                {
                    MainDtbl.DefaultView.Sort = rowSort;
                    MainDtbl.DefaultView.RowFilter = filtstr;
                }
                // iterate through MainDtbl to get totals
                double QtyTot = 0, OSValTot = 0;
                foreach (System.Data.DataRowView dr in MainDtbl.DefaultView)
                {
                    try
                    {
                        if (dr[6].ToString() != "")
                        {
                            if (Convert.ToDouble(dr[6].ToString(), CultureInfo.InvariantCulture) > 0)
                            {
                                QtyTot += Convert.ToDouble(dr[6].ToString(), CultureInfo.InvariantCulture);
                            }
                        }

                        if (dr[7].ToString() != "")
                        {
                            if (Convert.ToDouble(dr[7].ToString(), CultureInfo.InvariantCulture) > 0)
                            {
                                OSValTot += Convert.ToDouble(dr[7].ToString(), CultureInfo.InvariantCulture);
                            }
                        }
                    }
                    catch { }
                }

                GridViewGL.DataSource = MainDtbl.DefaultView;
                GridViewGL.DataBind();
                if (MainDtbl.DefaultView.Count > 0)
                {
                    GridViewGL.FooterRow.Cells[0].Text = "Total";
                    GridViewGL.FooterRow.Cells[8].Text = OSValTot.ToString("# ### ###.00");
                }
                lblReccount.Text = "(" + MainDtbl.DefaultView.Count + " Lines)";
            }
        }

        protected void DDCompany_SelectedIndexChanged(object sender, EventArgs e)
        {
            filtstr = string.Empty;
            CollectData();
             loadgrid(MainDtbl);
        }

        protected void GridViewGL_PageIndexChanging(object sender, System.Web.UI.WebControls.GridViewPageEventArgs e)
        {
            GridViewGL.PageIndex = e.NewPageIndex;
            loadgrid(MainDtbl);
        }

        protected void GridViewGL_Sorting(object sender, System.Web.UI.WebControls.GridViewSortEventArgs e)
        {
            if (lblDir.Text == "ASC")
            {
                lblDir.Text = "DESC";
            }
            else
            {
                lblDir.Text = "ASC";
            }
            rowSort = e.SortExpression + " " + lblDir.Text;
            loadgrid(MainDtbl);
        }

        protected void lbtnClear_Click(object sender, EventArgs e)
        {
            txtNumber.Text = string.Empty;
            txtReference.Text = string.Empty;
            txtCustomer.Text = string.Empty;
            txtItem.Text = string.Empty;
            filtstr = string.Empty;
            loadgrid(MainDtbl);
        }

        protected void ShowMessage(object sender, EventArgs e, string msg)
        {
            string message = "alert('" + msg + "')";
            ScriptManager.RegisterClientScriptBlock((sender as Control), this.GetType(), "alert", message, true);
        }

        protected void btnAppSubmit2_Click(object sender, EventArgs e)
        {
            XLWorkbook wb = new XLWorkbook();
            var worksheet = wb.Worksheets.Add(MainDtbl, "MergedData");

            // Set the format for columns 12 and 13
            int columnNumber1 = 8; // Change this to the actual column number
            int columnNumber2 = 10; // Change this to the actual column number

            var column1 = worksheet.Column(columnNumber1);
            var column2 = worksheet.Column(columnNumber2);

            // Set the data type and number format for the columns starting from row 2
            for (int rowNumber = 2; rowNumber <= worksheet.LastRowUsed().RowNumber(); rowNumber++)
            {
                var cell1 = worksheet.Cell(rowNumber, columnNumber1);
                var cell2 = worksheet.Cell(rowNumber, columnNumber2);

                cell1.Style.NumberFormat.Format = "0.00"; // Set the desired number format for column 12

                cell2.Style.NumberFormat.Format = "0.00"; // Set the desired number format for column 13
            }


            wb.SaveAs(Server.MapPath("~/workbooks/Incomplete_Purchase_Orders.xlsx"));
            string file = "Incomplete_Purchase_Orders.xlsx";
            string filepath = (Server.MapPath("~/workbooks/Incomplete_Purchase_Orders.xlsx"));
            Response.Clear();
            Response.ContentType = "application/vnd.ms-excel";
            Response.AppendHeader("Content-Disposition", "attachment; filename=" + file);
            Response.Cache.SetCacheability(HttpCacheability.NoCache);
            Response.TransmitFile(filepath);
            Response.Flush();
            Response.End();
        }

        protected void lbtnLogOut_Click(object sender, EventArgs e)
        {
            ApiUrlCall.LogOut(CurrentUser.UserGuiD); Response.Cookies["Login"].Expires = DateTime.Now.AddDays(-1);
            Session.Clear();
            Response.Redirect("~/Login.aspx", false); Context.ApplicationInstance.CompleteRequest();
        }

        protected void GridViewGL_RowDataBound(object sender, System.Web.UI.WebControls.GridViewRowEventArgs e)
        {

        }

        protected void txtNumber_TextChanged(object sender, EventArgs e)
        {
            filtstr = string.Empty;
            loadgrid(MainDtbl);
        }

        protected void GridViewGL_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            string dbpath = Server.MapPath("~/DataInsightsAPI/App_Data/" + Request.QueryString["userid"].ToString());
            if (e.CommandName == "Expand")
            {
                int rowIndex = Convert.ToInt32(e.CommandArgument);
                GridViewRow row = GridViewGL.Rows[rowIndex];
                GridView nestedGridView = row.FindControl("NestedGridView") as GridView;
                LinkButton lnkExpand = row.FindControl("lnkExpand") as LinkButton;
                LinkButton lnkCollapse = row.FindControl("lnkCollapse") as LinkButton;

                //DataSet DS = ApiUrlCall.GetSQLiteData("Select [Date], Number, Quantity FROM TransactionsTbl WHERE From_Document = '" + row.Cells[1].Text.ToString() + "' AND Item = '" + row.Cells[6].Text.ToString() + "'", dbpath);
                //nestedGridView.DataSource = DS;
                //nestedGridView.DataBind();
                //nestedGridView.Visible = true;

                // Hide the "Expand" button and show the "Collapse" button
                lnkExpand.Visible = false;
                lnkCollapse.Visible = true;
            }
            else if (e.CommandName == "Collapse")
            {
                int rowIndex = Convert.ToInt32(e.CommandArgument);
                GridViewRow row = GridViewGL.Rows[rowIndex];
                GridView nestedGridView = row.FindControl("NestedGridView") as GridView;
                LinkButton lnkExpand = row.FindControl("lnkExpand") as LinkButton;
                LinkButton lnkCollapse = row.FindControl("lnkCollapse") as LinkButton;

                nestedGridView.Visible = false;
                lnkExpand.Visible = true;
                lnkCollapse.Visible = false;
            }
        }

        protected void chkZero_CheckedChanged(object sender, EventArgs e)
        {
            CollectData();
            loadgrid(MainDtbl);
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
        protected void DDStatus_SelectedIndexChanged(object sender, EventArgs e)
        {
            loadgrid(MainDtbl);
        }

        protected void showhidebuttons(DataSet ds)
        {
            //if (Convert.ToBoolean(ds.Tables[0].Rows[0]["AccSales"]) != true) ImgBtnSales.Style.Add("display", "none");
            //if (Convert.ToBoolean(ds.Tables[0].Rows[0]["AccItems"]) != true) ImgBtnItem.Style.Add("display", "none");
            //if (Convert.ToBoolean(ds.Tables[0].Rows[0]["AccAnCodes"]) != true) ImgAnalysis.Style.Add("display", "none");
            //if (Convert.ToBoolean(ds.Tables[0].Rows[0]["AccPivot"]) != true) BtnAdvanced.Style.Add("display", "none");
            //if (Convert.ToBoolean(ds.Tables[0].Rows[0]["AccCustomers"]) != true) ImgBtnCust.Style.Add("display", "none");
            //if (Convert.ToBoolean(ds.Tables[0].Rows[0]["AccReps"]) != true) ImgBtnConvert.Style.Add("display", "none");
            //if (Convert.ToBoolean(ds.Tables[0].Rows[0]["AccSOs"]) != true) ImgBtnPendSO.Style.Add("display", "none");
            //if (Convert.ToBoolean(ds.Tables[0].Rows[0]["AccPOs"]) != true) imgPOs.Style.Add("display", "none");
            //if (Convert.ToBoolean(ds.Tables[0].Rows[0]["AccItemDems"]) != true) ImgInvDemands.Style.Add("display", "none");
            //if (Convert.ToBoolean(ds.Tables[0].Rows[0]["AccAI"]) != true) imgBtnAi.Style.Add("display", "none");
            //if (Convert.ToBoolean(ds.Tables[0].Rows[0]["AccMgmReps"]) != true) imgBtnMPack.Style.Add("display", "none");
            //if (Convert.ToBoolean(ds.Tables[0].Rows[0]["AccCustom"]) != true) imgBtnCustom.Style.Add("display", "none");
        }
    }
}