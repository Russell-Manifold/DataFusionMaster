using System;

namespace SBMS.Classes
{
    public class UserDetails
    {
        public string UserName { get; set; }
        public bool UseGenericLogin { get; set; }
        /// <summary>The person's own email. Same as LoginName except for generic-login users,
        /// where LoginName is the company's shared Sage account. Use this for audit/notes.</summary>
        public string UserEmail { get; set; }
        public string LoginName { get; set; }
        public string LoginPwd { get; set; }
        public string LoginEncrypted { get; set; }
        public long CoID { get; set; }
        public int RoleID { get; set; }
        public string RoleName { get; set; }
        public bool CanReceive { get; set; }
        public bool CanTransfer { get; set; }
        public bool CanViewPickSlips { get; set; }
        public bool CanTrackPickSlips { get; set; }
        public bool CanSalesForecast { get; set; }
        public bool CanViewJobCards { get; set; }
        public bool CanTrackJobCards { get; set; }
        public bool CanSeeFGDemands { get; set; }
        public bool NotifyGRN { get; set; }
        public bool NotifyTransfer { get; set; }
        public bool NotifySOComplete { get; set; }
        public bool NotifyPSMove { get; set; }
        public bool NotifyJCMove { get; set; }
        public bool NotifyProdMove { get; set; }
        public bool CanCreateBomKit { get; set; }
        public System.Guid UserGuiD { get; set; }
        public bool UseModule2 { get; set; }
        public bool UseModule3 { get; set; }
        public bool UATMode { get; set; }
        public bool SendMessages { get; set; }
        public bool CanEditLotNumbers { get; set; }
        public bool CompanyUseLotNumbers { get; set; }
        // Serial numbers ride on the lot plumbing: a serial item is lot tracked, with
        // one lot per unit. This flag only says the company has the module switched on.
        public bool CompanyUseSerialNumbers { get; set; }
        public bool CompanyUseLotAddDetails { get; set; }
        public bool CompanyAllowSystemLotNumbers { get; set; }
        public bool AllowScannerCount { get; set; }
        public bool AllowScannerReceive { get; set; }
        public bool AllowScannerPutAway { get; set; }
        public string BinSegments { get; set; }
        public string BinDelimiter { get; set; }
        public int CompanyDecPlaces { get; set; }

        public bool CanStockControl { get; set; }
        public bool CanViewWorksOrders { get; set; }
        public bool CanFillWorksOrders { get; set; }
        public bool CanViewRMD { get; set; }
        public bool isSuperUser { get; set; }
        public bool UseAutoManf { get; set; }
        public bool UsePickSlipTracking { get; set; }
        public bool MobileModule { get; set; }
        public bool AutoUpdateSageSOs { get; set; }
        public bool AutoGenTaxInvoice { get; set; }
        public bool AllowRecPriceEdit { get; set; }
        /// <summary>Part deliveries: the Sales Order stays open and is invoiced once, when complete.</summary>
        public bool InvoiceWhenSOComplete { get; set; }
        /// <summary>Slim manufacturing: stock lives in Sage only (WO/BOM/Items, Sage QOH, Sage costs, one SAGE store).</summary>
        public bool SageStockOnly { get; set; }
        public bool UseConsignment { get; set; }
        public string LoggedInSessionID { get; set; }
        public bool UsePacks { get; set; }
        /// <summary>Access ends at this moment: the paid-up date (CompanyMaster.UseEndDate) plus GraceDays.</summary>
        public DateTime ExpiryDate { get; set; }
        /// <summary>Days access carries on after UseEndDate while a payment is outstanding or not yet recorded.</summary>
        public const int GraceDays = 7;

        public bool ShowManfCosts { get; set; }

        public string SageWeightField { get; set; }

        // Set only for "Login with Sage Account" (Sage ID OAuth); null = Basic auth login.
        public SageOAuthToken SageToken { get; set; }
    }
} 
