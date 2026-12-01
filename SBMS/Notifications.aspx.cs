using SBMS.Classes;
using SBMS.Models;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Services;
using System.Web.UI.WebControls;

namespace SBMS
{
    public partial class Notifications : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        { }

        [WebMethod]
        public static List<Notification> GetNewNotifications()
        {
            // Store session data in local variables **before** async execution
            var context = HttpContext.Current;
            if (context == null) return new List<Notification>();

            long? coID = context.Session["CoID"] as long?;
            int? roleID = context.Session["RoleID"] as int?;
            UserDetails currentUser = context.Session["UserDetails"] as UserDetails;

            if (coID == null || roleID == null || currentUser == null)
                return new List<Notification>();

            return Task.Run(async () =>
            {
                try
                {
                    using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
                    {
                        var notificationsQuery = await _db.Notifications
                            .Where(x => x.IsRead == false && x.CompanyID == coID && x.UserRoleID == roleID)
                            .Select(n => new
                            {
                                n.Id,
                                n.Message
                            })
                            .ToListAsync();

                        var notifications = notificationsQuery
                            .Select(n => new Notification
                            {
                                Id = n.Id,
                                Message = n.Message
                            })
                            .ToList();

                        return currentUser.SendMessages ? notifications : new List<Notification>();
                    }
                }
                catch 
                {
                    return new List<Notification>();
                }
            }).GetAwaiter().GetResult();
        }

        [WebMethod]
        public static void MarkMessageAsRead(int messageId)
        {
            // Same session + tenant guards as GetNewNotifications: without them any
            // caller could mark any company's notifications read by enumerating ids.
            var context = HttpContext.Current;
            if (context == null) return;
            var currentUser = context.Session["UserDetails"] as UserDetails;
            if (currentUser == null) return;

            using (SBMSEntities _db = new SBMSEntities(Config.GetConnectionString()))
        {
                var Notif = _db.Notifications.FirstOrDefault(x => x.Id == messageId
                    && x.CompanyID == currentUser.CoID);
                if (Notif != null)
            {
                    Notif.IsRead = true;
                    Notif.ReadAt = DateTime.Now;
                    _db.SaveChanges();
                }
            }
        }

        // Every open Dashboard / OS Sales Orders tab polls this every 60 s. One Sage sync per company at a
        // time, and the next no sooner than SyncGapMinutes after the last finished, however many tabs poll.
        // Value = when the last sync finished; DateTime.MaxValue while one is running.
        private static readonly Dictionary<long, DateTime> _lastSync = new Dictionary<long, DateTime>();
        private const int SyncGapMinutes = 3;

        [WebMethod]
        public static string GetNewSalesOrders()
        {
            // Retrieve session values **before** async execution
            var context = HttpContext.Current;
            if (context == null || context.Session["UserDetails"] == null)
                return "Session expired";

            UserDetails currentUser = context.Session["UserDetails"] as UserDetails;
            if (currentUser == null)
                return "Session expired";

            // Sage refused this company's item sync recently (401/403): don't ask for items again every
            // minute. Orders still sync - a 403 on items can just mean the Sage user has no item rights.
            bool itemsPaused = ApiUrlCall.SageRefusedUntil.TryGetValue(currentUser.CoID, out DateTime refusedUntil) && refusedUntil > DateTime.Now;

            long coId = currentUser.CoID;
            lock (_lastSync)
            {
                if (_lastSync.TryGetValue(coId, out DateTime last) && last > DateTime.Now.AddMinutes(-SyncGapMinutes))
                    return "Skipped";
                _lastSync[coId] = DateTime.MaxValue;
            }

            try
            {
                return Task.Run(async () =>
                {
                    try
                    {
                        // Simulate API calls for new sales orders
                        ApiUrlCall api = new ApiUrlCall();
                        await api.LoadSalesOrders(currentUser);
                        await api.LoadPurchaseOrders(currentUser);
                        if (!itemsPaused) await api.LoadItems(currentUser);
                        return "Success";
                    }
                    catch (Exception ex)
                    {
                        return $"Error: {ex.Message}";
                    }
                }).GetAwaiter().GetResult();
            }
            finally
            {
                lock (_lastSync) _lastSync[coId] = DateTime.Now;
            }
        }
    }
}
