using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;

namespace xNet
{
    /// <summary>
    /// 当前正在执行Http请求的数量
    /// </summary>
    public static class HttpStatis
    {
        private static int count;
        /// <summary>
        /// 当前执行Http请求的数量
        /// </summary>
        public static int Count => count;

        /// <summary>
        /// 递增请求的数量
        /// </summary>
        public static void Add()
        {
            Interlocked.Increment(ref count);
        }
        /// <summary>
        /// 递减请求的数量
        /// </summary>
        public static void Remove()
        {
            Interlocked.Decrement(ref count);
        }
    }
}
