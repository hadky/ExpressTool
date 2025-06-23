using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;

namespace xNet.Helper
{
    /// <summary>
    /// 网络相关工具
    /// </summary>
    public static class NetworkHelper
    {
        /// <summary>
        /// IP地址转无符号整数
        /// </summary>
        public static uint IPToUint(string ip)
        {
            var parts = ip.Split('.');
            if (parts.Length != 4)
                throw new FormatException("无效的IP地址格式");

            return (uint.Parse(parts[0]) << 24) |
                   (uint.Parse(parts[1]) << 16) |
                   (uint.Parse(parts[2]) << 8) |
                   uint.Parse(parts[3]);
        }

        /// <summary>
        /// 无符号整数转IP地址
        /// </summary>
        public static string UintToIP(uint ipValue)
        {
            return $"{(ipValue >> 24) & 0xFF}.{(ipValue >> 16) & 0xFF}.{(ipValue >> 8) & 0xFF}.{ipValue & 0xFF}";
        }

        /// <summary>
        /// 补全URL
        /// </summary>
        public static string GetFullUrl(string relativeUrl, Uri baseUri)
        {
            if (relativeUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                relativeUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                return relativeUrl;
            }
            return new Uri(baseUri, relativeUrl).AbsoluteUri;
        }

        /// <summary>
        /// 验证手机号格式
        /// </summary>
        public static bool IsValidPhoneNumber(string phone)
        {
            // 长度验证
            if (phone?.Length != 11) return false;

            // 数字验证
            if (phone.Any(c => !char.IsDigit(c))) return false;

            // 首位验证
            return phone.StartsWith("1");
        }
    }
}