using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using Amib.Threading;
using xNet.Exceptions;
using xNet.Helper;
using xNet.Logging;

namespace xNet.ProxyProvider
{
    /// <summary>
    ///     代理接口驱动管理类
    /// </summary>
    public class AggProxyManager
    {
        /// <summary>
        ///     可用代理池
        /// </summary>
        private static readonly ConcurrentDictionary<ProxyClient, int> ProxyDict =
            new ConcurrentDictionary<ProxyClient, int>();

        public static readonly ConcurrentBag<string> UsedIps = new ConcurrentBag<string>();

        /// <summary>
        ///     代理检测网址
        /// </summary>
        public static string CheckUrl;

        public static bool Geting;

        /// <summary>
        ///     代理 检测标志
        /// </summary>
        public static string CheckFlag;

        private static readonly SmartThreadPool _MHThreadPool;

        private readonly Mutex _mu = new Mutex();
        private int _index;

        /// <summary>
        ///     使用过的或者已添加的IP记录
        /// </summary>
        /// public static HashSet
        /// <string>
        ///     UsedIps = new HashSet
        ///     <string>
        ///         ();
        ///         <summary>
        ///             每个ip重复使用次数
        ///         </summary>
        public static int IpRepeat { get; set; }

        public int Count => ProxyDict.Count;


        /// <summary>
        ///     选择一个平台...
        /// </summary>
        /// <returns></returns>
        private IProxyProvider GetProxyProvider()
        {
            if (_index >= _providers.Count) //代理平台轮换
                _index = 0;
            var proxy = _providers[_index];
            _index++;
            return proxy;
        }

        /// <summary>
        ///     从平台提取IP
        /// </summary>
        private void GetLstProxy()
        {
            Geting = true;
            var provider = GetProxyProvider();
            var chk = provider.EnCheck;
            var lst = Function.RetryIfWebError(() => provider.GetLstProxy(), 100, exception =>
            {
                Thread.Sleep(3000);
                provider = GetProxyProvider(); //换平台 
            });
            lst.ForEach(s =>
            {
                if (!UsedIps.Contains(s.ToString()))
                {
                    UsedIps.Add(s.ToString());
                    if (provider.EnCheck)
                        _MHThreadPool.QueueWorkItem(() =>
                        {
                            if (CheckProxy(s))
                                ProxyDict.TryAdd(s, 0);
                        });
                    else
                        ProxyDict.TryAdd(s, 0);
                }
            });
            Geting = false;
        }

        /// <summary>
        ///     提取IP
        /// </summary>
        /// <returns></returns>
        public ProxyClient GetOneProxy(bool random = false)
        {
            ProxyClient str;
            try
            {
                _mu.WaitOne(); //先锁住
                if (ProxyDict.Count == 0)
                {
                    GetLstProxy();
                    Thread.Sleep(3000); //这里等待会全部有序等这个时间 。。。
                    throw new RetryException("IP库暂时为空");
                }
                int v;
                int oldValue;
                if (random)
                {
                    var count = ProxyDict.Count;
                    var index = Utility.GetRandom(0, count);
                    str = ProxyDict.Keys.ToList()[index];
                    oldValue = ProxyDict[str];
                    v = oldValue + 1;
                }
                else
                {
                    var kp = ProxyDict.Last(); //取最后一个。。可能会好点
                    str = kp.Key;
                    oldValue = kp.Value;
                    v = oldValue + 1;
                }
                if (v >= IpRepeat)
                    ProxyDict.TryRemove(str, out v);
                else
                    ProxyDict.TryUpdate(str, v, oldValue);
                if (!UsedIps.Contains(str.Host))
                    UsedIps.Add(str.Host);
            }
            finally
            {
                _mu.ReleaseMutex();
            }
            return str;
        }

        /// <summary>
        ///     添加代理接口
        /// </summary>
        /// <param name="proxyProviders"></param>
        public void AddProviders(IProxyProvider proxyProviders)
        {
            string proxy;
            _mu.WaitOne();
            try
            {
                _providers.Add(proxyProviders);
            }
            finally
            {
                _mu.ReleaseMutex();
            }
        }

        public static bool CheckProxy(ProxyClient proxyClient)
        {
            try
            {
                //proxyClient.ConnectTimeout = 3000; //2秒的连接以前估计也就没有什么用了
                //var uri = new Uri(CheckUrl);
                //proxyClient.CreateConnection(uri.Host, uri.Port);
                using (var request = new HttpRequest())
                {
                    request.UserAgent = Http.ChromeUserAgent();
                    request.Proxy = proxyClient;
                    request.AllowAutoRedirect = true;
                    request.CharacterSet = Encoding.Default;
                    request.ConnectTimeout = 3000;
                    request.ReadWriteTimeout = 5000;
                    var connent = request.Get(CheckUrl).ToString();
                    if (connent.Contains(CheckFlag))
                    {
                        //Logger.Default.Debug("【Ip代理库】{1} 添加一条有用代理:  = {0}", proxy, Name);

                        FileUtil.WriteFile($"proxy/proxy{proxyClient.Type}.txt", proxyClient.ToString(), true);
                        return true;
                    }
                    //MaximumAutomaticRedirections = 20,
                    //MaximumKeepAliveRequests = 100,  
                }
                //判断有效性 根据百度标志 
                return false;
            }
            catch (Exception ex)
            {
                Logger.Default.Info(ex.Message);
                return false;
            }
        }

        #region 接口构造

        /// <summary>
        ///     代理驱动平台集合
        /// </summary>
        private readonly List<IProxyProvider> _providers;

        static AggProxyManager()
        {
            var stp = new STPStartInfo(); //线程详细配置参数 
            {
                stp.AsReadOnly();
                stp.CallToPostExecute = CallToPostExecute.Always;
                stp.DisposeOfStateObjects = true;
                stp.IdleTimeout = 3000;
                stp.MaxWorkerThreads = 100;
                stp.FillStateWithArgs = true;
                stp.MinWorkerThreads = 20;
                stp.StartSuspended = false;
            }
            _MHThreadPool = new SmartThreadPool(stp);
        }

        public AggProxyManager(List<IProxyProvider> proxyProviders, int ipRepeat,
            string checkUrl = "http://wenku.baidu.com/?fr=tieba", string checkFlag = "百度文库")
        {
            CheckUrl = checkUrl;
            CheckFlag = checkFlag;
            IpRepeat = ipRepeat;
            _providers = proxyProviders;
            object[] count = {_providers.Count};
            Logger.Default.Debug("可用代理提供商数量：{0}", count);
            if (_providers.Count == 0)
                throw new InvalidOperationException("代理列表不能为空");
            Utility.StartThread(() =>
            {
                if (!Geting && ProxyDict.Count < 50) //安全库存
                    GetLstProxy();
                Thread.Sleep(3000);
            });
        }

        #endregion
    }
}