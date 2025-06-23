using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security;
using System.Security.Authentication;
using System.Text;
using System.Threading;
using xNet.Extensions;
using xNet.Helper;

namespace xNet
{
    /// <inheritdoc />
    /// <summary>
    ///     Http请求类
    /// </summary>
    public class HttpRequest : IDisposable
    {
        private MultipartContent AddedMultipartData =>
            _temporaryMultipartContent ?? (_temporaryMultipartContent = new MultipartContent());

        /// <summary>
        ///     克隆自己并复制Cookie
        /// </summary>
        /// <returns></returns>
        public HttpRequest Clone(string useragent = "")
        {
            var newZoo = new HttpRequest();
            newZoo.SetStaticHead(_permanentHeaders);
            if (!useragent.IsNullOrEmpty()) newZoo.UserAgent = useragent;
            newZoo.CookieManager = CookieManager.Clone();
            return newZoo;
        }

        private void Init()
        {
            KeepAlive = true;
            AllowAutoRedirect = true;
            Reconnect = true;
            ReconnectDelay = 1000;
            ReconnectLimit = 10;
            EnableEncodingContent = true;
            Response = new HttpResponse(this);
            CookieManager = new CookieManager();
        }

        private Uri GetRequestAddress(Uri baseAddress, Uri address)
        {
            Uri requestAddress;

            if (baseAddress == null)
            {
                var uriBuilder = new UriBuilder(address.OriginalString);
                requestAddress = uriBuilder.Uri;
            }
            else
            {
                Uri.TryCreate(baseAddress, address, out requestAddress);
            }

            return requestAddress;
        }

        // 有多少字节已发送 HTTP服务器.
        private void ReportBytesSent(int bytesSent)
        {
            _bytesSent += bytesSent;

            OnUploadProgressChanged(
                new UploadProgressChangedEventArgs(_bytesSent, _totalBytesSent));
        }

        // 从HTTP服务器获得多少字节.
        private void ReportBytesReceived(int bytesReceived)
        {
            _bytesReceived += bytesReceived;

            if (_canReportBytesReceived)
                OnDownloadProgressChanged(new DownloadProgressChangedEventArgs(_bytesReceived, _totalBytesReceived));
        }

        // 验证是否关闭这个Head.
        private bool IsClosedHeader(string name)
        {
            return ClosedHeaders.Contains(name, StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>
        ///     清空Head中的一些数据.为二次访问做准备
        /// </summary>
        public void ClearRequestData()
        {
            _content = null;
            _temporaryUrlParams = null;
            _temporaryParams = null;
            _temporaryMultipartContent = null;
            _temporaryHeaders = null;
        }


        private HttpException NewHttpException(string message,
            Exception innerException = null, HttpExceptionStatus status = HttpExceptionStatus.Other)
        {
            return new HttpException(string.Format(message, Address.Scheme + "://" + Address.Host), status,
                HttpStatusCode.None, innerException);
        }

        private sealed class HttpWraperStream : Stream
        {
            public HttpWraperStream(Stream baseStream, int sendBufferSize)
            {
                _baseStream = baseStream;
                _sendBufferSize = sendBufferSize;
            }

            #region 流

            private readonly Stream _baseStream;
            private readonly int _sendBufferSize;

            #endregion

            #region 事件。。。
            /// <summary>
            /// 已读取的字节
            /// </summary>
            public Action<int> BytesReadCallback { private get; set; }

            public Action<int> BytesWriteCallback { private get; set; }

            #region 属性

            public override bool CanRead => _baseStream.CanRead;

            public override bool CanSeek => _baseStream.CanSeek;

            public override bool CanTimeout => _baseStream.CanTimeout;

            public override bool CanWrite => _baseStream.CanWrite;

            public override long Length => _baseStream.Length;

            public override long Position
            {
                get => _baseStream.Position;
                set => _baseStream.Position = value;
            }

            #endregion

            #endregion

            #region 方法

            public override void Flush()
            {
            }

            public override void SetLength(long value)
            {
                _baseStream.SetLength(value);
            }

            public override long Seek(long offset, SeekOrigin origin)
            {
                return _baseStream.Seek(offset, origin);
            }

            public override int Read(byte[] buffer, int offset, int count)
            {
                var bytesRead = _baseStream.Read(buffer, offset, count);

                BytesReadCallback?.Invoke(bytesRead); 
                return bytesRead;
            }

            public override void Write(byte[] buffer, int offset, int count)
            {
                if (BytesWriteCallback == null)
                {
                    _baseStream.Write(buffer, offset, count);
                }
                else
                {
                    var index = 0;

                    while (count > 0)
                    {
                        var bytesWrite = 0;

                        if (count >= _sendBufferSize)
                        {
                            bytesWrite = _sendBufferSize;
                            _baseStream.Write(buffer, index, bytesWrite);

                            index += _sendBufferSize;
                            count -= _sendBufferSize;
                        }
                        else
                        {
                            bytesWrite = count;
                            _baseStream.Write(buffer, index, bytesWrite);

                            count = 0;
                        }

                        BytesWriteCallback(bytesWrite);
                    }
                }
            }

            #endregion
        }

        #region 静态属性 

        /// <summary>
        ///     是否使用代理
        /// </summary>
        public static bool UseIeProxy { get; set; }

        /// <summary>
        ///     当访问本机资源时关闭代理
        /// </summary>
        public static bool DisableProxyForLocalAddress { get; set; }

        /// <summary>
        ///     全局代理,当代理为空时。。这是备选的代理
        /// </summary>
        public static ProxyClient GlobalProxy { get; set; }

        /// <summary>
        ///     协议版本号
        /// </summary>
        public static readonly Version ProtocolVersion = new Version(1, 1);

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

        #endregion

        #region 内部

        private ProxyClient _currentProxy;

        private int _redirectionCount;

        /// <summary>
        ///     最大重定向次数
        /// </summary>
        private int _maximumAutomaticRedirections = 5;

        /// <summary>
        ///     连接超时时间
        /// </summary>
        private int _connectTimeout = 60 * 1000;

        /// <summary>
        ///     读取的超时时间
        /// </summary>
        private int _readWriteTimeout = 60 * 1000;

        /// <summary>
        ///     最后一次keepAlive时间
        /// </summary>
        private DateTime _whenConnectionIdle;

        /// <summary>
        ///     keepAlive超时时间
        /// </summary>
        private int _keepAliveTimeout = 30 * 1000;

        /// <summary>
        ///     最大长连接数
        /// </summary>
        private int _maximumKeepAliveRequests = 100;


        /// <summary>
        ///     当前连接数
        /// </summary>
        private int _keepAliveRequestCount;

        private bool _keepAliveReconnected;
        private int _reconnectLimit = 10;

        /// <summary>
        ///     重新连接等待毫秒
        /// </summary>
        private int _reconnectDelay = 100;

        private int _reconnectCount;
        private HttpMethod _method;
        private HttpContent _content;

        private readonly Dictionary<string, string> _permanentHeaders =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        ///     请求参数集合
        /// </summary>
        private RequestParams _temporaryParams;

        /// <summary>
        ///     Url临时参数
        /// </summary>
        private RequestParams _temporaryUrlParams;

        /// <summary>
        ///     Head头集合
        /// </summary>
        private Dictionary<string, string> _temporaryHeaders;

        private MultipartContent _temporaryMultipartContent;
        private long _bytesSent;
        private long _totalBytesSent;
        private long _bytesReceived;
        private long _totalBytesReceived;
        private bool _canReportBytesReceived;
        private EventHandler<UploadProgressChangedEventArgs> _uploadProgressChangedHandler;
        private EventHandler<DownloadProgressChangedEventArgs> _downloadProgressChangedHandler;

        #endregion

        #region 事件（开放式） 

        /// <summary>
        ///     上传状态委托
        /// </summary>
        public event EventHandler<UploadProgressChangedEventArgs> UploadProgressChanged
        {
            add => _uploadProgressChangedHandler += value;
            remove
            {
                if (_uploadProgressChangedHandler != null) _uploadProgressChangedHandler -= value;
            }
        }

        /// <summary>
        ///     下载状态更新
        /// </summary>
        public event EventHandler<DownloadProgressChangedEventArgs> DownloadProgressChanged
        {
            add => _downloadProgressChangedHandler += value;
            remove
            {
                if (_downloadProgressChangedHandler != null) _downloadProgressChangedHandler -= value;
            }
        }

        #endregion

        #region 性能（开放式） 

        /// <summary>
        ///     基础Uri
        /// </summary>
        public Uri BaseAddress { get; set; }

        /// <summary>
        ///     URI
        /// </summary>
        public Uri Address { get; private set; }

        /// <summary>
        ///     返回对象
        /// </summary>
        public HttpResponse Response { get; private set; }

        /// <summary>
        ///     代理对象
        /// </summary>
        public ProxyClient Proxy { get; set; }

        /// <summary>
        ///     证书回调
        /// </summary>
        public RemoteCertificateValidationCallback SslCertificateValidatorCallback;

        #region Http 参数设置

        /// <summary>
        ///     是否同意重定向
        /// </summary>
        public bool AllowAutoRedirect { get; set; }

        /// <summary>
        ///     最大重定向次数
        /// </summary>
        public int MaximumAutomaticRedirections
        {
            get { return _maximumAutomaticRedirections; }
            set
            {
                #region Проверка параметра

                if (value < 1)
                {
                    _maximumAutomaticRedirections = 1;
                    return;
                }

                #endregion

                _maximumAutomaticRedirections = value;
            }
        }

        /// <summary>
        ///     连接超时时间
        /// </summary>
        public int ConnectTimeout
        {
            get => _connectTimeout;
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
        ///     读取等待时间
        /// </summary>
        public int ReadWriteTimeout
        {
            get => _readWriteTimeout;
            set
            {
                if (value < 0)
                    value = 1;

                _readWriteTimeout = value;
            }
        }

        /// <summary>
        ///     是否 忽略服务端返回 4xx-5xx 代码
        /// </summary>
        public bool IgnoreProtocolErrors { get; set; }

        /// <summary>
        ///     是否启用KeepAlive
        /// </summary>
        public bool KeepAlive { get; set; }

        /// <summary>
        ///     KeepAlive 存活时间
        /// </summary>
        public int KeepAliveTimeout
        {
            get => _keepAliveTimeout;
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
        ///     最大连接数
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
                    return;
                }

                #endregion

                _maximumKeepAliveRequests = value;
            }
        }

        /// <summary>
        ///     是否重新连接
        /// </summary>
        public bool Reconnect { get; set; }

        /// <summary>
        ///     返回或设置，重新连接重试的最大次数.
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
                    return;
                }

                #endregion

                _reconnectLimit = value;
            }
        }

        /// <summary>
        ///     重新连接等待时间以毫秒为单位 。
        /// </summary>
        public int ReconnectDelay
        {
            get => _reconnectDelay;
            set
            {
                if (value < 0)
                {
                    value = 1;
                    return;
                }
                _reconnectDelay = value;
            }
        }

        #endregion

        #region 浏览器属性设置

        /// <summary>
        ///     当前的查询所使用的区域语言.
        /// </summary>
        public CultureInfo Culture { get; set; }

        /// <summary>
        ///     返回或设置采用的编码.
        /// </summary>
        public Encoding CharacterSet { get; set; }

        /// <summary>
        ///     是否需要编码的内容
        /// </summary>
        public bool EnableEncodingContent { get; set; }

        /// <summary>
        ///     用户名
        /// </summary>
        public string Username { get; set; }

        /// <summary>
        ///     密码
        /// </summary>
        public string Password { get; set; }

        /// <summary>
        ///     浏览器标志UserAgent
        /// </summary>
        public string UserAgent
        {
            get => this["User-Agent"];
            set => this["User-Agent"] = value;
        }


        /// <summary>
        ///     来路
        /// </summary>
        public string Referer
        {
            get => this["Referer"];
            set => this["Referer"] = value;
        }

        /// <summary>
        ///     授权头
        /// </summary>
        public string Authorization
        {
            get => this["Authorization"];
            set => this["Authorization"] = value;
        }

        ///// <summary>
        ///// Cookies
        ///// </summary>
        //public CookieDictionary Cookies { get; set; }
        /// <summary>
        ///     Cookie管理容器
        /// </summary>
        public CookieManager CookieManager { get; set; }

        #endregion

        #endregion

        #region 内部对象

        internal TcpClient TcpClient { get; private set; }

        internal Stream ClientStream { get; private set; }

        internal NetworkStream ClientNetworkStream { get; private set; }

        #endregion


        #region Head设置

        /// <summary>
        ///     批量设置浏览器固定的Head头
        /// </summary>
        /// <param name="staticHead"></param>
        /// <returns></returns>
        public HttpRequest SetStaticHead(Dictionary<string, string> staticHead)
        {
            _permanentHeaders.Clear();
            foreach (var head in staticHead)
                this[head.Key] = head.Value;
            return this;
        }

        /// <summary>
        ///     添加固定的HTTP标头.
        /// </summary>
        public string this[string headerName]
        {
            get
            {
                #region Проверка параметра

                if (headerName == null)
                    throw new ArgumentNullException(nameof(headerName));

                if (headerName.Length == 0)
                    throw ExceptionHelper.EmptyString("headerName");

                #endregion

                string value;

                if (!_permanentHeaders.TryGetValue(headerName, out value))
                    value = string.Empty;
                return value;
            }
            set
            {
                if (headerName == null)
                    throw new ArgumentNullException("headerName");

                if (headerName.Length == 0)
                    throw ExceptionHelper.EmptyString("headerName");

                if (IsClosedHeader(headerName))
                    throw new ArgumentException(string.Format(
                        Resources.ArgumentException_HttpRequest_SetNotAvailableHeader, headerName), "headerName");

                if (string.IsNullOrEmpty(value))
                    _permanentHeaders.Remove(headerName);
                else
                    _permanentHeaders[headerName] = value;
            }
        }

        /// <summary>
        ///     返回或设置HTTP标头.
        /// </summary>
        public string this[HttpHeader header]
        {
            get => this[Http.Headers[header]];
            set => this[Http.Headers[header]] = value;
        }

        #endregion

        #region 初始化构造

        /// <summary>
        ///     初始化
        /// </summary>
        public HttpRequest()
        {
            Init();
        }

        /// <summary>
        ///     新实例初始化
        /// </summary>
        public HttpRequest(string baseAddress)
        {
            if (baseAddress == null)
                throw new ArgumentNullException(nameof(baseAddress));

            if (baseAddress.Length == 0)
                throw ExceptionHelper.EmptyString("baseAddress");

            if (!baseAddress.StartsWith("http"))
                baseAddress = "http://" + baseAddress;

            var uri = new Uri(baseAddress);

            if (!uri.IsAbsoluteUri)
                throw new ArgumentException(Resources.ArgumentException_OnlyAbsoluteUri, nameof(baseAddress));

            BaseAddress = uri;

            Init();
        }

        /// <summary>
        ///     新实例初始化
        /// </summary>
        public HttpRequest(Uri baseAddress)
        {
            if (baseAddress == null)
                throw new ArgumentNullException(nameof(baseAddress));
            if (!baseAddress.IsAbsoluteUri)
                throw new ArgumentException(Resources.ArgumentException_OnlyAbsoluteUri, nameof(baseAddress));

            BaseAddress = baseAddress;

            Init();
        }

        #endregion

        #region 方法

        #region Get

        /// <summary>
        ///     Get请求
        /// </summary>
        /// <param name="address">请求网页</param>
        /// <param name="urlParams">参数值</param>
        /// <returns></returns>
        public HttpResponse Get(string address, RequestParams urlParams = null)
        {
            if (urlParams != null)
                _temporaryUrlParams = urlParams;

            return Raw(HttpMethod.GET, address);
        }

        /// <summary>
        /// </summary>
        /// <param name="address"></param>
        /// <param name="urlParams">参数值</param>
        /// <returns></returns>
        public HttpResponse Get(Uri address, RequestParams urlParams = null)
        {
            if (urlParams != null)
                _temporaryUrlParams = urlParams;

            return Raw(HttpMethod.GET, address);
        }

        #endregion

        #region Post

        public HttpResponse Post(string address)
        {
            return Raw(HttpMethod.POST, address);
        }


        public HttpResponse Post(Uri address)
        {
            return Raw(HttpMethod.POST, address);
        }


        public HttpResponse Post(string address, RequestParams reqParams, bool dontEscape = false)
        {
            #region Проверка параметров

            if (reqParams == null)
                throw new ArgumentNullException("reqParams");

            #endregion

            return Raw(HttpMethod.POST, address, new FormUrlEncodedContent(reqParams, dontEscape, CharacterSet));
        }


        public HttpResponse Post(Uri address, RequestParams reqParams, bool dontEscape = false)
        {
            #region Проверка параметров

            if (reqParams == null)
                throw new ArgumentNullException("reqParams");

            #endregion

            return Raw(HttpMethod.POST, address, new FormUrlEncodedContent(reqParams, dontEscape, CharacterSet));
        }


        public HttpResponse Post(string address, string str, string contentType)
        {
            #region Проверка параметров

            if (str == null)
                throw new ArgumentNullException("str");

            if (str.Length == 0)
                throw new ArgumentNullException("str");

            if (contentType == null)
                throw new ArgumentNullException("contentType");

            if (contentType.Length == 0)
                throw new ArgumentNullException("contentType");

            #endregion

            var content = new StringContent(str)
            {
                ContentType = contentType
            };

            return Raw(HttpMethod.POST, address, content);
        }


        public HttpResponse Post(Uri address, string str, string contentType)
        {
            #region Проверка параметров

            if (str == null)
                throw new ArgumentNullException("str");

            if (str.Length == 0)
                throw new ArgumentNullException("str");

            if (contentType == null)
                throw new ArgumentNullException("contentType");

            if (contentType.Length == 0)
                throw new ArgumentNullException("contentType");

            #endregion

            var content = new StringContent(str)
            {
                ContentType = contentType
            };

            return Raw(HttpMethod.POST, address, content);
        }

        public HttpResponse Post(string address, byte[] bytes, string contentType = "application/octet-stream")
        {
            #region Проверка параметров

            if (bytes == null)
                throw new ArgumentNullException("bytes");

            if (contentType == null)
                throw new ArgumentNullException("contentType");

            if (contentType.Length == 0)
                throw new ArgumentNullException("contentType");

            #endregion

            var content = new BytesContent(bytes)
            {
                ContentType = contentType
            };

            return Raw(HttpMethod.POST, address, content);
        }

        public HttpResponse Post(Uri address, byte[] bytes, string contentType = "application/octet-stream")
        {
            #region Проверка параметров

            if (bytes == null)
                throw new ArgumentNullException("bytes");

            if (contentType == null)
                throw new ArgumentNullException("contentType");

            if (contentType.Length == 0)
                throw new ArgumentNullException("contentType");

            #endregion

            var content = new BytesContent(bytes)
            {
                ContentType = contentType
            };

            return Raw(HttpMethod.POST, address, content);
        }


        public HttpResponse Post(string address, Stream stream, string contentType = "application/octet-stream")
        {
            #region Проверка параметров

            if (stream == null)
                throw new ArgumentNullException("stream");

            if (contentType == null)
                throw new ArgumentNullException("contentType");

            if (contentType.Length == 0)
                throw new ArgumentNullException("contentType");

            #endregion

            var content = new StreamContent(stream)
            {
                ContentType = contentType
            };

            return Raw(HttpMethod.POST, address, content);
        }


        public HttpResponse Post(Uri address, Stream stream, string contentType = "application/octet-stream")
        {
            #region Проверка параметров

            if (stream == null)
                throw new ArgumentNullException("stream");

            if (contentType == null)
                throw new ArgumentNullException("contentType");

            if (contentType.Length == 0)
                throw new ArgumentNullException("contentType");

            #endregion

            var content = new StreamContent(stream)
            {
                ContentType = contentType
            };

            return Raw(HttpMethod.POST, address, content);
        }

        public HttpResponse Post(string address, string path)
        {
            #region Проверка параметров

            if (path == null)
                throw new ArgumentNullException("path");

            if (path.Length == 0)
                throw new ArgumentNullException("path");

            #endregion

            return Raw(HttpMethod.POST, address, new FileContent(path));
        }


        public HttpResponse Post(Uri address, string path)
        {
            #region Проверка параметров

            if (path == null)
                throw new ArgumentNullException("path");

            if (path.Length == 0)
                throw new ArgumentNullException("path");

            #endregion

            return Raw(HttpMethod.POST, address, new FileContent(path));
        }

        public HttpResponse Post(string address, HttpContent content)
        {
            #region Проверка параметров

            if (content == null)
                throw new ArgumentNullException("content");

            #endregion

            return Raw(HttpMethod.POST, address, content);
        }


        public HttpResponse Post(Uri address, HttpContent content)
        {
            #region Проверка параметров

            if (content == null)
                throw new ArgumentNullException("content");

            #endregion

            return Raw(HttpMethod.POST, address, content);
        }

        #endregion

        #region Raw

        public HttpResponse Raw(HttpMethod method, string address, HttpContent content = null)
        {
            #region Проверка параметров

            if (address == null)
                throw new ArgumentNullException("address");

            if (address.Length == 0)
                throw ExceptionHelper.EmptyString("address");

            #endregion

            var uri = new Uri(address, UriKind.RelativeOrAbsolute);
            return Raw(method, uri, content);
        }

        public HttpResponse Raw(HttpMethod method, Uri address, HttpContent content = null)
        {
            #region Проверка параметров

            while (RasdialHelp.IsReConning)
                Thread.Sleep(1);
            if (address == null)
                throw new ArgumentNullException("address");

            #endregion

            if (!address.IsAbsoluteUri)
                address = GetRequestAddress(BaseAddress, address);

            if (_temporaryUrlParams != null)
            {
                var uriBuilder = new UriBuilder(address) {Query = Http.ToQueryString(_temporaryUrlParams, true)};
                address = uriBuilder.Uri;
            }

            if (content == null)
                if (_temporaryParams != null)
                    content = new FormUrlEncodedContent(_temporaryParams, false, CharacterSet);
                else if (_temporaryMultipartContent != null)
                    content = _temporaryMultipartContent;

            try
            {
                HttpStatis.Add();
                return Request(method, address, content);
            }
            finally
            {
                HttpStatis.Remove();
                content?.Dispose();
                ClearRequestData();
            }
        }

        #endregion

        #region Добавление временных данных запроса

        /// <summary>
        ///     增加了临时参数的URL地址。
        /// </summary>
        public HttpRequest AddUrlParam(string name, object value = null)
        {
            #region Проверка параметров

            if (name == null)
                throw new ArgumentNullException("name");

            if (name.Length == 0)
                throw ExceptionHelper.EmptyString("name");

            #endregion

            if (_temporaryUrlParams == null)
                _temporaryUrlParams = new RequestParams();

            _temporaryUrlParams[name] = value;

            return this;
        }

        /// <summary>
        ///     增加了临时参数的URL地址。
        /// </summary>
        public HttpRequest AddParam(string name, object value = null)
        {
            #region Проверка параметров

            if (name == null)
                throw new ArgumentNullException("name");

            if (name.Length == 0)
                throw ExceptionHelper.EmptyString("name");

            #endregion

            if (_temporaryParams == null)
                _temporaryParams = new RequestParams();
            _temporaryParams[name] = value;
            return this;
        }

        public HttpRequest AddField(string name, object value = null)
        {
            return AddField(name, value, CharacterSet ?? Encoding.UTF8);
        }

        public HttpRequest AddField(string name, object value, Encoding encoding)
        {
            #region Проверка параметров

            if (name == null)
                throw new ArgumentNullException("name");

            if (name.Length == 0)
                throw ExceptionHelper.EmptyString("name");

            if (encoding == null)
                throw new ArgumentNullException("encoding");

            #endregion

            var contentValue = value == null ? string.Empty : value.ToString();

            AddedMultipartData.Add(new StringContent(contentValue, encoding), name);

            return this;
        }

        public HttpRequest AddField(string name, byte[] value)
        {
            #region Проверка параметров

            if (name == null)
                throw new ArgumentNullException("name");

            if (name.Length == 0)
                throw ExceptionHelper.EmptyString("name");

            if (value == null)
                throw new ArgumentNullException("value");

            #endregion

            AddedMultipartData.Add(new BytesContent(value), name);

            return this;
        }

        public HttpRequest AddFile(string name, string fileName, byte[] value)
        {
            #region Проверка параметров

            if (name == null)
                throw new ArgumentNullException("name");

            if (name.Length == 0)
                throw ExceptionHelper.EmptyString("name");

            if (fileName == null)
                throw new ArgumentNullException("fileName");

            if (value == null)
                throw new ArgumentNullException("value");

            #endregion

            AddedMultipartData.Add(new BytesContent(value), name, fileName);

            return this;
        }


        public HttpRequest AddFile(string name, string fileName, string contentType, byte[] value)
        {
            #region Проверка параметров

            if (name == null)
                throw new ArgumentNullException("name");

            if (name.Length == 0)
                throw ExceptionHelper.EmptyString("name");

            if (fileName == null)
                throw new ArgumentNullException("fileName");

            if (contentType == null)
                throw new ArgumentNullException("contentType");

            if (value == null)
                throw new ArgumentNullException("value");

            #endregion

            AddedMultipartData.Add(new BytesContent(value), name, fileName, contentType);

            return this;
        }


        public HttpRequest AddFile(string name, string fileName, Stream stream)
        {
            #region Проверка параметров

            if (name == null)
                throw new ArgumentNullException("name");

            if (name.Length == 0)
                throw ExceptionHelper.EmptyString("name");

            if (fileName == null)
                throw new ArgumentNullException("fileName");

            if (stream == null)
                throw new ArgumentNullException("stream");

            #endregion

            AddedMultipartData.Add(new StreamContent(stream), name, fileName);

            return this;
        }

        public HttpRequest AddFile(string name, string fileName, string path)
        {
            #region Проверка параметров

            if (name == null)
                throw new ArgumentNullException("name");

            if (name.Length == 0)
                throw ExceptionHelper.EmptyString("name");

            if (fileName == null)
                throw new ArgumentNullException("fileName");

            if (path == null)
                throw new ArgumentNullException("path");

            if (path.Length == 0)
                throw ExceptionHelper.EmptyString("path");

            #endregion

            AddedMultipartData.Add(new FileContent(path), name, fileName);

            return this;
        }

        public HttpRequest AddFile(string name, string path)
        {
            #region Проверка параметров

            if (name == null)
                throw new ArgumentNullException("name");

            if (name.Length == 0)
                throw ExceptionHelper.EmptyString("name");

            if (path == null)
                throw new ArgumentNullException("path");

            if (path.Length == 0)
                throw ExceptionHelper.EmptyString("path");

            #endregion

            AddedMultipartData.Add(new FileContent(path),
                name, Path.GetFileName(path));

            return this;
        }

        /// <summary>
        ///     添加临时Head头
        /// </summary>
        /// <param name="name"></param>
        /// <param name="value"></param>
        /// <returns></returns>
        public HttpRequest AddHeader(string name, string value)
        {
            #region Проверка параметров

            if (name == null)
                throw new ArgumentNullException("name");

            if (name.Length == 0)
                throw ExceptionHelper.EmptyString("name");

            if (value == null)
                throw new ArgumentNullException("value");

            if (value.Length == 0)
                throw ExceptionHelper.EmptyString("value");

            if (IsClosedHeader(name))
                throw new ArgumentException(string.Format(
                    Resources.ArgumentException_HttpRequest_SetNotAvailableHeader, name), "name");

            #endregion

            if (_temporaryHeaders == null)
                _temporaryHeaders = new Dictionary<string, string>();
            _temporaryHeaders[name] = value;

            return this;
        }

        /// <summary>
        ///     添加临时Head头
        /// </summary>
        /// <param name="header"></param>
        /// <param name="value"></param>
        /// <returns></returns>
        public HttpRequest AddHeader(HttpHeader header, string value)
        {
            AddHeader(Http.Headers[header], value);

            return this;
        }

        /// <summary>
        ///     添加临时Head头
        /// </summary>
        /// <param name="header"></param>
        /// <param name="value"></param>
        /// <returns></returns>
        public HttpRequest AddHeader(Dictionary<string, string> headers)
        {
            foreach (var header in headers)
                AddHeader(header.Key, header.Value);
            return this;
        }

        #endregion

        public void Close()
        {
            Dispose();
        }

        public void Dispose()
        {
            Dispose(true);
        }

        ///// <summary>
        /////     判断Cookie是否存在
        ///// </summary>
        ///// <param name="name"></param>
        ///// <returns></returns>
        //public bool ContainsCookie(string name)
        //{
        //    if (Cookies == null)
        //        return false;

        //    return Cookies.ContainsKey(name);
        //}

        #region Работа с заголовками

        /// <summary>
        ///     判断Head是否存在
        /// </summary>
        /// <param name="headerName"></param>
        /// <returns></returns>
        public bool ContainsHeader(string headerName)
        {
            #region Проверка параметров

            if (headerName == null)
                throw new ArgumentNullException("headerName");

            if (headerName.Length == 0)
                throw ExceptionHelper.EmptyString("headerName");

            #endregion

            return _permanentHeaders.ContainsKey(headerName);
        }

        /// <summary>
        ///     判断Head是否存在
        /// </summary>
        public bool ContainsHeader(HttpHeader header)
        {
            return ContainsHeader(Http.Headers[header]);
        }

        /// <summary>
        ///     枚举所有长久的Headers
        /// </summary>
        /// <returns></returns>
        public Dictionary<string, string>.Enumerator EnumerateHeaders()
        {
            return _permanentHeaders.GetEnumerator();
        }

        /// <summary>
        ///     打印所有Head，包括一次性的。。
        /// </summary>
        /// <returns></returns>
        public string AllHead()
        {
            var sb = new StringBuilder();
            var headers = new Dictionary<string, string>();
            MergeHeaders(headers, _permanentHeaders);
            if (_temporaryHeaders != null) MergeHeaders(headers, _temporaryHeaders);
            foreach (var header in headers)
                sb.AppendLine($"{header.Key}\t{header.Value}");

            return sb.ToString();
        }

        /// <summary>
        ///     清除所有Head
        /// </summary>
        public void ClearAllHeaders()
        {
            _permanentHeaders.Clear();
        }

        #endregion

        #endregion

        #region 方法（一个）

        /// <summary>
        ///     释放所有资源
        /// </summary>
        /// <param name="disposing"></param>
        protected virtual void Dispose(bool disposing)
        {
            if (disposing && TcpClient != null)
            {
                TcpClient.Close();
                TcpClient = null;
                ClientStream = null;
                ClientNetworkStream = null;
                _keepAliveRequestCount = 0;
            }
        }

        /// <summary>
        ///     上传状态委托
        /// </summary>
        /// <param name="e"></param>
        protected virtual void OnUploadProgressChanged(UploadProgressChangedEventArgs e)
        {
            var eventHandler = _uploadProgressChangedHandler;

            eventHandler?.Invoke(this, e);
        }

        protected virtual void OnDownloadProgressChanged(DownloadProgressChangedEventArgs e)
        {
            var eventHandler = _downloadProgressChangedHandler;

            eventHandler?.Invoke(this, e);
        }

        #endregion

        #region 发送请求--------------------------------------------------------------------------------------------------

        /// <summary>
        ///     执行请求...最主要的..
        /// </summary>
        /// <param name="method"></param>
        /// <param name="address"></param>
        /// <param name="content"></param>
        /// <returns></returns>
        private HttpResponse Request(HttpMethod method, Uri address, HttpContent content)
        {
            _method = method;
            _content = content;
            CloseConnectionIfNeeded();
            var previousAddress = Address;
            Address = address;
            var createdNewConnection = false;
            try
            {
                createdNewConnection = TryCreateConnectionOrUseExisting(address, previousAddress);
            }
            catch (HttpException ex)
            {
                if (CanReconnect()) return ReconnectAfterFail();
                throw;
            }

            if (createdNewConnection)
                _keepAliveRequestCount = 1;
            else
                _keepAliveRequestCount++;

            #region 发送请求

            try
            {
                SendRequestData(method, address);
            }
            catch (SecurityException ex)
            {
                throw NewHttpException(Resources.HttpException_FailedSendRequest, ex, HttpExceptionStatus.SendFailure);
            }
            catch (IOException ex)
            {
                if (CanReconnect()) return ReconnectAfterFail();

                throw NewHttpException(Resources.HttpException_FailedSendRequest, ex, HttpExceptionStatus.SendFailure);
            }

            #endregion

            #region 下载Head的值

            try
            {
                ReceiveResponseHeaders(method);
            }
            catch (HttpException ex)
            {
                if (CanReconnect()) return ReconnectAfterFail();
                //如果服务器停止响应返回空的永久连接，则在试图重新连接。
                // 他能中断连接，因为在达到最大允许库尔查询或到了停机时间。
                if (KeepAlive && !_keepAliveReconnected && !createdNewConnection && ex.EmptyMessageBody)
                    return KeepAliveReconect();
                throw;
            }

            #endregion

            Response.ReconnectCount = _reconnectCount;
            _reconnectCount = 0;
            _keepAliveReconnected = false;
            _whenConnectionIdle = DateTime.Now;
            CookieManager.AddCookies(Response.CookieStr, Response.Address);
            if (!IgnoreProtocolErrors)
                CheckStatusCode(Response.StatusCode);

            #region 重定向处理

            if (AllowAutoRedirect && Response.HasRedirect)
            {
                if (++_redirectionCount > _maximumAutomaticRedirections)
                    throw NewHttpException(Resources.HttpException_LimitRedirections);
                ClearRequestData();
                return Request(HttpMethod.GET, Response.RedirectAddress, null);
            }
            _redirectionCount = 0;

            #endregion

            return Response;
        }

        private void CloseConnectionIfNeeded()
        {
            var hasConnection = TcpClient != null;

            if (hasConnection && !Response.HasError &&
                !Response.MessageBodyLoaded)
                try
                {
                    Response.None();
                }
                catch (HttpException)
                {
                    Dispose();
                }
        }

        /// <summary>
        ///     创建或者使用当前连接
        /// </summary>
        /// <param name="address"></param>
        /// <param name="previousAddress"></param>
        /// <returns></returns>
        private bool TryCreateConnectionOrUseExisting(Uri address, Uri previousAddress)
        {
            var proxy = GetProxy();

            var hasConnection = TcpClient != null;
            var proxyChanged = !Equals(_currentProxy, proxy);

            var addressChanged =
                previousAddress == null ||
                previousAddress.Port != address.Port ||
                previousAddress.Host != address.Host ||
                previousAddress.Scheme != address.Scheme;

            if (!hasConnection || proxyChanged ||
                addressChanged || Response.HasError ||
                KeepAliveLimitIsReached())
            {
                //需要重新连接
                _currentProxy = proxy;
                Dispose();
                CreateConnection(address);
                return true;
            }
            return false;
        }

        /// <summary>
        ///     长连接是否还能使用
        /// </summary>
        /// <returns></returns>
        private bool KeepAliveLimitIsReached()
        {
            if (!KeepAlive)
                return true; //改

            var maximumKeepAliveRequests =
                Response.MaximumKeepAliveRequests ?? _maximumKeepAliveRequests;

            if (_keepAliveRequestCount >= maximumKeepAliveRequests)
                return true;

            var keepAliveTimeout =
                Response.KeepAliveTimeout ?? _keepAliveTimeout;

            var timeLimit = _whenConnectionIdle.AddMilliseconds(keepAliveTimeout);
            if (timeLimit < DateTime.Now)
                return true;
            return false;
        }

        /// <summary>
        ///     准备请求数据-------------------------------------------------------------------------------
        /// </summary>
        /// <param name="method"></param>
        private void SendRequestData(HttpMethod method, Uri address)
        {
            var contentLength = 0L;
            var contentType = string.Empty;

            if (CanContainsRequestBody(method) && _content != null)
            {
                contentType = _content.ContentType;
                contentLength = _content.CalculateContentLength();
            }

            var startingLine = GenerateStartingLine(method);
            var headers = GenerateHeaders(method, address, contentLength, contentType);

            var startingLineBytes = Encoding.ASCII.GetBytes(startingLine);
            var headersBytes = Encoding.ASCII.GetBytes(headers);

            _bytesSent = 0;
            _totalBytesSent = startingLineBytes.Length + headersBytes.Length + contentLength;

            ClientStream.Write(startingLineBytes, 0, startingLineBytes.Length);
            ClientStream.Write(headersBytes, 0, headersBytes.Length);

            var hasRequestBody = _content != null && contentLength > 0;
            if (hasRequestBody) _content.WriteTo(ClientStream);
        }

        /// <summary>
        ///     接收Head头
        /// </summary>
        /// <param name="method"></param>
        private void ReceiveResponseHeaders(HttpMethod method)
        {
            _canReportBytesReceived = false;
            _bytesReceived = 0;
            _totalBytesReceived = Response.LoadResponse(method);
            _canReportBytesReceived = true;
        }

        /// <summary>
        ///     是否能够 重新连接 [开启 并小于设置重新连接的最大连接次数]
        /// </summary>
        /// <returns></returns>
        private bool CanReconnect()
        {
            return Reconnect && _reconnectCount < _reconnectLimit; // &&  !RasdialHelp.IsReConning;
        }

        private HttpResponse ReconnectAfterFail()
        {
            Dispose();
            Thread.Sleep(_reconnectDelay);
            _reconnectCount++;
            return Request(_method, Address, _content);
        }

        private HttpResponse KeepAliveReconect()
        {
            Dispose();
            _keepAliveReconnected = true;
            return Request(_method, Address, _content);
        }

        private void CheckStatusCode(HttpStatusCode statusCode)
        {
            var statusCodeNum = (int) statusCode;

            if (statusCodeNum >= 400 && statusCodeNum < 500)
                throw new HttpException(string.Format(Resources.HttpException_ClientError, statusCodeNum),
                    HttpExceptionStatus.ProtocolError, Response.StatusCode);

            if (statusCodeNum >= 500)
                throw new HttpException(string.Format(Resources.HttpException_SeverError, statusCodeNum),
                    HttpExceptionStatus.ProtocolError, Response.StatusCode);
        }

        private bool CanContainsRequestBody(HttpMethod method)
        {
            return
                method == HttpMethod.PUT ||
                method == HttpMethod.POST ||
                method == HttpMethod.DELETE;
        }

        #endregion

        #region 建立连接

        private ProxyClient GetProxy()
        {
            if (DisableProxyForLocalAddress)
                try
                {
                    var checkIp = IPAddress.Parse("127.0.0.1");
                    var ips = Dns.GetHostAddresses(Address.Host);
                    if (ips.Contains(checkIp))
                        return null;
                }
                catch (Exception ex)
                {
                    if (ex is SocketException || ex is ArgumentException)
                        throw NewHttpException(
                            Resources.HttpException_FailedGetHostAddresses, ex);
                    throw;
                }
            var proxy = Proxy ?? GlobalProxy;

            if (proxy == null && UseIeProxy && !WinInet.InternetConnected)
                proxy = WinInet.IEProxy;
            return proxy;
        }

        private TcpClient CreateTcpConnection(string host, int port)
        {
            TcpClient tcpClient;

            if (_currentProxy == null)
            {
                tcpClient = new TcpClient();
                Exception connectException = null;
                var connectDoneEvent = new ManualResetEventSlim();

                try
                {
                    ///这里动刀......可以使用本地缓存解析
                    tcpClient.BeginConnect(host, port, ar =>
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
                        }, tcpClient
                    );
                }

                catch (Exception ex)
                {
                    tcpClient.Close();

                    if (ex is SocketException || ex is SecurityException)
                        throw NewHttpException(Resources.HttpException_FailedConnect, ex,
                            HttpExceptionStatus.ConnectFailure);
                    throw;
                }

                if (!connectDoneEvent.Wait(_connectTimeout))
                {
                    tcpClient.Close();
                    throw NewHttpException(Resources.HttpException_ConnectTimeout, null,
                        HttpExceptionStatus.ConnectFailure);
                }

                if (connectException != null)
                {
                    tcpClient.Close();

                    if (connectException is SocketException)
                        throw NewHttpException(Resources.HttpException_FailedConnect, connectException,
                            HttpExceptionStatus.ConnectFailure);

                    throw connectException;
                }

                if (!tcpClient.Connected)
                {
                    tcpClient.Close();
                    throw NewHttpException(Resources.HttpException_FailedConnect, null,
                        HttpExceptionStatus.ConnectFailure);
                }

                tcpClient.SendTimeout = _readWriteTimeout;
                tcpClient.ReceiveTimeout = _readWriteTimeout;
            }
            else
            {
                try
                {
                    tcpClient = _currentProxy.CreateConnection(host, port);
                }
                catch (ProxyException ex)
                {
                    throw NewHttpException(Resources.HttpException_FailedConnect, ex,
                        HttpExceptionStatus.ConnectFailure);
                }
            }
            return tcpClient;
        }

        private void CreateConnection(Uri address)
        {
            TcpClient = CreateTcpConnection(address.Host, address.Port);
            ClientNetworkStream = TcpClient.GetStream();

            if (address.Scheme.Equals("https", StringComparison.OrdinalIgnoreCase))
                try
                {
                    SslStream sslStream;
                    if (SslCertificateValidatorCallback == null)
                        sslStream = new SslStream(ClientNetworkStream, false, Http.AcceptAllCertificationsCallback);
                    else
                        sslStream = new SslStream(ClientNetworkStream, false, SslCertificateValidatorCallback);
                    sslStream.AuthenticateAsClient(address.Host);
                    ClientStream = sslStream;
                }
                catch (Exception ex)
                {
                    if (ex is IOException || ex is AuthenticationException)
                        throw NewHttpException(Resources.HttpException_FailedSslConnect, ex,
                            HttpExceptionStatus.ConnectFailure);

                    throw;
                }
            else
                ClientStream = ClientNetworkStream;

            if (_uploadProgressChangedHandler != null || _downloadProgressChangedHandler != null)
            {
                var httpWraperStream = new HttpWraperStream(ClientStream, TcpClient.SendBufferSize);

                if (_uploadProgressChangedHandler != null)
                    httpWraperStream.BytesWriteCallback = ReportBytesSent;

                if (_downloadProgressChangedHandler != null)
                    httpWraperStream.BytesReadCallback = ReportBytesReceived;

                ClientStream = httpWraperStream;
            }
        }

        #endregion

        #region Http的数据查询

        private string GenerateStartingLine(HttpMethod method)
        {
            string query;

            if (_currentProxy != null &&
                (_currentProxy.Type == ProxyType.Http || _currentProxy.Type == ProxyType.Chain))
            {
                query = Address.OriginalString;
            }
            else
            {
                query = Address.OriginalString.XReplace(Address.Scheme + "://" + Address.Authority);
                if (query.StartsWith(":" + Address.Port)) query = query.XReplace(":" + Address.Port);
            }


            return $"{method} {query} HTTP/{ProtocolVersion}\r\n";
        }


        /// <summary>
        ///     生成Headers
        /// </summary>
        /// <param name="method"></param>
        /// <param name="contentLength"></param>
        /// <param name="contentType"></param>
        /// <returns></returns>
        private string GenerateHeaders(HttpMethod method, Uri address, long contentLength = 0,
            string contentType = null)
        {
            var headers = GenerateCommonHeaders(method, contentLength, contentType);
            MergeHeaders(headers, _permanentHeaders);
            if (_temporaryHeaders != null && _temporaryHeaders.Count > 0)
                MergeHeaders(headers, _temporaryHeaders);
            var cookie = CookieManager.GetCookieStr(address);
            if (!string.IsNullOrEmpty(cookie) && !headers.ContainsKey("Cookie"))
                headers["Cookie"] = cookie;
            return ToHeadersString(headers);
        }

        private Dictionary<string, string> GenerateCommonHeaders(HttpMethod method, long contentLength = 0,
            string contentType = null)
        {
            var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            #region Host

            if (Address.IsDefaultPort)
                headers["Host"] = Address.Host;
            else
                headers["Host"] = $"{Address.Host}:{Address.Port}";

            #endregion

            #region Connection и Authorization

            HttpProxyClient httpProxy = null;

            if (_currentProxy != null && _currentProxy.Type == ProxyType.Http)
                httpProxy = _currentProxy as HttpProxyClient;
            else if (_currentProxy != null && _currentProxy.Type == ProxyType.Chain)
                httpProxy = FindHttpProxyInChain(_currentProxy as ChainProxyClient);

            if (httpProxy != null)
            {
                if (KeepAlive)
                    headers["Proxy-Connection"] = "Keep-Alive";
                else
                    headers["Proxy-Connection"] = "close";

                if (!string.IsNullOrEmpty(httpProxy.Username) ||
                    !string.IsNullOrEmpty(httpProxy.Password))
                    headers["Proxy-Authorization"] = GetProxyAuthorizationHeader(httpProxy);
            }
            else
            {
                if (KeepAlive)
                    headers["Connection"] = "Keep-Alive";
                else
                    headers["Connection"] = "close";
            }

            if (!string.IsNullOrEmpty(Username) || !string.IsNullOrEmpty(Password))
                headers["Authorization"] = GetAuthorizationHeader();

            #endregion

            #region Content

            if (EnableEncodingContent)
                headers["Accept-Encoding"] = "gzip,deflate";

            if (Culture != null)
                headers["Accept-Language"] = GetLanguageHeader();

            if (CharacterSet != null)
                headers["Accept-Charset"] = GetCharsetHeader();

            if (CanContainsRequestBody(method))
            {
                if (contentLength > 0)
                    headers["Content-Type"] = contentType;

                headers["Content-Length"] = contentLength.ToString();
            }

            #endregion

            return headers;
        }

        #region Head

        private string GetAuthorizationHeader()
        {
            var data = Convert.ToBase64String(Encoding.UTF8.GetBytes(
                $"{Username}:{Password}"));

            return $"Basic {data}";
        }

        private string GetProxyAuthorizationHeader(HttpProxyClient httpProxy)
        {
            var data = Convert.ToBase64String(Encoding.UTF8.GetBytes(
                $"{httpProxy.Username}:{httpProxy.Password}"));

            return $"Basic {data}";
        }

        private string GetLanguageHeader()
        {
            string cultureName;

            if (Culture != null)
                cultureName = Culture.Name;
            else
                cultureName = CultureInfo.CurrentCulture.Name;

            if (cultureName.StartsWith("en"))
                return cultureName;

            return $"{cultureName},{cultureName.Substring(0, 2)};q=0.8,en-US;q=0.6,en;q=0.4";
        }

        private string GetCharsetHeader()
        {
            if (Equals(CharacterSet, Encoding.UTF8))
                return "utf-8;q=0.7,*;q=0.3";

            var charsetName = CharacterSet?.WebName ?? Encoding.Default.WebName;

            return $"{charsetName},utf-8;q=0.7,*;q=0.3";
        }

        private void MergeHeaders(Dictionary<string, string> destination, Dictionary<string, string> source)
        {
            foreach (var sourceItem in source)
                destination[sourceItem.Key] = sourceItem.Value;
        }

        #endregion

        private HttpProxyClient FindHttpProxyInChain(ChainProxyClient chainProxy)
        {
            HttpProxyClient foundProxy = null;

            foreach (var proxy in chainProxy.Proxies)
                if (proxy.Type == ProxyType.Http)
                {
                    foundProxy = proxy as HttpProxyClient;

                    if (foundProxy != null && (!string.IsNullOrEmpty(foundProxy.Username) ||
                                               !string.IsNullOrEmpty(foundProxy.Password)))
                        return foundProxy;
                }
                else if (proxy.Type == ProxyType.Chain)
                {
                    var foundDeepProxy = FindHttpProxyInChain(proxy as ChainProxyClient);
                    if (foundDeepProxy != null &&
                        (!string.IsNullOrEmpty(foundDeepProxy.Username) ||
                         !string.IsNullOrEmpty(foundDeepProxy.Password)))
                        return foundDeepProxy;
                }

            return foundProxy;
        }

        private string ToHeadersString(Dictionary<string, string> headers)
        {
            var headersBuilder = new StringBuilder();
            foreach (var header in headers)
                headersBuilder.AppendFormat("{0}: {1}\r\n", header.Key, header.Value);

            headersBuilder.AppendLine();
            return headersBuilder.ToString();
        }

        #endregion
    }
}