using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using VideoOS.Platform;

namespace InovaActions.Background.Shared
{
    public class LicenseItem : Item
    {
        private Item _parentItem;
        public LicenseItem(Item item) : base(item.FQID, item.Name)
        {
            _parentItem = item.GetParent();
            foreach (KeyValuePair<string, string> property in item.Properties)
            {
                Properties.Add(property.Key, property.Value);
            }
        }

        public LicenseItem(FQID fqid, string name, Item parentItem) : base(fqid, name)
        {
            _parentItem = parentItem;
        }

        public override Item GetParent()
        {
            return _parentItem;
        }

        public override List<Item> GetChildren()
        {
            List<Item> items = Configuration.Instance.GetItemConfigurations(InovaActionsDefinition.InovaActionsPluginId, this, InovaActionsDefinition.InovaActionsLicenseKind);

            return items;
        }
    }
}
