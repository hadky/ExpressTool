using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using xNet.Helper;

namespace xNet
{
    /// <summary>
    ///  Http返回内容
    /// </summary>
    public sealed class HttpResponse
    {
        internal HttpResponse(HttpRequest request)
        {
            _request = request; 
            ContentLength = -1;
            ContentType = string.Empty;
        }
        /// <summary>
        /// 返回HTTP标头
        /// </summary>
        public string this[string headerName]
        {
            get
            {
                #region 检查Head头

                if (headerName == null)
                {
                    throw new ArgumentNullException(nameof(headerName));
                }

                if (headerName.Length == 0)
                {
                    throw ExceptionHelper.EmptyString("headerName");
                }

                #endregion

                string value;

                if (!_headers.TryGetValue(headerName, out value))
                {
                    value = string.Empty;
                } 
                return value;
            }
        } 
        /// <summary>
        ///     返回HTTP标头
        /// </summary>
        public string this[HttpHeader header] => this[Http.Headers[header]]; 
        // 加载 返回Http的流.
        internal long LoadResponse(HttpMethod method)
        {
            Method = method;
            Address = _request.Address; 
            HasError = false;
            MessageBodyLoaded = false;
            KeepAliveTimeout = null;
            MaximumKeepAliveRequests = null; 
            _headers.Clear();
            //_rawCookies.Clear();

            //if (_request.Cookies != null && !_request.Cookies.IsLocked)
            //    Cookies = _request.Cookies;
            //else
            ///  Cookies = new CookieDictionary(); 
            if (_receiverHelper == null)
            {
                _receiverHelper = new ReceiverHelper(
                    _request.TcpClient.ReceiveBufferSize);
            } 
            _receiverHelper.Init(_request.ClientStream);

            try
            {
                ReceiveStartingLine(); 
                ReceiveHeaders(); 
                RedirectAddress = GetLocation();
                //CookieStr = GetCookiestr();
                CharacterSet = GetCharacterSet();
                ContentLength = GetContentLength();
                ContentType = GetContentType();
                KeepAliveTimeout = GetKeepAliveTimeout();
                MaximumKeepAliveRequests = GetKeepAliveMax();
            }
            catch (Exception ex)
            {
                HasError = true;

                if (ex is IOException)
                {
                    throw NewHttpException(Resources.HttpException_FailedReceiveResponse, ex);
                }

                throw;
            }
            if (ContentLength == 0 ||
                Method == HttpMethod.HEAD ||
                StatusCode == HttpStatusCode.Continue ||
                StatusCode == HttpStatusCode.NoContent ||
                StatusCode == HttpStatusCode.NotModified)
            {
                MessageBodyLoaded = true;
            }

            long responseSize = _receiverHelper.Position;

            if (ContentLength > 0)
            {
                responseSize += ContentLength;
            }

            return responseSize;
        }

        #region Классы (закрытые)

        private sealed class BytesWraper
        {
            public int Length { get; set; }

            public byte[] Value { get; set; }
        }

        private sealed class ReceiverHelper
        {
            private const int InitialLineSize = 1000;


            public ReceiverHelper(int bufferSize)
            {
                _bufferSize = bufferSize;
                _buffer = new byte[_bufferSize];
            }

            #region Поля (закрытые)

            private Stream _stream;

            private readonly byte[] _buffer;
            private readonly int _bufferSize;

            private int _linePosition;
            private byte[] _lineBuffer = new byte[InitialLineSize];

            #endregion

            #region 性能（开放式）

            public bool HasData => Length - Position != 0;

            private int Length { get; set; }

            public int Position { get; private set; }

            #endregion

            #region （开放）的方法

            public void Init(Stream stream)
            {
                _stream = stream;
                _linePosition = 0;

                Length = 0;
                Position = 0;
            }

            public string ReadLine()
            {
                _linePosition = 0;

                while (true)
                {
                    if (Position == Length)
                    {
                        Position = 0;
                        Length = _stream.Read(_buffer, 0, _bufferSize);

                        if (Length == 0)
                        {
                            break;
                        }
                    }

                    var b = _buffer[Position++];

                    _lineBuffer[_linePosition++] = b;

                    // Если считан символ '\n'.
                    if (b == 10)
                    {
                        break;
                    }

                    // Если достигнут максимальный предел размера буфера линии.
                    if (_linePosition == _lineBuffer.Length)
                    {
                        // Увеличиваем размер буфера линии в два раза.
                        var newLineBuffer = new byte[_lineBuffer.Length*2];

                        _lineBuffer.CopyTo(newLineBuffer, 0);
                        _lineBuffer = newLineBuffer;
                    }
                }

                return Encoding.ASCII.GetString(_lineBuffer, 0, _linePosition);
            }

            public int Read(byte[] buffer, int index, int length)
            {
                var curLength = Length - Position;

                if (curLength > length)
                {
                    curLength = length;
                }

                Array.Copy(_buffer, Position, buffer, index, curLength);

                Position += curLength;

                return curLength;
            }

            #endregion
        }

        /// 给定的类加载的压缩数据时使用。
        /// 他允许定义精确数量的считаных字节（压缩的数
        /// 这是需要的，因为用于读取压缩数据流的报道已经转换后的数据的字节数。
        private sealed class ZipWraperStream : Stream
        {
            private readonly Stream _baseStream;
            private readonly ReceiverHelper _receiverHelper;


            public ZipWraperStream(Stream baseStream, ReceiverHelper receiverHelper)
            {
                _baseStream = baseStream;
                _receiverHelper = receiverHelper;
            }

            #region Свойства (открытые)

            public int BytesRead { get; private set; }

            public int TotalBytesRead { get; set; }

            public int LimitBytesRead { get; set; }

            #region Переопределённые

            public override bool CanRead
            {
                get { return _baseStream.CanRead; }
            }

            public override bool CanSeek
            {
                get { return _baseStream.CanSeek; }
            }

            public override bool CanTimeout
            {
                get { return _baseStream.CanTimeout; }
            }

            public override bool CanWrite
            {
                get { return _baseStream.CanWrite; }
            }

            public override long Length
            {
                get { return _baseStream.Length; }
            }

            public override long Position
            {
                get { return _baseStream.Position; }
                set { _baseStream.Position = value; }
            }

            #endregion

            #endregion

            #region Методы (открытые)

            public override void Flush()
            {
                _baseStream.Flush();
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
                if (LimitBytesRead != 0)
                {
                    var length = LimitBytesRead - TotalBytesRead;
                    if (length == 0)
                    {
                        return 0;
                    }

                    if (length > buffer.Length)
                    {
                        length = buffer.Length;
                    }

                    if (_receiverHelper.HasData)
                    {
                        BytesRead = _receiverHelper.Read(buffer, offset, length);
                    }
                    else
                    {
                        BytesRead = _baseStream.Read(buffer, offset, length);
                    }
                }
                else
                {
                    if (_receiverHelper.HasData)
                    {
                        BytesRead = _receiverHelper.Read(buffer, offset, count);
                    }
                    else
                    {
                        BytesRead = _baseStream.Read(buffer, offset, count);
                    }
                }

                TotalBytesRead += BytesRead;

                return BytesRead;
            }

            public override void Write(byte[] buffer, int offset, int count)
            {
                _baseStream.Write(buffer, offset, count);
            }

            #endregion
        }

       

        #endregion

        #region 静态字段（封闭）

        private static readonly byte[] _openHtmlSignature = Encoding.ASCII.GetBytes("<html");
        private static readonly byte[] _closeHtmlSignature = Encoding.ASCII.GetBytes("</html>");

        private static readonly Regex _keepAliveTimeoutRegex = new Regex(
            @"timeout(|\s+)=(|\s+)(?<value>\d+)",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex _keepAliveMaxRegex = new Regex(
            @"max(|\s+)=(|\s+)(?<value>\d+)",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex _contentCharsetRegex = new Regex(
            @"charset(|\s+)=(|\s+)(?<value>[a-z,0-9,-]+)",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        #endregion

        #region 场（封闭）

        private readonly HttpRequest _request;
        private ReceiverHelper _receiverHelper;

        private readonly Dictionary<string, string> _headers =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

      //  private readonly CookieDictionary _rawCookies = new CookieDictionary();

        /// <summary>
        ///     错误发生时，是否从HTTP服务器接收响应
        /// </summary>
        public bool HasError { get; private set; }

        /// <summary>
        ///     是否不加载网页内容
        /// </summary>
        public bool MessageBodyLoaded { get; private set; }

        /// <summary>
        ///     网页是否返回为200状态码
        /// </summary>
        public bool IsOk => StatusCode == HttpStatusCode.OK;

        /// <summary>
        /// 重定向条件是否成立
        /// </summary>
        public bool HasRedirect
        {
            get
            {
                var numStatusCode = (int) StatusCode;

                if (numStatusCode >= 300 && numStatusCode < 400)
                {
                    return true;
                }

                if (_headers.ContainsKey("Location"))
                {
                    return true;
                }

                if (_headers.ContainsKey("Redirect-Location"))
                {
                    return true;
                }

                return false;
            }
        }


        public int ReconnectCount { get; internal set; }

        #region Основные данные
        /// <summary>
        /// 请求的页面
        /// </summary>
        public Uri Address { get; private set; }

        /// <summary>
        /// Http使用的方式
        /// </summary>
        public HttpMethod Method { get; private set; }
        /// <summary>
        /// Http使用的协议
        /// </summary>
        public Version ProtocolVersion { get; private set; }

        /// <summary>
        /// Http返回的信息
        /// </summary>
        public HttpStatusCode StatusCode { get; private set; }

        /// <summary>
        /// 跳转的Uri地址
        /// </summary>
        public Uri RedirectAddress { get; private set; }
        /// <summary>
        /// 返回的Cookie字符串
        /// </summary>
        public string CookieStr { get; private set; }

         
        #endregion

        #region HTTP-заголовки
        /// <summary>
        /// 网页编码
        /// </summary>
        public Encoding CharacterSet { get; private set; }
        /// <summary>
        /// 网页长度
        /// </summary>
        public int ContentLength { get; private set; }
        /// <summary>
        /// 网页类型
        /// </summary>
        public string ContentType { get; private set; }
        /// <summary>
        /// 重定向Locationf 
        /// </summary>
        public string Location => this["Location"];

        /// <summary>
        ///     返回的Cookie头
        /// </summary>
        //public CookieDictionary Cookies { get; private set; }

        /// <summary>
        ///     返回KeepAlive永久连接的时间（以毫秒为单位）
        /// </summary>
        public int? KeepAliveTimeout { get; private set; }

        /// <summary>
        ///     允许的最大数量的请求连接.
        /// </summary>
        public int? MaximumKeepAliveRequests { get; private set; }

        #endregion

        #endregion

        #region （开放）的方法

        /// <summary>
        ///     返回的字节数组
        /// </summary>
        public byte[] ToBytes()
        {
            #region Проверка состояния

            if (HasError)
            {
                throw new InvalidOperationException(
                    Resources.InvalidOperationException_HttpResponse_HasError);
            }

            #endregion

            if (MessageBodyLoaded)
            {
                return new byte[0];
            }

            var memoryStream = new MemoryStream(
                ContentLength == -1 ? 0 : ContentLength);

            try
            {
                var source = GetMessageBodySource();

                foreach (var bytes in source)
                {
                    memoryStream.Write(bytes.Value, 0, bytes.Length);
                }
            }
            catch (Exception ex)
            {
                HasError = true;

                if (ex is IOException || ex is InvalidOperationException)
                {
                    throw NewHttpException(Resources.HttpException_FailedReceiveMessageBody, ex);
                }

                throw;
            }

            if (ConnectionClosed())
            {
                _request.Dispose();
            }

            MessageBodyLoaded = true;
            memoryStream.Position = 0;
            return memoryStream.ToArray();
        }

     
        public override string ToString()
        {
             if (HasError)
            {
                throw new InvalidOperationException(Resources.InvalidOperationException_HttpResponse_HasError);
            } 
            if (MessageBodyLoaded)
            {
                return string.Empty;
            } 
            var memoryStream = new MemoryStream(ContentLength == -1 ? 0 : ContentLength);

            try
            {
                var source = GetMessageBodySource();

                foreach (var bytes in source)
                {
                    memoryStream.Write(bytes.Value, 0, bytes.Length);
                }
            }
            catch (Exception ex)
            {
                HasError = true;

                if (ex is IOException || ex is InvalidOperationException)
                {
                    throw NewHttpException(Resources.HttpException_FailedReceiveMessageBody, ex);
                } 
                throw;
            }

            if (ConnectionClosed())
            {
                _request.Dispose();
            }

            MessageBodyLoaded = true;

            var text = CharacterSet.GetString(memoryStream.GetBuffer(), 0, (int) memoryStream.Length);

            return text;
        }

        /// <summary>
        ///     下载并保存新文件指定的路径
        /// </summary>
        public void ToFile(string path)
        {
            if (HasError)
            {
                throw new InvalidOperationException(Resources.InvalidOperationException_HttpResponse_HasError);
            } 

            if (path == null)
            {
                throw new ArgumentNullException(nameof(path));
            } 

            if (MessageBodyLoaded)
            {
                return;
            }

            try
            {
                using (var fileStream = new FileStream(path, FileMode.Create))
                {
                    var source = GetMessageBodySource();

                    foreach (var bytes in source)
                    {
                        fileStream.Write(bytes.Value, 0, bytes.Length);
                    }
                }
            }
                #region Catch's

            catch (ArgumentException ex)
            {
                throw ExceptionHelper.WrongPath("path", ex);
            }
            catch (NotSupportedException ex)
            {
                throw ExceptionHelper.WrongPath("path", ex);
            }
            catch (Exception ex)
            {
                HasError = true;

                if (ex is IOException || ex is InvalidOperationException)
                {
                    throw NewHttpException(Resources.HttpException_FailedReceiveMessageBody, ex);
                }

                throw;
            }

            #endregion

            if (ConnectionClosed())
            {
                _request.Dispose();
            }

            MessageBodyLoaded = true;
        }

    

        /// <summary>
        ///     返回为内存流.
        /// </summary>
        public MemoryStream ToMemoryStream()
        {
            #region Проверка состояния

            if (HasError)
            {
                throw new InvalidOperationException(
                    Resources.InvalidOperationException_HttpResponse_HasError);
            }

            #endregion

            if (MessageBodyLoaded)
            {
                return null;
            }

            var memoryStream = new MemoryStream(
                ContentLength == -1 ? 0 : ContentLength);

            try
            {
                var source = GetMessageBodySource();

                foreach (var bytes in source)
                {
                    memoryStream.Write(bytes.Value, 0, bytes.Length);
                }
            }
            catch (Exception ex)
            {
                HasError = true;

                if (ex is IOException || ex is InvalidOperationException)
                {
                    throw NewHttpException(Resources.HttpException_FailedReceiveMessageBody, ex);
                }

                throw;
            }

            if (ConnectionClosed())
            {
                _request.Dispose();
            }

            MessageBodyLoaded = true;

            return memoryStream;
        }

        /// <summary>
        ///     跳过消息体。该方法应引起，如果不需要的消息体
        ///     ///
        /// </summary>
        public void None()
        {
            #region Проверка состояния

            if (HasError)
            {
                throw new InvalidOperationException(
                    Resources.InvalidOperationException_HttpResponse_HasError);
            }

            #endregion

            if (MessageBodyLoaded)
            {
                return;
            }

            if (ConnectionClosed())
            {
                _request.Dispose();
            }
            else
            {
                try
                {
                    GetMessageBodySource();

                  //  var source = GetMessageBodySource();
                    //foreach (var bytes in source)
                    //{
                    //}
                }
                catch (Exception ex)
                {
                    HasError = true;

                    if (ex is IOException || ex is InvalidOperationException)
                    {
                        throw NewHttpException(Resources.HttpException_FailedReceiveMessageBody, ex);
                    }

                    throw;
                }
            }

            MessageBodyLoaded = true;
        }

        #region Работа с куки

        

         

        #endregion

        #region Работа с заголовками

        /// <summary>
        ///     指定是否包含指定的HTTP header
        /// </summary>
        public bool ContainsHeader(string headerName)
        {
            #region Проверка параметров

            if (headerName == null)
            {
                throw new ArgumentNullException("headerName");
            }

            if (headerName.Length == 0)
            {
                throw ExceptionHelper.EmptyString("headerName");
            }

            #endregion

            return _headers.ContainsKey(headerName);
        }

        /// <summary>
        ///     指定是否包含指定的HTTP header
        /// </summary>
        /// <param name="header">HTTP-заголовок.</param>
        /// <returns>
        ///     Значение <see langword="true" />, если указанный HTTP-заголовок содержится, иначе значение
        ///     <see langword="false" />.
        /// </returns>
        public bool ContainsHeader(HttpHeader header)
        {
            return ContainsHeader(Http.Headers[header]);
        }

        /// <summary>
        ///     head 头枚举
        /// </summary>
        /// <returns>Коллекция HTTP-заголовков.</returns>
        public Dictionary<string, string>.Enumerator EnumerateHeaders()
        {
            return _headers.GetEnumerator();
        }

        #endregion

        #endregion

        #region 方法（封闭）

        #region 数据下载

        private void ReceiveStartingLine()
        {
            string startingLine;

            while (true)
            {
                startingLine = _receiverHelper.ReadLine();

                if (startingLine.Length == 0)
                {
                    var exception =
                        NewHttpException(Resources.HttpException_ReceivedEmptyResponse);

                    exception.EmptyMessageBody = true;

                    throw exception;
                }
                if (startingLine == Http.NewLine)
                {
                }
                else
                {
                    break;
                }
            }

            var version = startingLine.Substring("HTTP/", " ");
            var statusCode = startingLine.Substring(" ", " ");

            if (statusCode.Length == 0)
            { 
                statusCode = startingLine.Substring(" ", Http.NewLine);
            }

            if (version.Length == 0 || statusCode.Length == 0)
            {
                throw NewHttpException(Resources.HttpException_ReceivedEmptyResponse);
            }

            ProtocolVersion = Version.Parse(version);

            StatusCode = (HttpStatusCode) Enum.Parse(
                typeof (HttpStatusCode), statusCode);
        }
 

        /// <summary>
        ///     接收的头信息
        /// </summary>
        private void ReceiveHeaders()
        {
            CookieStr = string.Empty;
            while (true)
            {
                var header = _receiverHelper.ReadLine();

                if (header == Http.NewLine)
                    return;
                var separatorPos = header.IndexOf(':');

                if (separatorPos == -1)
                {
                    var message = string.Format(
                        Resources.HttpException_WrongHeader, header, Address.Host);

                    throw NewHttpException(message);
                }

                var headerName = header.Substring(0, separatorPos);
                var headerValue = header.Substring(separatorPos + 1).Trim(' ', '\t', '\r', '\n');
                
                ///Cookie可能分为多行
                if (headerName.Equals("Set-Cookie", StringComparison.OrdinalIgnoreCase))
                {
                   if (string.IsNullOrEmpty(CookieStr))
                   CookieStr =   headerValue;
                   else
                   {
                        CookieStr = CookieStr + ";," + headerValue;//这里注意要加上,号..
                    }
                }
                else
                {
                    _headers[headerName] = headerValue;
                }
            }
        }

        #endregion

        #region 加载消息体

        private IEnumerable<BytesWraper> GetMessageBodySource()
        {
            if (_headers.ContainsKey("Content-Encoding"))
            {
                return GetMessageBodySourceZip();
            }

            return GetMessageBodySourceStd();
        }

        /// <summary>
        ///     未经压缩的流
        /// </summary>
        /// <returns></returns>
        private IEnumerable<BytesWraper> GetMessageBodySourceStd()
        {
            if (_headers.ContainsKey("Transfer-Encoding"))
            {
                return ReceiveMessageBodyChunked();
            }

            if (ContentLength != -1)
            {
                return ReceiveMessageBody(ContentLength);
            }

            return ReceiveMessageBody(_request.ClientStream);
        }

        /// <summary>
        ///     压缩的流
        /// </summary>
        /// <returns></returns>
        private IEnumerable<BytesWraper> GetMessageBodySourceZip()
        {
            if (_headers.ContainsKey("Transfer-Encoding"))
            {
                return ReceiveMessageBodyChunkedZip();
            }

            if (ContentLength != -1)
            {
                return ReceiveMessageBodyZip(ContentLength);
            }

            var streamWrapper = new ZipWraperStream(
                _request.ClientStream, _receiverHelper);

            return ReceiveMessageBody(GetZipStream(streamWrapper));
        }
         
        private IEnumerable<BytesWraper> ReceiveMessageBody(Stream stream)
        {
            var bytesWraper = new BytesWraper();

            var bufferSize = _request.TcpClient.ReceiveBufferSize;
            var buffer = new byte[bufferSize];

            bytesWraper.Value = buffer;

            var begBytesRead = 0;

            // Считываем начальные данные из тела сообщения.
            if (stream is GZipStream || stream is DeflateStream)
            {
                begBytesRead = stream.Read(buffer, 0, bufferSize);
            }
            else
            {
                if (_receiverHelper == null)
                {
                    _receiverHelper = new ReceiverHelper(_request.TcpClient.ReceiveBufferSize);
                    _receiverHelper.Init(stream);
                }
     
                if (_receiverHelper.HasData)
                {
                    begBytesRead = _receiverHelper.Read(buffer, 0, bufferSize);
                } 
                if (begBytesRead < bufferSize)
                {
                    begBytesRead += stream.Read(buffer, begBytesRead, bufferSize - begBytesRead);
                }
            }

            // Возвращаем начальные данные.
            bytesWraper.Length = begBytesRead;
            yield return bytesWraper;

            // Проверяем, есть ли открывающий тег '<html'.
            // Если есть, то считываем данные то тех пор, пока не встретим закрывающий тек '</html>'.
            var isHtml = FindSignature(buffer, begBytesRead, _openHtmlSignature);

            if (isHtml)
            {
                var found = FindSignature(buffer, begBytesRead, _closeHtmlSignature);

                // Проверяем, есть ли в начальных данных закрывающий тег.
                if (found)
                {
                    yield break;
                }
            }

            while (true)
            {
                var bytesRead = stream.Read(buffer, 0, bufferSize);

                // Если тело сообщения представляет HTML.
                if (isHtml)
                {
                    if (bytesRead == 0)
                    {
                        WaitData();

                        continue;
                    }

                    var found = FindSignature(buffer, bytesRead, _closeHtmlSignature);

                    if (found)
                    {
                        bytesWraper.Length = bytesRead;
                        yield return bytesWraper;

                        yield break;
                    }
                }
                else if (bytesRead == 0)
                {
                    yield break;
                }

                bytesWraper.Length = bytesRead;
                yield return bytesWraper;
            }
        }
         
        private IEnumerable<BytesWraper> ReceiveMessageBody(int contentLength)
        {
            var stream = _request.ClientStream;
            var bytesWraper = new BytesWraper();

            var bufferSize = _request.TcpClient.ReceiveBufferSize;
            var buffer = new byte[bufferSize];

            bytesWraper.Value = buffer;

            var totalBytesRead = 0;

            while (totalBytesRead != contentLength)
            {
                int bytesRead;

                bytesRead = _receiverHelper.HasData ? _receiverHelper.Read(buffer, 0, bufferSize) : stream.Read(buffer, 0, bufferSize);

                if (bytesRead == 0)
                {
                    WaitData();
                }
                else
                {
                    totalBytesRead += bytesRead;

                    bytesWraper.Length = bytesRead;
                    yield return bytesWraper;
                }
            }
        }
         
        private IEnumerable<BytesWraper> ReceiveMessageBodyChunked()
        {
            var stream = _request.ClientStream;
            var bytesWraper = new BytesWraper();

            var bufferSize = _request.TcpClient.ReceiveBufferSize;
            var buffer = new byte[bufferSize];

            bytesWraper.Value = buffer;

            while (true)
            {
                var line = _receiverHelper.ReadLine();

                // Если достигнут конец блока.
                if (line == Http.NewLine)
                    continue;

                line = line.Trim(' ', '\r', '\n');

                // Если достигнут конец тела сообщения.
                if (line == string.Empty)
                    yield break;

                int blockLength;
                var totalBytesRead = 0;

                #region Задаём длину блока

                try
                {
                    blockLength = Convert.ToInt32(line, 16);
                }
                catch (Exception ex)
                {
                    if (ex is FormatException || ex is OverflowException)
                    {
                        throw NewHttpException(string.Format(
                            Resources.HttpException_WrongChunkedBlockLength, line), ex);
                    }

                    throw;
                }

                #endregion

                // Если достигнут конец тела сообщения.
                if (blockLength == 0)
                    yield break;

                while (totalBytesRead != blockLength)
                {
                    var length = blockLength - totalBytesRead;

                    if (length > bufferSize)
                    {
                        length = bufferSize;
                    }

                    int bytesRead;

                    if (_receiverHelper.HasData)
                    {
                        bytesRead = _receiverHelper.Read(buffer, 0, length);
                    }
                    else
                    {
                        bytesRead = stream.Read(buffer, 0, length);
                    }

                    if (bytesRead == 0)
                    {
                        WaitData();
                    }
                    else
                    {
                        totalBytesRead += bytesRead;

                        bytesWraper.Length = bytesRead;
                        yield return bytesWraper;
                    }
                }
            }
        }

        private IEnumerable<BytesWraper> ReceiveMessageBodyZip(int contentLength)
        {
            var bytesWraper = new BytesWraper();
            var streamWrapper = new ZipWraperStream(
                _request.ClientStream, _receiverHelper);

            using (var stream = GetZipStream(streamWrapper))
            {
                var bufferSize = _request.TcpClient.ReceiveBufferSize;
                var buffer = new byte[bufferSize];

                bytesWraper.Value = buffer;

                while (true)
                {
                    var bytesRead = stream.Read(buffer, 0, bufferSize);

                    if (bytesRead == 0)
                    {
                        if (streamWrapper.TotalBytesRead == contentLength)
                        {
                            yield break;
                        }
                        WaitData();

                        continue;
                    }

                    bytesWraper.Length = bytesRead;
                    yield return bytesWraper;
                }
            }
        }

        private IEnumerable<BytesWraper> ReceiveMessageBodyChunkedZip()
        {
            var bytesWraper = new BytesWraper();
            var streamWrapper = new ZipWraperStream
                (_request.ClientStream, _receiverHelper);

            using (var stream = GetZipStream(streamWrapper))
            {
                var bufferSize = _request.TcpClient.ReceiveBufferSize;
                var buffer = new byte[bufferSize];

                bytesWraper.Value = buffer;

                while (true)
                {
                    var line = _receiverHelper.ReadLine();

                    // Если достигнут конец блока.
                    if (line == Http.NewLine)
                        continue;

                    line = line.Trim(' ', '\r', '\n');

                    // Если достигнут конец тела сообщения.
                    if (line == string.Empty)
                        yield break;

                    int blockLength;

                    #region Задаём длину блока

                    try
                    {
                        blockLength = Convert.ToInt32(line, 16);
                    }
                    catch (Exception ex)
                    {
                        if (ex is FormatException || ex is OverflowException)
                        {
                            throw NewHttpException(string.Format(
                                Resources.HttpException_WrongChunkedBlockLength, line), ex);
                        }

                        throw;
                    }

                    #endregion

                    // Если достигнут конец тела сообщения.
                    if (blockLength == 0)
                        yield break;

                    streamWrapper.TotalBytesRead = 0;
                    streamWrapper.LimitBytesRead = blockLength;

                    while (true)
                    {
                        var bytesRead = stream.Read(buffer, 0, bufferSize);

                        if (bytesRead == 0)
                        {
                            if (streamWrapper.TotalBytesRead == blockLength)
                            {
                                break;
                            }
                            WaitData();

                            continue;
                        }

                        bytesWraper.Length = bytesRead;
                        yield return bytesWraper;
                    }
                }
            }
        }

        #endregion

        #region 接收HTTP标头的值

        private bool ConnectionClosed()
        {
            if (_headers.ContainsKey("Connection") &&
                _headers["Connection"].Equals("close", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (_headers.ContainsKey("Proxy-Connection") &&
                _headers["Proxy-Connection"].Equals("close", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return false;
        }

        private int? GetKeepAliveTimeout()
        {
            if (!_headers.ContainsKey("Keep-Alive"))
                return null;

            var header = _headers["Keep-Alive"];
            var match = _keepAliveTimeoutRegex.Match(header);

            if (match.Success)
                return int.Parse(match.Groups["value"].Value)*1000; // В миллисекундах.

            return null;
        }

        private int? GetKeepAliveMax()
        {
            if (!_headers.ContainsKey("Keep-Alive"))
                return null;

            var header = _headers["Keep-Alive"];
            var match = _keepAliveMaxRegex.Match(header);
            if (match.Success)
                return int.Parse(match.Groups["value"].Value);
            return null;
        }

        private Uri GetLocation()
        {
            string location;

            if (!_headers.TryGetValue("Location", out location))
                _headers.TryGetValue("Redirect-Location", out location);

            if (string.IsNullOrEmpty(location))
                return null;

            Uri redirectAddress;
            var baseAddress = _request.Address;
            Uri.TryCreate(baseAddress, location, out redirectAddress);
            return redirectAddress;
        }


        private string GetCookiestr()
        {
            string cookie;
             _headers.TryGetValue("Set-Cookie", out cookie);
            return cookie;
        }

        /// <summary>
        ///     识别字符编码
        /// </summary>
        /// <returns></returns>
        private Encoding GetCharacterSet()
        {
            if (!_headers.ContainsKey("Content-Type"))
                return _request.CharacterSet ?? Encoding.Default;

            var header = _headers["Content-Type"];
            var match = _contentCharsetRegex.Match(header);

            if (!match.Success)
                return _request.CharacterSet ?? Encoding.Default;

            var charset = match.Groups["value"];

            try
            {
                return Encoding.GetEncoding(charset.Value);
            }
            catch (ArgumentException ex)
            {
                return _request.CharacterSet ?? Encoding.Default;
            }
        }

        private int GetContentLength()
        {
            if (_headers.ContainsKey("Content-Length"))
            {
                int contentLength;
                int.TryParse(_headers["Content-Length"], out contentLength);
                return contentLength;
            }

            return -1;
        }

        private string GetContentType()
        {
            if (_headers.ContainsKey("Content-Type"))
            {
                var contentType = _headers["Content-Type"];
                var endTypePos = contentType.IndexOf(';');
                if (endTypePos != -1)
                    contentType = contentType.Substring(0, endTypePos); 
                return contentType;
            }

            return string.Empty;
        }

        #endregion

        private void WaitData()
        {
            var sleepTime = 0;
            var delay = _request.TcpClient.ReceiveTimeout < 10
                ? 10
                : _request.TcpClient.ReceiveTimeout;

            while (!_request.ClientNetworkStream.DataAvailable)
            {
                if (sleepTime >= delay)
                {
                    throw NewHttpException(Resources.HttpException_WaitDataTimeout);
                } 
                sleepTime += 10;
                Thread.Sleep(10);
            }
        }

        private Stream GetZipStream(Stream stream)
        {
            var contentEncoding = _headers["Content-Encoding"].ToLower();

            switch (contentEncoding)
            {
                case "gzip":
                    return new GZipStream(stream, CompressionMode.Decompress, true);

                case "deflate":
                    return new DeflateStream(stream, CompressionMode.Decompress, true); 
                default:
                    throw new InvalidOperationException(string.Format(
                        Resources.InvalidOperationException_NotSupportedEncodingFormat, contentEncoding));
            }
        }

        private bool FindSignature(byte[] source, int sourceLength, byte[] signature)
        {
            var length = sourceLength - signature.Length + 1;

            for (var sourceIndex = 0; sourceIndex < length; ++sourceIndex)
            {
                for (var signatureIndex = 0; signatureIndex < signature.Length; ++signatureIndex)
                {
                    var sourceByte = source[signatureIndex + sourceIndex];
                    var sourceChar = (char) sourceByte;

                    if (char.IsLetter(sourceChar))
                    {
                        sourceChar = char.ToLower(sourceChar);
                    }

                    sourceByte = (byte) sourceChar;

                    if (sourceByte != signature[signatureIndex])
                    {
                        break;
                    }
                    if (signatureIndex == signature.Length - 1)
                    {
                        return true;
                    }
                }
            }

            return false;
        } 
        private HttpException NewHttpException(string message, Exception innerException = null)
        {
            return new HttpException(string.Format(message, Address.Host),
                HttpExceptionStatus.ReceiveFailure, HttpStatusCode.None, innerException);
        }

        #endregion
    }
}