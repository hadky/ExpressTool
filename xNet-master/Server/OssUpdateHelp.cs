using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using xNet.Exceptions;
using xNet.Extensions;
using xNet.Helper;
using xNet.Logging;

namespace xNet.Server
{
    public class OssUpdateHelp
    {
        private readonly string _proj; // 项目名称
        private bool _isDaemonUpdateThreadStarted; // 标志，检查更新线程是否正在运行
        private readonly string _version; // 当前应用程序版本
        private readonly string _baseUrl; // 更新的基础 URL

        public int UpdateInterval { get; set; } = 40000; // 更新检查间隔，单位为毫秒
        public string Version => _version; // 获取当前版本的属性
        public bool DebugVersion => _version == "-1" || _version.StartsWith("debug"); // 检查是否为调试版本
        public static OssUpdateHelp Instance { get; private set; } // 单例实例

        // 构建更新 URL，带有时间戳以防止缓存
        private string UpdateUrl => $"{_baseUrl}{_proj}.7z?_={DateTime.Now.JsTime()}";

        // 私有构造函数，适用于单例模式
        private OssUpdateHelp(string proj, string url)
        {
            _proj = proj ?? throw new ArgumentNullException(nameof(proj)); // 验证项目名称
            _baseUrl = url ?? throw new ArgumentNullException(nameof(url)); // 验证基础 URL
            _version = ReadVersionFile(); // 从文件读取当前版本

            CleanupPreviousUpdate(); // 清理任何之前的更新可执行文件
        }

        // 从版本文件中读取版本
        private string ReadVersionFile()
        {
            return FileUtil.ReadFileIfExists("./version", "unknown").Trim(); // 读取版本文件，若不存在则返回“unknown”
        }

        // 清理之前的更新可执行文件（如果存在）
        private void CleanupPreviousUpdate()
        {
            const string updateExecutable = "./Update.exe"; // 更新可执行文件的路径
            if (File.Exists(updateExecutable))
            {
                Thread.Sleep(1000); // 等待一秒后再删除
                Function.IgnoreException(() => File.Delete(updateExecutable), 0, null, true); // 忽略删除过程中的异常
            }
        }

        // 创建 OssUpdateHelp 的单例实例
        public static OssUpdateHelp CreateInstance(string proj, string baseUrl)
        {
            if (Instance != null)
            {
                throw new ErrorException("OSSServier 实例已经创建");
            }
            Instance = new OssUpdateHelp(proj, baseUrl);
            return Instance;
        }

        // 启动更新守护线程
        public void RunUpdateDaemonThread()
        {
            if (DebugVersion)
            {
                Logger.Default.Warning("检测到调试模式，更新线程将不会启动...");
                return; // 在调试模式下不启动更新线程
            }

            if (_isDaemonUpdateThreadStarted)
            {
                return; // 防止启动多个线程
            }

            Logger.Default.Info("正在启动更新守护线程...");
            _isDaemonUpdateThreadStarted = true;

            Utility.StartThread(() =>
            {
                while (true)
                {
                    Thread.Sleep(UpdateInterval); // 等待更新间隔
                    CheckUpdate(); // 检查更新
                }
            }, 0);
        }

        // 手动触发更新检查
        public void Update()
        {
            if (DebugVersion)
            {
                Logger.Default.Warning("由于调试版本，跳过更新: {0}", Version);
                return; // 在调试模式下跳过更新
            }

            CheckUpdate(); // 检查更新
        }

        // 检查是否有可用的更新
        private void CheckUpdate()
        {
            Logger.Default.Info("正在检查软件更新...");

            var newestVersion = GetNewestVersion(); // 获取最新版本
            if (newestVersion == Version)
            {
                Logger.Default.Info($"当前版本是最新的: {Version}");
                return; // 当前版本已是最新，无需更新
            }

            PrepareUpdate(newestVersion); // 准备更新
        }

        // 准备更新操作
        private void PrepareUpdate(string newestVersion)
        {
            try
            {
                Thread.Sleep(2000); // 等待两秒
                ResourceHelp.ExtractResourceToCurrentFolder(true, "Update.exe"); // 提取更新程序
                File.SetAttributes("./update.exe", FileAttributes.Hidden); // 将更新程序设置为隐藏
            }
            catch (Exception ex)
            {
                Logger.Default.Error($"准备更新失败: {ex.Message}"); // 记录错误信息
                return; // 退出准备更新
            }

            var arguments = BuildUpdateArguments(newestVersion); // 构建更新参数
            var updatePath = "./update.exe"; // 更新程序路径

            if (!File.Exists(updatePath))
            {
                MessageBox.Show(@"更新程序丢失", @"更新"); // 提示用户更新程序缺失
                return; // 退出准备更新
            }

            Utility.InvokeCmdNotBlock(updatePath, arguments); // 异步调用更新程序
            Environment.Exit(0); // 退出当前应用程序
        }

        // 构建更新参数
        private string BuildUpdateArguments(string newestVersion)
        {
            var args = Environment.GetCommandLineArgs()
                .Skip(1) // 跳过第一个参数（程序名）
                .Select(arg => $"\"{arg}\"") // 将每个参数用引号包裹
                .ToArray();

            var arguments = string.Join(" ", args); // 将所有参数连接成一个字符串
            return $"\"{UpdateUrl}\" \"{newestVersion}\" \"{Application.ExecutablePath}\" {arguments}"; // 返回完整的更新参数
        }

        // 获取最新版本信息
        private string GetNewestVersion()
        {
            try
            {
                using (var client = Http.CareteRequest("1", 10, 120)) // 创建 HTTP 请求
                {
                    var response = GetHeadResponse(client); // 获取响应

                    if (response?.IsOk == true)
                    {
                        var lastModified = DateTime.Parse(response["Last-Modified"]).ToString("yyyy/MM/dd HH:mm:ss"); // 解析最后修改时间
                        var contentLength = response["Content-Length"]; // 获取内容长度
                        return $"update:{lastModified}|size:{contentLength}"; // 返回最新版本信息
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Default.Info($"访问更新服务器失败: {ex.Message}"); // 记录错误信息
            }

            return Version; // 如果发生错误，返回当前版本
        }

        // 获取 HEAD 响应
        private HttpResponse GetHeadResponse(HttpRequest client)
        {
            HttpResponse response = null;

            Function.IgnoreException(() =>
            {
                response = Function.RetryIfWebError(
                    () => client.Raw(HttpMethod.HEAD, UpdateUrl), // 执行 HEAD 请求
                    1,
                    e =>
                    {
                        Logger.Default.Info($"更新服务器访问失败: {e.Message}"); // 记录错误信息
                        Thread.Sleep(1000); // 等待一秒后重试
                    });
            });

            return response; // 返回响应
        }
    }
}
