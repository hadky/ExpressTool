using Newtonsoft.Json;
using System;

namespace xNet.Helper
{
    /// <summary>
    /// JSON处理工具
    /// </summary>
    public static class JsonHelper
    {
        /// <summary>
        /// 反序列化JSON
        /// </summary>
        public static T Deserialize<T>(string json, bool cleanParentheses = true)
        {
            try
            {
                if (cleanParentheses && json.Contains("(") && json.Contains(")"))
                {
                    int start = json.IndexOf('(') + 1;
                    int end = json.LastIndexOf(')');
                    if (end > start)
                    {
                        json = json.Substring(start, end - start);
                    }
                }
                return JsonConvert.DeserializeObject<T>(json);
            }
            catch
            {
                return default;
            }
        }
    }
}