using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using xNet.Extensions;
using xNet.Helper;
using xNet.Logging;

namespace xNet.Gsm
{
    /// <summary>
    ///     短信猫串口操作类
    /// </summary>
    public class Gsm : IDisposable
    {
        /// <summary>
        ///     构造函数
        /// </summary>
        /// <param name="port">串口号(10)</param>
        /// <param name="baudRate">波特率</param>
        /// <param name="timeout">超时时间</param>
        public Gsm(int port, int baudRate = 115200, int timeout = 20*1000)
        {
            Initialize("COM" + port, baudRate, timeout);
        }

        /// <summary>
        ///     构造函数
        /// </summary>
        /// <param name="portName">串口号(COM10)</param>
        /// <param name="baudRate">波特率</param>
        /// <param name="timeout">超时时间</param>
        public Gsm(string portName, int baudRate = 115200, int timeout = 20*1000)
        {
            Initialize(portName, baudRate, timeout);
        }

        /// <summary>
        ///     释放资源
        /// </summary>
        public void Dispose()
        {
            Close();
            SerialPort.Dispose();
        }

        /// <summary>
        ///     同步获取可用串口
        /// </summary>
        public static List<SimCard> GetSimCards()
        {
            var names = SerialPort.GetPortNames().ToList();
            Logger.Default.Debug($"寻找短信猫端口,测试数量:{names.Count}");
            var cards = new List<SimCard>();
            foreach (var item in names)
            {
                try
                {
                    using (var gsm = new Gsm(item, 115200, 1000))
                    {
                        gsm.Open();
                        Logger.Default.Debug($"检测到短信猫:{item}");
                        lock (cards)
                        {
                            cards.Add(new SimCard(gsm.PortName, gsm.CCID, gsm.CIMI));
                            gsm.Close();
                        }
                    }
                }
                catch
                {
                }
            }
            return cards;
        }

        /// <summary>
        ///     打开
        /// </summary>
        public void Open()
        {
            if (!SerialPort.IsOpen)
            {
                SerialPort.Open();
                ClearBuffer();
                Ping(); //check device
                SendAt("ATE0"); //关闭数据回显
                SendAt("AT+CNMI=2,1"); //选择当有新短消息来时提示方式2,1:存卡里 2,2:直接串口输出
                CCID = GetCcid();
                CIMI = GetCIMI();
                Logger.Default.Info($"{PortName} : {CCID}");
            }
        }

        /// <summary>
        ///     ping查看设备是否正常
        /// </summary>
        public void Ping()
        {
            var ret = SendAt("AT");
            if (!EndsWithAny(ret, "ok"))
            {
                throw new Exception("设备无响应");
            }
        }

        /// <summary>
        ///     发送At指令
        /// </summary>
        /// <param name="cmd"></param>
        /// <param name="sleep"></param>
        /// <param name="appendReturn">是否追加\r 因为追加这个有些猫池会不兼容</param>
        /// <returns></returns>
        public string SendAt(string cmd, int sleep = 100, bool appendReturn = true)
        {
            Thread.Sleep(sleep);
            lock (SerialPort)
            {
                return IgnoreDataReceived(() =>
                {
                    Logger.Default.Info($"send -> {cmd}");
                    ClearBuffer();
                    if (appendReturn)
                    {
                        SerialPort.Write(cmd + "\r");
                    }
                    else
                    {
                        SerialPort.Write(cmd);
                    }
                    Thread.Sleep(sleep);
                    var sb = new StringBuilder();
                    while (true)
                    {
                        try
                        {
                            var line = SerialPort.ReadLine();
                            Logger.Default.Info($"recv <- {line.TrimEnd()}");
                            sb.Append(line);
                            if (EndsWithAny(sb.ToString(), "ok", "error"))
                            {
                                Logger.Default.Info("------------------");
                                break;
                            }
                            if (sb.ToString().ToLower().Contains("error"))
                                throw new Exception($"出现错误: {line.Trim()}");
                        }
                        catch (TimeoutException ex)
                        {
                            Logger.Default.Exception(ex);
                            break;
                        }
                    }
                    var ret = sb.ToString().Trim();
                    if (ret.StartsWith(cmd))
                        ret = ret.Substring(cmd.Length).Trim();
                    return ret;
                });
            }
        }

        /// <summary>
        ///     text模式发送短信(非中文)
        /// </summary>
        public bool SendMsgText(string phone, string msg)
        {
            var ret = string.Empty;
            IgnoreDataReceived(() =>
            {
                SendAt("AT+CMGF=1");
                var cmd = "AT+CMGS=\"" + phone + "\"\r";
                SerialPort.Write(cmd);
                SerialPort.ReadTo(">");
                var data = msg + Convert.ToChar(26);
                ret = SendAt(data, 100, false);
            });
            if (EndsWithAny(ret, "ok"))
            {
                return true;
            }
            ErrorMsg = ret.Replace('\r', '|');
            return false;
        }

        /// <summary>
        ///     pdu模式发送短信(中文)
        /// </summary>
        public bool SendMsgPdu(string phone, string msg)
        {
            var data = string.Empty;
            IgnoreDataReceived(() =>
            {
                phone = phone.Replace(" ", "").Trim('+');
                var pdu = Msg.EncodePDUUSC2(phone, msg);
                data = "00" + pdu + Convert.ToChar(26); //ctrl+z
                SendAt("AT+CMGF=0");
                var len = pdu.Length/2;
                var cmd = "AT+CMGS=" + pdu.Length/2 + "\r";
                SerialPort.Write(cmd);
                Thread.Sleep(100);
                var line = SerialPort.ReadExisting();
                if (line.ToLower().Contains("error"))
                {
                    ErrorMsg = line.Replace('\r', '|');
                }
                else
                {
                    if (!line.Contains(">"))
                    {
                        while (true)
                        {
                            var c = (char) SerialPort.ReadChar();
                            Console.Write(c);
                            if (c == '>') break;
                        }
                    }
                }
            });
            var ret = SendAt(data, 100, false);
            if (ret.ToLower().EndsWith("ok"))
            {
                return true;
            }
            ErrorMsg = ret.Replace('\r', '|');

            return false;
        }

        /// <summary>
        ///     接听电话
        /// </summary>
        public void Answering()
        {
            var line = SendAt("ATA");
            if (EndsWithAny(line, "ok"))
            {
                //录音
            }
        }

        /// <summary>
        ///     读取全部短信
        /// </summary>
        public List<Msg> ListMsgs()
        {
            return GetMsgs("AT+CMGL=4");
        }

        /// <summary>
        ///     读取未读短信
        /// </summary>
        public List<Msg> ListUnreadedMsgs()
        {
            return GetMsgs("AT+CMGL=0");
        }

        /// <summary>
        ///     根据索引获取短信
        /// </summary>
        /// <param name="index">索引</param>
        public Msg GetMsg(int index, bool isDel = false)
        {
            Msg msg = null;
            SendAt("AT+CMGF=0");
            var rsp = SendAt("AT+CMGR=" + index);
            var idx = rsp.IndexOf("+CMGR:");
            if (idx == -1)
            {
                throw new Exception("读取短信错误,没有该短信: index = " + index + rsp);
            }
            idx = rsp.IndexOf('\r', idx);
            var pdu = rsp.Substring(idx + 1).Trim();
            msg = Msg.Parse(pdu);
            if (isDel)
                DelMsg(index);
            return msg;
        }

        /// <summary>
        ///     根据索引删除短信
        /// </summary>
        /// <param name="index">索引</param>
        public void DelMsg(int index)
        {
            SendAt("AT+CMGD=" + index);
        }

        /// <summary>
        ///     删除所有短信
        /// </summary>
        public void DelAllMsg()
        {
            var rsp = SendAt("AT+CMGD=1,4");
        }

        /// <summary>
        ///     关闭串口
        /// </summary>
        public void Close()
        {
            if (IsOpen)
            {
                var exist = SerialPort.ReadExisting();
                if (!string.IsNullOrWhiteSpace(exist))
                {
                    Logger.Default.Info($"Close :{exist}");
                }
                SerialPort.Close();
            }
        }

        #region 属性和事件

        public SerialPort SerialPort { get; private set; }

        /// <summary>
        ///     串口号
        /// </summary>
        public string PortName => SerialPort.PortName;

        /// <summary>
        ///     波特率
        /// </summary>
        public int BaudRate => SerialPort.BaudRate;

        /// <summary>
        ///     是否打开了串口
        /// </summary>
        public bool IsOpen => SerialPort.IsOpen;

        /// <summary>
        ///     CCID
        /// </summary>
        public string CCID { get; private set; }

        /// <summary>
        ///     CIMI
        /// </summary>
        public string CIMI { get; private set; }

        /// <summary>
        ///     短信接收事件
        /// </summary>
        public event Action<Gsm, int> MessageReceived;

        /// <summary>
        ///     来电话事件
        /// </summary>
        public event Action<Gsm> Ringing;

        /// <summary>
        ///     记录错误信息
        /// </summary>
        public string ErrorMsg = string.Empty;

        #endregion

        #region 私有方法

        /// <summary>
        ///     初始化
        /// </summary>
        /// <param name="portName">串口号(COM10)</param>
        /// <param name="baudRate">波特率</param>
        /// <param name="timeout">超时时间</param>
        private void Initialize(string portName, int baudRate, int timeout)
        {
            SerialPort = new SerialPort(portName, baudRate)
            {
                RtsEnable = true,
                ReadTimeout = timeout,
                WriteTimeout = timeout
            };
            SerialPort.DataReceived += OnDataReceived;
        }

        /// <summary>
        ///     清除缓冲区数据
        /// </summary>
        private void ClearBuffer()
        {
            Function.IgnoreException(() =>
            {
                SerialPort.DiscardInBuffer();
                SerialPort.DiscardOutBuffer();
            });
        }

        /// <summary>
        ///     获取CCID机器码
        /// </summary>
        /// <returns></returns>
        private string GetCcid()
        {
            var ret = SendAt("at+ccid").ToLower();
            var ccid = Parser.Parse(ret, "[0-9a-z]{20}");
            if (ccid.IsNullOrEmpty())
                throw new Exception("获取CCID失败:" + ret);
            return ccid.ToUpper();
        }

        /// <summary>
        ///     获取CIMI机器码
        /// </summary>
        /// <returns></returns>
        private string GetCIMI()
        {
            var ret = SendAt("at+cimi").ToLower();
            var imsi = Parser.Parse(ret, "[0-9a-z]{15}");
            if (imsi.IsNullOrEmpty())
                throw new Exception("获取CIMI失败");
            return imsi.ToUpper();
        }

        /// <summary>
        ///     判断
        /// </summary>
        private bool EndsWithAny(string txt, params string[] args)
        {
            txt = txt.Trim().ToLower();
            foreach (var arg in args)
            {
                var lower = arg.Trim().ToLower();
                if (txt.EndsWith(lower))
                {
                    return true;
                }
            }
            return false;
        }


        private bool Detached;

        private T IgnoreDataReceived<T>(Func<T> fn)
        {
            var ReBind = !Detached;
            try
            {
                if (ReBind)
                {
                    SerialPort.DataReceived -= OnDataReceived;
                    Detached = true;
                }
                ClearBuffer();
                return fn();
            }
            finally
            {
                if (ReBind)
                {
                    SerialPort.DataReceived += OnDataReceived;
                    Detached = false;
                }
            }
        }

        private void IgnoreDataReceived(Action fn)
        {
            IgnoreDataReceived(() =>
            {
                fn();
                return 1;
            });
        }

        private void OnDataReceived(object sender, SerialDataReceivedEventArgs args)
        {
            Function.IgnoreException(() =>
            {
                var line = SerialPort.ReadLine().Trim();
                Logger.Default.Info($"on recv <- {line}");
                if (line.StartsWith("RING"))
                {
                    Ringing?.Invoke(this);
                }
                if (line.StartsWith("+CMTI:"))
                {
                    var idx = int.Parse(line.Split(',', '，').Last());
                    MessageReceived?.Invoke(this, idx);
                }
            });
        }

        /// <summary>
        ///     按指令读取短信
        /// </summary>
        /// <param name="cmd"></param>
        /// <returns></returns>
        private List<Msg> GetMsgs(string cmd)
        {
            SendAt("AT+CMGF=0");
            var ret = SendAt(cmd);
            if (!ret.EndsWith("OK"))
            {
                throw new Exception("获取短信失败");
            }

            var msgs = ret.Split('\r');
            return msgs
                .Select(x => x.Trim())
                .Where(x => !x.StartsWith("+C")
                            && !x.StartsWith("OK")
                            && !x.StartsWith("AT")
                            && x.Length > 0)
                .Select(x =>
                {
                    try
                    {
                        return Msg.Parse(x);
                    }
                    catch (Exception e)
                    {
                        Logger.Default.Info($"exception:{e.Message}\n{e.StackTrace}");
                        return null;
                    }
                })
                .Where(x => x != null)
                .ToList();
        }

        #endregion
    }
}