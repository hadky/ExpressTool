using System;

/// <summary>
/// 快递订单实体（保留全局命名空间与属性名以兼容全部现有业务代码）
/// </summary>
public class ExpressInfo
{
    public string ExpressNumId { get; set; }
    public string ExpressCompany { get; set; }
    public string From { get; set; }
    public string BranchName { get; set; }
    public string ProductInfo { get; set; }

    public decimal Weight { get; set; }
    public decimal VolumetricWeight { get; set; }
    public string Lengthwidthandheight { get; set; }
    public decimal CenterWeight { get; set; }
    public decimal ChargeableWeight { get; set; }
    public decimal ChargeableAmount { get; set; }
    public decimal CalculatedFee { get; set; }

    public string Status { get; set; }
    public string OrderStatus { get; set; }
    public DateTime? DeliveryTime { get; set; }

    public string ToProvince { get; set; }
    public string ToCity { get; set; }
    public string ToAddress { get; set; }

    public DateTime? CreateTime { get; set; }
    public DateTime UpdateTime { get; set; }

    public ExpressInfo()
    {
        UpdateTime = DateTime.Now;
        Weight = 0m;
        VolumetricWeight = 0m;
        CenterWeight = 0m;
        ChargeableWeight = 0m;
        ChargeableAmount = 0m;
        CalculatedFee = 0m;
    }
}
