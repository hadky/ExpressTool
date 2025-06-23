using xNet.Exceptions;
using xNet.Helper;

namespace xNet.ProxyProvider
{
    public   class LocalProxyProvider : ProxyProviderBase
    {
        private readonly string _filename;
        private   bool readed;
        /// <summary>
        /// 本地导入代理测试
        /// </summary>
        /// <param name="filename">接口名称</param>
        /// <param name="order">代理文件名</param> 
        /// <param name="proxyType">代理类型</param>
        public LocalProxyProvider(string name, string filename,   ProxyType proxyType= ProxyType.Http,bool enCheck=false) : base(name,  100, proxyType, enCheck)
        {
            _filename = filename;
        }

        protected override string GetProxyPage()
        {
            if (readed) return string.Empty;
            if(!FileUtil.IsFileExists(_filename)) throw new StopException($"代理文件不存在{_filename}");
            string text = FileUtil.ReadFile(_filename);
            readed = true;
            return text;
        }
    }
}
