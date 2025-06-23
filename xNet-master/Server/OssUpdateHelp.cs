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
        private readonly string _proj;
        private bool _isDaemonUpdateThreadStarted;
        private readonly string _version;
        private readonly string _baseUrl;

        public int UpdateInterval { get; set; } = 40000;
        public string Version => _version;
        public bool DebugVersion => _version == "-1" || _version.StartsWith("debug");
        public static OssUpdateHelp Instance { get; private set; }
        private string UpdateUrl => $"{_baseUrl}{_proj}.7z?_={DateTime.Now.JsTime()}";

        private OssUpdateHelp(string proj, string url)
        {
            _proj = proj ?? throw new ArgumentNullException(nameof(proj));
            _baseUrl = url ?? throw new ArgumentNullException(nameof(url));
            _version = ReadVersionFile();

            CleanupPreviousUpdate();
        }

        private string ReadVersionFile()
        {
            return FileUtil.ReadFileIfExists("./version", "unknown").Trim();
        }

        private void CleanupPreviousUpdate()
        {
            if (File.Exists("./Update.exe"))
            {
                Thread.Sleep(1000);
                Function.IgnoreException(() => File.Delete("./Update.exe"), 0, null, true);
            }
        }

        public static OssUpdateHelp CreateInstance(string proj, string baseUrl)
        {
            if (Instance != null)
            {
                throw new ErrorException("OSSServier instance already created");
            }
            Instance = new OssUpdateHelp(proj, baseUrl);
            return Instance;
        }

        public void RunUpdateDaemonThread()
        {
            if (DebugVersion)
            {
                Logger.Default.Warning("Debug mode detected, update thread will not be started...");
                return;
            }

            if (_isDaemonUpdateThreadStarted)
            {
                return;
            }

            Logger.Default.Info("Starting update daemon thread...");
            _isDaemonUpdateThreadStarted = true;

            Utility.StartThread(() =>
            {
                while (true)
                {
                    Thread.Sleep(UpdateInterval);
                    CheckUpdate();
                }
            }, 0);
        }

        public void Update()
        {
            if (DebugVersion)
            {
                Logger.Default.Warning("Skipping update due to debug version: {0}", Version);
                return;
            }

            CheckUpdate();
        }

        private void CheckUpdate()
        {
            Logger.Default.Info("Checking for software updates...");

            var newestVersion = GetNewestVersion();
            if (newestVersion == Version)
            {
                Logger.Default.Info($"Current version is up to date: {Version}");
                return;
            }

            PrepareUpdate(newestVersion);
        }

        private void PrepareUpdate(string newestVersion)
        {
            try
            {
                Thread.Sleep(2000);
                ResourceHelp.ExtractResourceToCurrentFolder(true, "Update.exe");
                File.SetAttributes("./update.exe", FileAttributes.Hidden);
            }
            catch (Exception ex)
            {
                Logger.Default.Error($"Failed to prepare update: {ex.Message}");
                return;
            }

            var arguments = BuildUpdateArguments(newestVersion);
            var updatePath = "./update.exe";

            if (!File.Exists(updatePath))
            {
                MessageBox.Show(@"Update program missing", @"Update");
                return;
            }

            Utility.InvokeCmdNotBlock(updatePath, arguments);
            Environment.Exit(0);
        }

        private string BuildUpdateArguments(string newestVersion)
        {
            var args = Environment.GetCommandLineArgs()
                .Skip(1)
                .Select(arg => $"\"{arg}\"")
                .ToArray();

            var arguments = string.Join(" ", args);
            return $"\"{UpdateUrl}\" \"{newestVersion}\" \"{Application.ExecutablePath}\" {arguments}";
        }

        private string GetNewestVersion()
        {
            try
            {
                using (var client = Http.CareteRequest("1", 10, 120))
                {
                    var response = GetHeadResponse(client);

                    if (response?.IsOk == true)
                    {
                        var lastModified = DateTime.Parse(response["Last-Modified"]).ToString("yyyy/MM/dd HH:mm:ss");
                        var contentLength = response["Content-Length"];
                        return $"update:{lastModified}|size:{contentLength}";
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Default.Info($"Failed to access update server: {ex.Message}");
            }

            return Version;
        }

        private HttpResponse GetHeadResponse(HttpRequest client)
        {
            HttpResponse response = null;

            Function.IgnoreException(() =>
            {
                response = Function.RetryIfWebError(
                    () => client.Raw(HttpMethod.HEAD, UpdateUrl),
                    1,
                    e =>
                    {
                        Logger.Default.Info($"Update server access failed: {e.Message}");
                        Thread.Sleep(1000);
                    });
            });

            return response;
        }
    }
}