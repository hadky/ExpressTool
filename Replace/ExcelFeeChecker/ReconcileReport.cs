using System;
using System.Collections.Generic;
using System.Linq;

namespace ExpressTools.ExcelFeeChecker
{
    /// <summary>
    /// 单条核对异常/差价/未匹配记录（供内置 Excel 分析报表与界面交互明细复用）
    /// </summary>
    public sealed class ReconcileAnomalyItem
    {
        public string FileName { get; set; }
        public string FilePath { get; set; }
        public string SheetName { get; set; }
        public int RowNumber { get; set; }
        public string TrackingId { get; set; }
        public string EntityName { get; set; }
        public string Province { get; set; }
        public string City { get; set; }
        public string ProductInfo { get; set; }
        public decimal BillWeight { get; set; }
        public decimal FinalWeight { get; set; }
        public decimal BillAmount { get; set; }
        public decimal CalculatedAmount { get; set; }
        public decimal Diff { get; set; }
        public string Alert { get; set; }
        public string Formula { get; set; }
        public bool IsUnmatched { get; set; }
        public DateTime BillDate { get; set; }
        public string AnomalyCategory { get; set; } = string.Empty;
        public decimal CostAmount { get; set; }
        public decimal GrossProfit { get; set; }
        public string StatusText => !string.IsNullOrWhiteSpace(AnomalyCategory)
            ? AnomalyCategory
            : (IsUnmatched ? "未匹配规则" : (Diff < 0 ? "多收/差价" : "正常"));
        public decimal OverchargeAmount => Diff < 0 ? -Diff : 0m;
    }

    /// <summary>
    /// 按维度（省份、结算对象、商品）聚合的核对统计
    /// </summary>
    public sealed class ReconcileGroupSummary
    {
        public string Name { get; set; }
        public int TotalCount { get; set; }
        public int OverchargeCount { get; set; }
        public int UnmatchedCount { get; set; }
        public decimal TotalBillAmount { get; set; }
        public decimal TotalCalculatedAmount { get; set; }
        public decimal OverchargeAmount { get; set; }
        public decimal OverchargeRate => TotalCount > 0 ? (decimal)OverchargeCount / TotalCount : 0m;
    }

    /// <summary>
    /// 单张工作表核对统计摘要
    /// </summary>
    public sealed class ReconcileSheetSummary
    {
        public string FileName { get; set; }
        public string SheetName { get; set; }
        public int TotalRows { get; set; }
        public int NormalRows { get; set; }
        public int OverchargeRows { get; set; }
        public int UnmatchedRows { get; set; }
        public decimal TotalBillAmount { get; set; }
        public decimal TotalCalculatedAmount { get; set; }
        public decimal OverchargeAmount { get; set; }
        public decimal OverchargeRate => TotalRows > 0 ? (decimal)OverchargeRows / TotalRows : 0m;
    }

    /// <summary>
    /// 批量或单文件核对结构化分析报表
    /// </summary>
    public sealed class ReconcileBatchReport
    {
        public bool IsBranchMode { get; set; }
        public DateTime GeneratedAt { get; set; } = DateTime.Now;
        public int TotalFiles { get; set; }
        public int ProcessedFiles { get; set; }
        public int DuplicateRows { get; set; }
        public int GhostRows { get; set; }
        public int CancelledChargeRows { get; set; }
        public int SkuOverweightRows { get; set; }
        public int NegativeProfitRows { get; set; }
        public decimal TotalCostAmount { get; set; }
        public decimal TotalGrossProfit { get; set; }
        public List<ReconcileSheetSummary> SheetSummaries { get; } = new();
        public List<ReconcileAnomalyItem> Anomalies { get; } = new();

        public int TotalRows => SheetSummaries.Sum(s => s.TotalRows);
        public int NormalRows => SheetSummaries.Sum(s => s.NormalRows);
        public int OverchargeRows => SheetSummaries.Sum(s => s.OverchargeRows);
        public int UnmatchedRows => SheetSummaries.Sum(s => s.UnmatchedRows);
        public decimal TotalBillAmount => SheetSummaries.Sum(s => s.TotalBillAmount);
        public decimal TotalCalculatedAmount => SheetSummaries.Sum(s => s.TotalCalculatedAmount);
        public decimal TotalOverchargeAmount => SheetSummaries.Sum(s => s.OverchargeAmount);
        public decimal OverchargeRate => TotalRows > 0 ? (decimal)OverchargeRows / TotalRows : 0m;

        private readonly Dictionary<string, ReconcileGroupSummary> _provinceStats = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, ReconcileGroupSummary> _entityStats = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, ReconcileGroupSummary> _productStats = new(StringComparer.OrdinalIgnoreCase);

        public void RecordRow(
            string province,
            string entityName,
            string productInfo,
            decimal billAmount,
            decimal calculatedAmount,
            bool isOvercharge,
            bool isUnmatched)
        {
            decimal over = isOvercharge && billAmount > calculatedAmount ? billAmount - calculatedAmount : 0m;
            Accumulate(_provinceStats, string.IsNullOrWhiteSpace(province) ? "未知省份" : province.Trim(), billAmount, calculatedAmount, isOvercharge, isUnmatched, over);
            Accumulate(_entityStats, string.IsNullOrWhiteSpace(entityName) ? "未知对象" : entityName.Trim(), billAmount, calculatedAmount, isOvercharge, isUnmatched, over);
            if (!string.IsNullOrWhiteSpace(productInfo))
                Accumulate(_productStats, productInfo.Trim(), billAmount, calculatedAmount, isOvercharge, isUnmatched, over);
        }

        private static void Accumulate(
            Dictionary<string, ReconcileGroupSummary> map,
            string key,
            decimal billAmount,
            decimal calcAmount,
            bool isOvercharge,
            bool isUnmatched,
            decimal overcharge)
        {
            if (!map.TryGetValue(key, out var g))
            {
                g = new ReconcileGroupSummary { Name = key };
                map[key] = g;
            }
            g.TotalCount++;
            g.TotalBillAmount += billAmount;
            g.TotalCalculatedAmount += calcAmount;
            if (isOvercharge)
            {
                g.OverchargeCount++;
                g.OverchargeAmount += overcharge;
            }
            if (isUnmatched)
            {
                g.UnmatchedCount++;
            }
        }

        public List<ReconcileGroupSummary> GetTopProvinces(int top = 10) =>
            _provinceStats.Values
                .Where(g => g.OverchargeCount > 0 || g.UnmatchedCount > 0)
                .OrderByDescending(g => g.OverchargeAmount)
                .ThenByDescending(g => g.OverchargeCount)
                .ThenByDescending(g => g.UnmatchedCount)
                .Take(top)
                .ToList();

        public List<ReconcileGroupSummary> GetTopEntities(int top = 10) =>
            _entityStats.Values
                .Where(g => g.OverchargeCount > 0 || g.UnmatchedCount > 0)
                .OrderByDescending(g => g.OverchargeAmount)
                .ThenByDescending(g => g.OverchargeCount)
                .ThenByDescending(g => g.UnmatchedCount)
                .Take(top)
                .ToList();

        public List<ReconcileGroupSummary> GetTopProducts(int top = 10) =>
            _productStats.Values
                .Where(g => g.OverchargeCount > 0)
                .OrderByDescending(g => g.OverchargeAmount)
                .ThenByDescending(g => g.OverchargeCount)
                .Take(top)
                .ToList();

        public void MergeFrom(ReconcileBatchReport other)
        {
            if (other == null) return;
            ProcessedFiles += other.ProcessedFiles;
            DuplicateRows += other.DuplicateRows;
            GhostRows += other.GhostRows;
            CancelledChargeRows += other.CancelledChargeRows;
            SkuOverweightRows += other.SkuOverweightRows;
            NegativeProfitRows += other.NegativeProfitRows;
            TotalCostAmount += other.TotalCostAmount;
            TotalGrossProfit += other.TotalGrossProfit;
            SheetSummaries.AddRange(other.SheetSummaries);
            Anomalies.AddRange(other.Anomalies);
            MergeGroup(_provinceStats, other._provinceStats);
            MergeGroup(_entityStats, other._entityStats);
            MergeGroup(_productStats, other._productStats);
        }

        private static void MergeGroup(
            Dictionary<string, ReconcileGroupSummary> target,
            Dictionary<string, ReconcileGroupSummary> source)
        {
            foreach (var kv in source)
            {
                if (!target.TryGetValue(kv.Key, out var t))
                {
                    target[kv.Key] = new ReconcileGroupSummary
                    {
                        Name = kv.Value.Name,
                        TotalCount = kv.Value.TotalCount,
                        OverchargeCount = kv.Value.OverchargeCount,
                        UnmatchedCount = kv.Value.UnmatchedCount,
                        TotalBillAmount = kv.Value.TotalBillAmount,
                        TotalCalculatedAmount = kv.Value.TotalCalculatedAmount,
                        OverchargeAmount = kv.Value.OverchargeAmount
                    };
                }
                else
                {
                    t.TotalCount += kv.Value.TotalCount;
                    t.OverchargeCount += kv.Value.OverchargeCount;
                    t.UnmatchedCount += kv.Value.UnmatchedCount;
                    t.TotalBillAmount += kv.Value.TotalBillAmount;
                    t.TotalCalculatedAmount += kv.Value.TotalCalculatedAmount;
                    t.OverchargeAmount += kv.Value.OverchargeAmount;
                }
            }
        }

        /// <summary>
        /// 自动生成面向业务的核对结论与可执行建议观点
        /// </summary>
        public List<string> GenerateInsights(bool isBranch)
        {
            var insights = new List<string>();
            if (TotalRows == 0)
            {
                insights.Add("本次未识别到可核对的账单数据行，请确认表格包含单号、网点/客户、目的省份、重量与金额列。");
                return insights;
            }

            if (isBranch)
            {
                insights.Add($"已完成 {TotalRows:N0} 票网点结算算价，预计应收运费合计 {TotalCalculatedAmount:N2} 元（均票 {(TotalRows > 0 ? TotalCalculatedAmount / TotalRows : 0m):0.00} 元）。");
                if (TotalCostAmount > 0m)
                {
                    decimal margin = TotalCalculatedAmount > 0m ? TotalGrossProfit / TotalCalculatedAmount * 100m : 0m;
                    insights.Add($"毛利核算：总部成本合计 {TotalCostAmount:N2} 元，预计总毛利 {TotalGrossProfit:N2} 元（毛利率 {margin:0.1}%）" +
                                 (NegativeProfitRows > 0 ? $"，⚠ 发现 {NegativeProfitRows:N0} 票负毛利倒贴件，请重点调价！" : "，无倒贴单号。"));
                }
                if (UnmatchedRows > 0)
                {
                    var topUnmatched = _entityStats.Values.OrderByDescending(x => x.UnmatchedCount).FirstOrDefault(x => x.UnmatchedCount > 0);
                    insights.Add($"有 {UnmatchedRows:N0} 票未匹配到客户报价规则" + (topUnmatched != null ? $"（主要集中在「{topUnmatched.Name}」，{topUnmatched.UnmatchedCount:N0} 票）" : "") + "，请前往「资费规则管理」补充对应报价后再复算。");
                }
                else
                {
                    insights.Add("所有票件均已成功匹配客户报价规则，可直接导出或发给客户核对。");
                }
                return insights;
            }

            // 客户核对模式观点
            if (OverchargeRows > 0)
            {
                decimal ratio = OverchargeRate * 100m;
                decimal avgOver = TotalOverchargeAmount / OverchargeRows;
                insights.Add($"本次共核对 {TotalRows:N0} 票，发现 {OverchargeRows:N0} 票疑似多收（占比 {ratio:0.1}%），预计可核减/追回 {TotalOverchargeAmount:N2} 元（异常单均多收 {avgOver:0.00} 元）。");

                var topProv = GetTopProvinces(1).FirstOrDefault(x => x.OverchargeAmount > 0);
                if (topProv != null && TotalOverchargeAmount > 0)
                {
                    decimal provShare = topProv.OverchargeAmount / TotalOverchargeAmount * 100m;
                    insights.Add($"异常最集中省份：「{topProv.Name}」共 {topProv.OverchargeCount:N0} 票多收 {topProv.OverchargeAmount:N2} 元，占总差价 {provShare:0.1}%，建议优先重点核查。");
                }

                var topEntity = GetTopEntities(1).FirstOrDefault(x => x.OverchargeAmount > 0);
                if (topEntity != null && _entityStats.Count > 1)
                {
                    insights.Add($"差异最大网点/快递：「{topEntity.Name}」多收 {topEntity.OverchargeAmount:N2} 元（{topEntity.OverchargeCount:N0} 票，异常率 {topEntity.OverchargeRate * 100m:0.1}%），建议导出此报表附带单号向网点发起对账申诉。");
                }
                else
                {
                    var topProd = GetTopProducts(1).FirstOrDefault();
                    if (topProd != null)
                    {
                        insights.Add($"重点异常商品：「{topProd.Name}」多收 {topProd.OverchargeAmount:N2} 元（{topProd.OverchargeCount:N0} 票），建议复核该商品实际称重/体积泡重。");
                    }
                }
            }
            else
            {
                insights.Add($"本次共核对 {TotalRows:N0} 票，账单总运费 {TotalBillAmount:N2} 元，未发现明显多收情况，账单价格合理。");
            }

            if (DuplicateRows > 0 || CancelledChargeRows > 0 || GhostRows > 0 || SkuOverweightRows > 0)
            {
                var auditParts = new List<string>();
                if (DuplicateRows > 0) auditParts.Add($"重复结算 {DuplicateRows:N0} 票");
                if (CancelledChargeRows > 0) auditParts.Add($"退件/取消仍收费 {CancelledChargeRows:N0} 票");
                if (GhostRows > 0) auditParts.Add($"台账无记录/幽灵单号 {GhostRows:N0} 票");
                if (SkuOverweightRows > 0) auditParts.Add($"超SKU标准重 {SkuOverweightRows:N0} 票");
                insights.Add($"智能稽核预警：检测到 {string.Join("、", auditParts)}，建议点击「导出申诉核减表并入库」向网点核实追回。");
            }

            if (UnmatchedRows > 0)
            {
                insights.Add($"另有 {UnmatchedRows:N0} 票未匹配到资费规则（已标黄提示，未计入多收总额），建议前往「资费规则管理」补录对应区域或网点报价后重新核对。");
            }

            return insights;
        }
    }
}
