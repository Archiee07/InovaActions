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

namespace InovaActions.Background.ActionMethod
{
    public class AuditLogPoller
    {
        //private DateTime _lastPollTime;
        private System.Collections.ArrayList _logEntries;
        private System.Collections.ArrayList _names;
        private CancellationTokenSource _cts;
        private Task _pollingTask;

        private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(5);
        private static readonly TimeSpan Delay = TimeSpan.FromSeconds(10);

        // Last poll time always starts 20 sec behind
        private DateTime _lastPollTime = DateTime.UtcNow.AddSeconds(-30);

        private static List<UserSessionInfo> userList = null;


        //private static readonly ConcurrentDictionary<string, (string userName, DateTime lastLogin)> _onlineUsersCacheDic
        //    = new ConcurrentDictionary<string, (string, DateTime)>(StringComparer.OrdinalIgnoreCase);

        private static readonly string[] LoginMessages =
        {

           // "Utilisateur connecté",
            "Connexion de l’utilisateur réussie.", //*** not to be used
            "Login by the user succeeded.", // new line added
            "User successfully logged in"


        };

        private static readonly string[] LogoutMessages =
        {
            "L'utilisateur a été déconnecté avec succès",
            "User successfully logged out",
            "Logout initiated by",
            "Déconnexion initialisée"
        };

        private static readonly string[] IgnoreMessages = { "journaux",
            "User has accessed.", "Administrateur","Administrator",
            "SERVICE RÉSEAU", "NT AUTHORITY", "WORKGROUP", "Instantiating logging",
           // "connexion de l’utilisateur réussie", //***must be used commented for testing
            //"Login by the user succeeded",
            "Audit log initializing"
        };

        public AuditLogPoller()
        {
            userList = new List<UserSessionInfo>();
            // uncomment to dump lpogs for given interval
            UTIL.WriteAuditLog();
        }

        //public void Start() => _timer.Start();
        public void Start()
        {
            if (_pollingTask != null && !_pollingTask.IsCompleted) return;

            _cts = new CancellationTokenSource();
            _pollingTask = Task.Run(() => PollLoopAsync(_cts.Token));
        }
        //public void Stop() => _timer.Stop();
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

        private async Task PollLoopAsync(CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                try
                {
                    await Task.Delay(PollInterval, ct).ConfigureAwait(false);
                    await PollingAsync(ct).ConfigureAwait(false);
                }
                catch (OperationCanceledException) { break; }
                catch (Exception ex)
                {
                    EnvironmentManager.Instance.Log(true, "InovaActions", $"Error in PollLoopAsync: {ex.Message}", null);
                }
            }
        }

        private async Task PollingAsync(CancellationToken ct)
        {
            try
            {

                // EnvironmentManager.Instance.Log(false, "InovaActions", $"PollingAsync is ececuting... ", null);
                if (ct.IsCancellationRequested)
                    return;

                LogClient client = LogClient.Instance;
                DateTime now = DateTime.UtcNow;

                // window = last poll until (now - 10 sec)
                DateTime windowStart = _lastPollTime;
                DateTime windowEnd = now - Delay;

                if (windowEnd <= windowStart)
                    return;

                client.ReadLog(
                    EnvironmentManager.Instance.MasterSite.ServerId,
                    1,
                    out _logEntries,
                    out _names,
                    "Audit",
                    windowStart,
                    windowEnd
                );


                // EnvironmentManager.Instance.Log(false, "InovaActions", $"Reading audit logs from:{windowStart.ToString()} to:{windowEnd.ToString()}", null);

                if (_logEntries?.Count > 0)
                {
                    EnvironmentManager.Instance.Log(false, "InovaActions", $"DEBUG START------------------------------", null);
                    EnvironmentManager.Instance.Log(false, "InovaActions", $"Reading audit logs from:{windowStart.ToString()} to:{windowEnd.ToString()}", null);

                    var ordered = _logEntries.Cast<ArrayList>().OrderBy(r =>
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

                    // EnvironmentManager.Instance.Log(false, "InovaActions", $"messages recieved in ordered list:{ordered.Count}", null);

                    foreach (var record in ordered)
                    {
                        if (ct.IsCancellationRequested)
                            return;

                        if (record == null || record.Count < 7)
                            continue;

                        string message = record[2]?.ToString() ?? "";
                        if (IgnoreMessages.Any(m => message.IndexOf(m, StringComparison.OrdinalIgnoreCase) >= 0))
                            continue;

                        string user = record[7]?.ToString() ?? "";
                        if (IgnoreMessages.Any(m => user.IndexOf(m, StringComparison.OrdinalIgnoreCase) >= 0))
                            continue;

                       
                        for (int i = 0; i < record.Count; i++)
                        {
                            EnvironmentManager.Instance.Log(false, "InovaActions", $"Field[{i}] = {record[i]}", null);
                        }
                        ProcessLogRecord(record);
                       
                    }
                    EnvironmentManager.Instance.Log(false, "InovaActions", $"DEBUG END", null);
                }

                _lastPollTime = windowEnd.AddSeconds(-30);
            }
            catch (Exception ex)
            {
                EnvironmentManager.Instance.Log(true, "InovaActions", $"Error in PollingAsync: {ex.Message}", null);
            }
        }

        // new code start
        private static void DumpLogRecord(ArrayList record)
        {
            if (record == null) return;
            var sb = new StringBuilder();
            for (int i = 0; i < record.Count; i++)
            {
                sb.Append($"[{i}]='{record[i]?.ToString() ?? "<null>"}' ");
            }
            EnvironmentManager.Instance.Log(false, "InovaActions", "[DEBUG] Log record fields: " + sb.ToString(), null);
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

        // new code end
        private void ProcessLogRecord(ArrayList record)
        {
            try
            {
                string userName = "";
                string message = record[2]?.ToString() ?? "";
                string userField = record[7]?.ToString() ?? "";
                DateTime eventDate = DateTime.ParseExact(record[1]?.ToString() ?? "", "MM/dd/yyyy HH:mm:ss", CultureInfo.InvariantCulture);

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

            EnvironmentManager.Instance.Log(false, "InovaActions", $"Processing login message for the user {userName}", null);


            if (UTIL.ActiveUsers.TryGetValue(userName, out var userLoginList))
            {
                var lastLogin = userLoginList.FirstOrDefault(s => s.LoginDateTime == eventDate);
                if (lastLogin == null)
                {
                    // check conflict
                    var loginConflict = userLoginList.FirstOrDefault(s => s.LoginDateTime < eventDate && s.IsLoggedOut == false);
                    if (loginConflict != null)
                        Thread.Sleep(500);

                    TriggerEvent(userName, InovaActionsDefinition.UserSessionEventType.LoggedIn, eventDate);
                    var userSessionInfo = new UserSessionInfo
                    {
                        LoginDateTime = eventDate,
                        IsLoggedOut = false,
                        LogoutDateTime = null
                    };
                    userList.Add(userSessionInfo);
                    UTIL.ActiveUsers[userName] = (userList);
                }
                else
                {
                    EnvironmentManager.Instance.Log(false, "InovaActions", $"prevous login at: {lastLogin.LoginDateTime}, current event at: {eventDate.ToString()}", null);
                }

                EnvironmentManager.Instance.Log(false, "InovaActions", $"User session after logins:", null);
                foreach (var s in userLoginList)
                {
                    EnvironmentManager.Instance.Log(false, "InovaActions", $"User: {userName}, Login at: {s.LoginDateTime}, IsLoggedOut: {s.IsLoggedOut}, Logout at: {s.LogoutDateTime}", null);

                }
            }
            else
            {

                TriggerEvent(userName, InovaActionsDefinition.UserSessionEventType.LoggedIn, eventDate);
                var session = new UserSessionInfo
                {
                    LoginDateTime = eventDate,
                    IsLoggedOut = false,
                    LogoutDateTime = null
                };
                userList.Add(session);
                UTIL.ActiveUsers[userName] = (userList);

                EnvironmentManager.Instance.Log(false, "InovaActions", $"User session after logins:", null);
                EnvironmentManager.Instance.Log(false, "InovaActions", $"User: {userName}, Login at: {eventDate}, IsLoggedOut: false, Logout at: ", null);

            }
        }

        private async Task HandleLogout(string userName, DateTime eventDate, string message)
        {
            await Task.Delay(5100);
            if (UTIL.ActiveUsers.TryGetValue(userName, out var userLoginList) && userLoginList.Count(s => s.IsLoggedOut == false) >= 1)
            {
                // check duplicate logout
                var lastLogout = userLoginList.FirstOrDefault(s => s.LogoutDateTime == eventDate && s.IsLoggedOut == true);
                if (lastLogout != null)
                    return;


                if (userLoginList.Count(s => s.IsLoggedOut == false && s.LoginDateTime < eventDate) == 1)
                {
                    TriggerEvent(userName, InovaActionsDefinition.UserSessionEventType.LoggedOut, eventDate);
                    var ActiveSession = userLoginList.Where(s => s.IsLoggedOut == false).OrderBy(s => s.LoginDateTime).FirstOrDefault();
                    ActiveSession.IsLoggedOut = true;
                    ActiveSession.LogoutDateTime = eventDate;

                }
                else
                {
                    var earliestActiveSession = userLoginList.Where(s => s.IsLoggedOut == false && s.LoginDateTime < eventDate).OrderBy(s => s.LoginDateTime).FirstOrDefault();
                    if (earliestActiveSession != null)
                    {
                        earliestActiveSession.IsLoggedOut = true;
                        earliestActiveSession.LogoutDateTime = eventDate;

                    }
                }

                EnvironmentManager.Instance.Log(false, "InovaActions", $"User session after logout:", null);
                foreach (var s in userLoginList)
                {
                    EnvironmentManager.Instance.Log(false, "InovaActions", $"User: {userName}, Login at: {s.LoginDateTime}, IsLoggedOut: {s.IsLoggedOut}, Logout at: {s.LogoutDateTime}", null);

                }
            }
            else
                EnvironmentManager.Instance.Log(false, "InovaActions", $"It seems a duplicate logout message received OR user {userName}'s login was not recorded", null);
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
    }
}


