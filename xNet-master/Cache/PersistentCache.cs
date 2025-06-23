using System;
using System.IO;
using System.Text;
using xNet.Helper;

namespace xNet.Cache
{
    /// <summary>
    ///     全局缓存文件
    /// </summary>
    public class PersistentCache
    {
        private const string CACHE_DIR_NAME = "./data/cache/";

        

        private static readonly Config Config;

        private static PersistentCache _instance;

        private static readonly object lockObj;

        private bool _enableWrite = true;

        static PersistentCache()
        { 
            Config = new Config();
            _instance = null;
            lockObj = new object();
        }

        private PersistentCache(string cacheDirName)
        {
            EnableWrite = true;
            CacheDirName = FileUtil.GetAbsPath(cacheDirName);
            FileUtil.CreateDirectoryIfMissing(CacheDirName);
            if (FileUtil.IsDirectoryExists(CacheDirName))
            {
                foreach (string str2 in Directory.EnumerateFiles(CacheDirName))
                {
                    string fileName = FileUtil.GetFileName(str2);
                    if (!Function.IgnoreException(() =>
                    {
                        var str = Decode(fileName);
                        string str1 = FileUtil.ReadFile(str2);
                        Config[str] = Decode(str1);
                    }))
                    {
                        Function.IgnoreException(() => File.Delete(str2));
                    }
                }
            }
        }

        /// <summary>
        ///     缓存文件名
        /// </summary>
        public string CacheDirName { get; }

        /// <summary>
        ///     缓存写开关
        /// </summary>
        public bool EnableWrite
        {
            get { return _enableWrite; }
            set
            {
                if (!Equals(_enableWrite, value))
                {
                    _enableWrite = value;
                   // Logger.Info("PersistentCache, EnableWrite = {0}", new object[] {value});
                }
            }
        }


        public static PersistentCache Instance
        {
            get
            {
                if (_instance == null)
                {
                    lock (lockObj)
                    {
                        if (_instance == null)
                        {
                            var now = DateTime.Now;
                            _instance =
                                new PersistentCache(CACHE_DIR_NAME);
                            //new PersistentCache(string.Concat(CACHE_DIR_NAME, now.ToString("yyyy年MM月dd日"), "/"));
                        }
                    }
                }
                return _instance;
            }
        }

        /// <summary>
        ///     是否存在Cookie
        /// </summary>
        /// <param name="key"></param>
        /// <returns></returns>
        public bool ContainsKey(string key)
        {
            return Config.ContainsKey(key);
        }

        private static string Decode(string key)
        {
            key = key.Replace("左", "/").Replace("右", "\\");
            return Encoding.Default.GetString(Convert.FromBase64String(key));
        }

        private static string Encode(string key)
        {
            var str = Convert.ToBase64String(Encoding.Default.GetBytes(key)).Replace("/", "左").Replace("\\", "右");
            return str;
        }

        /// <summary>
        ///     取缓存值
        /// </summary>
        /// <param name="key">KEy</param>
        /// <param name="defaultValue">默认值</param>
        /// <returns></returns>
        public string Get(string key, string defaultValue)
        {
            string str;
            lock (this)
            {
                str = Config.GetString(key, defaultValue);
            }
            return str;
        }

        /// <summary>
        ///     移除缓存
        /// </summary>
        /// <param name="key"></param>
        /// <returns></returns>
        public bool Remove(string key)
        {
            bool flag;
            lock (this)
            {
                if (!Config.ContainsKey(key))
                {
                    flag = false;
                }
                else
                {
                    Config.Remove(key);
                    if (EnableWrite)
                    {
                        Function.IgnoreException(() =>
                        {
                            var str = string.Concat(CacheDirName, "/", Encode(key));
                            if (FileUtil.IsFileExists(str))
                            {
                                FileUtil.TryDelete(str);
                            }
                        });
                    }
                    flag = true;
                }
            }
            return flag;
        }

        /// <summary>
        ///     设置缓存值
        /// </summary>
        /// <param name="key"></param>
        /// <param name="value"></param>
        public void Set(string key, string value)
        {
            lock (this)
            {
                if (!Config.ContainsKey(key) || Config[key] != value)
                {
                    Config[key] = value;
                    if (EnableWrite)
                    {
                        var str = string.Concat(CacheDirName, "/", Encode(key));
                        FileUtil.WriteFile(str, Encode(value), false);
                    }
                }
            }
        }
    }
}