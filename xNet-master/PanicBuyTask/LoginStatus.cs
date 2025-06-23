using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace xNet.PanicBuyTask
{
    public enum LoginStatus
    {
        NotLogin = 0,
        LoginInited = 10,
        WrongPassword = 20,
        Blacked = 30,
        FailWithMaxLogin = 40

    }

}
