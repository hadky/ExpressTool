using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Xml.Serialization;
using XCode;
using XCode.Configuration;
using XCode.DataAccessLayer;

namespace yikaPoJie.Yika.Entity
{
    /// <summary>mcsPhoneAble</summary>
    /// <remarks></remarks>
    [Serializable]
    [DataObject]
    [Description("")]
    [BindTable("mcsPhoneAble", Description = "", ConnName = "Yika", DbType = DatabaseType.SqlServer)]
    public abstract partial class mcsPhoneAble<TEntity> : ImcsPhoneAble
    {
        #region 属性
        private DateTime _attime;
        /// <summary></summary>
        [DisplayName("attime")]
        [Description("")]
        [DataObjectField(false, false, false, 3)]
        [BindColumn(1, "attime", "", null, "datetime", 3, 0, false)]
        public virtual DateTime attime
        {
            get { return _attime; }
            set { if (OnPropertyChanging(__.attime, value)) { _attime = value; OnPropertyChanged(__.attime); } }
        }

        private Int64 _id;
        /// <summary></summary>
        [DisplayName("id")]
        [Description("")]
        [DataObjectField(false, false, false, 19)]
        [BindColumn(2, "id", "", null, "bigint", 20, 0, false)]
        public virtual Int64 id
        {
            get { return _id; }
            set { if (OnPropertyChanging(__.id, value)) { _id = value; OnPropertyChanged(__.id); } }
        }

        private Int32 _itemId;
        /// <summary></summary>
        [DisplayName("itemId")]
        [Description("")]
        [DataObjectField(false, false, false, 10)]
        [BindColumn(3, "itemId", "", null, "int", 10, 0, false)]
        public virtual Int32 itemId
        {
            get { return _itemId; }
            set { if (OnPropertyChanging(__.itemId, value)) { _itemId = value; OnPropertyChanged(__.itemId); } }
        }

        private String _phone;
        /// <summary></summary>
        [DisplayName("phone")]
        [Description("")]
        [DataObjectField(false, false, false, 20)]
        [BindColumn(4, "phone", "", null, "nvarchar(20)", 0, 0, true)]
        public virtual String phone
        {
            get { return _phone; }
            set { if (OnPropertyChanging(__.phone, value)) { _phone = value; OnPropertyChanged(__.phone); } }
        }
        #endregion

        #region 获取/设置 字段值
        /// <summary>
        /// 获取/设置 字段值。
        /// 一个索引，基类使用反射实现。
        /// 派生实体类可重写该索引，以避免反射带来的性能损耗
        /// </summary>
        /// <param name="name">字段名</param>
        /// <returns></returns>
        public override Object this[String name]
        {
            get
            {
                switch (name)
                {
                    case __.attime : return _attime;
                    case __.id : return _id;
                    case __.itemId : return _itemId;
                    case __.phone : return _phone;
                    default: return base[name];
                }
            }
            set
            {
                switch (name)
                {
                    case __.attime : _attime = Convert.ToDateTime(value); break;
                    case __.id : _id = Convert.ToInt64(value); break;
                    case __.itemId : _itemId = Convert.ToInt32(value); break;
                    case __.phone : _phone = Convert.ToString(value); break;
                    default: base[name] = value; break;
                }
            }
        }
        #endregion

        #region 字段名
        /// <summary>取得mcsPhoneAble字段信息的快捷方式</summary>
        partial class _
        {
            ///<summary></summary>
            public static readonly Field attime = FindByName(__.attime);

            ///<summary></summary>
            public static readonly Field id = FindByName(__.id);

            ///<summary></summary>
            public static readonly Field itemId = FindByName(__.itemId);

            ///<summary></summary>
            public static readonly Field phone = FindByName(__.phone);

            static Field FindByName(String name) { return Meta.Table.FindByName(name); }
        }

        /// <summary>取得mcsPhoneAble字段名称的快捷方式</summary>
        partial class __
        {
            ///<summary></summary>
            public const String attime = "attime";

            ///<summary></summary>
            public const String id = "id";

            ///<summary></summary>
            public const String itemId = "itemId";

            ///<summary></summary>
            public const String phone = "phone";

        }
        #endregion
    }

    /// <summary>mcsPhoneAble接口</summary>
    /// <remarks></remarks>
    public partial interface ImcsPhoneAble
    {
        #region 属性
        /// <summary></summary>
        DateTime attime { get; set; }

        /// <summary></summary>
        Int64 id { get; set; }

        /// <summary></summary>
        Int32 itemId { get; set; }

        /// <summary></summary>
        String phone { get; set; }
        #endregion

        #region 获取/设置 字段值
        /// <summary>获取/设置 字段值。</summary>
        /// <param name="name">字段名</param>
        /// <returns></returns>
        Object this[String name] { get; set; }
        #endregion
    }
}