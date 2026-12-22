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
        /// 换号状态标志，指示是否正在重新连接
        /// </summary>
        public static bool IsReConning = false;

        // 速率锁，用于控制拨号操作的频率
        private static readonly SpeedLocker DiaLocker = new SpeedLocker(3000);

        // 记录已使用的IP及其最后使用时间
        private static readonly ConcurrentDictionary<string, DateTime> IpRecord = new ConcurrentDictionary<string, DateTime>();

        /// <summary>
        /// 相同IP使用的最小间隔时间（分钟）
        /// </summary>
        public static int IpUseInterval = 60;

        /// <summary>
        /// 连接ADSL的方法，使用AdsLInfo对象
        /// </summary>
        public static string ConnectAdsl(this AdsLInfo adslInfo)
        {
            if (adslInfo == null) return string.Empty; // 检查参数是否为null
            return ConnectAdsl(adslInfo.AdslName, adslInfo.UserName, adslInfo.UserPassword, 15000);
        }

        /// <summary>
        /// 断开ADSL连接的方法，使用AdsLInfo对象
        /// </summary>
        public static string DisconnectAdsl(this AdsLInfo adslInfo)
        {
            if (adslInfo == null) return string.Empty; // 检查参数是否为null
            return DisconnectAdsl(adslInfo.AdslName, 15000);
        }

        /// <summary>
        /// 连接ADSL的方法
        /// </summary>
        public static string ConnectAdsl(string connectionName, string user, string pass, int milisec)
        {
            return DiaLocker.Do(() =>
            {
                Logger.Default.Info($"正在连接-{connectionName}...{user}....{pass}");
                var arg = $"\"{connectionName}\" {user} {pass}"; // 构造命令参数
                var process = Utility.InvokeCmdNotBlock("rasdial.exe", arg); // 调用rasdial命令
                if (!process.WaitForExit(milisec))
                {
                    Function.IgnoreException(() => process.Kill()); // 超时处理
                    throw new WebException("拨号超时...");
                }
                var s = process.StandardOutput.ReadToEnd(); // 获取命令输出
                Logger.Default.Debug(s);
                return s;
            }, true);
        }

        /// <summary>
        /// 断开ADSL的方法
        /// </summary>
        public static string DisconnectAdsl(string connectionName, int milisec)
        {
            return DiaLocker.Do(() =>
            {
                Logger.Default.Debug($"断开连接-{connectionName}...");
                var arg = $"\"{connectionName}\" /disconnect"; // 构造断开命令参数
                var p = Utility.InvokeCmdNotBlock("rasdial.exe", arg); // 调用rasdial命令
                if (!p.WaitForExit(milisec))
                {
                    Function.IgnoreException(() => p.Kill()); // 超时处理
                    throw new WebException("断开连接超时...");
                }
                var s = p.StandardOutput.ReadToEnd(); // 获取命令输出
                Logger.Default.Debug(s);
                return s;
            }, true);
        }

        /// <summary>
        /// 重新连接ADSL的方法，使用AdsLInfo对象
        /// </summary>
        public static string ReConnectAdsl(this AdsLInfo adslInfo)
        {
            if (adslInfo == null) return string.Empty; // 检查参数是否为null
            return ReConnectAdsl(adslInfo.AdslName, adslInfo.UserName, adslInfo.UserPassword, 15000);
        }

        /// <summary>
        /// 获取本机IP地址
        /// </summary>
        public static string GetLocalIP()
        {
            var winhttp = new HttpRequest();
            winhttp.CharacterSet = Encoding.GetEncoding("GB2312"); // 设置字符集
            string text = winhttp.Get("http://pv.sohu.com/cityjson?ie=gb2312").ToString(); // 获取IP信息
            return text.Substring("\"cip\": \"", "\""); // 提取IP地址
        }

        /// <summary>
        /// 获取PPPoE连接的IP地址
        /// </summary>
        public static string GetIP_PPPOE(int timeout)
        {
            var i = timeout * 2; // 设置循环次数
            while (i > 0)
            {
                try
                {
                    var nics = NetworkInterface.GetAllNetworkInterfaces(); // 获取所有网络接口
                    var havePppoe = false;
                    foreach (var adapter in nics)
                    {
                        if (adapter.NetworkInterfaceType == NetworkInterfaceType.Ppp) // 检查是否为PPPoE类型
                        {
                            havePppoe = true;
                            var ip = adapter.GetIPProperties(); // 获取IP配置信息
                            if (ip.UnicastAddresses.Count > 0)
                            {
                                return ip.UnicastAddresses[0].Address.ToString(); // 返回第一个IP地址
                            }
                        }
                    }
                    if (!havePppoe) return ""; // 如果没有PPPoE适配器，返回空字符串
                }
                catch (Exception ex)
                {
                    Logger.Default.Debug("获取宽带拨号IP出错:" + ex.Message);
                }
                i--;
                Thread.Sleep(300); // 等待300毫秒
            }
            return ""; // 返回空字符串
        }

        private static string _lastIp = string.Empty; // 上一个IP地址
        private static readonly object AdsLock = new object(); // 锁对象

        /// <summary>
        /// 重新连接ADSL的方法
        /// </summary>
        public static string ReConnectAdsl(string connectionName, string user, string pass, int retry = 3,
            int milisec = 6 * 1000)
        {
            var retstr = string.Empty;
            if (IsReConning) return retstr; // 如果正在重拨，直接返回
            IsReConning = true; // 设置重拨状态为true
            var lockIp = GetIP_PPPOE(2000); // 获取当前IP
            if (!_lastIp.IsNullOrEmpty() && !_lastIp.Equals(lockIp)) return retstr; // 如果IP改变，返回

            Monitor.Enter(AdsLock); // 加锁
            lockIp = GetIP_PPPOE(2000); // 再次获取当前IP
            if (_lastIp.IsNullOrEmpty() || _lastIp.Equals(lockIp))
            {
                // 等待当前的HTTP请求完成
                while (HttpStatis.Count > 0)
                {
                    Logger.Default.Debug($"等待当前Http请求完成:还有{HttpStatis.Count}个线程正在请求");
                    Thread.Sleep(1500); // 等待1.5秒
                }

                #region 换IP

                Function.IgnoreException(() =>
                {
                    Lab1:
                    var s1 = DisconnectAdsl(connectionName, milisec); // 断开连接
                    Thread.Sleep(milisec); // 等待指定时间
                    Lab2:
                    var s2 = ConnectAdsl(connectionName, user, pass, milisec); // 连接
                    if (!s2.Contains($"已连接 {connectionName}")) // 检查连接是否成功
                    {
                        Thread.Sleep(2000); // 等待2秒
                        goto Lab2; // 重试连接
                    }

                    var currIp = GetIP_PPPOE(2000); // 获取当前IP
                    if (IpRecord.ContainsKey(currIp)) // 如果IP已存在
                    {
                        DateTime lastTime;
                        IpRecord.TryGetValue(currIp, out lastTime); // 获取最后使用时间
                        if (DateTime.Now > lastTime.AddMinutes(IpUseInterval)) // 检查是否超过最小间隔
                        {
                            IpRecord.TryUpdate(currIp, DateTime.Now, lastTime); // 更新最后使用时间
                            retstr = s1 + "\n" + s2; // 返回断开和连接的结果
                        }
                        else
                        {
                            Logger.Default.Info($"当前IP{currIp}重复");
                            goto Lab1; // 重试断开连接
                        }
                    }
                    else
                    {
                        IpRecord.AddOrUpdate(currIp, DateTime.Now, (s, time) => DateTime.Now); // 添加新IP
                        retstr = s1 + "\n" + s2; // 返回断开和连接的结果
                    }
                }, retry);

                #endregion
            }

            _lastIp = GetIP_PPPOE(2000); // 更新最后使用的IP
            IsReConning = false; // 设置重拨状态为false
            Monitor.Exit(AdsLock); // 解锁
            return retstr; // 返回结果
        }

        /// <summary>
        /// 检查是否可以拨号
        /// </summary>
        /// <returns>如果可以拨号返回true，否则返回false</returns>
        public static bool CheckAllowBohao()
        {
            Logger.Default.Debug($"检查是否可以拨号");
            var p = Utility.Start("rasdial"); // 启动rasdial命令
            if (!p.WaitForExit(1500)) // 等待命令执行
            {
                Function.IgnoreException(() => p.Kill()); // 超时处理
                throw new WebException("检查是否可以拨号超时...");
            }
            var str = p.StandardOutput.ReadToEnd(); // 获取命令输出
            Logger.Default.Debug(str);
            return !str.IsNullOrEmpty() && str.Contains("已连接"); // 检查输出是否包含“已连接”
        }
    }
}
