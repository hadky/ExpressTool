using System;
using System.Threading;

namespace xNet.Helper
{
    /// <summary>
    /// 日期时间处理工具
    /// </summary>
    public static class DateTimeHelper
    {
        /// <summary>
        /// 等待直到指定时间
        /// </summary>
        public static void WaitUntil(DateTime targetTime, Action<string> progressCallback = null)
        {
            while (DateTime.Now < targetTime)
            {
                TimeSpan remaining = targetTime - DateTime.Now;

                // 每秒更新进度（避免过度频繁调用）
                if (progressCallback != null &&
                    (int)remaining.TotalSeconds % 1 == 0)
                {
                    progressCallback.Invoke($"等待>> {remaining.Hours}小时{remaining.Minutes}分{remaining.Seconds}秒");
                }

                Thread.Sleep(100);
            }
        }

        /// <summary>
        /// 获取本周周一日期
        /// </summary>
        public static DateTime GetMondayDate(this DateTime date)
        {
            int delta = DayOfWeek.Monday - date.DayOfWeek;
            if (delta > 0) delta -= 7; // 处理周日情况
            return date.AddDays(delta).Date;
        }

        /// <summary>
        /// 计算抢购时间
        /// </summary>
        public static DateTime CalculateRushTime(
            int dayofweek = 2,
            double startHour = 10,
            double durationHours = 6)
        {
            DateTime monday = DateTime.Now.GetMondayDate();
            DateTime targetTime = monday.AddHours(startHour).AddDays(dayofweek - 1);

            // 如果当前时间已超过本周抢购时间，则返回下周时间
            return DateTime.Now > targetTime.AddHours(durationHours) ?
                targetTime.AddDays(7) :
                targetTime;
        }
    }
}