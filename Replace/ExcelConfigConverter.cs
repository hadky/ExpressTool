using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OfficeOpenXml;

namespace ExpressTools.ExcelFeeChecker
{
    /// <summary>
    /// 旧版Excel配置文件转换工具（自动检测并升级为新版格式）
    /// </summary>
    internal static class ExcelConfigConverter
    {
        /// <summary>
        /// 检测是否为旧版格式（旧版特征：无A列快递公司，工作表名含"-"分隔符）
        /// </summary>
        public static bool IsOldFormat(string filePath)
        {
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            using var package = new ExcelPackage(new FileInfo(filePath));
            if (package.Workbook.Worksheets.Count == 0) return false;

            // 旧版特征1：第一个工作表的A1单元格不是"快递公司"（新版表头）
            var firstSheet = package.Workbook.Worksheets[0];
            var a1Value = firstSheet.Cells[1, 1]?.Value?.ToString()?.Trim() ?? "";
            if (a1Value == "快递公司") return false;

            // 旧版特征2：工作表名包含"-"（旧版格式："快递备注-公司名称"）
            return package.Workbook.Worksheets.Any(s => s.Name.Contains("-"));
        }

        /// <summary>
        /// 将旧版Excel转换为新版格式，并保存为新文件
        /// </summary>
        public static string ConvertToNewFormat(string oldFilePath, ExpressRateLoader.LogMessageDelegate log)
        {
            try
            {
                log?.Invoke("检测到旧版配置文件，自动启动升级...");
                ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

                // 1. 创建新版文件路径（在原文件名后加 "_new"）
                var dir = Path.GetDirectoryName(oldFilePath) ?? AppContext.BaseDirectory;
                var fileName = Path.GetFileNameWithoutExtension(oldFilePath);
                var ext = Path.GetExtension(oldFilePath);
                var newFilePath = Path.Combine(dir, $"{fileName}_new{ext}");

                using var oldPackage = new ExcelPackage(new FileInfo(oldFilePath));
                using var newPackage = new ExcelPackage();

                // 2. 遍历旧版所有工作表
                foreach (var oldSheet in oldPackage.Workbook.Worksheets)
                {
                    log?.Invoke($"正在转换工作表：{oldSheet.Name}");
                    var newSheet = newPackage.Workbook.Worksheets.Add(oldSheet.Name);

                    // 3. 写入新版表头
                    newSheet.Cells[1, 1].Value = "快递公司";       // A列
                    newSheet.Cells[1, 2].Value = "区域分组";       // B列
                    newSheet.Cells[1, 3].Value = "省份";           // C列
                    newSheet.Cells[1, 4].Value = "城市";           // D列
                    newSheet.Cells[1, 5].Value = "生效日期";       // E列
                    newSheet.Cells[1, 6].Value = "过期日期";       // F列
                    newSheet.Cells[1, 7].Value = "资费区间";       // G列
                    newSheet.Cells[1, 8].Value = "加收规则";       // H列
                    newSheet.Cells[1, 9].Value = "备注";           // I列
                    newSheet.Cells[1, 1, 1, 9].Style.Font.Bold = true;

                    // 4. 处理旧版数据行
                    var oldDim = oldSheet.Dimension;
                    if (oldDim == null || oldDim.Rows < 2)
                    {
                        log?.Invoke($"工作表 {oldSheet.Name} 无数据，已跳过");
                        continue;
                    }

                    int newRow = 2;
                    for (int oldRow = 2; oldRow <= oldDim.Rows; oldRow++)
                    {
                        var newData = ConvertOldRow(oldSheet, oldRow, log);
                        if (newData == null) continue;

                        // 写入新版行数据
                        newSheet.Cells[newRow, 1].Value = newData.Express;
                        newSheet.Cells[newRow, 2].Value = newData.RegionGroup;
                        newSheet.Cells[newRow, 3].Value = newData.Province;
                        newSheet.Cells[newRow, 4].Value = newData.City;
                        newSheet.Cells[newRow, 5].Value = newData.EffectiveDate;
                        newSheet.Cells[newRow, 6].Value = newData.ExpiryDate;
                        newSheet.Cells[newRow, 7].Value = newData.RateText;
                        newSheet.Cells[newRow, 8].Value = newData.AdditionalText;
                        newSheet.Cells[newRow, 9].Value = newData.Remark;
                        newRow++;
                    }
                    newSheet.Cells.AutoFitColumns();
                }

                // 5. 保存新版文件
                newPackage.SaveAs(new FileInfo(newFilePath));
                log?.Invoke($"升级完成！新版文件已保存至：{newFilePath}");
                return newFilePath;
            }
            catch (Exception ex)
            {
                log?.Invoke($"配置文件升级失败：{ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// 转换旧版单行数据为新版格式
        /// </summary>
        private static NewRowData ConvertOldRow(ExcelWorksheet oldSheet, int oldRow, ExpressRateLoader.LogMessageDelegate log)
        {
            try
            {
                // 1. 解析工作表名（支持 | 分隔多快递）
                var sheetParts = oldSheet.Name.Split('-');
                var expressPart = sheetParts.Length > 0 ? sheetParts[0].Trim() : "未知快递";
                var expressNames = expressPart.Split('|').Select(e => e.Trim()).Where(e => !string.IsNullOrWhiteSpace(e)).ToList();
                var express = string.Join("|", expressNames); // A列：多快递保留 | 分隔

                // 2. 解析区域分组、省份、城市（保留原始清理逻辑）
                var regionGroup = oldSheet.Cells[oldRow, 1]?.Value?.ToString().Trim() ?? ""; // 旧A列→B列
                var province = oldSheet.Cells[oldRow, 2]?.Value?.ToString().Trim() ?? "";     // 旧B列→C列
                var city = oldSheet.Cells[oldRow, 3]?.Value?.ToString().Trim() ?? "";         // 旧C列→D列
                province = province.Replace("省", "").Replace("市", "").Replace("自治区", ""); // 省份清理
                city = city.Replace("市", "");                                                // 城市清理

                // 3. 日期字段（匹配原始代码默认值）
                var effectiveDate = DateTime.MinValue.ToString("yyyy-MM-dd"); // E列：默认最小日期
                var expiryDate = DateTime.MaxValue.ToString("yyyy-MM-dd");   // F列：默认最大日期

                // 4. 解析旧版资费区间（每5列一组，旧D列后→G列简化格式）
                var intervals = new List<string>();
                for (int col = 4; ; col += 5) // 从旧D列（索引4）开始
                {
                    var maxWeight = oldSheet.Cells[oldRow, col]?.Value?.ToString().Trim() ?? "0";
                    if (string.IsNullOrWhiteSpace(maxWeight)) break;

                    var firstWeight = oldSheet.Cells[oldRow, col + 1]?.Value?.ToString().Trim() ?? "0";
                    var firstFee = oldSheet.Cells[oldRow, col + 2]?.Value?.ToString().Trim() ?? "0";
                    var addWeight = oldSheet.Cells[oldRow, col + 3]?.Value?.ToString().Trim() ?? "0";
                    var addFee = oldSheet.Cells[oldRow, col + 4]?.Value?.ToString().Trim() ?? "0";
                    intervals.Add($"{maxWeight},{firstWeight},{firstFee},{addWeight},{addFee}");
                }

                if (!intervals.Any())
                {
                    log?.Invoke($"旧版第 {oldRow} 行无资费区间，已跳过");
                    return null;
                }

                // 5. 加收规则（假设旧版H列为JSON格式→新版H列保留）
                var additionalText = oldSheet.Cells[oldRow, 8]?.Value?.ToString().Trim() ?? ""; // 旧H列→新版H列

                return new NewRowData
                {
                    Express = express,                  // A列：多快递保留 | 分隔
                    RegionGroup = regionGroup,          // B列：区域分组
                    Province = province,                // C列：清理后的省份
                    City = city,                        // D列：清理后的城市
                    EffectiveDate = effectiveDate,      // E列：默认最小日期
                    ExpiryDate = expiryDate,            // F列：默认最大日期
                    RateText = $"[{string.Join("; ", intervals)}]", // G列：简化资费区间
                    AdditionalText = additionalText,    // H列：加收规则（JSON或简化格式）
                    Remark = $"转换自旧版工作表 {oldSheet.Name} 第 {oldRow} 行"
                };
            }
            catch (Exception ex)
            {
                log?.Invoke($"旧版第 {oldRow} 行转换失败：{ex.Message}");
                return null;
            }
        }
        /// <summary>
        /// 新版行数据临时存储类
        /// </summary>
        private class NewRowData
        {
            public string Express { get; set; }
            public string RegionGroup { get; set; }
            public string Province { get; set; }
            public string City { get; set; }
            public string EffectiveDate { get; set; }
            public string ExpiryDate { get; set; }
            public string RateText { get; set; }
            public string AdditionalText { get; set; }
            public string Remark { get; set; }
        }
    }
}