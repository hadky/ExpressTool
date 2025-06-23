using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using xNet.Exceptions;
using xNet.Extensions;
using xNet.Helper;
using xNet.Logging;

namespace xNet.ProxyProvider
{
    /// <summary>
    ///     代理驱动基类
    /// </summary>
    public abstract class ProxyProviderBase : IProxyProvider
    { 
        /// <summary>
        ///     代理类型
        /// </summary>
        protected ProxyType _type; 
        /// <summary>
        ///     接口名称
        /// </summary>
        public string Name { get; }
        /// <summary>
        ///     每次提取个数
        /// </summary>
        internal int GetCacheCount { get; } 

        public bool EnCheck { get; }
        
        /// <summary>
        ///     构造
        /// </summary>
        /// <param name="name">接口名</param> 
        /// <param name="getCacheCount">最大缓存数量</param> 
        protected ProxyProviderBase(string name, int getCacheCount, ProxyType proxyType,bool chk)
        {
            Name = name;
            GetCacheCount = getCacheCount;
            _type = proxyType;
            EnCheck = chk;
            Logger.Default.Debug($"{name}: 提取数量={getCacheCount} 代理类型={proxyType}"); 
        }

        protected string GetHtml(string url)
        {
            var connent = string.Empty;
            try
            {
                using (var request = new HttpRequest())
                {
                    request.UserAgent = Http.ChromeUserAgent();
                    request.AllowAutoRedirect = true;
                    request.CharacterSet = Encoding.UTF8;
                    request.ConnectTimeout = 2000;
                    request.ReadWriteTimeout = 3000;
                    connent = request.Get(url).ToString();
                }
            }
            catch (Exception ex)
            {
             //   Logger.Default.Debug($"【Ip代理库】{Name}请求失败");
            }
            return connent;
        }
 
        protected abstract string GetProxyPage();
        public List<ProxyClient> GetLstProxy()
        {
           // Logger.Default.Debug($"【Ip代理库】{Name} 开始获取IP: 请求量:  = {GetCacheCount}");
            string proxyPage=string.Empty;
            Function.IgnoreException(() =>
            {
                proxyPage = GetProxyPage();
            });
            if (proxyPage.IsNullOrEmpty())
            {
                throw new RetryException($"【Ip代理库】{Name}请求IP为空，准备下一次请求");
            }

            //提取到的临时IP
            var strs = Utility.GetProxyList(proxyPage);
            if (strs.Count == 0)
            {
                
                throw new RetryException($"【Ip代理库】{Name}请求IP都已存在，准备下一次请求");
            } 
            var lstProxy = new List<ProxyClient>();
            strs.ForEach(s =>
            {
                ProxyClient result;
                if (!AggProxyManager.UsedIps.Contains(s) && ProxyHelper.TryParse(_type, s, out result))
                {
                    lstProxy.Add(result);
                }
            }); 
            Logger.Default.Info($"【Ip代理库】{Name} 获取完毕，实际返回量:  = {lstProxy.Count}");
            return lstProxy;
        }
    }
}