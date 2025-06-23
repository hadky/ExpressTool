using System;

namespace xNet
{
    internal static class ProxyHelper
    {
        public static ProxyClient Parse(ProxyType proxyType, string proxyAddress)
        {
            #region Проверка параметров

            if (proxyAddress == null)
            {
                throw new ArgumentNullException("proxyAddress");
            }

            if (proxyAddress.Length == 0)
            {
                throw ExceptionHelper.EmptyString("proxyAddress");
            }

            #endregion

            var values = proxyAddress.Split(':');

            var port = 0;
            var host = values[0];

            if (values.Length >= 2)
            {
                #region Получение порта

                try
                {
                    port = int.Parse(values[1]);
                }
                catch (Exception ex)
                {
                    if (ex is FormatException || ex is OverflowException)
                    {
                        throw new FormatException(
                            Resources.InvalidOperationException_ProxyClient_WrongPort, ex);
                    }

                    throw;
                }

                if (!ExceptionHelper.ValidateTcpPort(port))
                {
                    throw new FormatException(
                        Resources.InvalidOperationException_ProxyClient_WrongPort);
                }

                #endregion
            }

            string username = null;
            string password = null;

            if (values.Length >= 3)
            {
                username = values[2];
            }

            if (values.Length >= 4)
            {
                password = values[3];
            }

            return CreateProxyClient(proxyType, host, port, username, password);
        }

        public static ProxyClient CreateProxyClient(ProxyType proxyType, string host = null,
            int port = 0, string username = null, string password = null)
        {
            switch (proxyType)
            {
                case ProxyType.Http:
                    return (port == 0) ?
                        new HttpProxyClient(host) : new HttpProxyClient(host, port, username, password);

                case ProxyType.Socks4:
                    return (port == 0) ?
                        new Socks4ProxyClient(host) : new Socks4ProxyClient(host, port, username);

                case ProxyType.Socks4a:
                    return (port == 0) ?
                        new Socks4aProxyClient(host) : new Socks4aProxyClient(host, port, username);

                case ProxyType.Socks5:
                    return (port == 0) ?
                        new Socks5ProxyClient(host) : new Socks5ProxyClient(host, port, username, password);

                default:
                    throw new InvalidOperationException();
            }
        }

        public static bool TryParse(ProxyType proxyType, string proxyAddress, out ProxyClient result)
        {
            result = null;
            if (string.IsNullOrEmpty(proxyAddress))
            {
                return false;
            }
            var values = proxyAddress.Split(':');

            var port = 0;
            var host = values[0];

            if (values.Length >= 2)
            {
                if (!int.TryParse(values[1], out port) || !ExceptionHelper.ValidateTcpPort(port))
                {
                    return false;
                }
            }

            string username = null;
            string password = null;

            if (values.Length >= 3)
            {
                username = values[2];
            }

            if (values.Length >= 4)
            {
                password = values[3];
            }

            try
            {
                result =  CreateProxyClient(proxyType, host, port, username, password);
            }
            catch (InvalidOperationException)
            {
                return false;
            }

            return true;
        }
    }

 
}