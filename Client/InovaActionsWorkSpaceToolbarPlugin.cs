using System;
using System.Collections.Generic;
using VideoOS.Platform;
using VideoOS.Platform.Client;

namespace InovaActions.Client
{
    class InovaActionsWorkSpaceToolbarPluginInstance : WorkSpaceToolbarPluginInstance
    {
        private Item _window;

        public InovaActionsWorkSpaceToolbarPluginInstance()
        {
        }

        public override void Init(Item window)
        {
            _window = window;

            Title = "InovaActions";
        }

        public override void Activate()
        {
            // Here you should put whatever action that should be executed when the toolbar button is pressed
        }

        public override void Close()
        {
        }

    }

    class InovaActionsWorkSpaceToolbarPlugin : WorkSpaceToolbarPlugin
    {
        public InovaActionsWorkSpaceToolbarPlugin()
        {
        }

        public override Guid Id
        {
            get { return InovaActionsDefinition.InovaActionsWorkSpaceToolbarPluginId; }
        }

        public override string Name
        {
            get { return "InovaActions"; }
        }

        public override void Init()
        {
            // TODO: remove below check when InovaActionsDefinition.InovaActionsWorkSpaceToolbarPluginId has been replaced with proper GUID
            if (Id == new Guid("22222222-2222-2222-2222-222222222222"))
            {
                System.Windows.MessageBox.Show("Default GUID has not been replaced for InovaActionsWorkSpaceToolbarPluginId!");
            }

            WorkSpaceToolbarPlaceDefinition.WorkSpaceIds = new List<Guid>() { ClientControl.LiveBuildInWorkSpaceId, ClientControl.PlaybackBuildInWorkSpaceId, InovaActionsDefinition.InovaActionsWorkSpacePluginId };
            WorkSpaceToolbarPlaceDefinition.WorkSpaceStates = new List<WorkSpaceState>() { WorkSpaceState.Normal };
        }

        public override void Close()
        {
        }

        public override WorkSpaceToolbarPluginInstance GenerateWorkSpaceToolbarPluginInstance()
        {
            return new InovaActionsWorkSpaceToolbarPluginInstance();
        }
    }
}
