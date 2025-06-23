using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace ExpressTools.ExcelFeeChecker
{
    /// <summary>
    /// 快递工具类，处理快递规则相关操作
    /// </summary>
    public static class ExpressTool
    {
        // 主规则集合，使用静态列表存储所有快递规则
        private static List<Express> _expresszfrule = new List<Express>();

        // 多级缓存结构，用于快速查找规则
      //  private static Dictionary<string, Dictionary<string, Dictionary<string, List<Express>>>> _expressRulesCache;
        //// 计算结果缓存，使用并发字典提高多线程访问性能
        //private static readonly ConcurrentDictionary<(Express, decimal, DateTime), decimal> _calculationCache =
        //    new ConcurrentDictionary<(Express, decimal, DateTime), decimal>();

        //// 优化后的缓存结构（线程安全）
        //private static readonly ConcurrentDictionary<(int ruleId, decimal roundedWeight), decimal> _calculationCache =
        //    new ConcurrentDictionary<(int, decimal), decimal>();
        private static readonly ConcurrentDictionary<(Express, decimal, DateTime, DateTime), decimal> _calculationCache =
            new ConcurrentDictionary<(Express, decimal, DateTime, DateTime), decimal>();
        // 索引结构（去掉readonly）
        private static Dictionary<string, List<Express>> _aliasNameIndex;
        private static Dictionary<string, List<Express>> _defaultRulesIndex;




        // 初始化锁，用于确保初始化操作线程安全
        private static readonly object _initLock = new object();
        // 标记是否已初始化
        private static bool _isInitialized = false;

        /// <summary>
        /// 静态构造函数，用于初始化一些静态资源（如果有需要提前初始化的简单静态成员可放这里）
        /// </summary>
        static ExpressTool()
        {
            // 这里目前没有需要在静态构造函数初始化的复杂逻辑，可根据后续需求扩展
        }

        /// <summary>
        /// 初始化缓存和索引（线程安全）
        /// </summary>
        public static void Initialize()
        {
            if (_isInitialized) return;

            lock (_initLock)
            {
                if (_isInitialized) return;

                BuildCache();
                BuildIndexes();
                PrewarmCache();
                _isInitialized = true;
            }
        }

        /// <summary>
        /// 构建多级缓存（线程安全）
        /// 1. 第一层：快递公司名称
        /// 2. 第二层：省份
        /// 3. 第三层：市（空字符串表示不限制市）
        /// </summary>
        private static void BuildCache()  //丢掉
        {
            //var tempCache = new Dictionary<string, Dictionary<string, Dictionary<string, List<Express>>>>();
            //var now = DateTime.Now;

            //foreach (var rule in _expresszfrule)
            //{
            //    // 检查规则是否在有效期内
            //    if (now < rule.生效日期 || now > rule.过期日期)
            //    {
            //        continue; // 跳过不在有效期内的规则
            //    }

            //    // 第一层：快递公司名称
            //    if (!tempCache.TryGetValue(rule.快递公司名称, out var provinceDict))
            //    {
            //        provinceDict = new Dictionary<string, Dictionary<string, List<Express>>>();
            //        tempCache[rule.快递公司名称] = provinceDict;
            //    }

            //    // 第二层：省份
            //    if (!provinceDict.TryGetValue(rule.省份, out var cityDict))
            //    {
            //        cityDict = new Dictionary<string, List<Express>>();
            //        provinceDict[rule.省份] = cityDict;
            //    }

            //    // 第三层：市（空字符串表示不限制市）
            //    var cityKey = string.IsNullOrEmpty(rule.市) ? string.Empty : rule.市;

            //    if (!cityDict.TryGetValue(cityKey, out var ruleList))
            //    {
            //        ruleList = new List<Express>();
            //        cityDict[cityKey] = ruleList;
            //    }

            //    ruleList.Add(rule);
            //}

            //// 对每个城市的规则列表按特殊重量降序排序，以便查找时优先匹配更具体的规则
            //foreach (var provinceDict in tempCache.Values)
            //{
            //    foreach (var cityDict in provinceDict.Values)
            //    {
            //        foreach (var ruleList in cityDict.Values)
            //        {
            //            ruleList.Sort((x, y) => y.特殊重量.CompareTo(x.特殊重量));
            //        }
            //    }
            //}

            //_expressRulesCache = tempCache;
        }

        /// <summary>
        /// 构建索引（线程安全）
        /// 1. 别名索引：Remark → 规则列表
        /// 2. 默认规则索引：快递公司 → 默认规则
        /// </summary>
        private static void BuildIndexes()
        {
            _aliasNameIndex = _expresszfrule
               .GroupBy(r => r.Remark)
               .ToDictionary(g => g.Key, g => g.ToList());

            _defaultRulesIndex = _expresszfrule
               .Where(r => r.省份 == "默认" && string.IsNullOrEmpty(r.市))
               .GroupBy(r => r.快递公司名称)
               .ToDictionary(g => g.Key, g => g.ToList());
        }

        /// <summary>
        /// 预热缓存（线程安全）
        /// 预先计算常用重量点的费用，减少运行时计算
        /// </summary>
        private static void PrewarmCache()
        {

            //var calculationDate = DateTime.Today;
            Parallel.ForEach(_expresszfrule, rule =>
            {
                // 预热特殊重量
                CalacInternal(rule, rule.特殊重量);

                // 预热区间端点
                foreach (var interval in rule.区间费用)
                {
                    CalacInternal(rule, interval.重量区间);
                }
            });
        }

        /// <summary>
        /// 计算快递费用（对外接口，线程安全）
        /// </summary>
        /// <param name="expressName">快递名称</param>
        /// <param name="province">省份</param>
        /// <param name="city">市</param>
        /// <param name="weight">重量</param>
        /// <param name="date">费用计算日期，null表示使用当天日期</param>
        /// <returns>计算得到的费用</returns>
        public static decimal Calac(string expressName, string province, string city, decimal weight, DateTime? date = null)
        {
            if (weight <= 0) return 999;
            if (!_isInitialized) Initialize();
            var rule = SelectRule(expressName, province, city, date ?? DateTime.Today);
            return CalacInternal(rule, weight);
        }

    


        /// <summary>
        /// 选择适用的规则（线程安全）
        /// 1. 先检查快递备注名映射
        /// 2. 精确匹配查找
        /// 3. 回退到默认规则
        /// 4. 添加日期检查逻辑
        /// </summary>
        /// <param name="expressName">快递名称</param>
        /// <param name="province">省份</param>
        /// <param name="city">市</param>
        /// <param name="date">费用计算日期</param>
        /// <returns>匹配到的快递规则，没找到返回null</returns>
        /// <summary>
        /// 选择适用的规则（线程安全）
        /// 1. 先检查快递备注名映射
        /// 2. 精确匹配查找
        /// 3. 回退到默认规则
        /// 4. 添加日期检查逻辑，优先选择有效期范围小且包含指定日期的规则
        /// </summary>
        /// <param name="expressName">快递名称</param>
        /// <param name="province">省份</param>
        /// <param name="city">市</param>
        /// <param name="date">费用计算日期</param>
        /// <returns>匹配到的快递规则，没找到返回null</returns>
        public static Express SelectRule(string expressName, string province, string city, DateTime date)
        {
            // 1. 先检查快递备注名映射
            var expressCompanyName = expressName;
            if (_aliasNameIndex.TryGetValue(expressName, out var aliasRules))
            {
                var defaultRule = aliasRules.FirstOrDefault(r =>  r.Remark==expressName );

                if (defaultRule != null)
                {
                    expressCompanyName = defaultRule.快递公司名称;
                }
            }
            // 2. 精确匹配查找
            var match= _expresszfrule
                // 基础条件：快递公司+日期有效
                .Where(r => r.快递公司名称 == expressCompanyName && r.生效日期 <= date && r.过期日期 >= date)
                // 分阶段匹配（按优先级排序）
                .OrderBy(r =>
                    !(province.Contains(r.省份) || r.省份.Contains(province)) ? 1 : 0) // 省份匹配排最前
                .ThenBy(r =>
                    !(city.Contains(r.市) || string.IsNullOrEmpty(r.市)) ? 1 : 0)      // 城市匹配次之
                .ThenBy(r =>
                    (r.省份 != "默认" && !string.IsNullOrEmpty(r.省份)) ? 0 : 1)       // 默认/空省份降级
                .ThenBy(r => (r.过期日期 - r.生效日期).TotalDays)                     // 有效期短的优先
                .FirstOrDefault();
            return match;
        }
 
         
        private static decimal CalacInternal(Express rule, decimal weight)
        {
            // 前置校验（确保规则在有效期内）
            if (rule == null )
                return 999999;
            // 获取或计算缓存值
 
            return _calculationCache.GetOrAdd(
                (rule, weight, rule.生效日期, rule.过期日期),
                _ => CalculateCore(rule, weight)
            );
            //return CalculateCore(rule, weight); // 注意：此时传入的是取整后的重量 
        }

        /// <summary>
        /// 核心计算逻辑（线程安全）
        /// </summary>
        /// <param name="rule">快递规则</param>
        /// <param name="weight">重量</param>
        /// <param name="date">费用计算日期</param>
        /// <returns>计算得到的费用</returns>
        private static decimal CalculateCore(Express rule, decimal weight)
        {
            // 新增日期有效性校验（必须放在最前面）
            if (rule == null) return 999999;
           

            // 特殊重量检查
            if (weight <= rule.特殊重量)
            {
                return rule.特殊重量费用;
            }

            // 使用二分查找优化区间查找
            var intervals = rule.区间费用;
            int left = 0, right = intervals.Count - 1;
            int foundIndex = -1;

            while (left <= right)
            {
                int mid = left + (right - left) / 2;
                if (weight <= intervals[mid].重量区间)
                {
                    foundIndex = mid;
                    right = mid - 1;
                }
                else
                {
                    left = mid + 1;
                }
            }

            if (foundIndex == -1)
            {
                return 9999;
            }

            var interval = intervals[foundIndex];
            decimal roundedWeight = GetRoundedWeight(weight, interval.续重重量);

            if (roundedWeight <= interval.首重重量)
            {
                return interval.首重费用;
            }

            if (interval.续重重量 <= 0)
            {
                return interval.首重费用;
            }

            decimal extraWeight = roundedWeight - interval.首重重量;
            decimal extraUnits = CalculateExtraUnits(extraWeight, interval.续重重量);
            return interval.首重费用 + extraUnits * interval.续重费用;
        }

        /// <summary>
        /// 获取资费规则的描述字符串（线程安全）
        /// </summary>
        public static string GetRuleStr(Express rule, decimal weight)
        {
            // 1. 参数校验
            if (rule == null || weight < 0)
                return "资费规则未找到或重量无效";

            // 2. 特殊重量优先判断
            if (weight <= rule.特殊重量)
                return FormatSpecialWeight(rule);

            // 3. 区间费用处理
            return rule.区间费用?.Count > 0 ? FindMatchingInterval(rule.区间费用, weight)
                : "无有效资费区间";
        }
          

        // 特殊重量格式化
        private static string FormatSpecialWeight(Express rule) => $"特殊重量 ≤ {rule.特殊重量}kg，费用 = {rule.特殊重量费用}元";

        // 区间匹配逻辑
        private static string FindMatchingInterval(List<区间费用> intervals, decimal weight)
        {
            // 二分查找目标区间
            int index = BinarySearchInterval(intervals, weight);
            if (index < 0) return "重量超过所有区间上限";

            var interval = intervals[index];
            decimal roundedWeight = Math.Ceiling(weight * 2) / 2; // 按0.5kg向上取整

            // 首重判断
            if (roundedWeight <= interval.首重重量)
                return $"首重 ≤ {interval.首重重量}kg，费用 = {interval.首重费用}元";

            // 续重计算
            return interval.续重重量 <= 0
                ? $"固定费用：{interval.首重费用}元"
                : CalculateExtraFee(interval, roundedWeight);
        }

        // 二分查找实现
        private static int BinarySearchInterval(List<区间费用> intervals, decimal weight)
        {
            int left = 0, right = intervals.Count - 1;
            while (left <= right)
            {
                int mid = left + (right - left) / 2;
                if (weight <= intervals[mid].重量区间)
                {
                    if (mid == 0 || weight > intervals[mid - 1].重量区间)
                        return mid;
                    right = mid - 1;
                }
                else
                {
                    left = mid + 1;
                }
            }
            return -1;
        }

        // 续重费用计算
        private static string CalculateExtraFee(区间费用 interval, decimal roundedWeight)
        {
            decimal extraWeight = roundedWeight - interval.首重重量;
            int extraUnits = (int)Math.Ceiling(extraWeight / interval.续重重量);
            decimal totalCost = interval.首重费用 + extraUnits * interval.续重费用;

            return $@"计费明细：
- 原始重量：{roundedWeight}kg
- 首重：{interval.首重重量}kg = {interval.首重费用}元
- 续重：{extraWeight}kg ÷ {interval.续重重量}kg/单位 = {extraUnits}单位
- 续费：{extraUnits} × {interval.续重费用}元 = {extraUnits * interval.续重费用}元
- 总计：{totalCost}元";
        }

        private static decimal CalculateExtraUnits(decimal extraWeight, decimal step)
        {
            if (step <= 0) return 0;

            decimal units = extraWeight / step;
            decimal epsilon = 0.0000001m;

            return Math.Abs(units - Math.Truncate(units)) < epsilon
               ? Math.Truncate(units)
                : Math.Ceiling(units);
        }

        private static decimal GetRoundedWeight(decimal weight, decimal step)
        {
            return step <= 0 ? weight : Math.Ceiling(weight / step) * step;
        }

        /// <summary>
        /// 批量计算（线程安全）
        /// </summary>
        /// <param name="requests">包含快递信息和重量的请求列表</param>
        /// <param name="date">费用计算日期，null表示使用当天日期</param>
        /// <returns>计算结果字典，键为请求信息标识，值为费用</returns>
        public static Dictionary<string, decimal> BatchCalculate(List<(string express, string province, string city, decimal weight, DateTime date)> requests)
        {
            if (!_isInitialized) Initialize();

            var results = new ConcurrentDictionary<string, decimal>();

            Parallel.ForEach(requests, request =>
            {
                var rule = SelectRule(request.express, request.province, request.city, request.date);
                var cost = CalacInternal(rule, request.weight);
                results.TryAdd($"{request.express}-{request.province}-{request.city}-{request.weight}-{request.date:yyyyMMdd}", cost);
            });

            return results.ToDictionary(kvp => kvp.Key, kvp => kvp.Value);
        }

         



        public static (string expressCompanyName, decimal cost) QueryOptimalFee(string province, string city, decimal weight, DateTime? date = null)
        {
            

            // 去重获取所有快递公司名称（假设 Remark 为快递公司名称）
            var distinctExpressNames = _expresszfrule.Select(express => express.快递公司名称).Distinct().ToList();
            var optimalExpress = string.Empty;
            decimal minCost = decimal.MaxValue;
            decimal currentMinCost = decimal.MaxValue;
            foreach (string expressName in distinctExpressNames) 
            {
                decimal tempCost = decimal.MaxValue;

               // decimal currentMinCost = decimal.MaxValue;
                // 这里假设根据重量费用、首重、续重等计算费用，由于表格列较多，简化假设只使用第一组首重和续重（首重区间1等），你需要根据实际逻辑完善
                var rule = SelectRule(expressName, province, city, date ?? DateTime.Today);
                tempCost = CalacInternal(rule, weight);
                if (tempCost < currentMinCost)
                {
                    currentMinCost = tempCost;
                    minCost = currentMinCost;
                    optimalExpress = rule.Remark;
                }
            }
 
            return (optimalExpress, minCost);
        }

        /// <summary>
        /// 获取资费列表里快递公司备注名
        /// </summary>
        /// <returns></returns>
        public static List<string> GetDistinctExpressCompanyNames()
        {
            return _expresszfrule.Select(e => e.Remark).Distinct().ToList();
        }

        /// <summary>
        /// 主规则集合（公开属性，方便外部加载规则数据）
        /// </summary>
        public static List<Express> KdFreeSet
        {
            get => _expresszfrule;
            set
            {
                _expresszfrule = value;
                _isInitialized = false; // 重新设置规则后，需要重新初始化
                Initialize(); // 重新初始化
            }
        }


        /// <summary>
        /// 获取全国省份（传入省份列表或者自动从资费列表取去重后的省份）在1 - 30公斤各公斤段的最优快递资费
        /// </summary>
        /// <param name="provinces">省份列表，若为null或空则自动从资费列表取去重后的省份</param>
        /// <param name="date">费用计算日期，null表示使用当天日期</param>
        /// <returns>按省份和重量段分类的最优资费信息字典（键为"省份_重量段"，值为最优快递信息及费用）</returns>
        public static Dictionary<string, (string expressCompanyName, decimal cost)> GetOptimalFeeForProvincesAndWeights(List<string> provinces = null, DateTime? date = null)
        {
            var result = new Dictionary<string, (string expressCompanyName, decimal cost)>();
            if (!_isInitialized)
                Initialize();

            var calculationDate = date ?? DateTime.Today;

            // 如果provinces为null或空，从_kdFreeSet中获取去重后的省份
            if (provinces == null || !provinces.Any())
            {
                provinces = _expresszfrule
                    .Select(r => r.省份)
                    .Where(p => !string.IsNullOrEmpty(p))
                    .Distinct()
                    .ToList();
            }

            for (decimal weight = 1; weight <= 30; weight++)
            {
                foreach (var province in provinces)
                {
                    var (expressCompanyName, cost) = QueryOptimalFee(province, "", weight, calculationDate);
                    result[$"{province}_{weight}"] = (expressCompanyName, cost);
                }
            }

            return result;
        }

    }
}