using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Formatters.Binary;
using System.Text;
using System.Text.RegularExpressions;
using xNet.Cache;
using xNet.Extensions;
using xNet.Helper;

namespace xNet
{
    /// <summary>
    ///     Cookies容器
    /// </summary>
    [Serializable]
    public class CookieManager
    {
        #region 声明与构造

        //[NonSerialized]
        private readonly object _lockobject;

        /// <summary>
        ///     Cookie容器
        /// </summary>
        public CookieContainer Container = new CookieContainer();

        /// <summary>
        ///     Cookies选择正则
        /// </summary>
        public string CookieFilter = "";

        public CookieManager()
        {
            _lockobject = new object();
        }

        #endregion

        #region 添加更新Cookie

        /// <summary>
        ///  添加Cookies
        /// </summary>
        /// <param name="value">Cookie串</param>
        /// <param name="defaultDomain">域名</param>
        public void AddCookies(string value, Uri defaultDomain)
        {
            AddCookies(value, defaultDomain.Host);
        }

        /// <summary>
        /// 添加Cookies
        /// </summary>
        /// <param name="cookieCollection">cookieCollection</param>
        public void AddCookies(CookieCollection cookieCollection)
        {
            lock (_lockobject)
            {
                Container.Add(cookieCollection);
            }
        }

        public void AddCookies(List<Cookie> ncks)
        {
            foreach (var nck in ncks)
            {
                AddCookies(nck);

            }
        }

        public void AddCookies(Cookie ncks)
        {
            lock (_lockobject)
            {
                Function.IgnoreException(() => Container.Add(ncks));
            }
        }

        /// <summary>
        ///  添加Cookies
        /// </summary>
        public void AddCookies(string value, string defaultDomain = ".xiaomi.com")
        {
            if (string.IsNullOrEmpty(value) || value.Length == 0 || value.IndexOf("=", StringComparison.Ordinal) < 0 ||
                string.IsNullOrEmpty(defaultDomain) || defaultDomain.Length < 4)
            {
                return;
            }

            #region 用软件截取的cookie会带有expires，要把它替换掉  

            if (Regex.IsMatch(value, @"[;|;\s+]expires=[^;]*GMT", RegexOptions.IgnoreCase))
            {
                value = Regex.Replace(value, @"[;|;\s+]expires=[^;]*GMT", string.Empty, RegexOptions.IgnoreCase);
            }
            if (Regex.IsMatch(value, @"[;|;\s+]expires=[^;]*CST", RegexOptions.IgnoreCase))
            {
                value = Regex.Replace(value, @"[;|;\s+]expires=[^;]*CST", string.Empty, RegexOptions.IgnoreCase);
            }

            #endregion

            var 分号位置 = value.IndexOf(';');
            if (分号位置 == -1)
            {
                #region 唯一一个Cookie 

                var 等号位置 = value.IndexOf('=');
                if (等号位置 == -1) return;
                var cookieName = value.Substring(0, 等号位置); //找等号 
                var cookieValue = value.Substring(等号位置 + 1);
                if (cookieValue.Length == 0) return;

                #region 作用域提取 

                var 域开始 = value.IndexOf("domain=", StringComparison.OrdinalIgnoreCase);
                if (域开始 != -1)
                {
                    var 域结束 = value.IndexOf(';', 域开始);
                    域开始 += 7;
                    if (域结束 == -1)
                    {
                        defaultDomain = value.Substring(域开始);
                    }
                    else
                    {
                        defaultDomain = value.Substring(域开始, 域结束 - 域开始);
                    }
                }

                #endregion

                if (cookieValue.Equals("deleted", StringComparison.OrdinalIgnoreCase))
                {
                    AddCookies(cookieName, cookieValue, defaultDomain, true);
                }
                else
                {
                    AddCookies(cookieName, cookieValue, defaultDomain, false);
                    ; //添加Cookie字符
                }

                #endregion
            }
            else
            {
                #region 多条处理

                if (value.IndexOf(";,", StringComparison.Ordinal) > 0)
                {
                    #region 不同站点与不同路径一般是以英文,分别  

                    //value.TrimEnd(";,").Trim();
                    foreach (var s2 in value.XSplit(";,"))
                    {
                        AddCookies(StrCokAddCol(s2, defaultDomain));
                    }

                    #endregion
                }
                else //同站点与同路径,不同.Name与.Value 
                {
                    AddCookies(StrCokAddCol(value, defaultDomain));
                }

                #endregion
            }
        }

        /// <summary>
        /// 添加Cookies
        /// </summary>
        /// <param name="name">Cookie名</param>
        /// <param name="value">Cookie值</param>
        /// <param name="defaultDomain">作用域</param>
        /// <param name="expired">是否过期</param>
        public void AddCookies(string name, string value, string defaultDomain, bool expired = false)
        {
            var c = new Cookie(name, value)
            {
                Expired = expired,
                Expires = expired ? DateTime.Now.AddYears(-1) :DateTime.Now.AddYears(1),
                Domain = defaultDomain,
                Path = "/"
            };
            lock (_lockobject)
            {
                Container.Add(c);
            }
        }

        /// <summary>
        /// 添加Cookie
        /// </summary>
        /// <param name="value"></param>
        /// <param name="defaultDomain"></param>
        /// <returns></returns>
        private CookieCollection StrCokAddCol(string value, string defaultDomain)
        {
            var cc = new CookieCollection();
            var hs = new xDictionary();
            Function.IgnoreException(() =>
            {
                var cookies = value.Split(new[] {';'}, StringSplitOptions.RemoveEmptyEntries);
                foreach (var item in cookies)
                {
                    if (Regex.IsMatch(item, @"([\value\S]*?)=([\value\S]*?)$"))
                    {
                        var m = Regex.Match(item, @"([\value\S]*?)=([\value\S]*?)$");
                        hs.Add(m.Groups[1].Value.Trim(), m.Groups[2].Value.Trim());
                    }
                }
                var defaultPath = "/";

                #region defaultPath查找 

                foreach (var key in hs.Keys)
                {
                    if (key.ToLower() == "path")
                    {
                        defaultPath = hs[key];
                    }
                    else if (key.ToLower() == "domain")
                    {
                        defaultDomain = hs[key];
                    }
                }

                #endregion

                foreach (var key in hs.Keys)
                {
                    if (!string.IsNullOrEmpty(key) && !string.IsNullOrEmpty(hs[key]))
                    {
                        if (!key.ToLower().Equals("path") &&
                            !key.ToLower().Equals("domain") &&
                            !key.ToLower().Equals("httponly") &&
                            !key.ToLower().Equals("expired") &&
                            !key.ToLower().Equals("max-age") &&
                            !key.ToLower().Equals("version")

                            )
                        {
                            var c = new Cookie
                            {
                                Name = key,
                                Expires = DateTime.Now.AddYears(1)
                            };
                            if (hs[key].ToLower() == "deleted" || hs[key].ToLower() == "expired")
                            {
                                c.Expired = true;
                            }
                            c.Value = hs[key];
                            c.Path = defaultPath;
                            c.Domain = defaultDomain;
                            cc.Add(c);
                        }
                    }
                }
            });

            return cc;
        }

        #endregion

        #region 获取Cookie方法

        public Cookie GetCookie(string name, string domain)
        { 
            return GetCookie(name, new Uri(domain));
        }
        public Cookie GetCookie(string name, Uri uri)
        {
            Cookie cookie = null;
            lock (_lockobject)
            {
                cookie = Container.GetCookies(uri)[name];
            }
            return cookie;
        }

        /// <summary>
        /// 查找cookies中指定域名中 Key对应的
        /// </summary>
        /// <param name="keyname"></param>
        /// <param name="domain"></param>
        /// <returns></returns>
        public string GetCookieValue(string keyname, string domain)
        {
            Uri duri = null;
            try
            {
                duri =new Uri(domain);
                return GetCookieValue(keyname, duri);

            }
            catch (Exception)
            {

                return GetCookieValue(keyname, duri);
            }
           
 

        }

        /// <summary>
        ///     查找cookies中指定域名中 Key对应的
        /// </summary>
        /// <param name="keyname"></param>
        /// <param name="uriValue"></param>
        /// <returns></returns>
        public string GetCookieValue(string keyname, Uri uriValue = null)
        {
            if (uriValue == null)
            { 
                    List<Cookie> c;

                    c = GetCookieLst();

                    foreach (var t in c)
                    {
                        if (t.Name == keyname)
                        {
                            return t.Value;
                        }
                    }
                
            }
            else
            {
                lock (_lockobject)
                {
                    CookieCollection c; 
                    c = Container.GetCookies(uriValue);

                    for (var i = 0; i < c.Count; i++)
                    {
                        if (c[i].Name == keyname)
                        {
                            return c[i].Value;
                        }
                    }
                }
            }

            return "";
        }

        /// <summary>
        /// 获取指定Url Cookiestr 标准的Cookiestr
        /// </summary>
        /// <param name="uri">Uri</param>
        /// <returns></returns>
        public string GetCookieStr(Uri uri = null)
        {
            var bret = string.Empty;
            lock (_lockobject)
            {
                Function.IgnoreException(() =>
                {
                    bret = uri == null ? "" : Container.GetCookieHeader(uri);

                });
            }
            return bret;
        }

        /// <summary>
        /// 获取指定Url Cookiestr 标准的Cookiestr
        /// </summary>
        /// <param name="url"></param>
        /// <returns></returns>
        public string GetCookieStr(string url = "")
        {
            if (string.IsNullOrEmpty(url)) return "";
            if (!url.StartsWith("http")) url = "http://" + url;
            return GetCookieStr(new Uri(url));
        }

        /// <summary>
        /// 取出的是的 Cookie容器所有信息,不能用于网站Post
        /// </summary>
        /// <returns></returns>
        public string GetAllKeyValue()
        {
            var cooklist = GetCookieLst(); 
            var stringBuilder = new StringBuilder();
            stringBuilder.Append($"\r\nCookie总数：{cooklist.Count}\r\n=======================================\r\n");
            foreach (var cookie in cooklist)
            {
                stringBuilder.Append(string.Concat("Domain:", cookie.Domain, "\tName:", cookie.Name, "\tValue:",
                    cookie.Value, "\tPath:", cookie.Path, "\r\n"));
            }
            stringBuilder.Append("=======================================\r\n");
            return stringBuilder.ToString();
        }

        public void DelCookieAsName(string url, params string[] names)
        {
            if (!url.IsNullOrEmpty())
            {
                if (!url.StartsWith("http://")) url = "http://" + url;
            } 
            Uri uri = null; 
            try
            {
                uri = new Uri(url);
                DelCookieAsName(uri, names);
            }
            catch (Exception)
            {

                DelCookieAsName(uri, names);
            }
             
          
        }
        public void DelCookieAsDom(string url)
        {
            if (url.IsNullOrEmpty())
            {
              return;
            }
            if (!url.StartsWith("http://")) url = "http://" + url;
            Uri uri = null;
            Uri.TryCreate(url, UriKind.RelativeOrAbsolute, out uri);
 
            var cooklist = GetCookieLst();
            foreach (var cookie in cooklist)
            {
                if (cookie.Domain.Contains(uri.Host)) DelCookie(cookie);
            }
        }
        private void DelCookieAsName(Uri uri,params string[] names)
        { 
            var cooklist = GetCookieLst();
            foreach (var cookie in cooklist)
            {
                foreach (var name in names)
                {
                    if (cookie.Name.Equals(name) && (uri == null || uri.Host.Equals(cookie.Domain))) DelCookie(cookie);
                } 
            }
        }

        private void DelCookie(Cookie cookie)
        {
            cookie.Expired = true;
            lock (_lockobject)
            {
                Container.Add(cookie);
            } 
        }

        /// <summary>
        ///     取所有Cookies
        /// </summary>
        /// <returns></returns>
        public List<Cookie> GetCookieLst()
        {
            var lstCookies = new List<Cookie>();
            lock (_lockobject)
            {

                var table = (Hashtable) Container.GetType().InvokeMember("m_domainTable",
                    BindingFlags.NonPublic | BindingFlags.GetField |
                    BindingFlags.Instance, null, Container, new object[] {});
                foreach (var lstCookieCol in from object pathList in table.Values
                    select (SortedList) pathList.GetType().InvokeMember("m_list",
                        BindingFlags.NonPublic | BindingFlags.GetField |
                        BindingFlags.Instance, null, pathList, new object[] {}))
                {
                    lstCookies.AddRange(from CookieCollection colCookies in lstCookieCol.Values
                        from Cookie c in colCookies
                        select c);
                }
            }
            return lstCookies;
        }

        public Hashtable CookieTable()
        {
            var typeFromHandle = typeof (CookieContainer);
            return
                (Hashtable)
                    typeFromHandle.InvokeMember("m_domainTable",
                        BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.GetField, null, Container,
                        new object[0]);
        }

        public Dictionary<string, string> GetCookieDictionary(Uri uri)
        {
            var dict = new Dictionary<string, string>();
            string[] arrCookie;
            lock (_lockobject)
            {
                arrCookie = Container.GetCookieHeader(uri).Split(';');
            }
            foreach (var item in arrCookie)
            {
                var arr = item.Split('=');
                var key = arr[0].Trim();
                var val = "";
                if (arr.Length >= 2)
                {
                    val = arr[1].Trim();
                }

                if (!dict.ContainsKey(key))
                {
                    dict.Add(key, val);
                }
            }
            return dict;
        }

        /// <summary>
        /// 取出指定域名的CookieCollection
        /// </summary>
        /// <param name="uri"></param>
        /// <returns></returns>
        public CookieCollection CookieCollection(Uri uri)
        {
            lock (_lockobject)
            {
                return Container.GetCookies(uri);
            }
        }

        #endregion
         
        #region Cookie其它管理方法

        /// <summary>
        ///     取Cookie总数
        /// </summary>
        /// <returns></returns>
        public int CookieGetCount()
        {
            return Container.Count;
        }

        /// <summary>
        ///     清除执行器Cookies
        /// </summary>
        public void CookieClear()
        { 
            lock (_lockobject)
            {
                Container = new CookieContainer();
            }
        }


        /// <summary>
        /// 判断某个域中存不存在指定的Cookie名
        /// </summary>
        /// <param name="cookiesName"></param>
        /// <param name="url"></param>
        /// <returns></returns>
        public bool ContainsKey(string cookiesName, string url)
        {
            var cookie = GetCookie(cookiesName, url); 
            if (cookie == null || cookie.Value.IsNullOrEmpty()) return false;
            return true; 
        }
        /// <summary>
        /// 判断某个域中存不存在指定的Cookie名
        /// </summary>
        /// <param name="cookiesName"></param>
        /// <param name="uri"></param>
        /// <returns></returns>
        public bool ContainsKey(string cookiesName, Uri uri)
        {
            var cookie = GetCookie(cookiesName, uri);
            if (cookie == null || cookie.Value.IsNullOrEmpty()) return false;
            return true;
        }

        #endregion 

        #region 缓存调用方法
        /// <summary>
        ///     克隆Cookies
        /// </summary>
        /// <returns></returns>
        public CookieManager Clone()
        {
            using (var ms = new MemoryStream())
            {
                var bf = new BinaryFormatter(null, new StreamingContext(StreamingContextStates.Clone));
                bf.Serialize(ms, this);
                ms.Seek(0, SeekOrigin.Begin); 
                // 反序列化至另一个对象(即创建了一个原对象的深表副本) 
                var cloneObject = (CookieManager)bf.Deserialize(ms);
                // 关闭流 
                ms.Close();
                return cloneObject;
            }
        }
 
        /// <summary>
        ///     加载缓存Cookie
        /// </summary>
        /// <param name="key">缓存Key</param>
        /// <param name="expiredHour">过期标志</param>
        /// <returns></returns>
        public bool LoadFromPersistentCache(string key, int expiredHour)
        {
            var flag = false;
            Function.IgnoreException(() =>
            {
                if (PersistentCache.Instance.ContainsKey(key))
                {
                    var persistentCooky =
                        XmlSerializer.Deserialize<PersistentCookies>(PersistentCache.Instance.Get(key, ""));
                    if (Math.Abs((DateTime.Now - persistentCooky.Date).TotalHours) >= expiredHour) //过期
                    {
                        PersistentCache.Instance.Remove(key);
                    }
                    else
                    {
                        AddCookies(persistentCooky.Cookies);
                        flag = true;
                    }
                }
            }, 0, null, true);
            return flag;
        }

        /// <summary>
        ///     保存cookie到缓存
        /// </summary>
        /// <param name="key"></param>
        public void SaveToPersistentCache(string key)
        {
            var persistentCooky = new PersistentCookies(DateTime.Now, GetCookieLst());
            var str = XmlSerializer.Serialize(persistentCooky);
            PersistentCache.Instance.Set(key, str);
        }

        /// <summary>
        ///     移除缓存cookie
        /// </summary>
        /// <param name="key"></param>
        public void RemoveCache(string key)
        {
            Function.IgnoreException(() =>
            {
                if (PersistentCache.Instance.ContainsKey(key))
                {
                    PersistentCache.Instance.Remove(key);
                }
            }, 0, null, true);
        }

        #endregion 

        #region Cookie序列化存储结构

        /// <summary>
        /// Cookie序列化存储结构
        /// </summary>
        [DataContract]
        private class PersistentCookies
        {
            public PersistentCookies(DateTime date, List<Cookie> cks)
            {
                Date = date;
                Cookies = cks;
            }

            [DataMember]
            public List<Cookie> Cookies { get; set; }

            [DataMember]
            public DateTime Date { get; set; }
        }

        #endregion

    }
}