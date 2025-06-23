using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace xNet.Exceptions
{
    public class StopException : TaskException
    {
        public StopException(string msg)
            : base(msg)
        {
        }
    }
}
