using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using VideoOS.Platform;

namespace InovaActions.Background.Model
{
    [Serializable]
    public class UserHeartbeatMessage
    {
        public string userId { get; set; }
        public string userName { get; set; }
        public FQID userFQID { get; set; }
        public DateTime lastHeartbeat { get; set; }
    }
}
