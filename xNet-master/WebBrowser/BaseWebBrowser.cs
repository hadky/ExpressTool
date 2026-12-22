using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using xNet.Extensions;
using xNet.Helper;

namespace xNet.WebBrowser
{
    /// <summary>
    /// 基础WebBrowser扩展类，封装了脚本注入、Cookie管理、表单数据获取等常用功能。
    /// </summary>
    public class BaseWebBrowser : ExtendedWebBrowser
    {
        public BaseWebBrowser()
        {
            ScriptErrorsSuppressed = true; // 屏蔽脚本错误弹窗
            BeforeNewWindow += On_BeforeNewWindow; // 拦截新窗口事件
            ProgressChanged += delegate (object sender, WebBrowserProgressChangedEventArgs e)
            {
                // 页面加载完成时检测DOM是否就绪
                if (e.CurrentProgress == e.MaximumProgress) DomReadyChecker();
            };
        }

        // 导入WinInet API，用于重置Session和Cookie操作
        [DllImport("wininet.dll", SetLastError = true)]
        private static extern bool InternetSetOption(IntPtr hInternet, int dwOption, IntPtr lpBuffer, int lpdwBufferLength);

        /// <summary>
        /// 重置Cookie（清理IE Cookie文件夹和Session）
        /// </summary>
        public void ResetCookie()
        {
            ResetSession();
            if (Document != null && Document.Cookie != null)
            {
                // 这里的Remove没有实际作用，仅为示例
                var remove = Document.Cookie.Remove(0, Document.Cookie.Count() - 1);
            }

            // 删除Cookies文件夹下所有Cookie文件
            var theCookies = Directory.GetFiles(Environment.GetFolderPath(Environment.SpecialFolder.Cookies));
            foreach (var currentFile in theCookies) FileUtil.TryDelete(currentFile);
        }

        /// <summary>
        /// 重置Session（清理IE缓存Session）
        /// </summary>
        public static void ResetSession()
        {
            InternetSetOption(IntPtr.Zero, 42, IntPtr.Zero, 0);
        }

        /// <summary>
        /// 注入JS脚本（自动生成ID）
        /// </summary>
        public void InstallScript(string code)
        {
            installScript(null, null, code, true);
        }

        /// <summary>
        /// 生成唯一脚本ID
        /// </summary>
        private string MakeKey(string key)
        {
            if (string.IsNullOrEmpty(key))
                key = DateTime.Now.ToString("yyyyMMddhhmmss") +
                      new Random(Guid.NewGuid().GetHashCode()).Next(0, 2147483647);
            return $"script_{key}";
        }

        /// <summary>
        /// 注入JS脚本（可指定ID、URL、是否覆盖）
        /// </summary>
        private void installScript(string id, Uri scriptUrl, string code, bool isOverWrite)
        {
            this.Invoke(() =>
            {
                if (Document == null && scriptUrl == null && string.IsNullOrEmpty(code)) return;
                if (string.IsNullOrEmpty(id)) id = MakeKey(null);
                HtmlElement htmlElement = null;
                // 查找是否已存在同ID的script标签
                foreach (HtmlElement htmlElement2 in Document.GetElementsByTagName("script"))
                    if (htmlElement2.Id == id)
                    {
                        if (isOverWrite)
                        {
                            htmlElement = htmlElement2;
                            break;
                        }
                        return;
                    }

                // 不存在则新建script标签
                if (null == htmlElement)
                {
                    htmlElement = Document.CreateElement("script");
                    var elementsByTagName = Document.GetElementsByTagName("head");
                    if (elementsByTagName.Count > 0) Document.GetElementsByTagName("head")[0].AppendChild(htmlElement);
                }

                if (htmlElement != null)
                {
                    htmlElement.SetAttribute("id", id);
                    htmlElement.SetAttribute("type", "text/javascript");
                    htmlElement.SetAttribute("language", "javascript");
                    if (null == scriptUrl)
                        htmlElement.SetAttribute("text", code);
                    else
                        htmlElement.SetAttribute("src", scriptUrl.AbsoluteUri);
                }
            });
        }

        /// <summary>
        /// 注入JS脚本（指定ID）
        /// </summary>
        public void InstallScript(string code, string id)
        {
            installScript(id, null, code, true);
        }

        /// <summary>
        /// 执行JS代码（自动生成ID）
        /// </summary>
        public void RunJs(string code)
        {
            RunJs(code, null);
        }

        /// <summary>
        /// 执行JS代码（指定ID）
        /// </summary>
        public void RunJs(string code, string id)
        {
            Function.IgnoreException(() => InstallScript(code, id));
        }

        /// <summary>
        /// 执行JS函数并获取返回值
        /// </summary>
        public string GetJsReturn(string fun)
        {
            var ret2 = string.Empty;
            Function.IgnoreException(() =>
            {
                Invoke((MethodInvoker)(() =>
                {
                    var funName = "__bx_gettoday_" + DateTime.Now.Ticks;
                    var bx_fun = string.Format("function {1}(){{{0};}}", fun, funName);
                    InstallScript(bx_fun);
                    var ret = InvokeScript(funName, null, null);
                    if (ret != null)
                        ret2 = ret.ToString();
                }));
            }, 3);

            return ret2;
        }

        /// <summary>
        /// 调用JS方法（可指定frame）
        /// </summary>
        public object InvokeScript(string methodName, object[] parameters, string framePath)
        {
            object result;
            if (string.IsNullOrEmpty(methodName))
                result = null;
            else
                result = Function.RetryIfWebError(() =>
                {
                    var document = GetDocument(framePath);
                    return document.InvokeScript(methodName, parameters);
                }, 3);
            return result;
        }

        /// <summary>
        /// 获取指定frame下的HtmlDocument对象
        /// </summary>
        public HtmlDocument GetDocument(string framePath)
        {
            HtmlDocument result;
            if (null == Document)
            {
                result = null;
            }
            else
            {
                var document = Document;
                if (string.IsNullOrEmpty(framePath))
                {
                    result = document;
                }
                else
                {
                    var array = framePath.Split('.');
                    for (var i = 0; i < array.Length; i++)
                    {
                        var text = array[i];
                        if (text != string.Empty)
                        {
                            int index;
                            if (int.TryParse(text, out index))
                                document = document.Window.Frames[index].Document;
                            else
                                document = document.Window.Frames[text].Document;
                        }
                    }
                    result = document;
                }
            }
            return result;
        }

        // public string GetCookies() { ... } // 注释掉的代码，获取当前页面Cookie

        /// <summary>
        /// DOM就绪事件
        /// </summary>
        public event WebBrowserDocumentCompletedEventHandler DomReady;

        /// <summary>
        /// 获取当前页面HTML源码
        /// </summary>
        public string GetCurrentHtml(Encoding encodingType = null)
        {
            using (var documentStream = DocumentStream)
            {
                var array = new byte[documentStream.Length];
                documentStream.Read(array, 0, array.Length);
                documentStream.Seek(0L, SeekOrigin.Begin);
                if (encodingType == null) encodingType = Encoding.Default;
                return encodingType.GetString(array);
            }
        }

        /// <summary>
        /// 检查DOM是否就绪并触发DomReady事件
        /// </summary>
        private void DomReadyChecker()
        {
            if (DomReady == null) return;
            if (Url.ToString() == "about:blank") return;
            if (ReadyState == WebBrowserReadyState.Interactive ||
                ReadyState == WebBrowserReadyState.Complete)
            {
                Monitor.Enter(this);
                try
                {
                    var jSReturn = GetJSReturn("return window['dom_ready__']");
                    if (jSReturn != null) return;
                    RunJsCode("window['dom_ready__']=true;" + Utility.ReadResource("jquery.txt", Encoding.UTF8));
                }
                finally
                {
                    Monitor.Exit(this);
                }
                DomReady(this, new WebBrowserDocumentCompletedEventArgs(Url));
            }
        }

        /// <summary>
        /// 拦截新窗口事件，强制在当前窗口打开
        /// </summary>
        private void On_BeforeNewWindow(object sender, WebBrowserExtendedNavigatingEventArgs e)
        {
            e.Cancel = true;
            ((ExtendedWebBrowser)sender).Navigate(e.Url);
        }

        /// <summary>
        /// 获取表单数据（排除指定字段）
        /// </summary>
        public virtual List<KeyValuePair<string, string>> GetPostData(string formName, string[] excArr = null)
        {
            getDomValue getDomValue = delegate (HtmlElement selObj)
            {
                string result2;
                foreach (HtmlElement htmlElement3 in selObj.GetElementsByTagName("option"))
                    if (htmlElement3.GetAttribute("selected").ToLower() == "true")
                    {
                        result2 = htmlElement3.GetAttribute("value");
                        return result2;
                    }
                result2 = "";
                return result2;
            };
            var list = excArr != null ? new List<string>(excArr) : new List<string>();
            List<KeyValuePair<string, string>> result;
            try
            {
                var list2 = new List<KeyValuePair<string, string>>();
                var htmlElement = Document.Forms[formName];
                if (htmlElement == null)
                {
                    result = null;
                }
                else
                {
                    // 处理input标签
                    foreach (HtmlElement htmlElement2 in htmlElement.GetElementsByTagName("input"))
                    {
                        var name = htmlElement2.Name;
                        var text = htmlElement2.GetAttribute("type");
                        text = text.ToLower();
                        if (!list.Contains(name))
                        {
                            var text2 = text;
                            if (text2 != "hidden" && text2 != "text")
                            {
                                if (text2 == "radio" || text2 == "checkbox")
                                    if (htmlElement2.Name.ToLower() != "verifycode" &&
                                        !string.IsNullOrEmpty(htmlElement2.Name))
                                        list2.Add(new KeyValuePair<string, string>(name,
                                            htmlElement2.GetAttribute("value")));
                            }
                            else
                            {
                                list2.Add(new KeyValuePair<string, string>(name, htmlElement2.GetAttribute("value")));
                            }
                        }
                    }
                    // 处理textarea标签
                    list2.AddRange(from HtmlElement htmlElement2 in htmlElement.GetElementsByTagName("textarea")
                                   select new KeyValuePair<string, string>(htmlElement2.Name, htmlElement2.GetAttribute("value")));
                    // 处理select标签
                    list2.AddRange(from HtmlElement htmlElement2 in htmlElement.GetElementsByTagName("select")
                                   select new KeyValuePair<string, string>(htmlElement2.Name, getDomValue(htmlElement2)));
                    result = list2;
                }
            }
            catch
            {
                result = null;
            }
            return result;
        }

        /// <summary>
        /// 执行JS代码并获取返回值（线程安全）
        /// </summary>
        public string GetJSReturn(string funInnerCode)
        {
            string result;
            if (InvokeRequired)
            {
                StringDelegate method = GetJSReturn;
                var obj = Invoke(method, funInnerCode);
                if (obj == null)
                    result = null;
                else
                    result = obj.ToString();
            }
            else
            {
                if (Document == null)
                {
                    result = null;
                }
                else
                {
                    var text = "_run_js_code" + Guid.NewGuid().GetHashCode().ToString().Replace("-", "");
                    var text2 = string.Concat("function ", text, "(){", funInnerCode, "}");
                    Document.InvokeScript("eval", new object[] { text2 });
                    var obj2 = Document.InvokeScript(text, null);
                    if (obj2 == null)
                        result = null;
                    else
                        result = obj2.ToString();
                }
            }
            return result;
        }

        /// <summary>
        /// 执行JS代码（线程安全）
        /// </summary>
        public void RunJsCode(string jsCode)
        {
            if (InvokeRequired)
                Invoke(new StringArgDelegate(RunJsCode), jsCode);
            else
                Document.InvokeScript("eval", new object[] { jsCode });
        }

        /// <summary>
        /// 通过JS获取指定Cookie值
        /// </summary>
        public string GetCookieByJS(string name)
        {
            var str =
                "var __getCookie__=function(Name){var search=Name+'=';if(document.cookie.length>0){var offset=document.cookie.indexOf(search);if(offset!=-1){offset+=search.length;var end=document.cookie.indexOf(';',offset);if(end==-1)end=document.cookie.length;return unescape(document.cookie.substring(offset,end))}else return'';}else return'';}";
            return GetJSReturn(str + ";return __getCookie__('" + name + "');");
        }

        // 设置Cookie的WinInet API
        [DllImport("wininet.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern bool InternetSetCookie(string url, string cookieName, string cookieData);

        /// <summary>
        /// 设置单个Cookie
        /// </summary>
        public void SetCookie(string url, string name, string value)
        {
            InternetSetCookie(url, name, value);
        }

        /// <summary>
        /// 批量设置Cookie（以;分隔的Cookie字符串）
        /// </summary>
        public void SetCookie(string url, string Cookiestr)
        {
            var lst = Cookiestr.Split(';');
            foreach (var s in lst)
            {
                var n = s.Split('=');
                InternetSetCookie(url, n[0], n[1]);
            }
        }

        // 获取Cookie的WinInet API
        [DllImport("wininet.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern bool InternetGetCookieEx(string pchURL, string pchCookieName, StringBuilder pchCookieData,
            ref uint pcchCookieData, int dwFlags, IntPtr lpReserved);

        /// <summary>
        /// 通过API获取所有Cookie
        /// </summary>
        public string GetAllCookieByApi(string url = "")
        {
            if (url.IsNullOrEmpty()) url = Document.Url.ToString();

            uint datasize = 256;
            var cookieData = new StringBuilder((int)datasize);

            if (!InternetGetCookieEx(url, null, cookieData, ref datasize, 0x2000, IntPtr.Zero))
            {
                if (datasize < 0)
                    return null;

                cookieData = new StringBuilder((int)datasize);

                if (!InternetGetCookieEx(url, null, cookieData, ref datasize, 0x00002000, IntPtr.Zero))
                    return null;
            }

            return cookieData.ToString();
        }

        /// <summary>
        /// 通过文件方式获取所有Cookie（兼容性较差）
        /// </summary>
        public string GetAllCookieByFile(string url = null)
        {
            string result;
            try
            {
                var text = "";
                if (url == null)
                {
                    if (Url == null) return null;
                    text = Url.Host;
                }
                else
                {
                    var uri = new Uri(url);
                    text = uri.Host;
                }

                var folderPath = Environment.GetFolderPath(Environment.SpecialFolder.Cookies);
                if (string.IsNullOrEmpty(folderPath))
                {
                    var registryEx = new RegistryEx("CURRENT_USER");
                    registryEx.GetRegistryValue("Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Shell Folders",
                        "Container", "");
                }

                byte[] array;
                using (
                    var fileStream = new FileStream(folderPath + "\\index.dat", FileMode.Open, FileAccess.Read,
                        FileShare.ReadWrite))
                {
                    array = new byte[(int)fileStream.Length];
                    fileStream.Read(array, 0, array.Length);
                }

                var text2 = Encoding.Default.GetString(array);
                var num = 0;
                num = text2.IndexOf("@" + text, num, StringComparison.Ordinal);
                if (num == -1)
                    num = text2.IndexOf("@" + text.Substring(text.IndexOf('.') + 1), StringComparison.Ordinal);
                if (num == -1)
                {
                    result = null;
                }
                else
                {
                    var num2 = text2.IndexOf(".txt", num + 1, StringComparison.Ordinal);
                    num = text2.LastIndexOf('@', num2);
                    var arg = text2.Substring(num + 1, num2 - num + 3).TrimStart('?');
                    num = text2.LastIndexOf(":", num, StringComparison.Ordinal);
                    num2 = text2.IndexOf('@', ++num);
                    text2 = $"{text2.Substring(num, num2 - num)}@{arg}";
                    var dictionary = new Dictionary<string, string>();
                    var stringBuilder = new StringBuilder();
                    using (
                        var fileStream = new FileStream(folderPath + "\\" + text2, FileMode.Open, FileAccess.Read,
                            FileShare.ReadWrite))
                    {
                        var array2 = new byte[(int)fileStream.Length];
                        fileStream.Read(array2, 0, array2.Length);
                        text2 = Encoding.Default.GetString(array2);
                    }

                    num = -2;
                    do
                    {
                        num += 2;
                        num2 = text2.IndexOf('\n', num);
                        if (num2 == -1) break;
                        var key = text2.Substring(num, num2 - num);
                        num = num2 + 1;
                        num2 = text2.IndexOf('\n', num);
                        if (!dictionary.ContainsKey(key)) dictionary.Add(key, text2.Substring(num, num2 - num));
                    } while ((num = text2.IndexOf("*\n", num)) > -1);

                    if (Document.Cookie != null && Document.Cookie.Length > 0)
                    {
                        var array3 = Document.Cookie.Split(';');
                        for (var i = 0; i < array3.Length; i++)
                        {
                            var text3 = array3[i];
                            num = text3.IndexOf('=');
                            if (num != -1)
                            {
                                text2 = text3.Substring(0, num).TrimStart();
                                if (dictionary.ContainsKey(text2))
                                    dictionary[text2] = text3.Substring(num + 1);
                                else
                                    dictionary.Add(text2, text3.Substring(num + 1));
                            }
                        }
                    }

                    foreach (var text3 in dictionary.Keys)
                    {
                        if (stringBuilder.Length > 0) stringBuilder.Append("; ");
                        stringBuilder.Append(text3);
                        stringBuilder.Append('=');
                        stringBuilder.Append(dictionary[text3]);
                    }

                    result = stringBuilder.ToString();
                }
            }
            catch (Exception)
            {
                result = null;
            }

            return result;
        }

        /// <summary>
        /// 获取当前页面所有Cookie（优先用Document.Cookie，其次API，最后文件）
        /// </summary>
        public string GetCookies(string url = null)
        {
            var text = (DocumentCookie() ?? GetAllCookieByApi(url)) ?? GetAllCookieByFile(url);
            return text;
        }

        /// <summary>
        /// 获取当前页面Cookie（线程安全）
        /// </summary>
        private string DocumentCookie()
        {
            var ret2 = string.Empty;
            Invoke((MethodInvoker)(() => { ret2 = Document.Cookie; }));
            return ret2;
        }

        // 委托定义
        private delegate void StringArgDelegate(string str);
        private delegate string StringDelegate(string str);
        private delegate void fun();
        private delegate string getDomValue(HtmlElement selObj);
    }
}
