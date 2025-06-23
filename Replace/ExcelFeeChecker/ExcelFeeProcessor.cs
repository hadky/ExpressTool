using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using OfficeOpenXml;
using OfficeOpenXml.Style;
using TyLib;
using xNet.Extensions;
using xNet.Helper;

namespace ExpressTools.ExcelFeeChecker
{



    /// <summary>
    /// Excel 费用处理器 - 完整线程安全实现
    /// 处理Excel文件并核对快递费用，支持多线程处理和UI进度更新
    /// </summary>
    public class ExcelFeeProcessor
    {


        // 定义处理过程中的回调委托
        public delegate void LogMessageDelegate(string message);
        public delegate void ProgressUpdateDelegate(int processed, int total);
        public delegate bool ShouldCancelDelegate();

        private readonly LogMessageDelegate _logMessage;
        private readonly ProgressUpdateDelegate _progressUpdate;
        private readonly ShouldCancelDelegate _shouldCancel;
        public ExcelFeeProcessor(
            LogMessageDelegate logMessage = null,
            ProgressUpdateDelegate progressUpdate = null,
            ShouldCancelDelegate shouldCancel = null)
        {
            _logMessage = logMessage ?? (msg => { });
            _progressUpdate = progressUpdate ?? ((p, t) => { });
            _shouldCancel = shouldCancel ?? (() => false);
        }

        public void ProcessExcelFiles(string folderPath)
        {
            try
            {
                var file = new TyFile();
                var catalog = new DirectoryInfo(folderPath);

                // 1. 处理所有 .xls 文件（老格式），先转为 .xlsx
                var xlsFilenames = Eppplushelpr.RetrieveFiles(file, catalog, ".xls");
                Eppplushelpr.ConvertXlsToXlsx(xlsFilenames);
                var totalFiles = xlsFilenames.Count;

                _progressUpdate(0, totalFiles);
                _logMessage($"开始处理，共发现 {totalFiles} 个文件");

                // 2. 处理所有 .xlsx 文件
                var xlsxFilenames = Eppplushelpr.RetrieveFiles(file, catalog, ".xlsx");
                var processedFiles = 0;

                foreach (var filename in xlsxFilenames)
                {
                    if (_shouldCancel())
                    {
                        _logMessage("处理已被用户取消");
                        return;
                    }
                    _logMessage($"[{processedFiles + 1}/{totalFiles}] 正在处理 {filename}");
                    var inputFile = new FileInfo(filename);
                    if (inputFile.Extension != ".xlsx")
                    {
                        processedFiles++;
                        continue;
                    }
                    ProcessSingleFile(inputFile, filename);
                    _logMessage($" {filename}处理完成\r\n\r\n");
                    processedFiles++;

                    _progressUpdate(processedFiles, totalFiles);
                }

                _logMessage("所有文件处理完成");
            }
            catch (Exception ex)
            {
                _logMessage($"处理过程中发生错误: {ex.Message}");
            }
        } 

        private void ProcessSingleFile(FileInfo inputFile, string filename)
        {
            try
            {
                using (var package = new ExcelPackage(inputFile))
                {
                    // 跳过空工作簿
                    if (package.Workbook.Worksheets.Count == 0)
                    {
                        _logMessage($"跳过 {filename} - 没有工作簿");
                        return;
                    }

                    // 逐个处理每个工作表
                    foreach (var sheet in package.Workbook.Worksheets)
                    {
                        if (_shouldCancel()) return;

                        _logMessage($"处理工作表: {sheet.Name}");

                        var targetStrings = new List<string> { "拦截", "批货", "退改件", "追责", "退改", "退货" };
                        var containsTargetGroup = targetStrings.Any(target => sheet.Name.Contains(target));
                        if (containsTargetGroup)
                        {
                            _logMessage($"跳过退货表价格计算: {sheet.Name}\r\n");
                            continue;
                        }

                        ProcessKdWorksheet(sheet, filename);
                        _logMessage($"处理工作表完成: {sheet.Name}\r\n");
                    }

                    // 保存修改后的 Excel 文件
                    package.Save();
                    _logMessage($"已保存 {filename}");
                }
            }
            catch (InvalidDataException ex)
            {
                _logMessage($"文件 {filename} 格式错误或加密: {ex.Message}");
            }
            catch (IOException ex) when (ex.Message.Contains("正由另一进程使用"))
            {
                _logMessage($"文件 {filename} 正由另一进程使用");
            }
            catch (Exception ex)
            {
                _logMessage($"处理 {filename} 时发生错误: {ex.Message}");
            }
        }

        /// <summary>
        ///     处理单个工作表，完成数据核对和结果写入
        /// </summary>
        private void  ProcessKdWorksheet(ExcelWorksheet worksheet, string filename)
        {
            var newRows = new List<object[]>();
            var headRow = Eppplushelpr.ReadHeaderRow(worksheet);
            var targetStrings = new List<string> { "逆向目的地", "退改", "拦截" };

            var containsTargetGroup = headRow.Any(header => targetStrings.Any(target => header.Contains(target)));
            if (containsTargetGroup)
            {
                _logMessage($"跳过退货表: {worksheet.Name}");
                return;
            }

            var headIndices = FindHeaderIndices(headRow);
            var errorMessage = string.Empty;
            if (!IsHeaderValid(headIndices, out errorMessage))
            {
                _logMessage($"{filename} - {worksheet.Name} 表头不全: {errorMessage}");
                return;
            }

            // 处理每一行数据
            for (var rowNumber = 1; rowNumber <= worksheet.Dimension.Rows; rowNumber++)
            {
                if (_shouldCancel()) return;

                var oldCells = Eppplushelpr.ReadRowData(worksheet, rowNumber);
                if (oldCells.Count < headRow.Count) continue;

                if (rowNumber == 1)
                {
                    var newrows = new List<object>(oldCells)
                    {
                        "核对重量",
                        "核对价格",
                        "差价",
                        "提示",
                        "运算方法",
                        "最优快递",
                        "最优价格"
                    };
                    newRows.Add(newrows.ToArray());
                    continue;
                }

                var newRowData = ProcessDataRow(oldCells, headIndices); //处理其它行
                if (newRowData != null) newRows.Add(newRowData);
            }

            _logMessage($"工作表 {worksheet.Name} 处理完成，共 {newRows.Count} 行");

            Eppplushelpr.WriteNewDataToWorksheet(worksheet, newRows);
            Eppplushelpr.StyleWorksheet(worksheet, newRows, headIndices);
        }
        /// <summary>
        ///     查找表头中各关键字段的列索引（支持多级匹配和权重优先级）
        ///     返回顺序：0-单号, 1-重量, 2-金额, 3-网点, 4-目的地, 5-城市, 6-体积重, 7-称重
        /// </summary>
        private int[] FindHeaderIndices(List<string> headRow)
        {
            // 索引顺序：单号,重量,金额,网点,目的地,城市,体积重,称重,发货时间
            var headIndices = new int[9];

            // 定义匹配规则（按优先级排序）
            var matchRules = new Dictionary<int, (string[] Keywords, int Weight)>
            {
                [0] = (new[] { "电子面单号", "运单号", "物流单号", "快递单号", "单号" }, 100),
                [1] = (new[] { "计费重量", "结算重量", "重量" }, 100),
                [2] = (new[] { "运费", "金额", "邮资", "费用", "结算金额" }, 100),
                [3] = (new[] { "发货网点", "始发网点", "收件网点", "快递公司", "所属网点", "物流公司", "营销公司" }, 80),
                [4] = (new[] { "目的省", "收件省", "目的地", "省", "省份" }, 80),
                [5] = (new[] { "目的城市", "收件市", "城市", "市", "区" }, 60),
                [6] = (new[] { "体积重", "体积重量", "抛重", "计泡重" }, 50),
                [7] = (new[] { "实际重量", "称重", "实重", "测量重量" }, 50),
                [8] = (new[] { "业务时间", "时间","日期" }, 50)
            };

            //重量取三个类型出来,备用 ,账单重1，体积重6,称,7

            // 第一轮：精确匹配（完全包含关键词）
            for (var col = 0; col < headRow.Count; col++)
            {
                var cell = headRow[col].Trim();
                foreach (var rule in matchRules)
                    if (headIndices[rule.Key] == 0 &&
                        rule.Value.Keywords.Any(k => cell.Contains(k)))
                    {
                        headIndices[rule.Key] = col + 1; // +1转1-based索引
                        break;
                    }
            }

            // 第二轮：模糊匹配（未找到的字段尝试部分匹配）
            for (var col = 0; col < headRow.Count; col++)
            {
                var cell = headRow[col].Trim().ToLower();
                foreach (var rule in matchRules.Where(r => headIndices[r.Key] == 0))
                    if (rule.Value.Keywords.Any(k => cell.Contains(k.ToLower())))
                    {
                        headIndices[rule.Key] = col + 1;
                        break;
                    }
            }

            // 处理同名冲突（如"重量"可能匹配到体积重）
            HandleConflict(ref headIndices, headRow, 6, 1); // 体积重 vs 重量
            HandleConflict(ref headIndices, headRow, 7, 1); // 称重 vs 重量
            return headIndices;
        }


        /// <summary>
        ///     处理列名冲突（优先保留权重高的匹配）
        /// </summary>
        private void HandleConflict(ref int[] indices, List<string> headRow, int checkIndex, int baseIndex)
        {
            if (indices[checkIndex] != 0 && indices[baseIndex] != 0 &&
                indices[checkIndex] == indices[baseIndex])
            {
                // 如果两个字段指向同一列，根据业务规则重置其中一个
                var cell = headRow[indices[checkIndex] - 1];
                if (cell.Contains("体积") || cell.Contains("抛"))
                    indices[baseIndex] = 0; // 重置重量索引
                else
                    indices[checkIndex] = 0; // 重置体积重索引
            }
        }

        private bool IsHeaderValid(int[] requiredIndices, out string errorMessage)
        {
            // 字段索引映射说明
            // [0]电子面单号
            // [1]计费重量
            // [2]运费
            // [3]发货网点
            // [4]目的省
            // [5]目的城市
            // [6]体积重
            // [7]实际重量

            errorMessage = string.Empty;

            // 定义所有字段及其描述
            var allFields = new Dictionary<int, (string Name, string Description, bool IsRequired, bool IsWeight)>
    {
        { 0, ("电子面单号", "运单号/快递单号", true, false) },
        { 1, ("计费重量", "结算重量/重量", false, true) },
        { 2, ("运费", "费用/结算金额", true, false) },
        { 3, ("发货网点", "始发网点/快递公司", true, false) },
        { 4, ("目的省", "收件省/省份", true, false) },
        { 5, ("目的城市", "收件市/城市", false, false) },
        { 6, ("体积重", "体积重量/抛重", false, true) },
        { 7, ("实际重量", "称重/实重", false, true) }
    };

            // 检查必填字段
            var missingRequiredFields = allFields
                .Where(f => f.Value.IsRequired && requiredIndices[f.Key] <= 0)
                .Select(f => $"{f.Value.Name}(可接受:{f.Value.Description})")
                .ToList();

            // 检查至少一个重量字段
            var missingWeightFields = allFields
                .Where(f => f.Value.IsWeight && requiredIndices[f.Key] <= 0)
                .Select(f => $"{f.Value.Name}(可接受:{f.Value.Description})")
                .ToList();

            // 构建详细的错误信息
            var errorMessages = new List<string>();

            if (missingRequiredFields.Any())
            {
                errorMessages.Add($"缺少以下必填字段: {string.Join("、", missingRequiredFields)}");
            }

            if (missingWeightFields.Count == allFields.Count(f => f.Value.IsWeight))
            {
                errorMessages.Add($"必须至少包含以下重量字段之一: {string.Join("或", missingWeightFields)}");
            }

            errorMessage = string.Join("；", errorMessages);

            // 返回验证结果
            var isValid = !missingRequiredFields.Any() &&
                         missingWeightFields.Count < allFields.Count(f => f.Value.IsWeight);

            if (isValid)
            {
                // 获取实际找到的字段信息
                var foundFields = allFields
                    .Where(f => requiredIndices[f.Key] > 0)
                    .Select(f => $"{f.Value.Name}(第{requiredIndices[f.Key]}列)");

                errorMessage = $"表头验证通过。找到字段: {string.Join("、", foundFields)}";
            }

            return isValid;
        }

        private object[] ProcessDataRow(List<object> oldCells, int[] headIndices)
        {
            // 1. 基础字段提取（安全解析）
            var 账单价格 = oldCells[headIndices[2] - 1]?.ToString().ToDecimal() ?? 0.00M;
            var 电子面单号 = oldCells[headIndices[0] - 1]?.ToString() ?? "";
            var 账单网点名称 = oldCells[headIndices[3] - 1]?.ToString() ?? "";
            var 账单目的省 = oldCells[headIndices[4] - 1]?.ToString() ?? "";
   
            // 空值检查
            if (账单价格 <= 0 || 电子面单号.IsNullOrEmpty() ||
                账单网点名称.IsNullOrEmpty() || 账单目的省.IsNullOrEmpty())
                return oldCells.ToArray();

            // 2. 重量字段提取（安全解析）
            var 账单目的市 = oldCells[headIndices[5] - 1]?.ToString() ?? "";
            var 账单重量 = oldCells[headIndices[1] - 1]?.ToString().ToDecimal() ?? 0.00M;
            var 快递实称重量 = headIndices[6] > 0 ? oldCells[headIndices[6] - 1]?.ToString().ToDecimal() ?? 0.00M : 0.00M;
            var 快递体积重量 = headIndices[7] > 0 ? oldCells[headIndices[7] - 1]?.ToString().ToDecimal() ?? 0.00M : 0.00M;

            DateTime 账单时间  =DateTime.Parse(oldCells[headIndices[8] - 1]?.ToString());          //  ParseDate(cells[8]?.ToString(), DateTime.MaxValue);

            var erp重量 = 0;


            // 3. 核心重量计算逻辑（体积重/实际重取最大值）
            var 最终重量 = CalculateFinalWeight(
                快递体积重量,
                快递实称重量,
                账单重量,
                erp重量
            );


            var kdInfo = new ExpressInfo(); 
            // 5. 价格计算
            var (实际价格, 运算方法) = CalculateActualPrice(
                kdInfo,
                账单网点名称,
                账单目的省,
                账单目的市,
                最终重量,
                账单时间
            );

            // 6. 差价和提示信息
            var 差价 = 实际价格 - 账单价格;
            var 提示 = GenerateAlertMessage(
                kdInfo,
                最终重量,
                账单重量,
                差价
            );
             
            var (最优快递, 最优价格) =
                ExpressTool.QueryOptimalFee(账单目的省, 账单目的市, 最终重量, 账单时间);
            // 7. 返回新行数据
            return new List<object>(oldCells)
            {
                最终重量, // 新增列：实际重量
                实际价格, // 新增列：实际价格
                差价, // 新增列：差价
                提示, // 新增列：提示信息
                运算方法, // 新增列：运算方法
                最优价格, // 新增列：运算方法
                最优快递, // 新增列：运算方法

            }.ToArray();
        }
   

        /// <summary>
        ///     计算最终重量（体积重和实际重取最大值，都没有则取账单重量）
        /// </summary>
        private decimal CalculateFinalWeight(decimal volumeWeight, decimal actualWeight, decimal billWeight,
            decimal erpWeight)
        {
            // 优先级1:尝试ERP重量
            if (erpWeight > 0)
                return erpWeight;
            // 优先级2：取体积重和实际称重的最大值
            var physicalWeight = Math.Max(volumeWeight, actualWeight);
            // 优先级3：都无效则返回账单重量
            return Math.Max(physicalWeight, billWeight);
        }

        /// <summary>
        ///     计算实际价格和运算方法
        /// </summary>
        private (decimal price, string method) CalculateActualPrice(ExpressInfo kdInfo, string billShopName,
            string billProvince, string billCity, decimal finalWeight,DateTime datetime)
        {
            // 情况1：有快递单号且有内部重量
            if (kdInfo != null && kdInfo.Weight > 0)
            {
                var 网点名称 = kdInfo.ExpressCompany;
                var 收件省 = kdInfo.ToProvince;

                if (string.IsNullOrEmpty(网点名称))
                {
                    网点名称 = billShopName;
                    收件省 = billProvince;
                }

                return (
                    0,
                    ExpressTool.GetRuleStr(ExpressTool.SelectRule(网点名称, 收件省, billCity,datetime), finalWeight)
                );
            }

            // 情况2/3/4：其他情况统一处理
            var weight = finalWeight;

            // 特殊业务规则：超过30kg的随机调整
            if (kdInfo != null && weight > 30) weight = Utility.GetRandom(28, 29);
            var ret1 = ExpressTool.Calac(billShopName, billProvince, billCity, weight, datetime);
            var ret2 = ExpressTool.GetRuleStr(ExpressTool.SelectRule(billShopName, billProvince, billCity, datetime), weight);


            return (ret1,ret2);
        }

        /// <summary>
        ///     生成提示信息
        /// </summary>
        private string GenerateAlertMessage(ExpressInfo kdInfo, decimal finalWeight, decimal billWeight,
            decimal priceDiff)
        {
            if (kdInfo == null)
                return "未找到快递记录";

            if (kdInfo.Weight <= 0)
                return "快递记录无重量数据";

            if (Math.Abs(finalWeight - billWeight) > 0.1m)
                return $"重量差异: 实际{finalWeight}kg vs 账单{billWeight}kg";

            if (priceDiff != 0)
                return $"价格差异: {priceDiff}元";

            return "正常";
        }
    }
}