using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Runtime.Remoting.Messaging;
using System.Text;
using System.Threading;
using VideoOS.Platform;
using VideoOS.Platform.ConfigurationItems;
using VideoOS.Platform.Messaging;
using InovaActions.Background.Model;

namespace InovaActions.Background.ActionMethod
{
    public class UserHeartbeat
    {

        private Timer _pollTimer;
        UserHeartbeatMessage _heartbeatMessageData = null;
        private MessageCommunication _messageCommunication;
        private object _messageObjectRef;
        InovaActionsBackgroundPlugin _bgp = null;

        // Beatbeat interval
        private readonly TimeSpan _pollInterval = TimeSpan.FromMinutes(1);


        public UserHeartbeat(UserModel user, Item userItem)
        {
            if (user == null || userItem == null) return;

            _bgp = new InovaActionsBackgroundPlugin();
            _bgp.Init();
            _heartbeatMessageData = new UserHeartbeatMessage();

            _heartbeatMessageData.userId = user.userId;
            _heartbeatMessageData.userName = user.userName;
            _heartbeatMessageData.userFQID = userItem.FQID;
            _heartbeatMessageData.lastHeartbeat = DateTime.UtcNow.AddHours(1);

            // Start periodic sending of IsLive to the server
            _pollTimer = new Timer(IsLive, null, TimeSpan.Zero, _pollInterval);

            EnvironmentManager.Instance.Log(false, "InovaActions", "Plugin initialized.");
        }
        public void SartUserHeartbeat()
        {
            if (_heartbeatMessageData == null) return;

            // Start periodic sending of IsLive to the server
            _pollTimer = new Timer(IsLive, null, TimeSpan.Zero, _pollInterval);

            EnvironmentManager.Instance.Log(false, "InovaActions", "Plugin initialized.");
        }

        private void IsLive(object state)
        {
            try
            {
                _heartbeatMessageData.lastHeartbeat = DateTime.UtcNow.AddHours(1);
                Message heartbeatMessage = new Message(InovaActionsDefinition.UserHeartbeatMessageId)
                {
                    Data = _heartbeatMessageData
                };

                _bgp._messageCommunication.TransmitMessage(heartbeatMessage, null, null, null);
                EnvironmentManager.Instance.Log(false, "InovaActions", "User heatbeat message sent to server");

            }
            catch (Exception ex)
            {
                EnvironmentManager.Instance.Log(true, "InovaActions", $"Failed to sent the user heatbeat to server: {ex.Message}");
            }
        }

    }
}
