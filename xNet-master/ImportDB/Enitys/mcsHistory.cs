using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Xml.Serialization;
using XCode;
using XCode.Configuration;
using XCode.DataAccessLayer;

namespace yikaPoJie.Yika.Entity
{
    /// <summary>mcsHistory</summary>
    /// <remarks></remarks>
    [Serializable]
    [DataObject]
    [Description("")]
    [BindTable("mcsHistory", Description = "", ConnName = "Yika", DbType = DatabaseType.SqlServer)]
    public abstract partial class mcsHistory<TEntity> : ImcsHistory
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

        private String _developeName;
        /// <summary></summary>
        [DisplayName("developeName")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(2, "developeName", "", null, "varchar(50)", 0, 0, true)]
        public virtual String developeName
        {
            get { return _developeName; }
            set { if (OnPropertyChanging(__.developeName, value)) { _developeName = value; OnPropertyChanged(__.developeName); } }
        }

        private Int64 _developerId;
        /// <summary></summary>
        [DisplayName("developerId")]
        [Description("")]
        [DataObjectField(false, false, true, 19)]
        [BindColumn(3, "developerId", "", null, "bigint", 20, 0, false)]
        public virtual Int64 developerId
        {
            get { return _developerId; }
            set { if (OnPropertyChanging(__.developerId, value)) { _developerId = value; OnPropertyChanged(__.developerId); } }
        }

        private Decimal _developerPrice;
        /// <summary></summary>
        [DisplayName("developerPrice")]
        [Description("")]
        [DataObjectField(false, false, true, 9)]
        [BindColumn(4, "developerPrice", "", null, "decimal", 9, 2, false)]
        public virtual Decimal developerPrice
        {
            get { return _developerPrice; }
            set { if (OnPropertyChanging(__.developerPrice, value)) { _developerPrice = value; OnPropertyChanged(__.developerPrice); } }
        }

        private Int64 _devId;
        /// <summary></summary>
        [DisplayName("devId")]
        [Description("")]
        [DataObjectField(false, false, false, 19)]
        [BindColumn(5, "devId", "", null, "bigint", 20, 0, false)]
        public virtual Int64 devId
        {
            get { return _devId; }
            set { if (OnPropertyChanging(__.devId, value)) { _devId = value; OnPropertyChanged(__.devId); } }
        }

        private String _devName;
        /// <summary></summary>
        [DisplayName("devName")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(6, "devName", "", null, "varchar(50)", 0, 0, true)]
        public virtual String devName
        {
            get { return _devName; }
            set { if (OnPropertyChanging(__.devName, value)) { _devName = value; OnPropertyChanged(__.devName); } }
        }

        private Decimal _devPrice;
        /// <summary></summary>
        [DisplayName("devPrice")]
        [Description("")]
        [DataObjectField(false, false, true, 9)]
        [BindColumn(7, "devPrice", "", null, "decimal", 9, 2, false)]
        public virtual Decimal devPrice
        {
            get { return _devPrice; }
            set { if (OnPropertyChanging(__.devPrice, value)) { _devPrice = value; OnPropertyChanged(__.devPrice); } }
        }

        private Int64 _id;
        /// <summary></summary>
        [DisplayName("id")]
        [Description("")]
        [DataObjectField(false, false, false, 19)]
        [BindColumn(8, "id", "", null, "bigint", 20, 0, false)]
        public virtual Int64 id
        {
            get { return _id; }
            set { if (OnPropertyChanging(__.id, value)) { _id = value; OnPropertyChanged(__.id); } }
        }

        private Int32 _isblack;
        /// <summary></summary>
        [DisplayName("isblack")]
        [Description("")]
        [DataObjectField(false, false, true, 10)]
        [BindColumn(9, "isblack", "", null, "int", 10, 0, false)]
        public virtual Int32 isblack
        {
            get { return _isblack; }
            set { if (OnPropertyChanging(__.isblack, value)) { _isblack = value; OnPropertyChanged(__.isblack); } }
        }

        private Int32 _isSuccess;
        /// <summary></summary>
        [DisplayName("isSuccess")]
        [Description("")]
        [DataObjectField(false, false, false, 10)]
        [BindColumn(10, "isSuccess", "", null, "int", 10, 0, false)]
        public virtual Int32 isSuccess
        {
            get { return _isSuccess; }
            set { if (OnPropertyChanging(__.isSuccess, value)) { _isSuccess = value; OnPropertyChanged(__.isSuccess); } }
        }

        private Int64 _itemId;
        /// <summary></summary>
        [DisplayName("itemId")]
        [Description("")]
        [DataObjectField(false, false, false, 19)]
        [BindColumn(11, "itemId", "", null, "bigint", 20, 0, false)]
        public virtual Int64 itemId
        {
            get { return _itemId; }
            set { if (OnPropertyChanging(__.itemId, value)) { _itemId = value; OnPropertyChanged(__.itemId); } }
        }

        private String _itemName;
        /// <summary></summary>
        [DisplayName("itemName")]
        [Description("")]
        [DataObjectField(false, false, true, 100)]
        [BindColumn(12, "itemName", "", null, "varchar(100)", 0, 0, true)]
        public virtual String itemName
        {
            get { return _itemName; }
            set { if (OnPropertyChanging(__.itemName, value)) { _itemName = value; OnPropertyChanged(__.itemName); } }
        }

        private Decimal _itemPrice;
        /// <summary></summary>
        [DisplayName("itemPrice")]
        [Description("")]
        [DataObjectField(false, false, false, 9)]
        [BindColumn(13, "itemPrice", "", null, "decimal", 9, 2, false)]
        public virtual Decimal itemPrice
        {
            get { return _itemPrice; }
            set { if (OnPropertyChanging(__.itemPrice, value)) { _itemPrice = value; OnPropertyChanged(__.itemPrice); } }
        }

        private String _mcsdb;
        /// <summary></summary>
        [DisplayName("mcsdb")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(14, "mcsdb", "", null, "varchar(50)", 0, 0, true)]
        public virtual String mcsdb
        {
            get { return _mcsdb; }
            set { if (OnPropertyChanging(__.mcsdb, value)) { _mcsdb = value; OnPropertyChanged(__.mcsdb); } }
        }

        private String _msg;
        /// <summary></summary>
        [DisplayName("msg")]
        [Description("")]
        [DataObjectField(false, false, true, 500)]
        [BindColumn(15, "msg", "", null, "varchar(500)", 0, 0, true)]
        public virtual String msg
        {
            get { return _msg; }
            set { if (OnPropertyChanging(__.msg, value)) { _msg = value; OnPropertyChanged(__.msg); } }
        }

        private String _orderID;
        /// <summary></summary>
        [DisplayName("orderID")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(16, "orderID", "", null, "varchar(50)", 0, 0, true)]
        public virtual String orderID
        {
            get { return _orderID; }
            set { if (OnPropertyChanging(__.orderID, value)) { _orderID = value; OnPropertyChanged(__.orderID); } }
        }

        private String _phone;
        /// <summary></summary>
        [DisplayName("phone")]
        [Description("")]
        [DataObjectField(false, false, false, 20)]
        [BindColumn(17, "phone", "", null, "varchar(20)", 0, 0, true)]
        public virtual String phone
        {
            get { return _phone; }
            set { if (OnPropertyChanging(__.phone, value)) { _phone = value; OnPropertyChanged(__.phone); } }
        }

        private Decimal _residualPrice;
        /// <summary></summary>
        [DisplayName("residualPrice")]
        [Description("")]
        [DataObjectField(false, false, true, 9)]
        [BindColumn(18, "residualPrice", "", null, "decimal", 9, 2, false)]
        public virtual Decimal residualPrice
        {
            get { return _residualPrice; }
            set { if (OnPropertyChanging(__.residualPrice, value)) { _residualPrice = value; OnPropertyChanged(__.residualPrice); } }
        }

        private Int64 _superdevId;
        /// <summary></summary>
        [DisplayName("superdevId")]
        [Description("")]
        [DataObjectField(false, false, true, 19)]
        [BindColumn(19, "superdevId", "", null, "bigint", 20, 0, false)]
        public virtual Int64 superdevId
        {
            get { return _superdevId; }
            set { if (OnPropertyChanging(__.superdevId, value)) { _superdevId = value; OnPropertyChanged(__.superdevId); } }
        }

        private String _superdevName;
        /// <summary></summary>
        [DisplayName("superdevName")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(20, "superdevName", "", null, "varchar(50)", 0, 0, true)]
        public virtual String superdevName
        {
            get { return _superdevName; }
            set { if (OnPropertyChanging(__.superdevName, value)) { _superdevName = value; OnPropertyChanged(__.superdevName); } }
        }

        private Decimal _superdevPrice;
        /// <summary></summary>
        [DisplayName("superdevPrice")]
        [Description("")]
        [DataObjectField(false, false, true, 9)]
        [BindColumn(21, "superdevPrice", "", null, "decimal", 9, 2, false)]
        public virtual Decimal superdevPrice
        {
            get { return _superdevPrice; }
            set { if (OnPropertyChanging(__.superdevPrice, value)) { _superdevPrice = value; OnPropertyChanged(__.superdevPrice); } }
        }

        private Int64 _superId;
        /// <summary></summary>
        [DisplayName("superId")]
        [Description("")]
        [DataObjectField(false, false, true, 19)]
        [BindColumn(22, "superId", "", null, "bigint", 20, 0, false)]
        public virtual Int64 superId
        {
            get { return _superId; }
            set { if (OnPropertyChanging(__.superId, value)) { _superId = value; OnPropertyChanged(__.superId); } }
        }

        private String _superName;
        /// <summary></summary>
        [DisplayName("superName")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(23, "superName", "", null, "varchar(50)", 0, 0, true)]
        public virtual String superName
        {
            get { return _superName; }
            set { if (OnPropertyChanging(__.superName, value)) { _superName = value; OnPropertyChanged(__.superName); } }
        }

        private Decimal _superPrice;
        /// <summary></summary>
        [DisplayName("superPrice")]
        [Description("")]
        [DataObjectField(false, false, true, 9)]
        [BindColumn(24, "superPrice", "", null, "decimal", 9, 2, false)]
        public virtual Decimal superPrice
        {
            get { return _superPrice; }
            set { if (OnPropertyChanging(__.superPrice, value)) { _superPrice = value; OnPropertyChanged(__.superPrice); } }
        }

        private Int32 _type;
        /// <summary></summary>
        [DisplayName("type")]
        [Description("")]
        [DataObjectField(false, false, false, 10)]
        [BindColumn(25, "type", "", null, "int", 10, 0, false)]
        public virtual Int32 type
        {
            get { return _type; }
            set { if (OnPropertyChanging(__.type, value)) { _type = value; OnPropertyChanged(__.type); } }
        }

        private Decimal _Userbalance;
        /// <summary></summary>
        [DisplayName("Userbalance")]
        [Description("")]
        [DataObjectField(false, false, true, 9)]
        [BindColumn(26, "Userbalance", "", null, "decimal", 9, 2, false)]
        public virtual Decimal Userbalance
        {
            get { return _Userbalance; }
            set { if (OnPropertyChanging(__.Userbalance, value)) { _Userbalance = value; OnPropertyChanged(__.Userbalance); } }
        }

        private Int64 _userId;
        /// <summary></summary>
        [DisplayName("userId")]
        [Description("")]
        [DataObjectField(false, false, false, 19)]
        [BindColumn(27, "userId", "", null, "bigint", 20, 0, false)]
        public virtual Int64 userId
        {
            get { return _userId; }
            set { if (OnPropertyChanging(__.userId, value)) { _userId = value; OnPropertyChanged(__.userId); } }
        }

        private String _userName;
        /// <summary></summary>
        [DisplayName("userName")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(28, "userName", "", null, "varchar(50)", 0, 0, true)]
        public virtual String userName
        {
            get { return _userName; }
            set { if (OnPropertyChanging(__.userName, value)) { _userName = value; OnPropertyChanged(__.userName); } }
        }

        private Decimal _userPrice;
        /// <summary></summary>
        [DisplayName("userPrice")]
        [Description("")]
        [DataObjectField(false, false, true, 9)]
        [BindColumn(29, "userPrice", "", null, "decimal", 9, 2, false)]
        public virtual Decimal userPrice
        {
            get { return _userPrice; }
            set { if (OnPropertyChanging(__.userPrice, value)) { _userPrice = value; OnPropertyChanged(__.userPrice); } }
        }

        private Int64 _WebID;
        /// <summary></summary>
        [DisplayName("WebID")]
        [Description("")]
        [DataObjectField(false, false, true, 19)]
        [BindColumn(30, "WebID", "", null, "bigint", 20, 0, false)]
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
                    case __.developeName : return _developeName;
                    case __.developerId : return _developerId;
                    case __.developerPrice : return _developerPrice;
                    case __.devId : return _devId;
                    case __.devName : return _devName;
                    case __.devPrice : return _devPrice;
                    case __.id : return _id;
                    case __.isblack : return _isblack;
                    case __.isSuccess : return _isSuccess;
                    case __.itemId : return _itemId;
                    case __.itemName : return _itemName;
                    case __.itemPrice : return _itemPrice;
                    case __.mcsdb : return _mcsdb;
                    case __.msg : return _msg;
                    case __.orderID : return _orderID;
                    case __.phone : return _phone;
                    case __.residualPrice : return _residualPrice;
                    case __.superdevId : return _superdevId;
                    case __.superdevName : return _superdevName;
                    case __.superdevPrice : return _superdevPrice;
                    case __.superId : return _superId;
                    case __.superName : return _superName;
                    case __.superPrice : return _superPrice;
                    case __.type : return _type;
                    case __.Userbalance : return _Userbalance;
                    case __.userId : return _userId;
                    case __.userName : return _userName;
                    case __.userPrice : return _userPrice;
                    case __.WebID : return _WebID;
                    default: return base[name];
                }
            }
            set
            {
                switch (name)
                {
                    case __.attime : _attime = Convert.ToDateTime(value); break;
                    case __.developeName : _developeName = Convert.ToString(value); break;
                    case __.developerId : _developerId = Convert.ToInt64(value); break;
                    case __.developerPrice : _developerPrice = Convert.ToDecimal(value); break;
                    case __.devId : _devId = Convert.ToInt64(value); break;
                    case __.devName : _devName = Convert.ToString(value); break;
                    case __.devPrice : _devPrice = Convert.ToDecimal(value); break;
                    case __.id : _id = Convert.ToInt64(value); break;
                    case __.isblack : _isblack = Convert.ToInt32(value); break;
                    case __.isSuccess : _isSuccess = Convert.ToInt32(value); break;
                    case __.itemId : _itemId = Convert.ToInt64(value); break;
                    case __.itemName : _itemName = Convert.ToString(value); break;
                    case __.itemPrice : _itemPrice = Convert.ToDecimal(value); break;
                    case __.mcsdb : _mcsdb = Convert.ToString(value); break;
                    case __.msg : _msg = Convert.ToString(value); break;
                    case __.orderID : _orderID = Convert.ToString(value); break;
                    case __.phone : _phone = Convert.ToString(value); break;
                    case __.residualPrice : _residualPrice = Convert.ToDecimal(value); break;
                    case __.superdevId : _superdevId = Convert.ToInt64(value); break;
                    case __.superdevName : _superdevName = Convert.ToString(value); break;
                    case __.superdevPrice : _superdevPrice = Convert.ToDecimal(value); break;
                    case __.superId : _superId = Convert.ToInt64(value); break;
                    case __.superName : _superName = Convert.ToString(value); break;
                    case __.superPrice : _superPrice = Convert.ToDecimal(value); break;
                    case __.type : _type = Convert.ToInt32(value); break;
                    case __.Userbalance : _Userbalance = Convert.ToDecimal(value); break;
                    case __.userId : _userId = Convert.ToInt64(value); break;
                    case __.userName : _userName = Convert.ToString(value); break;
                    case __.userPrice : _userPrice = Convert.ToDecimal(value); break;
                    case __.WebID : _WebID = Convert.ToInt64(value); break;
                    default: base[name] = value; break;
                }
            }
        }
        #endregion

        #region 字段名
        /// <summary>取得mcsHistory字段信息的快捷方式</summary>
        partial class _
        {
            ///<summary></summary>
            public static readonly Field attime = FindByName(__.attime);

            ///<summary></summary>
            public static readonly Field developeName = FindByName(__.developeName);

            ///<summary></summary>
            public static readonly Field developerId = FindByName(__.developerId);

            ///<summary></summary>
            public static readonly Field developerPrice = FindByName(__.developerPrice);

            ///<summary></summary>
            public static readonly Field devId = FindByName(__.devId);

            ///<summary></summary>
            public static readonly Field devName = FindByName(__.devName);

            ///<summary></summary>
            public static readonly Field devPrice = FindByName(__.devPrice);

            ///<summary></summary>
            public static readonly Field id = FindByName(__.id);

            ///<summary></summary>
            public static readonly Field isblack = FindByName(__.isblack);

            ///<summary></summary>
            public static readonly Field isSuccess = FindByName(__.isSuccess);

            ///<summary></summary>
            public static readonly Field itemId = FindByName(__.itemId);

            ///<summary></summary>
            public static readonly Field itemName = FindByName(__.itemName);

            ///<summary></summary>
            public static readonly Field itemPrice = FindByName(__.itemPrice);

            ///<summary></summary>
            public static readonly Field mcsdb = FindByName(__.mcsdb);

            ///<summary></summary>
            public static readonly Field msg = FindByName(__.msg);

            ///<summary></summary>
            public static readonly Field orderID = FindByName(__.orderID);

            ///<summary></summary>
            public static readonly Field phone = FindByName(__.phone);

            ///<summary></summary>
            public static readonly Field residualPrice = FindByName(__.residualPrice);

            ///<summary></summary>
            public static readonly Field superdevId = FindByName(__.superdevId);

            ///<summary></summary>
            public static readonly Field superdevName = FindByName(__.superdevName);

            ///<summary></summary>
            public static readonly Field superdevPrice = FindByName(__.superdevPrice);

            ///<summary></summary>
            public static readonly Field superId = FindByName(__.superId);

            ///<summary></summary>
            public static readonly Field superName = FindByName(__.superName);

            ///<summary></summary>
            public static readonly Field superPrice = FindByName(__.superPrice);

            ///<summary></summary>
            public static readonly Field type = FindByName(__.type);

            ///<summary></summary>
            public static readonly Field Userbalance = FindByName(__.Userbalance);

            ///<summary></summary>
            public static readonly Field userId = FindByName(__.userId);

            ///<summary></summary>
            public static readonly Field userName = FindByName(__.userName);

            ///<summary></summary>
            public static readonly Field userPrice = FindByName(__.userPrice);

            ///<summary></summary>
            public static readonly Field WebID = FindByName(__.WebID);

            static Field FindByName(String name) { return Meta.Table.FindByName(name); }
        }

        /// <summary>取得mcsHistory字段名称的快捷方式</summary>
        partial class __
        {
            ///<summary></summary>
            public const String attime = "attime";

            ///<summary></summary>
            public const String developeName = "developeName";

            ///<summary></summary>
            public const String developerId = "developerId";

            ///<summary></summary>
            public const String developerPrice = "developerPrice";

            ///<summary></summary>
            public const String devId = "devId";

            ///<summary></summary>
            public const String devName = "devName";

            ///<summary></summary>
            public const String devPrice = "devPrice";

            ///<summary></summary>
            public const String id = "id";

            ///<summary></summary>
            public const String isblack = "isblack";

            ///<summary></summary>
            public const String isSuccess = "isSuccess";

            ///<summary></summary>
            public const String itemId = "itemId";

            ///<summary></summary>
            public const String itemName = "itemName";

            ///<summary></summary>
            public const String itemPrice = "itemPrice";

            ///<summary></summary>
            public const String mcsdb = "mcsdb";

            ///<summary></summary>
            public const String msg = "msg";

            ///<summary></summary>
            public const String orderID = "orderID";

            ///<summary></summary>
            public const String phone = "phone";

            ///<summary></summary>
            public const String residualPrice = "residualPrice";

            ///<summary></summary>
            public const String superdevId = "superdevId";

            ///<summary></summary>
            public const String superdevName = "superdevName";

            ///<summary></summary>
            public const String superdevPrice = "superdevPrice";

            ///<summary></summary>
            public const String superId = "superId";

            ///<summary></summary>
            public const String superName = "superName";

            ///<summary></summary>
            public const String superPrice = "superPrice";

            ///<summary></summary>
            public const String type = "type";

            ///<summary></summary>
            public const String Userbalance = "Userbalance";

            ///<summary></summary>
            public const String userId = "userId";

            ///<summary></summary>
            public const String userName = "userName";

            ///<summary></summary>
            public const String userPrice = "userPrice";

            ///<summary></summary>
            public const String WebID = "WebID";

        }
        #endregion
    }

    /// <summary>mcsHistory接口</summary>
    /// <remarks></remarks>
    public partial interface ImcsHistory
    {
        #region 属性
        /// <summary></summary>
        DateTime attime { get; set; }

        /// <summary></summary>
        String developeName { get; set; }

        /// <summary></summary>
        Int64 developerId { get; set; }

        /// <summary></summary>
        Decimal developerPrice { get; set; }

        /// <summary></summary>
        Int64 devId { get; set; }

        /// <summary></summary>
        String devName { get; set; }

        /// <summary></summary>
        Decimal devPrice { get; set; }

        /// <summary></summary>
        Int64 id { get; set; }

        /// <summary></summary>
        Int32 isblack { get; set; }

        /// <summary></summary>
        Int32 isSuccess { get; set; }

        /// <summary></summary>
        Int64 itemId { get; set; }

        /// <summary></summary>
        String itemName { get; set; }

        /// <summary></summary>
        Decimal itemPrice { get; set; }

        /// <summary></summary>
        String mcsdb { get; set; }

        /// <summary></summary>
        String msg { get; set; }

        /// <summary></summary>
        String orderID { get; set; }

        /// <summary></summary>
        String phone { get; set; }

        /// <summary></summary>
        Decimal residualPrice { get; set; }

        /// <summary></summary>
        Int64 superdevId { get; set; }

        /// <summary></summary>
        String superdevName { get; set; }

        /// <summary></summary>
        Decimal superdevPrice { get; set; }

        /// <summary></summary>
        Int64 superId { get; set; }

        /// <summary></summary>
        String superName { get; set; }

        /// <summary></summary>
        Decimal superPrice { get; set; }

        /// <summary></summary>
        Int32 type { get; set; }

        /// <summary></summary>
        Decimal Userbalance { get; set; }

        /// <summary></summary>
        Int64 userId { get; set; }

        /// <summary></summary>
        String userName { get; set; }

        /// <summary></summary>
        Decimal userPrice { get; set; }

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