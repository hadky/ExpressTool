using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using ExpressTools.helper;
using OfficeOpenXml;

namespace ExpressTools.ExcelFeeChecker
{
    /// <summary>
    /// 快递资费规则加载器（从 Excel 读取并解析资费规则）
    /// </summary>
    public static class ExpressRateLoader
    {
        public delegate void LogMessageDelegate(string message);
        public delegate void ProgressDelegate(int current, int total);

        private static LogMessageDelegate _logMessage = _ => { };
        private static ProgressDelegate _progressUpdate = (_, _) => { };

        private const decimal InfinityWeight = 9999m;

        private static readonly string[] DateFormats =
        {
            "yyyy/MM/dd", "yyyy-MM-dd", "yyyy/M/d", "yyyy-M-d",
            "yyyy/MM/dd HH:mm:ss", "yyyy-MM-dd HH:mm:ss",
            "yyyy/M/d H:mm:ss", "yyyy-M-d H:mm:ss",
            "yyyy/M/d HH:mm:ss", "yyyy-M-d HH:mm:ss",
            "yyyy年MM月dd日", "yyyy年M月d日",
            "yyyyMMdd", "MM/dd/yyyy", "dd-MM-yyyy"
        };

        private static readonly char[] MultiValueSeparators = { '|', '\r', '\n' };
        private static readonly char[] AdditionalRuleSeparators = { ';', ' ', '\r', '\n' };

        public static void InitializeHandlers(LogMessageDelegate logHandler, ProgressDelegate progressHandler)
        {
            _logMessage = logHandler ?? (_ => { });
            _progressUpdate = progressHandler ?? ((_, _) => { });
        }

        /// <summary>
        /// 生成包含「配置说明」与「示例资费表」的标准 运费设置.xlsx 模板
        /// </summary>
        public static void CreateTemplateFile(string targetPath)
        {
            if (string.IsNullOrWhiteSpace(targetPath))
                throw new ArgumentException("目标路径不能为空", nameof(targetPath));

            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            using var package = new ExcelPackage();

            // 工作表 1：配置说明
            var guide = package.Workbook.Worksheets.Add("配置说明");
            guide.Cells[1, 1].Value = "列";
            guide.Cells[1, 2].Value = "列名";
            guide.Cells[1, 3].Value = "填写说明与示例";
            var guideHeader = guide.Cells[1, 1, 1, 3];
            guideHeader.Style.Font.Bold = true;
            guideHeader.Style.Font.Color.SetColor(System.Drawing.Color.White);
            guideHeader.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
            guideHeader.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.FromArgb(30, 41, 59));
            guide.Row(1).Height = 24;
            guide.View.FreezePanes(2, 1);

            var rows = new (string Col, string Name, string Desc)[]
            {
                ("A", "快递公司", "网点/快递/客户名称，支持用 | 分隔多个；留空自动继承上一行。"),
                ("B", "区域分组", "可选备注分组，如：江浙沪、华南、偏远地区。"),
                ("C", "省份", "必填，支持 | 分隔多个；填“默认”作为兜底规则。优先级：同城 > 全省 > 默认。"),
                ("D", "城市", "可选，留空表示全省通用；支持 | 分隔多个城市。"),
                ("E", "生效日期", "可选，格式 yyyy-MM-dd，留空=不限。若与长期规则重叠，日期更短的优先。"),
                ("F", "过期日期", "可选，格式 yyyy-MM-dd，留空=长期有效。"),
                ("G", "资费区间", "必填，格式：[上限,首重,首费,续重步长,续重单价; ...]。3个0的含义：上限0=不封顶；首重0=全重按公斤计费(起步费+全重×单价)；步长0=一口价不收续重。支持中文全角标点。"),
                ("H", "加收规则", "可选，格式：[起,止,金额,T/F; ...]。重量先向上取整到整kg，按「含起始、不含结束」判断；T=按整公斤累加，F=每票固定加收，止留空=无上限。"),
                ("I", "备注", "可选说明文字（推荐直接在软件内可视化编辑并自动看大白话解读）。")
            };

            for (int i = 0; i < rows.Length; i++)
            {
                guide.Cells[i + 2, 1].Value = rows[i].Col;
                guide.Cells[i + 2, 2].Value = rows[i].Name;
                guide.Cells[i + 2, 3].Value = rows[i].Desc;
            }
            guide.Cells.AutoFitColumns();

            // 工作表 2：示例资费表
            var sample = package.Workbook.Worksheets.Add("示例资费表");
            WriteRateSheetHeader(sample);
            sample.View.FreezePanes(2, 1);

            sample.Cells[2, 1].Value = "示例申通";
            sample.Cells[2, 2].Value = "华南";
            sample.Cells[2, 3].Value = "广东|广西";
            sample.Cells[2, 4].Value = "";
            sample.Cells[2, 5].Value = "2025-01-01";
            sample.Cells[2, 6].Value = "";
            sample.Cells[2, 7].Value = "[3,1,4.5,1,1.5; 0,1,5.5,1,2]";
            sample.Cells[2, 8].Value = "";
            sample.Cells[2, 9].Value = "标准示例（可直接修改为实际报价）";

            sample.Cells[3, 1].Value = "示例申通";
            sample.Cells[3, 2].Value = "江浙沪";
            sample.Cells[3, 3].Value = "江苏|浙江|上海";
            sample.Cells[3, 4].Value = "";
            sample.Cells[3, 5].Value = "2025-01-01";
            sample.Cells[3, 6].Value = "";
            sample.Cells[3, 7].Value = "[1,1,2.8,0,0; 3,3,3.5,0,0; 0,3,3.5,1,1.2]";
            sample.Cells[3, 8].Value = "";
            sample.Cells[3, 9].Value = "电商分段一口价+超重续重示例";

            sample.Cells[4, 1].Value = "示例申通";
            sample.Cells[4, 2].Value = "偏远";
            sample.Cells[4, 3].Value = "新疆|西藏";
            sample.Cells[4, 4].Value = "";
            sample.Cells[4, 5].Value = "2025-01-01";
            sample.Cells[4, 6].Value = "";
            sample.Cells[4, 7].Value = "[0,1,12,1,6]";
            sample.Cells[4, 8].Value = "[5,,2,F]";
            sample.Cells[4, 9].Value = "超 5kg 按票加收 2 元示例";

            sample.Cells[5, 1].Value = "示例申通";
            sample.Cells[5, 2].Value = "全国默认";
            sample.Cells[5, 3].Value = "默认";
            sample.Cells[5, 4].Value = "";
            sample.Cells[5, 5].Value = "";
            sample.Cells[5, 6].Value = "";
            sample.Cells[5, 7].Value = "[0,1,6,1,3]";
            sample.Cells[5, 8].Value = "";
            sample.Cells[5, 9].Value = "未单独配置的省份兜底规则";

            sample.Cells.AutoFitColumns();

            var dir = Path.GetDirectoryName(targetPath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            package.SaveAs(new FileInfo(targetPath));
        }

        /// <summary>
        /// 将规则集写回标准 Excel 文件（保留已有「配置说明」工作表，写入前自动备份 .bak，并立即热更新内存引擎）
        /// </summary>
        public static void SaveRatesToExcel(string filePath, IReadOnlyList<Express> rules, bool createBackup = true)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("保存路径不能为空", nameof(filePath));

            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

            // 先备份原文件，并提取原有「配置说明」工作表文本（避免复杂合并样式冲突）
            var savedGuideRows = new List<object[]>();
            if (File.Exists(filePath))
            {
                if (createBackup)
                {
                    try
                    {
                        File.Copy(filePath, filePath + ".bak", overwrite: true);
                    }
                    catch
                    {
                        // 忽略备份异常，不阻塞保存
                    }
                }

                try
                {
                    using var oldPkg = new ExcelPackage(new FileInfo(filePath));
                    var guideSheet = oldPkg.Workbook.Worksheets.FirstOrDefault(w => w.Name.Contains("配置说明"));
                    if (guideSheet?.Dimension != null)
                    {
                        int rows = guideSheet.Dimension.Rows;
                        int cols = guideSheet.Dimension.Columns;
                        var matrix = NormalizeMatrix(guideSheet.Cells[1, 1, rows, cols].Value, rows, cols);
                        for (int r = 0; r < rows; r++)
                        {
                            var arr = new object[cols];
                            for (int c = 0; c < cols; c++)
                                arr[c] = matrix[r, c];
                            savedGuideRows.Add(arr);
                        }
                    }
                }
                catch
                {
                    // 若旧文件读取失败则生成默认说明
                }
            }

            using var package = new ExcelPackage();

            // 1. 写入「配置说明」
            var guide = package.Workbook.Worksheets.Add("配置说明");
            if (savedGuideRows.Count > 0)
            {
                for (int r = 0; r < savedGuideRows.Count; r++)
                {
                    for (int c = 0; c < savedGuideRows[r].Length; c++)
                        guide.Cells[r + 1, c + 1].Value = savedGuideRows[r][c];
                }
                guide.Row(1).Style.Font.Bold = true;
            }
            else
            {
                guide.Cells[1, 1].Value = "列";
                guide.Cells[1, 2].Value = "列名";
                guide.Cells[1, 3].Value = "填写说明与示例";
                guide.Cells[1, 1, 1, 3].Style.Font.Bold = true;
                var info = new (string Col, string Name, string Desc)[]
                {
                    ("A", "快递公司", "网点/快递公司/客户名称，支持 | 分隔多个。"),
                    ("B", "区域分组", "可选备注分组，如：江浙沪、偏远地区。"),
                    ("C", "省份", "必填，填“默认”作为兜底规则。"),
                    ("D", "城市", "可选，留空表示全省通用。"),
                    ("E", "生效日期", "可选，格式 yyyy-MM-dd，留空表示不限。"),
                    ("F", "过期日期", "可选，格式 yyyy-MM-dd，留空表示长期。"),
                    ("G", "资费区间", "必填，格式：[上限,首重,首费,续重,续费; ...]，上限 0 表示无限大。"),
                    ("H", "加收规则", "可选，格式：[起,止,金额,T/F; ...]，T=按公斤，F=按票。"),
                    ("I", "备注", "可选说明。")
                };
                for (int i = 0; i < info.Length; i++)
                {
                    guide.Cells[i + 2, 1].Value = info[i].Col;
                    guide.Cells[i + 2, 2].Value = info[i].Name;
                    guide.Cells[i + 2, 3].Value = info[i].Desc;
                }
            }
            guide.Cells.AutoFitColumns();

            // 2. 按工作表名（Remark）分组写入所有规则
            var usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "配置说明" };
            var groups = (rules ?? Array.Empty<Express>())
                .Where(r => r != null)
                .GroupBy(r => string.IsNullOrWhiteSpace(r.Remark) ? "资费规则表" : r.Remark.Trim(), StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (groups.Count == 0)
            {
                var emptySheet = package.Workbook.Worksheets.Add("资费规则表");
                WriteRateSheetHeader(emptySheet);
            }
            else
            {
                foreach (var group in groups)
                {
                    var sheetName = MakeUniqueExcelSheetName(group.Key, usedNames);
                    var ws = package.Workbook.Worksheets.Add(sheetName);
                    WriteRateSheetHeader(ws);

                    var list = group.ToList();
                    var matrix = new object[list.Count, 9];
                    for (int i = 0; i < list.Count; i++)
                    {
                        var r = list[i];
                        matrix[i, 0] = r.快递公司名称 ?? string.Empty;
                        matrix[i, 1] = r.区域分组 ?? string.Empty;
                        matrix[i, 2] = string.IsNullOrWhiteSpace(r.省份) ? "默认" : r.省份;
                        matrix[i, 3] = r.市 ?? string.Empty;
                        matrix[i, 4] = r.生效日期 == DateTime.MinValue ? string.Empty : r.生效日期.ToString("yyyy-MM-dd");
                        matrix[i, 5] = r.过期日期 == DateTime.MaxValue ? string.Empty : r.过期日期.ToString("yyyy-MM-dd");
                        matrix[i, 6] = FormatIntervals(r.区间费用);
                        matrix[i, 7] = FormatAdditionalRules(r.区间费用);
                        matrix[i, 8] = r.Remark ?? sheetName;
                    }

                    if (list.Count > 0)
                        ws.Cells[2, 1, list.Count + 1, 9].Value = matrix;

                    ws.Cells[1, 1, Math.Max(1, list.Count + 1), 9].AutoFilter = true;
                    ws.View.FreezePanes(2, 1);
                    ws.Cells.AutoFitColumns(10, 48);
                }
            }

            var dir = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            package.SaveAs(new FileInfo(filePath));

            // 同步热更新内存规则集
            ExpressTool.LoadRules(rules ?? Array.Empty<Express>());
            _logMessage($"已保存 {(rules?.Count ?? 0)} 条规则至 {Path.GetFileName(filePath)}");
        }

        private static void WriteRateSheetHeader(ExcelWorksheet ws)
        {
            string[] headers = { "快递公司", "区域分组", "省份", "城市", "生效日期", "过期日期", "资费区间", "加收规则", "备注" };
            for (int c = 0; c < headers.Length; c++)
            {
                ws.Cells[1, c + 1].Value = headers[c];
            }
            var range = ws.Cells[1, 1, 1, headers.Length];
            range.Style.Font.Bold = true;
            range.Style.Font.Color.SetColor(System.Drawing.Color.White);
            range.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
            range.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.FromArgb(30, 41, 59));
            range.Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
            range.Style.VerticalAlignment = OfficeOpenXml.Style.ExcelVerticalAlignment.Center;
            ws.Row(1).Height = 24;
        }

        private static string MakeUniqueExcelSheetName(string rawName, HashSet<string> usedNames)
        {
            var name = string.IsNullOrWhiteSpace(rawName) ? "资费规则表" : rawName.Trim();
            foreach (var ch in new[] { '\\', '/', '?', '*', '[', ']', ':' })
                name = name.Replace(ch, '_');
            if (name.Length > 31) name = name.Substring(0, 31);

            var candidate = name;
            int idx = 1;
            while (!usedNames.Add(candidate))
            {
                var suffix = $"_{idx++}";
                var maxLen = Math.Max(1, 31 - suffix.Length);
                candidate = (name.Length > maxLen ? name.Substring(0, maxLen) : name) + suffix;
            }
            return candidate;
        }

        public static string FormatIntervals(List<区间费用> intervals)
        {
            if (intervals == null || intervals.Count == 0)
                return string.Empty;

            var parts = intervals.OrderBy(i => i.重量区间).Select(i =>
            {
                var maxW = i.重量区间 >= InfinityWeight ? "0" : i.重量区间.ToString("0.####", CultureInfo.InvariantCulture);
                return $"{maxW},{i.首重重量.ToString("0.####", CultureInfo.InvariantCulture)},{i.首重费用.ToString("0.####", CultureInfo.InvariantCulture)},{i.续重重量.ToString("0.####", CultureInfo.InvariantCulture)},{i.续重费用.ToString("0.####", CultureInfo.InvariantCulture)}";
            });
            return "[" + string.Join("; ", parts) + "]";
        }

        public static string FormatAdditionalRules(List<区间费用> intervals)
        {
            if (intervals == null || intervals.Count == 0)
                return string.Empty;

            var firstWithRules = intervals.FirstOrDefault(i => i.加收规则列表 != null && i.加收规则列表.Count > 0);
            if (firstWithRules == null)
                return string.Empty;

            var parts = firstWithRules.加收规则列表.Select(r =>
            {
                var start = r.起始重量.ToString("0.####", CultureInfo.InvariantCulture);
                var end = r.结束重量.HasValue ? r.结束重量.Value.ToString("0.####", CultureInfo.InvariantCulture) : string.Empty;
                var fee = r.加收金额.ToString("0.####", CultureInfo.InvariantCulture);
                var perKg = r.按公斤加收 ? "T" : "F";
                return $"{start},{end},{fee},{perKg}";
            });
            return "[" + string.Join("; ", parts) + "]";
        }

        public static List<Express> LoadRatesFromExcel(string filePath)
        {
            try
            {
                _logMessage($"开始加载运费设置文件: {Path.GetFileName(filePath)}");
                ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

                using var package = new ExcelPackage(new FileInfo(filePath));
                var kdFreeSet = new List<Express>();
                var dedupIndex = new Dictionary<(string Company, string Province, string City), List<(DateTime Start, DateTime End)>>();

                var worksheetCount = package.Workbook.Worksheets.Count;
                _logMessage($"共找到 {worksheetCount} 个工作表");
                _progressUpdate(0, Math.Max(1, worksheetCount));

                int processedSheets = 0;
                foreach (var worksheet in package.Workbook.Worksheets)
                {
                    processedSheets++;
                    _logMessage($"正在处理工作表 [{processedSheets}/{worksheetCount}]: {worksheet.Name}");
                    int addedCount = ProcessWorksheet(worksheet, kdFreeSet, dedupIndex);
                    _logMessage($"工作表 {worksheet.Name} 处理完成，新增 {addedCount} 条规则");
                    _progressUpdate(processedSheets, worksheetCount);
                }

                ExpressTool.LoadRules(kdFreeSet);
                _logMessage($"成功加载 {kdFreeSet.Count} 条快递资费数据");
                return kdFreeSet;
            }
            catch (Exception ex)
            {
                _logMessage($"加载文件失败: {ex.Message}");
                throw new Exception($"加载运费设置文件时出错: {ex.Message}", ex);
            }
        }

        private static int ProcessWorksheet(
            ExcelWorksheet worksheet,
            List<Express> kdFreeSet,
            Dictionary<(string Company, string Province, string City), List<(DateTime Start, DateTime End)>> dedupIndex)
        {
            try
            {
                var dim = worksheet.Dimension;
                int totalRows = dim?.Rows ?? 0;
                int totalCols = dim?.Columns ?? 0;

                if (totalRows <= 1 || totalCols <= 0 || worksheet.Name.Contains("配置说明"))
                {
                    _logMessage($"工作表 {worksheet.Name} 无有效数据");
                    return 0;
                }

                _logMessage($"解析工作表 {worksheet.Name} (共 {totalRows - 1} 行数据)");

                // 一次性读取整张工作表二维数组，避免逐格访问 COM/EPPlus 索引器
                var rawValue = worksheet.Cells[1, 1, totalRows, totalCols].Value;
                object[,] matrix = NormalizeMatrix(rawValue, totalRows, totalCols);

                // 局部状态：避免跨工作表污染
                string previousExpressNote = null;
                int added = 0;

                for (int r = 1; r < totalRows; r++) // 0-based，从第2行开始
                {
                    int excelRow = r + 1;
                    added += ProcessWorksheetRow(worksheet.Name, excelRow, matrix, r, totalCols, ref previousExpressNote, kdFreeSet, dedupIndex);
                }

                return added;
            }
            catch (Exception ex)
            {
                _logMessage($"处理工作表 {worksheet.Name} 出错: {ex.Message}");
                throw;
            }
        }

        private static object[,] NormalizeMatrix(object rawValue, int rows, int cols)
        {
            if (rawValue is object[,] existing)
                return existing;

            var single = new object[rows, cols];
            if (rows > 0 && cols > 0)
                single[0, 0] = rawValue;
            return single;
        }

        private static int ProcessWorksheetRow(
            string sheetName,
            int row,
            object[,] matrix,
            int rowIndex,
            int colCount,
            ref string previousExpressNote,
            List<Express> kdFreeSet,
            Dictionary<(string Company, string Province, string City), List<(DateTime Start, DateTime End)>> dedupIndex)
        {
            try
            {
                if (colCount < 7)
                {
                    _logMessage($"第 {row} 行跳过：数据列不足（至少需要7列）");
                    return 0;
                }

                var colA = GetCellString(matrix, rowIndex, 0);
                var colProvince = GetCellString(matrix, rowIndex, 2);
                var colRate = GetCellString(matrix, rowIndex, 6);

                // 全空行静默跳过
                if (string.IsNullOrWhiteSpace(colA) && string.IsNullOrWhiteSpace(colProvince) && string.IsNullOrWhiteSpace(colRate))
                    return 0;

                List<string> expressNotes;
                if (!string.IsNullOrWhiteSpace(colA))
                {
                    expressNotes = SplitAndTrim(colA);
                    previousExpressNote = string.Join("|", expressNotes);
                }
                else if (!string.IsNullOrWhiteSpace(previousExpressNote))
                {
                    expressNotes = SplitAndTrim(previousExpressNote);
                }
                else
                {
                    _logMessage($"第 {row} 行跳过：A列快递公司未填写且没有前一行数据");
                    return 0;
                }

                if (expressNotes.Count == 0 || expressNotes.All(string.IsNullOrWhiteSpace))
                {
                    _logMessage($"第 {row} 行跳过：A列快递公司未填写");
                    return 0;
                }

                if (string.IsNullOrWhiteSpace(colProvince))
                {
                    _logMessage($"第 {row} 行跳过：C列省份未填写");
                    return 0;
                }

                if (string.IsNullOrWhiteSpace(colRate))
                {
                    _logMessage($"第 {row} 行跳过：G列资费区间未填写");
                    return 0;
                }

                var regionGroup = GetCellString(matrix, rowIndex, 1);
                var cityStr = GetCellString(matrix, rowIndex, 3);
                var effectiveDate = ParseDate(matrix[rowIndex, 4], isExpiry: false);
                var expiryDate = ParseDate(matrix[rowIndex, 5], isExpiry: true);
                var additionalText = colCount >= 8 ? GetCellString(matrix, rowIndex, 7) : string.Empty;

                var provinces = SplitAndTrim(colProvince);
                var cities = SplitAndTrim(cityStr);

                var intervals = ParseSimpleRate(colRate, row);
                var additionalRules = ParseSimpleAdditionalRules(additionalText, row);

                if (intervals.Count == 0)
                {
                    _logMessage($"第 {row} 行跳过：G列资费区间解析失败或无有效区间");
                    return 0;
                }

                int addedCount = 0;
                foreach (var expressNote in expressNotes)
                {
                    var normalizedExpress = expressNote.Trim();
                    foreach (var rawProvince in provinces)
                    {
                        var normProvince = AppHelpers.NormalizeRegion(rawProvince);
                        foreach (var rawCity in cities)
                        {
                            var normCity = AppHelpers.NormalizeRegion(rawCity);

                            // 先标准化地区，再用 O(1) 索引查重
                            if (HasDuplicateAndRegister(dedupIndex, normalizedExpress, normProvince, normCity, effectiveDate, expiryDate))
                            {
                                _logMessage($"第 {row} 行跳过重复规则：{normalizedExpress}-{normProvince}{normCity}（{effectiveDate:yyyy-MM-dd}至{expiryDate:yyyy-MM-dd}）");
                                continue;
                            }

                            var express = new Express
                            {
                                快递公司名称 = normalizedExpress,
                                Remark = sheetName,
                                区域分组 = regionGroup,
                                省份 = normProvince,
                                市 = normCity,
                                生效日期 = effectiveDate,
                                过期日期 = expiryDate,
                                区间费用 = intervals.Select(interval => new 区间费用
                                {
                                    重量区间 = interval.重量区间,
                                    首重重量 = interval.首重重量,
                                    首重费用 = interval.首重费用,
                                    续重重量 = interval.续重重量,
                                    续重费用 = interval.续重费用,
                                    加收规则列表 = new List<加收规则明细>(additionalRules)
                                }).ToList()
                            };

                            kdFreeSet.Add(express);
                            addedCount++;
                        }
                    }
                }

                return addedCount;
            }
            catch (Exception ex)
            {
                _logMessage($"处理第 {row} 行数据出错: {ex.Message}");
                return 0;
            }
        }

        private static string GetCellString(object[,] matrix, int row, int col)
        {
            if (col < 0 || col >= matrix.GetLength(1))
                return string.Empty;

            return matrix[row, col]?.ToString()?.Trim() ?? string.Empty;
        }

        private static bool HasDuplicateAndRegister(
            Dictionary<(string Company, string Province, string City), List<(DateTime Start, DateTime End)>> dedupIndex,
            string expressName,
            string normProvince,
            string normCity,
            DateTime effectiveDate,
            DateTime expiryDate)
        {
            var key = (expressName, normProvince, normCity);
            if (!dedupIndex.TryGetValue(key, out var ranges))
            {
                ranges = new List<(DateTime, DateTime)>(2);
                dedupIndex[key] = ranges;
            }

            // 仅当起止日期完全一致时判定为重复，允许“长期基础价 + 短期活动/旺季特价”叠加，
            // 与 ExpressTool.SelectRule 的“窄有效期优先”逻辑保持一致！
            foreach (var (start, end) in ranges)
            {
                if (start == effectiveDate && end == expiryDate)
                    return true;
            }

            ranges.Add((effectiveDate, expiryDate));
            return false;
        }

        /// <summary>
        /// 解析日期（兼容 Excel DateTime、OADate 数字及多种字符串格式）
        /// </summary>
        public static DateTime ParseDate(object cellValue, bool isExpiry = false)
        {
            var defaultVal = isExpiry ? DateTime.MaxValue : DateTime.MinValue;
            if (cellValue == null || cellValue == DBNull.Value)
                return defaultVal;

            if (cellValue is DateTime dt)
                return dt;

            if (cellValue is double oaDouble)
            {
                try { return DateTime.FromOADate(oaDouble); }
                catch { return defaultVal; }
            }

            if (cellValue is int oaInt)
            {
                try { return DateTime.FromOADate(oaInt); }
                catch { return defaultVal; }
            }

            if (cellValue is long oaLong)
            {
                try { return DateTime.FromOADate(oaLong); }
                catch { return defaultVal; }
            }

            var dateStr = cellValue.ToString()?.Trim();
            if (string.IsNullOrWhiteSpace(dateStr))
                return defaultVal;

            if (DateTime.TryParseExact(dateStr, DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedExact))
                return parsedExact;

            if (DateTime.TryParse(dateStr, CultureInfo.CurrentCulture, DateTimeStyles.None, out var parsedLoose))
                return parsedLoose;

            if (DateTime.TryParse(dateStr, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedInv))
                return parsedInv;

            // 可能是字符串形式的 Excel 序列号
            if (double.TryParse(dateStr, NumberStyles.Any, CultureInfo.InvariantCulture, out var numericOa) && numericOa > 1 && numericOa < 2958465)
            {
                try { return DateTime.FromOADate(numericOa); }
                catch { /* ignore */ }
            }

            _logMessage($"日期解析失败：{dateStr}，使用默认值");
            return defaultVal;
        }

        private static List<string> SplitAndTrim(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return new List<string> { string.Empty };

            return value.Split(MultiValueSeparators, StringSplitOptions.RemoveEmptyEntries)
                .Select(v => v.Trim())
                .Where(v => !string.IsNullOrWhiteSpace(v))
                .ToList();
        }

        public static List<区间费用> ParseSimpleRate(string simpleText, int row = 0)
        {
            var intervals = new List<区间费用>();
            if (string.IsNullOrWhiteSpace(simpleText)) return intervals;

            try
            {
                var intervalStrs = simpleText
                    .Replace("\r", "")
                    .Replace("\n", "")
                    .Replace("，", ",")
                    .Replace("；", ";")
                    .Replace("【", "[")
                    .Replace("】", "]")
                    .Trim('[', ']')
                    .Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);

                foreach (var str in intervalStrs)
                {
                    var fields = str.Split(',').Select(f => f.Trim()).ToList();
                    if (fields.Count != 5)
                    {
                        _logMessage($"第 {row} 行资费区间格式错误：{str}（需5个字段，格式：区间上限,首重重量,首重费用,续重重量,续重费用）");
                        continue;
                    }

                    var maxWeightStr = fields[0];
                    decimal maxWeight;
                    if (maxWeightStr == "0")
                    {
                        maxWeight = InfinityWeight;
                    }
                    else if (!decimal.TryParse(maxWeightStr, NumberStyles.Any, CultureInfo.InvariantCulture, out maxWeight))
                    {
                        _logMessage($"第 {row} 行重量区间格式错误：{maxWeightStr}（必须为数字或0）");
                        continue;
                    }

                    intervals.Add(new 区间费用
                    {
                        重量区间 = maxWeight,
                        首重重量 = AppHelpers.ToDecimalSafe(fields[1]),
                        首重费用 = AppHelpers.ToDecimalSafe(fields[2]),
                        续重重量 = AppHelpers.ToDecimalSafe(fields[3]),
                        续重费用 = AppHelpers.ToDecimalSafe(fields[4])
                    });
                }

                return intervals.OrderBy(i => i.重量区间).ToList();
            }
            catch (Exception ex)
            {
                _logMessage($"第 {row} 行资费区间解析失败：{ex.Message}（原始文本：{simpleText}）");
                return intervals;
            }
        }

        public static List<加收规则明细> ParseSimpleAdditionalRules(string simpleText, int row = 0)
        {
            var rules = new List<加收规则明细>();
            if (string.IsNullOrWhiteSpace(simpleText)) return rules;

            try
            {
                var ruleStrs = simpleText
                    .Replace("，", ",")
                    .Replace("；", ";")
                    .Replace("【", "[")
                    .Replace("】", "]")
                    .Replace("[", "")
                    .Replace("]", "")
                    .Split(AdditionalRuleSeparators, StringSplitOptions.RemoveEmptyEntries);

                foreach (var str in ruleStrs)
                {
                    var fields = str.Split(',').Select(f => f.Trim()).ToList();
                    if (fields.Count != 4)
                    {
                        _logMessage($"第 {row} 行加收规则格式错误：{str}（需4个字段，格式：start,end,fee,isPerKg(T/F)）");
                        continue;
                    }

                    rules.Add(new 加收规则明细
                    {
                        起始重量 = AppHelpers.ToDecimalSafe(fields[0]),
                        结束重量 = string.IsNullOrWhiteSpace(fields[1]) ? null : AppHelpers.ToDecimalSafe(fields[1]),
                        加收金额 = AppHelpers.ToDecimalSafe(fields[2]),
                        按公斤加收 = fields[3].Equals("T", StringComparison.OrdinalIgnoreCase)
                    });
                }

                return rules;
            }
            catch (Exception ex)
            {
                _logMessage($"第 {row} 行加收规则解析失败：{ex.Message}（原始文本：{simpleText}）");
                return rules;
            }
        }
    }
}
