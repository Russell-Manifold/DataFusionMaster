using Newtonsoft.Json.Linq;
using SBMS.Classes;
using SBMS.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.UI.WebControls;

namespace SBMS
{
    /// <summary>
    /// Job card costing on the Sales Order screen (for the person closing off and invoicing -
    /// factory staff never see prices). Shown once the job card has closed off: the materials
    /// drawn on the ADDED lines with their cost and selling rate, the job price on the order's
    /// service line (editable until the order is posted to Sage), and the margin at that price.
    /// </summary>
    public partial class SalesOrder
    {
        /// <summary>
        /// Job cards are raised from a ONE-line sales order whose line is a Service item: that
        /// line is the job itself (header only), materials are added on the job card. Returns
        /// the message to show when the order does not qualify, or null when it does.
        /// </summary>
        private string JobCardRuleError(SBMSEntities _db, long docId)
        {
            if (JobCardHide.FullOrderJobCards(_db, CurrentUser.CoID))
                return FullOrderRuleError(_db, docId);
            const string how = " Set the job up as a Service item in Sage, put it on the order as the only line, and add the materials on the job card itself.";
            var lines = _db.DocLines.Where(x => x.DocID == docId).OrderBy(x => x.LineID).ToList();
            if (lines.Count != 1)
                return "Job cards are raised from a sales order with ONE line. This order has " + lines.Count + "." + how;
            var ln = lines[0];
            var itm = _db.ItemsMasters.FirstOrDefault(x => x.CompanyID == CurrentUser.CoID && x.ID == ln.SelectionId);
            if (ln.LineType != 0 || itm == null)
                return "The order line must be a Service item, not a GL account line." + how;
            if (itm.Physical == true)
                return "The order line '" + (ln.ItemCode ?? "") + "' is a stock item. A job card's line is the job itself, a Service item. To sell stock create a picking slip; to make stock create a works order." + how;
            return null;
        }

        // ── Job cards from full sales orders (company switch) ───────────────────────────
        // The order may have many lines. The user picks which of its Service lines is the job
        // card header (the job itself); every other line comes onto the job card as a normal line.

        /// <summary>The order's Service item lines from Sage, in order: the header-line candidates.</summary>
        private List<DocLine> ServiceLines(SBMSEntities _db, long docId)
        {
            long coId = CurrentUser.CoID;
            var lines = _db.DocLines.Where(x => x.DocID == docId && x.LineType == 0 && x.SBCALineID != 0).OrderBy(x => x.LineID).ToList();
            var ids = lines.Select(x => x.SelectionId).Distinct().ToList();
            var svc = _db.ItemsMasters.Where(x => x.CompanyID == coId && ids.Contains(x.ID) && x.Physical == false).Select(x => x.ID).ToList();
            return lines.Where(x => svc.Contains(x.SelectionId)).ToList();
        }

        /// <summary>Fills the Create Job Card pop-up's header-line choice; hidden when the switch is off.</summary>
        private void LoadJcHeaderLines()
        {
            DDJcHeader.Items.Clear();
            divJcHeader.Visible = false;
            using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
            {
                if (!JobCardHide.FullOrderJobCards(_db, CurrentUser.CoID)) return;
                foreach (var ln in ServiceLines(_db, Convert.ToInt64(lblDocID.Text)))
                    DDJcHeader.Items.Add(new ListItem((ln.ItemCode ?? "") + " - " + (ln.ItemDescription ?? ""), ln.SBCALineID.ToString()));
                divJcHeader.Visible = true;
            }
        }

        /// <summary>Sage line id of the header line chosen in the pop-up; 0 = none.</summary>
        private long ChosenHeaderLineId()
        {
            long id;
            return long.TryParse(DDJcHeader.SelectedValue, out id) ? id : 0;
        }

        /// <summary>The pop-up's From Store picking links (null when Any/All), for FillFromStore.</summary>
        private List<GetLinkedStoredFromItem_Result> FromStoreLinks(SBMSEntities _db)
        {
            if (DDStoreH.SelectedIndex <= 0) return null;
            string store = DDStoreH.SelectedValue;
            return _db.GetLinkedStoredFromItem(CurrentUser.CoID).Where(x => x.AllowPicking && x.StoreCode == store).ToList();
        }

        /// <summary>From Store chosen: an untracked stock line picked from that store gets the store,
        /// and Use Qty = ordered qty when its full quantity is on hand there. Done stays with the
        /// fitter - ticking Done is what draws the stock. Anything else is left blank as before.</summary>
        private void FillFromStore(SBMSEntities _db, JobCardLine jcl, ItemsMaster item, List<GetLinkedStoredFromItem_Result> stores)
        {
            if (stores == null || item == null || item.Physical != true || item.IsLotTracked == true || item.IsFromKit == true) return;
            var st = stores.FirstOrDefault(x => x.ItemID == item.ID);
            if (st == null) return;   // not picked from that store: it is not in the line's store list
            jcl.StoreCodeFrom = st.StoreCode;
            long itemId = item.ID, storeId = st.StoreID;
            decimal onHand = _db.ItemTransactions.Where(x => x.CompanyID == CurrentUser.CoID && x.ItemID == itemId && x.ToID == storeId).Sum(x => x.Qty) ?? 0;
            if (onHand >= (jcl.Quantity ?? 0)) jcl.LinePickQty = jcl.Quantity;
        }

        private string FullOrderRuleError(SBMSEntities _db, long docId)
        {
            var svc = ServiceLines(_db, docId);
            if (svc.Count == 0)
                return "This order has no Service item line. Add the job to the order in Sage as a Service item (for example 'Vehicle build'); it becomes the job card header line.";
            long chosen = ChosenHeaderLineId();
            if (!svc.Any(x => x.SBCALineID == chosen))
                return "Choose the job card header line: one of the order's Service lines.";
            // Job cards take untracked items only (lots and serials stay on picking slips / works orders).
            long coId = CurrentUser.CoID;
            var ids = _db.DocLines.Where(x => x.DocID == docId && x.LineType == 0).Select(x => x.SelectionId).Distinct().ToList();
            string tracked = _db.ItemsMasters.Where(x => x.CompanyID == coId && ids.Contains(x.ID) && (x.IsLotTracked || x.IsSerialTracked))
                                .Select(x => x.Code).FirstOrDefault();
            if (tracked != null)
                return "Item '" + tracked + "' is lot or serial tracked. Job cards take untracked items only; sell tracked items on a picking slip.";
            // A kit on the order comes onto the job card as its components: same rule for them.
            foreach (string kitCode in _db.ItemsMasters.Where(x => x.CompanyID == coId && ids.Contains(x.ID) && x.IsFromKit == true).Select(x => x.Code).ToList())
            {
                var trk = _db.GetKitLinesFromKitCode(kitCode, coId).FirstOrDefault(k => k.IsLotTracked == true);
                if (trk != null)
                    return "Kit '" + kitCode + "' has a lot-tracked component (" + trk.ItemCode + "). Job cards take untracked items only.";
            }
            return null;
        }

        /// <summary>
        /// A full-order (SO-matching) job card: header line chosen at Create Job Card. Same test as the
        /// job card screen, so a one-line order made with the switch on is SO-matching here too.
        /// </summary>
        private bool IsFullOrderJob(SBMSEntities _db, long jcId)
        {
            return JobCardHide.HeaderLineId(_db, CurrentUser.CoID, jcId) != null;
        }

        /// <summary>
        /// Full-order job card: lines added or removed in Sage after the job card was made. The job card
        /// does not follow Sage, so the office is told. Call only while the order is not yet updated to
        /// Sage (that gives the order's lines new Sage ids). Null = nothing changed.
        /// </summary>
        private string SageChangedSinceJobCard(SBMSEntities _db, long docId, long jcId)
        {
            if (JobCardHide.HeaderLineId(_db, CurrentUser.CoID, jcId) == null) return null;
            var onCard = _db.JobCardLines.Where(x => x.JCID == jcId && x.SBCALineID != null && x.SBCALineID != 0)
                            .Select(x => new { Id = (long)x.SBCALineID, x.ItemDescription }).ToList();
            var onOrder = _db.DocLines.Where(x => x.DocID == docId && x.SBCALineID != 0)
                             .Select(x => new { Id = x.SBCALineID, x.ItemDescription }).ToList();
            var cardIds = new HashSet<long>(onCard.Select(x => x.Id));
            var orderIds = new HashSet<long>(onOrder.Select(x => x.Id));
            var added = onOrder.Where(x => !cardIds.Contains(x.Id)).Select(x => x.ItemDescription).ToList();
            var removed = onCard.Where(x => !orderIds.Contains(x.Id)).Select(x => x.ItemDescription).ToList();
            if (added.Count == 0 && removed.Count == 0) return null;

            // Once closed off the job card no longer follows the order, so opening it changes nothing.
            bool closedOff = _db.DocHeaders.Where(x => x.DocID == docId).Select(x => x.Complete).FirstOrDefault() == true;
            string msg = "<b>This order was changed in Sage after its job card was made.</b> "
                       + (closedOff ? "The job card is already closed off, so these changes are not on it."
                                    : "Open the job card to bring the changes onto it.");
            if (added.Count > 0)
                msg += "<br/>Added in Sage: " + System.Web.HttpUtility.HtmlEncode(string.Join(", ", added)) + ".";
            if (removed.Count > 0)
                msg += "<br/>Removed in Sage: " + System.Web.HttpUtility.HtmlEncode(string.Join(", ", removed))
                     + ". If it is ticked Done on the job card, untick it there, or put it back on the order.";
            msg += "<br/>Extra work belongs on a new Sales Order with its own job card.";
            return msg;
        }

        public class JcCostRow
        {
            public string ItemCode { get; set; }
            public string ItemDescription { get; set; }
            public decimal Qty { get; set; }
            public decimal UnitCost { get { return Qty != 0 ? Cost / Qty : 0; } }
            public decimal Cost { get; set; }
            public decimal SellRate { get; set; }
        }

        /// <summary>The order's primary (service) line: the first line that came from Sage.</summary>
        private static DocLine PrimaryLine(SBMSEntities _db, long docId)
        {
            return _db.DocLines.Where(x => x.DocID == docId && x.SBCALineID != 0).OrderBy(x => x.LineID).FirstOrDefault();
        }

        private void LoadJobCostBlock(SBMSEntities _db, long docId, long? jcId, bool complete, bool active)
        {
            PnlJobCost.Visible = jcId != null && complete;
            if (!PnlJobCost.Visible) return;

            var job = _db.JobCardsMasters.FirstOrDefault(x => x.CustomerID == CurrentUser.CoID && x.JCID == jcId);
            lblJcCostNum.Text = job != null ? job.JCNumber : "";

            // Materials = what the ADDED lines drew (the service line draws nothing). Selling rate
            // from the job card line; shown for information - internal lines are never billed.
            // A full-order job card: the order's own lines draw stock too, so everything counts.
            bool fullOrder = IsFullOrderJob(_db, (long)jcId);
            var sell = _db.JobCardLines.Where(x => x.JCID == jcId && (fullOrder || (x.SBCALineID ?? 0) == 0) && x.ItemCode != null)
                          .GroupBy(x => x.ItemCode).ToDictionary(g => g.Key, g => g.Max(x => x.UnitPriceExclusive ?? 0));
            // The order's own lines sell at the Sage order price (a job card line save resets its
            // price to the item's list price).
            if (fullOrder)
                foreach (var g in _db.DocLines.Where(x => x.DocID == docId && x.SBCALineID != 0 && x.ItemCode != null).ToList().GroupBy(x => x.ItemCode))
                    sell[g.Key] = g.Max(x => x.UnitPriceExclusive ?? 0);
            var rows = JobCardGP.Components(_db, CurrentUser.CoID, (int)jcId)
                          .Where(c => fullOrder || c.IsOrderLine == 0)
                          .Select(c => new JcCostRow
                          {
                              ItemCode = c.ItemCode, ItemDescription = c.ItemDescription, Qty = c.Qty, Cost = c.Cost,
                              SellRate = c.ItemCode != null && sell.ContainsKey(c.ItemCode) ? sell[c.ItemCode] : 0
                          }).ToList();
            GridJcCost.DataSource = rows;
            GridJcCost.DataBind();
            decimal matCost = rows.Sum(r => r.Cost);
            lblJcMatCost.Text = matCost.ToString("N2");
            lblJcMatCap.Text = fullOrder ? "Materials cost (all lines)" : "Materials cost (added lines)";

            var primary = PrimaryLine(_db, docId);
            decimal qty = primary != null ? (primary.Quantity ?? 1) : 1;
            decimal price = primary != null ? (primary.Exclusive ?? 0) - (primary.Discount ?? 0) : 0;
            if (fullOrder)
            {
                // Prices come from the order's lines (set in Sage). Revenue counted as close-off does.
                // Closed off but not yet updated to Sage: each line counts only what was fitted
                // (ReceiveQty), so cancelled / back ordered parts are not in the value. Once updated,
                // the order's lines are what Sage billed.
                bool printAll = JobCardHide.GetPrintAll(_db, CurrentUser.CoID, (int)jcId);
                price = _db.DocLines.Where(x => x.DocID == docId && (printAll || x.SBCALineID != 0)).ToList()
                           .Sum(x => ((x.Exclusive ?? 0) - (x.Discount ?? 0))
                                     * (active && (x.Quantity ?? 0) != 0 ? (x.ReceiveQty ?? x.Quantity.Value) / x.Quantity.Value : 1m));
            }
            lblJcPriceCap.Text = fullOrder ? "Fitted value excl VAT" : "Job price excl VAT, for";
            lblJcQty.Text = fullOrder ? "" : qty.ToString("N2") + " x";
            txtJobPrice.Text = price.ToString("N2");
            lblJcMargin.Text = price != 0 ? ((price - matCost) / price).ToString("P1") : "-";
            lblJcPriceNote.Text = price != 0 ? ""
                : fullOrder ? "This order's lines have no price yet. Price them on the order in Sage."
                : "This job's order line has no price yet. Enter the job price and save it before updating Sage.";

            bool canEdit = active && primary != null && !fullOrder;
            txtJobPrice.Enabled = canEdit;
            lbtnJobPriceSave.Visible = canEdit;
        }

        /// <summary>
        /// Saves the job price onto the order's service line. Unit price = job price / quantity;
        /// the line's values are rebuilt the way the picking slip does it. Sent to Sage by the
        /// existing "Update Sage SO" (it saves every line). Refused once the order is posted.
        /// </summary>
        protected async void lbtnJobPriceSave_Click(object sender, EventArgs e)
        {
            decimal price;
            if (!decimal.TryParse((txtJobPrice.Text ?? "").Replace(" ", "").Replace(",", ""), System.Globalization.NumberStyles.Any,
                                  System.Globalization.CultureInfo.InvariantCulture, out price) || price < 0)
            {
                AlertHelper.ShowSweetAlert(this, "Enter a valid job price (excl VAT).", "error");
                return;
            }
            docid = Convert.ToInt64(lblDocID.Text);
            using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
            {
                var DH = _db.DocHeaders.FirstOrDefault(x => x.CompanyID == CurrentUser.CoID && x.DocID == docid);
                if (DH == null || DH.Active != true)
                {
                    AlertHelper.ShowSweetAlert(this, "This order has already been updated to Sage; the job price can no longer be changed here.", "warning");
                    return;
                }
                if (DH.LinkedJCID != null && IsFullOrderJob(_db, (long)DH.LinkedJCID))
                {
                    AlertHelper.ShowSweetAlert(this, "This job card covers the whole order: its prices come from the order lines. Change them on the order in Sage.", "warning");
                    return;
                }
                var primary = PrimaryLine(_db, docid);
                if (primary == null)
                {
                    AlertHelper.ShowSweetAlert(this, "The order's service line was not found.", "error");
                    return;
                }
                decimal qty = primary.Quantity ?? 1; if (qty == 0) qty = 1;
                decimal discPct = primary.DiscountPercentage ?? 0;
                decimal taxPct = primary.TaxPercentage ?? 0;
                // "price" is the job price after discount; back out the discount to get the gross line value.
                decimal gross = discPct < 1 ? price / (1 - discPct) : price;
                decimal unit = Math.Round(gross / qty, 4);
                primary.UnitPriceExclusive = unit;
                primary.UnitPriceInclusive = Math.Round(unit * (1 + taxPct), 4);
                primary.Exclusive = Math.Round(unit * qty, 2);
                primary.Discount = Math.Round((primary.Exclusive ?? 0) * discPct, 2);
                primary.Tax = Math.Round(((primary.Exclusive ?? 0) - (primary.Discount ?? 0)) * taxPct, 2);
                primary.Total = (primary.Exclusive ?? 0) - (primary.Discount ?? 0) + (primary.Tax ?? 0);

                // Saved GP follows the new price (cost is unchanged). Sum the lines with the primary's new values.
                decimal revenue = 0;
                foreach (var l in _db.DocLines.Where(x => x.DocID == docid).ToList())
                    revenue += (l.Exclusive ?? 0) - (l.Discount ?? 0);
                decimal cost = DH.DocCost ?? 0;
                DH.DocGP = revenue != 0 ? (revenue - cost) / revenue : 0;
                _db.SaveChanges();

                // The Sales Order screen re-pulls line prices from Sage every time it loads, so a
                // price kept only locally would be overwritten before Update Sage SO ever ran. Send
                // it to Sage now: full order from Sage, the one line re-priced, saved back.
                if (CurrentUser.UATMode == false)
                {
                    ApiUrlCall api = new ApiUrlCall();
                    JObject soJson = await api.GetOneSOFull(CurrentUser, docid);
                    JArray soLines = soJson?["Lines"] as JArray;
                    JObject sageLine = soLines?.OfType<JObject>().FirstOrDefault(l => (long?)l["ID"] == primary.SBCALineID);
                    if (sageLine == null)
                    {
                        AlertHelper.ShowSweetAlert(this, "Price saved locally, but the line could not be found on the Sage order. Reload the order and try again.", "warning");
                        return;
                    }
                    sageLine["UnitPriceExclusive"] = primary.UnitPriceExclusive;
                    sageLine["UnitPriceInclusive"] = primary.UnitPriceInclusive;
                    sageLine["Exclusive"] = primary.Exclusive;
                    sageLine["Discount"] = primary.Discount;
                    sageLine["Tax"] = primary.Tax;
                    sageLine["Total"] = primary.Total;
                    // Same read-only fields PostOrder strips: Sage rejects a Save that echoes
                    // back FromDocument on an order converted from a quote.
                    foreach (string k in ApiUrlCall.SageReadOnlySOFields)
                        soJson.Remove(k);
                    string res = await SendSalesOrder(CurrentUser, soJson.ToString());
                    long sageId;
                    if (!long.TryParse((res ?? "").Split('|')[0], out sageId))
                    {
                        AlertHelper.ShowSweetAlert(this, "Sage did not accept the new price: " + res, "error");
                        return;
                    }
                }
            }
            // Reload so the grid, totals and the block all show the new figures.
            Response.Redirect(Request.RawUrl, false);
            Context.ApplicationInstance.CompleteRequest();
        }
    }
}
