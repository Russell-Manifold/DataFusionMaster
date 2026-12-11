using DocumentFormat.OpenXml.Drawing;
using iTextSharp.text;
using iTextSharp.text.pdf;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SBMS.Classes;
using SBMS.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.Remoting.Metadata.W3cXsd2001;
using System.Security.Cryptography.Pkcs;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace SBMS
{
    public partial class SalesOrder : BasePage
    {
        long docid = 0;
        string docguid;

        protected async void Page_Load(object sender, EventArgs e)
        {
            // Always restore docguid from QueryString or ViewState
            if (Request.QueryString["docid"] != null)
            {
                docguid = Request.QueryString["docid"];
                ViewState["docguid"] = docguid;
            }
            else
            {
                docguid = ViewState["docguid"] as string;
            }

            // Always restore docid from label on postback
            if (IsPostBack && lblDocID.Text.Length > 0)
            {
                docid = Convert.ToInt64(lblDocID.Text);
            }

            bool AutoUpdate = false;
            try
            {
                if (Request.QueryString["autosave"] != null)
                    AutoUpdate = Convert.ToBoolean(Request.QueryString["autosave"]);
            }
            catch { }

            if (CurrentUser == null)
            {
                Response.Redirect("~/Login.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            if (!IsPostBack)
            {
                // Load company image
                string imgname = CurrentUser.CoID + ".png";
                string imgPath = $"~/images/CoImages/{imgname}";
                imgCoImg.ImageUrl = File.Exists(Server.MapPath(imgPath)) ? ResolveUrl(imgPath) : ResolveUrl("~/images/CoImages/0000.png");

                // Load the order (on the automatic update, the send refreshes the lines from Sage itself)
                await LoadOrder(!AutoUpdate);

                if (AutoUpdate)
                {
                    // Banner, buttons and any refusal are shown by ShowSageSend.
                    await SendToSage(SageSend.Update);
                }
                else
                {
                    lbtnTaxInv.Style.Add("display", "none");
                    ShowSageSend(docid);
                }
            }
            else
            {
                string eventTarget = Request["__EVENTTARGET"];
                if (eventTarget == "GenerateInvoice")
                {
                    lbtnTaxInv_Click(sender, EventArgs.Empty);
                }
            }
        }

        //protected async void Page_Load(object sender, EventArgs e)
        //{
        //    docguid = Request.QueryString["docid"];
        //    bool AutoUpdate = false;
        //    try
        //    {
        //        if (Request.QueryString["autosave"] != null)
        //            AutoUpdate = Convert.ToBoolean(Request.QueryString["autosave"]);
        //    }
        //    catch { }

        //    if (CurrentUser == null)
        //    {
        //        Response.Redirect("~/Login.aspx", false);
        //        Context.ApplicationInstance.CompleteRequest();
        //        return;
        //    }

        //    if (!IsPostBack)
        //    {
        //        // Load company image
        //        string imgname = CurrentUser.CoID + ".png";
        //        string imgPath = $"~/images/CoImages/{imgname}";
        //        imgCoImg.ImageUrl = File.Exists(Server.MapPath(imgPath)) ? ResolveUrl(imgPath) : ResolveUrl("~/images/CoImages/0000.png");

        //        // Load the order
        //        LoadOrder();

        //        if (AutoUpdate)
        //        {
        //            // Auto-post order
        //            if (await PostOrder() == "OK")
        //            {
        //                lbtnPost.Style.Add("display", "none");
        //                lblErr.Text =  "Sales Order updated in Sage."; 
        //                lbtnTaxInv.Style.Add("display", "none");
        //                if (CurrentUser.AutoGenTaxInvoice)
        //                {
        //                    lbtnTaxInv.Style.Add("display", "inline-block");
        //                }
        //            }
        //        }
        //        else
        //        {
        //            lbtnTaxInv.Style.Add("display", "none");
        //        }
        //    }
        //    else
        //    {
        //        string eventTarget = Request["__EVENTTARGET"];
        //        if (eventTarget == "GenerateInvoice")
        //        {
        //            lbtnTaxInv_Click(sender, EventArgs.Empty);
        //        }
        //    }
        //}

        private async Task LoadOrder(bool refreshFromSage = true)
        {
            using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
            {
                var thispo = _db.GetOneDocHeaderFromDocID(CurrentUser.CoID, docguid).FirstOrDefault();
                if (thispo != null)
                {
                    docid = thispo.DocID;
                    lblDocID.Text = thispo.DocID.ToString();
                    txtCustName.Text = thispo.CustSupName.ToString();
                    lblCustID.Text = thispo.CustSuppID.ToString();
                    lblDocNum.Text = (thispo.DocumentNumber ?? "").ToString();
                    lblSOStatus.Text = "(" + (thispo.Status ?? "").ToString() + ")";
                    lbtnTaxInv.Style.Add("display", "none"); 
                    if (CurrentUser.AutoGenTaxInvoice == true)
                    {
                        lbtnTaxInv.Style.Add("display", "inline-block");
                    }
                    if (thispo.Status == "Invoiced")
                    {
                        lblSOStatus.ForeColor = System.Drawing.Color.Red;
                        lbtnPost.Style.Add("display", "none");
                        lbtnUndo.Style.Add("display", "none");
                        lbtnTaxInv.Style.Add("display", "none");
                    }
                    else
                    if (thispo.Status == "Partially Invoiced")
                    {
                        // Back order: still open for further picking/invoicing of the outstanding balance.
                        lblSOStatus.ForeColor = System.Drawing.Color.DarkOrange;
                        lblSOStatus.Font.Bold = true;
                    }
                    else
                    if (thispo.Status == "Cancelled")
                    {
                        lblSOStatus.ForeColor = System.Drawing.Color.Orange;
                        lbtnTaxInv.Style.Add("display", "none");
                    }

                    txtRef.Text = (thispo.Reference ?? "").ToString();
                    txtPODate.Text = Convert.ToDateTime(thispo.DueDelDate).ToString("dd MMM yyyy");
                    txtCaptDate.Text = Convert.ToDateTime(thispo.DocDate).ToString("dd MMM yyyy");
                    txtMsg.Text = thispo.Message ?? "";
                    txtRep.Text = thispo.SalesRepName ?? "";
                    lblRepID.Text = thispo.SalesRepresentativeId.ToString();
                    lbtnViewPS.Style.Add("display", "inline-block");
                    lbtnViewJC.Style.Add("display", "inline-block");

                    txtAddress1.Text = thispo.DelAddress1 ?? "";
                    txtAddress2.Text = thispo.DelAddress2 ?? "";
                    txtAddress3.Text = thispo.DelAddress3 ?? "";
                    txtDeliveryBy.Text = _db.DocHeaders.Where(x => x.CompanyID == CurrentUser.CoID && x.DocID == docid).Select(x => x.DeliveryBy).FirstOrDefault() ?? "";

                    lblDocCost.Text = (thispo.DocCost ?? 0m).ToString("N2");
                    lblDocGP.Text = (thispo.DocGP ?? 0m).ToString("P2");
                    ShowMissingInSage(_db.DocHeaders.Where(x => x.CompanyID == CurrentUser.CoID && x.DocID == docid).Select(x => x.MissingInSage).FirstOrDefault());
                    // Consignment month-end order: the stock is already at the customer and has been booked
                    // out of the consignment location. Invoice only - no picking slip, job card or Update.
                    bool consignOrder = ConsignmentUsage.IsUsageOrder(_db, CurrentUser.CoID, docid);
                    if (consignOrder)
                    {
                        lblConsignNote.Visible = true;
                        lblConsignNote.Text = "<b>Consignment usage order.</b> The stock is already at the customer and has been taken out of the consignment location. " +
                                              "Do not pick it: confirm the order and invoice it the way you normally do.";
                        lbtnPost.Style.Add("display", "none");
                        lbtnUndo.Style.Add("display", "none");
                        lbtnPrintDN.Style.Add("display", "none");
                        // Companies that invoice from Data Fusion keep that one button; nothing else.
                        if (CurrentUser.AutoGenTaxInvoice == true && thispo.Status != "Invoiced")
                            PnlButtons.Attributes.Add("style", "display:inline-block");
                    }
                    LoadJobCostBlock(_db, docid, thispo.LinkedJCID == null ? (long?)null : Convert.ToInt64(thispo.LinkedJCID),
                                     thispo.Complete == true, thispo.Active == true);

                    DDOptions.Attributes.Add("style", "display:inline-block; color:#4282C1; font-size:1em; border: 1px #4282C1 solid; border-radius:.25em; margin-top:.5em");
                    if (consignOrder) DDOptions.Attributes.Add("style", "display:none");   // no picking slip / job card on a consignment usage order
                    //if (thispo.LinkedJCNum != null || thispo.LinkedPSNum != null) DDOptions.Attributes.Add("style", "display:none");

                    if (CurrentUser.UseModule2 == false)
                    {
                        // Remove by Value
                        var item = DDOptions.Items.FindByValue("0");
                        if (item != null) DDOptions.Items.Remove(item);
                    }
                    else if (thispo.LinkedJCNum != null)
                    {
                        var item = DDOptions.Items.FindByValue("0");
                        if (item != null) DDOptions.Items.Remove(item);
                    }


                    if (CurrentUser.UseModule3 == false)
                    {
                        // Remove by Value
                        var item = DDOptions.Items.FindByValue("2");
                        if (item != null)
                            DDOptions.Items.Remove(item);
                    }
                    

                    if (CurrentUser.CanViewJobCards != false)
                    {
                        if (thispo.LinkedJCNum != null)
                        {
                            txtJCNum.Text = thispo.LinkedJCNum.ToString();
                            lbtnViewPS.Style.Add("display", "none");
                            lbtnViewJC.Style.Add("display", "inline-block");
                            txtPSNum.Enabled = false;
                            lblStatus.Text = (thispo.JCStatus ?? "").ToString();

                            if (thispo.JCIssuedTo != null)
                            {
                                var IssTo  =  _db.RolesMasters.FirstOrDefault(x => x.CompanyID == CurrentUser.CoID && x.RoleID == thispo.JCIssuedTo);
                                if (IssTo != null) txtIssuedTo.Text = IssTo.RoleName.ToString();
                            }
                            
                            if (thispo.JCStatus == "Complete")
                            {
                                lblStatus.BackColor = System.Drawing.Color.Orange;
                            }
                        } else
                        {
                            if (CurrentUser.UseModule2 == false || thispo.LinkedJCNum == null) lbtnViewJC.Style.Add("display", "none");
                        }
                    }
                    else
                    {
                        if (CurrentUser.UseModule2 == false || thispo.LinkedJCNum == null) lbtnViewJC.Style.Add("display", "none");
                    }
                    // Reload deletes the linked slip and its lines (DL Divisions PS0004339, 2026-12-02).
                    // Set both ways: the text is kept across postbacks, and after a reload the slip is gone.
                    ConfirmButtonExtender1R.ConfirmText = thispo.LinkedPSNum != null
                        ? "WARNING - Reloading deletes picking slip " + thispo.LinkedPSNum + " and everything picked on it. You will have to create and pick a new slip. Reload anyway?"
                        : "Confirm, reload this Sales Order?";
                    if (thispo.LinkedPSNum != null)
                    {
                        lbtnViewPS.Style.Add("display", "inline-block");
                        var item = DDOptions.Items.FindByValue("1");
                        // Part delivery: an open order whose slips are all complete has no slip for
                        // its balance (the automatic one failed) - leave "Create Picking Slip" on offer.
                        bool balanceSlipMissing = CurrentUser.InvoiceWhenSOComplete && !Convert.ToBoolean(thispo.Complete)
                            && _db.PickingSlipMasters.Any(x => x.CustomerID == CurrentUser.CoID && x.LinkedSOrdID == docid && x.PSComplete == true)
                            && !_db.PickingSlipMasters.Any(x => x.CustomerID == CurrentUser.CoID && x.LinkedSOrdID == docid && x.PSComplete != true);
                        if (item != null && !balanceSlipMissing) DDOptions.Items.Remove(item);
                        txtPSNum.Text = thispo.LinkedPSNum.ToString();
                        lbtnWaybill.Visible = true;
                        if (CurrentUser.UseModule2 == false || thispo.LinkedJCNum == null) lbtnViewJC.Style.Add("display", "none");
                        txtJCNum.Enabled = false;
                        lblStatus.Text = (thispo.PSStatus ?? "").ToString();
                        try
                        {
                            if (thispo.PSIssuedTo != null) txtIssuedTo.Text = _db.RolesMasters.FirstOrDefault(x => x.CompanyID == CurrentUser.CoID && x.RoleID == thispo.PSIssuedTo).RoleName ?? "";
                        }
                        catch { }
                        if (thispo.PSStatus == "Complete")
                        {
                            lblStatus.BackColor = System.Drawing.Color.Orange;
                        }
                    }
                    else
                    {
                        lbtnViewPS.Style.Add("display", "none");
                        lbtnDeliveries.Style.Add("display", "none");   // no picking slip = no deliveries
                    }
                    if (Convert.ToBoolean(thispo.Complete))
                    {
                        PnlButtons.Attributes.Add("style", "display:inline-block");
                        lbtnPrintDN.Attributes.Add("style", "display:inline-block");
                        if (CurrentUser.UATMode == false)
                        {
                            if (thispo.Status == "Invoiced")
                            {
                                lbtnPost.Style.Add("display", "none");
                                lbtnTaxInv.Style.Add("display", "none");
                                lbtnUndo.Style.Add("display", "none");
                                lblspan.Style.Add("display", "none");
                            }
                            else
                            {
                                lbtnTaxInv.Style.Add("display", "inline-block");
                                lbtnUndo.Style.Add("display", "inline-block");
                                lblspan.Style.Add("display", "inline-block");
                                lblspan.Style.Add("float", "left");
                            }
                        }
                    }
                    // Part delivery: the order is still open, but a delivery has been made and
                    // its delivery note must be printable. Only that button - nothing that posts.
                    if (CurrentUser.InvoiceWhenSOComplete && !Convert.ToBoolean(thispo.Complete)
                        && _db.PickingSlipMasters.Any(x => x.CustomerID == CurrentUser.CoID && x.LinkedSOrdID == docid && x.PSComplete == true))
                    {
                        PnlButtons.Attributes.Add("style", "display:inline-block");
                        lbtnPrintDN.Attributes.Add("style", "display:inline-block");
                        lbtnPost.Style.Add("display", "none");
                        lbtnTaxInv.Style.Add("display", "none");
                        lbtnUndo.Style.Add("display", "none");
                        lblspan.Style.Add("display", "none");
                    }
                    // Already updated to Sage (PostOrder sets Active = false): nothing left to update.
                    if (thispo.Active == false) lbtnPost.Style.Add("display", "none");
                    ApiUrlCall api = new ApiUrlCall();
                    // Awaited: the grid below binds from the DB, so the Sage pull must have
                    // FINISHED first. Un-awaited, this raced LoadLines() and swallowed errors.
                    // Not while a send to Sage runs: that send refreshes and rewrites these lines itself.
                    string soLoad = refreshFromSage && !SageSend.IsRunning(CurrentUser.CoID, docid)
                        ? await api.LoadSOLines(docid, CurrentUser) : null;
                    if (soLoad == "notfound")
                    {
                        // Sage has no such order for this company any more - mark it now rather than
                        // waiting for the daily check, so the user sees why the lines did not refresh.
                        var dhMissing = _db.DocHeaders.FirstOrDefault(x => x.CompanyID == CurrentUser.CoID && x.DocID == docid);
                        if (dhMissing != null && dhMissing.MissingInSage == null) { dhMissing.MissingInSage = DateTime.Now; _db.SaveChanges(); }
                        ShowMissingInSage(dhMissing?.MissingInSage);
                    }
                    else if (soLoad == "ok")
                    {
                        // Sage returned the order, so a Missing-in-Sage mark (if any) was wrong - clear it.
                        var dhBack = _db.DocHeaders.FirstOrDefault(x => x.CompanyID == CurrentUser.CoID && x.DocID == docid && x.MissingInSage != null);
                        if (dhBack != null) { dhBack.MissingInSage = null; _db.SaveChanges(); lblMissingSage.Visible = false; }
                    }
                    // Full-order job card: warn when Sage lines were added or removed after the card was made.
                    if (soLoad == "ok" && thispo.LinkedJCID != null && thispo.Active == true)
                    {
                        string jcChanged = SageChangedSinceJobCard(_db, docid, Convert.ToInt64(thispo.LinkedJCID));
                        lblJcChanged.Visible = jcChanged != null;
                        lblJcChanged.Text = jcChanged ?? "";
                    }
                    LoadLines();
                }
            }
        }
        private void ShowMissingInSage(DateTime? since)
        {
            if (since == null) return;
            lblMissingSage.Visible = true;
            lblMissingSage.Text = "This order was not found in Sage (checked " + since.Value.ToString("dd MMM yyyy HH:mm") +
                                  "). If it was deleted in Sage, use Delete to remove it here. It is hidden from the open orders list.";
        }
        protected void LoadLines()
        {
            using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
            {
                // Retrieve the records to be deleted
                var tempLinesToDelete = _db.TempDocLines.Where(x => x.DocID == docid).ToList();
                _db.TempDocLines.RemoveRange(tempLinesToDelete);
                _db.SaveChanges();

                // get lines from DocLines
                //var Lines = _db.DocLines.Where(x => x.DocID == docid && x.ReceiveComplete == false).OrderBy(x=>x.LineID).ToList();
                try
                {
                    var Lines = _db.DocLines.Where(x => x.DocID == docid).OrderBy(x => x.LineID).ToList();
                    // Copy them into the TempDocLines
                    var tempLines = Lines.Select(line => new TempDocLine
                    {
                        DocID = line.DocID,
                        SBCALineID = line.SBCALineID,
                        SelectionId = line.SelectionId,
                        ItemCode = line.ItemCode,
                        ItemDescription = line.ItemDescription,
                        LineType = line.LineType,
                        Quantity = line.Quantity,
                        UnitPriceExclusive = line.UnitPriceExclusive,
                        TaxPercentage = line.TaxPercentage,
                        DiscountPercentage = line.DiscountPercentage,
                        Exclusive = line.Exclusive,
                        Discount = line.Discount,
                        Tax = line.Tax,
                        Total = line.Total,
                        Comments = line.Comments,
                        QtyLeft = line.QtyLeft,
                        ReceiveQty = line.ReceiveQty,
                        ToReceive = line.ToReceive,
                        ReceiveComplete = line.ReceiveComplete,
                        StoreCode = line.StoreCode,
                        LotNumber = line.LotNumber,
                        LineTaxTypeID = line.LineTaxTypeID, 
                        ExchRate = (decimal) line.ExchRate ,
                        RejectQty = line.RejectQty
                    }).ToList();

                    // Insert the new list of entities into the TempDocLines table
                    _db.TempDocLines.AddRange(tempLines);

                    // Save changes to the database
                    _db.SaveChanges();
                }
                catch { }
                BindGrid();
            }
        }

        protected void BindGrid()
        {
            using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
            {
                //CalcTotals();       
                try
                {
                    var TempLines = _db.TempDocLines.Where(x => x.DocID == docid).OrderBy(x => x.LineID).ToList();
                    var totalQuantity = TempLines.Sum(x => x.Exclusive);
                    // Job card internal lines (SBCALineID 0 on a job card with "Print all additional lines"
                    // unticked) never reach Sage, so they must not raise the "No Charge lines" prompt.
                    _hideAdded = JobCardHide.HidesAddedLines(_db, CurrentUser.CoID, docid)
                                 && TempLines.Any(x => x.SBCALineID != 0);
                    foreach (var TL in TempLines)
                    {
                        if (TL.Exclusive == 0 && !(_hideAdded && TL.SBCALineID == 0))
                        {
                            lblspan.Style.Add("display", "inline-block");
                            lblspan.Style.Add("float", "left");
                            break;
                        }
                        if (TL.Quantity != null)
                        {
                            TL.Quantity = Convert.ToDecimal(ApiUrlCall.NumberToDecimal(TL.Quantity.ToString(), CurrentUser.CompanyDecPlaces));
                        }
                        if (TL.ReceiveQty != null)
                        {
                            TL.ReceiveQty = Convert.ToDecimal(ApiUrlCall.NumberToDecimal(TL.ReceiveQty.ToString(), CurrentUser.CompanyDecPlaces));
                        }
                    }

                    // Job card internal lines stay visible here, marked, and show no value: they are
                    // a cost of the job, never billed, so the totals below are what the customer will
                    // be invoiced. DISPLAY ONLY - nothing is saved (this method never calls SaveChanges).
                    if (_hideAdded)
                    {
                        foreach (var hl in TempLines.Where(x => x.SBCALineID == 0))
                        {
                            hl.UnitPriceExclusive = 0; hl.Exclusive = 0; hl.Discount = 0; hl.Tax = 0; hl.Total = 0;
                            hl.ItemDescription = (hl.ItemDescription ?? "") + "   (Internal - not invoiced)";
                        }
                    }

                    GridPOLines.DataSource = TempLines;
                    GridPOLines.DataBind();
                    bool hasZeroPrice = TempLines.Any(x => x.UnitPriceExclusive == 0 && !(_hideAdded && x.SBCALineID == 0));
                    if (hasZeroPrice)
                    {
                        lblspan.Style.Add("display", "inline-block");
                    } 
                    else 
                    {
                        lblspan.Style.Add("display", "none");
                    }
                    lblSubTotal.Text = TempLines.Sum(x => x.Exclusive).Value.ToString("N2");
                    lblTotVat.Text = TempLines.Sum(x => x.Tax).Value.ToString("N2");
                    lblTotal.Text = TempLines.Sum(x => x.Total).Value.ToString("N2");
                }
                catch { }
            }
        }

        protected void lbtnJCNew_Click(object sender, EventArgs e)
        {
            Response.Redirect("~/JobCard.aspx?docid=" + docguid.ToString());
        }

        protected void DDOptions_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (DDOptions.SelectedIndex > 0)
            {
                loadstores();
                if (DDOptions.SelectedValue == "0")
                {
                    lblTpe.Text = "Job Card";
                    pnlJCref.Style.Add("display", "inline-block");
                    LoadJcHeaderLines();
                }
                else if (DDOptions.SelectedValue == "2")
                {
                    lblTpe.Text = "Works Order";
                    pnlJCref.Style.Add("display", "none");
                }
                else
                {
                    lblTpe.Text = "Picking Slip";
                    pnlJCref.Style.Add("display", "none");
                }
                Button2551_ModalPopupExtender.Show();
            }
        }

        private void loadstores()
        {
            using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
            {
                var Stores = _db.Stores.Where(x => x.CompanyID == CurrentUser.CoID && x.StoreActive == true && x.StoreCode != "CoD" && x.StoreCode != "CoR" && x.AllowPicking == true).ToList();
                if (Stores.Any())
                {
                    DDStoreH.DataSource = Stores;
                    DDStoreH.DataTextField = "StoreDescript";
                    DDStoreH.DataValueField = "StoreCode";
                    DDStoreH.DataBind();
                    DDStoreH.Items.Insert(0, "- Any/All -");
                }
            }
        }
        protected void btnSaveConfirm_Click(object sender, EventArgs e)
        {
            docid = Convert.ToInt64(lblDocID.Text);
            string stor = DDStoreH.SelectedValue.ToString();
            if (lblTpe.Text == "Job Card")
            {
                if (txtMsgBody.Text.Length < 4)
                {
                    string message = "Please capture a Job Card # longer than 4 characters";
                    AlertHelper.ShowSweetAlert(this, message, "warning");
                    return;
                }
                using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
                {
                    string jcnum = txtMsgBody.Text.ToString().Trim();
                    // Tenant-scoped: without CustomerID, tenant B is wrongly told a JC number
                    // is taken when tenant A owns it.
                    var jcChk = _db.JobCardsMasters.Where(x => x.CustomerID == CurrentUser.CoID && x.JCNumber == jcnum).FirstOrDefault();
                    if (jcChk != null)
                    {
                        string message = "JC Number already in use, please create a new one";
                        AlertHelper.ShowSweetAlert(this, message, "warning");
                        Button2551_ModalPopupExtender.Show();
                        return;
                    }

                    string jcRule = JobCardRuleError(_db, docid);
                    if (jcRule != null) { AlertHelper.ShowSweetAlert(this, jcRule, "warning"); return; }

                    JobCardsMaster JCN = new JobCardsMaster();
                    JCN.CustomerID = CurrentUser.CoID;
                    JCN.JCNumber = txtMsgBody.Text.ToString();
                    JCN.JCGUID = Guid.NewGuid();
                    JCN.JCCreatedDate = DateTime.Now;
                    var WStation = _db.WorkStations.Where(x => x.CompanyID == CurrentUser.CoID && x.Seq == 1).Select(x => new { x.WSID, x.WSName }).FirstOrDefault();
                    JCN.JCWSID = WStation.WSID;
                    JCN.JCStatus = WStation.WSName;
                    JCN.JCActive = true;
                    var POLines = _db.DocLines.Where(x => x.DocID == docid).OrderBy(x => x.LineID).ToList();
                    long hdrId = JobCardHide.FullOrderJobCards(_db, CurrentUser.CoID) ? ChosenHeaderLineId() : 0;
                    var hdrLn = POLines.FirstOrDefault(x => hdrId != 0 && x.SBCALineID == hdrId) ?? POLines[0];
                    JCN.JCSummary = hdrLn.ItemDescription;
                    JCN.JCQtyOfItems = hdrLn.Quantity;
                    _db.JobCardsMasters.Add(JCN);
                    _db.SaveChanges();
                    if (hdrId != 0) JobCardHide.SetHeaderLineId(_db, CurrentUser.CoID, JCN.JCID, hdrId);
                    var fromStore = FromStoreLinks(_db);
                    // get DocLines and add them to the Jobcard
                    foreach (var Ln in POLines)
                    {
                        Boolean iskit = false;
                        int HLineType = 0;
                        int LLineType = 0;

                        JobCardLine Jcl = new JobCardLine();
                        Jcl.JCID = JCN.JCID;
                        Jcl.SelectionId = Ln.SelectionId;
                        Jcl.ItemCode = Ln.ItemCode;
                        Jcl.ItemDescription = Ln.ItemDescription;
                        Jcl.LinePickDate = _db.DocHeaders.Where(x => x.DocID == docid).Select(x => x.DueDelDate).FirstOrDefault();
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

                            if (ThisItem.IsFromKit != null && (bool)ThisItem.IsFromKit)
                            {
                                var Store = _db.GetItemLinkedStores(CurrentUser.CoID, Jcl.SelectionId).ToList().FirstOrDefault();
                                Jcl.StoreCodeFrom = Store.StoreCode.ToString();
                                Jcl.PickComplete = true;
                            }
                        }
                        else
                        {
                            Jcl.Physical = false;
                            Jcl.isKit = false;
                            Jcl.isKitLine = false;
                        }
                        FillFromStore(_db, Jcl, ThisItem, fromStore);

                        _db.JobCardLines.Add(Jcl);
                        _db.SaveChanges();
                        long JClineid = Jcl.LineID;
                        // check if this line is a kit item and add kit lines

                        if (ThisItem != null)
                        {
                            if (ThisItem.IsFromKit != null && ThisItem.IsFromKit == true)
                            {
                                iskit = true;
                                HLineType = 3;
                                var KitLines = _db.GetKitLinesFromKitCode(Ln.ItemCode, CurrentUser.CoID).Where(x => x.ItemID != null && x.ItemID > 0 && x.FGQty > 0).ToList();
                                if (KitLines != null && KitLines.Count > 0)
                                {
                                    foreach (var KitL in KitLines)
                                    {
                                        JobCardLine JclL = new JobCardLine();
                                        JclL.JCID = JCN.JCID;
                                        JclL.LineType = LLineType;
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
                                        Jcl.LineTaxTypeID = 0;
                                        JclL.Exclusive = 0;
                                        JclL.Discount = 0;
                                        JclL.Tax = 0;
                                        JclL.Total = 0;

                                        JclL.Quantity = Ln.Quantity * KitL.FGQty;
                                        Jcl.UnitCost = 0;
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
                            var thisjcl = _db.JobCardLines.Where(x => x.LineID == JClineid).FirstOrDefault();
                            thisjcl.isKit = iskit;
                            thisjcl.LineType = HLineType;
                        }
                    }
                    // insert jobcardtransaction record
                    JobTransaction JTract = new JobTransaction
                    {
                        CompanyID = CurrentUser.CoID,
                        JCID = JCN.JCID,
                        FromStationID = WStation.WSID,
                        ToStationID = WStation.WSID,
                        MoveDate = DateTime.Now,
                        MoveQty = JCN.JCQtyOfItems,
                        MoveBy = CurrentUser.RoleID,
                        RejectQty = 0
                    };
                    _db.JobTransactions.Add(JTract);

                    var thispo = _db.DocHeaders.Where(x => x.DocID == docid).FirstOrDefault();
                    if (thispo != null)
                    {
                        thispo.LinkedJCID = JCN.JCID;
                        docguid = thispo.DocGUID.ToString();
                        _db.SaveChanges();
                    }
                    Response.Redirect("~/JobCard.aspx?docid=" + docguid.ToString());
                }
            }
            else if (lblTpe.Text == "Works Order") 
            {
                WorksOrderHeader WCHead = new WorksOrderHeader();
                WCHead.CompanyID = CurrentUser.CoID;
                WCHead.Status = "NEW";
                WCHead.Active = true;
                WCHead.LinkedDocumentNum = lblDocNum.Text.ToString();
                WCHead.CustSupName = txtCustName.Text.ToString();
                WCHead.Reference = txtRef.Text.ToString();
                WCHead.DueDate = Convert.ToDateTime(txtPODate.Text, CultureInfo.InvariantCulture);
                WCHead.WOrderDate = DateTime.Now;
                using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
                {
                    _db.WorksOrderHeaders.Add(WCHead);
                    _db.SaveChanges();
                    int newfcid = WCHead.ID;

                    int woNumb = _db.WorksOrderHeaders.Where(x => x.CompanyID == CurrentUser.CoID)
                        .OrderByDescending(x => x.WONum)
                        .Select(x => x.WONum)
                        .FirstOrDefault();
                    WCHead.WONum = woNumb + 1;

                   
                    var TempLines = _db.DocLines.Where(x => x.DocID == docid && x.ItemCode != null).OrderBy(x => x.LineID).ToList();
                    //_db.DocLines.Where(x => x.DocID == docid).OrderBy(x => x.LineID).ToList();
                    // for each pickingslip row --> add new WO line
                    foreach (var tl in TempLines)
                    {
                        var _item = _db.ItemsMasters.Where(i => i.Active == true && i.CompanyID == CurrentUser.CoID && i.ID == tl.SelectionId).FirstOrDefault();
                        WorksOrderLine WoL = new WorksOrderLine();
                        WoL.CompanyID = CurrentUser.CoID;
                        WoL.WOID = newfcid;
                        WoL.LineType = 1;
                        if (_item.IsFromBOM == true) WoL.LineType = 2;
                        if (_item.IsFromKit == true) WoL.LineType = 3;
                        WoL.Quantity = tl.Quantity;
                        WoL.ItemCode = tl.ItemCode;
                        WoL.ItemDescription = tl.ItemDescription;
                        WoL.SelectionId = tl.SelectionId;
                        WoL.DueDelDate = Convert.ToDateTime(txtPODate.Text, CultureInfo.InvariantCulture);
                        WoL.Active = true;
                        _db.WorksOrderLines.Add(WoL);
                        _db.SaveChanges();
                        int newWoLid = WoL.LineID;

                        if (_item.IsFromBOM == false && _item.IsFromKit == false)
                        {
                            WorksOrderRMLine RML = new WorksOrderRMLine();
                            RML.LinkedWOLineID = (int)newWoLid;
                            RML.WOID = newfcid;
                            RML.SelectionId = tl.SelectionId;
                            RML.ItemCode = tl.ItemCode;
                            RML.ItemDescription = tl.ItemDescription;
                            RML.Quantity = Convert.ToDecimal(tl.Quantity);
                            RML.CompanyID = CurrentUser.CoID;
                            RML.LinkedFGSelectionID = tl.SelectionId;
                            RML.LinkedFGCode = tl.ItemCode;
                            RML.LinkedFGQty = tl.Quantity;
                            RML.PickComplete = false;
                            RML.Unit = _item.Unit;
                            RML.IsLotTracked = _item.IsLotTracked;
                            _db.WorksOrderRMLines.Add(RML);
                        }
                        else if (_item.IsFromBOM == true)
                        {
                            int bmc = _db.BOMHeaders.Where(x => x.CompanyID == CurrentUser.CoID && x.FGCode == tl.ItemCode).Select(x => x.BomHID).FirstOrDefault();
                            if (bmc > 0)
                            {
                                var BomLines = _db.GetBOMLinesFromBomHeaderID(bmc, CurrentUser.CoID);
                                foreach (var bl in BomLines)
                                {
                                    if (bl.ItemID != null)
                                    {
                                        WorksOrderRMLine RML = new WorksOrderRMLine();
                                        RML.LinkedWOLineID = (int)newWoLid;
                                        RML.WOID = newfcid;
                                        RML.SelectionId = (long)bl.ItemID;
                                        RML.ItemCode = bl.ItemCode;
                                        RML.ItemDescription = bl.Description;
                                        RML.Quantity = Convert.ToDecimal(tl.Quantity) * Convert.ToDecimal(bl.RMQty);
                                        RML.CompanyID = CurrentUser.CoID;
                                        RML.LinkedFGSelectionID = tl.SelectionId;
                                        RML.LinkedFGCode = tl.ItemCode;
                                        RML.LinkedFGQty = tl.Quantity;
                                        RML.PickComplete = false;
                                        var itm = _db.ItemsMasters.Where(x => x.CompanyID == CurrentUser.CoID && x.ID == tl.SelectionId).FirstOrDefault();
                                        RML.Unit = itm.Unit;
                                        RML.IsLotTracked = itm.IsLotTracked;
                                        _db.WorksOrderRMLines.Add(RML);
                                    }
                                }
                            }
                        }
                        else if (_item.IsFromKit == true)
                        {
                            string kmc = _db.KitHeaders.Where(x => x.CompanyID == CurrentUser.CoID && x.FGCode == tl.ItemCode).Select(x => x.KitCode).FirstOrDefault();
                            if (kmc != null)
                            {
                                var KitLines = _db.GetKitLinesFromKitCode(kmc, CurrentUser.CoID);
                                foreach (var bl in KitLines)
                                {
                                    if (bl.ItemID != null)
                                    {
                                        WorksOrderRMLine RML = new WorksOrderRMLine();
                                        RML.LinkedWOLineID = (int)newWoLid;
                                        RML.WOID = newfcid;
                                        RML.SelectionId = (long)bl.ItemID;
                                        RML.ItemCode = bl.ItemCode;
                                        RML.ItemDescription = bl.Description;
                                        RML.Quantity = Convert.ToDecimal(tl.Quantity) * Convert.ToDecimal(bl.FGQty);
                                        RML.CompanyID = CurrentUser.CoID;
                                        RML.LinkedFGSelectionID = tl.SelectionId;
                                        RML.LinkedFGCode = tl.ItemCode;
                                        RML.LinkedFGQty = tl.Quantity;
                                        RML.PickComplete = false;
                                        RML.IsLotTracked = (bool)bl.IsLotTracked;
                                        RML.Unit = _db.ItemsMasters.FirstOrDefault(x => x.CompanyID == CurrentUser.CoID && x.ID == bl.ItemID).Unit;
                                        _db.WorksOrderRMLines.Add(RML);
                                    }
                                }
                            }
                        }
                    }

                    var thisdoc = _db.DocHeaders.Where(x => x.DocID == docid).FirstOrDefault();
                    thisdoc.LinkedWOID = newfcid;
                    _db.SaveChanges();
                    Response.Redirect($"~/WorksOrdersDetailed.aspx?woid={newfcid}", false);
                }


            }
            else
            {
                using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
                {
                    PickingSlipMaster PSN = new PickingSlipMaster();
                    PSN.CustomerID = CurrentUser.CoID;
                    // Back order: a Sales Order can have more than one picking slip. Suffix repeats (-2, -3 ...)
                    // so the internal number (also used as the barcode) stays unique.
                    string psIntNumber = lblDocNum.Text.ToString().Replace("SO", "PS");
                    int priorSlips = _db.PickingSlipMasters.Count(x => x.CustomerID == CurrentUser.CoID && x.LinkedSOrdID == docid);
                    if (priorSlips > 0) psIntNumber = psIntNumber + "-" + (priorSlips + 1);
                    PSN.PSIntNumber = psIntNumber;
                    PSN.PSGUID = Guid.NewGuid();
                    PSN.PSCreatedDate = DateTime.Now;
                    PSN.PSCreatedByRoleID = 0;
                    PSN.PSStatus = "Captured";
                    PSN.PSStationID = _db.PickSlipProcesses.Where(x => x.CompanyID == CurrentUser.CoID && x.Seq == 1).Select(x => x.PSPID).FirstOrDefault();
                    PSN.PSActive = true;
                    PSN.PSDueDate = (DateTime)Convert.ToDateTime(txtPODate.Text);
                    PSN.LinkedSOrdID = docid;
                    PSN.LinkedWONumber = 0;
                    if (DDStoreH.SelectedIndex > 0)
                    {
                        PSN.FromStoreID = Convert.ToInt64(_db.Stores.Where(x=>x.CompanyID == CurrentUser.CoID && x.StoreCode == stor).Select(x=>x.StoreID).FirstOrDefault());
                    }
                    else { PSN.FromStoreID = 0; }

                    _db.PickingSlipMasters.Add(PSN);
                    try
                    {
                        _db.SaveChanges();
                    }
                    catch { }


                    // get DocLines and add them to the Jobcard
                    var POLines = _db.DocLines.Where(x => x.DocID == docid && x.ItemCode != null).OrderBy(x => x.LineID).ToList();
                    // Part delivery: a slip after the first is for the outstanding balance only.
                    bool balanceOnly = CurrentUser.InvoiceWhenSOComplete && priorSlips > 0;
                    foreach (var Ln in POLines)
                    {
                        if (balanceOnly && (Ln.SBCALineID == 0 || (Ln.QtyLeft ?? 0) <= 0)) continue;
                        PickSlipLine PsL = new PickSlipLine();
                        PsL.PSID = PSN.PSID;
                        PsL.SBCALineID = Ln.SBCALineID;
                        PsL.SelectionId = Ln.SelectionId;
                        PsL.ItemCode = Ln.ItemCode;
                        PsL.ItemDescription = Ln.ItemDescription;
                        var bc = _db.ItemBarCodeLinks.Where(x => x.ItemID == Ln.SelectionId).FirstOrDefault();
                        if (bc != null) PsL.BarCode = bc.BarCode;
                        PsL.Quantity = balanceOnly ? Ln.QtyLeft : Ln.Quantity;
                        PsL.Comments = Ln.Comments;
                        PsL.PickComplete = false;
                        if (DDStoreH.SelectedIndex > 0)
                        {
                            PsL.StoreCodeFrom = DDStoreH.SelectedValue.ToString();
                        } else { PsL.StoreCodeFrom = ""; }  
                        
                        PsL.LineType = Ln.LineType;
                        PsL.CompanyID = CurrentUser.CoID;
                        PsL.IsLotTracked = false;
                        bool thisItemIsSerial = false;
                        var ThisItem = _db.ItemsMasters.Where(x => x.CompanyID == CurrentUser.CoID && x.ID == Ln.SelectionId).FirstOrDefault();
                        if (ThisItem != null)
                        {
                            PsL.IsLotTracked = ThisItem.IsLotTracked;
                            thisItemIsSerial = ThisItem.IsSerialTracked;   // item driven, not a company setting
                        }
                        // Serial items are split into lines of 20 here, so each line's serials can
                        // be counted against its quantity on the invoice. 50 becomes 20 + 20 + 10.
                        SerialPicking.AddPickSlipLines(_db, PsL, thisItemIsSerial);
                    }

                    // insert Picking Slip Transaction record
                    PickSlipTransaction PSract = new PickSlipTransaction
                    {
                        CompanyID = CurrentUser.CoID,
                        PSID = PSN.PSID,
                        FromStationID = PSN.PSStationID,
                        ToStationID = PSN.PSStationID,
                        MoveDate = DateTime.Now,
                        MoveQty = 1,
                        MoveBy = CurrentUser.RoleID,
                        RejectQty = 0
                    };
                    _db.PickSlipTransactions.Add(PSract);

                    var thispo = _db.DocHeaders.Where(x => x.DocID == docid).FirstOrDefault();
                    if (thispo != null)
                    {
                        thispo.LinkedPSID = PSN.PSID;
                        //thispo.Started = true;
                        docguid = thispo.DocGUID.ToString();
                    }
                    _db.SaveChanges();
                    Response.Redirect("~/PickingSlip.aspx?docid=" + docguid.ToString());
                }
            }
        }

        protected void lbtnAutoCreate_Click(object sender, EventArgs e)
        {
            docid = Convert.ToInt64(lblDocID.Text);
            using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
            {
                string jcRule = JobCardRuleError(_db, docid);
                if (jcRule != null) { AlertHelper.ShowSweetAlert(this, jcRule, "warning"); return; }

                var JcD = _db.JobCardsMasters.Where(x => x.CustomerID == CurrentUser.CoID && x.JCNumber == lblDocNum.Text.Replace("SO", "JC")).FirstOrDefault();
                if (JcD != null)
                {
                    var JcDL = _db.JobCardLines.Where(x => x.JCID == JcD.JCID).ToList();
                    _db.JobCardLines.RemoveRange(JcDL);
                    _db.JobCardsMasters.Remove(JcD);
                }
                
                JobCardsMaster JCN = new JobCardsMaster();
                JCN.JCNumber = lblDocNum.Text.Replace("SO", "JC");
                JCN.JCGUID = Guid.NewGuid();
                JCN.CustomerID = CurrentUser.CoID;
                JCN.JCCreatedDate = DateTime.Now;
                JCN.JCActive = true;
                var WStation = _db.WorkStations.Where(x => x.CompanyID == CurrentUser.CoID && x.Seq == 1).Select(x => new { x.WSID, x.WSName }).FirstOrDefault();
                if (WStation == null)
                {
                    string message = "Workstations have not been configuired yet. Please use the settings to set them up before continuing";
                    AlertHelper.ShowSweetAlert(this, message, "warning");
                    return;
                }
                
                JCN.JCWSID = WStation.WSID;
                JCN.JCStatus = WStation.WSName;
                var POLines = _db.DocLines.Where(x => x.DocID == docid).OrderBy(x => x.LineID).ToList();
                long hdrId = JobCardHide.FullOrderJobCards(_db, CurrentUser.CoID) ? ChosenHeaderLineId() : 0;
                var hdrLn = POLines.FirstOrDefault(x => hdrId != 0 && x.SBCALineID == hdrId) ?? POLines[0];
                JCN.JCSummary = hdrLn.ItemDescription;
                JCN.JCQtyOfItems = hdrLn.Quantity;
                _db.JobCardsMasters.Add(JCN);
                _db.SaveChanges();
                if (hdrId != 0) JobCardHide.SetHeaderLineId(_db, CurrentUser.CoID, JCN.JCID, hdrId);
                var fromStore = FromStoreLinks(_db);

                // get DocLines and add them to the Jobcard
                foreach (var Ln in POLines)
                {
                    Boolean iskit = false;
                    int HLineType = 0;
                    int LLineType = 0;
                   
                    JobCardLine Jcl = new JobCardLine();
                    Jcl.JCID = JCN.JCID;
                    Jcl.SelectionId = Ln.SelectionId;
                    Jcl.ItemCode = Ln.ItemCode;
                    Jcl.ItemDescription = Ln.ItemDescription;
                    Jcl.LinePickDate = _db.DocHeaders.Where(x => x.DocID == docid).Select(x => x.DueDelDate).FirstOrDefault();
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
                    if(Ln.LineType == 1) Jcl.LineType = 2;

                    var ThisItem = _db.ItemsMasters.Where(x => x.CompanyID == CurrentUser.CoID && x.ID == Ln.SelectionId).FirstOrDefault();
                    if (ThisItem != null)
                    {
                        Jcl.Physical = ThisItem.Physical;
                        Jcl.isKit = ThisItem.IsFromKit;
                        Jcl.isKitLine = ThisItem.IsKitComponent;
                        Jcl.IsLotTracked = ThisItem.IsLotTracked;

                        if (ThisItem.IsFromKit != null && (bool)ThisItem.IsFromKit)
                        {
                            var Store = _db.GetItemLinkedStores(CurrentUser.CoID, Jcl.SelectionId).ToList().FirstOrDefault();
                            Jcl.StoreCodeFrom = Store.StoreCode.ToString();
                            Jcl.PickComplete = true;
                        }
                    }
                    else
                    {
                        Jcl.Physical = false;
                        Jcl.isKit = false;
                        Jcl.isKitLine = false;
                        Jcl.IsLotTracked = false;
                    }
                    FillFromStore(_db, Jcl, ThisItem, fromStore);

                    _db.JobCardLines.Add(Jcl);
                    _db.SaveChanges();
                    long JClineid = Jcl.LineID;
                    // check if this line is a kit item and add kit lines
                    if (ThisItem != null && ThisItem.IsFromKit != null && ThisItem.IsFromKit == true)
                    {
                        iskit = true;
                        HLineType = 3;
                        var KitLines = _db.GetKitLinesFromKitCode(Ln.ItemCode, CurrentUser.CoID).Where(x => x.ItemID != null && x.ItemID >0 && x.FGQty > 0).ToList();
                        if (KitLines != null && KitLines.Count > 0)
                        {
                            foreach (var KitL in KitLines)
                            {
                                if ((long)KitL.ItemID > 0)
                                {
                                    JobCardLine JclL = new JobCardLine();
                                    JclL.JCID = JCN.JCID;
                                    JclL.LineType = LLineType;
                                    JclL.SelectionId = (long)KitL.ItemID;
                                    JclL.ItemCode = KitL.ItemCode;
                                    JclL.ItemDescription = KitL.Description;
                                    JclL.Physical = ThisItem.Physical;
                                    JclL.LinePickDate = Jcl.LinePickDate;
                                    JclL.SBCALineID = 0;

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
                        var thisjcl = _db.JobCardLines.Where(x => x.LineID == JClineid).FirstOrDefault();
                        thisjcl.isKit = iskit;
                        thisjcl.LineType = HLineType;
                    }
                }

                // insert jobcardtransaction record
                JobTransaction JTract = new JobTransaction
                {
                    CompanyID = CurrentUser.CoID,
                    JCID = JCN.JCID,
                    FromStationID = WStation.WSID,
                    ToStationID = WStation.WSID,
                    MoveDate = DateTime.Now,
                    MoveQty = JCN.JCQtyOfItems,
                    MoveBy = CurrentUser.RoleID,
                    RejectQty = 0
                };
                _db.JobTransactions.Add(JTract);

                var thispo = _db.DocHeaders.Where(x => x.DocID == docid).FirstOrDefault();
                if (thispo != null)
                {
                    thispo.LinkedJCID = JCN.JCID;
                    //thispo.Started = true;
                    docguid = thispo.DocGUID.ToString();
                }
                try
                {
                    _db.SaveChanges();
                }
                catch { }
                Response.Redirect("~/JobCard.aspx?docid=" + docguid.ToString());
            }
        }

        protected void lbtnViewPS_Click(object sender, EventArgs e)
        {
            if (CurrentUser != null)
            {
                Response.Redirect("~/PickingSlip.aspx?docid=" + docguid.ToString());
            }
            else
            {
                Response.Redirect("~/Dashboard.aspx", true);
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

        protected async void lbtnPost_Click(object sender, EventArgs e)
        {
            SageSend.Row sent = await SendToSage(SageSend.Update);
            if (sent == null || sent.IsRunning()) return;   // the banner says it is still sending
            if (sent.Ok == true && sent.Job == SageSend.Invoice) return;   // already invoiced: the banner says so
            if (sent.Ok == true)
            {
                // Posted (and any back-order SO created): ShowSageSend has hidden the button.
                if (CurrentUser.UATMode == false)
                {
                        if (CurrentUser.AutoGenTaxInvoice)
                        {
                            string script = @"
                                    Swal.fire({
                                        title: 'Generate Tax Invoice?',
                                        text: 'Do you want to generate the Tax Invoice for this Sales Order?',
                                        icon: 'question',
                                        showCancelButton: true,
                                        confirmButtonText: 'Yes',
                                        cancelButtonText: 'No'
                                    }).then((result) => {
                                        var overlay = document.getElementById('divOverlay');
                                        if (result.isConfirmed) {
                                            if (overlay) {
                                                overlay.style.display = 'block'; // Show overlay only on Yes
                                            }
                                            __doPostBack('GenerateInvoice','');
                                        } else {
                                            if (overlay) {
                                                overlay.style.display = 'none';  // Ensure hidden if Cancel
                                            }
                                        }
                                    });
                                ";
                            ScriptManager.RegisterStartupScript(this, this.GetType(), "SweetAlertInvoice", script, true);
                        }
                }
                AlertHelper.ShowSweetAlert(this, "Sales Order updated successfully.", "success");
                return;
            }
            else
            {
                AlertHelper.ShowSweetAlert(this, $"Error occurred while posting the Sales Order -  {sent.Message}" , "error");
            }
        }

        // Runs Update Sage SO / Create Sage Tax Invoice in the background (Classes/SageSend.cs) and waits
        // up to 20 s for it, so a slow Sage never hangs this page. Returns the order's latest send.
        private async Task<SageSend.Row> SendToSage(string job)
        {
            long id = Convert.ToInt64(lblDocID.Text);
            UserDetails user = CurrentUser;
            Func<Task<(bool Ok, string Message)>> work;
            if (job == SageSend.Update)
            {
                // Already updated (a refresh of the automatic update, or a click in a second tab): nothing to
                // send - show how the update ended instead of saving an "already posted" refusal over it.
                using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
                    if (!_db.DocHeaders.Any(x => x.CompanyID == user.CoID && x.DocID == id && x.Active))
                    {
                        SageSend.Row last = ShowSageSend(id);
                        if (!IsPostBack || last?.Ok == true) return last;
                    }

                SalesOrderHeader soh = PageHeader();
                int noCharge = Convert.ToInt16(DDNCSelect.SelectedValue);
                bool refreshLines = !IsPostBack;   // as before: the automatic update reloaded the lines from Sage first
                work = async () =>
                {
                    if (refreshLines) await new ApiUrlCall().LoadSOLines(id, user);
                    var notes = new List<string>();
                    string res = await PostOrder(user, soh, noCharge, notes);
                    return res == "OK"
                        ? (true, string.Join(" ", new[] { "Sales Order updated in Sage." }.Concat(notes)))
                        : (false, notes.Count > 0 ? string.Join(" ", notes) : res);
                };
            }
            else
            {
                // Already invoiced (a click in a second tab): show that instead of saving an "already invoiced" refusal over it.
                SageSend.Row last = SageSend.Latest(user.CoID, id);
                if (last?.Job == SageSend.Invoice && last.Ok == true) return ShowSageSend(id);
                work = async () =>
                {
                    string res = await GenerateTaxInvoice(user, id);
                    return res.StartsWith("OK|") ? (true, "Invoice " + res.Substring(3) + " created") : (false, res);
                };
            }

            Guid.TryParse(docguid, out Guid g);
            Task sending = SageSend.Start(user, id, lblDocNum.Text, g, job, work);
            if (sending != null) await Task.WhenAny(sending, Task.Delay(20000));
            return ShowSageSend(id);
        }

        // The order's latest send to Sage: banner, buttons, and while it runs a check every 10 s that
        // reloads this page when it ends.
        private SageSend.Row ShowSageSend(long id)
        {
            SageSend.Row s = SageSend.Latest(CurrentUser.CoID, id);
            if (s == null) return null;
            bool inv = s.Job == SageSend.Invoice;
            lblErr.Font.Bold = true;
            if (s.IsRunning())
            {
                lblErr.Text = (inv ? "Still creating the tax invoice in Sage" : "Still sending to Sage") + " - you can leave this page."
                            + (s.UserGUID == CurrentUser.UserGuiD ? " You'll get a pop-up when it's done." : "");
                lblErr.Style["color"] = "#1565c0";
                lbtnPost.Style.Add("display", "none");
                lbtnTaxInv.Style.Add("display", "none");
                lbtnUndo.Style.Add("display", "none");
                SageSend.RegisterPopups(this, CurrentUser, id);
                return s;
            }

            bool ok = s.Ok == true;
            // Posted: PostOrder deactivates the order; re-open activates it again, and a failed back order keeps
            // it open for the retry. Only a posted order has nothing left to update and is ready to invoice.
            bool posted;
            using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
                posted = !_db.DocHeaders.Any(x => x.CompanyID == CurrentUser.CoID && x.DocID == id && x.Active);
            lblErr.Text = s.IsStopped()
                ? "Send stopped - the server restarted before Sage answered. Click " + (inv ? "Create Sage Tax Invoice" : "Update Sage SO") + " again."
                : ok ? System.Web.HttpUtility.HtmlEncode(s.Message) + " (" + s.FinishedAt.Value.ToString("dd MMM HH:mm") + ")"
                : "Not sent to Sage: " + System.Web.HttpUtility.HtmlEncode(s.Message);   // a Label renders HTML; Sage's text is shown as text
            lblErr.Style["color"] = ok ? "#2e7d32" : "#c62828";
            if (posted) lbtnPost.Style.Add("display", "none");
            if (ok && inv)
            {
                lbtnUndo.Style.Add("display", "none");
                lbtnTaxInv.Style.Add("display", "none");
            }
            // Updated: the tax invoice is next. Invoice did not go through: it can be tried again.
            // (lblSOStatus carries the order's status as loaded; an invoiced order offers no invoice.)
            bool invoiceNext = inv ? !ok : ok && posted;
            if (invoiceNext && CurrentUser.AutoGenTaxInvoice && lblSOStatus.Text != "(Invoiced)")
                lbtnTaxInv.Style.Add("display", "inline-block");
            if (!s.Seen && s.UserGUID == CurrentUser.UserGuiD) SageSend.ShownOnPage(this, s);   // shown here: no pop-up
            return s;
        }

        // The order header as loaded (read-only) on this screen, for PostOrder.
        private SalesOrderHeader PageHeader()
        {
            SalesOrderHeader SOH = new SalesOrderHeader();
            SOH.DeliveryDate = Convert.ToDateTime(txtPODate.Text);
            SOH.CustomerId = Convert.ToInt64(lblCustID.Text);
            SOH.ID = Convert.ToInt64(lblDocID.Text);
            SOH.DocumentNumber = lblDocNum.Text.ToString();
            SOH.Date = Convert.ToDateTime(txtCaptDate.Text);
            SOH.Message = txtMsg.Text.ToString().Trim();
            SOH.Reference = txtRef.Text.ToString().Trim() ?? "";
            long RepID = (lblRepID.Text != null && lblRepID.Text != "") ? Convert.ToInt64(lblRepID.Text) : 0;
            if (RepID > 0) SOH.SalesRepresentativeId = RepID;
            return SOH;
        }

        // Runs in the background (SendToSage): no page, controls or Session here. Messages that used to go
        // on the page (back order created / failed) are added to notes.
        internal static async Task<string> PostOrder(UserDetails CurrentUser, SalesOrderHeader SOH, int noCharge, List<string> notes)
        {
            string retStr = "OK";
            ApiUrlCall api = new ApiUrlCall();
            long docid = SOH.ID;
            string docNum = SOH.DocumentNumber;
            string jsonBody = "";
            using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
            {
                // When true, a back-order sub-step failed: keep the order ACTIVE below so
                // "Update Sage SO" can retry the balance SO (declared here so it is in scope
                // at both the failure branch and the deactivation block).
                bool backOrderFailed = false;

                // Idempotency guard: PostOrder sets DH.Active = false on completion, so an order that is
                // already inactive has been posted. Bail before re-sending the SO update and re-posting
                // kit stock adjustments (e.g. a browser refresh re-firing the ?autosave=true post).
                var hdrPosted = _db.DocHeaders.FirstOrDefault(x => x.CompanyID == CurrentUser.CoID && x.DocID == docid);
                if (hdrPosted != null && hdrPosted.Active == false)
                    return "This Sales Order has already been posted to Sage.";
                // Part delivery: nothing goes to Sage until the last delivery completes the order.
                if (CurrentUser.InvoiceWhenSOComplete && hdrPosted != null && hdrPosted.Complete != true)
                    return "This Sales Order is still open for part deliveries. It is updated to Sage when the last delivery completes it.";

                var SOLines = _db.DocLines.Where(x => x.DocID == docid).OrderBy(x=>x.LineID).ToList();
                List<DocumentLine> documentLines = new List<DocumentLine>();
                SageSalesOrder SO = new SageSalesOrder();

                // Back order: a stock line with nothing picked this cycle is left off the invoice and
                // kept on back order, rather than blocking the whole post. Only stop if nothing is picked.
                bool anyPicked = SOLines.Any(dl => (dl.ReceiveQty ?? 0) >= 0.1m || (dl.LineType ?? 0) != 0);
                if (!anyPicked)
                {
                    retStr = "Cannot post Sales Order with no picked lines. Please pick at least one line before posting.";
                    return retStr;
                }

                // ── Job card: lines added on the job card are internal (Classes/JobCardHide.cs) ──
                // jcHide stays null unless this order's job card has "Print all additional lines"
                // UNTICKED. While it is null every job-card branch below is skipped and this
                // method posts exactly as it always has.
                JobCardHide.JobInfo jcHide = JobCardHide.ForOrder(_db, CurrentUser.CoID, docid);
                if (jcHide != null && jcHide.PrintAllLines) jcHide = null;
                // Full-order job card: the chosen header line carries the Job Card Summary (else the first printed line).
                long? jcHdrSbca = jcHide != null ? JobCardHide.HeaderLineId(_db, CurrentUser.CoID, jcHide.JCID) : null;
                DocumentLine jcHeaderDL = null;
                var jcHiddenQty = new Dictionary<long, decimal>();         // hidden quantity drawn, by item
                long jcCosAcc = 0, jcStockAdjAcc = 0;
                if (jcHide != null)
                {
                    bool jcHasStock = false;
                    foreach (var hl in SOLines.Where(x => x.SBCALineID == 0 && (x.ReceiveQty ?? 0) > 0))
                    {
                        long hlItem = hl.SelectionId;
                        if (_db.ItemsMasters.Any(x => x.CompanyID == CurrentUser.CoID && x.ID == hlItem && x.Physical == true)) { jcHasStock = true; break; }
                    }
                    if (jcHasStock && CurrentUser.UATMode == false)
                    {
                        // Both accounts must be in place BEFORE anything is sent: stock adjusted with
                        // its cost not journalled is worse than a refused update.
                        jcCosAcc = JobCardHide.CosAccountId(_db, CurrentUser.CoID);
                        jcStockAdjAcc = _db.AccountsMasters
                            .Where(x => x.CompanyID == CurrentUser.CoID && x.AccountAddCostsContra == true)
                            .Select(x => x.AccountID ?? 0).FirstOrDefault();
                        if (jcCosAcc <= 0)
                            return "This job card keeps its additional lines internal, but no Cost of Sales account for job card materials is set (Configuration - Company). Nothing was sent to Sage.";
                        if (jcStockAdjAcc <= 0)
                            return "This job card keeps its additional lines internal, but no Stock Adjustment Account is set (Settings - GL Account Access). Nothing was sent to Sage.";
                        if (jcCosAcc == jcStockAdjAcc)
                            return "The Cost of Sales account for job card materials is the same as the Stock Adjustment Account. Choose a different one. Nothing was sent to Sage.";
                    }
                }

                foreach (var dl in SOLines)
                {
                    // Back order: skip stock lines that were not picked this cycle (they stay outstanding).
                    if ((dl.LineType ?? 0) == 0 && (dl.ReceiveQty ?? 0) < 0.1m) continue;

                    // Job card internal line: never on the Sage order or invoice, and NEVER billed -
                    // it is a cost of the job only. (A line added on the job card picks up the item's
                    // list price automatically; that price is ignored here, so internal materials
                    // cannot inflate the customer's invoice.) Its stock is dealt with after this loop.
                    // This also keeps it out of the "No Charge" step further down.
                    if (jcHide != null && dl.SBCALineID == 0)
                    {
                        decimal hQty = dl.ReceiveQty ?? 0;
                        if (hQty > 0)
                            jcHiddenQty[dl.SelectionId] = (jcHiddenQty.ContainsKey(dl.SelectionId) ? jcHiddenQty[dl.SelectionId] : 0) + hQty;
                        continue;
                    }
                    decimal origqty = dl.ReceiveQty ?? 0;
                    DocumentLine DL = new DocumentLine();
                    if (jcHdrSbca != null && dl.SBCALineID == jcHdrSbca) jcHeaderDL = DL;
                    if (dl.isKit != null && (bool)dl.isKit)
                    {
                        // 1) Adjust Kit Item IN  (Stock counted down via the invoice)
                        #region AdjustItemIn
                        // Per-line idempotency key: if THIS line's kit adjustment was already
                        // posted to Sage AND recorded locally on a prior attempt (e.g. the SO
                        // update below failed and the user clicked Update Sage SO again), skip it
                        // so the irreversible Sage adjustment is never posted a second time.
                        // Keyed on LineID so the same kit item on two lines is handled correctly.
                        string kitRef = docNum + " Complete - Issued to Sage L" + dl.LineID;
                        bool kitAlreadyDone = _db.ItemTransactions.Any(x => x.CompanyID == CurrentUser.CoID
                            && x.TransactionType == "Jc-Mf" && x.TransactionReference == kitRef);
                        if (!kitAlreadyDone)
                        {
                        ItemAdjustment iAdj = new ItemAdjustment();
                        iAdj.Date = DateTime.Now;
                        iAdj.ItemID = dl.SelectionId;
                        // get item av cost from Sage
                        await api.LoadOneItem(iAdj.ItemID, CurrentUser);
                        var Itm = _db.ItemsMasters.Where(x => x.CompanyID == CurrentUser.CoID && x.ID == iAdj.ItemID).FirstOrDefault();
                        decimal AvCost = (decimal)Itm.AverageCost;
                        iAdj.AverageCost = AvCost;
                        iAdj.Quantity = (decimal)dl.ReceiveQty; // ReceiveQty = PickedQty
                        iAdj.Reason = "" + docNum + " -  Adj in  for invoicing of " + dl.ItemDescription + " as Flexi-kit.";
                        iAdj.Created = DateTime.Now;
                        jsonBody = JsonConvert.SerializeObject(iAdj, Formatting.Indented);
                        if (CurrentUser.UATMode == false)
                        {
                            await SendItemAdjustment(CurrentUser, jsonBody);
                        }

                        // remove from MDF stock
                        ItemTransaction ItemTrans = new ItemTransaction();
                        ItemTrans.CompanyID = CurrentUser.CoID;
                        ItemTrans.DocumentID = 0;
                        ItemTrans.TransactionType = "Jc-Mf";
                        ItemTrans.ItemID = dl.SelectionId;
                        ItemTrans.ItemCode = dl.ItemCode;
                        ItemTrans.ItemDescription = dl.ItemDescription;
                        ItemTrans.Unit = dl.Unit;
                        ItemTrans.FromID = 0;
                        ItemTrans.ToID = _db.Stores.Where(x => x.StoreCode == dl.StoreCode && x.CompanyID == CurrentUser.CoID).Select(x => x.StoreID).FirstOrDefault();
                        ItemTrans.Qty = Convert.ToDecimal(dl.ReceiveQty * -1);
                        ItemTrans.DocumentType = 1;
                        ItemTrans.TransactionDate = DateTime.Now;
                        ItemTrans.ByRoleID = CurrentUser.RoleID; // roleid
                        ItemTrans.PriceExclusive = dl.Exclusive;
                        ItemTrans.AdditionalCosts = 0;
                        ItemTrans.TotalUnitPriceExclInclAdd = dl.Exclusive;
                        ItemTrans.TotalLineValExcl = ItemTrans.PriceExclusive * ItemTrans.Qty;
                        ItemTrans.TransactionReference = kitRef;
                        ItemTrans.LotNumber = dl.LotNumber;
                        ItemTrans.ExchRate = (decimal)dl.ExchRate;
                        // cost fields deliberately carry the selling price here; StoreAvgCost still tracks the true store cost
                        if (ItemTrans.Qty < 0)
                        {
                            ItemTrans.StoreAvgCost = StoreCosting.GetStoreAvgCost(_db, CurrentUser.CoID, (long)ItemTrans.ItemID, (long)ItemTrans.ToID);
                        }
                        else
                        {
                            ItemTrans.StoreAvgCost = StoreCosting.ComputeMovement(_db, CurrentUser.CoID, (long)ItemTrans.ItemID, (long)ItemTrans.ToID, ItemTrans.Qty ?? 0, ItemTrans.TotalLineValExcl ?? 0, out var _v);
                        }
                        _db.ItemTransactions.Add(ItemTrans);

                        Itm.QuantityOnHand = Itm.QuantityOnHand + ItemTrans.Qty;
                        // Durable NOW (its own commit): so a later failure + retry sees this
                        // line's adjustment already recorded and skips re-posting it to Sage.
                        _db.SaveChanges();
                        }   // end if (!kitAlreadyDone)
                        #endregion
                    }
                   
                    if (dl.isBundle == null || !(bool)dl.isBundle)
                    {
                        // Adding docuiment lines based on selection of DDNCSelect - sending no charge lines to Sage.
                        if (noCharge < 2)
                        {
                            DL.LineType = (int)dl.LineType;
                            DL.SelectionId = dl.SelectionId;
                            DL.Description = dl.ItemDescription;
                            DL.Quantity = (decimal)dl.ReceiveQty;
                            DL.UnitPriceExclusive = (decimal)dl.UnitPriceExclusive;
                            DL.UnitPriceInclusive = (decimal)dl.UnitPriceInclusive;
                            DL.Unit = dl.Unit;
                            DL.DiscountPercentage = (decimal)dl.DiscountPercentage;
                            DL.TaxPercentage = (decimal)dl.TaxPercentage;
                            DL.TaxTypeId = (int)dl.LineTaxTypeID;
                            DL.Exclusive = (decimal)dl.Exclusive;
                            DL.Discount = (decimal)dl.Discount;
                            DL.Tax = (decimal)dl.Tax;
                            DL.Total = (decimal)dl.Total;
                            DL.Comments = DocumentLineComment(dl.Comments,
                                                              dl.StoreCode == null ? null : dl.StoreCode.ToString(),
                                                              dl.LotNumber == null ? null : dl.LotNumber.ToString());

                            if (dl.AnalysisCategoryId1 != null) DL.AnalysisCategoryId1 = (long)dl.AnalysisCategoryId1;
                            if (dl.AnalysisCategoryId2 != null) DL.AnalysisCategoryId2 = (long)dl.AnalysisCategoryId2;
                            if (dl.AnalysisCategoryId3 != null) DL.AnalysisCategoryId3 = (long)dl.AnalysisCategoryId3;
                            // reset Qty to origiunal qty. SO Qty must remain as original, on item movement and tax invoice must reflect picked qty
                            DL.Quantity = origqty;
                            documentLines.Add(DL);
                        }
                        else if (noCharge == 2)
                        {
                            // if Price > 0
                            if (dl.Exclusive > 0) 
                            {
                                DL.LineType = (int)dl.LineType;
                                DL.SelectionId = dl.SelectionId;
                                DL.Description = dl.ItemDescription;
                                DL.Quantity = (decimal)dl.ReceiveQty;
                                DL.UnitPriceExclusive = (decimal)dl.UnitPriceExclusive;
                                DL.UnitPriceInclusive = (decimal)dl.UnitPriceInclusive;
                                DL.Unit = dl.Unit;
                                DL.DiscountPercentage = (decimal)dl.DiscountPercentage;
                                DL.TaxPercentage = (decimal)dl.TaxPercentage;
                                DL.TaxTypeId = (int)dl.LineTaxTypeID;
                                DL.Exclusive = (decimal)dl.Exclusive;
                                DL.Discount = (decimal)dl.Discount;
                                DL.Tax = (decimal)dl.Tax;
                                DL.Total = (decimal)dl.Total;
                                DL.Comments = DocumentLineComment(dl.Comments,
                                                                  dl.StoreCode == null ? null : dl.StoreCode.ToString(),
                                                                  dl.LotNumber == null ? null : dl.LotNumber.ToString());
                                if (dl.AnalysisCategoryId1 != null) DL.AnalysisCategoryId1 = (long)dl.AnalysisCategoryId1;
                                if (dl.AnalysisCategoryId2 != null) DL.AnalysisCategoryId2 = (long)dl.AnalysisCategoryId2;
                                if (dl.AnalysisCategoryId3 != null) DL.AnalysisCategoryId3 = (long)dl.AnalysisCategoryId3;
                                // reset Qty to original qty. SO Qty must remain as original, on item movement and tax invoice must reflect picked qty
                                DL.Quantity = origqty;
                                documentLines.Add(DL);
                            }
                            else
                            {
                                ItemAdjustment iAdj = new ItemAdjustment();
                                iAdj.ItemID = dl.SelectionId;
                                //await api.LoadOneItem(iAdj.ItemID, CurrentUser);
                                var itm = _db.ItemsMasters.Where(x => x.CompanyID == CurrentUser.CoID && x.ID == iAdj.ItemID).FirstOrDefault();
                                if ((bool)itm.Physical)
                                {
                                    // get item av cost from Sage
                                    decimal AvCost = (decimal)itm.AverageCost;
                                    // If NOT sending lines to Sage, all stock for no charge lines must be adjusted out. 
                                    iAdj.Date = DateTime.Now;
                                    iAdj.AverageCost = AvCost;
                                    iAdj.Quantity = (decimal)dl.ReceiveQty * -1;
                                    iAdj.Reason = "" + docNum + " -  Adj OUT for No-Charge Line: Invoicing of " + dl.ItemDescription;
                                    iAdj.Created = DateTime.Now;
                                    jsonBody = JsonConvert.SerializeObject(iAdj, Formatting.Indented);
                                    if (CurrentUser.UATMode == false)
                                    {
                                        await SendItemAdjustment(CurrentUser, jsonBody);
                                    }
                                }
                            }
                        }
                    }
                };

                // ── Job card internal lines: Sage stock and Cost of Sales ──────────────────────
                // Done BEFORE the Sales Order is sent, and recorded as it goes, so if anything
                // after this fails the next "Update Sage SO" posts only what is still missing.
                if (jcHide != null)
                {
                    if (documentLines.Count == 0)
                        return "This job card keeps its additional lines internal, but no line from the customer's order is going to Sage to carry them. Nothing was sent to Sage.";

                    // The first printed line is described by the Job Card Summary. Its price is the
                    // customer's own order price, untouched.
                    DocumentLine jcFirst = jcHeaderDL != null && documentLines.Contains(jcHeaderDL) ? jcHeaderDL : documentLines[0];
                    if (!string.IsNullOrWhiteSpace(jcHide.JCSummary)) jcFirst.Description = jcHide.JCSummary.Trim();

                    if (CurrentUser.UATMode == false && jcHiddenQty.Count > 0)
                    {
                        string jcRef = string.IsNullOrWhiteSpace(jcHide.JCNumber) ? ("JC" + jcHide.JCID) : jcHide.JCNumber.Trim();
                        foreach (var kv in jcHiddenQty)
                        {
                            long hItemId = kv.Key;
                            var hItem = _db.ItemsMasters.FirstOrDefault(x => x.CompanyID == CurrentUser.CoID && x.ID == hItemId);
                            if (hItem == null || hItem.Physical != true) continue;        // a service: no stock, no cost
                            // Only what has not been adjusted out on an earlier attempt.
                            decimal need = kv.Value - JobCardHide.AdjustedQty(_db, CurrentUser.CoID, docid, hItemId);
                            if (need <= 0) continue;

                            // Sage's CURRENT average: an adjustment sets the item's average, so sending
                            // a stale figure would revalue the item.
                            try { await api.LoadOneItem(hItemId, CurrentUser); _db.Entry(hItem).Reload(); } catch { }
                            decimal hAvg = hItem.AverageCost ?? 0;

                            ItemAdjustment hAdj = new ItemAdjustment();
                            hAdj.Date = DateTime.Now;
                            hAdj.ItemID = hItemId;
                            hAdj.AverageCost = hAvg;
                            hAdj.Quantity = need * -1;
                            string hReason = jcRef + " - materials used on job card: " + (hItem.Description ?? hItem.Code ?? "");
                            hAdj.Reason = hReason.Length > 100 ? hReason.Substring(0, 100) : hReason;
                            hAdj.Created = DateTime.Now;
                            JObject hRes = await api.APIPostDocumentAsync("ItemAdjustment", JsonConvert.SerializeObject(hAdj, Formatting.Indented), CurrentUser);
                            if (hRes == null || !hRes.ContainsKey("ID"))
                                return "Sage did not confirm the stock adjustment for " + (hItem.Code ?? "an item") + " on job card " + jcRef + ". The Sales Order was NOT updated. Click Update Sage SO again to continue.";
                            JobCardHide.Record(_db, CurrentUser.CoID, docid, jcHide.JCID, "A", hItemId, need, Math.Round(need * hAvg, 2), jcRef);
                        }

                        // One journal for whatever has been adjusted and not yet journalled:
                        // DEBIT Cost of Sales, CREDIT Stock Adjustment (which the adjustments debited).
                        decimal toJournal = JobCardHide.PostedAmount(_db, CurrentUser.CoID, docid, "A")
                                          - JobCardHide.PostedAmount(_db, CurrentUser.CoID, docid, "J");
                        if (toJournal > 0.005m)
                        {
                            string jRes = AddCostJournal.Post(CurrentUser, jcCosAcc, jcStockAdjAcc, toJournal, jcRef,
                                                              "Job card " + jcRef + " materials (" + docNum + ")");
                            if (jRes != AddCostJournal.Ok)
                                return "The stock for job card " + jcRef + " was adjusted in Sage, but the Cost of Sales journal was refused: " + jRes + ". The Sales Order was NOT updated. Fix the cause and click Update Sage SO again - nothing will be adjusted twice.";
                            JobCardHide.Record(_db, CurrentUser.CoID, docid, jcHide.JCID, "J", null, null, toJournal, jcRef);
                        }
                    }
                }

                #region CollateDocForsending
                if (CurrentUser.UATMode == false)
                {
                    SO.Header = SOH;
                    SO.Lines = documentLines;

                    // Sage's SalesOrder/Save REPLACES the whole document. This used to send a
                    // hand-built payload with eight header fields and the lines, so everything
                    // else on the order - both address blocks, the VAT number, discount, shipping -
                    // was wiped in Sage, and the tax invoice built from the order afterwards
                    // inherited the blanks. Start from the full order as Sage holds it, change only
                    // what this post changes, and send that back.
                    JObject fullSo = await api.GetOneSOFull(CurrentUser, docid);
                    if (fullSo == null || fullSo.Count == 0 || fullSo["ID"] == null)
                    {
                        retStr = "Could not read the Sales Order from Sage, so nothing was updated. Please try again.";
                        return retStr;
                    }
                    // The original lines are needed for a back order (built below); keep them before replacing.
                    bool balanceOwing = SOLines.Any(x => (x.QtyLeft ?? 0) > 0.0001m);
                    JObject origSoJson = balanceOwing ? (JObject)fullSo.DeepClone() : null;

                    fullSo.Remove("StatusId");            // status is set by the invoicing step, exactly as before
                    foreach (string k in ApiUrlCall.SageReadOnlySOFields)
                        fullSo.Remove(k);
                    fullSo["DeliveryDate"] = SOH.DeliveryDate;
                    fullSo["Date"] = SOH.Date;
                    fullSo["Message"] = SOH.Message;
                    fullSo["Reference"] = SOH.Reference;
                    if (SOH.SalesRepresentativeId > 0) fullSo["SalesRepresentativeId"] = SOH.SalesRepresentativeId;
                    fullSo["Lines"] = JArray.FromObject(documentLines);
                    jsonBody = fullSo.ToString(Formatting.Indented);

                    string SupInv = await SendSalesOrder(CurrentUser, jsonBody);
                    string SuppInvNum = "";
                    long SuppDocID = 0;
                    if (long.TryParse(SupInv.Split('|')[0], out long parsedValue))
                    {
                        SuppInvNum = SupInv.Split('|')[1].ToString();
                        SuppDocID = Convert.ToInt64(SupInv.Split('|')[0]);
                        DocNote Dnt = new DocNote
                        {
                            ID = 0,
                            CompanyId = CurrentUser.CoID,
                            DocumentHeaderId = SO.Header.ID,
                            NoteTypeId = 0,
                            Username = CurrentUser.UserEmail ?? CurrentUser.LoginName,
                            Created = DateTime.Now,
                            Note = "Ready To Invoice: " + DateTime.Now,
                            Completed = false
                        };
                        string jsonBodyN = JsonConvert.SerializeObject(Dnt, Formatting.Indented);
                        string DocN = await SendDocHeaderNote(CurrentUser, jsonBodyN);

                        // Back order: create a NEW Sales Order in Sage for the outstanding balance
                        // (QtyLeft > 0). It syncs back into SBMS on the next Sales Order load and then
                        // follows the normal pick -> invoice workflow. Reference links it to this SO.
                        if (balanceOwing && origSoJson != null && origSoJson.Count > 0)
                        {
                            JObject boJson = ConvertSOtoBackOrderSO(CurrentUser, origSoJson);
                            string BOResult = await SendBackOrderSO(CurrentUser, boJson.ToString());
                            if (long.TryParse(BOResult.Split('|')[0], out long boDocId))
                            {
                                // Balance transferred to the new SO - clear it off this order's lines so
                                // the invoice step can finalise this SO as "Invoiced".
                                foreach (var bl in SOLines.Where(x => (x.QtyLeft ?? 0) > 0)) bl.QtyLeft = 0;
                                _db.SaveChanges();   // persist the cleared balance NOW (its own commit) so a later failure + retry sees no outstanding balance and cannot create a 2nd back-order SO
                                notes.Add("Back order Sales Order " + BOResult.Split('|')[1] + " created for the outstanding balance.");
                            }
                            else
                            {
                                // QtyLeft stays owing, so this SO keeps "Partially Invoiced" as a visible
                                // flag that the balance SO was NOT created (update to Sage again to retry).
                                // Do NOT deactivate the order below, or the idempotency guard (Active==false)
                                // would block that retry and the balance would be silently lost.
                                backOrderFailed = true;
                                notes.Add("Warning: the back order Sales Order could not be created in Sage. " +
                                          "Click 'Update Sage SO' again to retry the outstanding balance.");
                            }
                        }
                    }
                    else
                    {
                        return SupInv;
                    }
                }
                    var DH = _db.DocHeaders.Where(x => x.DocID == docid).FirstOrDefault();
                    if (DH != null && !backOrderFailed)
                    {
                        DH.Active = false;
                        // update Job Car or picking slip header to Active=false
                        if (DH.LinkedJCID != null)
                        {
                            var jc = _db.JobCardsMasters.Where(x => x.JCID == DH.LinkedJCID && x.CustomerID == CurrentUser.CoID).FirstOrDefault();
                            if (jc != null)
                            {
                                jc.JCActive = false;
                            // set to "complete"
                                try
                                {
                                jc.JCWSID = _db.WorkStations.FirstOrDefault(x => x.CompanyID == CurrentUser.CoID && x.WSName.ToLower() == "complete").WSID;
                                }
                                catch { }    
                            }
                        }
                        else
                            if (DH.LinkedPSID != null)
                        {
                            var ps = _db.PickingSlipMasters.Where(x => x.PSID == DH.LinkedPSID && x.CustomerID == CurrentUser.CoID).FirstOrDefault();
                            if (ps != null)
                            {
                                ps.PSActive = false;
                            // set to "complete"
                                try
                                {
                                    ps.PSStationID = _db.PickSlipProcesses.FirstOrDefault(x => x.CompanyID == CurrentUser.CoID && x.PSName.ToLower() == "complete").PSPID;
                                }
                                catch { }
                            }
                        }
                        var DocLD = _db.DocLines.Where(x => x.CompanyID == CurrentUser.CoID && x.DocID == docid && x.SBCALineID == 0).ToList();
                        if (DocLD != null)
                        {
                            _db.DocLines.RemoveRange(DocLD);
                        }
                        _db.SaveChanges(); 
                }
                else
                {
                    retStr = "Error sending Sales Order to Sage, Please try again";
                }
                #endregion
                return retStr;
            }
           
        }

        private class DocNote
        {
            public int ID { get; set; }
            public long CompanyId { get; set; }
            public long DocumentHeaderId { get; set; }
            public long NoteTypeId { get; set; }
            public string Username { get; set; }
            public DateTime Created { get; set; }
            public string Note { get; set; }
            public bool Completed { get; set; }
        }

        public static async Task <string> SendItemAdjustment(UserDetails CurrentUser, string Item)
        {
            string doctype = "";
            doctype = "ItemAdjustment";
            ApiUrlCall Api = new ApiUrlCall();
            JObject parsedJSON = await Api.APIPostDocumentAsync(doctype, Item, CurrentUser);
            return "";
        }

        public static async Task <string> SendSalesOrder(UserDetails CurrentUser, string Doc)
        {
            string doctype = "";
            doctype = "SalesOrder";
            ApiUrlCall Api = new ApiUrlCall();
            JObject parsedJSON = await Api.APIUpdateSalesOrderAsync(doctype, Doc, CurrentUser);
            if (parsedJSON.HasValues)
            {
                return parsedJSON["ID"].ToString() + "|" + parsedJSON["DocumentNumber"].ToString();
            } else
            {
                return "Error sending Sales Order.";
            }
        }

        public static async Task <string> SendDocHeaderNote(UserDetails CurrentUser, string Doc)
        {
            string doctype = "";
            doctype = "DocumentHeaderNote";
            ApiUrlCall Api = new ApiUrlCall();
            JObject parsedJSON = await Api.APIPostDocumentAsync(doctype, Doc, CurrentUser);
            return parsedJSON["ID"].ToString() + "|" + parsedJSON["DocumentHeaderId"].ToString();
        }
        protected void lbtnUndo_Click(object sender, EventArgs e)
        {
            Guid guid;
            bool isValidGuid = Guid.TryParse(docguid, out guid);
            int Procid = 0; string ProcName = ""; int OldStat = 0;
            if (isValidGuid)
            {
                using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
                {
                    var DocH = _db.DocHeaders.Where(x => x.CompanyID == CurrentUser.CoID && x.DocGUID == guid).FirstOrDefault();
                    // Part delivery: re-open reverses ONE picking slip. An order delivered on
                    // several slips cannot be put back that way, so it is refused.
                    long undoDocId = DocH.DocID;
                    if (SageSend.IsRunning(CurrentUser.CoID, undoDocId)) { AlertHelper.ShowSweetAlert(this, "This order is being sent to Sage. Try again when it has finished.", "warning"); return; }
                    // Job card internal lines: once their stock adjustment / journal is in Sage it
                    // cannot be taken back from here, so the order cannot be re-opened.
                    if (JobCardHide.AnyPosted(_db, CurrentUser.CoID, undoDocId))
                    {
                        AlertHelper.ShowSweetAlert(this, "This order has job card lines that were adjusted in Sage as internal materials, so it cannot be re-opened.", "warning");
                        return;
                    }
                    if (CurrentUser.InvoiceWhenSOComplete
                        && _db.PickingSlipMasters.Count(x => x.CustomerID == CurrentUser.CoID && x.LinkedSOrdID == undoDocId) > 1)
                    {
                        AlertHelper.ShowSweetAlert(this, "This Sales Order was delivered in parts and cannot be re-opened.", "warning");
                        return;
                    }
                    DocH.Complete = false;
                    DocH.Active = true;
                    if (DocH.LinkedPSID > 0)
                    {
                        var Proc = _db.PickSlipProcesses.Where(x => x.CompanyID == CurrentUser.CoID && x.PSActive == true).OrderByDescending(x => x.Seq).ToList();
                        if (Proc.Count > 0)
                        {
                            // [1] = the station before "complete"; fall back to [0] when only
                            // one is configured (was an IndexOutOfRange crash → Undo impossible).
                            int idx = Proc.Count > 1 ? 1 : 0;
                            Procid = Proc[idx].PSPID;
                            ProcName = Proc[idx].PSName ?? "";
                        }
                        var PSH = _db.PickingSlipMasters.Where(x => x.PSID == DocH.LinkedPSID).FirstOrDefault();
                        if (PSH != null)
                        {
                            OldStat = (int)PSH.PSStationID;
                            PSH.PSActive = true;
                            PSH.PSComplete = false;
                            PSH.PSStatus = ProcName;
                            PSH.PSStationID = Procid;

                            // insert Picking Slip Transaction record
                            PickSlipTransaction PSract = new PickSlipTransaction
                            {
                                CompanyID = CurrentUser.CoID,
                                PSID = (int?)DocH.LinkedPSID,
                                FromStationID = OldStat,
                                ToStationID = Procid,
                                MoveDate = DateTime.Now,
                                MoveQty = 1,
                                MoveBy = CurrentUser.RoleID,
                                RejectQty = 0
                            };
                            _db.PickSlipTransactions.Add(PSract);
                            // re-add the items back to ItemsMaster stock on hand
                            var PSLines = _db.PickSlipLines.Where(x => x.CompanyID == CurrentUser.CoID && x.PSID == DocH.LinkedPSID).OrderBy(x => x.LineID).ToList();
                            if (PSLines != null)
                            {
                                foreach (var pl in PSLines)
                                {
                                    decimal Qty = (decimal)pl.Quantity;
                                    var Itm = _db.ItemsMasters.Where(x => x.CompanyID == CurrentUser.CoID && x.ID == pl.SelectionId).FirstOrDefault();
                                    if (Itm != null)
                                    {
                                        if (Itm.QuantityOnHand != null)
                                        {
                                            Itm.QuantityOnHand = Itm.QuantityOnHand + Qty;
                                        }
                                        else
                                        {
                                            Itm.QuantityOnHand = Qty;
                                        }
                                    }
                                }
                                _db.SaveChanges();
                            }
                        }

                    }
                    if (DocH.LinkedJCID > 0)
                    {
                        var JCWstat = _db.WorkStations.Where(x => x.CompanyID == CurrentUser.CoID && x.WSActive == true).OrderByDescending(x => x.Seq).ToList();
                        if (JCWstat.Count > 0)
                        {
                            // [1] = the station before "complete"; fall back to [0] when only
                            // one is configured (was an IndexOutOfRange crash → Undo impossible).
                            int idx = JCWstat.Count > 1 ? 1 : 0;
                            Procid = JCWstat[idx].WSID;
                            ProcName = JCWstat[idx].WSName ?? "";
                        }
                        var PJC = _db.JobCardsMasters.Where(x => x.JCID == DocH.LinkedJCID).FirstOrDefault();
                        if (PJC != null)
                        {
                            OldStat = (int)PJC.JCWSID;
                            PJC.JCActive = true;
                            PJC.JCComplete = false;
                            PJC.JCStatus = ProcName;
                            PJC.JCWSID = Procid;

                            // insert jobcardtransaction record
                            JobTransaction JTract = new JobTransaction
                            {
                                CompanyID = CurrentUser.CoID,
                                JCID = (int?)DocH.LinkedJCID,
                                FromStationID = OldStat,
                                ToStationID = Procid,
                                MoveDate = DateTime.Now,
                                MoveQty = PJC.JCQtyOfItems,
                                MoveBy = CurrentUser.RoleID,
                                RejectQty = 0
                            };
                            _db.JobTransactions.Add(JTract);
                           
                            // re-add the items back to ItemsMaster stock on hand
                            var JCLines = _db.JobCardLines.Where(x => x.CompanyID == CurrentUser.CoID && x.JCID == DocH.LinkedJCID && x.ItemCode != null).OrderBy(x => x.LineID).ToList();
                            if (JCLines != null)
                            {
                                foreach (var pl in JCLines)
                                {
                                    decimal Qty = (decimal)pl.Quantity;
                                    var Itm = _db.ItemsMasters.Where(x => x.CompanyID == CurrentUser.CoID && x.ID == pl.SelectionId).FirstOrDefault();
                                    Itm.QuantityOnHand = Itm.QuantityOnHand + Qty;
                                }
                                _db.SaveChanges();
                            }

                        }
                    }
                    _db.SaveChanges();
                    lbtnPrintDN.Attributes.Add("style", "display:none");
                    lbtnPost.Attributes.Add("style", "display:none");
                    lbtnUndo.Attributes.Add("style", "display:none");
                    string message = "Sales Order successfully re-opened for editing";
                    AlertHelper.ShowSweetAlert(this, message, "success");
                }
            }
        }


        /// <summary>
        /// The comment that goes on a document line - the SAME string for Sage and for the
        /// delivery note, so the paper the driver carries matches the invoice the customer
        /// gets. It was written out twice here and would have been a third time for the PDF;
        /// three copies of a five-branch ladder is three chances to drift apart.
        ///
        /// A serial line already carries "Serial No: a, b, c", put there at close-off, so it
        /// must NOT also be prefixed with the first serial as a lot - that names one unit
        /// twice and reads as if the whole line were that single lot.
        /// </summary>
        private static string DocumentLineComment(string comments, string storeCode, string lotNumber)
        {
            comments = comments ?? "";
            bool hasStore = !string.IsNullOrWhiteSpace(storeCode);
            bool hasLot   = !string.IsNullOrWhiteSpace(lotNumber);
            bool serialLine = comments.StartsWith("Serial No:", StringComparison.OrdinalIgnoreCase);

            if (serialLine) return hasStore ? "Store: " + storeCode + " : " + comments : comments;
            if (hasLot && hasStore) return "Store: " + storeCode + " - Lot # " + lotNumber + " : " + comments;
            if (hasStore) return "Store: " + storeCode + " : " + comments;
            if (hasLot) return "Lot # " + lotNumber + " : " + comments;
            return comments;
        }

        protected void lbtnDeliveries_Click(object sender, EventArgs e)
        {
            Response.Redirect("~/Deliveries.aspx?docid=" + lblDocID.Text, false);
        }

        // Courier waybill for the order's latest delivery (picking slip). Stored as that slip's POD number
        // (replacing any number given on print) - the same columns the Deliveries POD popup edits.
        protected void lbtnWaybill_Click(object sender, EventArgs e)
        {
            lblWaybillMsg.Text = "";
            ViewState["WaybillPSID"] = null;
            pnlWaybill.Visible = true;
            try
            {
                using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
                {
                    long co = CurrentUser.CoID;
                    // The latest slip with something picked: after a part delivery LinkedPSID already
                    // points at the new, untouched balance slip, not the delivery that just went out.
                    var slipIds = _db.PickingSlipMasters.Where(m => m.CustomerID == co && m.LinkedSOrdID == docid).Select(m => (long)m.PSID);
                    long psid = _db.PickSlipLines.Where(l => slipIds.Contains(l.PSID) && l.PickComplete == true).Max(l => (long?)l.PSID)
                             ?? _db.DocHeaders.Where(x => x.CompanyID == co && x.DocID == docid).Select(x => x.LinkedPSID).FirstOrDefault() ?? 0;
                    var pod = _db.Database.SqlQuery<Deliveries.PodRow>(
                        "SELECT PSID, PODNumber, PODComment, PODReceivedBy, PODConfirmedDate FROM dbo.PickingSlipMaster WHERE CustomerID = @p0 AND PSID = @p1", co, psid).FirstOrDefault();
                    if (pod == null) { lblWaybillMsg.Text = "No picking slip found for this order."; return; }
                    ViewState["WaybillPSID"] = pod.PSID;
                    lblWaybillSlip.Text = Server.HtmlEncode("Picking slip " + _db.PickingSlipMasters.Where(m => m.PSID == pod.PSID).Select(m => m.PSIntNumber).FirstOrDefault());
                    txtWaybill.Text = pod.PODNumber ?? "";
                    txtWaybillComment.Text = pod.PODComment ?? "";
                }
            }
            catch (Exception ex)
            {
                new ApiUrlCall().LogErrorToFile($"CoID:{CurrentUser.CoID} SO {lblDocNum.Text} open waybill failed: {ex.Message}");
                lblWaybillMsg.Text = "Could not open the waybill: " + Server.HtmlEncode(ex.Message);
            }
        }

        protected void lbtnWaybillSave_Click(object sender, EventArgs e)
        {
            if (!(ViewState["WaybillPSID"] is int psid)) return;
            string waybill = txtWaybill.Text.Trim();
            string comment = txtWaybillComment.Text.Trim();
            if (waybill.Length > 30) { lblWaybillMsg.Text = "Waybill number: 30 characters at most."; return; }
            if (comment.Length > 500) { lblWaybillMsg.Text = "Comment: 500 characters at most."; return; }
            try
            {
                using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
                {
                    _db.Database.ExecuteSqlCommand(
                        "UPDATE dbo.PickingSlipMaster SET PODNumber = @pod, PODComment = @comment WHERE PSID = @psid AND CustomerID = @co",
                        new System.Data.SqlClient.SqlParameter("@pod", waybill == "" ? (object)DBNull.Value : waybill),
                        new System.Data.SqlClient.SqlParameter("@comment", comment == "" ? (object)DBNull.Value : comment),
                        new System.Data.SqlClient.SqlParameter("@psid", psid),
                        new System.Data.SqlClient.SqlParameter("@co", CurrentUser.CoID));
                }
            }
            catch (Exception ex)
            {
                new ApiUrlCall().LogErrorToFile($"CoID:{CurrentUser.CoID} SO {lblDocNum.Text} save waybill {psid} failed: {ex.Message}");
                lblWaybillMsg.Text = "Not saved: " + Server.HtmlEncode(ex.Message);
                return;
            }
            pnlWaybill.Visible = false;
            AlertHelper.ShowSweetAlert(this, "Waybill saved.", "success");
        }

        protected void lbtnWaybillCancel_Click(object sender, EventArgs e)
        {
            pnlWaybill.Visible = false;
        }

        protected async void lbtnPrintDN_Click(object sender, EventArgs e)
        {
            // Delivery note layout (Configuration -> Company -> Delivery Note). Only "Detailed"
            // takes the new path; Standard, settings that cannot be read (script not run), or
            // any failure building the detailed note all print the standard note as before.
            bool printed = false;
            DnSettings dn = LoadDnSettings();
            if (dn != null && dn.DNLayout == 1)
            {
                try
                {
                    JObject dnOrder = await FetchDnCustomerAsync();
                    CreatePDFDetailed(dn, dnOrder);
                    printed = true;
                }
                catch (Exception ex)
                {
                    new ApiUrlCall().LogErrorToFile($"CoID:{CurrentUser.CoID} Detailed delivery note failed for {lblDocNum.Text} - {ex.Message}");
                }
            }
            if (!printed) CreatePDF();
            Response.Redirect($"~/ViewPDF.aspx?doc=" + CurrentUser.UserGuiD.ToString() + "\\DN_" + lblDocNum.Text, false);
        }

        private void CreatePDF()
        {
            string filepath = string.Empty, fname = string.Empty;
            var regfont = FontFactory.GetFont(Server.MapPath("~/fonts/Roboto-Regular.ttf"), 10, BaseColor.BLACK);
            var regfontS = FontFactory.GetFont(Server.MapPath("~/fonts/Roboto-Regular.ttf"), 8, BaseColor.BLACK);
            var medfont = FontFactory.GetFont(Server.MapPath("~/fonts/Roboto-Regular.ttf"), 11, BaseColor.BLACK);
            var headfont = FontFactory.GetFont(Server.MapPath("~/fonts/Roboto-Regular.ttf"), 18, BaseColor.BLACK);
            Guid DocGuid = Guid.Parse(docguid);
            using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
            {
                var DH = _db.DocHeaders.Where(x => x.DocGUID == DocGuid).FirstOrDefault();
                if (DH != null)
                {
                    iTextSharp.text.Document doc = new iTextSharp.text.Document(iTextSharp.text.PageSize.A4, 40, 40, 40, 40);

                    try
                    {
                        if (!Directory.Exists(Server.MapPath($"~\\PDFs\\" + CurrentUser.UserGuiD.ToString())))
                        {
                            Directory.CreateDirectory(Server.MapPath($"~\\PDFs\\" + CurrentUser.UserGuiD.ToString()));
                        }
                        filepath = Server.MapPath($"~\\PDFs\\" + CurrentUser.UserGuiD.ToString() + "\\DN_" + lblDocNum.Text + ".PDF");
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
                    cell.Rowspan = 6;
                    table.AddCell(cell);

                    cell = new PdfPCell(new Phrase("Delivery Note #", headfont));
                    cell.Border = 0;
                    cell.HorizontalAlignment = 2;
                    table.AddCell(cell);

                    // Part delivery: one note per delivery - the lines of the latest delivery, and
                    // its number carries the delivery's sequence (0000006-1, -2, -3).
                    var DocLines = _db.DocLines.Where(x => x.DocID == DH.DocID).OrderBy(x => x.LineID).ToList();
                    string dnNumber = DH.DocumentNumber.Replace("SO", "");
                    if (CurrentUser.InvoiceWhenSOComplete)
                    {
                        int dnSeq;
                        var dnLines = PartDelivery.DeliveryNoteLines(_db, CurrentUser.CoID, DH.DocID, DocLines, DH.Complete == true, out dnSeq);
                        if (dnSeq > 0) dnNumber = dnNumber + "-" + dnSeq;
                        if (dnLines != null) DocLines = dnLines;
                    }
                    cell = new PdfPCell(new Phrase(dnNumber, headfont));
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

                    cell = new PdfPCell(new Phrase("Address:", medfont));
                    cell.Border = 0;
                    cell.HorizontalAlignment = 2;
                    table.AddCell(cell);

                    cell = new PdfPCell(new Phrase((DH.DelAddress1 ?? "").ToString(), regfont));
                    cell.Border = 0;
                    cell.HorizontalAlignment = 2;
                    table.AddCell(cell);

                    cell = new PdfPCell(new Phrase("", medfont));
                    cell.Border = 0;
                    cell.HorizontalAlignment = 2;
                    table.AddCell(cell);

                    cell = new PdfPCell(new Phrase((DH.DelAddress2 ?? "").ToString(), regfont));
                    cell.Border = 0;
                    cell.HorizontalAlignment = 2;
                    table.AddCell(cell);

                    cell = new PdfPCell(new Phrase("", medfont));
                    cell.Border = 0;
                    cell.HorizontalAlignment = 2;
                    table.AddCell(cell);

                    cell = new PdfPCell(new Phrase((DH.DelAddress3 ?? "").ToString(), regfont));
                    cell.Border = 0;
                    cell.HorizontalAlignment = 2;
                    table.AddCell(cell);

                    cell = new PdfPCell(new Phrase("", medfont));
                    cell.Border = 0;
                    cell.HorizontalAlignment = 2;
                    table.AddCell(cell);

                    cell = new PdfPCell(new Phrase((DH.DelAddress4 ?? "").ToString(), regfont));
                    cell.Border = 0;
                    cell.HorizontalAlignment = 2;
                    table.AddCell(cell);
                    doc.Add(table);
                    #endregion

                    #region messages
                    PdfPTable tableM = new PdfPTable(2);
                    PdfPCell cellM;
                    tableM.SpacingBefore = 15f;
                    tableM.TotalWidth = doc.PageSize.Width - 80;
                    tableM.LockedWidth = true;

                    // get delivery notes from Picking slip or Job card
                    string DelMsg = string.Empty;
                    if (DH.LinkedJCID != null)
                    {
                        DelMsg = _db.JobCardsMasters.Where(x => x.CustomerID == CurrentUser.CoID && x.JCID == DH.LinkedJCID).Select(x => x.JCDeliveryMessage).FirstOrDefault();
                    }
                    else if (DH.LinkedPSID != null)
                    {
                        DelMsg = _db.PickingSlipMasters.Where(x => x.CustomerID == CurrentUser.CoID && x.PSID == DH.LinkedPSID).Select(x => x.PSDeliverMessage).FirstOrDefault();
                    }
                    cellM = new PdfPCell(new Phrase("Delivery Notes:- " + Environment.NewLine + (DelMsg ?? "").ToString(), regfont));
                    cellM.HorizontalAlignment = 0;
                    cellM.FixedHeight = 80f; ;
                    tableM.AddCell(cellM);

                    cellM = new PdfPCell(new Phrase("Message:- " + Environment.NewLine + (DH.Message ?? "").ToString(), regfont));
                    cellM.HorizontalAlignment = 0;
                    cellM.FixedHeight = 60f; ;
                    tableM.AddCell(cellM);

                    doc.Add(tableM);
                    #endregion

                    #region HeaderRow
                    PdfPTable table4 = new PdfPTable(7);
                    PdfPCell cell4;
                    table4.SpacingBefore = 15f;
                    table4.SetWidths(new int[] { 50, 150, 90, 30, 90, 50, 80 });
                    table4.TotalWidth = doc.PageSize.Width - 80;
                    table4.LockedWidth = true;

                    cell4 = new PdfPCell(new Phrase("Item Code", regfont));
                    cell4.HorizontalAlignment = 0;
                    cell4.BackgroundColor = BaseColor.LIGHT_GRAY;
                    cell4.BorderColor = new BaseColor(211, 211, 211);
                    table4.AddCell(cell4);

                    cell4 = new PdfPCell(new Phrase("Description", regfont));
                    cell4.HorizontalAlignment = 1;
                    cell4.BackgroundColor = BaseColor.LIGHT_GRAY;
                    cell4.BorderColor = new BaseColor(211, 211, 211);
                    table4.AddCell(cell4);

                    cell4 = new PdfPCell(new Phrase("Bar Code", regfont));
                    cell4.HorizontalAlignment = 1;
                    cell4.BackgroundColor = BaseColor.LIGHT_GRAY;
                    cell4.BorderColor = new BaseColor(211, 211, 211);
                    table4.AddCell(cell4);

                    cell4 = new PdfPCell(new Phrase("Unit", regfont));
                    cell4.HorizontalAlignment = 1;
                    cell4.BackgroundColor = BaseColor.LIGHT_GRAY;
                    cell4.BorderColor = new BaseColor(211, 211, 211);
                    table4.AddCell(cell4);

                    cell4 = new PdfPCell(new Phrase("Lot Number", regfont));
                    cell4.HorizontalAlignment = 1;
                    cell4.BackgroundColor = BaseColor.LIGHT_GRAY;
                    cell4.BorderColor = new BaseColor(211, 211, 211);
                    table4.AddCell(cell4);

                    cell4 = new PdfPCell(new Phrase("Qty", regfont));
                    cell4.HorizontalAlignment = 1;
                    cell4.BackgroundColor = BaseColor.LIGHT_GRAY;
                    cell4.BorderColor = new BaseColor(211, 211, 211);
                    table4.AddCell(cell4);

                    cell4 = new PdfPCell(new Phrase("Accept", regfont));
                    cell4.HorizontalAlignment = 1;
                    cell4.BackgroundColor = BaseColor.LIGHT_GRAY;
                    cell4.BorderColor = new BaseColor(211, 211, 211);
                    table4.AddCell(cell4);

                    #endregion

                    // Job card internal lines are not the customer's business: left off the note,
                    // and the first printed line carries the Job Card Summary as its description.
                    // (If no line has a Sage id this is a picking-slip list, not a job card order.)
                    JobCardHide.JobInfo dnJob = JobCardHide.ForOrder(_db, CurrentUser.CoID, DH.DocID);
                    bool dnHide = dnJob != null && !dnJob.PrintAllLines && DocLines.Any(x => x.SBCALineID != 0);
                    long? dnHdr = dnHide ? JobCardHide.HeaderLineId(_db, CurrentUser.CoID, dnJob.JCID) : null;   // full-order job card's header line
                    bool dnFirstPrinted = true;
                    foreach (var DL in DocLines)
                    {
                        if (dnHide && DL.SBCALineID == 0) continue;
                        string dnDescription = DL.ItemDescription ?? "";
                        if (dnHide && (dnHdr != null ? DL.SBCALineID == dnHdr : dnFirstPrinted) && !string.IsNullOrWhiteSpace(dnJob.JCSummary)) dnDescription = dnJob.JCSummary.Trim();
                        dnFirstPrinted = false;
                        cell4 = new PdfPCell(new Phrase(DL.ItemCode ?? "", regfont));
                        cell4.HorizontalAlignment = 0;
                        cell4.FixedHeight = 20f;
                        cell4.VerticalAlignment = Element.ALIGN_MIDDLE;
                        cell4.BorderColor = new BaseColor(211, 211, 211);
                        table4.AddCell(cell4);

                        cell4 = new PdfPCell(new Phrase(dnDescription, regfont));
                        cell4.HorizontalAlignment = 0;
                        cell4.VerticalAlignment = Element.ALIGN_MIDDLE;
                        cell4.BorderColor = new BaseColor(211, 211, 211);
                        table4.AddCell(cell4);

                        string Barcode = _db.ItemBarCodeLinks.Where(x => x.ItemID == DL.SelectionId && x.QtyPerBarcode == 1).Select(x => x.BarCode).FirstOrDefault() ?? "";
                        cell4 = new PdfPCell(new Phrase(Barcode, regfont));
                        cell4.HorizontalAlignment = 0;
                        cell4.VerticalAlignment = Element.ALIGN_MIDDLE;
                        cell4.BorderColor = new BaseColor(211, 211, 211);
                        table4.AddCell(cell4);

                        cell4 = new PdfPCell(new Phrase(DL.Unit ?? "", regfont));
                        cell4.HorizontalAlignment = 1;
                        cell4.VerticalAlignment = Element.ALIGN_MIDDLE;
                        cell4.BorderColor = new BaseColor(211, 211, 211);
                        table4.AddCell(cell4);

                        // On a serial line the lot field holds only the FIRST serial - it is kept
                        // so anything expecting a single lot has something to show. Printing it
                        // here put one of the serials under a "Lot Number" heading, directly above
                        // a row that already lists them all. Each thing is stated once.
                        bool dnSerialLine = (DL.Comments ?? "").StartsWith("Serial No:", StringComparison.OrdinalIgnoreCase);
                        cell4 = new PdfPCell(new Phrase(dnSerialLine ? "" : (DL.LotNumber ?? "").ToString(), regfont));
                        cell4.HorizontalAlignment = 1;
                        cell4.VerticalAlignment = Element.ALIGN_MIDDLE;
                        cell4.BorderColor = new BaseColor(211, 211, 211);
                        table4.AddCell(cell4);

                        // WHAT IS ACTUALLY GOING, not what was ordered.
                        //
                        // This printed DL.Quantity - the ordered qty - while the Sage invoice bills
                        // ReceiveQty, the picked qty. On a short pick the customer signed a note for
                        // 3 and received 2, and was invoiced for 2. The serial list is what made it
                        // visible: three claimed, two serials listed.
                        //
                        // Falls back to the ordered qty when nothing is picked yet, so a note printed
                        // before picking still shows the order rather than a column of zeros.
                        decimal dnPicked = DL.ReceiveQty ?? 0;
                        decimal dnQty = dnPicked > 0 ? dnPicked : (DL.Quantity ?? 0);
                        cell4 = new PdfPCell(new Phrase(
                            Convert.ToDecimal(ApiUrlCall.NumberToDecimal(dnQty.ToString(), CurrentUser.CompanyDecPlaces)).ToString(), regfont));
                        cell4.HorizontalAlignment = 1;
                        cell4.VerticalAlignment = Element.ALIGN_MIDDLE;
                        cell4.BorderColor = new BaseColor(211, 211, 211);
                        table4.AddCell(cell4);

                        cell4 = new PdfPCell(new Phrase("", regfont));
                        cell4.BorderColor = new BaseColor(211, 211, 211);  // RGB values for light gray
                        table4.AddCell(cell4);

                        // The line's comment - on a serial line that is "Serial No: a, b, c",
                        // the units actually picked. Built by the SAME method that builds the
                        // Sage payload, so the note the customer signs lists exactly what the
                        // invoice will show. Spans the row rather than adding a column, so a
                        // line with no comment costs nothing.
                        string dnComment = DocumentLineComment(DL.Comments,
                                                               DL.StoreCode == null ? null : DL.StoreCode.ToString(),
                                                               DL.LotNumber == null ? null : DL.LotNumber.ToString());
                        if (!string.IsNullOrWhiteSpace(dnComment))
                        {
                            cell4 = new PdfPCell(new Phrase(dnComment, regfont));
                            cell4.Colspan = 7;
                            cell4.HorizontalAlignment = 0;
                            cell4.PaddingLeft = 6f;
                            cell4.PaddingBottom = 4f;
                            cell4.BorderColor = new BaseColor(211, 211, 211);
                            table4.AddCell(cell4);
                        }

                    }
                    doc.Add(table4);
                    doc.AddTitle("Delivery Note: ");
                    //doc.AddSubject("Classroom Review Instrument");
                    doc.AddAuthor("Data Fusion");
                    doc.Close();

                }
            }
        }

        // Set by BindGrid: this order's job card keeps the lines it added internal.
        private bool _hideAdded = false;

        protected void GridPOLines_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            // Job card internal line (no Sage line id): shown lighter so it reads as not invoiced.
            if (_hideAdded && e.Row.RowType == DataControlRowType.DataRow)
            {
                var tl = e.Row.DataItem as TempDocLine;
                if (tl != null && tl.SBCALineID == 0)
                {
                    e.Row.ForeColor = System.Drawing.Color.Gray;
                    e.Row.Font.Italic = true;
                }
            }
            if (CurrentUser.CompanyUseLotNumbers == false)
            {
                e.Row.Cells[6].Visible = false;
            }
            e.Row.Cells[0].Visible = false;
        }

        protected async void lbtnReload_Click(object sender, EventArgs e)
        {
            long docid = Convert.ToInt64(lblDocID.Text); int psid = 0;
            if (SageSend.IsRunning(CurrentUser.CoID, docid)) { AlertHelper.ShowSweetAlert(this, "This order is being sent to Sage. Try again when it has finished.", "warning"); return; }
            using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
            {
                var DocH = _db.DocHeaders.Where(x => x.DocID == docid && x.CompanyID == CurrentUser.CoID).FirstOrDefault();
                if (DocH != null)
                {
                    // remove the DocHeader, DocLines, PickingSlipMaster and PickSlipLines
                    if (DocH.LinkedPSID != null && DocH.LinkedPSID > 0)
                        psid = (int)DocH.LinkedPSID;

                    _db.DocHeaders.Remove(DocH);
                }

                var DocLD = _db.DocLines.Where(x => x.CompanyID == CurrentUser.CoID && x.DocID == docid).ToList();
                if (DocLD != null)
                {
                    _db.DocLines.RemoveRange(DocLD);
                }

                if (psid > 0)
                {
                    var psh = _db.PickingSlipMasters.Where(x => x.PSID == psid && x.CustomerID == CurrentUser.CoID).FirstOrDefault();
                    if (psh != null)_db.PickingSlipMasters.Remove(psh);

                    var psl = _db.PickSlipLines.Where(x => x.PSID == psid && x.CompanyID == CurrentUser.CoID).ToList();
                    if (psl != null) _db.PickSlipLines.RemoveRange(psl);
                }
                
                _db.SaveChanges();
            }
            await ApiUrlCall.GetOneSalesOrder(CurrentUser,  docid);
            await LoadOrder();
            string message = "Sales Order reloaded successfully.";
            AlertHelper.ShowSweetAlert(this, message, "success");
        }
        protected void lbtnDelSO_Click(object sender, EventArgs e)
        {
            using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
            {
                var thispo = _db.GetOneDocHeaderFromDocID(CurrentUser.CoID, docguid).FirstOrDefault();
                if (thispo != null)
                {
                    if (thispo.LinkedJCNum != null)
                    {
                        string message = "Cannot delete Sales Order, it is linked to Job Card: " + thispo.LinkedJCNum + " Please delete the Job Card first.";
                        AlertHelper.ShowSweetAlert(this, message, "warning");
                        return;
                    } else if (thispo.LinkedPSNum != null)
                    {
                        string message = "Cannot delete Sales Order, it is linked to Picking Slip: " + thispo.LinkedPSNum + " Please delete the Picking Slip first.";
                        AlertHelper.ShowSweetAlert(this, message, "warning");
                        return;
                    }

                  var docid = thispo.DocID; 
                    if (SageSend.IsRunning(CurrentUser.CoID, docid)) { AlertHelper.ShowSweetAlert(this, "This order is being sent to Sage. Try again when it has finished.", "warning"); return; }
                  var dh = _db.DocHeaders.Where(x => x.DocID == docid && x.CompanyID == CurrentUser.CoID).FirstOrDefault();
                    _db.DocHeaders.Remove(dh);
                    var dl = _db.DocLines.Where(x=>x.CompanyID == CurrentUser.CoID && x.DocID == docid).ToList();
                    _db.DocLines.RemoveRange(dl);
                    _db.SaveChanges();
                    Response.Redirect("~/OSSalesOrders.aspx", true);
                }
            }
        }
        public static async Task<string> SendTaxInvoice(UserDetails CurrentUser, string Doc)
        {
            string doctype = "";
            doctype = "TaxInvoice";
            ApiUrlCall Api = new ApiUrlCall();
            JObject parsedJSON = await Api.APIPostDocumentAsync(doctype, Doc, CurrentUser);
            if (parsedJSON.ContainsKey("ID"))
            {
                return parsedJSON["ID"].ToString() + "|" + parsedJSON["DocumentNumber"].ToString();
            }
            else
            {
                return parsedJSON.ToString();
            }
        }

        // Back order: same mechanics as SendTaxInvoice, but the payload is posted as a
        // SalesOrder (SalesOrder/Save) to create the new SO for the outstanding balance.
        public static async Task<string> SendBackOrderSO(UserDetails CurrentUser, string Doc)
        {
            string doctype = "";
            doctype = "SalesOrder";
            ApiUrlCall Api = new ApiUrlCall();
            JObject parsedJSON = await Api.APIPostDocumentAsync(doctype, Doc, CurrentUser);
            if (parsedJSON.ContainsKey("ID"))
            {
                return parsedJSON["ID"].ToString() + "|" + parsedJSON["DocumentNumber"].ToString();
            }
            else
            {
                return parsedJSON.ToString();
            }
        }

        // Back order: build the new balance SO from the FULL original SO JSON (fetched via
        // GetOneSOFull before the original was updated). Mirrors ConvertSOtoTaxInvoice, except
        // the result stays a Sales Order: quantities become the outstanding balance (QtyLeft)
        // and fully-picked lines are dropped.
        private static JObject ConvertSOtoBackOrderSO(UserDetails CurrentUser, JObject soJson)
        {
            if (soJson == null || soJson.Count == 0) return new JObject();

            // Clone original SO JSON so we don't mutate it
            JObject boJson = (JObject)soJson.DeepClone();
            // Remove identifiers so SalesOrder/Save creates a NEW document
            boJson.Remove("ID");
            boJson.Remove("DocumentNumber");
            boJson.Remove("StatusId");

            // Update header fields for the balance SO
            boJson["Date"] = DateTime.Now.ToString("yyyy-MM-dd");
            boJson["Reference"] = ("B/O " + (soJson["DocumentNumber"]?.ToString() ?? "")).Trim();

            // The original delivery/due date may be in the past; Sage rejects a due date
            // earlier than the new SO's posting date, so bump it to today when needed.
            if (!DateTime.TryParse(boJson["DeliveryDate"]?.ToString(), out DateTime delDate) || delDate.Date < DateTime.Now.Date)
            {
                boJson["DeliveryDate"] = DateTime.Now.ToString("yyyy-MM-dd");
            }
            if (boJson["DueDate"] != null)
            {
                if (!DateTime.TryParse(boJson["DueDate"]?.ToString(), out DateTime dueDate) || dueDate.Date < DateTime.Now.Date)
                {
                    boJson["DueDate"] = DateTime.Now.ToString("yyyy-MM-dd");
                }
            }

            // Same strip as PostOrder (incl. FromDocument*: the new balance order is not "from" the
            // original quote, and Sage rejects the Save if those fields are echoed back).
            foreach (string k in ApiUrlCall.SageReadOnlySOFields)
                boJson.Remove(k);

            // Update Lines: only lines with an outstanding balance, at the balance quantity
            if (soJson["Lines"] is JArray soLines)
            {
                JArray boLines = new JArray();
                using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
                {
                    foreach (JObject line in soLines)
                    {
                        var id = line["ID"]?.Value<long>() ?? 0;
                        decimal qtyLeft = _db.DocLines.Where(x => x.CompanyID == CurrentUser.CoID && x.SBCALineID == id).Select(x => x.QtyLeft ?? 0).FirstOrDefault();
                        if (qtyLeft <= 0) continue;

                        JObject newLine = new JObject
                        {
                            ["SelectionId"] = line["SelectionId"],
                            ["TaxTypeId"] = line["TaxTypeId"],
                            ["Description"] = line["Description"],
                            ["LineType"] = line["LineType"],
                            ["Quantity"] = qtyLeft,
                            ["UnitPriceExclusive"] = line["UnitPriceExclusive"],
                            ["UnitPriceInclusive"] = line["UnitPriceInclusive"],
                            ["TaxPercentage"] = line["TaxPercentage"],
                            ["DiscountPercentage"] = line["DiscountPercentage"],
                            ["Exclusive"] = line["Exclusive"],
                            ["Discount"] = line["Discount"],
                            ["Tax"] = line["Tax"],
                            ["Total"] = line["Total"],
                            ["Unit"] = line["Unit"],
                            ["Comments"] = line["Comments"] ?? "",
                            ["CurrencyId"] = line["CurrencyId"],
                            ["UnitCost"] = line["UnitCost"],
                            ["ExchangeRate"] = line["ExchangeRate"] ?? soJson["Customer_ExchangeRate"] // use header as fallback
                        };
                        boLines.Add(newLine);
                    }
                }
                boJson["Lines"] = boLines;
            }

            return boJson;
        }
        // Runs in the background (SendToSage): no page, controls or Session here.
        // Returns "OK|<invoice number>", or why the invoice was not created.
        internal static async Task<string> GenerateTaxInvoice(UserDetails CurrentUser, long docidS)
        {
            try
            {
                ApiUrlCall ApiC = new ApiUrlCall();

                // Idempotency guard: never generate a second tax invoice for an order that is
                // already fully invoiced. Blocks double-click / postback re-fire / retry-after-
                // success / a 2nd user re-invoicing. Only "Invoiced" (the terminal state this
                // method sets on success) is blocked — "Partially Invoiced" is allowed through so
                // an outstanding balance can still be invoiced.
                using (SBMSEntities _dbGuard = new SBMSEntities(Config.GetConnectionString()))
                {
                    var hdrGuard = _dbGuard.DocHeaders.FirstOrDefault(x => x.CompanyID == CurrentUser.CoID && x.DocID == docidS);
                    if (hdrGuard != null && hdrGuard.Status == "Invoiced")
                    {
                        return "This Sales Order has already been invoiced.";
                    }
                }

                // 1) Get full Sales Order JSON
                JObject soJson = await ApiC.GetOneSOFull(CurrentUser, docidS);

                if (soJson != null && soJson.Count > 0)
                {       
                    // 2) Post updated Sales Order back to Sage
                    // DO NOT REMOVE: this is what sets the SO to "Invoiced" in Sage. GetOneSOFull (step 1)
                    // stamps StatusId = 4 on the fetched copy; this post is the only place that status is
                    // sent to Sage. Without it every invoiced SO stays "Pending" in Sage.
                    string soResponse = await SendSalesOrder(CurrentUser, soJson.ToString());

                    // 3) Convert to Tax Invoice JSON
                    JObject taxInvoiceJson = ConvertSOtoTaxInvoice(CurrentUser, soJson);
                    // 4) Send Tax Invoice
                    string response = await SendTaxInvoice(CurrentUser, taxInvoiceJson.ToString());

                    // Success is signalled by the "ID|DocumentNumber" shape (SendTaxInvoice
                    // returns raw error JSON otherwise). Without this check a transient Sage
                    // failure (timeout / 401 / validation) was reported as success, the order
                    // was set "Invoiced", and the idempotency guard then blocked every retry -
                    // so the invoice was silently never raised in Sage. On failure we surface
                    // the error and leave Status untouched so the operator can retry.
                    bool invoiceOk = !string.IsNullOrEmpty(response)
                                     && response.Contains("|")
                                     && long.TryParse(response.Split('|')[0], out _);
                    if (!invoiceOk)
                    {
                        ApiC.LogErrorToFile($"CoID:{CurrentUser.CoID} SalesOrder GenerateTaxInvoice Sage error DocID:{docidS} - {response}");
                        return "The tax invoice was NOT created in Sage. Nothing was changed - please try again. (Sage response: "
                            + System.Text.RegularExpressions.Regex.Replace(response ?? "no response", "[\r\n]+", " ") + ")";
                    }

                    string docNumber = response.Split('|')[1];
                    using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
                    {
                        var thispo = _db.DocHeaders.Where(x => x.CompanyID == CurrentUser.CoID && x.DocID == docidS).FirstOrDefault();
                        // Back order: QtyLeft > 0 means the balance SO has not been created in Sage yet
                        // (creation happens in PostOrder) - keep "Partially Invoiced" as a visible flag;
                        // otherwise finalise as "Invoiced".
                        bool stillOwing = _db.DocLines.Any(x => x.DocID == docidS && (x.QtyLeft ?? 0) > 0.0001m);
                        thispo.Status = stillOwing ? "Partially Invoiced" : "Invoiced";
                        _db.SaveChanges();
                     }

                    return "OK|" + docNumber;
                }
                return "Sales Order not found";
            }
            catch (Exception ex)
            {
                new ApiUrlCall().LogErrorToFile($"CoID:{CurrentUser.CoID} SalesOrder GenerateTaxInvoice DocID:{docidS} - {ex}");
                return "Error: " + ex.Message;
            }
        }
        private static JObject ConvertSOtoTaxInvoice(UserDetails CurrentUser, JObject soJson)
        {
            if (soJson == null || soJson.Count == 0) return new JObject();

            // Clone original SO JSON so we don't mutate it
            JObject invoiceJson = (JObject)soJson.DeepClone();   
            // Remove Sales Order specific identifiers
            invoiceJson.Remove("ID");
            invoiceJson.Remove("DocumentNumber");
            invoiceJson.Remove("StatusId");
            invoiceJson.Remove("DeliveryDate");

            // Update header fields for Tax Invoice
            invoiceJson["FromDocument"] = "SalesOrder";
            invoiceJson["FromDocumentId"] = soJson["ID"];
            invoiceJson["Date"] = DateTime.Now.ToString("yyyy-MM-dd");
            invoiceJson["DueDate"] = DateTime.Now.ToString("yyyy-MM-dd");

            invoiceJson.Remove("Modified");
            invoiceJson.Remove("Created");
            invoiceJson.Remove("Printed");
            invoiceJson.Remove("Editable");
            invoiceJson.Remove("HasAttachments");
            invoiceJson.Remove("HasNotes");
            invoiceJson.Remove("HasSpecialCountryTax");
            invoiceJson.Remove("Status");

            // Update Lines
            if (soJson["Lines"] is JArray soLines)
            {
                JArray invoiceLines = new JArray();
                foreach (JObject line in soLines)
                {
                    decimal pickQty = 0;
                    bool skipLine = false;
                    // get picked quantity from local db and send this quantity to the Invoice in Sage.
                    using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
                    {
                        var id = line["ID"]?.Value<long>() ?? 0;
                        var dl = _db.DocLines.Where(x => x.CompanyID == CurrentUser.CoID && x.SBCALineID == id).Select(x => new { x.ReceiveQty, x.LineType }).FirstOrDefault();
                        if (dl != null)
                        {
                            pickQty = dl.ReceiveQty ?? 0;
                            // Stock lines (LineType 0): invoice only the qty picked this cycle. If nothing was
                            // picked the line is fully back-ordered, so drop it from this invoice entirely.
                            if (dl.LineType == 0)
                            {
                                if (pickQty <= 0) skipLine = true;
                            }
                            else if (pickQty <= 0)
                            {
                                // Non-stock line (charge/comment/service): always invoice the full qty.
                                pickQty = line["Quantity"]?.Value<decimal>() ?? 0;
                            }
                        }
                        else if (pickQty <= 0)
                        {
                            pickQty = line["Quantity"]?.Value<decimal>() ?? 0;
                        }
                    }
                    if (skipLine) continue;

                    JObject newLine = new JObject
                    {
                        ["SelectionId"] = line["SelectionId"],
                        ["TaxTypeId"] = line["TaxTypeId"],
                        ["Description"] = line["Description"],
                        ["LineType"] = line["LineType"],
                        ["Quantity"] =pickQty,
                        ["UnitPriceExclusive"] = line["UnitPriceExclusive"],
                        ["UnitPriceInclusive"] = line["UnitPriceInclusive"],
                        ["TaxPercentage"] = line["TaxPercentage"],
                        ["DiscountPercentage"] = line["DiscountPercentage"],
                        ["Exclusive"] = line["Exclusive"],
                        ["Discount"] = line["Discount"],
                        ["Tax"] = line["Tax"],
                        ["Total"] = line["Total"],
                        ["Unit"] = line["Unit"],
                        ["Comments"] = line["Comments"] ?? "",
                        ["CurrencyId"] = line["CurrencyId"],
                        ["UnitCost"] = line["UnitCost"],
                        ["ExchangeRate"] = line["ExchangeRate"] ?? soJson["Customer_ExchangeRate"] // use header as fallback
                    };
                    invoiceLines.Add(newLine);
                }
                invoiceJson["Lines"] = invoiceLines;
            }

            return invoiceJson;
        }
        protected async void lbtnTaxInv_Click(object sender, EventArgs e)
        {
            SageSend.Row sent = await SendToSage(SageSend.Invoice);
            if (sent == null || sent.IsRunning()) return;   // the banner says it is still sending
            AlertHelper.ShowSweetAlert(this, sent.Ok == true ? sent.Message : (sent.Message ?? "The tax invoice was not created."), sent.Ok == true ? "success" : "error");
        }
    }
}