using System;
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
using xNet.Helper;

namespace ExpressTools.ExcelFeeChecker
{

    public static class Eppplushelpr
    {

        /// <summary>
        ///     将所有 .xls 文件转换为 .xlsx，并删除原文件
        /// </summary>
        public static void ConvertXlsToXlsx(IEnumerable<string> filenames)
        {
            foreach (var filename in filenames)
            {
                var fileInfo = new FileInfo(filename);
                if (fileInfo.Extension != ".xls") continue;

                // 用 EPPlus 读取 .xls 文件并保存为 .xlsx
                using (var stream = new FileStream(filename, FileMode.Open, FileAccess.Read))
                {
                    var workbook = new ExcelPackage();
                    workbook.Load(stream);

                    // 新文件名为原名加 x
                    var newFilePath = Path.Combine(fileInfo.DirectoryName, fileInfo.Name + "x");
                    using (var saveStream = new FileStream(newFilePath, FileMode.Create))
                    {
                        workbook.SaveAs(saveStream);
                    }
                }

                // 删除旧的 .xls 文件
                FileUtil.TryDelete(filename);
            }
        }
        /// <summary>
        ///     获取指定目录下所有指定扩展名的文件
        /// </summary>
        public static  List<string> RetrieveFiles(TyFile file, DirectoryInfo catalog, string extension)
        {
            var filenames = new List<string>();
            file.FileRetrieval(catalog, extension, null, ref filenames);
            return filenames;
        }





        /// <summary>
        ///     读取表头行
        /// </summary>
        public static List<string> ReadHeaderRow(ExcelWorksheet worksheet)
        {
            var headRow = new List<string>();
            if (worksheet.Dimension != null) // 检查Dimension是否为null
            {
                for (int colIndex = 1; colIndex <= worksheet.Dimension.Columns; colIndex++)
                {
                    headRow.Add(worksheet.Cells[1, colIndex].Value?.ToString() ?? string.Empty); // 处理单元格值可能为null的情况
                }
            }

            return headRow;
        }

        public static List<object> ReadRowData(ExcelWorksheet worksheet, int rowNumber)
        {
            var oldCells = new List<object>();
            for (int colIndex = 1; colIndex <= worksheet.Dimension.Columns; colIndex++)
            {
                oldCells.Add(worksheet.Cells[rowNumber, colIndex].Value);
            }

            return oldCells;
        }

        /// <summary>
        ///     判断字符串是否包含任意一个关键字
        /// </summary>
        public static bool ContainsAny(string source, params string[] values)
        {
            return values.Any(value => source.Contains(value));
        }

        /// <summary>
        ///     读取指定行的数据
        /// </summary>
      

        /// <summary>
        /// 将新数据写入工作表
        /// </summary>
        public static void WriteNewDataToWorksheet(ExcelWorksheet worksheet, List<object[]> newRows)
        {
            worksheet.Cells.Clear();

            for (int row = 0; row < newRows.Count; row++)
            {
                for (int col = 0; col < newRows[row].Length; col++)
                {
                    worksheet.Cells[row + 1, col + 1].Value = newRows[row][col];
                }
            }
        }

        /// <summary>
        ///     设置工作表样式，差价为正绿色、为负红色
        /// </summary>
        public static void StyleWorksheet(ExcelWorksheet worksheet, List<object[]> newRows, int[] headIndices)
        {
            // 1. 合法性检查
            // 检查工作表维度（用于获取行列范围等信息）是否为空，newRows列表是否为空，以及newRows中的行数是否为0
            // 如果其中任何一个条件满足，说明数据不完整或不存在，直接返回，避免后续操作出错
            if (worksheet.Dimension == null || newRows == null || newRows.Count == 0)
                return;

            if (headIndices != null)
            {
                foreach (var colIndex in headIndices)
                {
                    // 只处理非零值的列索引
                    if (colIndex > 0)
                    {
                        var cell = worksheet.Cells[1, colIndex];
                        cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
                        cell.Style.Fill.BackgroundColor.SetColor(Color.LightGreen);

                        //// 获取当前列的所有行
                        //var columnRange = worksheet.Cells[1, colIndex, worksheet.Dimension.End.Row, colIndex];
                        //columnRange.Style.Fill.PatternType = ExcelFillStyle.Solid;
                        //columnRange.Style.Fill.BackgroundColor.SetColor(Color.LightGray);
                    }
                }
            }

            // 4. 设置表头样式（保持原有逻辑）
            // 获取表头行（第1行，所有列）的单元格范围
            // 获取总行数和总列数
            int totalRows = worksheet.Dimension.End.Row;
            int totalCols = worksheet.Dimension.End.Column;
            // 只设置最后五列的表头样式  设置表头行的填充图案类型为实心填充（Solid）
            int startCol = Math.Max(1, totalCols - 4); // 防止总列数小于5
            var headerColumns = worksheet.Cells[1, startCol, totalRows, totalCols];

            headerColumns.Style.Fill.PatternType = ExcelFillStyle.Solid;
            headerColumns.Style.Fill.BackgroundColor.SetColor(Color.LightGray);

            // 5. 查找差价列（保持原有逻辑）
            // 创建一个字典用于存储表头值（字符串）到列索引（整数）的映射
            var headerDict = new Dictionary<string, int>();
            // 遍历工作表的所有列（从第1列到最后一列）
            for (int colIndex = 1; colIndex <= worksheet.Dimension.Columns; colIndex++)
            {
                // 获取当前列第1行（表头行）的单元格值，并转换为字符串（如果值为null则转为空字符串）
                var headerValue = worksheet.Cells[1, colIndex].Value?.ToString() ?? "";
                // 将表头值和对应的列索引添加到字典中
                headerDict[headerValue] = colIndex;
            }

            // 尝试从字典中获取名为 "差价" 的列索引
            if (!headerDict.TryGetValue("差价", out int priceDifferenceColumnIndex))
            {
                // 如果没找到，输出提示信息并返回（因为无法进行差价列的颜色设置）
                Console.WriteLine("未找到差价列，无法设置颜色");
                return;
            }

            // 6. 设置差价单元格颜色（保持原有逻辑）
            // 遍历从第2行到newRows.Count行（假设第1行是表头行，数据从第2行开始）
            for (int rowIndex = 2; rowIndex <= newRows.Count; rowIndex++)
            {
                // 获取当前行差价列（priceDifferenceColumnIndex）的单元格
                var priceDifferenceCell = worksheet.Cells[rowIndex, priceDifferenceColumnIndex];

                // 尝试将单元格值转换为decimal类型（如果值本身就是decimal类型则直接赋值，否则设为0）
                decimal priceDifference = priceDifferenceCell.Value is decimal d ? d : 0;


                // 根据差价的正负设置单元格的填充颜色
                if (priceDifference > 0)
                {
                    // 差价为正，设置为浅绿色背景（LightGreen），实心填充（Solid）
                    priceDifferenceCell.Style.Fill.PatternType = ExcelFillStyle.Solid;
                    priceDifferenceCell.Style.Fill.BackgroundColor.SetColor(Color.LightGreen);
                }
                else if (priceDifference < 0)
                {
                    // 差价为负，设置为浅珊瑚色背景（LightCoral），实心填充（Solid）
                    priceDifferenceCell.Style.Fill.PatternType = ExcelFillStyle.Solid;
                    priceDifferenceCell.Style.Fill.BackgroundColor.SetColor(Color.LightCoral);
                }
            }

            // 7. 添加其他样式增强（可选）
            // 自动调整从第1行到newRows.Count行，所有列的列宽，使其适合内容
            //  worksheet.Cells[1, 1, newRows.Count, worksheet.Dimension.Columns].AutoFitColumns();


            // 设置第一行的筛选
            worksheet.Cells[1, 1, 1, totalCols].AutoFilter = true;
            worksheet.Row(1).CustomHeight = true;
            worksheet.Row(1).Height = Math.Max(15, Math.Min(worksheet.Row(1).Height, 50));


            // 8. 设置边框
            // 获取从第1行到newRows.Count行，所有列的单元格范围
            using (var allCells = worksheet.Cells[1, 1, newRows.Count, worksheet.Dimension.Columns])
            {
                // 设置单元格范围的上、下、左、右边框样式为细边框（Thin）
                allCells.Style.Border.Top.Style = ExcelBorderStyle.Thin;
                allCells.Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
                allCells.Style.Border.Left.Style = ExcelBorderStyle.Thin;
                allCells.Style.Border.Right.Style = ExcelBorderStyle.Thin;
            }

            // 9. 冻结表头行
            // 冻结工作表的窗格，从第2行（表头行下方）和第1列开始，使表头行在滚动时保持可见
            //  worksheet.View.FreezePanes(2, 1);
        }


        /// <summary>
        /// 生成全国最优快递资费文件
        /// </summary>
        /// <param name="optimalFeeDict"></param>
        public static void ExportToExcelFinal(Dictionary<string, (string company, decimal price)> optimalFeeDict)
        {
            using (var saveDialog = new SaveFileDialog())
            {
                saveDialog.Filter = "Excel文件(*.xlsx)|*.xlsx";
                saveDialog.FileName = $"快递资费表_{DateTime.Now:yyyyMMdd}";

                if (saveDialog.ShowDialog() == DialogResult.OK)
                {
                    using (var package = new ExcelPackage())
                    {
                        var ws = package.Workbook.Worksheets.Add("资费表");

                        // ===== 1. 动态生成快递公司颜色 =====
                        var uniqueCompanies = optimalFeeDict.Values
                            .Select(x => x.company)
                            .Distinct()
                            .ToList();

                        var companyColors = new Dictionary<string, Color>();
                        var colorPalette = new List<Color>
                        {
                            Color.FromArgb(255, 230, 230), // 浅红
                            Color.FromArgb(230, 255, 230), // 浅绿
                            Color.FromArgb(230, 230, 255), // 浅蓝
                            Color.FromArgb(255, 255, 230), // 浅黄
                            Color.FromArgb(230, 255, 255), // 浅青
                            Color.FromArgb(255, 230, 255) // 浅紫
                        };

                        for (int i = 0; i < uniqueCompanies.Count; i++)
                        {
                            companyColors.Add(uniqueCompanies[i], colorPalette[i % colorPalette.Count]);
                        }

                        // ===== 2. 设置表头 =====
                        // 省份表头（合并A1-A2区域）
                        ws.Cells["A1:A2"].Merge = true;
                        ws.Cells["A1"].Value = "省份";
                        ws.Cells["A1"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                        ws.Cells["A1"].Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                        ws.Cells["A1"].Style.Font.Bold = true;
                        ws.Cells["A1"].Style.Fill.PatternType = ExcelFillStyle.Solid;
                        ws.Cells["A1"].Style.Fill.BackgroundColor.SetColor(Color.LightGray);

                        // 公斤段表头（第1行）
                        int col = 2; // 从B列开始
                        for (int kg = 1; kg <= 30; kg++)
                        {
                            // 合并公斤段标题（跨2列）
                            ws.Cells[1, col, 1, col + 1].Merge = true;
                            ws.Cells[1, col].Value = $"{kg}kg";
                            ws.Cells[1, col].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                            ws.Cells[1, col].Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                            ws.Cells[1, col].Style.Font.Bold = true;
                            ws.Cells[1, col].Style.Fill.PatternType = ExcelFillStyle.Solid;
                            ws.Cells[1, col].Style.Fill.BackgroundColor.SetColor(Color.LightGray);

                            // 公司列表头（第2行）
                            ws.Cells[2, col].Value = "公司";
                            ws.Cells[2, col].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                            ws.Cells[2, col].Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                            ws.Cells[2, col].Style.Font.Bold = true;

                            // 价格列表头（第2行）
                            ws.Cells[2, col + 1].Value = "价格(元)";
                            ws.Cells[2, col + 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                            ws.Cells[2, col + 1].Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                            ws.Cells[2, col + 1].Style.Font.Bold = true;

                            col += 2;
                        }

                        // ===== 3. 优化列宽 =====
                        ws.Column(1).Width = 10; // 省份列
                        for (int i = 2; i <= col - 1; i += 2)
                        {
                            ws.Column(i).Width = 12; // 公司列
                            ws.Column(i + 1).Width = 8; // 价格列
                        }

                        // ===== 4. 填充数据（从第3行开始）=====
                        var provinces = optimalFeeDict.Keys
                            .Select(k => k.Split('_')[0])
                            .Distinct()
                            .OrderBy(p => p);

                        int row = 3; // 数据起始行
                        foreach (var province in provinces)
                        {
                            // 省份单元格（不合并，独占一列）
                            ws.Cells[row, 1].Value = province;
                            ws.Cells[row, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                            ws.Cells[row, 1].Style.VerticalAlignment = ExcelVerticalAlignment.Center;

                            // 填充重量段数据
                            for (int kg = 1; kg <= 30; kg++)
                            {
                                var key = $"{province}_{kg}";
                                int targetCol = 2 + (kg - 1) * 2; // 从B列开始计算

                                if (optimalFeeDict.TryGetValue(key, out var data))
                                {
                                    // 快递公司单元格
                                    var companyCell = ws.Cells[row, targetCol];
                                    companyCell.Value = data.company;
                                    companyCell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                                    companyCell.Style.VerticalAlignment = ExcelVerticalAlignment.Center;

                                    // 应用颜色
                                    if (companyColors.TryGetValue(data.company, out var color))
                                    {
                                        companyCell.Style.Fill.PatternType = ExcelFillStyle.Solid;
                                        companyCell.Style.Fill.BackgroundColor.SetColor(color);
                                    }

                                    // 价格单元格
                                    var priceCell = ws.Cells[row, targetCol + 1];
                                    priceCell.Value = data.price;
                                    priceCell.Style.Numberformat.Format = "0.00";
                                    priceCell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                                    priceCell.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                                }
                            }

                            row++;
                        }

                        // ===== 5. 设置边框 =====
                        var dataRange = ws.Cells[1, 1, row - 1, col - 1];
                        dataRange.Style.Border.Top.Style = ExcelBorderStyle.Thin;
                        dataRange.Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
                        dataRange.Style.Border.Left.Style = ExcelBorderStyle.Thin;
                        dataRange.Style.Border.Right.Style = ExcelBorderStyle.Thin;
                        dataRange.Style.Border.BorderAround(ExcelBorderStyle.Medium);

                        // ===== 6. 添加图例 =====
                        if (companyColors.Count > 0)
                        {
                            int legendRow = row + 2;
                            ws.Cells[legendRow, 1].Value = "快递公司颜色标识:";
                            ws.Cells[legendRow, 1].Style.Font.Bold = true;

                            int legendCol = 1;
                            foreach (var company in companyColors)
                            {
                                ws.Cells[legendRow + 1, legendCol].Value = company.Key;
                                ws.Cells[legendRow + 1, legendCol].Style.Fill.PatternType = ExcelFillStyle.Solid;
                                ws.Cells[legendRow + 1, legendCol].Style.Fill.BackgroundColor.SetColor(company.Value);
                                ws.Cells[legendRow + 1, legendCol].Style.HorizontalAlignment =
                                    ExcelHorizontalAlignment.Center;

                                legendCol++;
                                if (legendCol > 6) // 每行最多6个图例
                                {
                                    legendCol = 1;
                                    legendRow++;
                                }
                            }
                        }

                        package.SaveAs(new FileInfo(saveDialog.FileName));
                        MessageBox.Show("Excel文件生成成功！", "完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
            }
        }
    }
}