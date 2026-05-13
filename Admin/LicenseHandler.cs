using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using VideoOS.Platform.License;
using VideoOS.Platform.Messaging;
using VideoOS.Platform;
using System.ComponentModel;
using VideoOS.Platform.Data;
using VideoOS.Platform.RuleAction;
using InovaActions.Background.ActionMethod;

namespace InovaActions.Admin
{
    internal class LicenseHandler
    {
        private static LicenseInformation _myServerLicense;
        private static LicenseInformation _activatedServerLicense;

        private static object _regLicenseReceiver;
        private static bool _initialized = false;
        public static MessageCommunication _messageCommunication;

        internal static void Init()
        {
            _regLicenseReceiver = EnvironmentManager.Instance.RegisterReceiver(NewLicense,
                                                                               new MessageIdFilter(
                                                                                MessageId.System.LicenseChangedIndication));
            // Start the communication manager
            MessageCommunicationManager.Start(EnvironmentManager.Instance.MasterSite.ServerId);
            // get message commuinication class instance that communicate with server
            _messageCommunication = MessageCommunicationManager.Get(EnvironmentManager.Instance.MasterSite.ServerId);


            // Get the activated license, if available
            _activatedServerLicense = EnvironmentManager.Instance.LicenseManager.GetLicense(
               InovaActionsDefinition.InovaActionsPluginId, InovaActionsDefinition.InovaActionsId);
            if (_activatedServerLicense != null)
            {
                // log License info
                EnvironmentManager.Instance.Log(true, "InovaActions", $"1.Initialization The following is a activated MIP license", null);
                EnvironmentManager.Instance.Log(true, "InovaActions", $"--License Name: {_activatedServerLicense.Name}", null);
                EnvironmentManager.Instance.Log(true, "InovaActions", $"--License LicenseType: {_activatedServerLicense.LicenseType}", null);
                EnvironmentManager.Instance.Log(true, "InovaActions", $"--License Counter: {_activatedServerLicense.Counter}", null);
                EnvironmentManager.Instance.Log(true, "InovaActions", $"--License ItemIdentifications Count: {_activatedServerLicense.ItemIdentifications.Count}", null);
                EnvironmentManager.Instance.Log(true, "InovaActions", $"--License Expire: {_activatedServerLicense.Expire}", null);
            }
            // Get the stored license, that is either a copy of the activated one, or a TrialMode one as filled below. 
            _myServerLicense = EnvironmentManager.Instance.LicenseManager.ReservedLicenseManager.GetLicenseInformation(
                 InovaActionsDefinition.InovaActionsPluginId, InovaActionsDefinition.InovaActionsId);

            if (_activatedServerLicense == null && _myServerLicense != null)
            {
                EnvironmentManager.Instance.Log(true, "InovaActions", $"No valid MIP license found. Please visit MIP license management portal for more information.", null);
                // If no license is available, store today + 30 days as the trial period
                _myServerLicense = new LicenseInformation()
                {
                    PluginId = InovaActionsDefinition.InovaActionsPluginId,
                    Counter = 0,
                    CustomData = "InovaActions",
                    LicenseType = InovaActionsDefinition.InovaActionsId,
                    Name = "InovaActions",
                    Expire = DateTime.UtcNow + TimeSpan.FromDays(-1),
                    TrialMode = true,
                    ItemIdentifications = new System.Collections.ObjectModel.Collection<LicenseItem>()
                };

                EnvironmentManager.Instance.LicenseManager.ReservedLicenseManager.SaveLicenseInformation(_myServerLicense);
                //// log License info
                //EnvironmentManager.Instance.Log(true, "InovaActions", $"2.Initialization The following is a reserved server MIP license", null);
                //EnvironmentManager.Instance.Log(true, "InovaActions", $"--License Name: {_myServerLicense.Name}", null);
                //EnvironmentManager.Instance.Log(true, "InovaActions", $"--License LicenseType: {_myServerLicense.LicenseType}", null);
                //EnvironmentManager.Instance.Log(true, "InovaActions", $"--License Counter: {_myServerLicense.Counter}", null);
                //EnvironmentManager.Instance.Log(true, "InovaActions", $"--License ItemIdentifications Count: {_myServerLicense.ItemIdentifications.Count}", null);
                //EnvironmentManager.Instance.Log(true, "InovaActions", $"--License Expire: {_myServerLicense.Expire}", null);
            }

            if (_myServerLicense == null)
            {
                // If real license already activated, use that one as a starting point
                if (_activatedServerLicense != null)
                    _myServerLicense = _activatedServerLicense;
                else
                {
                    // If no license is available, store today + 30 days as the trial period
                    _myServerLicense = new LicenseInformation()
                    {
                        PluginId = InovaActionsDefinition.InovaActionsPluginId,
                        Counter = 0,
                        CustomData = "InovaActions",
                        LicenseType = InovaActionsDefinition.InovaActionsId,
                        Name = "InovaActions",
                        Expire = DateTime.UtcNow + TimeSpan.FromDays(-1),
                        TrialMode = true,
                        ItemIdentifications = new System.Collections.ObjectModel.Collection<LicenseItem>()
                    };
                }
                if (EnvironmentManager.Instance.EnvironmentType == EnvironmentType.Administration)
                {
                    EnvironmentManager.Instance.LicenseManager.ReservedLicenseManager.SaveLicenseInformation(_myServerLicense);
                    Helper.saveLicenseItem(_myServerLicense.Expire, _myServerLicense.Counter);
                    //// log License info
                    EnvironmentManager.Instance.Log(true, "InovaActions", $"3.Initialization The following license is saved", null);
                    EnvironmentManager.Instance.Log(true, "InovaActions", $"--License Name: {_myServerLicense.Name}", null);
                    EnvironmentManager.Instance.Log(true, "InovaActions", $"--License LicenseType: {_myServerLicense.LicenseType}", null);
                    EnvironmentManager.Instance.Log(true, "InovaActions", $"--License Counter: {_myServerLicense.Counter}", null);
                    EnvironmentManager.Instance.Log(true, "InovaActions", $"--License ItemIdentifications Count: {_myServerLicense.ItemIdentifications.Count}", null);
                    EnvironmentManager.Instance.Log(true, "InovaActions", $"--License Expire: {_myServerLicense.Expire}", null);
                }
            }

            _initialized = true;
        }

        internal static void Close()
        {
            EnvironmentManager.Instance.UnRegisterReceiver(_regLicenseReceiver);
        }


        /// <summary>
        /// The user issued an Activation Reqeust.  We need to supply information for our plugin(s)
        /// </summary>
        /// <returns></returns>
        internal static Collection<LicenseInformation> GetLicenseInformations()
        {
            if (!_initialized)
                Init();
            _myServerLicense.Counter = 1;
            return new Collection<LicenseInformation>() { _myServerLicense };
        }


        /// <summary>
        /// A method to display in what state the License is.
        /// </summary>
        /// <returns></returns>
        internal static string LicenseInfo()
        {
            if (!_initialized)
                Init();

            string mode = _activatedServerLicense == null ? "Trial" : "Licensed";
            string expire = "No Expiration date";
            if (_myServerLicense == null)
            {
                expire = "No License found";
            }
            else
            if (_myServerLicense.Expire.Year != 9999)
                if (_myServerLicense.Expire < DateTime.UtcNow)
                    expire = "Expired " + _myServerLicense.Expire.ToShortDateString();
                else
                    expire = "Expires " + _myServerLicense.Expire.ToShortDateString();
            return String.Format("Site License information: {0} - {1}", mode, expire);
        }

        /// <summary>
        /// A new license response has been received via activation. Store it for retrieval by Smart Client plugin.
        /// </summary>
        /// <param name="message"></param>
        /// <param name="s"></param>
        /// <param name="r"></param>
        /// <returns></returns>
        private static object NewLicense(VideoOS.Platform.Messaging.Message message, FQID s, FQID r)
        {
            EnvironmentManager.Instance.Log(false, "InovaActions", $"License change request received", null);
            // We dont use anything from the actual message, as we simply ask for the license 
            try
            {
                LicenseInformation response =
                EnvironmentManager.Instance.LicenseManager.GetLicense(InovaActionsDefinition.InovaActionsPluginId, InovaActionsDefinition.InovaActionsId);
                if (response != null)
                {
                    if (response.Counter > 1)
                        response.Counter = 1;
                    if (response.Expire.Year == 9999)
                        response.Counter = 0;

                    _activatedServerLicense = response.Clone();
                    _myServerLicense = response.Clone();
                    //_myServerLicense.ItemIdentifications = new System.Collections.ObjectModel.Collection<LicenseItem>();
                    // _myServerLicense.ItemIdentifications.Count;
                    if (_myServerLicense.ItemIdentifications.Count <1)
                    {
                        LicenseItem li = new LicenseItem();
                        _myServerLicense.RegisterConfiguredLicenseItem(li);
                    }


                    if (EnvironmentManager.Instance.EnvironmentType == EnvironmentType.Administration)
                    {
                        // save license
                        EnvironmentManager.Instance.LicenseManager.ReservedLicenseManager.SaveLicenseInformation(_myServerLicense);
                        // log License info
                        EnvironmentManager.Instance.Log(false, "InovaActions", $"The following MIP license is received and saved locally", null);
                        EnvironmentManager.Instance.Log(false, "InovaActions", $"--License Name: {response.Name}", null);
                        EnvironmentManager.Instance.Log(false, "InovaActions", $"--License LicenseType: {response.LicenseType}", null);
                        EnvironmentManager.Instance.Log(false, "InovaActions", $"--License Counter: {response.Counter}", null);
                        EnvironmentManager.Instance.Log(false, "InovaActions", $"--License ItemIdentifications Count: {response.ItemIdentifications.Count}", null);
                        EnvironmentManager.Instance.Log(false, "InovaActions", $"--License Expire: {response.Expire}", null);
                    }

                }

            }

            catch (Exception ex)
            {
                EnvironmentManager.Instance.Log(true, "InovaActions", $"Failed while handling NewLicense request: {ex.Message}");
                return null;
            }
            return null;


        }
    }
}


