namespace xNet.ProxyProvider
{
    /// <summary>
    ///     网页上实时获取代理驱动
    /// </summary>
    public class RomteProxyProvider : ProxyProviderBase
    {
        private readonly string _proxyurl;
        private readonly int Minpage=1;
        private readonly int Maxpage=100;
        private int nowpage=1;
        /// <summary>
        /// 构造获取Ip的接口
        /// </summary>
        /// <param name="webname">提供商名称</param>
        /// <param name="url">提取网页</param>
        /// <param name="getCacheCount">每次取的数量</param>
        /// <param name="proxyType">获取的代理类型</param>
        /// <param name="enCheck">入库前是否检查</param>
        public RomteProxyProvider(string webname, string url, bool enCheck = false, ProxyType proxyType= ProxyType.Http,  int getCacheCount = 100, int minpage=1,int maxpage=4000)
            : base(webname, getCacheCount, proxyType, enCheck)
        {
            Minpage = minpage;
            Maxpage = maxpage;
            _proxyurl = url;
        }

        protected override string GetProxyPage()
        {
            var str = _proxyurl;
            var maxCachedIp = GetCacheCount;
            if (nowpage < Minpage || nowpage > Maxpage)
            {
                nowpage = Minpage;
            }
            var str1 = str.Replace("{数量}", maxCachedIp.ToString());
             str1 = str.Replace("{页码}", nowpage.ToString());
            var text = GetHtml(str1);
            nowpage++;
            return text;
        }
    }
}