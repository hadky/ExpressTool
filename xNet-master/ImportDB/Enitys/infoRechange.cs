using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Xml.Serialization;
using XCode;
using XCode.Configuration;
using XCode.DataAccessLayer;

namespace yikaPoJie.Yika.Entity
{
    /// <summary>infoRechange</summary>
    /// <remarks></remarks>
    [Serializable]
    [DataObject]
    [Description("")]
    [BindTable("infoRechange", Description = "", ConnName = "Yika", DbType = DatabaseType.SqlServer)]
    public abstract partial class infoRechange<TEntity> : IinfoRechange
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

        private Decimal _balance;
        /// <summary></summary>
        [DisplayName("balance")]
        [Description("")]
        [DataObjectField(false, false, false, 9)]
        [BindColumn(2, "balance", "", null, "decimal", 9, 2, false)]
        public virtual Decimal balance
        {
            get { return _balance; }
            set { if (OnPropertyChanging(__.balance, value)) { _balance = value; OnPropertyChanged(__.balance); } }
        }

        private Int64 _id;
        /// <summary></summary>
        [DisplayName("id")]
        [Description("")]
        [DataObjectField(false, false, false, 19)]
        [BindColumn(3, "id", "", null, "bigint", 20, 0, false)]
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
        [BindColumn(4, "ip", "", null, "varchar(50)", 0, 0, true)]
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
        [BindColumn(5, "mcsdb", "", null, "varchar(50)", 0, 0, true)]
        public virtual String mcsdb
        {
            get { return _mcsdb; }
            set { if (OnPropertyChanging(__.mcsdb, value)) { _mcsdb = value; OnPropertyChanged(__.mcsdb); } }
        }

        private String _opt;
        /// <summary></summary>
        [DisplayName("opt")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(6, "opt", "", null, "varchar(50)", 0, 0, true)]
        public virtual String opt
        {
            get { return _opt; }
            set { if (OnPropertyChanging(__.opt, value)) { _opt = value; OnPropertyChanged(__.opt); } }
        }

        private String _orderID;
        /// <summary></summary>
        [DisplayName("orderID")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(7, "orderID", "", null, "varchar(50)", 0, 0, true)]
        public virtual String orderID
        {
            get { return _orderID; }
            set { if (OnPropertyChanging(__.orderID, value)) { _orderID = value; OnPropertyChanged(__.orderID); } }
        }

        private Int64 _userid;
        /// <summary></summary>
        [DisplayName("userid")]
        [Description("")]
        [DataObjectField(false, false, false, 19)]
        [BindColumn(8, "userid", "", null, "bigint", 20, 0, false)]
        public virtual Int64 userid
        {
            get { return _userid; }
            set { if (OnPropertyChanging(__.userid, value)) { _userid = value; OnPropertyChanged(__.userid); } }
        }

        private String _username;
        /// <summary></summary>
        [DisplayName("username")]
        [Description("")]
        [DataObjectField(false, false, false, 50)]
        [BindColumn(9, "username", "", null, "varchar(50)", 0, 0, true)]
        public virtual String username
        {
            get { return _username; }
            set { if (OnPropertyChanging(__.username, value)) { _username = value; OnPropertyChanged(__.username); } }
        }

        private Int64 _Webid;
        /// <summary></summary>
        [DisplayName("Webid")]
        [Description("")]
        [DataObjectField(false, false, true, 19)]
        [BindColumn(10, "Webid", "", null, "bigint", 20, 0, false)]
        public virtual Int64 Webid
        {
            get { return _Webid; }
            set { if (OnPropertyChanging(__.Webid, value)) { _Webid = value; OnPropertyChanged(__.Webid); } }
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
                    case __.balance : return _balance;
                    case __.id : return _id;
                    case __.ip : return _ip;
                    case __.mcsdb : return _mcsdb;
                    case __.opt : return _opt;
                    case __.orderID : return _orderID;
                    case __.userid : return _userid;
                    case __.username : return _username;
                    case __.Webid : return _Webid;
                    default: return base[name];
                }
            }
            set
            {
                switch (name)
                {
                    case __.attime : _attime = Convert.ToDateTime(value); break;
                    case __.balance : _balance = Convert.ToDecimal(value); break;
                    case __.id : _id = Convert.ToInt64(value); break;
                    case __.ip : _ip = Convert.ToString(value); break;
                    case __.mcsdb : _mcsdb = Convert.ToString(value); break;
                    case __.opt : _opt = Convert.ToString(value); break;
                    case __.orderID : _orderID = Convert.ToString(value); break;
                    case __.userid : _userid = Convert.ToInt64(value); break;
                    case __.username : _username = Convert.ToString(value); break;
                    case __.Webid : _Webid = Convert.ToInt64(value); break;
                    default: base[name] = value; break;
                }
            }
        }
        #endregion

        #region 字段名
        /// <summary>取得infoRechange字段信息的快捷方式</summary>
        partial class _
        {
            ///<summary></summary>
            public static readonly Field attime = FindByName(__.attime);

            ///<summary></summary>
            public static readonly Field balance = FindByName(__.balance);

            ///<summary></summary>
            public static readonly Field id = FindByName(__.id);

            ///<summary></summary>
            public static readonly Field ip = FindByName(__.ip);

            ///<summary></summary>
            public static readonly Field mcsdb = FindByName(__.mcsdb);

            ///<summary></summary>
            public static readonly Field opt = FindByName(__.opt);

            ///<summary></summary>
            public static readonly Field orderID = FindByName(__.orderID);

            ///<summary></summary>
            public static readonly Field userid = FindByName(__.userid);

            ///<summary></summary>
            public static readonly Field username = FindByName(__.username);

            ///<summary></summary>
            public static readonly Field Webid = FindByName(__.Webid);

            static Field FindByName(String name) { return Meta.Table.FindByName(name); }
        }

        /// <summary>取得infoRechange字段名称的快捷方式</summary>
        partial class __
        {
            ///<summary></summary>
            public const String attime = "attime";

            ///<summary></summary>
            public const String balance = "balance";

            ///<summary></summary>
            public const String id = "id";

            ///<summary></summary>
            public const String ip = "ip";

            ///<summary></summary>
            public const String mcsdb = "mcsdb";

            ///<summary></summary>
            public const String opt = "opt";

            ///<summary></summary>
            public const String orderID = "orderID";

            ///<summary></summary>
            public const String userid = "userid";

            ///<summary></summary>
            public const String username = "username";

            ///<summary></summary>
            public const String Webid = "Webid";

        }
        #endregion
    }

    /// <summary>infoRechange接口</summary>
    /// <remarks></remarks>
    public partial interface IinfoRechange
    {
        #region 属性
        /// <summary></summary>
        DateTime attime { get; set; }

        /// <summary></summary>
        Decimal balance { get; set; }

        /// <summary></summary>
        Int64 id { get; set; }

        /// <summary></summary>
        String ip { get; set; }

        /// <summary></summary>
        String mcsdb { get; set; }

        /// <summary></summary>
        String opt { get; set; }

        /// <summary></summary>
        String orderID { get; set; }

        /// <summary></summary>
        Int64 userid { get; set; }

        /// <summary></summary>
        String username { get; set; }

        /// <summary></summary>
        Int64 Webid { get; set; }
        #endregion

        #region 获取/设置 字段值
        /// <summary>获取/设置 字段值。</summary>
        /// <param name="name">字段名</param>
        /// <returns></returns>
        Object this[String name] { get; set; }
        #endregion
    }
}