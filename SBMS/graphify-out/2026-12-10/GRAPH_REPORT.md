# Graph Report - SBMS  (2026-12-10)

## Corpus Check
- 443 files · ~398,208 words
- Verdict: corpus is large enough that graph structure adds value.

## Summary
- 5097 nodes · 10035 edges · 282 communities (226 shown, 56 thin omitted)
- Extraction: 99% EXTRACTED · 1% INFERRED · 0% AMBIGUOUS · INFERRED: 114 edges (avg confidence: 0.76)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `19ddad26`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- Nullable
- WorksOrdersManf
- .GetConnectionString
- Document
- WorksOrdersCloseOff
- JobCard
- DashboardSales
- Traceability
- .ApiCallAsync
- SBMSEntities
- StockMovement
- TransferSlip
- OSPurchaseOrdersPartial
- PurchaseOrdersIncomplete
- HelpService
- SalesOrdersIncomplete
- OSSalesOrders
- ItemStkAdjustment
- QuickMoveM
- BOMDetailed
- Transfer
- SalesGPPage
- StockCountLineM
- StockCounts
- .ShowSweetAlert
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
- SageSend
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
- Helper
- ReOrderReport
- ForeCastDetailed
- StockMoveM
- .Close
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
- Notifications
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
- EventArgs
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
- .BindLines
- ConfigAccounts
- ViewPDF
- SupportTickets
- DashboardM
- ConfigMaster
- MobileBasePage
- SBMS.Models
- .BindData
- ReceivingRecovery
- .Build
- GetOnePickingSlipFromDocHeaderID_Result
- Page
- .GetStoreAvgCost
- PickingSlipMaster
- PDFFooter
- BinMask
- Global
- BasePage
- .DDItemCode_SelectedIndexChanged
- mssql1
- manifest.json
- NotificationsM
- serialCapture.js
- .ConvertToDataTable
- cTripleDES
- .CreatePDFDetailed
- DocLine
- ForCastHeader
- .BindStock
- .ConvertToDataTable
- .Page_Load
- mssql1
- .setUserDetails
- Authentication
- .Render
- .HeaderLineId
- .Inspect
- CommonScripts
- GetUserFromCreds_Result
- ChatService
- .SendToSage
- SageStore.cs
- .btnSaveConfirm_Click
- UserDetails
- WorksOrderPDFCreate
- PaymentNotify
- GetFGOpenBalances_Result
- .ToDataTable
- GetProdPlanMovementTransactions_Result
- GetQtyOnActiveJobCards_Result
- GetListOfDocHeadersByType_Result
- GetPickSlipMovementTransactions_Result
- GetQtyOnActivePickSlips_Result
- StockCountLine
- DataTableToJson.cs
- emailer.cs
- JobCardsMaster
- ReceivingOutstanding
- .FormatRow
- GetQtyOnActiveForecasts_Result
- Settings.Designer.cs
- Ver
- ForCastLine
- LastCallLog
- ReceivingAddCost
- SalesOrderHeader
- .GetKitLinesFromKitHeaderID1
- DynamicReport
- GetErrorResults.cs
- ReceivedUnit
- GetTrfOpeningBalances_Result.cs
- JobTransaction
- ItemAdjustment.cs
- .LbtnJCSave_Click
- .GridDeliveries_RowCommand
- POReconcileSummary
- RolesMaster
- SupplierAdjustment.cs
- .GridBOMs_RowCommand
- CompanyDetails.cs
- DocumentItemList.cs
- Stores.cs
- Add_SupportTickets.sql
- .GridPOs_RowDataBound
- .GridPOLines_RowDataBound
- PickSlipRefresh.js
- Deploy_ALL_Mobile_2026-07-19.sql
- .FilteredTransactions
- ISerialRollupRow
- .ToBatchLevel
- Add_SageSends.sql
- GetItemDemmandsAll_Result
- Add_Returnables.sql
- Fix_LotCost_Duplicate_Rows.sql
- .GridItemTrans_RowDataBound
- Add_ManfPostedAdjustments.sql
- Add_PickByBin.sql
- Deploy_LPN_Picking.sql
- Optimise_GetOpeningBalancesAllStores.sql
- ItemTransferHeader
- ItemsReorderLevel
- .ValidateUserAsync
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
1. `SBMS.Models` - 226 edges
2. `SBMS` - 214 edges
3. `SBMSEntities` - 212 edges
4. `SBMS.Classes` - 154 edges
5. `WorksOrdersManf` - 119 edges
6. `BasePage` - 95 edges
7. `UserDetails` - 90 edges
8. `SalesOrder` - 83 edges
9. `Receiving` - 80 edges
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

## Communities (282 total, 56 thin omitted)

### Community 0 - "Nullable"
Cohesion: 0.02
Nodes (63): Nullable, GetActiveLotNumbersLinkedToStores_Result, DateTime, Guid, Nullable, GetAllActiveJobCards_Result, DateTime, Guid (+55 more)

### Community 1 - "WorksOrdersManf"
Cohesion: 0.03
Nodes (47): ControlCollection, DateTime, Nullable, WorksOrderLine, Table, AccordionPane, CheckBox, Control (+39 more)

### Community 2 - ".GetConnectionString"
Cohesion: 0.04
Nodes (32): DateTime, Dictionary, EventArgs, GridViewRow, GridViewRowEventArgs, HashSet, List, long (+24 more)

### Community 3 - "Document"
Cohesion: 0.18
Nodes (7): List, Document, DocumentLine, List, SageSalesOrder, DateTime, SupplierInvoiceHeader

### Community 4 - "WorksOrdersCloseOff"
Cohesion: 0.05
Nodes (29): ITemplate, AccordionPane, Control, EventArgs, GridViewCommandEventArgs, GridViewRow, GridViewRowEventArgs, List (+21 more)

### Community 5 - "JobCard"
Cohesion: 0.08
Nodes (23): bool, DropDownList, long, string, CheckBox, ConfirmButtonExtender, DropDownList, FilteredTextBoxExtender (+15 more)

### Community 6 - "DashboardSales"
Cohesion: 0.07
Nodes (22): byte, EventArgs, GridViewPageEventArgs, GridViewSortEventArgs, List, string, Task, DropDownList (+14 more)

### Community 7 - "Traceability"
Cohesion: 0.05
Nodes (33): DataTable, ExcelHelper, EventArgs, List, string, Button, GridView, HtmlForm (+25 more)

### Community 8 - ".ApiCallAsync"
Cohesion: 0.13
Nodes (8): AuthenticationHeaderValue, HttpClient, JObject, List, Task, Task, Task, DocumentLineOrigValues

### Community 9 - "SBMSEntities"
Cohesion: 0.02
Nodes (64): string, JobCardHide, JobInfo, DbContext, DbModelBuilder, DbSet, JobInfo, Nullable (+56 more)

### Community 10 - "StockMovement"
Cohesion: 0.09
Nodes (13): EventArgs, DropDownList, GridView, HtmlForm, HtmlLink, Image, Label, LinkButton (+5 more)

### Community 11 - "TransferSlip"
Cohesion: 0.06
Nodes (27): StoresDto, EventArgs, GridViewRowEventArgs, int, List, Task, CalendarExtender, CheckBox (+19 more)

### Community 12 - "OSPurchaseOrdersPartial"
Cohesion: 0.07
Nodes (19): DateTime, EventArgs, GridViewPageEventArgs, GridViewRowEventArgs, GridViewSortEventArgs, List, Nullable, GridView (+11 more)

### Community 13 - "PurchaseOrdersIncomplete"
Cohesion: 0.07
Nodes (21): byte, DataSet, DataTable, EventArgs, GridViewCommandEventArgs, GridViewPageEventArgs, GridViewRowEventArgs, GridViewSortEventArgs (+13 more)

### Community 14 - "HelpService"
Cohesion: 0.18
Nodes (8): List, string, HelpService, RepeaterCommandEventArgs, DateTime, HelpArticle, SqlCommand, SqlDataReader

### Community 15 - "SalesOrdersIncomplete"
Cohesion: 0.05
Nodes (25): Config, byte, ConcurrentDictionary, DataSet, DataTable, EventArgs, GridViewCommandEventArgs, GridViewPageEventArgs (+17 more)

### Community 16 - "OSSalesOrders"
Cohesion: 0.06
Nodes (21): Dictionary, EventArgs, GridViewCommandEventArgs, GridViewRowEventArgs, GridViewSortEventArgs, List, CheckBox, CommonScripts (+13 more)

### Community 17 - "ItemStkAdjustment"
Cohesion: 0.07
Nodes (20): EventArgs, Task, ConfirmButtonExtender, DropDownList, FilteredTextBoxExtender, HiddenField, HtmlForm, HtmlInputButton (+12 more)

### Community 18 - "QuickMoveM"
Cohesion: 0.08
Nodes (21): Nullable, GetOpeningBalancesAllStores_Result, MoveDone, DropDownList, EventArgs, List, RepeaterCommandEventArgs, DropDownList (+13 more)

### Community 19 - "BOMDetailed"
Cohesion: 0.05
Nodes (33): EventArgs, GridViewRow, GridViewRowEventArgs, GridViewSortEventArgs, JObject, List, long, PageStatePersister (+25 more)

### Community 20 - "Transfer"
Cohesion: 0.07
Nodes (19): EventArgs, GridViewRowEventArgs, Task, DropDownList, FilteredTextBoxExtender, GridView, HtmlForm, HtmlInputButton (+11 more)

### Community 21 - "SalesGPPage"
Cohesion: 0.07
Nodes (28): DateTime, List, string, ItemCustomerRow, ItemRow, OrderLineRow, OrderRow, SalesGP (+20 more)

### Community 22 - "StockCountLineM"
Cohesion: 0.08
Nodes (20): DateTime, Nullable, GetStckCountDetails_Result, EventArgs, HashSet, List, RepeaterCommandEventArgs, RepeaterItemEventArgs (+12 more)

### Community 23 - "StockCounts"
Cohesion: 0.07
Nodes (17): EventArgs, GridViewRowEventArgs, GridViewSortEventArgs, CheckBox, DropDownList, GridView, HtmlForm, HtmlLink (+9 more)

### Community 24 - ".ShowSweetAlert"
Cohesion: 0.05
Nodes (25): Page, AlertHelper, EventArgs, GridViewRow, GridViewRowEventArgs, List, long, PageStatePersister (+17 more)

### Community 25 - "ReceiveScanM"
Cohesion: 0.08
Nodes (17): SessionValidator, EventArgs, List, RepeaterCommandEventArgs, RepeaterItemEventArgs, Task, CheckBox, HtmlForm (+9 more)

### Community 26 - "WorksOrdersHeaders"
Cohesion: 0.07
Nodes (18): EventArgs, GridViewPageEventArgs, GridViewRowEventArgs, GridViewSortEventArgs, long, ConfirmButtonExtender, DropDownList, GridView (+10 more)

### Community 27 - "ItemConvertUOM"
Cohesion: 0.07
Nodes (19): EventArgs, JObject, List, Task, ConfirmButtonExtender, DropDownList, FilteredTextBoxExtender, HtmlForm (+11 more)

### Community 28 - "BespokeReports"
Cohesion: 0.08
Nodes (14): DataSet, DataTable, EventArgs, GridViewPageEventArgs, GridViewRowEventArgs, GridViewSortEventArgs, GridView, HtmlForm (+6 more)

### Community 29 - "TransferHeaders"
Cohesion: 0.08
Nodes (17): EventArgs, GridViewRowEventArgs, GridViewSortEventArgs, long, ConfirmButtonExtender, DropDownList, GridView, HtmlForm (+9 more)

### Community 30 - "WorksOrdersManfHeaders"
Cohesion: 0.07
Nodes (18): EventArgs, GridViewPageEventArgs, GridViewRowEventArgs, GridViewSortEventArgs, long, PageStatePersister, DropDownList, GridView (+10 more)

### Community 31 - "SalesOrder"
Cohesion: 0.07
Nodes (25): bool, DateTime, EventArgs, long, string, ConfirmButtonExtender, DropDownList, GridView (+17 more)

### Community 32 - "ItemsHeaders"
Cohesion: 0.08
Nodes (21): ItemDisplayDTO, DataTable, EventArgs, GridViewPageEventArgs, GridViewSortEventArgs, List, CheckBox, GridView (+13 more)

### Community 33 - "ItemQOHSync"
Cohesion: 0.06
Nodes (22): CellParse, EventArgs, GridViewRowEventArgs, GridViewSortEventArgs, int, IQueryable, CheckBox, ConfirmButtonExtender (+14 more)

### Community 34 - "JobTracking"
Cohesion: 0.08
Nodes (17): Boolean, EventArgs, long, Button, CalendarExtender, HiddenField, HtmlForm, HtmlGenericControl (+9 more)

### Community 35 - "Mode 1 — count on scanner, receive on web"
Cohesion: 0.07
Nodes (40): Average cost per item per warehouse, Back-order reference B/O <DocumentNumber>, Two-level switch model (company licence, item behaviour), Mobile is deliberately narrower than web, Partially Invoiced status, Stock ledger is the cost record, CK_ItemsMaster_SerialNeedsLot constraint, DocHeader.RecStatus receiving lifecycle (+32 more)

### Community 36 - "PickingSlipTracking"
Cohesion: 0.09
Nodes (15): EventArgs, Button, CalendarExtender, HiddenField, HtmlForm, HtmlGenericControl, HtmlLink, Image (+7 more)

### Community 37 - "StockControl"
Cohesion: 0.09
Nodes (10): HyperLink, EventArgs, HtmlForm, HtmlLink, Image, Label, LinkButton, ScriptManager (+2 more)

### Community 38 - "SageSend"
Cohesion: 0.17
Nodes (12): ConcurrentDictionary, DateTime, Func, Guid, int, string, Task, Row (+4 more)

### Community 39 - "KitDetailed"
Cohesion: 0.08
Nodes (21): EventArgs, GridViewRow, GridViewRowEventArgs, List, long, string, Task, ConfirmButtonExtender (+13 more)

### Community 40 - "ReceiveCountM"
Cohesion: 0.08
Nodes (18): Nullable, Store, EventArgs, List, RepeaterCommandEventArgs, RepeaterItemEventArgs, DropDownList, HiddenField (+10 more)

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
Nodes (30): DateTime, List, string, ConsignmentUsage, StoreRow, UsageHeader, UsageLine, bool (+22 more)

### Community 46 - "ReceivingM"
Cohesion: 0.10
Nodes (16): PutAwayDone, EventArgs, List, DropDownList, HiddenField, HtmlForm, Label, LinkButton (+8 more)

### Community 47 - "StockCountCreate"
Cohesion: 0.09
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

### Community 51 - "Helper"
Cohesion: 0.11
Nodes (12): EventArgs, DropDownList, HtmlForm, HtmlLink, Label, LinkButton, Literal, Panel (+4 more)

### Community 52 - "ReOrderReport"
Cohesion: 0.08
Nodes (23): DateTime, EventArgs, GridViewRowEventArgs, GridViewSortEventArgs, List, string, CheckBox, GridView (+15 more)

### Community 53 - "ForeCastDetailed"
Cohesion: 0.09
Nodes (18): EventArgs, GridViewRow, GridViewRowEventArgs, List, long, GridView, HtmlForm, HtmlInputButton (+10 more)

### Community 54 - "StockMoveM"
Cohesion: 0.10
Nodes (15): Nullable, ItemTransferLine, EventArgs, RepeaterCommandEventArgs, string, HiddenField, Label, LinkButton (+7 more)

### Community 55 - ".Close"
Cohesion: 0.14
Nodes (9): List, PartDelivery, Exception, IEnumerable, int, List, SerialPicking, ReceivedUnit (+1 more)

### Community 56 - "Login"
Cohesion: 0.09
Nodes (17): byte, EventArgs, CheckBox, DropDownList, HiddenField, HtmlAnchor, HtmlForm, HtmlGenericControl (+9 more)

### Community 57 - "ItemStoresLink"
Cohesion: 0.10
Nodes (17): EventArgs, GridViewPageEventArgs, GridViewSortEventArgs, IQueryable, DropDownList, GridView, HtmlForm, HtmlLink (+9 more)

### Community 58 - "Deliveries"
Cohesion: 0.12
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
Nodes (15): Dictionary, EventArgs, Guid, CheckBox, CommonScripts, DropDownList, HtmlForm, HtmlGenericControl (+7 more)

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
Cohesion: 0.04
Nodes (36): JArray, decimal, EventArgs, GridViewRow, Guid, HashSet, List, long (+28 more)

### Community 67 - "ReturnablesPage"
Cohesion: 0.07
Nodes (27): BalanceRow, DateTime, List, BalanceRow, DeliveredRow, ItemRow, MovedRow, MoveRow (+19 more)

### Community 68 - "KitCreate"
Cohesion: 0.09
Nodes (19): EventArgs, GridViewRow, GridViewRowEventArgs, List, long, DropDownList, FilteredTextBoxExtender, GridView (+11 more)

### Community 69 - "toastr.min.js"
Cohesion: 0.15
Nodes (31): addRow(), choose(), clearMarks(), close(), enhance(), hookPartialPostbacks(), mark(), onKey() (+23 more)

### Community 70 - "ConfigCompany"
Cohesion: 0.09
Nodes (19): EventArgs, BalloonPopupExtender, CheckBox, DropDownList, FileUpload, HiddenField, HtmlForm, HtmlLink (+11 more)

### Community 71 - "Notifications"
Cohesion: 0.14
Nodes (10): DateTime, Nullable, Notification, Dictionary, EventArgs, int, List, WebMethod (+2 more)

### Community 72 - "ConfigProcesses"
Cohesion: 0.10
Nodes (15): EventArgs, GridViewRowEventArgs, CheckBox, GridView, HtmlForm, HtmlInputButton, HtmlLink, Image (+7 more)

### Community 73 - "OSPurchaseOrders"
Cohesion: 0.09
Nodes (15): EventArgs, CheckBox, DropDownList, GridView, HtmlForm, HtmlLink, Image, Label (+7 more)

### Community 74 - "OSPickingSlipsM"
Cohesion: 0.10
Nodes (17): PSListRow, DateTime, EventArgs, List, RepeaterItemEventArgs, DropDownList, HtmlForm, Label (+9 more)

### Community 75 - "DataFusionOnboard"
Cohesion: 0.11
Nodes (18): byte, EventArgs, Task, CheckBox, CommonScripts, DropDownList, HtmlForm, HtmlLink (+10 more)

### Community 76 - "StockCountUpload"
Cohesion: 0.10
Nodes (11): EventArgs, Button, FileUpload, HtmlForm, HtmlLink, Image, Label, LinkButton (+3 more)

### Community 77 - "SageOAuth"
Cohesion: 0.26
Nodes (7): DateTime, Dictionary, HttpClient, NameValueCollection, Task, SageOAuth, SageOAuthToken

### Community 78 - "StoresMaster"
Cohesion: 0.08
Nodes (24): bool, DateTime, List, SageCustomerDto, SageCustomerList, SageCustomers, DataControlField, EventArgs (+16 more)

### Community 79 - "ConfigRoles"
Cohesion: 0.11
Nodes (15): EventArgs, GridViewRowEventArgs, CheckBox, GridView, HtmlForm, HtmlInputButton, HtmlLink, Image (+7 more)

### Community 80 - "ItemsOnHandAnalysis"
Cohesion: 0.10
Nodes (17): decimal, EventArgs, GridViewPageEventArgs, GridViewRowEventArgs, GridViewSortEventArgs, long, GridView, HtmlForm (+9 more)

### Community 81 - "ItemsOnHandByStore"
Cohesion: 0.10
Nodes (17): decimal, EventArgs, GridViewPageEventArgs, GridViewRowEventArgs, GridViewSortEventArgs, long, GridView, HtmlForm (+9 more)

### Community 82 - "ConfigUsers"
Cohesion: 0.10
Nodes (17): EventArgs, GridViewRowEventArgs, CheckBox, DropDownList, GridView, HtmlForm, HtmlInputButton, HtmlLink (+9 more)

### Community 83 - "BOMHeaders"
Cohesion: 0.12
Nodes (14): EventArgs, GridViewRowEventArgs, ConfirmButtonExtender, GridView, HtmlForm, HtmlLink, Image, Label (+6 more)

### Community 84 - "OSPurchaseOrdersM"
Cohesion: 0.12
Nodes (13): EventArgs, RepeaterItemEventArgs, DropDownList, HtmlForm, Label, LinkButton, Panel, Repeater (+5 more)

### Community 85 - "ConfigDelivery"
Cohesion: 0.12
Nodes (14): EventArgs, GridViewRowEventArgs, GridView, HtmlForm, HtmlInputButton, HtmlLink, Image, Label (+6 more)

### Community 86 - "ConfirmDeliveryM"
Cohesion: 0.13
Nodes (13): DateTime, EventArgs, HiddenField, HtmlForm, Label, LinkButton, Literal, Panel (+5 more)

### Community 87 - "BOMComponentLinks"
Cohesion: 0.13
Nodes (13): EventArgs, List, long, GridView, HtmlForm, HtmlLink, Image, Label (+5 more)

### Community 88 - "KitHeaders"
Cohesion: 0.11
Nodes (15): EventArgs, GridViewRowEventArgs, long, ConfirmButtonExtender, GridView, HtmlForm, HtmlLink, Image (+7 more)

### Community 89 - "StockCountsM"
Cohesion: 0.14
Nodes (11): EventArgs, CheckBox, DropDownList, HtmlForm, Label, LinkButton, Panel, ScriptManager (+3 more)

### Community 90 - "TransferSelect"
Cohesion: 0.11
Nodes (15): EventArgs, long, CalendarExtender, DropDownList, HtmlForm, HtmlLink, Image, Label (+7 more)

### Community 91 - "BundleHeaders"
Cohesion: 0.11
Nodes (14): EventArgs, GridViewRowEventArgs, long, GridView, HtmlForm, HtmlLink, Image, Label (+6 more)

### Community 92 - "JobTrackingHistory"
Cohesion: 0.12
Nodes (13): decimal, EventArgs, GridViewRowEventArgs, GridViewSortEventArgs, long, GridView, HtmlForm, HtmlLink (+5 more)

### Community 93 - "JobCards"
Cohesion: 0.10
Nodes (18): DateTime, EventArgs, GridViewSortEventArgs, Guid, CommonScripts, DropDownList, GridView, HtmlForm (+10 more)

### Community 95 - "TransferHistory"
Cohesion: 0.09
Nodes (18): DataTable, DateTime, EventArgs, GridViewPageEventArgs, GridViewRowEventArgs, GridViewSortEventArgs, int, long (+10 more)

### Community 96 - "dndPurchaseOrders"
Cohesion: 0.12
Nodes (15): EventArgs, Accordion, DropDownList, HiddenField, HtmlForm, HtmlInputButton, HtmlLink, Label (+7 more)

### Community 97 - "dndSupplierInvoices"
Cohesion: 0.12
Nodes (15): EventArgs, Accordion, DropDownList, HiddenField, HtmlForm, HtmlInputButton, HtmlLink, Label (+7 more)

### Community 98 - "LabelPrint"
Cohesion: 0.13
Nodes (13): float, EventArgs, long, CheckBox, DropDownList, HtmlForm, HtmlLink, Image (+5 more)

### Community 99 - "toastr.js"
Cohesion: 0.22
Nodes (18): displayNotification(), fetchNewNotifications(), markMessageAsRead(), clear(), clearContainer(), clearToast(), createContainer(), error() (+10 more)

### Community 100 - "BundleDetailed"
Cohesion: 0.13
Nodes (13): EventArgs, long, string, GridView, HtmlForm, HtmlLink, Image, Label (+5 more)

### Community 101 - "ItemLookupM"
Cohesion: 0.19
Nodes (8): EventArgs, HtmlForm, Label, LinkButton, Panel, Repeater, TextBox, ItemLookupM

### Community 102 - "ApiUrlCall"
Cohesion: 0.15
Nodes (14): bool, byte, ConcurrentDictionary, DataSet, DateTime, Dictionary, string, ApiUrlCall (+6 more)

### Community 103 - "DataFusionOnboardFinish"
Cohesion: 0.12
Nodes (14): EventArgs, long, CommonScripts, HtmlForm, HtmlLink, Image, Label, LinkButton (+6 more)

### Community 104 - ".LogOut"
Cohesion: 0.12
Nodes (12): Guid, Boolean, EventArgs, WebMethod, HtmlForm, HtmlGenericControl, HtmlLink, Image (+4 more)

### Community 105 - "PickingSlipTrackStatic"
Cohesion: 0.14
Nodes (11): EventArgs, WebMethod, HtmlForm, HtmlGenericControl, HtmlLink, Image, LinkButton, Panel (+3 more)

### Community 106 - "ProductionTrackingStatic"
Cohesion: 0.14
Nodes (11): Boolean, EventArgs, WebMethod, HtmlForm, HtmlGenericControl, HtmlLink, Image, LinkButton (+3 more)

### Community 107 - ".BindLines"
Cohesion: 0.16
Nodes (6): BinStockRow, DateTime, Nullable, PickSlipLine, List, RepeaterItemEventArgs

### Community 108 - "ConfigAccounts"
Cohesion: 0.20
Nodes (8): EventArgs, GridView, HtmlForm, HtmlLink, Image, LinkButton, ScriptManager, ConfigAccounts

### Community 109 - "ViewPDF"
Cohesion: 0.15
Nodes (11): HtmlIframe, EventArgs, HtmlForm, HtmlGenericControl, HtmlLink, Image, Label, LinkButton (+3 more)

### Community 110 - "SupportTickets"
Cohesion: 0.16
Nodes (10): DateTime, Dictionary, HttpClient, int, List, long, Task, Pending (+2 more)

### Community 111 - "DashboardM"
Cohesion: 0.16
Nodes (6): EventArgs, HtmlForm, Label, LinkButton, PlaceHolder, DashboardM

### Community 112 - "ConfigMaster"
Cohesion: 0.17
Nodes (9): EventArgs, HtmlForm, HtmlLink, Image, LinkButton, ScriptManager, UpdatePanel, UpdateProgress (+1 more)

### Community 113 - "MobileBasePage"
Cohesion: 0.20
Nodes (3): HiddenField, string, MobileBasePage

### Community 114 - "SBMS.Models"
Cohesion: 0.04
Nodes (3): SBMS.Classes, SBMS, SBMS.Models

### Community 116 - "ReceivingRecovery"
Cohesion: 0.21
Nodes (7): EventArgs, GridViewCommandEventArgs, GridView, HtmlForm, Label, Panel, ReceivingRecovery

### Community 117 - ".Build"
Cohesion: 0.17
Nodes (10): DataTable, decimal, Func, IEnumerable, IList, string, Line, QtyMatrix (+2 more)

### Community 118 - "GetOnePickingSlipFromDocHeaderID_Result"
Cohesion: 0.40
Nodes (3): DateTime, Nullable, GetOnePickingSlipFromDocHeaderID_Result

### Community 119 - "Page"
Cohesion: 0.25
Nodes (5): HttpRequest, Page, EventArgs, string, SageCallback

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
Cohesion: 0.27
Nodes (4): EventArgs, Exception, Global, HttpApplication

### Community 125 - "BasePage"
Cohesion: 0.19
Nodes (6): bool, EventArgs, HashSet, NameValueCollection, BasePage, EventArgs

### Community 127 - "mssql1"
Cohesion: 0.20
Nodes (9): dependencies, mssql1, secrets1, connectionId, dynamicId, secretStore, serviceConnectorResourceId, type (+1 more)

### Community 128 - "manifest.json"
Cohesion: 0.17
Nodes (11): background_color, description, display, icons, id, name, orientation, scope (+3 more)

### Community 129 - "NotificationsM"
Cohesion: 0.25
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

### Community 133 - ".CreatePDFDetailed"
Cohesion: 0.15
Nodes (8): DnSettings, JToken, DateTime, Guid, Nullable, DocHeader, JObject, Task

### Community 134 - "DocLine"
Cohesion: 0.15
Nodes (7): DateTime, Nullable, DocLine, Nullable, GetItemLinkedStores_Result, Nullable, GetKitLinesFromKitCode_Result

### Community 135 - "ForCastHeader"
Cohesion: 0.50
Nodes (3): DateTime, Nullable, ForCastHeader

### Community 136 - ".BindStock"
Cohesion: 0.18
Nodes (5): Nullable, GetAllStockLevels_Result, GridViewPageEventArgs, GridViewSortEventArgs, List

### Community 137 - ".ConvertToDataTable"
Cohesion: 0.32
Nodes (5): DataTable, List, csvReader, Item, Item

### Community 139 - "mssql1"
Cohesion: 0.25
Nodes (7): dependencies, mssql1, secrets1, connectionId, dynamicId, type, type

### Community 141 - ".setUserDetails"
Cohesion: 0.43
Nodes (3): Guid, string, LocalPassword

### Community 143 - ".Render"
Cohesion: 0.17
Nodes (6): HtmlTextWriter, HtmlTextWriter, HtmlTextWriter, HtmlTextWriter, HtmlTextWriter, HtmlTextWriter

### Community 145 - ".Inspect"
Cohesion: 0.25
Nodes (7): bool, List, string, PickCloseOff, Result, SlipState, SlipState

### Community 146 - "CommonScripts"
Cohesion: 0.33
Nodes (3): EventArgs, CommonScripts, UserControl

### Community 147 - "GetUserFromCreds_Result"
Cohesion: 0.33
Nodes (4): DateTime, Guid, Nullable, GetUserFromCreds_Result

### Community 148 - "ChatService"
Cohesion: 0.29
Nodes (5): HttpClient, NameValueCollection, string, Task, ChatService

### Community 149 - ".SendToSage"
Cohesion: 0.19
Nodes (5): Dictionary, HttpContext, List, Page, Row

### Community 151 - ".btnSaveConfirm_Click"
Cohesion: 0.24
Nodes (3): Nullable, GetLinkedStoredFromItem_Result, List

### Community 152 - "UserDetails"
Cohesion: 0.17
Nodes (9): string, AddCostJournal, DateTime, Guid, int, UserDetails, JObject, List (+1 more)

### Community 153 - "WorksOrderPDFCreate"
Cohesion: 0.33
Nodes (5): long, string, HtmlForm, HtmlLink, WorksOrderPDFCreate

### Community 154 - "PaymentNotify"
Cohesion: 0.10
Nodes (13): byte, ConfigEncryptionHelper, EncryptApiKeyUtility, HttpContext, KeepAlive, HttpContext, List, Payload (+5 more)

### Community 155 - "GetFGOpenBalances_Result"
Cohesion: 0.40
Nodes (3): DateTime, Nullable, GetFGOpenBalances_Result

### Community 156 - ".ToDataTable"
Cohesion: 0.40
Nodes (3): DataTable, IEnumerable, IEnumerableExtensions

### Community 157 - "GetProdPlanMovementTransactions_Result"
Cohesion: 0.40
Nodes (3): DateTime, Nullable, GetProdPlanMovementTransactions_Result

### Community 158 - "GetQtyOnActiveJobCards_Result"
Cohesion: 0.40
Nodes (3): DateTime, Nullable, GetQtyOnActiveJobCards_Result

### Community 159 - "GetListOfDocHeadersByType_Result"
Cohesion: 0.22
Nodes (6): DateTime, Guid, Nullable, GetListOfDocHeadersByType_Result, List, List

### Community 160 - "GetPickSlipMovementTransactions_Result"
Cohesion: 0.40
Nodes (3): DateTime, Nullable, GetPickSlipMovementTransactions_Result

### Community 161 - "GetQtyOnActivePickSlips_Result"
Cohesion: 0.40
Nodes (3): DateTime, Nullable, GetQtyOnActivePickSlips_Result

### Community 162 - "StockCountLine"
Cohesion: 0.50
Nodes (3): DateTime, Nullable, StockCountLine

### Community 165 - "JobCardsMaster"
Cohesion: 0.40
Nodes (4): DateTime, Guid, Nullable, JobCardsMaster

### Community 166 - "ReceivingOutstanding"
Cohesion: 0.40
Nodes (4): DateTime, Guid, Nullable, ReceivingOutstanding

### Community 168 - "GetQtyOnActiveForecasts_Result"
Cohesion: 0.40
Nodes (3): DateTime, Nullable, GetQtyOnActiveForecasts_Result

### Community 169 - "Settings.Designer.cs"
Cohesion: 0.50
Nodes (3): ApplicationSettingsBase, SBMS.Properties, Settings

### Community 171 - "ForCastLine"
Cohesion: 0.50
Nodes (3): DateTime, Nullable, ForCastLine

### Community 172 - "LastCallLog"
Cohesion: 0.50
Nodes (3): DateTime, Nullable, LastCallLog

### Community 173 - "ReceivingAddCost"
Cohesion: 0.50
Nodes (3): DateTime, Nullable, ReceivingAddCost

### Community 176 - "DynamicReport"
Cohesion: 0.50
Nodes (3): DateTime, Nullable, DynamicReport

### Community 178 - "ReceivedUnit"
Cohesion: 0.67
Nodes (3): DateTime, Nullable, ReceivedUnit

### Community 180 - "JobTransaction"
Cohesion: 0.50
Nodes (3): DateTime, Nullable, JobTransaction

### Community 182 - ".LbtnJCSave_Click"
Cohesion: 0.21
Nodes (5): Dictionary, List, DateTime, Nullable, JobCardLine

### Community 183 - ".GridDeliveries_RowCommand"
Cohesion: 0.30
Nodes (4): DateTime, GridViewCommandEventArgs, DeliveryRow, PodRow

### Community 194 - "PickSlipRefresh.js"
Cohesion: 0.83
Nodes (3): onError(), onSuccess(), refreshKanbanBoard()

### Community 195 - "Deploy_ALL_Mobile_2026-07-19.sql"
Cohesion: 0.50
Nodes (3): dbo.ManfPostedAdjustments, dbo.PickSlipLineLPNs, dbo.PickSlipLinePicks

### Community 197 - "ISerialRollupRow"
Cohesion: 0.40
Nodes (5): ISerialRollupRow, DateTime, TransLine, DateTime, TransLine

### Community 198 - ".ToBatchLevel"
Cohesion: 0.25
Nodes (4): List, SerialRollup, List, TransLine

### Community 200 - "GetItemDemmandsAll_Result"
Cohesion: 0.40
Nodes (3): DateTime, Nullable, GetItemDemmandsAll_Result

### Community 216 - "ItemTransferHeader"
Cohesion: 0.50
Nodes (3): DateTime, Nullable, ItemTransferHeader

### Community 219 - "ItemsReorderLevel"
Cohesion: 0.50
Nodes (3): DateTime, Nullable, ItemsReorderLevel

### Community 227 - ".ValidateUserAsync"
Cohesion: 0.17
Nodes (6): CancellationToken, Exception, SageTimingHandler, DelegatingHandler, HttpRequestMessage, HttpResponseMessage

## Knowledge Gaps
- **107 isolated node(s):** `BOMLink`, `BoMLineN`, `BoMLine`, `DocumentLine`, `InventoryDemandsLine` (+102 more)
  These have ≤1 connection - possible missing edges or undocumented components.
- **56 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `BasePage` connect `BasePage` to `WorksOrdersManf`, `.GetConnectionString`, `WorksOrdersCloseOff`, `JobCard`, `DashboardSales`, `Traceability`, `StockMovement`, `TransferSlip`, `OSPurchaseOrdersPartial`, `PurchaseOrdersIncomplete`, `SalesOrdersIncomplete`, `OSSalesOrders`, `ItemStkAdjustment`, `BOMDetailed`, `Transfer`, `SalesGPPage`, `StockCounts`, `.ShowSweetAlert`, `WorksOrdersHeaders`, `ItemConvertUOM`, `BespokeReports`, `TransferHeaders`, `WorksOrdersManfHeaders`, `SalesOrder`, `ItemsHeaders`, `ItemQOHSync`, `JobTracking`, `PickingSlipTracking`, `StockControl`, `KitDetailed`, `ProductionRMD`, `WorksOrdersManfDetailed`, `WorksOrdersRMEdit`, `ConsignmentUsagePage`, `StockCountCreate`, `ItemEdit`, `BOMCreate`, `ForeCastHeaders`, `Helper`, `ReOrderReport`, `ForeCastDetailed`, `ItemStoresLink`, `Deliveries`, `StockCountVariances`, `StockEnquiry`, `JobCardGPPage`, `Dashboard`, `ExpiryControl`, `FGDemands`, `Receiving`, `ReturnablesPage`, `KitCreate`, `ConfigCompany`, `ConfigProcesses`, `OSPurchaseOrders`, `StockCountUpload`, `StoresMaster`, `ConfigRoles`, `ItemsOnHandAnalysis`, `ItemsOnHandByStore`, `ConfigUsers`, `BOMHeaders`, `ConfigDelivery`, `BOMComponentLinks`, `KitHeaders`, `TransferSelect`, `BundleHeaders`, `JobTrackingHistory`, `JobCards`, `TransferHistory`, `dndPurchaseOrders`, `dndSupplierInvoices`, `LabelPrint`, `BundleDetailed`, `.LogOut`, `PickingSlipTrackStatic`, `ProductionTrackingStatic`, `ConfigAccounts`, `ViewPDF`, `ConfigMaster`, `MobileBasePage`, `ReceivingRecovery`, `Page`, `.Render`, `UserDetails`, `WorksOrderPDFCreate`?**
  _High betweenness centrality (0.360) - this node is a cross-community bridge._
- **Why does `SBMS.Models` connect `SBMS.Models` to `Nullable`, `WorksOrdersManf`, `Document`, `.CreatePDFDetailed`, `DocLine`, `ForCastHeader`, `.ApiCallAsync`, `SBMSEntities`, `.BindStock`, `Traceability`, `HelpService`, `QuickMoveM`, `GetUserFromCreds_Result`, `BOMDetailed`, `SageStore.cs`, `.btnSaveConfirm_Click`, `StockCountLineM`, `GetFGOpenBalances_Result`, `ItemConvertUOM`, `GetProdPlanMovementTransactions_Result`, `GetQtyOnActiveJobCards_Result`, `GetListOfDocHeadersByType_Result`, `GetPickSlipMovementTransactions_Result`, `GetQtyOnActivePickSlips_Result`, `StockCountLine`, `JobCardsMaster`, `ReceivingOutstanding`, `GetQtyOnActiveForecasts_Result`, `ReceiveCountM`, `ForCastLine`, `LastCallLog`, `ConsignmentUsagePage`, `ReceivingAddCost`, `.GetKitLinesFromKitHeaderID1`, `DynamicReport`, `SalesOrderHeader`, `WorksOrdersRMEdit`, `GetTrfOpeningBalances_Result.cs`, `JobTransaction`, `ItemAdjustment.cs`, `StockMoveM`, `.LbtnJCSave_Click`, `POReconcileSummary`, `RolesMaster`, `SupplierAdjustment.cs`, `DocumentItemList.cs`, `Stores.cs`, `Notifications`, `GetItemDemmandsAll_Result`, `ItemTransferHeader`, `ItemsReorderLevel`, `.BindLines`, `GetOnePickingSlipFromDocHeaderID_Result`, `PickingSlipMaster`?**
  _High betweenness centrality (0.114) - this node is a cross-community bridge._
- **Why does `UserDetails` connect `UserDetails` to `NotificationsM`, `.ApiCallAsync`, `.Inspect`, `QuickMoveM`, `BOMDetailed`, `.SendToSage`, `StockCountLineM`, `ReceiveScanM`, `SageSend`, `ReceiveCountM`, `PickingSlipM`, `ConsignmentUsagePage`, `ReceivingM`, `StockMoveM`, `.Close`, `Login`, `Dashboard`, `FGDemands`, `ManufactureM`, `Receiving`, `OSPickingSlipsM`, `SageOAuth`, `OSPurchaseOrdersM`, `ConfirmDeliveryM`, `StockCountsM`, `.ValidateUserAsync`, `ItemLookupM`, `ApiUrlCall`, `SupportTickets`, `DashboardM`, `BinMask`, `BasePage`?**
  _High betweenness centrality (0.095) - this node is a cross-community bridge._
- **What connects `BOMLink`, `BoMLineN`, `BoMLine` to the rest of the system?**
  _107 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Nullable` be split into smaller, more focused modules?**
  _Cohesion score 0.021212121212121213 - nodes in this community are weakly interconnected._
- **Should `WorksOrdersManf` be split into smaller, more focused modules?**
  _Cohesion score 0.03273189914411288 - nodes in this community are weakly interconnected._
- **Should `.GetConnectionString` be split into smaller, more focused modules?**
  _Cohesion score 0.04019789734075448 - nodes in this community are weakly interconnected._