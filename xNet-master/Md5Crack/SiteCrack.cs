using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using xNet;
using xNet.Extensions;
using xNet.Helper;
using xNet.Logging;

namespace Md5Crack
{
    public abstract class SiteCrack :ICreack
    {
        internal static readonly HttpRequest _client = Http.CareteRequest();

        internal string AddClientIp()
        {
            var ip = Utility.GetRandomIP();
            _client.AddHeader("X-Forwarded-For", ip);
            _client.AddHeader("CLIENT_IP", ip);
            _client.AddHeader("REMOTE_ADDR", ip);
            _client.AddHeader("VIA", ip);
            return ip;
        }


        public virtual List<string> Md5Crack(string md5)
        {
            throw new NotImplementedException();
        }
    }
}
