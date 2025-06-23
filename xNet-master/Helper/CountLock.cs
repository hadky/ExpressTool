using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;

namespace xNet.Helper
{
    /// <summary>
    /// 并发锁--
    /// </summary>
    public class CountLock
    {
        private Semaphore semaphore;
        /// <summary>
        ///     可并发的数量
        /// </summary>
        private readonly int _maxCount;

        /// <summary>
        ///     当前运行的数量
        /// </summary>
        private int _runingCoung;

        public CountLock(int maxCount)
        {
            semaphore = new Semaphore(maxCount, maxCount);
            _maxCount = maxCount;
        }

        public T Do<T>(Func<T> f)
        {
            semaphore.WaitOne();
            try
            {

                //Interlocked.Increment(ref _runingCoung);
                //got = true;
                return f();
            }
            finally
            {
                semaphore.Release();
                //Interlocked.Decrement(ref _runingCoung);
            }
        }

        public void Do(Action f, int waitTime = 10)
        {
            Do(() =>
            {
                f();
                Thread.Sleep(waitTime);
                return 1;
            });
        }

        public void AsyncDo(Action f)
        {
            Utility.StartThread(() =>
            {
                try
                {
                    semaphore.WaitOne();
                    f();
                }
                finally
                {
                    semaphore.Release();
                }

            });
        }
    }
}
