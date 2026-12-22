using System;
using System.IO;
using System.Linq;
using ExpressTools.ExcelFeeChecker;
using OfficeOpenXml;
using Xunit;

namespace ExpressTools.Tests
{
    [Collection("ExpressToolSequential")]
    public class ExpressRateLoaderTests : IDisposable
    {
        private readonly string _tempDir;

        public ExpressRateLoaderTests()
        {
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            _tempDir = Path.Combine(Path.GetTempPath(), "ExpressToolsTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);
        }

        public void Dispose()
        {
            try { if (Directory.Exists(_tempDir)) Directory.Delete(_tempDir, true); } catch { }
        }

        [Fact]
        public void ParseDate_SupportsMultipleFormatsAndOADate()
        {
            Assert.Equal(DateTime.MinValue, ExpressRateLoader.ParseDate(null, isExpiry: false));
            Assert.Equal(DateTime.MaxValue, ExpressRateLoader.ParseDate("", isExpiry: true));

            var expected = new DateTime(2025, 5, 12);
            Assert.Equal(expected, ExpressRateLoader.ParseDate(expected));
            Assert.Equal(expected, ExpressRateLoader.ParseDate(expected.ToOADate()));
            Assert.Equal(expected, ExpressRateLoader.ParseDate("2025-05-12"));
            Assert.Equal(expected, ExpressRateLoader.ParseDate("2025/5/12"));
            Assert.Equal(expected, ExpressRateLoader.ParseDate("2025年5月12日"));
            Assert.Equal(new DateTime(2025, 5, 12, 14, 30, 0), ExpressRateLoader.ParseDate("2025-05-12 14:30:00"));
        }

        [Fact]
        public void ParseSimpleRate_HandlesInfinityZeroAndSorting()
        {
            var intervals = ExpressRateLoader.ParseSimpleRate("[0,1,10,1,3; 3,1,6,1,2]");
            Assert.Equal(2, intervals.Count);
            Assert.Equal(3m, intervals[0].重量区间);
            Assert.Equal(9999m, intervals[1].重量区间);
        }

        [Fact]
        public void ParseSimpleAdditionalRules_ParsesPerTicketAndPerKg()
        {
            var rules = ExpressRateLoader.ParseSimpleAdditionalRules("[0,5,2,F; 5,,1.5,T]");
            Assert.Equal(2, rules.Count);
            Assert.Equal(0m, rules[0].起始重量);
            Assert.Equal(5m, rules[0].结束重量);
            Assert.False(rules[0].按公斤加收);
            Assert.Null(rules[1].结束重量);
            Assert.True(rules[1].按公斤加收);
        }

        [Fact]
        public void LoadRatesFromExcel_DoesNotLeakExpressNoteAcrossSheets_AndHandles7Columns()
        {
            var filePath = Path.Combine(_tempDir, "rates.xlsx");
            using (var pkg = new ExcelPackage())
            {
                var ws1 = pkg.Workbook.Worksheets.Add("SheetA");
                ws1.Cells[1, 1].Value = "快递公司";
                ws1.Cells[1, 7].Value = "资费区间";
                ws1.Cells[2, 1].Value = "申通";
                ws1.Cells[2, 3].Value = "广东省";
                ws1.Cells[2, 7].Value = "[10,1,5,1,2]";

                // 第二行 A 列留空 -> 应继承 SheetA 第一行的 "申通"
                ws1.Cells[3, 3].Value = "浙江省";
                ws1.Cells[3, 7].Value = "[10,1,6,1,2]";

                // 第二个工作表首行 A 列留空 -> 绝不能继承 SheetA 的 "申通"
                var ws2 = pkg.Workbook.Worksheets.Add("SheetB");
                ws2.Cells[1, 1].Value = "快递公司";
                ws2.Cells[1, 7].Value = "资费区间";
                ws2.Cells[2, 3].Value = "江苏省";
                ws2.Cells[2, 7].Value = "[10,1,7,1,2]";

                // 同表重复省份（标准化后同为 广东）应去重
                ws2.Cells[3, 1].Value = "申通";
                ws2.Cells[3, 3].Value = "广东";
                ws2.Cells[3, 7].Value = "[10,1,8,1,2]";

                pkg.SaveAs(new FileInfo(filePath));
            }

            var loaded = ExpressRateLoader.LoadRatesFromExcel(filePath);
            Assert.Equal(2, loaded.Count);
            Assert.Contains(loaded, r => r.快递公司名称 == "申通" && r.省份 == "广东");
            Assert.Contains(loaded, r => r.快递公司名称 == "申通" && r.省份 == "浙江");
            Assert.DoesNotContain(loaded, r => r.省份 == "江苏");
        }
    }
}
