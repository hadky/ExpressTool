using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using xNet.Exceptions;
using xNet.Helper;
using xNet.Logging;

namespace xNet.Task
{
    /// <summary>
    ///     任务调度器
    /// </summary>
    public class TaskPool
    {
        /// <summary>
        ///     退出控制器
        /// </summary>
        public readonly CancellationTokenSource _cts = new CancellationTokenSource();

        private readonly object _lockObj = new object();

        /// <summary>
        ///     Task工厂
        /// </summary>
        private readonly TaskFactory _taskFactory = new TaskFactory();

        //已进入锁的任务数量
        private int _inLock;

        private Dictionary<int, Action> _othre;
        private int _outLock;

        /// <summary>
        ///     任务池
        /// </summary>
        /// <param name="maxThread">最大并发</param>
        public TaskPool(int maxThread)
        {
            IsContinue = true;
            Semaphore = new Semaphore(maxThread, maxThread);
        }

        /// <summary>
        ///     已列队数量用于编号
        /// </summary>
        private int TaskCounter { get; set; }

        /// <summary>
        ///     信号灯
        /// </summary>
        private Semaphore Semaphore { get; }

        /// <summary>
        ///     正在运行的数量
        /// </summary>
        public int RunningTaskCounter { get; protected set; }

        /// <summary>
        ///     能否继续
        /// </summary>
        private bool IsContinue { get; set; }

        public bool IsEnd { get; private set; }

        /// <summary>
        ///     启动所有任务
        /// </summary>
        /// <param name="xtasks">任务</param>
        /// <param name="time">执行次数</param>
        /// <param name="work"></param>
        public void Start(IEnumerable<ITask> xtasks, Dictionary<int, Action> othre = null)
        {
            _othre = othre;
            _inLock = 0;
            _outLock = 0;
            var enumerable = xtasks as ITask[] ?? xtasks.ToArray();
            var xTasks = xtasks as ITask[] ?? enumerable.ToArray();
            if (xTasks.Any())
            {
                IsContinue = true;
                TaskCounter = 0;
                RunningTaskCounter = 0;
                IsEnd = false;
                Utility.StartThread(() =>
                {
                    foreach (var task in enumerable)
                        if (IsContinue)
                        {
                            RunTask(task);
                            Thread.Sleep(1);
                        }
                        else
                        {
                            break;
                        }
                    while (RunningTaskCounter != 0)
                    {
                        Application.DoEvents();
                        Thread.Sleep(100);
                    }
                    IsEnd = true;
                });
                //var tasks = new System.Threading.Tasks.Task[enumerable.Count()];
                //for (int i = 0; i < enumerable.Count(); i++)
                //{
                //    var i1 = i;
                //    tasks[i] = _taskFactory.StartNew(() => { RunTask(enumerable[i1]); }, TaskCreationOptions.LongRunning);
                //    Thread.Sleep(10);
                //}
                ////foreach (var task in xtasks)
                ////{ 
                ////    _taskFactory.StartNew(() => { RunTask(task); }, TaskCreationOptions.LongRunning);
                ////}
                ////var tasks = xTasks.Select(s =>
                ////    _taskFactory.StartNew(() => { RunTask(s); }, TaskCreationOptions.LongRunning)).ToArray();
            }
        }

        public void Stop()
        {
            while (true)
            {
                IsContinue = false;
                lock (_lockObj)
                {
                    _cts.Cancel();
                }
                Thread.Sleep(1000);
                if (IsEnd) break;
            }
        }

        private void TasksEnded(System.Threading.Tasks.Task[] tasks)
        {
            IsEnd = true;
            Logger.Default.Info($"已完成所有任务");
        }

        private void RunTask(ITask xTask)
        {
            IncTask(xTask);
            //System.Threading.Tasks.Task.Factory
             
            var tasks = _taskFactory.StartNew(() =>
            {
                try
                {
                    if (_othre != null)
                        lock (this)
                        {
                            _inLock++;
                            if (_inLock % (_othre.First().Key + 1) == 0)
                            {
                                while (_inLock > _outLock + 1)
                                    //     Logger.Default.Info($"准备换号>>\t_inLock【{_inLock}】_outLock【{_outLock}】  TaskCounter【{TaskCounter}】\tRunningTaskCounter【{RunningTaskCounter}】");
                                    Thread.Sleep(1000);
                                _othre.First().Value();
                                // Logger.Default.Info($"TaskCounter{TaskCounter}\tRunningTaskCounter{RunningTaskCounter}");
                            }
                        }
                    HandleTask(xTask);
                }
                catch (Exception ex)
                {
                    Logger.Default.Warning("任务 ID = {0}, 出现异常: {1} {2}", (object) xTask.ID, (object) ex.Message,
                        (object) ex.StackTrace);
                    AssertNoException(xTask, "OnException", () => xTask.OnException(ex));
                }
                finally
                {
                    _outLock++;
                    DecTask(xTask);
                }
            }, TaskCreationOptions.LongRunning);

            //  _taskFactory.ContinueWhenAll(new []{ tasks }, TasksEnded, CancellationToken.None);
            //IncTask(xTask);
            //try
            //{
            //    if (_othre != null)
            //    {
            //        lock (this)
            //        { 
            //            _inLock++; 
            //            if (_inLock% (_othre.First().Key + 1) == 0)
            //            {
            //                while (_inLock> _outLock+1)
            //                {
            //                    Logger.Default.Info($"准备换号>>\t_inLock【{_inLock}】_outLock【{_outLock}】  TaskCounter【{TaskCounter}】\tRunningTaskCounter【{RunningTaskCounter}】");
            //                    Thread.Sleep(1000);
            //                }
            //                _othre.First().Value();
            //             // Logger.Default.Info($"TaskCounter{TaskCounter}\tRunningTaskCounter{RunningTaskCounter}");
            //            }
            //        }
            //    }


            //    if (!IsContinue) return;
            //    HandleTask(xTask); //事件绑定
            //}
            //catch (Exception e)
            //{
            //    Logger.Default.Warning("任务 ID = {0}, 出现异常: {1} {2}", xTask.ID, e.Message, e.StackTrace);
            //    AssertNoException(xTask, "OnException", () => xTask.OnException(e));
            //}
            //finally
            //{
            //     _outLock++;
            //    DecTask(xTask); //信号减一
            //}
        }

        private void HandleTask(ITask task)
        {
            var num = 1;

            while (true)
            {
                try
                {
                    task.Retry = num;
                    Logger.Default.Debug($"任务:{task.ID}\t第{task.Retry}次\t开始运行");
                    task.Run();
                }
                catch (ErrorException e)
                {
                    AssertNoException(task, "ErrorException", () => task.OnError(e));
                }
                catch (FinishException e)
                {
                    AssertNoException(task, "FinishException", () => task.OnFinish(e));
                }

                catch (StopException)
                {
                    Logger.Default.Debug("任务 ID = {0} 已停止", task.ID);
                    IsContinue = false;
                }
                catch (RetryException e)
                {
                    var e3 = e;
                    var isContinue = false;
                    AssertNoException(task, "重试", () => isContinue = task.OnRetry(e3));
                    if (isContinue)
                        goto 继续;
                }
                catch (OperationCanceledException e)
                {
                    Logger.Default.Debug("任务 ID = {0} 手工停止", task.ID);
                }
                catch (AggregateException e)
                {
                    e.Handle(err => err is OperationCanceledException);
                }
                catch (Exception e)
                {
                    AssertNoException(task, "Exception", () => task.OnException(e));
                }
                break;
                继续:
                num++;
            }
        }

        /// <summary>
        ///     是否没有错误了。。如果老出错。。调度器就会停止添加新的线程
        /// </summary>
        /// <param name="task"></param>
        /// <param name="method"></param>
        /// <param name="action"></param>
        private void AssertNoException(ITask task, string method, Action action)
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                Logger.Default.Exception(e, Logger.LogLevel.FATAL);
                Logger.Default.Fatal("任务 ID = {0}, 不应该在 {1} 时出现异常，调度器将会停止运行以后的任务", task.ID, method);
                IsContinue = false;
            }
        }

        #region 信号控制 

        /// <summary>
        ///     任务加一
        /// </summary>
        /// <param name="xTask"></param>
        private void IncTask(ITask xTask)
        {
            lock (_lockObj)
            {
                xTask.ID = ++TaskCounter;
                xTask.TaskCts = _cts;
                RunningTaskCounter++;
            }
            Semaphore.WaitOne(); //等待信号
        }

        /// <summary>
        ///     任务减一
        /// </summary>
        /// <param name="xTask"></param>
        private void DecTask(ITask xTask)
        {
            Semaphore.Release(); //收到信号
            lock (_lockObj)
            {
                RunningTaskCounter--;
            }
        }

        #endregion
    }
}