using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace xNet.Commons
{
    /// <summary>
    /// 时间类
    /// </summary>
	public class TimeWatcher
    {
        /// <summary>
        /// 最后时间
        /// </summary>
		public DateTime LastTime
        {
            get;
            private set;
        }

    

        public DateTime StartTime
        {
            get;
            private set;
        }

        public TimeWatcher()
        {
            DateTime now = DateTime.Now;
            DateTime dateTime = now;
            this.LastTime = now;
            this.StartTime = dateTime; 
        }

    

        /// <summary>
        /// 最后一次请求的时间间隔
        /// </summary>
        /// <param name="update"></param>
        /// <returns></returns>
        public double GetSecFromLast(bool update = true)
        {
            double num;
            lock (this)
            {
                try
                {
                    TimeSpan now = DateTime.Now - this.LastTime;
                    num = Math.Max(now.TotalSeconds, 0);
                }
                finally
                {
                    if (update)
                    {
                        this.Update();
                    }
                }
            }
            return num;
        }

        public double GetSecFromStart()
        {
            TimeSpan now = DateTime.Now - this.StartTime;
            return Math.Max(now.TotalSeconds, 0);
        }

        public void PrintSecFromLast(string msg)
        { 
            object[] objArray = new object[] { msg, ":", this.GetSecFromLast(true), "s" }; 
        }

        public void PrintSecFromStart(string msg)
        { 
            object[] objArray = new object[] { msg, ":", this.GetSecFromStart(), "s" }; 
        }

        public void Update()
        {
            this.LastTime = DateTime.Now;
        }
    }
}
