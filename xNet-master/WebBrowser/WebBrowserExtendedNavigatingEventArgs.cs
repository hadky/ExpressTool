using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;

namespace xNet.WebBrowser
{
    public class WebBrowserExtendedNavigatingEventArgs : CancelEventArgs
    {
        private string _Url;
        private string _Frame;
        public string Url
        {
            get
            {
                return this._Url;
            }
        }
        public string Frame
        {
            get
            {
                return this._Frame;
            }
        }
        public WebBrowserExtendedNavigatingEventArgs(string url, string frame)
        {
            this._Url = url;
            this._Frame = frame;
        }
    }
}
