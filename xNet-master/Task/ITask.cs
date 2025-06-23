using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using xNet.Exceptions;

namespace xNet.Task
{

    /// <summary>
    /// 自定义任务接口
    /// </summary>
  public  interface ITask
    {
        /// <summary>
        /// 最大重试次数
        /// </summary>
        int MaxRetry { get; set; }
        /// <summary>
        /// 任务ID
        /// </summary>
        int ID { get; set; }
        /// <summary>
        /// TOken退出检测标志
        /// </summary>
        CancellationTokenSource TaskCts { get; set; }

        int Retry { get; set; }

        void Run();

        void OnException(Exception e);

        void OnError(ErrorException e);

        void OnFinish(FinishException e);

        void OnStop(StopException e);

        bool OnRetry(RetryException e);
    }
}
