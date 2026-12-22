using System;

namespace ExpressTools
{
    /// <summary>
    /// 强类型数据库查询筛选条件（替代易错的 ExpressionVisitor 动态拼接）
    /// </summary>
    public sealed class ExpressQueryFilter
    {
        /// <summary>
        /// 关键字筛选（匹配 ExpressCompany / ToProvince / ToCity / From）
        /// </summary>
        public string[] TrackingKeywords { get; set; }

        /// <summary>
        /// 单号或产品筛选（匹配 ProductInfo / ExpressNumId）
        /// </summary>
        public string[] DeliveryKeywords { get; set; }

        /// <summary>
        /// 开始时间（含边界）
        /// </summary>
        public DateTime? StartTime { get; set; }

        /// <summary>
        /// 结束时间（不含边界，使用半开区间 [StartTime, EndTimeExclusive) 避免月末漏单）
        /// </summary>
        public DateTime? EndTimeExclusive { get; set; }

        public bool OnlyPositiveChargeableWeight { get; set; }
        public bool OnlyPositiveChargeableAmount { get; set; }

        public bool IsEmpty =>
            (TrackingKeywords == null || TrackingKeywords.Length == 0) &&
            (DeliveryKeywords == null || DeliveryKeywords.Length == 0) &&
            !StartTime.HasValue &&
            !EndTimeExclusive.HasValue &&
            !OnlyPositiveChargeableWeight &&
            !OnlyPositiveChargeableAmount;
    }
}
