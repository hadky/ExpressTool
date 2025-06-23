using System;
using System.Net;
using System.Threading;
using System.Windows.Forms;
using xNet.Exceptions;
using xNet.Logging;

namespace xNet.Helper
{
    public class Function
    {
        public static Exception GetException(Action action, CancellationTokenSource cts = null)
        {
            try
            {
                cts?.Token.ThrowIfCancellationRequested();
                action();
            }
            catch (Exception exception2)
            {
                return exception2;
            }

            return null;
        }

        public static bool IgnoreException(Action action, int tryIfError = 0, Action<Exception> onErrorAction = null,
            bool logIfError = false, CancellationTokenSource cts = null)
        {
            for (var i = 0; i <= tryIfError; i++)
            {
                try
                {
                    cts?.Token.ThrowIfCancellationRequested();
                    action();
                    return true;
                }
                catch (Exception exception1)
                {
                    if (logIfError) Logger.Default.Debug(exception1.Message);
                    onErrorAction?.Invoke(exception1);
                }

                Thread.Sleep(25);
            }

            return false;
        }

        public static void RetryIfWebError(Action action, int time, Action<Exception> onErrorAction = null,
            bool warningIfException = true, CancellationTokenSource cts = null)
        {
            var num = 0;
            Label1:
            while (num <= time)
            {
                try
                {
                    cts?.Token.ThrowIfCancellationRequested();
                    action();
                }
                catch (Exception exception1)
                {
                    var exception = exception1;
                    if (!IsWebException(exception)) //不是web错误则跳出
                    {
                        var tag = exception is StopException || exception is FinishException ||
                                  exception is ErrorException || exception is OperationCanceledException;
                        if (warningIfException && !tag) //打印错误。。并且不是主动完成的任务
                            Logger.Default.Exception(exception, Logger.LogLevel.WARNNING);
                        throw exception;
                    }

                    if (num == time) throw exception;
                    onErrorAction?.Invoke(exception);
                    //为何这里等待一秒
                    //Thread.Sleep(1000);
                    Thread.Sleep(10);
                    goto Label0;
                }

                return;
            }

            throw new WebException("永远不可能到达此处");
            Label0:
            num++;
            goto Label1;
        }


        public static T RetryIfWebError<T>(Func<T> fn, int time, Action<Exception> onErrorAction = null,
            bool writeErr = false, CancellationTokenSource cts = null)
        {
            T t;
            var num = 0;
            Label1:
            while (num <= time)
            {
                try
                {
                    cts?.Token.ThrowIfCancellationRequested();
                    t = fn();
                }
                catch (Exception exception1)
                {
                    var exception = exception1;
                    if (!IsWebException(exception)) //不是web错误则跳出
                    {
                        var tag = exception is StopException || exception is FinishException ||
                                  exception is ErrorException || exception is OperationCanceledException;
                        if (writeErr && !tag) //打印错误。。并且不是主动完成的任务
                            Logger.Default.Exception(exception, Logger.LogLevel.WARNNING);
                        throw exception;
                    }

                    if (num == time) throw;
                    onErrorAction?.Invoke(exception);
                    goto Label0;
                }

                return t;
            }

            throw new WebException("永远不可能到达此处");
            Label0:
            Thread.Sleep(10);
            num++;
            goto Label1;
        }

        internal static bool IsStopException(Exception e)
        {
            return e is StopException || !(e is TaskException);
        }

        /// <summary>
        ///     执行action
        /// </summary>
        /// <param name="action"></param>
        /// <param name="promte">是否显示错误日志</param>
        /// <param name="exitCode">exit为0时退出程序</param>
        public static void ExitIfException(Action action, bool promte = true, int exitCode = -1)
        {
            try
            {
                action();
            }
            catch (Exception exception1)
            {
                var exception = exception1;
                //处理反射调用时抛出的异常 
                //此时的异常已经被处理过 会存在InnerException
                if (exception1.InnerException != null) exception = exception1.InnerException;
                if (promte)
                {
                    var message = exception.Message;
                    if (!(exception is TaskException)) message = string.Concat(message, "\n", exception.StackTrace);

                    MessageBox.Show(message, @"错误");
                }

                Environment.Exit(exitCode);
            }
        }

        internal static bool IsWebException(Exception e)
        {
            bool flag;
            if (e != null)
                flag = e is HttpException || e is NetException || e is WebException || e is RetryException;
            else
                flag = false;
            return flag;
        }
    }
}