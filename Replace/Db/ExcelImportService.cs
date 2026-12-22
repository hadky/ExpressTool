using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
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

        private enum SheetType
        {
            Unknown,
            Bill,
            Query,
            Outbound,
            Mixed
        }

        private sealed class WorksheetPlan
        {
            public string Name { get; init; }
            public SheetType SheetType { get; init; }
            public Dictionary<string, int> ColumnMapping { get; init; }
            public object[,] Matrix { get; init; }
            public int Rows { get; init; }
            public int Cols { get; init; }
        }

        public ExcelImportService(ExpressDatabase db)
        {
            _db = db;
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
        }

        public ImportResult ImportFromExcel(
            string filePath,
            bool updateExisting = true,
            CancellationToken cancellationToken = default)
        {
            var result = new ImportResult();

            try
            {
                using var package = new ExcelPackage(new FileInfo(filePath));
                var plans = new List<WorksheetPlan>();
                int totalRows = 0;

                // 第一遍：一次性读取工作表二维数组并确定映射与有效总行数
                foreach (var worksheet in package.Workbook.Worksheets)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    var matrix = Eppplushelpr.ReadWorksheetMatrix(worksheet, out int rows, out int cols);
                    if (matrix == null || rows <= 1 || cols == 0)
                    {
                        result.SkippedSheets++;
                        continue;
                    }

                    var (sheetType, confidence) = DetectSheetTypeWithConfidence(matrix, cols);
                    if (confidence < 0.2 || sheetType == SheetType.Unknown)
                    {
                        result.SkippedSheets++;
                        continue;
                    }

                    var mapping = GetColumnMapping(matrix, cols);
                    if (!mapping.TryGetValue("ExpressNumId", out int numCol))
                    {
                        result.SkippedSheets++;
                        continue;
                    }

                    int validInSheet = 0;
                    for (int r = 1; r < rows; r++)
                    {
                        if (!string.IsNullOrWhiteSpace(matrix[r, numCol]?.ToString()))
                            validInSheet++;
                    }

                    totalRows += validInSheet;
                    plans.Add(new WorksheetPlan
                    {
                        Name = worksheet.Name,
                        SheetType = sheetType,
                        ColumnMapping = mapping,
                        Matrix = matrix,
                        Rows = rows,
                        Cols = cols
                    });
                }

                int processedRows = 0;
                var batch = new List<ExpressInfo>(BatchSize);

                // 第二遍：零反射强类型构建对象 + 分批单事务 Upsert
                foreach (var plan in plans)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var numCol = plan.ColumnMapping["ExpressNumId"];

                    for (int r = 1; r < plan.Rows; r++)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        try
                        {
                            var expressNum = plan.Matrix[r, numCol]?.ToString()?.Trim();
                            if (string.IsNullOrEmpty(expressNum))
                            {
                                result.SkippedRows++;
                                continue;
                            }

                            var entity = new ExpressInfo { ExpressNumId = expressNum };
                            ApplyFieldsBySheetType(entity, plan.Matrix, r, plan.ColumnMapping, plan.SheetType);
                            if (string.IsNullOrWhiteSpace(entity.BranchName) && !string.IsNullOrWhiteSpace(entity.ExpressCompany))
                                entity.BranchName = entity.ExpressCompany;
                            batch.Add(entity);

                            if (batch.Count >= BatchSize)
                            {
                                FlushBatch(batch, updateExisting, result, cancellationToken);
                            }

                            processedRows++;
                            if (processedRows % ProgressThrottleStep == 0 || processedRows == totalRows)
                            {
                                ProgressChanged?.Invoke(processedRows, Math.Max(1, totalRows), plan.Name);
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
                                result.ErrorDetails.Add($"工作表 '{plan.Name}' 行 {r + 1} 处理失败: {ex.Message}");
                        }
                    }
                }

                if (batch.Count > 0)
                {
                    FlushBatch(batch, updateExisting, result, cancellationToken);
                }

                ProgressChanged?.Invoke(1, 1, "完成");
                result.Success = true;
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
            var message = $"导入完成: 新增 {result.Added} 条, 更新 {result.Updated} 条, " +
                          $"跳过 {result.Skipped} 条(已存在), {result.SkippedRows} 条(无单号), " +
                          $"{result.SkippedSheets} 个工作表(无单号列或类型未知), 失败 {result.Failed} 条";

            if (result.Failed > 0 && result.ErrorDetails.Count > 0)
            {
                message += $"\n\n前5个错误:\n{string.Join("\n", result.ErrorDetails.Take(5))}";
            }

            return message;
        }

        private static (SheetType Type, double Confidence) DetectSheetTypeWithConfidence(object[,] matrix, int cols)
        {
            var headers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int c = 0; c < cols; c++)
            {
                var h = matrix[0, c]?.ToString()?.Trim();
                if (!string.IsNullOrEmpty(h))
                    headers.Add(h);
            }

            if (Config.SheetTypeSignatures == null || Config.SheetTypeSignatures.Count == 0)
                return (SheetType.Unknown, 0);

            var ordered = Config.SheetTypeSignatures
                .Select(kv => new KeyValuePair<string, double>(kv.Key, CalculateMatchScore(headers, kv.Value)))
                .OrderByDescending(x => x.Value)
                .ToList();

            var best = ordered[0];
            var secondBest = ordered.Count > 1 ? ordered[1] : new KeyValuePair<string, double>("Unknown", 0);

            var bestType = Enum.TryParse<SheetType>(best.Key, out var parsed) ? parsed : SheetType.Unknown;
            double sigCount = Config.SheetTypeSignatures.TryGetValue(best.Key, out var sig) && sig.Count > 0 ? sig.Count : 1;
            double confidence = best.Value / sigCount;

            if (best.Value < 1)
                return (SheetType.Unknown, 0);

            if (secondBest.Value == 0 || best.Value > secondBest.Value * 1.5)
                return (bestType, confidence);

            double maxSigCount = Config.SheetTypeSignatures.Values.Max(x => x.Count);
            return (SheetType.Mixed, best.Value / (maxSigCount > 0 ? maxSigCount : 1));
        }

        private static double CalculateMatchScore(HashSet<string> headers, List<string> signatures)
        {
            if (signatures == null) return 0;

            double score = 0;
            foreach (var signature in signatures)
            {
                if (headers.Contains(signature))
                    score += 1;
                else if (headers.Any(h => h.Contains(signature, StringComparison.OrdinalIgnoreCase)))
                    score += 0.7;
            }
            return score;
        }

        private static Dictionary<string, int> GetColumnMapping(object[,] matrix, int cols)
        {
            var mapping = new Dictionary<string, int>(StringComparer.Ordinal);
            if (Config.ColumnAliases == null)
                return mapping;

            var headers = new string[cols];
            var normalizedHeaders = new string[cols];
            for (int c = 0; c < cols; c++)
            {
                var raw = matrix[0, c]?.ToString()?.Trim() ?? string.Empty;
                headers[c] = raw;
                normalizedHeaders[c] = StripUnitSuffix(raw);
            }

            var usedCols = new HashSet<int>();

            // 第一遍：精确匹配（忽略大小写及末尾 (kg)/(g) 单位后缀），防止 "重量(kg)" 抢占 "结算重量(kg)"
            for (int c = 0; c < cols; c++)
            {
                var header = headers[c];
                var normHeader = normalizedHeaders[c];
                if (string.IsNullOrEmpty(header))
                    continue;

                foreach (var field in Config.ColumnAliases)
                {
                    if (mapping.ContainsKey(field.Key))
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

            // 第二遍：对未匹配字段做子串包含匹配，全局按别名长度降序竞争，
            // 确保 "结算重量" (len=4) 永远优先于 "重量" (len=2) 匹配 "结算重量(kg)"！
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

        private static void ApplyFieldsBySheetType(
            ExpressInfo data,
            object[,] matrix,
            int rowIndex,
            Dictionary<string, int> mapping,
            SheetType sheetType)
        {
            IEnumerable<string> fields;
            if (sheetType == SheetType.Mixed || sheetType == SheetType.Unknown)
            {
                fields = mapping.Keys;
            }
            else if (Config.UpdateFieldsByType.TryGetValue(sheetType.ToString(), out var configured))
            {
                fields = configured;
            }
            else
            {
                return;
            }

            foreach (var fieldName in fields)
            {
                if (!mapping.TryGetValue(fieldName, out int colIndex))
                    continue;

                ApplyField(data, fieldName, matrix[rowIndex, colIndex]);
            }
        }

        /// <summary>
        /// 零反射强类型赋值（已修复遗漏 CenterWeight 的 Bug）
        /// </summary>
        private static void ApplyField(ExpressInfo data, string fieldName, object rawValue)
        {
            switch (fieldName)
            {
                case "ExpressNumId":
                    data.ExpressNumId = rawValue?.ToString()?.Trim();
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
                    data.Weight = AppHelpers.ParseDecimal(rawValue);
                    break;
                case "VolumetricWeight":
                    data.VolumetricWeight = AppHelpers.ParseDecimal(rawValue);
                    break;
                case "CenterWeight":
                    data.CenterWeight = AppHelpers.ParseDecimal(rawValue);
                    break;
                case "ChargeableWeight":
                    data.ChargeableWeight = AppHelpers.ParseDecimal(rawValue);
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

            if (DateTime.TryParse(str, CultureInfo.CurrentCulture, DateTimeStyles.None, out var parsedCur))
                return parsedCur;

            if (DateTime.TryParse(str, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedInv))
                return parsedInv;

            return null;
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
            public List<string> ErrorDetails { get; } = new();
        }
    }
}
