using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using ExpressTools.helper;
using OfficeOpenXml;
using OfficeOpenXml.Style;

namespace ExpressTools.ExcelFeeChecker
{
    /// <summary>
    /// 申诉核减明细表导出 与 网点结算按客户一键拆表导出服务
    /// </summary>
    public static class BillingExportService
    {
        public static List<DisputeRecord> BuildDisputeRecordsFromReport(ReconcileBatchReport report)
        {
            var records = new List<DisputeRecord>();
            if (report?.Anomalies == null)
                return records;

            foreach (var a in report.Anomalies)
            {
                if (string.IsNullOrWhiteSpace(a.TrackingId))
                    continue;

                var category = string.IsNullOrWhiteSpace(a.AnomalyCategory) ? a.StatusText : a.AnomalyCategory;
                decimal claim = a.OverchargeAmount;
                if (claim <= 0m && (category == "重复结算" || category == "退件错收" || category == "幽灵单号"))
                    claim = a.BillAmount;

                var evidence = string.Join(" | ",
                    new[] { a.Alert, a.Formula }
                        .Where(s => !string.IsNullOrWhiteSpace(s))
                        .Select(s => s.Replace("\r", " ").Replace("\n", " ").Trim()));

                records.Add(new DisputeRecord
                {
                    TrackingId = a.TrackingId.Trim(),
                    EntityName = a.EntityName ?? string.Empty,
                    Province = a.Province ?? string.Empty,
                    City = a.City ?? string.Empty,
                    ProductInfo = a.ProductInfo ?? string.Empty,
                    Category = category,
                    BillAmount = a.BillAmount,
                    CalculatedAmount = a.CalculatedAmount,
                    ClaimAmount = Math.Round(claim, 2),
                    Evidence = evidence,
                    Status = DisputeRecord.StatusPending,
                    BillDate = a.BillDate == DateTime.MinValue ? null : a.BillDate
                });
            }

            return records;
        }

        public static void ExportDisputeClaimExcel(ReconcileBatchReport report, string outputPath)
        {
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            var records = BuildDisputeRecordsFromReport(report);
            ExportDisputeRecordsExcel(records, outputPath, "快递运费申诉核减明细表");
        }

        public static void ExportDisputeRecordsExcel(IReadOnlyList<DisputeRecord> records, string outputPath, string title = "快递运费申诉核减追踪表")
        {
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            var list = records ?? Array.Empty<DisputeRecord>();

            var dir = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            using var package = new ExcelPackage();

            // Sheet 1: 申诉汇总
            var wsSum = package.Workbook.Worksheets.Add("申诉汇总");
            wsSum.View.ShowGridLines = true;
            wsSum.Cells["A1:E1"].Merge = true;
            wsSum.Cells["A1"].Value = title;
            wsSum.Cells["A1"].Style.Font.Size = 16;
            wsSum.Cells["A1"].Style.Font.Bold = true;
            wsSum.Cells["A1"].Style.Font.Color.SetColor(Color.White);
            wsSum.Cells["A1"].Style.Fill.PatternType = ExcelFillStyle.Solid;
            wsSum.Cells["A1"].Style.Fill.BackgroundColor.SetColor(Color.FromArgb(30, 41, 59));
            wsSum.Cells["A1"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            wsSum.Cells["A1"].Style.VerticalAlignment = ExcelVerticalAlignment.Center;
            wsSum.Row(1).Height = 32;

            wsSum.Cells["A2:E2"].Merge = true;
            wsSum.Cells["A2"].Value = $"生成时间：{DateTime.Now:yyyy-MM-dd HH:mm:ss}  |  记录总数：{list.Count:N0} 条  |  预期核减总额：{list.Sum(x => x.ClaimAmount):N2} 元  |  已核减退回：{list.Sum(x => x.ActualRecovered):N2} 元";
            wsSum.Cells["A2"].Style.Font.Color.SetColor(Color.FromArgb(71, 85, 105));
            wsSum.Cells["A2"].Style.Fill.PatternType = ExcelFillStyle.Solid;
            wsSum.Cells["A2"].Style.Fill.BackgroundColor.SetColor(Color.FromArgb(241, 245, 249));
            wsSum.Cells["A2"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            wsSum.Row(2).Height = 22;

            var sumHeaders = new[] { "异常分类", "单号数量", "账单金额合计", "预期核减金额", "已核减退回" };
            for (int c = 0; c < sumHeaders.Length; c++)
            {
                var cell = wsSum.Cells[4, c + 1];
                cell.Value = sumHeaders[c];
                StyleHeaderCell(cell, Color.FromArgb(37, 99, 235));
            }

            var grouped = list.GroupBy(x => string.IsNullOrWhiteSpace(x.Category) ? "资费多收" : x.Category)
                .OrderByDescending(g => g.Sum(x => x.ClaimAmount))
                .ToList();

            int sr = 5;
            foreach (var g in grouped)
            {
                wsSum.Cells[sr, 1].Value = g.Key;
                wsSum.Cells[sr, 2].Value = g.Count();
                wsSum.Cells[sr, 3].Value = g.Sum(x => x.BillAmount);
                wsSum.Cells[sr, 4].Value = g.Sum(x => x.ClaimAmount);
                wsSum.Cells[sr, 5].Value = g.Sum(x => x.ActualRecovered);
                wsSum.Cells[sr, 3, sr, 5].Style.Numberformat.Format = "#,##0.00";
                ApplyThinBorder(wsSum.Cells[sr, 1, sr, 5]);
                sr++;
            }

            wsSum.Cells[sr, 1].Value = "合计";
            wsSum.Cells[sr, 2].Value = list.Count;
            wsSum.Cells[sr, 3].Value = list.Sum(x => x.BillAmount);
            wsSum.Cells[sr, 4].Value = list.Sum(x => x.ClaimAmount);
            wsSum.Cells[sr, 5].Value = list.Sum(x => x.ActualRecovered);
            wsSum.Cells[sr, 1, sr, 5].Style.Font.Bold = true;
            wsSum.Cells[sr, 1, sr, 5].Style.Fill.PatternType = ExcelFillStyle.Solid;
            wsSum.Cells[sr, 1, sr, 5].Style.Fill.BackgroundColor.SetColor(Color.FromArgb(219, 234, 254));
            wsSum.Cells[sr, 3, sr, 5].Style.Numberformat.Format = "#,##0.00";
            ApplyThinBorder(wsSum.Cells[sr, 1, sr, 5]);
            wsSum.Cells[1, 1, sr, 5].AutoFitColumns(14, 34);

            // Sheet 2: 申诉明细清单
            var ws = package.Workbook.Worksheets.Add("申诉明细清单");
            var headers = new[]
            {
                "序号", "快递单号", "结算对象/网点", "省份", "城市", "商品信息",
                "异常分类", "账单日期", "账单金额", "核对金额", "预期核减金额",
                "已核减退回", "处理状态", "举证说明/计算依据", "备注/网点反馈"
            };
            for (int c = 0; c < headers.Length; c++)
            {
                var cell = ws.Cells[1, c + 1];
                cell.Value = headers[c];
                StyleHeaderCell(cell, Color.FromArgb(30, 41, 59));
            }
            ws.Row(1).Height = 26;

            int r = 2;
            foreach (var item in list)
            {
                ws.Cells[r, 1].Value = r - 1;
                ws.Cells[r, 2].Value = item.TrackingId;
                ws.Cells[r, 3].Value = item.EntityName;
                ws.Cells[r, 4].Value = item.Province;
                ws.Cells[r, 5].Value = item.City;
                ws.Cells[r, 6].Value = item.ProductInfo;
                ws.Cells[r, 7].Value = item.Category;
                ws.Cells[r, 8].Value = item.BillDate?.ToString("yyyy-MM-dd") ?? string.Empty;
                ws.Cells[r, 9].Value = item.BillAmount;
                ws.Cells[r, 10].Value = item.CalculatedAmount;
                ws.Cells[r, 11].Value = item.ClaimAmount;
                ws.Cells[r, 12].Value = item.ActualRecovered;
                ws.Cells[r, 13].Value = item.StatusDisplay;
                ws.Cells[r, 14].Value = item.Evidence;
                ws.Cells[r, 15].Value = item.Remark;

                ws.Cells[r, 9, r, 12].Style.Numberformat.Format = "#,##0.00";
                if (item.ClaimAmount > 0m)
                    ws.Cells[r, 11].Style.Font.Color.SetColor(Color.FromArgb(220, 38, 38));
                if (r % 2 == 1)
                {
                    ws.Cells[r, 1, r, headers.Length].Style.Fill.PatternType = ExcelFillStyle.Solid;
                    ws.Cells[r, 1, r, headers.Length].Style.Fill.BackgroundColor.SetColor(Color.FromArgb(248, 250, 252));
                }
                ApplyThinBorder(ws.Cells[r, 1, r, headers.Length]);
                r++;
            }

            if (list.Count > 0)
                ws.Cells[1, 1, r - 1, headers.Length].AutoFilter = true;

            ws.View.FreezePanes(2, 1);
            ws.Cells[1, 1, Math.Max(1, r - 1), headers.Length].AutoFitColumns(10, 48);

            package.SaveAs(new FileInfo(outputPath));
        }

        /// <summary>
        /// 网点结算端：按「订单客户」一键拆分总账单为独立精美的客户对账单 Excel 文件
        /// </summary>
        public static (int CustomerCount, int TotalRows, List<string> OutputFiles) SplitBillsByCustomer(
            string sourcePathOrFolder,
            string outputDir,
            Action<string> log = null)
        {
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            var outputFiles = new List<string>();
            if (string.IsNullOrWhiteSpace(sourcePathOrFolder) || string.IsNullOrWhiteSpace(outputDir))
                return (0, 0, outputFiles);

            var files = new List<string>();
            if (File.Exists(sourcePathOrFolder) && sourcePathOrFolder.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
                files.Add(sourcePathOrFolder);
            else if (Directory.Exists(sourcePathOrFolder))
                files.AddRange(Eppplushelpr.RetrieveFiles(sourcePathOrFolder, ".xlsx")
                    .Where(f => Path.GetDirectoryName(f)?.Contains("_backup_", StringComparison.OrdinalIgnoreCase) != true));

            if (files.Count == 0)
            {
                log?.Invoke("未找到可拆分的 .xlsx 文件");
                return (0, 0, outputFiles);
            }

            var customerBuckets = new Dictionary<string, (List<string> Headers, List<object[]> Rows, int AmountCol, int WeightCol, int ProvinceCol)>(StringComparer.OrdinalIgnoreCase);

            foreach (var file in files)
            {
                using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                using var pkg = new ExcelPackage(stream);
                foreach (var ws in pkg.Workbook.Worksheets)
                {
                    if (ws.Name.Contains("核对分析报表", StringComparison.Ordinal))
                        continue;

                    var matrix = Eppplushelpr.ReadWorksheetMatrix(ws, out int rows, out int cols);
                    if (matrix == null || rows <= 1 || cols <= 0)
                        continue;

                    var headers = new List<string>(cols);
                    for (int c = 0; c < cols; c++)
                        headers.Add(matrix[0, c]?.ToString()?.Trim() ?? string.Empty);

                    var idx = ExcelFeeProcessor.MatchHeaderIndices(headers);
                    if (!idx.TryGetValue("CustomerName", out int custCol) || custCol < 0 || custCol >= cols)
                        continue;

                    // 优先使用核算后的「账单价格」和「计费重量」列
                    int amtCol = headers.FindIndex(h => h == "账单价格");
                    if (amtCol < 0 && idx.TryGetValue("Amount", out int rawAmt)) amtCol = rawAmt;
                    int wtCol = headers.FindIndex(h => h == "计费重量");
                    if (wtCol < 0 && idx.TryGetValue("Weight", out int rawWt)) wtCol = rawWt;
                    int provCol = idx.TryGetValue("ToProvince", out int pCol) ? pCol : -1;

                    for (int r = 1; r < rows; r++)
                    {
                        var cust = matrix[r, custCol]?.ToString()?.Trim();
                        if (string.IsNullOrEmpty(cust)) continue;

                        if (!customerBuckets.TryGetValue(cust, out var bucket))
                        {
                            bucket = (headers, new List<object[]>(), amtCol, wtCol, provCol);
                            customerBuckets[cust] = bucket;
                        }

                        var rowData = new object[cols];
                        for (int c = 0; c < cols; c++)
                            rowData[c] = matrix[r, c];
                        bucket.Rows.Add(rowData);
                    }
                }
            }

            Directory.CreateDirectory(outputDir);
            var monthTag = DateTime.Now.ToString("yyyy年MM月");
            int totalRows = 0;

            foreach (var kv in customerBuckets.OrderBy(k => k.Key))
            {
                var customerName = kv.Key;
                var (headers, rows, amtCol, wtCol, provCol) = kv.Value;
                if (rows.Count == 0) continue;

                var safeName = SanitizeFileName(customerName);
                var outPath = Path.Combine(outputDir, $"{monthTag}_{safeName}_快递对账单.xlsx");

                using var outPkg = new ExcelPackage();

                // Sheet 1: 客户对账封面汇总
                var wsCover = outPkg.Workbook.Worksheets.Add("对账汇总封面");
                wsCover.Cells["A1:D1"].Merge = true;
                wsCover.Cells["A1"].Value = $"{customerName} · {monthTag}快递对账单";
                wsCover.Cells["A1"].Style.Font.Size = 15;
                wsCover.Cells["A1"].Style.Font.Bold = true;
                wsCover.Cells["A1"].Style.Font.Color.SetColor(Color.White);
                wsCover.Cells["A1"].Style.Fill.PatternType = ExcelFillStyle.Solid;
                wsCover.Cells["A1"].Style.Fill.BackgroundColor.SetColor(Color.FromArgb(30, 41, 59));
                wsCover.Cells["A1"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                wsCover.Row(1).Height = 32;

                decimal sumAmount = amtCol >= 0 ? rows.Sum(r => amtCol < r.Length ? AppHelpers.ParseDecimal(r[amtCol]) : 0m) : 0m;
                decimal sumWeight = wtCol >= 0 ? rows.Sum(r => wtCol < r.Length ? AppHelpers.ParseDecimal(r[wtCol]) : 0m) : 0m;

                wsCover.Cells["A3"].Value = "结算客户";
                wsCover.Cells["B3"].Value = customerName;
                wsCover.Cells["C3"].Value = "生成日期";
                wsCover.Cells["D3"].Value = DateTime.Now.ToString("yyyy-MM-dd");
                wsCover.Cells["A4"].Value = "总票数";
                wsCover.Cells["B4"].Value = rows.Count;
                wsCover.Cells["C4"].Value = "总计费重(kg)";
                wsCover.Cells["D4"].Value = sumWeight;
                wsCover.Cells["A5"].Value = "应收总金额(元)";
                wsCover.Cells["B5"].Value = sumAmount;
                wsCover.Cells["B5"].Style.Numberformat.Format = "#,##0.00";
                wsCover.Cells["B5"].Style.Font.Bold = true;
                wsCover.Cells["B5"].Style.Font.Color.SetColor(Color.FromArgb(37, 99, 235));
                wsCover.Cells["C5"].Value = "单票均价(元)";
                wsCover.Cells["D5"].Value = rows.Count > 0 ? Math.Round(sumAmount / rows.Count, 2) : 0m;
                wsCover.Cells["D5"].Style.Numberformat.Format = "#,##0.00";
                ApplyThinBorder(wsCover.Cells["A3:D5"]);

                if (provCol >= 0)
                {
                    var pHeaders = new[] { "目的省份", "票数", "总重量(kg)", "应收金额(元)" };
                    for (int c = 0; c < pHeaders.Length; c++)
                    {
                        var cell = wsCover.Cells[7, c + 1];
                        cell.Value = pHeaders[c];
                        StyleHeaderCell(cell, Color.FromArgb(37, 99, 235));
                    }

                    var provGroups = rows
                        .GroupBy(r => provCol < r.Length ? (r[provCol]?.ToString()?.Trim() ?? "未知") : "未知")
                        .OrderByDescending(g => g.Count());
                    int pr = 8;
                    foreach (var g in provGroups)
                    {
                        wsCover.Cells[pr, 1].Value = string.IsNullOrEmpty(g.Key) ? "未知" : g.Key;
                        wsCover.Cells[pr, 2].Value = g.Count();
                        wsCover.Cells[pr, 3].Value = wtCol >= 0 ? g.Sum(r => wtCol < r.Length ? AppHelpers.ParseDecimal(r[wtCol]) : 0m) : 0m;
                        wsCover.Cells[pr, 4].Value = amtCol >= 0 ? g.Sum(r => amtCol < r.Length ? AppHelpers.ParseDecimal(r[amtCol]) : 0m) : 0m;
                        wsCover.Cells[pr, 3, pr, 4].Style.Numberformat.Format = "#,##0.00";
                        ApplyThinBorder(wsCover.Cells[pr, 1, pr, 4]);
                        pr++;
                    }
                    wsCover.Cells[1, 1, pr - 1, 4].AutoFitColumns(14, 34);
                }

                // Sheet 2: 运单明细
                var wsDetail = outPkg.Workbook.Worksheets.Add("运单明细");
                for (int c = 0; c < headers.Count; c++)
                {
                    var cell = wsDetail.Cells[1, c + 1];
                    cell.Value = headers[c];
                    StyleHeaderCell(cell, Color.FromArgb(30, 41, 59));
                }
                wsDetail.Row(1).Height = 25;

                int dr = 2;
                foreach (var row in rows)
                {
                    for (int c = 0; c < Math.Min(row.Length, headers.Count); c++)
                        wsDetail.Cells[dr, c + 1].Value = row[c];
                    dr++;
                }

                wsDetail.Cells[dr, 1].Value = $"合计（{rows.Count} 票）";
                wsDetail.Cells[dr, 1, dr, headers.Count].Style.Font.Bold = true;
                wsDetail.Cells[dr, 1, dr, headers.Count].Style.Fill.PatternType = ExcelFillStyle.Solid;
                wsDetail.Cells[dr, 1, dr, headers.Count].Style.Fill.BackgroundColor.SetColor(Color.FromArgb(219, 234, 254));
                if (wtCol >= 0 && wtCol < headers.Count)
                {
                    wsDetail.Cells[dr, wtCol + 1].Value = sumWeight;
                    wsDetail.Cells[dr, wtCol + 1].Style.Numberformat.Format = "#,##0.00";
                }
                if (amtCol >= 0 && amtCol < headers.Count)
                {
                    wsDetail.Cells[dr, amtCol + 1].Value = sumAmount;
                    wsDetail.Cells[dr, amtCol + 1].Style.Numberformat.Format = "#,##0.00";
                }

                wsDetail.Cells[1, 1, dr - 1, headers.Count].AutoFilter = true;
                wsDetail.View.FreezePanes(2, 1);
                wsDetail.Cells[1, 1, dr, headers.Count].AutoFitColumns(10, 42);

                outPkg.SaveAs(new FileInfo(outPath));
                outputFiles.Add(outPath);
                totalRows += rows.Count;
                log?.Invoke($"已导出：{Path.GetFileName(outPath)}（{rows.Count} 票，应收 {sumAmount:N2} 元）");
            }

            return (outputFiles.Count, totalRows, outputFiles);
        }

        private static string SanitizeFileName(string raw)
        {
            var invalid = Path.GetInvalidFileNameChars();
            var cleaned = new string(raw.Select(ch => invalid.Contains(ch) ? '_' : ch).ToArray()).Trim();
            return string.IsNullOrEmpty(cleaned) ? "未命名客户" : cleaned;
        }

        private static void StyleHeaderCell(ExcelRange cell, Color bgColor)
        {
            cell.Style.Font.Bold = true;
            cell.Style.Font.Color.SetColor(Color.White);
            cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
            cell.Style.Fill.BackgroundColor.SetColor(bgColor);
            cell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            cell.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
            ApplyThinBorder(cell);
        }

        private static void ApplyThinBorder(ExcelRange range)
        {
            range.Style.Border.Top.Style = ExcelBorderStyle.Thin;
            range.Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
            range.Style.Border.Left.Style = ExcelBorderStyle.Thin;
            range.Style.Border.Right.Style = ExcelBorderStyle.Thin;
            var borderColor = Color.FromArgb(203, 213, 225);
            range.Style.Border.Top.Color.SetColor(borderColor);
            range.Style.Border.Bottom.Color.SetColor(borderColor);
            range.Style.Border.Left.Color.SetColor(borderColor);
            range.Style.Border.Right.Color.SetColor(borderColor);
        }
    }
}
