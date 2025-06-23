using System;
using xNet.Exceptions;
using xNet.Helper;
using xNet.Logging;

namespace xNet.Task.Tasks
{
    /// <inheritdoc />
    /// <summary>
    ///     Web任务集
    /// </summary>
    public abstract class WebTask : XTask
    {
        public override void Run()
        {
            var exception = Function.GetException(RunWebTask);
            if (exception != null && Function.IsWebException(exception))
            {
               // Logger.Default.Debug("网络错误: {0}", exception.Message);
                throw new RetryException("发生异常需要重试");
            } 
            if (exception != null && !(exception is TaskException) && !(exception is OperationCanceledException))
            {
                Logger.Default.Warning("任务出现错误:{0}\n{1}", exception.Message, exception.StackTrace);
            }
            if (exception != null)
            {
                throw exception;
            }
        }

        public abstract void RunWebTask();
    }
}