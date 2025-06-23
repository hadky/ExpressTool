using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Xml.Serialization;
using XCode;
using XCode.Configuration;
using XCode.DataAccessLayer;

namespace yikaPoJie.Yika.Entity
{
    /// <summary>z_ActiveItem</summary>
    /// <remarks></remarks>
    [Serializable]
    [DataObject]
    [Description("")]
    [BindTable("z_ActiveItem", Description = "", ConnName = "Yika", DbType = DatabaseType.SqlServer)]
    public abstract partial class z_ActiveItem<TEntity> : Iz_ActiveItem
    {
        #region 属性
        private Int64 _ActiveItemId;
        /// <summary></summary>
        [DisplayName("ActiveItemId")]
        [Description("")]
        [DataObjectField(false, false, false, 19)]
        [BindColumn(1, "ActiveItemId", "", null, "bigint", 20, 0, false)]
        public virtual Int64 ActiveItemId
        {
            get { return _ActiveItemId; }
            set { if (OnPropertyChanging(__.ActiveItemId, value)) { _ActiveItemId = value; OnPropertyChanged(__.ActiveItemId); } }
        }

        private DateTime _CreateDatetime;
        /// <summary></summary>
        [DisplayName("CreateDatetime")]
        [Description("")]
        [DataObjectField(false, false, true, 3)]
        [BindColumn(2, "CreateDatetime", "", null, "datetime", 3, 0, false)]
        public virtual DateTime CreateDatetime
        {
            get { return _CreateDatetime; }
            set { if (OnPropertyChanging(__.CreateDatetime, value)) { _CreateDatetime = value; OnPropertyChanged(__.CreateDatetime); } }
        }

        private Int32 _ItemId;
        /// <summary></summary>
        [DisplayName("ItemId")]
        [Description("")]
        [DataObjectField(false, false, false, 10)]
        [BindColumn(3, "ItemId", "", null, "int", 10, 0, false)]
        public virtual Int32 ItemId
        {
            get { return _ItemId; }
            set { if (OnPropertyChanging(__.ItemId, value)) { _ItemId = value; OnPropertyChanged(__.ItemId); } }
        }

        private Int64 _McsDevUserId;
        /// <summary></summary>
        [DisplayName("McsDevUserId")]
        [Description("")]
        [DataObjectField(false, false, false, 19)]
        [BindColumn(4, "McsDevUserId", "", null, "bigint", 20, 0, false)]
        public virtual Int64 McsDevUserId
        {
            get { return _McsDevUserId; }
            set { if (OnPropertyChanging(__.McsDevUserId, value)) { _McsDevUserId = value; OnPropertyChanged(__.McsDevUserId); } }
        }

        private String _McsDevUserToken;
        /// <summary></summary>
        [DisplayName("McsDevUserToken")]
        [Description("")]
        [DataObjectField(false, false, false, 50)]
        [BindColumn(5, "McsDevUserToken", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String McsDevUserToken
        {
            get { return _McsDevUserToken; }
            set { if (OnPropertyChanging(__.McsDevUserToken, value)) { _McsDevUserToken = value; OnPropertyChanged(__.McsDevUserToken); } }
        }

        private Int64 _McsUserId;
        /// <summary></summary>
        [DisplayName("McsUserId")]
        [Description("")]
        [DataObjectField(false, false, true, 19)]
        [BindColumn(6, "McsUserId", "", null, "bigint", 20, 0, false)]
        public virtual Int64 McsUserId
        {
            get { return _McsUserId; }
            set { if (OnPropertyChanging(__.McsUserId, value)) { _McsUserId = value; OnPropertyChanged(__.McsUserId); } }
        }

        private String _McsUserToken;
        /// <summary></summary>
        [DisplayName("McsUserToken")]
        [Description("")]
        [DataObjectField(false, false, false, 50)]
        [BindColumn(7, "McsUserToken", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String McsUserToken
        {
            get { return _McsUserToken; }
            set { if (OnPropertyChanging(__.McsUserToken, value)) { _McsUserToken = value; OnPropertyChanged(__.McsUserToken); } }
        }

        private Int64 _Phone;
        /// <summary></summary>
        [DisplayName("Phone")]
        [Description("")]
        [DataObjectField(false, false, false, 19)]
        [BindColumn(8, "Phone", "", null, "bigint", 20, 0, false)]
        public virtual Int64 Phone
        {
            get { return _Phone; }
            set { if (OnPropertyChanging(__.Phone, value)) { _Phone = value; OnPropertyChanged(__.Phone); } }
        }

        private DateTime _UpdateDatetime;
        /// <summary></summary>
        [DisplayName("UpdateDatetime")]
        [Description("")]
        [DataObjectField(false, false, true, 3)]
        [BindColumn(9, "UpdateDatetime", "", null, "datetime", 3, 0, false)]
        public virtual DateTime UpdateDatetime
        {
            get { return _UpdateDatetime; }
            set { if (OnPropertyChanging(__.UpdateDatetime, value)) { _UpdateDatetime = value; OnPropertyChanged(__.UpdateDatetime); } }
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
                    case __.ActiveItemId : return _ActiveItemId;
                    case __.CreateDatetime : return _CreateDatetime;
                    case __.ItemId : return _ItemId;
                    case __.McsDevUserId : return _McsDevUserId;
                    case __.McsDevUserToken : return _McsDevUserToken;
                    case __.McsUserId : return _McsUserId;
                    case __.McsUserToken : return _McsUserToken;
                    case __.Phone : return _Phone;
                    case __.UpdateDatetime : return _UpdateDatetime;
                    default: return base[name];
                }
            }
            set
            {
                switch (name)
                {
                    case __.ActiveItemId : _ActiveItemId = Convert.ToInt64(value); break;
                    case __.CreateDatetime : _CreateDatetime = Convert.ToDateTime(value); break;
                    case __.ItemId : _ItemId = Convert.ToInt32(value); break;
                    case __.McsDevUserId : _McsDevUserId = Convert.ToInt64(value); break;
                    case __.McsDevUserToken : _McsDevUserToken = Convert.ToString(value); break;
                    case __.McsUserId : _McsUserId = Convert.ToInt64(value); break;
                    case __.McsUserToken : _McsUserToken = Convert.ToString(value); break;
                    case __.Phone : _Phone = Convert.ToInt64(value); break;
                    case __.UpdateDatetime : _UpdateDatetime = Convert.ToDateTime(value); break;
                    default: base[name] = value; break;
                }
            }
        }
        #endregion

        #region 字段名
        /// <summary>取得z_ActiveItem字段信息的快捷方式</summary>
        partial class _
        {
            ///<summary></summary>
            public static readonly Field ActiveItemId = FindByName(__.ActiveItemId);

            ///<summary></summary>
            public static readonly Field CreateDatetime = FindByName(__.CreateDatetime);

            ///<summary></summary>
            public static readonly Field ItemId = FindByName(__.ItemId);

            ///<summary></summary>
            public static readonly Field McsDevUserId = FindByName(__.McsDevUserId);

            ///<summary></summary>
            public static readonly Field McsDevUserToken = FindByName(__.McsDevUserToken);

            ///<summary></summary>
            public static readonly Field McsUserId = FindByName(__.McsUserId);

            ///<summary></summary>
            public static readonly Field McsUserToken = FindByName(__.McsUserToken);

            ///<summary></summary>
            public static readonly Field Phone = FindByName(__.Phone);

            ///<summary></summary>
            public static readonly Field UpdateDatetime = FindByName(__.UpdateDatetime);

            static Field FindByName(String name) { return Meta.Table.FindByName(name); }
        }

        /// <summary>取得z_ActiveItem字段名称的快捷方式</summary>
        partial class __
        {
            ///<summary></summary>
            public const String ActiveItemId = "ActiveItemId";

            ///<summary></summary>
            public const String CreateDatetime = "CreateDatetime";

            ///<summary></summary>
            public const String ItemId = "ItemId";

            ///<summary></summary>
            public const String McsDevUserId = "McsDevUserId";

            ///<summary></summary>
            public const String McsDevUserToken = "McsDevUserToken";

            ///<summary></summary>
            public const String McsUserId = "McsUserId";

            ///<summary></summary>
            public const String McsUserToken = "McsUserToken";

            ///<summary></summary>
            public const String Phone = "Phone";

            ///<summary></summary>
            public const String UpdateDatetime = "UpdateDatetime";

        }
        #endregion
    }

    /// <summary>z_ActiveItem接口</summary>
    /// <remarks></remarks>
    public partial interface Iz_ActiveItem
    {
        #region 属性
        /// <summary></summary>
        Int64 ActiveItemId { get; set; }

        /// <summary></summary>
        DateTime CreateDatetime { get; set; }

        /// <summary></summary>
        Int32 ItemId { get; set; }

        /// <summary></summary>
        Int64 McsDevUserId { get; set; }

        /// <summary></summary>
        String McsDevUserToken { get; set; }

        /// <summary></summary>
        Int64 McsUserId { get; set; }

        /// <summary></summary>
        String McsUserToken { get; set; }

        /// <summary></summary>
        Int64 Phone { get; set; }

        /// <summary></summary>
        DateTime UpdateDatetime { get; set; }
        #endregion

        #region 获取/设置 字段值
        /// <summary>获取/设置 字段值。</summary>
        /// <param name="name">字段名</param>
        /// <returns></returns>
        Object this[String name] { get; set; }
        #endregion
    }
}