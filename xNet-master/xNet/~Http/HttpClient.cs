using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Security;
using System.Text;
using xNet.Extensions;

namespace xNet
{
    public class HttpClient
    { 
        /// <summary>
        /// Cookie容器
        /// </summary>
        public CookieManager CookieManager;
        #region Http 参数设置 
        /// <summary>
        /// 浏览器属性是否同意重定向
        /// </summary>
        public bool AllowAutoRedirect { get; set; }
        private int _maximumAutomaticRedirections = 5;
        /// <summary>
        ///  浏览器属性最大重定向次数
        /// </summary>
        public int MaximumAutomaticRedirections
        {
            get { return _maximumAutomaticRedirections; }
            set
            { 

                if (value < 1)
                {
                    _maximumAutomaticRedirections = 1;
                    return;
                }  
                _maximumAutomaticRedirections = value;
            }
        }
        /// <summary>
        /// 浏览器属性连接超时时间
        /// </summary>
        private int _connectTimeout = 60 * 1000;
        /// <summary>
        /// 浏览器属性连接超时时间
        /// </summary>
        public int ConnectTimeout
        {
            get { return _connectTimeout; }
            set
            {
                if (value < 0)
                {
                    value = 1;
                    return;
                }
                _connectTimeout = value;
            }
        }
        /// <summary>
        /// 浏览器属性读取等待时间
        /// </summary>
        private int _readWriteTimeout = 60 * 1000;
        /// <summary>
        /// 浏览器属性读取等待时间
        /// </summary>
        public int ReadWriteTimeout
        {
            get { return _readWriteTimeout; }
            set
            {
                if (value < 0)
                {
                    value = 1;
                    return;
                }

                _readWriteTimeout = value;
            }
        }

        /// <summary>
        ///  浏览器属性是否同意协议错误
        /// </summary>
        public bool IgnoreProtocolErrors { get; set; }

        /// <summary>
        ///  浏览器属性是否启用KeepAlive
        /// </summary>
        public bool KeepAlive { get; set; }
        /// <summary>
        /// 浏览器属性KeepAlive 存活时间
        /// </summary>
        private int _keepAliveTimeout = 30 * 1000;
        /// <summary>
        /// 浏览器属性KeepAlive 存活时间
        /// </summary>
        public int KeepAliveTimeout
        {
            get { return _keepAliveTimeout; }
            set
            {
                if (value < 0)
                {
                    value = 1;
                    return;
                }

                _keepAliveTimeout = value;
            }
        }
        /// <summary>
        ///浏览器属性最大连接数
        /// </summary>
        private int _keepAliveRequestCount;
        /// <summary>
        /// 浏览器属性最大长连接数
        /// </summary>
        private int _maximumKeepAliveRequests = 100;
        /// <summary>
        /// 浏览器属性最大长连接数
        /// </summary>
        public int MaximumKeepAliveRequests
        {
            get { return _maximumKeepAliveRequests; }
            set
            {
                #region Проверка параметра

                if (value < 1)
                {
                    _maximumKeepAliveRequests = 1;
                }

                #endregion

                _maximumKeepAliveRequests = value;
            }
        }

        /// <summary>
        /// 浏览器属性是否能够重新连接
        /// </summary>
        public bool Reconnect { get; set; }

        /// <summary>
        /// 浏览器属性重新连接的最大次数
        /// </summary>
        private int _reconnectLimit = 3;
        /// <summary>
        /// 浏览器属性返回或设置，重新连接重试的最大次数.
        /// </summary>
        public int ReconnectLimit
        {
            get { return _reconnectLimit; }
            set
            {
                #region Проверка параметра

                if (value < 1)
                {
                    _reconnectLimit = 1;
                }

                #endregion

                _reconnectLimit = value;
            }
        }
        /// <summary>
        /// 浏览器属性重新连接等待毫秒
        /// </summary>
        private int _reconnectDelay = 100;
        /// <summary>
        ///  浏览器属性重新连接等待时间以毫秒为单位 。
        /// </summary>
        public int ReconnectDelay
        {
            get { return _reconnectDelay; }
            set
            {
                if (value < 0)
                {
                    value = 1;
                }
                _reconnectDelay = value;
            }
        }
        #region 默认Head.等同于浏览器的固定Head
        private readonly Dictionary<string, string> _permanentHeaders = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        /// <summary>
        ///     保护的Http头
        /// </summary>
        private static readonly List<string> ClosedHeaders = new List<string>
        {
            "Accept-Encoding",
            "Content-Length",
            "Content-Type",
            "Connection",
            "Proxy-Connection",
            "Host"
        };
        /// <summary>
        ///     返回或设置HTTP标头.
        /// </summary>
        public string this[string headerName]
        {
            get
            {
                #region Проверка параметра

                if (headerName == null)
                {
                    throw new ArgumentNullException("headerName");
                }

                if (headerName.Length == 0)
                {
                    throw ExceptionHelper.EmptyString("headerName");
                }

                #endregion

                string value;

                if (!_permanentHeaders.TryGetValue(headerName, out value))
                {
                    value = string.Empty;
                }

                return value;
            }
            set
            {
                #region Проверка параметра

                if (headerName == null)
                {
                    throw new ArgumentNullException("headerName");
                }

                if (headerName.Length == 0)
                {
                    throw ExceptionHelper.EmptyString("headerName");
                }

                if (IsClosedHeader(headerName))
                {
                    throw new ArgumentException(string.Format(
                        Resources.ArgumentException_HttpRequest_SetNotAvailableHeader, headerName), "headerName");
                }

                #endregion

                if (string.IsNullOrEmpty(value))
                {
                    _permanentHeaders.Remove(headerName);
                }
                else
                {
                    _permanentHeaders[headerName] = value;
                }
            }
        }
        /// <summary>
        ///     返回或设置HTTP标头.
        /// </summary>
        public string this[HttpHeader header]
        {
            get { return this[Http.Headers[header]]; }
            set { this[Http.Headers[header]] = value; }
        }
        // 验证是否关闭这个Head.
        private bool IsClosedHeader(string name)
        {
            return ClosedHeaders.Contains(name, StringComparer.OrdinalIgnoreCase);
        }
        #endregion 
        /// <summary>
        /// 浏览器属性当前的查询所使用的区域语言.
        /// </summary>
        public CultureInfo Culture { get; set; }

        /// <summary>
        /// 浏览器属性返回或设置采用的编码.
        /// </summary>
        public Encoding CharacterSet { get; set; }

        /// <summary>
        /// 浏览器属性是否需要编码的内容
        /// </summary>
        public bool EnableEncodingContent { get; set; }

        /// <summary>
        /// 浏览器属性用户名
        /// </summary>
        public string Username { get; set; }

        /// <summary>
        /// 浏览器属性密码
        /// </summary>
        public string Password { get; set; }

        /// <summary>
        /// 浏览器属性浏览器标志UserAgent
        /// </summary>
        public string UserAgent
        {
            get { return this["User-Agent"]; }
            set { this["User-Agent"] = value; }
        }


        /// <summary>
        ///     来路
        /// </summary>
        public string Referer
        {
            get { return this["Referer"]; }
            set { this["Referer"] = value; }
        }

        /// <summary>
        ///     授权头
        /// </summary>
        public string Authorization
        {
            get { return this["Authorization"]; }
            set { this["Authorization"] = value; }
        }
        /// <summary>
        ///     代理对象
        /// </summary>
        public ProxyClient Proxy { get; set; }
        /// <summary>
        ///     证书回调
        /// </summary>
        public RemoteCertificateValidationCallback SslCertificateValidatorCallback;
        #endregion
         
        /// <summary>
        ///     Head头集合
        /// </summary>
        private Dictionary<string, string> _temporaryHeaders;
        /// <summary>
        /// 内部创建一个请求对象
        /// </summary>
        /// <returns></returns>
        private HttpRequest Create(string referer ="" , Encoding characterSet=null,string userAgent="")
        {
            var request = new HttpRequest
            {
                #region 这些基本上每次请求都是固定的
                AllowAutoRedirect = AllowAutoRedirect,
                MaximumAutomaticRedirections = MaximumAutomaticRedirections,
                MaximumKeepAliveRequests = MaximumKeepAliveRequests,
                ConnectTimeout = ConnectTimeout,
                ReadWriteTimeout = ReadWriteTimeout,
                IgnoreProtocolErrors = IgnoreProtocolErrors,
                KeepAlive = KeepAlive,
                KeepAliveTimeout = KeepAliveTimeout,
                Reconnect = Reconnect,
                ReconnectDelay = ReconnectDelay,
                ReconnectLimit = ReconnectLimit,
                Culture = Culture,
                Proxy = Proxy,
                SslCertificateValidatorCallback = SslCertificateValidatorCallback,
                EnableEncodingContent = EnableEncodingContent,
                Username = Username,
                Password = Password,
                Authorization = Authorization, 
                #endregion 
                CharacterSet = CharacterSet,///
                UserAgent = UserAgent,///
                Referer = Referer,/// 
            };
            if(!referer.IsNullOrEmpty()) request.Referer = referer;
            if (characterSet != null) request.CharacterSet = characterSet;
            if (!userAgent.IsNullOrEmpty()) request.UserAgent = userAgent;
            return request;
        }
        
    }
}