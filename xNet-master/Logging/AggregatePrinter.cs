using System.Collections.Generic;
using System.Linq;

namespace xNet.Logging
{
    /// <summary>
    /// 多接口方式显示日志
    /// </summary>
    public class AggregatePrinter : IPrinter
    {
        private readonly List<IPrinter> _printers;

        /// <summary>
        /// 设置多个日志接口方式
        /// </summary>
        /// <param name="printers"></param>
        public AggregatePrinter(params IPrinter[] printers)
        {
            this._printers = printers.ToList<IPrinter>();
        }
        /// <summary>
        /// 设置多个日志接口方式
        /// </summary>
        /// <param name="printers"></param>
        public AggregatePrinter(List<IPrinter> printers)
        {
            _printers = printers;
            printers = this._printers;
        } 
        /// <summary>
        /// 通过接口打印出日志
        /// </summary>
        /// <param name="msg"></param>
        public void PrintLine(string msg)
        {
            foreach (IPrinter printer in this._printers)
            {
                printer?.PrintLine(msg);
            }
        }
    }
}
