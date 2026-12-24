using System;
using System.Collections.Generic;

namespace ExpressTools
{
    /// <summary>
    /// SKU 标准重量档案
    /// </summary>
    public sealed class SkuWeightStandard
    {
        public string ProductInfo { get; set; } = string.Empty;
        public decimal StandardWeightKg { get; set; }
        public int SampleCount { get; set; }
        public decimal MedianWeightKg { get; set; }
        public decimal MinWeightKg { get; set; }
        public decimal MaxWeightKg { get; set; }
        public bool IsLocked { get; set; }
        public DateTime UpdatedAt { get; set; } = DateTime.Now;
        public string Remark { get; set; } = string.Empty;
    }

    /// <summary>
    /// 申诉核减争议记录
    /// </summary>
    public sealed class DisputeRecord
    {
        public const string StatusPending = "Pending";
        public const string StatusRecovered = "Recovered";
        public const string StatusRejected = "Rejected";

        public long Id { get; set; }
        public string TrackingId { get; set; } = string.Empty;
        public string EntityName { get; set; } = string.Empty;
        public string Province { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;
        public string ProductInfo { get; set; } = string.Empty;
        public string Category { get; set; } = "资费多收";
        public decimal BillAmount { get; set; }
        public decimal CalculatedAmount { get; set; }
        public decimal ClaimAmount { get; set; }
        public decimal ActualRecovered { get; set; }
        public string Evidence { get; set; } = string.Empty;
        public string Status { get; set; } = StatusPending;
        public DateTime? BillDate { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime UpdatedAt { get; set; } = DateTime.Now;
        public string Remark { get; set; } = string.Empty;

        public string StatusDisplay => Status switch
        {
            StatusRecovered => "已核减",
            StatusRejected => "已驳回",
            _ => "待申诉"
        };
    }

    /// <summary>
    /// 申诉核减统计摘要
    /// </summary>
    public sealed class DisputeSummary
    {
        public int TotalCount { get; set; }
        public int PendingCount { get; set; }
        public int RecoveredCount { get; set; }
        public int RejectedCount { get; set; }
        public decimal TotalClaimAmount { get; set; }
        public decimal PendingClaimAmount { get; set; }
        public decimal TotalRecoveredAmount { get; set; }
    }

    /// <summary>
    /// 月度经营趋势统计
    /// </summary>
    public sealed class MonthlyTrendStat
    {
        public string YearMonth { get; set; } = string.Empty;
        public int OrderCount { get; set; }
        public decimal TotalBillAmount { get; set; }
        public decimal TotalCalculatedAmount { get; set; }
        public decimal AvgUnitPrice => OrderCount > 0 ? Math.Round(TotalBillAmount / OrderCount, 2) : 0m;
        public int OverchargeCount { get; set; }
        public decimal OverchargeAmount { get; set; }
        public decimal OverchargeRate => OrderCount > 0 ? (decimal)OverchargeCount / OrderCount : 0m;
    }

    /// <summary>
    /// 维度（快递公司 / 省份 / SKU）经营统计
    /// </summary>
    public sealed class DimensionAnalyticsStat
    {
        public string Name { get; set; } = string.Empty;
        public int OrderCount { get; set; }
        public decimal TotalBillAmount { get; set; }
        public decimal AvgUnitPrice => OrderCount > 0 ? Math.Round(TotalBillAmount / OrderCount, 2) : 0m;
        public int OverchargeCount { get; set; }
        public decimal OverchargeAmount { get; set; }
        public decimal OverchargeRate => OrderCount > 0 ? (decimal)OverchargeCount / OrderCount : 0m;
    }

    /// <summary>
    /// 多账套配置档案
    /// </summary>
    public sealed class WorkspaceProfile
    {
        public string Name { get; set; } = "默认账套";
        public string DatabasePath { get; set; } = @"data\express.db";
        public string RateFilePath { get; set; } = Config.DefaultRateFileName;
        public AppUsageRole UsageRole { get; set; } = AppUsageRole.CustomerAudit;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }

    /// <summary>
    /// 自定义 ERP 导入列映射模板
    /// </summary>
    public sealed class ImportMappingTemplate
    {
        public string Name { get; set; } = string.Empty;
        public List<string> Headers { get; set; } = new();
        public Dictionary<string, string> ColumnMappingByHeader { get; set; } = new(StringComparer.OrdinalIgnoreCase);
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
