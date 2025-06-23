using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using xNet.Extensions;

namespace xNet.Helper
{
    public static class Parser
    {
        /// <summary>
        ///     ip正则
        /// </summary>
        public const string IP_PATTERN = "(\\d*\\.\\d*\\.\\d*.\\d*)";

        /// <summary>
        ///     ip加端口正则
        /// </summary>
        public const string IP_AND_PORT_PATTERN = "(\\d*\\.\\d*\\.\\d*.\\d*:\\d*)";

        /// <summary>
        ///     中文正则
        /// </summary>
        public const string CHINESE_PATTERN = "\\u4e00-\\u9fa5";

        /// <summary>
        ///     数字正则
        /// </summary>
        public const string NUMBER_PATTERN = "(-?([1-9]\\d*\\.\\d*|0\\.\\d*[1-9]\\d*|0?\\.0+|0|\\d+))";

        /// <summary>
        ///     密码规则
        /// </summary>
        public const string Pass_PATTERN = "(-?([1-9]\\d*\\.\\d*|0\\.\\d*[1-9]\\d*|0?\\.0+|0|\\d+))";


        private static readonly Dictionary<string, Regex> RegexCache;

        static Parser()
        {
            RegexCache = new Dictionary<string, Regex>();
        }

        /// <summary>
        ///     取相邻a和b 两个字符中间的字符
        /// </summary>
        /// <param name="txt"></param>
        /// <param name="a"></param>
        /// <param name="b"></param>
        /// <returns></returns>
        public static string Between(string txt, string a, string b)
        {
            string str;
            var num = txt.IndexOf(a, StringComparison.Ordinal);
            if (num != -1)
            {
                var num1 = txt.IndexOf(b, num + a.Length, StringComparison.Ordinal);
                str = num1 != -1 ? txt.Substring(num + a.Length, num1 - num - a.Length) : "";
            }
            else
            {
                str = "";
            }
            return str;
        }

        /// <summary>
        ///     取相邻标签 a和b 两个字符中间的字符
        /// </summary>
        /// <param name="txt"></param>
        /// <param name="indexstr"></param>
        /// <param name="lastStr"></param>
        /// <returns></returns>
        public static string GetSubOrDefault(this string txt, string indexstr, string lastStr)
        {
            var str = txt;
            var num = txt.IndexOf(indexstr, StringComparison.Ordinal);
            if (num != -1)
            {
                var num1 = txt.IndexOf(lastStr, num + indexstr.Length, StringComparison.Ordinal);
                if (num1 != -1)
                {
                    str = txt.Substring(num + indexstr.Length, num1 - num - indexstr.Length);
                }
            }
            return str;
        }

        /// <summary>
        ///     提取第一次出现和最后一次出现的地方
        /// </summary>
        /// <param name="txt"></param>
        /// <param name="a"></param>
        /// <param name="b"></param>
        /// <returns></returns>
        public static string SubIndexEnd(this string txt, string a, string b)
        {
            var str = txt;
            //首次出现的地方
            if (txt.Contains(a))
            {
                var startindex = txt.IndexOf(a, StringComparison.Ordinal);
                if (startindex > 0) ;
                {
                    var endindex = txt.LastIndexOf(b, StringComparison.Ordinal);
                    if (endindex > 0)
                    {
                        str = txt.Substring(startindex + a.Length, endindex - startindex - a.Length);
                    }
                }
                return str;
            }
            return str;
        }

        public static string Replace(string input, string patter, string value)
        {
            try
            {
                input = Regex.Replace(input, patter, value);
            }
            finally
            {
                // Syntax error in the regular expression
            }
            return input;
        }
        public static string Replce(string input, string pattern, MatchEvaluator matchEvaluator)
        {
            try
            {
                var regexObj = new Regex(@"\{UserId:\d,\d\}", RegexOptions.IgnoreCase);
                return regexObj.Replace(input, matchEvaluator);
            }
            finally
            {
                // Syntax error in the regular expression
            }
            return input;
        }

        public static string GetJsonStr(string html)
        {
            return Parse(html, @".*?\((.*)\)");
        }

        /// <summary>
        ///     返回正则匹配对象
        /// </summary>
        /// <param name="pattern"></param>
        /// <param name="singleline"></param>
        /// <returns></returns>
        private static Regex GetRegex(string pattern, bool singleline = true)
        {
            Regex regex = null;
            lock (RegexCache)
            {
                var s = singleline ? "regexp1" : "regexp0";
                var tz = (pattern + s).GetMd5();
                if (!RegexCache.TryGetValue(tz, out regex))
                {
                    regex = singleline ? new Regex(pattern, RegexOptions.Singleline) : new Regex(pattern);

                    RegexCache[tz] = regex;
                }
            }
            return regex;
        }

        public static string ParesReplce(string input, string pattern, MatchEvaluator matchEvaluator)
        {
            try
            {
                var regexObj = new Regex(pattern, RegexOptions.IgnoreCase);
                return regexObj.Replace(input, matchEvaluator);
            }
            catch (ArgumentException ex)
            {
                // Syntax error in the regular expression
            }
            return input;
        }


        /// <summary>
        ///     从正则匹配中提取匹配组字符
        /// </summary>
        /// <param name="m"></param>
        /// <param name="group"></param>
        /// <param name="trim"></param>
        /// <returns></returns>
        private static string GetStringFromMatch(Match m, int group = 1, bool trim = true)
        {
            string str;
            if (!m.Success || m.Groups.Count <= @group)
            {
                str = "";
            }
            else
            {
                var value = m.Groups[group].Value;
                str = trim ? value.Trim() : value;
            }
            return str;
        }

        /// <summary>
        ///     从字符中正则提取匹配组字符
        /// </summary>
        /// <param name="input"></param>
        /// <param name="pattern"></param>
        /// <param name="group"></param>
        /// <param name="trim"></param>
        /// <param name="singleline"></param>
        /// <returns></returns>
        public static string Parse(string input, string pattern, int group = 1, bool trim = true, bool singleline = true)
        {
            var regex = GetRegex(pattern, singleline);
            var match = regex.Match(input); 
            return GetStringFromMatch(match, group, trim);
        }

        /// <summary>
        ///     正则匹配同数组
        /// </summary>
        /// <param name="input"></param>
        /// <param name="pattern"></param>
        /// <param name="group"></param>
        /// <param name="trim"></param>
        /// <returns></returns>
        public static List<string> ParseList(string input, string pattern, int group = 1, bool trim = true, bool singleline = true)
        {
            var regex = GetRegex(pattern, singleline);
            var source = regex.Matches(input);
            return (from Match x in source
                select GetStringFromMatch(x, @group, trim) ).ToList();
        }

        public static string[] ParseFistrStrings(string input, string pattern, bool trim = true, bool singleline = true)
        {

            var regex = GetRegex(pattern, singleline);
            var resultList = new List<string[]>();
            var matchResult = regex.Match(input);
            while (matchResult.Success)
            {
                var s = new string[matchResult.Groups.Count - 1];
                for (var i = 1; i < matchResult.Groups.Count; i++)
                {
                    s[i - 1] = trim? matchResult.Groups[i].Value.Trim(): matchResult.Groups[i].Value;
                }
                resultList.Add(s);
                break;
                matchResult = matchResult.NextMatch();
            }
            return resultList.FirstOrDefault();
        }
        public static List<string[]> ParseStrings(string input, string pattern, bool trim = true, bool singleline = true)
        {
            var regex = GetRegex(pattern, singleline);
            var resultList = new List<string[]>();
            var matchResult = regex.Match(input);
            while (matchResult.Success)
            {
                var s = new string[matchResult.Groups.Count - 1];
                for (var i = 1; i < matchResult.Groups.Count; i++)
                {
                    s[i - 1] = matchResult.Groups[i].Value;
                }
                resultList.Add(s);
                matchResult = matchResult.NextMatch();
            }
            return resultList;
        }

        public static Dictionary<string,List<string>> ParseDictLst(string input, string pattern, int keygroup = 1, int valuegroup = 2,bool trim = true)
        {
            var regex = GetRegex(pattern);

            var dict = new Dictionary<string, List<string>>();
            if (!input.IsNullOrWhiteSpace())
            {
                var source = regex.Matches(input);
                foreach (Match x in source)
                {
                    var key = GetStringFromMatch(x, @keygroup, trim);
                    var value = GetStringFromMatch(x, @valuegroup, trim);
                    if (!key.IsNullOrEmpty() && !value.IsNullOrEmpty())
                    {
                        if (!dict.ContainsKey(key))
                        {
                            //if (key.Equals(value))
                            //    key = key.GetMd5();
                            dict.Add(key,new List<string>() { value });
                             
                        }
                        else
                        {
                            dict[key].Add(value) ;
                        }
                       
                    }
                }
            }

            return dict;
        }

        public static xDictionary ParseDict(string input, string pattern, int keygroup = 1, int valuegroup = 2,
            bool trim = true)
        {
            var regex = GetRegex(pattern);

            var dict = new xDictionary();
            if (!input.IsNullOrWhiteSpace())
            {
                var source = regex.Matches(input);
                foreach (Match x in source)
                {
                    var key = GetStringFromMatch(x, @keygroup, trim);
                    var value = GetStringFromMatch(x, @valuegroup, trim);
                    if (!key.IsNullOrEmpty() && !value.IsNullOrEmpty())
                    {
                        if (!dict.ContainsKey(key))
                        {
                            //if (key.Equals(value))
                            //    key = key.GetMd5();
                            dict.Add(key, value);
                            continue;
                        }
                        dict[key] = value;
                    }
                }
            }

            return dict;
        }


        /// <summary>
        ///     提取数字
        /// </summary>
        /// <param name="s"></param>
        /// <returns></returns>
        public static double ParseNumber(string s)
        {
            double num;

            if (!TryParseNumber(s, out num))
            {
                throw new Exception("输入不包含数字");
            }
            return num;
        }

        public static bool TryParseNumber(string s, out double f)
        {
            s = Parse(s, "(-?([1-9]\\d*\\.\\d*|0\\.\\d*[1-9]\\d*|0?\\.0+|0|\\d+))", 1, true);
            return double.TryParse(s, out f);
        }

        public static bool Check(string s, string pattern)
        {
            return Regex.IsMatch(s, pattern);
        }
    }
}