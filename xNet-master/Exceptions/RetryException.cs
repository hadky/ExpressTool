using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using xNet.Logging;

namespace xNet.Exceptions
{
    public class RetryException : TaskException
    {
        /// <summary>
        /// 需要重新执行的异常
        /// </summary>
        /// <param name="reason"></param>
        public RetryException(string reason)
            : base(reason)
        {
            Logger.Default.Warning(reason);
        }
    }
}
