using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Tasks;
using VideoOS.Platform;
using VideoOS.Platform.ConfigurationItems;
using VideoOS.Platform.Log;
using VideoOS.Platform.Resources;

namespace InovaActions.Background.Shared
{
    public static class LogResourceManager
    {
        private const string _myApplication = "InovaActions";
        private const string _myComponent = "UserLogin";

        private const string _id1 = "Login";
        private const string _id2 = "InitialMsg";



        internal static void RegisterMyMessages()
        {
            LogMessageDictionary lmd1 = new LogMessageDictionary("en-US", "3.9", _myApplication, _myComponent, BuildDictionary("en-US"), "AccessControl");

            VideoOS.Platform.Log.LogClient.Instance.RegisterDictionary(lmd1);

        }
        private static Dictionary<String, LogMessage> BuildDictionary(string culture)
        {
            Dictionary<string, LogMessage> messages = new Dictionary<string, LogMessage>();
            MsgStrings.Culture = new CultureInfo(culture);

            messages.Add(_id1, new LogMessage() { Id = _id1, Category = "InovaActions", Message = MsgStrings.Login, Group = Group.Audit, Severity = Severity.Info, Status = Status.StatusQuo, RelatedObjectKind = InovaActionsDefinition.InovaActionsKind });
            messages.Add(_id2, new LogMessage() { Id = _id2, Category = "InovaActions", Message = MsgStrings.InitialMsg, Group = Group.Audit, Severity = Severity.Info, Status = Status.StatusQuo, RelatedObjectKind = InovaActionsDefinition.InovaActionsKind });
            return messages;
        }
       
        internal static void WriteLog(Item userItem)
        {
            try
            {

                Dictionary<string, string> parms = new Dictionary<string, string>();
                // Filling for the {c1} part of the message
                parms["c1"] = "logged";

                //VideoOS.Platform.Log.LogClient.Instance.NewEntry(_myApplication, _myComponent, _id1, userItem, parms);
                VideoOS.Platform.Log.LogClient.Instance.AuditEntry(_myApplication, _myComponent, _id1, userItem, parms, PermissionState.Granted);
                EnvironmentManager.Instance.Log(false, "InovaActions", $"A login entry inserted in audit logs for the user {userItem.Name}", null);
            }
            catch (Exception ex)
            {
                EnvironmentManager.Instance.Log(true, "InovaActions", $"Failed to insert a log entry- {ex}", null);
            }

        }

        internal static void InitializeAuditLogs(Item userItem)
        {
            try
            {

                Dictionary<string, string> parms = new Dictionary<string, string>();
                // Filling for the {c1} part of the message
                parms["c1"] = "logging";

                VideoOS.Platform.Log.LogClient.Instance.NewEntry(_myApplication, _myComponent, _id2, userItem, parms);

            }
            catch (Exception ex)
            {
                EnvironmentManager.Instance.Log(true, "InovaActions", $"Failed to insert a log entry- {ex}", null);
            }

        }
    }
}
