using System;
using System.IO;
using System.Linq;
using System.Threading;
using ICSharpCode.SharpZipLib.Zip;
using xNet.Extensions;
using xNet.Helper;
using xNet.Logging;

namespace xNet.Server
{
    /// <summary>
    ///     文件下载辅助类
    /// </summary>
    public class OssDownloader
    {
        static OssDownloader()
        {
            DownLoadUrlBase = "http://tkapi.donet.site:7777/";
        } 
        public static string DownLoadUrlBase { private get; set; } 
        /// <summary>
        ///     下载文件
        /// </summary>
        /// <param name="filename"></param>
        /// <param name="retry"></param>
        /// <returns></returns>
        private static byte[] Download(string filename,string url, int retry = 3)
        {
            var clinet = Http.CareteRequest("1", 10, 120);
            if (url.IsNullOrEmpty()) url = CreateUrl("yun", DateTime.Now.JsTime(), "_bx_", filename);
            var httpResponse = Function.RetryIfWebError(() =>
            {
                Logger.Default.Debug($"正在下载:{filename}, 请稍后...");
                return clinet.Get(url);
            }, retry, e =>
            {
                Logger.Default.Error(e.Message);
                Thread.Sleep(3000);
            }); 
            var bytes=httpResponse.ToBytes();
            clinet.Dispose();
            return bytes;
        }

        /// <summary>
        ///     拼装URL
        /// </summary>
        /// <param name="args"></param>
        /// <returns></returns>
        private static string CreateUrl(params string[] args)
        {
            var str = string.Concat(DownLoadUrlBase, string.Concat(args), "?_=", DateTime.Now.JsTime());
            return str;
        }

        /// <summary>
        ///     不存在文件就 请求下载
        /// </summary>
        /// <param name="name">文件名</param>
        /// <param name="path">路径</param>
        /// <param name="super"></param>
        public static void RequireFile(string name, string path,string url="", bool super = false, int filelength=0)
        {
            try
            { 
                if (NeedToUpdate(path, name, url, super, filelength)) //!FileUtil.IsFileExists(path) ||FileUtil.GetFileSize(path)
                {
                    var bytes = Download(name, url);
                    if (bytes != null && bytes.Length > 0)
                    {
                        Logger.Default.Debug($"下载完成:{name},^_^");
                        Function.IgnoreException(() =>
                        {
                            if (FileUtil.IsFileExists(path))
                            {
                                File.SetAttributes(path, FileAttributes.Normal);
                            }
                        });
                        File.WriteAllBytes(path, bytes);
                        if (name.Contains(".zip"))
                        {
                            FileUtil.TryDeleteDirectory(name.XSplit(".")[0]);
                            Logger.Default.Debug($"正在解压文件:{name}");
                            DeCompressionZip(bytes, name.XSplit(".")[0]);
                            Logger.Default.Debug($"文件:{name}解压完成");
                        }
                    }
                    else
                    {
                        Logger.Default.Debug($"下载失败:{name},^_^");
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Default.Debug($"核心文件写入失败:{ex.Message}");
            }
        }

        #region 解压zip

        /// <summary>
        ///     解压zip
        /// </summary>
        /// <param name="bytes"></param>
        /// <param name="floderPath"></param>
        private static void DeCompressionZip(byte[] bytes, string floderPath)
        {
            FileStream fileStream = null;
            try
            {
                using (var memoryStream = new MemoryStream(bytes))
                {
                    var zipInputStream = new ZipInputStream(memoryStream);
                    var nextEntry = zipInputStream.GetNextEntry();
                    Directory.CreateDirectory(floderPath);
                    while (nextEntry != null)
                    {
                        if (nextEntry.IsFile)
                        {
                            var array = nextEntry.Name.Split('\\', '/');
                            if (array.Length > 1)
                            {
                                for (var i = 0; i < array.Length - 1; i++)
                                {
                                    var text = floderPath;
                                    for (var j = 0; j < i; j++)
                                    {
                                        text = text + "\\" + array[j];
                                    }
                                    text = text + "\\" + array[i];
                                    Directory.CreateDirectory(text);
                                }
                            }
                            fileStream = new FileStream(floderPath + "\\" + nextEntry.Name, FileMode.OpenOrCreate,
                                FileAccess.Write);
                            while (true)
                            {
                                var array2 = new byte[1024];
                                var i = zipInputStream.Read(array2, 0, array2.Length);
                                if (i <= 0)
                                {
                                    break;
                                }
                                fileStream.Write(array2, 0, i);
                            }
                            fileStream.Flush();
                            fileStream.Close();
                        }
                        nextEntry = zipInputStream.GetNextEntry();
                    }
                }
            }
            finally
            {
                fileStream?.Close();
            }
        } 
        #endregion

        /// <summary>
        ///     返回是否需要更新
        /// </summary>
        /// <param name="path">文件路径</param>
        /// <param name="filename">文件名</param>
        /// <param name="super">强特征判断【开启后最后修改时间也检测，一般只检测文件大小,】</param>
        /// <returns></returns>
        public static bool NeedToUpdate(string path, string filename, string url = "", bool super = false,int filelength=0)
        {
            var clinet = Http.CareteRequest("1", 10, 120);
            HttpMethod httpMethod = HttpMethod.GET;//有道云不支持Head
            if (url.IsNullOrEmpty())
            {
                httpMethod = HttpMethod.HEAD;//自己的机器支持Head
                url = CreateUrl("yun", DateTime.Now.JsTime(), "_bx_", filename);
            }
            if (filelength != 0)
            {
                return filelength != FileUtil.GetFileSize(path);


            }
            try
            {
                var r = clinet.Raw(httpMethod, url);
                clinet.Dispose();
                if (r.IsOk)
                {
                    if (FileUtil.IsFileExists(path))
                    {
                        if (int.Parse(r["Content-Length"]) != FileUtil.GetFileSize(path) ||
                            (super && (DateTime.Parse(r["Last-Modified"]) > FileUtil.GetLastWriteTime(path))))
                        {
                            return true;
                        }
                        return false;
                    }
                    return true;
                }
            }
            catch (Exception ex)
            {
              Logger.Default.Warning("更新检测访问失败" + ex.Message);
              return false;
            } 
            return false;
        }

        /// <summary>
        ///     要求下 到自定义目录
        /// </summary>
        /// <param name="superCheck">强特征判断【开启后最后修改时间也检测，一般只检测文件大小,】</param>
        /// <param name="names"></param>
        public static void RequireInCurrentDir(bool superCheck, params string[] names)
        {
            var strArrays = names;
            foreach (var str in strArrays)
            {
                var url = string.Empty;
                int filelength = 0;
                var name = str;
                if (str.Contains("----"))
                {
                    url = str.XSplit("----")[1];
                    name = str.XSplit("----")[0];
                    filelength = int.Parse(str.XSplit("----")[2]); 
                }
                var absPath = FileUtil.GetAbsPath(string.Concat("./", name));
                RequireFile(name, absPath, url, superCheck, filelength);
            }
        }

        /// <summary>
        ///     下载到windows目录
        /// </summary>
        /// <param name="superCheck">强特征判断【开启后最后修改时间也检测，一般只检测文件大小,】</param>
        /// <param name="names">文件名列表</param>
        public static void RequireInWindowsDir(bool superCheck, params string[] names)
        {
            var filesNames = names.ToList();
            filesNames.ForEach(str =>
            {
                var url = string.Empty;
                int filelength = 0;
                var name = str;
                if (str.Contains("----"))
                {
                    url = str.XSplit("----")[1];
                    name = str.XSplit("----")[0];
                    filelength = int.Parse(str.XSplit("----")[2]);
                }
                var absPath = FileUtil.GetWindowsFilePath(name);
                RequireFile(name, absPath, url, superCheck, filelength);
            });//AsParallel().ForAll
        }

        public static void RequireSelumiunSuit()
        {
            string[] strArrays =
            {
                "WebDriver.dll", "Selenium.WebDriverBackedSelenium.dll",
                "ThoughtWorks.Selenium.Core.dll", "WebDriver.Support.dll" //, "chromedriver.exe"
            }; 
            RequireInWindowsDir(true, strArrays);
        }
    }
}