using VideoOS.Platform.Client;

namespace InovaActions.Client
{
    public class InovaActionsWorkSpaceViewItemManager : ViewItemManager
	{
		public InovaActionsWorkSpaceViewItemManager() : base("InovaActionsWorkSpaceViewItemManager")
        {
        }

		public override ViewItemWpfUserControl GenerateViewItemWpfUserControl()
		{
            return new InovaActionsWorkSpaceViewItemWpfUserControl();
		}
	}
}
