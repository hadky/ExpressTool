using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace xNet.Exceptions
{
  public  class ErrorException : TaskException
    {
        public string _Type = "";

        public ErrorException(string type)
            : base(type)
        {
            this._Type = type;
        }

        public ErrorException(string type, string msg)
            : base(msg)
        {
            this._Type = type;
        }
    }
}
