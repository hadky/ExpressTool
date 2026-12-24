using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using ExpressTools.ExcelFeeChecker;
using OfficeOpenXml;
using Xunit;

namespace ExpressTools.Tests
{
    [Collection("ExpressToolSequential")]
    public class AccuracyAuditTests
    {
        public AccuracyAuditTests()
        {
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            Config.ApplyDefaults();
        }

        [Fact]
        public void RateEngine_ZeroFirstWeight_And_FixedFeeWithSurcharge_ExactMath()
        {
            var rules = new List<Express>
            {
                // 广西：首重 0kg = 3.09元，续重按 1kg * 0.69元
                new()
                {
                    快递公司名称 = "湖大波",
                    省份 = "广西",
                    市 = "",
                    生效日期 = new DateTime(2025, 1, 1),
                    过期日期 = new DateTime(2030, 12, 31),
                    区间费用 = new List<区间费用>
                    {
                        new()
                        {
                            重量区间 = 30m,
                            首重重量 = 0m,
                            首重费用 = 3.09m,
                            续重重量 = 1m,
                            续重费用 = 0.69m
                        }
                    }
                },
                // 陕西：固定费用 1.9元（续重=0），0~5kg 每票加收 0.3元
                new()
                {
                    快递公司名称 = "胡波",
                    省份 = "陕西",
                    市 = "",
                    生效日期 = new DateTime(2025, 1, 1),
                    过期日期 = new DateTime(2030, 12, 31),
                    区间费用 = new List<区间费用>
                    {
                        new()
                        {
                            重量区间 = 5m,
                            首重重量 = 3m,
                            首重费用 = 1.9m,
                            续重重量 = 0m,
                            续重费用 = 0m,
                            加收规则列表 = new List<加收规则明细>
                            {
                                new() { 起始重量 = 0m, 结束重量 = 5m, 加收金额 = 0.3m, 按公斤加收 = false }
                            }
                        }
                    }
                }
            };

            ExpressTool.LoadRules(rules);

            var gxRule = ExpressTool.SelectRule("湖大波", "广西", "南宁市", new DateTime(2026, 12, 23));
            var gxRes = ExpressTool.CalculateDetailed(gxRule, 20m);
            Assert.True(gxRes.IsValid);
            Assert.Equal(20m, gxRes.RoundedWeight);
            Assert.Equal(3.09m, gxRes.FirstFee);
            Assert.Equal(13.80m, gxRes.ExtraFee);
            Assert.Equal(16.89m, gxRes.TotalFee);

            var sxRule = ExpressTool.SelectRule("胡波", "陕西", "西安市", new DateTime(2026, 12, 23));
            var sxRes = ExpressTool.CalculateDetailed(sxRule, 2m);
            Assert.True(sxRes.IsValid);
            Assert.Equal(1.9m, sxRes.FirstFee);
            Assert.Equal(0m, sxRes.ExtraFee);
            Assert.Equal(0.3m, sxRes.AdditionalFee);
            Assert.Equal(2.2m, sxRes.TotalFee);
        }

        [Theory]
        [InlineData(1.00, 1.0, 4.0)]  // 恰好首重 1kg
        [InlineData(1.01, 1.5, 5.5)]  // 0.5kg 步进 -> 1.5kg
        [InlineData(1.50, 1.5, 5.5)]  // 整半公斤不进位
        [InlineData(1.51, 2.0, 7.0)]  // 0.5kg 步进 -> 2.0kg
        public void RateEngine_HalfKgRounding_ExactMath(double weight, double expectedRounded, double expectedTotal)
        {
            var rule = new Express
            {
                快递公司名称 = "测试快递",
                省份 = "广东",
                市 = "广州",
                区间费用 = new List<区间费用>
                {
                    new()
                    {
                        重量区间 = 10m,
                        首重重量 = 1m,
                        首重费用 = 4m,
                        续重重量 = 0.5m,
                        续重费用 = 1.5m
                    }
                }
            };
            ExpressTool.LoadRules(new[] { rule });

            var res = ExpressTool.CalculateDetailed(rule, (decimal)weight);
            Assert.True(res.IsValid);
            Assert.Equal((decimal)expectedRounded, res.RoundedWeight);
            Assert.Equal((decimal)expectedTotal, res.TotalFee);
        }

        [Fact]
        public void RateEngine_OneKgRounding_PerKgAdditional_And_Boundary_ExactMath()
        {
            var rule = new Express
            {
                快递公司名称 = "加收测试",
                省份 = "新疆",
                市 = "",
                区间费用 = new List<区间费用>
                {
                    new()
                    {
                        重量区间 = 20m,
                        首重重量 = 1m,
                        首重费用 = 10m,
                        续重重量 = 1m,
                        续重费用 = 5m,
                        加收规则列表 = new List<加收规则明细>
                        {
                            // [2, 5) 每公斤加收 2元；[5, null) 固定加收 8元
                            new() { 起始重量 = 2m, 结束重量 = 5m, 加收金额 = 2m, 按公斤加收 = true },
                            new() { 起始重量 = 5m, 结束重量 = null, 加收金额 = 8m, 按公斤加收 = false }
                        }
                    }
                }
            };
            ExpressTool.LoadRules(new[] { rule });

            // 2.01kg -> 向上取整 3kg；首重10 + 续重2*5(10) + 加收3*2(6) = 26
            var r1 = ExpressTool.CalculateDetailed(rule, 2.01m);
            Assert.True(r1.IsValid);
            Assert.Equal(3m, r1.RoundedWeight);
            Assert.Equal(6m, r1.AdditionalFee);
            Assert.Equal(26m, r1.TotalFee);

            // 5.0kg -> 命中 [5, null) 固定加收 8元（不含 [2,5)）；首重10 + 续重4*5(20) + 加收8 = 38
            var r2 = ExpressTool.CalculateDetailed(rule, 5.0m);
            Assert.True(r2.IsValid);
            Assert.Equal(5m, r2.RoundedWeight);
            Assert.Equal(8m, r2.AdditionalFee);
            Assert.Equal(38m, r2.TotalFee);
        }

        [Fact]
        public void RateEngine_DateBoundary_And_CityProvinceSpecificity()
        {
            var wideProvinceRule = new Express
            {
                快递公司名称 = "优选快递",
                省份 = "浙江",
                市 = "",
                生效日期 = new DateTime(2025, 1, 1),
                过期日期 = new DateTime(2026, 12, 31),
                区间费用 = new List<区间费用> { new() { 重量区间 = 10m, 首重重量 = 1m, 首重费用 = 6m, 续重重量 = 1m, 续重费用 = 2m } }
            };
            var narrowProvinceRule = new Express
            {
                快递公司名称 = "优选快递",
                省份 = "浙江",
                市 = "",
                生效日期 = new DateTime(2025, 6, 1),
                过期日期 = new DateTime(2025, 6, 30),
                区间费用 = new List<区间费用> { new() { 重量区间 = 10m, 首重重量 = 1m, 首重费用 = 5m, 续重重量 = 1m, 续重费用 = 1.5m } }
            };
            var cityRule = new Express
            {
                快递公司名称 = "优选快递",
                省份 = "浙江",
                市 = "杭州",
                生效日期 = new DateTime(2025, 1, 1),
                过期日期 = new DateTime(2026, 12, 31),
                区间费用 = new List<区间费用> { new() { 重量区间 = 10m, 首重重量 = 1m, 首重费用 = 4m, 续重重量 = 1m, 续重费用 = 1m } }
            };

            ExpressTool.LoadRules(new[] { wideProvinceRule, narrowProvinceRule, cityRule });

            // 杭州同城优先（即使有效期更宽）
            Assert.Same(cityRule, ExpressTool.SelectRule("优选快递", "浙江", "杭州市", new DateTime(2025, 6, 15)));
            // 宁波无同城规则，命中窄有效期省内规则
            Assert.Same(narrowProvinceRule, ExpressTool.SelectRule("优选快递", "浙江", "宁波市", new DateTime(2025, 6, 15)));
            // 窄规则过期后命中宽规则
            Assert.Same(wideProvinceRule, ExpressTool.SelectRule("优选快递", "浙江", "宁波市", new DateTime(2025, 7, 1)));
            // 所有规则过期后返回 null
            Assert.Null(ExpressTool.SelectRule("优选快递", "浙江", "宁波市", new DateTime(2027, 1, 1)));
        }

        [Fact]
        public void LowDenseWeightZone_HandlesMixedGramsAndKg_And_VolumetricNormalization()
        {
            var tempDir = Path.Combine(Path.GetTempPath(), $"LowDenseAudit_{Guid.NewGuid():N}");
            Directory.CreateDirectory(tempDir);
            var dbPath = Path.Combine(tempDir, "test.db");

            try
            {
                using var db = new ExpressDatabase(dbPath);

                // 直接用 BulkUpsert 验证 VolumetricWeight > 100 归一化（插入 + 更新）
                db.BulkUpsertExpressInfos(new[]
                {
                    new ExpressInfo
                    {
                        ExpressNumId = "NORM001",
                        BranchName = "测试网点",
                        ProductInfo = "礼盒A",
                        Weight = 1500m,
                        VolumetricWeight = 2500m,
                        ChargeableWeight = 2000m,
                        CenterWeight = 1800m,
                        CreateTime = new DateTime(2025, 5, 10)
                    }
                });
                var inserted = db.GetExpressInfo("NORM001");
                Assert.Equal(1.5m, inserted.Weight);
                Assert.Equal(2.5m, inserted.VolumetricWeight);
                Assert.Equal(2.0m, inserted.ChargeableWeight);
                Assert.Equal(1.8m, inserted.CenterWeight);

                db.BulkUpsertExpressInfos(new[]
                {
                    new ExpressInfo { ExpressNumId = "NORM001", VolumetricWeight = 3200m }
                }, updateExisting: true);
                Assert.Equal(3.2m, db.GetExpressInfo("NORM001").VolumetricWeight);

                // 模拟老数据库未清理的克单位记录（直接用 SQLite 写入 Weight=1500, CenterWeight=1500, ChargeableWeight=2.0/2.2）
                using (var conn = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={dbPath}"))
                {
                    conn.Open();
                    for (int i = 1; i <= 5; i++)
                    {
                        using var cmd = conn.CreateCommand();
                        cmd.CommandText = @"
                            INSERT INTO express_info (ExpressNumId, BranchName, ProductInfo, Weight, CenterWeight, ChargeableWeight, CreateTime, UpdateTime)
                            VALUES (@id, '老库网点', '保鲜袋5号', 1500, 1500, @cw, @ct, @ct)";
                        cmd.Parameters.AddWithValue("@id", $"LEGACY00{i}");
                        cmd.Parameters.AddWithValue("@cw", i == 1 ? 2.2 : 2.0);
                        cmd.Parameters.AddWithValue("@ct", new DateTime(2025, 5, i + 1).Ticks);
                        cmd.ExecuteNonQuery();
                    }
                }

                var query = new ExpressInfo
                {
                    ExpressNumId = "LEGACY999",
                    BranchName = "老库网点",
                    ProductInfo = "保鲜袋5号",
                    ToProvince = "广东",
                    ToCity = "广州"
                };

                var result = db.GetLowDenseWeightZone(query, out var detail);
                // 混合克(1500)与千克(2.0/2.2)时必须能正常命中历史记录（而非返回 0），且按规则优先取区间内最小小数重 2.2kg
                Assert.Equal(2.2m, result);
                Assert.Contains("LEGACY00", detail);
            }
            finally
            {
                try { if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true); } catch { }
            }
        }

        [Fact]
        public async Task FeeProcessor_UnmatchedRule_DoesNotSilentlyHideOrWrite999999()
        {
            var tempDir = Path.Combine(Path.GetTempPath(), $"UnmatchedAudit_{Guid.NewGuid():N}");
            Directory.CreateDirectory(tempDir);
            var dbPath = Path.Combine(tempDir, "test.db");

            try
            {
                using var db = new ExpressDatabase(dbPath);
                db.AddExpressInfo(new ExpressInfo { ExpressNumId = "T001", BranchName = "有规则网点", ToProvince = "广东", ToCity = "广州", CalculatedFee = 0m });
                db.AddExpressInfo(new ExpressInfo { ExpressNumId = "T002", BranchName = "有规则网点", ToProvince = "广东", ToCity = "广州", CalculatedFee = 0m });
                db.AddExpressInfo(new ExpressInfo { ExpressNumId = "T003", BranchName = "未知网点X", ToProvince = "广东", ToCity = "广州", CalculatedFee = 0m });

                ExpressTool.LoadRules(new[]
                {
                    new Express
                    {
                        快递公司名称 = "有规则网点",
                        省份 = "广东",
                        市 = "",
                        区间费用 = new List<区间费用> { new() { 重量区间 = 10m, 首重重量 = 1m, 首重费用 = 3m, 续重重量 = 1m, 续重费用 = 1m } }
                    }
                });

                // 测试 1：客户核对模式
                var customerDir = Path.Combine(tempDir, "customer");
                Directory.CreateDirectory(customerDir);
                var customerFile = Path.Combine(customerDir, "bill.xlsx");
                CreateSampleBill(customerFile);

                Config.ApplyDefaults();
                Config.AutoBackupBeforeReconcile = false;
                var proc = new ExcelFeeProcessor(db);
                await proc.ProcessExcelFilesAsync(customerDir, isBranch: false);

                using (var pkg = new ExcelPackage(new FileInfo(customerFile)))
                {
                    var ws = pkg.Workbook.Worksheets["明细"];
                    // Row 2 (T001): 2kg 应为 4元，账单收 7元 -> 差价 -3元
                    Assert.Equal(4m, Convert.ToDecimal(ws.Cells[2, 8].Value));
                    Assert.Equal(-3m, Convert.ToDecimal(ws.Cells[2, 9].Value));
                    // Row 3 (T002): 2kg 应为 4元，账单收 4元 -> 正常，差价 0，提示空
                    Assert.Equal(4m, Convert.ToDecimal(ws.Cells[3, 8].Value));
                    Assert.Equal(0m, Convert.ToDecimal(ws.Cells[3, 9].Value));
                    Assert.True(string.IsNullOrEmpty(ws.Cells[3, 10].Value?.ToString()));
                    // Row 4 (T003): 无规则 -> 不掩盖！提示包含“未匹配到资费规则”，差价 0，账单价保留 6元
                    Assert.Equal(6m, Convert.ToDecimal(ws.Cells[4, 8].Value));
                    Assert.Equal(0m, Convert.ToDecimal(ws.Cells[4, 9].Value));
                    Assert.Contains("未匹配到资费规则", ws.Cells[4, 10].Value?.ToString());
                }
                Assert.NotEqual(999999m, db.GetExpressInfo("T003").CalculatedFee);
                Assert.Equal(0m, db.GetExpressInfo("T003").CalculatedFee);

                // 测试 2：网点结算模式（需使用“订单客户”列作为结算对象）
                var branchDir = Path.Combine(tempDir, "branch");
                Directory.CreateDirectory(branchDir);
                var branchFile = Path.Combine(branchDir, "branch_bill.xlsx");
                CreateSampleBill(branchFile, forBranchMode: true);

                await proc.ProcessExcelFilesAsync(branchDir, isBranch: true);

                using (var pkg = new ExcelPackage(new FileInfo(branchFile)))
                {
                    var ws = pkg.Workbook.Worksheets["明细"];
                    // Row 2 (T001): 2kg -> 4元
                    Assert.Equal(4m, Convert.ToDecimal(ws.Cells[2, 8].Value));
                    // Row 4 (T003): 无规则 -> 输出 0 元（而非 999999）
                    Assert.Equal(0m, Convert.ToDecimal(ws.Cells[4, 8].Value));
                    Assert.Contains("未配置", ws.Cells[4, 9].Value?.ToString());
                }
            }
            finally
            {
                try { if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true); } catch { }
            }
        }

        [Fact]
        public async Task EndToEnd_ImportAllThreeSheetTypes_And_Reconcile_ZeroError()
        {
            var tempDir = Path.Combine(Path.GetTempPath(), $"E2EAudit_{Guid.NewGuid():N}");
            Directory.CreateDirectory(tempDir);
            var dbPath = Path.Combine(tempDir, "e2e.db");
            var importFile = Path.Combine(tempDir, "import.xlsx");
            var billDir = Path.Combine(tempDir, "bills");
            Directory.CreateDirectory(billDir);
            var billFile = Path.Combine(billDir, "reconcile.xlsx");

            try
            {
                // 构造包含 Outbound + Bill + Query 三类工作表的导入文件
                using (var pkg = new ExcelPackage())
                {
                    var wsOut = pkg.Workbook.Worksheets.Add("出库单");
                    wsOut.Cells[1, 1].Value = "运单号";
                    wsOut.Cells[1, 2].Value = "出库日期";
                    wsOut.Cells[1, 3].Value = "商品信息";
                    wsOut.Cells[1, 4].Value = "快递公司";
                    wsOut.Cells[1, 5].Value = "收件省";
                    wsOut.Cells[1, 6].Value = "收件市";
                    wsOut.Cells[1, 7].Value = "重量(g)"; // 验证带单位后缀的二阶段包含匹配
                    wsOut.Cells[2, 1].Value = "E2E001";
                    wsOut.Cells[2, 2].Value = new DateTime(2025, 5, 12);
                    wsOut.Cells[2, 3].Value = "测试商品X";
                    wsOut.Cells[2, 4].Value = "顺风测试";
                    wsOut.Cells[2, 5].Value = "广东";
                    wsOut.Cells[2, 6].Value = "深圳";
                    wsOut.Cells[2, 7].Value = 1800; // 1.8kg

                    var wsBill = pkg.Workbook.Worksheets.Add("账单");
                    wsBill.Cells[1, 1].Value = "电子面单号";
                    wsBill.Cells[1, 2].Value = "结算重量(kg)";
                    wsBill.Cells[1, 3].Value = "运费结算";
                    wsBill.Cells[1, 4].Value = "所属网点";
                    wsBill.Cells[2, 1].Value = "E2E001";
                    wsBill.Cells[2, 2].Value = 2.5m;
                    wsBill.Cells[2, 3].Value = 12.0m;
                    wsBill.Cells[2, 4].Value = "顺风测试";

                    var wsQuery = pkg.Workbook.Worksheets.Add("物流查询");
                    wsQuery.Cells[1, 1].Value = "物流单号";
                    wsQuery.Cells[1, 2].Value = "物流状态";
                    wsQuery.Cells[1, 3].Value = "最新时间";
                    wsQuery.Cells[2, 1].Value = "E2E001";
                    wsQuery.Cells[2, 2].Value = "已签收";
                    wsQuery.Cells[2, 3].Value = new DateTime(2025, 5, 14);

                    pkg.SaveAs(new FileInfo(importFile));
                }

                Config.ApplyDefaults();
                Config.AutoBackupBeforeReconcile = false;
                using var db = new ExpressDatabase(dbPath);
                var importer = new ExcelImportService(db);
                var importResult = importer.ImportFromExcel(importFile, updateExisting: true);

                Assert.True(importResult.Success);
                Assert.Equal(1, importResult.Added);
                Assert.Equal(2, importResult.Updated);

                var rec = db.GetExpressInfo("E2E001");
                Assert.NotNull(rec);
                Assert.Equal("顺风测试", rec.BranchName);
                Assert.Equal("广东", rec.ToProvince);
                Assert.Equal("深圳", rec.ToCity);
                Assert.Equal("测试商品X", rec.ProductInfo);
                Assert.Equal(1.8m, rec.Weight);
                Assert.Equal(2.5m, rec.ChargeableWeight);
                Assert.Equal(12.0m, rec.ChargeableAmount);
                Assert.Equal("已签收", rec.Status);

                // 配置规则：首重 1kg = 5元，续重 1kg = 2元
                // 2.5kg -> 向上取整 3kg -> 5 + 2*2 = 9元；账单 12元 -> 差价 -3元
                ExpressTool.LoadRules(new[]
                {
                    new Express
                    {
                        快递公司名称 = "顺风测试",
                        省份 = "广东",
                        市 = "深圳",
                        区间费用 = new List<区间费用>
                        {
                            new() { 重量区间 = 10m, 首重重量 = 1m, 首重费用 = 5m, 续重重量 = 1m, 续重费用 = 2m }
                        }
                    }
                });

                using (var pkg = new ExcelPackage())
                {
                    var ws = pkg.Workbook.Worksheets.Add("对账单");
                    ws.Cells[1, 1].Value = "运单号";
                    ws.Cells[1, 2].Value = "所属网点";
                    ws.Cells[1, 3].Value = "目的省";
                    ws.Cells[1, 4].Value = "目的市";
                    ws.Cells[1, 5].Value = "结算重量";
                    ws.Cells[1, 6].Value = "运费结算";
                    ws.Cells[2, 1].Value = "E2E001";
                    ws.Cells[2, 2].Value = "顺风测试";
                    ws.Cells[2, 3].Value = "广东";
                    ws.Cells[2, 4].Value = "深圳";
                    ws.Cells[2, 5].Value = 2.5m;
                    ws.Cells[2, 6].Value = 12.0m;
                    pkg.SaveAs(new FileInfo(billFile));
                }

                var processor = new ExcelFeeProcessor(db);
                await processor.ProcessExcelFilesAsync(billDir, isBranch: false);

                using (var pkg = new ExcelPackage(new FileInfo(billFile)))
                {
                    var ws = pkg.Workbook.Worksheets["对账单"];
                    // 原 6 列，新增第 7~11 列：重量、实际价格、差价、提示、运算方法
                    Assert.Equal(2.5m, Convert.ToDecimal(ws.Cells[2, 7].Value));
                    Assert.Equal(9m, Convert.ToDecimal(ws.Cells[2, 8].Value));
                    Assert.Equal(-3m, Convert.ToDecimal(ws.Cells[2, 9].Value));
                }
                Assert.Equal(9m, db.GetExpressInfo("E2E001").CalculatedFee);
            }
            finally
            {
                try { if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true); } catch { }
            }
        }

        private static void CreateSampleBill(string path, bool forBranchMode = false)
        {
            using var pkg = new ExcelPackage();
            var ws = pkg.Workbook.Worksheets.Add("明细");
            ws.Cells[1, 1].Value = "运单号";
            ws.Cells[1, 2].Value = forBranchMode ? "订单客户" : "所属网点";
            ws.Cells[1, 3].Value = "目的省";
            ws.Cells[1, 4].Value = "目的市";
            ws.Cells[1, 5].Value = "结算重量";
            ws.Cells[1, 6].Value = "运费结算";

            ws.Cells[2, 1].Value = "T001";
            ws.Cells[2, 2].Value = "有规则网点";
            ws.Cells[2, 3].Value = "广东";
            ws.Cells[2, 4].Value = "广州";
            ws.Cells[2, 5].Value = 2m;
            ws.Cells[2, 6].Value = 7m;

            ws.Cells[3, 1].Value = "T002";
            ws.Cells[3, 2].Value = "有规则网点";
            ws.Cells[3, 3].Value = "广东";
            ws.Cells[3, 4].Value = "广州";
            ws.Cells[3, 5].Value = 2m;
            ws.Cells[3, 6].Value = 4m;

            ws.Cells[4, 1].Value = "T003";
            ws.Cells[4, 2].Value = "未知网点X";
            ws.Cells[4, 3].Value = "广东";
            ws.Cells[4, 4].Value = "广州";
            ws.Cells[4, 5].Value = 2m;
            ws.Cells[4, 6].Value = 6m;

            pkg.SaveAs(new FileInfo(path));
        }

        [Fact]
        public async Task ReconcileBatchReport_SummarySheet_And_IdempotentReconcile_NoDuplicateColumns()
        {
            var tempDir = Path.Combine(Path.GetTempPath(), $"ReportAudit_{Guid.NewGuid():N}");
            Directory.CreateDirectory(tempDir);
            var dbPath = Path.Combine(tempDir, "r.db");
            var billDir = Path.Combine(tempDir, "bills");
            Directory.CreateDirectory(billDir);
            var billFile = Path.Combine(billDir, "idempotent.xlsx");

            try
            {
                using var db = new ExpressDatabase(dbPath);
                ExpressTool.LoadRules(new[]
                {
                    new Express
                    {
                        快递公司名称 = "有规则网点",
                        省份 = "广东",
                        市 = "",
                        区间费用 = new List<区间费用> { new() { 重量区间 = 10m, 首重重量 = 1m, 首重费用 = 3m, 续重重量 = 1m, 续重费用 = 1m } }
                    }
                });
                CreateSampleBill(billFile);
                Config.ApplyDefaults();
                Config.AutoBackupBeforeReconcile = false;

                var proc = new ExcelFeeProcessor(db);
                // 第 1 次核对
                var r1 = await proc.ProcessExcelFilesAsync(billDir, isBranch: false);
                Assert.Equal(3, r1.TotalRows);
                Assert.Equal(1, r1.OverchargeRows);
                Assert.Equal(1, r1.UnmatchedRows);
                Assert.Equal(3m, r1.TotalOverchargeAmount);
                var insights = r1.GenerateInsights(isBranch: false);
                Assert.True(insights.Count >= 2);
                Assert.Contains(insights, s => s.Contains("3.00"));

                // 第 2 次对同一文件重复核对，绝不能把 11 列变成 16 列！
                var r2 = await proc.ProcessExcelFilesAsync(billDir, isBranch: false);
                Assert.Equal(3, r2.TotalRows);
                Assert.Equal(3m, r2.TotalOverchargeAmount);

                using var pkg = new ExcelPackage(new FileInfo(billFile));
                Assert.Equal("核对分析报表", pkg.Workbook.Worksheets[0].Name);
                var detailWs = pkg.Workbook.Worksheets["明细"];
                Assert.Equal(11, detailWs.Dimension.Columns); // 原 6 列 + 结果 5 列，绝无重复叠加
                Assert.Equal("核对重量", detailWs.Cells[1, 7].Value?.ToString());
                Assert.Equal("运算方法", detailWs.Cells[1, 11].Value?.ToString());
                // 核对分析报表存在跳转超链接
                var summaryWs = pkg.Workbook.Worksheets["核对分析报表"];
                bool hasHyperlink = false;
                for (int r = 1; r <= summaryWs.Dimension.Rows; r++)
                {
                    if (summaryWs.Cells[r, 1].Hyperlink != null)
                    {
                        hasHyperlink = true;
                        break;
                    }
                }
                Assert.True(hasHyperlink);
            }
            finally
            {
                try { if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true); } catch { }
            }
        }

        [Fact]
        public void AppUpdateChecker_ParseGitHubReleaseJson_DetectsUpdateAndLatest()
        {
            const string json = @"{
                ""tag_name"": ""v1.3.0"",
                ""name"": ""ExpressTools v1.3.0"",
                ""body"": ""优化报表与交互体验"",
                ""html_url"": ""https://github.com/hadky/ExpressTool/releases/tag/v1.3.0"",
                ""assets"": [
                    { ""name"": ""ExpressTools-win-x64.zip"", ""browser_download_url"": ""https://github.com/hadky/ExpressTool/releases/download/v1.3.0/ExpressTools-win-x64.zip"" }
                ]
            }";

            var hasUp = ExpressTools.helper.AppUpdateChecker.ParseGitHubReleaseJson(json, new Version(1, 2, 0, 0));
            Assert.True(hasUp.Success);
            Assert.True(hasUp.HasUpdate);
            Assert.Equal("https://github.com/hadky/ExpressTool/releases/tag/v1.3.0", hasUp.ReleaseUrl);
            Assert.Equal("https://github.com/hadky/ExpressTool/releases/download/v1.3.0/ExpressTools-win-x64.zip", hasUp.DownloadUrl);
            Assert.Contains("优化报表", hasUp.ReleaseNotes);

            var upToDate = ExpressTools.helper.AppUpdateChecker.ParseGitHubReleaseJson(json, new Version(1, 3, 0, 0));
            Assert.True(upToDate.Success);
            Assert.False(upToDate.HasUpdate);
        }

        [Fact]
        public async Task ExpressDatabase_GetFilterStatsAsync_ReturnsAccurateAggregates()
        {
            var tempDir = Path.Combine(Path.GetTempPath(), $"StatsAudit_{Guid.NewGuid():N}");
            Directory.CreateDirectory(tempDir);
            var dbPath = Path.Combine(tempDir, "s.db");

            try
            {
                using var db = new ExpressDatabase(dbPath);
                db.BulkUpsertExpressInfos(new[]
                {
                    new ExpressInfo { ExpressNumId = "S1", ChargeableWeight = 2m, ChargeableAmount = 10m, CalculatedFee = 8m },
                    new ExpressInfo { ExpressNumId = "S2", ChargeableWeight = 4m, ChargeableAmount = 20m, CalculatedFee = 16m },
                    new ExpressInfo { ExpressNumId = "S3", ChargeableWeight = 0m, ChargeableAmount = 5m, CalculatedFee = 999999m } // 哨兵值不计入
                });

                var stats = await db.GetFilterStatsAsync();
                Assert.Equal(3, stats.TotalCount);
                Assert.Equal(35m, stats.TotalBillAmount);
                Assert.Equal(24m, stats.TotalCalculatedFee);
                Assert.Equal(3m, stats.AvgChargeableWeight);
                Assert.Equal(11m, stats.PotentialDiff);
            }
            finally
            {
                try { if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true); } catch { }
            }
        }

        [Fact]
        public async Task Config_ReconcileParams_PersistAndAffectFeeProcessorAndDatabase()
        {
            var tempDir = Path.Combine(Path.GetTempPath(), $"ParamsAudit_{Guid.NewGuid():N}");
            Directory.CreateDirectory(tempDir);
            var iniPath = Path.Combine(tempDir, "config.ini");
            var dbPath = Path.Combine(tempDir, "p.db");
            var billDir = Path.Combine(tempDir, "bills");
            Directory.CreateDirectory(billDir);
            var billFile = Path.Combine(billDir, "undercharge.xlsx");

            try
            {
                Config.LoadOrCreateDefault(iniPath);
                Config.EnableLowDenseWeightCheck = false;
                Config.OnlyFlagOvercharge = false;
                Config.GenerateExcelSummarySheet = false;
                Config.WeightDiffThresholdKg = 0.25m;
                Config.LowDenseMinRatio = 0.20m;
                Config.LowDenseMinSampleCount = 5;
                Config.LowDenseExcludeMonthEndDays = 0;
                Config.GramToKgThreshold = 0m; // 关闭克自动转千克（适合重货 >100kg）
                Config.Save();

                Config.ResetToDefaults(saveImmediately: false);
                Config.LoadFromIni(iniPath);
                Assert.False(Config.EnableLowDenseWeightCheck);
                Assert.False(Config.OnlyFlagOvercharge);
                Assert.False(Config.GenerateExcelSummarySheet);
                Assert.Equal(0.25m, Config.WeightDiffThresholdKg);
                Assert.Equal(0.20m, Config.LowDenseMinRatio);
                Assert.Equal(5, Config.LowDenseMinSampleCount);
                Assert.Equal(0, Config.LowDenseExcludeMonthEndDays);
                Assert.Equal(0m, Config.GramToKgThreshold);

                // 验证 GramToKgThreshold = 0 时 150kg 不会被误除以 1000
                using var db = new ExpressDatabase(dbPath);
                db.BulkUpsertExpressInfos(new[] { new ExpressInfo { ExpressNumId = "HEAVY1", Weight = 150m, ChargeableWeight = 150m } });
                Assert.Equal(150m, db.GetExpressInfo("HEAVY1").Weight);

                // 验证 OnlyFlagOvercharge = false + GenerateExcelSummarySheet = false 生效
                ExpressTool.LoadRules(new[]
                {
                    new Express
                    {
                        快递公司名称 = "测试网点",
                        省份 = "广东",
                        市 = "",
                        区间费用 = new List<区间费用> { new() { 重量区间 = 10m, 首重重量 = 1m, 首重费用 = 5m, 续重重量 = 1m, 续重费用 = 2m } }
                    }
                });
                using (var pkg = new ExcelPackage())
                {
                    var ws = pkg.Workbook.Worksheets.Add("明细");
                    ws.Cells[1, 1].Value = "运单号";
                    ws.Cells[1, 2].Value = "所属网点";
                    ws.Cells[1, 3].Value = "目的省";
                    ws.Cells[1, 4].Value = "目的市";
                    ws.Cells[1, 5].Value = "结算重量";
                    ws.Cells[1, 6].Value = "运费结算";
                    ws.Cells[2, 1].Value = "U001";
                    ws.Cells[2, 2].Value = "测试网点";
                    ws.Cells[2, 3].Value = "广东";
                    ws.Cells[2, 4].Value = "广州";
                    ws.Cells[2, 5].Value = 2m; // 核对价 = 7元
                    ws.Cells[2, 6].Value = 4m; // 账单价 = 4元（少收，差价 = +3元）
                    pkg.SaveAs(new FileInfo(billFile));
                }

                var proc = new ExcelFeeProcessor(db);
                await proc.ProcessExcelFilesAsync(billDir, isBranch: false);

                using (var pkg = new ExcelPackage(new FileInfo(billFile)))
                {
                    Assert.Null(pkg.Workbook.Worksheets["核对分析报表"]); // 已关闭生成报表首页
                    var ws = pkg.Workbook.Worksheets["明细"];
                    Assert.Equal(7m, Convert.ToDecimal(ws.Cells[2, 8].Value));
                    Assert.Equal(3m, Convert.ToDecimal(ws.Cells[2, 9].Value)); // 少收也完整显示 +3元
                }
            }
            finally
            {
                Config.ApplyDefaults();
                try { if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true); } catch { }
            }
        }

        [Fact]
        public void RateRuleEditorForm_Presets_ProduceValidRules()
        {
            Exception caught = null;
            var t = new System.Threading.Thread(() =>
            {
                try
                {
                    foreach (var preset in ExpressTools.UI.Dialogs.RateRuleEditorForm.AllPresets)
                    {
                        using var dlg = new ExpressTools.UI.Dialogs.RateRuleEditorForm(null, new[] { "测试快递" }, new[] { "测试表" });
                        dlg.ApplyPreset(preset.Key);
                    }
                }
                catch (Exception ex)
                {
                    caught = ex;
                }
            });
            t.SetApartmentState(System.Threading.ApartmentState.STA);
            t.Start();
            t.Join();
            Assert.Null(caught);
        }

        [Fact]
        public void PaginationControl_ResetsToFirstPage_WhenKeepCurrentPageIsFalse()
        {
            Exception caught = null;
            var t = new System.Threading.Thread(() =>
            {
                try
                {
                    using var pager = new PaginationControl { PageSize = 10 };
                    pager.SetPagingInfo(100, keepCurrentPage: false);
                    Assert.Equal(1, pager.CurrentPage);
                    pager.GoToPage(5);
                    Assert.Equal(5, pager.CurrentPage);

                    // 新筛选返回 50 条（仍 >= 5 页），keepCurrentPage=false 必须回到第 1 页！
                    pager.SetPagingInfo(50, keepCurrentPage: false);
                    Assert.Equal(1, pager.CurrentPage);
                }
                catch (Exception ex)
                {
                    caught = ex;
                }
            });
            t.SetApartmentState(System.Threading.ApartmentState.STA);
            t.Start();
            t.Join();
            Assert.Null(caught);
        }

        [Fact]
        public void ExpressRateLoader_AllowsOverlappingPromoRule_And_FullWidthPunctuation()
        {
            // 中文全角标点容错
            var intervals = ExpressRateLoader.ParseSimpleRate("【3，1，4.5，1，1.5；0，1，5.5，1，2】");
            Assert.Equal(2, intervals.Count);
            Assert.Equal(3m, intervals[0].重量区间);
            Assert.Equal(4.5m, intervals[0].首重费用);

            var adds = ExpressRateLoader.ParseSimpleAdditionalRules("【0，5，2，F；5，，1.5，T】");
            Assert.Equal(2, adds.Count);
            Assert.Equal(2m, adds[0].加收金额);
            Assert.True(adds[1].按公斤加收);

            // 长期基础价 + 短期特价叠加加载（两者起止日期不同，不能误判重复）
            var tempDir = Path.Combine(Path.GetTempPath(), $"PromoAudit_{Guid.NewGuid():N}");
            Directory.CreateDirectory(tempDir);
            var filePath = Path.Combine(tempDir, "promo.xlsx");
            try
            {
                using (var pkg = new ExcelPackage())
                {
                    var ws = pkg.Workbook.Worksheets.Add("报价");
                    ws.Cells[1, 1].Value = "快递公司";
                    ws.Cells[1, 7].Value = "资费区间";

                    // 长期基础价（5元）
                    ws.Cells[2, 1].Value = "申通";
                    ws.Cells[2, 3].Value = "广东";
                    ws.Cells[2, 5].Value = "2025-01-01";
                    ws.Cells[2, 6].Value = "2025-12-31";
                    ws.Cells[2, 7].Value = "[0,1,5,1,2]";

                    // 双11短期活动价（3.5元）
                    ws.Cells[3, 1].Value = "申通";
                    ws.Cells[3, 3].Value = "广东";
                    ws.Cells[3, 5].Value = "2025-11-01";
                    ws.Cells[3, 6].Value = "2025-11-15";
                    ws.Cells[3, 7].Value = "[0,1,3.5,1,1.5]";

                    // 与长期基础价起止日期完全相同 -> 必须去重
                    ws.Cells[4, 1].Value = "申通";
                    ws.Cells[4, 3].Value = "广东";
                    ws.Cells[4, 5].Value = "2025-01-01";
                    ws.Cells[4, 6].Value = "2025-12-31";
                    ws.Cells[4, 7].Value = "[0,1,9,1,9]";

                    pkg.SaveAs(new FileInfo(filePath));
                }

                var loaded = ExpressRateLoader.LoadRatesFromExcel(filePath);
                Assert.Equal(2, loaded.Count);
                Assert.Equal(3.5m, ExpressTool.CalculateDetailed("申通", "广东", "", 1m, new DateTime(2025, 11, 11)).TotalFee);
                Assert.Equal(5m, ExpressTool.CalculateDetailed("申通", "广东", "", 1m, new DateTime(2025, 5, 10)).TotalFee);
            }
            finally
            {
                try { if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true); } catch { }
            }
        }

        [Fact]
        public void AppHelpers_ToDecimalSafe_ParsesCurrencyAndUnitStrings()
        {
            Assert.Equal(12.50m, ExpressTools.helper.AppHelpers.ToDecimalSafe("¥12.50"));
            Assert.Equal(3.8m, ExpressTools.helper.AppHelpers.ToDecimalSafe("￥3.8元"));
            Assert.Equal(2.5m, ExpressTools.helper.AppHelpers.ToDecimalSafe("2.5kg"));
            Assert.Equal(1234.56m, ExpressTools.helper.AppHelpers.ToDecimalSafe("1,234.56元"));
            Assert.Equal(0m, ExpressTools.helper.AppHelpers.ToDecimalSafe("无效文本"));
        }

        [Fact]
        public void ExpressTool_ExplainRulePlainChinese_And_Summary_DescribeAllModes()
        {
            var rule = new Express
            {
                快递公司名称 = "测试快递",
                省份 = "广东",
                区间费用 = new List<区间费用>
                {
                    new() { 重量区间 = 1m, 首重重量 = 1m, 首重费用 = 1.8m, 续重重量 = 0m, 续重费用 = 0m },
                    new() { 重量区间 = 3m, 首重重量 = 1m, 首重费用 = 2.0m, 续重重量 = 1m, 续重费用 = 1.0m },
                    new()
                    {
                        重量区间 = 9999m,
                        首重重量 = 0m,
                        首重费用 = 3.09m,
                        续重重量 = 1m,
                        续重费用 = 0.69m,
                        加收规则列表 = new List<加收规则明细>
                        {
                            new() { 起始重量 = 0m, 结束重量 = 5m, 加收金额 = 0.3m, 按公斤加收 = false },
                            new() { 起始重量 = 10m, 结束重量 = null, 加收金额 = 2m, 按公斤加收 = true }
                        }
                    }
                }
            };

            var summary = ExpressTool.ExplainRuleSummary(rule);
            Assert.Contains("一口价1.8元", summary);
            Assert.Contains("起步3.09元+全重每1kg 0.69元", summary);
            Assert.Contains("含加收", summary);

            var plain = ExpressTool.ExplainRulePlainChinese(rule, includeSamplePrices: true);
            Assert.Contains("一口价 1.8 元", plain);
            Assert.Contains("首重 1kg=2 元", plain);
            Assert.Contains("起步费 3.09 元", plain);
            Assert.Contains("每票固定多收 0.3 元", plain);
            Assert.Contains("每整kg多收 2 元", plain);
            Assert.Contains("常用重量速览：", plain);
        }

        [Fact]
        public void AppUpdateChecker_SelectsMatchingSingleExeAsset_And_ValidatesPeHeader()
        {
            const string json = @"{
                ""tag_name"": ""v1.3.0"",
                ""name"": ""v1.3.0"",
                ""html_url"": ""https://github.com/hadky/ExpressTool/releases/tag/v1.3.0"",
                ""assets"": [
                    { ""name"": ""ExpressTools-win-x64-lite-single.exe"", ""browser_download_url"": ""https://example.com/lite.exe"" },
                    { ""name"": ""ExpressTools-win-x64-single.exe"", ""browser_download_url"": ""https://example.com/portable.exe"" },
                    { ""name"": ""ExpressTools-win-x64-portable.zip"", ""browser_download_url"": ""https://example.com/portable.zip"" }
                ]
            }";

            var portable = ExpressTools.helper.AppUpdateChecker.ParseGitHubReleaseJson(json, new Version(1, 2, 5, 0), preferLite: false);
            Assert.Equal("ExpressTools-win-x64-single.exe", portable.AssetName);
            Assert.Equal("https://example.com/portable.exe", portable.DownloadUrl);

            var lite = ExpressTools.helper.AppUpdateChecker.ParseGitHubReleaseJson(json, new Version(1, 2, 5, 0), preferLite: true);
            Assert.Equal("ExpressTools-win-x64-lite-single.exe", lite.AssetName);
            Assert.Equal("https://example.com/lite.exe", lite.DownloadUrl);

            var tempDir = Path.Combine(Path.GetTempPath(), $"UpdaterAudit_{Guid.NewGuid():N}");
            Directory.CreateDirectory(tempDir);
            try
            {
                var goodExe = Path.Combine(tempDir, "good.exe");
                var bytes = new byte[200];
                bytes[0] = (byte)'M';
                bytes[1] = (byte)'Z';
                File.WriteAllBytes(goodExe, bytes);
                Assert.True(ExpressTools.helper.AppUpdateChecker.ValidateDownloadedPackage(goodExe, "ExpressTools.exe", out _, minBytes: 100));

                var fakeHtml = Path.Combine(tempDir, "bad.exe");
                File.WriteAllText(fakeHtml, "<!doctype html>" + new string(' ', 200));
                Assert.False(ExpressTools.helper.AppUpdateChecker.ValidateDownloadedPackage(fakeHtml, "ExpressTools.exe", out var badReason, minBytes: 100));
                Assert.Contains("MZ", badReason);

                var script = ExpressTools.helper.AppUpdateChecker.BuildReplaceScript(
                    @"C:\Temp\中文 目录\ExpressTools-win-x64-single.exe",
                    @"D:\快递 工具\ExpressTools.exe",
                    12345);
                Assert.Contains("chcp 65001", script);
                Assert.Contains("12345", script);
                Assert.Contains(@"D:\快递 工具\ExpressTools.exe", script);
                Assert.Contains("move /y \"%BAK%\" \"%DST%\"", script);
            }
            finally
            {
                try { if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true); } catch { }
            }
        }

        [Fact]
        public void ExpressRateLoader_AutoCreatesDefaultTemplate_AndLoadsCleanly()
        {
            var tempDir = Path.Combine(Path.GetTempPath(), $"DefaultTemplateAudit_{Guid.NewGuid():N}");
            Directory.CreateDirectory(tempDir);
            var ratePath = Path.Combine(tempDir, "运费设置.xlsx");
            try
            {
                Assert.False(File.Exists(ratePath));
                ExpressRateLoader.CreateTemplateFile(ratePath);
                Assert.True(File.Exists(ratePath));

                var rules = ExpressRateLoader.LoadRatesFromExcel(ratePath);
                Assert.True(rules.Count >= 7); // 广东/广西 + 江/浙/沪 + 新疆/西藏 + 默认 = 8 条
                Assert.True(ExpressTool.CalculateDetailed("示例申通", "江苏", "南京", 1m, new DateTime(2025, 6, 1)).IsValid);
                Assert.True(ExpressTool.CalculateDetailed("示例申通", "广东", "广州", 2m, new DateTime(2025, 6, 1)).IsValid);
            }
            finally
            {
                try { if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true); } catch { }
            }
        }

        [Fact]
        public void ExpressTool_ValidateRuleWarnings_DetectsAllCommonMistakes()
        {
            // 合法规则 -> 0 警告
            var cleanRule = new Express
            {
                区间费用 = new List<区间费用>
                {
                    new() { 重量区间 = 3m, 首重重量 = 3m, 首重费用 = 2.5m, 续重重量 = 0m, 续重费用 = 0m },
                    new()
                    {
                        重量区间 = 9999m,
                        首重重量 = 3m,
                        首重费用 = 2.5m,
                        续重重量 = 1m,
                        续重费用 = 0.8m,
                        加收规则列表 = new List<加收规则明细>
                        {
                            new() { 起始重量 = 5m, 结束重量 = 10m, 加收金额 = 2m, 按公斤加收 = true }
                        }
                    }
                }
            };
            Assert.Empty(ExpressTool.ValidateRuleWarnings(cleanRule));

            // 刻意构造 5 类常见错误
            var buggyRule = new Express
            {
                区间费用 = new List<区间费用>
                {
                    new() { 重量区间 = 2m, 首重重量 = 3m, 首重费用 = 4m, 续重重量 = 1m, 续重费用 = 0m }, // 上限<首重 + 步长>0但单价0
                    new()
                    {
                        重量区间 = 2m, // 重复上限 + 缺少不封顶段
                        首重重量 = 1m,
                        首重费用 = 5m,
                        续重重量 = 0m,
                        续重费用 = 0m,
                        加收规则列表 = new List<加收规则明细>
                        {
                            new() { 起始重量 = 5m, 结束重量 = 3m, 加收金额 = 2m, 按公斤加收 = false } // 结束<=起始
                        }
                    }
                }
            };
            var warnings = ExpressTool.ValidateRuleWarnings(buggyRule);
            Assert.Contains(warnings, w => w.Contains("相同的重量上限"));
            Assert.Contains(warnings, w => w.Contains("不封顶"));
            Assert.Contains(warnings, w => w.Contains("续重单价为 0"));
            Assert.Contains(warnings, w => w.Contains("小于首重"));
            Assert.Contains(warnings, w => w.Contains("永远不会触发"));
        }

        [Fact]
        public void ExpressTool_ExplainIntervalAndAdditional_PlainChineseClarity()
        {
            var flat = new 区间费用 { 重量区间 = 1m, 首重重量 = 1m, 首重费用 = 1.8m, 续重重量 = 0m, 续重费用 = 0m };
            Assert.Equal("0~1kg：一口价 1.8 元（不另收续重）", ExpressTool.ExplainIntervalPlainChinese(0m, flat));

            var zeroFirst = new 区间费用 { 重量区间 = 9999m, 首重重量 = 0m, 首重费用 = 3.09m, 续重重量 = 1m, 续重费用 = 0.69m };
            Assert.Contains("起步费 3.09 元 + 全重每 1kg 收 0.69 元", ExpressTool.ExplainIntervalPlainChinese(5m, zeroFirst));

            var perKg = new 加收规则明细 { 起始重量 = 3m, 结束重量 = null, 加收金额 = 2m, 按公斤加收 = true };
            var txt = ExpressTool.ExplainAdditionalRulePlainChinese(perKg);
            Assert.Contains("满 3kg 起", txt);
            Assert.Contains("每整kg多收 2 元", txt);
            Assert.Contains("按 4kg×2=8 元", txt);

            var invalidAdd = new 加收规则明细 { 起始重量 = 5m, 结束重量 = 5m, 加收金额 = 1m, 按公斤加收 = false };
            Assert.Contains("永不触发", ExpressTool.ExplainAdditionalRulePlainChinese(invalidAdd));
        }

        [Fact]
        public void ExcelImport_CleanTrackingNumber_HandlesScientificAndExcelWrappers()
        {
            Assert.Equal("777331339868982", ExcelImportService.CleanTrackingNumber(777331339868982d));
            Assert.Equal("777331339868982", ExcelImportService.CleanTrackingNumber("=\"777331339868982\""));
            Assert.Equal("YT1234567890", ExcelImportService.CleanTrackingNumber("'YT1234567890 "));
            Assert.Equal("SF10001", ExcelImportService.CleanTrackingNumber("SF10001, SF10002"));
            Assert.Equal("777331000000000", ExcelImportService.CleanTrackingNumber("7.77331E+14"));
            Assert.Equal(string.Empty, ExcelImportService.CleanTrackingNumber("暂无单号"));
            Assert.Equal(string.Empty, ExcelImportService.CleanTrackingNumber("-"));
        }

        [Theory]
        [InlineData("广东省 广州市 天河区体育西路1号", "广东", "广州市")]
        [InlineData("上海市浦东新区张江高科", "上海", "上海市")]
        [InlineData("新疆维吾尔自治区乌鲁木齐市新市区", "新疆", "乌鲁木齐市")]
        [InlineData("广西壮族自治区南宁市青秀区", "广西", "南宁市")]
        [InlineData("深圳市南山区科技园", "广东", "深圳市")]
        public void ExcelImport_ExtractProvinceCityFromAddress_WorksAcrossFormats(
            string address, string expectedProv, string expectedCity)
        {
            Assert.True(ExcelImportService.ExtractProvinceCityFromAddress(address, out var prov, out var city));
            Assert.Equal(expectedProv, prov);
            Assert.Equal(expectedCity, city);
        }

        [Fact]
        public void ExcelImport_CsvUtf8AndGbk_ErpAutoDetectAndQuotedFields()
        {
            System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);
            var tempDir = Path.Combine(Path.GetTempPath(), "ExpressTools_ImportTest_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            try
            {
                var dbPath = Path.Combine(tempDir, "test.db");
                var db = new ExpressDatabase(dbPath);
                var service = new ExcelImportService(db);

                // 1. UTF-8 聚水潭 ERP 导出 CSV（包含引号内逗号及 ="..." 单号）
                var jstCsv = Path.Combine(tempDir, "聚水潭导出.csv");
                var jstContent =
                    "线上订单号,内部订单号,快递单号,快递公司,店铺名称,货品摘要,实称重量,收货省,收货市,收货地址,出库时间\r\n" +
                    "202612010001,INT-1,\"=\"\"777331339868982\"\"\",中通快递,官方旗舰店,\"保温杯,礼盒装\",1.25,广东省,深圳市,广东省深圳市南山区科技园1号,2026-12-01 10:30:00\r\n";
                File.WriteAllText(jstCsv, jstContent, new System.Text.UTF8Encoding(false));

                var analysis = service.AnalyzeFile(jstCsv);
                Assert.True(analysis.HasImportableSheet);
                Assert.Equal("CSV", analysis.FileFormat);
                Assert.Equal("聚水潭 ERP", analysis.Sheets[0].DetectedProfile);
                // 确认没有把“线上订单号”误认成快递单号
                Assert.Equal(2, analysis.Sheets[0].ColumnMapping["ExpressNumId"]);

                var res = service.ImportWithPlan(analysis, true);
                Assert.True(res.Success);
                Assert.Equal(1, res.Added);
                var saved = db.GetExpressInfo("777331339868982");
                Assert.NotNull(saved);
                Assert.Equal("中通快递", saved.ExpressCompany);
                Assert.Equal("官方旗舰店", saved.From);
                Assert.Equal("保温杯,礼盒装", saved.ProductInfo);
                Assert.Equal(1.25m, saved.Weight);

                // 2. GBK 编码抖音小店 CSV（仅合并收货地址无独立省市）
                var dyCsv = Path.Combine(tempDir, "抖店订单.csv");
                var dyContent =
                    "主订单编号,子订单编号,物流单号,快递公司,选购商品,收货地址\r\n" +
                    "DY100001,DY100001-1,YT9988776655,圆通速递,纯棉毛巾,浙江省 杭州市 西湖区文三路99号\r\n";
                File.WriteAllText(dyCsv, dyContent, System.Text.Encoding.GetEncoding("GB18030"));

                var dyAnalysis = service.AnalyzeFile(dyCsv);
                Assert.True(dyAnalysis.HasImportableSheet);
                Assert.Equal("抖音小店订单", dyAnalysis.Sheets[0].DetectedProfile);
                var dyRes = service.ImportWithPlan(dyAnalysis, true);
                Assert.True(dyRes.Success);
                Assert.Equal(1, dyRes.Added);
                var dySaved = db.GetExpressInfo("YT9988776655");
                Assert.NotNull(dySaved);
                Assert.Equal("浙江", dySaved.ToProvince);
                Assert.Equal("杭州市", dySaved.ToCity);
            }
            finally
            {
                try { Directory.Delete(tempDir, true); } catch { }
            }
        }

        [Fact]
        public void ExcelImport_OffsetHeaderRow_SpecMerge_GramConvert_AndCustomMapping()
        {
            var tempDir = Path.Combine(Path.GetTempPath(), "ExpressTools_OffsetTest_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            try
            {
                var xlsxPath = Path.Combine(tempDir, "淘宝导出.xlsx");
                using (var pkg = new ExcelPackage())
                {
                    var ws = pkg.Workbook.Worksheets.Add("订单明细");
                    // 第 1-2 行为导出说明标题行
                    ws.Cells[1, 1].Value = "淘宝/天猫订单导出报表";
                    ws.Cells[2, 1].Value = "导出时间：2026-12-24（请勿修改表头）";
                    // 第 3 行为真正表头
                    ws.Cells[3, 1].Value = "订单编号";
                    ws.Cells[3, 2].Value = "买家会员名";
                    ws.Cells[3, 3].Value = "物流单号";
                    ws.Cells[3, 4].Value = "宝贝标题";
                    ws.Cells[3, 5].Value = "商品规格";
                    ws.Cells[3, 6].Value = "实称重量(g)";
                    ws.Cells[3, 7].Value = "收货地址";
                    ws.Cells[3, 8].Value = "自定义店铺列";

                    ws.Cells[4, 1].Value = "TB20261224001";
                    ws.Cells[4, 2].Value = "buyer_abc";
                    ws.Cells[4, 3].Value = 777331339868982d; // double 防止科学计数法失真
                    ws.Cells[4, 4].Value = "无线吸尘器";
                    ws.Cells[4, 5].Value = "白色旗舰版";
                    ws.Cells[4, 6].Value = 1500m;
                    ws.Cells[4, 7].Value = "广东省广州市天河区体育西路100号";
                    ws.Cells[4, 8].Value = "华南主店";

                    pkg.SaveAs(new FileInfo(xlsxPath));
                }

                var db = new ExpressDatabase(Path.Combine(tempDir, "test.db"));
                var service = new ExcelImportService(db);

                var analysis = service.AnalyzeFile(xlsxPath);
                Assert.True(analysis.HasImportableSheet);
                var sheet = analysis.Sheets[0];
                Assert.Equal(2, sheet.HeaderRowIndex); // 0-based 第 3 行
                Assert.Equal("淘宝/天猫/1688 订单", sheet.DetectedProfile);

                // 自定义把第 7 列（自定义店铺列）映射为 From
                sheet.ColumnMapping["From"] = 7;

                var preview = service.BuildPreviewRows(sheet, 5);
                Assert.Single(preview);
                Assert.Equal("777331339868982", preview[0].ExpressNumId);
                Assert.Equal("无线吸尘器 [白色旗舰版]", preview[0].ProductInfo);
                Assert.Equal(1.5m, preview[0].Weight);
                Assert.Equal("广东", preview[0].ToProvince);
                Assert.Equal("广州市", preview[0].ToCity);
                Assert.Equal("华南主店", preview[0].From);

                var res = service.ImportWithPlan(analysis, true);
                Assert.True(res.Success);
                Assert.Equal(1, res.Added);
                var saved = db.GetExpressInfo("777331339868982");
                Assert.NotNull(saved);
                Assert.Equal("华南主店", saved.From);
                Assert.Equal(1.5m, saved.Weight);
                Assert.Equal("无线吸尘器 [白色旗舰版]", saved.ProductInfo);
            }
            finally
            {
                try { Directory.Delete(tempDir, true); } catch { }
            }
        }

        [Fact]
        public void SkuWeightLibrary_RebuildMedian_PreservesLockedStandard()
        {
            var tempDir = Path.Combine(Path.GetTempPath(), "ExpressTools_SkuTest_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            try
            {
                using var db = new ExpressDatabase(Path.Combine(tempDir, "test.db"));
                db.BulkUpsertExpressInfos(new List<ExpressInfo>
                {
                    new() { ExpressNumId = "S1", ProductInfo = "保温杯", Weight = 0.5m },
                    new() { ExpressNumId = "S2", ProductInfo = "保温杯", Weight = 0.6m },
                    new() { ExpressNumId = "S3", ProductInfo = "保温杯", Weight = 1.8m },
                    new() { ExpressNumId = "S4", ProductInfo = "礼盒", Weight = 1200m } // >100 按克换算 1.2kg
                }, true);

                var (added, _, _) = db.RebuildSkuWeightStandardsFromLedger();
                Assert.Equal(2, added);

                var map = db.GetSkuWeightMap();
                Assert.Equal(0.6m, map["保温杯"].MedianWeightKg);
                Assert.Equal(0.6m, map["保温杯"].StandardWeightKg);
                Assert.Equal(1.2m, map["礼盒"].StandardWeightKg);

                // 人工锁定保温杯标准重为 0.55kg 后再次聚合，不应被覆盖
                var cup = map["保温杯"];
                cup.StandardWeightKg = 0.55m;
                cup.IsLocked = true;
                db.UpsertSkuWeightStandard(cup);
                db.AddExpressInfo(new ExpressInfo { ExpressNumId = "S5", ProductInfo = "保温杯", Weight = 2.0m });

                var (_, _, lockedSkipped) = db.RebuildSkuWeightStandardsFromLedger();
                Assert.Equal(1, lockedSkipped);
                var map2 = db.GetSkuWeightMap();
                Assert.Equal(0.55m, map2["保温杯"].StandardWeightKg);
                Assert.Equal(4, map2["保温杯"].SampleCount);
            }
            finally
            {
                try { Directory.Delete(tempDir, true); } catch { }
            }
        }

        [Fact]
        public void DisputeTracking_UpsertUpdateSummary_AndExcelExport()
        {
            var tempDir = Path.Combine(Path.GetTempPath(), "ExpressTools_DisputeTest_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            try
            {
                using var db = new ExpressDatabase(Path.Combine(tempDir, "test.db"));
                var (added, _) = db.UpsertDisputeRecords(new[]
                {
                    new DisputeRecord { TrackingId = "D1", EntityName = "中通", Category = "资费多收", BillAmount = 10m, CalculatedAmount = 7m, ClaimAmount = 3m, Evidence = "差价3元" },
                    new DisputeRecord { TrackingId = "D2", EntityName = "圆通", Category = "退件错收", BillAmount = 8m, CalculatedAmount = 0m, ClaimAmount = 8m, Evidence = "已退货" }
                });
                Assert.Equal(2, added);

                var pending = db.QueryDisputeRecords(DisputeRecord.StatusPending);
                Assert.Equal(2, pending.Count);
                db.UpdateDisputeStatus(new[] { pending[0].Id }, DisputeRecord.StatusRecovered);

                var sum = db.GetDisputeSummary();
                Assert.Equal(2, sum.TotalCount);
                Assert.Equal(1, sum.RecoveredCount);
                Assert.Equal(1, sum.PendingCount);
                Assert.Equal(8m, sum.TotalRecoveredAmount);
                Assert.Equal(3m, sum.PendingClaimAmount);

                var claimXlsx = Path.Combine(tempDir, "申诉核减表.xlsx");
                BillingExportService.ExportDisputeRecordsExcel(db.QueryDisputeRecords("All"), claimXlsx);
                Assert.True(File.Exists(claimXlsx));
                using var pkg = new ExcelPackage(new FileInfo(claimXlsx));
                Assert.Equal(2, pkg.Workbook.Worksheets.Count);
                Assert.Equal("申诉汇总", pkg.Workbook.Worksheets[0].Name);
                Assert.Equal("申诉明细清单", pkg.Workbook.Worksheets[1].Name);
            }
            finally
            {
                try { Directory.Delete(tempDir, true); } catch { }
            }
        }

        [Fact]
        public async Task ReconcileAudit_DuplicateGhostCancelledSkuAndSurcharge_Detected()
        {
            var tempDir = Path.Combine(Path.GetTempPath(), "ExpressTools_AuditExt_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            try
            {
                Config.AutoBackupBeforeReconcile = false;
                Config.EnableSurchargeAudit = true;
                Config.OversizeSingleSideCm = 120m;

                ExpressTool.LoadRules(new List<Express>
                {
                    new()
                    {
                        快递公司名称 = "测试中通",
                        省份 = "新疆",
                        市 = "",
                        生效日期 = new DateTime(2025, 1, 1),
                        过期日期 = new DateTime(2030, 12, 31),
                        区间费用 = new List<区间费用>
                        {
                            new() { 重量区间 = 100m, 首重重量 = 1m, 首重费用 = 5m, 续重重量 = 1m, 续重费用 = 2m }
                        }
                    }
                });

                using var db = new ExpressDatabase(Path.Combine(tempDir, "test.db"));
                db.BulkUpsertExpressInfos(new List<ExpressInfo>
                {
                    new() { ExpressNumId = "T_OK", ProductInfo = "水杯", OrderStatus = "已退货", Weight = 1m, CreateTime = new DateTime(2026, 12, 1) },
                    new() { ExpressNumId = "T_SKU", ProductInfo = "重货SKU", Weight = 1m, CreateTime = new DateTime(2026, 12, 2) }
                }, true);
                db.UpsertSkuWeightStandard(new SkuWeightStandard { ProductInfo = "重货SKU", StandardWeightKg = 1.0m, IsLocked = true });

                var billPath = Path.Combine(tempDir, "账单.xlsx");
                using (var pkg = new ExcelPackage())
                {
                    var ws = pkg.Workbook.Worksheets.Add("Sheet1");
                    ws.Cells[1, 1].Value = "运单号";
                    ws.Cells[1, 2].Value = "发货网点";
                    ws.Cells[1, 3].Value = "目的省";
                    ws.Cells[1, 4].Value = "结算重量";
                    ws.Cells[1, 5].Value = "运费结算";
                    ws.Cells[1, 6].Value = "长宽高";

                    // 行2：退件仍收费 + 偏远 + 超长
                    ws.Cells[2, 1].Value = "T_OK"; ws.Cells[2, 2].Value = "测试中通"; ws.Cells[2, 3].Value = "新疆"; ws.Cells[2, 4].Value = 1m; ws.Cells[2, 5].Value = 10m; ws.Cells[2, 6].Value = "130*20*20";
                    // 行3：同批重复结算
                    ws.Cells[3, 1].Value = "T_OK"; ws.Cells[3, 2].Value = "测试中通"; ws.Cells[3, 3].Value = "新疆"; ws.Cells[3, 4].Value = 1m; ws.Cells[3, 5].Value = 10m;
                    // 行4：幽灵单号（台账无记录）
                    ws.Cells[4, 1].Value = "T_GHOST"; ws.Cells[4, 2].Value = "测试中通"; ws.Cells[4, 3].Value = "新疆"; ws.Cells[4, 4].Value = 1m; ws.Cells[4, 5].Value = 5m;
                    // 行5：超SKU标准重（1.0kg vs 账单 3.0kg）
                    ws.Cells[5, 1].Value = "T_SKU"; ws.Cells[5, 2].Value = "测试中通"; ws.Cells[5, 3].Value = "新疆"; ws.Cells[5, 4].Value = 3m; ws.Cells[5, 5].Value = 9m;
                    pkg.SaveAs(new FileInfo(billPath));
                }

                var processor = new ExcelFeeProcessor(db);
                var report = await processor.ProcessExcelFilesAsync(tempDir, isBranch: false);

                Assert.Equal(1, report.DuplicateRows);
                Assert.Equal(2, report.CancelledChargeRows); // 行2和行3均为 T_OK（已退货）
                Assert.Equal(1, report.GhostRows);
                Assert.Equal(1, report.SkuOverweightRows);

                var note = ExcelFeeProcessor.DetectSurchargeReminder("新疆", "", "", "130*20*20", 35m);
                Assert.Contains("超长件", note);
                Assert.Contains("超重件", note);
                Assert.Contains("偏远/乡镇提醒", note);
            }
            finally
            {
                try { Directory.Delete(tempDir, true); } catch { }
            }
        }

        [Fact]
        public async Task BranchMode_GrossProfit_And_SplitBillsByCustomer()
        {
            var tempDir = Path.Combine(Path.GetTempPath(), "ExpressTools_BranchProfit_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            try
            {
                Config.AutoBackupBeforeReconcile = false;
                ExpressTool.LoadRules(new List<Express>
                {
                    new()
                    {
                        快递公司名称 = "客户A", 省份 = "广东", 生效日期 = new DateTime(2025, 1, 1), 过期日期 = new DateTime(2030, 12, 31),
                        区间费用 = new List<区间费用> { new() { 重量区间 = 20m, 首重重量 = 1m, 首重费用 = 6m, 续重重量 = 1m, 续重费用 = 1m } }
                    },
                    new()
                    {
                        快递公司名称 = "客户B", 省份 = "广东", 生效日期 = new DateTime(2025, 1, 1), 过期日期 = new DateTime(2030, 12, 31),
                        区间费用 = new List<区间费用> { new() { 重量区间 = 20m, 首重重量 = 1m, 首重费用 = 3m, 续重重量 = 1m, 续重费用 = 1m } } // 倒贴
                    },
                    new()
                    {
                        快递公司名称 = "总部成本", 省份 = "广东", 生效日期 = new DateTime(2025, 1, 1), 过期日期 = new DateTime(2030, 12, 31),
                        区间费用 = new List<区间费用> { new() { 重量区间 = 20m, 首重重量 = 1m, 首重费用 = 4m, 续重重量 = 1m, 续重费用 = 1m } }
                    }
                });

                var billPath = Path.Combine(tempDir, "网点总表.xlsx");
                using (var pkg = new ExcelPackage())
                {
                    var ws = pkg.Workbook.Worksheets.Add("明细");
                    ws.Cells[1, 1].Value = "运单号"; ws.Cells[1, 2].Value = "订单客户"; ws.Cells[1, 3].Value = "目的省"; ws.Cells[1, 4].Value = "重量";
                    ws.Cells[2, 1].Value = "B1"; ws.Cells[2, 2].Value = "客户A"; ws.Cells[2, 3].Value = "广东"; ws.Cells[2, 4].Value = 1m;
                    ws.Cells[3, 1].Value = "B2"; ws.Cells[3, 2].Value = "客户B"; ws.Cells[3, 3].Value = "广东"; ws.Cells[3, 4].Value = 1m;
                    pkg.SaveAs(new FileInfo(billPath));
                }

                var processor = new ExcelFeeProcessor(null);
                var report = await processor.ProcessExcelFilesAsync(tempDir, isBranch: true, costEntityName: "总部成本");
                Assert.Equal(8m, report.TotalCostAmount);
                Assert.Equal(1m, report.TotalGrossProfit); // (6-4) + (3-4) = +1
                Assert.Equal(1, report.NegativeProfitRows);

                var splitOut = Path.Combine(tempDir, "split");
                var (custCount, totalRows, files) = BillingExportService.SplitBillsByCustomer(billPath, splitOut);
                Assert.Equal(2, custCount);
                Assert.Equal(2, totalRows);
                Assert.All(files, f => Assert.True(File.Exists(f)));
            }
            finally
            {
                try { Directory.Delete(tempDir, true); } catch { }
            }
        }

        [Fact]
        public void CarrierSimulation_RankingAndProvinceOptimalRoutes_AndExcelExport()
        {
            var tempDir = Path.Combine(Path.GetTempPath(), "ExpressTools_SimTest_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            try
            {
                ExpressTool.LoadRules(new List<Express>
                {
                    new() { 快递公司名称 = "A快递", 省份 = "广东", 生效日期 = new DateTime(2025, 1, 1), 过期日期 = new DateTime(2030, 12, 31), 区间费用 = new() { new() { 重量区间 = 20m, 首重重量 = 1m, 首重费用 = 3m, 续重重量 = 1m, 续重费用 = 1m } } },
                    new() { 快递公司名称 = "A快递", 省份 = "浙江", 生效日期 = new DateTime(2025, 1, 1), 过期日期 = new DateTime(2030, 12, 31), 区间费用 = new() { new() { 重量区间 = 20m, 首重重量 = 1m, 首重费用 = 8m, 续重重量 = 1m, 续重费用 = 2m } } },
                    new() { 快递公司名称 = "B快递", 省份 = "广东", 生效日期 = new DateTime(2025, 1, 1), 过期日期 = new DateTime(2030, 12, 31), 区间费用 = new() { new() { 重量区间 = 20m, 首重重量 = 1m, 首重费用 = 6m, 续重重量 = 1m, 续重费用 = 1m } } },
                    new() { 快递公司名称 = "B快递", 省份 = "浙江", 生效日期 = new DateTime(2025, 1, 1), 过期日期 = new DateTime(2030, 12, 31), 区间费用 = new() { new() { 重量区间 = 20m, 首重重量 = 1m, 首重费用 = 4m, 续重重量 = 1m, 续重费用 = 1m } } }
                });

                var orders = new List<SimulationOrderInput>
                {
                    new() { TrackingId = "1", Province = "广东", WeightKg = 1m, CurrentAmount = 7m },
                    new() { TrackingId = "2", Province = "浙江", WeightKg = 1m, CurrentAmount = 9m }
                };

                var report = CarrierSimulationService.SimulateOrders(orders, "测试样本");
                Assert.Equal(2, report.TotalOrders);
                Assert.Equal(10m, report.BestSingleTotalFee); // B=10, A=11
                Assert.Equal(7m, report.OptimalComboTotalFee); // 广东A(3) + 浙江B(4) = 7
                Assert.Equal(3m, report.ComboSavingVsBestSingle);
                Assert.Equal(9m, report.ComboSavingVsBaseline);

                var outPath = Path.Combine(tempDir, "sim.xlsx");
                CarrierSimulationService.ExportSimulationReportExcel(report, outPath);
                Assert.True(File.Exists(outPath));
            }
            finally
            {
                try { Directory.Delete(tempDir, true); } catch { }
            }
        }

        [Fact]
        public void WorkspaceAndBackup_TemplatesRoundtrip_AndZipBackup()
        {
            var tempDir = Path.Combine(Path.GetTempPath(), "ExpressTools_WsTest_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            try
            {
                // 1. 导入模板保存与重合度匹配
                var tplPath = Path.Combine(tempDir, "tpl.json");
                ExpressTools.helper.WorkspaceProfileManager.SaveImportTemplate(new ImportMappingTemplate
                {
                    Name = "自研ERP",
                    Headers = new List<string> { "运单编号A", "重量A", "收件地址A", "店铺A" },
                    ColumnMappingByHeader = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["运单编号A"] = "ExpressNumId",
                        ["重量A"] = "Weight",
                        ["收件地址A"] = "ToAddress"
                    }
                }, tplPath);

                var matched = ExpressTools.helper.WorkspaceProfileManager.FindBestMatchingTemplate(
                    new[] { "运单编号A", "重量A", "收件地址A", "额外列" }, 0.65, tplPath);
                Assert.NotNull(matched);
                Assert.Equal("自研ERP", matched.Name);

                var applied = ExpressTools.helper.WorkspaceProfileManager.ApplyTemplateToHeaders(
                    matched, new[] { "额外列", "运单编号A", "重量A" });
                Assert.Equal(1, applied["ExpressNumId"]);
                Assert.Equal(2, applied["Weight"]);

                // 2. 多账套增删改查
                var wsPath = Path.Combine(tempDir, "ws.json");
                ExpressTools.helper.WorkspaceProfileManager.AddOrUpdateWorkspace(new WorkspaceProfile { Name = "账套1", DatabasePath = "a.db" }, wsPath);
                ExpressTools.helper.WorkspaceProfileManager.AddOrUpdateWorkspace(new WorkspaceProfile { Name = "账套2", DatabasePath = "b.db" }, wsPath);
                Assert.True(ExpressTools.helper.WorkspaceProfileManager.DeleteWorkspace("账套1", wsPath));

                // 3. 数据库压缩备份
                var dbPath = Path.Combine(tempDir, "backup_src.db");
                using (var db = new ExpressDatabase(dbPath))
                {
                    db.AddExpressInfo(new ExpressInfo { ExpressNumId = "BK1", ProductInfo = "测试" });
                }
                var zipPath = ExpressTools.helper.WorkspaceProfileManager.BackupDatabaseToZip(dbPath, Path.Combine(tempDir, "backups"), keepCount: 2);
                Assert.NotNull(zipPath);
                Assert.True(File.Exists(zipPath));
            }
            finally
            {
                try { Directory.Delete(tempDir, true); } catch { }
            }
        }

        [Fact]
        public void AnalyticsSnapshot_MonthlyCompanyProvinceSkuAggregation()
        {
            var tempDir = Path.Combine(Path.GetTempPath(), "ExpressTools_Analytics_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            try
            {
                using var db = new ExpressDatabase(Path.Combine(tempDir, "test.db"));
                var now = DateTime.Now;
                db.BulkUpsertExpressInfos(new List<ExpressInfo>
                {
                    new() { ExpressNumId = "A1", ExpressCompany = "中通", ToProvince = "广东", ProductInfo = "高价品", ChargeableAmount = 10m, CalculatedFee = 8m, CreateTime = now },
                    new() { ExpressNumId = "A2", ExpressCompany = "中通", ToProvince = "广东", ProductInfo = "高价品", ChargeableAmount = 12m, CalculatedFee = 12m, CreateTime = now },
                    new() { ExpressNumId = "A3", ExpressCompany = "圆通", ToProvince = "浙江", ProductInfo = "常规品", ChargeableAmount = 5m, CalculatedFee = 5m, CreateTime = now.AddMonths(-1) }
                }, true);

                var (monthly, companies, provinces, skus) = db.GetAnalyticsSnapshot(6);
                Assert.Equal(2, monthly.Count);
                Assert.Equal("中通", companies[0].Name);
                Assert.Equal(2, companies[0].OrderCount);
                Assert.Equal(1, companies[0].OverchargeCount);
                Assert.Equal("广东", provinces[0].Name);
                Assert.Equal("高价品", skus[0].Name);
            }
            finally
            {
                try { Directory.Delete(tempDir, true); } catch { }
            }
        }
    }
}
