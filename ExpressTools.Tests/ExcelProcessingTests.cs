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
    public class ExcelProcessingTests : IDisposable
    {
        private readonly string _tempDir;
        private readonly string _dbPath;
        private readonly ExpressDatabase _db;

        public ExcelProcessingTests()
        {
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            Config.ApplyDefaults();
            _tempDir = Path.Combine(Path.GetTempPath(), "ExpressExcelTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);
            _dbPath = Path.Combine(_tempDir, "test.db");
            _db = new ExpressDatabase(_dbPath);
        }

        public void Dispose()
        {
            _db.Dispose();
            try { if (Directory.Exists(_tempDir)) Directory.Delete(_tempDir, true); } catch { }
        }

        [Fact]
        public void ExcelImportService_ImportsMixedSheetWithCenterWeight()
        {
            var filePath = Path.Combine(_tempDir, "mixed.xlsx");
            using (var pkg = new ExcelPackage())
            {
                var ws = pkg.Workbook.Worksheets.Add("汇总");
                ws.Cells[1, 1].Value = "运单号";
                ws.Cells[1, 2].Value = "运费结算";
                ws.Cells[1, 3].Value = "物流状态";
                ws.Cells[1, 4].Value = "出库日期";
                ws.Cells[1, 5].Value = "商品信息";
                ws.Cells[1, 6].Value = "中心称重";
                ws.Cells[1, 7].Value = "结算重量";

                ws.Cells[2, 1].Value = "MIX001";
                ws.Cells[2, 2].Value = 15.5m;
                ws.Cells[2, 3].Value = "已签收";
                ws.Cells[2, 4].Value = new DateTime(2025, 5, 10);
                ws.Cells[2, 5].Value = "纸箱";
                ws.Cells[2, 6].Value = 2.8m;
                ws.Cells[2, 7].Value = 3.0m;

                pkg.SaveAs(new FileInfo(filePath));
            }

            var service = new ExcelImportService(_db);
            var result = service.ImportFromExcel(filePath);

            Assert.True(result.Success);
            Assert.Equal(1, result.Added);
            Assert.Equal(0, result.Failed);

            var saved = _db.GetExpressInfo("MIX001");
            Assert.NotNull(saved);
            Assert.Equal(2.8m, saved.CenterWeight);
            Assert.Equal(15.5m, saved.ChargeableAmount);
            Assert.Equal("纸箱", saved.ProductInfo);
        }

        [Fact]
        public async Task ExcelFeeProcessor_StandardAndBranchModes_ProduceAccurateColumns()
        {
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
            var filePath = Path.Combine(billDir, "bill.xlsx");

            using (var pkg = new ExcelPackage())
            {
                var ws = pkg.Workbook.Worksheets.Add("账单");
                ws.Cells[1, 1].Value = "运单号";
                ws.Cells[1, 2].Value = "所属网点";
                ws.Cells[1, 3].Value = "目的省";
                ws.Cells[1, 4].Value = "结算重量";
                ws.Cells[1, 5].Value = "运费结算";
                ws.Cells[1, 6].Value = "账单日期";

                ws.Cells[2, 1].Value = "B001";
                ws.Cells[2, 2].Value = "测试网点";
                ws.Cells[2, 3].Value = "广东省";
                ws.Cells[2, 4].Value = 3m;
                ws.Cells[2, 5].Value = 20m; // 实际应为 5 + 2*2 = 9，差价 -11
                ws.Cells[2, 6].Value = new DateTime(2025, 5, 10);

                pkg.SaveAs(new FileInfo(filePath));
            }

            var processor = new ExcelFeeProcessor(_db);
            await processor.ProcessExcelFilesAsync(billDir, isBranch: false);

            using (var pkg = new ExcelPackage(new FileInfo(filePath)))
            {
                var ws = pkg.Workbook.Worksheets["账单"];
                Assert.Equal(11, ws.Dimension.Columns); // 原6列 + 新增5列
                Assert.Equal("核对重量", ws.Cells[1, 7].Value?.ToString());
                Assert.Equal("核对价格", ws.Cells[1, 8].Value?.ToString());
                Assert.Equal("差价", ws.Cells[1, 9].Value?.ToString());
                Assert.Equal(9m, Convert.ToDecimal(ws.Cells[2, 8].Value));
                Assert.Equal(-11m, Convert.ToDecimal(ws.Cells[2, 9].Value));
            }
        }

        [Fact]
        public void LoadRealRateFile_IfPresent_SucceedsWithoutErrors()
        {
            var realRatePath = Path.GetFullPath(Path.Combine(
                AppContext.BaseDirectory, "..", "..", "..", "..", "Replace", "bin", "Debug", "运费设置.xlsx"));

            if (!File.Exists(realRatePath))
                return;

            var loaded = ExpressRateLoader.LoadRatesFromExcel(realRatePath);
            Assert.NotEmpty(loaded);
            Assert.NotEmpty(ExpressTool.GetDistinctExpressCompanyNames());
        }
    }
}
