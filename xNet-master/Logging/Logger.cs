using System;
using System.Diagnostics;
using System.Threading;
using xNet.Extensions;

namespace xNet.Logging
{
    /// <summary>
    ///     日志类
    /// </summary>
    public class Logger
    {
        #region 日志等级

        /// <summary>
        ///     日志等级
        /// </summary>
        public enum LogLevel
        {
            DEBUG,
            WARNNING,
            ERROR,
            FATAL,
            INFO,
            FORBID
        }

        #endregion
         
        public static readonly Logger Default;
        public LogLevel Level;

        static Logger()
        {
            InfoPrinter = new ConsolePrinter(ConsoleColor.Green);
            WarningPrinter = new ConsolePrinter(ConsoleColor.Yellow);
            FatalPrinter = new ConsolePrinter(ConsoleColor.DarkRed);
            DebugPrinter = new ConsolePrinter(ConsoleColor.Gray);
            ErrorPrinter = new ConsolePrinter(ConsoleColor.Red); 
            Default = new Logger();
        }

        public Logger()
        {
            Level = LogLevel.DEBUG;
        }

        public Logger(LogLevel level = 0)
        {
            Level = level;
        }

        private static string FormatException(Exception e)
        {
            var name = e.GetType().Name;
            var str = $"{name}:{e.Message}\n{e.StackTrace}".Trim();
            return str;
        }

        private static string GetMethodDescription(object obj, string method)
        {
            var str = string.Concat(GetObjectName(obj), ".", method);
            return str;
        }

        private static string GetObjectName(object obj)
        {
            return obj?.GetType().Name ?? "null";
        }

        public void Info(string fmt)
        {
            PrintLog(LogLevel.INFO, fmt);
        }


        public void Info(string fmt, params object[] param)
        {
            PrintLog(LogLevel.INFO, fmt, param);
        }

        private void PrintLog(LogLevel level, string fmt, params object[] param)
        { 
            if(fmt.IsNullOrEmpty()) return; 
            var str = fmt;
            if (param!=null && param.Length > 0)
            { 
                str = string.Format(fmt, param);
            }

            if (level >= Level)
            {
                var stackFrames = new StackTrace().GetFrames();
                if (stackFrames != null)
                {
                    var method = stackFrames[2].GetMethod();
                    var managedThreadId = Thread.CurrentThread.ManagedThreadId;
                    var str1 = DateTime.Now.SimpleHms();
                    var objArray = new object[]
                    {level, managedThreadId, string.Concat(method.Name, "@", method.Module), str1};
                    var str3 = string.Format("{0} {1} {2} - {3}", objArray);

                    var str2 = str3 + ":" + str;

                    if (ErrorPrinter != null && level == LogLevel.ERROR)
                    {
                        ErrorPrinter.PrintLine(str2);
                    }
                    if (WarningPrinter != null && level == LogLevel.WARNNING)
                    {
                        WarningPrinter.PrintLine(str2);
                    }
                    if (FatalPrinter != null && level == LogLevel.FATAL)
                    {
                        FatalPrinter.PrintLine(str2);
                    }
                    if (DebugPrinter != null && level == LogLevel.DEBUG)
                    {
                        DebugPrinter.PrintLine(str2);
                    }
                    if (InfoPrinter != null && level == LogLevel.INFO)
                    {
                        InfoPrinter.PrintLine(str2);
                    }
                }
            }
        }

        #region 打印者

        public static IPrinter InfoPrinter;
        public static IPrinter WarningPrinter;
        public static IPrinter FatalPrinter;
        public static IPrinter DebugPrinter;
        public static IPrinter ErrorPrinter;

        #endregion

        #region 打印方法

        public void Warning(string fmt)
        {
            PrintLog(LogLevel.WARNNING, fmt);
        }

        public void Warning(string fmt, params object[] param)
        {
            PrintLog(LogLevel.WARNNING, fmt, param);
        }

        public void Debug(string fmt)
        {
            PrintLog(LogLevel.DEBUG, fmt,null);
        }

        public void Debug(string fmt, params object[] param)
        {
            PrintLog(LogLevel.DEBUG, fmt, param);
        }

        public void Error(string fmt)
        {
            PrintLog(LogLevel.ERROR, fmt);
        }

        public void Error(string fmt, params object[] param)
        {
            PrintLog(LogLevel.ERROR, fmt, param);
        }

        public void Exception(Exception e, LogLevel level = 0)
        {
            object[] objArray = {FormatException(e)};
            PrintLog(level, "错误调试：{0}", objArray);
        }

        public void Fatal(string fmt)
        {
            PrintLog(LogLevel.FATAL, fmt);
        }

        public void Fatal(string fmt, params object[] param)
        {
            PrintLog(LogLevel.FATAL, fmt, param);
        }

        #endregion
    }
}