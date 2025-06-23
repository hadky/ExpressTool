using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace xNet.Exceptions
{
   public class FinishException : TaskException
    {
        public string _Type = "";

        public FinishException(string type)
            : base(type)
        {
            this._Type = type;
        }

        public FinishException(string type, string msg)
            : base(msg)
        {
            this._Type = type;
        }
    }
}
