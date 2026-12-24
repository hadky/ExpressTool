using System;
using System.Collections.Concurrent;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ExpressTools.helper;

namespace ExpressTools.ExcelFeeChecker
{
    /// <summary>
    /// 快递资费规则与计算引擎（基于不可变快照 + FrozenDictionary，线程安全、零锁读取）
    /// </summary>
    public static class ExpressTool
    {
        private sealed class RuleIndexSnapshot
        {
            public static readonly RuleIndexSnapshot Empty = new(Array.Empty<Express>());

            public List<Express> AllRules { get; }
            public FrozenDictionary<string, string> AliasToCompany { get; }
            public FrozenDictionary<string, Express[]> RulesByCompany { get; }
            public string[] DistinctCompanies { get; }
            public string[] DistinctRemarks { get; }
            public string[] DistinctProvinces { get; }

            public ConcurrentDictionary<(string Company, string Province, string City, DateTime Date), Express> RuleSelectionCache { get; } = new();
            public ConcurrentDictionary<(Express Rule, decimal Weight), FeeCalculationResult> CalculationCache { get; } = new();

            public RuleIndexSnapshot(IEnumerable<Express> rules)
            {
                AllRules = rules?.Where(r => r != null).ToList() ?? new List<Express>();

                var aliasMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (var rule in AllRules)
                {
                    if (!string.IsNullOrWhiteSpace(rule.Remark) && !string.IsNullOrWhiteSpace(rule.快递公司名称))
                    {
                        aliasMap.TryAdd(rule.Remark.Trim(), rule.快递公司名称.Trim());
                    }
                }
                AliasToCompany = aliasMap.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

                var grouped = AllRules
                    .Where(r => !string.IsNullOrWhiteSpace(r.快递公司名称))
                    .GroupBy(r => r.快递公司名称.Trim(), StringComparer.OrdinalIgnoreCase)
                    .ToDictionary(g => g.Key, g => g.ToArray(), StringComparer.OrdinalIgnoreCase);
                RulesByCompany = grouped.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

                DistinctCompanies = AllRules
                    .Select(r => r.快递公司名称)
                    .Where(n => !string.IsNullOrWhiteSpace(n))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToArray();

                DistinctRemarks = AllRules
                    .Select(r => r.Remark)
                    .Where(n => !string.IsNullOrWhiteSpace(n))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToArray();

                DistinctProvinces = AllRules
                    .Select(r => r.省份)
                    .Where(p => !string.IsNullOrWhiteSpace(p))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToArray();
            }
        }

        private static volatile RuleIndexSnapshot _snapshot = RuleIndexSnapshot.Empty;
        private static readonly object _initLock = new();

        public const decimal InvalidWeightFee = 999m;
        public const decimal RuleNotFoundFee = 999999m;
        public const decimal WeightOutOfRangeFee = 9999m;

        /// <summary>
        /// 原子加载并替换规则集，构建不可变索引与预热缓存
        /// </summary>
        public static void LoadRules(IEnumerable<Express> rules)
        {
            lock (_initLock)
            {
                var next = new RuleIndexSnapshot(rules);
                PrewarmCache(next);
                _snapshot = next;
            }
        }

        private static void PrewarmCache(RuleIndexSnapshot snapshot)
        {
            if (snapshot.AllRules.Count == 0)
                return;

            Parallel.ForEach(snapshot.AllRules, rule =>
            {
                if (rule.区间费用 == null) return;
                foreach (var interval in rule.区间费用)
                {
                    CalculateInternal(snapshot, rule, interval.重量区间);
                }
            });
        }

        public static int ClearAllCache()
        {
            var snapshot = _snapshot;
            int count = snapshot.CalculationCache.Count + snapshot.RuleSelectionCache.Count;
            snapshot.CalculationCache.Clear();
            snapshot.RuleSelectionCache.Clear();
            return count;
        }

        public static List<Express> KdFreeSet
        {
            get => _snapshot.AllRules;
            set => LoadRules(value ?? Enumerable.Empty<Express>());
        }

        /// <summary>
        /// 计算快递费用（线程安全）
        /// </summary>
        public static decimal Calac(string expressName, string province, string city, decimal weight, DateTime? date = null)
        {
            if (weight <= 0) return InvalidWeightFee;
            var snapshot = _snapshot;
            var rule = SelectRuleInternal(snapshot, expressName, province, city, date ?? DateTime.Today);
            return CalculateInternal(snapshot, rule, weight).TotalFee;
        }

        /// <summary>
        /// 获取结构化详细计费结果（金额与说明严格同源）
        /// </summary>
        public static FeeCalculationResult CalculateDetailed(Express rule, decimal weight)
        {
            return CalculateInternal(_snapshot, rule, weight);
        }

        /// <summary>
        /// 按快递名称、目的地和日期进行单步详细试算
        /// </summary>
        public static FeeCalculationResult CalculateDetailed(string expressName, string province, string city, decimal weight, DateTime? date = null)
        {
            if (weight <= 0)
                return FeeCalculationResult.Invalid(weight, InvalidWeightFee, "重量必须大于0");

            var snapshot = _snapshot;
            var rule = SelectRuleInternal(snapshot, expressName, province, city, date ?? DateTime.Today);
            return CalculateInternal(snapshot, rule, weight);
        }

        /// <summary>
        /// 选择最匹配的资费规则（单遍零分配评分）
        /// 优先级：精确省份+精确城市 > 精确省份+全省通用 > 包含省份+精确城市 > 包含省份+全省通用 > 默认规则；
        /// 同级优先级下选择有效期范围更短的规则；绝不误匹配其他城市的专属规则。
        /// </summary>
        public static Express SelectRule(string expressName, string province, string city, DateTime date)
        {
            return SelectRuleInternal(_snapshot, expressName, province, city, date);
        }

        private static Express SelectRuleInternal(RuleIndexSnapshot snapshot, string expressName, string province, string city, DateTime date)
        {
            if (string.IsNullOrWhiteSpace(expressName))
                return null;

            var trimmedExpress = expressName.Trim();
            var normProvince = AppHelpers.NormalizeRegion(province);
            var normCity = AppHelpers.NormalizeRegion(city);
            var targetDate = date.Date;

            var cacheKey = (trimmedExpress, normProvince, normCity, targetDate);
            if (snapshot.RuleSelectionCache.TryGetValue(cacheKey, out var cachedRule))
                return cachedRule;

            // 先解析别名（Remark -> 快递公司名称）
            string resolvedCompany = trimmedExpress;
            if (!snapshot.RulesByCompany.ContainsKey(resolvedCompany) &&
                snapshot.AliasToCompany.TryGetValue(trimmedExpress, out var mappedCompany))
            {
                resolvedCompany = mappedCompany;
            }

            if (!snapshot.RulesByCompany.TryGetValue(resolvedCompany, out var candidates) || candidates.Length == 0)
            {
                snapshot.RuleSelectionCache.TryAdd(cacheKey, null);
                return null;
            }

            Express bestRule = null;
            int bestProvinceScore = -1;
            int bestCityScore = -1;
            TimeSpan bestSpan = TimeSpan.MaxValue;

            foreach (var r in candidates)
            {
                // 日期有效性检查
                if (targetDate < r.生效日期.Date || targetDate > r.过期日期.Date)
                    continue;

                var ruleProv = r.省份 ?? string.Empty;
                var ruleCity = r.市 ?? string.Empty;

                // 省份评分：3=精确匹配，2=双向包含，1=默认规则，0=不匹配（跳过）
                int provScore;
                if (string.IsNullOrEmpty(ruleProv) || ruleProv == "默认")
                {
                    provScore = 1;
                }
                else if (!string.IsNullOrEmpty(normProvince) &&
                         string.Equals(ruleProv, normProvince, StringComparison.OrdinalIgnoreCase))
                {
                    provScore = 3;
                }
                else if (!string.IsNullOrEmpty(normProvince) &&
                         (normProvince.Contains(ruleProv, StringComparison.OrdinalIgnoreCase) ||
                          ruleProv.Contains(normProvince, StringComparison.OrdinalIgnoreCase)))
                {
                    provScore = 2;
                }
                else
                {
                    continue;
                }

                // 城市评分：3=精确匹配，2=双向包含，1=全省通用（空），否则跳过（绝不误套其他城市规则）
                int cityScore;
                if (string.IsNullOrEmpty(ruleCity))
                {
                    cityScore = 1;
                }
                else if (string.IsNullOrEmpty(normCity))
                {
                    continue;
                }
                else if (string.Equals(ruleCity, normCity, StringComparison.OrdinalIgnoreCase))
                {
                    cityScore = 3;
                }
                else if (normCity.Contains(ruleCity, StringComparison.OrdinalIgnoreCase) ||
                         ruleCity.Contains(normCity, StringComparison.OrdinalIgnoreCase))
                {
                    cityScore = 2;
                }
                else
                {
                    continue;
                }

                TimeSpan span = r.过期日期 >= r.生效日期 ? (r.过期日期 - r.生效日期) : TimeSpan.MaxValue;

                bool isBetter =
                    provScore > bestProvinceScore ||
                    (provScore == bestProvinceScore && cityScore > bestCityScore) ||
                    (provScore == bestProvinceScore && cityScore == bestCityScore && span < bestSpan);

                if (isBetter)
                {
                    bestRule = r;
                    bestProvinceScore = provScore;
                    bestCityScore = cityScore;
                    bestSpan = span;
                }
            }

            snapshot.RuleSelectionCache.TryAdd(cacheKey, bestRule);
            return bestRule;
        }

        private static FeeCalculationResult CalculateInternal(RuleIndexSnapshot snapshot, Express rule, decimal weight)
        {
            if (rule == null)
                return FeeCalculationResult.Invalid(weight, RuleNotFoundFee, "资费规则未配置");

            if (weight <= 0)
                return FeeCalculationResult.Invalid(weight, InvalidWeightFee, "重量无效", rule);

            return snapshot.CalculationCache.GetOrAdd((rule, weight), key => CalculateCore(key.Rule, key.Weight));
        }

        private static FeeCalculationResult CalculateCore(Express rule, decimal weight)
        {
            var intervals = rule.区间费用;
            if (intervals == null || intervals.Count == 0)
                return FeeCalculationResult.Invalid(weight, RuleNotFoundFee, "无有效资费区间", rule);

            // 二分查找首个 重量区间 >= weight 的区间
            int foundIndex = BinarySearchInterval(intervals, weight);
            if (foundIndex < 0)
                return FeeCalculationResult.Invalid(weight, WeightOutOfRangeFee, "重量超过所有区间上限", rule);

            var interval = intervals[foundIndex];
            decimal roundedWeight = GetRoundedWeight(weight, interval.续重重量);
            decimal additionalFee = CalculateAdditionalFee(interval.加收规则列表, weight);

            // 固定费用或未超首重
            if (roundedWeight <= interval.首重重量 || interval.续重重量 <= 0)
            {
                decimal totalFee = interval.首重费用 + additionalFee;
                string desc;
                if (interval.续重重量 <= 0 && roundedWeight > interval.首重重量)
                {
                    desc = additionalFee > 0
                        ? $"固定费用：{interval.首重费用}元（加收：{additionalFee}元，总计：{totalFee}元）"
                        : $"固定费用：{interval.首重费用}元";
                }
                else
                {
                    desc = additionalFee > 0
                        ? $"首重 ≤ {interval.首重重量}kg，计费重 {roundedWeight}kg，费用 = {totalFee}元（含加收：{additionalFee}元）"
                        : $"首重 ≤ {interval.首重重量}kg，计费重 {roundedWeight}kg，费用 = {totalFee}元";
                }

                return new FeeCalculationResult
                {
                    IsValid = true,
                    TotalFee = totalFee,
                    InputWeight = weight,
                    RoundedWeight = roundedWeight,
                    FirstWeight = interval.首重重量,
                    FirstFee = interval.首重费用,
                    ExtraStep = interval.续重重量,
                    AdditionalFee = additionalFee,
                    Rule = rule,
                    Description = desc
                };
            }

            // 首重 + 续重 + 加收
            decimal extraWeight = roundedWeight - interval.首重重量;
            decimal extraUnits = CalculateExtraUnits(extraWeight, interval.续重重量);
            decimal extraFee = extraUnits * interval.续重费用;
            decimal total = interval.首重费用 + extraFee + additionalFee;

            var sb = new StringBuilder();
            sb.AppendLine($"计费重量: {roundedWeight}kg（原重: {weight}kg）");
            sb.AppendLine($"- 首重: {interval.首重重量}kg = {interval.首重费用}元");
            if (additionalFee > 0)
                sb.AppendLine($"- 加收费用: {additionalFee}元");
            sb.AppendLine($"- 续重: {extraWeight}kg（按 {interval.续重重量}kg 计费单位）");
            sb.AppendLine($"  续重计费单位数: {extraUnits} × {interval.续重费用}元 = {extraFee}元");
            sb.Append($"总计费用: {total}元");

            return new FeeCalculationResult
            {
                IsValid = true,
                TotalFee = total,
                InputWeight = weight,
                RoundedWeight = roundedWeight,
                FirstWeight = interval.首重重量,
                FirstFee = interval.首重费用,
                ExtraWeight = extraWeight,
                ExtraStep = interval.续重重量,
                ExtraUnits = extraUnits,
                ExtraFee = extraFee,
                AdditionalFee = additionalFee,
                Rule = rule,
                Description = sb.ToString()
            };
        }

        public static string GetRuleStr(Express rule, decimal weight)
        {
            if (rule == null || weight <= 0)
                return "资费规则未配置或者重量无效";

            return CalculateInternal(_snapshot, rule, weight).Description;
        }

        private static int BinarySearchInterval(List<区间费用> intervals, decimal weight)
        {
            int left = 0, right = intervals.Count - 1;
            int found = -1;
            while (left <= right)
            {
                int mid = left + (right - left) / 2;
                if (weight <= intervals[mid].重量区间)
                {
                    found = mid;
                    right = mid - 1;
                }
                else
                {
                    left = mid + 1;
                }
            }
            return found;
        }

        private static decimal CalculateAdditionalFee(List<加收规则明细> additionalRules, decimal actualWeight)
        {
            if (additionalRules == null || additionalRules.Count == 0)
                return 0m;

            decimal totalAdditional = 0m;
            decimal ceiledWeight = Math.Ceiling(actualWeight);

            foreach (var rule in additionalRules)
            {
                bool isInRange = ceiledWeight >= rule.起始重量 &&
                                 (rule.结束重量 == null || ceiledWeight < rule.结束重量);

                if (isInRange)
                {
                    totalAdditional += rule.按公斤加收
                        ? rule.加收金额 * ceiledWeight
                        : rule.加收金额;
                }
            }

            return totalAdditional;
        }

        private static decimal CalculateExtraUnits(decimal extraWeight, decimal step)
        {
            if (step <= 0 || extraWeight <= 0) return 0m;

            decimal units = extraWeight / step;
            const decimal epsilon = 0.0000001m;

            return Math.Abs(units - Math.Truncate(units)) < epsilon
                ? Math.Truncate(units)
                : Math.Ceiling(units);
        }

        private static decimal GetRoundedWeight(decimal weight, decimal step)
        {
            if (step <= 0) return weight;
            decimal units = weight / step;
            const decimal epsilon = 0.0000001m;
            decimal ceiledUnits = Math.Abs(units - Math.Truncate(units)) < epsilon
                ? Math.Truncate(units)
                : Math.Ceiling(units);
            return ceiledUnits * step;
        }

        public static (string expressCompanyName, decimal cost) QueryOptimalFee(
            string province,
            string city,
            decimal weight,
            DateTime? date = null)
        {
            if (weight <= 0)
                return ("无可用快递", 0m);

            var snapshot = _snapshot;
            var calculationDate = date ?? DateTime.Today;
            string optimalExpress = null;
            decimal minCost = decimal.MaxValue;

            foreach (string expressName in snapshot.DistinctCompanies)
            {
                var rule = SelectRuleInternal(snapshot, expressName, province, city, calculationDate);
                if (rule == null) continue;

                var calc = CalculateInternal(snapshot, rule, weight);
                if (!calc.IsValid) continue;

                if (calc.TotalFee < minCost)
                {
                    minCost = calc.TotalFee;
                    optimalExpress = rule.快递公司名称;
                }
            }

            if (optimalExpress == null)
                return ("无可用快递", 0m);

            return (optimalExpress, minCost);
        }

        public static List<string> GetDistinctExpressCompanyNames()
        {
            return _snapshot.DistinctCompanies.ToList();
        }

        public static Dictionary<string, (string expressCompanyName, decimal cost)> GetOptimalFeeForProvincesAndWeights(
            List<string> provinces = null,
            DateTime? date = null)
        {
            var result = new Dictionary<string, (string expressCompanyName, decimal cost)>();
            var snapshot = _snapshot;
            var calculationDate = date ?? DateTime.Today;

            var targetProvinces = (provinces == null || provinces.Count == 0)
                ? snapshot.DistinctProvinces.ToList()
                : provinces.Where(p => !string.IsNullOrWhiteSpace(p)).Distinct().ToList();

            for (decimal weight = 1; weight <= 30; weight++)
            {
                foreach (var province in targetProvinces)
                {
                    result[$"{province}_{weight}"] = QueryOptimalFee(province, string.Empty, weight, calculationDate);
                }
            }

            return result;
        }

        /// <summary>
        /// 生成单行大白话资费摘要（用于规则列表表格，一眼看懂计费模式）
        /// </summary>
        public static string ExplainRuleSummary(Express rule)
        {
            if (rule?.区间费用 == null || rule.区间费用.Count == 0)
                return "未配置资费区间";

            var ordered = rule.区间费用.OrderBy(i => i.重量区间).ToList();
            var parts = new List<string>();
            decimal prevMax = 0m;
            bool hasAdditional = false;

            foreach (var iv in ordered.Take(3))
            {
                string rangeText = iv.重量区间 >= 9999m
                    ? (prevMax > 0 ? $"{prevMax:0.##}kg以上" : "不限重")
                    : (prevMax > 0 ? $"{prevMax:0.##}~{iv.重量区间:0.##}kg" : $"{iv.重量区间:0.##}kg内");

                if (iv.续重重量 <= 0 || (iv.重量区间 < 9999m && iv.重量区间 <= iv.首重重量))
                {
                    parts.Add($"{rangeText}一口价{iv.首重费用:0.##}元");
                }
                else if (iv.首重重量 <= 0)
                {
                    parts.Add($"{rangeText}起步{iv.首重费用:0.##}元+全重每{iv.续重重量:0.##}kg {iv.续重费用:0.##}元");
                }
                else
                {
                    parts.Add($"{rangeText}首{iv.首重重量:0.##}kg {iv.首重费用:0.##}元+续每{iv.续重重量:0.##}kg {iv.续重费用:0.##}元");
                }

                if (iv.加收规则列表 != null && iv.加收规则列表.Count > 0)
                    hasAdditional = true;

                prevMax = iv.重量区间;
            }

            if (ordered.Count > 3)
                parts.Add($"…共{ordered.Count}段");
            if (ordered.Any(i => i.加收规则列表 != null && i.加收规则列表.Count > 0))
                hasAdditional = true;

            return string.Join("；", parts) + (hasAdditional ? "（含加收）" : string.Empty);
        }

        /// <summary>
        /// 生成逐段完整大白话资费解读（含每段范围、一口价/首续重/全重计费、额外加收与常用重量速览）
        /// </summary>
        public static string ExplainRulePlainChinese(Express rule, bool includeSamplePrices = true)
        {
            if (rule?.区间费用 == null || rule.区间费用.Count == 0)
                return "当前规则尚未添加任何计费区间，请先在上方套用模板或点击「＋ 新增区间」。";

            var sb = new StringBuilder();
            var ordered = rule.区间费用.OrderBy(i => i.重量区间).ToList();
            decimal prevMax = 0m;

            for (int idx = 0; idx < ordered.Count; idx++)
            {
                var iv = ordered[idx];
                bool isInf = iv.重量区间 >= 9999m;
                string rangeText = isInf
                    ? (prevMax > 0 ? $"大于 {prevMax:0.##}kg" : "任意重量")
                    : (prevMax > 0 ? $"{prevMax:0.##} ~ {iv.重量区间:0.##}kg" : $"0 ~ {iv.重量区间:0.##}kg");

                if (iv.续重重量 <= 0 || (!isInf && iv.重量区间 <= iv.首重重量))
                {
                    sb.AppendLine($"• 第 {idx + 1} 段（{rangeText}）：一口价 {iv.首重费用:0.##} 元（不另收续重）");
                }
                else if (iv.首重重量 <= 0)
                {
                    sb.AppendLine($"• 第 {idx + 1} 段（{rangeText}）：起步操作费 {iv.首重费用:0.##} 元 + 全重每 {iv.续重重量:0.##}kg 收 {iv.续重费用:0.##} 元（不足按整单位向上取整）");
                }
                else
                {
                    sb.AppendLine($"• 第 {idx + 1} 段（{rangeText}）：首重 {iv.首重重量:0.##}kg = {iv.首重费用:0.##} 元，超出部分每 {iv.续重重量:0.##}kg 加收 {iv.续重费用:0.##} 元（向上取整）");
                }

                prevMax = iv.重量区间;
            }

            var addRules = ordered.SelectMany(i => i.加收规则列表 ?? Enumerable.Empty<加收规则明细>())
                .GroupBy(a => (a.起始重量, a.结束重量, a.加收金额, a.按公斤加收))
                .Select(g => g.First())
                .OrderBy(a => a.起始重量)
                .ToList();

            if (addRules.Count > 0)
            {
                foreach (var a in addRules)
                {
                    string cond = a.结束重量.HasValue
                        ? $"{a.起始重量:0.##} ~ {a.结束重量.Value:0.##}kg（不含上限）"
                        : (a.起始重量 > 0 ? $"满 {a.起始重量:0.##}kg 起" : "所有重量");
                    string mode = a.按公斤加收
                        ? $"按整公斤每 kg 额外加收 {a.加收金额:0.##} 元"
                        : $"每票固定额外加收 {a.加收金额:0.##} 元";
                    sb.AppendLine($"• 【额外加收】{cond}：{mode}");
                }
            }

            if (includeSamplePrices)
            {
                var samples = new[] { 0.5m, 1m, 2m, 3m, 5m, 10m, 20m };
                var priceParts = samples.Select(w =>
                {
                    var res = CalculateCore(rule, w);
                    return res.IsValid ? $"{w:0.##}kg={res.TotalFee:0.##}元" : $"{w:0.##}kg=超限";
                });
                sb.Append("常用重量速览：" + string.Join("  |  ", priceParts));
            }

            return sb.ToString().TrimEnd();
        }
    }
}
