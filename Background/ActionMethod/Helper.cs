using InovaActions.Admin;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using VideoOS.Platform;
using VideoOS.Platform.ConfigurationItems;
using InovaActions.Background.Model;
using System.Xml.Linq;
using System.Windows.Forms;
using VideoOS.Platform.Login;
using VideoOS.Platform.Background;
using InovaActions.Background.Shared;

namespace InovaActions.Background.ActionMethod
{
    public static class Helper
    {

        public static void TrackUserSession(InovaActionsDefinition.UserSessionEventType eventType)
        {
            if (eventType == InovaActionsDefinition.UserSessionEventType.Unkown)
            {
                EnvironmentManager.Instance.Log(false, "InovaActions", "Unkown event");
                return;
            }

            if (EnvironmentManager.Instance.EnvironmentType == EnvironmentType.SmartClient)
            {
                try
                {
                    UserModel _currentUser = Helper.getCurrentUser();
                    List<Item> userList = Helper.getBasicUserList();
                    if (_currentUser == null || userList.Count == 0) return;

                    Item currentUserItem = userList.FirstOrDefault(i => i.Name == _currentUser.userName);
                    if (currentUserItem != null)
                    {
                        _currentUser.userActionType = eventType;
                        currentUserItem.Properties["CurrentState"] = ((int)eventType).ToString();
                        currentUserItem.Properties["LastSeen"] = System.DateTime.UtcNow.ToString();
                        //Configuration.Instance.SaveItemConfiguration(InovaActionsDefinition.InovaActionsPluginId, currentUserItem);
                        //EventServerControl.Instance.ItemStatusChanged(currentUserItem);
                        //EventPublisher.PublishEvent(_currentUser, currentUserItem);


                        // intialte heartbeat
                        if (eventType == InovaActionsDefinition.UserSessionEventType.LoggedIn)
                        {
                            // UserHeartbeat _userHeartbeat = new UserHeartbeat(_currentUser, currentUserItem);
                            // System.Threading.Thread.Sleep(5000);
                            //_userHeartbeat.SartUserHeartbeat();
                        }
                        EnvironmentManager.Instance.Log(false, "InovaActions", $"Event published for user Action: {currentUserItem.Properties["CurrentState"]} | Name: {_currentUser.userName}");
                    }

                    EnvironmentManager.Instance.Log(false, "InovaActions", $"Check-1: {currentUserItem.Properties["CurrentState"].ToString()} | Check-2: {((int)eventType).ToString()}");
                }
                catch (Exception ex)
                {
                    EnvironmentManager.Instance.Log(true, "InovaActions", $"Failed to get user login information: {ex.Message}");
                }
            }
        }

        public static List<Item> CreateBasicUser()
        {
            var items = new List<Item>();
            ManagementServer mgmtServer = null;

            try
            {
                // Try to connect using MasterSite (works in Event Server or background)
                try
                {
                    mgmtServer = new ManagementServer(EnvironmentManager.Instance.MasterSite.ServerId);
                }
                catch (Exception ex)
                {
                    EnvironmentManager.Instance.Log(true, "InovaActions",
                        $"Failed to connect via MasterSite: {ex.Message}");

                    // Fallback: via Configuration (works in Management Client)
                    var servers = Configuration.Instance.GetItemsByKind(Kind.Server);
                    if (servers?.Count > 0)
                        mgmtServer = new ManagementServer(servers[0].FQID);
                }

                if (mgmtServer == null)
                {
                    EnvironmentManager.Instance.Log(true, "InovaActions", "No valid Management Server found.");
                    return items;
                }

                // Get Basic Users
                var folder = mgmtServer.BasicUserFolder;
                if (folder?.BasicUsers == null || folder.BasicUsers.Count == 0)
                {
                    EnvironmentManager.Instance.Log(true, "InovaActions", "No Basic Users found under BasicUserFolder.");
                    return items;
                }

                // Process each Basic User
                foreach (var user in folder.BasicUsers)
                {

                    // create Item and add to list
                    var userItem = new Item(
                        new FQID(
                            EnvironmentManager.Instance.MasterSite.ServerId,
                            FolderType.No,
                            InovaActionsDefinition.InovaActionsKind)
                        {
                            ObjectId = Guid.NewGuid()
                        },
                        user.DisplayName)
                    {
                        Properties =
                            {
                                ["UserId"] = user.Id,
                                ["UserName"] = user.DisplayName,
                                ["IsBasicUser"] = "true",
                                ["ApplicationName"] = string.Empty,
                                ["CurrentState"] = string.Empty,
                                ["LastSeen"] = string.Empty
                            }
                    };

                    items.Add(userItem);
                    // end *** create Item and add to list


                    // Save or update configuration
                    var existingUser = GetUserItemById(user.Id);
                    if (existingUser == null)
                    {
                        Configuration.Instance.SaveItemConfiguration(
                            InovaActionsDefinition.InovaActionsPluginId, userItem);
                        EnvironmentManager.Instance.Log(false, "InovaActions", $"Created Basic User '{user.DisplayName}' in plugin.");
                    }
                    else if (existingUser.Name != user.DisplayName)
                    {
                        existingUser.Name = user.DisplayName;
                        Configuration.Instance.SaveItemConfiguration(InovaActionsDefinition.InovaActionsPluginId, existingUser);
                        EnvironmentManager.Instance.Log(false, "InovaActions", $"Basic User '{user.DisplayName}' item is updated.");
                    }
                }
            }
            catch (Exception ex)
            {
                EnvironmentManager.Instance.Log(true, "InovaActions", $"Failed to register basic users: {ex.Message}");
                return null;
            }

            return items;
        }
        public static void RefershBasicUser()
        {

            try
            {
                Configuration.Instance.RefreshConfiguration(InovaActionsDefinition.InovaActionsKind);
                var basucUserList_underMngmntServer = CreateBasicUser();
                var basucUserList_underPlugin = getBasicUserList();

                foreach (Item user in basucUserList_underPlugin)
                {
                    Item userItem = basucUserList_underMngmntServer.FirstOrDefault(i => i.Name == user.Name);
                    if (userItem == null)
                    {
                        Configuration.Instance.DeleteItemConfiguration(InovaActionsDefinition.InovaActionsPluginId, user);
                        EnvironmentManager.Instance.Log(false, "InovaActions", $"The basic user with name {user.Name} is unregistered from plugin");
                    }

                }
            }
            catch (Exception ex)
            {
                EnvironmentManager.Instance.Log(true, "InovaActions", $"Failed to refresh Basic User: {ex.Message}");
            }
        }
        public static List<Item> getBasicUserList()
        {
            var items = new List<Item>();
            try
            {
                items = Configuration.Instance.GetItemConfigurations(InovaActionsDefinition.InovaActionsPluginId, null, InovaActionsDefinition.InovaActionsKind);
            }
            catch (Exception ex)
            {
                EnvironmentManager.Instance.Log(true, "InovaActions", $"Failed to get user Items: {ex.Message}");
                return null;
            }

            return items;
        }

        public static Item GetUserItemById(string userId)
        {
            foreach (Item item in Configuration.Instance.GetItemConfigurations(InovaActionsDefinition.InovaActionsPluginId, null, InovaActionsDefinition.InovaActionsKind))
            {
                if (item.Properties.ContainsKey("UserId") && item.Properties["UserId"] == userId)
                    return item;
            }
            return null;
        }
        public static UserModel getCurrentUser()
        {
            var _currentUser = new UserModel();
            try
            {

                // Get login info from Smart Client
                LoginSettings loginSettings = LoginSettingsCache.GetLoginSettings(EnvironmentManager.Instance.MasterSite);
                if (loginSettings == null)
                {
                    EnvironmentManager.Instance.Log(false, "InovaActions", "LoginSettings not available.");
                    return null;
                }
                string[] idGroupMembership = loginSettings.GroupMemberShip;
                string userAccountName = loginSettings.UserInformation.AccountName;
                _currentUser.userName = loginSettings.UserName;
                _currentUser.fullyQualifiedUserName = loginSettings.FullyQualifiedUserName;
                _currentUser.userId = loginSettings.UserInformation.Sid;

                // Strip domain if present
                if (_currentUser.userName.Contains("\\"))
                    _currentUser.userName = _currentUser.userName.Split('\\')[1];


                if (EnvironmentManager.Instance.EnvironmentType == EnvironmentType.Administration)
                    _currentUser.applicationName = "Management Client";
                else
                    _currentUser.applicationName = "Smart Client";

            }
            catch (Exception ex)
            {
                EnvironmentManager.Instance.Log(true, "InovaActions", $"Failed to get current user details: {ex.Message}");
                return null;
            }

            return _currentUser;
        }

        #region License Verification


        internal static bool IsLicenseExpired()
        {
            try
            {
                var license = EnvironmentManager.Instance.LicenseManager
                    .ReservedLicenseManager
                    .GetLicenseInformation(
                        InovaActionsDefinition.InovaActionsPluginId,
                        InovaActionsDefinition.InovaActionsId);

                // No license means expired
                if (license == null)
                    return true;

                LicenseState.LastExpiryDate = license.Expire;

                // Log license details (consider lowering log level if this runs often)
                EnvironmentManager.Instance.Log(false, "InovaActions", "License details received:", null);
                EnvironmentManager.Instance.Log(false, "InovaActions", $"-- Name: {license.Name}", null);
                EnvironmentManager.Instance.Log(false, "InovaActions", $"-- Type: {license.LicenseType}", null);
                EnvironmentManager.Instance.Log(false, "InovaActions", $"-- Counter: {license.Counter}", null);
                EnvironmentManager.Instance.Log(false, "InovaActions", $"-- Items: {license.ItemIdentifications.Count}", null);
                EnvironmentManager.Instance.Log(false, "InovaActions", $"-- Expire: {license.Expire}", null);

                // in case of date wiped out from MIP page-- date received year is 9999 means expired
                if (license.Expire.Year == 9999)
                    return true;


                // Expired or invalid
                if (license.Expire < DateTime.UtcNow || license.Counter < 1)
                    return true;


                return false;
            }
            catch (Exception ex)
            {
                EnvironmentManager.Instance.Log(true, "InovaActions", $"License validation failed: {ex}", null);

                // Fail safe treat as expired
                return true;
            }
        }
        public static void saveLicenseItem(DateTime expiry, int counter)
        {
            // create Item and add to list
            var licenseItem = new Item(
                new FQID(
                    EnvironmentManager.Instance.MasterSite.ServerId,
                    FolderType.No,
                    InovaActionsDefinition.InovaActionsLicenseKind)
                {
                    ParentId = Guid.NewGuid(),
                    ObjectId = Guid.NewGuid()
                },
                "InovaActionsLicenseItem")
            {
                Properties =
                            {
                                ["expiry"] = expiry.ToString(),
                                ["counter"] = counter.ToString(),
                                ["LastSeen"] = DateTime.UtcNow.ToString()
                }
            };


            // Save or update configuration
            Configuration.Instance.SaveItemConfiguration(InovaActionsDefinition.InovaActionsPluginId, licenseItem);
            EnvironmentManager.Instance.Log(true, "InovaActions", $"License item saved locally", null);
        }

     
        public static Item getLicenseItem()
        {
            return Configuration.Instance.GetItemConfigurations(InovaActionsDefinition.InovaActionsPluginId,null,
             InovaActionsDefinition.InovaActionsLicenseKind)
         .Select(i => (Item)new LicenseItem(i))
         .FirstOrDefault();
        }
        #endregion License Verification
        private static void DeleteItems()
        {
            foreach (Item item in Configuration.Instance.GetItemConfigurations(InovaActionsDefinition.InovaActionsPluginId, null, InovaActionsDefinition.InovaActionsUserKind))
            {
                foreach (Item item1 in Configuration.Instance.GetItemConfigurations(InovaActionsDefinition.InovaActionsPluginId, item, InovaActionsDefinition.InovaActionsUserKind))
                {
                    Configuration.Instance.DeleteItemConfiguration(InovaActionsDefinition.InovaActionsPluginId, item1);
                }
                Configuration.Instance.DeleteItemConfiguration(InovaActionsDefinition.InovaActionsPluginId, item);
            }

            foreach (Item item in Configuration.Instance.GetItemConfigurations(InovaActionsDefinition.InovaActionsPluginId, null, InovaActionsDefinition.InovaActionsKind))
            {
                foreach (Item item1 in item.GetChildren())
                {
                    Configuration.Instance.DeleteItemConfiguration(InovaActionsDefinition.InovaActionsPluginId, item1);
                }
                Configuration.Instance.DeleteItemConfiguration(InovaActionsDefinition.InovaActionsPluginId, item);
            }


        }


        // new code


    }
}
