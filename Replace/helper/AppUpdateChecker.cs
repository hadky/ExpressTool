using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace ExpressTools.helper
{
    public sealed class UpdateCheckResult
    {
        public bool Success { get; init; }
        public bool HasUpdate { get; init; }
        public Version CurrentVersion { get; init; }
        public Version RemoteVersion { get; init; }
        public string ReleaseName { get; init; }
        public string ReleaseNotes { get; init; }
        public string ReleaseUrl { get; init; }
        public string DownloadUrl { get; init; }
        public string AssetName { get; init; }
        public string Message { get; init; }
    }

    /// <summary>
    /// 轻量异步版本更新检查与全自动下载替换器
    /// 默认使用 GitHub Releases API，支持智能匹配单文件 EXE、完整性校验、隐藏脚本静默替换并自动重启
    /// </summary>
    public static class AppUpdateChecker
    {
        public const string DefaultGitHubRepo = "hadky/ExpressTool";
        public const string DefaultUpdateUrl = "https://api.github.com/repos/hadky/ExpressTool/releases/latest";
        public const string DefaultReleasesPageUrl = "https://github.com/hadky/ExpressTool/releases/latest";
        public const string SinglePortableAssetName = "ExpressTools-win-x64-single.exe";
        public const string SingleLiteAssetName = "ExpressTools-win-x64-lite-single.exe";

        private static readonly HttpClient HttpClient = CreateHttpClient(TimeSpan.FromSeconds(10));
        private static readonly HttpClient DownloadClient = CreateHttpClient(TimeSpan.FromMinutes(5));

        private static HttpClient CreateHttpClient(TimeSpan timeout)
        {
            var client = new HttpClient { Timeout = timeout };
            client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("ExpressTools-Updater", "1.2"));
            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
            return client;
        }

        /// <summary>
        /// 判断当前运行中的 EXE 是否为轻量版（体积小于 20MB）
        /// </summary>
        public static bool DetectIsLiteRuntime()
        {
            try
            {
                var exePath = Environment.ProcessPath;
                if (!string.IsNullOrEmpty(exePath) && File.Exists(exePath))
                {
                    return new FileInfo(exePath).Length < 20L * 1024L * 1024L;
                }
            }
            catch
            {
                // ignore
            }
            return false;
        }

        public static async Task<UpdateCheckResult> CheckForUpdatesAsync(
            string updateUrl = null,
            CancellationToken cancellationToken = default)
        {
            var currentVersion = Assembly.GetExecutingAssembly().GetName().Version ?? new Version(1, 0, 0, 0);
            updateUrl = string.IsNullOrWhiteSpace(updateUrl) ? DefaultUpdateUrl : updateUrl.Trim();
            bool isGitHubApi = updateUrl.Contains("api.github.com", StringComparison.OrdinalIgnoreCase);

            try
            {
                using var response = await HttpClient.GetAsync(updateUrl, cancellationToken).ConfigureAwait(false);
                if (isGitHubApi &&
                    (response.StatusCode == System.Net.HttpStatusCode.NotFound ||
                     response.StatusCode == System.Net.HttpStatusCode.Forbidden ||
                     response.StatusCode == System.Net.HttpStatusCode.TooManyRequests))
                {
                    var fallback = await TryCheckViaGitHubRedirectAsync(currentVersion, cancellationToken).ConfigureAwait(false);
                    if (fallback != null)
                        return fallback;

                    return new UpdateCheckResult
                    {
                        Success = true,
                        HasUpdate = false,
                        CurrentVersion = currentVersion,
                        ReleaseUrl = DefaultReleasesPageUrl,
                        Message = response.StatusCode == System.Net.HttpStatusCode.NotFound
                            ? $"当前版本：v{FormatVersion(currentVersion)}（未检测到公开的 GitHub Release）"
                            : $"当前版本：v{FormatVersion(currentVersion)}（GitHub API 暂时限流，请稍后再试）"
                    };
                }

                response.EnsureSuccessStatusCode();

                var mediaType = response.Content.Headers.ContentType?.MediaType ?? string.Empty;
                var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                var trimmed = body?.TrimStart() ?? string.Empty;

                if (string.Equals(mediaType, "text/html", StringComparison.OrdinalIgnoreCase) ||
                    trimmed.StartsWith("<!doctype", StringComparison.OrdinalIgnoreCase) ||
                    trimmed.StartsWith("<html", StringComparison.OrdinalIgnoreCase) ||
                    string.IsNullOrEmpty(trimmed))
                {
                    return new UpdateCheckResult
                    {
                        Success = false,
                        CurrentVersion = currentVersion,
                        ReleaseUrl = DefaultReleasesPageUrl,
                        Message = "更新服务器暂未提供有效配置"
                    };
                }

                if (mediaType.Contains("json", StringComparison.OrdinalIgnoreCase) || trimmed.StartsWith('{'))
                {
                    return ParseGitHubReleaseJson(trimmed, currentVersion, preferLite: DetectIsLiteRuntime());
                }

                return ParseLegacyXml(trimmed, currentVersion);
            }
            catch (OperationCanceledException)
            {
                return new UpdateCheckResult
                {
                    Success = false,
                    CurrentVersion = currentVersion,
                    ReleaseUrl = DefaultReleasesPageUrl,
                    Message = "检查更新已取消"
                };
            }
            catch (Exception ex)
            {
                return new UpdateCheckResult
                {
                    Success = false,
                    CurrentVersion = currentVersion,
                    ReleaseUrl = DefaultReleasesPageUrl,
                    Message = $"检查更新失败：{ex.Message}"
                };
            }
        }

        /// <summary>
        /// 解析 GitHub Releases API JSON（支持按运行形态智能选择单文件 EXE 附件）
        /// </summary>
        public static UpdateCheckResult ParseGitHubReleaseJson(string json, Version currentVersion, bool preferLite = false)
        {
            currentVersion ??= new Version(1, 0, 0, 0);
            try
            {
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;

                string tagName = root.TryGetProperty("tag_name", out var tagEl) ? tagEl.GetString()?.Trim() : null;
                string releaseName = root.TryGetProperty("name", out var nameEl) ? nameEl.GetString()?.Trim() : null;
                string releaseNotes = root.TryGetProperty("body", out var bodyEl) ? bodyEl.GetString()?.Trim() : null;
                string htmlUrl = root.TryGetProperty("html_url", out var urlEl) ? urlEl.GetString()?.Trim() : DefaultReleasesPageUrl;

                string bestName = null;
                string bestUrl = null;
                int bestScore = -1;

                if (root.TryGetProperty("assets", out var assetsEl) && assetsEl.ValueKind == JsonValueKind.Array)
                {
                    foreach (var asset in assetsEl.EnumerateArray())
                    {
                        var assetName = asset.TryGetProperty("name", out var an) ? an.GetString() ?? string.Empty : string.Empty;
                        var assetUrl = asset.TryGetProperty("browser_download_url", out var au) ? au.GetString() : null;
                        if (string.IsNullOrEmpty(assetUrl)) continue;

                        int score = ScoreAsset(assetName, preferLite);
                        if (score > bestScore)
                        {
                            bestScore = score;
                            bestName = assetName;
                            bestUrl = assetUrl;
                        }
                    }
                }

                var versionStr = tagName?.TrimStart('v', 'V', ' ');
                if (!TryParseNormalizedVersion(versionStr, out var remoteVersion))
                {
                    return new UpdateCheckResult
                    {
                        Success = false,
                        CurrentVersion = currentVersion,
                        ReleaseUrl = htmlUrl,
                        Message = $"GitHub 发布标签格式无法识别：{tagName}"
                    };
                }

                var normalizedCurrent = NormalizeVersion(currentVersion);
                bool hasUpdate = remoteVersion > normalizedCurrent;

                return new UpdateCheckResult
                {
                    Success = true,
                    HasUpdate = hasUpdate,
                    CurrentVersion = currentVersion,
                    RemoteVersion = remoteVersion,
                    ReleaseName = string.IsNullOrWhiteSpace(releaseName) ? tagName : releaseName,
                    ReleaseNotes = releaseNotes,
                    ReleaseUrl = string.IsNullOrWhiteSpace(htmlUrl) ? DefaultReleasesPageUrl : htmlUrl,
                    DownloadUrl = bestUrl ?? htmlUrl,
                    AssetName = bestName,
                    Message = hasUpdate
                        ? $"发现新版本：v{FormatVersion(remoteVersion)}（当前版本：v{FormatVersion(currentVersion)}）"
                        : $"已经是最新版本！当前版本：v{FormatVersion(currentVersion)}"
                };
            }
            catch (Exception ex)
            {
                return new UpdateCheckResult
                {
                    Success = false,
                    CurrentVersion = currentVersion,
                    ReleaseUrl = DefaultReleasesPageUrl,
                    Message = $"解析 GitHub 更新信息失败：{ex.Message}"
                };
            }
        }

        private static int ScoreAsset(string name, bool preferLite)
        {
            if (string.IsNullOrWhiteSpace(name)) return -1;
            var lower = name.ToLowerInvariant();
            bool isExe = lower.EndsWith(".exe");
            bool isZip = lower.EndsWith(".zip");
            if (!isExe && !isZip) return -1;

            bool isLite = lower.Contains("lite");
            bool isSingle = lower.Contains("single");
            bool isPortable = lower.Contains("portable");

            if (isExe)
            {
                if (preferLite && isLite && isSingle) return 100;
                if (!preferLite && !isLite && isSingle) return 100;
                if (!isLite && isSingle) return 90;
                if (isLite && isSingle) return 85;
                return 70;
            }

            // zip 兜底
            if (isPortable) return 50;
            return 40;
        }

        /// <summary>
        /// 流式下载更新包并校验文件头（MZ=EXE / PK=ZIP），防止损坏覆盖
        /// </summary>
        public static async Task<string> DownloadUpdateAsync(
            string downloadUrl,
            string assetName,
            IProgress<(long Downloaded, long Total)> progress = null,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(downloadUrl))
                throw new ArgumentException("下载地址不能为空", nameof(downloadUrl));

            var updateDir = Path.Combine(Path.GetTempPath(), "ExpressTools_Update");
            Directory.CreateDirectory(updateDir);

            var fileName = string.IsNullOrWhiteSpace(assetName)
                ? Path.GetFileName(new Uri(downloadUrl).AbsolutePath)
                : assetName;
            if (string.IsNullOrWhiteSpace(fileName))
                fileName = SinglePortableAssetName;

            var tempPartPath = Path.Combine(updateDir, fileName + ".downloading");
            var finalPath = Path.Combine(updateDir, fileName);

            using var request = new HttpRequestMessage(HttpMethod.Get, downloadUrl);
            request.Headers.Accept.Clear();
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/octet-stream"));
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("*/*"));

            using var response = await DownloadClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();

            var totalBytes = response.Content.Headers.ContentLength ?? -1L;
            long downloaded = 0L;

            try
            {
                using (var netStream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false))
                using (var fileStream = new FileStream(tempPartPath, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true))
                {
                    var buffer = new byte[81920];
                    int read;
                    while ((read = await netStream.ReadAsync(buffer, 0, buffer.Length, cancellationToken).ConfigureAwait(false)) > 0)
                    {
                        await fileStream.WriteAsync(buffer, 0, read, cancellationToken).ConfigureAwait(false);
                        downloaded += read;
                        progress?.Report((downloaded, totalBytes));
                    }
                }

                if (!ValidateDownloadedPackage(tempPartPath, finalPath, out var reason))
                {
                    AppHelpers.TryDeleteFile(tempPartPath);
                    throw new InvalidDataException($"下载文件校验未通过：{reason}");
                }

                if (File.Exists(finalPath))
                    AppHelpers.TryDeleteFile(finalPath);
                File.Move(tempPartPath, finalPath);
                return finalPath;
            }
            catch
            {
                AppHelpers.TryDeleteFile(tempPartPath);
                throw;
            }
        }

        /// <summary>
        /// 校验下载的 EXE（MZ 文件头）或 ZIP（PK 文件头）完整性
        /// </summary>
        public static bool ValidateDownloadedPackage(string filePath, string targetNameForExt, out string reason, long minBytes = 100 * 1024)
        {
            reason = string.Empty;
            if (!File.Exists(filePath))
            {
                reason = "文件不存在";
                return false;
            }

            var len = new FileInfo(filePath).Length;
            if (len < minBytes)
            {
                reason = $"文件体积过小 ({len} 字节)";
                return false;
            }

            var header = new byte[2];
            using (var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                if (fs.Read(header, 0, 2) < 2)
                {
                    reason = "无法读取文件头";
                    return false;
                }
            }

            var ext = Path.GetExtension(targetNameForExt ?? filePath).ToLowerInvariant();
            if (ext == ".exe" && !(header[0] == (byte)'M' && header[1] == (byte)'Z'))
            {
                reason = "不是有效的 Windows 可执行文件 (MZ 头校验失败)";
                return false;
            }
            if (ext == ".zip" && !(header[0] == (byte)'P' && header[1] == (byte)'K'))
            {
                reason = "不是有效的 ZIP 压缩包 (PK 头校验失败)";
                return false;
            }
            return true;
        }

        /// <summary>
        /// 生成 UTF-8 自替换并自动重启脚本（支持中文/空格路径，失败自动回滚 .old 备份）
        /// </summary>
        public static string BuildReplaceScript(string downloadedPath, string currentExePath, int currentPid)
        {
            var isZip = downloadedPath.EndsWith(".zip", StringComparison.OrdinalIgnoreCase);
            var targetDir = Path.GetDirectoryName(currentExePath) ?? ".";
            var backupPath = currentExePath + ".old";
            var sb = new StringBuilder();
            sb.AppendLine("@echo off");
            sb.AppendLine("chcp 65001 >nul");
            sb.AppendLine("setlocal enabledelayedexpansion");
            sb.AppendLine($"set \"PID={currentPid}\"");
            sb.AppendLine($"set \"SRC={downloadedPath}\"");
            sb.AppendLine($"set \"DST={currentExePath}\"");
            sb.AppendLine($"set \"BAK={backupPath}\"");
            sb.AppendLine($"set \"DSTDIR={targetDir}\"");
            sb.AppendLine("for /l %%i in (1,1,40) do (");
            sb.AppendLine("  tasklist /FI \"PID eq %PID%\" 2>NUL | find /I \"%PID%\" >NUL");
            sb.AppendLine("  if errorlevel 1 goto :ready");
            sb.AppendLine("  timeout /t 1 /nobreak >nul");
            sb.AppendLine(")");
            sb.AppendLine(":ready");
            sb.AppendLine("if exist \"%BAK%\" del /f /q \"%BAK%\" >nul 2>&1");
            sb.AppendLine("if exist \"%DST%\" move /y \"%DST%\" \"%BAK%\" >nul 2>&1");
            if (isZip)
            {
                sb.AppendLine("powershell -NoProfile -Command \"Expand-Archive -Path '%SRC%' -DestinationPath '%DSTDIR%' -Force\" >nul 2>&1");
            }
            else
            {
                sb.AppendLine("copy /y \"%SRC%\" \"%DST%\" >nul 2>&1");
            }
            sb.AppendLine("if errorlevel 1 (");
            sb.AppendLine("  if exist \"%BAK%\" move /y \"%BAK%\" \"%DST%\" >nul 2>&1");
            sb.AppendLine("  start \"\" \"%DST%\"");
            sb.AppendLine("  exit /b 1");
            sb.AppendLine(")");
            sb.AppendLine("if exist \"%BAK%\" del /f /q \"%BAK%\" >nul 2>&1");
            sb.AppendLine("if exist \"%SRC%\" del /f /q \"%SRC%\" >nul 2>&1");
            sb.AppendLine("start \"\" \"%DST%\"");
            sb.AppendLine("del /f /q \"%~f0\" >nul 2>&1");
            return sb.ToString();
        }

        /// <summary>
        /// 启动后台隐藏脚本，在当前进程退出后自动覆盖 EXE 并重启新版本
        /// </summary>
        public static void LaunchSelfReplaceAndExit(string downloadedPath, string currentExePath = null, int currentPid = 0)
        {
            currentExePath ??= Environment.ProcessPath;
            if (string.IsNullOrWhiteSpace(currentExePath) || !File.Exists(currentExePath))
                throw new InvalidOperationException("无法获取当前程序路径，无法执行自动替换。");

            if (currentPid <= 0)
                currentPid = Environment.ProcessId;

            var scriptPath = Path.Combine(Path.GetTempPath(), "ExpressTools_Update", "apply_update.cmd");
            var scriptDir = Path.GetDirectoryName(scriptPath);
            if (!string.IsNullOrEmpty(scriptDir))
                Directory.CreateDirectory(scriptDir);

            var scriptContent = BuildReplaceScript(downloadedPath, currentExePath, currentPid);
            File.WriteAllText(scriptPath, scriptContent, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));

            Process.Start(new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = $"/c \"\"{scriptPath}\"\"",
                CreateNoWindow = true,
                UseShellExecute = false,
                WindowStyle = ProcessWindowStyle.Hidden
            });
        }

        private static UpdateCheckResult ParseLegacyXml(string xmlText, Version currentVersion)
        {
            var doc = XDocument.Parse(xmlText);
            var versionText = doc.Descendants()
                .FirstOrDefault(e =>
                    string.Equals(e.Name.LocalName, "AppVersion", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(e.Name.LocalName, "Version", StringComparison.OrdinalIgnoreCase))
                ?.Value?.Trim()?.TrimStart('v', 'V');

            if (!TryParseNormalizedVersion(versionText, out var remoteVersion))
            {
                return new UpdateCheckResult
                {
                    Success = false,
                    CurrentVersion = currentVersion,
                    Message = "更新信息格式无效"
                };
            }

            bool hasUpdate = remoteVersion > NormalizeVersion(currentVersion);
            return new UpdateCheckResult
            {
                Success = true,
                HasUpdate = hasUpdate,
                CurrentVersion = currentVersion,
                RemoteVersion = remoteVersion,
                ReleaseUrl = DefaultReleasesPageUrl,
                Message = hasUpdate
                    ? $"发现新版本：v{FormatVersion(remoteVersion)}（当前版本：v{FormatVersion(currentVersion)}）"
                    : $"已经是最新版本！当前版本：v{FormatVersion(currentVersion)}"
            };
        }

        private static async Task<UpdateCheckResult> TryCheckViaGitHubRedirectAsync(
            Version currentVersion,
            CancellationToken cancellationToken)
        {
            try
            {
                using var handler = new HttpClientHandler { AllowAutoRedirect = false };
                using var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(8) };
                client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("ExpressTools-Updater", "1.2"));

                using var resp = await client.GetAsync(DefaultReleasesPageUrl, cancellationToken).ConfigureAwait(false);
                var location = resp.Headers.Location?.ToString();
                if (string.IsNullOrEmpty(location))
                    return null;

                var idx = location.LastIndexOf("/tag/", StringComparison.OrdinalIgnoreCase);
                if (idx < 0)
                    return null;

                var tag = location.Substring(idx + 5).Trim('/').Trim();
                var versionStr = tag.TrimStart('v', 'V', ' ');
                if (!TryParseNormalizedVersion(versionStr, out var remoteVersion))
                    return null;

                var fullUrl = location.StartsWith("http", StringComparison.OrdinalIgnoreCase)
                    ? location
                    : $"https://github.com{location}";
                var assetName = DetectIsLiteRuntime() ? SingleLiteAssetName : SinglePortableAssetName;
                var directDownload = $"https://github.com/{DefaultGitHubRepo}/releases/download/{tag}/{assetName}";
                bool hasUpdate = remoteVersion > NormalizeVersion(currentVersion);
                return new UpdateCheckResult
                {
                    Success = true,
                    HasUpdate = hasUpdate,
                    CurrentVersion = currentVersion,
                    RemoteVersion = remoteVersion,
                    ReleaseName = tag,
                    ReleaseUrl = fullUrl,
                    DownloadUrl = directDownload,
                    AssetName = assetName,
                    Message = hasUpdate
                        ? $"发现新版本：v{FormatVersion(remoteVersion)}（当前版本：v{FormatVersion(currentVersion)}）"
                        : $"已经是最新版本！当前版本：v{FormatVersion(currentVersion)}"
                };
            }
            catch
            {
                return null;
            }
        }

        private static bool TryParseNormalizedVersion(string text, out Version version)
        {
            version = null;
            if (string.IsNullOrWhiteSpace(text)) return false;
            var clean = text.Split('-', '+')[0].Trim();
            if (!Version.TryParse(clean, out var parsed)) return false;
            version = NormalizeVersion(parsed);
            return true;
        }

        private static Version NormalizeVersion(Version v) =>
            new(Math.Max(0, v.Major), Math.Max(0, v.Minor), Math.Max(0, v.Build), Math.Max(0, v.Revision));

        public static string FormatVersion(Version v)
        {
            if (v == null) return "1.0.0";
            return v.Revision > 0 ? $"{v.Major}.{v.Minor}.{v.Build}.{v.Revision}" : $"{v.Major}.{v.Minor}.{Math.Max(0, v.Build)}";
        }
    }
}
