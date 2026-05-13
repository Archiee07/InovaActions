using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Remoting.Messaging;
using System.Threading;
using System.Windows.Documents;
using System.Xml;
using InovaActions.Admin;
using InovaActions.Background.ActionMethod;
using InovaActions.Background.Model;
using VideoOS.Platform;
using VideoOS.Platform.Background;
using VideoOS.Platform.Client;
using VideoOS.Platform.ConfigurationItems;
using VideoOS.Platform.Messaging;
using VideoOS.Platform.Log;
using InovaActions.Background.Shared;
using Message = VideoOS.Platform.Messaging.Message;
using VideoOS.Platform.EventsData;
using VideoOS.Platform.Data;
using System.ComponentModel;
using System.Net;

namespace InovaActions.Background
{
    /// <summary>
    /// A background plugin will be started during application start and be running until the user logs off or application terminates.<br/>
    /// The Environment will call the methods Init() and Close() when the user login and logout, 
    /// so the background task can flush any cached information.<br/>
    /// The base class implementation of the LoadProperties can get a set of configuration, 
    /// e.g. the configuration saved by the Options Dialog in the Smart Client or a configuration set saved in one of the administrators.  
    /// Identification of which configuration to get is done via the GUID.<br/>
    /// The SaveProperties method can be used if updating of configuration is relevant.
    /// <br/>
    /// The configuration is stored on the server the application is logged into, and should be refreshed when the ApplicationLoggedOn method is called.
    /// Configuration can be user private or shared with all users.<br/>
    /// <br/>
    /// This plugin could be listening to the Message with MessageId == Server.ConfigurationChangedIndication to when when to reload its configuration.  
    /// This event is send by the environment within 60 second after the administrator has changed the configuration.
    /// </summary>
    public class InovaActionsBackgroundPlugin : BackgroundPlugin
    {
        private bool _stop = false;
        private static bool _IsPollingStarted = false;
        private static object _regLicenseReceiver, _bobj1;
        private static AuditLogPollingService _auditLogPollingService = null;
        private Thread _thread;
        public MessageCommunication _messageCommunication;
        private object _messageObjectRef, _messageObjectRef1, _messageObjectRef2, _messageObjectRef3, _messageObjectRef4;
        private ConcurrentDictionary<string, (string userId, string userName, DateTime LastSeen, int MissCount)>
           _userHeartbeatsDic = null;
        // Heartbeat timeout and retry
        private readonly TimeSpan _heartbeatTimeout = TimeSpan.FromSeconds(65);  // expected every 60s
        private const int _maxMissCount = 2;  // allow 2 missed intervals before triggering
        private DateTime ExpiryDateCheck = DateTime.UtcNow;
        // for reading logs
        private ConcurrentDictionary<string, (string userName, DateTime LastLogin, DateTime LastSeen, string AppName)>
         _onlineUsersDic = null;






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
            // Start the communication manager
            MessageCommunicationManager.Start(EnvironmentManager.Instance.MasterSite.ServerId);
            // get message commuinication class instance that communicate with server
            _messageCommunication = MessageCommunicationManager.Get(EnvironmentManager.Instance.MasterSite.ServerId);

            //_bobj1 = _messageCommunication.RegisterCommunicationFilter(NewLicense, new CommunicationIdFilter(CustomMessageIds.LicenseUpdated), null, EndPointType.Any);
            //_messageObjectRef = _messageCommunication.RegisterCommunicationFilter(NewLicense, new CommunicationIdFilter(MessageId.Server.NewEventIndication));

            _auditLogPollingService = new AuditLogPollingService();
            _userHeartbeatsDic = new ConcurrentDictionary<string, (string, string, DateTime, int)>();



            // start polling
            if (EnvironmentManager.Instance != null && EnvironmentManager.Instance.EnvironmentType == EnvironmentType.Service)
            {
                // ---------start audit logs----------------
                if (!Helper.IsLicenseExpired())
                {

                    _auditLogPollingService.Start();
                    _IsPollingStarted = true;

                    EnvironmentManager.Instance.Log(false, "InovaActions", "Audit logs polling is initialized...", null);
                }
                else
                {
                    _IsPollingStarted = false;
                    EnvironmentManager.Instance.Log(false, "InovaActions", "License is not yet activated or expired", null);
                }

            }
            _stop = false;
            _thread = new Thread(new ThreadStart(Run));
            _thread.Name = "InovaActions Background Thread";
            _thread.Start();

        }



        private object EndPointTableChangedHandler(Message message, FQID dest, FQID source)
        {
            try
            {
                // EndPointIdentityData userDara = message.Data as EndPointIdentityData;

                EnvironmentManager.Instance.Log(false, "InovaActions", $"EndPoint Table Changed noticed", null);
                _messageCommunication.TransmitMessage(new Message(MessageCommunication.WhoAreOnlineRequest), null, null, null);
                //EnvironmentManager.Instance.Log(false, "InovaActions", $"Connection interruption is observed for the user: {userDara.IdentityName}", null);
            }
            catch (Exception ex)
            {
                EnvironmentManager.Instance.Log(true, "InovaActions", $"Failed while sending WhoAreOnlineRequest request from EndPointTableChangedHandler, {ex}", null);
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
            _messageCommunication.UnRegisterCommunicationFilter(_messageObjectRef);
            _messageCommunication.UnRegisterCommunicationFilter(_messageObjectRef1);
            _messageCommunication.UnRegisterCommunicationFilter(_messageObjectRef2);
            _messageCommunication.UnRegisterCommunicationFilter(_messageObjectRef3);
            _messageCommunication.UnRegisterCommunicationFilter(_messageObjectRef4);
            EnvironmentManager.Instance.UnRegisterReceiver(_regLicenseReceiver);
            _messageCommunication.UnRegisterCommunicationFilter(_bobj1);
            EnvironmentManager.Instance.Log(false, "InovaActions", "Background plugin closed.");
        }

        /// <summary>
        /// Define in what Environments the current background task should be started.
        /// </summary>
        public override List<EnvironmentType> TargetEnvironments
        {
            get
            {
                return new List<EnvironmentType>() { EnvironmentType.Service };
            } // Default will run in the Event Server
        }

        /// <summary>
        /// the thread doing the work
        /// </summary>
        private void Run()
        {
            EnvironmentManager.Instance.Log(false, "InovaActions background thread", "Now starting...", null);

            while (!_stop)
            {
                ResetPolling();
                Thread.Sleep(300000);
            }

            EnvironmentManager.Instance.Log(false, "InovaActions background thread", "Now stopping...", null);
            _thread = null;

        }
        internal void startPolling()
        {
            try
            {
                if (EnvironmentManager.Instance != null && EnvironmentManager.Instance.EnvironmentType == EnvironmentType.Service)
                {
                    bool isExpired = Helper.IsLicenseExpired();
                    bool isExpired = ValidateLicense();

                    if (isExpired && _IsPollingStarted)
                    {
                        _auditLogPollingService.Stop();
                        _IsPollingStarted = false;
                        EnvironmentManager.Instance.Log(false, "InovaActions", "Invalid license or it is expired! Polling has stopped", null);
                    }
                    else
                    {
                        if (!isExpired && !_IsPollingStarted)
                        {

                            _auditLogPollingService.Start();
                            _IsPollingStarted = true;
                            EnvironmentManager.Instance.Log(false, "InovaActions", "Audit logs polling restarted", null);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                EnvironmentManager.Instance.Log(true, "InovaActions", $"Background license monitor error, {ex}", null);
            }
        }
        private static bool IsLicenseExpired()
        {
            try
            {
                if (EnvironmentManager.Instance == null ||
                    EnvironmentManager.Instance.EnvironmentType != EnvironmentType.Service)
                    return false;

                var licenseItem = Helper.getLicenseItem();
                if (licenseItem == null)
                    return false;

                if (!licenseItem.Properties.ContainsKey("expiry") ||
                    !licenseItem.Properties.ContainsKey("counter"))
                    return false;

                if (!DateTime.TryParse(licenseItem.Properties["expiry"]?.ToString(), out var exDate) ||
                    !int.TryParse(licenseItem.Properties["counter"]?.ToString(), out var counter))
                    return false;

                // optional: ignore "never expires" sentinel
                if (exDate.Year == 9999)
                    return true;

                return exDate.Date < DateTime.UtcNow.Date && counter < 1;
            }
            catch (Exception ex)
            {
                EnvironmentManager.Instance.Log(
                    true,
                    "InovaActions",
                    $"bgClass Failed while validating license: {ex.Message}");
                return false;
            }
        }

        private static void ResetPolling()
        {
            try
            {

                if (EnvironmentManager.Instance != null && EnvironmentManager.Instance.EnvironmentType == EnvironmentType.Service)
                {

                    //bool isExpired = Helper.IsLicenseExpired();

                    if (LicenseState.LastExpiryDate.HasValue && LicenseState.LastExpiryDate.Value < DateTime.UtcNow)
                    {
                        _auditLogPollingService.Stop();
                        _IsPollingStarted = false;
                        EnvironmentManager.Instance.Log(false, "InovaActions", "bgClass Invalid license or it is expired! Polling has stopped", null);
                    }

                    //EnvironmentManager.Instance.Log(false, "InovaActions", $"bgClass License checks completed", null);
                }

            }
            catch (Exception ex)
            {
                EnvironmentManager.Instance.Log(true, "InovaActions", $"bgClass Failed while validating license: {ex.Message}");
            }
        }
    }
}
