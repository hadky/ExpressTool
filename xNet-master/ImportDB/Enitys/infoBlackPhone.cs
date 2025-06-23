using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Xml.Serialization;
using XCode;
using XCode.Configuration;
using XCode.DataAccessLayer;

namespace yikaPoJie.Yika.Entity
{
    /// <summary>infoBlackPhone</summary>
    /// <remarks></remarks>
    [Serializable]
    [DataObject]
    [Description("")]
    [BindTable("infoBlackPhone", Description = "", ConnName = "Yika", DbType = DatabaseType.SqlServer)]
    public abstract partial class infoBlackPhone<TEntity> : IinfoBlackPhone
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

        private Int32 _itemid;
        /// <summary></summary>
        [DisplayName("itemid")]
        [Description("")]
        [DataObjectField(false, false, false, 10)]
        [BindColumn(3, "itemid", "", null, "int", 10, 0, false)]
        public virtual Int32 itemid
        {
            get { return _itemid; }
            set { if (OnPropertyChanging(__.itemid, value)) { _itemid = value; OnPropertyChanged(__.itemid); } }
        }

        private String _phone;
        /// <summary></summary>
        [DisplayName("phone")]
        [Description("")]
        [DataObjectField(false, false, false, 13)]
        [BindColumn(4, "phone", "", null, "nvarchar(13)", 0, 0, true)]
        public virtual String phone
        {
            get { return _phone; }
            set { if (OnPropertyChanging(__.phone, value)) { _phone = value; OnPropertyChanged(__.phone); } }
        }

        private Int64 _uid;
        /// <summary></summary>
        [DisplayName("uid")]
        [Description("")]
        [DataObjectField(false, false, false, 19)]
        [BindColumn(5, "uid", "", null, "bigint", 20, 0, false)]
        public virtual Int64 uid
        {
            get { return _uid; }
            set { if (OnPropertyChanging(__.uid, value)) { _uid = value; OnPropertyChanged(__.uid); } }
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
                    case __.itemid : return _itemid;
                    case __.phone : return _phone;
                    case __.uid : return _uid;
                    default: return base[name];
                }
            }
            set
            {
                switch (name)
                {
                    case __.attime : _attime = Convert.ToDateTime(value); break;
                    case __.id : _id = Convert.ToInt64(value); break;
                    case __.itemid : _itemid = Convert.ToInt32(value); break;
                    case __.phone : _phone = Convert.ToString(value); break;
                    case __.uid : _uid = Convert.ToInt64(value); break;
                    default: base[name] = value; break;
                }
            }
        }
        #endregion

        #region 字段名
        /// <summary>取得infoBlackPhone字段信息的快捷方式</summary>
        partial class _
        {
            ///<summary></summary>
            public static readonly Field attime = FindByName(__.attime);

            ///<summary></summary>
            public static readonly Field id = FindByName(__.id);

            ///<summary></summary>
            public static readonly Field itemid = FindByName(__.itemid);

            ///<summary></summary>
            public static readonly Field phone = FindByName(__.phone);

            ///<summary></summary>
            public static readonly Field uid = FindByName(__.uid);

            static Field FindByName(String name) { return Meta.Table.FindByName(name); }
        }

        /// <summary>取得infoBlackPhone字段名称的快捷方式</summary>
        partial class __
        {
            ///<summary></summary>
            public const String attime = "attime";

            ///<summary></summary>
            public const String id = "id";

            ///<summary></summary>
            public const String itemid = "itemid";

            ///<summary></summary>
            public const String phone = "phone";

            ///<summary></summary>
            public const String uid = "uid";

        }
        #endregion
    }

    /// <summary>infoBlackPhone接口</summary>
    /// <remarks></remarks>
    public partial interface IinfoBlackPhone
    {
        #region 属性
        /// <summary></summary>
        DateTime attime { get; set; }

        /// <summary></summary>
        Int64 id { get; set; }

        /// <summary></summary>
        Int32 itemid { get; set; }

        /// <summary></summary>
        String phone { get; set; }

        /// <summary></summary>
        Int64 uid { get; set; }
        #endregion

        #region 获取/设置 字段值
        /// <summary>获取/设置 字段值。</summary>
        /// <param name="name">字段名</param>
        /// <returns></returns>
        Object this[String name] { get; set; }
        #endregion
    }
}