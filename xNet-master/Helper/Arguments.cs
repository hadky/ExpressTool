using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace xNet.Helper
{
    public class Arguments
    {
        private readonly Dictionary<string, string> _parameters = new Dictionary<string, string>();

        public Arguments(string[] args)
        {
            var regex = new Regex("^-{1,2}|^/|=|:", RegexOptions.IgnoreCase | RegexOptions.Compiled);
            var regex1 = new Regex("^['\"]?(.*?)['\"]?$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
            var strs = new List<string>();
            string str = null;
            var strArrays = args;
            for (var i = 0; i < strArrays.Length; i++)
            {
                var str1 = strArrays[i];
                var strArrays1 = regex.Split(str1, 3);
                switch (strArrays1.Length)
                {
                    case 1:
                        {
                            if (str == null)
                            {
                                strs.Add(str1);
                            }
                            else
                            {
                                if (!_parameters.ContainsKey(str))
                                {
                                    strArrays1[0] = regex1.Replace(strArrays1[0], "$1");
                                    _parameters.Add(str, strArrays1[0]);
                                }
                                str = null;
                            }
                            break;
                        }
                    case 2:
                        {
                            if (str != null)
                            {
                                if (!_parameters.ContainsKey(str))
                                {
                                    _parameters.Add(str, "true");
                                }
                            }
                            str = strArrays1[1];
                            break;
                        }
                    case 3:
                        {
                            if (str != null)
                            {
                                if (!_parameters.ContainsKey(str))
                                {
                                    _parameters.Add(str, "true");
                                }
                            }
                            str = strArrays1[1];
                            if (!_parameters.ContainsKey(str))
                            {
                                strArrays1[2] = regex1.Replace(strArrays1[2], "$1");
                                _parameters.Add(str, strArrays1[2]);
                            }
                            str = null;
                            break;
                        }
                }
            }
            if (str != null)
            {
                if (!_parameters.ContainsKey(str))
                {
                    _parameters.Add(str, "true");
                }
            }
            Args = strs.ToArray();
        }

        public string[] Args { get; }

        public string this[string key]
        {
            get
            {
                if (!_parameters.ContainsKey(key))
                {
                    throw new Exception($"Arguments: 不包含 Key = {key}");
                }
                return _parameters[key];
            }
        }

        public string this[int index] => Args[index];

        public void AssertKeys(params string[] keys)
        {
            var strArrays = keys;
            foreach (var str in strArrays)
            {
                if (!_parameters.ContainsKey(str))
                {
                    throw new Exception($"Arguments: 缺少 Key = {str}");
                }
            }
        }

        public bool ContainsKey(string key)
        {
            return _parameters.ContainsKey(key);
        }

        public bool GetBool(string key, bool _default)
        {
            var flag = ContainsKey(key) ? GetBool(key) : _default;
            return flag;
        }

        public bool GetBool(string key)
        {
            return bool.Parse(this[key]);
        }

        public double GetDouble(string key, double _default)
        {
            double num;
            num = ContainsKey(key) ? GetDouble(key) : _default;
            return num;
        }

        public double GetDouble(string key)
        {
            return double.Parse(key);
        }

        public int GetInt(string key, int _default)
        {
            int num;
            num = ContainsKey(key) ? GetInt(key) : _default;
            return num;
        }

        public int GetInt(string key)
        {
            return int.Parse(this[key]);
        }

        public string GetString(string key, string _default)
        {
            var str = ContainsKey(key) ? GetString(key) : _default;
            return str;
        }

        public string GetString(string key)
        {
            return this[key];
        }
    }
}
