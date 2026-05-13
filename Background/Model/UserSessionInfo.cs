using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InovaActions.Background.Model
{
    public class UserSessionInfo
    {
       // public int LoginSequenceNumber { get; set; } 
        public DateTime LoginDateTime { get; set; }
        public bool IsLoggedOut { get; set; } 
        public DateTime? LogoutDateTime { get; set; } 

        //public string MachineName { get; set; }   
        // public string Browser { get; set; }
    }
}
