using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Xml.Serialization;
using XCode;
using XCode.Configuration;
using XCode.DataAccessLayer;

namespace yikaPoJie.Yika.Entity
{
    /// <summary>mcsDevUser</summary>
    /// <remarks></remarks>
    [Serializable]
    [DataObject]
    [Description("")]
    [BindTable("mcsDevUser", Description = "", ConnName = "Yika", DbType = DatabaseType.SqlServer)]
    public abstract partial class mcsDevUser<TEntity> : ImcsDevUser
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

        private Int32 _Buckle;
        /// <summary></summary>
        [DisplayName("Buckle")]
        [Description("")]
        [DataObjectField(false, false, false, 10)]
        [BindColumn(4, "Buckle", "", null, "int", 10, 0, false)]
        public virtual Int32 Buckle
        {
            get { return _Buckle; }
            set { if (OnPropertyChanging(__.Buckle, value)) { _Buckle = value; OnPropertyChanged(__.Buckle); } }
        }

        private Int32 _devClassId;
        /// <summary></summary>
        [DisplayName("devClassId")]
        [Description("")]
        [DataObjectField(false, false, false, 10)]
        [BindColumn(5, "devClassId", "", null, "int", 10, 0, false)]
        public virtual Int32 devClassId
        {
            get { return _devClassId; }
            set { if (OnPropertyChanging(__.devClassId, value)) { _devClassId = value; OnPropertyChanged(__.devClassId); } }
        }

        private Int32 _devIncode;
        /// <summary></summary>
        [DisplayName("devIncode")]
        [Description("")]
        [DataObjectField(false, false, false, 10)]
        [BindColumn(6, "devIncode", "", null, "int", 10, 0, false)]
        public virtual Int32 devIncode
        {
            get { return _devIncode; }
            set { if (OnPropertyChanging(__.devIncode, value)) { _devIncode = value; OnPropertyChanged(__.devIncode); } }
        }

        private String _devName;
        /// <summary></summary>
        [DisplayName("devName")]
        [Description("")]
        [DataObjectField(false, false, false, 50)]
        [BindColumn(7, "devName", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String devName
        {
            get { return _devName; }
            set { if (OnPropertyChanging(__.devName, value)) { _devName = value; OnPropertyChanged(__.devName); } }
        }

        private String _devPwd;
        /// <summary></summary>
        [DisplayName("devPwd")]
        [Description("")]
        [DataObjectField(false, false, false, 50)]
        [BindColumn(8, "devPwd", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String devPwd
        {
            get { return _devPwd; }
            set { if (OnPropertyChanging(__.devPwd, value)) { _devPwd = value; OnPropertyChanged(__.devPwd); } }
        }

        private String _email;
        /// <summary></summary>
        [DisplayName("email")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(9, "email", "", null, "nvarchar(50)", 0, 0, true)]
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
        [BindColumn(10, "id", "", null, "bigint", 20, 0, false)]
        public virtual Int64 id
        {
            get { return _id; }
            set { if (OnPropertyChanging(__.id, value)) { _id = value; OnPropertyChanged(__.id); } }
        }

        private Int32 _isDeveloper;
        /// <summary></summary>
        [DisplayName("isDeveloper")]
        [Description("")]
        [DataObjectField(false, false, false, 10)]
        [BindColumn(11, "isDeveloper", "", null, "int", 10, 0, false)]
        public virtual Int32 isDeveloper
        {
            get { return _isDeveloper; }
            set { if (OnPropertyChanging(__.isDeveloper, value)) { _isDeveloper = value; OnPropertyChanged(__.isDeveloper); } }
        }

        private Int32 _isSuper;
        /// <summary></summary>
        [DisplayName("isSuper")]
        [Description("")]
        [DataObjectField(false, false, true, 10)]
        [BindColumn(12, "isSuper", "", null, "int", 10, 0, false)]
        public virtual Int32 isSuper
        {
            get { return _isSuper; }
            set { if (OnPropertyChanging(__.isSuper, value)) { _isSuper = value; OnPropertyChanged(__.isSuper); } }
        }

        private Int32 _itemIncome;
        /// <summary></summary>
        [DisplayName("itemIncome")]
        [Description("")]
        [DataObjectField(false, false, true, 10)]
        [BindColumn(13, "itemIncome", "", null, "int", 10, 0, false)]
        public virtual Int32 itemIncome
        {
            get { return _itemIncome; }
            set { if (OnPropertyChanging(__.itemIncome, value)) { _itemIncome = value; OnPropertyChanged(__.itemIncome); } }
        }

        private String _notItem;
        /// <summary></summary>
        [DisplayName("notItem")]
        [Description("")]
        [DataObjectField(false, false, true, 2147483647)]
        [BindColumn(14, "notItem", "", null, "text", 0, 0, true)]
        public virtual String notItem
        {
            get { return _notItem; }
            set { if (OnPropertyChanging(__.notItem, value)) { _notItem = value; OnPropertyChanged(__.notItem); } }
        }

        private String _onlyUid;
        /// <summary></summary>
        [DisplayName("onlyUid")]
        [Description("")]
        [DataObjectField(false, false, true, 2147483647)]
        [BindColumn(15, "onlyUid", "", null, "text", 0, 0, true)]
        public virtual String onlyUid
        {
            get { return _onlyUid; }
            set { if (OnPropertyChanging(__.onlyUid, value)) { _onlyUid = value; OnPropertyChanged(__.onlyUid); } }
        }

        private String _phone;
        /// <summary></summary>
        [DisplayName("phone")]
        [Description("")]
        [DataObjectField(false, false, true, 20)]
        [BindColumn(16, "phone", "", null, "nvarchar(20)", 0, 0, true)]
        public virtual String phone
        {
            get { return _phone; }
            set { if (OnPropertyChanging(__.phone, value)) { _phone = value; OnPropertyChanged(__.phone); } }
        }

        private Decimal _point;
        /// <summary></summary>
        [DisplayName("point")]
        [Description("")]
        [DataObjectField(false, false, true, 9)]
        [BindColumn(17, "point", "", null, "decimal", 9, 2, false)]
        public virtual Decimal point
        {
            get { return _point; }
            set { if (OnPropertyChanging(__.point, value)) { _point = value; OnPropertyChanged(__.point); } }
        }

        private String _qq;
        /// <summary></summary>
        [DisplayName("qq")]
        [Description("")]
        [DataObjectField(false, false, true, 20)]
        [BindColumn(18, "qq", "", null, "nvarchar(20)", 0, 0, true)]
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
        [BindColumn(19, "regip", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String regip
        {
            get { return _regip; }
            set { if (OnPropertyChanging(__.regip, value)) { _regip = value; OnPropertyChanged(__.regip); } }
        }

        private Int32 _superdevId;
        /// <summary></summary>
        [DisplayName("superdevId")]
        [Description("")]
        [DataObjectField(false, false, true, 10)]
        [BindColumn(20, "superdevId", "", null, "int", 10, 0, false)]
        public virtual Int32 superdevId
        {
            get { return _superdevId; }
            set { if (OnPropertyChanging(__.superdevId, value)) { _superdevId = value; OnPropertyChanged(__.superdevId); } }
        }

        private Int32 _superdevIncome;
        /// <summary></summary>
        [DisplayName("superdevIncome")]
        [Description("")]
        [DataObjectField(false, false, true, 10)]
        [BindColumn(21, "superdevIncome", "", null, "int", 10, 0, false)]
        public virtual Int32 superdevIncome
        {
            get { return _superdevIncome; }
            set { if (OnPropertyChanging(__.superdevIncome, value)) { _superdevIncome = value; OnPropertyChanged(__.superdevIncome); } }
        }

        private String _trueName;
        /// <summary></summary>
        [DisplayName("trueName")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(22, "trueName", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String trueName
        {
            get { return _trueName; }
            set { if (OnPropertyChanging(__.trueName, value)) { _trueName = value; OnPropertyChanged(__.trueName); } }
        }

        private Int32 _userLevel;
        /// <summary></summary>
        [DisplayName("userLevel")]
        [Description("")]
        [DataObjectField(false, false, true, 10)]
        [BindColumn(23, "userLevel", "", null, "int", 10, 0, false)]
        public virtual Int32 userLevel
        {
            get { return _userLevel; }
            set { if (OnPropertyChanging(__.userLevel, value)) { _userLevel = value; OnPropertyChanged(__.userLevel); } }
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
                    case __.Buckle : return _Buckle;
                    case __.devClassId : return _devClassId;
                    case __.devIncode : return _devIncode;
                    case __.devName : return _devName;
                    case __.devPwd : return _devPwd;
                    case __.email : return _email;
                    case __.id : return _id;
                    case __.isDeveloper : return _isDeveloper;
                    case __.isSuper : return _isSuper;
                    case __.itemIncome : return _itemIncome;
                    case __.notItem : return _notItem;
                    case __.onlyUid : return _onlyUid;
                    case __.phone : return _phone;
                    case __.point : return _point;
                    case __.qq : return _qq;
                    case __.regip : return _regip;
                    case __.superdevId : return _superdevId;
                    case __.superdevIncome : return _superdevIncome;
                    case __.trueName : return _trueName;
                    case __.userLevel : return _userLevel;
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
                    case __.Buckle : _Buckle = Convert.ToInt32(value); break;
                    case __.devClassId : _devClassId = Convert.ToInt32(value); break;
                    case __.devIncode : _devIncode = Convert.ToInt32(value); break;
                    case __.devName : _devName = Convert.ToString(value); break;
                    case __.devPwd : _devPwd = Convert.ToString(value); break;
                    case __.email : _email = Convert.ToString(value); break;
                    case __.id : _id = Convert.ToInt64(value); break;
                    case __.isDeveloper : _isDeveloper = Convert.ToInt32(value); break;
                    case __.isSuper : _isSuper = Convert.ToInt32(value); break;
                    case __.itemIncome : _itemIncome = Convert.ToInt32(value); break;
                    case __.notItem : _notItem = Convert.ToString(value); break;
                    case __.onlyUid : _onlyUid = Convert.ToString(value); break;
                    case __.phone : _phone = Convert.ToString(value); break;
                    case __.point : _point = Convert.ToDecimal(value); break;
                    case __.qq : _qq = Convert.ToString(value); break;
                    case __.regip : _regip = Convert.ToString(value); break;
                    case __.superdevId : _superdevId = Convert.ToInt32(value); break;
                    case __.superdevIncome : _superdevIncome = Convert.ToInt32(value); break;
                    case __.trueName : _trueName = Convert.ToString(value); break;
                    case __.userLevel : _userLevel = Convert.ToInt32(value); break;
                    default: base[name] = value; break;
                }
            }
        }
        #endregion

        #region 字段名
        /// <summary>取得mcsDevUser字段信息的快捷方式</summary>
        partial class _
        {
            ///<summary></summary>
            public static readonly Field alipayUser = FindByName(__.alipayUser);

            ///<summary></summary>
            public static readonly Field attime = FindByName(__.attime);

            ///<summary></summary>
            public static readonly Field balance = FindByName(__.balance);

            ///<summary></summary>
            public static readonly Field Buckle = FindByName(__.Buckle);

            ///<summary></summary>
            public static readonly Field devClassId = FindByName(__.devClassId);

            ///<summary></summary>
            public static readonly Field devIncode = FindByName(__.devIncode);

            ///<summary></summary>
            public static readonly Field devName = FindByName(__.devName);

            ///<summary></summary>
            public static readonly Field devPwd = FindByName(__.devPwd);

            ///<summary></summary>
            public static readonly Field email = FindByName(__.email);

            ///<summary></summary>
            public static readonly Field id = FindByName(__.id);

            ///<summary></summary>
            public static readonly Field isDeveloper = FindByName(__.isDeveloper);

            ///<summary></summary>
            public static readonly Field isSuper = FindByName(__.isSuper);

            ///<summary></summary>
            public static readonly Field itemIncome = FindByName(__.itemIncome);

            ///<summary></summary>
            public static readonly Field notItem = FindByName(__.notItem);

            ///<summary></summary>
            public static readonly Field onlyUid = FindByName(__.onlyUid);

            ///<summary></summary>
            public static readonly Field phone = FindByName(__.phone);

            ///<summary></summary>
            public static readonly Field point = FindByName(__.point);

            ///<summary></summary>
            public static readonly Field qq = FindByName(__.qq);

            ///<summary></summary>
            public static readonly Field regip = FindByName(__.regip);

            ///<summary></summary>
            public static readonly Field superdevId = FindByName(__.superdevId);

            ///<summary></summary>
            public static readonly Field superdevIncome = FindByName(__.superdevIncome);

            ///<summary></summary>
            public static readonly Field trueName = FindByName(__.trueName);

            ///<summary></summary>
            public static readonly Field userLevel = FindByName(__.userLevel);

            static Field FindByName(String name) { return Meta.Table.FindByName(name); }
        }

        /// <summary>取得mcsDevUser字段名称的快捷方式</summary>
        partial class __
        {
            ///<summary></summary>
            public const String alipayUser = "alipayUser";

            ///<summary></summary>
            public const String attime = "attime";

            ///<summary></summary>
            public const String balance = "balance";

            ///<summary></summary>
            public const String Buckle = "Buckle";

            ///<summary></summary>
            public const String devClassId = "devClassId";

            ///<summary></summary>
            public const String devIncode = "devIncode";

            ///<summary></summary>
            public const String devName = "devName";

            ///<summary></summary>
            public const String devPwd = "devPwd";

            ///<summary></summary>
            public const String email = "email";

            ///<summary></summary>
            public const String id = "id";

            ///<summary></summary>
            public const String isDeveloper = "isDeveloper";

            ///<summary></summary>
            public const String isSuper = "isSuper";

            ///<summary></summary>
            public const String itemIncome = "itemIncome";

            ///<summary></summary>
            public const String notItem = "notItem";

            ///<summary></summary>
            public const String onlyUid = "onlyUid";

            ///<summary></summary>
            public const String phone = "phone";

            ///<summary></summary>
            public const String point = "point";

            ///<summary></summary>
            public const String qq = "qq";

            ///<summary></summary>
            public const String regip = "regip";

            ///<summary></summary>
            public const String superdevId = "superdevId";

            ///<summary></summary>
            public const String superdevIncome = "superdevIncome";

            ///<summary></summary>
            public const String trueName = "trueName";

            ///<summary></summary>
            public const String userLevel = "userLevel";

        }
        #endregion
    }

    /// <summary>mcsDevUser接口</summary>
    /// <remarks></remarks>
    public partial interface ImcsDevUser
    {
        #region 属性
        /// <summary></summary>
        String alipayUser { get; set; }

        /// <summary></summary>
        DateTime attime { get; set; }

        /// <summary></summary>
        Decimal balance { get; set; }

        /// <summary></summary>
        Int32 Buckle { get; set; }

        /// <summary></summary>
        Int32 devClassId { get; set; }

        /// <summary></summary>
        Int32 devIncode { get; set; }

        /// <summary></summary>
        String devName { get; set; }

        /// <summary></summary>
        String devPwd { get; set; }

        /// <summary></summary>
        String email { get; set; }

        /// <summary></summary>
        Int64 id { get; set; }

        /// <summary></summary>
        Int32 isDeveloper { get; set; }

        /// <summary></summary>
        Int32 isSuper { get; set; }

        /// <summary></summary>
        Int32 itemIncome { get; set; }

        /// <summary></summary>
        String notItem { get; set; }

        /// <summary></summary>
        String onlyUid { get; set; }

        /// <summary></summary>
        String phone { get; set; }

        /// <summary></summary>
        Decimal point { get; set; }

        /// <summary></summary>
        String qq { get; set; }

        /// <summary></summary>
        String regip { get; set; }

        /// <summary></summary>
        Int32 superdevId { get; set; }

        /// <summary></summary>
        Int32 superdevIncome { get; set; }

        /// <summary></summary>
        String trueName { get; set; }

        /// <summary></summary>
        Int32 userLevel { get; set; }
        #endregion

        #region 获取/设置 字段值
        /// <summary>获取/设置 字段值。</summary>
        /// <param name="name">字段名</param>
        /// <returns></returns>
        Object this[String name] { get; set; }
        #endregion
    }
}