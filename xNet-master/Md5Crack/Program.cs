using System;
using System.Collections.Generic;
using System.Threading;
using xEngine;
using xNet;
using xNet.Extensions;
using xNet.Helper;
using xNet.Logging;
using xNet.ProxyProvider;

namespace Md5Crack
{
    internal class Program
    {
        public static AdsLInfo adslInfo;
        public static ICreack Creack;
  

        private static void Main(string[] args)
        {

            var lstProxy = new List<IProxyProvider>(new IProxyProvider[]
            {
                //new RomteProxyProvider("coderbusy", "https://proxy.coderbusy.com/zh-cn/classical/anonymous-type/highanonymous/p{页码}.aspx", true,
                //    ProxyType.Http, 50, 1, 49),
                new RomteProxyProvider("coderbusy", "https://proxy.coderbusy.com/zh-cn/classical/https-ready/p{页码}.aspx", true,
                    ProxyType.Http, 50, 1, 49), 
            });
            Thread.Sleep(3000);
            ProxyManager.aggproxy = new AggProxyManager(lstProxy, 10 );
            ConsoleControl.ShowandClose(Environment.TickCount + "MD5 Crack", true);
            // Creack = new Dmd5();
            Creack = new Smod5();

            //Logger.Default.Info("MD5 Crack");
            //adslInfo = AdsLInfo.GetAdslInfo();
            //if (adslInfo != null)
            //{
            //    Logger.Default.Info(adslInfo.AdslName);
            //    Logger.Default.Info(adslInfo.UserName);
            //} 

            StartCrack();
        }



      
        public static void StartCrack()
        {
            var filesName = "md5.txt";
            var md5Lines = FileUtil.ReadLines(filesName);
            if (!FileUtil.IsFileExists(filesName)) return;
            var foundDict = new Dictionary<string, string>();

            if (FileUtil.IsFileExists("md5_found.txt"))
            {
                var md5FoundLines = FileUtil.ReadLines("md5_found.txt");
                //加载本地已破解的库
                foreach (var md5Found in md5FoundLines)
                {
                    if (md5Found.IsNullOrEmpty()) continue;
                    var found = md5Found.XSplit(" ");
                    if (found.Length > 0)
                    {
                        if (foundDict.ContainsKey(found[0])) continue;
                        foundDict.Add(found[0], "");
                    }
                  
                }
            }

            var redayMd5 = new List<string>();
            //var i = 1;
            foreach (var md5Line in md5Lines)
            {
                //i++;
                // if (i < 1800) continue;
                if(md5Line.IsNullOrEmpty())continue;
                if (foundDict.ContainsKey(md5Line)) continue;
                redayMd5.Add(md5Line);
              //  if (redayMd5.Count != 100) continue;
                //   Logger.Default.Info(redayMd5.Join("\r\n"));
                Logger.Default.Info("准备提交");
       
                var crackRet = Creack.Md5Crack(redayMd5.Join("\r\n"));
                redayMd5.Clear();
                Logger.Default.Info(crackRet.Join("\r\n"));
                var retLst = new List<string>();
                foreach (var retlin in crackRet)
                {
                    var saves = retlin.XSplit(":");
                    if (saves.Length < 2) continue;
                    retLst.Add(retlin.Replace(":", " "));
                    if (!foundDict.ContainsKey(saves[0])) foundDict.Add(saves[0], saves[1]);
                }

                if (retLst.Count <= 0) continue;
                var msg = retLst.Join("\r\n");
                Logger.Default.Info(msg);
                FileUtil.WriteFile("md5_found.txt", msg, true);
                Logger.Default.Info("Next");
                
                //提交到网站查询
            }
        }
    }
}