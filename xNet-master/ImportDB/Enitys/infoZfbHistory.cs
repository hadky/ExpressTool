using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Xml.Serialization;
using XCode;
using XCode.Configuration;
using XCode.DataAccessLayer;

namespace yikaPoJie.Yika.Entity
{
    /// <summary>infoZfbHistory</summary>
    /// <remarks></remarks>
    [Serializable]
    [DataObject]
    [Description("")]
    [BindTable("infoZfbHistory", Description = "", ConnName = "Yika", DbType = DatabaseType.SqlServer)]
    public abstract partial class infoZfbHistory<TEntity> : IinfoZfbHistory
    {
        #region 属性
        private DateTime _attime;
        /// <summary></summary>
        [DisplayName("attime")]
        [Description("")]
        [DataObjectField(false, false, true, 3)]
        [BindColumn(1, "attime", "", null, "datetime", 3, 0, false)]
        public virtual DateTime attime
        {
            get { return _attime; }
            set { if (OnPropertyChanging(__.attime, value)) { _attime = value; OnPropertyChanged(__.attime); } }
        }

        private String _BuyerAccount;
        /// <summary></summary>
        [DisplayName("BuyerAccount")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(2, "BuyerAccount", "", null, "varchar(50)", 0, 0, true)]
        public virtual String BuyerAccount
        {
            get { return _BuyerAccount; }
            set { if (OnPropertyChanging(__.BuyerAccount, value)) { _BuyerAccount = value; OnPropertyChanged(__.BuyerAccount); } }
        }

        private String _ip;
        /// <summary></summary>
        [DisplayName("ip")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(3, "ip", "", null, "varchar(50)", 0, 0, true)]
        public virtual String ip
        {
            get { return _ip; }
            set { if (OnPropertyChanging(__.ip, value)) { _ip = value; OnPropertyChanged(__.ip); } }
        }

        private String _mcsdb;
        /// <summary></summary>
        [DisplayName("mcsdb")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(4, "mcsdb", "", null, "varchar(50)", 0, 0, true)]
        public virtual String mcsdb
        {
            get { return _mcsdb; }
            set { if (OnPropertyChanging(__.mcsdb, value)) { _mcsdb = value; OnPropertyChanged(__.mcsdb); } }
        }

        private String _TradeStatus;
        /// <summary></summary>
        [DisplayName("TradeStatus")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(5, "TradeStatus", "", null, "varchar(50)", 0, 0, true)]
        public virtual String TradeStatus
        {
            get { return _TradeStatus; }
            set { if (OnPropertyChanging(__.TradeStatus, value)) { _TradeStatus = value; OnPropertyChanged(__.TradeStatus); } }
        }

        private String _TradeType;
        /// <summary></summary>
        [DisplayName("TradeType")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(6, "TradeType", "", null, "varchar(50)", 0, 0, true)]
        public virtual String TradeType
        {
            get { return _TradeType; }
            set { if (OnPropertyChanging(__.TradeType, value)) { _TradeType = value; OnPropertyChanged(__.TradeType); } }
        }

        private String _username;
        /// <summary></summary>
        [DisplayName("username")]
        [Description("")]
        [DataObjectField(false, false, false, 50)]
        [BindColumn(7, "username", "", null, "varchar(50)", 0, 0, true)]
        public virtual String username
        {
            get { return _username; }
            set { if (OnPropertyChanging(__.username, value)) { _username = value; OnPropertyChanged(__.username); } }
        }

        private Int64 _WebId;
        /// <summary></summary>
        [DisplayName("WebId")]
        [Description("")]
        [DataObjectField(false, false, true, 19)]
        [BindColumn(8, "WebId", "", null, "bigint", 20, 0, false)]
        public virtual Int64 WebId
        {
            get { return _WebId; }
            set { if (OnPropertyChanging(__.WebId, value)) { _WebId = value; OnPropertyChanged(__.WebId); } }
        }

        private Decimal _zfb_fee;
        /// <summary></summary>
        [DisplayName("zfb_fee")]
        [Description("")]
        [DataObjectField(false, false, false, 9)]
        [BindColumn(9, "zfb_fee", "", null, "decimal", 9, 2, false)]
        public virtual Decimal zfb_fee
        {
            get { return _zfb_fee; }
            set { if (OnPropertyChanging(__.zfb_fee, value)) { _zfb_fee = value; OnPropertyChanged(__.zfb_fee); } }
        }

        private String _zfb_no;
        /// <summary></summary>
        [DisplayName("zfb_no")]
        [Description("")]
        [DataObjectField(false, false, false, 50)]
        [BindColumn(10, "zfb_no", "", null, "varchar(50)", 0, 0, true)]
        public virtual String zfb_no
        {
            get { return _zfb_no; }
            set { if (OnPropertyChanging(__.zfb_no, value)) { _zfb_no = value; OnPropertyChanged(__.zfb_no); } }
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
                    case __.BuyerAccount : return _BuyerAccount;
                    case __.ip : return _ip;
                    case __.mcsdb : return _mcsdb;
                    case __.TradeStatus : return _TradeStatus;
                    case __.TradeType : return _TradeType;
                    case __.username : return _username;
                    case __.WebId : return _WebId;
                    case __.zfb_fee : return _zfb_fee;
                    case __.zfb_no : return _zfb_no;
                    default: return base[name];
                }
            }
            set
            {
                switch (name)
                {
                    case __.attime : _attime = Convert.ToDateTime(value); break;
                    case __.BuyerAccount : _BuyerAccount = Convert.ToString(value); break;
                    case __.ip : _ip = Convert.ToString(value); break;
                    case __.mcsdb : _mcsdb = Convert.ToString(value); break;
                    case __.TradeStatus : _TradeStatus = Convert.ToString(value); break;
                    case __.TradeType : _TradeType = Convert.ToString(value); break;
                    case __.username : _username = Convert.ToString(value); break;
                    case __.WebId : _WebId = Convert.ToInt64(value); break;
                    case __.zfb_fee : _zfb_fee = Convert.ToDecimal(value); break;
                    case __.zfb_no : _zfb_no = Convert.ToString(value); break;
                    default: base[name] = value; break;
                }
            }
        }
        #endregion

        #region 字段名
        /// <summary>取得infoZfbHistory字段信息的快捷方式</summary>
        partial class _
        {
            ///<summary></summary>
            public static readonly Field attime = FindByName(__.attime);

            ///<summary></summary>
            public static readonly Field BuyerAccount = FindByName(__.BuyerAccount);

            ///<summary></summary>
            public static readonly Field ip = FindByName(__.ip);

            ///<summary></summary>
            public static readonly Field mcsdb = FindByName(__.mcsdb);

            ///<summary></summary>
            public static readonly Field TradeStatus = FindByName(__.TradeStatus);

            ///<summary></summary>
            public static readonly Field TradeType = FindByName(__.TradeType);

            ///<summary></summary>
            public static readonly Field username = FindByName(__.username);

            ///<summary></summary>
            public static readonly Field WebId = FindByName(__.WebId);

            ///<summary></summary>
            public static readonly Field zfb_fee = FindByName(__.zfb_fee);

            ///<summary></summary>
            public static readonly Field zfb_no = FindByName(__.zfb_no);

            static Field FindByName(String name) { return Meta.Table.FindByName(name); }
        }

        /// <summary>取得infoZfbHistory字段名称的快捷方式</summary>
        partial class __
        {
            ///<summary></summary>
            public const String attime = "attime";

            ///<summary></summary>
            public const String BuyerAccount = "BuyerAccount";

            ///<summary></summary>
            public const String ip = "ip";

            ///<summary></summary>
            public const String mcsdb = "mcsdb";

            ///<summary></summary>
            public const String TradeStatus = "TradeStatus";

            ///<summary></summary>
            public const String TradeType = "TradeType";

            ///<summary></summary>
            public const String username = "username";

            ///<summary></summary>
            public const String WebId = "WebId";

            ///<summary></summary>
            public const String zfb_fee = "zfb_fee";

            ///<summary></summary>
            public const String zfb_no = "zfb_no";

        }
        #endregion
    }

    /// <summary>infoZfbHistory接口</summary>
    /// <remarks></remarks>
    public partial interface IinfoZfbHistory
    {
        #region 属性
        /// <summary></summary>
        DateTime attime { get; set; }

        /// <summary></summary>
        String BuyerAccount { get; set; }

        /// <summary></summary>
        String ip { get; set; }

        /// <summary></summary>
        String mcsdb { get; set; }

        /// <summary></summary>
        String TradeStatus { get; set; }

        /// <summary></summary>
        String TradeType { get; set; }

        /// <summary></summary>
        String username { get; set; }

        /// <summary></summary>
        Int64 WebId { get; set; }

        /// <summary></summary>
        Decimal zfb_fee { get; set; }

        /// <summary></summary>
        String zfb_no { get; set; }
        #endregion

        #region 获取/设置 字段值
        /// <summary>获取/设置 字段值。</summary>
        /// <param name="name">字段名</param>
        /// <returns></returns>
        Object this[String name] { get; set; }
        #endregion
    }
}