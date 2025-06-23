using System.Threading;
using xNet;
using xNet.Helper;
using xNet.Logging;
using xNet.ProxyProvider;

namespace Md5Crack
{
public    static class ProxyManager
    {
        //多代理平台管理
        public static AggProxyManager aggproxy;
        public static ProxyClient GetProxy()
        {
            var proxy = Function.RetryIfWebError(() => aggproxy.GetOneProxy(), 10, exception => { Thread.Sleep(5000); });
            Logger.Default.Info($"从代理池取一代理:【{proxy}】,可用余量【{aggproxy.Count}】");
            return proxy;
        }
    }
}
