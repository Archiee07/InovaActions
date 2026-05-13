using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using InovaActions.Background.Model;
using VideoOS.Platform;
using VideoOS.Platform.ConfigurationItems;

namespace InovaActions.Admin
{
    class UserItem: Item
    {
        private Item _parentItem;

        public UserItem(Item item) : base(item.FQID, item.Name)
        {
            _parentItem = item.GetParent();
            foreach (KeyValuePair<string, string> property in item.Properties)
            {
                Properties.Add(property.Key, property.Value);
            }
        }
        public UserItem(FQID fqid, string name, Item parentItem) : base(fqid, name)
        {
            _parentItem = parentItem;
        }

        public override Item GetParent()
        {
            return _parentItem;
        }

        public override List<Item> GetChildren()
        {
            //List<Item> items = Configuration.Instance.GetItemConfigurations(InovaActionsDefinition.InovaActionsPluginId, this, InovaActionsDefinition.InovaActionsUserKind);

            //return items;
            var items = new List<Item>();

            // 1. Get all management servers
            IList<Item> serverItems = Configuration.Instance.GetItemsByKind(Kind.Server);
            foreach (Item serverItem in serverItems)
            {
                var mgmtServer = new ManagementServer(serverItem.FQID);

                // 2. Get the BasicUserFolder
                BasicUserFolder folder = mgmtServer.BasicUserFolder;
                if (folder == null) continue;

                // 3. Wrap each BasicUser as an Item for your plugin
                foreach (BasicUser user in folder.BasicUsers)
                {

                    items.Add(new Item(
                    new FQID(serverItem.FQID.ServerId, FolderType.No, InovaActionsDefinition.InovaActionsUserKind)
                    {
                        /*ParentId = parentNode.FQID.ObjectId*/  // assign parent
                        ObjectId = Guid.NewGuid()
                    },
                    user.DisplayName
                    ));
                }
            }
           
            return items;

        }
    }
}

