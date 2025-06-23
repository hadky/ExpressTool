using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace xNet.WebBrowser
{
    public class ExtendedWebBrowser : System.Windows.Forms.WebBrowser
    {
        private AxHost.ConnectionPointCookie _cookie;
        private WebBrowserExtendedEvents _events;
        public event EventHandler<WebBrowserExtendedNavigatingEventArgs> BeforeNavigate;
        public event EventHandler<WebBrowserExtendedNavigatingEventArgs> BeforeNewWindow;

        protected override void CreateSink()
        {
            base.CreateSink();
            _events = new WebBrowserExtendedEvents(this);
            _cookie = new AxHost.ConnectionPointCookie(ActiveXInstance, _events, typeof (DWebBrowserEvents2));
        }

        protected override void DetachSink()
        {
            if (null != _cookie)
            {
                _cookie.Disconnect();
                _cookie = null;
            }
            base.DetachSink();
        }

        protected void OnBeforeNewWindow(string url, out bool cancel)
        {
            var beforeNewWindow = BeforeNewWindow;
            var webBrowserExtendedNavigatingEventArgs = new WebBrowserExtendedNavigatingEventArgs(url, null);
            beforeNewWindow?.Invoke(this, webBrowserExtendedNavigatingEventArgs);
            cancel = webBrowserExtendedNavigatingEventArgs.Cancel;
        }

        protected void OnBeforeNavigate(string url, string frame, out bool cancel)
        {
            var beforeNavigate = BeforeNavigate;
            var webBrowserExtendedNavigatingEventArgs = new WebBrowserExtendedNavigatingEventArgs(url, frame);
            beforeNavigate?.Invoke(this, webBrowserExtendedNavigatingEventArgs);
            cancel = webBrowserExtendedNavigatingEventArgs.Cancel;
        }

        [Guid("34A715A0-6587-11D0-924A-0020AFC7AC4D"), InterfaceType(ComInterfaceType.InterfaceIsIDispatch),
         TypeLibType(TypeLibTypeFlags.FHidden)]
        [ComImport]
        public interface DWebBrowserEvents2
        {
            [DispId(250)]
            void BeforeNavigate2([MarshalAs(UnmanagedType.IDispatch)] [In] object pDisp, [In] ref object url,
                [In] ref object flags, [In] ref object targetFrameName, [In] ref object postData,
                [In] ref object headers, [In] [Out] ref bool cancel);

            [DispId(273)]
            void NewWindow3([MarshalAs(UnmanagedType.IDispatch)] [In] object pDisp, [In] [Out] ref bool cancel,
                [In] ref object flags, [In] ref object urlContext, [In] ref object url);
        }

        private class WebBrowserExtendedEvents : StandardOleMarshalObject, DWebBrowserEvents2
        {
            private readonly ExtendedWebBrowser _browser;

            public WebBrowserExtendedEvents(ExtendedWebBrowser browser)
            {
                _browser = browser;
            }

            public void BeforeNavigate2(object pDisp, ref object url, ref object flags, ref object targetFrameName,
                ref object postData, ref object headers, ref bool cancel)
            {
                _browser.OnBeforeNavigate((string) url, (string) targetFrameName, out cancel);
            }

            public void NewWindow3(object pDisp, ref bool cancel, ref object flags, ref object urlContext,
                ref object url)
            {
                _browser.OnBeforeNewWindow((string) url, out cancel);
            }
        }
    }
}