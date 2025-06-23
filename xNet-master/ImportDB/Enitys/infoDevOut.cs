using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Xml.Serialization;
using XCode;
using XCode.Configuration;
using XCode.DataAccessLayer;

namespace yikaPoJie.Yika.Entity
{
    /// <summary>infoDevOut</summary>
    /// <remarks></remarks>
    [Serializable]
    [DataObject]
    [Description("")]
    [BindTable("infoDevOut", Description = "", ConnName = "Yika", DbType = DatabaseType.SqlServer)]
    public abstract partial class infoDevOut<TEntity> : IinfoDevOut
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

        private Int32 _aute;
        /// <summary></summary>
        [DisplayName("aute")]
        [Description("")]
        [DataObjectField(false, false, true, 10)]
        [BindColumn(2, "aute", "", null, "int", 10, 0, false)]
        public virtual Int32 aute
        {
            get { return _aute; }
            set { if (OnPropertyChanging(__.aute, value)) { _aute = value; OnPropertyChanged(__.aute); } }
        }

        private Int64 _devid;
        /// <summary></summary>
        [DisplayName("devid")]
        [Description("")]
        [DataObjectField(false, false, false, 19)]
        [BindColumn(3, "devid", "", null, "bigint", 20, 0, false)]
        public virtual Int64 devid
        {
            get { return _devid; }
            set { if (OnPropertyChanging(__.devid, value)) { _devid = value; OnPropertyChanged(__.devid); } }
        }

        private String _devName;
        /// <summary></summary>
        [DisplayName("devName")]
        [Description("")]
        [DataObjectField(false, false, false, 50)]
        [BindColumn(4, "devName", "", null, "varchar(50)", 0, 0, true)]
        public virtual String devName
        {
            get { return _devName; }
            set { if (OnPropertyChanging(__.devName, value)) { _devName = value; OnPropertyChanged(__.devName); } }
        }

        private Int64 _id;
        /// <summary></summary>
        [DisplayName("id")]
        [Description("")]
        [DataObjectField(false, false, false, 19)]
        [BindColumn(5, "id", "", null, "bigint", 20, 0, false)]
        public virtual Int64 id
        {
            get { return _id; }
            set { if (OnPropertyChanging(__.id, value)) { _id = value; OnPropertyChanged(__.id); } }
        }

        private String _ip;
        /// <summary></summary>
        [DisplayName("ip")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(6, "ip", "", null, "varchar(50)", 0, 0, true)]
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
        [BindColumn(7, "mcsdb", "", null, "varchar(50)", 0, 0, true)]
        public virtual String mcsdb
        {
            get { return _mcsdb; }
            set { if (OnPropertyChanging(__.mcsdb, value)) { _mcsdb = value; OnPropertyChanged(__.mcsdb); } }
        }

        private String _optmsg;
        /// <summary></summary>
        [DisplayName("optmsg")]
        [Description("")]
        [DataObjectField(false, false, true, 500)]
        [BindColumn(8, "optmsg", "", null, "varchar(500)", 0, 0, true)]
        public virtual String optmsg
        {
            get { return _optmsg; }
            set { if (OnPropertyChanging(__.optmsg, value)) { _optmsg = value; OnPropertyChanged(__.optmsg); } }
        }

        private DateTime _opttime;
        /// <summary></summary>
        [DisplayName("opttime")]
        [Description("")]
        [DataObjectField(false, false, true, 3)]
        [BindColumn(9, "opttime", "", null, "datetime", 3, 0, false)]
        public virtual DateTime opttime
        {
            get { return _opttime; }
            set { if (OnPropertyChanging(__.opttime, value)) { _opttime = value; OnPropertyChanged(__.opttime); } }
        }

        private Decimal _Price;
        /// <summary></summary>
        [DisplayName("Price")]
        [Description("")]
        [DataObjectField(false, false, false, 9)]
        [BindColumn(10, "Price", "", null, "decimal", 9, 2, false)]
        public virtual Decimal Price
        {
            get { return _Price; }
            set { if (OnPropertyChanging(__.Price, value)) { _Price = value; OnPropertyChanged(__.Price); } }
        }

        private Int32 _state;
        /// <summary></summary>
        [DisplayName("state")]
        [Description("")]
        [DataObjectField(false, false, false, 10)]
        [BindColumn(11, "state", "", null, "int", 10, 0, false)]
        public virtual Int32 state
        {
            get { return _state; }
            set { if (OnPropertyChanging(__.state, value)) { _state = value; OnPropertyChanged(__.state); } }
        }

        private Int32 _userType;
        /// <summary></summary>
        [DisplayName("userType")]
        [Description("")]
        [DataObjectField(false, false, false, 10)]
        [BindColumn(12, "userType", "", null, "int", 10, 0, false)]
        public virtual Int32 userType
        {
            get { return _userType; }
            set { if (OnPropertyChanging(__.userType, value)) { _userType = value; OnPropertyChanged(__.userType); } }
        }

        private Int64 _WebID;
        /// <summary></summary>
        [DisplayName("WebID")]
        [Description("")]
        [DataObjectField(false, false, true, 19)]
        [BindColumn(13, "WebID", "", null, "bigint", 20, 0, false)]
        public virtual Int64 WebID
        {
            get { return _WebID; }
            set { if (OnPropertyChanging(__.WebID, value)) { _WebID = value; OnPropertyChanged(__.WebID); } }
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
                    case __.aute : return _aute;
                    case __.devid : return _devid;
                    case __.devName : return _devName;
                    case __.id : return _id;
                    case __.ip : return _ip;
                    case __.mcsdb : return _mcsdb;
                    case __.optmsg : return _optmsg;
                    case __.opttime : return _opttime;
                    case __.Price : return _Price;
                    case __.state : return _state;
                    case __.userType : return _userType;
                    case __.WebID : return _WebID;
                    default: return base[name];
                }
            }
            set
            {
                switch (name)
                {
                    case __.attime : _attime = Convert.ToDateTime(value); break;
                    case __.aute : _aute = Convert.ToInt32(value); break;
                    case __.devid : _devid = Convert.ToInt64(value); break;
                    case __.devName : _devName = Convert.ToString(value); break;
                    case __.id : _id = Convert.ToInt64(value); break;
                    case __.ip : _ip = Convert.ToString(value); break;
                    case __.mcsdb : _mcsdb = Convert.ToString(value); break;
                    case __.optmsg : _optmsg = Convert.ToString(value); break;
                    case __.opttime : _opttime = Convert.ToDateTime(value); break;
                    case __.Price : _Price = Convert.ToDecimal(value); break;
                    case __.state : _state = Convert.ToInt32(value); break;
                    case __.userType : _userType = Convert.ToInt32(value); break;
                    case __.WebID : _WebID = Convert.ToInt64(value); break;
                    default: base[name] = value; break;
                }
            }
        }
        #endregion

        #region 字段名
        /// <summary>取得infoDevOut字段信息的快捷方式</summary>
        partial class _
        {
            ///<summary></summary>
            public static readonly Field attime = FindByName(__.attime);

            ///<summary></summary>
            public static readonly Field aute = FindByName(__.aute);

            ///<summary></summary>
            public static readonly Field devid = FindByName(__.devid);

            ///<summary></summary>
            public static readonly Field devName = FindByName(__.devName);

            ///<summary></summary>
            public static readonly Field id = FindByName(__.id);

            ///<summary></summary>
            public static readonly Field ip = FindByName(__.ip);

            ///<summary></summary>
            public static readonly Field mcsdb = FindByName(__.mcsdb);

            ///<summary></summary>
            public static readonly Field optmsg = FindByName(__.optmsg);

            ///<summary></summary>
            public static readonly Field opttime = FindByName(__.opttime);

            ///<summary></summary>
            public static readonly Field Price = FindByName(__.Price);

            ///<summary></summary>
            public static readonly Field state = FindByName(__.state);

            ///<summary></summary>
            public static readonly Field userType = FindByName(__.userType);

            ///<summary></summary>
            public static readonly Field WebID = FindByName(__.WebID);

            static Field FindByName(String name) { return Meta.Table.FindByName(name); }
        }

        /// <summary>取得infoDevOut字段名称的快捷方式</summary>
        partial class __
        {
            ///<summary></summary>
            public const String attime = "attime";

            ///<summary></summary>
            public const String aute = "aute";

            ///<summary></summary>
            public const String devid = "devid";

            ///<summary></summary>
            public const String devName = "devName";

            ///<summary></summary>
            public const String id = "id";

            ///<summary></summary>
            public const String ip = "ip";

            ///<summary></summary>
            public const String mcsdb = "mcsdb";

            ///<summary></summary>
            public const String optmsg = "optmsg";

            ///<summary></summary>
            public const String opttime = "opttime";

            ///<summary></summary>
            public const String Price = "Price";

            ///<summary></summary>
            public const String state = "state";

            ///<summary></summary>
            public const String userType = "userType";

            ///<summary></summary>
            public const String WebID = "WebID";

        }
        #endregion
    }

    /// <summary>infoDevOut接口</summary>
    /// <remarks></remarks>
    public partial interface IinfoDevOut
    {
        #region 属性
        /// <summary></summary>
        DateTime attime { get; set; }

        /// <summary></summary>
        Int32 aute { get; set; }

        /// <summary></summary>
        Int64 devid { get; set; }

        /// <summary></summary>
        String devName { get; set; }

        /// <summary></summary>
        Int64 id { get; set; }

        /// <summary></summary>
        String ip { get; set; }

        /// <summary></summary>
        String mcsdb { get; set; }

        /// <summary></summary>
        String optmsg { get; set; }

        /// <summary></summary>
        DateTime opttime { get; set; }

        /// <summary></summary>
        Decimal Price { get; set; }

        /// <summary></summary>
        Int32 state { get; set; }

        /// <summary></summary>
        Int32 userType { get; set; }

        /// <summary></summary>
        Int64 WebID { get; set; }
        #endregion

        #region 获取/设置 字段值
        /// <summary>获取/设置 字段值。</summary>
        /// <param name="name">字段名</param>
        /// <returns></returns>
        Object this[String name] { get; set; }
        #endregion
    }
}