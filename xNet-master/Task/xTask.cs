using System;
using System.Threading;
using xNet.Exceptions;
using xNet.Logging;

namespace xNet.Task
{
    /// <summary>
    ///     自定义任务内容
    /// </summary>
    public abstract class XTask:ITask
    {

        /// <summary>
        ///     最大重试次数
        /// </summary>
        public int MaxRetry { get; set; }

        public int ID { get; set; }

        protected XTask()
        {
            MaxRetry = 3;
        }
 
        /// <summary>
        /// 退出标志检测
        /// </summary>
        public CancellationTokenSource TaskCts { get; set; }

        /// <summary>
        ///     重试次数
        /// </summary>
        public int Retry { get; set; } 
        public abstract void Run();

        /// <summary>
        ///     发生Task系统异常时执行
        /// </summary>
        /// <param name="e"></param>
        public virtual void OnException(Exception e)
        {
            TaskCts.Token.ThrowIfCancellationRequested();//检测退出。。。。无处不在。。
        }

        public virtual void OnError(ErrorException e)
        {
            TaskCts.Token.ThrowIfCancellationRequested();//检测退出。。。。无处不在。。
        }

        public virtual void OnFinish(FinishException e)
        {
            TaskCts.Token.ThrowIfCancellationRequested();//检测退出。。。。无处不在。。
        }

        public virtual void OnStop(StopException e)
        {
            TaskCts.Token.ThrowIfCancellationRequested();//检测退出。。。。无处不在。。
        }

        /// <summary>
        ///     是否能够重试
        /// </summary>
        /// <param name="e"></param>
        /// <returns></returns>
        public virtual bool OnRetry(RetryException e)
        {
            TaskCts.Token.ThrowIfCancellationRequested();//检测退出。。。。无处不在。。
            var flag = Retry < MaxRetry - 1;
            if (!flag)
            {
                Logger.Default.Warning("任务错误次数超过最大重试次数: {0}", MaxRetry);
            }
            return flag;
        }

        protected virtual string Format(Logger.LogLevel level, string format, params object[] objs)
        {
            return string.Format(string.Concat("ID = ", ID, " : ", format), objs);
        }

        protected virtual void Print(Logger.LogLevel level, string format, params object[] objs)
        {
            TaskCts.Token.ThrowIfCancellationRequested();//检测退出。。。。无处不在。。
            var text = Format(level, format, objs);
            if (level == Logger.LogLevel.DEBUG)
            {
                Logger.Default.Debug("{0}", text);
            }
            if (level == Logger.LogLevel.ERROR)
            {
                Logger.Default.Error("{0}", text);
            }
            if (level == Logger.LogLevel.FATAL)
            {
                Logger.Default.Fatal("{0}", text);
            }
            if (level == Logger.LogLevel.INFO)
            {
                Logger.Default.Info("{0}", text);
            }
            if (level == Logger.LogLevel.WARNNING)
            {
                Logger.Default.Warning("{0}", text);
            }
        }


    }
}