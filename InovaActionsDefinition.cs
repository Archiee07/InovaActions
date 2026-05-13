using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using System.Windows.Media.Imaging;
using InovaActions.Admin;
using InovaActions.Background;
using InovaActions.Background.ActionMethod;
using InovaActions.Client;
using VideoOS.Platform;
using VideoOS.Platform.Admin;
using VideoOS.Platform.Background;
using VideoOS.Platform.Client;
using VideoOS.Platform.ConfigurationItems;
using VideoOS.Platform.Data;
using VideoOS.Platform.Login;
using VideoOS.Platform.UI.Controls;
using InovaActions.Background.Model;
using System.Threading;
using VideoOS.Platform.License;
using System.Diagnostics;

namespace InovaActions
{
    /// <summary>
    /// The PluginDefinition is the ‘entry’ point to any plugin.  
    /// This is the starting point for any plugin development and the class MUST be available for a plugin to be loaded.  
    /// Several PluginDefinitions are allowed to be available within one DLL.
    /// Here the references to all other plugin known objects and classes are defined.
    /// The class is an abstract class where all implemented methods and properties need to be declared with override.
    /// The class is constructed when the environment is loading the DLL.
    /// </summary>
    public class InovaActionsDefinition : PluginDefinition
    {

        public enum UserSessionEventType
        {
            LoggedIn = 0,   // Raised when user logs in (Init)
            LoggedOut = 1,     // Raised when user logs out or closes Smart Client (Close)
            SessionTimedOut = 2, // Raised when session expires due to inactivity
            ConnectionLost = 3,
            ConnectionRestored = 4,
            Unkown = 5,
        }

        private static readonly Image _treeNodeImage;
        private static readonly VideoOSIconSourceBase _pluginIcon;
        // private static readonly Image _topTreeNodeImage;
        private static System.Drawing.Image _topTreeNodeImage;

        private static readonly Image _UserNodeImage;

        internal static readonly Uri DummyImagePackUri;

        internal static Guid InovaActionsPluginId = new Guid("381d56f3-6e35-492f-977a-7374c7494c64");
        internal static Guid InovaActionsKind = new Guid("e8a56908-ca30-463b-aa43-7d4a68c29e24");
        internal static Guid InovaActionsSidePanel = new Guid("8314b901-9225-4c35-8ed3-b2794bd37c04");
        internal static Guid InovaActionsViewItemPlugin = new Guid("786bdb64-36e4-4a70-97cf-cd8a86906677");
        internal static Guid InovaActionsSettingsPanel = new Guid("f8bd5a75-228c-44e5-8c53-24beace9fb1b");
        internal static Guid InovaActionsBackgroundPlugin = new Guid("a1b2dd21-c01d-41d5-9bd0-8124edd66e83");
        internal static Guid InovaActionsWorkSpacePluginId = new Guid("592017de-2ffb-4c36-b8e2-b9a3c43a8af2");
        internal static Guid InovaActionsWorkSpaceViewItemPluginId = new Guid("bae3fb2d-1724-466c-a822-6711dcbb36a8");
        internal static Guid InovaActionsTabPluginId = new Guid("d960544f-f248-4a82-a9f5-8bafef577490");
        internal static Guid InovaActionsViewLayoutId = new Guid("0859ad25-d86c-4200-b8c0-4bf4b9f24a6d");
        // IMPORTANT! Due to shortcoming in Visual Studio template the below cannot be automatically replaced with proper unique GUIDs, so you will have to do it yourself
        internal static Guid InovaActionsWorkSpaceToolbarPluginId = new Guid("882A0D41-65A5-4B05-93BB-9DB31550C69E");
        internal static Guid InovaActionsViewItemToolbarPluginId = new Guid("8C159C47-47E1-47CD-B039-F5B4CAE06111");
        internal static Guid InovaActionsToolsOptionDialogPluginId = new Guid("3B59CAEB-C6CE-4536-A09B-14E573ED041B");
        internal static Guid InovaActionsClientActionId = new Guid("577B302D-B1BA-421D-B0A3-2152DEEA7D59");
        internal static Guid InovaActionsClientActionGroupId = new Guid("44C5563D-0A6C-46B8-BE5B-AA1B39457299");

        internal static Guid InovaActionsUserKind = new Guid("44C5563D-0A6C-46B8-BE5B-AA1B39457299");
        internal static Guid InovaActionsLicenseKind = new Guid("3D3A75B1-0308-4AD7-AF01-318988D9C71A");

        internal static string UserHeartbeatMessageId = "InovaActions.UserHeartbeatMessageId";
        internal static string LicenseUpdated = "InovaActions.LicenseUpdated";

        internal static string CompanyName = "Novanetworks";
        internal static string InovaActionsId = "Novanetworks-InovaActionsPlugin";

        internal static Guid NovanetworksId = new Guid("5F490D95-189B-4732-B7AD-CE432D43AC1F");
      
        
        #region Private fields
        private UserControl _treeNodeInofUserControl;

        //
        // Note that all the plugin are constructed during application start, and the constructors
        // should only contain code that references their own dll, e.g. resource load.

        private List<BackgroundPlugin> _backgroundPlugins = new List<BackgroundPlugin>();
        private Collection<SettingsPanelPlugin> _settingsPanelPlugins = new Collection<SettingsPanelPlugin>();
        private List<ViewItemPlugin> _viewItemPlugins = new List<ViewItemPlugin>();
        private List<ItemNode> _itemNodes = new List<ItemNode>();
        private List<SidePanelPlugin> _sidePanelPlugins = new List<SidePanelPlugin>();
        private List<String> _messageIdStrings = new List<string>();
        private List<SecurityAction> _securityActions = new List<SecurityAction>();
        private List<WorkSpacePlugin> _workSpacePlugins = new List<WorkSpacePlugin>();
        private List<TabPlugin> _tabPlugins = new List<TabPlugin>();
        //private List<ViewItemToolbarPlugin> _viewItemToolbarPlugins = new List<ViewItemToolbarPlugin>();
        // private List<WorkSpaceToolbarPlugin> _workSpaceToolbarPlugins = new List<WorkSpaceToolbarPlugin>();
        // private List<ViewLayout> _viewLayouts = new List<ViewLayout> { new InovaActionsViewLayout() };
        private List<ToolsOptionsDialogPlugin> _toolsOptionsDialogPlugins = new List<ToolsOptionsDialogPlugin>();
        // private List<ClientActionGroup> _clientActionGroups = new List<ClientActionGroup>();

        #endregion

        #region Initialization

        /// <summary>
        /// Load resources 
        /// </summary>
        static InovaActionsDefinition()
        {
            _topTreeNodeImage = Properties.Resources.NovaNet_Logo_1;
            //DummyImagePackUri = new Uri(string.Format($"pack://application:,,,/{Assembly.GetExecutingAssembly().GetName().Name};component/Resources/DummyItem.png"));
            //_pluginIcon = new VideoOSIconUriSource() { Uri = DummyImagePackUri };
            _treeNodeImage = Properties.Resources.user__1_;
            //_UserNodeImage = Properties.Resources.action;
        }

        /// <summary>
        /// WPF requires resources to be stored with Build Action=Resource, which unfortunately cannot easily be read for WinForms controls, so we use this small
        /// utility method
        /// </summary>
        /// <param name="imageUri">Pack URI pointing to the image <seealso cref="https://learn.microsoft.com/en-us/dotnet/desktop/wpf/app-development/pack-uris-in-wpf"/></param>
        /// <returns></returns>
        private static Image ResourceToImage(Uri imageUri)
        {
            var bitmapImage = new BitmapImage(imageUri);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmapImage));
            using (var stream = new MemoryStream())
            {
                encoder.Save(stream);
                stream.Flush();
                return new Bitmap(stream);
            }
        }

        /// <summary>
        /// Get the icon for the plugin in WPF format
        /// </summary>
        internal static VideoOSIconSourceBase PluginIcon => _pluginIcon;

        /// <summary>
        /// Get the icon for the plugin in WinForms format
        /// </summary>
        //internal static Image TreeNodeImage => _treeNodeImage;
        internal static Image TreeNodeImage
        {
            get { return _treeNodeImage; }
        }

        #endregion

        /// <summary>
        /// This method is called when the environment is up and running.
        /// Registration of Messages via RegisterReceiver can be done at this point.
        /// </summary>
        public override void Init()
        {
            // Helper.DeleteItems();

            // Populate all relevant lists with your plugins etc.
            _itemNodes.Add(new ItemNode(InovaActionsKind, Guid.Empty,
                                         "InovaActions", _treeNodeImage,
                                         "InovaActions", _treeNodeImage,
                                         Category.Text, true,
                                         ItemsAllowed.Many,
                                         new InovaActionsItemManager(InovaActionsKind),
                                         null
                                         ));
            if (EnvironmentManager.Instance.EnvironmentType == EnvironmentType.SmartClient)
            {
                //_workSpacePlugins.Add(new InovaActionsWorkSpacePlugin());
                _sidePanelPlugins.Add(new InovaActionsSidePanelPlugin());
                // _viewItemPlugins.Add(new InovaActionsViewItemPlugin());
                _viewItemPlugins.Add(new InovaActionsWorkSpaceViewItemPlugin());
                //_viewItemToolbarPlugins.Add(new InovaActionsViewItemToolbarPlugin());
                //_workSpaceToolbarPlugins.Add(new InovaActionsWorkSpaceToolbarPlugin());
                //_settingsPanelPlugins.Add(new InovaActionsSettingsPanelPlugin());

                // TODO: remove below check when InovaActionsDefinition.InovaActionsClientActionGroupId has been replaced with proper GUID
                if (Id == new Guid("55555555-5555-5555-5555-555555555551"))
                {
                    System.Windows.MessageBox.Show("Default GUID has not been replaced for InovaActionsClientActionGroupId!");
                }
                //ClientActionGroup clientActionGroup = new ClientActionGroup(InovaActionsClientActionGroupId, "InovaActions Client Action Group", InovaActionsDefinition.PluginIcon); //Note that the group name should be localized.
                //clientActionGroup.Actions.Add(new InovaActionsClientAction());
                //_clientActionGroups.Add(clientActionGroup);

                // call on for login event
                //Helper.TrackUserSession(UserSessionEventType.LoggedIn);

            }
            if (EnvironmentManager.Instance.EnvironmentType == EnvironmentType.Administration)
            {

                _tabPlugins.Add(new InovaActionsTabPlugin());
                _toolsOptionsDialogPlugins.Add(new InovaActionsToolsOptionDialogPlugin());
                //InovaActionsItemManager itemMgr= new InovaActionsItemManager(InovaActionsDefinition.InovaActionsKind);
                //itemMgr.Init();
                Helper.CreateBasicUser();
                UserHandler.Start();
               
                EnvironmentManager.Instance.Log(false, "InovaActions", "Basic user list refreshed and polling is initialized...", null);

            }

            _backgroundPlugins.Add(new InovaActionsBackgroundPlugin());


        }


        /// The main application is about to be in an undetermined state, either logging off or exiting.
        /// You can release resources at this point, it should match what you acquired during Init, so additional call to Init() will work.
        /// </summary>
        public override void Close()
        {

            _itemNodes.Clear();
            _sidePanelPlugins.Clear();
            _viewItemPlugins.Clear();
            _settingsPanelPlugins.Clear();
            _backgroundPlugins.Clear();
            _workSpacePlugins.Clear();
            _tabPlugins.Clear();
            //_viewItemToolbarPlugins.Clear();
            //_workSpaceToolbarPlugins.Clear();
            _toolsOptionsDialogPlugins.Clear();

        }


        /// <summary>
        /// Return any new messages that this plugin can use in SendMessage or PostMessage,
        /// or has a Receiver set up to listen for.
        /// The suggested format is: "YourCompany.Area.MessageId"
        /// </summary>
        public override List<string> PluginDefinedMessageIds
        {
            get
            {
                return _messageIdStrings;
            }
        }

        /// <summary>
        /// If authorization is to be used, add the SecurityActions the entire plugin 
        /// would like to be available.  E.g. Application level authorization.
        /// </summary>
        public override List<SecurityAction> SecurityActions
        {
            get
            {
                return _securityActions;
            }
            set
            {
            }
        }

        #region Identification Properties

        /// <summary>
        /// Gets the unique id identifying this plugin component
        /// </summary>
        public override Guid Id
        {
            get
            {
                return InovaActionsPluginId;
            }
        }

        /// <summary>
        /// This Guid can be defined on several different IPluginDefinitions with the same value,
        /// and will result in a combination of this top level ProductNode for several plugins.
        /// Set to Guid.Empty if no sharing is enabled.
        /// </summary>
        public override Guid SharedNodeId
        {
            get
            {
                return NovanetworksId;
            }
        }
        public override string SharedNodeName
        {
            get { return CompanyName; }
        }
        /// <summary>
        /// Define name of top level Tree node - e.g. A product name
        /// </summary>
        public override string Name
        {
            get { return "InovaActions"; }
        }

        /// <summary>
        /// Your company name
        /// </summary>
        public override string Manufacturer
        {
            get
            {
                return CompanyName;
            }
        }

        /// <summary>
        /// Version of this plugin.
        /// </summary>
        public override string VersionString
        {
            get
            {
                return "1.1.0.0";
            }
        }

        /// <summary>
        /// Icon to be used on top level - e.g. a product or company logo
        /// </summary>
        public override System.Drawing.Image Icon
        {
            get { return _topTreeNodeImage; }
        }

        #endregion

        #region Administration properties

        /// <summary>
        /// A list of server side configuration items in the administrator
        /// </summary>
        public override List<ItemNode> ItemNodes
        {
            get { return _itemNodes; }
        }

        /// <summary>
        /// An extension plug-in running in the Administrator to add a tab for built-in devices and hardware.
        /// </summary>
        public override ICollection<TabPlugin> TabPlugins
        {
            get { return _tabPlugins; }
        }

        /// <summary>
        /// An extension plug-in running in the Administrator to add more tabs to the Tools-Options dialog.
        /// </summary>
        public override List<ToolsOptionsDialogPlugin> ToolsOptionsDialogPlugins
        {
            get { return _toolsOptionsDialogPlugins; }
        }

        /// <summary>
        /// A user control to display when the administrator clicks on the top TreeNode
        /// </summary>
        public override UserControl GenerateUserControl()
        {
            _treeNodeInofUserControl = new HelpPage();
            return _treeNodeInofUserControl;
        }

        /// <summary>
        /// This property can be set to true, to be able to display your own help UserControl on the entire panel.
        /// When this is false - a standard top and left side is added by the system.
        /// </summary>
        public override bool UserControlFillEntirePanel
        {
            get { return false; }
        }

        public override Collection<VideoOS.Platform.License.LicenseInformation> PluginLicenseRequest
        {
            get { return LicenseHandler.GetLicenseInformations(); }
        }
        #endregion

        #region Client related methods and properties

        /// <summary>
        /// A list of Client side definitions for Smart Client
        /// </summary>
        public override List<ViewItemPlugin> ViewItemPlugins
        {
            get { return _viewItemPlugins; }
        }

        /// <summary>
        /// An extension plug-in running in the Smart Client to add more choices on the Settings panel.
        /// Supported from Smart Client 2017 R1. For older versions use OptionsDialogPlugins instead.
        /// </summary>
        public override Collection<SettingsPanelPlugin> SettingsPanelPlugins
        {
            get { return _settingsPanelPlugins; }
        }

        /// <summary> 
        /// An extension plugin to add to the side panel of the Smart Client.
        /// </summary>
        public override List<SidePanelPlugin> SidePanelPlugins
        {
            get { return _sidePanelPlugins; }
        }

        /// <summary>
        /// Return the workspace plugins
        /// </summary>
        public override List<WorkSpacePlugin> WorkSpacePlugins
        {
            get { return _workSpacePlugins; }
        }

        /// <summary> 
        /// An extension plug-in to add to the view item toolbar in the Smart Client.
        /// </summary>
        //public override List<ViewItemToolbarPlugin> ViewItemToolbarPlugins
        //{
        //    get { return _viewItemToolbarPlugins; }
        //}

        /// <summary> 
        /// An extension plug-in to add to the work space toolbar in the Smart Client.
        /// </summary>
        //public override List<WorkSpaceToolbarPlugin> WorkSpaceToolbarPlugins
        //{
        //    get { return _workSpaceToolbarPlugins; }
        //}

        /// <summary>
        /// An extension plug-in running in the Smart Client to provide extra view layouts.
        /// </summary>
        //public override List<ViewLayout> ViewLayouts
        //{
        //    get { return _viewLayouts; }
        //}

        /// <summary>
        /// An extension plug-in running in the Smart Client to provide actions that can be activated by the operator.
        /// </summary>
        //public override List<ClientActionGroup> ClientActionGroups
        //{
        //    get { return _clientActionGroups; }
        //}

        #endregion


        /// <summary>
        /// Create and returns the background task.
        /// </summary>
        public override List<BackgroundPlugin> BackgroundPlugins
        {
            get { return _backgroundPlugins; }
        }
       
    }
}
