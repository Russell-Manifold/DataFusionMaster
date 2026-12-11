# Graph Report - SBMS  (2026-11-30)

## Corpus Check
- 439 files · ~392,512 words
- Verdict: corpus is large enough that graph structure adds value.

## Summary
- 5028 nodes · 9881 edges · 280 communities (228 shown, 52 thin omitted)
- Extraction: 99% EXTRACTED · 1% INFERRED · 0% AMBIGUOUS · INFERRED: 114 edges (avg confidence: 0.76)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `fdbb26ce`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- Nullable
- WorksOrdersManf
- PickingSlip
- SBMS.Models
- WorksOrdersCloseOff
- JobCard
- DashboardSales
- Traceability
- UserDetails
- SBMSEntities
- StockMovement
- TransferSlip
- OSPurchaseOrdersPartial
- PurchaseOrdersIncomplete
- Helper
- SalesOrdersIncomplete
- OSSalesOrders
- ItemStkAdjustment
- QuickMoveM
- BOMDetailed
- Transfer
- SalesGPPage
- StockCountLineM
- StockCounts
- WorksOrdersDetailed
- ReceiveScanM
- WorksOrdersHeaders
- ItemConvertUOM
- BespokeReports
- TransferHeaders
- WorksOrdersManfHeaders
- SalesOrder
- ItemsHeaders
- ItemQOHSync
- JobTracking
- Mode 1 — count on scanner, receive on web
- PickingSlipTracking
- StockControl
- DocHeader
- KitDetailed
- ReceiveCountM
- ProductionRMD
- PickingSlipM
- WorksOrdersManfDetailed
- WorksOrdersRMEdit
- ConsignmentUsagePage
- ReceivingM
- StockCountCreate
- ItemEdit
- BOMCreate
- ForeCastHeaders
- .HeaderLineId
- ReOrderReport
- ForeCastDetailed
- StockMoveM
- SerialPicking
- Login
- ItemStoresLink
- Deliveries
- StockCountVariances
- StockEnquiry
- JobCardGPPage
- Dashboard
- ExpiryControl
- FGDemands
- ManufactureM
- Receiving
- ReturnablesPage
- KitCreate
- toastr.min.js
- ConfigCompany
- SBMS
- ConfigProcesses
- OSPurchaseOrders
- OSPickingSlipsM
- DataFusionOnboard
- StockCountUpload
- SageOAuth
- StoresMaster
- ConfigRoles
- ItemsOnHandAnalysis
- ItemsOnHandByStore
- ConfigUsers
- BOMHeaders
- OSPurchaseOrdersM
- ConfigDelivery
- ConfirmDeliveryM
- BOMComponentLinks
- KitHeaders
- StockCountsM
- TransferSelect
- BundleHeaders
- JobTrackingHistory
- JobCards
- .Page_Load
- TransferHistory
- dndPurchaseOrders
- dndSupplierInvoices
- LabelPrint
- toastr.js
- BundleDetailed
- ItemLookupM
- ApiUrlCall
- DataFusionOnboardFinish
- .LogOut
- PickingSlipTrackStatic
- ProductionTrackingStatic
- PickSlipLine
- ConfigAccounts
- ViewPDF
- GetQtyOnActiveWorksOrders_Result
- DashboardM
- ConfigMaster
- EventArgs
- CommonScripts
- GetAllActiveJobCards_Result
- ReceivingRecovery
- .Build
- GetOnePickingSlipFromDocHeaderID_Result
- GetStckCountDetails_Result
- .GetStoreAvgCost
- PickingSlipMaster
- PDFFooter
- BinMask
- Global
- BasePage
- ItemsMaster
- mssql1
- manifest.json
- NotificationsM
- serialCapture.js
- .ConvertToDataTable
- cTripleDES
- .APIPostDocumentAsync
- .GetConnectionString
- ForCastHeader
- .BindStock
- .ConvertToDataTable
- Notification
- mssql1
- ForCastLine
- .setUserDetails
- Authentication
- .Render
- JobCardHide
- .Close
- GetAllActivePickingSlips_Result
- GetUserFromCreds_Result
- .GetAllStockLevelsByLotNumber_ExclStore
- .GetItemsQtyOnHandMaster
- .GetStckCountVariances
- .btnSaveConfirm_Click
- .Post
- .ToDataTable
- PaymentNotify
- ConfigEncryptionHelper
- .GetValidateBarcode
- PickSlipTransaction
- ProdPlanLine
- GetListOfDocHeadersByType_Result
- .sp_GetItemsForDisplay
- GetOneJobCardFromDocHeaderID_Result
- StockCountLine
- .PopulateDDItemCode
- GetQtyOnActivePurchaseOrders_Result
- JobCardsMaster
- ReceivingOutstanding
- UsersMaster
- BOMLine
- Settings.Designer.cs
- DataTableToJson.cs
- emailer.cs
- Ver
- AvCostChangeLog
- CompanyMaster
- POReconcileSummary
- DynamicReport
- DocumentLineOrigValues.cs
- .ShowSweetAlert
- Returnables
- .LbtnJCSave_Click
- .GridDeliveries_RowCommand
- LastCallLog
- StockCountMaster
- WorksOrderHeader
- .GetActiveLotNumbersLinkedToStores
- GetOneDocHeaderFromDocID_Result
- GetProdPlanMovementTransactions_Result
- PickSlipRefresh.js
- Deploy_ALL_Mobile_2026-07-19.sql
- .FilteredTransactions
- .ToBatchLevel
- .GetTransactions
- GetQtyOnActiveJobCards_Result
- Add_Returnables.sql
- Fix_LotCost_Duplicate_Rows.sql
- GetQtyOnActivePickSlips_Result
- .GridItemTrans_RowDataBound
- .GetOpeningBalancesAllStores_No_LotNum
- Add_ManfPostedAdjustments.sql
- Add_PickByBin.sql
- Deploy_LPN_Picking.sql
- Optimise_GetOpeningBalancesAllStores.sql
- ItemTransferHeader
- .GetBOMLinesFromBomHeaderID
- ItemsReorderLevel
- ReceivingAddCost
- .SendAsync
- .GridFromItems_RowDataBound
- Add_SOInvoiceLines.sql
- DataFusion_Index_Tidyup.sql
- .GridItemTrans_RowDataBound
- dbo.PickingSlipMaster
- dbo.CompanyMaster
- dbo.JobCardsMaster
- dbo.BOMHeader
- dbo.DocHeader
- dbo.DocLines
- dbo.JobCardsMaster
- dbo.ReceivingOutstandings
- dbo].[StockCountLines
- dbo.WorksOrderLine
- dbo.WorksOrderLines
- dbo.PickingSlipMaster
- dbo.CompanyMaster
- dbo.CompanyMaster
- dbo.CompanyMaster
- dbo.CompanyMaster
- dbo.CompanyMaster

## God Nodes (most connected - your core abstractions)
1. `SBMS.Models` - 224 edges
2. `SBMS` - 213 edges
3. `SBMSEntities` - 212 edges
4. `SBMS.Classes` - 152 edges
5. `WorksOrdersManf` - 118 edges
6. `BasePage` - 94 edges
7. `Receiving` - 80 edges
8. `SalesOrder` - 80 edges
9. `UserDetails` - 76 edges
10. `JobCard` - 76 edges

## Surprising Connections (you probably didn't know these)
- `BOMComponentLinks` --inherits--> `BasePage`  [EXTRACTED]
  BOMComponentLinks.aspx.cs → Classes/BasePage.cs
- `BOMCreate` --inherits--> `BasePage`  [EXTRACTED]
  BOMCreate.aspx.cs → Classes/BasePage.cs
- `BOMDetailed` --inherits--> `BasePage`  [EXTRACTED]
  BOMDetailed.aspx.cs → Classes/BasePage.cs
- `BOMHeaders` --inherits--> `BasePage`  [EXTRACTED]
  BOMHeaders.aspx.cs → Classes/BasePage.cs
- `BespokeReports` --inherits--> `BasePage`  [EXTRACTED]
  BespokeReports.aspx.cs → Classes/BasePage.cs

## Import Cycles
- None detected.

## Communities (280 total, 52 thin omitted)

### Community 0 - "Nullable"
Cohesion: 0.03
Nodes (39): Nullable, GetAllStockLevelsByLotNumber_Result, Nullable, getdoclinestest_Result, DateTime, Nullable, GetFGDemmandsAll_Result, DateTime (+31 more)

### Community 1 - "WorksOrdersManf"
Cohesion: 0.04
Nodes (42): ControlCollection, DateTime, Nullable, WorksOrderLine, Table, AccordionPane, CheckBox, Control (+34 more)

### Community 2 - "PickingSlip"
Cohesion: 0.04
Nodes (33): CellParse, DateTime, Dictionary, EventArgs, GridViewRow, GridViewRowEventArgs, HashSet, List (+25 more)

### Community 3 - "SBMS.Models"
Cohesion: 0.03
Nodes (41): SBMS.Models, Nullable, AccountsMaster, Nullable, BOMHeader, Nullable, BundlesHeader, Nullable (+33 more)

### Community 4 - "WorksOrdersCloseOff"
Cohesion: 0.05
Nodes (29): ITemplate, AccordionPane, Control, EventArgs, GridViewCommandEventArgs, GridViewRow, GridViewRowEventArgs, List (+21 more)

### Community 5 - "JobCard"
Cohesion: 0.07
Nodes (24): bool, GridViewRow, GridViewRowEventArgs, long, string, CheckBox, ConfirmButtonExtender, DropDownList (+16 more)

### Community 6 - "DashboardSales"
Cohesion: 0.07
Nodes (22): byte, EventArgs, GridViewPageEventArgs, GridViewSortEventArgs, List, string, Task, DropDownList (+14 more)

### Community 7 - "Traceability"
Cohesion: 0.05
Nodes (33): DataTable, ExcelHelper, EventArgs, List, string, Button, GridView, HtmlForm (+25 more)

### Community 8 - "UserDetails"
Cohesion: 0.14
Nodes (11): AuthenticationHeaderValue, HttpClient, JObject, List, Task, Task, DateTime, Guid (+3 more)

### Community 9 - "SBMSEntities"
Cohesion: 0.05
Nodes (30): DbContext, DbModelBuilder, DbSet, Nullable, DelivMethod, Guid, Nullable, DocHeaderAttachment (+22 more)

### Community 10 - "StockMovement"
Cohesion: 0.08
Nodes (13): EventArgs, DropDownList, GridView, HtmlForm, HtmlLink, Image, Label, LinkButton (+5 more)

### Community 11 - "TransferSlip"
Cohesion: 0.06
Nodes (27): StoresDto, EventArgs, GridViewRowEventArgs, int, List, Task, CalendarExtender, CheckBox (+19 more)

### Community 12 - "OSPurchaseOrdersPartial"
Cohesion: 0.07
Nodes (19): DateTime, EventArgs, GridViewPageEventArgs, GridViewRowEventArgs, GridViewSortEventArgs, List, Nullable, GridView (+11 more)

### Community 13 - "PurchaseOrdersIncomplete"
Cohesion: 0.06
Nodes (21): byte, DataSet, DataTable, EventArgs, GridViewCommandEventArgs, GridViewPageEventArgs, GridViewRowEventArgs, GridViewSortEventArgs (+13 more)

### Community 14 - "Helper"
Cohesion: 0.06
Nodes (24): HttpClient, NameValueCollection, string, Task, ChatService, List, string, HelpService (+16 more)

### Community 15 - "SalesOrdersIncomplete"
Cohesion: 0.05
Nodes (25): Config, byte, ConcurrentDictionary, DataSet, DataTable, EventArgs, GridViewCommandEventArgs, GridViewPageEventArgs (+17 more)

### Community 16 - "OSSalesOrders"
Cohesion: 0.06
Nodes (20): EventArgs, GridViewCommandEventArgs, GridViewRowEventArgs, GridViewSortEventArgs, List, CheckBox, CommonScripts, DropDownList (+12 more)

### Community 17 - "ItemStkAdjustment"
Cohesion: 0.07
Nodes (20): EventArgs, Task, ConfirmButtonExtender, DropDownList, FilteredTextBoxExtender, HiddenField, HtmlForm, HtmlInputButton (+12 more)

### Community 18 - "QuickMoveM"
Cohesion: 0.08
Nodes (21): Nullable, GetOpeningBalancesAllStores_Result, MoveDone, DropDownList, EventArgs, List, RepeaterCommandEventArgs, DropDownList (+13 more)

### Community 19 - "BOMDetailed"
Cohesion: 0.06
Nodes (28): EventArgs, GridViewRow, GridViewRowEventArgs, GridViewSortEventArgs, JObject, List, long, PageStatePersister (+20 more)

### Community 20 - "Transfer"
Cohesion: 0.07
Nodes (19): EventArgs, GridViewRowEventArgs, Task, DropDownList, FilteredTextBoxExtender, GridView, HtmlForm, HtmlInputButton (+11 more)

### Community 21 - "SalesGPPage"
Cohesion: 0.07
Nodes (27): DateTime, List, string, ItemCustomerRow, ItemRow, OrderLineRow, OrderRow, SalesGP (+19 more)

### Community 22 - "StockCountLineM"
Cohesion: 0.09
Nodes (17): EventArgs, HashSet, List, RepeaterCommandEventArgs, RepeaterItemEventArgs, DropDownList, HiddenField, HtmlForm (+9 more)

### Community 23 - "StockCounts"
Cohesion: 0.07
Nodes (17): EventArgs, GridViewRowEventArgs, GridViewSortEventArgs, CheckBox, DropDownList, GridView, HtmlForm, HtmlLink (+9 more)

### Community 24 - "WorksOrdersDetailed"
Cohesion: 0.07
Nodes (23): EventArgs, GridViewRow, GridViewRowEventArgs, List, long, PageStatePersister, CalendarExtender, CheckBox (+15 more)

### Community 25 - "ReceiveScanM"
Cohesion: 0.07
Nodes (20): SessionValidator, DateTime, Nullable, DocLine, EventArgs, List, RepeaterCommandEventArgs, RepeaterItemEventArgs (+12 more)

### Community 26 - "WorksOrdersHeaders"
Cohesion: 0.07
Nodes (18): EventArgs, GridViewPageEventArgs, GridViewRowEventArgs, GridViewSortEventArgs, long, ConfirmButtonExtender, DropDownList, GridView (+10 more)

### Community 27 - "ItemConvertUOM"
Cohesion: 0.08
Nodes (17): EventArgs, JObject, List, Task, ConfirmButtonExtender, DropDownList, FilteredTextBoxExtender, HtmlForm (+9 more)

### Community 28 - "BespokeReports"
Cohesion: 0.07
Nodes (14): DataSet, DataTable, EventArgs, GridViewPageEventArgs, GridViewRowEventArgs, GridViewSortEventArgs, GridView, HtmlForm (+6 more)

### Community 29 - "TransferHeaders"
Cohesion: 0.07
Nodes (17): EventArgs, GridViewRowEventArgs, GridViewSortEventArgs, long, ConfirmButtonExtender, DropDownList, GridView, HtmlForm (+9 more)

### Community 30 - "WorksOrdersManfHeaders"
Cohesion: 0.07
Nodes (18): EventArgs, GridViewPageEventArgs, GridViewRowEventArgs, GridViewSortEventArgs, long, PageStatePersister, DropDownList, GridView (+10 more)

### Community 31 - "SalesOrder"
Cohesion: 0.05
Nodes (33): DnSettings, JToken, bool, DateTime, EventArgs, GridViewRowEventArgs, JObject, long (+25 more)

### Community 32 - "ItemsHeaders"
Cohesion: 0.07
Nodes (22): ItemDisplayDTO, DataTable, EventArgs, GridViewPageEventArgs, GridViewRowEventArgs, GridViewSortEventArgs, List, CheckBox (+14 more)

### Community 33 - "ItemQOHSync"
Cohesion: 0.08
Nodes (19): EventArgs, GridViewRowEventArgs, GridViewSortEventArgs, int, IQueryable, CheckBox, ConfirmButtonExtender, DropDownList (+11 more)

### Community 34 - "JobTracking"
Cohesion: 0.08
Nodes (17): Boolean, EventArgs, long, Button, CalendarExtender, HiddenField, HtmlForm, HtmlGenericControl (+9 more)

### Community 35 - "Mode 1 — count on scanner, receive on web"
Cohesion: 0.07
Nodes (40): Average cost per item per warehouse, Back-order reference B/O <DocumentNumber>, Two-level switch model (company licence, item behaviour), Mobile is deliberately narrower than web, Partially Invoiced status, Stock ledger is the cost record, CK_ItemsMaster_SerialNeedsLot constraint, DocHeader.RecStatus receiving lifecycle (+32 more)

### Community 36 - "PickingSlipTracking"
Cohesion: 0.08
Nodes (15): EventArgs, Button, CalendarExtender, HiddenField, HtmlForm, HtmlGenericControl, HtmlLink, Image (+7 more)

### Community 37 - "StockControl"
Cohesion: 0.08
Nodes (10): HyperLink, EventArgs, HtmlForm, HtmlLink, Image, Label, LinkButton, ScriptManager (+2 more)

### Community 38 - "DocHeader"
Cohesion: 0.40
Nodes (4): DateTime, Guid, Nullable, DocHeader

### Community 39 - "KitDetailed"
Cohesion: 0.07
Nodes (21): EventArgs, GridViewRow, GridViewRowEventArgs, List, long, string, Task, ConfirmButtonExtender (+13 more)

### Community 40 - "ReceiveCountM"
Cohesion: 0.09
Nodes (16): EventArgs, List, RepeaterCommandEventArgs, RepeaterItemEventArgs, DropDownList, HiddenField, HtmlForm, Label (+8 more)

### Community 41 - "ProductionRMD"
Cohesion: 0.09
Nodes (14): DataTable, DateTime, EventArgs, List, HtmlForm, HtmlLink, Image, Label (+6 more)

### Community 42 - "PickingSlipM"
Cohesion: 0.07
Nodes (22): Dictionary, EventArgs, HashSet, int, RepeaterCommandEventArgs, string, DropDownList, HtmlForm (+14 more)

### Community 43 - "WorksOrdersManfDetailed"
Cohesion: 0.08
Nodes (21): EventArgs, GridViewRow, GridViewRowEventArgs, List, long, CalendarExtender, DropDownList, GridView (+13 more)

### Community 44 - "WorksOrdersRMEdit"
Cohesion: 0.08
Nodes (22): DateTime, Nullable, WorksOrderRMLine, bool, DropDownList, EventArgs, GridViewRow, GridViewRowEventArgs (+14 more)

### Community 45 - "ConsignmentUsagePage"
Cohesion: 0.06
Nodes (27): DateTime, List, string, ConsignmentUsage, StoreRow, UsageHeader, UsageLine, bool (+19 more)

### Community 46 - "ReceivingM"
Cohesion: 0.10
Nodes (16): PutAwayDone, EventArgs, List, DropDownList, HiddenField, HtmlForm, Label, LinkButton (+8 more)

### Community 47 - "StockCountCreate"
Cohesion: 0.08
Nodes (17): EventArgs, GridViewRowEventArgs, GridViewSortEventArgs, int, DropDownList, GridView, HtmlForm, HtmlLink (+9 more)

### Community 48 - "ItemEdit"
Cohesion: 0.08
Nodes (21): CheckBoxList, EventArgs, long, Accordion, AccordionPane, CheckBox, DropDownList, FilteredTextBoxExtender (+13 more)

### Community 49 - "BOMCreate"
Cohesion: 0.08
Nodes (21): EventArgs, GridViewRow, GridViewRowEventArgs, List, long, PageStatePersister, ConfirmButtonExtender, DropDownList (+13 more)

### Community 50 - "ForeCastHeaders"
Cohesion: 0.09
Nodes (13): EventArgs, GridViewRowEventArgs, ConfirmButtonExtender, GridView, HtmlForm, HtmlLink, Image, Label (+5 more)

### Community 52 - "ReOrderReport"
Cohesion: 0.08
Nodes (23): DateTime, EventArgs, GridViewRowEventArgs, GridViewSortEventArgs, List, string, CheckBox, GridView (+15 more)

### Community 53 - "ForeCastDetailed"
Cohesion: 0.09
Nodes (18): EventArgs, GridViewRow, GridViewRowEventArgs, List, long, GridView, HtmlForm, HtmlInputButton (+10 more)

### Community 54 - "StockMoveM"
Cohesion: 0.11
Nodes (13): EventArgs, RepeaterCommandEventArgs, string, HiddenField, Label, LinkButton, Panel, Repeater (+5 more)

### Community 55 - "SerialPicking"
Cohesion: 0.17
Nodes (9): DateTime, Exception, IEnumerable, int, List, Nullable, ReceivedUnit, SerialPicking (+1 more)

### Community 56 - "Login"
Cohesion: 0.09
Nodes (17): byte, EventArgs, CheckBox, DropDownList, HiddenField, HtmlAnchor, HtmlForm, HtmlGenericControl (+9 more)

### Community 57 - "ItemStoresLink"
Cohesion: 0.09
Nodes (17): EventArgs, GridViewPageEventArgs, GridViewSortEventArgs, IQueryable, DropDownList, GridView, HtmlForm, HtmlLink (+9 more)

### Community 58 - "Deliveries"
Cohesion: 0.11
Nodes (14): EventArgs, GridViewPageEventArgs, GridView, HiddenField, HtmlForm, HtmlLink, Image, Label (+6 more)

### Community 59 - "StockCountVariances"
Cohesion: 0.09
Nodes (17): EventArgs, GridViewRowEventArgs, GridViewSortEventArgs, int, DropDownList, GridView, HtmlForm, HtmlLink (+9 more)

### Community 60 - "StockEnquiry"
Cohesion: 0.09
Nodes (15): EventArgs, int, CheckBox, DropDownList, GridView, HtmlForm, HtmlLink, Image (+7 more)

### Community 61 - "JobCardGPPage"
Cohesion: 0.08
Nodes (21): DateTime, List, string, ComponentRow, JobCardGP, JobRow, ComponentRow, DateTime (+13 more)

### Community 62 - "Dashboard"
Cohesion: 0.09
Nodes (14): EventArgs, Guid, CheckBox, CommonScripts, DropDownList, HtmlForm, HtmlGenericControl, HtmlLink (+6 more)

### Community 63 - "ExpiryControl"
Cohesion: 0.09
Nodes (20): DateTime, EventArgs, GridViewPageEventArgs, GridViewRowEventArgs, List, Nullable, DropDownList, FilteredTextBoxExtender (+12 more)

### Community 64 - "FGDemands"
Cohesion: 0.06
Nodes (30): DateTime, decimal, IList, int, List, BomComponent, MaterialNeed, PlannedNeed (+22 more)

### Community 65 - "ManufactureM"
Cohesion: 0.07
Nodes (24): ManfDone, SagePostedAdjustment, bool, decimal, Dictionary, DropDownList, EventArgs, List (+16 more)

### Community 66 - "Receiving"
Cohesion: 0.05
Nodes (33): decimal, EventArgs, GridViewRow, Guid, List, long, PageStatePersister, string (+25 more)

### Community 67 - "ReturnablesPage"
Cohesion: 0.09
Nodes (18): ItemRow, EventArgs, GridViewCommandEventArgs, CheckBox, ConfirmButtonExtender, DropDownList, FilteredTextBoxExtender, GridView (+10 more)

### Community 68 - "KitCreate"
Cohesion: 0.08
Nodes (19): EventArgs, GridViewRow, GridViewRowEventArgs, List, long, DropDownList, FilteredTextBoxExtender, GridView (+11 more)

### Community 69 - "toastr.min.js"
Cohesion: 0.15
Nodes (31): addRow(), choose(), clearMarks(), close(), enhance(), hookPartialPostbacks(), mark(), onKey() (+23 more)

### Community 70 - "ConfigCompany"
Cohesion: 0.09
Nodes (19): EventArgs, BalloonPopupExtender, CheckBox, DropDownList, FileUpload, HiddenField, HtmlForm, HtmlLink (+11 more)

### Community 71 - "SBMS"
Cohesion: 0.06
Nodes (21): CompanyDetails, GetErrorResults, string, SageStore, SBMS.Classes, SBMS, Dictionary, EventArgs (+13 more)

### Community 72 - "ConfigProcesses"
Cohesion: 0.10
Nodes (15): EventArgs, GridViewRowEventArgs, CheckBox, GridView, HtmlForm, HtmlInputButton, HtmlLink, Image (+7 more)

### Community 73 - "OSPurchaseOrders"
Cohesion: 0.07
Nodes (18): EventArgs, GridViewRowEventArgs, GridViewSortEventArgs, List, CheckBox, DropDownList, GridView, HtmlForm (+10 more)

### Community 74 - "OSPickingSlipsM"
Cohesion: 0.09
Nodes (17): PSListRow, DateTime, EventArgs, List, RepeaterItemEventArgs, DropDownList, HtmlForm, Label (+9 more)

### Community 75 - "DataFusionOnboard"
Cohesion: 0.10
Nodes (18): byte, EventArgs, Task, CheckBox, CommonScripts, DropDownList, HtmlForm, HtmlLink (+10 more)

### Community 76 - "StockCountUpload"
Cohesion: 0.10
Nodes (11): EventArgs, Button, FileUpload, HtmlForm, HtmlLink, Image, Label, LinkButton (+3 more)

### Community 77 - "SageOAuth"
Cohesion: 0.16
Nodes (9): DateTime, Dictionary, HttpClient, NameValueCollection, Task, SageOAuth, SageOAuthToken, HttpRequest (+1 more)

### Community 78 - "StoresMaster"
Cohesion: 0.08
Nodes (24): bool, DateTime, List, SageCustomerDto, SageCustomerList, SageCustomers, DataControlField, EventArgs (+16 more)

### Community 79 - "ConfigRoles"
Cohesion: 0.10
Nodes (15): EventArgs, GridViewRowEventArgs, CheckBox, GridView, HtmlForm, HtmlInputButton, HtmlLink, Image (+7 more)

### Community 80 - "ItemsOnHandAnalysis"
Cohesion: 0.09
Nodes (17): decimal, EventArgs, GridViewPageEventArgs, GridViewRowEventArgs, GridViewSortEventArgs, long, GridView, HtmlForm (+9 more)

### Community 81 - "ItemsOnHandByStore"
Cohesion: 0.09
Nodes (17): decimal, EventArgs, GridViewPageEventArgs, GridViewRowEventArgs, GridViewSortEventArgs, long, GridView, HtmlForm (+9 more)

### Community 82 - "ConfigUsers"
Cohesion: 0.09
Nodes (17): EventArgs, GridViewRowEventArgs, CheckBox, DropDownList, GridView, HtmlForm, HtmlInputButton, HtmlLink (+9 more)

### Community 83 - "BOMHeaders"
Cohesion: 0.11
Nodes (14): EventArgs, GridViewRowEventArgs, ConfirmButtonExtender, GridView, HtmlForm, HtmlLink, Image, Label (+6 more)

### Community 84 - "OSPurchaseOrdersM"
Cohesion: 0.11
Nodes (14): EventArgs, List, RepeaterItemEventArgs, DropDownList, HtmlForm, Label, LinkButton, Panel (+6 more)

### Community 85 - "ConfigDelivery"
Cohesion: 0.11
Nodes (14): EventArgs, GridViewRowEventArgs, GridView, HtmlForm, HtmlInputButton, HtmlLink, Image, Label (+6 more)

### Community 86 - "ConfirmDeliveryM"
Cohesion: 0.09
Nodes (16): HiddenField, string, MobileBasePage, DateTime, EventArgs, HiddenField, HtmlForm, Label (+8 more)

### Community 87 - "BOMComponentLinks"
Cohesion: 0.11
Nodes (14): EventArgs, GridViewCommandEventArgs, List, long, GridView, HtmlForm, HtmlLink, Image (+6 more)

### Community 88 - "KitHeaders"
Cohesion: 0.10
Nodes (15): EventArgs, GridViewRowEventArgs, long, ConfirmButtonExtender, GridView, HtmlForm, HtmlLink, Image (+7 more)

### Community 89 - "StockCountsM"
Cohesion: 0.13
Nodes (11): EventArgs, CheckBox, DropDownList, HtmlForm, Label, LinkButton, Panel, ScriptManager (+3 more)

### Community 90 - "TransferSelect"
Cohesion: 0.11
Nodes (15): EventArgs, long, CalendarExtender, DropDownList, HtmlForm, HtmlLink, Image, Label (+7 more)

### Community 91 - "BundleHeaders"
Cohesion: 0.11
Nodes (14): EventArgs, GridViewRowEventArgs, long, GridView, HtmlForm, HtmlLink, Image, Label (+6 more)

### Community 92 - "JobTrackingHistory"
Cohesion: 0.11
Nodes (13): decimal, EventArgs, GridViewRowEventArgs, GridViewSortEventArgs, long, GridView, HtmlForm, HtmlLink (+5 more)

### Community 93 - "JobCards"
Cohesion: 0.10
Nodes (18): DateTime, EventArgs, GridViewSortEventArgs, Guid, CommonScripts, DropDownList, GridView, HtmlForm (+10 more)

### Community 95 - "TransferHistory"
Cohesion: 0.09
Nodes (17): DataTable, DateTime, EventArgs, GridViewPageEventArgs, GridViewSortEventArgs, int, long, string (+9 more)

### Community 96 - "dndPurchaseOrders"
Cohesion: 0.11
Nodes (15): EventArgs, Accordion, DropDownList, HiddenField, HtmlForm, HtmlInputButton, HtmlLink, Label (+7 more)

### Community 97 - "dndSupplierInvoices"
Cohesion: 0.11
Nodes (15): EventArgs, Accordion, DropDownList, HiddenField, HtmlForm, HtmlInputButton, HtmlLink, Label (+7 more)

### Community 98 - "LabelPrint"
Cohesion: 0.12
Nodes (13): float, EventArgs, long, CheckBox, DropDownList, HtmlForm, HtmlLink, Image (+5 more)

### Community 99 - "toastr.js"
Cohesion: 0.22
Nodes (18): displayNotification(), fetchNewNotifications(), markMessageAsRead(), clear(), clearContainer(), clearToast(), createContainer(), error() (+10 more)

### Community 100 - "BundleDetailed"
Cohesion: 0.12
Nodes (13): EventArgs, long, string, GridView, HtmlForm, HtmlLink, Image, Label (+5 more)

### Community 101 - "ItemLookupM"
Cohesion: 0.18
Nodes (8): EventArgs, HtmlForm, Label, LinkButton, Panel, Repeater, TextBox, ItemLookupM

### Community 102 - "ApiUrlCall"
Cohesion: 0.15
Nodes (14): bool, byte, ConcurrentDictionary, DataSet, DateTime, Dictionary, string, ApiUrlCall (+6 more)

### Community 103 - "DataFusionOnboardFinish"
Cohesion: 0.12
Nodes (14): EventArgs, long, CommonScripts, HtmlForm, HtmlLink, Image, Label, LinkButton (+6 more)

### Community 104 - ".LogOut"
Cohesion: 0.10
Nodes (12): Guid, Boolean, EventArgs, WebMethod, HtmlForm, HtmlGenericControl, HtmlLink, Image (+4 more)

### Community 105 - "PickingSlipTrackStatic"
Cohesion: 0.13
Nodes (11): EventArgs, WebMethod, HtmlForm, HtmlGenericControl, HtmlLink, Image, LinkButton, Panel (+3 more)

### Community 106 - "ProductionTrackingStatic"
Cohesion: 0.13
Nodes (11): Boolean, EventArgs, WebMethod, HtmlForm, HtmlGenericControl, HtmlLink, Image, LinkButton (+3 more)

### Community 107 - "PickSlipLine"
Cohesion: 0.18
Nodes (6): BinStockRow, DateTime, Nullable, PickSlipLine, List, RepeaterItemEventArgs

### Community 108 - "ConfigAccounts"
Cohesion: 0.18
Nodes (8): EventArgs, GridView, HtmlForm, HtmlLink, Image, LinkButton, ScriptManager, ConfigAccounts

### Community 109 - "ViewPDF"
Cohesion: 0.14
Nodes (11): HtmlIframe, EventArgs, HtmlForm, HtmlGenericControl, HtmlLink, Image, Label, LinkButton (+3 more)

### Community 110 - "GetQtyOnActiveWorksOrders_Result"
Cohesion: 0.40
Nodes (3): DateTime, Nullable, GetQtyOnActiveWorksOrders_Result

### Community 111 - "DashboardM"
Cohesion: 0.18
Nodes (6): EventArgs, HtmlForm, Label, LinkButton, PlaceHolder, DashboardM

### Community 112 - "ConfigMaster"
Cohesion: 0.16
Nodes (9): EventArgs, HtmlForm, HtmlLink, Image, LinkButton, ScriptManager, UpdatePanel, UpdateProgress (+1 more)

### Community 114 - "CommonScripts"
Cohesion: 0.33
Nodes (3): EventArgs, CommonScripts, UserControl

### Community 115 - "GetAllActiveJobCards_Result"
Cohesion: 0.33
Nodes (4): DateTime, Guid, Nullable, GetAllActiveJobCards_Result

### Community 116 - "ReceivingRecovery"
Cohesion: 0.19
Nodes (7): EventArgs, GridViewCommandEventArgs, GridView, HtmlForm, Label, Panel, ReceivingRecovery

### Community 117 - ".Build"
Cohesion: 0.12
Nodes (12): DataTable, decimal, GridViewRowEventArgs, IEnumerable, IList, string, Line, QtyMatrix (+4 more)

### Community 118 - "GetOnePickingSlipFromDocHeaderID_Result"
Cohesion: 0.40
Nodes (3): DateTime, Nullable, GetOnePickingSlipFromDocHeaderID_Result

### Community 119 - "GetStckCountDetails_Result"
Cohesion: 0.40
Nodes (3): DateTime, Nullable, GetStckCountDetails_Result

### Community 121 - "PickingSlipMaster"
Cohesion: 0.40
Nodes (4): DateTime, Guid, Nullable, PickingSlipMaster

### Community 122 - "PDFFooter"
Cohesion: 0.23
Nodes (8): BaseFont, string, PDFFooter, Document, PdfContentByte, PdfPageEventHelper, PdfTemplate, PdfWriter

### Community 123 - "BinMask"
Cohesion: 0.29
Nodes (4): IEnumerable, List, BinMask, KeyValuePair

### Community 124 - "Global"
Cohesion: 0.24
Nodes (4): EventArgs, Exception, Global, HttpApplication

### Community 125 - "BasePage"
Cohesion: 0.20
Nodes (6): bool, EventArgs, HashSet, NameValueCollection, BasePage, EventArgs

### Community 127 - "mssql1"
Cohesion: 0.20
Nodes (9): dependencies, mssql1, secrets1, connectionId, dynamicId, secretStore, serviceConnectorResourceId, type (+1 more)

### Community 128 - "manifest.json"
Cohesion: 0.17
Nodes (11): background_color, description, display, icons, id, name, orientation, scope (+3 more)

### Community 129 - "NotificationsM"
Cohesion: 0.22
Nodes (6): EventArgs, HtmlForm, Label, LinkButton, ScriptManager, NotificationsM

### Community 130 - "serialCapture.js"
Cohesion: 0.67
Nodes (9): add(), expected(), flash(), ids(), render(), restampAll(), store(), values() (+1 more)

### Community 131 - ".ConvertToDataTable"
Cohesion: 0.22
Nodes (5): DataTable, List, DataTableHelper, List, DeliveryRow

### Community 132 - "cTripleDES"
Cohesion: 0.28
Nodes (5): byte, cTripleDES, ICryptoTransform, TripleDESCryptoServiceProvider, UTF8Encoding

### Community 133 - ".APIPostDocumentAsync"
Cohesion: 0.31
Nodes (3): JArray, HashSet, Task

### Community 134 - ".GetConnectionString"
Cohesion: 0.06
Nodes (5): EventArgs, DropDownList, GridViewCommandEventArgs, GridViewRow, LinkButton

### Community 135 - "ForCastHeader"
Cohesion: 0.50
Nodes (3): DateTime, Nullable, ForCastHeader

### Community 136 - ".BindStock"
Cohesion: 0.18
Nodes (5): Nullable, GetAllStockLevels_Result, GridViewPageEventArgs, GridViewSortEventArgs, List

### Community 137 - ".ConvertToDataTable"
Cohesion: 0.32
Nodes (5): DataTable, List, csvReader, Item, Item

### Community 138 - "Notification"
Cohesion: 0.50
Nodes (3): DateTime, Nullable, Notification

### Community 139 - "mssql1"
Cohesion: 0.25
Nodes (7): dependencies, mssql1, secrets1, connectionId, dynamicId, type, type

### Community 140 - "ForCastLine"
Cohesion: 0.50
Nodes (3): DateTime, Nullable, ForCastLine

### Community 141 - ".setUserDetails"
Cohesion: 0.43
Nodes (3): Guid, string, LocalPassword

### Community 143 - ".Render"
Cohesion: 0.17
Nodes (6): HtmlTextWriter, HtmlTextWriter, HtmlTextWriter, HtmlTextWriter, HtmlTextWriter, HtmlTextWriter

### Community 144 - "JobCardHide"
Cohesion: 0.16
Nodes (4): string, JobCardHide, JobInfo, JobInfo

### Community 145 - ".Close"
Cohesion: 0.13
Nodes (10): List, PartDelivery, bool, List, string, PickCloseOff, Result, SlipState (+2 more)

### Community 146 - "GetAllActivePickingSlips_Result"
Cohesion: 0.33
Nodes (4): DateTime, Guid, Nullable, GetAllActivePickingSlips_Result

### Community 147 - "GetUserFromCreds_Result"
Cohesion: 0.33
Nodes (4): DateTime, Guid, Nullable, GetUserFromCreds_Result

### Community 151 - ".btnSaveConfirm_Click"
Cohesion: 0.24
Nodes (3): Nullable, GetLinkedStoredFromItem_Result, List

### Community 153 - ".ToDataTable"
Cohesion: 0.40
Nodes (3): DataTable, IEnumerable, IEnumerableExtensions

### Community 154 - "PaymentNotify"
Cohesion: 0.17
Nodes (8): HttpContext, KeepAlive, HttpContext, List, Payload, PaymentNotify, IHttpHandler, IRequiresSessionState

### Community 155 - "ConfigEncryptionHelper"
Cohesion: 0.25
Nodes (3): byte, ConfigEncryptionHelper, EncryptApiKeyUtility

### Community 157 - "PickSlipTransaction"
Cohesion: 0.50
Nodes (3): DateTime, Nullable, PickSlipTransaction

### Community 158 - "ProdPlanLine"
Cohesion: 0.50
Nodes (3): DateTime, Nullable, ProdPlanLine

### Community 159 - "GetListOfDocHeadersByType_Result"
Cohesion: 0.18
Nodes (6): Nullable, GetBOMLinesFromBomCode_Result, DateTime, Guid, Nullable, GetListOfDocHeadersByType_Result

### Community 161 - "GetOneJobCardFromDocHeaderID_Result"
Cohesion: 0.40
Nodes (3): DateTime, Nullable, GetOneJobCardFromDocHeaderID_Result

### Community 162 - "StockCountLine"
Cohesion: 0.50
Nodes (3): DateTime, Nullable, StockCountLine

### Community 164 - "GetQtyOnActivePurchaseOrders_Result"
Cohesion: 0.40
Nodes (3): DateTime, Nullable, GetQtyOnActivePurchaseOrders_Result

### Community 165 - "JobCardsMaster"
Cohesion: 0.40
Nodes (4): DateTime, Guid, Nullable, JobCardsMaster

### Community 166 - "ReceivingOutstanding"
Cohesion: 0.40
Nodes (4): DateTime, Guid, Nullable, ReceivingOutstanding

### Community 167 - "UsersMaster"
Cohesion: 0.40
Nodes (4): DateTime, Guid, Nullable, UsersMaster

### Community 169 - "Settings.Designer.cs"
Cohesion: 0.50
Nodes (3): ApplicationSettingsBase, SBMS.Properties, Settings

### Community 173 - "AvCostChangeLog"
Cohesion: 0.50
Nodes (3): DateTime, Nullable, AvCostChangeLog

### Community 174 - "CompanyMaster"
Cohesion: 0.50
Nodes (3): DateTime, Nullable, CompanyMaster

### Community 176 - "DynamicReport"
Cohesion: 0.50
Nodes (3): DateTime, Nullable, DynamicReport

### Community 178 - ".ShowSweetAlert"
Cohesion: 0.09
Nodes (5): Page, AlertHelper, DropDownList, Page, BomAddCostAccounts

### Community 179 - "Returnables"
Cohesion: 0.20
Nodes (10): BalanceRow, DateTime, List, BalanceRow, DeliveredRow, ItemRow, MovedRow, MoveRow (+2 more)

### Community 182 - ".LbtnJCSave_Click"
Cohesion: 0.19
Nodes (5): Dictionary, List, DateTime, Nullable, JobCardLine

### Community 183 - ".GridDeliveries_RowCommand"
Cohesion: 0.30
Nodes (4): DateTime, GridViewCommandEventArgs, DeliveryRow, PodRow

### Community 184 - "LastCallLog"
Cohesion: 0.50
Nodes (3): DateTime, Nullable, LastCallLog

### Community 189 - "StockCountMaster"
Cohesion: 0.50
Nodes (3): DateTime, Nullable, StockCountMaster

### Community 190 - "WorksOrderHeader"
Cohesion: 0.50
Nodes (3): DateTime, Nullable, WorksOrderHeader

### Community 192 - "GetOneDocHeaderFromDocID_Result"
Cohesion: 0.40
Nodes (3): DateTime, Nullable, GetOneDocHeaderFromDocID_Result

### Community 193 - "GetProdPlanMovementTransactions_Result"
Cohesion: 0.40
Nodes (3): DateTime, Nullable, GetProdPlanMovementTransactions_Result

### Community 194 - "PickSlipRefresh.js"
Cohesion: 0.83
Nodes (3): onError(), onSuccess(), refreshKanbanBoard()

### Community 195 - "Deploy_ALL_Mobile_2026-07-19.sql"
Cohesion: 0.50
Nodes (3): dbo.ManfPostedAdjustments, dbo.PickSlipLineLPNs, dbo.PickSlipLinePicks

### Community 197 - ".ToBatchLevel"
Cohesion: 0.22
Nodes (7): List, ISerialRollupRow, SerialRollup, DateTime, TransLine, DateTime, TransLine

### Community 200 - "GetQtyOnActiveJobCards_Result"
Cohesion: 0.40
Nodes (3): DateTime, Nullable, GetQtyOnActiveJobCards_Result

### Community 205 - "GetQtyOnActivePickSlips_Result"
Cohesion: 0.40
Nodes (3): DateTime, Nullable, GetQtyOnActivePickSlips_Result

### Community 216 - "ItemTransferHeader"
Cohesion: 0.50
Nodes (3): DateTime, Nullable, ItemTransferHeader

### Community 219 - "ItemsReorderLevel"
Cohesion: 0.50
Nodes (3): DateTime, Nullable, ItemsReorderLevel

### Community 220 - "ReceivingAddCost"
Cohesion: 0.50
Nodes (3): DateTime, Nullable, ReceivingAddCost

### Community 227 - ".SendAsync"
Cohesion: 0.25
Nodes (6): CancellationToken, Exception, SageTimingHandler, DelegatingHandler, HttpRequestMessage, HttpResponseMessage

## Knowledge Gaps
- **104 isolated node(s):** `BOMLink`, `BoMLineN`, `BoMLine`, `DocumentLine`, `InventoryDemandsLine` (+99 more)
  These have ≤1 connection - possible missing edges or undocumented components.
- **52 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `BasePage` connect `BasePage` to `WorksOrdersManf`, `PickingSlip`, `WorksOrdersCloseOff`, `JobCard`, `DashboardSales`, `Traceability`, `UserDetails`, `StockMovement`, `TransferSlip`, `OSPurchaseOrdersPartial`, `PurchaseOrdersIncomplete`, `Helper`, `SalesOrdersIncomplete`, `OSSalesOrders`, `ItemStkAdjustment`, `BOMDetailed`, `Transfer`, `SalesGPPage`, `StockCounts`, `WorksOrdersDetailed`, `WorksOrdersHeaders`, `ItemConvertUOM`, `BespokeReports`, `TransferHeaders`, `WorksOrdersManfHeaders`, `SalesOrder`, `ItemsHeaders`, `ItemQOHSync`, `JobTracking`, `PickingSlipTracking`, `StockControl`, `KitDetailed`, `ProductionRMD`, `WorksOrdersManfDetailed`, `WorksOrdersRMEdit`, `ConsignmentUsagePage`, `StockCountCreate`, `ItemEdit`, `BOMCreate`, `ForeCastHeaders`, `ReOrderReport`, `ForeCastDetailed`, `ItemStoresLink`, `Deliveries`, `StockCountVariances`, `StockEnquiry`, `JobCardGPPage`, `Dashboard`, `ExpiryControl`, `FGDemands`, `Receiving`, `ReturnablesPage`, `KitCreate`, `ConfigCompany`, `SBMS`, `ConfigProcesses`, `OSPurchaseOrders`, `StockCountUpload`, `StoresMaster`, `ConfigRoles`, `ItemsOnHandAnalysis`, `ItemsOnHandByStore`, `ConfigUsers`, `BOMHeaders`, `ConfigDelivery`, `ConfirmDeliveryM`, `BOMComponentLinks`, `KitHeaders`, `TransferSelect`, `BundleHeaders`, `JobTrackingHistory`, `JobCards`, `TransferHistory`, `dndPurchaseOrders`, `dndSupplierInvoices`, `LabelPrint`, `BundleDetailed`, `.LogOut`, `PickingSlipTrackStatic`, `ProductionTrackingStatic`, `ConfigAccounts`, `ViewPDF`, `ConfigMaster`, `ReceivingRecovery`, `.Render`?**
  _High betweenness centrality (0.330) - this node is a cross-community bridge._
- **Why does `SBMS.Models` connect `SBMS.Models` to `Nullable`, `WorksOrdersManf`, `PickingSlip`, `WorksOrdersCloseOff`, `JobCard`, `Traceability`, `SBMSEntities`, `StockMovement`, `TransferSlip`, `OSPurchaseOrdersPartial`, `PurchaseOrdersIncomplete`, `Helper`, `SalesOrdersIncomplete`, `OSSalesOrders`, `ItemStkAdjustment`, `BOMDetailed`, `Transfer`, `SalesGPPage`, `StockCountLineM`, `StockCounts`, `WorksOrdersDetailed`, `ReceiveScanM`, `WorksOrdersHeaders`, `ItemConvertUOM`, `TransferHeaders`, `WorksOrdersManfHeaders`, `ItemsHeaders`, `ItemQOHSync`, `JobTracking`, `PickingSlipTracking`, `DocHeader`, `KitDetailed`, `ReceiveCountM`, `ProductionRMD`, `PickingSlipM`, `WorksOrdersManfDetailed`, `WorksOrdersRMEdit`, `ConsignmentUsagePage`, `ReceivingM`, `StockCountCreate`, `ItemEdit`, `BOMCreate`, `ForeCastHeaders`, `ReOrderReport`, `ForeCastDetailed`, `StockMoveM`, `SerialPicking`, `Login`, `ItemStoresLink`, `Deliveries`, `StockCountVariances`, `StockEnquiry`, `JobCardGPPage`, `Dashboard`, `ExpiryControl`, `FGDemands`, `ReturnablesPage`, `KitCreate`, `ConfigCompany`, `SBMS`, `ConfigProcesses`, `OSPurchaseOrders`, `OSPickingSlipsM`, `DataFusionOnboard`, `StockCountUpload`, `StoresMaster`, `ConfigRoles`, `ItemsOnHandAnalysis`, `ItemsOnHandByStore`, `ConfigUsers`, `BOMHeaders`, `OSPurchaseOrdersM`, `ConfigDelivery`, `ConfirmDeliveryM`, `BOMComponentLinks`, `KitHeaders`, `StockCountsM`, `TransferSelect`, `BundleHeaders`, `JobTrackingHistory`, `JobCards`, `TransferHistory`, `LabelPrint`, `BundleDetailed`, `ItemLookupM`, `DataFusionOnboardFinish`, `.LogOut`, `PickingSlipTrackStatic`, `ProductionTrackingStatic`, `PickSlipLine`, `ConfigAccounts`, `ViewPDF`, `GetQtyOnActiveWorksOrders_Result`, `GetAllActiveJobCards_Result`, `ReceivingRecovery`, `GetOnePickingSlipFromDocHeaderID_Result`, `GetStckCountDetails_Result`, `.GetStoreAvgCost`, `PickingSlipMaster`, `Global`, `ItemsMaster`, `NotificationsM`, `ForCastHeader`, `.BindStock`, `Notification`, `ForCastLine`, `JobCardHide`, `.Close`, `GetAllActivePickingSlips_Result`, `GetUserFromCreds_Result`, `.GetAllStockLevelsByLotNumber_ExclStore`, `.GetItemsQtyOnHandMaster`, `.GetStckCountVariances`, `.btnSaveConfirm_Click`, `.Post`, `PaymentNotify`, `.GetValidateBarcode`, `PickSlipTransaction`, `ProdPlanLine`, `GetListOfDocHeadersByType_Result`, `.sp_GetItemsForDisplay`, `GetOneJobCardFromDocHeaderID_Result`, `StockCountLine`, `GetQtyOnActivePurchaseOrders_Result`, `JobCardsMaster`, `ReceivingOutstanding`, `UsersMaster`, `BOMLine`, `AvCostChangeLog`, `CompanyMaster`, `POReconcileSummary`, `DynamicReport`, `DocumentLineOrigValues.cs`, `Returnables`, `.LbtnJCSave_Click`, `LastCallLog`, `StockCountMaster`, `WorksOrderHeader`, `.GetActiveLotNumbersLinkedToStores`, `GetOneDocHeaderFromDocID_Result`, `GetProdPlanMovementTransactions_Result`, `.ToBatchLevel`, `GetQtyOnActiveJobCards_Result`, `GetQtyOnActivePickSlips_Result`, `.GetOpeningBalancesAllStores_No_LotNum`, `ItemTransferHeader`, `.GetBOMLinesFromBomHeaderID`, `ItemsReorderLevel`, `ReceivingAddCost`?**
  _High betweenness centrality (0.136) - this node is a cross-community bridge._
- **Why does `SBMSEntities` connect `SBMSEntities` to `Nullable`, `WorksOrdersManf`, `SBMS.Models`, `.GetConnectionString`, `Traceability`, `UserDetails`, `ForCastHeader`, `Notification`, `TransferSlip`, `ForCastLine`, `JobCardHide`, `.Close`, `GetAllActivePickingSlips_Result`, `BOMDetailed`, `.GetAllStockLevelsByLotNumber_ExclStore`, `SalesGPPage`, `.GetItemsQtyOnHandMaster`, `.btnSaveConfirm_Click`, `.GetStckCountVariances`, `ReceiveScanM`, `GetUserFromCreds_Result`, `QuickMoveM`, `.GetValidateBarcode`, `PickSlipTransaction`, `ProdPlanLine`, `SalesOrder`, `GetListOfDocHeadersByType_Result`, `GetOneJobCardFromDocHeaderID_Result`, `.sp_GetItemsForDisplay`, `StockCountLine`, `GetQtyOnActivePurchaseOrders_Result`, `JobCardsMaster`, `DocHeader`, `ReceivingOutstanding`, `BOMLine`, `UsersMaster`, `WorksOrdersRMEdit`, `ConsignmentUsagePage`, `AvCostChangeLog`, `CompanyMaster`, `DynamicReport`, `ReceivingM`, `.ShowSweetAlert`, `.HeaderLineId`, `Returnables`, `.LbtnJCSave_Click`, `SerialPicking`, `LastCallLog`, `StockMoveM`, `JobCardGPPage`, `StockCountMaster`, `.GetActiveLotNumbersLinkedToStores`, `GetOneDocHeaderFromDocID_Result`, `GetProdPlanMovementTransactions_Result`, `WorksOrderHeader`, `ReturnablesPage`, `Receiving`, `ManufactureM`, `ConfigCompany`, `GetQtyOnActiveJobCards_Result`, `GetQtyOnActivePickSlips_Result`, `.GetOpeningBalancesAllStores_No_LotNum`, `ItemTransferHeader`, `.GetBOMLinesFromBomHeaderID`, `ItemsReorderLevel`, `ReceivingAddCost`, `ItemLookupM`, `PickSlipLine`, `GetQtyOnActiveWorksOrders_Result`, `EventArgs`, `GetAllActiveJobCards_Result`, `GetOnePickingSlipFromDocHeaderID_Result`, `GetStckCountDetails_Result`, `.GetStoreAvgCost`, `PickingSlipMaster`, `ItemsMaster`?**
  _High betweenness centrality (0.077) - this node is a cross-community bridge._
- **What connects `BOMLink`, `BoMLineN`, `BoMLine` to the rest of the system?**
  _104 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Nullable` be split into smaller, more focused modules?**
  _Cohesion score 0.034594594594594595 - nodes in this community are weakly interconnected._
- **Should `WorksOrdersManf` be split into smaller, more focused modules?**
  _Cohesion score 0.03871239217336419 - nodes in this community are weakly interconnected._
- **Should `PickingSlip` be split into smaller, more focused modules?**
  _Cohesion score 0.04004817825956037 - nodes in this community are weakly interconnected._