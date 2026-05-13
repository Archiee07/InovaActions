using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Timers;
using VideoOS.Platform;
using VideoOS.Platform.ConfigurationItems;
using VideoOS.Platform.Log;
using InovaActions.Background.Model;
using System.Threading;
using System.Collections;
using System.IO;
using System.Text;

namespace InovaActions.Background.Shared
{
    public static class UTIL
    {

        //public static readonly ConcurrentDictionary<string, (int loginCount, string appName, DateTime lastLogin)> onlineUsersCacheDic
        //  = new ConcurrentDictionary<string, (int, string, DateTime)>(StringComparer.OrdinalIgnoreCase);

        public static readonly ConcurrentDictionary<string, List<UserSessionInfo>> ActiveUsers
    = new ConcurrentDictionary<string, List<UserSessionInfo>>(StringComparer.OrdinalIgnoreCase);

        public static readonly ConcurrentDictionary<string, SemaphoreSlim> UserLocks
            = new ConcurrentDictionary<string, SemaphoreSlim>(StringComparer.OrdinalIgnoreCase);


        public static readonly ConcurrentDictionary<string, (string appName, DateTime lastLogout)> lastLogoutUserCacheDic
        = new ConcurrentDictionary<string, (string, DateTime)>(StringComparer.OrdinalIgnoreCase);


        // log dumps
        private static System.Collections.ArrayList _logEntries;
        private static System.Collections.ArrayList _names;
        public static void WriteAuditLog()
        {
            LogClient client = LogClient.Instance;
            client.ReadLog(
                    EnvironmentManager.Instance.MasterSite.ServerId,
                    1,
                    out _logEntries,
                    out _names,
                    "Audit",
                    DateTime.Now.AddHours(-1),
                    DateTime.Now
                );

            if (_logEntries?.Count > 0)
            {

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

                EnvironmentManager.Instance.Log(false, "InovaActions", $"Log DUMP START-------------- " + System.Environment.NewLine, null);
                EnvironmentManager.Instance.Log(false, "InovaActions", $"Message count in ordered list: {ordered.Count}", null);
                foreach (var record in ordered)
                {

                    if (record == null || record.Count < 7)
                        continue;
                    for (int i = 0; i < record.Count; i++)
                    {
                        EnvironmentManager.Instance.Log(false, "InovaActions", $"Field[{i}] = {record[i]}", null);
                    }
                    EnvironmentManager.Instance.Log(false, "InovaActions", System.Environment.NewLine, null);
                }
                EnvironmentManager.Instance.Log(false, "InovaActions", System.Environment.NewLine, null);
            }
        }

        public static void WriteLog(string message)
        {
            try
            {
                string logFilePath = $"C:\\Logs\\InovaActions\\audit_{DateTime.UtcNow:yyyy-MM-dd HH}.log";

                var directory = Path.GetDirectoryName(logFilePath);
                if (!Directory.Exists(directory))
                    Directory.CreateDirectory(directory);

                var logLine =
                    $"{DateTime.UtcNow:yyyy-MM-dd HH:mm:ss.fff} | {message}";

                
                    File.AppendAllText(
                        logFilePath,
                        logLine + Environment.NewLine,
                        Encoding.UTF8
                    );
            }
            catch
            {
                EnvironmentManager.Instance.Log(false, "InovaActions", $"failed while writining logs to text file", null);
            }
        }
    }
}
