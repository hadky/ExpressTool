using System;
using System.IO;

namespace xNet
{
    /// <summary>
    ///     流的形式  .
    /// </summary>
    public class StreamContent : HttpContent
    {
        /// <summary>
        ///     初始化 <see cref="StreamContent" />.
        /// </summary>
        public StreamContent(Stream content, int bufferSize = 32768)
        {
            #region Проверка параметров

            if (content == null)
            {
                throw new ArgumentNullException("content");
            }

            if (!content.CanRead || !content.CanSeek)
            {
                throw new ArgumentException(Resources.ArgumentException_CanNotReadOrSeek, "content");
            }

            if (bufferSize < 1)
            {
                throw ExceptionHelper.CanNotBeLess("bufferSize", 1);
            }

            #endregion

            _content = content;
            _bufferSize = bufferSize;
            _initialStreamPosition = _content.Position;

            _contentType = "application/octet-stream";
        }


        /// <summary>
        ///     类的新实例初始化 <see cref="StreamContent" />.
        /// </summary>
        protected StreamContent()
        {
        }


        /// <summary>
        ///     免非制导（并在必要时使用的资源和管理的对象） <see cref="HttpContent" />.
        /// </summary>
        protected override void Dispose(bool disposing)
        {
            if (disposing && _content != null)
            {
                _content.Dispose();
                _content = null;
            }
        }


        private void ThrowIfDisposed()
        {
            if (_content == null)
            {
                throw new ObjectDisposedException("StreamContent");
            }
        }

        #region

        /// <summary>Содержимое тела запроса.</summary>
        protected Stream _content;

        /// <summary>Размер буфера в байтах для потока.</summary>
        protected int _bufferSize;

        /// <summary>Позиция в байтах, с которой начинается считывание данных из потока.</summary>
        protected long _initialStreamPosition;

        #endregion

        #region Методы (открытые)

        /// <summary>
        ///     计算并返回查询的长度（以字节为单位）的身体.
        /// </summary>
        public override long CalculateContentLength()
        {
            ThrowIfDisposed();

            return _content.Length;
        }

        /// <summary>
        ///     将数据写入流中.
        /// </summary>
        public override void WriteTo(Stream stream)
        {
            ThrowIfDisposed();

            #region Проверка параметров

            if (stream == null)
            {
                throw new ArgumentNullException("stream");
            }

            #endregion

            _content.Position = _initialStreamPosition;

            var buffer = new byte[_bufferSize];

            while (true)
            {
                var bytesRead = _content.Read(buffer, 0, buffer.Length);

                if (bytesRead == 0)
                {
                    break;
                }

                stream.Write(buffer, 0, bytesRead);
            }
        }

        #endregion
    }
}