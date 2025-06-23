using System.Collections.Generic;
using xNet.Helper;

namespace xNet.Server
{
    public interface IServer
    {
        
        /// <summary>
        ///     获取配置
        /// </summary>
        /// <returns></returns>
        Config GetConfig(bool isCache = true);

        /// <summary>
        ///     写入消息
        /// </summary>
        /// <param name="fmt"></param>
        /// <param name="args"></param>
        void Push(string fmt, params object[] args);

        /// <summary>
        ///     请求服务器上的账号
        /// </summary>
        /// <returns></returns>
        List<string> Request();

        /// <summary>
        ///     释放本机账号
        /// </summary>
        void Release();
    }
}