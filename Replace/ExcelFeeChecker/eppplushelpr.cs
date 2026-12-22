using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using ExcelDataReader;
using ExpressTools.helper;
using OfficeOpenXml;
using OfficeOpenXml.Style;

namespace ExpressTools.ExcelFeeChecker
{
    public static class Eppplushelpr
    {
        /// <summary>
        /// 使用 ExcelDataReader 将旧版 .xls 文件真正转换为 .xlsx；仅在新文件校验成功后删除原文件
        /// </summary>
        public static List<string> ConvertXlsToXlsx(IEnumerable<string> filenames, Action<string> log = null)
        {
            var converted = new List<string>();
            if (filenames == null)
                return converted;

            foreach (var filename in filenames)
            {
                try
                {
                    if (string.IsNullOrWhiteSpace(filename) || !File.Exists(filename))
                        continue;

                    var fileInfo = new FileInfo(filename);
                    if (!string.Equals(fileInfo.Extension, ".xls", StringComparison.OrdinalIgnoreCase))
                        continue;

                    var newFilePath = Path.Combine(
                        fileInfo.DirectoryName ?? AppContext.BaseDirectory,
                        Path.GetFileNameWithoutExtension(fileInfo.Name) + ".xlsx");

                    DataSet dataSet;
                    using (var stream = new FileStream(filename, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    using (var reader = ExcelReaderFactory.CreateBinaryReader(stream))
                    {
                        dataSet = reader.AsDataSet();
                    }

                    using (var package = new ExcelPackage())
                    {
                        var usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                        foreach (DataTable table in dataSet.Tables)
                        {
                            var safeName = MakeUniqueSheetName(table.TableName, usedNames);
                            var ws = package.Workbook.Worksheets.Add(safeName);

                            int rows = table.Rows.Count;
                            int cols = table.Columns.Count;
                            if (rows == 0 || cols == 0)
                                continue;

                            var matrix = new object[rows, cols];
                            for (int r = 0; r < rows; r++)
                            {
                                var dataRow = table.Rows[r];
                                for (int c = 0; c < cols; c++)
                                {
                                    var val = dataRow[c];
                                    matrix[r, c] = val == DBNull.Value ? null : val;
                                }
                            }

                            ws.Cells[1, 1, rows, cols].Value = matrix;
                        }

                        package.SaveAs(new FileInfo(newFilePath));
                    }

                    if (File.Exists(newFilePath) && new FileInfo(newFilePath).Length > 0)
                    {
                        converted.Add(newFilePath);
                        AppHelpers.TryDeleteFile(filename);
                        log?.Invoke($"已转换：{fileInfo.Name} -> {Path.GetFileName(newFilePath)}");
                    }
                }
                catch (Exception ex)
                {
                    log?.Invoke($"转换 .xls 失败 ({filename}): {ex.Message}");
                }
            }

            return converted;
        }

        private static string MakeUniqueSheetName(string rawName, HashSet<string> usedNames)
        {
            var baseName = string.IsNullOrWhiteSpace(rawName) ? "Sheet" : rawName.Trim();
            foreach (var invalid in new[] { '\\', '/', '?', '*', '[', ']', ':' })
                baseName = baseName.Replace(invalid, '_');
            if (baseName.Length > 31)
                baseName = baseName.Substring(0, 31);

            var candidate = baseName;
            int suffix = 1;
            while (!usedNames.Add(candidate))
            {
                var tail = $"_{suffix++}";
                var prefixLen = Math.Max(1, 31 - tail.Length);
                candidate = (baseName.Length > prefixLen ? baseName.Substring(0, prefixLen) : baseName) + tail;
            }
            return candidate;
        }

        /// <summary>
        /// 获取指定目录下所有匹配扩展名的文件（自动排除 Office ~$ 临时锁文件）
        /// </summary>
        public static List<string> RetrieveFiles(string folderPath, string extension)
        {
            if (string.IsNullOrWhiteSpace(folderPath) || !Directory.Exists(folderPath))
                return new List<string>();

            var normalizedExt = extension.StartsWith('.') ? extension : "." + extension;
            return Directory.EnumerateFiles(folderPath, $"*{normalizedExt}", SearchOption.AllDirectories)
                .Where(path =>
                {
                    var name = Path.GetFileName(path);
                    if (name.StartsWith("~$", StringComparison.Ordinal))
                        return false;
                    return string.Equals(Path.GetExtension(path), normalizedExt, StringComparison.OrdinalIgnoreCase);
                })
                .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        /// <summary>
        /// 一次性读取整张工作表二维数组（0-based，自动处理 1x1 标量边界）
        /// </summary>
        public static object[,] ReadWorksheetMatrix(ExcelWorksheet worksheet, out int rows, out int cols)
        {
            var dim = worksheet?.Dimension;
            if (dim == null || dim.Rows <= 0 || dim.Columns <= 0)
            {
                rows = 0;
                cols = 0;
                return null;
            }

            rows = dim.Rows;
            cols = dim.Columns;
            var raw = worksheet.Cells[1, 1, rows, cols].Value;
            if (raw is object[,] matrix)
                return matrix;

            var single = new object[rows, cols];
            single[0, 0] = raw;
            return single;
        }

        /// <summary>
        /// 使用二维数组一次性写入工作表，性能比逐格写入提升一个数量级
        /// </summary>
        public static void WriteNewDataToWorksheet(ExcelWorksheet worksheet, List<object[]> newRows)
        {
            worksheet.Cells.Clear();
            if (newRows == null || newRows.Count == 0)
                return;

            int rowCount = newRows.Count;
            int colCount = newRows.Max(r => r?.Length ?? 0);
            if (colCount == 0)
                return;

            var matrix = new object[rowCount, colCount];
            for (int r = 0; r < rowCount; r++)
            {
                var row = newRows[r];
                if (row == null) continue;
                int len = row.Length;
                for (int c = 0; c < len; c++)
                    matrix[r, c] = row[c];
            }

            worksheet.Cells[1, 1, rowCount, colCount].Value = matrix;
        }

        /// <summary>
        /// 批量美化对账结果工作表（保留原始备注列、现代配色表头、条件高亮、合理列宽、冻结首行与自动筛选）
        /// </summary>
        public static void StyleWorksheet(
            ExcelWorksheet worksheet,
            List<object[]> newRows,
            Dictionary<string, int> headIndices,
            int addedColumnCount = 5)
        {
            if (worksheet?.Dimension == null || newRows == null || newRows.Count == 0)
                return;

            int totalRows = newRows.Count;
            int totalCols = worksheet.Dimension.End.Column;
            int originalColLimit = Math.Max(0, totalCols - addedColumnCount);

            var borderGray = Color.FromArgb(203, 213, 225);     // #CBD5E1
            var matchedBg = Color.FromArgb(220, 252, 231);      // #DCFCE7
            var matchedFg = Color.FromArgb(22, 101, 52);        // #166534
            var resultHeaderBg = Color.FromArgb(30, 64, 175);   // #1E40AF
            var overchargeBg = Color.FromArgb(254, 226, 226);   // #FEE2E2
            var overchargeFg = Color.FromArgb(185, 28, 28);     // #B91C1C
            var unmatchedBg = Color.FromArgb(254, 243, 199);    // #FEF3C7
            var unmatchedFg = Color.FromArgb(146, 64, 14);      // #92400E
            var okBg = Color.FromArgb(240, 253, 244);           // #F0FDF4

            // 全部表头基础字体
            var fullHeader = worksheet.Cells[1, 1, 1, totalCols];
            fullHeader.Style.Font.Name = "Microsoft YaHei";
            fullHeader.Style.Font.Size = 10;
            fullHeader.Style.Font.Bold = true;
            fullHeader.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
            fullHeader.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

            if (headIndices != null && originalColLimit > 0)
            {
                var colIndexToKey = new Dictionary<int, string>();
                foreach (var kv in headIndices)
                {
                    if (kv.Value >= 0)
                        colIndexToKey[kv.Value + 1] = kv.Key;
                }

                for (int colIndex = 1; colIndex <= originalColLimit; colIndex++)
                {
                    worksheet.Column(colIndex).Hidden = false;
                    var headerCell = worksheet.Cells[1, colIndex];
                    if (colIndexToKey.TryGetValue(colIndex, out var fieldKey))
                    {
                        headerCell.Style.Fill.PatternType = ExcelFillStyle.Solid;
                        headerCell.Style.Fill.BackgroundColor.SetColor(matchedBg);
                        headerCell.Style.Font.Color.SetColor(matchedFg);

                        if (fieldKey == "ExpressNumId" && totalRows >= 2)
                        {
                            worksheet.Cells[2, colIndex, totalRows, colIndex].Style.Numberformat.Format = "@";
                            worksheet.Column(colIndex).Width = Math.Max(worksheet.Column(colIndex).Width, 19);
                        }
                    }
                    else
                    {
                        headerCell.Style.Fill.PatternType = ExcelFillStyle.Solid;
                        headerCell.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(241, 245, 249));
                        headerCell.Style.Font.Color.SetColor(Color.FromArgb(51, 65, 85));
                    }
                }
            }

            // 新增结果列表头（深蓝白字，一眼区分核算结果）
            if (addedColumnCount > 0)
            {
                int startNewCol = Math.Max(1, totalCols - addedColumnCount + 1);
                var headerColumns = worksheet.Cells[1, startNewCol, 1, totalCols];
                headerColumns.Style.Fill.PatternType = ExcelFillStyle.Solid;
                headerColumns.Style.Fill.BackgroundColor.SetColor(resultHeaderBg);
                headerColumns.Style.Font.Color.SetColor(Color.White);
            }

            // 建立列名映射并设置数字格式/列宽
            var headerDict = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int colIndex = 1; colIndex <= totalCols; colIndex++)
            {
                var headerValue = worksheet.Cells[1, colIndex].Value?.ToString() ?? string.Empty;
                headerDict[headerValue] = colIndex;
            }

            if (totalRows >= 2)
            {
                foreach (var colName in new[] { "核对重量", "计费重量", "核对价格", "账单价格" })
                {
                    if (headerDict.TryGetValue(colName, out int cIdx))
                    {
                        worksheet.Cells[2, cIdx, totalRows, cIdx].Style.Numberformat.Format = "0.00";
                        worksheet.Cells[2, cIdx, totalRows, cIdx].Style.HorizontalAlignment = ExcelHorizontalAlignment.Right;
                        worksheet.Column(cIdx).Width = Math.Max(worksheet.Column(cIdx).Width, 13);
                    }
                }

                if (headerDict.TryGetValue("差价", out int diffC))
                {
                    var diffRange = worksheet.Cells[2, diffC, totalRows, diffC];
                    diffRange.Style.Numberformat.Format = "#,##0.00;[Red]-#,##0.00;0.00";
                    diffRange.Style.HorizontalAlignment = ExcelHorizontalAlignment.Right;
                    worksheet.Column(diffC).Width = Math.Max(worksheet.Column(diffC).Width, 13);
                }

                if (headerDict.TryGetValue("提示", out int alertC))
                {
                    worksheet.Column(alertC).Width = Math.Max(worksheet.Column(alertC).Width, 34);
                    worksheet.Cells[2, alertC, totalRows, alertC].Style.WrapText = true;
                }

                if (headerDict.TryGetValue("运算方法", out int descC))
                {
                    worksheet.Column(descC).Width = Math.Max(worksheet.Column(descC).Width, 40);
                    worksheet.Cells[2, descC, totalRows, descC].Style.WrapText = true;
                }

                // 条件高亮：多收(红) / 未匹配规则(琥珀黄) / 少收(浅绿)
                int priceDiffCol = headerDict.TryGetValue("差价", out var dc) ? dc : -1;
                int alertColIdx = headerDict.TryGetValue("提示", out var ac) ? ac : -1;

                for (int rowIndex = 2; rowIndex <= totalRows; rowIndex++)
                {
                    if (priceDiffCol > 0)
                    {
                        var cell = worksheet.Cells[rowIndex, priceDiffCol];
                        decimal priceDiff = AppHelpers.ParseDecimal(cell.Value);

                        if (priceDiff < 0)
                        {
                            cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
                            cell.Style.Fill.BackgroundColor.SetColor(overchargeBg);
                            cell.Style.Font.Color.SetColor(overchargeFg);
                            cell.Style.Font.Bold = true;

                            if (alertColIdx > 0)
                            {
                                var alertCell = worksheet.Cells[rowIndex, alertColIdx];
                                alertCell.Style.Fill.PatternType = ExcelFillStyle.Solid;
                                alertCell.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(255, 241, 242));
                            }
                        }
                        else if (priceDiff > 0)
                        {
                            cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
                            cell.Style.Fill.BackgroundColor.SetColor(okBg);
                            cell.Style.Font.Color.SetColor(matchedFg);
                        }
                    }

                    if (alertColIdx > 0)
                    {
                        var alertText = worksheet.Cells[rowIndex, alertColIdx].Value?.ToString() ?? string.Empty;
                        if (alertText.Contains("未匹配到资费规则", StringComparison.Ordinal))
                        {
                            var alertCell = worksheet.Cells[rowIndex, alertColIdx];
                            alertCell.Style.Fill.PatternType = ExcelFillStyle.Solid;
                            alertCell.Style.Fill.BackgroundColor.SetColor(unmatchedBg);
                            alertCell.Style.Font.Color.SetColor(unmatchedFg);
                            alertCell.Style.Font.Bold = true;
                        }
                    }
                }
            }

            // 自动筛选、表头高度、柔和边框、冻结首行
            worksheet.Cells[1, 1, 1, totalCols].AutoFilter = true;
            worksheet.Row(1).CustomHeight = true;
            worksheet.Row(1).Height = 28;

            var allCells = worksheet.Cells[1, 1, totalRows, totalCols];
            allCells.Style.Border.Top.Style = ExcelBorderStyle.Thin;
            allCells.Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
            allCells.Style.Border.Left.Style = ExcelBorderStyle.Thin;
            allCells.Style.Border.Right.Style = ExcelBorderStyle.Thin;
            allCells.Style.Border.Top.Color.SetColor(borderGray);
            allCells.Style.Border.Bottom.Color.SetColor(borderGray);
            allCells.Style.Border.Left.Color.SetColor(borderGray);
            allCells.Style.Border.Right.Color.SetColor(borderGray);

            worksheet.View.FreezePanes(2, 1);
        }

        /// <summary>
        /// 在已核对账单工作簿首位生成/刷新「核对分析报表」工作表（含 KPI、业务观点、超链接跳转、异常省份/网点 Top10）
        /// </summary>
        public static void WriteReconcileSummarySheet(
            ExcelPackage package,
            ReconcileBatchReport report,
            bool isBranch)
        {
            if (package == null || report == null || report.TotalRows == 0)
                return;

            const string summaryName = "核对分析报表";
            var existing = package.Workbook.Worksheets[summaryName];
            if (existing != null)
                package.Workbook.Worksheets.Delete(existing);

            var ws = package.Workbook.Worksheets.Add(summaryName);
            package.Workbook.Worksheets.MoveToStart(summaryName);
            ws.View.ShowGridLines = false;

            var navy = Color.FromArgb(30, 41, 59);         // #1E293B
            var blue = Color.FromArgb(37, 99, 235);        // #2563EB
            var softBlue = Color.FromArgb(239, 246, 255);  // #EFF6FF
            var slate = Color.FromArgb(241, 245, 249);     // #F1F5F9
            var borderColor = Color.FromArgb(203, 213, 225);
            var redBg = Color.FromArgb(254, 226, 226);
            var redFg = Color.FromArgb(185, 28, 28);
            var greenBg = Color.FromArgb(220, 252, 231);
            var greenFg = Color.FromArgb(22, 101, 52);
            var amberBg = Color.FromArgb(254, 243, 199);
            var amberFg = Color.FromArgb(146, 64, 14);

            // 1. 顶部标题横幅
            ws.Cells[1, 1, 1, 8].Merge = true;
            ws.Cells[1, 1].Value = isBranch ? "网点结算算价分析报表" : "快递账单核对分析报表";
            ws.Cells[1, 1].Style.Font.Name = "Microsoft YaHei";
            ws.Cells[1, 1].Style.Font.Size = 16;
            ws.Cells[1, 1].Style.Font.Bold = true;
            ws.Cells[1, 1].Style.Font.Color.SetColor(Color.White);
            ws.Cells[1, 1].Style.Fill.PatternType = ExcelFillStyle.Solid;
            ws.Cells[1, 1].Style.Fill.BackgroundColor.SetColor(navy);
            ws.Cells[1, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            ws.Cells[1, 1].Style.VerticalAlignment = ExcelVerticalAlignment.Center;
            ws.Row(1).Height = 36;

            ws.Cells[2, 1, 2, 8].Merge = true;
            ws.Cells[2, 1].Value = $"生成时间：{report.GeneratedAt:yyyy-MM-dd HH:mm:ss}    |    模式：{(isBranch ? "网点结算算价" : "客户核对账单")}    |    提示：点击下方「工作表名称」可一键跳转至对应明细表";
            ws.Cells[2, 1].Style.Font.Name = "Microsoft YaHei";
            ws.Cells[2, 1].Style.Font.Size = 9.5f;
            ws.Cells[2, 1].Style.Font.Color.SetColor(Color.FromArgb(71, 85, 105));
            ws.Cells[2, 1].Style.Fill.PatternType = ExcelFillStyle.Solid;
            ws.Cells[2, 1].Style.Fill.BackgroundColor.SetColor(slate);
            ws.Cells[2, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            ws.Cells[2, 1].Style.VerticalAlignment = ExcelVerticalAlignment.Center;
            ws.Row(2).Height = 22;

            // 2. KPI 指标卡（2行：标签 + 数值）
            int kpiRow = 4;
            var kpis = new[]
            {
                ("核对总票数", $"{report.TotalRows:N0}", Color.FromArgb(248, 250, 252), navy),
                ("正常票数", $"{report.NormalRows:N0}", greenBg, greenFg),
                (isBranch ? "算价成功" : "疑似多收票数", isBranch ? $"{report.TotalRows - report.UnmatchedRows:N0}" : $"{report.OverchargeRows:N0}", isBranch ? greenBg : redBg, isBranch ? greenFg : redFg),
                ("未匹配规则", $"{report.UnmatchedRows:N0}", report.UnmatchedRows > 0 ? amberBg : Color.FromArgb(248, 250, 252), report.UnmatchedRows > 0 ? amberFg : navy),
                ("账单总运费(元)", report.TotalBillAmount.ToString("N2"), Color.FromArgb(248, 250, 252), navy),
                ("核算总运费(元)", report.TotalCalculatedAmount.ToString("N2"), softBlue, blue),
                (isBranch ? "均票运费(元)" : "可追回差价(元)", isBranch ? (report.TotalRows > 0 ? (report.TotalCalculatedAmount / report.TotalRows).ToString("0.00") : "0.00") : report.TotalOverchargeAmount.ToString("N2"), isBranch ? softBlue : redBg, isBranch ? blue : redFg),
                ("异常占比", $"{report.OverchargeRate * 100m:0.1}%", report.OverchargeRows > 0 ? amberBg : greenBg, report.OverchargeRows > 0 ? amberFg : greenFg)
            };

            ws.Row(kpiRow).Height = 20;
            ws.Row(kpiRow + 1).Height = 28;
            for (int i = 0; i < kpis.Length; i++)
            {
                int col = i + 1;
                var labelCell = ws.Cells[kpiRow, col];
                labelCell.Value = kpis[i].Item1;
                labelCell.Style.Font.Name = "Microsoft YaHei";
                labelCell.Style.Font.Size = 9;
                labelCell.Style.Font.Color.SetColor(Color.FromArgb(100, 116, 139));
                labelCell.Style.Fill.PatternType = ExcelFillStyle.Solid;
                labelCell.Style.Fill.BackgroundColor.SetColor(kpis[i].Item3);
                labelCell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                labelCell.Style.VerticalAlignment = ExcelVerticalAlignment.Center;

                var valCell = ws.Cells[kpiRow + 1, col];
                valCell.Value = kpis[i].Item2;
                valCell.Style.Font.Name = "Microsoft YaHei";
                valCell.Style.Font.Size = 13;
                valCell.Style.Font.Bold = true;
                valCell.Style.Font.Color.SetColor(kpis[i].Item4);
                valCell.Style.Fill.PatternType = ExcelFillStyle.Solid;
                valCell.Style.Fill.BackgroundColor.SetColor(kpis[i].Item3);
                valCell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                valCell.Style.VerticalAlignment = ExcelVerticalAlignment.Center;

                var box = ws.Cells[kpiRow, col, kpiRow + 1, col];
                box.Style.Border.BorderAround(ExcelBorderStyle.Thin, borderColor);
            }

            // 3. 智能分析结论与建议观点
            int curRow = 7;
            ws.Cells[curRow, 1, curRow, 8].Merge = true;
            ws.Cells[curRow, 1].Value = "智能分析结论与建议观点";
            ws.Cells[curRow, 1].Style.Font.Name = "Microsoft YaHei";
            ws.Cells[curRow, 1].Style.Font.Bold = true;
            ws.Cells[curRow, 1].Style.Font.Size = 11;
            ws.Cells[curRow, 1].Style.Font.Color.SetColor(blue);
            ws.Cells[curRow, 1].Style.Fill.PatternType = ExcelFillStyle.Solid;
            ws.Cells[curRow, 1].Style.Fill.BackgroundColor.SetColor(softBlue);
            ws.Cells[curRow, 1].Style.Indent = 1;
            ws.Cells[curRow, 1].Style.VerticalAlignment = ExcelVerticalAlignment.Center;
            ws.Row(curRow).Height = 24;
            curRow++;

            var insights = report.GenerateInsights(isBranch);
            foreach (var insight in insights)
            {
                ws.Cells[curRow, 1, curRow, 8].Merge = true;
                ws.Cells[curRow, 1].Value = "• " + insight;
                ws.Cells[curRow, 1].Style.Font.Name = "Microsoft YaHei";
                ws.Cells[curRow, 1].Style.Font.Size = 10;
                ws.Cells[curRow, 1].Style.Font.Color.SetColor(navy);
                ws.Cells[curRow, 1].Style.Fill.PatternType = ExcelFillStyle.Solid;
                ws.Cells[curRow, 1].Style.Fill.BackgroundColor.SetColor(Color.FromArgb(248, 250, 252));
                ws.Cells[curRow, 1].Style.WrapText = true;
                ws.Cells[curRow, 1].Style.Indent = 1;
                ws.Cells[curRow, 1].Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                ws.Row(curRow).Height = 24;
                ws.Cells[curRow, 1, curRow, 8].Style.Border.Bottom.Style = ExcelBorderStyle.Hair;
                ws.Cells[curRow, 1, curRow, 8].Style.Border.Bottom.Color.SetColor(borderColor);
                curRow++;
            }

            // 4. 各工作表明细汇总表（支持超链接一键跳转！）
            curRow++;
            ws.Cells[curRow, 1, curRow, 8].Merge = true;
            ws.Cells[curRow, 1].Value = "各工作表核对汇总（点击工作表名直达明细）";
            ws.Cells[curRow, 1].Style.Font.Name = "Microsoft YaHei";
            ws.Cells[curRow, 1].Style.Font.Bold = true;
            ws.Cells[curRow, 1].Style.Font.Size = 11;
            ws.Cells[curRow, 1].Style.Font.Color.SetColor(Color.White);
            ws.Cells[curRow, 1].Style.Fill.PatternType = ExcelFillStyle.Solid;
            ws.Cells[curRow, 1].Style.Fill.BackgroundColor.SetColor(blue);
            ws.Cells[curRow, 1].Style.Indent = 1;
            ws.Row(curRow).Height = 24;
            curRow++;

            var sheetHeaders = new[] { "工作表名称(点击跳转)", "总票数", "正常票数", "多收/差价", "未匹配规则", "账单总金额", "核算总金额", "差价总额(元)" };
            for (int c = 0; c < sheetHeaders.Length; c++)
            {
                var cell = ws.Cells[curRow, c + 1];
                cell.Value = sheetHeaders[c];
                cell.Style.Font.Bold = true;
                cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
                cell.Style.Fill.BackgroundColor.SetColor(slate);
                cell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            }
            ws.Row(curRow).Height = 22;
            int sheetTableStart = curRow;
            curRow++;

            foreach (var s in report.SheetSummaries)
            {
                var nameCell = ws.Cells[curRow, 1];
                var safeRef = s.SheetName.Replace("'", "''");
                nameCell.Hyperlink = new ExcelHyperLink($"'{safeRef}'!A1", s.SheetName);
                nameCell.Style.Font.Color.SetColor(blue);
                nameCell.Style.Font.UnderLine = true;
                nameCell.Style.Font.Bold = true;

                ws.Cells[curRow, 2].Value = s.TotalRows;
                ws.Cells[curRow, 3].Value = s.NormalRows;
                ws.Cells[curRow, 4].Value = s.OverchargeRows;
                ws.Cells[curRow, 5].Value = s.UnmatchedRows;
                ws.Cells[curRow, 6].Value = s.TotalBillAmount;
                ws.Cells[curRow, 7].Value = s.TotalCalculatedAmount;
                ws.Cells[curRow, 8].Value = s.OverchargeAmount;
                ws.Cells[curRow, 6, curRow, 8].Style.Numberformat.Format = "#,##0.00";

                if (s.OverchargeAmount > 0)
                {
                    ws.Cells[curRow, 8].Style.Fill.PatternType = ExcelFillStyle.Solid;
                    ws.Cells[curRow, 8].Style.Fill.BackgroundColor.SetColor(redBg);
                    ws.Cells[curRow, 8].Style.Font.Color.SetColor(redFg);
                    ws.Cells[curRow, 8].Style.Font.Bold = true;
                }
                ws.Row(curRow).Height = 21;
                curRow++;
            }
            ApplySoftGridBorder(ws.Cells[sheetTableStart, 1, curRow - 1, 8], borderColor);

            // 5. Top 10 异常省份 与 Top 10 异常结算对象
            var topProvs = report.GetTopProvinces(10);
            if (topProvs.Count > 0)
            {
                curRow++;
                ws.Cells[curRow, 1, curRow, 8].Merge = true;
                ws.Cells[curRow, 1].Value = "Top 10 异常省份分布";
                ws.Cells[curRow, 1].Style.Font.Bold = true;
                ws.Cells[curRow, 1].Style.Font.Color.SetColor(Color.White);
                ws.Cells[curRow, 1].Style.Fill.PatternType = ExcelFillStyle.Solid;
                ws.Cells[curRow, 1].Style.Fill.BackgroundColor.SetColor(navy);
                ws.Cells[curRow, 1].Style.Indent = 1;
                ws.Row(curRow).Height = 24;
                curRow++;

                var pHeaders = new[] { "排名", "省份", "总票数", "多收票数", "未匹配票数", "异常率", "账单金额(元)", "多收差价(元)" };
                for (int c = 0; c < pHeaders.Length; c++)
                {
                    var cell = ws.Cells[curRow, c + 1];
                    cell.Value = pHeaders[c];
                    cell.Style.Font.Bold = true;
                    cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
                    cell.Style.Fill.BackgroundColor.SetColor(slate);
                    cell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                }
                int provStart = curRow;
                curRow++;

                for (int i = 0; i < topProvs.Count; i++)
                {
                    var g = topProvs[i];
                    ws.Cells[curRow, 1].Value = i + 1;
                    ws.Cells[curRow, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    ws.Cells[curRow, 2].Value = g.Name;
                    ws.Cells[curRow, 3].Value = g.TotalCount;
                    ws.Cells[curRow, 4].Value = g.OverchargeCount;
                    ws.Cells[curRow, 5].Value = g.UnmatchedCount;
                    ws.Cells[curRow, 6].Value = g.OverchargeRate;
                    ws.Cells[curRow, 6].Style.Numberformat.Format = "0.0%";
                    ws.Cells[curRow, 7].Value = g.TotalBillAmount;
                    ws.Cells[curRow, 8].Value = g.OverchargeAmount;
                    ws.Cells[curRow, 7, curRow, 8].Style.Numberformat.Format = "#,##0.00";
                    if (g.OverchargeAmount > 0)
                        ws.Cells[curRow, 8].Style.Font.Color.SetColor(redFg);
                    curRow++;
                }
                ApplySoftGridBorder(ws.Cells[provStart, 1, curRow - 1, 8], borderColor);
            }

            // 6. Top 10 异常网点/结算对象
            var topEntities = report.GetTopEntities(10);
            if (topEntities.Count > 0)
            {
                curRow++;
                ws.Cells[curRow, 1, curRow, 8].Merge = true;
                ws.Cells[curRow, 1].Value = isBranch ? "Top 10 客户分布（含未匹配提醒）" : "Top 10 异常网点/快递公司分布";
                ws.Cells[curRow, 1].Style.Font.Bold = true;
                ws.Cells[curRow, 1].Style.Font.Color.SetColor(Color.White);
                ws.Cells[curRow, 1].Style.Fill.PatternType = ExcelFillStyle.Solid;
                ws.Cells[curRow, 1].Style.Fill.BackgroundColor.SetColor(navy);
                ws.Cells[curRow, 1].Style.Indent = 1;
                ws.Row(curRow).Height = 24;
                curRow++;

                var eHeaders = new[] { "排名", isBranch ? "结算客户" : "网点/快递", "总票数", "多收票数", "未匹配票数", "异常率", "账单金额(元)", "多收差价(元)" };
                for (int c = 0; c < eHeaders.Length; c++)
                {
                    var cell = ws.Cells[curRow, c + 1];
                    cell.Value = eHeaders[c];
                    cell.Style.Font.Bold = true;
                    cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
                    cell.Style.Fill.BackgroundColor.SetColor(slate);
                    cell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                }
                int entStart = curRow;
                curRow++;

                for (int i = 0; i < topEntities.Count; i++)
                {
                    var g = topEntities[i];
                    ws.Cells[curRow, 1].Value = i + 1;
                    ws.Cells[curRow, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    ws.Cells[curRow, 2].Value = g.Name;
                    ws.Cells[curRow, 3].Value = g.TotalCount;
                    ws.Cells[curRow, 4].Value = g.OverchargeCount;
                    ws.Cells[curRow, 5].Value = g.UnmatchedCount;
                    ws.Cells[curRow, 6].Value = g.OverchargeRate;
                    ws.Cells[curRow, 6].Style.Numberformat.Format = "0.0%";
                    ws.Cells[curRow, 7].Value = g.TotalBillAmount;
                    ws.Cells[curRow, 8].Value = g.OverchargeAmount;
                    ws.Cells[curRow, 7, curRow, 8].Style.Numberformat.Format = "#,##0.00";
                    if (g.OverchargeAmount > 0)
                        ws.Cells[curRow, 8].Style.Font.Color.SetColor(redFg);
                    curRow++;
                }
                ApplySoftGridBorder(ws.Cells[entStart, 1, curRow - 1, 8], borderColor);
            }

            // 统一列宽（美观留白）
            ws.Column(1).Width = 24;
            ws.Column(2).Width = 18;
            ws.Column(3).Width = 13;
            ws.Column(4).Width = 13;
            ws.Column(5).Width = 13;
            ws.Column(6).Width = 15;
            ws.Column(7).Width = 15;
            ws.Column(8).Width = 16;
        }

        private static void ApplySoftGridBorder(ExcelRange range, Color color)
        {
            range.Style.Border.Top.Style = ExcelBorderStyle.Thin;
            range.Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
            range.Style.Border.Left.Style = ExcelBorderStyle.Thin;
            range.Style.Border.Right.Style = ExcelBorderStyle.Thin;
            range.Style.Border.Top.Color.SetColor(color);
            range.Style.Border.Bottom.Color.SetColor(color);
            range.Style.Border.Left.Color.SetColor(color);
            range.Style.Border.Right.Color.SetColor(color);
        }

        /// <summary>
        /// 无 UI 导出全国最优快递资费表（方便调用与单元测试）
        /// </summary>
        public static void ExportOptimalFeesToFile(
            string filePath,
            Dictionary<string, (string company, decimal price)> optimalFeeDict)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("导出路径不能为空", nameof(filePath));

            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            using var package = new ExcelPackage();
            var ws = package.Workbook.Worksheets.Add("资费表");

            var uniqueCompanies = optimalFeeDict.Values
                .Select(x => x.company)
                .Where(c => !string.IsNullOrEmpty(c))
                .Distinct()
                .ToList();

            var colorPalette = new[]
            {
                Color.FromArgb(255, 230, 230),
                Color.FromArgb(230, 255, 230),
                Color.FromArgb(230, 230, 255),
                Color.FromArgb(255, 255, 230),
                Color.FromArgb(230, 255, 255),
                Color.FromArgb(255, 230, 255)
            };

            var companyColors = new Dictionary<string, Color>();
            for (int i = 0; i < uniqueCompanies.Count; i++)
                companyColors[uniqueCompanies[i]] = colorPalette[i % colorPalette.Length];

            var navyHeader = Color.FromArgb(30, 41, 59);
            var subHeader = Color.FromArgb(241, 245, 249);
            var softBorder = Color.FromArgb(203, 213, 225);

            // 表头
            ws.Cells["A1:A2"].Merge = true;
            ws.Cells["A1"].Value = "省份";
            ws.Cells["A1"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            ws.Cells["A1"].Style.VerticalAlignment = ExcelVerticalAlignment.Center;
            ws.Cells["A1"].Style.Font.Bold = true;
            ws.Cells["A1"].Style.Font.Color.SetColor(Color.White);
            ws.Cells["A1"].Style.Fill.PatternType = ExcelFillStyle.Solid;
            ws.Cells["A1"].Style.Fill.BackgroundColor.SetColor(navyHeader);

            int col = 2;
            for (int kg = 1; kg <= 30; kg++)
            {
                ws.Cells[1, col, 1, col + 1].Merge = true;
                ws.Cells[1, col].Value = $"{kg}kg";
                ws.Cells[1, col].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                ws.Cells[1, col].Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                ws.Cells[1, col].Style.Font.Bold = true;
                ws.Cells[1, col].Style.Font.Color.SetColor(Color.White);
                ws.Cells[1, col].Style.Fill.PatternType = ExcelFillStyle.Solid;
                ws.Cells[1, col].Style.Fill.BackgroundColor.SetColor(navyHeader);

                ws.Cells[2, col].Value = "公司";
                ws.Cells[2, col].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                ws.Cells[2, col].Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                ws.Cells[2, col].Style.Font.Bold = true;
                ws.Cells[2, col].Style.Fill.PatternType = ExcelFillStyle.Solid;
                ws.Cells[2, col].Style.Fill.BackgroundColor.SetColor(subHeader);

                ws.Cells[2, col + 1].Value = "价格(元)";
                ws.Cells[2, col + 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                ws.Cells[2, col + 1].Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                ws.Cells[2, col + 1].Style.Font.Bold = true;
                ws.Cells[2, col + 1].Style.Fill.PatternType = ExcelFillStyle.Solid;
                ws.Cells[2, col + 1].Style.Fill.BackgroundColor.SetColor(subHeader);

                col += 2;
            }
            ws.Row(1).Height = 24;
            ws.Row(2).Height = 20;
            ws.View.FreezePanes(3, 2);

            ws.Column(1).Width = 10;
            for (int i = 2; i <= col - 1; i += 2)
            {
                ws.Column(i).Width = 12;
                ws.Column(i + 1).Width = 8;
            }

            var provinces = optimalFeeDict.Keys
                .Select(k => k.Split('_')[0])
                .Distinct()
                .OrderBy(p => p);

            int row = 3;
            foreach (var province in provinces)
            {
                ws.Cells[row, 1].Value = province;
                ws.Cells[row, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                ws.Cells[row, 1].Style.VerticalAlignment = ExcelVerticalAlignment.Center;

                for (int kg = 1; kg <= 30; kg++)
                {
                    var key = $"{province}_{kg}";
                    int targetCol = 2 + (kg - 1) * 2;

                    if (optimalFeeDict.TryGetValue(key, out var data))
                    {
                        var companyCell = ws.Cells[row, targetCol];
                        companyCell.Value = data.company;
                        companyCell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                        companyCell.Style.VerticalAlignment = ExcelVerticalAlignment.Center;

                        if (!string.IsNullOrEmpty(data.company) && companyColors.TryGetValue(data.company, out var color))
                        {
                            companyCell.Style.Fill.PatternType = ExcelFillStyle.Solid;
                            companyCell.Style.Fill.BackgroundColor.SetColor(color);
                        }

                        var priceCell = ws.Cells[row, targetCol + 1];
                        priceCell.Value = data.price;
                        priceCell.Style.Numberformat.Format = "0.00";
                        priceCell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                        priceCell.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                    }
                }

                row++;
            }

            if (row > 3)
            {
                ApplySoftGridBorder(ws.Cells[1, 1, row - 1, col - 1], softBorder);
                ws.Cells[1, 1, row - 1, col - 1].Style.Border.BorderAround(ExcelBorderStyle.Medium, navyHeader);
            }

            if (companyColors.Count > 0)
            {
                var winCounts = optimalFeeDict.Values
                    .Where(v => !string.IsNullOrEmpty(v.company))
                    .GroupBy(v => v.company)
                    .ToDictionary(g => g.Key, g => g.Count());
                int totalSlots = Math.Max(1, winCounts.Values.Sum());

                int legendRow = row + 2;
                ws.Cells[legendRow, 1, legendRow, 4].Merge = true;
                ws.Cells[legendRow, 1].Value = "各快递最优胜出统计与颜色图例（省 × 重量段）";
                ws.Cells[legendRow, 1].Style.Font.Bold = true;
                ws.Cells[legendRow, 1].Style.Font.Color.SetColor(Color.White);
                ws.Cells[legendRow, 1].Style.Fill.PatternType = ExcelFillStyle.Solid;
                ws.Cells[legendRow, 1].Style.Fill.BackgroundColor.SetColor(navyHeader);

                ws.Cells[legendRow + 1, 1].Value = "快递公司";
                ws.Cells[legendRow + 1, 2].Value = "最优格数";
                ws.Cells[legendRow + 1, 3].Value = "占比";
                ws.Cells[legendRow + 1, 4].Value = "颜色标识";
                ws.Cells[legendRow + 1, 1, legendRow + 1, 4].Style.Font.Bold = true;
                ws.Cells[legendRow + 1, 1, legendRow + 1, 4].Style.Fill.PatternType = ExcelFillStyle.Solid;
                ws.Cells[legendRow + 1, 1, legendRow + 1, 4].Style.Fill.BackgroundColor.SetColor(subHeader);

                int rStats = legendRow + 2;
                foreach (var company in companyColors.OrderByDescending(kv => winCounts.GetValueOrDefault(kv.Key)))
                {
                    int wins = winCounts.GetValueOrDefault(company.Key);
                    ws.Cells[rStats, 1].Value = company.Key;
                    ws.Cells[rStats, 2].Value = wins;
                    ws.Cells[rStats, 3].Value = (decimal)wins / totalSlots;
                    ws.Cells[rStats, 3].Style.Numberformat.Format = "0.0%";
                    var cCell = ws.Cells[rStats, 4];
                    cCell.Value = "图例";
                    cCell.Style.Fill.PatternType = ExcelFillStyle.Solid;
                    cCell.Style.Fill.BackgroundColor.SetColor(company.Value);
                    cCell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    rStats++;
                }
                ApplySoftGridBorder(ws.Cells[legendRow + 1, 1, rStats - 1, 4], softBorder);
            }

            var dir = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            package.SaveAs(new FileInfo(filePath));
        }

        public static void ExportToExcelFinal(Dictionary<string, (string company, decimal price)> optimalFeeDict)
        {
            using var saveDialog = new SaveFileDialog
            {
                Filter = "Excel文件(*.xlsx)|*.xlsx",
                FileName = $"快递资费表_{DateTime.Now:yyyyMMdd}"
            };

            if (saveDialog.ShowDialog() == DialogResult.OK)
            {
                ExportOptimalFeesToFile(saveDialog.FileName, optimalFeeDict);
                MessageBox.Show("Excel文件生成成功！", "完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        /// <summary>
        /// 为指定客户/快递公司导出全国各省 1~30kg 专属报价表（行=省份，列=1kg~30kg），供网点发给客户对价
        /// </summary>
        public static void ExportSingleCompanyRatesToFile(string filePath, string companyName, DateTime date)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("导出路径不能为空", nameof(filePath));
            if (string.IsNullOrWhiteSpace(companyName))
                throw new ArgumentException("结算对象名称不能为空", nameof(companyName));

            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            using var package = new ExcelPackage();
            var ws = package.Workbook.Worksheets.Add($"{companyName}_报价表");

            var navyHeader = Color.FromArgb(30, 41, 59);
            var subHeader = Color.FromArgb(241, 245, 249);
            var zebraBg = Color.FromArgb(248, 250, 252);
            var softBorder = Color.FromArgb(203, 213, 225);

            // 标题行
            ws.Cells[1, 1, 1, 31].Merge = true;
            ws.Cells[1, 1].Value = $"{companyName} 专属运费报价表（生效日期：{date:yyyy-MM-dd}，单位：元）";
            ws.Cells[1, 1].Style.Font.Name = "Microsoft YaHei";
            ws.Cells[1, 1].Style.Font.Bold = true;
            ws.Cells[1, 1].Style.Font.Size = 14;
            ws.Cells[1, 1].Style.Font.Color.SetColor(Color.White);
            ws.Cells[1, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            ws.Cells[1, 1].Style.VerticalAlignment = ExcelVerticalAlignment.Center;
            ws.Cells[1, 1].Style.Fill.PatternType = ExcelFillStyle.Solid;
            ws.Cells[1, 1].Style.Fill.BackgroundColor.SetColor(navyHeader);
            ws.Row(1).Height = 32;

            // 表头行
            ws.Cells[2, 1].Value = "省份";
            ws.Cells[2, 1].Style.Font.Bold = true;
            ws.Cells[2, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            ws.Cells[2, 1].Style.VerticalAlignment = ExcelVerticalAlignment.Center;
            ws.Cells[2, 1].Style.Fill.PatternType = ExcelFillStyle.Solid;
            ws.Cells[2, 1].Style.Fill.BackgroundColor.SetColor(subHeader);
            ws.Column(1).Width = 12;
            ws.Row(2).Height = 22;

            for (int kg = 1; kg <= 30; kg++)
            {
                var cell = ws.Cells[2, kg + 1];
                cell.Value = $"{kg}kg";
                cell.Style.Font.Bold = true;
                cell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                cell.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
                cell.Style.Fill.BackgroundColor.SetColor(subHeader);
                ws.Column(kg + 1).Width = 8.5;
            }

            var provinces = CityDict.ProvinceCityDict.Keys.ToList();
            for (int i = 0; i < provinces.Count; i++)
            {
                int row = i + 3;
                var province = provinces[i];
                var provCell = ws.Cells[row, 1];
                provCell.Value = province;
                provCell.Style.Font.Bold = true;
                provCell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                provCell.Style.VerticalAlignment = ExcelVerticalAlignment.Center;

                if (i % 2 == 1)
                {
                    ws.Cells[row, 1, row, 31].Style.Fill.PatternType = ExcelFillStyle.Solid;
                    ws.Cells[row, 1, row, 31].Style.Fill.BackgroundColor.SetColor(zebraBg);
                }

                for (int kg = 1; kg <= 30; kg++)
                {
                    var calc = ExpressTool.CalculateDetailed(companyName, province, string.Empty, kg, date);
                    var priceCell = ws.Cells[row, kg + 1];
                    if (calc.IsValid)
                    {
                        priceCell.Value = calc.TotalFee;
                        priceCell.Style.Numberformat.Format = "0.00";
                    }
                    else
                    {
                        priceCell.Value = "--";
                        priceCell.Style.Font.Color.SetColor(Color.FromArgb(148, 163, 184));
                    }
                    priceCell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    priceCell.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                }
                ws.Row(row).Height = 20;
            }

            ApplySoftGridBorder(ws.Cells[2, 1, provinces.Count + 2, 31], softBorder);
            ws.Cells[2, 1, 2, 31].AutoFilter = true;
            ws.View.FreezePanes(3, 2);

            var dir = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            package.SaveAs(new FileInfo(filePath));
        }
    }
}
