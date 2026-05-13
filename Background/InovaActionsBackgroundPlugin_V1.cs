using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;

using System.Threading;

using InovaActions.Background.ActionMethod;
using InovaActions.Background.Model;
using VideoOS.Platform;
using VideoOS.Platform.Background;
using VideoOS.Platform.Client;
using VideoOS.Platform.ConfigurationItems;
using VideoOS.Platform.Messaging;
using System.Timers;

using VideoOS.Platform.Login;
using System.Collections.ObjectModel;


namespace InovaActions.Background
{
    public class InovaActionsBackgroundPlugin_V1 : BackgroundPlugin
    {
        private bool _stop = false;
        private Thread _thread;
        public MessageCommunication messageCommunication;
        private object _messageObjectRef;
        private ConcurrentDictionary<string, (string userId, string userName, DateTime LastSeen, int MissCount)>
           _userHeartbeatsDic = null;
        // Heartbeat timeout and retry
        private readonly TimeSpan _heartbeatTimeout = TimeSpan.FromSeconds(65);  // expected every 60s
        private const int _maxMissCount = 2;  // allow 2 missed intervals before triggering
        private object _whoIsOnlineRef;
        private object _newEndPointRef;
        private object _removedEndPointRef;
        private readonly object _syncLock = new object();

        private readonly Dictionary<string, EndPointIdentityData> _onlineUserCache =
            new Dictionary<string, EndPointIdentityData>(StringComparer.OrdinalIgnoreCase);

        private readonly TimeSpan _logoutDelay = TimeSpan.FromSeconds(15);
        private TimeSpan _syncInterval = TimeSpan.FromSeconds(10);
        private System.Threading.Timer _syncTimer;
        private bool _isFirstSnapshot = true;

        private Thread _whoIsOnlineThread;
        private volatile bool _whoThreadStop = false;

        private readonly TimeSpan _whoPollInterval = TimeSpan.FromSeconds(5);
        private readonly TimeSpan _logoutGrace = TimeSpan.FromSeconds(15);
        private const int _missThreshold = 2;

        private readonly TimeSpan _minLogoutDelay = TimeSpan.FromSeconds(10);  // prevent false logout

        private readonly Dictionary<string, DateTime> _lastLoginTimes =
            new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);

        private class EndpointInfo
        {
            public EndPointIdentityData Data;
            public DateTime FirstSeenUtc;
            public DateTime LastSeenUtc;
            public int MissCount;
        }

        private readonly Dictionary<string, EndpointInfo> _endpointCache =
            new Dictionary<string, EndpointInfo>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Gets the unique id identifying this plugin component
        /// </summary>
        public override Guid Id
        {
            get { return InovaActionsDefinition.InovaActionsBackgroundPlugin; }
        }

        /// <summary>
        /// The name of this background plugin
        /// </summary>
        public override String Name
        {
            get { return "InovaActions BackgroundPlugin"; }
        }

        /// <summary>
        /// Called by the Environment when the user has logged in.
        /// </summary>
        public override void Init()
        {

            _userHeartbeatsDic = new ConcurrentDictionary<string, (string, string, DateTime, int)>();

            MessageCommunicationManager.Start(EnvironmentManager.Instance.MasterSite.ServerId);
            messageCommunication = MessageCommunicationManager.Get(EnvironmentManager.Instance.MasterSite.ServerId);

            // Register filters

            MessageCommunicationManager.Start(EnvironmentManager.Instance.MasterSite.ServerId);
            messageCommunication = MessageCommunicationManager.Get(EnvironmentManager.Instance.MasterSite.ServerId);

            // LOGIN handler
            _newEndPointRef = messageCommunication.RegisterCommunicationFilter(
                NewEndPointHandler,
                new CommunicationIdFilter(MessageCommunication.NewEndPointIndication)
            );

            // LOGOUT handler
            _removedEndPointRef = messageCommunication.RegisterCommunicationFilter(
                EndPointRemovedHandler,
                new CommunicationIdFilter("EndPointRemovedIndication")
            );

            // Periodic sync (fallback)
            _whoIsOnlineRef = messageCommunication.RegisterCommunicationFilter(
                WhoAreOnlineResponseHandler,
                new CommunicationIdFilter(MessageCommunication.WhoAreOnlineResponse)
            );

            _syncTimer = new System.Threading.Timer(SyncOnlineUsers, null, _syncInterval, _syncInterval);

            // Initial snapshot
            if (messageCommunication.IsConnected)
            {
                messageCommunication.TransmitMessage(
                    new Message(MessageCommunication.WhoAreOnlineRequest), null, null, null);
            }

            StartWhoIsOnlinePolling();

            EnvironmentManager.Instance.Log(false, "InovaActions", "Background plugin initialized");

            _stop = false;
            _thread = new Thread(new ThreadStart(Run));
            _thread.Name = "InovaActions Background Thread";
            _thread.Start();


        }

        private void SyncOnlineUsers(object state)
        {
            if (!messageCommunication.IsConnected) return;

            messageCommunication.TransmitMessage(
                new Message(MessageCommunication.WhoAreOnlineRequest), null, null, null
            );
        }

        private string GetEndpointId(EndPointIdentityData d)
        {
            try
            {
                if (d?.EndPointFQID != null)
                {
                    var id = d.EndPointFQID.ObjectIdString;
                    if (!string.IsNullOrEmpty(id)) return id;
                }
            }
            catch { }
            return d?.IdentityName;
        }

        private void StartWhoIsOnlinePolling()
        {
            _whoThreadStop = false;
            _whoIsOnlineThread = new Thread(PollWhoIsOnlineLoop)
            {
                Name = "InovaActions WhoIsOnline Poller",
                IsBackground = true
            };
            _whoIsOnlineThread.Start();
        }

        private void StopWhoIsOnlinePolling()
        {
            _whoThreadStop = true;
            try
            {
                if (_whoIsOnlineThread != null && _whoIsOnlineThread.IsAlive)
                {
                    _whoIsOnlineThread.Join(2000);
                }
            }
            catch { }
        }

        private void PollWhoIsOnlineLoop()
        {
            while (!_whoThreadStop)
            {
                try
                {
                    if (messageCommunication != null && messageCommunication.IsConnected)
                    {
                        messageCommunication.TransmitMessage(
                            new Message(MessageCommunication.WhoAreOnlineRequest), null, null, null);
                    }
                }
                catch (Exception ex)
                {
                    EnvironmentManager.Instance.Log(true, "InovaActions",
                        "WhoIsOnlineRequest failed: " + ex.Message);
                }

                Thread.Sleep((int)_whoPollInterval.TotalMilliseconds);
            }
        }
        private object WhoAreOnlineResponseHandler(Message message, FQID dest, FQID source)
        {
            try
            {
                if (message == null) return null;
                var collection = message.Data as Collection<EndPointIdentityData>;
                if (collection == null) return null;

                var current = new Dictionary<string, EndPointIdentityData>(StringComparer.OrdinalIgnoreCase);
                foreach (EndPointIdentityData d in collection)
                {
                    var id = GetEndpointId(d);
                    if (string.IsNullOrEmpty(id)) id = d.IdentityName ?? Guid.NewGuid().ToString();
                    current[id] = d;
                }

                var now = DateTime.UtcNow;

                lock (_syncLock)
                {
                    foreach (var kv in current)
                    {
                        var id = kv.Key;
                        var d = kv.Value;
                        if (!_endpointCache.TryGetValue(id, out var info))
                        {
                            info = new EndpointInfo
                            {
                                Data = d,
                                FirstSeenUtc = now,
                                LastSeenUtc = now,
                                MissCount = 0
                            };
                            _endpointCache[id] = info;
                            FireUserLoginEvent(d);
                            EnvironmentManager.Instance.Log(false, "InovaActions",
                                $"[LOGIN] WhoAreOnline detected new endpoint {d.IdentityName}");
                        }
                        else
                        {
                            info.Data = d;
                            info.LastSeenUtc = now;
                            info.MissCount = 0;
                        }
                    }

                    var keys = _endpointCache.Keys.ToList();
                    foreach (var id in keys)
                    {
                        if (!current.ContainsKey(id))
                        {
                            if (_endpointCache.TryGetValue(id, out var info))
                            {
                                info.MissCount += 1;
                                var age = now - info.FirstSeenUtc;
                                if (info.MissCount >= _missThreshold && age >= _logoutGrace)
                                {
                                    FireUserLogoutEvent(info.Data);
                                    EnvironmentManager.Instance.Log(false, "InovaActions",
                                        $"[LOGOUT] Detected for {info.Data.IdentityName} after {info.MissCount} misses");
                                    _endpointCache.Remove(id);
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                EnvironmentManager.Instance.Log(true, "InovaActions",
                    "WhoAreOnlineResponseHandler error: " + ex.Message);
            }
            return null;
        }


        // ===============================================
        // NEW ENDPOINT INDICATION — new user logged in
        // ===============================================
        private object NewEndPointHandler(Message message, FQID dest, FQID source)
        {
            try
            {
                var userData = message?.Data as EndPointIdentityData;
                if (userData == null) return null;

                var id = GetEndpointId(userData);
                var now = DateTime.UtcNow;

                lock (_syncLock)
                {
                    if (!_endpointCache.ContainsKey(id))
                    {
                        _endpointCache[id] = new EndpointInfo
                        {
                            Data = userData,
                            FirstSeenUtc = now,
                            LastSeenUtc = now,
                            MissCount = 0
                        };

                        FireUserLoginEvent(userData);
                        EnvironmentManager.Instance.Log(false, "InovaActions",
                            $"[LOGIN] NewEndPointHandler fired for {userData.IdentityName}");
                    }
                }
            }
            catch (Exception ex)
            {
                EnvironmentManager.Instance.Log(true, "InovaActions",
                    "NewEndPointHandler error: " + ex.Message);
            }
            return null;
        }


        // ===============================================
        // ENDPOINT TABLE CHANGED — user logged out/disconnected
        // ===============================================
        private object EndPointRemovedHandler(Message message, FQID dest, FQID source)
        {
            try
            {
                if (message?.Data is EndPointIdentityData userData)
                {
                    var endpointId = GetEndpointId(userData);

                    lock (_syncLock)
                    {
                        _endpointCache.Remove(endpointId);
                    }

                    FireUserLogoutEvent(userData);
                    EnvironmentManager.Instance.Log(false, "InovaActions",
                        $"[LOGOUT] Immediate EndPointRemovedHandler fired for {userData.IdentityName}");
                }
            }
            catch (Exception ex)
            {
                EnvironmentManager.Instance.Log(true, "InovaActions",
                    "Error processing EndPointRemovedEvent: " + ex.Message);
            }
            return null;
        }

        // ===============================================
        // FIRE LOGIN EVENT
        // ===============================================
        private void FireUserLoginEvent(EndPointIdentityData userData)
        {
            try
            {
                _lastLoginTimes[userData.IdentityName] = DateTime.UtcNow; // track login time

                string userName = userData.IdentityName.Contains("\\")
                    ? userData.IdentityName.Split('\\')[1]
                    : userData.IdentityName;

                UserModel user = new UserModel
                {
                    userName = userName,
                    fullyQualifiedUserName = userData.IdentityName,
                    userId = userData.IdentityName,
                    applicationName = userData.EndPointFQID?.ServerId?.ServerType.ToString() ?? "Unknown",
                    userActionType = InovaActionsDefinition.UserSessionEventType.LoggedIn
                };

                var userItem = Helper.getBasicUserList()
                    .FirstOrDefault(i => i.Name.Equals(user.userName, StringComparison.OrdinalIgnoreCase));

                if (userItem != null)
                {
                    EventPublisher.PublishEvent(user, userItem);
                    EnvironmentManager.Instance.Log(false, "InovaActions",
                        $"[LOGIN] Event published for user: {user.userName} ({user.applicationName})");
                }
            }
            catch (Exception ex)
            {
                EnvironmentManager.Instance.Log(true, "InovaActions",
                    $"Error firing login event: {ex.Message}");
            }
        }

        private void FireUserLogoutEvent(EndPointIdentityData userData)
        {
            string userName = userData.IdentityName.Contains("\\")
                ? userData.IdentityName.Split('\\')[1]
                : userData.IdentityName;

            UserModel user = new UserModel
            {
                userName = userName,
                fullyQualifiedUserName = userData.IdentityName,
                userId = userData.IdentityName,
                applicationName = userData.EndPointFQID?.ServerId?.ServerType.ToString() ?? "Unknown",
                userActionType = InovaActionsDefinition.UserSessionEventType.LoggedOut
            };

            var userItem = Helper.getBasicUserList()
                .FirstOrDefault(i => i.Name.Equals(user.userName, StringComparison.OrdinalIgnoreCase));

            if (userItem != null)
            {
                EventPublisher.PublishEvent(user, userItem);
                EnvironmentManager.Instance.Log(false, "InovaActions",
                    $"[LOGOUT] Event published for user: {user.userName}");
            }
        }


        private object OnRecievedIsLive(Message message, FQID sender, FQID RelatedSource)
        {
            EnvironmentManager.Instance.Log(false, "InovaActions", "User heartbeat message recieved", null);
            UserHeartbeatMessage userData = message.Data as UserHeartbeatMessage;

            if (userData != null)
            {
                _userHeartbeatsDic[userData.userId] = (userData.userId, userData.userName, userData.lastHeartbeat, 0);
                EnvironmentManager.Instance.Log(false, "InovaActions", $"User heartbeat message recieved for {userData.userName}", null);
                return null;
            }

            return null;
        }


        /// <summary>
        /// Called by the Environment when the user log's out.
        /// You should close all remote sessions and flush cache information, as the
        /// user might logon to another server next time.
        /// </summary>
        public override void Close()
        {
            _stop = true;
            //messageCommunication.UnRegisterCommunicationFilter(_messageObjectRef);
            //EnvironmentManager.Instance.Log(false, "InovaActions", "Background plugin closed.");
            //try
            //{
            //    if (messageCommunication != null)
            //    {
            //        if (_whoIsOnlineRef != null) messageCommunication.UnRegisterCommunicationFilter(_whoIsOnlineRef);
            //        if (_newEndPointRef != null) messageCommunication.UnRegisterCommunicationFilter(_newEndPointRef);
            //        if (_removedEndPointRef != null) messageCommunication.UnRegisterCommunicationFilter(_removedEndPointRef);
            //    }
            //}
            //catch (Exception ex)
            //{
            //    EnvironmentManager.Instance.Log(true, "InovaActions", $"Close failed: {ex.Message}");
            //}
            StopWhoIsOnlinePolling();
        }

        /// <summary>
        /// Define in what Environments the current background task should be started.
        /// </summary>
        public override List<EnvironmentType> TargetEnvironments
        {
            get { return new List<EnvironmentType>() { EnvironmentType.Service }; } // Default will run in the Event Server
        }


        /// <summary>
        /// the thread doing the work
        /// </summary>
        private void Run()
        {
            EnvironmentManager.Instance.Log(false, "InovaActions background thread", "Now starting...", null);


            while (!_stop)
            {
                if (EnvironmentManager.Instance != null && EnvironmentManager.Instance.EnvironmentType == EnvironmentType.Service)
                {
                    CheckUserIsLive();
                    Helper.CreateBasicUser();

                }
                Thread.Sleep(10000);
            }

            EnvironmentManager.Instance.Log(false, "InovaActions background thread", "Now stopping...", null);
            _thread = null;
        }

        private void CheckUserIsLive()
        {


            EnvironmentManager.Instance.Log(false, "InovaActions background thread", $"Enty count in dictionary: {_userHeartbeatsDic.Count}", null);

            try
            {
                EnvironmentManager.Instance.Log(false, "InovaActions background thread", "Refreshing data from server", null);
                Configuration.Instance.RefreshConfiguration(InovaActionsDefinition.InovaActionsKind);
                List<Item> userList = Helper.getBasicUserList();

                DateTime now = DateTime.UtcNow.AddHours(1);
                foreach (var kvp in _userHeartbeatsDic.ToList())
                {

                    string userId = kvp.Key;
                    var entry = kvp.Value;

                    EnvironmentManager.Instance.Log(false, "InovaActions background thread", $"User Name:{entry.userName}, Id: {entry.userId}", null);
                    Item userItem = userList.FirstOrDefault(i => i.Name == entry.userName);


                    EnvironmentManager.Instance.Log(false, "InovaActions background thread", $"User current state is {userItem.Properties["CurrentState"].ToString()}", null);
                    // Skip users explicitly logged out (CurrentState = logout)
                    if (userItem.Properties.ContainsKey("CurrentState") && userItem.Properties["CurrentState"].ToString() == "1")
                    {
                        // remove from dictionary and save user with logged off state
                        _userHeartbeatsDic.TryRemove(userId, out var removedUserEntry);
                        EnvironmentManager.Instance.Log(false, "InovaActions background thread", $"User {removedUserEntry.userName} has looged out, so user is being removed from dictionary", null);
                        continue;
                    }
                    double secondsSinceLast = (now - entry.LastSeen).TotalSeconds;
                    if (secondsSinceLast > _heartbeatTimeout.TotalSeconds)
                    {
                        int missCount = entry.MissCount + 1;

                        if (missCount > _maxMissCount)
                        {
                            EnvironmentManager.Instance.Log(true, "InovaActions",
                                $"The user with ID {entry.userId} and name {entry.userName} is offline (last seen {entry.LastSeen:HH:mm:ss}).");

                            // Optionally trigger event here
                            EventPublisher.PublishEvent(userItem);

                            // Reset miss count after raising event
                            _userHeartbeatsDic[userId] = (entry.userId, entry.userName, entry.LastSeen, 0);
                        }
                        else
                        {
                            _userHeartbeatsDic[userId] = (entry.userId, entry.userName, entry.LastSeen, missCount);
                            EnvironmentManager.Instance.Log(false, "InovaActions", $"Missed heartbeat count {missCount}x for the user {entry.userName} ({userId}).");
                        }
                    }

                    EnvironmentManager.Instance.Log(false, "InovaActions background thread", $"User {entry.userName} is alive received at  {entry.LastSeen} ", null);
                }
            }
            catch (Exception ex)
            {
                EnvironmentManager.Instance.Log(false, "InovaActions", $"Failed to check user heartbeat, Exception: {ex.Message}");
            }
        }
    }
}
