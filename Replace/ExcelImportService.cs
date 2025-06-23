using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using OfficeOpenXml;

namespace ExpressTools
{
    public class ExcelImportService
    {
        // 添加进度报告委托
        public delegate void ProgressHandler(int processed, int total, string currentSheet);

        public event ProgressHandler ProgressChanged;
        private readonly ExpressDatabase _db;

        // 定义表格类型
        private enum SheetType
        {
            Unknown,
            Bill,       // 快递账单表
            Query,      // 快递查询表
            Outbound,   // 出库记录表
            Mixed       // 混合类型表
        }
        // 定义每种表格类型的特征列
        private readonly Dictionary<SheetType, List<string>> _sheetTypeSignatures = new()
        {
            [SheetType.Bill] = new List<string> { "运费结算", "应收金额", "结算重量", "面单网点", "所属网点", "营销公司" },
            [SheetType.Query] = new List<string> { "物流状态", "当前状态",  "最新时间","最新至今", "时效" },
            [SheetType.Outbound] = new List<string> { "出库日期", "商品信息", }
        };


        // 定义每种表格类型需要更新的字段集合
        // Key: 表格类型(SheetType枚举)
        // Value: 该类型表格中需要更新的字段名列表
        private readonly Dictionary<SheetType, List<string>> _updateFieldsByType = new()
        {
            // 快递账单表需要更新的字段（财务相关字段）
            [SheetType.Bill] = new List<string> {
                "ChargeableAmount",    // 账单金额/应收金额
                "ChargeableWeight",    // 计费重量/结算重量/账单重量
                "DeliveryTime",       // 送达时间/签收时间
                "BranchName",        // 网点名称/发货网点
                "ToProvince",         // 收件省份/目的地省
                "ToCity",             // 收件城市/目的地市
            },

            // 快递查询表需要更新的字段（物流状态相关字段）
            [SheetType.Query] = new List<string> {
                "Status",             // 物流状态/当前状态
                "DeliveryTime",       // 送达时间/签收时间
                "OrderStatus",        // 订单状态/退件状态
                "ExpressCompany",    //快递公司
            },

            // 出库记录表需要更新的字段（发货信息相关字段）
            [SheetType.Outbound] = new List<string> {
                "From",               // 发件人/寄件人
                "ProductInfo",        // 商品信息/商品名称
                "BranchName",        // 网点名称/发货网点
                "CreateTime",        // 揽收时间/出库日期
                "Weight",            // 重量/实际重量
                "ToProvince",         // 收件省份/目的地省
                "ToCity",             // 收件城市/目的地市
                "ToAddress"           // 收件详细地址
            } 
        };

        // 定义可能的列名映射
        private readonly Dictionary<string, List<string>> _columnAliases = new()
        {
            ["ExpressNumId"] = new List<string> { "快递单号", "运单号", "单号", "快递编号" },
            ["ExpressCompany"] = new List<string> { "快递公司", "物流公司", "承运商" },
            ["From"] = new List<string> { "发件人", "寄件人", "发货人", "寄方" },
            ["ProductInfo"] = new List<string> { "商品信息", "商品名称" },
            ["BranchName"] = new List<string> { "发货网点", "始发网点", "收件网点", "快递公司", "所属网点", "物流公司", "营销公司" },
            ["Weight"] = new List<string> { "重量", "实际重量", "线上重量", "重量(kg)" },
            ["VolumetricWeight"] = new List<string> { "体积重量", "体积重", "材积重量" },
            ["ChargeableWeight"] = new List<string> { "总部结算重量","计费重量", "收费重量", "结算重量" },
            ["ChargeableAmount"] = new List<string> { "运费结算","账单金额", "应收金额", "运费合计","费用", "账单运费" },
            ["CalculatedFee"] = new List<string> { "核对金额", "计算金额", "核价金额" },
            ["Status"] = new List<string> { "物流状态", "当前状态", "快递状态" },
            ["OrderStatus"] = new List<string> { "订单状态", "状态", "退货", "退件" },
            ["DeliveryTime"] = new List<string> { "送达时间", "签收时间", "完成时间" ,"最新时间", },
            ["ToProvince"] = new List<string> { "省份", "收件省份", "省", "目的地省" },
            ["ToCity"] = new List<string> { "城市", "收件城市", "市", "目的地市" },
            ["ToAddress"] = new List<string> { "详细地址", "地址", "收件地址", "完整地址" },
            ["CreateTime"] = new List<string> { "揽收时间","创建时间", "出库日期", "生成时间" } 
        };

        public ExcelImportService(ExpressDatabase db)
        {
            _db = db;
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
        }


        public ImportResult ImportFromExcel(string filePath, bool updateExisting = true,
            CancellationToken cancellationToken = default)
        {
            var result = new ImportResult();

            try
            {
                using (var package = new ExcelPackage(new FileInfo(filePath)))
                {
                    var worksheets = package.Workbook.Worksheets;
                    var totalRows = worksheets.Sum(ws => ws.Dimension?.Rows - 1 ?? 0);
                    var processedRows = 0;

                    foreach (var worksheet in worksheets)
                    {
                        cancellationToken.ThrowIfCancellationRequested();

                        if (worksheet.Dimension == null)
                        {
                            result.SkippedSheets++;
                            continue;
                        }

                        // 识别表格类型 

                        // 使用示例（修改原调用处）：
                        var (sheetType, confidence) = DetectSheetTypeWithConfidence(worksheet);
                        if (confidence < 0.2)
                        {
                            continue;
                        }

                        if (sheetType == SheetType.Unknown)
                        {
                            result.SkippedSheets++;
                            continue;
                        }

                        var columnMapping = GetColumnMapping(worksheet);
                        if (!columnMapping.ContainsKey("ExpressNumId"))
                        {
                            result.SkippedSheets++;
                            continue;
                        }

                        var rowCount = worksheet.Dimension.Rows;
                        for (var row = 2; row <= rowCount; row++)
                        {
                            try
                            {
                                cancellationToken.ThrowIfCancellationRequested();
                                ProgressChanged?.Invoke(processedRows, totalRows, worksheet.Name);

                                var expressNum = worksheet.Cells[row, columnMapping["ExpressNumId"]].Text.Trim();
                                if (string.IsNullOrEmpty(expressNum))
                                {
                                    result.SkippedRows++;
                                    continue;
                                }

                                var existing = _db.GetExpressInfo(expressNum);
                                if (existing != null && !updateExisting)
                                {
                                    result.Skipped++;
                                    continue;
                                }

                                // 根据表格类型创建或更新记录
                                var excelData = existing ?? new ExpressInfo { ExpressNumId = expressNum };
                                UpdateDataBySheetType(excelData, worksheet, row, columnMapping, sheetType);

                                if (existing != null)
                                {
                                    _db.UpdateExistingInfo(excelData);
                                    result.Updated++;
                                }
                                else
                                {
                                    _db.AddExpressInfo(excelData);
                                    result.Added++;
                                }
                            }
                            catch (Exception ex)
                            {
                                result.Failed++;
                                result.ErrorDetails.Add($"工作表 '{worksheet.Name}' 行 {row} 处理失败: {ex.Message}");
                            }
                            finally
                            {
                                processedRows++;
                            }
                        }
                    }
                }

                result.Success = true;
                result.Message = GenerateResultMessage(result);
            }
            catch (OperationCanceledException)
            {
                result.Message = "导入操作已取消";
            }
            catch (Exception ex)
            {
                result.Message = $"导入失败: {ex.Message}";
            }

            return result;
        }
        private string GenerateResultMessage(ImportResult result)
        {
            var message = $"导入完成: 新增 {result.Added} 条, 更新 {result.Updated} 条, " +
                          $"跳过 {result.Skipped} 条(已存在), {result.SkippedRows} 条(无单号), " +
                          $"{result.SkippedSheets} 个工作表(无单号列或类型未知), 失败 {result.Failed} 条";

            if (result.Failed > 0 && result.ErrorDetails.Any())
            {
                message += $"\n\n前5个错误:\n{string.Join("\n", result.ErrorDetails.Take(5))}";
            }

            return message;
        }

        /// <summary>
        /// 智能识别Excel工作表的业务类型（基于加权特征匹配）
        /// </summary>
        /// <param name="worksheet">Excel工作表对象</param>
        /// <returns>识别出的表格类型及置信度</returns>
        private (SheetType Type, double Confidence) DetectSheetTypeWithConfidence(ExcelWorksheet worksheet)
        {
            // 1. 提取表头行所有列标题（转换为小写方便匹配）
            var headers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int col = 1; col <= worksheet.Dimension.Columns; col++)
            {
                headers.Add(worksheet.Cells[1, col].Text.Trim());
            }

            // 2. 计算所有类型的匹配得分
            var typeScores = _sheetTypeSignatures.ToDictionary(
                kv => kv.Key,
                kv => CalculateMatchScore(headers, kv.Value)
            );

            // 3. 找到最佳和次优匹配
            var ordered = typeScores.OrderByDescending(x => x.Value).ToList();
            var best = ordered[0];
            var secondBest = ordered.Count > 1 ? ordered[1] : new KeyValuePair<SheetType, double>(SheetType.Unknown, 0);

            // 4. 置信度计算
            double confidence = best.Value / (_sheetTypeSignatures.TryGetValue(best.Key, out var sig) && sig.Count > 0 ? sig.Count : 1);

            // 5. 判断类型
            if (best.Value < 1)
                return (SheetType.Unknown, 0);

            if (secondBest.Value == 0 || best.Value > secondBest.Value * 1.5)
                return (best.Key, confidence);

            // 混合类型，置信度按最大特征数归一化
            double maxSignatureCount = _sheetTypeSignatures.Values.Max(x => x.Count);
            return (SheetType.Mixed, best.Value / (maxSignatureCount > 0 ? maxSignatureCount : 1));
        }


        /// <summary>
        /// 计算表头与特征列的匹配度得分
        /// </summary>
        /// <param name="headers">实际表头集合</param>
        /// <param name="signatures">特征列集合</param>
        /// <returns>
        /// 匹配得分规则：
        /// - 完全匹配：+1分
        /// - 包含匹配：+0.7分
        /// - 关键特征匹配：额外+0.5分（如账单表的"金额"类字段）
        /// </returns>
        private double CalculateMatchScore(HashSet<string> headers, List<string> signatures)
        {
            double score = 0;
            foreach (var signature in signatures)
            {
                if (headers.Contains(signature))
                {
                    score += 1; // 完全匹配
                }
                else if (headers.Any(h => h.Contains(signature)))
                {
                    score += 0.7; // 部分包含
                } 
            }
            return score;
        }

        
    // 根据表格类型更新相应字段
    private void UpdateDataBySheetType(ExpressInfo data, ExcelWorksheet ws, int row,
            Dictionary<string, int> mapping, SheetType sheetType)
        {
            if (sheetType == SheetType.Mixed || sheetType == SheetType.Unknown)
            {
                // 混合类型或未知类型表，更新所有字段
                UpdateAllFields(data, ws, row, mapping);
                return;
            }

            // 只更新该类型对应的字段
            foreach (var field in _updateFieldsByType[sheetType])
            {
                if (!mapping.ContainsKey(field)) continue;

                switch (field)
                {
                    case "Weight":
                    case "VolumetricWeight":
                    case "ChargeableWeight":
                    case "ChargeableAmount":
                    case "CalculatedFee":
                        var decimalValue = GetMappedDecimalValue(ws, row, mapping, field);
                        typeof(ExpressInfo).GetProperty(field)?.SetValue(data, decimalValue);
                        break;
                    case "CreateTime":
                    case "DeliveryTime":
                        var dateValue = GetMappedDateTimeValue(ws, row, mapping, field);
                        typeof(ExpressInfo).GetProperty(field)?.SetValue(data, dateValue);
                        break;
                    default:
                        var stringValue = GetMappedCellValue(ws, row, mapping, field);
                        typeof(ExpressInfo).GetProperty(field)?.SetValue(data, stringValue);
                        break;
                }
            }
        }

        // 更新所有字段（用于混合类型或未知类型表）
        private void UpdateAllFields(ExpressInfo data, ExcelWorksheet ws, int row,
            Dictionary<string, int> mapping)
        {
            foreach (var field in mapping)
            {
                var fieldName = field.Key;
                switch (fieldName)
                {
                    case "Weight":
                    case "VolumetricWeight":
                    case "ChargeableWeight":
                    case "ChargeableAmount":
                    case "CalculatedFee":
                        var decimalValue = GetMappedDecimalValue(ws, row, mapping, fieldName);
                        typeof(ExpressInfo).GetProperty(fieldName)?.SetValue(data, decimalValue);
                        break;
                    case "CreateTime":
                    case "DeliveryTime":
                        var dateValue = GetMappedDateTimeValue(ws, row, mapping, fieldName);
                        typeof(ExpressInfo).GetProperty(fieldName)?.SetValue(data, dateValue);
                        break;
                    default:
                        var stringValue = GetMappedCellValue(ws, row, mapping, fieldName);
                        typeof(ExpressInfo).GetProperty(fieldName)?.SetValue(data, stringValue);
                        break;
                }
            }
        }

      
        public class ImportResult
        {
            public bool Success { get; set; }
            public string Message { get; set; }
            public int Added { get; set; }
            public int Updated { get; set; }
            public int Skipped { get; set; } // 已存在且不更新的记录
            public int SkippedRows { get; set; } // 无单号跳过的行
            public int SkippedSheets { get; set; } // 无单号列跳过的表
            public int Failed { get; set; }
            public List<string> ErrorDetails { get; } = new();
        }

        private Dictionary<string, int> GetColumnMapping(ExcelWorksheet worksheet)
        {
            var mapping = new Dictionary<string, int>();
            var colCount = worksheet.Dimension.Columns;

            // 读取第一行作为标题行
            for (var col = 1; col <= colCount; col++)
            {
                var header = worksheet.Cells[1, col].Text.Trim();
                if (string.IsNullOrEmpty(header))
                    continue;

                // 检查每个可能的字段是否有匹配的列名
                foreach (var field in _columnAliases)
                    if (field.Value.Any(alias => header.Equals(alias, StringComparison.OrdinalIgnoreCase)))
                    {
                        mapping[field.Key] = col;
                        break;
                    }
            }

            return mapping;
        }

        private string GetMappedCellValue(ExcelWorksheet ws, int row, Dictionary<string, int> mapping, string fieldName)
        {
            if (mapping.TryGetValue(fieldName, out var col)) return ws.Cells[row, col].Text.Trim();
            return null;
        }

        private decimal GetMappedDecimalValue(ExcelWorksheet ws, int row, Dictionary<string, int> mapping,
            string fieldName)
        {
            var value = GetMappedCellValue(ws, row, mapping, fieldName);
            if (decimal.TryParse(value, out var result)) return result;
            return 0m;
        }

        private DateTime? GetMappedDateTimeValue(ExcelWorksheet ws, int row, Dictionary<string, int> mapping,
            string fieldName)
        {
            if (mapping.TryGetValue(fieldName, out var col)) return ws.Cells[row, col].GetValue<DateTime?>();
            return null;
        }
    }
}