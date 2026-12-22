using System;
using System.Net;
using System.Threading;
using System.Windows.Forms;
using xNet.Exceptions;
using xNet.Logging;

namespace xNet.Helper
{
    /// <summary>
    /// 常用功能方法集合，主要用于异常处理、重试机制等
    /// </summary>
    public class Function
    {
        /// <summary>
        /// 执行一个Action，捕获异常并返回异常对象，若无异常返回null
        /// </summary>
        /// <param name="action">要执行的操作</param>
        /// <param name="cts">可选的取消令牌</param>
        /// <returns>捕获到的异常或null</returns>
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

        /// <summary>
        /// 忽略异常执行Action，可指定重试次数、错误回调、是否记录日志
        /// </summary>
        /// <param name="action">要执行的操作</param>
        /// <param name="tryIfError">出错时重试次数</param>
        /// <param name="onErrorAction">出错时的回调</param>
        /// <param name="logIfError">是否记录日志</param>
        /// <param name="cts">可选的取消令牌</param>
        /// <returns>是否执行成功</returns>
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
                Thread.Sleep(25); // 每次重试间隔25ms
            }
            return false;
        }

        /// <summary>
        /// 针对Web相关异常进行重试，非Web异常直接抛出
        /// </summary>
        /// <param name="action">要执行的操作</param>
        /// <param name="time">最大重试次数</param>
        /// <param name="onErrorAction">出错时的回调</param>
        /// <param name="warningIfException">是否记录警告日志</param>
        /// <param name="cts">可选的取消令牌</param>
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
                    if (!IsWebException(exception)) // 不是Web相关异常则直接抛出
                    {
                        var tag = exception is StopException || exception is FinishException ||
                                  exception is ErrorException || exception is OperationCanceledException;
                        if (warningIfException && !tag) // 不是主动终止的异常才记录日志
                            Logger.Default.Exception(exception, Logger.LogLevel.WARNNING);
                        throw exception;
                    }
                    if (num == time) throw exception; // 达到最大重试次数仍失败则抛出
                    onErrorAction?.Invoke(exception);
                    Thread.Sleep(10); // 重试间隔10ms
                    goto Label0;
                }
                return; // 执行成功直接返回
            }
            throw new WebException("永远不可能到达此处");
            Label0:
            num++;
            goto Label1;
        }

        /// <summary>
        /// 针对Web相关异常进行重试，返回泛型结果，非Web异常直接抛出
        /// </summary>
        /// <typeparam name="T">返回值类型</typeparam>
        /// <param name="fn">要执行的函数</param>
        /// <param name="time">最大重试次数</param>
        /// <param name="onErrorAction">出错时的回调</param>
        /// <param name="writeErr">是否记录警告日志</param>
        /// <param name="cts">可选的取消令牌</param>
        /// <returns>函数执行结果</returns>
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
                    if (!IsWebException(exception)) // 不是Web相关异常则直接抛出
                    {
                        var tag = exception is StopException || exception is FinishException ||
                                  exception is ErrorException || exception is OperationCanceledException;
                        if (writeErr && !tag)
                            Logger.Default.Exception(exception, Logger.LogLevel.WARNNING);
                        throw exception;
                    }
                    if (num == time) throw; // 达到最大重试次数仍失败则抛出
                    onErrorAction?.Invoke(exception);
                    goto Label0;
                }
                return t; // 执行成功直接返回
            }
            throw new WebException("永远不可能到达此处");
            Label0:
            Thread.Sleep(10);
            num++;
            goto Label1;
        }

        /// <summary>
        /// 判断是否为StopException或非TaskException
        /// </summary>
        internal static bool IsStopException(Exception e)
        {
            return e is StopException || !(e is TaskException);
        }

        /// <summary>
        /// 执行action，捕获异常并弹窗提示，最后退出程序
        /// </summary>
        /// <param name="action">要执行的操作</param>
        /// <param name="promte">是否弹窗提示</param>
        /// <param name="exitCode">退出码</param>
        public static void ExitIfException(Action action, bool promte = true, int exitCode = -1)
        {
            try
            {
                action();
            }
            catch (Exception exception1)
            {
                var exception = exception1;
                // 处理反射调用时的InnerException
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

        /// <summary>
        /// 判断是否为Web相关异常
        /// </summary>
        /// <param name="e">异常对象</param>
        /// <returns>是否为Web相关异常</returns>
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
