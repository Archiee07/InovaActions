using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Timers;
using VideoOS.Platform;
using VideoOS.Platform.ConfigurationItems;
using VideoOS.Platform.Log;
using InovaActions.Background.Shared;
using System.Threading;
using System.Threading.Tasks;
using System.Collections;
using System.Text;
using InovaActions.Background.Model;
using System.IO;

namespace InovaActions.Background.ActionMethod
{

    public class AuditLogPollingService
    {
        private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(5);
        private static readonly TimeSpan Lookback = TimeSpan.FromSeconds(20);
        private static readonly TimeSpan SafetyDelay = TimeSpan.FromSeconds(2);
        private const string WatermarkFile = "audit_watermark.txt";

        private readonly LogClient _logClient = LogClient.Instance;
        private readonly HashSet<string> _processedCache = new HashSet<string>();
        private DateTime _lastProcessedUtc;
        private ArrayList _logEntries;
        private ArrayList _names;
        private CancellationTokenSource _cts;
        private Task _pollingTask;
        private static List<UserSessionInfo> userList = null;

        private static readonly string[] LoginMessages =
        {

            "Utilisateur connecté",
            "User successfully logged in"

        };

        private static readonly string[] LogoutMessages =
        {
            "L'utilisateur a été déconnecté avec succès",
            "User successfully logged out",
            "Déconnexion initialisée",
            "Logout initiated by"

        };

        private static readonly string[] IgnoreMessages = { "journaux",
            "User has accessed logs.", "Administrateur","Administrator",
            "SERVICE RÉSEAU", "NT AUTHORITY", "WORKGROUP", "Instantiating logging",
            "connexion de l’utilisateur réussie", //***must be ignored
            "Login by the user succeeded.",  //***must be ignored
            "Audit log initializing"
        };

        public AuditLogPollingService()
        {
            _lastProcessedUtc = DateTime.UtcNow.AddMinutes(-1);
            userList = new List<UserSessionInfo>();
            // uncomment to dump lpogs for given interval
           // UTIL.WriteAuditLog();
        }

        public void Start()
        {
            if (_pollingTask != null && !_pollingTask.IsCompleted) return;

            _cts = new CancellationTokenSource();
            _pollingTask = Task.Run(() => StartPollingAsync(_cts.Token));
        }

        public void Stop()
        {
            try
            {
                _cts?.Cancel();
                _pollingTask?.Wait(TimeSpan.FromSeconds(5));
            }
            catch { }
            finally
            {
                _cts?.Dispose();
                _cts = null;
                _pollingTask = null;
            }
        }

        public async Task StartPollingAsync(CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                try
                {
                    await Task.Delay(PollInterval, ct).ConfigureAwait(false);
                    await PollingAsync(ct).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    EnvironmentManager.Instance.Log(true, "InovaActions", $"Error in StartPollingAsync: {ex.Message}", null);
                }

                await Task.Delay(PollInterval, ct);
            }
        }

        private async Task PollingAsync(CancellationToken ct)
        {
            if (ct.IsCancellationRequested)
                return;

            var nowUtc = DateTime.UtcNow;

            var fromUtc = _lastProcessedUtc.Subtract(Lookback);
            var toUtc = nowUtc.Subtract(SafetyDelay);

            if (fromUtc >= toUtc)
                return;

            ReadAndProcessLogs(fromUtc, toUtc);
        }

        private void ReadAndProcessLogs(DateTime fromUtc, DateTime toUtc)
        {
            //EnvironmentManager.Instance.Log(false, "InovaActions", $"Reading poll started at {DateTime.UtcNow:HH:mm:ss}", null);
            _logClient.ReadLog(
                    EnvironmentManager.Instance.MasterSite.ServerId,
                    1,
                    out _logEntries,
                    out _names,
                    "Audit",
                    fromUtc,
                    toUtc
                );

            if (_logEntries?.Count <= 0)
                return; ;

            var orderedList = _logEntries.Cast<ArrayList>().OrderBy(r =>
            {
                DateTime dt;
                DateTime.TryParseExact(
                r[1]?.ToString(),
                "MM/dd/yyyy HH:mm:ss",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out dt);

                return dt;
            }).ToList();

            foreach (var entry in orderedList)
            {

                if (entry == null || entry.Count < 7)
                    continue;

                string message = entry[2]?.ToString() ?? "";
                if (IgnoreMessages.Any(m => message.IndexOf(m, StringComparison.OrdinalIgnoreCase) >= 0))
                    continue;

                string user = entry[7]?.ToString() ?? "";
                if (IgnoreMessages.Any(m => user.IndexOf(m, StringComparison.OrdinalIgnoreCase) >= 0))
                    continue;

                if (IsAlreadyProcessed(entry))
                    continue;

                //EnvironmentManager.Instance.Log(false, "InovaActions", $"DEBUG START------------------------------", null);
                //for (int i = 0; i < entry.Count; i++)
                //{
                //    EnvironmentManager.Instance.Log(false, "InovaActions", $"Field[{i}] = {entry[i]}", null);
                //}

                ProcessLogRecord(entry);

               // EnvironmentManager.Instance.Log(false, "InovaActions", $"DEBUG END----------------------------------", null);

            }
           
            _lastProcessedUtc = toUtc;
          //  EnvironmentManager.Instance.Log(false, "InovaActions", $"Reading poll Finished at {DateTime.UtcNow:HH:mm:ss}", null);
        }
        private bool IsAlreadyProcessed(ArrayList entry)
        {
            DateTime dt = ParseEventDate(entry);
            var key = $"{dt:o}|{entry[2]}|{entry[7]}";

            if (_processedCache.Contains(key))
                return true;

            _processedCache.Add(key);

            // Prevent memory leak
            if (_processedCache.Count > 10_000)
                _processedCache.Clear();

            return false;
        }

        private static void SaveWatermark(DateTime utcTime)
        {
            File.WriteAllText(WatermarkFile, utcTime.ToString("o"));
        }

        private static DateTime? LoadWatermark()
        {
            if (!File.Exists(WatermarkFile))
                return null;

            if (DateTime.TryParse(
                File.ReadAllText(WatermarkFile),
                null,
                System.Globalization.DateTimeStyles.RoundtripKind,
                out var dt))
            {
                return dt;
            }

            return null;
        }

        private void ProcessLogRecord(ArrayList entry)
        {
            try
            {
                string userName = "";
                string message = entry[2]?.ToString() ?? "";
                string userField = entry[7]?.ToString() ?? "";
                DateTime eventDate = DateTime.ParseExact(entry[1]?.ToString() ?? "", "MM/dd/yyyy HH:mm:ss", CultureInfo.InvariantCulture);

                string userType = userField.Contains("\\") ? userField.Split('\\')[0] : "[UNKNOWN]";

                if (userField.Contains("\\"))
                {
                    userName = userField.Split('\\')[1];
                }
                else
                {
                    userName = userField;
                }

                // validate user with basic user list under plugin
                Configuration.Instance.RefreshConfiguration(InovaActionsDefinition.InovaActionsKind);
                List<Item> userList = Helper.getBasicUserList();
                // EnvironmentManager.Instance.Log(false, "InovaActions", $"getBasicUserList count: {userList.Count}", null);
                Item currentUserItem = userList.FirstOrDefault(i => i.Name.Equals(userName, StringComparison.OrdinalIgnoreCase));
                if (currentUserItem == null)
                {
                    // EnvironmentManager.Instance.Log(false, "InovaActions", $"User {userName} not found under plugin basic user list OR it is not the type of basic user", null);
                    return;
                }

                // LOGIN CASES
                if (IsLoginMessage(message))
                {
                    HandleLogin(userName, eventDate, message, userType);
                }
                // LOGOUT CASES
                else if (IsLogoutMessage(message))
                {
                    _ = HandleLogout(userName, eventDate, message);
                }
                else
                {
                    EnvironmentManager.Instance.Log(false, "InovaActions", $"No matching condition for message: {message}", null);
                }
            }
            catch (Exception ex)
            {
                EnvironmentManager.Instance.Log(true, "InovaActions", $"Error processing log record: {ex.Message}", null);
            }
        }
        private string ExtractUserName(string userField)
        {
            if (string.IsNullOrWhiteSpace(userField))
                return null;

            // Ignore system/service accounts
            if (userField.StartsWith("AUTORITE NT", StringComparison.OrdinalIgnoreCase))
                return null;

            if (userField.Contains("\\"))
                return userField.Split('\\').Last().Trim();

            return userField.Trim();
        }

        private bool IsLoginMessage(string message)
        {
            return LoginMessages.Any(m => message.Equals(m, StringComparison.OrdinalIgnoreCase));
        }

        private bool IsLogoutMessage(string message)
        {
            return LogoutMessages.Any(m => message.IndexOf(m, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        private void HandleLogin(string userName, DateTime eventDate, string message, string userType)
        {
            EnvironmentManager.Instance.Log(
                false,
                "InovaActions",
                $"Processing login message for the user {userName}",
                null);

            List<UserSessionInfo> userLoginList;

            //per-user session list
            if (!UTIL.ActiveUsers.TryGetValue(userName, out userLoginList))
            {
                userLoginList = new List<UserSessionInfo>();
                UTIL.ActiveUsers[userName] = userLoginList;
            }

            // prevent duplicate login
            if (userLoginList.Any(s => s.LoginDateTime == eventDate))
                return;

            TriggerEvent(
                userName,
                InovaActionsDefinition.UserSessionEventType.LoggedIn,
                eventDate);

            userLoginList.Add(new UserSessionInfo
            {
                LoginDateTime = eventDate,
                IsLoggedOut = false,
                LogoutDateTime = null
            });

            //EnvironmentManager.Instance.Log(false, "InovaActions", "User session after logins:", null);
            //foreach (var s in userLoginList)
            //{
            //    EnvironmentManager.Instance.Log(
            //        false,
            //        "InovaActions",
            //        $"User: {userName}, Login at: {s.LoginDateTime}, IsLoggedOut: {s.IsLoggedOut}, Logout at: {s.LogoutDateTime}",
            //        null);
            //}
        }


        private static readonly object _logoutLock = new object();

        private async Task HandleLogout(string userName, DateTime eventDate, string message)
        {
            await Task.Delay(5200);

            lock (_logoutLock) //critical: serialize logout per user
            {
                if (!UTIL.ActiveUsers.TryGetValue(userName, out var userLoginList))
                {
                    EnvironmentManager.Instance.Log(false, "InovaActions",
                        $"Logout ignored: no active sessions for user {userName}", null);
                    return;
                }

                // Find the OLDEST active session before this logout time
                var sessionToLogout = userLoginList
                    .Where(s => !s.IsLoggedOut && s.LoginDateTime <= eventDate)
                    .OrderBy(s => s.LoginDateTime)
                    .FirstOrDefault();

                if (sessionToLogout == null)
                {
                    EnvironmentManager.Instance.Log(false, "InovaActions",
                        $"Duplicate logout ignored for user {userName}", null);
                    return;
                }

                // Close exactly ONE session
                sessionToLogout.IsLoggedOut = true;
                sessionToLogout.LogoutDateTime = eventDate;

                // Fire logout event ONLY when no active sessions remain
                if (userLoginList.All(s => s.IsLoggedOut))
                {
                    TriggerEvent(
                        userName,
                        InovaActionsDefinition.UserSessionEventType.LoggedOut,
                        eventDate
                    );
                }

                //EnvironmentManager.Instance.Log(false, "InovaActions",
                //    $"User session after logout:", null);

                //foreach (var s in userLoginList)
                //{
                //    EnvironmentManager.Instance.Log(false, "InovaActions",
                //        $"User: {userName}, Login at: {s.LoginDateTime}, IsLoggedOut: {s.IsLoggedOut}, Logout at: {s.LogoutDateTime}", null);
                //}
            }
        }


        private void TriggerEvent(string userName, InovaActionsDefinition.UserSessionEventType eventType, DateTime eventDate)
        {
            try
            {
                Configuration.Instance.RefreshConfiguration(InovaActionsDefinition.InovaActionsKind);
                var users = Helper.getBasicUserList();

                if (users.Count == 0)
                {
                    EnvironmentManager.Instance.Log(false, "InovaActions", $"No user found under the plugin", null);
                    return;
                }

                var userItem = users.FirstOrDefault(i => i.Name.Equals(userName, StringComparison.OrdinalIgnoreCase));
                if (userItem != null)
                {
                    EventPublisher.PublishUserSessionEvent(userItem, eventType, eventDate);
                    EnvironmentManager.Instance.Log(false, "InovaActions",
                        $"Event '{eventType}' at {eventDate:HH:mm:ss} triggered for the user {userName} at {DateTime.UtcNow:HH:mm:ss}");
                }
                else
                {
                    EnvironmentManager.Instance.Log(false, "InovaActions", $"User '{userName}' not found in basic user list under the plugin.", null);
                }
            }
            catch (Exception ex)
            {
                EnvironmentManager.Instance.Log(true, "InovaActions", $"Error triggering event: {ex.Message}", null);
            }
        }
        private static DateTime ParseEventDate(ArrayList record)
        {
            try
            {
                string dateStr = record[1]?.ToString() ?? "";
                if (DateTime.TryParseExact(dateStr, "MM/dd/yyyy HH:mm:ss", CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var dt))
                    return dt;
            }
            catch { }
            return DateTime.MinValue;
        }
    }
}
