using System;
using System.Collections.Generic;
using System.Linq;

namespace Replace
{
    public static class LinqHelp
    {
        /// <summary>
		/// 对每个元素执行指定操作(只读)
		/// </summary>
		public static void ForEach<T>(this IEnumerable<T> source, Action<T> action)
        {
            foreach (var item in source)
                action(item);
        }

        /// <summary>
        /// 对每个元素执行指定操作，并返回最新的IEnumerable&lt;T&gt;(可读写)
        /// </summary>
        public static IEnumerable<T> ForEach<T>(this IEnumerable<T> source, Func<T, T> func)
        {
            var tempList = source.ToList();
            for (int i = 0; i < tempList.Count; i++)
                tempList[i] = func(tempList[i]);

            return tempList;
        }
    }
}
