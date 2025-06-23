using System;
using System.IO;

namespace xNet
{
    public abstract class HttpContent
    {
        protected string _contentType = string.Empty;

        public string ContentType
        {
            get
            {
                return this._contentType;
            }
            set
            {
                this._contentType = (value ?? string.Empty);
            }
        }

        public abstract long CalculateContentLength();

        public abstract void WriteTo(Stream stream);

        public void Dispose()
        {
            this.Dispose(true);
        }

        protected virtual void Dispose(bool disposing)
        {
        }
    }
}
