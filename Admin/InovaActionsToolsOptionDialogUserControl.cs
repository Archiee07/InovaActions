using VideoOS.Platform.Admin;

namespace InovaActions.Admin
{
    public partial class InovaActionsToolsOptionDialogUserControl : ToolsOptionsDialogUserControl
    {
        public InovaActionsToolsOptionDialogUserControl()
        {
            InitializeComponent();
        }

        public override void Init()
        {
        }

        public override void Close()
        {
        }

        public string MyPropValue
        {
            set { textBoxPropValue.Text = value ?? ""; }
            get { return textBoxPropValue.Text; }
        }
    }
}
