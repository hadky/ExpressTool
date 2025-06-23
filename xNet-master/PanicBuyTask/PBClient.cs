using System;
using System.Threading;
using System.Web.Configuration;
using System.Windows.Forms;
using xNet.Commons;
using xNet.Helper;
using xNet.Logging;
using xNet.Ocrs;
using xNet.ProxyProvider;

namespace xNet.PanicBuyTask
{
    public abstract class PbClient
    {
        #region 参数

        /// <summary>
        ///     Task委托泛型
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="para"></param>
        public delegate void TaskDelegate<T>(T para);
        /// <summary>
        ///     任务消息委托
        /// </summary>
        public TaskDelegate<string> TaskMsghandler;
        /// <summary>
        ///     任务状态委托
        /// </summary>
        public TaskDelegate<string> TaskStatus;




        /// <summary>
        ///     设置状态
        /// </summary>
        /// <param name="msg"></param>
        public void SetStatshandler(string msg)
        {
            CLientCts.Token.ThrowIfCancellationRequested();//检测退出。。。。无处不在。。
            TaskStatus?.Invoke(msg);
        }

        /// <summary>
        ///     设置消息
        /// </summary>
        /// <param name="msg"></param>
        public void SetMsghandler(string msg)
        {
            CLientCts.Token.ThrowIfCancellationRequested();//检测退出。。。。无处不在。。
            TaskMsghandler?.Invoke(msg);
        }

        /// <summary>
        /// 退出检测标志
        /// </summary>
        public CancellationTokenSource CLientCts { get; set; }

        public bool IsDebug { set; get; }

        /// <summary>
        ///     密码
        /// </summary>
        public string Pwd { get; protected set; }

        /// <summary>
        ///     用户名
        /// </summary>
        public string Usr { get; protected set; }

        /// <summary>
        ///     代理驱动类
        /// </summary>
        public AggProxyManager AggProxyManager { get; protected set; }

        /// <summary>
        ///     本地+云打码
        /// </summary>
        public AggOcrManager AggOcrLocal { get; set; }

        /// <summary>
        ///     在线打码,这个需要在初始里构造
        /// </summary>
        public AggOcrManager AggOcrOnLine { get; set; }

        /// <summary>
        ///     信息盒子
        /// </summary>
        public InfoBox Box { get; protected set; }

        /// <summary>
        ///     网络客户端
        /// </summary>
        public HttpRequest Client { get; protected set; }


        protected string CookieKey { get;   set; }
        #endregion

        protected PbClient(string usr="",string pwd="", AggOcrManager ocrs=null ,bool isdebug =false)
        {
            Usr = usr;
            Pwd = pwd;
            AggOcrOnLine = ocrs;
            IsDebug = isdebug;
        }

        public DataGridViewRow Row;

        /// <summary>
        ///     重置客户端
        /// </summary>
        public void ResetClient()
        {
            Client.CookieManager = new CookieManager();
        }

        /// <summary>
        ///     使用在线打码
        /// </summary>
        /// <param name="url">图像URl</param>
        /// <returns></returns>
        public TskState DoOcr2(string url)
        {
            return AggOcrOnLine?.DoOcr(Client.Get(url).ToBytes());
        }

        /// <summary>
        ///     使用本地打码
        /// </summary>
        /// <param name="url">图像URl</param>
        /// <returns></returns>
        public TskState DoOcr1(string url)
        {
            return AggOcrLocal?.DoOcr(Client.Get(url).ToBytes());
        }

        /// <summary>
        ///     登录错误时触发的动作
        /// </summary>
        /// <param name="e"></param>
        public virtual void OnLoginError(Exception e)
        {
            Logger.Default.Debug("登陆失败,USR = {0}, 重新登录:{1} ", Usr, e.Message);
            Thread.Sleep(1000);
            Client.CookieManager = new CookieManager();
            SwitchProxy();//切换代理
        }

        private ProxyClient TryGetWebProxy()
        {
            ProxyClient webProxy = null;
            if (AggProxyManager != null)
            {
                Function.RetryIfWebError(() => webProxy = AggProxyManager.GetOneProxy(), 1000, (Exception e) =>
                {
                    Logger.Default.Warning("获取代理失败，休息5s");
                    Thread.Sleep(5000);
                }, true);
            }
            return webProxy;
        }


        /// <summary>
        ///     切换代理，这个类里估计都得做为
        /// </summary>
        public void SwitchProxy()
        {
            //取得客户端的有没有使用代理

            var webProxy = Client.Proxy == null;
            var webProxy1 = TryGetWebProxy();
            if (webProxy1 != null)
            {
                Client.Proxy = webProxy1;
                Logger.Default.Info(!webProxy ? "{0} 切换代理: {1}" : "{0} 设置代理: {1}", Usr, webProxy1.ToString());
                Box["代理"] = webProxy1.ToString();
            }
        }

        /// <summary>
        ///     是否登录成功
        /// </summary>
        /// <returns></returns>
        public abstract bool IsLogin();

        /// <summary>
        ///     登录动作
        /// </summary>
        public abstract void Login();
        /// <summary>
        ///     登录动作
        /// </summary>
        public LoginStatus LoginStatus;

        /// <summary>
        ///     登录
        /// </summary>
        /// <param name="time"></param>
        public virtual void TryLogin(int time)
        {
            StateChange("开始登录");
            if (!IsLogin())
            {
                Function.RetryIfWebError(() =>
                {
                    if (Client.Proxy == null)
                    {
                        SwitchProxy();   //设置代理
                    }
                    Login();
                }, time, OnLoginError, true);
                StateChange(LoginStatus == LoginStatus.LoginInited ? "TryLogin:登录成功" : "TryLogin:登录失败");
            }
            else
            {
                LoginStatus = LoginStatus.LoginInited;
                StateChange("缓存登录成功"); 
            } 
        }

        public delegate void StateChangeHandle(PbClient mi, string msg, object objArgs);
        public event StateChangeHandle OnyStateChange;
        protected void StateChange(string msg, object args = null)
        {
            OnyStateChange?.Invoke(this, msg, args);
        }
    }
}