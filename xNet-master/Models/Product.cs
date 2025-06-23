using System;

namespace xNet.Models
{
    /// <summary>
    ///     产品结构
    /// </summary>
    [Serializable]
    public class Product
    {
        /// <summary>
        ///     编号
        /// </summary>
        public long Id { get; set; }

        /// <summary>
        ///     项目id
        /// </summary>
        public long ProjectId { get; set; }

        /// <summary>
        ///     商品id
        /// </summary>
        public string CommodityId { get; set; }

        /// <summary>
        ///     产品sku
        /// </summary>
        public string SkuId { get; set; }

        /// <summary>
        ///     产品名
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        ///     手机系列，如荣耀6plus
        /// </summary>
        public string Brand { get; set; }

        /// <summary>
        ///     手机系列英文名
        /// </summary>
        public string BrandEn { get; set; }

        /// <summary>
        ///     能否预售
        /// </summary>
        public bool CanPresale { get; set; }

        /// <summary>
        ///     抢购扣点数
        /// </summary>
        public int PanicCost { get; set; }

        /// <summary>
        ///     预售扣点数
        /// </summary>
        public int PresaleCost { get; set; }

        /// <summary>
        ///     预约扣点数
        /// </summary>
        public int BookCost { get; set; }

        /// <summary>
        ///     排序
        /// </summary>
        public int Index { get; set; }

        /// <summary>
        ///     是否今日抢购单
        /// </summary>
        public bool IsDefault { get; set; }

        /// <summary>
        ///     在售状态
        /// </summary>
        public virtual bool InStock { get; set; }

        /// <summary>
        ///     扩展信息
        /// </summary>
        public string Ext { get; set; }
    }
}