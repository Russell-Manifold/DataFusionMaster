using ClosedXML.Excel;
using SBMS.Classes;
using SBMS.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace SBMS
{
    public partial class SalesOrdersIncomplete : BasePage
    {

        public static DataTable MainDtbl;
        private string filtstr = string.Empty;
        private string rowSort = string.Empty;
        public static byte[] key = { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24 };
        public static byte[] iv = { 8, 7, 6, 5, 4, 3, 2, 1 };

        protected async void Page_Load(object sender, EventArgs e)
        {
            if (CurrentUser == null)
            {
                Response.Redirect("~/Login.aspx", false); Context.ApplicationInstance.CompleteRequest();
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
                    await LoadInvoices();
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

        // Open SO lines (Pending / Overdue) from DocHeader / DocLines, with what has been invoiced
        // against each line from dbo.SOInvoiceLines (invoice FromDocument = SO number, matched on the
        // line description as before). Used to read DITransactionsTbl, which is being retired.
        // Same columns, same order - loadgrid and the Excel export address them by position.
        private void CollectData()
        {
            long co = CurrentUser.CoID;
            string[] open = { "Pending", "Overdue" };

            DataTable t = new DataTable();
            t.Columns.Add("Number", typeof(string));
            t.Columns.Add("SO_Date", typeof(DateTime));
            t.Columns.Add("Customer_Name", typeof(string));
            t.Columns.Add("Reference", typeof(string));
            t.Columns.Add("Item", typeof(string));
            t.Columns.Add("Description", typeof(string));
            t.Columns.Add("SO_Qty", typeof(decimal));
            t.Columns.Add("Nett_Line_Value", typeof(decimal));
            t.Columns.Add("Due_Date", typeof(DateTime));
            t.Columns.Add("CountInv", typeof(int));
            t.Columns.Add("QtyInv", typeof(decimal));
            t.Columns.Add("Unit_Price_Excl", typeof(decimal));
            t.Columns.Add("QtyRemain", typeof(decimal));
            t.Columns.Add("ValueRemain", typeof(decimal));
            t.Columns.Add("DocumentMessage", typeof(string));
            t.Columns.Add("LineMessage", typeof(string));

            // Invoiced so far per open SO line: count of invoice lines and their total qty.
            var invoiced = new Dictionary<string, (int Count, decimal Qty)>(StringComparer.OrdinalIgnoreCase);
            using (SqlConnection con = new SqlConnection(Config.GetRawConnectionString()))
            using (SqlCommand cmd = new SqlCommand(
                "SELECT i.SONumber, i.Description, i.Quantity FROM SOInvoiceLines i " +
                "WHERE i.CoID = @co AND i.SONumber IN (SELECT h.DocumentNumber FROM DocHeader h " +
                "WHERE h.CompanyID = @co AND h.DocType = 5 AND h.Status IN ('Pending', 'Overdue'))", con))
            {
                cmd.Parameters.Add("@co", SqlDbType.BigInt).Value = co;
                con.Open();
                using (SqlDataReader rd = cmd.ExecuteReader())
                {
                    while (rd.Read())
                    {
                        string key = InvKey(rd.GetString(0), rd.IsDBNull(1) ? "" : rd.GetString(1));
                        invoiced.TryGetValue(key, out var v);
                        invoiced[key] = (v.Count + 1, v.Qty + (rd.IsDBNull(2) ? 0m : rd.GetDecimal(2)));
                    }
                }
            }

            using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
            {
                var rows = (from h in _db.DocHeaders
                            join l in _db.DocLines on h.DocID equals l.DocID
                            where h.CompanyID == co && h.DocType == 5 && open.Contains(h.Status) && l.CompanyID == co
                            orderby h.DocumentNumber, l.LineID
                            select new
                            {
                                h.DocumentNumber, h.DocDate, h.CustSupName, h.Reference, l.ItemCode, l.ItemDescription,
                                l.Quantity, l.Exclusive, h.DueDelDate, l.UnitPriceExclusive, h.Message, l.Comments
                            }).ToList();

                foreach (var r in rows)
                {
                    decimal soQty = r.Quantity ?? 0m;
                    decimal lineVal = r.Exclusive ?? 0m;   // line excl; a document-level discount is not applied
                    object countInv = 0, qtyInv = DBNull.Value;
                    decimal qtyRemain = soQty, valueRemain = lineVal;
                    if (invoiced.TryGetValue(InvKey(r.DocumentNumber, r.ItemDescription), out var inv))
                    {
                        countInv = inv.Count;
                        qtyInv = inv.Qty;
                        decimal unitPr = soQty != 0 ? Math.Round(lineVal / soQty, 2) : 0m;
                        qtyRemain = soQty - inv.Qty;
                        valueRemain = Math.Round(qtyRemain * unitPr, 2);
                    }
                    if (chkZero.Checked && qtyRemain <= 0) continue;

                    t.Rows.Add(r.DocumentNumber, (object)r.DocDate ?? DBNull.Value, r.CustSupName, r.Reference, r.ItemCode,
                               r.ItemDescription, soQty, lineVal, (object)r.DueDelDate ?? DBNull.Value, countInv, qtyInv,
                               r.UnitPriceExclusive ?? 0m, qtyRemain, valueRemain, r.Message, r.Comments);
                }
            }
            MainDtbl = t;
        }

        // Invoice line -> SO line match: SO number + line description, ignoring case and trailing
        // spaces (what the old SQL "Description = Description" comparison did).
        private static string InvKey(string soNumber, string description) =>
            (soNumber ?? "").Trim() + "|" + (description ?? "").TrimEnd();

        protected void lbtnHome_Click(object sender, EventArgs e)
        {
            Response.Redirect("~/Dashboard.aspx?userid=" + CurrentUser.UserGuiD+ "", false);
        }

        private void loadgrid(DataTable DtblMain)
        {
            string numfilt = string.Empty, reffilt = string.Empty, itemstr = string.Empty, custfilt = string.Empty, countInvFilt = string.Empty, filledfilt = string.Empty, partfilt = string.Empty;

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

            if (chkHideUnInv.Checked)
            {
                countInvFilt = "CountInv > 0";
                if (filtstr == string.Empty)
                {
                    filtstr = countInvFilt;
                }
                else
                {
                    filtstr = filtstr + " AND " + countInvFilt;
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
                double QtyTot = 0, OSValTot = 0, QtyInvd = 0;
                foreach (System.Data.DataRowView dr in MainDtbl.DefaultView)
                {
                    try
                    {
                        if (dr[12].ToString() != "")
                        {
                            if (Convert.ToDouble(dr[12].ToString(), CultureInfo.InvariantCulture) > 0)
                            {
                                QtyTot += Convert.ToDouble(dr[12].ToString(), CultureInfo.InvariantCulture);
                            }
                        }

                        if (dr[13].ToString() != "")
                        {
                            if (Convert.ToDouble(dr[13].ToString(), CultureInfo.InvariantCulture) > 0)
                            {
                                OSValTot += Convert.ToDouble(dr[13].ToString(), CultureInfo.InvariantCulture);
                            }
                        }

                        if (dr[10].ToString() != "")
                        {
                            if (Convert.ToDouble(dr[10].ToString(), CultureInfo.InvariantCulture) > 0)
                            {
                                QtyInvd += Convert.ToDouble(dr[10].ToString(), CultureInfo.InvariantCulture);
                            }
                        }
                    }
                    catch { }
                }

                GridViewGL.DataSource = MainDtbl.DefaultView;
                GridViewGL.DataBind();
                if (MainDtbl.DefaultView.Count > 0)
                {
                    GridViewGL.FooterRow.Cells[10].Text = "Total";
                    GridViewGL.FooterRow.Cells[11].Text = QtyInvd.ToString();
                    GridViewGL.FooterRow.Cells[12].Text = QtyTot.ToString();
                    GridViewGL.FooterRow.Cells[13].Text = OSValTot.ToString("# ### ###.00");
                }

                lblReccount.Text = "(" + MainDtbl.DefaultView.Count + " Lines)";
                GridViewGL.Columns[14].Visible = false;
                GridViewGL.Columns[15].Visible = false;
            }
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
            int columnNumber1 = 13; // Change this to the actual column number
            int columnNumber2 = 14; // Change this to the actual column number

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

            wb.SaveAs(Server.MapPath($"~/workbooks/{CurrentUser.CoID}_Incomplete_Sales_Orders.xlsx"));
            string file = "Incomplete_S_Os.xlsx";
            string filepath = (Server.MapPath($"~/workbooks/{CurrentUser.CoID}_Incomplete_Sales_Orders.xlsx"));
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
            if (e.CommandName == "Expand")
            {
                int rowIndex = Convert.ToInt32(e.CommandArgument);
                GridViewRow row = GridViewGL.Rows[rowIndex];
                GridView nestedGridView = row.FindControl("NestedGridView") as GridView;
                LinkButton lnkExpand = row.FindControl("lnkExpand") as LinkButton;
                LinkButton lnkCollapse = row.FindControl("lnkCollapse") as LinkButton;

                // Invoices raised against this SO line (dbo.SOInvoiceLines; was DITransactionsTbl).
                DataTable DS = new DataTable();
                using (SqlConnection con = new SqlConnection(Config.GetRawConnectionString()))
                using (SqlDataAdapter da = new SqlDataAdapter(
                    "SELECT InvDate AS [Date], InvNumber AS Number, Quantity FROM SOInvoiceLines " +
                    "WHERE CoID = @co AND SONumber = @so AND ItemCode = @item ORDER BY InvDate", con))
                {
                    da.SelectCommand.Parameters.Add("@co", SqlDbType.BigInt).Value = CurrentUser.CoID;
                    da.SelectCommand.Parameters.Add("@so", SqlDbType.NVarChar, 50).Value = HttpUtility.HtmlDecode(row.Cells[1].Text);
                    da.SelectCommand.Parameters.Add("@item", SqlDbType.NVarChar, 100).Value = HttpUtility.HtmlDecode(row.Cells[6].Text);
                    da.Fill(DS);
                }
                nestedGridView.DataSource = DS;
                nestedGridView.DataBind();
                nestedGridView.Visible = true;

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


        // One Sage refresh per company at a time. A second visitor while a refresh is running
        // skips the download and sees the report from what is already there - two refreshes
        // writing DITransactionsTbl together is what produced the deadlocks (errorlog 2026-09-29).
        private static readonly System.Collections.Concurrent.ConcurrentDictionary<long, byte> _refreshing =
            new System.Collections.Concurrent.ConcurrentDictionary<long, byte>();

        private async Task LoadInvoices()
        {
            long coId = CurrentUser.CoID;
            if (!_refreshing.TryAdd(coId, 1))
            {
                ShowMessage(this, EventArgs.Empty, "Sage data for your company is being refreshed by another user right now. Showing the current figures - refresh the page in a minute for the latest.");
                return;
            }
            try
            {
                await new ApiUrlCall().LoadSalesOrders(CurrentUser);   // SO headers + lines into DocHeader / DocLines
                await ApiUrlCall.LoadInvoices(CurrentUser);            // invoice lines from SOs into SOInvoiceLines
                // DILoadSalesOrders / LoadCustAdjustments / LoadSalesCreditNotes only fed DITransactionsTbl.
            }
            catch (Exception ex)
            {
                // Deadlock victim (1205) or SQL timeout (-2) while writing: show the report from
                // what is already there instead of the crash page.
                new ApiUrlCall().LogErrorToFile($"CoID:{coId} SalesOrdersIncomplete Sage refresh did not complete - {ex}");
                ShowMessage(this, EventArgs.Empty, "The Sage refresh did not complete (the database was busy). Showing the current figures - refresh the page in a minute for the latest.");
            }
            finally
            {
                _refreshing.TryRemove(coId, out _);
            }
        }

      private void UpdateTransTableItems(string CoID)
        {
            string dbpath = Server.MapPath("~/DataInsightsAPI/App_Data/" + Request.QueryString["userid"].ToString());
            string connectionString = "Data Source=" + dbpath + ";Version=3;";

            DataSet MyDS = new DataSet();
           // MyDS = ApiUrlCall.GetSQLiteData("Select ID, Description FROM TransactionsTbl WHERE (LENGTH(Item) < 1)  AND (LineTypeID = '" + "0" + "')  AND " +
                //"((TransactionsTbl.Type Like '" + "%Sales%" + "') OR " +
                //"(TransactionsTbl.Type Like '" + "%Tax%" + "') OR " +
                //"(TransactionsTbl.Type Like '" + "%Credit%" + "') OR " +
                //"(TransactionsTbl.Type Like '" + "%Quotation%" + "'))", dbpath);

            foreach (DataRow dr in MyDS.Tables[0].Rows)
            {
                try
                {
                    //DataSet ItemDS = ApiUrlCall.GetSQLiteData("Select Code FROM ItemTbl WHERE Description = '" + dr["Description"].ToString().Replace("'", "''") + "'", dbpath);
                   // if (ItemDS.Tables[0].Rows.Count > 0)
                 //  {
                       // ApiUrlCall.SetSQLiteData("UPDATE TransactionsTbl SET Item = '" + ItemDS.Tables[0].Rows[0]["Code"].ToString().Replace("'", "''") + "'" + "' WHERE ID = '" + dr["ID"] + "'", dbpath);
                  //  }
                }
                catch (Exception ex) { string str = ex.Message; }

            }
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