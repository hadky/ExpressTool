using System;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;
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
        public string Message { get; init; }
    }

    /// <summary>
    /// 轻量异步版本更新检查器（默认使用 GitHub Releases API，兼容旧 XML 更新源）
    /// </summary>
    public static class AppUpdateChecker
    {
        public const string DefaultGitHubRepo = "hadky/ExpressTool";
        public const string DefaultUpdateUrl = "https://api.github.com/repos/hadky/ExpressTool/releases/latest";
        public const string DefaultReleasesPageUrl = "https://github.com/hadky/ExpressTool/releases/latest";

        private static readonly HttpClient HttpClient = CreateHttpClient();

        private static HttpClient CreateHttpClient()
        {
            var client = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
            client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("ExpressTools-Updater", "1.2"));
            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
            return client;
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
                    // API 限流或异常时，自动回退到 GitHub releases/latest 页面重定向（不消耗 API 配额）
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
                            ? $"当前版本：v{FormatVersion(currentVersion)}（未检测到公开的 GitHub Release，请确认仓库已公开并已发布编译版）"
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
                    return ParseGitHubReleaseJson(trimmed, currentVersion);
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
        /// 解析 GitHub Releases API JSON（独立公开便于单元测试）
        /// </summary>
        public static UpdateCheckResult ParseGitHubReleaseJson(string json, Version currentVersion)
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

                string downloadUrl = null;
                if (root.TryGetProperty("assets", out var assetsEl) && assetsEl.ValueKind == JsonValueKind.Array)
                {
                    foreach (var asset in assetsEl.EnumerateArray())
                    {
                        var assetName = asset.TryGetProperty("name", out var an) ? an.GetString() ?? string.Empty : string.Empty;
                        var assetUrl = asset.TryGetProperty("browser_download_url", out var au) ? au.GetString() : null;
                        if (string.IsNullOrEmpty(assetUrl)) continue;

                        if (assetName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) ||
                            assetName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                        {
                            downloadUrl = assetUrl;
                            if (assetName.Contains("win", StringComparison.OrdinalIgnoreCase))
                                break;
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
                    DownloadUrl = downloadUrl ?? htmlUrl,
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
                bool hasUpdate = remoteVersion > NormalizeVersion(currentVersion);
                return new UpdateCheckResult
                {
                    Success = true,
                    HasUpdate = hasUpdate,
                    CurrentVersion = currentVersion,
                    RemoteVersion = remoteVersion,
                    ReleaseName = tag,
                    ReleaseUrl = fullUrl,
                    DownloadUrl = fullUrl,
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
