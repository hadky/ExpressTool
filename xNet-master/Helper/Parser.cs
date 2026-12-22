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
        /// IP地址正则表达式
        /// </summary>
        public const string IP_PATTERN = @"(\d*\.\d*\.\d*\.\d*)";

        /// <summary>
        /// IP地址加端口正则表达式
        /// </summary>
        public const string IP_AND_PORT_PATTERN = @"(\d*\.\d*\.\d*\.\d*:\d*)";

        /// <summary>
        /// 中文字符正则表达式
        /// </summary>
        public const string CHINESE_PATTERN = @"[\u4e00-\u9fa5]";

        /// <summary>
        /// 数字正则表达式
        /// </summary>
        public const string NUMBER_PATTERN = @"(-?([1-9]\d*\.\d*|0\.\d*[1-9]\d*|0?\.0+|0|\d+))";

        /// <summary>
        /// 密码规则正则表达式（此处与数字正则相同，可能需要根据实际情况修改）
        /// </summary>
        public const string PASS_PATTERN = @"(-?([1-9]\d*\.\d*|0\.\d*[1-9]\d*|0?\.0+|0|\d+))";

        private static readonly Dictionary<string, Regex> RegexCache;

        static Parser()
        {
            RegexCache = new Dictionary<string, Regex>();
        }

        /// <summary>
        /// 提取两个字符之间的内容
        /// </summary>
        /// <param name="input">输入字符串</param>
        /// <param name="startChar">起始字符</param>
        /// <param name="endChar">结束字符</param>
        /// <returns>起始和结束字符之间的内容</returns>
        public static string ExtractBetween(string input, string startChar, string endChar)
        {
            var startIndex = input.IndexOf(startChar, StringComparison.Ordinal);
            if (startIndex != -1)
            {
                var endIndex = input.IndexOf(endChar, startIndex + startChar.Length, StringComparison.Ordinal);
                return endIndex != -1 ? input.Substring(startIndex + startChar.Length, endIndex - startIndex - startChar.Length) : string.Empty;
            }
            return string.Empty;
        }

        /// <summary>
        /// 提取相邻标签之间的内容
        /// </summary>
        /// <param name="input">输入字符串</param>
        /// <param name="startTag">起始标签</param>
        /// <param name="endTag">结束标签</param>
        /// <returns>起始和结束标签之间的内容</returns>
        public static string ExtractBetweenTags(this string input, string startTag, string endTag)
        {
            var startIndex = input.IndexOf(startTag, StringComparison.Ordinal);
            if (startIndex != -1)
            {
                var endIndex = input.IndexOf(endTag, startIndex + startTag.Length, StringComparison.Ordinal);
                return endIndex != -1 ? input.Substring(startIndex + startTag.Length, endIndex - startIndex - startTag.Length) : string.Empty;
            }
            return string.Empty;
        }

        /// <summary>
        /// 提取第一次和最后一次出现的内容
        /// </summary>
        /// <param name="input">输入字符串</param>
        /// <param name="startChar">起始字符</param>
        /// <param name="endChar">结束字符</param>
        /// <returns>起始和结束字符之间的内容</returns>
        public static string ExtractFirstAndLast(this string input, string startChar, string endChar)
        {
            var result = input;
            if (input.Contains(startChar))
            {
                var startIndex = input.IndexOf(startChar, StringComparison.Ordinal);
                var endIndex = input.LastIndexOf(endChar, StringComparison.Ordinal);
                if (endIndex > startIndex)
                {
                    result = input.Substring(startIndex + startChar.Length, endIndex - startIndex - startChar.Length);
                }
            }
            return result;
        }

        /// <summary>
        /// 使用正则表达式替换字符串
        /// </summary>
        /// <param name="input">输入字符串</param>
        /// <param name="pattern">正则表达式</param>
        /// <param name="replacement">替换值</param>
        /// <returns>替换后的字符串</returns>
        public static string Replace(string input, string pattern, string replacement)
        {
            try
            {
                return Regex.Replace(input, pattern, replacement);
            }
            catch (ArgumentException)
            {
                // 处理正则表达式语法错误
                return input;
            }
        }

        /// <summary>
        /// 使用 MatchEvaluator 替换字符串
        /// </summary>
        /// <param name="input">输入字符串</param>
        /// <param name="pattern">正则表达式</param>
        /// <param name="matchEvaluator">匹配评估器</param>
        /// <returns>替换后的字符串</returns>
        public static string ReplaceWithEvaluator(string input, string pattern, MatchEvaluator matchEvaluator)
        {
            try
            {
                var regex = new Regex(pattern, RegexOptions.IgnoreCase);
                return regex.Replace(input, matchEvaluator);
            }
            catch (ArgumentException)
            {
                // 处理正则表达式语法错误
                return input;
            }
        }

        /// <summary>
        /// 从 HTML 中提取 JSON 字符串
        /// </summary>
        /// <param name="html">输入 HTML</param>
        /// <returns>提取的 JSON 字符串</returns>
        public static string ExtractJsonString(string html)
        {
            return Parse(html, @".*?\((.*)\)");
        }

        /// <summary>
        /// 获取正则表达式对象
        /// </summary>
        /// <param name="pattern">正则表达式模式</param>
        /// <param name="singleline">是否单行模式</param>
        /// <returns>正则表达式对象</returns>
        private static Regex GetRegex(string pattern, bool singleline = true)
        {
            Regex regex;
            lock (RegexCache)
            {
                var cacheKey = (pattern + (singleline ? "single" : "multi")).GetMd5();
                if (!RegexCache.TryGetValue(cacheKey, out regex))
                {
                    regex = singleline ? new Regex(pattern, RegexOptions.Singleline) : new Regex(pattern);
                    RegexCache[cacheKey] = regex;
                }
            }
            return regex;
        }

        /// <summary>
        /// 从正则匹配中提取匹配组字符
        /// </summary>
        /// <param name="match">正则匹配对象</param>
        /// <param name="groupIndex">匹配组索引</param>
        /// <param name="trim">是否去除首尾空格</param>
        /// <returns>提取的字符串</returns>
        private static string GetStringFromMatch(Match match, int groupIndex = 1, bool trim = true)
        {
            if (!match.Success || match.Groups.Count <= groupIndex)
            {
                return string.Empty;
            }
            var value = match.Groups[groupIndex].Value;
            return trim ? value.Trim() : value;
        }

        /// <summary>
        /// 从字符串中解析正则表达式并提取匹配组字符
        /// </summary>
        /// <param name="input">输入字符串</param>
        /// <param name="pattern">正则表达式</param>
        /// <param name="groupIndex">匹配组索引</param>
        /// <param name="trim">是否去除首尾空格</param>
        /// <param name="singleline">是否单行模式</param>
        /// <returns>提取的字符串</returns>
        public static string Parse(string input, string pattern, int groupIndex = 1, bool trim = true, bool singleline = true)
        {
            var regex = GetRegex(pattern, singleline);
            var match = regex.Match(input);
            return GetStringFromMatch(match, groupIndex, trim);
        }

        /// <summary>
        /// 从字符串中解析正则表达式并提取所有匹配的字符
        /// </summary>
        /// <param name="input">输入字符串</param>
        /// <param name="pattern">正则表达式</param>
        /// <param name="groupIndex">匹配组索引</param>
        /// <param name="trim">是否去除首尾空格</param>
        /// <returns>提取的字符串列表</returns>
        public static List<string> ParseList(string input, string pattern, int groupIndex = 1, bool trim = true, bool singleline = true)
        {
            var regex = GetRegex(pattern, singleline);
            var matches = regex.Matches(input);
            return (from Match match in matches
                    select GetStringFromMatch(match, groupIndex, trim)).ToList();
        }

        /// <summary>
        /// 从字符串中解析正则表达式并提取第一个匹配的字符组
        /// </summary>
        /// <param name="input">输入字符串</param>
        /// <param name="pattern">正则表达式</param>
        /// <param name="trim">是否去除首尾空格</param>
        /// <param name="singleline">是否单行模式</param>
        /// <returns>提取的字符串数组</returns>
        public static string[] ParseFirstStrings(string input, string pattern, bool trim = true, bool singleline = true)
        {
            var regex = GetRegex(pattern, singleline);
            var matchResult = regex.Match(input);
            if (matchResult.Success)
            {
                var result = new string[matchResult.Groups.Count - 1];
                for (var i = 1; i < matchResult.Groups.Count; i++)
                {
                    result[i - 1] = trim ? matchResult.Groups[i].Value.Trim() : matchResult.Groups[i].Value;
                }
                return result;
            }
            return (string[])Enumerable.Empty<string>();
        }

        /// <summary>
        /// 从字符串中解析正则表达式并提取所有匹配的字符组
        /// </summary>
        /// <param name="input">输入字符串</param>
        /// <param name="pattern">正则表达式</param>
        /// <param name="trim">是否去除首尾空格</param>
        /// <param name="singleline">是否单行模式</param>
        /// <returns>提取的字符串数组列表</returns>
        public static List<string[]> ParseStrings(string input, string pattern, bool trim = true, bool singleline = true)
        {
            var regex = GetRegex(pattern, singleline);
            var resultList = new List<string[]>();
            var matchResult = regex.Match(input);
            while (matchResult.Success)
            {
                var resultArray = new string[matchResult.Groups.Count - 1];
                for (var i = 1; i < matchResult.Groups.Count; i++)
                {
                    resultArray[i - 1] = trim ? matchResult.Groups[i].Value.Trim() : matchResult.Groups[i].Value;
                }
                resultList.Add(resultArray);
                matchResult = matchResult.NextMatch();
            }
            return resultList;
        }

        /// <summary>
        /// 从字符串中解析正则表达式并提取键值对到字典中
        /// </summary>
        /// <param name="input">输入字符串</param>
        /// <param name="pattern">正则表达式</param>
        /// <param name="keyGroup">键的匹配组索引</param>
        /// <param name="valueGroup">值的匹配组索引</param>
        /// <param name="trim">是否去除首尾空格</param>
        /// <returns>提取的字典</returns>
        public static Dictionary<string, List<string>> ParseDictList(string input, string pattern, int keyGroup = 1, int valueGroup = 2, bool trim = true)
        {
            var regex = GetRegex(pattern);
            var dict = new Dictionary<string, List<string>>();

            if (!string.IsNullOrWhiteSpace(input))
            {
                var matches = regex.Matches(input);
                foreach (Match match in matches)
                {
                    var key = GetStringFromMatch(match, keyGroup, trim);
                    var value = GetStringFromMatch(match, valueGroup, trim);
                    if (!string.IsNullOrEmpty(key) && !string.IsNullOrEmpty(value))
                    {
                        if (!dict.ContainsKey(key))
                        {
                            dict[key] = new List<string> { value };
                        }
                        else
                        {
                            dict[key].Add(value);
                        }
                    }
                }
            }

            return dict;
        }

        /// <summary>
        /// 从字符串中解析正则表达式并提取键值对到字典中
        /// </summary>
        /// <param name="input">输入字符串</param>
        /// <param name="pattern">正则表达式</param>
        /// <param name="keyGroup">键的匹配组索引</param>
        /// <param name="valueGroup">值的匹配组索引</param>
        /// <param name="trim">是否去除首尾空格</param>
        /// <returns>提取的字典</returns>
        public static xDictionary ParseDict(string input, string pattern, int keyGroup = 1, int valueGroup = 2, bool trim = true)
        {
            var regex = GetRegex(pattern);
            var dict = new xDictionary();

            if (!string.IsNullOrWhiteSpace(input))
            {
                var matches = regex.Matches(input);
                foreach (Match match in matches)
                {
                    var key = GetStringFromMatch(match, keyGroup, trim);
                    var value = GetStringFromMatch(match, valueGroup, trim);
                    if (!string.IsNullOrEmpty(key) && !string.IsNullOrEmpty(value))
                    {
                        dict[key] = value; // 如果键存在则更新值
                    }
                }
            }

            return dict;
        }

        /// <summary>
        /// 提取数字
        /// </summary>
        /// <param name="input">输入字符串</param>
        /// <returns>提取的数字</returns>
        public static double ParseNumber(string input)
        {
            if (!TryParseNumber(input, out double number))
            {
                throw new Exception("输入不包含有效数字");
            }
            return number;
        }

        /// <summary>
        /// 尝试从字符串中解析数字
        /// </summary>
        /// <param name="input">输入字符串</param>
        /// <param name="result">解析出的数字</param>
        /// <returns>是否成功</returns>
        public static bool TryParseNumber(string input, out double result)
        {
            var parsedString = Parse(input, NUMBER_PATTERN, 1, true);
            return double.TryParse(parsedString, out result);
        }

        /// <summary>
        /// 检查字符串是否匹配正则表达式
        /// </summary>
        /// <param name="input">输入字符串</param>
        /// <param name="pattern">正则表达式</param>
        /// <returns>是否匹配</returns>
        public static bool Check(string input, string pattern)
        {
            return Regex.IsMatch(input, pattern);
        }
    }
}
