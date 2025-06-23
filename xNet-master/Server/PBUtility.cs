using System;
using xEngine;
using xNet.Cache;
using xNet.Helper;
using xNet.Logging;

namespace xNet.Server
{
    public class PBUtility
    {
        public static void AppendFileLog()
        {
            var now = DateTime.Now;
            var logDirectory = string.Concat("./data/日志/", now.ToString("yyyy年MM月dd日"), "/");

            // Create printers for different log levels
            IPrinter infoFilePrinter = new FilePrinter(string.Concat(logDirectory, "/信息.txt"));
            IPrinter errorPrinter = new FilePrinter(string.Concat(logDirectory, "/错误.txt"));
            IPrinter fatalPrinter = new FilePrinter(string.Concat(logDirectory, "/严重错误.txt"));
            IPrinter warningPrinter = new FilePrinter(string.Concat(logDirectory, "/警告.txt"));
            IPrinter debugPrinter = new FilePrinter(string.Concat(logDirectory, "/调试.txt"));

            // Combine existing printers with new file printers
            Logger.InfoPrinter = new AggregatePrinter(new[] { Logger.InfoPrinter, infoFilePrinter });
            Logger.ErrorPrinter = new AggregatePrinter(new[] { Logger.ErrorPrinter, errorPrinter });
            Logger.FatalPrinter = new AggregatePrinter(new[] { Logger.FatalPrinter, fatalPrinter });
            Logger.WarningPrinter = new AggregatePrinter(new[] { Logger.WarningPrinter, warningPrinter });
            Logger.DebugPrinter = new AggregatePrinter(new[] { Logger.DebugPrinter, debugPrinter });
        }

        /// <summary>
        ///     执行CMD参数
        /// </summary>
        /// <param name="args">传入的参数</param>
        /// <param name="proj">当前运行的软件项目</param>
        /// <param name="updateurl">更新的URL前辍</param>
        /// <param name="defaultAction">默认执行的一些动作。。比如取ADSL信息。。打码之类的初始化动作</param>
        /// <param name="cds">支持的方法集</param>
        public static void DispatchCommands(string[] args, string proj, string updateurl, Action<string[]> defaultAction,
            params CommandParser.ICommandDescriptor[] cds)
        {
            ConsoleControl.ShowandClose("日志实时显示窗口" + Environment.TickCount, true);
            Logger.Default.Info("开始校准时间");
            DateTimeHelper.AdjustTime();
            Logger.Default.Info("时间校准完成");
          //  AppendFileLog(); //添加日志文件Log
            FileUtil.TryDelete("./CrackCaptcha.log");
            FileUtil.TryDelete("./dama.log");
            Utility.ExtractResource(); //下载关健DLL   
            if (args.Length != 1 || args[0] != "test")
            {
                OssUpdateHelp.CreateInstance(proj, updateurl).Update(); //更新得资源释放完成后才能进行 
                OssUpdateHelp.Instance.RunUpdateDaemonThread();
            }
            PersistentCache.Instance.EnableWrite = true;
            CommandParser.DispatchCommands(args, defaultAction, cds); //根据参数执行任务 
            //  Environment.Exit(0); //执行后退出？
        }
    }
}