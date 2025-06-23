using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace xNet.Helper
{
    /// <summary>
    /// 核心工具方法
    /// </summary>
    public static class CoreUtility
    {
        /// <summary>
        /// 生成新的GUID
        /// </summary>
        public static string NewGuid() => Guid.NewGuid().ToString("N").ToUpper();

        /// <summary>
        /// 创建整数范围序列
        /// </summary>
        public static IEnumerable<int> Range(int count) => Range(0, count);

        /// <summary>
        /// 创建整数范围序列
        /// </summary>
        public static IEnumerable<int> Range(int start, int count)
        {
            for (int i = start; i < start + count; i++)
                yield return i;
        }

        /// <summary>
        /// 打开网址
        /// </summary>
        public static void OpenUrl(string url)
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }

        /// <summary>
        /// 列表操作：前置插入
        /// </summary>
        public static List<T> Prepend<T>(IEnumerable<T> list, params T[] items)
        {
            var newList = new List<T>(items);
            newList.AddRange(list);
            return newList;
        }

        /// <summary>
        /// 列表操作：追加元素
        /// </summary>
        public static List<T> Append<T>(IEnumerable<T> list, params T[] items)
        {
            var newList = new List<T>(list);
            newList.AddRange(items);
            return newList;
        }
    }
}