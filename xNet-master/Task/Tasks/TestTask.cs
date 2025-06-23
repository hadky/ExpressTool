using System.Threading;
using xNet.Helper;

namespace xNet.Task.Tasks
{
    public class TestTask : WebTask
    {
        public override void RunWebTask()
        {
            //Logger.Default.Info("启动中");
            // throw  new RetryException("异常内容");
            Utility.StartThread(() =>
            {
                while (true)
                {
                    TaskCts.Token.ThrowIfCancellationRequested();
                    Thread.Sleep(1000);
                }
            });
            while (true)
            {
               /// Token.ThrowIfCancellationRequested();
                var i = Utility.GetRandom(1, 5);
                 Logging.Logger.Default.Info($"任务名称{ID}>>{i.ToString()}");
                Utility.Sleep(1000);

                if (i == 11) break;
            }
        }
    }
}