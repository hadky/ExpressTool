using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace ExpressTools.helper
{
    public static class AppHelpers
    {
        public static decimal ParseDecimal(object value)
        {
            if (value == null || value == DBNull.Value)
                return 0m;

            switch (value)
            {
                case decimal dec:
                    return dec;
                case double dbl:
                    if (double.IsNaN(dbl) || double.IsInfinity(dbl)) return 0m;
                    return Convert.ToDecimal(dbl);
                case float flt:
                    if (float.IsNaN(flt) || float.IsInfinity(flt)) return 0m;
                    return Convert.ToDecimal(flt);
                case int i:
                    return i;
                case long l:
                    return l;
                case short s:
                    return s;
                case byte b:
                    return b;
                default:
                    return ToDecimalSafe(value.ToString());
            }
        }

        public static decimal ToDecimalSafe(this string str)
        {
            if (string.IsNullOrWhiteSpace(str))
                return 0m;

            var trimmed = str.Trim()
                .TrimStart('¥', '￥', '$')
                .Replace(",", string.Empty)
                .Replace("，", string.Empty)
                .Trim();

            if (trimmed.EndsWith("元", StringComparison.Ordinal))
                trimmed = trimmed.Substring(0, trimmed.Length - 1).Trim();
            else if (trimmed.EndsWith("kg", StringComparison.OrdinalIgnoreCase))
                trimmed = trimmed.Substring(0, trimmed.Length - 2).Trim();

            if (decimal.TryParse(trimmed, NumberStyles.Any, CultureInfo.InvariantCulture, out var result))
                return result;

            if (decimal.TryParse(trimmed, NumberStyles.Any, CultureInfo.CurrentCulture, out result))
                return result;

            return 0m;
        }

        public static decimal ToDecimal(this string str)
        {
            return ToDecimalSafe(str);
        }

        public static string NormalizeRegion(string region)
        {
            if (string.IsNullOrWhiteSpace(region))
                return string.Empty;

            return region
                .Trim()
                .Replace("特别行政区", "")
                .Replace("自治区", "")
                .Replace("维吾尔", "")
                .Replace("壮族", "")
                .Replace("回族", "")
                .Replace("省", "")
                .Replace("市", "")
                .Trim();
        }

        public static bool TryDeleteFile(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return false;

            try
            {
                if (File.Exists(path))
                {
                    File.SetAttributes(path, FileAttributes.Normal);
                    File.Delete(path);
                }
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static void AppendErrorLog(string context, Exception ex)
        {
            try
            {
                var logDir = Path.Combine(AppContext.BaseDirectory, "logs");
                Directory.CreateDirectory(logDir);
                var logFile = Path.Combine(logDir, $"error_{DateTime.Now:yyyyMMdd}.log");
                var content = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {context}{Environment.NewLine}{ex}{Environment.NewLine}{new string('-', 60)}{Environment.NewLine}";
                File.AppendAllText(logFile, content, Encoding.UTF8);
            }
            catch
            {
                // 日志写入失败不应引发二次异常
            }
        }
    }

    /// <summary>
    /// 轻量零依赖 UTF-8 INI 读写工具，兼容 [Section] 与 Key = Value 格式
    /// </summary>
    public static class IniFileHelper
    {
        public static Dictionary<string, Dictionary<string, string>> Read(string path)
        {
            var result = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                return result;

            Dictionary<string, string> currentSection = null;
            foreach (var rawLine in File.ReadLines(path, Encoding.UTF8))
            {
                var line = rawLine.Trim();
                if (string.IsNullOrEmpty(line) || line.StartsWith(';') || line.StartsWith('#'))
                    continue;

                if (line.StartsWith('[') && line.EndsWith(']'))
                {
                    var sectionName = line.Substring(1, line.Length - 2).Trim();
                    if (!result.TryGetValue(sectionName, out currentSection))
                    {
                        currentSection = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                        result[sectionName] = currentSection;
                    }
                    continue;
                }

                var eqIndex = line.IndexOf('=');
                if (eqIndex <= 0)
                    continue;

                if (currentSection == null)
                {
                    if (!result.TryGetValue(string.Empty, out currentSection))
                    {
                        currentSection = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                        result[string.Empty] = currentSection;
                    }
                }

                var key = line.Substring(0, eqIndex).Trim();
                var value = line.Substring(eqIndex + 1).Trim();
                currentSection[key] = value;
            }

            return result;
        }

        public static void Write(string path, Dictionary<string, Dictionary<string, string>> data)
        {
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            var sb = new StringBuilder();
            var firstSection = true;
            foreach (var section in data)
            {
                if (!firstSection)
                    sb.AppendLine();
                firstSection = false;

                sb.Append('[').Append(section.Key).AppendLine("]");
                foreach (var kv in section.Value)
                {
                    sb.Append(kv.Key).Append(" = ").AppendLine(kv.Value);
                }
            }

            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        }
    }
}
