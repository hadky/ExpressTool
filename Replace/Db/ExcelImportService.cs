using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using ExcelDataReader;
using ExpressTools.ExcelFeeChecker;
using ExpressTools.helper;
using OfficeOpenXml;

namespace ExpressTools
{
    public class ExcelImportService
    {
        public delegate void ProgressHandler(int processed, int total, string currentSheet);
        public event ProgressHandler ProgressChanged;

        private readonly ExpressDatabase _db;
        private const int BatchSize = 2000;
        private const int ProgressThrottleStep = 200;
        private const int MaxHeaderScanRows = 10;

        private static readonly string[] InvalidTrackingPlaceholders =
        {
            "暂无单号", "无单号", "未发货", "待发货", "暂无", "无", "null", "none", "n/a", "-", "--", "—", "/"
        };

        private static readonly string[] OrderIdExcludeKeywords =
        {
            "订单号", "订单编号", "子单号", "原始单号", "内部单号", "交易号", "商户单号", "售后单号", "退款单号", "退货单号", "系统单号", "店铺单号", "平台单号", "流水号"
        };

        private static readonly string[] ProvinceSuffixes =
        {
            "维吾尔自治区", "壮族自治区", "回族自治区", "特别行政区", "自治区", "省", "市"
        };

        private static readonly string[] CitySuffixes =
        {
            "自治州", "地区", "林区", "市", "盟", "县"
        };

        private static readonly HashSet<string> Municipalities = new(StringComparer.Ordinal)
        {
            "北京", "天津", "上海", "重庆"
        };

        private static readonly List<(string CanonicalProvince, List<string> ProvinceAliases, List<(string CanonicalCity, string ShortName)> Cities)> CachedGeoEntries = BuildGeoCache();

        static ExcelImportService()
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        }

        public ExcelImportService(ExpressDatabase db)
        {
            _db = db;
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
        }

        #region 公开数据模型

        public class ImportSheetPlan
        {
            public string SheetName { get; set; }
            public string DetectedProfile { get; set; } = "通用智能识别";
            public int HeaderRowIndex { get; set; }
            public string[] Headers { get; set; } = Array.Empty<string>();
            public Dictionary<string, int> ColumnMapping { get; set; } = new(StringComparer.Ordinal);
            public Dictionary<string, int> DefaultColumnMapping { get; set; } = new(StringComparer.Ordinal);
            public Dictionary<int, string> SampleValues { get; set; } = new();
            public int TotalDataRows { get; set; }
            public int ValidRowCount { get; set; }
            public bool IncludeInImport { get; set; } = true;

            internal object[,] Matrix { get; set; }
            internal int Rows { get; set; }
            internal int Cols { get; set; }

            public void ResetMappingToDetected()
            {
                ColumnMapping = new Dictionary<string, int>(DefaultColumnMapping, StringComparer.Ordinal);
                RecountValidRows();
            }

            public void RecountValidRows()
            {
                if (Matrix == null || !ColumnMapping.TryGetValue("ExpressNumId", out int numCol) || numCol < 0 || numCol >= Cols)
                {
                    ValidRowCount = 0;
                    return;
                }

                int count = 0;
                for (int r = HeaderRowIndex + 1; r < Rows; r++)
                {
                    if (!string.IsNullOrEmpty(CleanTrackingNumber(Matrix[r, numCol])))
                        count++;
                }
                ValidRowCount = count;
            }
        }

        public class ImportFileAnalysis
        {
            public string FilePath { get; set; }
            public string FileName { get; set; }
            public string FileFormat { get; set; }
            public List<ImportSheetPlan> Sheets { get; } = new();
            public string ErrorMessage { get; set; }

            public bool HasImportableSheet =>
                Sheets.Any(s => s.IncludeInImport && s.ColumnMapping.ContainsKey("ExpressNumId"));
        }

        public class ImportResult
        {
            public bool Success { get; set; }
            public string Message { get; set; }
            public int Added { get; set; }
            public int Updated { get; set; }
            public int Skipped { get; set; }
            public int SkippedRows { get; set; }
            public int SkippedSheets { get; set; }
            public int Failed { get; set; }
            public List<string> DetectedProfiles { get; } = new();
            public List<string> ErrorDetails { get; } = new();
        }

        #endregion

        #region 公开入口：分析 / 预览 / 执行导入

        public ImportFileAnalysis AnalyzeFile(string filePath)
        {
            var ext = Path.GetExtension(filePath)?.ToLowerInvariant() ?? string.Empty;
            var analysis = new ImportFileAnalysis
            {
                FilePath = filePath,
                FileName = Path.GetFileName(filePath),
                FileFormat = ext switch
                {
                    ".xlsx" => "XLSX",
                    ".xls" => "XLS",
                    ".csv" => "CSV",
                    _ => ext.TrimStart('.').ToUpperInvariant()
                }
            };

            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            {
                analysis.ErrorMessage = "文件不存在或无法访问";
                return analysis;
            }

            try
            {
                var rawSheets = ReadFileSheets(filePath, ext);
                if (rawSheets.Count == 0)
                {
                    analysis.ErrorMessage = "文件中未找到可读取的工作表或数据行";
                    return analysis;
                }

                foreach (var (sheetName, matrix, rows, cols) in rawSheets)
                {
                    if (matrix == null || rows <= 1 || cols <= 0)
                        continue;

                    int headerRowIndex = DetectHeaderRowIndex(matrix, rows, cols);
                    var headers = new string[cols];
                    for (int c = 0; c < cols; c++)
                        headers[c] = matrix[headerRowIndex, c]?.ToString()?.Trim() ?? string.Empty;

                    var mapping = GetColumnMapping(headers);
                    var profile = DetectSourceProfile(headers, mapping);

                    // 优先应用用户保存的自定义 ERP 列映射模板（重合度 >= 65%）
                    var matchedTemplate = WorkspaceProfileManager.FindBestMatchingTemplate(headers, 0.65);
                    if (matchedTemplate != null)
                    {
                        var tplMapping = WorkspaceProfileManager.ApplyTemplateToHeaders(matchedTemplate, headers);
                        if (tplMapping.ContainsKey("ExpressNumId"))
                        {
                            mapping = tplMapping;
                            profile = $"自定义模板：{matchedTemplate.Name}";
                        }
                    }

                    var samples = ExtractSampleValues(matrix, headerRowIndex, rows, cols);

                    var plan = new ImportSheetPlan
                    {
                        SheetName = sheetName,
                        DetectedProfile = profile,
                        HeaderRowIndex = headerRowIndex,
                        Headers = headers,
                        ColumnMapping = mapping,
                        DefaultColumnMapping = new Dictionary<string, int>(mapping, StringComparer.Ordinal),
                        SampleValues = samples,
                        TotalDataRows = Math.Max(0, rows - headerRowIndex - 1),
                        IncludeInImport = mapping.ContainsKey("ExpressNumId"),
                        Matrix = matrix,
                        Rows = rows,
                        Cols = cols
                    };
                    plan.RecountValidRows();
                    analysis.Sheets.Add(plan);
                }

                if (analysis.Sheets.Count == 0)
                {
                    analysis.ErrorMessage = "工作表为空或行数不足（至少需要表头与 1 行数据）";
                }
            }
            catch (Exception ex)
            {
                analysis.ErrorMessage = $"解析文件失败: {ex.Message}";
            }

            return analysis;
        }

        /// <summary>
        /// 基于当前列映射构建前 N 行清洗后的预览记录（供导入预览弹窗实时刷新）
        /// </summary>
        public List<ExpressInfo> BuildPreviewRows(ImportSheetPlan sheet, int maxRows = 5)
        {
            var preview = new List<ExpressInfo>();
            if (sheet?.Matrix == null || maxRows <= 0)
                return preview;

            bool hasNumCol = sheet.ColumnMapping.TryGetValue("ExpressNumId", out int numCol) && numCol >= 0 && numCol < sheet.Cols;
            var gramCols = GetGramWeightColumnSet(sheet.Headers, sheet.ColumnMapping);

            for (int r = sheet.HeaderRowIndex + 1; r < sheet.Rows && preview.Count < maxRows; r++)
            {
                string expressNum = hasNumCol ? CleanTrackingNumber(sheet.Matrix[r, numCol]) : string.Empty;
                if (hasNumCol && string.IsNullOrEmpty(expressNum))
                    continue;

                if (!hasNumCol)
                {
                    bool anyNonEmpty = false;
                    for (int c = 0; c < sheet.Cols; c++)
                    {
                        if (!string.IsNullOrWhiteSpace(sheet.Matrix[r, c]?.ToString()))
                        {
                            anyNonEmpty = true;
                            break;
                        }
                    }
                    if (!anyNonEmpty) continue;
                }

                var entity = BuildEntityFromRow(sheet, r, expressNum, gramCols);
                preview.Add(entity);
            }

            return preview;
        }

        public ImportResult ImportFromExcel(
            string filePath,
            bool updateExisting = true,
            CancellationToken cancellationToken = default)
        {
            var analysis = AnalyzeFile(filePath);
            if (!string.IsNullOrEmpty(analysis.ErrorMessage))
            {
                return new ImportResult
                {
                    Success = false,
                    Message = $"导入失败: {analysis.ErrorMessage}"
                };
            }

            return ImportWithPlan(analysis, updateExisting, cancellationToken);
        }

        public ImportResult ImportWithPlan(
            ImportFileAnalysis analysis,
            bool updateExisting = true,
            CancellationToken cancellationToken = default)
        {
            var result = new ImportResult();
            if (analysis == null)
            {
                result.Message = "导入计划为空";
                return result;
            }

            try
            {
                var selectedPlans = new List<ImportSheetPlan>();
                int totalRows = 0;

                foreach (var plan in analysis.Sheets)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    if (!plan.IncludeInImport || plan.Matrix == null || !plan.ColumnMapping.ContainsKey("ExpressNumId"))
                    {
                        result.SkippedSheets++;
                        continue;
                    }

                    plan.RecountValidRows();
                    totalRows += plan.ValidRowCount;
                    selectedPlans.Add(plan);

                    if (!string.IsNullOrWhiteSpace(plan.DetectedProfile) && !result.DetectedProfiles.Contains(plan.DetectedProfile))
                        result.DetectedProfiles.Add(plan.DetectedProfile);
                }

                int processedRows = 0;
                var batch = new List<ExpressInfo>(BatchSize);

                foreach (var plan in selectedPlans)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    int numCol = plan.ColumnMapping["ExpressNumId"];
                    var gramCols = GetGramWeightColumnSet(plan.Headers, plan.ColumnMapping);

                    for (int r = plan.HeaderRowIndex + 1; r < plan.Rows; r++)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        try
                        {
                            var expressNum = CleanTrackingNumber(plan.Matrix[r, numCol]);
                            if (string.IsNullOrEmpty(expressNum))
                            {
                                result.SkippedRows++;
                                continue;
                            }

                            var entity = BuildEntityFromRow(plan, r, expressNum, gramCols);
                            batch.Add(entity);

                            if (batch.Count >= BatchSize)
                            {
                                FlushBatch(batch, updateExisting, result, cancellationToken);
                            }

                            processedRows++;
                            if (processedRows % ProgressThrottleStep == 0 || processedRows == totalRows)
                            {
                                ProgressChanged?.Invoke(processedRows, Math.Max(1, totalRows), plan.SheetName);
                            }
                        }
                        catch (OperationCanceledException)
                        {
                            throw;
                        }
                        catch (Exception ex)
                        {
                            result.Failed++;
                            if (result.ErrorDetails.Count < 50)
                                result.ErrorDetails.Add($"工作表 '{plan.SheetName}' 行 {r + 1} 处理失败: {ex.Message}");
                        }
                    }
                }

                if (batch.Count > 0)
                {
                    FlushBatch(batch, updateExisting, result, cancellationToken);
                }

                ProgressChanged?.Invoke(1, 1, "完成");
                result.Success = selectedPlans.Count > 0;
                result.Message = GenerateResultMessage(result);
            }
            catch (OperationCanceledException)
            {
                result.Message = "导入操作已取消";
            }
            catch (Exception ex)
            {
                result.Message = $"导入失败: {ex.Message}";
            }

            return result;
        }

        #endregion

        #region 多格式读取（XLSX / XLS / CSV）

        private static List<(string SheetName, object[,] Matrix, int Rows, int Cols)> ReadFileSheets(string filePath, string ext)
        {
            if (ext == ".csv")
                return ReadCsvSheets(filePath);

            if (ext == ".xls")
                return ReadXlsSheets(filePath);

            return ReadXlsxSheets(filePath);
        }

        private static List<(string SheetName, object[,] Matrix, int Rows, int Cols)> ReadXlsxSheets(string filePath)
        {
            var result = new List<(string, object[,], int, int)>();
            using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var package = new ExcelPackage(stream);
            foreach (var ws in package.Workbook.Worksheets)
            {
                var matrix = Eppplushelpr.ReadWorksheetMatrix(ws, out int rows, out int cols);
                if (matrix != null && rows > 0 && cols > 0)
                    result.Add((ws.Name, matrix, rows, cols));
            }
            return result;
        }

        private static List<(string SheetName, object[,] Matrix, int Rows, int Cols)> ReadXlsSheets(string filePath)
        {
            var result = new List<(string, object[,], int, int)>();
            using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var reader = ExcelReaderFactory.CreateBinaryReader(stream);

            do
            {
                var rowsList = new List<object[]>();
                int maxCols = 0;
                while (reader.Read())
                {
                    int fieldCount = reader.FieldCount;
                    if (fieldCount > maxCols) maxCols = fieldCount;
                    var row = new object[fieldCount];
                    for (int c = 0; c < fieldCount; c++)
                        row[c] = reader.GetValue(c);
                    rowsList.Add(row);
                }

                if (rowsList.Count > 0 && maxCols > 0)
                {
                    var matrix = new object[rowsList.Count, maxCols];
                    for (int r = 0; r < rowsList.Count; r++)
                    {
                        var row = rowsList[r];
                        for (int c = 0; c < row.Length; c++)
                            matrix[r, c] = row[c];
                    }
                    result.Add((reader.Name ?? "Sheet1", matrix, rowsList.Count, maxCols));
                }
            } while (reader.NextResult());

            return result;
        }

        private static List<(string SheetName, object[,] Matrix, int Rows, int Cols)> ReadCsvSheets(string filePath)
        {
            var result = new List<(string, object[,], int, int)>();
            byte[] bytes;
            using (var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var ms = new MemoryStream())
            {
                stream.CopyTo(ms);
                bytes = ms.ToArray();
            }

            if (bytes.Length == 0)
                return result;

            var content = DecodeTextAuto(bytes);
            if (string.IsNullOrWhiteSpace(content))
                return result;

            char delimiter = DetectCsvDelimiter(content);
            var parsedRows = ParseDelimitedText(content, delimiter);
            if (parsedRows.Count == 0)
                return result;

            int maxCols = parsedRows.Max(r => r.Count);
            if (maxCols == 0)
                return result;

            var matrix = new object[parsedRows.Count, maxCols];
            for (int r = 0; r < parsedRows.Count; r++)
            {
                var row = parsedRows[r];
                for (int c = 0; c < row.Count; c++)
                    matrix[r, c] = row[c];
            }

            result.Add((Path.GetFileNameWithoutExtension(filePath), matrix, parsedRows.Count, maxCols));
            return result;
        }

        private static string DecodeTextAuto(byte[] bytes)
        {
            // UTF-8 BOM
            if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
                return Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);

            // UTF-16 LE/BE BOM
            if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
                return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);
            if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
                return Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2);

            // 尝试严格 UTF-8
            try
            {
                var strictUtf8 = new UTF8Encoding(false, true);
                return strictUtf8.GetString(bytes);
            }
            catch (DecoderFallbackException)
            {
                // 回退 GB18030（兼容 GBK / GB2312）
                return Encoding.GetEncoding("GB18030").GetString(bytes);
            }
        }

        private static char DetectCsvDelimiter(string content)
        {
            var firstLineEnd = content.IndexOfAny(new[] { '\r', '\n' });
            var sample = firstLineEnd > 0 ? content.Substring(0, firstLineEnd) : content;
            int commaCount = sample.Count(ch => ch == ',');
            int tabCount = sample.Count(ch => ch == '\t');
            return tabCount > commaCount ? '\t' : ',';
        }

        private static List<List<string>> ParseDelimitedText(string content, char delimiter)
        {
            var rows = new List<List<string>>();
            var currentRow = new List<string>();
            var field = new StringBuilder();
            bool inQuotes = false;

            for (int i = 0; i < content.Length; i++)
            {
                char ch = content[i];

                if (inQuotes)
                {
                    if (ch == '"')
                    {
                        if (i + 1 < content.Length && content[i + 1] == '"')
                        {
                            field.Append('"');
                            i++;
                        }
                        else
                        {
                            inQuotes = false;
                        }
                    }
                    else
                    {
                        field.Append(ch);
                    }
                    continue;
                }

                // 兼容 Excel CSV 防科学计数法前缀 ="123456"
                if (ch == '=' && field.Length == 0 && i + 1 < content.Length && content[i + 1] == '"')
                {
                    field.Append('=');
                    inQuotes = true;
                    i++;
                    continue;
                }

                if (ch == '"' && field.Length == 0)
                {
                    inQuotes = true;
                }
                else if (ch == delimiter)
                {
                    currentRow.Add(field.ToString());
                    field.Clear();
                }
                else if (ch == '\r' || ch == '\n')
                {
                    if (ch == '\r' && i + 1 < content.Length && content[i + 1] == '\n')
                        i++;

                    currentRow.Add(field.ToString());
                    field.Clear();

                    if (currentRow.Any(cell => !string.IsNullOrWhiteSpace(cell)))
                        rows.Add(currentRow);
                    currentRow = new List<string>();
                }
                else
                {
                    field.Append(ch);
                }
            }

            if (field.Length > 0 || currentRow.Count > 0)
            {
                currentRow.Add(field.ToString());
                if (currentRow.Any(cell => !string.IsNullOrWhiteSpace(cell)))
                    rows.Add(currentRow);
            }

            return rows;
        }

        #endregion

        #region 智能表头探测、列映射与 ERP/平台识别

        private static int DetectHeaderRowIndex(object[,] matrix, int rows, int cols)
        {
            int scanLimit = Math.Min(MaxHeaderScanRows, rows);
            int bestRow = 0;
            double bestScore = -1;
            double row0Score = 0;

            for (int r = 0; r < scanLimit; r++)
            {
                double score = ScoreHeaderRow(matrix, r, cols);
                if (r == 0) row0Score = score;
                if (score > bestScore)
                {
                    bestScore = score;
                    bestRow = r;
                }
            }

            // 第 0 行本身就是有效表头且与最高分相同时优先保持第 0 行
            if (row0Score >= 2 && row0Score >= bestScore)
                return 0;

            return bestScore > 0 ? bestRow : 0;
        }

        private static double ScoreHeaderRow(object[,] matrix, int rowIndex, int cols)
        {
            if (Config.ColumnAliases == null || Config.ColumnAliases.Count == 0)
                return 0;

            double score = 0;
            var matchedFields = new HashSet<string>(StringComparer.Ordinal);
            int nonEmptyCount = 0;

            for (int c = 0; c < cols; c++)
            {
                var raw = matrix[rowIndex, c]?.ToString()?.Trim();
                if (string.IsNullOrEmpty(raw))
                    continue;

                nonEmptyCount++;
                // 过长的单元格不太可能是表头，跳过以免标题说明行误加分
                if (raw.Length > 28)
                    continue;

                var norm = StripUnitSuffix(raw);
                bool hit = false;

                foreach (var kv in Config.ColumnAliases)
                {
                    if (matchedFields.Contains(kv.Key) || kv.Value == null)
                        continue;

                    if (kv.Key == "ExpressNumId" && IsLikelyOrderIdHeader(raw))
                        continue;

                    bool exact = kv.Value.Any(a =>
                        raw.Equals(a, StringComparison.OrdinalIgnoreCase) ||
                        (!string.IsNullOrEmpty(norm) && norm.Equals(StripUnitSuffix(a), StringComparison.OrdinalIgnoreCase)));

                    if (exact)
                    {
                        matchedFields.Add(kv.Key);
                        score += kv.Key == "ExpressNumId" ? 5.0 : 2.0;
                        hit = true;
                        break;
                    }
                }

                if (!hit)
                {
                    foreach (var kv in Config.ColumnAliases)
                    {
                        if (matchedFields.Contains(kv.Key) || kv.Value == null)
                            continue;

                        if (kv.Key == "ExpressNumId" && IsLikelyOrderIdHeader(raw))
                            continue;

                        if (kv.Value.Any(a => !string.IsNullOrWhiteSpace(a) && a.Length >= 2 &&
                                              raw.Contains(a, StringComparison.OrdinalIgnoreCase)))
                        {
                            matchedFields.Add(kv.Key);
                            score += kv.Key == "ExpressNumId" ? 3.5 : 1.0;
                            break;
                        }
                    }
                }
            }

            if (nonEmptyCount < 2)
                return 0;

            return score;
        }

        private static bool IsLikelyOrderIdHeader(string header)
        {
            if (string.IsNullOrWhiteSpace(header))
                return false;

            // 若同时明确写了快递单号/运单号/物流单号，则不排除
            if (header.Contains("快递单", StringComparison.OrdinalIgnoreCase) ||
                header.Contains("运单", StringComparison.OrdinalIgnoreCase) ||
                header.Contains("物流单", StringComparison.OrdinalIgnoreCase) ||
                header.Contains("面单", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            return OrderIdExcludeKeywords.Any(k => header.Contains(k, StringComparison.OrdinalIgnoreCase));
        }

        private static Dictionary<string, int> GetColumnMapping(string[] headers)
        {
            var mapping = new Dictionary<string, int>(StringComparer.Ordinal);
            if (Config.ColumnAliases == null || headers == null)
                return mapping;

            int cols = headers.Length;
            var normalizedHeaders = new string[cols];
            for (int c = 0; c < cols; c++)
                normalizedHeaders[c] = StripUnitSuffix(headers[c]);

            var usedCols = new HashSet<int>();

            // 第一遍：精确匹配（忽略大小写与 (kg)/(g) 单位后缀）
            for (int c = 0; c < cols; c++)
            {
                var header = headers[c];
                var normHeader = normalizedHeaders[c];
                if (string.IsNullOrEmpty(header))
                    continue;

                foreach (var field in Config.ColumnAliases)
                {
                    if (mapping.ContainsKey(field.Key) || field.Value == null)
                        continue;

                    if (field.Key == "ExpressNumId" && IsLikelyOrderIdHeader(header))
                        continue;

                    if (field.Value.Any(alias =>
                            header.Equals(alias, StringComparison.OrdinalIgnoreCase) ||
                            (!string.IsNullOrEmpty(normHeader) && normHeader.Equals(StripUnitSuffix(alias), StringComparison.OrdinalIgnoreCase))))
                    {
                        mapping[field.Key] = c;
                        usedCols.Add(c);
                        break;
                    }
                }
            }

            // 第二遍：子串包含匹配，全局按别名长度降序竞争，防止短别名抢占长列名
            var candidates = new List<(string FieldKey, string Alias)>();
            foreach (var field in Config.ColumnAliases)
            {
                if (mapping.ContainsKey(field.Key) || field.Value == null)
                    continue;

                foreach (var alias in field.Value)
                {
                    if (!string.IsNullOrWhiteSpace(alias))
                        candidates.Add((field.Key, alias));
                }
            }

            foreach (var (fieldKey, alias) in candidates.OrderByDescending(x => x.Alias.Length))
            {
                if (mapping.ContainsKey(fieldKey))
                    continue;

                for (int c = 0; c < cols; c++)
                {
                    if (usedCols.Contains(c) || string.IsNullOrEmpty(headers[c]))
                        continue;

                    if (fieldKey == "ExpressNumId" && IsLikelyOrderIdHeader(headers[c]))
                        continue;

                    if (headers[c].Contains(alias, StringComparison.OrdinalIgnoreCase))
                    {
                        mapping[fieldKey] = c;
                        usedCols.Add(c);
                        break;
                    }
                }
            }

            return mapping;
        }

        private static string DetectSourceProfile(string[] headers, Dictionary<string, int> mapping)
        {
            if (headers == null || headers.Length == 0 || !mapping.ContainsKey("ExpressNumId"))
                return "未识别单号列";

            bool HasAny(params string[] keywords) =>
                headers.Any(h => !string.IsNullOrEmpty(h) &&
                                 keywords.Any(k => h.Contains(k, StringComparison.OrdinalIgnoreCase)));

            int Score(params (string Keyword, int Weight)[] rules)
            {
                int total = 0;
                foreach (var (kw, w) in rules)
                {
                    if (headers.Any(h => !string.IsNullOrEmpty(h) && h.Contains(kw, StringComparison.OrdinalIgnoreCase)))
                        total += w;
                }
                return total;
            }

            var profiles = new List<(string Name, int Score)>
            {
                ("聚水潭 ERP", Score(("线上订单号", 3), ("内部订单号", 3), ("货品摘要", 2), ("实称重量", 2), ("店铺名称", 1), ("快递单号", 1))),
                ("旺店通 ERP", Score(("原始单号", 3), ("货品摘要", 2), ("出库时间", 2), ("估算重量", 2), ("估重", 2), ("物流公司", 1), ("物流单号", 1))),
                ("抖音小店订单", Score(("主订单编号", 4), ("子订单编号", 3), ("选购商品", 3), ("物流单号", 1))),
                ("淘宝/天猫/1688 订单", Score(("宝贝标题", 4), ("买家会员名", 3), ("订单编号", 2), ("收货地址", 2), ("物流单号", 1))),
                ("拼多多订单", Score(("商家备注", 2), ("商品规格", 2), ("收件省", 2), ("收件市", 2), ("快递单号", 1), ("订单号", 1), ("拼多多", 4))),
                ("京东/快手/小红书订单", Score(("京东订单号", 5), ("快手订单号", 5), ("小红书订单号", 5), ("包裹号", 2), ("运单号", 1))),
                ("快递网点账单", Score(("运费结算", 3), ("总部结算重量", 3), ("面单网点", 3), ("营销公司", 3), ("结算重量", 2), ("应收金额", 2))),
                ("物流轨迹查询表", Score(("物流状态", 3), ("签收时间", 2), ("最新时间", 3), ("最新至今", 3), ("时效", 2)))
            };

            var best = profiles.OrderByDescending(p => p.Score).First();
            if (best.Score >= 4)
                return best.Name;

            if (HasAny("出库日期", "出库时间") && HasAny("商品信息", "商品名称"))
                return "通用发货出库表";

            return "通用智能识别";
        }

        private static Dictionary<int, string> ExtractSampleValues(object[,] matrix, int headerRowIndex, int rows, int cols)
        {
            var samples = new Dictionary<int, string>();
            int maxScan = Math.Min(rows, headerRowIndex + 30);
            for (int c = 0; c < cols; c++)
            {
                for (int r = headerRowIndex + 1; r < maxScan; r++)
                {
                    var val = matrix[r, c]?.ToString()?.Trim();
                    if (!string.IsNullOrEmpty(val))
                    {
                        samples[c] = val.Length > 60 ? val.Substring(0, 60) + "…" : val;
                        break;
                    }
                }
            }
            return samples;
        }

        #endregion

        #region 数据清洗与实体构建

        /// <summary>
        /// 智能清洗快递单号：防止 double 科学计数法失真，剥离 Excel 防科学计数法前缀 ="..." / '...' / 空白，多单号取首个有效单号
        /// </summary>
        public static string CleanTrackingNumber(object rawValue)
        {
            if (rawValue == null || rawValue == DBNull.Value)
                return string.Empty;

            string text;
            switch (rawValue)
            {
                case long l:
                    text = l.ToString("0", CultureInfo.InvariantCulture);
                    break;
                case int i:
                    text = i.ToString("0", CultureInfo.InvariantCulture);
                    break;
                case decimal dec:
                    text = decimal.Truncate(dec) == dec
                        ? dec.ToString("0", CultureInfo.InvariantCulture)
                        : dec.ToString(CultureInfo.InvariantCulture);
                    break;
                case double d:
                    if (double.IsNaN(d) || double.IsInfinity(d))
                        return string.Empty;
                    text = Math.Abs(d % 1) < 1e-9
                        ? d.ToString("0", CultureInfo.InvariantCulture)
                        : d.ToString("R", CultureInfo.InvariantCulture);
                    break;
                case float f:
                    if (float.IsNaN(f) || float.IsInfinity(f))
                        return string.Empty;
                    text = Math.Abs(f % 1) < 1e-5
                        ? f.ToString("0", CultureInfo.InvariantCulture)
                        : f.ToString("R", CultureInfo.InvariantCulture);
                    break;
                default:
                    text = rawValue.ToString();
                    break;
            }

            if (string.IsNullOrWhiteSpace(text))
                return string.Empty;

            text = text.Trim().Trim('\t', '\r', '\n');

            // 处理 Excel CSV 常见防科学计数法包裹：="777331339868982"
            if (text.StartsWith("=\"", StringComparison.Ordinal) && text.EndsWith("\"", StringComparison.Ordinal) && text.Length >= 3)
            {
                text = text.Substring(2, text.Length - 3).Trim();
            }
            else if (text.StartsWith("=", StringComparison.Ordinal))
            {
                text = text.Substring(1).Trim();
            }

            // 剥离首尾引号/单引号（包括中文引号和 Excel 强制文本单引号 '）
            text = text.Trim().Trim('\'', '"', '‘', '’', '“', '”').Trim();

            // 若文本形如科学计数法（如 "7.77331E+14"），尝试还原整数字符串
            if ((text.Contains('E') || text.Contains('e')) &&
                decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var sciDec) &&
                decimal.Truncate(sciDec) == sciDec)
            {
                text = sciDec.ToString("0", CultureInfo.InvariantCulture);
            }

            // 处理一单多包裹逗号/分号分隔，取首个有效单号
            if (text.IndexOfAny(new[] { ',', '，', ';', '；', '\n', '\r' }) >= 0)
            {
                var parts = text.Split(new[] { ',', '，', ';', '；', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
                text = parts.Select(p => p.Trim().Trim('\'', '"')).FirstOrDefault(p => !string.IsNullOrEmpty(p)) ?? string.Empty;
            }

            // 移除单号内部空白
            if (text.Contains(' ') || text.Contains('\t'))
                text = new string(text.Where(ch => !char.IsWhiteSpace(ch)).ToArray());

            if (string.IsNullOrEmpty(text))
                return string.Empty;

            if (InvalidTrackingPlaceholders.Any(p => text.Equals(p, StringComparison.OrdinalIgnoreCase)))
                return string.Empty;

            return text;
        }

        /// <summary>
        /// 从合并收货地址中自动提取省份与城市（复用 CityDict.ProvinceCityDict）
        /// </summary>
        public static bool ExtractProvinceCityFromAddress(string address, out string province, out string city)
        {
            province = string.Empty;
            city = string.Empty;

            if (string.IsNullOrWhiteSpace(address))
                return false;

            var cleaned = address.Trim().TrimStart(' ', '\t', ',', '，', ';', '；', '、');
            if (cleaned.Length < 2)
                return false;

            // 先匹配省份前缀
            (string CanonicalProvince, List<string> ProvinceAliases, List<(string CanonicalCity, string ShortName)> Cities)? matchedEntry = null;
            string remaining = cleaned;

            foreach (var entry in CachedGeoEntries)
            {
                foreach (var alias in entry.ProvinceAliases)
                {
                    if (cleaned.StartsWith(alias, StringComparison.Ordinal))
                    {
                        matchedEntry = entry;
                        remaining = cleaned.Substring(alias.Length).TrimStart(' ', '\t', ',', '，', '-', '/');
                        break;
                    }
                }
                if (matchedEntry.HasValue) break;
            }

            if (matchedEntry.HasValue)
            {
                var entry = matchedEntry.Value;
                province = entry.CanonicalProvince;

                if (Municipalities.Contains(entry.CanonicalProvince))
                {
                    city = entry.CanonicalProvince + "市";
                    return true;
                }

                // 在剩余地址中优先匹配完整城市名，其次匹配去后缀简称
                foreach (var (canonicalCity, _) in entry.Cities)
                {
                    if (remaining.StartsWith(canonicalCity, StringComparison.Ordinal))
                    {
                        city = canonicalCity;
                        return true;
                    }
                }

                foreach (var (canonicalCity, shortName) in entry.Cities)
                {
                    if (shortName.Length >= 2 && remaining.StartsWith(shortName, StringComparison.Ordinal))
                    {
                        city = canonicalCity;
                        return true;
                    }
                }

                // 兼容省和市之间有额外分隔或市名位于前 12 个字符内
                var head = remaining.Length > 12 ? remaining.Substring(0, 12) : remaining;
                foreach (var (canonicalCity, _) in entry.Cities)
                {
                    if (head.Contains(canonicalCity, StringComparison.Ordinal))
                    {
                        city = canonicalCity;
                        return true;
                    }
                }

                return true;
            }

            // 地址未写省份时，尝试从城市名反推省份与城市（如 "广州市天河区..."）
            var addrHead = cleaned.Length > 10 ? cleaned.Substring(0, 10) : cleaned;
            foreach (var entry in CachedGeoEntries)
            {
                foreach (var (canonicalCity, shortName) in entry.Cities)
                {
                    if (addrHead.StartsWith(canonicalCity, StringComparison.Ordinal) ||
                        (shortName.Length >= 2 && addrHead.StartsWith(shortName + "市", StringComparison.Ordinal)))
                    {
                        province = entry.CanonicalProvince;
                        city = canonicalCity;
                        return true;
                    }
                }
            }

            return false;
        }

        private static List<(string CanonicalProvince, List<string> ProvinceAliases, List<(string CanonicalCity, string ShortName)> Cities)> BuildGeoCache()
        {
            var list = new List<(string, List<string>, List<(string, string)>)>();
            if (CityDict.ProvinceCityDict == null)
                return list;

            foreach (var kv in CityDict.ProvinceCityDict)
            {
                var canonical = kv.Key.EndsWith("省", StringComparison.Ordinal)
                    ? kv.Key.Substring(0, kv.Key.Length - 1)
                    : kv.Key;

                var aliases = new List<string> { kv.Key };
                if (canonical != kv.Key) aliases.Add(canonical);
                foreach (var suf in ProvinceSuffixes)
                {
                    var candidate = canonical + suf;
                    if (!aliases.Contains(candidate))
                        aliases.Add(candidate);
                }
                aliases = aliases.OrderByDescending(a => a.Length).ToList();

                var cities = new List<(string CanonicalCity, string ShortName)>();
                foreach (var rawCity in kv.Value ?? Enumerable.Empty<string>())
                {
                    if (string.IsNullOrWhiteSpace(rawCity)) continue;
                    // 跳过带有大段括号说明的条目
                    if (rawCity.Contains('（') || rawCity.Contains('('))
                        continue;

                    string shortName = rawCity;
                    foreach (var suf in CitySuffixes)
                    {
                        if (shortName.EndsWith(suf, StringComparison.Ordinal) && shortName.Length > suf.Length + 1)
                        {
                            shortName = shortName.Substring(0, shortName.Length - suf.Length);
                            break;
                        }
                    }
                    cities.Add((rawCity, shortName));
                }

                cities = cities.OrderByDescending(c => c.CanonicalCity.Length).ToList();
                list.Add((canonical, aliases, cities));
            }

            return list;
        }

        private static ExpressInfo BuildEntityFromRow(
            ImportSheetPlan plan,
            int rowIndex,
            string expressNum,
            HashSet<string> gramWeightFields)
        {
            var entity = new ExpressInfo { ExpressNumId = expressNum };
            string productSpec = null;

            foreach (var kv in plan.ColumnMapping)
            {
                var fieldName = kv.Key;
                int colIndex = kv.Value;
                if (colIndex < 0 || colIndex >= plan.Cols)
                    continue;

                var rawVal = plan.Matrix[rowIndex, colIndex];
                if (fieldName == "ProductSpec")
                {
                    productSpec = rawVal?.ToString()?.Trim();
                    continue;
                }

                bool convertGramToKg = gramWeightFields.Contains(fieldName);
                ApplyField(entity, fieldName, rawVal, convertGramToKg);
            }

            // 组合商品信息与商品规格
            if (!string.IsNullOrWhiteSpace(productSpec))
            {
                if (string.IsNullOrWhiteSpace(entity.ProductInfo))
                    entity.ProductInfo = productSpec;
                else if (!entity.ProductInfo.Contains(productSpec, StringComparison.OrdinalIgnoreCase))
                    entity.ProductInfo = $"{entity.ProductInfo} [{productSpec}]";
            }

            // 若缺少省份或城市且存在收货详细地址，自动拆分提取省市
            if (!string.IsNullOrWhiteSpace(entity.ToAddress) &&
                (string.IsNullOrWhiteSpace(entity.ToProvince) || string.IsNullOrWhiteSpace(entity.ToCity)))
            {
                if (ExtractProvinceCityFromAddress(entity.ToAddress, out var parsedProv, out var parsedCity))
                {
                    if (string.IsNullOrWhiteSpace(entity.ToProvince) && !string.IsNullOrEmpty(parsedProv))
                        entity.ToProvince = parsedProv;
                    if (string.IsNullOrWhiteSpace(entity.ToCity) && !string.IsNullOrEmpty(parsedCity))
                        entity.ToCity = parsedCity;
                }
            }

            // 分支名称兜底
            if (string.IsNullOrWhiteSpace(entity.BranchName) && !string.IsNullOrWhiteSpace(entity.ExpressCompany))
                entity.BranchName = entity.ExpressCompany;
            else if (string.IsNullOrWhiteSpace(entity.ExpressCompany) && !string.IsNullOrWhiteSpace(entity.BranchName))
                entity.ExpressCompany = entity.BranchName;

            return entity;
        }

        private static HashSet<string> GetGramWeightColumnSet(string[] headers, Dictionary<string, int> mapping)
        {
            var set = new HashSet<string>(StringComparer.Ordinal);
            if (headers == null || mapping == null)
                return set;

            foreach (var field in new[] { "Weight", "ChargeableWeight", "VolumetricWeight", "CenterWeight" })
            {
                if (mapping.TryGetValue(field, out int col) && col >= 0 && col < headers.Length)
                {
                    if (IsGramUnitHeader(headers[col]))
                        set.Add(field);
                }
            }
            return set;
        }

        private static bool IsGramUnitHeader(string header)
        {
            if (string.IsNullOrWhiteSpace(header))
                return false;

            var trimmed = header.Trim();
            int openIdx = trimmed.LastIndexOfAny(new[] { '(', '（', '[', '【' });
            if (openIdx >= 0)
            {
                int closeIdx = trimmed.IndexOfAny(new[] { ')', '）', ']', '】' }, openIdx);
                if (closeIdx > openIdx)
                {
                    var inside = trimmed.Substring(openIdx + 1, closeIdx - openIdx - 1).Trim();
                    return string.Equals(inside, "g", StringComparison.OrdinalIgnoreCase) || inside == "克";
                }
            }
            return false;
        }

        private static string StripUnitSuffix(string header)
        {
            if (string.IsNullOrWhiteSpace(header))
                return string.Empty;

            var trimmed = header.Trim();
            int openIdx = trimmed.LastIndexOfAny(new[] { '(', '（' });
            if (openIdx > 0 && (trimmed.EndsWith(")") || trimmed.EndsWith("）")))
            {
                var inside = trimmed.Substring(openIdx + 1, trimmed.Length - openIdx - 2).Trim();
                if (string.Equals(inside, "kg", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(inside, "g", StringComparison.OrdinalIgnoreCase) ||
                    inside == "千克" || inside == "公斤" || inside == "克")
                {
                    return trimmed.Substring(0, openIdx).Trim();
                }
            }
            return trimmed;
        }

        private static void ApplyField(ExpressInfo data, string fieldName, object rawValue, bool convertGramToKg)
        {
            switch (fieldName)
            {
                case "ExpressNumId":
                    var cleaned = CleanTrackingNumber(rawValue);
                    if (!string.IsNullOrEmpty(cleaned))
                        data.ExpressNumId = cleaned;
                    break;
                case "ExpressCompany":
                    data.ExpressCompany = rawValue?.ToString()?.Trim();
                    break;
                case "From":
                    data.From = rawValue?.ToString()?.Trim();
                    break;
                case "BranchName":
                    data.BranchName = rawValue?.ToString()?.Trim();
                    break;
                case "ProductInfo":
                    data.ProductInfo = rawValue?.ToString()?.Trim();
                    break;
                case "Lengthwidthandheight":
                    data.Lengthwidthandheight = rawValue?.ToString()?.Trim();
                    break;
                case "Status":
                    data.Status = rawValue?.ToString()?.Trim();
                    break;
                case "OrderStatus":
                    data.OrderStatus = rawValue?.ToString()?.Trim();
                    break;
                case "ToProvince":
                    data.ToProvince = rawValue?.ToString()?.Trim();
                    break;
                case "ToCity":
                    data.ToCity = rawValue?.ToString()?.Trim();
                    break;
                case "ToAddress":
                    data.ToAddress = rawValue?.ToString()?.Trim();
                    break;
                case "Weight":
                    data.Weight = ParseWeightDecimal(rawValue, convertGramToKg);
                    break;
                case "VolumetricWeight":
                    data.VolumetricWeight = ParseWeightDecimal(rawValue, convertGramToKg);
                    break;
                case "CenterWeight":
                    data.CenterWeight = ParseWeightDecimal(rawValue, convertGramToKg);
                    break;
                case "ChargeableWeight":
                    data.ChargeableWeight = ParseWeightDecimal(rawValue, convertGramToKg);
                    break;
                case "ChargeableAmount":
                    data.ChargeableAmount = AppHelpers.ParseDecimal(rawValue);
                    break;
                case "CalculatedFee":
                    data.CalculatedFee = AppHelpers.ParseDecimal(rawValue);
                    break;
                case "CreateTime":
                    data.CreateTime = ParseNullableDate(rawValue);
                    break;
                case "DeliveryTime":
                    data.DeliveryTime = ParseNullableDate(rawValue);
                    break;
            }
        }

        private static decimal ParseWeightDecimal(object rawValue, bool convertGramToKg)
        {
            var val = AppHelpers.ParseDecimal(rawValue);
            return convertGramToKg ? val / 1000m : val;
        }

        private static DateTime? ParseNullableDate(object rawValue)
        {
            if (rawValue == null || rawValue == DBNull.Value)
                return null;

            if (rawValue is DateTime dt)
                return dt;

            if (rawValue is double oaDouble)
            {
                try { return DateTime.FromOADate(oaDouble); }
                catch { return null; }
            }

            var str = rawValue.ToString()?.Trim();
            if (string.IsNullOrEmpty(str))
                return null;

            // 兼容 Excel CSV ="2026-12-01 10:00:00" 与前导单引号
            if (str.StartsWith("=\"", StringComparison.Ordinal) && str.EndsWith("\"", StringComparison.Ordinal) && str.Length >= 3)
                str = str.Substring(2, str.Length - 3).Trim();
            str = str.Trim('\'', '"', '\t');

            if (DateTime.TryParse(str, CultureInfo.CurrentCulture, DateTimeStyles.None, out var parsedCur))
                return parsedCur;

            if (DateTime.TryParse(str, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedInv))
                return parsedInv;

            return null;
        }

        private void FlushBatch(
            List<ExpressInfo> batch,
            bool updateExisting,
            ImportResult result,
            CancellationToken cancellationToken)
        {
            var (added, updated, skipped) = _db.BulkUpsertExpressInfos(batch, updateExisting, cancellationToken);
            result.Added += added;
            result.Updated += updated;
            result.Skipped += skipped;
            batch.Clear();
        }

        private static string GenerateResultMessage(ImportResult result)
        {
            var profileText = result.DetectedProfiles.Count > 0
                ? $"识别来源：{string.Join("、", result.DetectedProfiles)}\n"
                : string.Empty;

            var message = $"{profileText}导入完成：新增 {result.Added} 条，更新 {result.Updated} 条，" +
                          $"跳过 {result.Skipped} 条（已存在），{result.SkippedRows} 条（无有效单号），" +
                          $"{result.SkippedSheets} 个工作表（未勾选或无单号列），失败 {result.Failed} 条";

            if (result.Failed > 0 && result.ErrorDetails.Count > 0)
            {
                message += $"\n\n前5个错误：\n{string.Join("\n", result.ErrorDetails.Take(5))}";
            }

            return message;
        }

        #endregion
    }
}
