using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Amib.Threading;
using Amib.Threading.Internal;
using xNet.Exceptions;
using xNet.Extensions;
using xNet.Helper;
using xNet.Logging;

namespace xNet.Ocrs
{
    public class AggOcrManager
    {
        #region 返回黑名单 

        /// <summary>
        ///     打码平台错语返回字符集
        /// </summary>
        public static List<string> BlackList = new List<string>
        {
            "ERROR",
            "看不清",
            "不知道",
            "-1008",
            "timeout"
        };

        #endregion

        /// <summary>
        ///     过滤规则
        /// </summary>
        private readonly string _cappattern;

        /// <summary>
        ///     打码驱动
        /// </summary>
        private readonly List<IOcr> _ocrs;

        /// <summary>
        ///     超时时间
        /// </summary>
        private readonly int _timeout;
        /// <summary>
        /// 初始化打码管理驱动
        /// </summary>
        /// <param name="ocrProviders">打码平台模型</param>
        /// <param name="timeout">超时时间</param>
        /// <param name="cappattern">排除规则</param>
        public AggOcrManager(List<IOcr> ocrProviders, int timeout = 20000, string cappattern = ".*")
        {
            _ocrs = ocrProviders;
            _timeout = timeout;
            _cappattern = cappattern;
        }

        private TskState DoOcr(IOcr ocr, byte[] bytes, int chrLength)
        {
            //这里不能引发错误。。。
            var mD5 = bytes.GetMd5();
            var tskState = new TskState
            {
                Data = bytes,
                Ocr = ocr,
                Name = "",
                Hash = mD5
            };
            var sw = new Stopwatch();
            tskState.IsOk = false;
            try
            {
                tskState.Name = tskState.Ocr.GetType().Psrsername(); //打码接口名称
                var num = "-1";
                sw.Start();
                tskState.Code = tskState.Ocr.DoOcr(bytes, out num);
                tskState.Id = num;
                tskState.Milisec = sw.ElapsedMilliseconds;
                sw.Stop();
                Logger.Default.Debug(
                    $"打码返回数据: {tskState.Name} {tskState.Code}, 耗时:{tskState.Milisec}ms, 超时:{tskState.Milisec >= _timeout}");

                if (string.IsNullOrWhiteSpace(tskState.Code) || (chrLength > 0 && tskState.Code.Length == chrLength) ||
                    !Regex.IsMatch(tskState.Code, _cappattern) ||
                    Utility.ContainsAny(tskState.Code, BlackList, true))
                {
                    Logger.Default.Error("打码被过滤: {0} {1}", tskState.Name, tskState.Code);
                    tskState.Ocr.ReportError(tskState.Id); //这个报告要移位，不然要被线程结束
                }
                else
                {
                    tskState.IsOk = true;
                }
            }
            catch (Exception exception1)
            {
                Logger.Default.Error("打码出错: {0}, {1}", tskState.Name, exception1.Message);
            }
            return tskState;
        }
        /// <summary>
        /// 识别验证码 指定并发打码
        /// </summary>
        /// <param name="bytes">验证码字节</param>
        /// <param name="parallel">是否并发</param>
        /// <param name="chrLength">验证码长度【0为返回的长度，，否则强制为指定的】</param>
        /// <returns></returns>
        public TskState DoOcr(byte[] bytes, bool parallel = true, int chrLength = 0)
        {
            var smartThreadPool = new SmartThreadPool();
            var sw = new Stopwatch();
            sw.Start();
            IWaitableResult[] wirs;
            var ocrs = _ocrs.Where(a => a.Initialized);
            var enumerable = ocrs as IOcr[] ?? ocrs.ToArray();

            if (parallel) //并行打码
            {
              
                if(!enumerable.Any()) throw new RetryException($"可用平台为空OcrService");
                wirs =
                    enumerable.AsParallel()
                        .Select(s => (IWaitableResult) smartThreadPool.QueueWorkItem(DoOcr, s, bytes, chrLength))
                        .ToArray();
            }
            else
            {
                wirs = new[]
                {(IWaitableResult) smartThreadPool.QueueWorkItem(DoOcr, Utility.RandomSelect(_ocrs), bytes, chrLength)};
                    //随机选取一个。。。。 
            } 
            while (true)
            {
                var flag = true;
                var timeout = _timeout - sw.ElapsedMilliseconds.ToInt32(5000);
                if (timeout <= 1)
                {
                    Logger.Default.Debug("打码全部超时");
                    flag = false;
                    goto goexit;
                }
                var index = SmartThreadPool.WaitAny(wirs, timeout, true);

                if (index != WaitHandle.WaitTimeout)
                {
                    var asyncState = wirs[index].GetWorkItemResult().Result as TskState;
                    if (asyncState != null && asyncState.IsOk)
                    {
                        sw.Stop();
                        Logger.Default.Debug($"打码成功: {asyncState}");
                        smartThreadPool.Shutdown();
                        return asyncState;
                    }
                    wirs = wirs.Except(new[] {wirs[index]}).ToArray();
                    flag = wirs.Length >= 1;
                }
                else
                {
                    flag = false;
                }
                goexit:
                if (!flag)
                {
                    sw.Stop();
                    smartThreadPool.Shutdown();
                    break;
                }
                Thread.Sleep(10);
            }
            throw new RetryException($"OcrService: 打码失败");
        }
    }
}