using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Xml.Serialization;
using XCode;
using XCode.Configuration;
using XCode.DataAccessLayer;

namespace yikaPoJie.Yika.Entity
{
    /// <summary>mcsUserItem</summary>
    /// <remarks></remarks>
    [Serializable]
    [DataObject]
    [Description("")]
    [BindTable("mcsUserItem", Description = "", ConnName = "Yika", DbType = DatabaseType.SqlServer)]
    public abstract partial class mcsUserItem<TEntity> : ImcsUserItem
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

        private Int64 _ID;
        /// <summary></summary>
        [DisplayName("ID")]
        [Description("")]
        [DataObjectField(false, false, false, 19)]
        [BindColumn(2, "ID", "", null, "bigint", 20, 0, false)]
        public virtual Int64 ID
        {
            get { return _ID; }
            set { if (OnPropertyChanging(__.ID, value)) { _ID = value; OnPropertyChanged(__.ID); } }
        }

        private Int64 _ItemID;
        /// <summary></summary>
        [DisplayName("ItemID")]
        [Description("")]
        [DataObjectField(false, false, false, 19)]
        [BindColumn(3, "ItemID", "", null, "bigint", 20, 0, false)]
        public virtual Int64 ItemID
        {
            get { return _ItemID; }
            set { if (OnPropertyChanging(__.ItemID, value)) { _ItemID = value; OnPropertyChanged(__.ItemID); } }
        }

        private String _mcsdb;
        /// <summary></summary>
        [DisplayName("mcsdb")]
        [Description("")]
        [DataObjectField(false, false, false, 10)]
        [BindColumn(4, "mcsdb", "", null, "nvarchar(10)", 0, 0, true)]
        public virtual String mcsdb
        {
            get { return _mcsdb; }
            set { if (OnPropertyChanging(__.mcsdb, value)) { _mcsdb = value; OnPropertyChanged(__.mcsdb); } }
        }

        private Int64 _state;
        /// <summary></summary>
        [DisplayName("state")]
        [Description("")]
        [DataObjectField(false, false, false, 19)]
        [BindColumn(5, "state", "", null, "bigint", 20, 0, false)]
        public virtual Int64 state
        {
            get { return _state; }
            set { if (OnPropertyChanging(__.state, value)) { _state = value; OnPropertyChanged(__.state); } }
        }

        private Int64 _UID;
        /// <summary></summary>
        [DisplayName("UID")]
        [Description("")]
        [DataObjectField(false, false, false, 19)]
        [BindColumn(6, "UID", "", null, "bigint", 20, 0, false)]
        public virtual Int64 UID
        {
            get { return _UID; }
            set { if (OnPropertyChanging(__.UID, value)) { _UID = value; OnPropertyChanged(__.UID); } }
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
                    case __.ID : return _ID;
                    case __.ItemID : return _ItemID;
                    case __.mcsdb : return _mcsdb;
                    case __.state : return _state;
                    case __.UID : return _UID;
                    default: return base[name];
                }
            }
            set
            {
                switch (name)
                {
                    case __.attime : _attime = Convert.ToDateTime(value); break;
                    case __.ID : _ID = Convert.ToInt64(value); break;
                    case __.ItemID : _ItemID = Convert.ToInt64(value); break;
                    case __.mcsdb : _mcsdb = Convert.ToString(value); break;
                    case __.state : _state = Convert.ToInt64(value); break;
                    case __.UID : _UID = Convert.ToInt64(value); break;
                    default: base[name] = value; break;
                }
            }
        }
        #endregion

        #region 字段名
        /// <summary>取得mcsUserItem字段信息的快捷方式</summary>
        partial class _
        {
            ///<summary></summary>
            public static readonly Field attime = FindByName(__.attime);

            ///<summary></summary>
            public static readonly Field ID = FindByName(__.ID);

            ///<summary></summary>
            public static readonly Field ItemID = FindByName(__.ItemID);

            ///<summary></summary>
            public static readonly Field mcsdb = FindByName(__.mcsdb);

            ///<summary></summary>
            public static readonly Field state = FindByName(__.state);

            ///<summary></summary>
            public static readonly Field UID = FindByName(__.UID);

            static Field FindByName(String name) { return Meta.Table.FindByName(name); }
        }

        /// <summary>取得mcsUserItem字段名称的快捷方式</summary>
        partial class __
        {
            ///<summary></summary>
            public const String attime = "attime";

            ///<summary></summary>
            public const String ID = "ID";

            ///<summary></summary>
            public const String ItemID = "ItemID";

            ///<summary></summary>
            public const String mcsdb = "mcsdb";

            ///<summary></summary>
            public const String state = "state";

            ///<summary></summary>
            public const String UID = "UID";

        }
        #endregion
    }

    /// <summary>mcsUserItem接口</summary>
    /// <remarks></remarks>
    public partial interface ImcsUserItem
    {
        #region 属性
        /// <summary></summary>
        DateTime attime { get; set; }

        /// <summary></summary>
        Int64 ID { get; set; }

        /// <summary></summary>
        Int64 ItemID { get; set; }

        /// <summary></summary>
        String mcsdb { get; set; }

        /// <summary></summary>
        Int64 state { get; set; }

        /// <summary></summary>
        Int64 UID { get; set; }
        #endregion

        #region 获取/设置 字段值
        /// <summary>获取/设置 字段值。</summary>
        /// <param name="name">字段名</param>
        /// <returns></returns>
        Object this[String name] { get; set; }
        #endregion
    }
}