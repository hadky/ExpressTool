using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Security;
using System.Security;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using Microsoft.Win32;
using xNet.Extensions;

namespace xNet
{
    /// <summary>
    ///     HttpHelper
    /// </summary>
    public static class Http
    {
        public const string NewLine = "\r\n";

        public static readonly RemoteCertificateValidationCallback AcceptAllCertificationsCallback;

        internal static readonly Dictionary<HttpHeader, string> Headers;

        [ThreadStatic] private static Random _rand;

        static Http()
        {
            Headers = new Dictionary<HttpHeader, string>
            {
                {
                    HttpHeader.Accept,
                    "Accept"
                },
                {
                    HttpHeader.AcceptCharset,
                    "Accept-Charset"
                },
                {
                    HttpHeader.AcceptLanguage,
                    "Accept-Language"
                },
                {
                    HttpHeader.AcceptDatetime,
                    "Accept-Datetime"
                },
                {
                    HttpHeader.CacheControl,
                    "Cache-Control"
                },
                {
                    HttpHeader.ContentType,
                    "Content-Type"
                },
                {
                    HttpHeader.Date,
                    "Date"
                },
                {
                    HttpHeader.Expect,
                    "Expect"
                },
                {
                    HttpHeader.From,
                    "From"
                },
                {
                    HttpHeader.IfMatch,
                    "If-Match"
                },
                {
                    HttpHeader.IfModifiedSince,
                    "If-Modified-Since"
                },
                {
                    HttpHeader.IfNoneMatch,
                    "If-None-Match"
                },
                {
                    HttpHeader.IfRange,
                    "If-Range"
                },
                {
                    HttpHeader.IfUnmodifiedSince,
                    "If-Unmodified-Since"
                },
                {
                    HttpHeader.MaxForwards,
                    "Max-Forwards"
                },
                {
                    HttpHeader.Pragma,
                    "Pragma"
                },
                {
                    HttpHeader.Range,
                    "Range"
                },
                {
                    HttpHeader.Referer,
                    "Referer"
                },
                {
                    HttpHeader.Upgrade,
                    "Upgrade"
                },
                {
                    HttpHeader.UserAgent,
                    "User-Agent"
                },
                {
                    HttpHeader.Via,
                    "Via"
                },
                {
                    HttpHeader.Warning,
                    "Warning"
                },
                {
                    HttpHeader.DNT,
                    "DNT"
                },
                {
                    HttpHeader.AccessControlAllowOrigin,
                    "Access-Control-Allow-Origin"
                },
                {
                    HttpHeader.AcceptRanges,
                    "Accept-Ranges"
                },
                {
                    HttpHeader.Age,
                    "Age"
                },
                {
                    HttpHeader.Allow,
                    "Allow"
                },
                {
                    HttpHeader.ContentEncoding,
                    "Content-Encoding"
                },
                {
                    HttpHeader.ContentLanguage,
                    "Content-Language"
                },
                {
                    HttpHeader.ContentLength,
                    "Content-Length"
                },
                {
                    HttpHeader.ContentLocation,
                    "Content-Location"
                },
                {
                    HttpHeader.ContentMD5,
                    "Content-MD5"
                },
                {
                    HttpHeader.ContentDisposition,
                    "Content-Disposition"
                },
                {
                    HttpHeader.ContentRange,
                    "Content-Range"
                },
                {
                    HttpHeader.ETag,
                    "ETag"
                },
                {
                    HttpHeader.Expires,
                    "Expires"
                },
                {
                    HttpHeader.LastModified,
                    "Last-Modified"
                },
                {
                    HttpHeader.Link,
                    "Link"
                },
                {
                    HttpHeader.Location,
                    "Location"
                },
                {
                    HttpHeader.P3P,
                    "P3P"
                },
                {
                    HttpHeader.Refresh,
                    "Refresh"
                },
                {
                    HttpHeader.RetryAfter,
                    "Retry-After"
                },
                {
                    HttpHeader.Server,
                    "Server"
                },
                {
                    HttpHeader.TransferEncoding,
                    "Transfer-Encoding"
                }
            };
            AcceptAllCertificationsCallback = AcceptAllCertifications;
        }

        private static Random Rand
        {
            get
            {
                var flag = _rand == null;
                if (flag)
                {
                    _rand = new Random();
                }
                return _rand;
            }
        }

        public static string UrlEncode(string str, Encoding encoding = null)
        {
            var flag = string.IsNullOrEmpty(str);
            string result;
            if (flag)
            {
                result = string.Empty;
            }
            else
            {
                encoding = encoding ?? Encoding.UTF8;
                var bytes = encoding.GetBytes(str);
                var num = 0;
                var num2 = 0;
                for (var i = 0; i < bytes.Length; i++)
                {
                    var c = (char) bytes[i];
                    var flag2 = c == ' ';
                    if (flag2)
                    {
                        num++;
                    }
                    else
                    {
                        var flag3 = !IsUrlSafeChar(c);
                        if (flag3)
                        {
                            num2++;
                        }
                    }
                }
                var flag4 = num == 0 && num2 == 0;
                if (flag4)
                {
                    result = str;
                }
                else
                {
                    var num3 = 0;
                    var array = new byte[bytes.Length + num2*2];
                    for (var j = 0; j < bytes.Length; j++)
                    {
                        var c2 = (char) bytes[j];
                        var flag5 = IsUrlSafeChar(c2);
                        if (flag5)
                        {
                            array[num3++] = bytes[j];
                        }
                        else
                        {
                            var flag6 = c2 == ' ';
                            if (flag6)
                            {
                                array[num3++] = 43;
                            }
                            else
                            {
                                array[num3++] = 37;
                                array[num3++] = (byte) IntToHex(bytes[j] >> 4 & 15);
                                array[num3++] = (byte) IntToHex(bytes[j] & 15);
                            }
                        }
                    }
                    result = Encoding.ASCII.GetString(array);
                }
            }
            return result;
        }

        public static string ToQueryString(IEnumerable<KeyValuePair<string, string>> parameters, bool dontEscape)
        {
            var flag = parameters == null;
            if (flag)
            {
                throw new ArgumentNullException("parameters");
            }
            var stringBuilder = new StringBuilder();
            foreach (var current in parameters)
            {
                var flag2 = string.IsNullOrEmpty(current.Key);
                if (!flag2)
                {
                    stringBuilder.Append(current.Key);
                    stringBuilder.Append('=');
                    if (dontEscape)
                    {
                        stringBuilder.Append(current.Value);
                    }
                    else
                    {
                        stringBuilder.Append(Uri.EscapeDataString(current.Value ?? string.Empty));
                    }
                    stringBuilder.Append('&');
                }
            }
            var flag3 = stringBuilder.Length != 0;
            if (flag3)
            {
                stringBuilder.Remove(stringBuilder.Length - 1, 1);
            }
            return stringBuilder.ToString();
        }

        public static string ToPostQueryString(IEnumerable<KeyValuePair<string, string>> parameters, bool dontEscape,
            Encoding encoding = null)
        {
            var flag = parameters == null;
            if (flag)
            {
                throw new ArgumentNullException("parameters");
            }
            var stringBuilder = new StringBuilder();
            foreach (var current in parameters)
            {
                var flag2 = string.IsNullOrEmpty(current.Key);
                if (flag2) continue;
                stringBuilder.Append(current.Key);
                stringBuilder.Append('=');
                if (dontEscape)
                {
                    stringBuilder.Append(current.Value);
                }
                else
                {
                    stringBuilder.Append(UrlEncode(current.Value ?? string.Empty, encoding));
                }
                stringBuilder.Append('&');
            }
            var flag3 = stringBuilder.Length != 0;
            if (flag3)
            {
                stringBuilder.Remove(stringBuilder.Length - 1, 1);
            }
            return stringBuilder.ToString();
        }

        /// <summary>
        /// 创建一个网络请求客户端
        /// </summary>
        /// <param name="useragent">浏览器标志</param>
        /// <param name="connectTimeout">连接超时时间</param>
        /// <param name="readWriteTimeout">读取超时时间</param>
        /// <returns></returns>
        public static HttpRequest CareteRequest(string useragent="",int connectTimeout=5,int readWriteTimeout=15)
        {
            var req = new HttpRequest
            {
                UserAgent = useragent.IsNullOrEmpty()? ChromeUserAgent(): useragent,
                KeepAlive = true,
                AllowAutoRedirect = true,
                ConnectTimeout = connectTimeout  * 1000,
                ReadWriteTimeout = readWriteTimeout  * 1000,
                //KeepAliveTimeout = 10;

                MaximumAutomaticRedirections = 20,
                MaximumKeepAliveRequests = 100,
                CharacterSet = Encoding.UTF8,
                Reconnect = true,
                ReconnectDelay = 1000,
                ReconnectLimit = 10,
            };
            return req;
        }

        /// <summary>
        /// 生成mine头
        /// </summary>
        /// <param name="extension"></param>
        /// <returns></returns>
        public static string DetermineMediaType(string extension)
        {
            var result = "application/octet-stream";
            try
            {
                using (var registryKey = Registry.ClassesRoot.OpenSubKey(extension))
                {
                    var flag = registryKey != null;
                    if (flag)
                    {
                        var value = registryKey.GetValue("Content Type");
                        var flag2 = value != null;
                        if (flag2)
                        {
                            result = value.ToString();
                        }
                    }
                }
            }
            catch (IOException)
            {
            }
            catch (ObjectDisposedException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
            catch (SecurityException)
            {
            }
            return result;
        }

        public static string IEUserAgent()
        {
            var text = RandomWindowsVersion();
            string text2 = null;
            string text3 = null;
            string text4 = null;
            var flag = text.Contains("NT 5.1");
            string text5;
            if (flag)
            {
                text2 = "9.0";
                text3 = "5.0";
                text4 = "5.0";
                text5 = ".NET CLR 2.0.50727; .NET CLR 3.5.30729";
            }
            else
            {
                var flag2 = text.Contains("NT 6.0");
                if (flag2)
                {
                    text2 = "9.0";
                    text3 = "5.0";
                    text4 = "5.0";
                    text5 = ".NET CLR 2.0.50727; Media Center PC 5.0; .NET CLR 3.5.30729";
                }
                else
                {
                    switch (Rand.Next(3))
                    {
                        case 0:
                            text2 = "10.0";
                            text4 = "6.0";
                            text3 = "5.0";
                            break;
                        case 1:
                            text2 = "10.6";
                            text4 = "6.0";
                            text3 = "5.0";
                            break;
                        case 2:
                            text2 = "11.0";
                            text4 = "7.0";
                            text3 = "5.0";
                            break;
                    }
                    text5 =
                        ".NET CLR 2.0.50727; .NET CLR 3.5.30729; .NET CLR 3.0.30729; Media Center PC 6.0; .NET4.0C; .NET4.0E";
                }
            }
            return $"Mozilla/{text3} (compatible; MSIE {text2}; {text}; Trident/{text4}; {text5})";
        }

        public static string OperaUserAgent()
        {
            string arg = null;
            string arg2 = null;
            switch (Rand.Next(4))
            {
                case 0:
                    arg = "12.16";
                    arg2 = "2.12.388";
                    break;
                case 1:
                    arg = "12.14";
                    arg2 = "2.12.388";
                    break;
                case 2:
                    arg = "12.02";
                    arg2 = "2.10.289";
                    break;
                case 3:
                    arg = "12.00";
                    arg2 = "2.10.181";
                    break;
            }
            return $"Opera/9.80 ({RandomWindowsVersion()}); U) Presto/{arg2} Version/{arg}";
        }

        public static string ChromeUserAgent()
        {
            string arg = null;
            string arg2 = null;
            switch (Rand.Next(5))
            {
                case 0:
                    arg = "41.0.2228.0";
                    arg2 = "537.36";
                    break;
                case 1:
                    arg = "41.0.2227.1";
                    arg2 = "537.36";
                    break;
                case 2:
                    arg = "41.0.2224.3";
                    arg2 = "537.36";
                    break;
                case 3:
                    arg = "41.0.2225.0";
                    arg2 = "537.36";
                    break;
                case 4:
                    arg = "41.0.2226.0";
                    arg2 = "537.36";
                    break;
            }
            return
                $"Mozilla/5.0 ({RandomWindowsVersion()}) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/{arg} Safari/{arg2}";
        }

        public static string FirefoxUserAgent()
        {
            string arg = null;
            string arg2 = null;
            switch (Rand.Next(5))
            {
                case 0:
                    arg2 = "36.0";
                    arg = "20100101";
                    break;
                case 1:
                    arg2 = "33.0";
                    arg = "20100101";
                    break;
                case 2:
                    arg2 = "31.0";
                    arg = "20100101";
                    break;
                case 3:
                    arg2 = "29.0";
                    arg = "20120101";
                    break;
                case 4:
                    arg2 = "28.0";
                    arg = "20100101";
                    break;
            }
            return string.Format("Mozilla/5.0 ({0}; rv:{1}) Gecko/{2} Firefox/{1}", RandomWindowsVersion(), arg2, arg);
        }

        public static string OperaMiniUserAgent()
        {
            string text = null;
            string text2 = null;
            string text3 = null;
            string text4 = null;
            switch (Rand.Next(3))
            {
                case 0:
                    text = "iOS";
                    text2 = "7.0.73345";
                    text3 = "11.62";
                    text4 = "2.10.229";
                    break;
                case 1:
                    text = "J2ME/MIDP";
                    text2 = "7.1.23511";
                    text3 = "12.00";
                    text4 = "2.10.181";
                    break;
                case 2:
                    text = "Android";
                    text2 = "7.5.54678";
                    text3 = "12.02";
                    text4 = "2.10.289";
                    break;
            }
            return $"Opera/9.80 ({text}; Opera Mini/{text2}/28.2555; U; ru) Presto/{text4} Version/{text3}";
        }

        private static bool AcceptAllCertifications(object sender, X509Certificate certification, X509Chain chain,
            SslPolicyErrors sslPolicyErrors)
        {
            return true;
        }

        private static bool IsUrlSafeChar(char c)
        {
            var flag = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9');
            bool result;
            if (flag)
            {
                result = true;
            }
            else
            {
                if (c != '!')
                {
                    switch (c)
                    {
                        case '(':
                        case ')':
                        case '*':
                        case '-':
                        case '.':
                            goto IL_68;
                        case '+':
                        case ',':
                            break;
                        default:
                            if (c == '_')
                            {
                                goto IL_68;
                            }
                            break;
                    }
                    return false;
                }
                IL_68:
                result = true;
            }
            return true;
        }

        private static char IntToHex(int i)
        {
            var flag = i <= 9;
            char result;
            if (flag)
            {
                result = (char) (i + 48);
            }
            else
            {
                result = (char) (i - 10 + 97);
            }
            return result;
        }

        private static string RandomWindowsVersion()
        {
            var text = "Windows NT ";
            switch (Rand.Next(4))
            {
                case 0:
                    text += "5.1";
                    break;
                case 1:
                    text += "6.0";
                    break;
                case 2:
                    text += "6.1";
                    break;
                case 3:
                    text += "6.2";
                    break;
            }
            var flag = Rand.NextDouble() < 0.2;
            if (flag)
            {
                text += "; WOW64";
            }
            return text;
        }
    }
}