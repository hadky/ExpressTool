using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using OfficeOpenXml;
using xNet.Extensions;

namespace ExpressTools.ExcelFeeChecker
{
    /// <summary>
    /// 快递资费加载类（带消息提示）
    /// </summary>
    public static class ExpressRateLoader
    {
        // 定义消息通知委托
        public delegate void LogMessageDelegate(string message);
        public delegate void ProgressDelegate(int current, int total);

        private static LogMessageDelegate _logMessage = msg => { };
        private static ProgressDelegate _progressUpdate = (current, total) => { };

        /// <summary>
        /// 初始化消息处理器
        /// </summary>
        public static void InitializeHandlers(LogMessageDelegate logHandler, ProgressDelegate progressHandler)
        {
            _logMessage = logHandler ?? (msg => { });
            _progressUpdate = progressHandler ?? ((current, total) => { });
        }

        public static void LoadRatesFromExcel(string filePath)
        {
            try
            {
                _logMessage($"开始加载运费设置文件: {Path.GetFileName(filePath)}");

                var fileInfo = new FileInfo(filePath);
                using var package = new ExcelPackage(fileInfo);

                var kdFreeSet = new List<Express>();
                var worksheetCount = package.Workbook.Worksheets.Count;

                _logMessage($"共找到 {worksheetCount} 个工作表");
                _progressUpdate(0, worksheetCount);

                int processedSheets = 0;
                foreach (var worksheet in package.Workbook.Worksheets)
                {
                    processedSheets++;
                    _logMessage($"正在处理工作表 [{processedSheets}/{worksheetCount}]: {worksheet.Name}");

                    ProcessWorksheet(worksheet, kdFreeSet);
                    _progressUpdate(processedSheets, worksheetCount);
                }

                ExpressTool.KdFreeSet = kdFreeSet;
                _logMessage($"成功加载 {kdFreeSet.Count} 条快递资费数据");
            }
            catch (Exception ex)
            {
                _logMessage($"加载运费设置文件时出错: {ex.Message +"\r\n" + ex.Source}");
                throw new Exception($"加载运费设置文件时出错: {ex.Message}", ex);
            }
        }

        private static void ProcessWorksheet(ExcelWorksheet worksheet, List<Express> kdFreeSet)
        {
            try
            {
                int totalRows = worksheet.Dimension?.Rows ?? 0;
                if (totalRows <= 1)
                {
                    _logMessage($"工作表 {worksheet.Name} 无有效数据");
                    return;
                }

                _logMessage($"正在解析工作表 {worksheet.Name} (共 {totalRows} 行)");
                int processedRows = 0;

                for (var row = 2; row <= totalRows; row++)
                {
                    processedRows++;
                    if (processedRows % 10 == 0) // 每10行更新一次进度
                    {
                        _logMessage($"已处理 {processedRows}/{totalRows - 1} 行数据");
                    }

                    var cells = new List<object>();
                    for (var col = 1; col <= worksheet.Dimension.Columns; col++)
                    {
                        cells.Add(worksheet.Cells[row, col].Value);
                    }

                    if (cells.Count < 7) // 修改为7，因为新增了2个日期字段
                    {
                        _logMessage($"第 {row} 行数据不完整，已跳过");
                        continue;
                    }

                    ProcessWorksheetRow(worksheet, row, cells, kdFreeSet);
                }
            }
            catch (Exception ex)
            {
                _logMessage($"处理工作表 {worksheet.Name} 时出错: {ex.Message}");
                throw;
            }
        }

        private static void ProcessWorksheetRow(ExcelWorksheet worksheet, int row, List<object> cells, List<Express> kdFreeSet)
        {
            try
            {
                // ============= 新增：前置空值检测 =============
                if (cells == null || cells.Count < 5 || cells[1] == null)
                {
                    _logMessage($"第 {row} 行跳过：省份数据列不存在或为空");
                    return;
                }

                var sheetNameParts = worksheet.Name.Split('-');
                var expressNote = sheetNameParts[0].Trim();
                var companyName = sheetNameParts.Length >= 2
                    ? sheetNameParts[1].Trim()
                    : expressNote;

                // 解析日期字段
                DateTime effectiveDate = ParseDate(cells[3]?.ToString(), DateTime.MinValue);
                DateTime expiryDate = ParseDate(cells[4]?.ToString(), DateTime.MaxValue);

                // 验证日期范围有效性
                if (effectiveDate > expiryDate)
                {
                    _logMessage($"第 {row} 行错误：生效日期({effectiveDate:yyyy-MM-dd})不能晚于过期日期({expiryDate:yyyy-MM-dd})");
                    return;
                }

                //这里要加个空行跳过


                foreach (var sf in cells[1].ToString().XSplit())
                {

                   
                    var province = sf.XReplace("省", "");
                      province = province.XReplace("市", "");
                    province = province.XReplace("自治区", "");
                    var city = cells[2]?.ToString().Trim().XReplace("市") ?? "";

                    // 检查规则是否已存在（相同的快递公司+省份+城市+日期范围）
                    if (HasDuplicateRule(kdFreeSet, expressNote, province, city, effectiveDate, expiryDate))
                    {
                        _logMessage($"第 {row} 行跳过：已存在相同{expressNote}-{province}{city}在{effectiveDate:yyyy-MM-dd}至{expiryDate:yyyy-MM-dd}期间的规则");
                        continue;
                    }

                    var express = new Express
                    {
                        快递公司名称 = expressNote,
                        Remark = companyName,
                        区域分组 = cells[0]?.ToString().Trim() ?? "",
                        生效日期 = effectiveDate,
                        过期日期 = expiryDate,
                        省份 = province,
                        市 = city,
                        特殊重量 = cells[5]?.ToString().Trim().ToDecimal(0) ?? 0,
                        特殊重量费用 = cells[6]?.ToString().Trim().ToDecimal(0) ?? 0
                    };

                    ProcessIntervalCharges(cells, express, 7);
                    kdFreeSet.Add(express);

                    _logMessage($"已添加资费规则: {express.快递公司名称}-{express.省份}{express.市} " +
                               $"(有效期: {express.生效日期:yyyy-MM-dd}至{express.过期日期:yyyy-MM-dd})");
                }
            }
            catch (Exception ex)
            {
                _logMessage($"处理第 {row} 行数据时出错: {ex.Message}");
                throw;
            }
        }

        private static bool HasDuplicateRule(List<Express> existingRules,
            string expressName,
            string province,
            string city,
            DateTime effectiveDate,
            DateTime expiryDate)
        {
            // 查找是否有相同快递公司+省份+城市的规则
            var sameLocationRules = existingRules.Where(r =>
                r.快递公司名称 == expressName &&
                r.省份 == province &&
                r.市 == city).ToList();

            // 如果没有找到相同地区的规则，肯定不重复
            if (!sameLocationRules.Any()) return false;

            bool hasDefaultRule = sameLocationRules.Any(r =>
                r.生效日期 == DateTime.MinValue &&
                r.过期日期 == DateTime.MaxValue);

            // 收集所有非默认规则（排除默认规则）
            var nonDefaultRules = sameLocationRules.Where(r =>
                r.生效日期 != DateTime.MinValue || r.过期日期 != DateTime.MaxValue).ToList();

            // 检查新规则与所有非默认规则的日期交叉
            foreach (var rule in nonDefaultRules)
            {
                if (IsDateRangeOverlap(effectiveDate, expiryDate, rule.生效日期, rule.过期日期))
                {
                    return true;
                }
            }

            // 处理与默认规则的关系
            if (hasDefaultRule)
            {
                // 新规则是默认规则，跳过（避免重复添加默认规则）
                if (effectiveDate == DateTime.MinValue && expiryDate == DateTime.MaxValue)
                    return true;

                // 新规则在默认规则范围内且非默认规则，允许（不视为重复）
                if (effectiveDate > DateTime.MinValue && expiryDate < DateTime.MaxValue)
                    return false; // 直接返回false，因为前面已经检查了非默认规则之间的交叉
            }

            // 检查新规则是否与默认规则交叉（如果默认规则存在且新规则不在默认范围内）
            if (hasDefaultRule && !(effectiveDate > DateTime.MinValue && expiryDate < DateTime.MaxValue))
            {
                if (IsDateRangeOverlap(effectiveDate, expiryDate, DateTime.MinValue, DateTime.MaxValue))
                {
                    return true;
                }
            }

            return false;
        }

        // 新增：判断两个日期范围是否重叠的辅助方法
        private static bool IsDateRangeOverlap(DateTime start1, DateTime end1, DateTime start2, DateTime end2)
        {
            return start1 <= end2 && end1 >= start2;
        }

        private static DateTime ParseDate(string dateString, DateTime defaultValue)
        {
            if (string.IsNullOrWhiteSpace(dateString))
                return defaultValue;

            // 扩展日期格式
            string[] formats = {
                "yyyy/MM/dd", "yyyy-MM-dd", "MM/dd/yyyy", "MM-dd-yyyy",
                "yyyy年MM月dd日", "MM月dd日yyyy", "dd/MM/yyyy", "dd-MM-yyyy"
            };

            if (DateTime.TryParseExact(dateString, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime result))
                return result;

            // 尝试宽松解析（处理如 "7/1/2024" 等格式）
            if (DateTime.TryParse(dateString, out result))
                return result;

            return defaultValue;
        }
        private static void ProcessIntervalCharges(List<object> cells, Express express, int startColumn = 5)
        {
            try
            {
                // 每个区间规则占5列（重量区间、首重重量、首重费用、续重重量、续重费用）
                for (var cellIndex = startColumn; cellIndex < cells.Count; cellIndex += 5)
                {
                    if (cellIndex + 4 >= cells.Count) break;

                    var weightRange = cells[cellIndex]?.ToString().Trim().ToDecimal(0) ?? 0;
                    if (weightRange == 0) weightRange = 999;

                    express.区间费用.Add(new 区间费用
                    {
                        重量区间 = weightRange,
                        首重重量 = cells[cellIndex + 1]?.ToString().Trim().ToDecimal(0) ?? 0,
                        首重费用 = cells[cellIndex + 2]?.ToString().Trim().ToDecimal(0) ?? 0,
                        续重重量 = cells[cellIndex + 3]?.ToString().Trim().ToDecimal(0) ?? 0,
                        续重费用 = cells[cellIndex + 4]?.ToString().Trim().ToDecimal(0) ?? 0
                    });

                    _logMessage($"添加重量区间: {weightRange}kg, " +
                               $"首重 {express.区间费用.Last().首重重量}kg/{express.区间费用.Last().首重费用}元");

                    if (weightRange == 999) break;
                }
            }
            catch (Exception ex)
            {
                _logMessage($"处理区间费用时出错: {ex.Message}");
                throw;
            }
        }
    }
}