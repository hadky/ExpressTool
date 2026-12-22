using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using ExpressTools.ExcelFeeChecker;
using OfficeOpenXml;
using Xunit;
using Xunit.Abstractions;

namespace ExpressTools.Tests
{
    [Collection("ExpressToolSequential")]
    public class RealDataVerificationTests
    {
        private readonly ITestOutputHelper _output;

        public RealDataVerificationTests(ITestOutputHelper output)
        {
            _output = output;
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
        }

        [Fact]
        public async Task VerifyRealLegacyDatabase_AndRealBills_EndToEnd()
        {
            var repoRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
            var oldDbSrc = Path.Combine(repoRoot, "Replace", "bin", "Debug", "data", "express.db");
            var releaseRatesPath = Path.Combine(repoRoot, "Replace", "bin", "Release", "运费设置.xlsx");
            var debugRatesPath = Path.Combine(repoRoot, "Replace", "bin", "Debug", "运费设置.xlsx");
            var bill1Src = @"E:\快递对账\6月\韵达\觅悦包装韵达6月账单.xlsx";
            var bill2Src = @"E:\快递对账\6月\觅悦包装5月账单明细申通+韵达.xlsx";

            if (!File.Exists(oldDbSrc) || !File.Exists(releaseRatesPath))
            {
                _output.WriteLine("跳过：未找到本地真实老库或资费表");
                return;
            }

            var sandbox = Path.Combine(Path.GetTempPath(), $"RealVerify_{Guid.NewGuid():N}");
            Directory.CreateDirectory(sandbox);

            try
            {
                // 1. 复制 55MB 老库到沙盒（绝不修改原文件）
                var dbCopyPath = Path.Combine(sandbox, "express.db");
                File.Copy(oldDbSrc, dbCopyPath, overwrite: true);

                var sw = Stopwatch.StartNew();
                using var db = new ExpressDatabase(dbCopyPath);
                sw.Stop();
                _output.WriteLine($"[老库] 打开并建立 WAL/索引耗时: {sw.ElapsedMilliseconds} ms");

                sw.Restart();
                var total = await db.GetTotalCountAsync();
                sw.Stop();
                _output.WriteLine($"[老库] 总记录数: {total:N0} 条, COUNT 耗时: {sw.ElapsedMilliseconds} ms");
                Assert.True(total > 0);

                sw.Restart();
                var page1 = await db.GetSortedPagedExpressInfosAsync(1, 50, "CreateTime", false, null);
                sw.Stop();
                _output.WriteLine($"[老库] 第1页(50条倒序) 耗时: {sw.ElapsedMilliseconds} ms, 首条 CreateTime={page1.FirstOrDefault()?.CreateTime:yyyy-MM-dd HH:mm}, 单号={page1.FirstOrDefault()?.ExpressNumId}, 产品={page1.FirstOrDefault()?.ProductInfo}, 网点={page1.FirstOrDefault()?.BranchName}");

                var sampleWithProduct = page1.FirstOrDefault(x => !string.IsNullOrEmpty(x.ProductInfo) && !x.ProductInfo.Contains("样品") && !string.IsNullOrEmpty(x.BranchName));
                if (sampleWithProduct != null)
                {
                    sw.Restart();
                    var lowWeight = db.GetLowDenseWeightZone(sampleWithProduct, out var detail);
                    sw.Stop();
                    _output.WriteLine($"[老库] 低密度分析 ({sampleWithProduct.BranchName} / {sampleWithProduct.ProductInfo}) 耗时: {sw.ElapsedMilliseconds} ms, 结果={lowWeight}kg");
                }

                // 月份筛选测试（2025-05）
                var mayFilter = new ExpressQueryFilter
                {
                    StartTime = new DateTime(2025, 5, 1),
                    EndTimeExclusive = new DateTime(2025, 6, 1)
                };
                sw.Restart();
                var mayCount = await db.GetCountAsync(mayFilter);
                sw.Stop();
                _output.WriteLine($"[老库] 2025年5月记录数: {mayCount:N0} 条, 耗时: {sw.ElapsedMilliseconds} ms");

                // 2. 加载两份真实资费表
                if (File.Exists(debugRatesPath))
                {
                    var logs = new List<string>();
                    ExpressRateLoader.InitializeHandlers(m => logs.Add(m), (_, _) => { });
                    sw.Restart();
                    var debugRules = ExpressRateLoader.LoadRatesFromExcel(debugRatesPath);
                    sw.Stop();
                    _output.WriteLine($"[资费表-Debug 58KB] 加载耗时: {sw.ElapsedMilliseconds} ms, 规则={debugRules.Count} 条, 公司={string.Join("/", ExpressTool.GetDistinctExpressCompanyNames())}, 告警数={logs.Count(l => l.Contains("跳过") || l.Contains("错误") || l.Contains("失败"))}");
                }

                var relLogs = new List<string>();
                ExpressRateLoader.InitializeHandlers(m => relLogs.Add(m), (_, _) => { });
                sw.Restart();
                var relRules = ExpressRateLoader.LoadRatesFromExcel(releaseRatesPath);
                sw.Stop();
                _output.WriteLine($"[资费表-Release 659KB] 加载耗时: {sw.ElapsedMilliseconds} ms, 规则={relRules.Count} 条, 公司={string.Join("/", ExpressTool.GetDistinctExpressCompanyNames())}, 告警数={relLogs.Count(l => l.Contains("跳过") || l.Contains("错误") || l.Contains("失败"))}");
                foreach (var warn in relLogs.Where(l => l.Contains("错误") || l.Contains("失败")).Take(5))
                    _output.WriteLine("  [规则告警] " + warn);

                // 3. 复制 E:\快递对账 真实账单到沙盒核对
                var billDir = Path.Combine(sandbox, "bills");
                Directory.CreateDirectory(billDir);
                var copiedBills = new List<string>();
                if (File.Exists(bill1Src))
                {
                    var dest = Path.Combine(billDir, Path.GetFileName(bill1Src));
                    File.Copy(bill1Src, dest, overwrite: true);
                    copiedBills.Add(dest);
                }
                if (File.Exists(bill2Src))
                {
                    var dest = Path.Combine(billDir, Path.GetFileName(bill2Src));
                    File.Copy(bill2Src, dest, overwrite: true);
                    copiedBills.Add(dest);
                }

                if (copiedBills.Count > 0)
                {
                    Config.ApplyDefaults();
                    Config.AutoBackupBeforeReconcile = true;
                    var procLogs = new List<string>();
                    var processor = new ExcelFeeProcessor(db, logMessage: m => procLogs.Add(m));

                    sw.Restart();
                    await processor.ProcessExcelFilesAsync(billDir, isBranch: false);
                    sw.Stop();
                    _output.WriteLine($"[账单核对] {copiedBills.Count} 份真实账单核对总耗时: {sw.ElapsedMilliseconds} ms");

                    foreach (var log in procLogs)
                    {
                        if (log.Contains("正在处理") || log.Contains("处理工作表:") || log.Contains("跳过") ||
                            log.Contains("表头不全") || log.Contains("错误") || log.Contains("失败") ||
                            log.Contains("已自动备份") || log.Contains("已保存"))
                        {
                            _output.WriteLine("  " + log);
                        }
                    }

                    // 统计输出表中的差价情况
                    foreach (var billFile in copiedBills)
                    {
                        using var pkg = new ExcelPackage(new FileInfo(billFile));
                        foreach (var ws in pkg.Workbook.Worksheets)
                        {
                            if (ws.Dimension == null) continue;
                            int rows = ws.Dimension.Rows;
                            int cols = ws.Dimension.Columns;
                            int diffCol = -1;
                            for (int c = 1; c <= cols; c++)
                            {
                                if (ws.Cells[1, c].Value?.ToString() == "差价")
                                {
                                    diffCol = c;
                                    break;
                                }
                            }
                            if (diffCol > 0)
                            {
                                int negCount = 0;
                                int unmatchedCount = 0;
                                int verifiedMatchCount = 0;
                                decimal totalOvercharge = 0m;
                                var samples = new List<string>();
                                int wtCol = diffCol - 2;
                                int feeCol = diffCol - 1;
                                int alertCol = diffCol + 1;
                                int descCol = diffCol + 2;

                                for (int r = 2; r <= rows; r++)
                                {
                                    var alertText = ws.Cells[r, alertCol].Value?.ToString() ?? string.Empty;
                                    if (alertText.Contains("未匹配到资费规则"))
                                        unmatchedCount++;

                                    if (decimal.TryParse(ws.Cells[r, diffCol].Value?.ToString(), out var d) && d < 0)
                                    {
                                        negCount++;
                                        totalOvercharge += -d;
                                        var calcFeeStr = ws.Cells[r, feeCol].Value?.ToString() ?? "";
                                        var calcWtStr = ws.Cells[r, wtCol].Value?.ToString() ?? "";
                                        var descText = ws.Cells[r, descCol].Value?.ToString() ?? "";
                                        if (samples.Count < 5)
                                        {
                                            samples.Add($"    [抽样行 {r}] 核算重={calcWtStr}kg, 核算价={calcFeeStr}元, 差价={d:0.00}元, 提示={alertText.Replace("\r", " ").Replace("\n", " ").Trim()}, 公式={descText.Replace("\r", " ").Replace("\n", " | ").Trim()}");
                                        }
                                    }
                                    else if (!alertText.Contains("未匹配到资费规则"))
                                    {
                                        verifiedMatchCount++;
                                    }
                                }
                                _output.WriteLine($"  [结果统计] {Path.GetFileName(billFile)} / {ws.Name}: 总行数={rows - 1}, 正常/未多收={verifiedMatchCount}, 发现多收/差价行={negCount}, 未匹配规则={unmatchedCount}, 差价总额={totalOvercharge:0.00}元");
                                foreach (var s in samples)
                                    _output.WriteLine(s);
                            }
                        }
                    }

                    var backups = Directory.GetDirectories(billDir, "_backup_*");
                    Assert.NotEmpty(backups);
                }
            }
            finally
            {
                try { if (Directory.Exists(sandbox)) Directory.Delete(sandbox, true); } catch { }
            }
        }
    }
}
