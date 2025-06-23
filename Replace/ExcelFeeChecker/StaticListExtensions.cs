using System;
using System.Collections.Generic;
using System.Linq;




namespace ExpressTools.ExcelFeeChecker
{

//    // 基本遍历
//    List<ExpressInfo> expressList = GetExpressList();
//    expressList.ForEach(x => Console.WriteLine(x.快递单号));

//// 安全查找
//    var express = expressList.FindOrDefault(x => x.快递单号 == "12345", new ExpressInfo());

//    // 分页处理
//    var pagedResult = expressList.ToPagedList(1, 10);
//    Console.WriteLine($"总记录数: {pagedResult.TotalCount}, 当前页: {pagedResult.Items.Count}");

//// 去重
//    var distinctExpresses = expressList.DistinctBy(x => x.网点名称);

//    // 随机排序
//    var randomOrder = expressList.Shuffle().Take(5);

//    // 转换为字典
//    var dict = expressList.ToDictionary(x => x.快递单号);

    /// <summary>
    /// 静态列表扩展方法类
    /// </summary>
    public static class StaticListExtensions
    {
        /// <summary>
        /// 对列表中的每个元素执行指定操作
        /// </summary>
        /// <typeparam name="T">列表元素类型</typeparam>
        /// <param name="source">源列表</param>
        /// <param name="action">要执行的操作</param>
        public static void ForEach<T>(this IEnumerable<T> source, Action<T> action)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (action == null) throw new ArgumentNullException(nameof(action));

            foreach (var item in source)
            {
                action(item);
            }
        }

        /// <summary>
        /// 对列表中的每个元素执行指定操作（带索引）
        /// </summary>
        /// <typeparam name="T">列表元素类型</typeparam>
        /// <param name="source">源列表</param>
        /// <param name="action">要执行的操作(元素, 索引)</param>
        public static void ForEach<T>(this IEnumerable<T> source, Action<T, int> action)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (action == null) throw new ArgumentNullException(nameof(action));

            int index = 0;
            foreach (var item in source)
            {
                action(item, index++);
            }
        }

        /// <summary>
        /// 判断列表是否为null或空
        /// </summary>
        public static bool IsNullOrEmpty<T>(this IEnumerable<T> source)
        {
            return source == null || !source.Any();
        }

        /// <summary>
        /// 将列表转换为分页结果
        /// </summary>
        /// <typeparam name="T">列表元素类型</typeparam>
        /// <param name="source">源列表</param>
        /// <param name="pageIndex">页码(从1开始)</param>
        /// <param name="pageSize">每页大小</param>
        /// <returns>分页结果</returns>
        public static PagedList<T> ToPagedList<T>(this IEnumerable<T> source, int pageIndex, int pageSize)
        {
            if (source == null)
            {
                return new PagedList<T>(new List<T>(), 0, pageIndex, pageSize);
            }

            // 确保页码有效
            pageIndex = Math.Max(1, pageIndex);

            // 确保每页大小有效
            pageSize = Math.Max(1, pageSize);

            var totalCount = source.Count();
            var items = source.Skip((pageIndex - 1) * pageSize).Take(pageSize).ToList();

            return new PagedList<T>(items, totalCount, pageIndex, pageSize);
        }


        /// <summary>
        /// 将列表转换为HashSet
        /// </summary>
        public static HashSet<T> ToHashSet<T>(this IEnumerable<T> source)
        {
            return new HashSet<T>(source);
        }

        /// <summary>
        /// 根据条件查找元素，找不到时返回默认值
        /// </summary>
        public static T FindOrDefault<T>(this IEnumerable<T> source, Func<T, bool> predicate)
        {
            return source.FirstOrDefault(predicate);
        }

        /// <summary>
        /// 根据条件查找元素，找不到时返回指定默认值
        /// </summary>
        public static T FindOrDefault<T>(this IEnumerable<T> source, Func<T, bool> predicate, T defaultValue)
        {
            var item = source.FirstOrDefault(predicate);
            return EqualityComparer<T>.Default.Equals(item, default(T)) ? defaultValue : item;
        }

        /// <summary>
        /// 将列表转换为以指定属性为键的字典
        /// </summary>
        public static Dictionary<TKey, TValue> ToDictionary<TKey, TValue>(
            this IEnumerable<TValue> source,
            Func<TValue, TKey> keySelector)
        {
            return source.ToDictionary(keySelector, x => x);
        }

        /// <summary>
        /// 将列表转换为以指定属性为键的分组字典
        /// </summary>
        public static Dictionary<TKey, List<TValue>> ToGroupedDictionary<TKey, TValue>(
            this IEnumerable<TValue> source,
            Func<TValue, TKey> keySelector)
        {
            return source.GroupBy(keySelector).ToDictionary(g => g.Key, g => g.ToList());
        }

        /// <summary>
        /// 将列表随机排序
        /// </summary>
        public static IEnumerable<T> Shuffle<T>(this IEnumerable<T> source)
        {
            var rnd = new Random();
            return source.OrderBy(x => rnd.Next());
        }

        /// <summary>
        /// 获取列表中的最大值或默认值
        /// </summary>
        public static TResult MaxOrDefault<TSource, TResult>(
            this IEnumerable<TSource> source,
            Func<TSource, TResult> selector,
            TResult defaultValue = default)
        {
            return source.Any() ? source.Max(selector) : defaultValue;
        }

        /// <summary>
        /// 获取列表中的最小值或默认值
        /// </summary>
        public static TResult MinOrDefault<TSource, TResult>(
            this IEnumerable<TSource> source,
            Func<TSource, TResult> selector,
            TResult defaultValue = default)
        {
            return source.Any() ? source.Min(selector) : defaultValue;
        }

        /// <summary>
        /// 将列表按指定大小分块
        /// </summary>
        public static IEnumerable<IEnumerable<T>> Chunk<T>(this IEnumerable<T> source, int chunkSize)
        {
            while (source.Any())
            {
                yield return source.Take(chunkSize);
                source = source.Skip(chunkSize);
            }
        }

        /// <summary>
        /// 判断两个列表是否包含相同元素（顺序无关）
        /// </summary>
        public static bool IsEquivalentTo<T>(this IEnumerable<T> source, IEnumerable<T> target)
        {
            if (source == null && target == null) return true;
            if (source == null || target == null) return false;

            var sourceList = source.ToList();
            var targetList = target.ToList();

            if (sourceList.Count != targetList.Count) return false;

            return sourceList.All(targetList.Contains) && targetList.All(sourceList.Contains);
        }

        /// <summary>
        /// 将列表转换为逗号分隔的字符串
        /// </summary>
        public static string ToCommaSeparatedString<T>(this IEnumerable<T> source)
        {
            return string.Join(",", source);
        }

        /// <summary>
        /// 将列表转换为分隔符分隔的字符串
        /// </summary>
        public static string Join<T>(this IEnumerable<T> source, string separator)
        {
            return string.Join(separator, source);
        }

        /// <summary>
        /// 获取列表中的非重复元素（基于指定属性）
        /// </summary>
        public static IEnumerable<T> DistinctBy<T, TKey>(this IEnumerable<T> source, Func<T, TKey> keySelector)
        {
            var seenKeys = new HashSet<TKey>();
            foreach (var element in source)
            {
                if (seenKeys.Add(keySelector(element)))
                {
                    yield return element;
                }
            }
        }

        /// <summary>
        /// 分页结果类
        /// </summary>
        public class PagedList<T>
        {
            public List<T> Items { get; }
            public int TotalCount { get; }
            public int PageIndex { get; }
            public int PageSize { get; }
            public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);

            public PagedList(List<T> items, int totalCount, int pageIndex, int pageSize)
            {
                Items = items;
                TotalCount = totalCount;
                PageIndex = pageIndex;
                PageSize = pageSize;
            }
        }
    }
}