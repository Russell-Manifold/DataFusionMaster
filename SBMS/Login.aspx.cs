using Newtonsoft.Json.Linq;
using SBMS.Classes;
using SBMS.Models;
using System;
using System.Web;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Web.Security;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace SBMS
{
    public partial class Login : System.Web.UI.Page
    {
        UserDetails userDets;
        public static byte[] key = { 1, 2, 3, 4, 5, 6, 7, 8, 9, 15, 11, 12, 77, 14, 15, 16, 17, 18, 91, 20, 21, 22, 23, 24 };
        public static byte[] iv = { 8, 7, 6, 5, 4, 3, 2, 1 };
        protected void Page_Load(object sender, EventArgs e)
        {
            lblErr.Text = "";
            if (!IsPostBack && Request.QueryString["expired"] == "1")
                lblErr.Text = "The subscription for this company has expired and you have been logged out. Please contact support to renew.";
            // Mobile device detection (server-side)
            //string userAgent = Request.UserAgent ?? "";
            //bool isMobile = userAgent.ToLower().Contains("iphone") ||
            //                userAgent.ToLower().Contains("android") ||
            //                userAgent.ToLower().Contains("ipad") ||
            //                userAgent.ToLower().Contains("mobile");

            //if (isMobile && !Request.Url.AbsolutePath.ToLower().Contains("loginm.aspx"))
            //{
            //    Response.Redirect("~/SBMSMobile/LoginM.aspx", true);
            //    return;
            //}
            //// for mobile testing
            //Response.Redirect("~/SBMSMobile/LoginM.aspx", true);

            if (!IsPostBack)
            {
                // Back from "Login with Sage Account" (SageCallback.aspx)
                string ssoError = Session["SageOAuthError"] as string;
                if (ssoError != null)
                {
                    Session.Remove("SageOAuthError");
                    lblErr.Text = HttpUtility.HtmlEncode(ssoError);   // came from Sage's redirect query string
                    return;
                }
                var ssoToken = Session["SageOAuth"] as SageOAuthToken;
                if (Request.QueryString["sso"] == "1" && ssoToken != null)
                {
                    string typedEmail = Session["SageOAuthLoginEmail"] as string;
                    Session.Remove("SageOAuthLoginEmail");
                    if (!string.Equals(typedEmail, ssoToken.Email, StringComparison.OrdinalIgnoreCase))
                    {
                        Session.Remove("SageOAuth");
                        txtUsername.Text = typedEmail;
                        lblErr.Text = "You signed in to Sage as " + ssoToken.Email + ", not " + typedEmail + ". Please sign in to Sage with the same email.";
                        return;
                    }
                    txtUsername.Text = ssoToken.Email;
                    lbtnlogin_Click(sender, e);
                    return;
                }

                chkRememberMe.Checked = false;

                var loginCookie = Request.Cookies["Login"];
                if (loginCookie != null)
                {
                    // Pre-fill username
                    txtUsername.Text = loginCookie["Username"];

                    // Pre-fill password from cookie
                    string encPwd = loginCookie["Password"];
                    if (!string.IsNullOrEmpty(encPwd))
                    {
                        txtPwd.Attributes["value"] = Encoding.UTF8.GetString(Convert.FromBase64String(encPwd));
                    }

                    // Silent login if LastLoginDate is today
                    if (DateTime.TryParse(loginCookie["LastLoginDate"], out DateTime lastLogin))
                    {
                        chkRememberMe.Checked = true;
                        if (lastLogin.Date == DateTime.Now.Date)
                        {
                            string username = loginCookie["Username"];
                            if (!string.IsNullOrEmpty(username))
                            {
                                FormsAuthentication.SetAuthCookie(username, true);
                                lbtnlogin_Click(sender, e);
                            }
                        }
                    }
                }
            }
        }

        protected async void lbtnlogin_Click(object sender, EventArgs e)
        {
            string username = txtUsername.Text.Trim();
            string password = txtPwd.Text;

            if (password == "")
            {
                try
                {
                    password = Encoding.UTF8.GetString(Convert.FromBase64String(Request.Cookies["Login"]["Password"]));
                }
                catch { }
                ;
            }

            // Per-user Sage login method (Configuration -> Users -> Sage Login).
            // OAuth users go to Sage ID first and come back via SageCallback.aspx -> Login.aspx?sso=1.
            if (UsesSageOAuth(username))
            {
                var ssoToken = Session["SageOAuth"] as SageOAuthToken;
                if (ssoToken == null || !string.Equals(ssoToken.Email, username, StringComparison.OrdinalIgnoreCase))
                {
                    if (!SageOAuth.IsConfigured)
                    {
                        lblErr.Text = "This user is set to log in with a Sage Account (OAuth 2.0), but Sage OAuth is not configured on this site.";
                        return;
                    }
                    string state = SageOAuth.NewState();
                    Session["SageOAuthState"] = state;
                    Session["SageOAuthLoginEmail"] = username;
                    Response.Redirect(SageOAuth.AuthorizeUrl(state, SageOAuth.CallbackUrl(Request)), false);
                    return;
                }
                password = "";   // never used for OAuth; don't carry a stale cookie password
            }

            if (UserLogin(username, password))
            {
                // Remember Me: save username, password, last login date
                if (chkRememberMe.Checked)
                {
                    Response.Cookies["Login"]["Username"] = username;
                    Response.Cookies["Login"]["Password"] = Convert.ToBase64String(Encoding.UTF8.GetBytes(password));
                    Response.Cookies["Login"]["LastLoginDate"] = DateTime.Now.ToString("yyyy-MM-dd");
                    Response.Cookies["Login"].Expires = DateTime.Now.AddDays(30);
                }
                else
                {
                    Response.Cookies["Login"].Expires = DateTime.Now.AddDays(-1);
                }

                // Set FormsAuthentication cookie
                FormsAuthentication.SetAuthCookie(username, true);

                // Retrieve user details
                userDets = Session["UserDetails"] as UserDetails;

                #region uservalidation
                string jsonString = "{ \"Username\": \"" + username + "\", \"Password\": \"" + password + "\" }";
                ApiUrlCall Api = new ApiUrlCall();
                // Generic-login users were verified locally in setUserDetails; nothing to ask Sage.
                string RetStr = userDets.UseGenericLogin ? "OK" : await Api.ValidateUserAsync("Company", jsonString, userDets);

                bool isValid = true;
                lnkSage.Visible = false;
                lblErrDetail.Visible = false;
                if (RetStr != "OK")
                {
                    lblErr.Text = "Sage User Authorisation error. Unable to validate user with Sage: " + RetStr;
                    lnkSage.Visible = true;

                    // Exact cause - HTTP status, response body and the full inner-exception chain.
                    if (!string.IsNullOrEmpty(Api.LastValidationDetail))
                    {
                        lblErrDetail.Text = "<b>Diagnostic detail</b><br />" + Api.LastValidationDetail;
                        lblErrDetail.Visible = true;
                    }
                    // A plain wrong username/password is the user's problem, not ours - keep it out of the
                    // log. Every other refusal (OAuth-only account, API key, network) is still written.
                    if ((RetStr ?? "").IndexOf("Credentials incorrect", StringComparison.OrdinalIgnoreCase) < 0)
                        new ApiUrlCall().LogErrorToFile("Login validation failed. " + RetStr + " | " + Api.LastValidationDetail);
                    return;
                }

                #endregion

                if (isValid)
                {
                    // Check for first use
                    using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
                    {
                        var LastCall = _db.LastCallLogs.FirstOrDefault(x => x.CompanyID == userDets.CoID);
                        if (LastCall == null || !_db.RolesMasters.Any(x => x.CompanyID == userDets.CoID))
                        {
                            PnlNewP.Style.Add("display", "inline-block");
                            PnlNewUser.Style.Add("display", "none");
                            Panel1.Style.Add("display", "none");
                            return;
                        }

                        // Handle returnUrl
                        string returnUrl = Request.QueryString["returnUrl"];
                        if (IsLocalReturnUrl(returnUrl))
                            Response.Redirect(returnUrl, false);
                        else
                        {
                            string dashboard = IsMobileDevice()
                                ? "~/SBMSMobile/DashboardM.aspx?user="
                                : "~/Dashboard.aspx?user=";
                            Response.Redirect(dashboard + userDets.UserGuiD, false);
                        }
                    }
                }
                else
                {
                    lblErr.Text = "Invalid Sage Login Credentials, Unable to continue";
                    return;
                }
            }
            else
            {
                // setUserDetails may already have said why (generic login: wrong password / no company creds).
                if (string.IsNullOrEmpty(lblErr.Text)) lblErr.Text = "Email address not validated, Unable to continue";
                return;
            }
        }

        public bool UserLogin(string username, string pwd)
        {
            
            using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
            {
                // Get all active user records for this email
                var userList = _db.UsersMasters.Where(x => x.Useremail == username && x.Active == true).ToList();
                if (userList.Count > 1)
                {
                    // Multiple companies found for this user, show company selection modal
                    // Populate DDCompanyList with CompanyID and companyName from CompanyMaster
                    var companyIds = userList.Select(u => u.CompanyID).ToList();
                    // An expired company is listed but marked; picking it is refused in LinkCoGo so the
                    // user can still get into the companies that are current.
                    var companies = _db.CompanyMasters.Where(c => c.SBCACoID.HasValue && companyIds.Contains(c.SBCACoID.Value))
                                       .Select(c => new { c.SBCACoID, c.CompanyName, c.UseEndDate }).ToList()
                                       .Select(c => new { c.SBCACoID, CompanyName = c.UseEndDate != null && c.UseEndDate.Value.AddDays(UserDetails.GraceDays) < DateTime.Now ?c.CompanyName + " (expired)" : c.CompanyName })
                                       .ToList();
                    DDCompanyList.DataSource = companies;
                    DDCompanyList.DataTextField = "CompanyName";
                    DDCompanyList.DataValueField = "SBCACoID";
                    DDCompanyList.DataBind();
                    // The password box is empty on the next postback (TextMode=Password never echoes),
                    // so keep what was typed for the company pick. Read once in LinkCoGo.
                    Session["PendingLoginPwd"] = pwd;
                    // Show the modal popup
                    ModalSelectCompany.Show();
                    return false;
                }
                else
                {
                    if (CheckUserLogginedIn(username, pwd))
                    {
                        if (userList.Count > 0)
                        {
                            return setUserDetails(username, pwd, userList.First().CompanyID);
                        }
                        else
                        {
                            AlertHelper.ShowSweetAlert(this, "User not linked to a company, please contact system administrator", "error", "Login Error");
                            return false;
                        }
                    }
                    else
                    {
                        return false;
                    }
                }
            }
        }

        private static bool UsesSageOAuth(string username)
        {
            using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
            {
                return _db.UsersMasters.Any(x => x.Useremail == username && x.Active == true && x.UseSageOAuth);
            }
        }

        protected bool CheckUserLogginedIn(string username, string pwd)
        {
            using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
            {
                var user = _db.UsersMasters.Where(x => x.Useremail == username && x.Active == true).FirstOrDefault();
                if (user != null)
                {
                    var loginCookie = Request.Cookies["Login"];
                    if (loginCookie != null)
                    {
                        if (DateTime.TryParse(loginCookie["LastLoginDate"], out DateTime lastLogin))
                        {
                            if (lastLogin.Date != DateTime.Now.Date)
                            {
                                if (user.IsLoggedIn)
                                {
                                    if (user.LoggedInSessionID != null)
                                    {
                                        if (Session.SessionID != user.LoggedInSessionID)
                                        {
                                            Button25_ModalPopupExtender.Show();
                                            return false;
                                        }
                                    }
                                }
                                else { }
                            }
                        }
                    }
                    else
                    {
                        if (user.IsLoggedIn)
                        {
                            if (user.LoggedInSessionID != null)
                            {
                                if (Session.SessionID != user.LoggedInSessionID)
                                {
                                    Button25_ModalPopupExtender.Show();
                                    return false;
                                }
                            }
                        }
                        else { }
                    }
                }
                return true;
            }
        }

        protected bool setUserDetails(string username, string pwd, long CompanyID)
        {
            using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
            {

                var user = _db.UsersMasters.Where(x => x.Useremail == username && x.Active == true && x.CompanyID == CompanyID).FirstOrDefault();

                // Generic login (Configuration -> Users): the typed password is this user's OWN
                // Data Fusion password, checked here and never sent to Sage. Every Sage call is
                // then made with the company's one generic Sage account (Configuration -> Company).
                if (user.UseGenericLogin)
                {
                    if (!LocalPassword.Verify(pwd, user.userpwd, (Guid)user.UserGUID))
                    {
                        lblErr.Text = "Invalid password.";
                        return false;
                    }
                    var gen = _db.CompanyMasters.Where(x => x.SBCACoID == CompanyID)
                                .Select(x => new { x.CoGenericLoginEmail, x.CoGenericLoginPwd }).FirstOrDefault();
                    if (gen == null || string.IsNullOrEmpty(gen.CoGenericLoginEmail) || string.IsNullOrEmpty(gen.CoGenericLoginPwd))
                    {
                        lblErr.Text = "Your company has not set up its generic Sage login yet - ask your administrator.";
                        return false;
                    }
                    if (!LocalPassword.IsHashed(user.userpwd))
                    {
                        // Legacy plain-text password matched - store it hashed from now on.
                        user.userpwd = LocalPassword.Hash(pwd, (Guid)user.UserGUID);
                    }
                    username = gen.CoGenericLoginEmail;
                    try
                    {
                        pwd = new cTripleDES(key, iv).Decrypt(gen.CoGenericLoginPwd);
                    }
                    catch
                    {
                        // Not TripleDES (saved by the old plain-text screen) - refuse rather than send it to Sage.
                        lblErr.Text = "The company's generic Sage password needs to be re-saved (Configuration -> Company).";
                        return false;
                    }
                }

                UserDetails userDetails = new UserDetails
                {
                    UserName = user.FirstName,
                    LoginName = username,
                    LoginPwd = pwd,
                    UseGenericLogin = user.UseGenericLogin,
                    UserEmail = user.Useremail,
                    CoID = user.CompanyID,
                    UserGuiD = (Guid)user.UserGUID,
                    RoleID = (int)user.RoleId,
                    isSuperUser = (bool)user.IsSuperUser,

                };

                // "Login with Sage Account": carry the Sage ID token onto this login.
                var ssoToken = Session["SageOAuth"] as SageOAuthToken;
                if (user.UseSageOAuth && ssoToken != null && string.Equals(ssoToken.Email, username, StringComparison.OrdinalIgnoreCase))
                    userDetails.SageToken = ssoToken;

                bool roleLoaded = false;
                if ((int)user.RoleId > 0)
                {
                    // get role details
                    var Role = _db.RolesMasters.Where(x => x.CompanyID == userDetails.CoID && x.RoleID == userDetails.RoleID).FirstOrDefault();
                    if (Role != null)
                    {
                        roleLoaded = true;
                        userDetails.CanReceive = Role.CanReceive;
                        userDetails.CanTransfer = Role.CanReceive;
                        userDetails.CanViewPickSlips = Role.CanViewPickSlips;
                        userDetails.CanTrackPickSlips = Role.CanTrackPickSlips;
                        userDetails.CanSalesForecast = Role.CanSalesForecast;
                        userDetails.CanViewJobCards = Role.CanViewJobCards;
                        userDetails.CanTrackJobCards = Role.CanTrackJobCards;
                        userDetails.CanSeeFGDemands = Role.CanSeeFGDemands;
                        userDetails.CanCreateBomKit = Role.CanCreateBomKit;
                        userDetails.CanStockControl = Role.CanStockControl;
                        userDetails.CanViewWorksOrders = Role.CanViewWorksOrders;
                        userDetails.CanFillWorksOrders = Role.CanFillWorksOrders;
                        userDetails.CanViewRMD = Role.CanViewRMD;
                        userDetails.CanEditLotNumbers = Role.UseEditLotNumbers;
                    }
                }
                if (!roleLoaded && user.IsSuperUser == true)
                {
                    // Super user whose role row is missing (first-use setup did not complete):
                    // full access, otherwise the dashboard shows only the always-on tiles.
                    userDetails.CanReceive = userDetails.CanTransfer = userDetails.CanViewPickSlips = userDetails.CanTrackPickSlips = true;
                    userDetails.CanSalesForecast = userDetails.CanViewJobCards = userDetails.CanTrackJobCards = userDetails.CanSeeFGDemands = true;
                    userDetails.CanCreateBomKit = userDetails.CanStockControl = userDetails.CanViewWorksOrders = userDetails.CanFillWorksOrders = true;
                    userDetails.CanViewRMD = userDetails.CanEditLotNumbers = true;
                }


                var GenLogIn = _db.CompanyMasters
                        .Where(x => x.SBCACoID == userDetails.CoID)
                        .Select(x => new
                        {
                            x.CoGenericLoginEmail,
                            x.CoGenericLoginPwd,
                            x.UseModule2,
                            x.UseModule3,
                            x.UATMode,
                            x.SendMessages,
                            x.UseLotTracking,
                            x.UseLotAddDetails,
                            x.UseSerialNumbers,
                            x.AllowSystemLotNumbers,
                            x.AllowScannerCount,
                            x.AllowScannerReceive,
                            x.AllowScannerPutAway,
                            x.BinSegments,
                            x.BinDelimiter,
                            x.ItemQtyDecPlaces,
                            x.UseAutoManf,
                            x.UsePickSlipTracking,
                            x.MobileModule,
                            x.AutoUpdateSageSOs,
                            x.AutoGenTaxInvoice,
                            x.AllowRecPriceEdit,
                            x.InvoiceWhenSOComplete,
                            x.UsePacks,
                            x.UseEndDate,
                            x.ShowManfCosts,
                            x.SageWeightField,
                            x.SageStockOnly,
                            x.UseConsignment
                        })
                        .FirstOrDefault();

                if (GenLogIn != null)
                {
                    userDetails.UseModule2 = GenLogIn.UseModule2;
                    userDetails.UseModule3 = GenLogIn.UseModule3;
                    userDetails.UATMode = (bool)GenLogIn.UATMode;
                    userDetails.SendMessages = (bool)GenLogIn.SendMessages;
                    userDetails.UsePickSlipTracking = (bool)GenLogIn.UsePickSlipTracking;
                    userDetails.MobileModule = GenLogIn.MobileModule;
                    userDetails.AutoUpdateSageSOs = (bool)GenLogIn.AutoUpdateSageSOs;
                    userDetails.AutoGenTaxInvoice = (bool)GenLogIn.AutoGenTaxInvoice;
                    userDetails.AllowRecPriceEdit = GenLogIn.AllowRecPriceEdit;
                    userDetails.InvoiceWhenSOComplete = GenLogIn.InvoiceWhenSOComplete;
                    userDetails.UseAutoManf = GenLogIn.UseAutoManf;
                    userDetails.UsePacks = GenLogIn.UsePacks;
                    userDetails.ExpiryDate = GenLogIn.UseEndDate != null ? ((DateTime)GenLogIn.UseEndDate).AddDays(UserDetails.GraceDays) : DateTime.MaxValue;
                    userDetails.ShowManfCosts = GenLogIn.ShowManfCosts;
                    userDetails.SageWeightField = GenLogIn.SageWeightField ?? "";
                    if (GenLogIn.UseLotTracking == true)
                    {
                        userDetails.CompanyUseLotNumbers = true;
                    }
                    else
                    {
                        userDetails.CompanyUseLotNumbers = false;
                    }

                    // Serials need the lot machinery, so the module is only live when lot
                    // tracking is on - the company screen enforces the same pairing.
                    userDetails.CompanyUseSerialNumbers = GenLogIn.UseSerialNumbers && userDetails.CompanyUseLotNumbers;
                    userDetails.CompanyUseLotAddDetails = GenLogIn.UseLotAddDetails;
                    userDetails.CompanyAllowSystemLotNumbers = GenLogIn.AllowSystemLotNumbers == true;
                    userDetails.AllowScannerCount = GenLogIn.AllowScannerCount == true;
                    userDetails.AllowScannerReceive = GenLogIn.AllowScannerReceive == true;
                    userDetails.AllowScannerPutAway = GenLogIn.AllowScannerPutAway == true;
                    userDetails.BinSegments = GenLogIn.BinSegments ?? "";
                    userDetails.BinDelimiter = string.IsNullOrEmpty(GenLogIn.BinDelimiter) ? "-" : GenLogIn.BinDelimiter;
                    userDetails.CompanyDecPlaces = GenLogIn.ItemQtyDecPlaces;

                    // Slim manufacturing: no roles or restrictions - every user gets everything.
                    // Set here, after the company row, because roles are read before it.
                    userDetails.SageStockOnly = GenLogIn.SageStockOnly;
                    userDetails.UseConsignment = GenLogIn.UseConsignment && !GenLogIn.SageStockOnly;   // slim never runs consignment
                    if (userDetails.SageStockOnly)
                    {
                        userDetails.CanReceive = userDetails.CanTransfer = userDetails.CanViewPickSlips = userDetails.CanTrackPickSlips = true;
                        userDetails.CanSalesForecast = userDetails.CanViewJobCards = userDetails.CanTrackJobCards = userDetails.CanSeeFGDemands = true;
                        userDetails.CanCreateBomKit = userDetails.CanStockControl = userDetails.CanViewWorksOrders = userDetails.CanFillWorksOrders = true;
                        userDetails.CanViewRMD = userDetails.CanEditLotNumbers = true;
                        // Slim forces its pairing whatever the company row says (e.g. the flag was
                        // set by script): Module 3 + Auto Manufacture + Mobile on, Module 2 and lots off.
                        userDetails.UseModule2 = false;
                        userDetails.UseModule3 = userDetails.UseAutoManf = userDetails.MobileModule = true;
                        userDetails.CompanyUseLotNumbers = userDetails.CompanyUseSerialNumbers = false;
                        userDetails.UsePacks = userDetails.UsePickSlipTracking = false;
                        userDetails.AllowScannerCount = userDetails.AllowScannerReceive = userDetails.AllowScannerPutAway = false;
                        // ...and writes the same back, so pages that read the company row agree. A no-op
                        // once in step. Never allowed to break login.
                        try
                        {
                            _db.Database.ExecuteSqlCommand(
                                "UPDATE dbo.CompanyMaster SET UseModule2 = 0, UseModule3 = 1, UseAutoManf = 1, MobileModule = 1, UseLotTracking = 0, UseSerialNumbers = 0, UseBarcodes = 0, " +
                                "UsePacks = 0, AllowScannerCount = 0, AllowScannerReceive = 0, AllowScannerPutAway = 0, UsePickSlipTracking = 0, LPNPickMode = 'off', UseConsignment = 0 " +
                                "WHERE SBCACoID = @p0 AND SageStockOnly = 1 AND (UseModule2 = 1 OR UseModule3 = 0 OR UseAutoManf = 0 OR MobileModule = 0 OR UseLotTracking = 1 OR UseSerialNumbers = 1 OR UseBarcodes = 1 " +
                                "OR UsePacks = 1 OR AllowScannerCount = 1 OR AllowScannerReceive = 1 OR AllowScannerPutAway = 1 OR UsePickSlipTracking = 1 OR LPNPickMode <> 'off' OR UseConsignment = 1)",
                                userDetails.CoID);
                            // Items keep their own lot/serial flags (switching slim off restores them);
                            // slim simply ignores them.
                        }
                        catch (Exception ex)
                        {
                            new ApiUrlCall().LogErrorToFile($"CoID:{userDetails.CoID} slim login - settings sync failed: {ex.Message}");
                        }
                    }

                }

                userDetails.LoggedInSessionID = Session.SessionID;
                user.IsLoggedIn = true;
                user.LastActivity = DateTime.Now;
                user.LoggedInSessionID = Session.SessionID;

                try
                {
                    _db.SaveChanges();
                }
                catch { }

                // ── Housekeeping: PDFs\ was growing without limit ────────────────────
                // Every PDF is deleted and rewritten on each Print click and the viewer is
                // redirected to it in the same request - nothing ever reads one back later,
                // so they are disposable. Each login clears files older than an hour in THIS
                // user's own PDFs\<UserGuiD> folder. A user who never returns leaves nothing
                // behind, because nothing is written until they print. The hour is the safety:
                // a file someone printed seconds ago is never touched. Folders are left;
                // they cost nothing and are recreated on demand. Never allowed to break login.
                try
                {
                    string pdfRoot = Server.MapPath("~/PDFs/" + userDetails.UserGuiD.ToString());
                    if (System.IO.Directory.Exists(pdfRoot))
                    {
                        DateTime cutoff = DateTime.Now.AddHours(-1);
                        foreach (string f in System.IO.Directory.EnumerateFiles(pdfRoot, "*.*", System.IO.SearchOption.AllDirectories))
                        {
                            try
                            {
                                if (System.IO.File.GetLastWriteTime(f) < cutoff) System.IO.File.Delete(f);
                            }
                            catch { }   // in use or locked - leave it for the next login
                        }
                    }
                }
                catch { }

                // Expired is expired: no log in. Checked here so every login path (single company,
                // company picker, Sage SSO) is covered before anything lands in Session.
                if (userDetails.ExpiryDate <= DateTime.Now)
                {
                    lblErr.Text = "The subscription for this company has expired. Please contact support to renew.";
                    return false;
                }

                Session["UserDetails"] = userDetails;
                Session["UserID"] = userDetails.UserGuiD;
                Session["RoleID"] = userDetails.RoleID;
                Session["CoID"] = userDetails.CoID;
                return true;
            }
        }

        protected void btnLogUserOut_Click(object sender, EventArgs e)
        {
            string RsTr = LogUserOut(txtUsername.Text);
            if (RsTr == "OK")
            {
                lblErr.Text = "Successfully Logged Out";
            }
            else
            {
                lblErr.Text = RsTr;
            }
        }

        public string LogUserOut(string username)
        {
            string retStr = "OK";
            using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
            {
                try
                {
                    var user = _db.UsersMasters.Where(x => x.Useremail == username).FirstOrDefault();
                    if (user != null)
                    {
                        user.LoggedInSessionID = null;
                        user.IsLoggedIn = false;
                        try
                        {
                            _db.SaveChanges();
                        }
                        catch (Exception ex)
                        {
                            retStr = ex.Message;
                        }
                    }
                }
                catch { }
            }
            return retStr;
        }

        protected void lbtnCancel_Click(object sender, EventArgs e)
        {
            Panel1.Style.Add("display", "inline-block");
            PnlNewP.Style.Add("display", "none");
            PnlNewUser.Style.Add("display", "none");
        }

        protected void btnSaveYes_Click(object sender, EventArgs e)
        {
            userDets = Session["UserDetails"] as UserDetails;
            long superuserid;
            btnSaveYes.Style.Add("display", "none");
            using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
            {
                int roles = _db.RolesMasters.Where(x => x.CompanyID == userDets.CoID).Count();
                if (roles < 1)
                {
                    // add default roles
                    RolesMaster rlm = new RolesMaster();
                    rlm.RoleName = "Super User";
                    rlm.CompanyID = userDets.CoID;
                    rlm.CanReceive = true;
                    rlm.CanTransfer = true;
                    rlm.CanViewPickSlips = true;
                    rlm.CanTrackPickSlips = true;
                    rlm.CanSalesForecast = true;
                    rlm.CanViewJobCards = true;
                    rlm.CanTrackJobCards = true;
                    rlm.CanSeeFGDemands = true;
                    rlm.NotifyGRN = false;
                    rlm.NotifyTransfer = true;
                    rlm.NotifySOComplete = true;
                    rlm.CanCreateBomKit = true;
                    rlm.CanInvoice = true;
                    rlm.CanStockControl = true;
                    rlm.CanViewWorksOrders = true;
                    rlm.CanFillWorksOrders = true;
                    rlm.CanViewRMD = true;
                    rlm.IsJobCards = false;
                    rlm.IsPicker = false;
                    rlm.IsProduction = false;
                    _db.RolesMasters.Add(rlm);
                    try
                    {
                        _db.SaveChanges();
                    }
                    catch (Exception ex)
                    {
                        lblErr.Text = "Error creating the default roles, setup not completed: " + ex.Message;
                        PnlNewP.Style.Add("display", "none");
                        return;
                    }
                    superuserid = rlm.RoleID;
                    var usr = _db.UsersMasters.Where(x => x.UserGUID == userDets.UserGuiD).FirstOrDefault();
                    usr.RoleId = (int?)superuserid;
                    try
                    {
                        _db.SaveChanges();
                    }
                    catch (Exception ex)
                    {
                        lblErr.Text = "Error assigning the Super User role, setup not completed: " + ex.Message;
                        PnlNewP.Style.Add("display", "none");
                        return;
                    }


                    rlm = new RolesMaster();
                    rlm.RoleName = "Receiving";
                    rlm.CompanyID = userDets.CoID;
                    rlm.CanReceive = true;
                    rlm.CanViewPickSlips = true;
                    rlm.IsJobCards = false;
                    rlm.IsPicker = false;
                    rlm.IsProduction = false;
                    _db.RolesMasters.Add(rlm);

                    rlm = new RolesMaster();
                    rlm.RoleName = "Stock Controller";
                    rlm.CompanyID = userDets.CoID;
                    rlm.CanTransfer = true;
                    rlm.CanViewPickSlips = true;
                    rlm.CanTrackPickSlips = true;
                    rlm.NotifyPSMove = true;
                    rlm.IsJobCards = false;
                    rlm.IsPicker = false;
                    rlm.IsProduction = false;
                    _db.RolesMasters.Add(rlm);

                    try
                    {
                        _db.SaveChanges();
                    }
                    catch (Exception ex)
                    {
                        new ApiUrlCall().LogErrorToFile($"CoID:{userDets.CoID} first-use setup - default stores (RM) save failed: {ex.Message}");
                    }
                }

                int StorCount = _db.Stores.Where(x => x.CompanyID == userDets.CoID).Count();
                if (StorCount < 1 && userDets.SageStockOnly)
                {
                    // Slim manufacturing: one store only - stock lives in Sage.
                    try
                    {
                        SageStore.Ensure(_db, userDets.CoID);
                    }
                    catch (Exception ex)
                    {
                        new ApiUrlCall().LogErrorToFile($"CoID:{userDets.CoID} first-use setup - SAGE store save failed: {ex.Message}");
                    }
                }
                if (StorCount < 1 && !userDets.SageStockOnly)
                {
                    // add default stores
                    Store stor = new Store();
                    stor.CompanyID = userDets.CoID;
                    stor.StoreCode = "RM";
                    stor.StoreDescript = "Raw Materials";
                    stor.StoreActive = true;
                    stor.AllowReceiving = true;
                    stor.AllowPicking = false;
                    stor.StorePerm = true;
                    _db.Stores.Add(stor);

                    try
                    {
                        _db.SaveChanges();
                    }
                    catch (Exception ex)
                    {
                        new ApiUrlCall().LogErrorToFile($"CoID:{userDets.CoID} first-use setup - default stores save failed: {ex.Message}");
                    }

                    stor = new Store();
                    stor.CompanyID = userDets.CoID;
                    stor.StoreCode = "WIP";
                    stor.StoreDescript = "Work In Progress";
                    stor.StoreActive = true;
                    stor.AllowReceiving = false;
                    stor.AllowPicking = false;
                    stor.StorePerm = true;
                    _db.Stores.Add(stor);

                    stor = new Store();
                    stor.CompanyID = userDets.CoID;
                    stor.StoreCode = "FG";
                    stor.StoreDescript = "Finished Goods";
                    stor.StoreActive = true;
                    stor.AllowReceiving = false;
                    stor.AllowPicking = true;
                    stor.StorePerm = true;
                    _db.Stores.Add(stor);

                    stor = new Store();
                    stor.CompanyID = userDets.CoID;
                    stor.StoreCode = "SCR";
                    stor.StoreDescript = "Scrap";
                    stor.StoreActive = true;
                    stor.AllowReceiving = false;
                    stor.AllowPicking = false;
                    stor.StorePerm = true;
                    _db.Stores.Add(stor);

                    stor = new Store();
                    stor.CompanyID = userDets.CoID;
                    stor.StoreCode = "CoR";
                    stor.StoreDescript = "Company Receiving";
                    stor.StoreActive = true;
                    stor.AllowReceiving = false;
                    stor.AllowPicking = false;
                    stor.StorePerm = true;
                    _db.Stores.Add(stor);

                    stor = new Store();
                    stor.CompanyID = userDets.CoID;
                    stor.StoreCode = "CoD";
                    stor.StoreDescript = "Company Dispatch";
                    stor.StoreActive = true;
                    stor.AllowReceiving = false;
                    stor.AllowPicking = false;
                    stor.StorePerm = true;
                    _db.Stores.Add(stor);

                    try
                    {
                        _db.SaveChanges();
                    }
                    catch (Exception ex)
                    {
                        new ApiUrlCall().LogErrorToFile($"CoID:{userDets.CoID} first-use setup - picking slip processes save failed: {ex.Message}");
                    }
                }

                int PSCount = _db.PickSlipProcesses.Where(x => x.CompanyID == userDets.CoID).Count();
                if (PSCount < 1)
                {
                    // add default picking prcesses
                    PickSlipProcess psp = new PickSlipProcess();
                    psp.CompanyID = userDets.CoID;
                    psp.PSName = "Captured";
                    psp.PSActive = true;
                    psp.Seq = 0;
                    _db.PickSlipProcesses.Add(psp);

                    psp = new PickSlipProcess();
                    psp.CompanyID = userDets.CoID;
                    psp.PSName = "Issued";
                    psp.PSActive = true;
                    psp.Seq = 1;
                    _db.PickSlipProcesses.Add(psp);

                    psp = new PickSlipProcess();
                    psp.CompanyID = userDets.CoID;
                    psp.PSName = "Picked";
                    psp.PSActive = true;
                    psp.Seq = 2;
                    _db.PickSlipProcesses.Add(psp);

                    psp = new PickSlipProcess();
                    psp.CompanyID = userDets.CoID;
                    psp.PSName = "Packed";
                    psp.PSActive = true;
                    psp.Seq = 3;
                    _db.PickSlipProcesses.Add(psp);

                    psp = new PickSlipProcess();
                    psp.CompanyID = userDets.CoID;
                    psp.PSName = "Checked";
                    psp.PSActive = true;
                    psp.Seq = 4;
                    _db.PickSlipProcesses.Add(psp);

                    psp = new PickSlipProcess();
                    psp.CompanyID = userDets.CoID;
                    psp.PSName = "Dispatch";
                    psp.PSActive = true;
                    psp.Seq = 5;
                    _db.PickSlipProcesses.Add(psp);

                    try
                    {
                        _db.SaveChanges();
                    }
                    catch (Exception ex)
                    {
                        new ApiUrlCall().LogErrorToFile($"CoID:{userDets.CoID} first-use setup - workstations / item load save failed: {ex.Message}");
                    }
                }

                int wsCount = _db.WorkStations.Where(x => x.CompanyID == userDets.CoID).Count();
                if (wsCount < 1)
                {
                    WorkStation wst = new WorkStation
                    {
                        CompanyID = userDets.CoID,
                        WSName = "Captured",
                        WSActive = true,
                        Seq = 1,
                        IsWIP = false
                    };
                    _db.WorkStations.Add(wst);

                    //LastCallLog lcm = new LastCallLog();
                    //lcm.CompanyID = userDets.CoID;
                    //_db.LastCallLogs.Add(lcm);

                    //try
                    //{
                    //    _db.SaveChanges();
                    //}
                    //catch (Exception ex)
                    //{
                    //    string str = ex.Message;
                    //}
                }

                // The Sage pulls (items, GL accounts, orders, tax types, item/store links) ran inside this
                // click. Sage allows 100 calls a minute, so a big company sat on a spinner for many
                // minutes and Cloudflare could time the request out. They now run in the background
                // (app-driven, no server settings) and the user is told to log back in later.
                // If the app restarts mid-load, the dashboard's 60-second item sync still pulls the items.

                // Create the company's sync record now. Login treats "no LastCallLog" as first use, and
                // the background load only creates it after the item pull - so logging in meanwhile
                // offered this setup again. Dates stay empty so the first pulls run exactly as before.
                if (!_db.LastCallLogs.Any(x => x.CompanyID == userDets.CoID))
                {
                    _db.LastCallLogs.Add(new LastCallLog { CompanyID = userDets.CoID });
                    try
                    {
                        _db.SaveChanges();
                    }
                    catch (Exception ex)
                    {
                        new ApiUrlCall().LogErrorToFile($"CoID:{userDets.CoID} first-use setup - sync record save failed: {ex.Message}");
                    }
                }

                UserDetails dets = userDets;
                System.Web.Hosting.HostingEnvironment.QueueBackgroundWorkItem(ct => FirstUseSageLoad(dets));

                // get RM store ID
                //int rmstore = _db.Stores.Where(x => x.AllowReceiving == true && x.CompanyID == userDets.CoID).Select(x => x.StoreID).FirstOrDefault();
                //// update opening balancs and add transaction records
                //int recnum = GetLotNum(userDets.CoID);
                //foreach (var item in itemslist)
                //{
                //    ItemTransaction ItemTrans = new ItemTransaction();
                //    ItemTrans.CompanyID = userDets.CoID;
                //    ItemTrans.DocumentID = 0;
                //    ItemTrans.TransactionType = "OPN";
                //    ItemTrans.ItemID = Convert.ToInt64(item.ID);
                //    ItemTrans.ItemCode = item.Code;
                //    ItemTrans.ItemDescription = item.Description;
                //    ItemTrans.Unit = item.Unit;
                //    ItemTrans.FromID = 0;
                //    ItemTrans.ToID = rmstore;
                //    ItemTrans.Qty = item.QuantityOnHand;
                //    ItemTrans.DocumentType = 1;
                //    ItemTrans.BalOnHandToStore = ItemTrans.Qty;
                //    ItemTrans.BalOnHandFromStore = 0;
                //    ItemTrans.TransactionDate = DateTime.Now;
                //    ItemTrans.ByRoleID = userDets.RoleID; // roleid
                //    ItemTrans.PriceExclusive = item.AverageCost;
                //    ItemTrans.AdditionalCosts = 0;
                //    ItemTrans.TotalUnitPriceExclInclAdd = item.AverageCost;
                //    ItemTrans.TotalLineValExcl = ItemTrans.PriceExclusive * ItemTrans.Qty;
                //    ItemTrans.TransactionReference = "Opening Balance";
                //    // create Lot Number
                //    if (item.IsLotTracked == true)
                //    {
                //        ItemTrans.LotNumber = DateTime.Today.ToString("ddMMyyyy") + "RM" + recnum.ToString();
                //         // save new Lot Number to db
                //        LotTrackingMaster LtNew = new LotTrackingMaster();
                //        LtNew.LotNumber = ItemTrans.LotNumber;
                //        LtNew.CreatedDate = DateTime.Now;
                //        LtNew.CompanyID = userDets.CoID;
                //        LtNew.ItemCode = ItemTrans.ItemCode;
                //        LtNew.ItemId = ItemTrans.ItemID;
                //        LtNew.LotActive = true;
                //        LtNew.LotQuantity = item.QuantityOnHand;
                //        LtNew.LotTotUnitPrice = (decimal)ItemTrans.TotalUnitPriceExclInclAdd;
                //        _db.LotTrackingMasters.Add(LtNew);
                //        recnum++;
                //    }
                //    _db.ItemTransactions.Add(ItemTrans);
                //        /////////////////////////////////////////////////////////
                //    }
                //try
                //{
                //    _db.SaveChanges();
                //}
                //catch (Exception ex)
                //{
                //    lblErr.Text = $"Error creating opening balanaces and transactions, transactions incomplete:- {ex.Message}";
                //    return;
                //}
            }
            lblErr.Text = "Setup complete. Your items may still be updating in the background.";
            AlertHelper.ShowSweetAlert(this, "Your items may still be updating in the background.", "success", "Setup complete");
            PnlNewUser.Style.Add("display", "inline-block");
            Panel1.Style.Add("display", "none");
            PnlNewP.Style.Add("display", "none");
        }

        // First-use Sage pull, run in the background from btnSaveYes_Click. Same steps, same order as
        // before. The page has gone by the time this runs, so nothing here may touch it - problems go
        // to the App_Data error log instead of an alert.
        private static async System.Threading.Tasks.Task FirstUseSageLoad(UserDetails userDets)
        {
            ApiUrlCall api = new ApiUrlCall();
            try
            {
                var errors = await api.LoadItems(userDets);
                foreach (string err in errors)
                    api.LogErrorToFile($"CoID:{userDets.CoID} first-use setup - item load: {err}");

                using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
                {
                    var LastItmCall = _db.LastCallLogs.FirstOrDefault(x => x.CompanyID == userDets.CoID);
                    if (LastItmCall != null)
                    {
                        LastItmCall.LastItemDate = DateTime.Now.AddYears(-6);
                    }
                    else
                    {
                        LastCallLog LCall = new LastCallLog();
                        LCall.LastItemDate = DateTime.Now.AddYears(-6);
                        LCall.LastSODate = DateTime.Now.AddYears(-6);
                        LCall.LastPODate = DateTime.Now.AddYears(-6);
                        LCall.CompanyID = userDets.CoID;

                        _db.LastCallLogs.Add(LCall);
                    }
                    _db.SaveChanges();

                    JObject GLResult = await api.LoadGLAccounts(userDets);
                    if (GLResult != null && GLResult["error"] != null)
                        api.LogErrorToFile($"CoID:{userDets.CoID} first-use setup - GL accounts: {GLResult["error"]}");

                    JObject SOResult = await api.LoadSalesOrders(userDets);
                    if (SOResult != null && SOResult["error"] != null)
                        api.LogErrorToFile($"CoID:{userDets.CoID} first-use setup - sales orders: {SOResult["error"]}");

                    JObject POResult = await api.LoadPurchaseOrders(userDets);
                    if (POResult != null && POResult["error"] != null)
                        api.LogErrorToFile($"CoID:{userDets.CoID} first-use setup - purchase orders: {POResult["error"]}");

                    JObject taxTypeResult = await api.GetTaxType(userDets);
                    if (taxTypeResult != null && taxTypeResult["error"] != null)
                        api.LogErrorToFile($"CoID:{userDets.CoID} first-use setup - tax types: {taxTypeResult["error"]}");

                    var Accts = _db.AccountsMasters.Where(x => x.CompanyID == userDets.CoID && x.AccountName.ToLower().Contains("unallocated expense")).FirstOrDefault();
                    if (Accts != null)
                    {
                        Accts.AccountAddCosts = true;
                        _db.SaveChanges();
                    }

                    var itemslist = _db.ItemsMasters.Where(x => x.CompanyID == userDets.CoID && x.QuantityOnHand != 0).ToList();
                    // link all items to all stores
                    var stores = _db.Stores.Where(x => x.CompanyID == userDets.CoID && x.AllowReceiving == true).ToList();
                    List<ItemStoreLinkMaster> bulkInsertList = new List<ItemStoreLinkMaster>();
                    foreach (var store in stores)
                    {
                        foreach (var item in itemslist)
                        {
                            bulkInsertList.Add(new ItemStoreLinkMaster
                            {
                                CompanyID = userDets.CoID,
                                ItemID = item.ID,
                                StoreID = store.StoreID,
                                Active = true
                            });
                        }
                    }
                    // Use AddRange to insert all at once
                    _db.ItemStoreLinkMasters.AddRange(bulkInsertList);
                    try
                    {
                        _db.SaveChanges(); // One save operation instead of multiple calls
                    }
                    catch (Exception ex)
                    {
                        api.LogErrorToFile($"CoID:{userDets.CoID} first-use setup - linking items to stores failed: {ex.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                api.LogErrorToFile($"CoID:{userDets.CoID} first-use background load stopped: {ex}");
            }
        }

        protected int GetLotNum(long CoID)
        {
            int lotno = 0;
            DateTime dtY = DateTime.Today.AddDays(-1);
            DateTime dtT = DateTime.Today.AddDays(1);
            using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
            {
                var count = _db.LotTrackingMasters
                        .Where(it => it.CompanyID == CoID && it.CreatedDate > dtY && it.CreatedDate < dtT)
                        .Count();
                lotno = count + 1;
            }
            return lotno;
        }

        protected void lbtnPnlNewclose_Click(object sender, EventArgs e)
        {
            PnlNewUser.Style.Add("display", "none");
            Panel1.Style.Add("display", "inline-block");
        }

        protected void lbtnNewProfile_Click(object sender, EventArgs e)
        {
            Response.Redirect("~/DataFusionOnboard.aspx", true);
        }

        protected async void LinkCoYes_Click(object sender, EventArgs e)
        {

            using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
            {
                string username = txtUsername.Text.Trim();
                string password = txtPwd.Text;

                var user = _db.UsersMasters.Where(x => x.Useremail == username && x.Active == true).FirstOrDefault();
                if (user != null)
                {
                    var loginCookie = Request.Cookies["Login"];
                    if (loginCookie != null)
                    {
                        if (DateTime.TryParse(loginCookie["LastLoginDate"], out DateTime lastLogin))
                        {
                            if (lastLogin.Date != DateTime.Now.Date)
                            {
                                if (user.IsLoggedIn)
                                {
                                    if (user.LoggedInSessionID != null)
                                    {
                                        if (Session.SessionID != user.LoggedInSessionID)
                                        {
                                            Button25_ModalPopupExtender.Show();
                                            return;
                                        }
                                    }
                                }
                                else { }
                            }
                        }
                    }
                    else
                    {
                        if (user.IsLoggedIn)
                        {
                            if (user.LoggedInSessionID != null)
                            {
                                if (Session.SessionID != user.LoggedInSessionID)
                                {
                                    Button25_ModalPopupExtender.Show();
                                    return;
                                }
                            }
                        }
                        else { }
                    }
                }
            }
            LinkCoGo();
        }

        protected async void LinkCoGo()
        {
            string username = txtUsername.Text.Trim();
            long pickedCo = Convert.ToInt64(DDCompanyList.SelectedValue);
            using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
            {
                var endDate = _db.CompanyMasters.Where(c => c.SBCACoID == pickedCo).Select(c => c.UseEndDate).FirstOrDefault();
                if (endDate != null && endDate.Value.AddDays(UserDetails.GraceDays) < DateTime.Now)
                {
                    lblMCErr.Text = "The subscription for this company has expired. Please choose another company, or contact support to renew.";
                    ModalSelectCompany.Show();   // password stays in Session for the next pick
                    return;
                }
            }
            string password = txtPwd.Text;
            if (password == "")
            {
                password = Session["PendingLoginPwd"] as string ?? "";
                Session.Remove("PendingLoginPwd");
            }
            if (setUserDetails(username, password, Convert.ToInt64(DDCompanyList.SelectedValue)))
            {

                // Remember Me: save username, password, last login date
                if (chkRememberMe.Checked)
                {
                    Response.Cookies["Login"]["Username"] = username;
                    Response.Cookies["Login"]["Password"] = Convert.ToBase64String(Encoding.UTF8.GetBytes(password));
                    Response.Cookies["Login"]["LastLoginDate"] = DateTime.Now.ToString("yyyy-MM-dd");
                    Response.Cookies["Login"].Expires = DateTime.Now.AddDays(30);
                }
                else
                {
                    Response.Cookies["Login"].Expires = DateTime.Now.AddDays(-1);
                }

                // Set FormsAuthentication cookie
                FormsAuthentication.SetAuthCookie(username, true);

                // Retrieve user details
                userDets = Session["UserDetails"] as UserDetails;

                #region uservalidation
                string jsonString = "{ \"Username\": \"" + username + "\", \"Password\": \"" + password + "\" }";
                ApiUrlCall Api = new ApiUrlCall();
                // Generic-login users were verified locally in setUserDetails; nothing to ask Sage.
                string RetStr = userDets.UseGenericLogin ? "OK" : await Api.ValidateUserAsync("Company", jsonString, userDets);
                bool isValid = true;
                lnkSage.Visible = false;
                lblErrDetail.Visible = false;
                if (RetStr != "OK")
                {
                    lblErr.Text = "Sage User Authorisation error. Unable to validate user with Sage: " + RetStr;
                    lnkSage.Visible = true;

                    // Exact cause - HTTP status, response body and the full inner-exception chain.
                    if (!string.IsNullOrEmpty(Api.LastValidationDetail))
                    {
                        lblErrDetail.Text = "<b>Diagnostic detail</b><br />" + Api.LastValidationDetail;
                        lblErrDetail.Visible = true;
                    }
                    // A plain wrong username/password is the user's problem, not ours - keep it out of the
                    // log. Every other refusal (OAuth-only account, API key, network) is still written.
                    if ((RetStr ?? "").IndexOf("Credentials incorrect", StringComparison.OrdinalIgnoreCase) < 0)
                        new ApiUrlCall().LogErrorToFile("Login validation failed. " + RetStr + " | " + Api.LastValidationDetail);
                    return;
                }

                #endregion

                if (isValid)
                {
                    // Check for first use
                    using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
                    {
                        var LastCall = _db.LastCallLogs.FirstOrDefault(x => x.CompanyID == userDets.CoID);
                        if (LastCall == null || !_db.RolesMasters.Any(x => x.CompanyID == userDets.CoID))
                        {
                            PnlNewP.Style.Add("display", "inline-block");
                            PnlNewUser.Style.Add("display", "none");
                            Panel1.Style.Add("display", "none");
                            return;
                        }

                        // Handle returnUrl
                        string returnUrl = Request.QueryString["returnUrl"];
                        if (IsLocalReturnUrl(returnUrl))
                        {
                            Response.Redirect(returnUrl, false);
                        }
                        else
                        {
                            bool isMobile = IsMobileDevice();
                            string dashboard = isMobile ? "~/SBMSMobile/DashboardM.aspx?user=" : "~/Dashboard.aspx?user=";
                            Response.Redirect(dashboard + userDets.UserGuiD, false);
                        }
                    }
                }
                else
                {
                    lblErr.Text = "Invalid Sage Login Credentials, Unable to continue";
                    return;
                }
            }
            else
            {
                // setUserDetails may already have said why (generic login: wrong password / no company creds).
                if (string.IsNullOrEmpty(lblErr.Text)) lblErr.Text = "Email address not validated, Unable to continue";
                return;
            }
        }


        // A returnUrl is only safe to redirect to if it is a same-site relative path.
        // StartsWith("/") alone also passed protocol-relative URLs ("//evil.com",
        // "/\evil.com") which browsers resolve to an EXTERNAL host - an open-redirect
        // / phishing vector. Require a single leading slash and no scheme/authority.
        private static bool IsLocalReturnUrl(string url)
        {
            if (string.IsNullOrEmpty(url)) return false;
            if (!url.StartsWith("/")) return false;
            if (url.StartsWith("//") || url.StartsWith("/\\")) return false;
            return Uri.IsWellFormedUriString(url, UriKind.Relative);
        }

        private bool IsMobileDevice()
        {
            string userAgent = Request.UserAgent?.ToLower() ?? "";
            bool mobileAgent = userAgent.Contains("iphone") ||
                               userAgent.Contains("android") ||
                               userAgent.Contains("ipad")    ||
                               userAgent.Contains("mobile");

            // hfScreenWidth is set by window.onload JS — catches narrow desktop/tablet browsers too
            int.TryParse(hfScreenWidth.Value, out int screenWidth);
            bool smallScreen = screenWidth > 0 && screenWidth <= 768;

            return mobileAgent || smallScreen;
        }
    }
}
