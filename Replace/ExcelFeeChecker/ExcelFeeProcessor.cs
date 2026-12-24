using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ExpressTools.helper;
using OfficeOpenXml;

namespace ExpressTools.ExcelFeeChecker
{
    /// <summary>
    /// Excel 费用批量核对处理器（批量预加载 + 局部缓存 + 单事务回写 + 零无用计算）
    /// </summary>
    public class ExcelFeeProcessor
    {
        public delegate void LogMessageDelegate(string message);
        public delegate void ProgressUpdateDelegate(int processed, int total);
        public delegate bool ShouldCancelDelegate();

        private readonly LogMessageDelegate _logMessage;
        private readonly ProgressUpdateDelegate _progressUpdate;
        private readonly ShouldCancelDelegate _shouldCancel;
        private readonly ExpressDatabase _db;

        private static readonly string[] SkipHeaderKeywords = { "逆向目的地", "退改", "拦截" };
        private static readonly string[] StandardResultHeaders = { "核对重量", "核对价格", "差价", "提示", "运算方法" };
        private static readonly string[] BranchResultHeaders = { "计费重量", "账单价格", "运算方法" };
        private static readonly string[] BranchProfitResultHeaders = { "计费重量", "账单价格", "运算方法", "总部成本", "单票毛利" };
        private static readonly string[] CancelledStatusKeywords = { "退货", "退件", "拦截", "已取消", "取消", "关闭" };

        private static bool ShouldSkipSheet(string sheetName)
        {
            if (string.IsNullOrEmpty(sheetName)) return false;
            if (sheetName.Contains("核对分析报表", StringComparison.Ordinal)) return true;
            var keywords = Config.SkipSheetKeywords;
            if (keywords == null || keywords.Count == 0) return false;
            return keywords.Any(k => !string.IsNullOrWhiteSpace(k) && sheetName.Contains(k.Trim(), StringComparison.Ordinal));
        }

        public ExcelFeeProcessor(
            ExpressDatabase db,
            LogMessageDelegate logMessage = null,
            ProgressUpdateDelegate progressUpdate = null,
            ShouldCancelDelegate shouldCancel = null)
        {
            _db = db;
            _logMessage = logMessage ?? (_ => { });
            _progressUpdate = progressUpdate ?? ((_, _) => { });
            _shouldCancel = shouldCancel ?? (() => false);
        }

        public async Task<ReconcileBatchReport> ProcessExcelFilesAsync(
            string folderPath,
            bool isBranch,
            CancellationToken cancellationToken = default)
        {
            return await ProcessExcelFilesAsync(folderPath, isBranch, costEntityName: null, cancellationToken).ConfigureAwait(false);
        }

        public async Task<ReconcileBatchReport> ProcessExcelFilesAsync(
            string folderPath,
            bool isBranch,
            string costEntityName,
            CancellationToken cancellationToken = default)
        {
            var batchReport = new ReconcileBatchReport { IsBranchMode = isBranch };
            try
            {
                await Task.Run(() =>
                {
                    if (!Directory.Exists(folderPath))
                    {
                        _logMessage($"目录不存在：{folderPath}");
                        return;
                    }

                    // 1. 先转换所有旧版 .xls 文件
                    var xlsFilenames = Eppplushelpr.RetrieveFiles(folderPath, ".xls");
                    if (xlsFilenames.Count > 0)
                    {
                        _logMessage($"发现 {xlsFilenames.Count} 个 .xls 文件，开始转换为 .xlsx...");
                        Eppplushelpr.ConvertXlsToXlsx(xlsFilenames, msg => _logMessage(msg));
                    }

                    // 2. 重新扫描所有待处理的 .xlsx 文件并以此作为 totalFiles
                    var xlsxFilenames = Eppplushelpr.RetrieveFiles(folderPath, ".xlsx");
                    var totalFiles = xlsxFilenames.Count;
                    batchReport.TotalFiles = totalFiles;

                    _progressUpdate(0, Math.Max(1, totalFiles));
                    _logMessage($"开始处理，共发现 {totalFiles} 个 .xlsx 文件");

                    if (totalFiles == 0)
                    {
                        _logMessage("未找到可处理的 Excel 文件");
                        return;
                    }

                    // 批次级低密度重量缓存、SKU标准重量库、重复单号集合
                    var lowDenseCache = new Dictionary<(string Branch, string Product), (decimal Weight, string Detail)>();
                    var skuStandardMap = _db?.GetSkuWeightMap() ?? new Dictionary<string, SkuWeightStandard>(StringComparer.OrdinalIgnoreCase);
                    int ledgerTotalCount = _db?.GetTotalRecordCount() ?? 0;
                    var seenTrackingIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                    // 自动备份目录（仅在开启自动备份且确实有文件需要处理时按需创建）
                    string backupDir = Config.AutoBackupBeforeReconcile
                        ? Path.Combine(folderPath, $"_backup_{DateTime.Now:yyyyMMdd_HHmmss}")
                        : null;

                    var processedFiles = 0;
                    foreach (var filename in xlsxFilenames)
                    {
                        if (cancellationToken.IsCancellationRequested || _shouldCancel())
                        {
                            _logMessage("处理已被用户取消");
                            return;
                        }

                        // 跳过历史备份目录中的文件，避免重复核对备份
                        if (Path.GetDirectoryName(filename)?.Contains("_backup_", StringComparison.OrdinalIgnoreCase) == true)
                        {
                            processedFiles++;
                            _progressUpdate(processedFiles, totalFiles);
                            continue;
                        }

                        _logMessage($"[{processedFiles + 1}/{totalFiles}] 正在处理 {filename}");
                        var fileReport = ProcessSingleFile(
                            new FileInfo(filename), filename, folderPath, backupDir, isBranch, costEntityName,
                            lowDenseCache, skuStandardMap, ledgerTotalCount, seenTrackingIds, cancellationToken);
                        if (fileReport != null)
                        {
                            batchReport.MergeFrom(fileReport);
                        }
                        _logMessage($" {filename} 处理完成\r\n");

                        processedFiles++;
                        _progressUpdate(processedFiles, totalFiles);
                    }

                    _logMessage($"所有文件处理完成（共核对 {batchReport.TotalRows:N0} 票，发现多收/差价 {batchReport.OverchargeRows:N0} 票，重复 {batchReport.DuplicateRows:N0} 票，退件错收 {batchReport.CancelledChargeRows:N0} 票，幽灵单号 {batchReport.GhostRows:N0} 票，未匹配规则 {batchReport.UnmatchedRows:N0} 票，可追回差价 {batchReport.TotalOverchargeAmount:N2} 元）");
                }, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                _logMessage("处理已被用户取消");
            }
            catch (Exception ex)
            {
                _logMessage($"处理过程中发生错误: {ex.Message}");
            }
            return batchReport;
        }

        private ReconcileBatchReport ProcessSingleFile(
            FileInfo inputFile,
            string filename,
            string rootFolder,
            string backupDir,
            bool isBranch,
            string costEntityName,
            Dictionary<(string Branch, string Product), (decimal Weight, string Detail)> lowDenseCache,
            Dictionary<string, SkuWeightStandard> skuStandardMap,
            int ledgerTotalCount,
            HashSet<string> seenTrackingIds,
            CancellationToken cancellationToken)
        {
            var fileReport = new ReconcileBatchReport { IsBranchMode = isBranch };
            try
            {
                ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
                using var package = new ExcelPackage(inputFile);
                if (package.Workbook.Worksheets.Count == 0)
                {
                    _logMessage($"跳过 {filename} - 没有工作表");
                    return null;
                }

                bool modified = false;
                foreach (var sheet in package.Workbook.Worksheets.ToList())
                {
                    if (cancellationToken.IsCancellationRequested || _shouldCancel())
                        return fileReport;

                    _logMessage($"处理工作表: {sheet.Name}");

                    if (ShouldSkipSheet(sheet.Name))
                    {
                        _logMessage($"跳过退货/报表工作表: {sheet.Name}");
                        continue;
                    }

                    if (ProcessKdWorksheet(sheet, filename, isBranch, costEntityName, lowDenseCache, skuStandardMap, ledgerTotalCount, seenTrackingIds, fileReport, cancellationToken))
                        modified = true;

                    _logMessage($"处理工作表完成: {sheet.Name}");
                }

                if (modified)
                {
                    fileReport.ProcessedFiles = 1;
                    // 按配置决定是否在工作簿首位自动生成/刷新「核对分析报表」
                    if (Config.GenerateExcelSummarySheet)
                        Eppplushelpr.WriteReconcileSummarySheet(package, fileReport, isBranch);

                    if (!string.IsNullOrEmpty(backupDir))
                    {
                        TryBackupFile(filename, rootFolder, backupDir);
                    }

                    package.Save();
                    _logMessage($"已保存（含「核对分析报表」工作表）：{filename}");
                }
            }
            catch (InvalidDataException ex)
            {
                _logMessage($"文件 {filename} 格式错误或加密: {ex.Message}");
            }
            catch (IOException ex)
            {
                _logMessage($"文件 {filename} 读写异常（可能正被占用）: {ex.Message}");
            }
            catch (Exception ex)
            {
                _logMessage($"处理 {filename} 时发生错误: {ex.Message}");
            }
            return fileReport;
        }

        private void TryBackupFile(string sourceFile, string rootFolder, string backupDir)
        {
            try
            {
                var relative = Path.GetRelativePath(rootFolder, sourceFile);
                var targetPath = Path.Combine(backupDir, relative);
                var targetDir = Path.GetDirectoryName(targetPath);
                if (!string.IsNullOrEmpty(targetDir))
                    Directory.CreateDirectory(targetDir);
                File.Copy(sourceFile, targetPath, overwrite: true);
                _logMessage($"已自动备份原文件至：{targetPath}");
            }
            catch (Exception ex)
            {
                _logMessage($"自动备份失败（将继续处理）：{ex.Message}");
            }
        }

        private bool ProcessKdWorksheet(
            ExcelWorksheet worksheet,
            string filename,
            bool isBranch,
            string costEntityName,
            Dictionary<(string Branch, string Product), (decimal Weight, string Detail)> lowDenseCache,
            Dictionary<string, SkuWeightStandard> skuStandardMap,
            int ledgerTotalCount,
            HashSet<string> seenTrackingIds,
            ReconcileBatchReport fileReport,
            CancellationToken cancellationToken)
        {
            var matrix = Eppplushelpr.ReadWorksheetMatrix(worksheet, out int rows, out int cols);
            if (matrix == null || rows == 0 || cols == 0)
            {
                _logMessage($"工作表 {worksheet.Name} 为空，无数据行");
                return false;
            }

            var headRow = new List<string>(cols);
            for (int c = 0; c < cols; c++)
                headRow.Add(matrix[0, c]?.ToString() ?? string.Empty);

            if (headRow.Count == 0 || headRow.All(string.IsNullOrWhiteSpace))
            {
                _logMessage($"工作表 {worksheet.Name} 缺少表头，跳过处理");
                return false;
            }

            if (headRow.Any(header => SkipHeaderKeywords.Any(target => header.Contains(target, StringComparison.Ordinal))))
            {
                _logMessage($"跳过退货表: {worksheet.Name}");
                return false;
            }

            // 防重复追加列：若表尾已经是本工具之前核对追加的结果列，则先剥离再重新计算写入
            int effectiveCols = DetectOriginalColumnCount(headRow);
            if (effectiveCols < cols)
            {
                headRow = headRow.Take(effectiveCols).ToList();
                _logMessage($"检测到上次核对结果列，已自动清理旧结果列并重算: {worksheet.Name}");
            }

            var indices = MatchHeaderIndices(headRow);
            if (!ValidateHeader(indices, isBranch, out var errorMsg))
            {
                _logMessage($"{filename} - {worksheet.Name} 表头不全: {errorMsg}");
                return false;
            }

            bool calcGrossProfit = isBranch && !string.IsNullOrWhiteSpace(costEntityName);

            // 预加载当前工作表涉及的全部快递单号记录（消除逐行 N+1 查询）
            Dictionary<string, ExpressInfo> existingRecords = new(StringComparer.Ordinal);
            if (!isBranch && _db != null && indices.TryGetValue("ExpressNumId", out int numCol) && numCol >= 0 && numCol < effectiveCols)
            {
                var ids = new List<string>(rows);
                for (int r = 1; r < rows; r++)
                {
                    var id = matrix[r, numCol]?.ToString()?.Trim();
                    if (!string.IsNullOrEmpty(id))
                        ids.Add(id);
                }
                existingRecords = _db.GetExpressInfosByIds(ids);
            }

            int addedColCount = isBranch ? (calcGrossProfit ? 5 : 3) : 5;
            var headerRowData = new object[effectiveCols + addedColCount];
            for (int c = 0; c < effectiveCols; c++)
                headerRowData[c] = headRow[c];

            if (isBranch)
            {
                headerRowData[effectiveCols] = "计费重量";
                headerRowData[effectiveCols + 1] = "账单价格";
                headerRowData[effectiveCols + 2] = "运算方法";
                if (calcGrossProfit)
                {
                    headerRowData[effectiveCols + 3] = "总部成本";
                    headerRowData[effectiveCols + 4] = "单票毛利";
                }
            }
            else
            {
                headerRowData[effectiveCols] = "核对重量";
                headerRowData[effectiveCols + 1] = "核对价格";
                headerRowData[effectiveCols + 2] = "差价";
                headerRowData[effectiveCols + 3] = "提示";
                headerRowData[effectiveCols + 4] = "运算方法";
            }

            var sheetSummary = new ReconcileSheetSummary
            {
                FileName = Path.GetFileName(filename),
                SheetName = worksheet.Name
            };
            var newRows = new List<object[]>(rows) { headerRowData };
            var toUpdate = new List<ExpressInfo>();

            for (int r = 1; r < rows; r++)
            {
                if (cancellationToken.IsCancellationRequested || _shouldCancel())
                    return false;

                var oldCells = new object[effectiveCols];
                bool isEmptyRow = true;
                for (int c = 0; c < effectiveCols; c++)
                {
                    var v = matrix[r, c];
                    oldCells[c] = v;
                    if (v != null && !string.IsNullOrWhiteSpace(v.ToString()))
                        isEmptyRow = false;
                }

                if (isEmptyRow)
                    continue;

                var newRowData = ProcessDataRow(
                    oldCells, effectiveCols, indices, isBranch, costEntityName, existingRecords,
                    lowDenseCache, skuStandardMap, ledgerTotalCount, seenTrackingIds,
                    toUpdate, filename, worksheet.Name, r + 1, sheetSummary, fileReport);
                newRows.Add(newRowData);

                if (r % 1000 == 0)
                    _logMessage($"工作表 {worksheet.Name} 处理进度 {r}/{rows - 1} 行");
            }

            // 单事务批量回写数据库（仅更新数据库中已存在的单号）
            if (!isBranch && _db != null && toUpdate.Count > 0)
            {
                _db.BatchUpdateBillInfo(toUpdate);
            }

            if (newRows.Count > 0)
            {
                Eppplushelpr.WriteNewDataToWorksheet(worksheet, newRows);
                Eppplushelpr.StyleWorksheet(worksheet, newRows, indices, addedColCount);
            }

            if (sheetSummary.TotalRows > 0)
                fileReport.SheetSummaries.Add(sheetSummary);

            return true;
        }

        private static int DetectOriginalColumnCount(List<string> headRow)
        {
            if (headRow == null) return 0;
            int count = headRow.Count;
            if (EndsWithHeaders(headRow, count, StandardResultHeaders))
                return count - StandardResultHeaders.Length;
            if (EndsWithHeaders(headRow, count, BranchProfitResultHeaders))
                return count - BranchProfitResultHeaders.Length;
            if (EndsWithHeaders(headRow, count, BranchResultHeaders))
                return count - BranchResultHeaders.Length;
            return count;
        }

        private static bool EndsWithHeaders(List<string> headRow, int count, string[] suffix)
        {
            if (count <= suffix.Length) return false;
            int start = count - suffix.Length;
            for (int i = 0; i < suffix.Length; i++)
            {
                if (!string.Equals(headRow[start + i]?.Trim(), suffix[i], StringComparison.Ordinal))
                    return false;
            }
            return true;
        }

        /// <summary>
        /// 两轮优先级 + 已占用列去重表头匹配（彻底杜绝"重量"抢占"体积重量"、"单号"抢占"订单号"等冲突）
        /// </summary>
        public static Dictionary<string, int> MatchHeaderIndices(List<string> headRow)
        {
            var result = new Dictionary<string, int>();
            if (Config.FieldConfigs == null || headRow == null)
                return result;

            var trimmedHeaders = headRow.Select(h => h?.Trim() ?? string.Empty).ToArray();
            var usedColumns = new HashSet<int>();

            // 第 1 轮：精确相等匹配（忽略大小写）
            foreach (var config in Config.FieldConfigs)
            {
                if (config.Aliases == null || config.Aliases.Count == 0)
                    continue;

                for (int i = 0; i < trimmedHeaders.Length; i++)
                {
                    if (usedColumns.Contains(i) || string.IsNullOrEmpty(trimmedHeaders[i]))
                        continue;

                    if (config.Aliases.Any(alias =>
                        !string.IsNullOrWhiteSpace(alias) &&
                        string.Equals(trimmedHeaders[i], alias.Trim(), StringComparison.OrdinalIgnoreCase)))
                    {
                        result[config.FieldName] = i;
                        usedColumns.Add(i);
                        break;
                    }
                }
            }

            // 第 2 轮：对未匹配字段按别名长度降序做包含匹配（长别名优先），仅限未被占用的列
            var orderedCandidates = Config.FieldConfigs
                .Where(fc => !result.ContainsKey(fc.FieldName) && fc.Aliases != null)
                .SelectMany(fc => fc.Aliases
                    .Where(a => !string.IsNullOrWhiteSpace(a))
                    .Select(a => (fc.FieldName, Alias: a.Trim())))
                .OrderByDescending(x => x.Alias.Length)
                .ToList();

            foreach (var (fieldName, alias) in orderedCandidates)
            {
                if (result.ContainsKey(fieldName))
                    continue;

                for (int i = 0; i < trimmedHeaders.Length; i++)
                {
                    if (usedColumns.Contains(i) || string.IsNullOrEmpty(trimmedHeaders[i]))
                        continue;

                    if (trimmedHeaders[i].Contains(alias, StringComparison.OrdinalIgnoreCase))
                    {
                        result[fieldName] = i;
                        usedColumns.Add(i);
                        break;
                    }
                }
            }

            return result;
        }

        public static bool ValidateHeader(Dictionary<string, int> indices, out string error)
        {
            return ValidateHeader(indices, isBranch: false, out error);
        }

        public static bool ValidateHeader(Dictionary<string, int> indices, bool isBranch, out string error)
        {
            IEnumerable<Config.FieldConfig> requiredFields;
            if (isBranch)
            {
                // 网点结算模式校验关键 4 列：单号、客户、省份、重量
                var branchKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    "ExpressNumId", "CustomerName", "ToProvince", "Weight"
                };
                requiredFields = Config.FieldConfigs.Where(f => branchKeys.Contains(f.FieldName));
            }
            else
            {
                requiredFields = Config.FieldConfigs.Where(f => f.IsRequired);
            }

            var missing = requiredFields
                .Where(f => !indices.ContainsKey(f.FieldName) || indices[f.FieldName] < 0)
                .Select(f => $"{Config.GetFieldDisplayName(f.FieldName)}({string.Join("/", f.Aliases)})")
                .ToList();

            if (missing.Count > 0)
            {
                error = "缺少字段: " + string.Join("、", missing);
                return false;
            }

            error = string.Empty;
            return true;
        }

        private object[] ProcessDataRow(
            object[] oldCells,
            int originalColCount,
            Dictionary<string, int> headIndices,
            bool isBranch,
            string costEntityName,
            Dictionary<string, ExpressInfo> existingRecords,
            Dictionary<(string Branch, string Product), (decimal Weight, string Detail)> lowDenseCache,
            Dictionary<string, SkuWeightStandard> skuStandardMap,
            int ledgerTotalCount,
            HashSet<string> seenTrackingIds,
            List<ExpressInfo> toUpdate,
            string filePath,
            string sheetName,
            int excelRowNumber,
            ReconcileSheetSummary sheetSummary,
            ReconcileBatchReport fileReport)
        {
            object SafeGet(string key)
            {
                if (headIndices.TryGetValue(key, out int idx) && idx >= 0 && idx < oldCells.Length)
                    return oldCells[idx];
                return null;
            }

            decimal 账单价格 = AppHelpers.ParseDecimal(SafeGet("Amount"));
            string 电子面单号 = SafeGet("ExpressNumId")?.ToString()?.Trim() ?? string.Empty;
            string 账单网点名称 = SafeGet("BranchName")?.ToString()?.Trim() ?? string.Empty;
            string 客户名称 = SafeGet("CustomerName")?.ToString()?.Trim() ?? string.Empty;
            string 账单目的省 = SafeGet("ToProvince")?.ToString()?.Trim() ?? string.Empty;
            string 账单目的市 = SafeGet("ToCity")?.ToString()?.Trim() ?? string.Empty;
            decimal 账单计费重量 = AppHelpers.ParseDecimal(SafeGet("Weight"));
            decimal 快递中心称重 = AppHelpers.ParseDecimal(SafeGet("ActualWeight"));
            decimal 快递体积重量 = AppHelpers.ParseDecimal(SafeGet("VolumetricWeight"));
            string 长宽高 = SafeGet("Lengthwidthandheight")?.ToString()?.Trim() ?? string.Empty;
            var 账单时间 = ExpressRateLoader.ParseDate(SafeGet("CreateTime"), isExpiry: false);
            if (账单时间 == DateTime.MinValue)
                账单时间 = DateTime.Today;

            var 结算对象 = isBranch ? 客户名称 : 账单网点名称;
            bool calcGrossProfit = isBranch && !string.IsNullOrWhiteSpace(costEntityName);
            int addedColCount = isBranch ? (calcGrossProfit ? 5 : 3) : 5;

            if (string.IsNullOrEmpty(电子面单号) || string.IsNullOrEmpty(结算对象) || string.IsNullOrEmpty(账单目的省))
            {
                var unchanged = new object[originalColCount + addedColCount];
                Array.Copy(oldCells, unchanged, originalColCount);
                return unchanged;
            }

            decimal 预计重量 = 0m;
            string msg = string.Empty;
            ExpressInfo kdInfo;
            bool hasExistingRecord = false;
            var auditTags = new List<string>();
            string primaryCategory = string.Empty;
            bool isDuplicate = false;
            bool isGhost = false;
            bool isCancelledCharge = false;
            bool isSkuOverweight = false;

            // 1. 同批次重复单号稽核
            if (seenTrackingIds != null && !seenTrackingIds.Add(电子面单号))
            {
                isDuplicate = true;
                auditTags.Add("【重复结算单号】");
                primaryCategory = "重复结算";
                fileReport.DuplicateRows++;
            }

            if (isBranch)
            {
                kdInfo = new ExpressInfo
                {
                    ExpressNumId = 电子面单号,
                    BranchName = 结算对象,
                    ToProvince = 账单目的省,
                    ToCity = 账单目的市,
                    ChargeableWeight = 账单计费重量,
                    ChargeableAmount = 账单价格,
                    Lengthwidthandheight = 长宽高
                };
            }
            else if (existingRecords.TryGetValue(电子面单号, out var existing))
            {
                hasExistingRecord = true;
                // 2. 跨月重复结算检测（保留原账单金额/日期比对）
                if (!isDuplicate && existing.ChargeableAmount > 0m && existing.CreateTime.HasValue &&
                    Math.Abs((账单时间.Date - existing.CreateTime.Value.Date).TotalDays) > 15)
                {
                    isDuplicate = true;
                    auditTags.Add($"【疑似跨月重复结算:历史{existing.CreateTime.Value:yyyy-MM-dd}已计{existing.ChargeableAmount:0.00}元】");
                    primaryCategory = "重复结算";
                    fileReport.DuplicateRows++;
                }

                // 3. 退件/拦截/取消订单仍收费稽核
                var combinedStatus = $"{existing.OrderStatus} {existing.Status}";
                if (账单价格 > 0m && CancelledStatusKeywords.Any(k => combinedStatus.Contains(k, StringComparison.OrdinalIgnoreCase)))
                {
                    isCancelledCharge = true;
                    auditTags.Add($"【退件/取消仍收费:{combinedStatus.Trim()}】");
                    if (string.IsNullOrEmpty(primaryCategory)) primaryCategory = "退件错收";
                    fileReport.CancelledChargeRows++;
                }

                kdInfo = existing;
                kdInfo.BranchName = 结算对象;
                if (Config.EnableLowDenseWeightCheck)
                    (预计重量, msg) = GetCachedLowDenseWeight(kdInfo, lowDenseCache);

                if (string.IsNullOrEmpty(kdInfo.ToCity) || string.IsNullOrEmpty(kdInfo.ToProvince))
                {
                    kdInfo.ToProvince = 账单目的省;
                    kdInfo.ToCity = 账单目的市;
                }

                kdInfo.ChargeableAmount = 账单价格;
                kdInfo.ChargeableWeight = 账单计费重量;
                kdInfo.Lengthwidthandheight = 长宽高;
                if (预计重量 > 账单计费重量 && 预计重量 > 0)
                    预计重量 = 账单计费重量;

                toUpdate.Add(kdInfo);
            }
            else
            {
                // 4. 台账无记录 / 幽灵单号（仅在台账已有数据时触发，避免新用户空库误报）
                if (ledgerTotalCount > 0)
                {
                    isGhost = true;
                    auditTags.Add("【台账无记录/幽灵单号】");
                    if (string.IsNullOrEmpty(primaryCategory)) primaryCategory = "幽灵单号";
                    fileReport.GhostRows++;
                }

                kdInfo = new ExpressInfo
                {
                    ExpressNumId = 电子面单号,
                    BranchName = 结算对象,
                    ToProvince = 账单目的省,
                    ToCity = 账单目的市,
                    ChargeableWeight = 账单计费重量,
                    ChargeableAmount = 账单价格,
                    Lengthwidthandheight = 长宽高
                };
            }

            // 5. SKU 标准重量库复核（人工锁定或样本>=3）
            if (!isBranch && skuStandardMap != null && !string.IsNullOrWhiteSpace(kdInfo.ProductInfo) &&
                skuStandardMap.TryGetValue(kdInfo.ProductInfo.Trim(), out var skuStd) &&
                skuStd.StandardWeightKg > 0m && (skuStd.IsLocked || skuStd.SampleCount >= 3))
            {
                var diffThreshold = Config.WeightDiffThresholdKg >= 0m ? Config.WeightDiffThresholdKg : 0.1m;
                if (账单计费重量 - skuStd.StandardWeightKg > diffThreshold)
                {
                    isSkuOverweight = true;
                    auditTags.Add($"【超SKU标准重:{skuStd.StandardWeightKg:0.##}kg{(skuStd.IsLocked ? "(锁定)" : "")}】");
                    if (string.IsNullOrEmpty(primaryCategory)) primaryCategory = "超SKU标准重";
                    fileReport.SkuOverweightRows++;
                }
            }

            // 6. 大件/超重/偏远地区附加费智能识别提醒
            bool hasSurchargeNote = false;
            if (Config.EnableSurchargeAudit)
            {
                var surchargeNote = DetectSurchargeReminder(kdInfo.ToProvince, kdInfo.ToCity, kdInfo.ToAddress, 长宽高, 账单计费重量);
                if (!string.IsNullOrEmpty(surchargeNote))
                {
                    hasSurchargeNote = true;
                    auditTags.Add(surchargeNote);
                }
            }

            // 核心重量计算
            var 最终重量 = CalculateFinalWeight(快递体积重量, 快递中心称重, 账单计费重量, 预计重量);

            // 单次规则选择 + 单次计算（金额与运算说明严格同源）
            var rule = ExpressTool.SelectRule(kdInfo.BranchName, kdInfo.ToProvince, kdInfo.ToCity, 账单时间);
            var calcResult = ExpressTool.CalculateDetailed(rule, 最终重量);
            decimal 实际价格 = calcResult.TotalFee;
            string 运算方法 = calcResult.Description;
            decimal 差价;
            string 提示;

            if (!calcResult.IsValid)
            {
                // 未匹配到规则或重量越界：绝不将 999999 写入数据库或 Excel 求和列
                if (isBranch)
                {
                    实际价格 = 0m;
                    差价 = 0m;
                    提示 = string.Empty;
                }
                else
                {
                    实际价格 = 账单价格;
                    最终重量 = 账单计费重量;
                    差价 = 0m;
                    提示 = $"未匹配到资费规则({calcResult.Description})";
                    if (string.IsNullOrEmpty(primaryCategory)) primaryCategory = "未匹配规则";
                }
            }
            else
            {
                if (!isBranch && hasExistingRecord)
                    kdInfo.CalculatedFee = 实际价格;

                差价 = 实际价格 - 账单价格;
                提示 = GenerateAlertMessage(kdInfo, 最终重量, 账单计费重量, 差价);

                if (!isBranch)
                {
                    if (差价 < 0)
                    {
                        提示 = string.IsNullOrEmpty(提示) ? msg : $"{提示}{msg}";
                        if (string.IsNullOrEmpty(primaryCategory)) primaryCategory = "资费多收";
                    }
                    else if (Config.OnlyFlagOvercharge)
                    {
                        提示 = string.Empty;
                        运算方法 = string.Empty;
                        实际价格 = 账单价格;
                        最终重量 = 账单计费重量;
                        差价 = 0m;
                    }
                }
            }

            if (auditTags.Count > 0 && !isBranch)
            {
                var joinedTags = string.Join(" ", auditTags);
                提示 = string.IsNullOrWhiteSpace(提示) ? joinedTags : $"{提示} {joinedTags}";
            }

            // 网点模式：总部成本价与单票毛利核算
            decimal costAmount = 0m;
            decimal grossProfit = 0m;
            bool isNegativeProfit = false;
            if (calcGrossProfit)
            {
                var costRule = ExpressTool.SelectRule(costEntityName, kdInfo.ToProvince, kdInfo.ToCity, 账单时间);
                var costCalc = ExpressTool.CalculateDetailed(costRule, 最终重量);
                if (costCalc.IsValid)
                {
                    costAmount = costCalc.TotalFee;
                    grossProfit = 实际价格 - costAmount;
                    fileReport.TotalCostAmount += costAmount;
                    fileReport.TotalGrossProfit += grossProfit;
                    if (grossProfit < 0m)
                    {
                        isNegativeProfit = true;
                        fileReport.NegativeProfitRows++;
                        primaryCategory = "负毛利倒贴";
                        运算方法 = string.IsNullOrEmpty(运算方法)
                            ? $"【负毛利倒贴:{grossProfit:0.00}元】"
                            : $"{运算方法} 【负毛利倒贴:{grossProfit:0.00}元】";
                    }
                }
            }

            var rowResult = new object[originalColCount + addedColCount];
            Array.Copy(oldCells, rowResult, originalColCount);

            if (isBranch)
            {
                rowResult[originalColCount] = 最终重量;
                rowResult[originalColCount + 1] = 实际价格;
                rowResult[originalColCount + 2] = 运算方法;
                if (calcGrossProfit)
                {
                    rowResult[originalColCount + 3] = costAmount;
                    rowResult[originalColCount + 4] = grossProfit;
                }
            }
            else
            {
                rowResult[originalColCount] = 最终重量;
                rowResult[originalColCount + 1] = 实际价格;
                rowResult[originalColCount + 2] = 差价;
                rowResult[originalColCount + 3] = 提示;
                rowResult[originalColCount + 4] = 运算方法;
            }

            // 汇总报表统计与异常明细收集
            bool isUnmatched = !calcResult.IsValid;
            bool isOvercharge = !isBranch && calcResult.IsValid && 差价 < 0;
            bool hasAuditAnomaly = isDuplicate || isGhost || isCancelledCharge || isSkuOverweight || isNegativeProfit || (hasSurchargeNote && isOvercharge);
            sheetSummary.TotalRows++;
            sheetSummary.TotalBillAmount += 账单价格;
            sheetSummary.TotalCalculatedAmount += 实际价格;
            if (isUnmatched)
                sheetSummary.UnmatchedRows++;
            else if (isOvercharge)
            {
                sheetSummary.OverchargeRows++;
                sheetSummary.OverchargeAmount += -差价;
            }
            else
                sheetSummary.NormalRows++;

            fileReport.RecordRow(kdInfo.ToProvince, 结算对象, kdInfo.ProductInfo, 账单价格, 实际价格, isOvercharge, isUnmatched);

            if (isOvercharge || isUnmatched || hasAuditAnomaly)
            {
                fileReport.Anomalies.Add(new ReconcileAnomalyItem
                {
                    FileName = Path.GetFileName(filePath),
                    FilePath = filePath,
                    SheetName = sheetName,
                    RowNumber = excelRowNumber,
                    TrackingId = 电子面单号,
                    EntityName = 结算对象,
                    Province = kdInfo.ToProvince,
                    City = kdInfo.ToCity,
                    ProductInfo = kdInfo.ProductInfo,
                    BillWeight = 账单计费重量,
                    FinalWeight = 最终重量,
                    BillAmount = 账单价格,
                    CalculatedAmount = 实际价格,
                    Diff = 差价,
                    Alert = 提示,
                    Formula = 运算方法,
                    IsUnmatched = isUnmatched,
                    BillDate = 账单时间,
                    AnomalyCategory = string.IsNullOrEmpty(primaryCategory) ? (isUnmatched ? "未匹配规则" : "资费多收") : primaryCategory,
                    CostAmount = costAmount,
                    GrossProfit = grossProfit
                });
            }

            return rowResult;
        }

        public static string DetectSurchargeReminder(string province, string city, string address, string dimensions, decimal billWeightKg)
        {
            var notes = new List<string>();

            // 1. 解析长宽高检查单边超长（支持 * / x / X / × / / 分隔）
            if (!string.IsNullOrWhiteSpace(dimensions) && Config.OversizeSingleSideCm > 0m)
            {
                var parts = dimensions.Split(new[] { '*', 'x', 'X', '×', '/', ',', ' ' }, StringSplitOptions.RemoveEmptyEntries);
                decimal maxSide = 0m;
                foreach (var p in parts)
                {
                    if (decimal.TryParse(p.Trim(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var side) && side > maxSide)
                        maxSide = side;
                }
                if (maxSide > Config.OversizeSingleSideCm)
                    notes.Add($"【超长件:{maxSide:0.#}cm,参考附加费{Config.OversizeExtraFee:0.##}元】");
            }

            // 2. 超重提醒
            if (Config.OverweightThresholdKg > 0m && billWeightKg > Config.OverweightThresholdKg)
                notes.Add($"【超重件:{billWeightKg:0.##}kg】");

            // 3. 偏远/乡镇地区关键词提醒
            if (Config.RemoteAreaKeywords != null && Config.RemoteAreaKeywords.Count > 0)
            {
                var fullAddr = $"{province} {city} {address}";
                var matchedKw = Config.RemoteAreaKeywords.FirstOrDefault(k =>
                    !string.IsNullOrWhiteSpace(k) && fullAddr.Contains(k.Trim(), StringComparison.OrdinalIgnoreCase));
                if (!string.IsNullOrEmpty(matchedKw))
                    notes.Add($"【偏远/乡镇提醒:{matchedKw.Trim()},参考派费{Config.RemoteAreaExtraFee:0.##}元】");
            }

            return string.Join("", notes);
        }

        private (decimal Weight, string Detail) GetCachedLowDenseWeight(
            ExpressInfo info,
            Dictionary<(string Branch, string Product), (decimal Weight, string Detail)> cache)
        {
            if (_db == null || info == null || string.IsNullOrEmpty(info.ProductInfo))
                return (0m, string.Empty);

            var key = (info.BranchName ?? string.Empty, info.ProductInfo);
            if (cache.TryGetValue(key, out var cached))
                return cached;

            var weight = _db.GetLowDenseWeightZone(info, out var detail);
            var entry = (weight, detail);
            cache[key] = entry;
            return entry;
        }

        private static decimal CalculateFinalWeight(
            decimal volumeWeight,
            decimal actualWeight,
            decimal billWeight,
            decimal erpWeight)
        {
            if (erpWeight > 0)
                return erpWeight;

            var physicalWeight = Math.Max(volumeWeight, actualWeight);
            return Math.Max(physicalWeight, billWeight);
        }

        private static string GenerateAlertMessage(
            ExpressInfo kdInfo,
            decimal finalWeight,
            decimal billWeight,
            decimal priceDiff)
        {
            if (kdInfo == null)
                return "未找到快递记录";

            var threshold = Config.WeightDiffThresholdKg >= 0m ? Config.WeightDiffThresholdKg : 0.1m;
            if (Math.Abs(finalWeight - billWeight) > threshold)
                return $"重量差异\t实际重量:{finalWeight}kg vs 账单重量:{billWeight}kg \r\n";

            if (priceDiff != 0)
                return $"价格差异: {priceDiff}元";

            return "正常";
        }
    }
}
