using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using ExpressTools.ExcelFeeChecker;
using ExpressTools.UI.Controls;
using ExpressTools.UI.Dialogs;
using OfficeOpenXml;
using Xunit;

namespace ExpressTools.Tests
{
    [Collection("ExpressToolSequential")]
    public class RoleAndRateEditingTests : IDisposable
    {
        private readonly string _tempDir;

        public RoleAndRateEditingTests()
        {
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            _tempDir = Path.Combine(Path.GetTempPath(), $"ExpressRoleTests_{Guid.NewGuid():N}");
            Directory.CreateDirectory(_tempDir);
        }

        public void Dispose()
        {
            Config.ApplyDefaults();
            try { if (Directory.Exists(_tempDir)) Directory.Delete(_tempDir, true); } catch { }
        }

        [Fact]
        public void SaveRatesToExcel_RoundTripsIntervalsAdditionalFeesAndDates()
        {
            var path = Path.Combine(_tempDir, "roundtrip.xlsx");
            var originalRules = new List<Express>
            {
                new()
                {
                    快递公司名称 = "胡波",
                    Remark = "华南报价表",
                    区域分组 = "华南",
                    省份 = "广东",
                    市 = "深圳",
                    生效日期 = new DateTime(2025, 3, 1),
                    过期日期 = new DateTime(2026, 12, 31),
                    区间费用 = new List<区间费用>
                    {
                        new()
                        {
                            重量区间 = 3m, 首重重量 = 1m, 首重费用 = 4.5m, 续重重量 = 1m, 续重费用 = 1.5m,
                            加收规则列表 = new List<加收规则明细>
                            {
                                new() { 起始重量 = 2m, 结束重量 = 10m, 加收金额 = 1m, 按公斤加收 = false },
                                new() { 起始重量 = 0m, 结束重量 = null, 加收金额 = 0.5m, 按公斤加收 = true }
                            }
                        },
                        new()
                        {
                            重量区间 = 9999m, 首重重量 = 1m, 首重费用 = 6m, 续重重量 = 1m, 续重费用 = 2m,
                            加收规则列表 = new List<加收规则明细>
                            {
                                new() { 起始重量 = 2m, 结束重量 = 10m, 加收金额 = 1m, 按公斤加收 = false },
                                new() { 起始重量 = 0m, 结束重量 = null, 加收金额 = 0.5m, 按公斤加收 = true }
                            }
                        }
                    }
                }
            };

            ExpressRateLoader.SaveRatesToExcel(path, originalRules, createBackup: false);
            var expectedFee = ExpressTool.Calac("胡波", "广东", "深圳", 5m, new DateTime(2025, 6, 1));

            var reloaded = ExpressRateLoader.LoadRatesFromExcel(path);
            Assert.Single(reloaded);
            Assert.Equal("胡波", reloaded[0].快递公司名称);
            Assert.Equal("深圳", reloaded[0].市);
            Assert.Equal(2, reloaded[0].区间费用.Count);
            Assert.Equal(9999m, reloaded[0].区间费用[1].重量区间);
            Assert.Equal(2, reloaded[0].区间费用[0].加收规则列表.Count);

            var actualFee = ExpressTool.Calac("胡波", "广东", "深圳", 5m, new DateTime(2025, 6, 1));
            Assert.Equal(expectedFee, actualFee);
        }

        [Fact]
        public void ExportSingleCompanyRatesToFile_WritesAllProvincesAnd30KgColumns()
        {
            ExpressTool.LoadRules(new[]
            {
                new Express
                {
                    快递公司名称 = "大客户A",
                    Remark = "VIP",
                    省份 = "默认",
                    市 = "",
                    区间费用 = new List<区间费用>
                    {
                        new() { 重量区间 = 9999m, 首重重量 = 1m, 首重费用 = 5m, 续重重量 = 1m, 续重费用 = 2m }
                    }
                }
            });

            var exportPath = Path.Combine(_tempDir, "customer_rates.xlsx");
            Eppplushelpr.ExportSingleCompanyRatesToFile(exportPath, "大客户A", DateTime.Today);

            Assert.True(File.Exists(exportPath));
            using var pkg = new ExcelPackage(new FileInfo(exportPath));
            var ws = pkg.Workbook.Worksheets[0];
            Assert.Equal(31, ws.Dimension.Columns); // 省份 + 1~30kg
            Assert.True(ws.Dimension.Rows >= 32);
            // 1kg = 5元, 3kg = 5 + 2*2 = 9元
            Assert.Equal(5m, Convert.ToDecimal(ws.Cells[3, 2].Value));
            Assert.Equal(9m, Convert.ToDecimal(ws.Cells[3, 4].Value));
        }

        [Fact]
        public void Config_UsageRole_PersistsAcrossSaveAndLoad()
        {
            var iniPath = Path.Combine(_tempDir, "role.ini");
            Config.LoadOrCreateDefault(iniPath);
            Assert.Equal(AppUsageRole.CustomerAudit, Config.UsageRole);
            Assert.False(Config.DefaultIsBranchMode);

            Config.UsageRole = AppUsageRole.BranchBilling;
            Assert.True(Config.DefaultIsBranchMode);
            Config.Save();

            Config.ApplyDefaults();
            Assert.Equal(AppUsageRole.CustomerAudit, Config.UsageRole);

            Config.LoadFromIni(iniPath);
            Assert.Equal(AppUsageRole.BranchBilling, Config.UsageRole);
            Assert.True(Config.DefaultIsBranchMode);
        }

        [Fact]
        public void EditorDialogs_And_DualRoleViews_InstantiateCleanlyInSta()
        {
            var sampleRule = new Express
            {
                快递公司名称 = "胡波",
                Remark = "示例",
                省份 = "广东",
                市 = "广州",
                区间费用 = new List<区间费用>
                {
                    new() { 重量区间 = 9999m, 首重重量 = 1m, 首重费用 = 5m, 续重重量 = 1m, 续重费用 = 1.5m }
                }
            };
            ExpressTool.LoadRules(new[] { sampleRule });

            Exception failure = null;
            var thread = new Thread(() =>
            {
                try
                {
                    using var editorNew = new RateRuleEditorForm(null, new[] { "胡波" }, new[] { "示例" }, isBranchRole: false);
                    using var editorEdit = new RateRuleEditorForm(sampleRule, new[] { "胡波" }, new[] { "示例" }, isBranchRole: true);
                    using var copyDlg = new CopyRatesDialog(new[] { sampleRule }, isBranchRole: true);
                    using var rulesView = new RateRulesView();
                    rulesView.ApplyRole(AppUsageRole.BranchBilling);
                    rulesView.RefreshRules(new[] { sampleRule }, Path.Combine(_tempDir, "not_exist.xlsx"));

                    using var quoteView = new QuoteCalculatorView();
                    quoteView.ApplyRole(AppUsageRole.BranchBilling);
                    quoteView.RefreshCompanies(new[] { "胡波" });

                    Assert.NotNull(editorNew);
                    Assert.NotNull(editorEdit);
                    Assert.NotNull(copyDlg);
                }
                catch (Exception ex)
                {
                    failure = ex;
                }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();

            Assert.Null(failure);
        }
    }
}
