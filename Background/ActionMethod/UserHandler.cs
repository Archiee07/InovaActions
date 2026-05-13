using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using VideoOS.Platform;
using VideoOS.Platform.Messaging;
using System.Threading;
using System.Collections.Concurrent;
using InovaActions.Background.Shared;
using System.Security.Cryptography.X509Certificates;
using System.Xml.Linq;
using VideoOS.Platform.Log;
using VideoOS.Platform.Data;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.StartPanel;
using System.Threading.Tasks;

namespace InovaActions.Background.ActionMethod
{
    internal static class UserHandler
    {
        private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(5);
        private static CancellationTokenSource _cts;
        private static Task _pollingTask;
        private static readonly object _lock = new object();

        public static void Start()
        {
            lock (_lock)
            {
                if (_pollingTask != null && !_pollingTask.IsCompleted)
                    return;

                _cts = new CancellationTokenSource();
                _pollingTask = Task.Run(() => PollLoopAsync(_cts.Token));
            }
        }

        //public static void Stop()
        //{
        //    lock (_lock)
        //    {
        //        _cts?.Cancel();
        //    }
        //}

        private static async Task PollLoopAsync(CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                try
                {
                    await Task.Delay(PollInterval, ct);
                    Helper.RefershBasicUser();  
                }
                catch (TaskCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    Console.WriteLine("Polling error in RefershBasicUser: " + ex.Message);
                }
            }
        }

        // on user login- trigger login event and add user to the dictionary
        //internal static object NewEndPointHandler(Message message, FQID dest, FQID source)
        //{
        //    EndPointIdentityData userIdentity = message.Data as EndPointIdentityData;
        //    if (userIdentity != null)
        //    {
        //        ProcessMessageData(userIdentity, InovaActionsDefinition.UserSessionEventType.LoggedIn, DateTime.UtcNow);
        //    }
        //    return null;
        //}

        //internal static object EndPointClosedHandler(Message message, FQID dest, FQID source)
        //{
        //    try
        //    {
        //        EnvironmentManager.Instance.Log(false, "InovaActions background thread", $"EndPointClosedHandler called", null);
        //        EndPointIdentityData userIdentity = message.Data as EndPointIdentityData;


        //        if (userIdentity != null)
        //        {
        //            ProcessMessageData(userIdentity, InovaActionsDefinition.UserSessionEventType.LoggedOut, DateTime.UtcNow);
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        EnvironmentManager.Instance.Log(true, "InovaActions", $"EndPointClosedHandler, {ex}", null);
        //    }
        //    return null;
        //}

        //private static void ProcessMessageData(EndPointIdentityData userIdentity, InovaActionsDefinition.UserSessionEventType eventType, DateTime eventDate)
        //{

        //    try
        //    {
        //        EnvironmentManager.Instance.Log(false, "InovaActions", $"NewEndPointIndication invoked", null);

        //        if (userIdentity.EndPointFQID.ServerId.ServerType.ToString() != "Service" && userIdentity.EndPointFQID.ServerId.ServerType.ToString() != "Administration")
        //        {
        //            string shortName = userIdentity.IdentityName;

        //            if (shortName.Contains("\\"))
        //                shortName = shortName.Split('\\')[1];

        //            //EnvironmentManager.Instance.Log(false, "InovaActions", $"User shortName: {shortName}", null);
        //            Configuration.Instance.RefreshConfiguration(InovaActionsDefinition.InovaActionsKind);
        //            List<Item> userList = Helper.getBasicUserList();
        //            if (userList.Count == 0)
        //            {
        //                //EnvironmentManager.Instance.Log(false, "InovaActions", $"getBasicUserList count: {userList.Count}", null);
        //                return;
        //            }
        //           // EnvironmentManager.Instance.Log(false, "InovaActions", $"getBasicUserList count: {userList.Count}", null);
        //            Item currentUserItem = userList.FirstOrDefault(i => i.Name.Equals(shortName, StringComparison.OrdinalIgnoreCase));
        //            //EnvironmentManager.Instance.Log(false, "InovaActions", $"currentUserItem name: {currentUserItem.Name}", null);
                  
        //            if (currentUserItem != null)
        //            {
                       
        //                LogResourceManager.WriteLog(currentUserItem);
                       

        //               // // publish a login event
        //               // if (UTIL.onlineUsersCacheDic.TryGetValue(shortName, out var user))
        //               // {
        //               //     EnvironmentManager.Instance.Log(false, "InovaActions UserHandler", $"The user {shortName} is already logged in at  {user.lastLogin:HH:mm:ss}", null);
        //               // }
        //               // else
        //               // {
        //               //     EventPublisher.PublishUserSessionEvent(currentUserItem, eventType, DateTime.UtcNow.AddHours(1));
        //               //     UTIL.onlineUsersCacheDic[shortName] = (shortName, eventDate);
        //               //     EnvironmentManager.Instance.Log(false, "InovaActions UserHandler",
        //               //$"Event '{eventType}' at {eventDate:HH:mm:ss} triggered for the user {shortName} at {DateTime.UtcNow.AddHours(1):HH:mm:ss}");
        //               // }

        //            }
        //            //else
        //            //    EnvironmentManager.Instance.Log(false, "InovaActions", $"User {shortName} not found under plugin basic user list", null);
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        EnvironmentManager.Instance.Log(true, "InovaActions", $"Failed while processing New/closed EndPoint Handler, {ex}", null);
        //    }
        //}

    }
}

