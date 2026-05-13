using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using static InovaActions.InovaActionsDefinition;
using VideoOS.Platform.Data;
using VideoOS.Platform.Messaging;
using VideoOS.Platform;
using InovaActions.Background.Model;
using System.Diagnostics.Eventing.Reader;
using InovaActions.Admin;
using System.Xml.Linq;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.StartPanel;
using VideoOS.Platform.EventsAndState;
using System.Threading;

namespace InovaActions.Background.ActionMethod
{
    public static class EventPublisher
    {
        private static Timer _pollTimer;
        private static Item _currentUser = null;
        // Polling interval
        private readonly static TimeSpan _pollInterval = TimeSpan.FromMinutes(1);

        // for login/logout
        public static void PublishEvent(UserModel user, Item userItem)
        {
            if (user == null || userItem == null)
                return;

            try
            {

                // Create EventHeader first
                EventHeader header = new EventHeader()
                {
                    ID = Guid.NewGuid(),
                    Class = "Analyitcs",
                    Type = "InovaActions",
                    Timestamp = DateTime.UtcNow,
                    Source = new EventSource()
                    {
                        FQID = userItem.FQID, // Must match registered InovaActionsDefinition.InovaActionsKind
                        Name = userItem.Name
                    }


                };

                // Fill event details based on action
                switch (user.userActionType)
                {
                    case UserSessionEventType.LoggedIn:
                        header.Message = InovaActions.Admin.InovaActionsItemManager.LoggedInEN;
                        header.MessageId = InovaActions.Admin.InovaActionsItemManager.EventIdLoginDetectedEN;
                        header.Name = $"{user.userName} - {InovaActions.Admin.InovaActionsItemManager.LoggedInEN}";
                        break;

                    case UserSessionEventType.LoggedOut:
                        header.Message = InovaActions.Admin.InovaActionsItemManager.LoggedOutEN;
                        header.MessageId = InovaActions.Admin.InovaActionsItemManager.EventIdLogoutDetectedEN;
                        header.Name = InovaActions.Admin.InovaActionsItemManager.LoggedOutEN;
                        break;

                    case UserSessionEventType.SessionTimedOut:
                        header.Message = InovaActions.Admin.InovaActionsItemManager.SessionTimedOutEN;
                        header.MessageId = InovaActions.Admin.InovaActionsItemManager.EventIdSessionTimeoutDetectedEN;
                        header.Name = InovaActions.Admin.InovaActionsItemManager.SessionTimedOutEN;
                        break;

                    case UserSessionEventType.ConnectionLost:
                        header.Message = InovaActions.Admin.InovaActionsItemManager.ConnectionLostEN;
                        header.MessageId = InovaActions.Admin.InovaActionsItemManager.EventIdConnectLostDetectedEN;
                        header.Name = InovaActions.Admin.InovaActionsItemManager.ConnectionLostEN;
                        break;

                    case UserSessionEventType.ConnectionRestored:
                        header.Message = InovaActions.Admin.InovaActionsItemManager.ConnectionRestoredEN;
                        header.MessageId = InovaActions.Admin.InovaActionsItemManager.EventIdConnectRestoredDetectedEN;
                        header.Name = InovaActions.Admin.InovaActionsItemManager.ConnectionRestoredEN;
                        break;

                    default:
                        break;
                }


                // Now create AnalyticsEvent and attach header
                AnalyticsEvent EventData = new AnalyticsEvent()
                {
                    EventHeader = header
                };

                // Send event to Milestone
                EnvironmentManager.Instance.SendMessage(
                    new Message(MessageId.Server.NewEventCommand) { Data = EventData });

                EnvironmentManager.Instance.Log(false, "InovaActions",
                    $"An {user.userActionType.ToString()} for the user {user.userName} has been published");
            }
            catch (Exception ex)
            {
                EnvironmentManager.Instance.Log(false, "InovaActions",
                    $"Failed to publish {user.userActionType.ToString()}, Exception: {ex.Message}");
            }
        }

        // for network connection lost/restore
        public static void PublishEvent(Item userItem, bool IsConnectLost)
        {
            if (userItem == null)
            {
                EnvironmentManager.Instance.Log(false, "InovaActions background thread", "userItem is NULL", null);
                return;
            }

            try
            {
                EventHeader header = new EventHeader()
                {
                    ID = Guid.NewGuid(),
                    Class = "Analyitcs",
                    Type = "InovaActions",
                    Timestamp = DateTime.UtcNow,
                    Source = new EventSource()
                    {
                        FQID = userItem.FQID, // Must match registered InovaActionsDefinition.InovaActionsKind
                        Name = userItem.Name
                    }

                };
                if (IsConnectLost)
                {
                    header.Message = InovaActions.Admin.InovaActionsItemManager.ConnectionLostEN;
                    header.MessageId = InovaActions.Admin.InovaActionsItemManager.EventIdConnectLostDetectedEN;
                    header.Name = InovaActions.Admin.InovaActionsItemManager.ConnectionLostEN;
                }
                else
                {
                    header.Message = InovaActions.Admin.InovaActionsItemManager.ConnectionRestoredEN;
                    header.MessageId = InovaActions.Admin.InovaActionsItemManager.EventIdConnectRestoredDetectedEN;
                    header.Name = InovaActions.Admin.InovaActionsItemManager.ConnectionRestoredEN;
                }
                AnalyticsEvent EventData = new AnalyticsEvent
                {
                    EventHeader = header,
                };

                // Send event to Milestone
                EnvironmentManager.Instance.SendMessage(
                    new Message(MessageId.Server.NewEventCommand) { Data = EventData });

                // Logging for debugging
                EnvironmentManager.Instance.Log(false, "InovaActions", $"For the user {userItem.Name}, hearbeat event sent to server ");

            }
            catch (Exception ex)
            {
                EnvironmentManager.Instance.Log(false, "InovaActions",
                    $"Failed to sent the heabeat event for the user {userItem.Name}, {ex.Message}");
            }
        }

        public static void PublishUserSessionEvent(Item userItem, UserSessionEventType userSessionEventType, DateTime eventDate)
        {
            if (userItem == null)
            {
                EnvironmentManager.Instance.Log(false, "InovaActions background thread", "userItem is has NULL ref", null);
                return;
            }

            try
            {

                EventHeader header = new EventHeader()
                {
                    ID = Guid.NewGuid(),
                    Class = "Analyitcs",
                    Type = "InovaActions",
                    Timestamp = eventDate,
                    Message = InovaActions.Admin.InovaActionsItemManager.LoggedInEN,
                    MessageId = InovaActions.Admin.InovaActionsItemManager.EventIdLoginDetectedEN,
                    Name = $"{userItem.Name} - {InovaActions.Admin.InovaActionsItemManager.LoggedInEN}",
                    Source = new EventSource()
                    {
                        FQID = userItem.FQID, // Must match registered InovaActionsDefinition.InovaActionsKind
                        Name = userItem.Name
                    }

                };

                // Fill event details based on action
                switch (userSessionEventType)
                {
                    case UserSessionEventType.LoggedIn:
                        header.Message = InovaActions.Admin.InovaActionsItemManager.LoggedInEN;
                        header.MessageId = InovaActions.Admin.InovaActionsItemManager.EventIdLoginDetectedEN;
                        header.Name = $"{userItem.Name} - {InovaActions.Admin.InovaActionsItemManager.LoggedInEN}";
                        break;

                    case UserSessionEventType.LoggedOut:
                        header.Message = InovaActions.Admin.InovaActionsItemManager.LoggedOutEN;
                        header.MessageId = InovaActions.Admin.InovaActionsItemManager.EventIdLogoutDetectedEN;
                        header.Name = $"{userItem.Name} - {InovaActions.Admin.InovaActionsItemManager.LoggedOutEN}";
                        break;

                    case UserSessionEventType.SessionTimedOut:
                        header.Message = InovaActions.Admin.InovaActionsItemManager.SessionTimedOutEN;
                        header.MessageId = InovaActions.Admin.InovaActionsItemManager.EventIdSessionTimeoutDetectedEN;
                        header.Name = $"{userItem.Name} - {InovaActions.Admin.InovaActionsItemManager.SessionTimedOutEN}";
                        break;

                    case UserSessionEventType.ConnectionLost:
                        header.Message = InovaActions.Admin.InovaActionsItemManager.ConnectionLostEN;
                        header.MessageId = InovaActions.Admin.InovaActionsItemManager.EventIdConnectLostDetectedEN;
                        header.Name = $"{userItem.Name} - {InovaActions.Admin.InovaActionsItemManager.ConnectionLostEN}";
                        break;

                    case UserSessionEventType.ConnectionRestored:
                        header.Message = InovaActions.Admin.InovaActionsItemManager.ConnectionRestoredEN;
                        header.MessageId = InovaActions.Admin.InovaActionsItemManager.EventIdConnectRestoredDetectedEN;
                        header.Name = InovaActions.Admin.InovaActionsItemManager.ConnectionRestoredEN;
                        break;

                    default:
                        break;
                }

                AnalyticsEvent EventData = new AnalyticsEvent
                {
                    EventHeader = header,
                };

                // Send event to Milestone
                EnvironmentManager.Instance.SendMessage(
                    new Message(MessageId.Server.NewEventCommand) { Data = EventData });

            }
            catch (Exception ex)
            {
                EnvironmentManager.Instance.Log(false, "InovaActions",
                    $"Failed to sent the action event for the user {userItem.Name}, {ex.Message}");
            }
        }
    }
}
