using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using xNet.Extensions;
using xNet.Helper;

namespace xNet.xNet
{
    public class WebForm
    {
        public string Action = "";
        public Encoding Encoding = Encoding.UTF8;
        public List<string> Urls = new List<string>();

        public WebForm()
        {
            Inputs = new Dictionary<string, string>();
            Html = "";
            FormHtml = "";
            Method = "";
            Id = "";
        }

        /// <summary>
        ///     表单Form HTML
        /// </summary>
        public string FormHtml { get; private set; }

        /// <summary>
        ///     Html源码
        /// </summary>
        public string Html { get; private set; }

        /// <summary>
        ///     表单Form ID
        /// </summary>
        public string Id { get; private set; }

        /// <summary>
        ///     表单输入项
        /// </summary>
        public Dictionary<string, string> Inputs { get; }

        /// <summary>
        ///     表单项
        /// </summary>
        /// <param name="key"></param>
        /// <returns></returns>
        public string this[string key]
        {
            get
            {
                lock (Inputs)
                {
                    if (Inputs.ContainsKey(key))
                    {
                        return Inputs[key];
                    }
                    return string.Empty;
                }
            }
            set
            {
                lock (Inputs)
                {
                    if (Inputs.ContainsKey(key))
                    {
                        Inputs[key] = value;
                    }
                    else
                    {
                        Inputs.Add(key, value);
                    }
                }
            }
        }

        /// <summary>
        ///     表单提交方式 Get oR Post
        /// </summary>
        public string Method { get; set; }

        public static WebForm Parse(string html, Uri uri)
        {
            var webForm = Parse(html);
            if (webForm != null)
            {
                if (!string.IsNullOrWhiteSpace(webForm.Action))
                {
                    webForm.Action = Utility.GetFullUrl(webForm.Action, uri);
                }
                else
                {
                    webForm.Action = uri.AbsoluteUri;
                }
            }
            return webForm;
        }

        public static WebForm Parse(string html)
        {
            WebForm webForm;
            var str = Parser.Parse(html, "<form.*?</form>", 0, true);

            if (!string.IsNullOrWhiteSpace(str))
            {
                var lower = new WebForm
                {
                    Html = html,
                    FormHtml = str
                };
                var enstr = Parser.Parse(html, "<meta[^<]*charset=([^<]*)[\"']");
                if (!enstr.IsNullOrWhiteSpace())
                {
                    lower.Encoding = Encoding.GetEncoding(enstr.XReplace("\"", "").XReplace("'", ""));
                }
                //表单提交方式Get or Post
                var str1 = Parser.Parse(str, "method=[\"'](.*?)[\"']", 1, true);
                lower.Method = str1.ToLower();
                //表单名
                var lower1 = Parser.Parse(str, "id=[\"'](.*?)['\"]", 1, true).ToLower();
                lower.Id = lower1.Trim();

                //表单提交地址
                var str2 = Parser.Parse(str, "action\\s*=\\s*[\"'](.*?)[\"']", 1, true);
                lower.Action = global::xNet.Html.HtmlDecode(str2);

                //表单里输入的各项值
                foreach (var str3 in Parser.ParseList(str, "<\\S?input.*?>", 0, true))
                {
                    if (!str3.Contains("type=\"button\""))
                    {
                        var str4 = Parser.Parse(str3, "name\\s?=\\s?[\"'](.*?)[\"']", 1, true);
                        var str5 = Parser.Parse(str3, "value\\s?=\\s?[\"'](.*?)[\"']", 1, true);
                        var str6 = Parser.Parse(str3, "id\\s?=\\s?[\"'](.*?)[\"']", 1, true);
                        if (string.IsNullOrWhiteSpace(str4))
                        {
                            str4 = str6;
                        }
                        if (!string.IsNullOrWhiteSpace(str4))
                        {
                            lower.Inputs[str4.Trim()] = global::xNet.Html.HtmlDecode(str5);
                        }
                    }
                }
                lower.Urls = new List<string>();
                foreach (var str7 in Parser.ParseList(str, "<.*?img.*?src2?=\"(.*?)\".*?>", 1, true))
                {
                    var str8 = str7.DecodeStr().Replace("\r", "").Replace("\n", "").Trim();
                    if (!string.IsNullOrWhiteSpace(str8))
                    {
                        lower.Urls.Add(str8);
                    }
                }
                webForm = lower;
            }
            else
            {
                webForm = null;
            }
            return webForm;
        }


        public static Dictionary<string, WebForm> ParseForms(string html, Uri uri)
        {
            var strs = new Dictionary<string, WebForm>();
            foreach (var str in Parser.ParseList(html, "(<form.*?form>)", 1, true))
            {
                var webForm = Parse(str, uri);
                strs[webForm.Id] = webForm;
            }
            return strs;
        }

        public override string ToString()
        {
            var keys = Inputs.Keys;
            var strs = keys.Select(key => $"{key.UrlEncode(Encoding)}={Inputs[key].UrlEncode(Encoding)}").ToList();
            return string.Join("&", strs);
        }

        public RequestParams ToRequestParams()
        {
            var keys = Inputs.Keys;

            var Params = new RequestParams();
            foreach (var key in keys)
            {
                Params[key] = Inputs[key];
            } 
            return Params;
        }
    }
}