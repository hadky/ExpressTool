using xNet.Exceptions;
using xNet.Helper;
using xNet.Logging;
using xNet.Ocrs;

namespace xNet.PanicBuyTask
{
    /// <summary>
    ///     测试客户端
    /// </summary>
    public class Testclient : PbClient
    {
        public Testclient(string usr, string pwd) : base(usr, pwd)
        {
        }

        public override bool IsLogin()
        {
            return true;
        }

        public override void Login()
        {
            Function.RetryIfWebError(() =>
            {
                var i = Utility.GetRandom(1, 5);
                Logger.Default.Info($"{Usr}--{Pwd}\t开始>>Login返回代码\t{i}");
                ;
                if (i != 4)
                    Logger.Default.Info($"{Usr}--{Pwd}\t登录不成功");
                throw new RetryException("t登录不成功");
            }, 1000, e => { Utility.Sleep(3000); }, !IsDebug, CLientCts);
        }

        public void Buy()
        {
            Function.RetryIfWebError(() =>
            {
                var i = Utility.GetRandom(1, 5);
                Logger.Default.Info($"{Usr}--{Pwd}\t开始>>返回代码\t{i}");
                ;
                if (i != 4)
                    Logger.Default.Info($"{Usr}--{Pwd}\t抢购不成功");
            }, 1000, e => { Utility.Sleep(3000); }, !IsDebug, CLientCts);
        }
    }

    /// <summary>
    ///     测试任务
    /// </summary>
    public class PbTaskTest : PbTask
    {
        public PbTaskTest(string usr, string pwd, AggOcrManager ocr, bool isDebug = true) : base(usr, pwd, ocr, isDebug)
        {
        }

        /// <summary>
        ///     任务需要做的事
        /// </summary>
        public override void RunWebTask()
        {
            var xxxx = new Testclient(Usr, Pwd) { CLientCts = TaskCts }; //Token标志传值....用于退出
            xxxx.Login();
            Utility.Sleep(3000);
            xxxx.Buy();
        }
    }
}