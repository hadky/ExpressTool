using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using xNet.Exceptions;

namespace xNet.Commons
{
    public class InfoBox
    {
        private Dictionary<string, object> _dict = new Dictionary<string, object>();

        /// <summary>
        ///     是否正式环境
        /// </summary>
        private bool _silent;

        private List<string> _sortKeys;

        /// <summary>
        ///     构造
        /// </summary>
        /// <param name="sortKeys">Keys排序集</param>
        /// <param name="silent">是否正式环境</param>
        public InfoBox(List<string> sortKeys, bool silent = false)
        {
            _silent = silent;
            _sortKeys = sortKeys;
        }

        /// <summary>
        ///     构造
        /// </summary>
        /// <param name="silent">是否正式环境</param>
        public InfoBox(bool silent)
        {
            _silent = silent;
            _sortKeys = new List<string>();
        }

        /// <summary>
        ///     这里
        /// </summary>
        public List<string> SortKeys
        {
            get
            {
                List<string> strs;
                lock (this)
                {
                    strs = _sortKeys;
                }
                return strs;
            }
            set
            {
                lock (this)
                {
                    _sortKeys = value;
                }
            }
        }

        public object this[string key]
        {
            get
            {
                object item;
                lock (this)
                {
                    if (!_dict.ContainsKey(key))
                    {
                        if (!_silent)
                        {
                            throw new ErrorException(string.Concat("InfoBox不包含指定的 Key = ", key));
                        }
                        item = "";
                    }
                    else
                    {
                        item = _dict[key];
                    }
                }
                return item;
            }
            set
            {
                lock (this)
                {
                    _dict[key] = value;
                }
            }
        }

        public IEnumerable<string> Keys
        {
            get
            {
                IEnumerable<string> list;
                lock (this)
                {
                    list = _dict.Keys.ToList();
                }
                return list;
            }
        }

        public InfoBox Clone()
        {
            InfoBox infoBox;
            lock (this)
            {
                var infoBox1 = new InfoBox(true)
                {
                    _silent = _silent,
                    _dict = new Dictionary<string, object>(_dict),
                    _sortKeys = _sortKeys.ToList()
                };
                infoBox = infoBox1;
            }
            return infoBox;
        }

        public bool ContainsKey(string key)
        {
            bool flag;
            lock (this)
            {
                flag = _dict.ContainsKey(key);
            }
            return flag;
        }

        /// <summary>
        ///     导出发送的信息
        /// </summary>
        /// <param name="exportRemainder"></param>
        /// <param name="maxLenForEachItem"></param>
        /// <returns></returns>
        public string Export(bool exportRemainder = true, int maxLenForEachItem = 40)
        {
            string str;
            lock (this)
            {
                var list = (
                    from x in _sortKeys
                    select $"{x}={GetDefault(x, "")}").ToList();
                foreach (var key in Keys)
                {
                    if (!_sortKeys.Contains(key))
                    {
                        var str1 = GetDefault(key, "").ToString();
                        if (str1.Length > maxLenForEachItem)
                        {
                            str1 = string.Concat(str1.Substring(0, maxLenForEachItem), "...");
                        }
                        str1 = Regex.Replace(str1, "[\t\n]", " ").Replace("\r", "");
                        list.Add($"{key}={str1}");
                    }
                }
                str = string.Join("\t", list);
            }
            return str;
        }

        public object GetDefault(string key, object defaultValue = null)
        {
            object obj;
            lock (this)
            {
                obj = !ContainsKey(key) ? defaultValue : this[key];
            }
            return obj;
        }

        public override string ToString()
        {
            string str;
            lock (this)
            {
                var strs =
                    from x in _dict
                    select $"{x.Key}={x.Value}";
                str = string.Concat(strs.ToArray());
            }
            return str;
        }
    }
}