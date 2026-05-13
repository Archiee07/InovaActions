using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static InovaActions.InovaActionsDefinition;

namespace InovaActions.Background.Model
{
    public class UserModel
    {
        public string userId { get; set; }
        public string userName { get; set; }
        public string fullyQualifiedUserName { get; set; }
        public string applicationName { get; set; }
        public UserSessionEventType userActionType { get; set; }


    }
}
