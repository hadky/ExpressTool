using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.Json;

namespace ExpressTools.helper
{
    /// <summary>
    /// 多账套切换、数据库自动压缩备份与自定义 ERP 导入模板持久化管理
    /// </summary>
    public static class WorkspaceProfileManager
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true
        };

        public static string DefaultWorkspacesPath => Path.Combine(AppContext.BaseDirectory, "workspaces.json");
        public static string DefaultImportTemplatesPath => Path.Combine(AppContext.BaseDirectory, "import_templates.json");
        public static string DefaultBackupDirectory => Path.Combine(AppContext.BaseDirectory, "backups");

        #region 多账套管理

        public static List<WorkspaceProfile> LoadWorkspaces(string filePath = null)
        {
            var path = string.IsNullOrWhiteSpace(filePath) ? DefaultWorkspacesPath : filePath;
            try
            {
                if (File.Exists(path))
                {
                    var json = File.ReadAllText(path);
                    var list = JsonSerializer.Deserialize<List<WorkspaceProfile>>(json, JsonOptions);
                    if (list != null && list.Count > 0)
                        return list;
                }
            }
            catch
            {
                // 配置文件损坏时返回默认账套
            }

            return new List<WorkspaceProfile>
            {
                new()
                {
                    Name = "默认账套",
                    DatabasePath = string.IsNullOrWhiteSpace(Config.DatabasePath) ? @"data\express.db" : Config.DatabasePath,
                    RateFilePath = string.IsNullOrWhiteSpace(Config.RateFilePath) ? Config.DefaultRateFileName : Config.RateFilePath,
                    UsageRole = Config.UsageRole,
                    CreatedAt = DateTime.Now
                }
            };
        }

        public static void SaveWorkspaces(List<WorkspaceProfile> profiles, string filePath = null)
        {
            var path = string.IsNullOrWhiteSpace(filePath) ? DefaultWorkspacesPath : filePath;
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            var json = JsonSerializer.Serialize(profiles ?? new List<WorkspaceProfile>(), JsonOptions);
            File.WriteAllText(path, json);
        }

        public static WorkspaceProfile AddOrUpdateWorkspace(WorkspaceProfile profile, string filePath = null)
        {
            if (profile == null || string.IsNullOrWhiteSpace(profile.Name))
                throw new ArgumentException("账套名称不能为空", nameof(profile));

            profile.Name = profile.Name.Trim();
            var list = LoadWorkspaces(filePath);
            var existing = list.FirstOrDefault(w => string.Equals(w.Name, profile.Name, StringComparison.OrdinalIgnoreCase));
            if (existing != null)
            {
                existing.DatabasePath = profile.DatabasePath;
                existing.RateFilePath = profile.RateFilePath;
                existing.UsageRole = profile.UsageRole;
            }
            else
            {
                list.Add(profile);
            }

            SaveWorkspaces(list, filePath);
            return existing ?? profile;
        }

        public static bool DeleteWorkspace(string name, string filePath = null)
        {
            if (string.IsNullOrWhiteSpace(name))
                return false;

            var list = LoadWorkspaces(filePath);
            if (list.Count <= 1)
                return false;

            int removed = list.RemoveAll(w => string.Equals(w.Name, name.Trim(), StringComparison.OrdinalIgnoreCase));
            if (removed > 0)
            {
                SaveWorkspaces(list, filePath);
                return true;
            }
            return false;
        }

        public static void ApplyWorkspaceToConfig(WorkspaceProfile profile)
        {
            if (profile == null) return;
            Config.ActiveWorkspaceName = profile.Name;
            Config.DatabasePath = string.IsNullOrWhiteSpace(profile.DatabasePath) ? @"data\express.db" : profile.DatabasePath;
            Config.RateFilePath = string.IsNullOrWhiteSpace(profile.RateFilePath) ? Config.DefaultRateFileName : profile.RateFilePath;
            Config.UsageRole = profile.UsageRole;
            Config.Save();
        }

        #endregion

        #region 数据库自动压缩备份

        public static string BackupDatabaseToZip(string dbPath, string backupDir = null, int keepCount = 7)
        {
            if (string.IsNullOrWhiteSpace(dbPath) || !File.Exists(dbPath))
                return null;

            var targetDir = string.IsNullOrWhiteSpace(backupDir) ? DefaultBackupDirectory : backupDir;
            Directory.CreateDirectory(targetDir);

            var baseName = Path.GetFileNameWithoutExtension(dbPath);
            var stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
            var zipPath = Path.Combine(targetDir, $"{baseName}_backup_{stamp}.zip");

            var tempDir = Path.Combine(Path.GetTempPath(), "ExpressTools_ZipTmp_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            try
            {
                // 通过 FileShare.ReadWrite 安全复制主库及可能存在的 WAL/SHM 文件
                var filesToCopy = new[] { dbPath, dbPath + "-wal", dbPath + "-shm" };
                bool anyCopied = false;
                foreach (var src in filesToCopy)
                {
                    if (!File.Exists(src)) continue;
                    var dst = Path.Combine(tempDir, Path.GetFileName(src));
                    using (var inStream = new FileStream(src, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    using (var outStream = new FileStream(dst, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        inStream.CopyTo(outStream);
                    }
                    anyCopied = true;
                }

                if (!anyCopied)
                    return null;

                ZipFile.CreateFromDirectory(tempDir, zipPath, CompressionLevel.Optimal, includeBaseDirectory: false);
            }
            finally
            {
                try { Directory.Delete(tempDir, true); } catch { }
            }

            // 清理超出保留数量的旧备份
            if (keepCount > 0)
            {
                var pattern = $"{baseName}_backup_*.zip";
                var oldBackups = Directory.GetFiles(targetDir, pattern)
                    .Select(p => new FileInfo(p))
                    .OrderByDescending(f => f.LastWriteTimeUtc)
                    .Skip(keepCount)
                    .ToList();

                foreach (var old in oldBackups)
                {
                    try { old.Delete(); } catch { }
                }
            }

            return zipPath;
        }

        public static string RunStartupAutoBackupIfNeeded(string dbPath, string backupDir = null)
        {
            if (!Config.AutoBackupDbOnStartup || string.IsNullOrWhiteSpace(dbPath) || !File.Exists(dbPath))
                return null;

            var targetDir = string.IsNullOrWhiteSpace(backupDir) ? DefaultBackupDirectory : backupDir;
            if (Directory.Exists(targetDir))
            {
                var baseName = Path.GetFileNameWithoutExtension(dbPath);
                var todayPrefix = $"{baseName}_backup_{DateTime.Now:yyyyMMdd}_";
                if (Directory.GetFiles(targetDir, $"{todayPrefix}*.zip").Length > 0)
                    return null;
            }

            return BackupDatabaseToZip(dbPath, targetDir, Math.Max(1, Config.AutoBackupKeepCount));
        }

        #endregion

        #region 自定义 ERP 导入列映射模板

        public static List<ImportMappingTemplate> LoadImportTemplates(string filePath = null)
        {
            var path = string.IsNullOrWhiteSpace(filePath) ? DefaultImportTemplatesPath : filePath;
            try
            {
                if (File.Exists(path))
                {
                    var json = File.ReadAllText(path);
                    return JsonSerializer.Deserialize<List<ImportMappingTemplate>>(json, JsonOptions) ?? new List<ImportMappingTemplate>();
                }
            }
            catch
            {
                // 损坏文件返回空列表
            }
            return new List<ImportMappingTemplate>();
        }

        public static void SaveImportTemplates(List<ImportMappingTemplate> templates, string filePath = null)
        {
            var path = string.IsNullOrWhiteSpace(filePath) ? DefaultImportTemplatesPath : filePath;
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            var json = JsonSerializer.Serialize(templates ?? new List<ImportMappingTemplate>(), JsonOptions);
            File.WriteAllText(path, json);
        }

        public static void SaveImportTemplate(ImportMappingTemplate template, string filePath = null)
        {
            if (template == null || string.IsNullOrWhiteSpace(template.Name))
                throw new ArgumentException("模板名称不能为空", nameof(template));

            template.Name = template.Name.Trim();
            template.CreatedAt = DateTime.Now;
            var list = LoadImportTemplates(filePath);
            list.RemoveAll(t => string.Equals(t.Name, template.Name, StringComparison.OrdinalIgnoreCase));
            list.Add(template);
            SaveImportTemplates(list, filePath);
        }

        public static bool DeleteImportTemplate(string name, string filePath = null)
        {
            if (string.IsNullOrWhiteSpace(name))
                return false;

            var list = LoadImportTemplates(filePath);
            int removed = list.RemoveAll(t => string.Equals(t.Name, name.Trim(), StringComparison.OrdinalIgnoreCase));
            if (removed > 0)
            {
                SaveImportTemplates(list, filePath);
                return true;
            }
            return false;
        }

        public static ImportMappingTemplate FindBestMatchingTemplate(
            string[] headers,
            double minOverlap = 0.65,
            string filePath = null)
        {
            if (headers == null || headers.Length == 0)
                return null;

            var inputSet = headers
                .Where(h => !string.IsNullOrWhiteSpace(h))
                .Select(h => h.Trim())
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            if (inputSet.Count == 0)
                return null;

            var templates = LoadImportTemplates(filePath);
            ImportMappingTemplate best = null;
            double bestScore = 0;

            foreach (var tpl in templates)
            {
                var tplHeaders = (tpl.Headers ?? new List<string>())
                    .Where(h => !string.IsNullOrWhiteSpace(h))
                    .Select(h => h.Trim())
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);
                if (tplHeaders.Count == 0) continue;

                int hit = tplHeaders.Count(h => inputSet.Contains(h));
                double score = (double)hit / Math.Max(tplHeaders.Count, 1);
                if (score >= minOverlap && score > bestScore)
                {
                    bestScore = score;
                    best = tpl;
                }
            }

            return best;
        }

        public static Dictionary<string, int> ApplyTemplateToHeaders(ImportMappingTemplate template, string[] headers)
        {
            var mapping = new Dictionary<string, int>(StringComparer.Ordinal);
            if (template?.ColumnMappingByHeader == null || headers == null)
                return mapping;

            var usedCols = new HashSet<int>();
            foreach (var kv in template.ColumnMappingByHeader)
            {
                if (string.IsNullOrWhiteSpace(kv.Key) || string.IsNullOrWhiteSpace(kv.Value))
                    continue;

                if (mapping.ContainsKey(kv.Value))
                    continue;

                for (int c = 0; c < headers.Length; c++)
                {
                    if (usedCols.Contains(c)) continue;
                    if (string.Equals(headers[c]?.Trim(), kv.Key.Trim(), StringComparison.OrdinalIgnoreCase))
                    {
                        mapping[kv.Value] = c;
                        usedCols.Add(c);
                        break;
                    }
                }
            }

            return mapping;
        }

        #endregion
    }
}
