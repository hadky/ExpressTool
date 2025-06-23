using System;
using System.Threading;
using xNet.Exceptions;
using xNet.Logging;
using xNet.Ocrs;
using xNet.Task.Tasks;

namespace xNet.PanicBuyTask
{
    /// <summary>
    ///     抢购任务基类
    /// </summary>
    public abstract class PbTask : WebTask
    {
        #region 用于给web客户端传参的

        protected readonly string Pwd;
        protected readonly string Usr;
        protected AggOcrManager Ocrs;
      //  protected PbClient Client;
        protected PbTask(string usr, string pwd, AggOcrManager ocrs,bool isDebug = true)
        {
            Pwd = pwd;
            Usr = usr;
            Ocrs = ocrs;
            IsDebug = isDebug;
        }

        #endregion

        public bool IsDebug { get; }

        /// <summary>
        ///     是否需要等待
        /// </summary>
        /// <param name="datetime"></param>
        /// <returns></returns>
        public bool IsNeedWait(DateTime datetime)
        {
            return !IsDebug && (DateTime.Now - datetime).TotalSeconds < 0;
        }

        public override void OnError(ErrorException e)
        {
            object[] message = {e.Message};
            Print(Logger.LogLevel.DEBUG, "OnError:{0}", message);
            base.OnError(e);
        }

        public override void OnException(Exception e)
        {
            object[] message = {e.Message};
            Print(Logger.LogLevel.DEBUG, "OnException:{0}", message);
            base.OnException(e);
        }

        public override void OnFinish(FinishException e)
        {
            object[] message = {e.Message};
            Print(Logger.LogLevel.DEBUG, "OnFinish:{0}", message);
            base.OnFinish(e);
        }

        public override bool OnRetry(RetryException e)
        {
            object[] message = {e.Message};
            Print(Logger.LogLevel.DEBUG, "OnRetry:{0}", message);
            return base.OnRetry(e);
        }

        public override void OnStop(StopException e)
        {
            object[] message = {e.Message};
            Print(Logger.LogLevel.DEBUG, "OnStop:{0}", message);
            base.OnStop(e);
        }

        public void WaitTo(DateTime datetime)
        {
            while (IsNeedWait(datetime))
            {
                TaskCts.Token.ThrowIfCancellationRequested(); //检测退出。。。。无处不在。。
                Thread.Sleep(100);
            }
        }
    }
}