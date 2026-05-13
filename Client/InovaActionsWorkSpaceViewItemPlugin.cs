using System;
using VideoOS.Platform.Client;
using VideoOS.Platform.UI.Controls;

namespace InovaActions.Client
{
    public class InovaActionsWorkSpaceViewItemPlugin : ViewItemPlugin
	{
		public InovaActionsWorkSpaceViewItemPlugin()
        {
        }

		public override Guid Id
		{
			get { return InovaActionsDefinition.InovaActionsWorkSpaceViewItemPluginId; }
		}

        //public override VideoOSIconSourceBase IconSource { get => InovaActionsDefinition.PluginIcon; protected set => base.IconSource = value; }
        public override System.Drawing.Image Icon
        {
            get { return InovaActionsDefinition.TreeNodeImage; }
        }
        public override string Name
		{
			get { return "WorkSpace Plugin View Item"; }
		}

        public override bool HideSetupItem
        {
            get
            {
                return false;
            }
        }

		public override ViewItemManager GenerateViewItemManager()
		{
            return new InovaActionsWorkSpaceViewItemManager();
		}

		public override void Init()
		{
		}

		public override void Close()
		{
		}


	}
}
