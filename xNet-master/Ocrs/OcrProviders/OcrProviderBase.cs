using System;
using System.Collections.Generic;
using xNet.Exceptions;
using xNet.Extensions;

namespace xNet.Ocrs.OcrProviders
{
    public abstract class OcrProviderBase : IOcr
    {
        protected string UserName;
        protected string UserPass;
        protected string SoftId;

        #region 错误代码

        protected Dictionary<string, string> ErrDef { get; set; }

        #endregion

        protected string CodeType { get; set; }
        public bool Initialized { get; protected set; }

        public virtual string DoOcr(byte[] imageBytes, out string id)
        {
            throw new NotImplementedException();
        }

        public virtual void ReportError(string id)
        {
            throw new NotImplementedException();
        }

        protected void ThrowIfError(int code)
        {
            if (ErrDef.ContainsKey(code.ToString()))
            {
                Initialized = false;
                throw new ErrorException($"【{GetType().Psrsername()}软件ID:{SoftId}】错误\t{ErrDef[code.ToString()]}");
            }
        }
    }
}