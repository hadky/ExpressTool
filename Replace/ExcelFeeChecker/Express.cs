using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace ExpressTools.ExcelFeeChecker
{
    public class Express : IEquatable<Express>
    {
        public string 快递公司名称 { get; set; }
        public string Remark { get; set; }
        public string 区域分组 { get; set; }
        public string 省份 { get; set; }
        public string 市 { get; set; }

        public DateTime 生效日期 { get; set; } = DateTime.MinValue;
        public DateTime 过期日期 { get; set; } = DateTime.MaxValue;

        public List<区间费用> 区间费用 { get; set; } = new();

        public override int GetHashCode()
        {
            return HashCode.Combine(
                快递公司名称,
                Remark,
                省份,
                市,
                生效日期,
                过期日期);
        }

        public override bool Equals(object obj) => Equals(obj as Express);

        public bool Equals(Express other)
        {
            if (ReferenceEquals(this, other)) return true;
            if (other is null) return false;

            return string.Equals(快递公司名称, other.快递公司名称, StringComparison.Ordinal) &&
                   string.Equals(Remark, other.Remark, StringComparison.Ordinal) &&
                   string.Equals(省份, other.省份, StringComparison.Ordinal) &&
                   string.Equals(市, other.市, StringComparison.Ordinal) &&
                   生效日期 == other.生效日期 &&
                   过期日期 == other.过期日期;
        }
    }

    public class 区间费用
    {
        [JsonPropertyName("maxWeight")]
        public decimal 重量区间 { get; set; }

        [JsonPropertyName("firstWeight")]
        public decimal 首重重量 { get; set; }

        [JsonPropertyName("firstFee")]
        public decimal 首重费用 { get; set; }

        [JsonPropertyName("additionalWeight")]
        public decimal 续重重量 { get; set; }

        [JsonPropertyName("additionalFee")]
        public decimal 续重费用 { get; set; }

        public List<加收规则明细> 加收规则列表 { get; set; } = new();
    }

    /// <summary>
    /// 重量区间加收规则
    /// </summary>
    public class 加收规则明细
    {
        [JsonPropertyName("Start")]
        public decimal 起始重量 { get; set; }

        [JsonPropertyName("End")]
        public decimal? 结束重量 { get; set; }

        [JsonPropertyName("Fee")]
        public decimal 加收金额 { get; set; }

        [JsonPropertyName("IsPerKg")]
        public bool 按公斤加收 { get; set; }
    }

    /// <summary>
    /// 结构化计费结果，确保金额与说明文字来自同一套计算逻辑
    /// </summary>
    public sealed class FeeCalculationResult
    {
        public bool IsValid { get; init; }
        public decimal TotalFee { get; init; }
        public decimal InputWeight { get; init; }
        public decimal RoundedWeight { get; init; }
        public decimal FirstWeight { get; init; }
        public decimal FirstFee { get; init; }
        public decimal ExtraWeight { get; init; }
        public decimal ExtraStep { get; init; }
        public decimal ExtraUnits { get; init; }
        public decimal ExtraFee { get; init; }
        public decimal AdditionalFee { get; init; }
        public Express Rule { get; init; }
        public string Description { get; init; }
        public string ErrorMessage { get; init; }

        public static FeeCalculationResult Invalid(decimal inputWeight, decimal fallbackFee, string message, Express rule = null)
        {
            return new FeeCalculationResult
            {
                IsValid = false,
                InputWeight = inputWeight,
                TotalFee = fallbackFee,
                Rule = rule,
                Description = message,
                ErrorMessage = message
            };
        }
    }
}
