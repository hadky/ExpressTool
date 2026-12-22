using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace xNet.Helper
{
    /// <summary>
    /// 字符串处理工具
    /// </summary>
    public static class StringHelper
    {
        /// <summary>
        /// 用特殊字符替换字符串中间部分
        /// </summary>
        public static string MaskSensitiveInfo(
            string input,
            int visiblePrefix = 4,
            int visibleSuffix = 4,
            char maskChar = '*')
        {
            if (string.IsNullOrEmpty(input))
                return input;

            if (input.Length <= visiblePrefix + visibleSuffix)
                return new string(maskChar, input.Length); // 全部隐藏

            // 计算需要替换的部分
            int maskLength = input.Length - visiblePrefix - visibleSuffix;
            string maskedPart = new string(maskChar, maskLength);

            return string.Concat(
                input.Substring(0, visiblePrefix),
                maskedPart,
                input.Substring(input.Length - visibleSuffix)
            );
        }

        /// <summary>
        /// 检查字符串是否包含列表中的任意元素
        /// </summary>
        public static bool ContainsAny(
            this string source,
            IEnumerable<string> values,
            StringComparison comparison = StringComparison.Ordinal)
        {
            if (source == null) return false;
            return values.Any(value => source.IndexOf(value, comparison) >= 0);
        }

        /// <summary>
        /// 检查字符串是否为列表中的任意元素
        /// </summary>
        public static bool IsAny(
            this string source,
            IEnumerable<string> values,
            bool ignoreCase = false)
        {
            if (source == null) return false;

            if (ignoreCase)
            {
                source = source.ToLower();
                values = values.Select(v => v.ToLower());
            }
            return values.Contains(source);
        }

        /// <summary>
        /// 检查数组中是否有空或空白字符串
        /// </summary>
        public static bool HasEmpty(params string[] values) =>
            values.Any(string.IsNullOrWhiteSpace);

 
       
        /// <summary>
        /// 将数字转换为中文大写金额
        /// </summary>
        public static string ToChineseCurrency(decimal amount, int type = 1)
        {
            string capValue = amount.ToString("F4"); // 保留4位小数
            string integerPart = capValue.Split('.')[0];
            string decimalPart = capValue.Split('.')[1].Substring(0, 4); // 取4位小数

            // 定义大写字符集
            string dxsz = type == 1 ?
                "零壹贰叁肆伍陆柒捌玖" : "零一二三四五六七八九";
            string dxdw = type == 1 ?
                "毫厘分角元拾佰仟萬拾佰仟亿拾佰仟萬亿兆拾佰仟萬亿兆垓" :
                "毫厘分角元十百千万十百千亿十万千万兆十百千万亿京十百千万亿兆垓";
            string scdw = type == 1 ?
                "元拾佰仟萬亿兆垓" : "元十百千万亿京兆垓";

            // 处理整数部分
            string result = ConvertToUppercase(integerPart, dxsz, dxdw, scdw, type);

            // 处理小数部分
            if (decimalPart != "0000")
            {
                result += ConvertToUppercase(decimalPart, dxsz, dxdw.Substring(0, 4), scdw, type)
                    .Replace("元", "")
                    .Replace("毫厘分角", "");
            }

            return result;
        }

        /// <summary>
        /// 辅助方法：数字转大写
        /// </summary>
        private static string ConvertToUppercase(
            string number,
            string dxsz,
            string dxdw,
            string scdw,
            int type)
        {
            string currCap = "";
            string capResult = "";
            int prevChar = -1;
            int posIndex = 0;

            for (int i = number.Length - 1; i >= 0; i--)
            {
                int currChar = number[i] - '0';
                if (posIndex >= dxdw.Length) break;

                if (currChar != 0)
                {
                    currCap = dxsz[currChar].ToString() + dxdw[posIndex];
                }
                else
                {
                    // 处理特殊单位位置
                    switch (posIndex)
                    {
                        case 4: currCap = "元"; break;
                        case 8: currCap = type == 1 ? "萬" : "万"; break;
                        case 12: currCap = "亿"; break;
                        case 17: currCap = "兆"; break;
                        default:
                            if (prevChar != 0) currCap = "零";
                            break;
                    }
                }

                // 结果处理
                if (!string.IsNullOrEmpty(capResult))
                {
                    char resultUnit = capResult[0];
                    if (scdw.Contains(resultUnit) && scdw.IndexOf(dxdw[posIndex]) > scdw.IndexOf(resultUnit))
                    {
                        capResult = capResult.Substring(1);
                    }
                }

                capResult = currCap + capResult;
                prevChar = currChar;
                posIndex++;
            }

            return capResult;
        }
    }
}
