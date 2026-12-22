using System;
using System.Collections.Generic;
using System.Linq;

namespace xNet.Helper
{
    /// <summary>
    /// 网络相关工具类，提供IP地址和URL的转换与验证功能。
    /// </summary>
    public static class NetworkHelper
    {
        /// <summary>
        /// 将IPv4地址字符串转换为无符号整数。
        /// </summary>
        /// <param name="ip">IPv4地址字符串，例如 "192.168.1.1"</param>
        /// <returns>转换后的无符号整数表示的IP地址</returns>
        /// <exception cref="FormatException">如果IP地址格式无效</exception>
        public static uint IPToUint(string ip)
        {
            // 将IP地址按点分割成四个部分
            var parts = ip.Split('.');
            // 检查是否有四个部分
            if (parts.Length != 4)
                throw new FormatException("无效的IP地址格式");

            // 将每个部分转换为无符号整数并组合成一个32位整数
            return (uint.Parse(parts[0]) << 24) |    // 第一部分（最高位）
                   (uint.Parse(parts[1]) << 16) |    // 第二部分
                   (uint.Parse(parts[2]) << 8) |     // 第三部分
                   uint.Parse(parts[3]);              // 第四部分（最低位）
        }

        /// <summary>
        /// 将无符号整数转换为IPv4地址字符串。
        /// </summary>
        /// <param name="ipValue">无符号整数表示的IP地址</param>
        /// <returns>转换后的IPv4地址字符串</returns>
        public static string UintToIP(uint ipValue)
        {
            // 将无符号整数的各个字节提取出来并格式化为IP地址字符串
            return $"{(ipValue >> 24) & 0xFF}.{(ipValue >> 16) & 0xFF}.{(ipValue >> 8) & 0xFF}.{ipValue & 0xFF}";
        }

        /// <summary>
        /// 补全相对URL为绝对URL。
        /// </summary>
        /// <param name="relativeUrl">相对URL字符串</param>
        /// <param name="baseUri">基础URI，用于构建绝对URL</param>
        /// <returns>补全后的绝对URL</returns>
        public static string GetFullUrl(string relativeUrl, Uri baseUri)
        {
            // 如果相对URL已经是绝对URL，则直接返回
            if (relativeUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                relativeUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                return relativeUrl;
            }
            // 使用基础URI构建绝对URL并返回
            return new Uri(baseUri, relativeUrl).AbsoluteUri;
        }

        /// <summary>
        /// 验证手机号格式是否有效。
        /// </summary>
        /// <param name="phone">待验证的手机号字符串</param>
        /// <returns>如果手机号格式有效则返回true，否则返回false</returns>
        public static bool IsValidPhoneNumber(string phone)
        {
            // 长度验证：手机号必须为11位
            if (phone?.Length != 11) return false;

            // 数字验证：手机号必须全为数字
            if (phone.Any(c => !char.IsDigit(c))) return false;

            // 首位验证：手机号必须以'1'开头
            return phone.StartsWith("1");
        }
    }
}
