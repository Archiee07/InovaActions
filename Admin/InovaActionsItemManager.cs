using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Forms;
using System.Xml;
using VideoOS.Platform;
using VideoOS.Platform.Admin;
using VideoOS.Platform.Data;

namespace InovaActions.Admin
{
	
	public class InovaActionsItemManager : ItemManager
    {
        private InovaActionsUserControl _userControl;
		private Guid _kind;
        internal static Guid EventGroupIdEN = new Guid("C259485E-598B-4615-B74B-6D15AE0B695A");  // id
        internal EventGroup eventGroupEN = new EventGroup() { ID = EventGroupIdEN, Name = "InovaActions All Events" }; // group


        internal static Guid EventIdLoginDetectedEN = new Guid("D0274A55-287B-4D6C-8F49-951F544DFFF8");
        internal static Guid EventIdLogoutDetectedEN = new Guid("A3A2B324-ED51-4A6A-AE19-B47C4237F062");
        internal static Guid EventIdSessionTimeoutDetectedEN = new Guid("AC66223A-24D6-4AC7-A065-E2F7F3FD2A12");
        internal static Guid EventIdConnectLostDetectedEN = new Guid("37E04654-31C6-4502-82D6-CFBA5D9DED1A");
        internal static Guid EventIdConnectRestoredDetectedEN = new Guid("175CF4F7-1436-4FBC-9C68-E108258232F9");

        //0
        internal const string LoggedInEN = "User Logged In";
        internal const string LoggedOutEN = "User Logged Out";
        internal const string SessionTimedOutEN = "Session TimeOut";
        internal const string ConnectionLostEN = "User Connection Lost";
        internal const string ConnectionRestoredEN = "User Connection Restored";

        // FR Group GUIDs 
        internal static Guid EventGroupIdFR = new Guid("BE0FA723-AC39-4FFF-A414-A0AF76F0D842"); // id
        internal EventGroup eventGroupFR = new EventGroup() { ID = EventGroupIdFR, Name = "Événements de session utilisateur" };  // group

        internal static Guid EventIdLoginDetectedFR = new Guid("AF8841C7-F168-4520-B265-FBD5D407B3AE");
        internal static Guid EventIdLogoutDetectedFR = new Guid("B9B23FBE-8040-4BB9-BB1B-A8B61D89702D");
        internal static Guid EventIdSessionTimeoutDetectedFR = new Guid("EE0D86F7-5B35-4E5E-80EC-F28952629164");
        internal static Guid EventIdConnectLostDetectedFR = new Guid("E64988AA-1269-4BD9-9E1A-22CF07216C24");
        internal static Guid EventIdConnectRestoredDetectedFR = new Guid("5E987E81-10A6-41CA-8A97-E4910AC8D179");


        internal const string LoggedInFR = "Utilisateur connecté";
        internal const string LoggedOutFR = "Utilisateur déconnecté";
        internal const string SessionTimedOutFR = "Délai d'expiration de la session";
        internal const string ConnectionLostFR = "Échec de la connexion utilisateur";
        internal const string ConnectionRestoredFR = "User Connection Restored";


        #region ConstructorsEventIdConnectLostEN

        public InovaActionsItemManager(Guid kind) : base()
		{
			_kind = kind;
           // LicenseHandler.Init();
        }

		/// <summary>
		/// Is called when the Environment is initializing, and will soon call GetItem methods
		/// IF you need to establish connection to a remote server, this is a good place to initialize.
		/// </summary>
		public override void Init()
		{
            EnvironmentManager.Instance.EnableConfigurationChangedService = true;
            LicenseHandler.Init();
        }

        /// <summary>
        /// Is called when server is changing or application is closing down.
        /// You should close any remote session you may have, and flush cache.
        /// </summary>
        public override void Close()
		{
            
            LicenseHandler.Close();
        }

		#endregion

		#region UserControl Methods

		/// <summary>
		/// Generate the UserControl for configuring a type of item that this ItemManager manages.
		/// </summary>
		/// <returns></returns>
		public override UserControl GenerateDetailUserControl()
		{
			_userControl = new InovaActionsUserControl();
			_userControl.ConfigurationChangedByUser += new EventHandler(ConfigurationChangedByUserHandler);
			return _userControl;
		}

		public override bool IsContextMenuValid(string command)
		{
			return false;        // By default all commands are valid
		}

		/// <summary>
		/// The UserControl is no longer being used, and related resources can be released.
		/// </summary>
		public override void ReleaseUserControl()
		{
			if (_userControl!=null)
			{
				_userControl.ConfigurationChangedByUser -= new EventHandler(ConfigurationChangedByUserHandler);
				_userControl = null;
			}
		}

		/// <summary>
		/// Clear all user entries on the UserControl, all visible fields should be blank or default values.
		/// </summary>
		public override void ClearUserControl()
		{
			CurrentItem = null;
			if (_userControl != null)
			{
				_userControl.ClearContent();
			}
		}

		/// <summary>
		/// Fill the UserControl with the content of the Item or the data it represent.
		/// </summary>
		/// <param name="item">The Item to work with</param>
		public override void FillUserControl(Item item)
		{
			CurrentItem = item;
			if (_userControl != null)
			{
				_userControl.FillContent(item);
			}
		}

		/// <summary>
		/// Create a UserControl to be used for adding a new item.<br/>
		/// Just fill the user control with default content, but do NOT add it to your configuration yet.<br/>
		/// Implementation of this method will determine the flow of calls for creating new Items.<br/>
		/// When implemented, this UserControl is shown to the user, and upon OK pressed the ValidateAddUserControl is called
		/// for the plugin to validate the entry, and a OK response will result in closing the form containing the AddUserControl and 
		/// a call the the Create() method including the AddUserControl.<br/>
		/// If not implementing this method, the Create() method WITHOUT the AddUserControl parameter is called, and a default
		/// Item is then created, stored (where ever this ItemManager stores it configuration), and displayed in the
		/// TreeView.<br/>
		/// Last step is that the new item node is selected and the ItemManager.FillUserControl is called
		/// to fill the large configuration form.
		/// </summary>
		/// <returns></returns>
		public override UserControl GenerateAddUserControl(Item parentItem, FQID suggestedFQID)
		{
			return new InovaActionsAddUserControl();
		}

		/// <summary>
		/// Validate the content of the AddUserControl generated by this class's GenerateAddUserControl.
		/// </summary>
		/// <param name="addUserControl"></param>
		/// <returns>True if the content is valid.</returns>
		public override bool ValidateAddUserControl(UserControl addUserControl)
		{
			return true;
		}
		#endregion

		#region Working with currentItem

		/// <summary>
		/// Get the name of the current Item.
		/// </summary>
		/// <returns></returns>
        public override string GetItemName()
        {
			if (_userControl != null)
			{
				return _userControl.DisplayName;
			}
        	return "";
        }

		/// <summary>
		/// Update the name for current Item.  the user edited the Name via F2 in the TreeView
		/// </summary>
		/// <param name="name"></param>
		public override void SetItemName(string name)
		{
			if (_userControl != null)
			{
				_userControl.DisplayName = name;
			}
		}

		/// <summary>
		/// Validate the user entry, and return true for OK.<br/>
		/// External configuration should be saved during this call.<br/>
		/// Any errors should be displayed to the user, and the field in 
		/// error should get focus.
		/// </summary>
		/// <returns>Indicates error in user entry.  True is a valid entry</returns>
		public override bool ValidateAndSaveUserControl()
		{
			if (CurrentItem != null)
			{
				if (_userControl != null)
				{
					//Get user entered fields
					_userControl.UpdateItem(CurrentItem);
				}

				//In this template we save configuration on the VMS system
				Configuration.Instance.SaveItemConfiguration(InovaActionsDefinition.InovaActionsPluginId, CurrentItem);
			}
			return true;
		}

		/// <summary>
		/// Create a new item. Insert default values. 
		/// The parentFQID can be null, when a top level node is created (e.g. no parent)
		/// The new fqid should be filled with ServerID, ParentId, ObjectId or ObjectIdString and Kind.
		/// </summary>
		/// <param name="parentItem">Identifies the configuration parent to the new item.</param>
		/// <param name="suggestedFQID">A pre-generated fqid with above fields filled. 
		/// The ObjectId or ObjectIdString can be overridden.</param>
		/// <returns>A new Item, only the FQID and Name field are required to be filled.  The return values is used to identify and select the item tree node</returns>
		public override Item CreateItem(Item parentItem, FQID suggestedFQID)
		{
			CurrentItem = new Item(suggestedFQID, "Enter a name");
			if (_userControl != null)
			{
				_userControl.FillContent(CurrentItem);
			}
			Configuration.Instance.SaveItemConfiguration(InovaActionsDefinition.InovaActionsPluginId, CurrentItem);
			return CurrentItem;
		}

		/// <summary>
		/// Create a new item. Insert values as user has entered on the AddUserControl.<br/>
		/// The parentFQID can be null, when a top level node is created (e.g. no parent)
		/// The new fqid should be filled with ServerID, ParentId, ObjectId or ObjectIdString and Kind.
		/// </summary>
		/// <param name="parentItem">Identifies the configuration parent to the new item.</param>
		/// <param name="suggestedFQID">A pre-generated fqid with above fields filled. 
		/// The ObjectId or ObjectIdString can be overridden.</param>
		/// <param name="addUserControl">A filled user control returned by the GeneratedAddUserControl method after it has been displayed and edited by the user</param>
		/// <returns>A new Item, only the FQID and Name field are required to be filled.  The return value is used to identify and select the item tree node</returns>
		public override Item CreateItem(Item parentItem, FQID suggestedFQID, UserControl addUserControl)
		{
			CurrentItem = new Item(suggestedFQID, ((InovaActionsAddUserControl)addUserControl).ItemName);
			Configuration.Instance.SaveItemConfiguration(InovaActionsDefinition.InovaActionsPluginId, CurrentItem);
			
			return CurrentItem;
		}

		/// <summary>
		/// When an administrator selects the context menu Delete item, or press the DEL key, 
		/// a confirmation dialog is displayed and upon administrator confirms this method is called.
		/// <code>
		/// For configurations saved on the video server, the following code can be used:
		/// if (item != null)
		/// {
		///     Configuration.Instance.DeleteItemConfiguration(MyPluginId, item);
		///	}
		/// </code>
		/// </summary>
		/// <param name="item">The Item to delete</param>
		public override void DeleteItem(Item item)
		{
			if (item != null)
			{
				Configuration.Instance.DeleteItemConfiguration(InovaActionsDefinition.InovaActionsPluginId, item);
			}

		}
		#endregion

		#region Configuration Access Methods

		/// <summary>
		/// Returns a list of all Items of this Kind
		/// </summary>
		/// <returns>A list of items.  Allowed to return null if no Items found.</returns>
		public override List<Item> GetItems()
		{
			//All items in this sample are stored with the Video, therefor no ServerIs or parent ids is used.
			List<Item> items = Configuration.Instance.GetItemConfigurations(InovaActionsDefinition.InovaActionsPluginId, null, _kind).Select(i => (Item)(new UserItem(i))).ToList();
			return items;
		}

		/// <summary>
		/// Returns a list of all Items from a specific server.
		/// </summary>
		/// <param name="parentItem">The parent Items</param>
		/// <returns>A list of items.  Allowed to return null if no Items found.</returns>
		public override List<Item> GetItems(Item parentItem)
		{
			List<Item> items = Configuration.Instance.GetItemConfigurations(InovaActionsDefinition.InovaActionsPluginId, parentItem, _kind).Select(i => (Item)(new UserItem(i))).ToList();
			return items;
		}

		/// <summary>
		/// Returns the Item defined by the FQID. Will return null if not found.
		/// </summary>
		/// <param name="fqid">Fully Qualified ID of an Item</param>
		/// <returns>An Item</returns>
		public override Item GetItem(FQID fqid)
		{
			Item item = Configuration.Instance.GetItemConfiguration(InovaActionsDefinition.InovaActionsPluginId, _kind, fqid.ObjectId);
			return item;
		}

        #endregion

        #region Messages and Status

        /// <summary>
        /// Return all the Event groups this Kind of Item can deliver to the Event Server and Alarm Definition.
        /// This list is used for configuring alarms.
        /// </summary>
        /// <returns></returns>		
        public override System.Collections.ObjectModel.Collection<VideoOS.Platform.Data.EventGroup> GetKnownEventGroups(System.Globalization.CultureInfo culture)
        {
            switch (culture.TwoLetterISOLanguageName)
            {
                case "en":
                    Collection<EventGroup> knownEventGroupsEN = new Collection<EventGroup>() { eventGroupEN };
                    return knownEventGroupsEN;

                case "fr":
                    Collection<EventGroup> knownEventGroupsFR = new Collection<EventGroup>() { eventGroupFR };
                    return knownEventGroupsFR;

                default:
                    Collection<EventGroup> knownEventGroups = new Collection<EventGroup>() { eventGroupEN };
                    return knownEventGroups;
            }
        }

        /// <summary>
        /// Return all the Event Types, within the group this Kind of Item can deliver to the Event Server.
        /// This list is used for configuring alarms.
        /// </summary>
        /// <returns></returns>		
        public override System.Collections.ObjectModel.Collection<VideoOS.Platform.Data.EventType> GetKnownEventTypes(System.Globalization.CultureInfo culture)
        {
            switch (culture.TwoLetterISOLanguageName)
            {
                case "en":
                    Collection<VideoOS.Platform.Data.EventType> knownEventTypesEN = new Collection<VideoOS.Platform.Data.EventType>
                       {
                        new VideoOS.Platform.Data.EventType() {
                            GroupID=EventGroupIdEN,
                            ID= EventIdLoginDetectedEN,
                            DefaultSourceKind= InovaActionsDefinition.InovaActionsKind,
                            Message=LoggedInEN,
                            SourceKinds=new List<Guid>(){InovaActionsDefinition.InovaActionsKind}},//0
                        new VideoOS.Platform.Data.EventType()
                        {
                            GroupID=EventGroupIdEN,
                            ID=EventIdLogoutDetectedEN,
                            DefaultSourceKind=InovaActionsDefinition.InovaActionsKind,
                            Message=LoggedOutEN,
                            SourceKinds=new List<Guid>(){InovaActionsDefinition.InovaActionsKind}},

                        new VideoOS.Platform.Data.EventType()
                        {
                            GroupID=EventGroupIdEN,
                            ID=EventIdSessionTimeoutDetectedEN,
                            DefaultSourceKind=InovaActionsDefinition.InovaActionsKind,
                            Message=SessionTimedOutEN,
                            SourceKinds=new List<Guid>(){InovaActionsDefinition.InovaActionsKind}},
                        new VideoOS.Platform.Data.EventType()
                        {
                            GroupID=EventGroupIdEN,
                            ID=EventIdConnectLostDetectedEN,
                            DefaultSourceKind=InovaActionsDefinition.InovaActionsKind,
                            Message=ConnectionLostEN,
                            SourceKinds=new List<Guid>(){InovaActionsDefinition.InovaActionsKind}},
                        new VideoOS.Platform.Data.EventType()
                        {
                            GroupID=EventGroupIdEN,
                            ID=EventIdConnectRestoredDetectedEN,
                            DefaultSourceKind=InovaActionsDefinition.InovaActionsKind,
                            Message=ConnectionRestoredEN,
                            SourceKinds=new List<Guid>(){InovaActionsDefinition.InovaActionsKind}},
                        };
                    return knownEventTypesEN;
                case "fr":
                    Collection<VideoOS.Platform.Data.EventType> knownEventTypesFR = new Collection<VideoOS.Platform.Data.EventType>
                       {
                        new VideoOS.Platform.Data.EventType() {
                            GroupID=EventGroupIdFR,
                            ID= EventIdLoginDetectedFR,
                            DefaultSourceKind=InovaActionsDefinition.InovaActionsKind,
                            Message=LoggedInFR,
                            SourceKinds=new List<Guid>(){InovaActionsDefinition.InovaActionsKind}},
                        new VideoOS.Platform.Data.EventType()
                        {
                            GroupID=EventGroupIdFR,
                            ID=EventIdLogoutDetectedFR,
                            DefaultSourceKind=InovaActionsDefinition.InovaActionsKind,
                            Message=LoggedOutFR,
                            SourceKinds=new List<Guid>(){InovaActionsDefinition.InovaActionsKind}},
                        new VideoOS.Platform.Data.EventType()
                        {
                            GroupID=EventGroupIdFR,
                            ID=EventIdSessionTimeoutDetectedFR,
                            DefaultSourceKind=InovaActionsDefinition.InovaActionsKind,
                            Message=SessionTimedOutFR,
                            SourceKinds=new List<Guid>(){InovaActionsDefinition.InovaActionsKind}},
                        new VideoOS.Platform.Data.EventType()
                        {
                            GroupID=EventGroupIdFR,
                            ID=EventIdConnectLostDetectedFR,
                            DefaultSourceKind=InovaActionsDefinition.InovaActionsKind,
                            Message=ConnectionLostFR,
                            SourceKinds=new List<Guid>(){InovaActionsDefinition.InovaActionsKind}},
                         new VideoOS.Platform.Data.EventType()
                        {
                            GroupID=EventGroupIdFR,
                            ID=EventIdConnectRestoredDetectedFR,
                            DefaultSourceKind=InovaActionsDefinition.InovaActionsKind,
                            Message=ConnectionRestoredFR,
                            SourceKinds=new List<Guid>(){InovaActionsDefinition.InovaActionsKind}},
                        };
                    return knownEventTypesFR;
                default:
                    Collection<VideoOS.Platform.Data.EventType> knownEventTypes = new Collection<VideoOS.Platform.Data.EventType>
                       {
                          new VideoOS.Platform.Data.EventType() {
                            GroupID=EventGroupIdEN,
                            ID= EventIdLoginDetectedEN,
                            DefaultSourceKind= InovaActionsDefinition.InovaActionsKind,
                            Message=LoggedInEN,
                            SourceKinds=new List<Guid>(){InovaActionsDefinition.InovaActionsKind}},//0
                        new VideoOS.Platform.Data.EventType()
                        {
                            GroupID=EventGroupIdEN,
                            ID=EventIdLogoutDetectedEN,
                            DefaultSourceKind=InovaActionsDefinition.InovaActionsKind,
                            Message=LoggedOutEN,
                            SourceKinds=new List<Guid>(){InovaActionsDefinition.InovaActionsKind}},

                        new VideoOS.Platform.Data.EventType()
                        {
                            GroupID=EventGroupIdEN,
                            ID=EventIdSessionTimeoutDetectedEN,
                            DefaultSourceKind=InovaActionsDefinition.InovaActionsKind,
                            Message=SessionTimedOutEN,
                            SourceKinds=new List<Guid>(){InovaActionsDefinition.InovaActionsKind}},
                       new VideoOS.Platform.Data.EventType()
                        {
                            GroupID=EventGroupIdEN,
                            ID=EventIdConnectLostDetectedEN,
                            DefaultSourceKind=InovaActionsDefinition.InovaActionsKind,
                            Message=ConnectionLostEN,
                            SourceKinds=new List<Guid>(){InovaActionsDefinition.InovaActionsKind}},
                        new VideoOS.Platform.Data.EventType()
                        {
                            GroupID=EventGroupIdEN,
                            ID=EventIdConnectRestoredDetectedEN,
                            DefaultSourceKind=InovaActionsDefinition.InovaActionsKind,
                            Message=ConnectionRestoredEN,
                            SourceKinds=new List<Guid>(){InovaActionsDefinition.InovaActionsKind}},
                        };
                    return knownEventTypes;
            }
        }


		///// <summary>
		///// Return the operational state of a specific Item.
		///// This is used by the Event Server.
		///// </summary>
		///// <param name="item"></param>
		///// <returns></returns>
		public override OperationalState GetOperationalState(Item item)
		{
			return OperationalState.Ok;     // Everything is OK for the sepcified Item
		}

		/// <summary>
		/// Just before a context menu is displayed, each line on the context menu is checked for it should be enabled or disabled.
		/// This method is called with the following command (If allowed by the ItemNode definition)<br/>
		///   "ADD" - for the "Add new ..." <br/>
		///   "DELETE" - for the "Delete ..."<br/>
		///   "RENAME" - for rename<br/>
		/// If your plugin has the configuration stored on another server, and management is not possible
		/// via the ItemManager, then this method can be used to disable all contextmenu actions.
		/// </summary>
		/// <param name="command"></param>
		/// <returns></returns>
		//public override bool IsContextMenuValid(string command)
		//{
		//	if (command == "ADD" && !LicenseHandler.IsAddPossible(GetItems()))
		//	{
		//		return false;
		//	}
		//	return true;        // By default all commands are valid
		//}

		#endregion

	}
}

