using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace xNet.WebBrowser
{
    /// <summary>
    /// 扩展的WebBrowser类，提供了对导航事件的扩展支持。
    /// </summary>
    public class ExtendedWebBrowser : System.Windows.Forms.WebBrowser
    {
        private AxHost.ConnectionPointCookie _cookie; // 用于连接COM事件的cookie
        private WebBrowserExtendedEvents _events; // 自定义事件处理类

        // 在导航之前触发的事件
        public event EventHandler<WebBrowserExtendedNavigatingEventArgs> BeforeNavigate;
        // 在新窗口打开之前触发的事件
        public event EventHandler<WebBrowserExtendedNavigatingEventArgs> BeforeNewWindow;

        /// <summary>
        /// 创建事件处理的连接点。
        /// </summary>
        protected override void CreateSink()
        {
            base.CreateSink();
            _events = new WebBrowserExtendedEvents(this); // 实例化事件处理类
            _cookie = new AxHost.ConnectionPointCookie(ActiveXInstance, _events, typeof(DWebBrowserEvents2)); // 连接COM事件
        }

        /// <summary>
        /// 断开事件处理的连接点。
        /// </summary>
        protected override void DetachSink()
        {
            if (_cookie != null)
            {
                _cookie.Disconnect(); // 断开连接
                _cookie = null;
            }
            base.DetachSink();
        }

        /// <summary>
        /// 触发BeforeNewWindow事件。
        /// </summary>
        protected void OnBeforeNewWindow(string url, out bool cancel)
        {
            var beforeNewWindow = BeforeNewWindow;
            var webBrowserExtendedNavigatingEventArgs = new WebBrowserExtendedNavigatingEventArgs(url, null);
            beforeNewWindow?.Invoke(this, webBrowserExtendedNavigatingEventArgs); // 调用事件
            cancel = webBrowserExtendedNavigatingEventArgs.Cancel; // 获取是否取消标志
        }

        /// <summary>
        /// 触发BeforeNavigate事件。
        /// </summary>
        protected void OnBeforeNavigate(string url, string frame, out bool cancel)
        {
            var beforeNavigate = BeforeNavigate;
            var webBrowserExtendedNavigatingEventArgs = new WebBrowserExtendedNavigatingEventArgs(url, frame);
            beforeNavigate?.Invoke(this, webBrowserExtendedNavigatingEventArgs); // 调用事件
            cancel = webBrowserExtendedNavigatingEventArgs.Cancel; // 获取是否取消标志
        }

        // COM接口定义，用于处理WebBrowser的事件
        [Guid("34A715A0-6587-11D0-924A-0020AFC7AC4D"), InterfaceType(ComInterfaceType.InterfaceIsIDispatch),
         TypeLibType(TypeLibTypeFlags.FHidden)]
        [ComImport]
        public interface DWebBrowserEvents2
        {
            // 导航之前的事件
            [DispId(250)]
            void BeforeNavigate2([MarshalAs(UnmanagedType.IDispatch)][In] object pDisp, [In] ref object url,
                [In] ref object flags, [In] ref object targetFrameName, [In] ref object postData,
                [In] ref object headers, [In][Out] ref bool cancel);

            // 新窗口打开之前的事件
            [DispId(273)]
            void NewWindow3([MarshalAs(UnmanagedType.IDispatch)][In] object pDisp, [In][Out] ref bool cancel,
                [In] ref object flags, [In] ref object urlContext, [In] ref object url);
        }

        /// <summary>
        /// 自定义事件处理类，实现DWebBrowserEvents2接口。
        /// </summary>
        private class WebBrowserExtendedEvents : StandardOleMarshalObject, DWebBrowserEvents2
        {
            private readonly ExtendedWebBrowser _browser; // 关联的ExtendedWebBrowser实例

            public WebBrowserExtendedEvents(ExtendedWebBrowser browser)
            {
                _browser = browser; // 保存对ExtendedWebBrowser实例的引用
            }

            // 处理BeforeNavigate2事件
            public void BeforeNavigate2(object pDisp, ref object url, ref object flags, ref object targetFrameName,
                ref object postData, ref object headers, ref bool cancel)
            {
                _browser.OnBeforeNavigate((string)url, (string)targetFrameName, out cancel); // 调用浏览器的导航处理方法
            }

            // 处理NewWindow3事件
            public void NewWindow3(object pDisp, ref bool cancel, ref object flags, ref object urlContext,
                ref object url)
            {
                _browser.OnBeforeNewWindow((string)url, out cancel); // 调用浏览器的新窗口处理方法
            }
        }
    }
}
