using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using xNet.Helper;

namespace xNet.Server
{
 public   class WebServerBase:IServer
    { 
        public readonly string Addr;
        protected Config _config=null;
         
        /// <summary>
        /// 构造服务器
        /// </summary>
       public WebServerBase(string server)
        {
            Addr = server; 
        }
        public virtual Config GetConfig(bool isCache = true)
     {
         throw new NotImplementedException();
     }

     public virtual void Push(string fmt, params object[] args)
     {
         throw new NotImplementedException();
     }

     public virtual List<string> Request()
     {
         throw new NotImplementedException();
     }

     public virtual void Release()
     {
         throw new NotImplementedException();
     }


    }
}
