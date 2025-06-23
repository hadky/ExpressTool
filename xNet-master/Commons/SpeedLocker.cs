using System;
using System.Threading;

namespace xNet.Commons
{
    public class SpeedLocker
    {
        private readonly TimeWatcher watcher = new TimeWatcher();

        public SpeedLocker(int ms)
        {
            MiliSecond = ms;
        }

        public int MiliSecond { get; set; }

        /// <summary>
        /// 锁住执行任务
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="action"></param>
        /// <param name="waitFinish"></param>
        /// <returns></returns>
        public T Do<T>(Func<T> action, bool waitFinish = false)
        {
            T t;
            lock (this)
            {
                double miliSecond = MiliSecond - watcher.GetSecFromLast(true) * 1000;
                if (miliSecond > 0)
                {
                    Thread.Sleep((int)miliSecond);
                }
                if (waitFinish)
                {
                    try
                    {
                        t = action();
                        return t;
                    }
                    finally
                    {
                        watcher.Update();
                    }
                }
            }
            if (waitFinish)
            {
                throw new Exception("永远不会被调用");
            }
            t = action();
            return t;
        }

        public void Do(Action action, bool waitFinish = false)
        {
            Do(() => {
                action(); return 1;
            }, waitFinish);
        }
    }
}
