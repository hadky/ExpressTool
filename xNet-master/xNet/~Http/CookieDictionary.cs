using System;
using System.Collections.Generic;
using System.Text;

namespace xNet
{
    /// <summary>
    ///     HTTP cookie的集合
    /// </summary>
    public class CookieDictionary : Dictionary<string, string>
    {
        /// <summary>
        ///     初始化
        /// </summary>
        public CookieDictionary(bool isLocked = false) : base(StringComparer.OrdinalIgnoreCase)
        {
            IsLocked = isLocked;
        }

        /// <summary>
        ///     返回或设置cookie的值是否可编辑
        /// </summary>
        public bool IsLocked { get; set; }


        /// <summary>
        ///     生成Cookie字符串
        /// </summary>
        public override string ToString()
        {
            var strBuilder = new StringBuilder();

            foreach (var cookie in this)
            {
                strBuilder.AppendFormat("{0}={1}; ", cookie.Key, cookie.Value);
            }

            if (strBuilder.Length > 0)
            {
                strBuilder.Remove(strBuilder.Length - 2, 2);
            }

            return strBuilder.ToString();
        }
    }
}