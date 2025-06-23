using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Xml.Serialization;
using XCode;
using XCode.Configuration;
using XCode.DataAccessLayer;

namespace yikaPoJie.Yika.Entity
{
    /// <summary>mcsUser</summary>
    /// <remarks></remarks>
    [Serializable]
    [DataObject]
    [Description("")]
    [BindTable("mcsUser", Description = "", ConnName = "Yika", DbType = DatabaseType.SqlServer)]
    public abstract partial class mcsUser<TEntity> : ImcsUser
    {
        #region 属性
        private String _alipayUser;
        /// <summary></summary>
        [DisplayName("alipayUser")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(1, "alipayUser", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String alipayUser
        {
            get { return _alipayUser; }
            set { if (OnPropertyChanging(__.alipayUser, value)) { _alipayUser = value; OnPropertyChanged(__.alipayUser); } }
        }

        private DateTime _attime;
        /// <summary></summary>
        [DisplayName("attime")]
        [Description("")]
        [DataObjectField(false, false, false, 3)]
        [BindColumn(2, "attime", "", null, "datetime", 3, 0, false)]
        public virtual DateTime attime
        {
            get { return _attime; }
            set { if (OnPropertyChanging(__.attime, value)) { _attime = value; OnPropertyChanged(__.attime); } }
        }

        private Decimal _balance;
        /// <summary></summary>
        [DisplayName("balance")]
        [Description("")]
        [DataObjectField(false, false, false, 9)]
        [BindColumn(3, "balance", "", null, "decimal", 9, 2, false)]
        public virtual Decimal balance
        {
            get { return _balance; }
            set { if (OnPropertyChanging(__.balance, value)) { _balance = value; OnPropertyChanged(__.balance); } }
        }

        private Int32 _classId;
        /// <summary></summary>
        [DisplayName("classId")]
        [Description("")]
        [DataObjectField(false, false, false, 10)]
        [BindColumn(4, "classId", "", null, "int", 10, 0, false)]
        public virtual Int32 classId
        {
            get { return _classId; }
            set { if (OnPropertyChanging(__.classId, value)) { _classId = value; OnPropertyChanged(__.classId); } }
        }

        private String _email;
        /// <summary></summary>
        [DisplayName("email")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(5, "email", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String email
        {
            get { return _email; }
            set { if (OnPropertyChanging(__.email, value)) { _email = value; OnPropertyChanged(__.email); } }
        }

        private Int64 _id;
        /// <summary></summary>
        [DisplayName("id")]
        [Description("")]
        [DataObjectField(false, false, false, 19)]
        [BindColumn(6, "id", "", null, "bigint", 20, 0, false)]
        public virtual Int64 id
        {
            get { return _id; }
            set { if (OnPropertyChanging(__.id, value)) { _id = value; OnPropertyChanged(__.id); } }
        }

        private Int32 _isUse;
        /// <summary></summary>
        [DisplayName("isUse")]
        [Description("")]
        [DataObjectField(false, false, false, 10)]
        [BindColumn(7, "isUse", "", null, "int", 10, 0, false)]
        public virtual Int32 isUse
        {
            get { return _isUse; }
            set { if (OnPropertyChanging(__.isUse, value)) { _isUse = value; OnPropertyChanged(__.isUse); } }
        }

        private String _ItemSale;
        /// <summary></summary>
        [DisplayName("ItemSale")]
        [Description("")]
        [DataObjectField(false, false, true, 255)]
        [BindColumn(8, "ItemSale", "", null, "nvarchar(255)", 0, 0, true)]
        public virtual String ItemSale
        {
            get { return _ItemSale; }
            set { if (OnPropertyChanging(__.ItemSale, value)) { _ItemSale = value; OnPropertyChanged(__.ItemSale); } }
        }

        private String _onlyDevID;
        /// <summary></summary>
        [DisplayName("onlyDevID")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(9, "onlyDevID", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String onlyDevID
        {
            get { return _onlyDevID; }
            set { if (OnPropertyChanging(__.onlyDevID, value)) { _onlyDevID = value; OnPropertyChanged(__.onlyDevID); } }
        }

        private String _phone;
        /// <summary></summary>
        [DisplayName("phone")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(10, "phone", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String phone
        {
            get { return _phone; }
            set { if (OnPropertyChanging(__.phone, value)) { _phone = value; OnPropertyChanged(__.phone); } }
        }

        private Decimal _point;
        /// <summary></summary>
        [DisplayName("point")]
        [Description("")]
        [DataObjectField(false, false, false, 9)]
        [BindColumn(11, "point", "", null, "decimal", 9, 2, false)]
        public virtual Decimal point
        {
            get { return _point; }
            set { if (OnPropertyChanging(__.point, value)) { _point = value; OnPropertyChanged(__.point); } }
        }

        private String _pwd;
        /// <summary></summary>
        [DisplayName("pwd")]
        [Description("")]
        [DataObjectField(false, false, false, 50)]
        [BindColumn(12, "pwd", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String pwd
        {
            get { return _pwd; }
            set { if (OnPropertyChanging(__.pwd, value)) { _pwd = value; OnPropertyChanged(__.pwd); } }
        }

        private String _qq;
        /// <summary></summary>
        [DisplayName("qq")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(13, "qq", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String qq
        {
            get { return _qq; }
            set { if (OnPropertyChanging(__.qq, value)) { _qq = value; OnPropertyChanged(__.qq); } }
        }

        private String _regip;
        /// <summary></summary>
        [DisplayName("regip")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(14, "regip", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String regip
        {
            get { return _regip; }
            set { if (OnPropertyChanging(__.regip, value)) { _regip = value; OnPropertyChanged(__.regip); } }
        }

        private Decimal _sbalance;
        /// <summary></summary>
        [DisplayName("sbalance")]
        [Description("")]
        [DataObjectField(false, false, true, 9)]
        [BindColumn(15, "sbalance", "", null, "decimal", 9, 2, false)]
        public virtual Decimal sbalance
        {
            get { return _sbalance; }
            set { if (OnPropertyChanging(__.sbalance, value)) { _sbalance = value; OnPropertyChanged(__.sbalance); } }
        }

        private Int64 _superId;
        /// <summary></summary>
        [DisplayName("superId")]
        [Description("")]
        [DataObjectField(false, false, true, 19)]
        [BindColumn(16, "superId", "", null, "bigint", 20, 0, false)]
        public virtual Int64 superId
        {
            get { return _superId; }
            set { if (OnPropertyChanging(__.superId, value)) { _superId = value; OnPropertyChanged(__.superId); } }
        }

        private Decimal _superIncome;
        /// <summary></summary>
        [DisplayName("superIncome")]
        [Description("")]
        [DataObjectField(false, false, true, 9)]
        [BindColumn(17, "superIncome", "", null, "decimal", 9, 2, false)]
        public virtual Decimal superIncome
        {
            get { return _superIncome; }
            set { if (OnPropertyChanging(__.superIncome, value)) { _superIncome = value; OnPropertyChanged(__.superIncome); } }
        }

        private String _trueName;
        /// <summary></summary>
        [DisplayName("trueName")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(18, "trueName", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String trueName
        {
            get { return _trueName; }
            set { if (OnPropertyChanging(__.trueName, value)) { _trueName = value; OnPropertyChanged(__.trueName); } }
        }

        private String _um;
        /// <summary></summary>
        [DisplayName("um")]
        [Description("")]
        [DataObjectField(false, false, false, 50)]
        [BindColumn(19, "um", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String um
        {
            get { return _um; }
            set { if (OnPropertyChanging(__.um, value)) { _um = value; OnPropertyChanged(__.um); } }
        }

        private Int64 _webId;
        /// <summary></summary>
        [DisplayName("webId")]
        [Description("")]
        [DataObjectField(false, false, true, 19)]
        [BindColumn(20, "webId", "", null, "bigint", 20, 0, false)]
        public virtual Int64 webId
        {
            get { return _webId; }
            set { if (OnPropertyChanging(__.webId, value)) { _webId = value; OnPropertyChanged(__.webId); } }
        }

        private Int32 _webStationId;
        /// <summary></summary>
        [DisplayName("webStationId")]
        [Description("")]
        [DataObjectField(false, false, true, 10)]
        [BindColumn(21, "webStationId", "", null, "int", 10, 0, false)]
        public virtual Int32 webStationId
        {
            get { return _webStationId; }
            set { if (OnPropertyChanging(__.webStationId, value)) { _webStationId = value; OnPropertyChanged(__.webStationId); } }
        }

        private String _www;
        /// <summary></summary>
        [DisplayName("www")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(22, "www", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String www
        {
            get { return _www; }
            set { if (OnPropertyChanging(__.www, value)) { _www = value; OnPropertyChanged(__.www); } }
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
                    case __.alipayUser : return _alipayUser;
                    case __.attime : return _attime;
                    case __.balance : return _balance;
                    case __.classId : return _classId;
                    case __.email : return _email;
                    case __.id : return _id;
                    case __.isUse : return _isUse;
                    case __.ItemSale : return _ItemSale;
                    case __.onlyDevID : return _onlyDevID;
                    case __.phone : return _phone;
                    case __.point : return _point;
                    case __.pwd : return _pwd;
                    case __.qq : return _qq;
                    case __.regip : return _regip;
                    case __.sbalance : return _sbalance;
                    case __.superId : return _superId;
                    case __.superIncome : return _superIncome;
                    case __.trueName : return _trueName;
                    case __.um : return _um;
                    case __.webId : return _webId;
                    case __.webStationId : return _webStationId;
                    case __.www : return _www;
                    default: return base[name];
                }
            }
            set
            {
                switch (name)
                {
                    case __.alipayUser : _alipayUser = Convert.ToString(value); break;
                    case __.attime : _attime = Convert.ToDateTime(value); break;
                    case __.balance : _balance = Convert.ToDecimal(value); break;
                    case __.classId : _classId = Convert.ToInt32(value); break;
                    case __.email : _email = Convert.ToString(value); break;
                    case __.id : _id = Convert.ToInt64(value); break;
                    case __.isUse : _isUse = Convert.ToInt32(value); break;
                    case __.ItemSale : _ItemSale = Convert.ToString(value); break;
                    case __.onlyDevID : _onlyDevID = Convert.ToString(value); break;
                    case __.phone : _phone = Convert.ToString(value); break;
                    case __.point : _point = Convert.ToDecimal(value); break;
                    case __.pwd : _pwd = Convert.ToString(value); break;
                    case __.qq : _qq = Convert.ToString(value); break;
                    case __.regip : _regip = Convert.ToString(value); break;
                    case __.sbalance : _sbalance = Convert.ToDecimal(value); break;
                    case __.superId : _superId = Convert.ToInt64(value); break;
                    case __.superIncome : _superIncome = Convert.ToDecimal(value); break;
                    case __.trueName : _trueName = Convert.ToString(value); break;
                    case __.um : _um = Convert.ToString(value); break;
                    case __.webId : _webId = Convert.ToInt64(value); break;
                    case __.webStationId : _webStationId = Convert.ToInt32(value); break;
                    case __.www : _www = Convert.ToString(value); break;
                    default: base[name] = value; break;
                }
            }
        }
        #endregion

        #region 字段名
        /// <summary>取得mcsUser字段信息的快捷方式</summary>
        partial class _
        {
            ///<summary></summary>
            public static readonly Field alipayUser = FindByName(__.alipayUser);

            ///<summary></summary>
            public static readonly Field attime = FindByName(__.attime);

            ///<summary></summary>
            public static readonly Field balance = FindByName(__.balance);

            ///<summary></summary>
            public static readonly Field classId = FindByName(__.classId);

            ///<summary></summary>
            public static readonly Field email = FindByName(__.email);

            ///<summary></summary>
            public static readonly Field id = FindByName(__.id);

            ///<summary></summary>
            public static readonly Field isUse = FindByName(__.isUse);

            ///<summary></summary>
            public static readonly Field ItemSale = FindByName(__.ItemSale);

            ///<summary></summary>
            public static readonly Field onlyDevID = FindByName(__.onlyDevID);

            ///<summary></summary>
            public static readonly Field phone = FindByName(__.phone);

            ///<summary></summary>
            public static readonly Field point = FindByName(__.point);

            ///<summary></summary>
            public static readonly Field pwd = FindByName(__.pwd);

            ///<summary></summary>
            public static readonly Field qq = FindByName(__.qq);

            ///<summary></summary>
            public static readonly Field regip = FindByName(__.regip);

            ///<summary></summary>
            public static readonly Field sbalance = FindByName(__.sbalance);

            ///<summary></summary>
            public static readonly Field superId = FindByName(__.superId);

            ///<summary></summary>
            public static readonly Field superIncome = FindByName(__.superIncome);

            ///<summary></summary>
            public static readonly Field trueName = FindByName(__.trueName);

            ///<summary></summary>
            public static readonly Field um = FindByName(__.um);

            ///<summary></summary>
            public static readonly Field webId = FindByName(__.webId);

            ///<summary></summary>
            public static readonly Field webStationId = FindByName(__.webStationId);

            ///<summary></summary>
            public static readonly Field www = FindByName(__.www);

            static Field FindByName(String name) { return Meta.Table.FindByName(name); }
        }

        /// <summary>取得mcsUser字段名称的快捷方式</summary>
        partial class __
        {
            ///<summary></summary>
            public const String alipayUser = "alipayUser";

            ///<summary></summary>
            public const String attime = "attime";

            ///<summary></summary>
            public const String balance = "balance";

            ///<summary></summary>
            public const String classId = "classId";

            ///<summary></summary>
            public const String email = "email";

            ///<summary></summary>
            public const String id = "id";

            ///<summary></summary>
            public const String isUse = "isUse";

            ///<summary></summary>
            public const String ItemSale = "ItemSale";

            ///<summary></summary>
            public const String onlyDevID = "onlyDevID";

            ///<summary></summary>
            public const String phone = "phone";

            ///<summary></summary>
            public const String point = "point";

            ///<summary></summary>
            public const String pwd = "pwd";

            ///<summary></summary>
            public const String qq = "qq";

            ///<summary></summary>
            public const String regip = "regip";

            ///<summary></summary>
            public const String sbalance = "sbalance";

            ///<summary></summary>
            public const String superId = "superId";

            ///<summary></summary>
            public const String superIncome = "superIncome";

            ///<summary></summary>
            public const String trueName = "trueName";

            ///<summary></summary>
            public const String um = "um";

            ///<summary></summary>
            public const String webId = "webId";

            ///<summary></summary>
            public const String webStationId = "webStationId";

            ///<summary></summary>
            public const String www = "www";

        }
        #endregion
    }

    /// <summary>mcsUser接口</summary>
    /// <remarks></remarks>
    public partial interface ImcsUser
    {
        #region 属性
        /// <summary></summary>
        String alipayUser { get; set; }

        /// <summary></summary>
        DateTime attime { get; set; }

        /// <summary></summary>
        Decimal balance { get; set; }

        /// <summary></summary>
        Int32 classId { get; set; }

        /// <summary></summary>
        String email { get; set; }

        /// <summary></summary>
        Int64 id { get; set; }

        /// <summary></summary>
        Int32 isUse { get; set; }

        /// <summary></summary>
        String ItemSale { get; set; }

        /// <summary></summary>
        String onlyDevID { get; set; }

        /// <summary></summary>
        String phone { get; set; }

        /// <summary></summary>
        Decimal point { get; set; }

        /// <summary></summary>
        String pwd { get; set; }

        /// <summary></summary>
        String qq { get; set; }

        /// <summary></summary>
        String regip { get; set; }

        /// <summary></summary>
        Decimal sbalance { get; set; }

        /// <summary></summary>
        Int64 superId { get; set; }

        /// <summary></summary>
        Decimal superIncome { get; set; }

        /// <summary></summary>
        String trueName { get; set; }

        /// <summary></summary>
        String um { get; set; }

        /// <summary></summary>
        Int64 webId { get; set; }

        /// <summary></summary>
        Int32 webStationId { get; set; }

        /// <summary></summary>
        String www { get; set; }
        #endregion

        #region 获取/设置 字段值
        /// <summary>获取/设置 字段值。</summary>
        /// <param name="name">字段名</param>
        /// <returns></returns>
        Object this[String name] { get; set; }
        #endregion
    }
}