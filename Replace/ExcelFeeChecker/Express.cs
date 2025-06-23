using System;

namespace ExpressTools.ExcelFeeChecker
{
    
    public class Express
    {
        // 快递公司名称
        public string 快递公司名称 { get; set; }
        // Remark
        public string Remark { get; set; }
        // 区域分组
        public string 区域分组 { get; set; }
        // 省份
        public string 省份 { get; set; }
        // 市
        public string 市 { get; set; }
        // 特殊重量（可能是一个阈值，用于判断是否采用特殊费用计算）

        //可设置区域限制（如偏远地区附加费）
        //支持特殊时段费用调整（如节假日附加费）

        // 添加资费生效日期
        public DateTime 生效日期 { get; set; } = DateTime.MinValue;

        // 添加资费过期日期
        public DateTime 过期日期 { get; set; } = DateTime.MaxValue;


        public decimal 特殊重量 { get; set; }
        // 特殊重量费用（当重量小于等于特殊重量时使用此费用）
        public decimal 特殊重量费用 { get; set; }
        // 区间费用列表，包含不同重量区间对应的费用计算规则
        public System.Collections.Generic.List<区间费用> 区间费用 { get; set; } = new System.Collections.Generic.List<区间费用>();

        /// <summary>
        /// 重写 GetHashCode 方法，手动计算哈希码
        /// </summary>
        /// <returns>生成的哈希码</returns>
        public override int GetHashCode()
        {
            // 初始化哈希码为一个质数（常见起始值，可根据实际情况调整）
            var hash = 17;

            // 计算快递公司名称的哈希贡献
            if (快递公司名称 != null)
                // 乘以另一个质数（23 是常用的，用于混合哈希值），再加上当前字符串的哈希值
                hash = hash * 23 + 快递公司名称.GetHashCode();

            // 计算快递备注名的哈希贡献
            if (Remark != null) hash = hash * 23 + Remark.GetHashCode();

            // 计算省份的哈希贡献
            if (省份 != null) hash = hash * 23 + 省份.GetHashCode();

            // 计算市的哈希贡献
            if (市 != null) hash = hash * 23 + 市.GetHashCode();

            return hash;
        }

        /// <summary>
        /// 重写 Equals 方法（与 GetHashCode 配合使用，保证对象相等性判断的正确性）
        /// </summary>
        /// <param name="obj">要比较的对象</param>
        /// <returns>是否相等</returns>
        public override bool Equals(object obj)
        {
            // 如果是同一个对象引用，直接返回 true
            if (ReferenceEquals(this, obj))
            {
                return true;
            }

            // 如果对象为 null 或者类型不匹配，返回 false
            if (obj == null || GetType() != obj.GetType())
            {
                return false;
            }

            // 转换为 Express 类型进行属性比较
            Express other = (Express)obj;

            // 依次比较各个关键属性（这里假设这些属性决定对象是否相等）
            return string.Equals(快递公司名称, other.快递公司名称) &&
                   string.Equals(Remark, other.Remark) &&
                   string.Equals(省份, other.省份) &&
                   string.Equals(市, other.市);
        }
    }

    public class 区间费用
    {
        // 重量区间（例如某个区间的上限值，重量小于等于此值时应用本区间规则）
        public decimal 重量区间 { get; set; }
        // 首重重量（在本区间内首重的重量值）
        public decimal 首重重量 { get; set; }
        // 首重费用（首重重量对应的费用）
        public decimal 首重费用 { get; set; }
        // 续重重量（每续重一份的重量值，用于计算续重次数）
        public decimal 续重重量 { get; set; }
        // 续重费用（每续重一份的费用）
        public decimal 续重费用 { get; set; }
    }
}