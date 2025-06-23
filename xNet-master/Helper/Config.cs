using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using xNet.Extensions;

namespace xNet.Helper
{
    /// <summary>
    /// 配置类
    /// </summary>
    public class Config
    {
        private readonly Dictionary<string, string> _dict = new Dictionary<string, string>(); 
        public Config()
        {
        } 
        public Config(string cfgText)
        {
            LoadFromText(cfgText);
        }
        /// <summary>
        /// 取缓存值
        /// </summary>
        /// <param name="key"></param>
        /// <returns></returns>
        public string this[string key]
        {
            get
            {
                string item;
                lock (_dict)
                {
                    if (!ContainsKey(key))
                    {
                        string str = $"配置不包含 Key = {key}";
                        //Logger.Error(str, new object[0]);
                        throw new Exception(str);
                    }
                    item = _dict[key];
                }
                return item;
            }
            set
            {
                lock (_dict)
                {
                    Set(key, value);
                }
            }
        }

        /// <summary>
        /// 枚举keys
        /// </summary>
        public IEnumerable<string> Keys
        {
            get
            {
                IEnumerable<string> keys;
                lock (_dict)
                {
                    keys = _dict.Keys;
                }
                return keys;
            }
        }

        /// <summary>
        /// 是否包含指定的Key
        /// </summary>
        /// <param name="key"></param>
        /// <returns></returns>
        public bool ContainsKey(string key)
        {
            bool flag;
            lock (_dict)
            {
                flag = _dict.ContainsKey(key);
            }
            return flag;
        }
        /// <summary>
        /// 取配置信息里指定Key的Bool
        /// </summary>
        /// <param name="key"></param>
        /// <param name="defaltValue"></param>
        /// <returns></returns>

        public bool GetBool(string key, bool defaltValue = false)
        {
            bool flag = bool.Parse(GetString(key, defaltValue.ToString()));
            return flag;
        }
        /// <summary>
        ///  取配置信息里指定Key的Double
        /// </summary>
        /// <param name="key"></param>
        /// <param name="defaultValue"></param>
        /// <returns></returns>
        public double GetDouble(string key, int defaultValue = -1)
        {
            double num = double.Parse(GetString(key, defaultValue.ToString()));
            return num;
        }

        /// <summary>
        /// 取配置信息里指定Key的int
        /// </summary>
        /// <param name="key"></param>
        /// <param name="defaultValue"></param>
        /// <returns></returns>
        public int GetInt(string key, int defaultValue = 0)
        {
            int num = int.Parse(GetString(key, defaultValue.ToString()));
            return num;
        }

        /// <summary>
        ///  取配置信息里指定Key的string
        /// </summary>
        /// <param name="key"></param>
        /// <param name="defaultValue"></param>
        /// <returns></returns>
        public string GetString(string key, string defaultValue = "")
        {
            string item;
            lock (_dict)
            {
                if (!_dict.ContainsKey(key))
                {
                    Set(key, defaultValue);
                    item = defaultValue;
                }
                else
                {
                    item = _dict[key];
                }
            }
            return item;
        }
        /// <summary>
        /// 检查指定的Key是否值为空
        /// </summary>
        /// <param name="key"></param>
        /// <returns></returns>
        public bool IsKeyNotEmpty(string key)
        {
            return (ContainsKey(key) && !string.IsNullOrWhiteSpace(this[key]));
        }

        /// <summary>
        /// 复制配置信息
        /// </summary>
        /// <param name="config"></param>
        public void LoadFromConfig(Config config)
        {
            LoadFromText(config.ToString());
        }
        /// <summary>
        /// 从文件加载配置信息
        /// </summary>
        /// <param name="file"></param>
        public void LoadFromFile(string file)
        {
            LoadFromText(FileUtil.ReadFile(file));

        }
        /// <summary>
        /// 从Stream加载配置信息
        /// </summary>
        /// <param name="stream"></param>
        public void LoadFromStream(Stream stream)
        {
            var streamReader = new StreamReader(stream, Encoding.UTF8);
            try
            {
                LoadFromText(streamReader.ReadToEnd());
            }
            finally
            {
                ((IDisposable)streamReader).Dispose();
            }
        }

        /// <summary>
        /// 加载本地配置文件
        /// </summary>
        /// <param name="text"></param>
        public void LoadFromText(string text)
        {
            string[] strArrays = text.XSplit(new[] { "\\r\\n", "\r\n", "\n" });
            for (int i = 0; i < strArrays.Length; i++)
            {
                string str = strArrays[i].Trim();
                int num = str.IndexOf(';');
                if (num != -1)
                {
                    str = str.Substring(0, num).Trim();
                }
                if (!string.IsNullOrWhiteSpace(str))
                {
                    ParseLine(str);
                }
            }
        }

        /// <summary>
        ///     中间是否有等号
        /// </summary>
        /// <param name="line"></param>
        private void ParseLine(string line)
        {
            int num = line.IndexOf('=');
            if (num <= 0)
            {
                // Logger.Warning(string.Concat("配置行无效:", line), new object[0]);
            }
            else
            {
                string str = line.Substring(0, num).Trim();
                string str1 = line.Substring(num + 1).Trim();
                this[str.UrlDecode()] = str1.UrlDecode();
            }
        }

        /// <summary>
        /// 移除配置Key
        /// </summary>
        /// <param name="key"></param>
        public void Remove(string key)
        {
            lock (this)
            {
                if (ContainsKey(key))
                {
                    _dict.Remove(key);
                }
            }
        }

        /// <summary>
        /// 设置配置key
        /// </summary>
        /// <param name="key"></param>
        /// <param name="value"></param>
        public void Set(string key, object value)
        {
            if (value == null)
            {
                throw new InvalidOperationException("value 不能为 null");
            }
            lock (_dict)
            {
                _dict[key] = value.ToString();
            }
        }

        /// <summary>
        /// 配置输出为string类
        /// </summary>
        /// <returns></returns>
        public override string ToString()
        {
            string str;
            lock (_dict)
            {
                IEnumerable<string> strs =
                    from x in _dict
                    select string.Format("{0}={1}", x.Key.UrlEncode(), x.Value.UrlEncode());
                str = string.Join("\r\n", strs);
            }
            return str;
        }

        public Dictionary<string, string> Dict
        {
            get { return _dict; }
        }
        /// <summary>
        /// 存储配置文件
        /// </summary>
        /// <param name="filename"></param>
        public void WriteToFile(string filename)
        {
            FileUtil.WriteFile(filename, ToString(), false);
        }
    }
}
