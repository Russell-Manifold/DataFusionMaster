using SBMS.Classes;
using SBMS.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Web.UI;
using System.Web.UI.WebControls;
using iTextSharp.text;
using iTextSharp.text.pdf;
using System.IO;
using System.Data.Entity;

namespace SBMS
{   
    public partial class JobCard : BasePage
    {
        long docid = 0;
        string docguid;
        long CoID;
        private List<ItemsMaster> _items;
        private List<GetLinkedStoredFromItem_Result> _itemST;
        private List<GetActiveLotNumbersLinkedToStores_Result> _ActiveLotNums;
        private List<AccountsMaster> _accounts;
        private List<BundlesHeader> _bundles;
        private bool _fullOrderJob;   // header line chosen at Create Job Card (company switch on)
        private bool _useBarcodes;    // Company Config "Use Barcodes"; off = BarCode (Scan) column hidden
        private string _shortChoice;  // full-order close-off, order lines not fully fitted: "BO" back order / "CX" cancel the rest
        private const string NoNewLinesMsg = "This job card covers the whole sales order, so lines cannot be added. Put extra work on a new Sales Order with its own job card.";
        protected void Page_Load(object sender, EventArgs e)
        {
            if (CurrentUser == null)
            {
                Response.Redirect("~/Login.aspx", false); Context.ApplicationInstance.CompleteRequest();
                return;
            }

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

            CoID = CurrentUser.CoID;
            docguid = Request.QueryString["docid"];
            ViewState["Bindgrid"] = "0";
            using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
            {
                _items = _db.ItemsMasters.Where(i => i.Active == true && i.CompanyID == CoID).OrderBy(x => x.Code).ToList();
                _itemST = _db.GetLinkedStoredFromItem(CoID).Where(X=>X.AllowPicking == true).OrderBy(x => x.StoreCode).ToList();
                _ActiveLotNums = _db.GetActiveLotNumbersLinkedToStores(CoID).OrderBy(x => x.LotNumber).ToList();
                _accounts = _db.AccountsMasters.Where(i => i.CompanyID == CoID && i.JCUse == true).OrderBy(x => x.AccountName).ToList();
                _bundles = _db.BundlesHeaders.Where(y => y.CompanyID == CoID && y.Active == true).OrderBy(y => y.BundCode).ToList();
            }
            if (!IsPostBack)
                {
                LoadDelivBy();
                LoadJCHeader();
                if (NeedsOrderRefresh())
                {
                    // Job card that matches the sales order: its lines are refreshed from the order in Sage first.
                    RegisterAsyncTask(new PageAsyncTask(async () =>
                    {
                        // A failed refresh must not stop the job card opening: log it and show the card as it is.
                        try { await RefreshFromOrder(); }
                        catch (Exception ex) { new ApiUrlCall().LogErrorToFile("CoID:" + CurrentUser.CoID + " Job card refresh from order failed (JCID " + lblJCid.Text + "): " + ex.Message); }
                        BindGrid();
                        LoadHistory();
                    }));
                }
                else
                {
                BindGrid();
                LoadHistory();
                }
                }
         }

        protected void LoadJCHeader()
        {
            using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
            {
                var thispo = _db.GetOneJobCardFromDocHeaderID(CoID, docguid).FirstOrDefault();
                if (thispo != null)
                {
                    docid = thispo.DocID;
                    lblDocID.Text = thispo.DocID.ToString();
                    txtCustName.Text = thispo.CustSupName.ToString();
                    lblJCid.Text = thispo.JCID.ToString();
                    lblDocNum.Text = (thispo.JCNumber ?? "").ToString();
                    txtRef.Text = (thispo.Reference ?? "").ToString();
                    txtPODate.Text = Convert.ToDateTime(thispo.DueDelDate).ToString("dd MMM yyyy");
                    txtPSNum.Text = thispo.DocumentNumber ?? "";
                    txtAddress1.Text = thispo.DelAddress1 ?? "";
                    txtAddress2.Text = thispo.DelAddress2 ?? "";
                    txtAddress3.Text = thispo.DelAddress3 ?? "";
                    if (thispo.DeliveryBy != null) { DDeliveryBy.Text = thispo.DeliveryBy.ToString(); }
                    txtWMsg.Text = thispo.JCWorkMessage ?? "";
                    txtDMsg.Text = thispo.JCDeliveryMessage ?? "";
                    txtPMsg.Text = thispo.JCPackMessage ?? "";
                    txtRep.Text = thispo.SalesRepName ?? "";
                    txtIssuedTo.Text = thispo.IssuedTo ?? "";
                    lblstatus.Text = thispo.JCStatus ?? "";
                    txtJobCardSummary.Text = thispo.JCSummary ?? "";
                    LoadPrintAllLines();
                    if (thispo.JCQtyOfItems != null) txtJCQuantity.Text = Convert.ToInt64(thispo.JCQtyOfItems).ToString();
                    if (thispo.JCStartDate != null)
                    {
                        try
                        {
                            // JCStartDate is already a DateTime; round-tripping it through ToString() and an
                            // invariant parse failed under en-ZA every time, so the issue date never showed.
                            DateTime dt = Convert.ToDateTime(thispo.JCStartDate);
                            txtIssueDate.Text = dt.ToString("dd MMM yyyy");
                        }
                        catch { }
                        
                    }
                    if (thispo.Complete == true)
                    {
                        LbtnJCSave.Attributes.Add("style", "display:none");
                        LbtnSaveEdits.Attributes.Add("style", "display:none");
                        lbtnDelJC.Attributes.Add("style", "display:none");
                    }
                }
            } 
        }
        protected void BindGrid ()
        {
            long jcid = Convert.ToInt64(lblJCid.Text);
            using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
            {
                var TempLines = _db.JobCardLines.Where(x => x.JCID == jcid).OrderBy(x=>x.LineID).AsQueryable();
                _fullOrderJob = JobCardHide.HeaderLineId(_db, CurrentUser.CoID, jcid) != null;
                // BarCode (Scan) column only when the company uses barcodes (Company Config).
                _useBarcodes = _db.CompanyMasters.Where(x => x.SBCACoID == CurrentUser.CoID).Select(x => x.UseBarcodes).FirstOrDefault();
                // Full-order job card: no blank add row - lines can't be added (extra work = new Sales Order).
                if (LbtnJCSave.Attributes["style"].Contains("display:none") || _fullOrderJob)
                {
                    // remove empty lines
                    var delLines = TempLines.Where(x => x.ItemDescription == null).ToList();
                    _db.JobCardLines.RemoveRange(delLines);
                    _db.SaveChanges();
                }
                else
                {
                    if (!TempLines.ToList().Any()) // If there are no lines
                    {
                        JobCardLine NewJCLine = new JobCardLine();
                        NewJCLine.JCID = jcid;
                        NewJCLine.LinePickDate = Convert.ToDateTime(txtPODate.Text);
                        NewJCLine.CompanyID = CurrentUser.CoID;
                        NewJCLine.IsLotTracked = false;
                        _db.JobCardLines.Add(NewJCLine);
                        _db.SaveChanges();
                    }
                    else
                    {
                        var lastLine = TempLines.ToList().Last();
                        if (lastLine != null && lastLine.ItemDescription != null) // Check if NewJCLine and JCID are not null
                        {
                            JobCardLine NewJCLine = new JobCardLine();
                            NewJCLine.JCID = jcid;
                            NewJCLine.LinePickDate = Convert.ToDateTime(txtPODate.Text);
                            NewJCLine.CompanyID = CurrentUser.CoID;
                            NewJCLine.IsLotTracked = false;
                            _db.JobCardLines.Add(NewJCLine);
                            _db.SaveChanges();
                        }
                    }
                }

               var DispLines = _db.JobCardLines.Where(x => x.JCID == jcid).OrderBy(x => x.LineID).ToList();
                foreach (var itm in DispLines)
                {
                    if (itm.Quantity != null)
                    {
                        itm.Quantity = Convert.ToDecimal(ApiUrlCall.NumberToDecimal(itm.Quantity.ToString(), CurrentUser.CompanyDecPlaces));
                    }
                }
                // The order's service line is the job itself: it lives in Job Card Summary / Qty of
                // Items and is never a grid line (never picked, never draws stock). Close-off marks it
                // complete with Use Qty = ordered qty. Only the header line (chosen at Create Job Card,
                // else the first Sage line) is treated this way.
                long? hdrSbca = JobCardHide.HeaderSbcaLineId(_db, CurrentUser.CoID, jcid, DispLines.Select(x => x.SBCALineID ?? 0));
                long? primaryId = DispLines.Where(x => hdrSbca != null && x.SBCALineID == hdrSbca).Select(x => (long?)x.LineID).FirstOrDefault();
                GridJCLines.DataSource = DispLines.Where(x => x.LineID != primaryId).OrderBy(x => x.LineID);
                GridJCLines.DataBind();

                if (txtJobCardSummary.Text.Length < 1)
                {
                    txtJobCardSummary.Text = DispLines[0].ItemDescription.ToString();
                    txtJCQuantity.Text = DispLines[0].Quantity.ToString();  
                }
            }
        }
   
        protected void GridJCLines_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            // Job cards take untracked items only, so the Lot # column is never needed. Hidden with
            // CSS rather than Visible=false so the row's DDlotNum control still exists for the code.
            for (int ci = 0; ci < GridJCLines.Columns.Count; ci++)
                if ((GridJCLines.Columns[ci].HeaderText == "Lot #" || (GridJCLines.Columns[ci].HeaderText == "BarCode (Scan)" && !_useBarcodes)) && ci < e.Row.Cells.Count)
                    e.Row.Cells[ci].Style["display"] = "none";
            CheckBox chkCompl = (CheckBox)e.Row.FindControl("chkCompl");
            DropDownList ddLotNum = (DropDownList)e.Row.FindControl("DDlotNum");
            DropDownList DDStore = (DropDownList)e.Row.FindControl("DDStore");
            TextBox txtBarC = (TextBox)e.Row.FindControl("txtBarcode");
            if (e.Row.RowType == DataControlRowType.DataRow)
            {
                var item = (JobCardLine)e.Row.DataItem;
                // Full-order job card: a line from the Sales Order can't be deleted here (it would stay
                // on the order with nothing used). Lines added on the job card keep Delete.
                if (_fullOrderJob && (item.SBCALineID ?? 0) != 0)
                    ((LinkButton)e.Row.FindControl("lbtnDeleteLine")).Visible = false;
                if (lblstatus.Text.ToLower().Contains("complete"))
                {
                    chkCompl.Enabled = false;
                }

                // Find the DropDownList in the current row
                var ddlItemType = (DropDownList)e.Row.FindControl("DDItemType");
                var ddlItemCode = (DropDownList)e.Row.FindControl("DDItemCode");
                if (item.isKitLine != null || item.isBundleLine != null)
                {
                    if ((bool)item.isKit || (bool)item.isBundle)
                    {
                        ddLotNum.Visible = false;
                        //DDStore.Visible = false; 
                        txtBarC.Visible = false;
                        chkCompl.Visible = false;
                    }
                }
                if (ddlItemType != null)
                {
                    // Set the selected value of the DropDownList to the value from the data item
                    
                    ddlItemType.SelectedValue = item.LineType.ToString();
                    if (ddlItemType.SelectedValue == "0" || ddlItemType.SelectedValue == "3")
                    {
                        // Full-order job card: a line from the Sage order keeps its item (close-off writes
                        // back qty, not item), so its list holds just that item: a long order no longer
                        // renders the whole item list on every row.
                        bool fromSage = _fullOrderJob && (item.SBCALineID ?? 0) != 0;
                        if (item.Physical == false)
                        {
                            item.LineType = 1;
                            ddlItemCode.DataSource = _items.Where(x => x.Physical == false && (!fromSage || x.ID == item.SelectionId)).ToList();
                            ddlItemType.SelectedValue = "1";
                            txtBarC.Visible = false;
                            ddLotNum.Visible = false;
                            DDStore.Visible = false;
                        }
                        else
                        {
                            ddlItemCode.DataSource = _items.Where(x => x.Physical == true && (!fromSage || x.ID == item.SelectionId)).ToList();
                        }
                        ddlItemCode.DataTextField = "Code";
                        ddlItemCode.DataValueField = "ID";
                        ddlItemCode.DataBind();
                        ddlItemCode.Items.Insert(0, new System.Web.UI.WebControls.ListItem("Select", "0"));
                        ddlItemCode.SelectedValue = item.SelectionId.ToString();        
                        if (fromSage)
                        {
                            ddlItemType.Enabled = false;
                            ddlItemCode.Enabled = false;
                            txtBarC.ReadOnly = true;   // a scan would switch the item
                            ((TextBox)e.Row.FindControl("txtQty")).Enabled = false;   // the ordered qty comes from Sage
                        }
                    }
                    else
                    if (ddlItemType.SelectedValue == "1" || ddlItemType.SelectedValue == "2")
                    {
                        ddlItemType.SelectedValue = "2";
                        ddlItemCode.DataSource = _accounts;
                        ddlItemCode.DataTextField = "AccountName";
                        ddlItemCode.DataValueField = "AccountID";
                        ddlItemCode.DataBind();
                        ddlItemCode.Items.Insert(0, new System.Web.UI.WebControls.ListItem("Select", "0"));
                        ddlItemCode.SelectedValue = item.SelectionId.ToString();

                        ddLotNum.Visible = false;
                        DDStore.Visible = false;
                        txtBarC.Visible = false;
                        TextBox txtQty = (TextBox)e.Row.FindControl("txtQty");
                        txtQty.Enabled = false;
                    }
                    else
                    if (ddlItemType.SelectedValue == "6")
                    {
                        ddlItemCode.DataSource = _bundles;
                        ddlItemCode.DataTextField = "BundCode";
                        ddlItemCode.DataValueField = "BundCode";
                        ddlItemCode.DataBind();
                        ddlItemCode.Items.Insert(0, new System.Web.UI.WebControls.ListItem("Select", "0"));
                        ddlItemCode.SelectedValue = item.ItemCode.ToString();
                    }
                }
                if (ddlItemCode.SelectedIndex > 0 && (ddlItemType.SelectedValue == "0" || ddlItemType.SelectedValue == "3"))
                {
                    var StoreList = _itemST.Where(x => x.ItemID == item.SelectionId).ToList();
                    if (StoreList != null && StoreList.Count > 0)
                    {
                        DDStore.DataSource = StoreList;
                        DDStore.DataTextField = "StoreCode";
                        DDStore.DataBind();
                        DDStore.Items.Insert(0, "-?-");
                    }
                    if (item.StoreCodeFrom != null)
                    {
                        DDStore.SelectedValue = item.StoreCodeFrom.ToString();
                    }
                    //else
                    //{
                    //    if ((bool)item.isKit)
                    //    {
                    //        using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
                    //        {
                    //            var Store = _db.GetItemLinkedStores(CurrentUser.CoID, item.SelectionId).ToList().FirstOrDefault();
                    //            if (Store != null)
                    //            {
                    //                DDStore.SelectedValue = Store[0].ToString();
                    //            }
                    //            else
                    //            {
                    //                DDStore.BorderColor = System.Drawing.Color.Red;
                    //            }
                    //        }
                    //    }
                    //}            
                }
                if (item.IsLotTracked == false)
                {
                    ddLotNum.Visible = false;
                }
                else if (item.LotNumber != null)
                {
                    PopulateDDLotNumbers(e.Row, item.StoreCodeFrom, item.SelectionId);
                    ddLotNum.SelectedValue = item.LotNumber.ToString();
                } 

                if (LbtnJCSave.Attributes["style"].Contains("display:none"))
                {
                    ddlItemType.Enabled = false;
                    ddlItemCode.Enabled = false;
                    ddLotNum.Enabled = false;
                    DDStore.Enabled = false;
                    var txtQty = (TextBox)e.Row.FindControl("txtQty");
                    txtQty.ReadOnly = true;
                    txtBarC.ReadOnly = true;
                    var txtDescription = (TextBox)e.Row.FindControl("txtDescription");
                    txtDescription.ReadOnly = true;
                    var lbtnLineSave = (LinkButton)e.Row.FindControl("lbtnLineSave");
                    lbtnLineSave.Visible = false;
                    var lbtnComment = (LinkButton)e.Row.FindControl("lbtnComment");
                    lbtnComment.Visible = false;
                    LinkButton lbtnDeleteLine = (LinkButton)e.Row.FindControl("lbtnDeleteLine");
                    lbtnDeleteLine.Visible = false;
                }
            }
        }

        protected void DDItemType_SelectedIndexChanged(object sender, EventArgs e)
        {
            DropDownList ddl = (DropDownList)sender;
            GridViewRow row = (GridViewRow)ddl.NamingContainer;
            DropDownList ddlItemCode = (DropDownList)row.FindControl("DDItemCode");
            TextBox txtDesc = (TextBox)row.FindControl("txtDescription");
            int itemType = Convert.ToInt32(ddl.SelectedValue);
            PopulateDDItemCode(ddlItemCode, itemType);
            txtDesc.Text = string.Empty;

            DropDownList DDlotNum = (DropDownList)row.FindControl("DDlotNum");
            TextBox txtBarcode = (TextBox)row.FindControl("txtBarcode");
            DropDownList DDStore = (DropDownList)row.FindControl("DDStore");

            if (itemType == 1 || itemType == 2)
            { 
                DDlotNum.Items.Clear();
                DDlotNum.Visible = false;
                txtBarcode.Visible = false;  
                DDStore.Items.Clear();
                DDStore.Visible = false;
            }
            else
            {
                //DDlotNum.Items.Add("-Lot Number -");
                DDlotNum.Visible = true;
                txtBarcode.Visible = true;
                //DDStore.Visible = true;
            }
        }

        private void PopulateDDItemCode(DropDownList ddlItemCode, int itemType)
        {
            // Example LINQ query based on itemType
            using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
            {
                var items = new List<ItemsMaster>(); // Initialize a list of items based on your context
                var servs = new List<ItemsMaster>(); // Initialize a list of items based on your context  
                var Accts = new List<AccountsMaster>(); // Initialize a list of items based on your context
                var Bundles = new List<BundlesHeader>(); // Initialize a list of items based on your context
                var Kits = new List<KitHeader>();

                switch (itemType)
                {
                    case 0: // Item
                        items = _db.ItemsMasters.Where(i => i.Active == true && i.CompanyID == CoID && i.Physical ==true).OrderBy(x => x.Code).ToList();
                        var ThisItemList = new List<ItemsList>();
                        foreach (var Itm in items)
                        {
                            ThisItemList.Add(new ItemsList
                            {
                                ItemID = Itm.ID,
                                ItemDescr = Itm.Code + " -> " + Itm.Description.ToString()
                            });
                        }
                        ddlItemCode.DataSource = ThisItemList;
                        ddlItemCode.DataTextField = "ItemDescr";
                        ddlItemCode.DataValueField = "ItemID";
                        ddlItemCode.DataBind();
                        break;
                    case 1: // Service
                        servs = _db.ItemsMasters.Where(i => i.Active == true && i.CompanyID == CoID && i.Physical == false).OrderBy(x=>x.Code).ToList();
                        var SItemList = new List<ItemsList>();
                        foreach (var Itm in servs)
                        {
                            SItemList.Add(new ItemsList
                            {
                                ItemID = Itm.ID,
                                ItemDescr = Itm.Code + " -> " + Itm.Description.ToString()
                            });
                        }
                        ddlItemCode.DataSource = SItemList;
                        ddlItemCode.DataTextField = "ItemDescr";
                        ddlItemCode.DataValueField = "ItemID";
                        ddlItemCode.DataBind();
                        break;
                    case 2: // Account
                        Accts = _db.AccountsMasters.Where(i => i.CompanyID == CoID && i.JCUse == true).OrderBy(x=>x.AccountName).ToList();
                        var AItemList = new List<ItemsList>();
                        foreach (var Itm in Accts)
                        {
                            AItemList.Add(new ItemsList
                            {
                                ItemID = (long)Itm.AccountID,
                                ItemDescr = Itm.AccountID.ToString() + " -> " + Itm.AccountName.ToString()
                            });
                        }
                        ddlItemCode.DataSource = AItemList;
                        ddlItemCode.DataTextField = "ItemDescr";
                        ddlItemCode.DataValueField = "ItemID";
                        ddlItemCode.DataBind();
                        break;
                    case 3: // Kit
                        Kits = _db.KitHeaders.Where(x=>x.CompanyID == CoID && x.KitActive == true).OrderBy(x=>x.KitCode).ToList();
                        var KItemList = new List<ItemsList>();
                        foreach (var Itm in Kits)
                        {
                            KItemList.Add(new ItemsList
                            {
                                ItemID = Itm.KitHID,
                                ItemDescr = Itm.KitCode.ToString() + " -> " + Itm.kitDescript.ToString()
                            });
                        }
                        ddlItemCode.DataSource = KItemList;
                        ddlItemCode.DataTextField = "ItemDescr";
                        ddlItemCode.DataValueField = "ItemID";
                        ddlItemCode.DataBind();
                        break;
                    case 6: // Bundle
                        Bundles = _db.BundlesHeaders.Where(x =>x.CompanyID == CoID &&  x.Active == true).OrderBy(x=>x.BundCode).ToList();
                        var BItemList = new List<ItemsList>();
                        foreach (var Itm in Bundles)
                        {
                            BItemList.Add(new ItemsList
                            {
                                ItemID = (long)Itm.SBCAID,
                                ItemDescr = Itm.BundCode.ToString() + " -> " + Itm.BundDescription.ToString()
                            });
                        }
                        ddlItemCode.DataSource = BItemList;
                        ddlItemCode.DataTextField = "ItemDescr";
                        ddlItemCode.DataValueField = "ItemID";
                        ddlItemCode.DataBind();
                        break;
                }

                ddlItemCode.Items.Insert(0, new System.Web.UI.WebControls.ListItem("Select", "0"));
            }
        }
        
        protected void DDItemCode_SelectedIndexChanged(object sender, EventArgs e)
        {
            DropDownList ddl = (DropDownList)sender;
            GridViewRow row = (GridViewRow)ddl.NamingContainer;
            DropDownList DDItemType = (DropDownList)row.FindControl("DDItemType");
            DropDownList DDStore = (DropDownList)row.FindControl("DDStore");
            DDStore.Enabled = true;
            TextBox txtBarcode = (TextBox)row.FindControl("txtBarcode");
            txtBarcode.Enabled = true;
            DropDownList DDlotNum = (DropDownList)row.FindControl("DDlotNum");
            DDlotNum.Enabled = true;

            var jcl = (JobCardLine)row.DataItem;

            if (DDItemType.SelectedValue.ToString() == "0" || DDItemType.SelectedValue.ToString() == "1")
            {
                long selectedItemid = Convert.ToInt64(ddl.SelectedValue);
                if (ddl.SelectedIndex > 0)
                {
                    // Job cards take UNTRACKED items only (see lbtnLineSave_Click). Refuse at selection
                    // so a tracked item never lands on the line, not even half-filled.
                    using (SBMSEntities _chk = new SBMSEntities(Config.GetConnectionString()))
                    {
                        var trk = _chk.ItemsMasters.Where(x => x.CompanyID == CurrentUser.CoID && x.ID == selectedItemid)
                                      .Select(x => new { x.IsLotTracked, x.IsSerialTracked }).FirstOrDefault();
                        if (trk != null && (trk.IsLotTracked == true || trk.IsSerialTracked == true))
                        {
                            string trkName = ddl.SelectedItem.Text;
                            ddl.SelectedIndex = 0;
                            ShowMessage(sender, EventArgs.Empty, trkName + " is lot/serial tracked. Job cards take untracked items only - draw it on a works order, or make the item untracked.");
                            return;
                        }
                    }
                    PopulateItemDetails(row, selectedItemid);
                }
            }
            else if (DDItemType.SelectedValue.ToString() == "2")
            {
                DDStore = (DropDownList)row.FindControl("DDStore");
                DDStore.Enabled = false;
                txtBarcode = (TextBox)row.FindControl("txtBarcode");
                txtBarcode.Enabled = false;
                DDlotNum = (DropDownList)row.FindControl("DDlotNum");
                DDlotNum.Enabled = false;
                var txtQty = (TextBox)row.FindControl("txtQty");
                txtQty.Text = "1";
                txtQty.ReadOnly = true;
            }
            else if (DDItemType.SelectedValue.ToString() == "3")
            {
                lblKitCode.Text = ddl.SelectedItem.Text.ToString().Split('-')[0].Trim();
                ModalPopupExtender1.Show();
            }
            else if (DDItemType.SelectedValue.ToString() == "6")
            {
                lblBundleCode.Text = ddl.SelectedItem.Text.ToString().Split('-')[0].Trim();
                ModalPopupExtender2.Show();
            }
        }

        private void PopulateItemDetails(GridViewRow row, long itemid)
        {
            // Example LINQ query based on itemCode
            using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
            {
                var item = _db.ItemsMasters.FirstOrDefault(i => i.ID == itemid);
                if (item != null)
                {
                    TextBox txtDescription = (TextBox)row.FindControl("txtDescription");
                    TextBox txtBarcode = (TextBox)row.FindControl("txtBarcode");
                    DropDownList DDlotNum = (DropDownList)row.FindControl("DDlotNum");
                    Label txtUnit = (Label)row.FindControl("txtUnit");
                    TextBox txtQty = (TextBox)row.FindControl("txtQty");
                    DropDownList DDStore = (DropDownList)row.FindControl("DDStore");

                    txtDescription.Text = item.Description;
                    txtBarcode.Text = item.BarCode;
                    txtUnit.Text = item.Unit;
                    txtQty.Text = "1"; // Adjust based on your item properties
                    // load Lot number available from Finished Good stores only 
                    var StoreList = _itemST.Where(x => x.ItemID == itemid).ToList();
                    if (StoreList != null && StoreList.Count > 0)
                    {
                        DDStore.DataSource = StoreList;
                        DDStore.DataTextField = "StoreCode";
                        DDStore.DataBind();
                        DDStore.Items.Insert(0, "-?-");
                    }
                    if (item.IsLotTracked == false)
                    {
                        DDlotNum.Enabled = false;
                    }
                }
            }
        }

        protected void txtBarcode_TextChanged(object sender, EventArgs e)
        {
            TextBox txtBarcode = (TextBox)sender;
            GridViewRow row = (GridViewRow)txtBarcode.NamingContainer;
            TextBox txtQty = (TextBox)row.FindControl("txtQty");
            string scannedBarcode = txtBarcode.Text;

            if (!string.IsNullOrEmpty(scannedBarcode))
            {
                PopulateDescriptionFromBarcode(row, scannedBarcode);
            }
            ScriptManager.RegisterStartupScript(this, this.GetType(), "SetFocus", $"document.getElementById('{txtQty.ClientID}').focus();", true);
        }

        private void PopulateDescriptionFromBarcode(GridViewRow row, string barcode)
        {
            // Example LINQ query based on barcode
            using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
            {
                var item = _db.GetOneItemFromBarcode(CoID, barcode).FirstOrDefault();

                if (item != null)
                {
                    DropDownList itemdl = (DropDownList)row.FindControl("DDItemCode");
                    TextBox txtDescription = (TextBox)row.FindControl("txtDescription");
                    //DropDownList DDlotNum = (DropDownList)row.FindControl("DDlotNum");
                    TextBox txtUnit = (TextBox)row.FindControl("txtUnit");
                    TextBox txtQty = (TextBox)row.FindControl("txtQty");
                    itemdl.SelectedValue = item.ID.ToString();
                    txtDescription.Text = item.Description;
                    //txtLotNumber.Text = item.LotNumber;
                    txtUnit.Text = item.Unit;
                    txtQty.Text = "1"; // Adjust based on your item properties
                }
            }
        }

        protected void lbtnLineSave_Click(object sender, EventArgs e)
        {
            long jcid = Convert.ToInt64(lblJCid.Text);
            long DocID = Convert.ToInt64(lblDocID.Text);
            decimal qoh = 0;

            LinkButton lbtnLineSave = (LinkButton)sender;
            GridViewRow row = (GridViewRow)lbtnLineSave.NamingContainer;

            DropDownList DDItemType = (DropDownList)row.FindControl("DDItemType");
            DropDownList DDItemCode = (DropDownList)row.FindControl("DDItemCode");
            TextBox txtDescription = (TextBox)row.FindControl("txtDescription");
            TextBox txtBarcode = (TextBox)row.FindControl("txtBarcode");
            DropDownList DDlotNum = (DropDownList)row.FindControl("DDlotNum");
            Label txtUnit = (Label)row.FindControl("txtUnit");
            TextBox txtQty = (TextBox)row.FindControl("txtQty");
            TextBox txtUseQty = (TextBox)row.FindControl("txtUseQty");
            CheckBox chkCompl = (CheckBox)row.FindControl("chkCompl");
            DropDownList DDStore = (DropDownList)row.FindControl("DDStore");
            Label lblLotNum = (Label)row.FindControl("lblLotNum");

            if (DDItemCode.SelectedIndex == 0)
            {
                chkCompl.Checked = false;
                ShowMessage(sender, EventArgs.Empty, "Invalid Item selected, unable to continue");
                return;
            }

            long ThisLineID = Convert.ToInt64(lbtnLineSave.CommandArgument);
            // Full-order job card: a line never saved before (the add row) is a new line - refused.
            bool fullOrderCard;
            using (SBMSEntities _db0 = new SBMSEntities(Config.GetConnectionString()))
            {
                fullOrderCard = JobCardHide.HeaderLineId(_db0, CurrentUser.CoID, jcid) != null;
                if (fullOrderCard
                    && _db0.JobCardLines.Where(x => x.LineID == ThisLineID).Select(x => x.ItemDescription).FirstOrDefault() == null)
                {
                    chkCompl.Checked = false;
                    ShowMessage(sender, EventArgs.Empty, NoNewLinesMsg);
                    return;
                }
            }
            // get line type
            int LType = 0;
            if  (Convert.ToInt32(DDItemType.SelectedValue) == 0 || Convert.ToInt32(DDItemType.SelectedValue) ==1 || Convert.ToInt32(DDItemType.SelectedValue) == 3)
            {
                LType = 0;
            } else if (Convert.ToInt32(DDItemType.SelectedValue) == 2)
            {
                LType = 1;
            }
            else if (Convert.ToInt32(DDItemType.SelectedValue) == 6)
            {
                LType = 6;
            }

            if (Convert.ToInt32(DDItemType.SelectedValue) == 0)
            {
                if (DDStore.SelectedIndex == 0)
                {
                    chkCompl.Checked = false;
                    ShowMessage(sender, EventArgs.Empty, "Invalid Store selected, unable to continue");
                    return;
                }
                // Use Qty is what actually leaves stock. Done with Use Qty empty means "used what was
                // planned": default it from Qty. Only refuse when there is no quantity at all.
                decimal useQtyChk;
                if (chkCompl.Checked && (!decimal.TryParse(txtUseQty.Text.Trim(), out useQtyChk) || useQtyChk <= 0))
                {
                    decimal plannedChk;
                    if (decimal.TryParse(txtQty.Text.Trim(), out plannedChk) && plannedChk > 0)
                    {
                        txtUseQty.Text = txtQty.Text.Trim();
                    }
                    else
                    {
                        chkCompl.Checked = false;
                        ShowMessage(sender, EventArgs.Empty, "Enter a quantity before marking the line Done.");
                        return;
                    }
                }
            }
            
            using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
            {
                // update existing line (tenant-scoped: this handler writes stock off the loaded line)
                var NewJCLine = _db.JobCardLines.Where(x => x.CompanyID == CurrentUser.CoID && x.LineID == ThisLineID).FirstOrDefault();
                if (NewJCLine == null) return;
                // Job cards take UNTRACKED items only. A lot or serial tracked item drawn here without a
                // lot would move stock but leave the lot balance untouched; tracked items belong on a
                // works order. (Lot and serial are item properties - this is where the rule lives.)
                if (Convert.ToInt32(DDItemType.SelectedValue) == 0)
                {
                    long selId = Convert.ToInt64(DDItemCode.SelectedItem.Value);
                    var selItm = _db.ItemsMasters.Where(x => x.CompanyID == CurrentUser.CoID && x.ID == selId)
                                    .Select(x => new { x.IsLotTracked, x.IsSerialTracked }).FirstOrDefault();
                    if (selItm != null && (selItm.IsLotTracked == true || selItm.IsSerialTracked == true))
                    {
                        chkCompl.Checked = false;
                        ShowMessage(sender, EventArgs.Empty, DDItemCode.SelectedItem.Text + " is lot/serial tracked. Job cards take untracked items only - draw it on a works order, or make the item untracked.");
                        return;
                    }
                }
                if (NewJCLine.IsLotTracked == true)
                {
                    if (DDlotNum.SelectedItem == null ||  DDlotNum.SelectedItem.Value.ToLower().Contains("number") || DDlotNum.Items.Count ==0)
                    {
                        chkCompl.Checked = false;
                        ShowMessage(sender, EventArgs.Empty, DDItemCode.SelectedItem.Text + " is Lot Tracked, select a valid lot number before continuing.");
                        return;
                    }
                }

                if (NewJCLine.isBundle == null || NewJCLine.isBundle == false)
                {
                    NewJCLine.LineType = LType;
                    NewJCLine.JCID = jcid;
                    NewJCLine.SelectionId = Convert.ToInt64(DDItemCode.SelectedItem.Value.ToString());
                    NewJCLine.ItemCode = DDItemCode.SelectedItem.Text.Split(new string[] { "->" }, StringSplitOptions.None)[0].ToString().Trim();
                    NewJCLine.ItemDescription = txtDescription.Text.ToString();
                    NewJCLine.BarCode = txtBarcode.Text.ToString() ?? "";
                    NewJCLine.StoreCodeFrom = DDStore.SelectedValue.ToString();
                    NewJCLine.LotNumber = string.Empty;
                    if (NewJCLine.IsLotTracked == true)
                    {
                        NewJCLine.LotNumber = DDlotNum.SelectedValue.ToString();
                    }
                    NewJCLine.LinePickDate = Convert.ToDateTime(txtPODate.Text);
                    if (DDlotNum.SelectedIndex > 0) NewJCLine.LotNumber = DDlotNum.SelectedValue.ToString();

                    bool qtyFromSage = fullOrderCard && (NewJCLine.SBCALineID ?? 0) != 0;   // order line: qty set in Sage, not here
                    if (txtQty.Text != string.Empty && !qtyFromSage) NewJCLine.Quantity = Convert.ToDecimal(txtQty.Text.ToString());
                    if (txtUseQty.Text != string.Empty) NewJCLine.LinePickQty = Convert.ToDecimal(txtUseQty.Text.ToString());
                    if ((txtQty.Text == string.Empty || txtQty.Text == "") && (txtUseQty.Text != "" && txtUseQty.Text != string.Empty) && !qtyFromSage) NewJCLine.Quantity = Convert.ToDecimal(txtUseQty.Text.ToString());

                    NewJCLine.PickComplete = chkCompl.Checked;
                    long jcItemId = NewJCLine.SelectionId;   // by item ID - codes get edited / items re-created in Sage
                    var Itm = _db.ItemsMasters.Where(x => x.CompanyID == CoID && x.ID == jcItemId).FirstOrDefault();
                    if (Itm != null)
                    {
                        NewJCLine.TaxPercentage = Convert.ToDecimal(Itm.TaxTypeSalesPerc != null ? (decimal)Itm.TaxTypeSalesPerc : 0m);
                        NewJCLine.UnitPriceExclusive = Convert.ToDecimal(Itm.PriceExclusive != null ? (decimal)Itm.PriceExclusive : 0m);
                        NewJCLine.UnitPriceInclusive = Convert.ToDecimal(Itm.PriceInclusive != null ? (decimal)Itm.PriceInclusive : 0m);
                        NewJCLine.TaxPercentage = Itm.TaxTypeSalesPerc != null ? (decimal)Itm.TaxTypeSalesPerc : 0m;
                        NewJCLine.Exclusive = NewJCLine.Quantity * NewJCLine.UnitPriceExclusive;
                        NewJCLine.Tax = NewJCLine.Exclusive * NewJCLine.TaxPercentage;
                        NewJCLine.Total = NewJCLine.Exclusive + NewJCLine.Tax;
                        NewJCLine.Unit = (Itm.Unit ?? "").ToString();
                        NewJCLine.Physical = Itm.Physical;
                        NewJCLine.LineTaxTypeID = Itm.TaxTypeIdSales;
                    }
                    else
                    {
                        NewJCLine.TaxPercentage = 0;
                        NewJCLine.UnitPriceExclusive = 0;
                        NewJCLine.UnitPriceInclusive = 0;
                        NewJCLine.TaxPercentage = 0;
                        NewJCLine.DiscountPercentage = 0;
                        NewJCLine.Discount = 0;
                        NewJCLine.Exclusive = 0;
                        NewJCLine.Tax = 0;
                        NewJCLine.Total = 0;
                        NewJCLine.Unit = "ea";
                        NewJCLine.Physical = false;
                        NewJCLine.LineTaxTypeID = 0;
                    }
                    NewJCLine.DiscountPercentage = 0;
                    NewJCLine.Discount = 0;
                    NewJCLine.PickComplete = chkCompl.Checked;
                    int FrmStorid = _db.Stores.Where(x => x.StoreCode == NewJCLine.StoreCodeFrom && x.CompanyID == CurrentUser.CoID).Select(x => x.StoreID).FirstOrDefault();

                    if (DDItemType.SelectedValue != "1" && DDItemType.SelectedValue != "2")
                    {
                        // Ticking Done saves the line (AutoPostBack); clicking the save icon afterwards saved
                        // it again, writing a reversal and a fresh draw for an identical line (3 ledger rows,
                        // net right, ledger noisy). If the existing draw already matches item, store, lot
                        // and quantity, there is nothing to move: skip both the reversal and the re-draw.
                        bool stockUnchanged = false;
                        if (chkCompl.Checked && NewJCLine.ItemTransLineID != null)
                        {
                            long prevTrn = 0; try { prevTrn = Convert.ToInt64(NewJCLine.ItemTransLineID); } catch { }
                            var prev = prevTrn > 0 ? _db.ItemTransactions.FirstOrDefault(x => x.CompanyID == CurrentUser.CoID && x.TrnID == prevTrn) : null;
                            stockUnchanged = prev != null
                                && prev.ItemID == NewJCLine.SelectionId
                                && (prev.ToID ?? 0) == FrmStorid
                                && (prev.Qty ?? 0) == Convert.ToDecimal(NewJCLine.LinePickQty ?? NewJCLine.Quantity ?? 0) * -1
                                && (prev.LotNumber ?? "") == (NewJCLine.LotNumber ?? "");
                        }

                        #region UpdateItemTransactions - reverse transaction if there is a previous one only
                        // NEED TO REVERSE TRANSACTIONS - NOT DELETE
                        if (!stockUnchanged && NewJCLine.ItemTransLineID != null)
                        {
                            long TrnLineid = 0;
                            try
                            {
                                TrnLineid = Convert.ToInt64(NewJCLine.ItemTransLineID);
                            }
                            catch { }
                            if (TrnLineid > 0)
                            {
                                var ItmR = _db.ItemTransactions.Where(x => x.CompanyID == CurrentUser.CoID && x.TrnID == TrnLineid).FirstOrDefault();
                                ItemTransaction ItemTrans = new ItemTransaction();
                                ItemTrans.CompanyID = CurrentUser.CoID;
                                ItemTrans.DocumentID = ItmR.DocumentID;
                                ItemTrans.TransactionType = "JC";
                                ItemTrans.ItemID = ItmR.ItemID;
                                ItemTrans.ItemCode = ItmR.ItemCode ?? "";
                                ItemTrans.ItemDescription = ItmR.ItemDescription ?? "";
                                ItemTrans.Unit = ItmR.Unit;
                                ItemTrans.FromID = 0;
                                ItemTrans.ToID = ItmR.ToID ?? FrmStorid;   // reverse back into the store it was issued from, not the (possibly-changed) current line store
                                ItemTrans.Qty = Convert.ToDecimal(ItmR.Qty) * -1;
                                ItemTrans.DocumentType = 10;
                                ItemTrans.PriceExclusive = ItmR.PriceExclusive;
                                ItemTrans.TotalUnitPriceExclInclAdd = ItmR.TotalUnitPriceExclInclAdd;
                                ItemTrans.ExchRate = 1;
                                if (NewJCLine.IsLotTracked == true)
                                {
                                    var ItmT = _db.ItemTransactions.Where(x => x.CompanyID == CurrentUser.CoID && x.ItemID == NewJCLine.SelectionId && x.ToID == FrmStorid && x.LotNumber == DDlotNum.SelectedValue).OrderByDescending(x => x.TrnID);
                                    if (ItmT != null)
                                    {
                                        qoh = ItmT.Sum(x=>x.Qty) ?? 0;   // SUM over zero rows is NULL (first-ever movement); default to 0 instead of throwing
                                    }
                                }
                                else
                                {
                                    var ItmT = _db.ItemTransactions.Where(x => x.CompanyID == CurrentUser.CoID && x.ItemID == NewJCLine.SelectionId && x.ToID == FrmStorid).OrderByDescending(x => x.TrnID);
                                    if (ItmT != null)
                                    {
                                        qoh = ItmT.Sum(x => x.Qty) ?? 0;   // SUM over zero rows is NULL (first-ever movement); default to 0 instead of throwing
                                    }
                                }
                                ItemTrans.TransactionDate = DateTime.Now;
                                ItemTrans.ByRoleID = CurrentUser.RoleID; // roleid     
                                ItemTrans.AdditionalCosts = 0;
                                ItemTrans.TotalLineValExcl = ItemTrans.TotalUnitPriceExclInclAdd * ItemTrans.Qty;
                                ItemTrans.TransactionReference = lblDocNum.Text + " Reversal";
                                ItemTrans.LotNumber = ItmR.LotNumber;
                                ItemTrans.StoreAvgCost = StoreCosting.ComputeMovement(_db, CurrentUser.CoID, (long)ItemTrans.ItemID, ItmR.ToID ?? FrmStorid, ItemTrans.Qty ?? 0, ItemTrans.TotalLineValExcl ?? 0, out var _v);
                                _db.ItemTransactions.Add(ItemTrans);
                                NewJCLine.ItemTransLineID = null;
                                _db.SaveChanges();
                            }
                        }
                        #endregion
                      
                        #region If Row is complete
                        if (!stockUnchanged && chkCompl.Checked)
                        {
                            // add record to item movement table to update on hand balances   
                            ItemTransaction ItemTrans = new ItemTransaction();
                            ItemTrans.CompanyID = CurrentUser.CoID;
                            ItemTrans.DocumentID = Convert.ToInt64(lblJCid.Text);
                            if (NewJCLine.isKitLine == true)
                            {
                                ItemTrans.TransactionType = "JC-Dr";
                            }
                            else
                            {
                                ItemTrans.TransactionType = "JC";
                            }
                            ItemTrans.ItemID = Convert.ToInt64(NewJCLine.SelectionId);
                            ItemTrans.ItemCode = NewJCLine.ItemCode ?? "";
                            ItemTrans.ItemDescription = NewJCLine.ItemDescription ?? "";
                            ItemTrans.Unit = NewJCLine.Unit;
                            ItemTrans.FromID = 0;
                            ItemTrans.ToID = FrmStorid;
                            // Stock moves by Use Qty (what was actually used); Qty is the planned figure.
                            ItemTrans.Qty = Convert.ToDecimal(NewJCLine.LinePickQty ?? NewJCLine.Quantity) * -1;
                            ItemTrans.DocumentType = 7;
                            ItemTrans.ExchRate = 1;
                            // get latest ItemTransaction Line with Unit costs
                            if (!DDlotNum.SelectedValue.ToLower().Contains("number") && DDlotNum.SelectedValue.ToString() != "")
                            {
                                var ItmT = _db.ItemTransactions.Where(x => x.CompanyID == CurrentUser.CoID && x.ItemID == NewJCLine.SelectionId && x.ToID == FrmStorid && x.LotNumber == DDlotNum.SelectedValue).OrderByDescending(x => x.TrnID);
                                if (ItmT != null)
                                {
                                    qoh = ItmT.Sum(x=>x.Qty) ?? 0;   // SUM over zero rows is NULL (first-ever movement); default to 0 instead of throwing
                                    var lastTrn = ItmT.OrderByDescending(x => x.TrnID).FirstOrDefault();
                                    if (lastTrn != null)
                                    {
                                        ItemTrans.PriceExclusive = lastTrn.PriceExclusive;
                                        ItemTrans.TotalUnitPriceExclInclAdd = lastTrn.TotalUnitPriceExclInclAdd;
                                    }
                                }
                            }
                            else
                            {
                                var ItmT = _db.ItemTransactions.Where(x => x.CompanyID == CurrentUser.CoID && x.ItemID == NewJCLine.SelectionId && x.ToID == FrmStorid).OrderByDescending(x => x.TrnID);
                                if (ItmT != null)
                                {
                                    try
                                    {
                                        qoh = ItmT.Sum(x => x.Qty) ?? 0;   // SUM over zero rows is NULL (first-ever movement); default to 0 instead of throwing
                                        var lastTrn = ItmT.OrderByDescending(x => x.TrnID).FirstOrDefault();
                                        if (lastTrn != null)
                                        {
                                            ItemTrans.PriceExclusive = lastTrn.PriceExclusive;
                                            ItemTrans.TotalUnitPriceExclInclAdd = lastTrn.TotalUnitPriceExclInclAdd;
                                        }
                                    }
                                    catch
                                    {
                                        qoh = 0;
                                        ItemTrans.PriceExclusive = (decimal)(Itm?.AverageCost ?? 0);
                                        ItemTrans.TotalUnitPriceExclInclAdd = (decimal)(Itm?.AverageCost ?? 0);
                                    }
                                }
                            }
                            // Issue cost = the store's weighted average, else the item's average cost -
                            // never the selling price (the last-row read above is only a further fallback).
                            decimal storeAvg = StoreCosting.GetStoreAvgCost(_db, CurrentUser.CoID, (long)ItemTrans.ItemID, FrmStorid);
                            decimal issueCost = storeAvg != 0 ? storeAvg : (decimal)(Itm?.AverageCost ?? 0);
                            if (issueCost != 0)
                            {
                                ItemTrans.PriceExclusive = issueCost;
                                ItemTrans.TotalUnitPriceExclInclAdd = issueCost;
                            }
                            ItemTrans.StoreAvgCost = ItemTrans.TotalUnitPriceExclInclAdd;
                            ItemTrans.TransactionDate = DateTime.Now;
                            ItemTrans.ByRoleID = CurrentUser.RoleID; // roleid
                            ItemTrans.AdditionalCosts = 0;
                            ItemTrans.TotalLineValExcl = ItemTrans.TotalUnitPriceExclInclAdd * ItemTrans.Qty;
                            ItemTrans.TransactionReference = lblDocNum.Text;
                            ItemTrans.LotNumber = string.Empty;
                            //ItemTrans.LotNumber = string.Empty;
                            if (NewJCLine.IsLotTracked == true)
                            {
                                ItemTrans.LotNumber = NewJCLine.LotNumber;
                            }     
                            _db.ItemTransactions.Add(ItemTrans);
                            _db.SaveChanges();
                            NewJCLine.ItemTransLineID = ItemTrans.TrnID;
                        }
                        #endregion
                    }
                    if (chkCompl.Checked) MarkStarted(_db, jcid);
                    _db.SaveChanges();
                }
                if (ViewState["Bindgrid"].ToString() == "0") BindGrid();
            }
        }

        // Start tick (Job Cards list, Sales Orders list): set once, when work begins - the card is
        // issued, a line is ticked Done, or it is closed off without either.
        private void MarkStarted(SBMSEntities _db, long jcid)
        {
            var jc = _db.JobCardsMasters.FirstOrDefault(x => x.CustomerID == CurrentUser.CoID && x.JCID == jcid);
            if (jc == null || jc.JCStart == true) return;
            jc.JCStart = true;
            jc.JCStartDate = DateTime.Now;
            var dh = _db.DocHeaders.FirstOrDefault(x => x.CompanyID == CurrentUser.CoID && x.LinkedJCID == jcid);
            if (dh != null) dh.Started = true;
        }

        protected void lntnDeleteLine_Click(object sender, EventArgs e)
        {
            LinkButton lbtnDeleteLine = (LinkButton)sender;
            GridViewRow row = (GridViewRow)lbtnDeleteLine.NamingContainer;
            
            long Lnid = Convert.ToInt64(lbtnDeleteLine.CommandArgument);
            using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
            {
                var Ln = _db.JobCardLines.FirstOrDefault(x => x.CompanyID == CoID && x.LineID == Lnid);
                if (Ln != null && (Ln.SBCALineID ?? 0) != 0 && JobCardHide.HeaderLineId(_db, CurrentUser.CoID, Ln.JCID) != null)
                {
                    ShowMessage(sender, EventArgs.Empty, "This line is on the Sales Order, so it cannot be deleted on the job card.");
                    return;
                }
                if (Ln != null)
                {
                    // If this line already issued stock (completed), reverse that issue before deleting -
                    // otherwise the stock stays gone with no document referencing it.
                    long trnId = 0;
                    try { trnId = Convert.ToInt64(Ln.ItemTransLineID); } catch { }
                    if (trnId > 0)
                    {
                        var ItmR = _db.ItemTransactions.FirstOrDefault(x => x.CompanyID == CurrentUser.CoID && x.TrnID == trnId);
                        if (ItmR != null)
                        {
                            long storeId = ItmR.ToID ?? 0;
                            ItemTransaction rev = new ItemTransaction
                            {
                                CompanyID = CurrentUser.CoID,
                                DocumentID = ItmR.DocumentID,
                                TransactionType = ItmR.TransactionType,
                                ItemID = ItmR.ItemID,
                                ItemCode = ItmR.ItemCode ?? "",
                                ItemDescription = ItmR.ItemDescription ?? "",
                                Unit = ItmR.Unit,
                                FromID = 0,
                                ToID = storeId,
                                Qty = Convert.ToDecimal(ItmR.Qty) * -1,
                                DocumentType = 10,
                                PriceExclusive = ItmR.PriceExclusive,
                                TotalUnitPriceExclInclAdd = ItmR.TotalUnitPriceExclInclAdd,
                                AdditionalCosts = 0,
                                TransactionDate = DateTime.Now,
                                ByRoleID = CurrentUser.RoleID,
                                TransactionReference = lblDocNum.Text + " Reversal (line deleted)",
                                LotNumber = ItmR.LotNumber,
                                ExchRate = 1,
                            };
                            rev.TotalLineValExcl = rev.TotalUnitPriceExclInclAdd * rev.Qty;
                            rev.StoreAvgCost = StoreCosting.ComputeMovement(_db, CurrentUser.CoID, (long)rev.ItemID, storeId, rev.Qty ?? 0, rev.TotalLineValExcl ?? 0, out var _v);
                            _db.ItemTransactions.Add(rev);
                        }
                    }
                    _db.JobCardLines.Remove(Ln);
                    _db.SaveChanges();
                }
                BindGrid();
            }
        }

        protected void ShowMessage(object sender, EventArgs e, string msg)
        {
            string message = "alert('" + msg + "')";
            ScriptManager.RegisterClientScriptBlock((sender as Control), this.GetType(), "alert", message, true);
        }

      protected void PopMessage(string retmsg)
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.Append("<script type = 'text/javascript'>");
            sb.Append("window.onload=function(){");
            sb.Append("alert('");
            sb.Append(retmsg);
            sb.Append("')};");
            sb.Append("</script>");
            ClientScript.RegisterClientScriptBlock(this.GetType(), "alert", sb.ToString());
        }

        protected void lbtnComment_Click(object sender, EventArgs e)
        {
            LinkButton lbtnComment = (LinkButton)sender;
            GridViewRow row = (GridViewRow)lbtnComment.NamingContainer;
            long jcline = Convert.ToInt64(lbtnComment.CommandArgument);
            lblLineid.Text = jcline.ToString();
            lblSender.Text = "lbtnComment";
            Button25_ModalPopupExtender.Show();
        }

        protected void lbtnWorksMsg_Click(object sender, EventArgs e)
        {
            lblSender.Text = "lbtnWorksMsg";
            Button25_ModalPopupExtender.Show();
        }

        protected void btnSaveComment_Click(object sender, EventArgs e)
        {
             using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
            {
                if (lblSender.Text == "lbtnComment")
                {
                    long jcl = Convert.ToInt64(lblLineid.Text);
                    var jcline = _db.JobCardLines.Where(x => x.LineID == jcl).FirstOrDefault();
                    jcline.Comments = txtMsgBody.Text.ToString() ?? "";
                    _db.SaveChanges();
                    BindGrid();
                } 
                else
                if (lblSender.Text == "lbtnWorksMsg")
                {
                    var jc = _db.JobCardsMasters.Where(x => x.JCID == docid).FirstOrDefault();
                    jc.JCWorkMessage = txtMsgBody.Text.ToString() ?? "";
                    _db.SaveChanges();
                    LoadJCHeader();
                }
                else
                if (lblSender.Text == "lbtnPackMsg")
                {
                    var jc = _db.JobCardsMasters.Where(x => x.JCID == docid).FirstOrDefault();
                    jc.JCPackMessage = txtMsgBody.Text.ToString() ?? "";
                    _db.SaveChanges();
                    LoadJCHeader();
                }
                else
                if (lblSender.Text == "lbtnDelMsg")
                {
                    var jc = _db.JobCardsMasters.Where(x => x.JCID == docid).FirstOrDefault();
                    jc.JCDeliveryMessage = txtMsgBody.Text.ToString() ?? "";
                    _db.SaveChanges();
                    LoadJCHeader();
                }
                txtMsgBody.Text = "";
            }
        }

        protected void lbtnPackMsg_Click(object sender, EventArgs e)
        {
            lblSender.Text = "lbtnPackMsg";
            Button25_ModalPopupExtender.Show();
        }

        protected void lbtnDelMsg_Click(object sender, EventArgs e)
        {
            lblSender.Text = "lbtnDelMsg";
            Button25_ModalPopupExtender.Show();
        }

        protected void lbtnOKKit_Click(object sender, EventArgs e)
        {
            int kitqty = Convert.ToInt16(txtKitCount.Text);
            string kitcode = lblKitCode.Text;
            
            using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
            {    
                long Jcid = Convert.ToInt64(lblJCid.Text);
                if (JobCardHide.HeaderLineId(_db, CurrentUser.CoID, Jcid) != null) { ShowMessage(sender, EventArgs.Empty, NoNewLinesMsg); return; }
                var Items = _db.ItemsMasters.AsQueryable();
                var itmD = Items.Where(x => x.Code == kitcode && x.CompanyID == CoID).FirstOrDefault();

                decimal useqty = (decimal)kitqty;
                JobCardLine jcl = new JobCardLine();
                jcl.JCID = Jcid;
                jcl.SelectionId = (long)itmD.ID;
                jcl.ItemCode = kitcode ?? "";
                jcl.Quantity = kitqty;
                jcl.LineType = 0;
                jcl.isKit = true;
                jcl.isKitLine = false;
                jcl.isBundle = false;
                jcl.isBundleLine = false;
                if (itmD.Description != null) jcl.ItemDescription = itmD.Description.ToString() ?? "";
                if (itmD.BarCode != null) jcl.BarCode = itmD.BarCode.ToString() ?? "";
                jcl.UnitPriceExclusive = Convert.ToDecimal(itmD.PriceExclusive);
                jcl.UnitPriceInclusive = Convert.ToDecimal(itmD.PriceInclusive);
                jcl.TaxPercentage = itmD.TaxTypeSalesPerc;
                jcl.LineTaxTypeID = itmD.TaxTypeIdSales;
                jcl.DiscountPercentage = 0;
                jcl.Exclusive = Convert.ToDecimal(itmD.PriceExclusive) * kitqty;
                jcl.Discount = 0;
                jcl.Tax = jcl.Exclusive * jcl.TaxPercentage;
                jcl.Total = jcl.Exclusive + jcl.Tax;
                jcl.Unit = (itmD.Unit ?? "").ToString();
                jcl.UnitCost = itmD.AverageCost;
                jcl.LinePickDate = Convert.ToDateTime(txtPODate.Text);
                jcl.Physical = itmD.Physical;
                jcl.CompanyID = CurrentUser.CoID;
                jcl.IsLotTracked = itmD.IsLotTracked;
                _db.JobCardLines.Add(jcl);

                useqty = 0;
                var KitLines = _db.KitLines.Where(x => x.KitCode == kitcode && x.ItemID != null && x.CompanyID == CoID).ToList();
                // create JC Lines
                foreach (var KL in KitLines)
                {
                    if (KL.ItemID > 0 && KL.FGQty >0)
                    {
                        useqty = (decimal)KL.FGQty;
                        jcl = new JobCardLine();
                        jcl.JCID = Jcid;
                        jcl.SelectionId = (long)KL.ItemID;
                        jcl.ItemCode = KL.ItemCode ?? "";
                        jcl.Quantity = (kitqty * useqty);
                        jcl.LineType = 0;
                        jcl.isKit = false;
                        jcl.isKitLine = true;
                        jcl.isBundle = false;
                        jcl.isBundleLine = false;
                        itmD = Items.Where(x => x.ID == jcl.SelectionId && x.CompanyID == CoID).FirstOrDefault();
                        if (itmD.Description != null) jcl.ItemDescription = itmD.Description.ToString() + " (Flexi-Kit " + kitcode + ")";
                        if (itmD.BarCode != null) jcl.BarCode = itmD.BarCode.ToString() ?? "";
                        jcl.IsLotTracked = itmD.IsLotTracked;
                        jcl.UnitPriceExclusive = 0;
                        jcl.UnitPriceExclusive = 0;
                        jcl.UnitPriceInclusive = 0;
                        jcl.TaxPercentage = 0;
                        jcl.LineTaxTypeID = 0;
                        jcl.DiscountPercentage = 0;
                        jcl.Exclusive = 0;
                        jcl.Discount = 0;
                        jcl.Tax = 0;
                        jcl.Total = 0;
                        jcl.Unit = (itmD.Unit ?? "").ToString();
                        jcl.UnitCost = 0;
                        jcl.LinePickDate = Convert.ToDateTime(txtPODate.Text);
                        jcl.Physical = itmD.Physical;
                        jcl.CompanyID = CurrentUser.CoID;
                        jcl.LinePickQty = 0;
                        _db.JobCardLines.Add(jcl);
                    }
                }
                _db.SaveChanges();
                //int jcNLen = x.ItemDescription.ToString().Length;
                var BlLines = _db.JobCardLines.Where(x => x.JCID == Jcid && ((int)x.ItemDescription.Length < 1 || x.ItemDescription == null)).OrderBy(x => x.LineID).ToList();
                _db.JobCardLines.RemoveRange(BlLines);
                _db.SaveChanges();
            }
            BindGrid();
        }

        protected void DDOptions_SelectedIndexChanged(object sender, EventArgs e)
        {

        }


        // Full-order job card: one of the order's item lines (not the header line, a kit or a bundle).
        // These may be left not Done at close-off: what was not fitted is asked about (back order or cancel).
        private static bool IsOrderItemLine(JobCardLine x, long? hdrSbca)
        {
            return (x.SBCALineID ?? 0) != 0 && x.SBCALineID != hdrSbca && (x.LineType ?? 0) == 0
                && x.isKit != true && x.isKitLine != true && x.isBundle != true && x.isBundleLine != true;
        }

        // Full-order job card: what was fitted of each of the order's item lines, by Sage line id.
        // Not ticked Done, or added in Sage after the job card was made = 0 fitted.
        private static Dictionary<long, decimal> FittedByOrderLine(List<DocLine> orderLines, List<JobCardLine> jcl, long? hdrSbca)
        {
            var fitted = new Dictionary<long, decimal>();
            foreach (var dl in orderLines.Where(x => x.SBCALineID != 0 && x.SBCALineID != hdrSbca && (x.LineType ?? 0) == 0))
            {
                var onCard = jcl.Where(x => x.SBCALineID == dl.SBCALineID).ToList();
                if (onCard.Any(x => !IsOrderItemLine(x, hdrSbca))) continue;   // a kit or bundle: unchanged rules
                var jc = onCard.FirstOrDefault();
                fitted[dl.SBCALineID] = jc == null || !jc.PickComplete ? 0m : (jc.LinePickQty ?? jc.Quantity ?? 0m);
            }
            return fitted;
        }

        // Job card that matches the sales order, still open, order not yet updated to Sage.
        private bool NeedsOrderRefresh()
        {
            long jcid, docId;
            if (!long.TryParse(lblJCid.Text, out jcid) || !long.TryParse(lblDocID.Text, out docId)) return false;
            using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
            {
                if (JobCardHide.HeaderLineId(_db, CurrentUser.CoID, jcid) == null) return false;
                var dh = _db.DocHeaders.FirstOrDefault(x => x.CompanyID == CurrentUser.CoID && x.DocID == docId);
                return dh != null && dh.Active == true && dh.Complete != true;
            }
        }

        // Brings the job card's lines into line with the sales order as it is in Sage now: lines added
        // there are added here, lines removed there are removed here, quantities and descriptions follow.
        // A line whose item changed (or a kit whose quantity changed) is rebuilt from the order.
        // A line removed or changed in Sage that is already ticked Done (stock drawn) stays, and the user is told.
        private async System.Threading.Tasks.Task RefreshFromOrder()
        {
            long jcid = Convert.ToInt64(lblJCid.Text), docId = Convert.ToInt64(lblDocID.Text);
            string pull = await new ApiUrlCall().LoadSOLines(docId, CurrentUser);
            if (pull != "ok") return;   // Sage did not return the order: leave the job card as it is
            var keptDone = new List<string>();
            using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
            {
                var order = _db.DocLines.Where(x => x.DocID == docId && x.SBCALineID != 0).OrderBy(x => x.LineID).ToList();
                var all = _db.JobCardLines.Where(x => x.JCID == jcid).OrderBy(x => x.LineID).ToList();
                var card = all.Where(x => (x.SBCALineID ?? 0) != 0).ToList();
                foreach (var cl in card)
                {
                    // A kit line is created ticked (PickComplete); it counts as Done only once something was drawn.
                    var comps = cl.isKit == true ? KitComponents(all, cl) : new List<JobCardLine>();
                    bool done = cl.ItemTransLineID != null || (cl.isKit != true && cl.PickComplete)
                                || comps.Any(c => c.PickComplete || c.ItemTransLineID != null);
                    var ol = order.FirstOrDefault(x => x.SBCALineID == cl.SBCALineID);
                    bool rebuild = ol != null && (cl.SelectionId != ol.SelectionId || (cl.isKit == true && cl.Quantity != ol.Quantity));
                    if (ol == null || rebuild)
                    {
                        if (done) { keptDone.Add(cl.ItemDescription ?? cl.ItemCode); continue; }
                        _db.JobCardLines.RemoveRange(comps);
                        _db.JobCardLines.Remove(cl);
                        _db.SaveChanges();
                        if (rebuild) AddOrderLine(_db, jcid, docId, ol);
                    }
                    else
                    {
                        cl.Quantity = ol.Quantity;
                        cl.ItemDescription = ol.ItemDescription;
                    }
                }
                foreach (var ol in order.Where(o => !card.Any(c => c.SBCALineID == o.SBCALineID)))
                    AddOrderLine(_db, jcid, docId, ol);
                _db.SaveChanges();
            }
            if (keptDone.Count > 0)
                ShowMessage(this, EventArgs.Empty, System.Web.HttpUtility.JavaScriptStringEncode(
                    "Changed or removed on the Sales Order but already ticked Done on this job card: " + string.Join(", ", keptDone)
                    + ". Untick it here to take the change, or put it back on the order."));
        }

        // A kit line's component lines: added straight after it (Create Job Card and AddOrderLine), no Sage id.
        private static List<JobCardLine> KitComponents(List<JobCardLine> allByLineId, JobCardLine kit)
        {
            return allByLineId.SkipWhile(x => x.LineID != kit.LineID).Skip(1)
                              .TakeWhile(x => x.isKitLine == true && (x.SBCALineID ?? 0) == 0).ToList();
        }

        // One order line onto the job card, the same way Create Job Card copies it (kits with their components).
        private void AddOrderLine(SBMSEntities _db, long jcid, long docId, DocLine Ln)
        {
            // Two people opening the card at once: the other one may have added it already.
            if (_db.JobCardLines.Any(x => x.JCID == jcid && x.SBCALineID == Ln.SBCALineID)) return;
            JobCardLine Jcl = new JobCardLine();
            Jcl.JCID = jcid;
            Jcl.SelectionId = Ln.SelectionId;
            Jcl.ItemCode = Ln.ItemCode;
            Jcl.ItemDescription = Ln.ItemDescription;
            Jcl.LinePickDate = _db.DocHeaders.Where(x => x.DocID == docId).Select(x => x.DueDelDate).FirstOrDefault();
            Jcl.SBCALineID = Ln.SBCALineID;
            var bc = _db.ItemBarCodeLinks.Where(x => x.ItemID == Ln.SelectionId).FirstOrDefault();
            if (bc != null) Jcl.BarCode = bc.BarCode;
            Jcl.Unit = Ln.Unit;
            Jcl.UnitPriceExclusive = Ln.UnitPriceExclusive;
            Jcl.UnitPriceInclusive = Ln.UnitPriceInclusive;
            Jcl.DiscountPercentage = Ln.DiscountPercentage;
            Jcl.TaxPercentage = Ln.TaxPercentage;
            Jcl.LineTaxTypeID = Ln.LineTaxTypeID;
            Jcl.Exclusive = Ln.Exclusive;
            Jcl.Discount = Ln.Discount;
            Jcl.Tax = Ln.Tax;
            Jcl.Total = Ln.Total;
            Jcl.Quantity = Ln.Quantity;
            Jcl.Comments = Ln.Comments;
            Jcl.UnitCost = Ln.UnitCost;
            Jcl.isBundle = false;
            Jcl.isBundleLine = false;
            Jcl.CompanyID = CurrentUser.CoID;
            Jcl.LineType = Ln.LineType;
            Jcl.IsLotTracked = false;
            if (Ln.LineType == 1) Jcl.LineType = 2;
            var ThisItem = _db.ItemsMasters.Where(x => x.CompanyID == CurrentUser.CoID && x.ID == Ln.SelectionId).FirstOrDefault();
            if (ThisItem != null)
            {
                Jcl.Physical = ThisItem.Physical;
                Jcl.isKit = ThisItem.IsFromKit;
                Jcl.isKitLine = ThisItem.IsKitComponent;
                Jcl.IsLotTracked = ThisItem.IsLotTracked;
                Jcl.LineType = ThisItem.IsFromKit == true ? 3 : 0;
                if (ThisItem.IsFromKit == true)
                {
                    var Store = _db.GetItemLinkedStores(CurrentUser.CoID, Jcl.SelectionId).ToList().FirstOrDefault();
                    if (Store != null) Jcl.StoreCodeFrom = Store.StoreCode.ToString();
                    Jcl.PickComplete = true;
                }
            }
            else
            {
                Jcl.Physical = false;
                Jcl.isKit = false;
                Jcl.isKitLine = false;
            }
            _db.JobCardLines.Add(Jcl);
            _db.SaveChanges();   // the kit line before its components, as Create Job Card does
            if (ThisItem != null && ThisItem.IsFromKit == true)
            {
                    foreach (var KitL in _db.GetKitLinesFromKitCode(Ln.ItemCode, CurrentUser.CoID).Where(x => x.ItemID != null && x.ItemID > 0 && x.FGQty > 0).ToList())
                    {
                        JobCardLine JclL = new JobCardLine();
                        JclL.JCID = jcid;
                        JclL.LineType = 0;
                        JclL.SelectionId = (long)KitL.ItemID;
                        JclL.ItemCode = KitL.ItemCode;
                        JclL.ItemDescription = KitL.Description;
                        JclL.LinePickDate = Jcl.LinePickDate;
                        JclL.SBCALineID = 0;
                        var bcL = _db.ItemBarCodeLinks.Where(x => x.ItemID == KitL.ItemID).FirstOrDefault();
                        if (bcL != null) JclL.BarCode = bcL.BarCode;
                        JclL.Unit = KitL.Unit;
                        JclL.UnitPriceExclusive = 0;
                        JclL.UnitPriceInclusive = 0;
                        JclL.DiscountPercentage = 0;
                        JclL.TaxPercentage = 0;
                        JclL.LineTaxTypeID = 0;
                        JclL.Exclusive = 0;
                        JclL.Discount = 0;
                        JclL.Tax = 0;
                        JclL.Total = 0;
                        JclL.Quantity = Ln.Quantity * KitL.FGQty;
                        JclL.UnitCost = 0;
                        JclL.Comments = "";
                        JclL.isKit = false;
                        JclL.isKitLine = true;
                        JclL.isBundle = false;
                        JclL.isBundleLine = false;
                        JclL.CompanyID = CurrentUser.CoID;
                        JclL.IsLotTracked = KitL.IsLotTracked ?? false;
                        _db.JobCardLines.Add(JclL);
                    }
            }
        }

        protected void lbtnShortBO_Click(object sender, EventArgs e) { _shortChoice = "BO"; LbtnJCSave_Click(sender, e); }
        protected void lbtnShortCancel_Click(object sender, EventArgs e) { _shortChoice = "CX"; LbtnJCSave_Click(sender, e); }

        protected void LbtnJCSave_Click(object sender, EventArgs e)
        {
            long jcid = Convert.ToInt64(lblJCid.Text);
            var askLineIds = new HashSet<long>();   // full-order job card: order item lines, Done not required
            using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
            {
                long? hdr = JobCardHide.HeaderLineId(_db, CurrentUser.CoID, jcid);
                if (hdr != null)
                    askLineIds = new HashSet<long>(_db.JobCardLines.Where(x => x.JCID == jcid).ToList()
                                                      .Where(x => IsOrderItemLine(x, hdr)).Select(x => (long)x.LineID));
            }
            foreach (GridViewRow Grv in GridJCLines.Rows)
            {
                CheckBox chkComplete = (CheckBox)Grv.FindControl("chkCompl");
                TextBox txtDescription = (TextBox)Grv.FindControl("txtDescription");
                DropDownList DDItemCode = (DropDownList)Grv.FindControl("DDItemCode");

                if (chkComplete.Visible == true && DDItemCode.SelectedIndex >0)
                {
                    if (chkComplete.Checked == false
                        && !askLineIds.Contains(Convert.ToInt64(((LinkButton)Grv.FindControl("lbtnLineSave")).CommandArgument)))
                    {
                        ShowMessage(sender, EventArgs.Empty, txtDescription.Text + ": has not been maked as picked. Unable to continue");
                        return;
                    }
                }
            }
            using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
            {
                // get current jobcard lines
                var JCL = _db.JobCardLines.Where(x => x.JCID == jcid).OrderBy(x => x.LineID).ToList();
                // Full-order job card: order lines not fully fitted (also lines added in Sage after the job
                // card was made). Asked once before anything is saved: back order the rest, or cancel it.
                long? fullHdr = JobCardHide.HeaderLineId(_db, CurrentUser.CoID, jcid);
                long orderDocId = Convert.ToInt64(lblDocID.Text);
                var orderLines = fullHdr != null ? _db.DocLines.Where(x => x.DocID == orderDocId).ToList() : new List<DocLine>();
                var fitted = FittedByOrderLine(orderLines, JCL, fullHdr);
                var shortLines = orderLines.Where(x => fitted.ContainsKey(x.SBCALineID) && (x.Quantity ?? 0) - fitted[x.SBCALineID] > 0.0001m).ToList();
                if (shortLines.Count > 0 && _shortChoice == null)
                {
                    lblShortLines.Text = string.Join("<br/>", shortLines.Select(x =>
                        System.Web.HttpUtility.HtmlEncode((x.ItemCode ?? "") + " - " + (x.ItemDescription ?? "")) + ": ordered "
                        + (x.Quantity ?? 0).ToString("0.##") + ", fitted " + fitted[x.SBCALineID].ToString("0.##")));
                    ModalPopupExtender4.Show();
                    return;
                }
                // The order's service line (hidden from the grid) is the job itself: complete it here,
                // Use Qty = ordered qty, no stock movement. It flows to the Sage order as before.
                long? hdrSbca = JobCardHide.HeaderSbcaLineId(_db, CurrentUser.CoID, jcid, JCL.Select(x => x.SBCALineID ?? 0));
                var primaryLine = JCL.FirstOrDefault(x => hdrSbca != null && x.SBCALineID == hdrSbca);
                if (primaryLine != null)
                {
                    primaryLine.LinePickQty = primaryLine.Quantity;
                    primaryLine.PickComplete = true;
                    _db.SaveChanges();
                }
                // Full-order job card: the order's other non-stock lines (labour, GL lines) are
                // billed as ordered unless a Use Qty was typed. Without one they reached Sage with
                // no quantity: a service line was dropped from the order, a GL line failed the post.
                if (JobCardHide.HeaderLineId(_db, CurrentUser.CoID, jcid) != null)
                {
                    foreach (var ln in JCL.Where(x => (x.SBCALineID ?? 0) != 0 && x.Physical != true && x.LinePickQty == null
                                                      && (x.PickComplete || !IsOrderItemLine(x, hdrSbca))))   // not Done = not fitted
                        ln.LinePickQty = ln.Quantity;
                    _db.SaveChanges();
                }
                // for each jobcard line - ensure there is an item transaction for that item, moving stock between stores.
                foreach (var JCLn in JCL)
                {
                   if (JCLn.Quantity > 0 && JCLn.SelectionId != 0 && JCLn.isKit == true) 
                    { 
                    var ItemT = _db.ItemTransactions.Where(x => x.CompanyID == CurrentUser.CoID && x.DocumentID == jcid && x.ItemID == JCLn.SelectionId && x.TransactionType == "JC-Mf").FirstOrDefault();
                        if (ItemT == null)
                        {
                            // add a new item transaction - primarilly used for primary Kit Items
                            ItemTransaction ItemTrans = new ItemTransaction();
                            ItemTrans.CompanyID = CurrentUser.CoID;
                            ItemTrans.DocumentID = Convert.ToInt64(lblJCid.Text);
                            ItemTrans.TransactionType = "JC-Mf";
                            ItemTrans.ItemID = Convert.ToInt64(JCLn.SelectionId);
                            ItemTrans.ItemCode = JCLn.ItemCode ?? "";
                            ItemTrans.ItemDescription = JCLn.ItemDescription ?? "";
                            ItemTrans.Unit = JCLn.Unit;
                            ItemTrans.FromID = 0;
                            ItemTrans.ToID = _db.Stores.FirstOrDefault(x => x.CompanyID == CurrentUser.CoID && x.StoreCode == JCLn.StoreCodeFrom).StoreID;
                            ItemTrans.Qty = Convert.ToDecimal(JCLn.Quantity);   // produce the full kit quantity into stock (LinePickQty is unset on the kit header -> was posting 0)
                            ItemTrans.DocumentType = 7;
                            ItemTrans.ExchRate = 1;
                            // Cost basis = the kit item's average cost, never the selling price; a prior FG movement (if any) overrides below.
                            var fgItm = _db.ItemsMasters.FirstOrDefault(x => x.CompanyID == CurrentUser.CoID && x.ID == JCLn.SelectionId);
                            decimal fgCost = (decimal)(fgItm?.AverageCost ?? 0);
                            ItemTrans.PriceExclusive = fgCost;
                            ItemTrans.TotalUnitPriceExclInclAdd = fgCost;

                            decimal qoh;
                            if (JCLn.LotNumber != null)
                            {
                                if (!JCLn.LotNumber.ToLower().Contains("number") && JCLn.LotNumber.ToString() != "")
                                {
                                    var ItmT = _db.ItemTransactions.Where(x => x.CompanyID == CurrentUser.CoID && x.ItemID == JCLn.SelectionId && x.ToID == ItemTrans.ToID && x.LotNumber == JCLn.LotNumber).OrderByDescending(x => x.TrnID);
                                    if (ItmT != null)
                                    {
                                        qoh = ItmT.Sum(x => x.Qty) ?? 0;   // SUM over zero rows is NULL (first-ever movement); default to 0 instead of throwing
                                        var lastTrn = ItmT.OrderByDescending(x => x.TrnID).FirstOrDefault();
                                        if (lastTrn != null)
                                        {
                                            ItemTrans.PriceExclusive = lastTrn.PriceExclusive;
                                            ItemTrans.TotalUnitPriceExclInclAdd = lastTrn.TotalUnitPriceExclInclAdd;
                                        }
                                    }
                                    else
                                    {
                                        qoh = ItmT.Sum(x => x.Qty) ?? 0;   // SUM over zero rows is NULL (first-ever movement); default to 0 instead of throwing
                                        var lastTrn = ItmT.OrderByDescending(x => x.TrnID).FirstOrDefault();
                                        if (lastTrn != null)
                                        {
                                            ItemTrans.PriceExclusive = lastTrn.PriceExclusive;
                                            ItemTrans.TotalUnitPriceExclInclAdd = lastTrn.TotalUnitPriceExclInclAdd;
                                        }
                                    }
                                }
                                else
                                {
                                    var ItmT = _db.ItemTransactions.Where(x => x.CompanyID == CurrentUser.CoID && x.ItemID == JCLn.SelectionId && x.ToID == ItemTrans.ToID).OrderByDescending(x => x.TrnID);
                                    if (ItmT != null)
                                    {
                                        qoh = ItmT.Sum(x => x.Qty) ?? 0;   // SUM over zero rows is NULL (first-ever movement); default to 0 instead of throwing
                                        var lastTrn = ItmT.OrderByDescending(x => x.TrnID).FirstOrDefault();
                                        if (lastTrn != null)
                                        {
                                            ItemTrans.PriceExclusive = lastTrn.PriceExclusive;
                                            ItemTrans.TotalUnitPriceExclInclAdd = lastTrn.TotalUnitPriceExclInclAdd;
                                        }
                                    }
                                    else
                                    {
                                        qoh = ItmT.Sum(x => x.Qty) ?? 0;   // SUM over zero rows is NULL (first-ever movement); default to 0 instead of throwing
                                        var lastTrn = ItmT.OrderByDescending(x => x.TrnID).FirstOrDefault();
                                        if (lastTrn != null)
                                        {
                                            ItemTrans.PriceExclusive = lastTrn.PriceExclusive;
                                            ItemTrans.TotalUnitPriceExclInclAdd = lastTrn.TotalUnitPriceExclInclAdd;
                                        }
                                    }
                                }

                            }
                            else
                            {
                                var ItmT = _db.ItemTransactions.Where(x => x.CompanyID == CurrentUser.CoID && x.ItemID == JCLn.SelectionId && x.ToID == ItemTrans.ToID).OrderByDescending(x => x.TrnID);
                                if (ItmT != null)
                                {
                                    qoh = ItmT.Sum(x => x.Qty) ?? 0;   // SUM over zero rows is NULL (first-ever movement); default to 0 instead of throwing
                                    var lastTrn = ItmT.OrderByDescending(x => x.TrnID).FirstOrDefault();
                                    if (lastTrn != null)
                                    {
                                        ItemTrans.PriceExclusive = lastTrn.PriceExclusive;
                                        ItemTrans.TotalUnitPriceExclInclAdd = lastTrn.TotalUnitPriceExclInclAdd;
                                    }
                                }
                                else
                                {
                                    qoh = ItmT.Sum(x => x.Qty) ?? 0;   // SUM over zero rows is NULL (first-ever movement); default to 0 instead of throwing
                                    var lastTrn = ItmT.OrderByDescending(x => x.TrnID).FirstOrDefault();
                                    if (lastTrn != null)
                                    {
                                        ItemTrans.PriceExclusive = lastTrn.PriceExclusive;
                                        ItemTrans.TotalUnitPriceExclInclAdd = lastTrn.TotalUnitPriceExclInclAdd;
                                    }
                                }
                            }
                            // Roll the FG cost up from the kit recipe: cost of one kit = sum of (per-kit
                            // component qty x the component's average cost). Authoritative produced cost;
                            // overrides the last-row / item-average fallbacks above, never the selling price.
                            decimal kitRollup = 0;
                            foreach (var kl in _db.KitLines.Where(x => x.CompanyID == CurrentUser.CoID && x.KitCode == JCLn.ItemCode && x.ItemID != null).ToList())
                            {
                                decimal compAvg = (decimal)(_db.ItemsMasters.Where(x => x.CompanyID == CurrentUser.CoID && x.ID == kl.ItemID).Select(x => x.AverageCost).FirstOrDefault() ?? 0);
                                kitRollup += (decimal)(kl.FGQty ?? 0) * compAvg;
                            }
                            if (kitRollup > 0)
                            {
                                ItemTrans.PriceExclusive = kitRollup;
                                ItemTrans.TotalUnitPriceExclInclAdd = kitRollup;
                            }
                            ItemTrans.TransactionDate = DateTime.Now;
                            ItemTrans.ByRoleID = CurrentUser.RoleID; // roleid
                            ItemTrans.AdditionalCosts = 0;
                            ItemTrans.TotalLineValExcl = ItemTrans.TotalUnitPriceExclInclAdd * ItemTrans.Qty;
                            ItemTrans.TransactionReference = lblDocNum.Text;
                            ItemTrans.LotNumber = JCLn.LotNumber ?? "";
                            ItemTrans.StoreAvgCost = StoreCosting.ComputeMovement(_db, CurrentUser.CoID, (long)ItemTrans.ItemID, (long)ItemTrans.ToID, ItemTrans.Qty ?? 0, ItemTrans.TotalLineValExcl ?? 0, out var _v);
                            _db.ItemTransactions.Add(ItemTrans);
                            _db.SaveChanges();
                        }
                    }
                }
               

                ///////////////////

                long Docid = Convert.ToInt64(lblDocID.Text);
                // delete add lines not in SB
                var DelLines = _db.DocLines.Where(x => x.DocID == Docid && x.SBCALineID == 0).ToList();
                _db.DocLines.RemoveRange(DelLines);
                _db.SaveChanges();
              
                 var SODocLines = _db.DocLines.Where(x => x.DocID == Docid).AsQueryable();
                var docLineIDs = SODocLines.ToList().Select(d => d.SBCALineID).ToHashSet();
                var JCLInsert = JCL.Where(j=>j.ItemDescription != null && (j.SBCALineID == null || !docLineIDs.Contains((long)j.SBCALineID))
                                          && !(fullHdr != null && !j.PickComplete && IsOrderItemLine(j, fullHdr))).ToList();   // full-order: removed in Sage and not fitted = stays off
                var JCLUpdate = JCL.Where(j => j.SBCALineID != null && docLineIDs.Contains((long)j.SBCALineID)).ToList();
                foreach (var JCLine in JCLUpdate)
                {
                    var thisdocline = SODocLines.Where(x => x.SBCALineID == (long)JCLine.SBCALineID).FirstOrDefault();
                    thisdocline.LotNumber = (JCLine.LotNumber ?? "").ToString();
                    thisdocline.StoreCode = (JCLine.StoreCodeFrom ?? "").ToString();
                    decimal SOQty = (decimal)thisdocline.Quantity;
                    thisdocline.Quantity = JCLine.Quantity;
                    thisdocline.ReceiveQty = JCLine.LinePickQty;
                    thisdocline.QtyLeft = SOQty - JCLine.Quantity;
                    // Full-order job card: Sage gets what was fitted; the rest is back ordered or cancelled as chosen.
                    if (fitted.ContainsKey(thisdocline.SBCALineID))
                    {
                        decimal used = fitted[thisdocline.SBCALineID];
                        thisdocline.ReceiveQty = used;
                        thisdocline.QtyLeft = _shortChoice == "BO" ? Math.Max(0m, SOQty - used) : 0m;
                    }
                    thisdocline.isKit = JCLine.isKit ?? false;
                    thisdocline.isKitLine = JCLine.isKitLine ?? false;
                    thisdocline.isBundle = JCLine.isBundle ?? false;
                    thisdocline.isBundleLine =JCLine.isBundleLine ?? false;
                }
                // Full-order job card: order lines added in Sage after the job card was made (nothing fitted).
                foreach (var dl in orderLines.Where(x => fitted.ContainsKey(x.SBCALineID) && !JCL.Any(j => j.SBCALineID == x.SBCALineID)))
                {
                    dl.ReceiveQty = 0;
                    dl.QtyLeft = _shortChoice == "BO" ? (dl.Quantity ?? 0) : 0m;
                }
                _db.SaveChanges();
                foreach (var JCNLine in JCLInsert)
                {
                    DocLine newdocline = new DocLine();
                    newdocline.LotNumber = (JCNLine.LotNumber ?? "").ToString();
                    newdocline.StoreCode = (JCNLine.StoreCodeFrom ?? "").ToString();
                    newdocline.Quantity = JCNLine.Quantity;
                    newdocline.ReceiveQty = JCNLine.LinePickQty ?? JCNLine.Quantity;   // what was used (Use Qty), else the line qty
                    newdocline.ReceiveComplete = false;
                    newdocline.QtyLeft = 0;
                    newdocline.DocID = Docid;
                    newdocline.SelectionId = JCNLine.SelectionId;
                    newdocline.ItemCode = JCNLine.ItemCode;
                    newdocline.ItemDescription = JCNLine.ItemDescription;
                    newdocline.isKit = JCNLine.isKit ?? false;
                    newdocline.isKitLine = JCNLine.isKitLine ?? false;
                    newdocline.isBundle = JCNLine.isBundle ?? false;
                    newdocline.isBundleLine = JCNLine.isBundleLine ?? false;
                    newdocline.CompanyID = CurrentUser.CoID;
                    newdocline.Unit = JCNLine.Unit;
                    newdocline.LineTaxTypeID = JCNLine.LineTaxTypeID;
                    newdocline.LineType = JCNLine.LineType;

                    if (JCNLine.isKitLine != null && (bool)JCNLine.isKitLine)
                    {
                        newdocline.UnitPriceExclusive = 0;
                        newdocline.UnitPriceInclusive = 0;
                        newdocline.Total = 0;
                        newdocline.Tax = 0;
                        newdocline.Exclusive = 0;
                        newdocline.TaxPercentage = 0;
                        newdocline.DiscountPercentage = 0;
                        newdocline.Discount = 0;
                        newdocline.UnitCost = 0;
                        newdocline.ExchRate = 1;
                    }
                    else
                    {
                        newdocline.UnitPriceExclusive = JCNLine.UnitPriceExclusive;
                        newdocline.UnitPriceInclusive = JCNLine.UnitPriceInclusive;
                        newdocline.Total = JCNLine.Total;
                        newdocline.Tax = JCNLine.Tax;
                        newdocline.LineTaxTypeID = JCNLine.LineTaxTypeID;
                        newdocline.Exclusive = JCNLine.Exclusive;
                        newdocline.LineType = JCNLine.LineType;
                        newdocline.TaxPercentage = JCNLine.TaxPercentage;
                        newdocline.DiscountPercentage = JCNLine.DiscountPercentage;
                        newdocline.Discount = JCNLine.Discount;
                        newdocline.UnitCost = JCNLine.UnitCost;
                        newdocline.ExchRate = 1;
                    }
                    _db.DocLines.Add(newdocline);   
                }
                var Stat = _db.WorkStations.Where(ws => ws.CompanyID == CurrentUser.CoID).OrderByDescending(ws => ws.Seq).Select(ws => new { ws.Seq, ws.WSName, ws.WSID }).FirstOrDefault();
                var JCH = _db.JobCardsMasters.Where(x => x.CustomerID == CurrentUser.CoID && x.JCID == jcid).FirstOrDefault();
                JCH.JCWSID = Stat.WSID;
                JCH.JCStatus = Stat.WSName.ToString();
                MarkStarted(_db, jcid);   // closed off without being issued or ticked Done
                JCH.JCComplete = true;
                JCH.JCCompleteDate = DateTime.Now;
                var DocH = _db.DocHeaders.Where(x => x.CompanyID == CurrentUser.CoID && x.DocID == Docid).FirstOrDefault();
                DocH.Complete = true;
                DocH.CompBy = CurrentUser.RoleID;
                DocH.CompleteDate = DateTime.Today;
                
                decimal JCQty = 1;
                if (decimal.TryParse(txtJCQuantity.Text, out JCQty)) { }
                    var jobTransaction = new JobTransaction
                    { 
                    JCID = (int?)jcid,
                    MoveQty = JCQty,
                    RejectQty = 0,
                    MoveDate = DateTime.Now,
                    FromStationID = JCH.JCWSID,
                    ToStationID = Stat.WSID,
                    CompanyID = CurrentUser.CoID,
                    MoveBy = CurrentUser.RoleID
                    // Set other properties as needed
                };
                _db.JobTransactions.Add(jobTransaction);

                // get users linked to PS notifications
                var PSUsers = _db.RolesMasters.Where(x => x.CompanyID == CurrentUser.CoID && x.NotifyJCMove == true).ToList();
                if (PSUsers.Count > 0)
                {
                    foreach (var usr in PSUsers)
                    {
                        var Notif = new Notification
                        {
                            Message = JCH.JCNumber + " Moved to Process " + JCH.JCStatus.ToString(),
                            IsRead = false,
                            CreatedAt = DateTime.Now,
                            CompanyID = CurrentUser.CoID,
                            UserRoleID = usr.RoleID
                        };
                        _db.Notifications.Add(Notif);
                    }
                }
                _db.SaveChanges();

                // Job costing: what the job cost (all stock drawn, printed or hidden) and its GP,
                // saved on the order as picking slips do. Materials only. Never allowed to stop
                // the close-off.
                try
                {
                    decimal jobCost = JobCardHide.JobCost(_db, CurrentUser.CoID, jcid);
                    // Revenue = what the customer is billed. When this job card keeps its added lines
                    // internal they are never billed (cost only), so only the order's own lines count.
                    bool jobPrintsAll = JobCardHide.GetPrintAll(_db, CurrentUser.CoID, (int)jcid);
                    decimal jobValue = _db.DocLines.Where(x => x.DocID == Docid && (jobPrintsAll || x.SBCALineID != 0))
                                          .Sum(x => (decimal?)((x.Exclusive ?? 0) - (x.Discount ?? 0))) ?? 0m;
                    DocH.DocCost = jobCost;
                    DocH.DocGP = jobValue != 0 ? (jobValue - jobCost) / jobValue : 0m;
                    _db.SaveChanges();
                }
                catch { }

                // A kit or bundle added after the box was unticked: hiding is not supported for
                // those, so the job goes back to printing every line.
                try
                {
                    int jcInt = (int)jcid;
                    if (!JobCardHide.GetPrintAll(_db, CurrentUser.CoID, jcInt)
                        && JCL.Any(x => x.isKit == true || x.isKitLine == true || x.isBundle == true || x.isBundleLine == true))
                    {
                        JobCardHide.SetPrintAll(_db, CurrentUser.CoID, jcInt, true);
                    }
                }
                catch { }

                Response.Redirect("~/SalesOrder.aspx?docid=" + docguid.ToString() + "&autosave=" + CurrentUser.AutoUpdateSageSOs);
                //LbtnJCSave.Attributes.Add("style", "display:none");
                //LbtnSaveEdits.Attributes.Add("style", "display:none");
                //lbtnDelJC.Attributes.Add("style", "display:none");
                //BindGrid();
                //LoadHistory();
                //ShowMessage(sender, EventArgs.Empty,"Successfully closed off");
            }
        }

        // ── "Print all additional lines" ────────────────────────────────────────────────
        // Unticked = the lines ADDED on this job card are internal (Classes/JobCardHide.cs).
        // The setting is stored the moment the box changes; it does not wait for Save Edits.
        private const string PrintAllOn = "Every line goes onto the invoice and delivery note.";
        private const string PrintAllOff = "Lines added on this job card are internal: costed to the job, not shown to the customer.";

        private void LoadPrintAllLines()
        {
            int jc; long so;
            if (!int.TryParse(lblJCid.Text, out jc) || !long.TryParse(lblDocID.Text, out so)) return;
            using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
            {
                chkPrintAllLines.Checked = JobCardHide.GetPrintAll(_db, CurrentUser.CoID, jc);
                lblPrintAllHint.Text = chkPrintAllLines.Checked ? PrintAllOn : PrintAllOff;
                // Locked once the Sales Order has been updated to Sage (or anything was posted for it).
                var hdr = _db.DocHeaders.FirstOrDefault(x => x.CompanyID == CurrentUser.CoID && x.DocID == so);
                bool posted = (hdr != null && hdr.Active == false) || JobCardHide.AnyPosted(_db, CurrentUser.CoID, so);
                chkPrintAllLines.Enabled = !posted;
                if (posted) lblPrintAllHint.Text += " Locked: the Sales Order has been updated to Sage.";
                // Job card that matches the sales order: always prints every line - box locked on.
                if (JobCardHide.HeaderLineId(_db, CurrentUser.CoID, jc) != null)
                {
                    if (!chkPrintAllLines.Checked) JobCardHide.SetPrintAll(_db, CurrentUser.CoID, jc, true);
                    chkPrintAllLines.Checked = true;
                    chkPrintAllLines.Enabled = false;
                    lblPrintAllHint.Text = PrintAllOn;
                }
            }
        }

        protected void chkPrintAllLines_CheckedChanged(object sender, EventArgs e)
        {
            int jc = Convert.ToInt32(lblJCid.Text);
            long so = Convert.ToInt64(lblDocID.Text);
            using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
            {
                var hdr = _db.DocHeaders.FirstOrDefault(x => x.CompanyID == CurrentUser.CoID && x.DocID == so);
                if ((hdr != null && hdr.Active == false) || JobCardHide.AnyPosted(_db, CurrentUser.CoID, so))
                {
                    LoadPrintAllLines();
                    ShowMessage(sender, EventArgs.Empty, "This cannot be changed: the Sales Order has already been updated to Sage.");
                    return;
                }
                if (JobCardHide.HeaderLineId(_db, CurrentUser.CoID, jc) != null) { LoadPrintAllLines(); return; }   // matches the sales order: always on
                if (!chkPrintAllLines.Checked)
                {
                    // Kits and bundles have their own stock mechanism; hiding their lines is not supported.
                    bool hasKit = _db.JobCardLines.Any(x => x.JCID == jc
                        && (x.isKit == true || x.isKitLine == true || x.isBundle == true || x.isBundleLine == true));
                    if (hasKit)
                    {
                        chkPrintAllLines.Checked = true;
                        lblPrintAllHint.Text = PrintAllOn;
                        ShowMessage(sender, EventArgs.Empty, "This job card contains a kit or bundle, so all lines must be printed.");
                        return;
                    }
                }
                try
                {
                    JobCardHide.SetPrintAll(_db, CurrentUser.CoID, jc, chkPrintAllLines.Checked);
                    lblPrintAllHint.Text = chkPrintAllLines.Checked ? PrintAllOn : PrintAllOff;
                }
                catch
                {
                    chkPrintAllLines.Checked = true;
                    lblPrintAllHint.Text = PrintAllOn;
                    ShowMessage(sender, EventArgs.Empty, "Not saved. Run Add_JobCardHideLines.sql on this database first.");
                }
            }
        }

        protected void LbtnSaveEdits_Click(object sender, EventArgs e)
        {
            long Docid = Convert.ToInt64(lblDocID.Text);
            int thisJcID = Convert.ToInt32(lblJCid.Text);

            using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
            {     
                if (DDeliveryBy.SelectedIndex > 0)
                {
                    var DocH = _db.DocHeaders.Where(x => x.CompanyID == CurrentUser.CoID && x.DocID == Docid).FirstOrDefault();
                    DocH.DeliveryBy = DDeliveryBy.Text.ToString().Trim().Replace("'", "''");
                }
                var thisJC = _db.JobCardsMasters.Where(x => x.JCID == thisJcID).FirstOrDefault();
                if (thisJC != null)
                {
                    thisJC.JCSummary = (txtJobCardSummary.Text ?? "").ToString().Trim().Replace("'", "''");
                    thisJC.JCQtyOfItems = Convert.ToDecimal(txtJCQuantity.Text);
                    thisJC.JCWorkMessage = (txtWMsg.Text ?? "").ToString().Trim().Replace("'", "''");
                    thisJC.JCPackMessage = (txtPMsg.Text ?? "").ToString().Trim().Replace("'", "''");
                    thisJC.JCDeliveryMessage = (txtDMsg.Text ?? "").ToString().Trim().Replace("'", "''");
                    _db.SaveChanges();
                }
            }
            ShowMessage(sender, EventArgs.Empty, "Successfully Saved");
        }

        protected void DDStore_SelectedIndexChanged(object sender, EventArgs e)
        {
            DropDownList ddl = (DropDownList)sender;
            GridViewRow row = (GridViewRow)ddl.NamingContainer;
            DropDownList DDStore = (DropDownList)row.FindControl("DDStore");
            DropDownList DDItemCode = (DropDownList)row.FindControl("DDItemCode");
            DropDownList DDlotNum = (DropDownList)row.FindControl("DDlotNum");
            LinkButton lbtnLineSave = (LinkButton)row.FindControl("lbtnLineSave");
            DropDownList DDItemType = (DropDownList)row.FindControl("DDItemType");

            string StoreCode = DDStore.SelectedValue.ToString();
            long ItemID = Convert.ToInt64(DDItemCode.SelectedValue.ToString());
            long ThisLineID = Convert.ToInt64(lbtnLineSave.CommandArgument);
            using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
            {
                // check if item is lot tracked
                bool istracked = (bool)_db.ItemsMasters.FirstOrDefault(x => x.CompanyID == CurrentUser.CoID && x.ID == ItemID).IsLotTracked;
                if (istracked == true)
                {
                    PopulateDDLotNumbers(row, StoreCode, ItemID);
                    DDlotNum.Enabled = true;
                }
                else
                {
                    DDlotNum.Items.Clear();
                }

                // update existing line
                var NewJCLine = _db.JobCardLines.Where(x => x.LineID == ThisLineID).FirstOrDefault();
                NewJCLine.ItemCode = DDItemCode.SelectedItem.Text.Split(new string[] { "->" }, StringSplitOptions.None)[0].ToString().Trim();
                NewJCLine.SelectionId = Convert.ToInt64(DDItemCode.SelectedItem.Value.ToString());
                NewJCLine.StoreCodeFrom = DDStore.SelectedValue.ToString();
                NewJCLine.IsLotTracked = istracked;
               
                int LType = 0;
                if (Convert.ToInt32(DDItemType.SelectedValue) == 0 || Convert.ToInt32(DDItemType.SelectedValue) == 1 || Convert.ToInt32(DDItemType.SelectedValue) == 3)
                {
                    LType = 0;
                }
                else if (Convert.ToInt32(DDItemType.SelectedValue) == 2)
                {
                    LType = 1;
                }
                else if (Convert.ToInt32(DDItemType.SelectedValue) == 6)
                {
                    LType = 6;
                }
                NewJCLine.LineType = LType;

                if (DDlotNum.Items.Count >1 && !DDlotNum.SelectedItem.Value.ToLower().Contains("number"))
                {
                    NewJCLine.LotNumber = DDlotNum.SelectedValue.ToString();
                }
                _db.SaveChanges();
            }
        }

        private void PopulateDDLotNumbers(GridViewRow row, string StCode, long ItemID )
        {
            if (StCode != "0")
            { 
            DropDownList DDlotNum = (DropDownList)row.FindControl("DDlotNum");
                // Example LINQ query based on itemType
                using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
                {
                    var LotNums = _ActiveLotNums.Where(x => x.ItemId == ItemID && x.StoreCode == StCode).ToList();
                    var lotNumList = new List<LotNumList>();
                    foreach (var lot in LotNums)
                    {
                        lotNumList.Add(new LotNumList
                        {
                            LotNum = lot.LotNumber,
                            LotDisplay = lot.LotNumber + " (" + lot.QtyHandToStore.ToString("N2") + ")"
                        });
                    }
                    DDlotNum.DataSource = lotNumList.ToList();
                    DDlotNum.DataValueField = "LotNum";
                    DDlotNum.DataTextField = "LotDisplay";
                    DDlotNum.DataBind();
                    if (lotNumList.Count > 0) DDlotNum.Items.Insert(0, "- Lot Number - ");
                }
            }
        }

        private class LotNumList
        {
           public string LotNum { get; set; }
            public string LotDisplay { get; set; }
        }

        private class ItemsList
        {
            public long ItemID { get; set; }
            public string ItemCode { get; set; }
            public string ItemDescr { get; set; }
        }
        protected void lbtnHist_Click(object sender, EventArgs e)
        {
            Response.Redirect("~/JobTrackingHistory.aspx?jobid=" + lblJCid.Text);
        }

        private void LoadDelivBy()
        {
            using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
            {
                var DelBy = _db.DelivMethods.Where(x => x.CompanyID == CoID && x.DelActive == true).OrderBy(x=>x.DelivMethod1).ToList();
                DDeliveryBy.DataSource = DelBy;
                DDeliveryBy.DataTextField = "DelivMethod1";
                DDeliveryBy.DataBind();
                DDeliveryBy.Items.Insert(0, "- Delivery - ");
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

        protected void lbtnPrintJC_Click(object sender, EventArgs e)
        {
            // create .pdf
            CreatePDF();
            Response.Redirect($"~/ViewPDF.aspx?doc=" + CurrentUser.UserGuiD.ToString() + "\\JC_" + lblDocNum.Text, false);
        }

        private void CreatePDF()
        {
            string filepath = string.Empty, fname = string.Empty;
            var regfont = FontFactory.GetFont(Server.MapPath("~/fonts/Roboto-Regular.ttf"), 10, BaseColor.BLACK);
            var regfontB = FontFactory.GetFont(Server.MapPath("~/fonts/Roboto-Regular.ttf"), 10, Font.BOLD, BaseColor.BLACK);
            var regfontS = FontFactory.GetFont(Server.MapPath("~/fonts/Roboto-Regular.ttf"), 8, BaseColor.BLACK);
            var medfont = FontFactory.GetFont(Server.MapPath("~/fonts/Roboto-Regular.ttf"), 11, BaseColor.BLACK);
            var headfont = FontFactory.GetFont(Server.MapPath("~/fonts/Roboto-Regular.ttf"), 18, BaseColor.BLACK);
            docid = Convert.ToInt64(lblJCid.Text);
            Guid DocGuid = Guid.Parse(docguid);
            using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
            {
                var JC = _db.JobCardsMasters.Where(x => x.CustomerID == CurrentUser.CoID && x.JCID == docid).FirstOrDefault();
                var DH = _db.DocHeaders.Where(x => x.DocGUID == DocGuid).FirstOrDefault();
                if (JC != null)
                {
                    iTextSharp.text.Document doc = new iTextSharp.text.Document(iTextSharp.text.PageSize.A4, 40, 40, 40, 40);

                    try
                    {
                        if (!Directory.Exists(Server.MapPath($"~\\PDFs\\" + CurrentUser.UserGuiD.ToString())))
                        {
                            Directory.CreateDirectory(Server.MapPath($"~\\PDFs\\" + CurrentUser.UserGuiD.ToString()));
                        }
                        filepath = Server.MapPath($"~\\PDFs\\" + CurrentUser.UserGuiD.ToString() + "\\JC_" + lblDocNum.Text + ".PDF");
                        if (File.Exists(filepath))
                        {
                            File.Delete(filepath);
                        }
                        if (File.Exists(filepath))
                        {
                            File.Delete(filepath);
                        }
                        PdfWriter writer = PdfWriter.GetInstance(doc, new FileStream(filepath, FileMode.Create));
                        writer.SetPdfVersion(PdfWriter.PDF_VERSION_1_7);
                        writer.SetFullCompression();
                        writer.PageEvent = new PDFFooter();
                    }
                    catch { }
                    doc.Open();
                    doc.SetMargins(28f, 28f, 100f, 80f);

                    #region Headerinfo
                    PdfPTable table = new PdfPTable(3);
                    PdfPCell cell;
                    table.SetWidths(new int[] { 150, 285, 150 });
                    table.TotalWidth = doc.PageSize.Width - 80;
                    table.LockedWidth = true;
                    iTextSharp.text.Image gif;
                    string imgpath = Server.MapPath("~/images/CoImages/" + CurrentUser.CoID + ".png");
                    if (File.Exists(imgpath))
                    {
                        gif = iTextSharp.text.Image.GetInstance(imgpath);
                        gif.ScaleToFit(170.0F, 65.0F);
                    }
                    else
                    {
                        gif = null;
                    }

                    try
                    {
                        cell = new PdfPCell(gif);
                    }
                    catch
                    {
                        cell = new PdfPCell(new Phrase(""));
                    }
                    cell.Border = 0;
                    cell.HorizontalAlignment = 0;
                    cell.Rowspan = 5;
                    table.AddCell(cell);

                    cell = new PdfPCell(new Phrase("Job Card #", headfont));
                    cell.Border = 0;
                    cell.HorizontalAlignment = 2;
                    table.AddCell(cell);

                    cell = new PdfPCell(new Phrase(JC.JCNumber, headfont));
                    cell.Border = 0;
                    cell.HorizontalAlignment = 2;
                    table.AddCell(cell);

                    cell = new PdfPCell(new Phrase("Customer:", medfont));
                    cell.Border = 0;
                    cell.HorizontalAlignment = 2;
                    table.AddCell(cell);

                    cell = new PdfPCell(new Phrase((DH.CustSupName ?? "").ToString(), medfont));
                    cell.Border = 0;
                    cell.HorizontalAlignment = 2;
                    table.AddCell(cell);

                    cell = new PdfPCell(new Phrase("Sales Rep:", medfont));
                    cell.Border = 0;
                    cell.HorizontalAlignment = 2;
                    table.AddCell(cell);

                    cell = new PdfPCell(new Phrase((DH.SalesRepName ?? "").ToString(), medfont));
                    cell.Border = 0;
                    cell.HorizontalAlignment = 2;
                    table.AddCell(cell);

                    cell = new PdfPCell(new Phrase("Due Date:", medfont));
                    cell.Border = 0;
                    cell.HorizontalAlignment = 2;
                    table.AddCell(cell);

                    cell = new PdfPCell(new Phrase(Convert.ToDateTime(DH.DueDelDate).ToString("dd MMM yyyy"), medfont));
                    cell.Border = 0;
                    cell.HorizontalAlignment = 2;
                    table.AddCell(cell);

                    cell = new PdfPCell(new Phrase("Delivery:", medfont));
                    cell.Border = 0;
                    cell.HorizontalAlignment = 2;
                    table.AddCell(cell);

                    cell = new PdfPCell(new Phrase((DH.DeliveryBy ?? "").ToString(), medfont));
                    cell.Border = 0;
                    cell.HorizontalAlignment = 2;
                    table.AddCell(cell);

                    doc.Add(table);
                    #endregion

                    #region messages
                    PdfPTable tableM = new PdfPTable(3);
                    PdfPCell cellM;
                    tableM.SpacingBefore = 15f;
                    tableM.TotalWidth = doc.PageSize.Width - 80;
                    tableM.LockedWidth = true;

                    cellM = new PdfPCell(new Phrase("Job Card Note:- " + Environment.NewLine + (JC.JCWorkMessage ?? "").ToString(), regfont));
                    cellM.HorizontalAlignment = 0;
                    cellM.FixedHeight = 80f; ;
                    tableM.AddCell(cellM);

                    cellM = new PdfPCell(new Phrase("Packing Notes:- " + Environment.NewLine + (JC.JCPackMessage ?? "").ToString(), regfont));
                    cellM.HorizontalAlignment = 0;
                    cellM.FixedHeight = 60f; ;
                    tableM.AddCell(cellM);

                    cellM = new PdfPCell(new Phrase("Delivery Notes:- " + Environment.NewLine  + (JC.JCDeliveryMessage ?? "").ToString(), regfont));
                    cellM.HorizontalAlignment = 0;
                    cellM.FixedHeight = 60f; ;
                    tableM.AddCell(cellM);

                    doc.Add(tableM);
                    #endregion


                    #region HeaderRow
                    // Columns follow the company set-up: Bar Code only when UseBarcodes, Lot Number only when
                    // lot tracking is on. Item Code is 1.5x its old width; the lines table font is 9pt.
                    bool showLot = false;   // job cards take untracked items only - never a Lot column
                    bool showBc = _db.CompanyMasters.Where(x => x.SBCACoID == CurrentUser.CoID).Select(x => x.UseBarcodes).FirstOrDefault();
                    var tblfont = FontFactory.GetFont(Server.MapPath("~/fonts/Roboto-Regular.ttf"), 9, BaseColor.BLACK);
                    var colWidths = new List<int> { 75, 130 };
                    if (showBc) colWidths.Add(70);
                    colWidths.AddRange(new[] { 25, 30 });
                    if (showLot) colWidths.Add(70);
                    colWidths.AddRange(new[] { 40, 40, 50 });
                    PdfPTable table4 = new PdfPTable(colWidths.Count);
                    PdfPCell cell4;
                    table4.SpacingBefore = 15f;
                    table4.SetWidths(colWidths.ToArray());
                    table4.TotalWidth = doc.PageSize.Width - 80;
                    table4.LockedWidth = true;

                    cell4 = new PdfPCell(new Phrase("Code", tblfont));
                    cell4.HorizontalAlignment = 0;
                    cell4.FixedHeight = 20f; ;
                    cell4.BackgroundColor = BaseColor.LIGHT_GRAY;
                    cell4.BorderColor = new BaseColor(211, 211, 211);
                    table4.AddCell(cell4);

                    cell4 = new PdfPCell(new Phrase("Description", tblfont));
                    cell4.HorizontalAlignment = 1;
                    cell4.BackgroundColor = BaseColor.LIGHT_GRAY;
                    cell4.BorderColor = new BaseColor(211, 211, 211);
                    table4.AddCell(cell4);

                    if (showBc)
                    {
                    cell4 = new PdfPCell(new Phrase("Bar Code", tblfont));
                    cell4.HorizontalAlignment = 1;
                    cell4.BackgroundColor = BaseColor.LIGHT_GRAY;
                    cell4.BorderColor = new BaseColor(211, 211, 211);
                    table4.AddCell(cell4);
                    }

                    cell4 = new PdfPCell(new Phrase("Unit", tblfont));
                    cell4.HorizontalAlignment = 1;
                    cell4.BackgroundColor = BaseColor.LIGHT_GRAY;
                    cell4.BorderColor = new BaseColor(211, 211, 211);
                    table4.AddCell(cell4);

                    cell4 = new PdfPCell(new Phrase("Store", tblfont));
                    cell4.HorizontalAlignment = 1;
                    cell4.BackgroundColor = BaseColor.LIGHT_GRAY;
                    cell4.BorderColor = new BaseColor(211, 211, 211);
                    table4.AddCell(cell4);

                    if (showLot)
                    {
                    cell4 = new PdfPCell(new Phrase("Lot Number", tblfont));
                    cell4.HorizontalAlignment = 1;
                    cell4.BackgroundColor = BaseColor.LIGHT_GRAY;
                    cell4.BorderColor = new BaseColor(211, 211, 211);
                    table4.AddCell(cell4);
                    }

                    cell4 = new PdfPCell(new Phrase("Qty", tblfont));
                    cell4.HorizontalAlignment = 1;
                    cell4.BackgroundColor = BaseColor.LIGHT_GRAY;
                    cell4.BorderColor = new BaseColor(211, 211, 211);
                    table4.AddCell(cell4);

                    cell4 = new PdfPCell(new Phrase("Use Qty", tblfont));
                    cell4.HorizontalAlignment = 1;
                    cell4.BackgroundColor = BaseColor.LIGHT_GRAY;
                    cell4.BorderColor = new BaseColor(211, 211, 211);
                    table4.AddCell(cell4);

                    cell4 = new PdfPCell(new Phrase("Complete", tblfont));
                    cell4.HorizontalAlignment = 1;
                    cell4.BackgroundColor = BaseColor.LIGHT_GRAY;
                    cell4.BorderColor = new BaseColor(211, 211, 211);
                    table4.AddCell(cell4);

                    #endregion

                    var DocLines = _db.JobCardLines.Where(x => x.JCID == JC.JCID).OrderBy(x => x.LineID).ToList();
                    int DLCount = DocLines.Count();
                    foreach (var DL in DocLines)
                    {
                        cell4 = new PdfPCell(new Phrase(DL.ItemCode ?? "", tblfont));
                        cell4.HorizontalAlignment = 0;
                        cell4.MinimumHeight = 20f;   // not FixedHeight: a long item code wraps and the row grows
                        cell4.VerticalAlignment = Element.ALIGN_MIDDLE;
                        cell4.BorderColor = new BaseColor(211, 211, 211);  // RGB values for light gray
                        table4.AddCell(cell4);

                        cell4 = new PdfPCell(new Phrase(DL.ItemDescription ?? "", tblfont));
                        cell4.HorizontalAlignment = 0;
                        cell4.VerticalAlignment = Element.ALIGN_MIDDLE;
                        cell4.BorderColor = new BaseColor(211, 211, 211);  // RGB values for light gray
                        table4.AddCell(cell4);

                    if (showBc)
                    {
                        cell4 = new PdfPCell(new Phrase(DL.BarCode ?? "", tblfont));
                        cell4.HorizontalAlignment = 1;
                        cell4.VerticalAlignment = Element.ALIGN_MIDDLE;
                        cell4.BorderColor = new BaseColor(211, 211, 211);  // RGB values for light gray
                        table4.AddCell(cell4);
                    }

                        cell4 = new PdfPCell(new Phrase(DL.Unit ?? "", tblfont));
                        cell4.HorizontalAlignment = 1;
                        cell4.VerticalAlignment = Element.ALIGN_MIDDLE;
                        cell4.BorderColor = new BaseColor(211, 211, 211);  // RGB values for light gray
                        table4.AddCell(cell4);

                        cell4 = new PdfPCell(new Phrase(DL.StoreCodeFrom ?? "", tblfont));
                        cell4.HorizontalAlignment = 1;
                        cell4.VerticalAlignment = Element.ALIGN_MIDDLE;
                        cell4.BorderColor = new BaseColor(211, 211, 211);  // RGB values for light gray
                        table4.AddCell(cell4);

                    if (showLot)
                    {
                        cell4 = new PdfPCell(new Phrase(DL.LotNumber ?? "", tblfont));
                        cell4.HorizontalAlignment = 1;
                        cell4.VerticalAlignment = Element.ALIGN_MIDDLE;
                        cell4.BorderColor = new BaseColor(211, 211, 211);  // RGB values for light gray
                        table4.AddCell(cell4);
                    }

                        string dnp = string.Empty;
                        decimal jcqty = Convert.ToDecimal(DL.Quantity);
                        if (jcqty > 0)
                        {
                            cell4 = new PdfPCell(new Phrase(Convert.ToDecimal(ApiUrlCall.NumberToDecimal(jcqty.ToString(), CurrentUser.CompanyDecPlaces)).ToString(), tblfont));
                        }
                        else
                        {
                            cell4 = new PdfPCell(new Phrase("", tblfont));
                        }
                        
                        if (DL.isBundle != null)
                        {
                            if ((bool)DL.isBundle)
                            {
                                Chunk chunk = new Chunk(DL.Quantity.ToString(), regfontS);
                                // Set the Chunk to have a strikethrough
                                chunk.SetUnderline(0.5f, 2f);  // The first parameter is the thickness, the second is the position
                                // Add the Chunk to a Phrase
                                Phrase phrase = new Phrase(chunk);
                                // Create a PdfPCell with the Phrase
                                cell4 = new PdfPCell(phrase);
                                dnp = "Bundle";
                            }
                        }
                        if (DL.isKit != null)
                        {
                            if ((bool)DL.isKit)
                            {
                                Chunk chunk = new Chunk(DL.Quantity.ToString(), regfontS);
                                // Set the Chunk to have a strikethrough
                                chunk.SetUnderline(0.5f, 2f);  // The first parameter is the thickness, the second is the position
                                                               // Add the Chunk to a Phrase
                                Phrase phrase = new Phrase(chunk);
                                // Create a PdfPCell with the Phrase
                                cell4 = new PdfPCell(phrase);
                                dnp = "Flexi- Kit";
                            }
                        }
                        cell4.HorizontalAlignment = 1;
                        cell4.VerticalAlignment = Element.ALIGN_MIDDLE;
                        cell4.BorderColor = new BaseColor(211, 211, 211);  // RGB values for light gray
                        table4.AddCell(cell4);


                        decimal jcUseqty = Convert.ToDecimal(DL.LinePickQty);
                        if (jcUseqty > 0)
                        {
                            cell4 = new PdfPCell(new Phrase(Convert.ToDecimal(ApiUrlCall.NumberToDecimal(jcUseqty.ToString(), CurrentUser.CompanyDecPlaces)).ToString(), tblfont));
                        }
                        else
                        {
                            cell4 = new PdfPCell(new Phrase("", tblfont));
                        }
                        cell4.HorizontalAlignment = 1;
                        cell4.VerticalAlignment = Element.ALIGN_MIDDLE;
                        cell4.BorderColor = new BaseColor(211, 211, 211);  // RGB values for light gray
                        table4.AddCell(cell4);

                        cell4 = new PdfPCell(new Phrase(dnp, tblfont));
                        cell4.BorderColor = new BaseColor(211, 211, 211);  // RGB values for light gray
                        table4.AddCell(cell4);

                    }

                    if (DLCount < 20)
                    {
                        do
                        {
                            for (int fc = 0; fc < colWidths.Count; fc++)
                            {
                                cell4 = new PdfPCell(new Phrase("", tblfont));
                                if (fc == 0) cell4.FixedHeight = 25f;
                                cell4.BorderColor = BaseColor.LIGHT_GRAY;
                                table4.AddCell(cell4);
                            }
                            DLCount++;
                        } while (DLCount < 20);
                    }
                    doc.Add(table4);

                    doc.AddTitle("Job Card: ");
                    //doc.AddSubject("Classroom Review Instrument");
                    doc.AddAuthor("Data Fusion");
                    doc.Close();

                }
            }
        }

        protected void lbtnOKBundle_Click(object sender, EventArgs e)
        {
            int bundqty = Convert.ToInt16(txtBundleCount.Text);
            string bundcode = lblBundleCode.Text;

            using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
            {
                long Jcid = Convert.ToInt64(lblJCid.Text);
                if (JobCardHide.HeaderLineId(_db, CurrentUser.CoID, Jcid) != null) { ShowMessage(sender, EventArgs.Empty, NoNewLinesMsg); return; }

                var Bundles = _db.BundlesHeaders.AsQueryable();
                var BundD = Bundles.Where(x => x.BundCode == bundcode && x.CompanyID == CoID).FirstOrDefault();
                var Items = _db.ItemsMasters.AsQueryable();
                
                decimal useqty = (decimal)bundqty;
                JobCardLine jcl = new JobCardLine();
                jcl.JCID = Jcid;
                jcl.SelectionId = (long)BundD.SBCAID;
                jcl.ItemCode = bundcode ?? "";
                jcl.Quantity = bundqty;
                jcl.LineType = 6;
                jcl.isKit = false;
                jcl.isKitLine = false;
                jcl.isBundle = true;
                jcl.isBundleLine = false;
                if (BundD.BundDescription != null) jcl.ItemDescription = BundD.BundDescription.ToString() ?? "";
                jcl.UnitPriceExclusive = 0;
                jcl.UnitPriceExclusive = 0;
                jcl.UnitPriceInclusive = 0;
                jcl.TaxPercentage = 0;
                jcl.LineTaxTypeID = 0;
                jcl.DiscountPercentage = 0;
                jcl.Exclusive =    0;
                jcl.Discount = 0;
                jcl.Tax = jcl.Exclusive * jcl.TaxPercentage;
                jcl.Total = jcl.Exclusive + jcl.Tax;
                jcl.UnitCost = 0;
                jcl.LinePickDate = Convert.ToDateTime(txtPODate.Text);
                jcl.Physical = true;
                jcl.CompanyID = CurrentUser.CoID;
                jcl.IsLotTracked = false;
                jcl.LinePickQty = 0;
                _db.JobCardLines.Add(jcl);

                useqty = 0;
                var BundLines = _db.BundlesLines.Where(x => x.BundCode == bundcode).ToList();
                // create JC Lines
                foreach (var KL in BundLines)
                {
                    useqty = (decimal)KL.BLQuantity;
                    jcl = new JobCardLine();
                    jcl.JCID = Jcid;
                    jcl.SelectionId = (long)KL.SBCAID;
                    jcl.ItemCode = KL.BLCode ?? "";
                    jcl.Quantity = (bundqty * useqty);
                    jcl.LineType = 0;
                    jcl.isKit = false;
                    jcl.isKitLine = false;
                    jcl.isBundle = false;
                    jcl.isBundleLine = true;
                    var itmD = Items.Where(x => x.ID == jcl.SelectionId && x.CompanyID == CoID).FirstOrDefault();
                    if (itmD.Description != null) jcl.ItemDescription = itmD.Description.ToString() + " (Bundle " + bundcode + ")";
                    if (itmD.BarCode != null) jcl.BarCode = itmD.BarCode.ToString() ?? "";
                    jcl.IsLotTracked = itmD.IsLotTracked;
                    jcl.UnitPriceExclusive = Convert.ToDecimal(itmD.PriceExclusive);
                    jcl.UnitPriceInclusive = Convert.ToDecimal(itmD.PriceInclusive);
                    jcl.TaxPercentage = itmD.TaxTypeSalesPerc;
                    jcl.LineTaxTypeID = itmD.TaxTypeIdSales;
                    jcl.DiscountPercentage = 0;
                    jcl.Exclusive = Convert.ToDecimal(itmD.PriceExclusive) * jcl.Quantity;
                    jcl.Discount = 0;
                    jcl.Tax = jcl.Exclusive * jcl.TaxPercentage;
                    jcl.Total = jcl.Exclusive + jcl.Tax;
                    jcl.Unit = (itmD.Unit ?? "").ToString();
                    jcl.UnitCost = itmD.AverageCost;
                    jcl.LinePickDate = Convert.ToDateTime(txtPODate.Text);
                    jcl.Physical = itmD.Physical;
                    jcl.CompanyID = CurrentUser.CoID;
                    jcl.LinePickQty = 0;
                    _db.JobCardLines.Add(jcl);
                }
                _db.SaveChanges();
                //int jcNLen = x.ItemDescription.ToString().Length;
                var BlLines = _db.JobCardLines.Where(x => x.JCID == Jcid && ((int)x.ItemDescription.Length < 1 || x.ItemDescription == null)).OrderBy(x => x.LineID).ToList();
                _db.JobCardLines.RemoveRange(BlLines);
                _db.SaveChanges();
            }
            BindGrid();
        }

        protected void DDlotNum_SelectedIndexChanged(object sender, EventArgs e)
        {
            DropDownList ddl = (DropDownList)sender;
            GridViewRow row = (GridViewRow)ddl.NamingContainer;
            LinkButton lbtnLineSave = (LinkButton)row.FindControl("lbtnLineSave");
            DropDownList DDlotNum = (DropDownList)row.FindControl("DDlotNum");
            long ThisLineID = Convert.ToInt64(lbtnLineSave.CommandArgument);

            using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
            {
                // update existing line
                var NewJCLine = _db.JobCardLines.Where(x => x.LineID == ThisLineID).FirstOrDefault();
                NewJCLine.LotNumber = DDlotNum.SelectedValue.ToString();
                _db.SaveChanges();
            }
         }

        protected void lbtnViewSO_Click(object sender, EventArgs e)
        {
            if (CurrentUser != null)
            {
                Response.Redirect("~/SalesOrder.aspx?docid=" + docguid.ToString(), true);
            }
            else
            {
                Response.Redirect("~/Dashboard.aspx", true);
            }
        }

        protected void chkSelectAll_CheckedChanged(object sender, EventArgs e)
        {
            ViewState["Bindgrid"] = "1";
            CheckBox chkSelectAll = (CheckBox)sender;
            Boolean ischeck = chkSelectAll.Checked;
            // Iterate through each row in the GridView
            foreach (GridViewRow row in GridJCLines.Rows)
            {
                // Find the checkbox in each row
                CheckBox chkComplete = (CheckBox)row.FindControl("chkCompl");
                DropDownList DDItemCode = (DropDownList)row.FindControl("DDItemCode");
                // Set the checkbox's checked state to match the "Select All" checkbox
                if (chkComplete.Visible == true && DDItemCode.SelectedIndex > 0)
                {
                    if (chkComplete != null)
                    {
                        chkComplete.Checked = chkSelectAll.Checked;

                        // Optionally trigger the lbtnLineSave_Click if needed
                        LinkButton lbtnLineSave = (LinkButton)row.FindControl("lbtnLineSave");
                        if (lbtnLineSave != null)
                        {
                            lbtnLineSave_Click(lbtnLineSave, e);
                        }
                    }
                }
                else
                {
                    chkComplete.Checked = false;
                }
            }
            //BindGrid();
            // Ensure the "Select All" checkbox retains its checked state
            chkSelectAll.Checked = ischeck;  // This ensures no change to chkSelectAll
        }

        protected void chkComplete_CheckedChanged(object sender, EventArgs e)
        {
            ViewState["Bindgrid"] = "1";
                // Handle individual row checkbox change
            CheckBox chkComplete = (CheckBox)sender;
            GridViewRow row = (GridViewRow)chkComplete.NamingContainer;

            // Perform your logic for handling individual checkbox state change
            LinkButton lbtnLineSave = (LinkButton)row.FindControl("lbtnLineSave");
            if (lbtnLineSave != null)
            {
                lbtnLineSave_Click(lbtnLineSave, e);
            }
        }

        private void LoadHistory()
        {
            using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
            {
                int jobid = Convert.ToInt32(lblJCid.Text);
                var HistLines = _db.GetJobMovementTransactions(CoID, jobid).ToList();
                if (HistLines.Count > 0)
                {
                    GridHistLines.DataSource = HistLines;
                    GridHistLines.DataBind();
                }
            }
        }

        protected void lbtnDelJC_Click(object sender, EventArgs e)
        {
            long jcid = Convert.ToInt64(lblJCid.Text);
            using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
            {
                var JCH = _db.JobCardsMasters.Where(x=>x.CustomerID == CurrentUser.CoID && x.JCID == jcid).FirstOrDefault();
                _db.JobCardsMasters.Remove(JCH);

                var JCL = _db.JobCardLines.Where(x => x.JCID == jcid).OrderBy(x => x.LineID).ToList();
                // item transactions to replace stock - cannot delete lines as stock will then be out of balance
                foreach (var jcln in JCL)
                {
                    if (jcln.Physical == true && jcln.PickComplete == true)
                    {
                        if (jcln.Quantity != null && jcln.Quantity > 0 && jcln.ItemCode != null && jcln.ItemCode.Length > 0)
                        {
                            // add record to item movement table to update on hand balances   
                            ItemTransaction ItemTrans = new ItemTransaction();
                            ItemTrans.CompanyID = CurrentUser.CoID;
                            ItemTrans.DocumentID = Convert.ToInt64(lblJCid.Text);
                            ItemTrans.TransactionType = "JCC";
                            ItemTrans.ItemID = Convert.ToInt64(jcln.SelectionId);
                            ItemTrans.ItemCode = jcln.ItemCode ?? "";
                            ItemTrans.ItemDescription = jcln.ItemDescription ?? "";
                            ItemTrans.Unit = jcln.Unit;
                            ItemTrans.FromID = 0;
                            ItemTrans.ToID = _db.Stores.FirstOrDefault(x => x.CompanyID == CurrentUser.CoID && x.StoreCode == jcln.StoreCodeFrom).StoreID;
                            ItemTrans.Qty = Convert.ToDecimal(jcln.Quantity) * -1;
                            ItemTrans.DocumentType = 7;
                            ItemTrans.ExchRate = 1;
                            ItemTrans.PriceExclusive = jcln.UnitPriceExclusive;
                            ItemTrans.TotalUnitPriceExclInclAdd = jcln.UnitPriceExclusive;

                            decimal qoh;
                            if (!jcln.LotNumber.ToLower().Contains("number") && jcln.LotNumber != null)
                            {
                                var ItmT = _db.ItemTransactions.Where(x => x.CompanyID == CurrentUser.CoID && x.ItemID == jcln.SelectionId && x.ToID == ItemTrans.ToID && x.LotNumber == jcln.LotNumber).OrderByDescending(x => x.TrnID);
                                qoh = ItmT.Sum(x => x.Qty) ?? 0;   // SUM over zero rows is NULL (first-ever movement); default to 0 instead of throwing
                                var lastTrn = ItmT.OrderByDescending(x => x.TrnID).FirstOrDefault();
                                if (lastTrn != null)
                                {
                                    ItemTrans.PriceExclusive = lastTrn.PriceExclusive;
                                    ItemTrans.TotalUnitPriceExclInclAdd = lastTrn.TotalUnitPriceExclInclAdd;
                                }
                            }
                            else
                            {
                                var ItmT = _db.ItemTransactions.Where(x => x.CompanyID == CurrentUser.CoID && x.ItemID == jcln.SelectionId && x.ToID == ItemTrans.ToID).OrderByDescending(x => x.TrnID);
                                qoh = ItmT.Sum(x => x.Qty) ?? 0;   // SUM over zero rows is NULL (first-ever movement); default to 0 instead of throwing
                                var lastTrn = ItmT.OrderByDescending(x => x.TrnID).FirstOrDefault();
                                if (lastTrn != null)
                                {
                                    ItemTrans.PriceExclusive = lastTrn.PriceExclusive;
                                    ItemTrans.TotalUnitPriceExclInclAdd = lastTrn.TotalUnitPriceExclInclAdd;
                                }
                            }
                            // per-store weighted average drives the outbound cost; the last-row cost above is only the fallback
                            decimal storeAvg = StoreCosting.GetStoreAvgCost(_db, CurrentUser.CoID, (long)ItemTrans.ItemID, (long)ItemTrans.ToID);
                            if (storeAvg != 0)
                            {
                                ItemTrans.PriceExclusive = storeAvg;
                                ItemTrans.TotalUnitPriceExclInclAdd = storeAvg;
                            }
                            ItemTrans.StoreAvgCost = ItemTrans.TotalUnitPriceExclInclAdd;
                            ItemTrans.TransactionDate = DateTime.Now;
                            ItemTrans.ByRoleID = CurrentUser.RoleID; // roleid
                            ItemTrans.AdditionalCosts = 0;
                            ItemTrans.TotalLineValExcl = ItemTrans.TotalUnitPriceExclInclAdd * ItemTrans.Qty;
                            ItemTrans.TransactionReference = lblDocNum.Text;
                            ItemTrans.LotNumber = jcln.LotNumber;
                            _db.ItemTransactions.Add(ItemTrans);
                        }
                    }
                }
                    _db.JobCardLines.RemoveRange(JCL);

                    var JCT = _db.JobTransactions.Where(x => x.CompanyID == CurrentUser.CoID && x.JCID == jcid).ToList();
                    _db.JobTransactions.RemoveRange(JCT);

                    var DH = _db.DocHeaders.Where(x => x.LinkedJCID == jcid).FirstOrDefault();
                    DH.LinkedJCID = null;
                    DH.Complete = false;

                    long Docid = Convert.ToInt64(lblDocID.Text);
                    // delete add lines not in SB
                    var DelLines = _db.DocLines.Where(x => x.DocID == Docid && x.SBCALineID == 0).ToList();
                    _db.DocLines.RemoveRange(DelLines);
                    _db.SaveChanges();

                GridJCLines.DataSource = null;
                GridJCLines.DataBind();
                PnlButtons.Attributes.Add("style", "display:none");
                lbtnIssue.Attributes.Add("style", "display:none");
                lblDocNum.Text = string.Empty;
                txtCustName.Text = string.Empty;
                txtAddress1.Text = string.Empty;
                txtPSNum.Text = string.Empty;
                txtPODate.Text = string.Empty;
                txtAddress2.Text = string.Empty;
                txtIssuedTo.Text = string.Empty;
                txtRef.Text = string.Empty;
                txtAddress3.Text = string.Empty;
                txtIssueDate.Text = string.Empty;
                lblstatus.Text = string.Empty;
                DDeliveryBy.SelectedIndex = 0;
                ShowMessage(sender, EventArgs.Empty, "Successfully Deleted, return to the Sales Order to start again.");
                return;

            }
         }

        protected void lbtnIssue_Click(object sender, EventArgs e)
        {
            using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
            {
                var JCRoles = _db.RolesMasters.Where(x => x.CompanyID == CurrentUser.CoID && x.IsJobCards == true).ToList();
                DDJCRoles.DataSource = JCRoles;
                DDJCRoles.DataTextField = "RoleName";
                DDJCRoles.DataValueField = "RoleID";
                DDJCRoles.DataBind();

                var JCWorksS = _db.WorkStations.Where(x => x.CompanyID == CurrentUser.CoID && x.WSActive == true).ToList();
                DDept.DataSource = JCWorksS;
                DDept.DataTextField = "WSName";
                DDept.DataValueField = "WSID";
                DDept.DataBind();

                ModalPopupExtender3.Show();
            }
        }


        protected void lbtnOKIssue_Click(object sender, EventArgs e)
        {
            long JCIDn = Convert.ToInt64(lblJCid.Text);
            using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
            {
                var thisJC = _db.JobCardsMasters.Where(x => x.CustomerID == CoID && x.JCID == JCIDn).FirstOrDefault();
                if (thisJC != null)
                {
                    int frmStatid = (int)thisJC.JCWSID;
                    thisJC.JCStatus = DDept.SelectedItem.Text;
                    thisJC.JCWSID = Convert.ToInt32(DDept.SelectedItem.Value);
                    thisJC.JCStart = true;
                    thisJC.JCStartDate = DateTime.Now;
                    thisJC.JCIssuedTo = _db.RolesMasters.Where(x => x.CompanyID == CurrentUser.CoID && x.IsJobCards == true).OrderBy(x => x.RoleID).Select(x => x.RoleID).FirstOrDefault();
                    var JCTransaction = new JobTransaction
                    {
                        JCID = (int?)JCIDn,
                        MoveQty = thisJC.JCQtyOfItems,
                        RejectQty = 0,
                        MoveDate = DateTime.Now,
                        FromStationID = frmStatid,
                        ToStationID = thisJC.JCWSID,
                        CompanyID = CurrentUser.CoID,
                        MoveBy = CurrentUser.RoleID
                        // Set other properties as needed
                    };
                    _db.JobTransactions.Add(JCTransaction);

                    var thisdoc = _db.DocHeaders.Where(x => x.CompanyID == CurrentUser.CoID && x.LinkedJCID == JCIDn).FirstOrDefault();
                    thisdoc.Started = true;
                    _db.SaveChanges();

                    LoadJCHeader();
                    LoadHistory();
                }
            }
        }
    }
}