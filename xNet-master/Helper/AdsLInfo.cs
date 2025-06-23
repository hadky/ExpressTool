using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using xNet.Extensions;
using xNet.Logging;

namespace xNet.Helper
{
    public class AdsLInfo
    {
        public AdsLInfo(string adslName, string userName, string userPassword)
        {
            AdslName = adslName;
            UserName = userName;
            UserPassword = userPassword;
        }

        public string AdslName { get; set; }
        public string UserName { get; set; }
        public string UserPassword { get; set; }

        public static AdsLInfo GetAdslInfo(List<AdsLInfo> atList = null)
        {
            //Logger.Default.Debug($"正在获取宽带连接信息");
            //var p = Utility.Start("rasdial");
            //if (!p.WaitForExit(1500))
            //{
            //    Function.IgnoreException(() => p.Kill());
            //    throw new WebException("获取宽带连接信息超时...");
            //}
            //var str = p.StandardOutput.ReadToEnd();
            //Logger.Default.Debug(str); 
            //var lines = str.Split('\n');

            //if ((lines.Length >= 3) && (lines[0].Trim().Equals("已连接") || lines[0].Equals("Connected to")))
            //{
            //    var currentAdslName = lines[1].Trim();
            //    if(atList==null || !atList.Any()) atList = GetAdslList();
            //    return atList.LastOrDefault(at => at.AdslName.Equals(currentAdslName));
            //}
            return null;
        }

        public static List<AdsLInfo> GetAdslList()
        {
            // Logger.Default.Debug($"正在获取宽带账号密码");
            // Function.IgnoreException(() =>
            // {
            //     if (!FileUtil.IsFileExists("adsl.dat"))
            //     {
            //         ResourceHelp.ExtractResourceToCurrentFolder(true, "adsl.dat");
            //         File.SetAttributes(FileUtil.GetAbsPath("./adsl.dat"), FileAttributes.Hidden);

            //     }
            // }, 0,null,true);
            // FileUtil.TryDelete("adsl.xml");
            // var arg = $" /sxml \"{FileUtil.GetAbsPath("adsl.xml")}\""; // {AppDomain.CurrentDomain.DynamicDirectory}
            // var p = Utility.InvokeCmdNotBlock(FileUtil.GetAbsPath("adsl.dat"), arg);
            // if (!p.WaitForExit(1500))
            // {
            //     Function.IgnoreException(() => p.Kill());
            //     throw new WebException("获取宽带账号密码超时...");
            // }
            // Function.IgnoreException(() =>
            // {
            //     if (!FileUtil.IsFileExists("adsl.xml"))
            //     {
            //         //    File.SetAttributes(FileUtil.GetAbsPath("adsl.xml"), FileAttributes.Hidden);
            //     }
            // }, 0,null, true);
            // FileUtil.TryDelete("adsl.dat");
            // var xmltxt = FileUtil.ReadFile("adsl.xml");
            //// FileUtil.TryDelete("adsl.xml");
            // var atList = new List<AdsLInfo>();
            // var regexObj =
            //     new Regex(
            //         @"<entry_name>(.+?)</entry_name>[\s\S]*?<user_name>(.*?)</user_name>[\s\S]*?<password>(.*?)</password>");
            // var matchResult = regexObj.Match(xmltxt);
            // while (matchResult.Success)
            // {
            //     {
            //         var adslName = matchResult.Groups[1].Value;
            //         var userName = matchResult.Groups[2].Value;
            //         var userPassword = matchResult.Groups[3].Value;

            //         if ((adslName.Length > 0) && (userName.Length > 0) && (userPassword.Length > 0))
            //         {
            //             //Logger.Default.Debug($"连接名{adslName}\t用户 {userName}\t密码{userPassword}");

            //             var at = new AdsLInfo(adslName, userName, userPassword);
            //             atList.Insert(0,at);
            //         }
            //         matchResult = matchResult.NextMatch();
            //     }
            // }

            //return atList;
            return null;
        }
    }
}