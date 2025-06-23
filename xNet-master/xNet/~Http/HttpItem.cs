using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace xNet
{
    public class HttpItem
    {
        private MultipartContent AddedMultipartData => _temporaryMultipartContent ?? (_temporaryMultipartContent = new MultipartContent());
        #region 每次请求需要清空。然后检测的。。 
        /// <summary>
        ///     请求参数集合
        /// </summary>
        public RequestParams _temporaryParams;
        /// <summary>
        ///     返回或设置采用的编码.
        /// </summary>
        public Encoding CharacterSet { get; set; }

        /// <summary>
        ///     Url临时参数
        /// </summary>
        public RequestParams _temporaryUrlParams;

        /// <summary>
        ///     Head头集合
        /// </summary>
        public Dictionary<string, string> _temporaryHeaders;

        public MultipartContent _temporaryMultipartContent;

        #endregion 
        #region 增加临时参数

        /// <summary>
        ///     增加了临时参数的URL地址。
        /// </summary>
        public HttpItem AddUrlParam(string name, object value = null)
        {
            #region Проверка параметров

            if (name == null)
            {
                throw new ArgumentNullException("name");
            }

            if (name.Length == 0)
            {
                throw ExceptionHelper.EmptyString("name");
            }

            #endregion

            if (_temporaryUrlParams == null)
            {
                _temporaryUrlParams = new RequestParams();
            }

            _temporaryUrlParams[name] = value;

            return this;
        }

        /// <summary>
        ///     增加了临时参数的URL地址。
        /// </summary>
        public HttpItem AddParam(string name, object value = null)
        {
            #region Проверка параметров

            if (name == null)
            {
                throw new ArgumentNullException("name");
            }

            if (name.Length == 0)
            {
                throw ExceptionHelper.EmptyString("name");
            }

            #endregion

            if (_temporaryParams == null)
            {
                _temporaryParams = new RequestParams();
            }
            _temporaryParams[name] = value;
            return this;
        }

        public HttpItem AddField(string name, object value = null)
        {
            return AddField(name, value, CharacterSet ?? Encoding.UTF8);
        }

        public HttpItem AddField(string name, object value, Encoding encoding)
        {
            #region Проверка параметров

            if (name == null)
            {
                throw new ArgumentNullException("name");
            }

            if (name.Length == 0)
            {
                throw ExceptionHelper.EmptyString("name");
            }

            if (encoding == null)
            {
                throw new ArgumentNullException("encoding");
            }

            #endregion

            var contentValue = value == null ? string.Empty : value.ToString();

            AddedMultipartData.Add(new StringContent(contentValue, encoding), name);

            return this;
        }

        public HttpItem AddField(string name, byte[] value)
        {
            #region Проверка параметров

            if (name == null)
            {
                throw new ArgumentNullException("name");
            }

            if (name.Length == 0)
            {
                throw ExceptionHelper.EmptyString("name");
            }

            if (value == null)
            {
                throw new ArgumentNullException("value");
            }

            #endregion

            AddedMultipartData.Add(new BytesContent(value), name);

            return this;
        }

        public HttpItem AddFile(string name, string fileName, byte[] value)
        {
            #region Проверка параметров

            if (name == null)
            {
                throw new ArgumentNullException("name");
            }

            if (name.Length == 0)
            {
                throw ExceptionHelper.EmptyString("name");
            }

            if (fileName == null)
            {
                throw new ArgumentNullException("fileName");
            }

            if (value == null)
            {
                throw new ArgumentNullException("value");
            }

            #endregion

            AddedMultipartData.Add(new BytesContent(value), name, fileName);

            return this;
        }


        public HttpItem AddFile(string name, string fileName, string contentType, byte[] value)
        {
            #region Проверка параметров

            if (name == null)
            {
                throw new ArgumentNullException("name");
            }

            if (name.Length == 0)
            {
                throw ExceptionHelper.EmptyString("name");
            }

            if (fileName == null)
            {
                throw new ArgumentNullException("fileName");
            }

            if (contentType == null)
            {
                throw new ArgumentNullException("contentType");
            }

            if (value == null)
            {
                throw new ArgumentNullException("value");
            }

            #endregion

            AddedMultipartData.Add(new BytesContent(value), name, fileName, contentType);

            return this;
        }


        public HttpItem AddFile(string name, string fileName, Stream stream)
        {
            #region Проверка параметров

            if (name == null)
            {
                throw new ArgumentNullException("name");
            }

            if (name.Length == 0)
            {
                throw ExceptionHelper.EmptyString("name");
            }

            if (fileName == null)
            {
                throw new ArgumentNullException("fileName");
            }

            if (stream == null)
            {
                throw new ArgumentNullException("stream");
            }

            #endregion

            AddedMultipartData.Add(new StreamContent(stream), name, fileName);

            return this;
        }

        public HttpItem AddFile(string name, string fileName, string path)
        {
            #region Проверка параметров

            if (name == null)
            {
                throw new ArgumentNullException("name");
            }

            if (name.Length == 0)
            {
                throw ExceptionHelper.EmptyString("name");
            }

            if (fileName == null)
            {
                throw new ArgumentNullException("fileName");
            }

            if (path == null)
            {
                throw new ArgumentNullException("path");
            }

            if (path.Length == 0)
            {
                throw ExceptionHelper.EmptyString("path");
            }

            #endregion

            AddedMultipartData.Add(new FileContent(path), name, fileName);

            return this;
        }

        public HttpItem AddFile(string name, string path)
        {
            #region Проверка параметров

            if (name == null)
            {
                throw new ArgumentNullException("name");
            }

            if (name.Length == 0)
            {
                throw ExceptionHelper.EmptyString("name");
            }

            if (path == null)
            {
                throw new ArgumentNullException("path");
            }

            if (path.Length == 0)
            {
                throw ExceptionHelper.EmptyString("path");
            }

            #endregion

            AddedMultipartData.Add(new FileContent(path),
                name, Path.GetFileName(path));

            return this;
        }

        public HttpItem AddHeader(string name, string value)
        {
            #region Проверка параметров

            if (name == null)
            {
                throw new ArgumentNullException("name");
            }

            if (name.Length == 0)
            {
                throw ExceptionHelper.EmptyString("name");
            }

            if (value == null)
            {
                throw new ArgumentNullException("value");
            }

            if (value.Length == 0)
            {
                throw ExceptionHelper.EmptyString("value");
            }

            if (IsClosedHeader(name))
            { 
                throw new ArgumentException(string.Format(Resources.ArgumentException_HttpRequest_SetNotAvailableHeader, name), "name");
            }

            #endregion

            if (_temporaryHeaders == null)
            {
                _temporaryHeaders = new Dictionary<string, string>();
            }
            _temporaryHeaders[name] = value;

            return this;
        }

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

        // 验证是否关闭这个Head.
        private bool IsClosedHeader(string name)
        {
            return ClosedHeaders.Contains(name, StringComparer.OrdinalIgnoreCase);
        }
        public HttpItem AddHeader(HttpHeader header, string value)
        {
            AddHeader(Http.Headers[header], value);

            return this;
        }

        #endregion
    }
}