using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Text;

namespace xNet
{
    /// <summary>
    ///     介绍了链条从不同的代理服务器.
    /// </summary>
    public class ChainProxyClient : ProxyClient
    {
        #region Поля (закрытые)

        #endregion
 
        public ChainProxyClient(bool enableShuffle = false)
            : base(ProxyType.Chain)
        {
            EnableShuffle = enableShuffle;
        }

        #region Статические поля (закрытые)

        [ThreadStatic] private static Random _rand;

        private static Random Rand
        {
            get
            {
                if (_rand == null)
                    _rand = new Random();
                return _rand;
            }
        }

        #endregion

        #region Свойства (открытые)

        public bool EnableShuffle { get; set; }


        public List<ProxyClient> Proxies { get; } = new List<ProxyClient>();

        #region Переопределённые
       public override string Host
        {
            get { throw new NotSupportedException(); }
            set { throw new NotSupportedException(); }
        }

        public override int Port
        {
            get { throw new NotSupportedException(); }
            set { throw new NotSupportedException(); }
        }

        public override string Username
        {
            get { throw new NotSupportedException(); }
            set { throw new NotSupportedException(); }
        }

      public override string Password
        {
            get { throw new NotSupportedException(); }
            set { throw new NotSupportedException(); }
        }

         public override int ConnectTimeout
        {
            get { throw new NotSupportedException(); }
            set { throw new NotSupportedException(); }
        }

        public override int ReadWriteTimeout
        {
            get { throw new NotSupportedException(); }
            set { throw new NotSupportedException(); }
        }

        #endregion

        #endregion

        #region Методы (открытые)
 
        public override TcpClient CreateConnection(string destinationHost, int destinationPort,
            TcpClient tcpClient = null)
        {
            #region Проверка состояния 
            if (Proxies.Count == 0)
            {
                throw new InvalidOperationException(
                    Resources.InvalidOperationException_ChainProxyClient_NotProxies);
            } 
            #endregion

            List<ProxyClient> proxies;

            if (EnableShuffle)
            {
                proxies = Proxies.ToList();

                // Перемешиваем прокси.
                for (var i = 0; i < proxies.Count; i++)
                {
                    var randI = Rand.Next(proxies.Count);

                    var proxy = proxies[i];
                    proxies[i] = proxies[randI];
                    proxies[randI] = proxy;
                }
            }
            else
            {
                proxies = Proxies;
            }

            var length = proxies.Count - 1;
            var curTcpClient = tcpClient;

            for (var i = 0; i < length; i++)
            {
                curTcpClient = proxies[i].CreateConnection(
                    proxies[i + 1].Host, proxies[i + 1].Port, curTcpClient);
            }

            curTcpClient = proxies[length].CreateConnection(
                destinationHost, destinationPort, curTcpClient);

            return curTcpClient;
        }

           public override string ToString()
        {
            var strBuilder = new StringBuilder();

            foreach (var proxy in Proxies)
            {
                strBuilder.AppendLine(proxy.ToString());
            }

            return strBuilder.ToString();
        }

            public virtual string ToExtendedString()
        {
            var strBuilder = new StringBuilder();

            foreach (var proxy in Proxies)
            {
                strBuilder.AppendLine(proxy.ToExtendedString());
            }

            return strBuilder.ToString();
        }

        #region 添加代理的方法
 
        public void AddProxy(ProxyClient proxy)
        {
            #region Проверка параметров

            if (proxy == null)
            {
                throw new ArgumentNullException("proxy");
            }

            #endregion

            Proxies.Add(proxy);
        }

           public void AddHttpProxy(string proxyAddress)
        {
            Proxies.Add(HttpProxyClient.Parse(proxyAddress));
        }

          public void AddSocks4Proxy(string proxyAddress)
        {
            Proxies.Add(Socks4ProxyClient.Parse(proxyAddress));
        }
        public void AddSocks4aProxy(string proxyAddress)
        {
            Proxies.Add(Socks4aProxyClient.Parse(proxyAddress));
        }

          public void AddSocks5Proxy(string proxyAddress)
        {
            Proxies.Add(Socks5ProxyClient.Parse(proxyAddress));
        }

        #endregion

        #endregion
    }
}