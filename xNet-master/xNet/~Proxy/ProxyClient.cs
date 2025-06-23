using System;
using System.Net.Sockets;
using System.Security;
using System.Text;
using System.Threading;

namespace xNet
{
    /// <summary>
    ///  代理客户端
    /// </summary>
    public abstract class ProxyClient : IEquatable<ProxyClient>
    {
        protected int _connectTimeout = 60000;
        protected string _host;
        protected string _password;
        protected int _port = 1;
        protected int _readWriteTimeout = 60000;

        protected ProxyType _type;
        protected string _username;

        protected internal ProxyClient(ProxyType proxyType)
        {
            _type = proxyType;
        }

        protected internal ProxyClient(ProxyType proxyType, string address, int port)
        {
            _type = proxyType;
            _host = address;
            _port = port;
        }

        protected internal ProxyClient(ProxyType proxyType, string address, int port, string username, string password)
        {
            _type = proxyType;
            _host = address;
            _port = port;
            _username = username;
            _password = password;
        } 
        public virtual ProxyType Type
        {
            get { return _type; }
        }

        public virtual string Host
        {
            get { return _host; }
            set
            {
                if (value == null)
                {
                    throw new ArgumentNullException("Host");
                }

                if (value.Length == 0)
                {
                    throw ExceptionHelper.EmptyString("Host");
                }

                _host = value;
            }
        } 
        public virtual int Port
        {
            get { return _port; }
            set
            {
                #region Проверка параметра

                if (!ExceptionHelper.ValidateTcpPort(value))
                {
                    throw ExceptionHelper.WrongTcpPort("Port");
                }

                #endregion

                _port = value;
            }
        }

        public virtual string Username
        {
            get { return _username; }
            set
            {
                #region Проверка параметра

                if (value != null && value.Length > 255)
                {
                    throw new ArgumentOutOfRangeException("Username", string.Format(Resources.ArgumentOutOfRangeException_StringLengthCanNotBeMore, 255));
                }

                #endregion

                _username = value;
            }
        }


        public virtual string Password
        {
            get { return _password; }
            set
            {
                #region Проверка параметра

                if (value != null && value.Length > 255)
                {
                    throw new ArgumentOutOfRangeException("Password", string.Format(
                        Resources.ArgumentOutOfRangeException_StringLengthCanNotBeMore, 255));
                }

                #endregion

                _password = value;
            }
        }

        public virtual int ConnectTimeout
        {
            get { return _connectTimeout; }
            set
            {
                #region Проверка параметра

                if (value < 0)
                {
                    throw ExceptionHelper.CanNotBeLess("ConnectTimeout", 0);
                }

                #endregion

                _connectTimeout = value;
            }
        }

        public virtual int ReadWriteTimeout
        {
            get { return _readWriteTimeout; }
            set
            {
                #region Проверка параметра

                if (value < 0)
                {
                    throw ExceptionHelper.CanNotBeLess("ReadWriteTimeout", 0);
                }

                #endregion

                _readWriteTimeout = value;
            }
        }

        public bool Equals(ProxyClient proxy)
        {
            if (proxy == null || _host == null)
            {
                return false;
            }

            if (_host.Equals(proxy._host,
                StringComparison.OrdinalIgnoreCase) && _port == proxy._port)
            {
                return true;
            }

            return false;
        }

        public static ProxyClient Parse(ProxyType proxyType, string proxyAddress)
        {
            return ProxyHelper.Parse(proxyType, proxyAddress);
        } 
        public static bool TryParse(ProxyType proxyType, string proxyAddress, out ProxyClient result)
        {
            return ProxyHelper.TryParse(proxyType, proxyAddress,out result);
        }

        public abstract TcpClient CreateConnection(string destinationHost, int destinationPort,
            TcpClient tcpClient = null);

        public override string ToString()
        {
            return $"{_host}:{_port}";
        }

        public virtual string ToExtendedString()
        {
            var strBuilder = new StringBuilder();

            strBuilder.AppendFormat("{0}:{1}", _host, _port);

            if (!string.IsNullOrEmpty(_username))
            {
                strBuilder.AppendFormat(":{0}", _username);

                if (!string.IsNullOrEmpty(_password))
                {
                    strBuilder.AppendFormat(":{0}", _password);
                }
            }

            return strBuilder.ToString();
        }

        public override int GetHashCode()
        {
            if (string.IsNullOrEmpty(_host))
            {
                return 0;
            }

            return _host.GetHashCode() ^ _port;
        }

        public override bool Equals(object obj)
        {
            var proxy = obj as ProxyClient;

            if (proxy == null)
            {
                return false;
            }

            return Equals(proxy);
        }

        protected TcpClient CreateConnectionToProxy()
        {
            TcpClient tcpClient = null;

            #region Создание подключения

            tcpClient = new TcpClient();
            Exception connectException = null;
            var connectDoneEvent = new ManualResetEventSlim();

            try
            {
                tcpClient.BeginConnect(_host, _port, ar =>
                {
                    if (tcpClient.Client != null)
                    {
                        try
                        {
                            tcpClient.EndConnect(ar);
                        }
                        catch (Exception ex)
                        {
                            connectException = ex;
                        }

                        connectDoneEvent.Set();
                    }
                }, tcpClient
                    );
            }
                #region Catch's

            catch (Exception ex)
            {
                tcpClient.Close();

                if (ex is SocketException || ex is SecurityException)
                {
                    throw NewProxyException(Resources.ProxyException_FailedConnect, ex);
                }

                throw;
            }

            #endregion

            if (!connectDoneEvent.Wait(_connectTimeout))
            {
                tcpClient.Close();
                throw NewProxyException(Resources.ProxyException_ConnectTimeout);
            }

            if (connectException != null)
            {
                tcpClient.Close();

                if (connectException is SocketException)
                {
                    throw NewProxyException(Resources.ProxyException_FailedConnect, connectException);
                }
                throw connectException;
            }

            if (!tcpClient.Connected)
            {
                tcpClient.Close();
                throw NewProxyException(Resources.ProxyException_FailedConnect);
            }

            #endregion

            tcpClient.SendTimeout = _readWriteTimeout;
            tcpClient.ReceiveTimeout = _readWriteTimeout;

            return tcpClient;
        }

        protected void CheckState()
        {
            if (string.IsNullOrEmpty(_host))
            {
                throw new InvalidOperationException(
                    Resources.InvalidOperationException_ProxyClient_WrongHost);
            }

            if (!ExceptionHelper.ValidateTcpPort(_port))
            {
                throw new InvalidOperationException(
                    Resources.InvalidOperationException_ProxyClient_WrongPort);
            }

            if (_username != null && _username.Length > 255)
            {
                throw new InvalidOperationException(
                    Resources.InvalidOperationException_ProxyClient_WrongUsername);
            }

            if (_password != null && _password.Length > 255)
            {
                throw new InvalidOperationException(
                    Resources.InvalidOperationException_ProxyClient_WrongPassword);
            }
        }

        protected ProxyException NewProxyException(
            string message, Exception innerException = null)
        {
            return new ProxyException(string.Format(
                message, ToString()), this, innerException);
        }
    }
}