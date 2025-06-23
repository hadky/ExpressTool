using System;
using System.Threading;
using xNet.Extensions;
using xNet.Logging;

namespace xNet.Helper
{
    public static class DateTimeHelper
    {
        #region 校准时间

        /// <summary>
        ///     校准时间
        /// </summary>
        public static void AdjustTime(string headUrl = "")
        {
            if (!WinApi.IsAdministrator())
            {
                throw new Exception("时间校准: 请以超级管理员权限打开程序");
            }
            try
            {
                DateTime dateTime; 
                if (headUrl.IsNullOrEmpty())
                {
                    dateTime = GetTimeFromServer();
                }
                else
                {
                    dateTime = GetTimeServerHead(headUrl);
                }
                dateTime = dateTime.AddMilliseconds(500);
                var tag = WinApi.SetLocalTime(dateTime);

                Logger.Default.Info("当前时间：" + dateTime.DateTimeToString());
                var nowTs = new TimeSpan(DateTime.Now.Ticks);
                var oldTs = new TimeSpan(dateTime.Ticks);
                var ts = nowTs.Subtract(oldTs).Duration().TotalMilliseconds;
                if (!tag || ts > 2000)
                {
                    dateTime = GetTimeFromServer();
                    Utility.Start("cmd.exe", " /c date " + dateTime.ToString("yyyy - MM - dd"));
                    Utility.Start("cmd.exe", " /c time " + dateTime.ToString("HH:mm:ss"));
                }
            }
            catch (Exception ex)
            {
                Logger.Default.Error("时间校准：" + ex.Message + ex.StackTrace);
            }
        }

        /// <summary>
        ///     获取服务器时间
        /// </summary>
        /// <returns></returns>
        private static DateTime GetTimeFromServer()
        {
            DateTime dateTime;
            var now = DateTime.Now;
            Exception exception = null;
            Logger.Default.Info("从小米服务器获取时间", new object[0]);
            exception = Function.GetException(() => now = GetTimeFromXiaoMiServer());
              if (exception != null)
            {
                object[] message = {exception.Message};
                Logger.Default.Warning("从小米服务器获取时间失败:{0}", message);
                Logger.Default.Info("从百度服务器获取时间", new object[0]);
                exception = Function.GetException(() => now = GetTimeServerHead("http://www.baidu.com"));
                if (exception != null)
                {
                    message = new object[] {exception.Message};
                    Logger.Default.Warning("从百度服务器获取时间失败:{0}", message);
                    Logger.Default.Info("从新浪服务器获取时间", new object[0]);
                    exception = Function.GetException(() => now = GetTimeServerHead("http://www.sina.com.cn/"));
                    if (exception != null)
                    {
                        message = new object[] {exception.Message};
                        Logger.Default.Warning("从新浪服务器获取时间失败:{0}", message);
                        throw new Exception("获取时间失败");
                    }
                    dateTime = now;
                }
                else
                {
                    dateTime = now;
                }
            }
            else
            {
                dateTime = now;
            }
            return dateTime;
        }

        /// <summary>
        ///     取对应服务器时间
        /// </summary>
        /// <returns></returns>
        public static DateTime GetTimeServerHead(string url)
        {
            using (var request = new HttpRequest())
            {
                var response = request.Raw(HttpMethod.HEAD, url);
                DateTime dateTime;
                DateTime.TryParse(response["Date"], out dateTime);
                return dateTime;
            }
        }

        /// <summary>
        ///     取小米服务器时间
        /// </summary>
        /// <returns></returns>
        private static DateTime GetTimeFromXiaoMiServer()
        {
            using (var request = new HttpRequest())
            {
                var response = request.Get("http://tptm.hd.mi.com/gettimestamp").ToString();
                var str = Parser.Parse(response, "(-?([1-9]\\d*\\.\\d*|0\\.\\d*[1-9]\\d*|0?\\.0+|0|\\d+))",
                    0, true);
                var num = long.Parse(str);

                var datetime = ConvertUnixStampToDateTime(1000*num);

                return datetime;
            }
        }

        /// <summary>
        ///     转换UnixStime到DateTime
        /// </summary>
        /// <param name="ms"></param>
        /// <returns></returns>
        public static DateTime ConvertUnixStampToDateTime(long ms)
        {
            var localTime = TimeZone.CurrentTimeZone.ToLocalTime(new DateTime(1970, 1, 1));
            return localTime.AddMilliseconds(ms);
        }

        public static string GetTimeStr()
        {
            var now = DateTime.Now;
            var str = now.ToString().Replace(":", "_").Replace("/", "-");
            return str;
        }

        public static string GetTimeStr(DateTime time)
        {
            var str = time.ToString().Replace(":", "_").Replace("/", "-");
            return str;
        }

        #endregion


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