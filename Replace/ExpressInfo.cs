using SQLite;
using System;

[Table("express_info")]  // 指定数据表名称为"express_info"
public class ExpressInfo
{
    /// <summary>
    /// 快递单号（主键）
    /// </summary>
    [PrimaryKey, MaxLength(30)]  // 设置为主键，最大长度50
    [Indexed]  // 创建索引提高查询效率
    public string ExpressNumId { get; set; }

    /// <summary>
    /// 快递公司名称
    /// </summary>
    [MaxLength(25)]  // 最大长度限制50个字符
    public string ExpressCompany { get; set; }

    /// <summary>
    /// 单号发件人
    /// </summary>
    [MaxLength(20)]  // 发件人最大长度
    public string From { get; set; }


    /// <summary>
    /// 发货网点名称
    /// </summary>
    [MaxLength(20)]
    public string BranchName { get; set; }


    /// <summary>
    /// 产品信息
    /// </summary>
    [MaxLength(50)]
    public string ProductInfo { get; set; }


    /// <summary>
    /// 实际内部重量（单位：千克）
    /// </summary>
    public decimal Weight { get; set; }

    /// <summary>
    /// 体积重量（根据包裹尺寸计算的重量，单位：千克）
    /// 计算公式：（长×宽×高）/ 体积系数（通常5000或6000）
    /// </summary>
    public decimal VolumetricWeight { get; set; }

    /// <summary>
    /// 账单重量（单位：千克）
    /// 取实际重量和体积重量中的较大值，用于计费
    /// </summary>
    public decimal ChargeableWeight { get; set; }

    /// <summary>
    /// 账单金额（单位：元）
    /// 根据计费规则计算的实际应收金额
    /// </summary>
    public decimal ChargeableAmount { get; set; }


    /// <summary>
    /// 核对金额（单位：元）
    /// 根据计费规则计算的实际应收金额
    /// </summary>
    public decimal CalculatedFee { get; set; }

    /// <summary>
    /// 快递状态（如：已创建、运输中、已签收等）
    /// </summary>
    [MaxLength(10)]  // 状态描述最长20个字符
    public string Status { get; set; }


    /// <summary>
    /// 原订单状态（如：已出库 取消 作废等）
    /// </summary>
    [MaxLength(10)]  // 状态描述最长20个字符
    public string OrderStatus { get; set; }


    /// <summary>
    /// 送达时间（可为空）
    /// </summary>
    public DateTime? DeliveryTime { get; set; }

  
    /// <summary>
    /// 收件人所在省份
    /// </summary>
    [MaxLength(10)]  // 省份名称最大长度20
    public string ToProvince { get; set; }

    /// <summary>
    /// 收件人所在城市
    /// </summary>
    [MaxLength(10)]
    public string ToCity { get; set; }

    /// <summary>
    /// 收件人详细地址
    /// </summary>
    [MaxLength(60)]
    public string ToAddress { get; set; }

    /// <summary>
    /// 快递单号创建时间
    /// </summary> 
    public DateTime ? CreateTime { get; set; }

    /// <summary>
    /// 最后更新时间（自动记录）
    /// </summary>
    [Indexed]
    public DateTime UpdateTime { get; set; }

    /// <summary>
    /// 构造函数 - 初始化默认值
    /// </summary>
    public ExpressInfo()
    { 
        UpdateTime = DateTime.Now;
        // 默认状态为"已创建" 
        // 默认不是退货订单 
        // 重量默认为0
        Weight = 0m;
        VolumetricWeight = 0m;
        ChargeableWeight = 0m;
        ChargeableAmount = 0m;
        CalculatedFee = 0m;
    }

    /// <summary>
    /// 判断是否为偏远省份（示例方法）
    /// </summary>
    private bool IsRemoteProvince(string province)
    {
        string[] remoteProvinces = { "新疆", "西藏", "青海", "内蒙古" };
        return Array.Exists(remoteProvinces, p => p.Equals(province, StringComparison.OrdinalIgnoreCase));
    }
}