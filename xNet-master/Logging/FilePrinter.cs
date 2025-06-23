using System;
using System.Collections.Generic;
using System.Threading; 
using xNet.Helper;

namespace xNet.Logging
{
    /// <summary>
    /// 文件日志者
    /// </summary>
    public partial class FilePrinters
    {
        public FilePrinters()
        {
        }

        public IPrinter DebugPrinter { get; private set; }

        public IPrinter ErrorPrinter { get; private set; }

        public IPrinter FatalPrinter { get; private set; }

        public IPrinter InfoPrinter { get; private set; }

        public IPrinter WarningPrinter { get; private set; }

        /// <summary>
        ///     添加到打印接口
        /// </summary>
        private void AppendToPrinter()
        {
            IPrinter[] debugPrinter = {Logger.DebugPrinter, DebugPrinter};
            Logger.DebugPrinter = new AggregatePrinter(debugPrinter);

            debugPrinter = new[] {Logger.ErrorPrinter, ErrorPrinter};
            Logger.ErrorPrinter = new AggregatePrinter(debugPrinter);

            debugPrinter = new[] {Logger.FatalPrinter, FatalPrinter};
            Logger.FatalPrinter = new AggregatePrinter(debugPrinter);

            debugPrinter = new[] {Logger.InfoPrinter, InfoPrinter};
            Logger.InfoPrinter = new AggregatePrinter(debugPrinter);

            debugPrinter = new[] {Logger.WarningPrinter, WarningPrinter};
            Logger.WarningPrinter = new AggregatePrinter(debugPrinter);
        }
        /// <summary>
        /// 创建文件日志
        /// </summary> 
        /// <returns></returns>
        public static void Create()
        {
            var filePrinters = new FilePrinters();
            string str = "./日志/" + DateTime.Now.ToString("yyyy年MM月dd日");//hh点
            filePrinters.DebugPrinter = new FilePrinter(str + "/信息.txt");
            filePrinters.ErrorPrinter = new FilePrinter(str + "/错误.txt");
            filePrinters.FatalPrinter = new FilePrinter(str + "/严重错误.txt");
            filePrinters.InfoPrinter = new FilePrinter(str + "/警告.txt");
            filePrinters.WarningPrinter = new FilePrinter(str + "/调试.txt");
            filePrinters.AppendToPrinter(); 
        }

    }

    public class FilePrinter : IPrinter, IDisposable
    {
        private static object LockObj;
        private Queue<string> _msgs; 
        private string _filename;
        /// <summary>
        /// 文件流对象
        /// </summary>
       // private readonly StreamWriter _streamWriter;

        static FilePrinter()
        {
            FilePrinter.LockObj = new object();
            
        }

        public FilePrinter(string filename)
        {
            this._filename = FileUtil.GetAbsPath(filename);
            _msgs = new Queue<string>();
            new Thread(work).Start();
        }

        public void Dispose()
        {
            //this._streamWriter.Close();
            //this._streamWriter.Dispose();
        }

        public void PrintLine(string msg)
        {
            lock (_msgs)
            {
                _msgs.Enqueue(msg);
            }
            
        }
        //日志文件写入线程执行的方法
        private void work()
        {
            while (true)
            {
                //判断队列中是否存在待写入的日志
                if (_msgs.Count > 0)
                {
                    string msg = null;
                    lock (_msgs)
                    {
                        msg = _msgs.Dequeue();
                    }
                    if (msg != null)
                    {
                        try
                        {
                            FileUtil.WriteFile(_filename, msg, true);
                        }
                        catch
                        {
                            Thread.Sleep(20);
                        }
                    }
                    Thread.Sleep(1);
                }
                else
                {
                    Thread.Sleep(10);
                }
            }
        }
    }
}
