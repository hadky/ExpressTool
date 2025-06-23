using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Text;
using System.Threading;
using Microsoft.VisualBasic;
using xNet.Commons;
using xNet.Extensions;
using xNet.Logging;

namespace xNet.Helper
{
    public static class RasdialHelp
    {
        /// <summary>
        /// 换号状态---利于其它地方等待
        /// </summary>
        public static bool IsReConning = false;
        private static readonly SpeedLocker DiaLocker = new SpeedLocker(3000);
        private static readonly ConcurrentDictionary<string,DateTime> IpRecord = new ConcurrentDictionary<string, DateTime>();  
        /// <summary>
        /// 相同ip使用间隔
        /// </summary>
        public static int IpUseInterval = 60;//分钟
        public static string ConnectAdsl(this AdsLInfo adslInfo)
        {
            if (adslInfo == null) return string.Empty;
            return ConnectAdsl(adslInfo.AdslName, adslInfo.UserName, adslInfo.UserPassword, 15000);
        }

        public static string DisconnectAdsl(this AdsLInfo adslInfo)
        {
            if (adslInfo == null) return string.Empty;
            return DisconnectAdsl(adslInfo.AdslName, 15000);
        }

        public static string ConnectAdsl(string connectionName, string user, string pass, int milisec)
        {
            return DiaLocker.Do(() =>
            {
                Logger.Default.Info($"正在连接-{connectionName}...{user}....{pass}");
                var arg = $"\"{connectionName}\" {user} {pass}";
                var process = Utility.InvokeCmdNotBlock("rasdial.exe", arg);
                if (!process.WaitForExit(milisec))
                {
                    Function.IgnoreException(() => process.Kill());
                    throw new WebException("拨号超时...");
                }
                var s = process.StandardOutput.ReadToEnd();
                Logger.Default.Debug(s);
                return s;
            }, true);
        }

        public static string DisconnectAdsl(string connectionName, int milisec)
        {
            return DiaLocker.Do(() =>
            {
                Logger.Default.Debug($"断开连接-{connectionName}...");
                var arg = $"\"{connectionName}\" /disconnect";
                var p = Utility.InvokeCmdNotBlock("rasdial.exe", arg);
                if (!p.WaitForExit(milisec))
                {
                    Function.IgnoreException(() => p.Kill());
                    throw new WebException("断开连接超时...");
                }
                var s = p.StandardOutput.ReadToEnd();
                Logger.Default.Debug(s);
                return s;
            }, true);
        }

        public static string ReConnectAdsl(this AdsLInfo adslInfo)
        {
            if (adslInfo == null) return string.Empty;
            return ReConnectAdsl(adslInfo.AdslName, adslInfo.UserName, adslInfo.UserPassword, 15000);
        }

        //获取本机IP
        public static string GetLocalIP()
        {
            var winhttp = new HttpRequest();
            winhttp.CharacterSet = Encoding.GetEncoding("GB2312");
            string empty = string.Empty;
            string text = winhttp.Get("http://pv.sohu.com/cityjson?ie=gb2312").ToString();
            return text.Substring("\"cip\": \"", "\"");
        }

        public static string GetIP_PPPOE(int timeout)
        {
            var i = timeout*2;
            while (i > 0)
            {
                try
                {
                    var nics = NetworkInterface.GetAllNetworkInterfaces();
                    var havePppoe = false;
                    foreach (var adapter in nics)
                    {
                        if (adapter.NetworkInterfaceType == NetworkInterfaceType.Ppp)
                        {
                            havePppoe = true;
                            var ip = adapter.GetIPProperties(); //IP配置信息
                            if (ip.UnicastAddresses.Count > 0)
                            {
                                return ip.UnicastAddresses[0].Address.ToString();
                            }
                        }
                    }
                    if (!havePppoe) return "";
                }
                catch (Exception ex)
                {
                    Logger.Default.Debug("获取宽带拨号IP出错:" + ex.Message);
                }
                i--;
                Thread.Sleep(300);
            }
            return "";
        }
        private static string _lastIp = string.Empty;
        private static readonly object AdsLock = new object();

        public static string ReConnectAdsl(string connectionName, string user, string pass, int retry = 3,
            int milisec = 6*1000)
        {
            var retstr = string.Empty;
            if (IsReConning) return retstr;
            IsReConning = true; //准备重拨中　 
            var lockIp = GetIP_PPPOE(2000);
            if (!_lastIp.IsNullOrEmpty() && !_lastIp.Equals(lockIp)) return retstr; 
            Monitor.Enter(AdsLock); 
            lockIp = GetIP_PPPOE(2000);
            if (_lastIp.IsNullOrEmpty() || _lastIp.Equals(lockIp))
            {
                while (HttpStatis.Count > 0)
                {
                    Logger.Default.Debug($"等待当前Http请求完成:还有{HttpStatis.Count}个线程正在请求");
                    Thread.Sleep(1500); //等待当前的Http请求完成
                }
                #region 换IP

                Function.IgnoreException(() =>
                {
                    Lab1:

                    var s1 = DisconnectAdsl(connectionName, milisec);
                    Thread.Sleep(milisec);
                    Lab2:
                    var s2 = ConnectAdsl(connectionName, user, pass, milisec);
                    if (!s2.Contains($"已连接 {connectionName}")) //&&　!s2.Contains("已经连接到")
                    {
                        Thread.Sleep(2000);
                        goto Lab2;
                    }
                    var currIp = GetIP_PPPOE(2000); 
                    if (IpRecord.ContainsKey(currIp))
                    {
                        DateTime lastTime;
                        IpRecord.TryGetValue(currIp, out lastTime);
                        if (DateTime.Now > lastTime.AddMinutes(IpUseInterval))  //当前时间大于最后使用时间加上最小间隔
                        {
                            IpRecord.TryUpdate(currIp, DateTime.Now, lastTime);
                            retstr = s1 + "\n" + s2; 
                        }
                        else
                        {
                            Logger.Default.Info($"当前IP{currIp}重复");
                            goto Lab1;
                        }
                    }
                    else
                    {
                        
                        IpRecord.AddOrUpdate(currIp, DateTime.Now, (s, time) => DateTime.Now);
                        retstr = s1 + "\n" + s2;
                    }
                }, retry);

                #endregion
            }
            _lastIp = GetIP_PPPOE(2000); 
            IsReConning = false; //换号过程完成
            Monitor.Exit(AdsLock);
            return retstr;
        }

        /// <summary>
        ///     检查是否可以拨号
        /// </summary>
        /// <returns></returns>
        public static bool CheckAllowBohao()
        {
            Logger.Default.Debug($"检查是否可以拨号");
            var p = Utility.Start("rasdial");
            if (!p.WaitForExit(1500))
            {
                Function.IgnoreException(() => p.Kill());
                throw new WebException("检查是否可以拨号超时...");
            }
            var str = p.StandardOutput.ReadToEnd();
            Logger.Default.Debug(str);
            if (!str.IsNullOrEmpty() && str.Contains("已连接"))
            {
                return true;
            }
            return false;
        }
    }
}