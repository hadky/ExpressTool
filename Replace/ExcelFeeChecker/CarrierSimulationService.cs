using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using OfficeOpenXml;
using OfficeOpenXml.Style;

namespace ExpressTools.ExcelFeeChecker
{
    public sealed class SimulationOrderInput
    {
        public string TrackingId { get; set; } = string.Empty;
        public string Province { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;
        public decimal WeightKg { get; set; }
        public DateTime Date { get; set; } = DateTime.Today;
        public decimal CurrentAmount { get; set; }
    }

    public sealed class CarrierSimulationRow
    {
        public string CompanyName { get; set; } = string.Empty;
        public int MatchedCount { get; set; }
        public int UnmatchedCount { get; set; }
        public decimal TotalFee { get; set; }
        public decimal AvgFee => MatchedCount > 0 ? Math.Round(TotalFee / MatchedCount, 2) : 0m;
        public decimal DiffVsBaseline { get; set; }
        public decimal DiffVsBest { get; set; }
    }

    public sealed class ProvinceOptimalRoute
    {
        public string Province { get; set; } = string.Empty;
        public int OrderCount { get; set; }
        public string BestCompany { get; set; } = string.Empty;
        public decimal BestTotalFee { get; set; }
        public string SecondBestCompany { get; set; } = string.Empty;
        public decimal SecondBestTotalFee { get; set; }
        public decimal PotentialSaving { get; set; }
    }

    public sealed class CarrierSimulationReport
    {
        public string SourceName { get; set; } = string.Empty;
        public int TotalOrders { get; set; }
        public decimal BaselineTotalAmount { get; set; }
        public List<CarrierSimulationRow> CarrierRanking { get; } = new();
        public List<ProvinceOptimalRoute> ProvinceRoutes { get; } = new();
        public decimal OptimalComboTotalFee { get; set; }
        public decimal ComboSavingVsBestSingle { get; set; }
        public decimal ComboSavingVsBaseline { get; set; }
        public string BestSingleCompany => CarrierRanking.FirstOrDefault(c => c.MatchedCount > 0)?.CompanyName ?? string.Empty;
        public decimal BestSingleTotalFee => CarrierRanking.FirstOrDefault(c => c.MatchedCount > 0)?.TotalFee ?? 0m;
    }

    /// <summary>
    /// 历史账单换快递降本模拟测算服务（整月横向比价 + 分省最优路由推荐）
    /// </summary>
    public static class CarrierSimulationService
    {
        public static List<SimulationOrderInput> LoadOrdersFromFile(string filePath)
        {
            var service = new ExcelImportService(null);
            var analysis = service.AnalyzeFile(filePath);
            if (!string.IsNullOrEmpty(analysis.ErrorMessage))
                throw new InvalidOperationException(analysis.ErrorMessage);

            var list = new List<SimulationOrderInput>();
            foreach (var sheet in analysis.Sheets.Where(s => s.IncludeInImport || s.ColumnMapping.ContainsKey("ToProvince")))
            {
                var rows = service.BuildPreviewRows(sheet, int.MaxValue);
                foreach (var r in rows)
                {
                    decimal wt = r.ChargeableWeight > 0m ? r.ChargeableWeight : r.Weight;
                    decimal gramThreshold = Config.GramToKgThreshold > 0m ? Config.GramToKgThreshold : 100m;
                    if (wt > gramThreshold) wt /= 1000m;
                    if (string.IsNullOrWhiteSpace(r.ToProvince) || wt <= 0m)
                        continue;

                    list.Add(new SimulationOrderInput
                    {
                        TrackingId = r.ExpressNumId ?? string.Empty,
                        Province = r.ToProvince.Trim(),
                        City = r.ToCity?.Trim() ?? string.Empty,
                        WeightKg = wt,
                        Date = r.CreateTime ?? DateTime.Today,
                        CurrentAmount = r.ChargeableAmount > 0m ? r.ChargeableAmount : r.CalculatedFee
                    });
                }
            }
            return list;
        }

        public static List<SimulationOrderInput> ConvertFromLedger(IEnumerable<ExpressInfo> records)
        {
            var list = new List<SimulationOrderInput>();
            if (records == null) return list;

            decimal gramThreshold = Config.GramToKgThreshold > 0m ? Config.GramToKgThreshold : 100m;
            foreach (var r in records)
            {
                decimal wt = r.ChargeableWeight > 0m ? r.ChargeableWeight : r.Weight;
                if (wt > gramThreshold) wt /= 1000m;
                if (string.IsNullOrWhiteSpace(r.ToProvince) || wt <= 0m)
                    continue;

                list.Add(new SimulationOrderInput
                {
                    TrackingId = r.ExpressNumId ?? string.Empty,
                    Province = r.ToProvince.Trim(),
                    City = r.ToCity?.Trim() ?? string.Empty,
                    WeightKg = wt,
                    Date = r.CreateTime ?? DateTime.Today,
                    CurrentAmount = r.ChargeableAmount
                });
            }
            return list;
        }

        public static CarrierSimulationReport SimulateOrders(
            IReadOnlyList<SimulationOrderInput> orders,
            string sourceName = "历史账单",
            IReadOnlyList<string> companies = null)
        {
            var report = new CarrierSimulationReport
            {
                SourceName = sourceName ?? "历史账单",
                TotalOrders = orders?.Count ?? 0
            };

            if (orders == null || orders.Count == 0)
                return report;

            var targetCompanies = (companies ?? ExpressTool.GetDistinctExpressCompanyNames())
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (targetCompanies.Count == 0)
                return report;

            report.BaselineTotalAmount = orders.Sum(o => o.CurrentAmount);

            // 按省份聚合每家快递的总价
            var provCarrierTotals = new Dictionary<string, (int Count, Dictionary<string, (decimal Sum, int Matched)> Totals)>(StringComparer.OrdinalIgnoreCase);

            foreach (var comp in targetCompanies)
            {
                int matched = 0, unmatched = 0;
                decimal sum = 0m;

                foreach (var ord in orders)
                {
                    var rule = ExpressTool.SelectRule(comp, ord.Province, ord.City, ord.Date);
                    var calc = ExpressTool.CalculateDetailed(rule, ord.WeightKg);
                    if (calc.IsValid)
                    {
                        matched++;
                        sum += calc.TotalFee;

                        if (!provCarrierTotals.TryGetValue(ord.Province, out var pEntry))
                        {
                            pEntry = (0, new Dictionary<string, (decimal, int)>(StringComparer.OrdinalIgnoreCase));
                            provCarrierTotals[ord.Province] = pEntry;
                        }
                        if (pEntry.Totals.TryGetValue(comp, out var ct))
                            pEntry.Totals[comp] = (ct.Sum + calc.TotalFee, ct.Matched + 1);
                        else
                            pEntry.Totals[comp] = (calc.TotalFee, 1);
                    }
                    else
                    {
                        unmatched++;
                    }
                }

                report.CarrierRanking.Add(new CarrierSimulationRow
                {
                    CompanyName = comp,
                    MatchedCount = matched,
                    UnmatchedCount = unmatched,
                    TotalFee = Math.Round(sum, 2),
                    DiffVsBaseline = Math.Round(sum - report.BaselineTotalAmount, 2)
                });
            }

            // 统计每省订单总数
            var provOrderCounts = orders
                .GroupBy(o => o.Province, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.Count(), StringComparer.OrdinalIgnoreCase);

            // 排序：优先匹配覆盖率高（匹配数 >= 80% 订单数），再按总价升序
            int minFullCover = (int)Math.Ceiling(orders.Count * 0.8);
            var sorted = report.CarrierRanking
                .OrderByDescending(c => c.MatchedCount >= minFullCover && c.MatchedCount > 0)
                .ThenByDescending(c => c.MatchedCount > 0)
                .ThenBy(c => c.MatchedCount > 0 ? c.TotalFee : decimal.MaxValue)
                .ToList();
            report.CarrierRanking.Clear();
            report.CarrierRanking.AddRange(sorted);

            decimal bestSingleFee = report.BestSingleTotalFee;
            foreach (var row in report.CarrierRanking)
            {
                row.DiffVsBest = row.MatchedCount > 0 ? Math.Round(row.TotalFee - bestSingleFee, 2) : 0m;
            }

            // 计算分省最优路由组合
            decimal comboTotal = 0m;
            foreach (var kv in provCarrierTotals.OrderByDescending(p => provOrderCounts.TryGetValue(p.Key, out var cnt) ? cnt : 0))
            {
                var prov = kv.Key;
                int pCount = provOrderCounts.TryGetValue(prov, out var pc) ? pc : 0;
                // 优先选择能覆盖该省最多订单且总价最低的快递
                var maxMatch = kv.Value.Totals.Values.Max(v => v.Matched);
                var rankedCarriers = kv.Value.Totals
                    .Where(c => c.Value.Matched >= Math.Max(1, (int)Math.Ceiling(maxMatch * 0.9)))
                    .OrderBy(c => c.Value.Sum)
                    .ToList();

                if (rankedCarriers.Count == 0) continue;

                var best = rankedCarriers[0];
                var second = rankedCarriers.Count > 1 ? rankedCarriers[1] : default;
                comboTotal += best.Value.Sum;

                report.ProvinceRoutes.Add(new ProvinceOptimalRoute
                {
                    Province = prov,
                    OrderCount = pCount,
                    BestCompany = best.Key,
                    BestTotalFee = Math.Round(best.Value.Sum, 2),
                    SecondBestCompany = rankedCarriers.Count > 1 ? second.Key : string.Empty,
                    SecondBestTotalFee = rankedCarriers.Count > 1 ? Math.Round(second.Value.Sum, 2) : 0m,
                    PotentialSaving = rankedCarriers.Count > 1 ? Math.Round(second.Value.Sum - best.Value.Sum, 2) : 0m
                });
            }

            report.OptimalComboTotalFee = Math.Round(comboTotal, 2);
            report.ComboSavingVsBestSingle = bestSingleFee > 0m ? Math.Round(bestSingleFee - comboTotal, 2) : 0m;
            report.ComboSavingVsBaseline = report.BaselineTotalAmount > 0m ? Math.Round(report.BaselineTotalAmount - comboTotal, 2) : 0m;

            return report;
        }

        public static void ExportSimulationReportExcel(CarrierSimulationReport report, string outputPath)
        {
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            if (report == null) return;

            var dir = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            using var pkg = new ExcelPackage();

            // Sheet 1: 整月快递总价横向对比
            var ws1 = pkg.Workbook.Worksheets.Add("快递整月总价对比");
            ws1.Cells["A1:G1"].Merge = true;
            ws1.Cells["A1"].Value = $"换快递降本模拟测算报表 · {report.SourceName}";
            ws1.Cells["A1"].Style.Font.Size = 15;
            ws1.Cells["A1"].Style.Font.Bold = true;
            ws1.Cells["A1"].Style.Font.Color.SetColor(Color.White);
            ws1.Cells["A1"].Style.Fill.PatternType = ExcelFillStyle.Solid;
            ws1.Cells["A1"].Style.Fill.BackgroundColor.SetColor(Color.FromArgb(30, 41, 59));
            ws1.Cells["A1"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            ws1.Row(1).Height = 32;

            ws1.Cells["A2:G2"].Merge = true;
            ws1.Cells["A2"].Value = $"测算单量：{report.TotalOrders:N0} 票  |  原账单总额：{report.BaselineTotalAmount:N2} 元  |  单一最低：{report.BestSingleCompany}({report.BestSingleTotalFee:N2}元)  |  分省最优组合：{report.OptimalComboTotalFee:N2} 元（较单一最低再省 {report.ComboSavingVsBestSingle:N2} 元）";
            ws1.Cells["A2"].Style.Fill.PatternType = ExcelFillStyle.Solid;
            ws1.Cells["A2"].Style.Fill.BackgroundColor.SetColor(Color.FromArgb(220, 252, 231));
            ws1.Cells["A2"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            ws1.Row(2).Height = 24;

            var h1 = new[] { "排名", "快递公司", "匹配票数", "未匹配票数", "模拟总运费(元)", "单票均价(元)", "较单一最低差额(元)" };
            for (int c = 0; c < h1.Length; c++)
            {
                var cell = ws1.Cells[4, c + 1];
                cell.Value = h1[c];
                cell.Style.Font.Bold = true;
                cell.Style.Font.Color.SetColor(Color.White);
                cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
                cell.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(37, 99, 235));
                cell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            }

            int r = 5;
            foreach (var row in report.CarrierRanking)
            {
                ws1.Cells[r, 1].Value = r - 4;
                ws1.Cells[r, 2].Value = row.CompanyName;
                ws1.Cells[r, 3].Value = row.MatchedCount;
                ws1.Cells[r, 4].Value = row.UnmatchedCount;
                ws1.Cells[r, 5].Value = row.TotalFee;
                ws1.Cells[r, 6].Value = row.AvgFee;
                ws1.Cells[r, 7].Value = row.DiffVsBest;
                ws1.Cells[r, 5, r, 7].Style.Numberformat.Format = "#,##0.00";
                r++;
            }
            ws1.Cells[1, 1, Math.Max(4, r - 1), 7].AutoFitColumns(12, 34);

            // Sheet 2: 分省最优路由方案
            var ws2 = pkg.Workbook.Worksheets.Add("分省最优路由方案");
            var h2 = new[] { "目的省份", "票数", "最优快递", "最优总运费(元)", "次优快递", "次优总运费(元)", "较次优节省(元)" };
            for (int c = 0; c < h2.Length; c++)
            {
                var cell = ws2.Cells[1, c + 1];
                cell.Value = h2[c];
                cell.Style.Font.Bold = true;
                cell.Style.Font.Color.SetColor(Color.White);
                cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
                cell.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(22, 163, 74));
                cell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            }

            int pr = 2;
            foreach (var p in report.ProvinceRoutes)
            {
                ws2.Cells[pr, 1].Value = p.Province;
                ws2.Cells[pr, 2].Value = p.OrderCount;
                ws2.Cells[pr, 3].Value = p.BestCompany;
                ws2.Cells[pr, 4].Value = p.BestTotalFee;
                ws2.Cells[pr, 5].Value = p.SecondBestCompany;
                ws2.Cells[pr, 6].Value = p.SecondBestTotalFee;
                ws2.Cells[pr, 7].Value = p.PotentialSaving;
                ws2.Cells[pr, 4].Style.Numberformat.Format = "#,##0.00";
                ws2.Cells[pr, 6, pr, 7].Style.Numberformat.Format = "#,##0.00";
                pr++;
            }
            ws2.View.FreezePanes(2, 1);
            ws2.Cells[1, 1, Math.Max(1, pr - 1), 7].AutoFitColumns(12, 30);

            pkg.SaveAs(new FileInfo(outputPath));
        }
    }
}
