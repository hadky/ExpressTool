using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using ExpressTools.ExcelFeeChecker;
using OfficeOpenXml;
using Xunit;

namespace ExpressTools.Tests
{
    [Collection("ExpressToolSequential")]
    public class ConfigAndTemplateTests : IDisposable
    {
        private readonly string _tempDir;

        public ConfigAndTemplateTests()
        {
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            _tempDir = Path.Combine(Path.GetTempPath(), $"ExpressCfgTests_{Guid.NewGuid():N}");
            Directory.CreateDirectory(_tempDir);
        }

        public void Dispose()
        {
            Config.ApplyDefaults();
            try { if (Directory.Exists(_tempDir)) Directory.Delete(_tempDir, true); } catch { }
        }

        [Fact]
        public void MatchHeaderIndices_PreventsGreedySubstringCollision()
        {
            Config.ApplyDefaults();
            var headers = new List<string>
            {
                "区域分组", "运单号", "体积重量", "总部结算重量", "目的省", "营销公司名称", "运费结算", "账单日期"
            };

            var indices = ExcelFeeProcessor.MatchHeaderIndices(headers);
            Assert.Equal(1, indices["ExpressNumId"]);
            Assert.Equal(2, indices["VolumetricWeight"]);
            Assert.Equal(3, indices["Weight"]); // 绝不能被第2列“体积重量”抢占
            Assert.Equal(4, indices["ToProvince"]);
            Assert.False(indices.ContainsKey("ToCity")); // "区域分组" 绝不能误匹配为 ToCity
            Assert.Equal(5, indices["BranchName"]);
            Assert.Equal(6, indices["Amount"]);
            Assert.Equal(7, indices["CreateTime"]);
        }

        [Fact]
        public void ValidateHeader_ChecksBranchModeRequiredColumns()
        {
            Config.ApplyDefaults();
            var incomplete = new Dictionary<string, int>
            {
                ["ExpressNumId"] = 0,
                ["ToProvince"] = 1,
                ["Weight"] = 2
            };

            Assert.False(ExcelFeeProcessor.ValidateHeader(incomplete, isBranch: true, out var error));
            Assert.Contains("订单客户", error);

            incomplete["CustomerName"] = 3;
            Assert.True(ExcelFeeProcessor.ValidateHeader(incomplete, isBranch: true, out _));
        }

        [Fact]
        public void CreateTemplateFile_ProducesLoadableRateWorkbook()
        {
            var templatePath = Path.Combine(_tempDir, "运费设置_template.xlsx");
            ExpressRateLoader.CreateTemplateFile(templatePath);

            Assert.True(File.Exists(templatePath));
            var loaded = ExpressRateLoader.LoadRatesFromExcel(templatePath);
            Assert.True(loaded.Count >= 4); // 广东/广西/新疆/西藏/默认
            Assert.Contains(loaded, r => r.省份 == "广东" && r.快递公司名称 == "示例申通");
            Assert.Contains(loaded, r => r.省份 == "默认");
        }

        [Fact]
        public void Config_PersistsAppSettings_AndResetsToDefaults()
        {
            var iniPath = Path.Combine(_tempDir, "test_config.ini");
            Config.LoadOrCreateDefault(iniPath);

            Config.DefaultProvince = "浙江";
            Config.DefaultCity = "杭州";
            Config.AutoBackupBeforeReconcile = false;
            Config.AutoCheckUpdate = false;
            Config.DefaultIsBranchMode = true;
            Config.RateFilePath = @"C:\custom\rates.xlsx";
            Config.LastBillFolder = @"C:\bills";
            Config.Save();

            Config.ApplyDefaults();
            Assert.Equal("广东", Config.DefaultProvince);
            Assert.True(Config.AutoBackupBeforeReconcile);

            Config.LoadFromIni(iniPath);
            Assert.Equal("浙江", Config.DefaultProvince);
            Assert.Equal("杭州", Config.DefaultCity);
            Assert.False(Config.AutoBackupBeforeReconcile);
            Assert.False(Config.AutoCheckUpdate);
            Assert.True(Config.DefaultIsBranchMode);
            Assert.Equal(@"C:\custom\rates.xlsx", Config.RateFilePath);
            Assert.Equal(@"C:\bills", Config.LastBillFolder);

            Config.ResetToDefaults(saveImmediately: true);
            Assert.Equal("广东", Config.DefaultProvince);
            Assert.True(Config.AutoBackupBeforeReconcile);
            Assert.False(Config.DefaultIsBranchMode);
        }

        [Fact]
        public async Task ExcelFeeProcessor_CreatesBackupFolder_WhenAutoBackupEnabled()
        {
            Config.ApplyDefaults();
            Config.AutoBackupBeforeReconcile = true;

            ExpressTool.LoadRules(new[]
            {
                new Express
                {
                    快递公司名称 = "测试网点",
                    Remark = "测试",
                    省份 = "广东",
                    市 = "",
                    区间费用 = new List<区间费用>
                    {
                        new() { 重量区间 = 50m, 首重重量 = 1m, 首重费用 = 5m, 续重重量 = 1m, 续重费用 = 2m }
                    }
                }
            });

            var billDir = Path.Combine(_tempDir, "bills");
            Directory.CreateDirectory(billDir);
            var billFile = Path.Combine(billDir, "test_bill.xlsx");
            using (var pkg = new ExcelPackage())
            {
                var ws = pkg.Workbook.Worksheets.Add("账单");
                ws.Cells[1, 1].Value = "运单号";
                ws.Cells[1, 2].Value = "所属网点";
                ws.Cells[1, 3].Value = "目的省";
                ws.Cells[1, 4].Value = "结算重量";
                ws.Cells[1, 5].Value = "运费结算";
                ws.Cells[2, 1].Value = "BK001";
                ws.Cells[2, 2].Value = "测试网点";
                ws.Cells[2, 3].Value = "广东";
                ws.Cells[2, 4].Value = 2m;
                ws.Cells[2, 5].Value = 15m;
                pkg.SaveAs(new FileInfo(billFile));
            }

            var dbPath = Path.Combine(_tempDir, "bk.db");
            using var db = new ExpressDatabase(dbPath);
            var processor = new ExcelFeeProcessor(db);
            await processor.ProcessExcelFilesAsync(billDir, isBranch: false);

            var backupDirs = Directory.GetDirectories(billDir, "_backup_*");
            Assert.Single(backupDirs);
            Assert.True(File.Exists(Path.Combine(backupDirs[0], "test_bill.xlsx")));
        }
    }
}
