using System.Collections.Generic;

namespace xNet.ProxyProvider
{
    public interface IProxyProvider
	{   
        /// <summary>
        /// 获取一个代理信息
        /// </summary>
        /// <returns></returns>
		List<ProxyClient> GetLstProxy();

        bool EnCheck {get; }

	}
}