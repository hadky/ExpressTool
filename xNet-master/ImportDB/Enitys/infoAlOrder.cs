using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Xml.Serialization;
using XCode;
using XCode.Configuration;
using XCode.DataAccessLayer;

namespace yikaPoJie.Yika.Entity
{
    /// <summary>infoAlOrder</summary>
    /// <remarks></remarks>
    [Serializable]
    [DataObject]
    [Description("")]
    [BindTable("infoAlOrder", Description = "", ConnName = "Yika", DbType = DatabaseType.SqlServer)]
    public abstract partial class infoAlOrder<TEntity> : IinfoAlOrder
    {
        #region 属性
        private String _alitime;
        /// <summary></summary>
        [DisplayName("alitime")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(1, "alitime", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String alitime
        {
            get { return _alitime; }
            set { if (OnPropertyChanging(__.alitime, value)) { _alitime = value; OnPropertyChanged(__.alitime); } }
        }

        private DateTime _attime;
        /// <summary></summary>
        [DisplayName("attime")]
        [Description("")]
        [DataObjectField(false, false, true, 3)]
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

        private Int64 _id;
        /// <summary></summary>
        [DisplayName("id")]
        [Description("")]
        [DataObjectField(false, false, false, 19)]
        [BindColumn(4, "id", "", null, "bigint", 20, 0, false)]
        public virtual Int64 id
        {
            get { return _id; }
            set { if (OnPropertyChanging(__.id, value)) { _id = value; OnPropertyChanged(__.id); } }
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
        [BindColumn(6, "opt", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String opt
        {
            get { return _opt; }
            set { if (OnPropertyChanging(__.opt, value)) { _opt = value; OnPropertyChanged(__.opt); } }
        }

        private String _orderid;
        /// <summary></summary>
        [DisplayName("orderid")]
        [Description("")]
        [DataObjectField(false, false, false, 50)]
        [BindColumn(7, "orderid", "", null, "varchar(50)", 0, 0, true)]
        public virtual String orderid
        {
            get { return _orderid; }
            set { if (OnPropertyChanging(__.orderid, value)) { _orderid = value; OnPropertyChanged(__.orderid); } }
        }

        private Int64 _userid;
        /// <summary></summary>
        [DisplayName("userid")]
        [Description("")]
        [DataObjectField(false, false, true, 19)]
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
        [DataObjectField(false, false, true, 50)]
        [BindColumn(9, "username", "", null, "varchar(50)", 0, 0, true)]
        public virtual String username
        {
            get { return _username; }
            set { if (OnPropertyChanging(__.username, value)) { _username = value; OnPropertyChanged(__.username); } }
        }

        private Int64 _webid;
        /// <summary></summary>
        [DisplayName("webid")]
        [Description("")]
        [DataObjectField(false, false, true, 19)]
        [BindColumn(10, "webid", "", null, "bigint", 20, 0, false)]
        public virtual Int64 webid
        {
            get { return _webid; }
            set { if (OnPropertyChanging(__.webid, value)) { _webid = value; OnPropertyChanged(__.webid); } }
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
                    case __.alitime : return _alitime;
                    case __.attime : return _attime;
                    case __.balance : return _balance;
                    case __.id : return _id;
                    case __.mcsdb : return _mcsdb;
                    case __.opt : return _opt;
                    case __.orderid : return _orderid;
                    case __.userid : return _userid;
                    case __.username : return _username;
                    case __.webid : return _webid;
                    default: return base[name];
                }
            }
            set
            {
                switch (name)
                {
                    case __.alitime : _alitime = Convert.ToString(value); break;
                    case __.attime : _attime = Convert.ToDateTime(value); break;
                    case __.balance : _balance = Convert.ToDecimal(value); break;
                    case __.id : _id = Convert.ToInt64(value); break;
                    case __.mcsdb : _mcsdb = Convert.ToString(value); break;
                    case __.opt : _opt = Convert.ToString(value); break;
                    case __.orderid : _orderid = Convert.ToString(value); break;
                    case __.userid : _userid = Convert.ToInt64(value); break;
                    case __.username : _username = Convert.ToString(value); break;
                    case __.webid : _webid = Convert.ToInt64(value); break;
                    default: base[name] = value; break;
                }
            }
        }
        #endregion

        #region 字段名
        /// <summary>取得infoAlOrder字段信息的快捷方式</summary>
        partial class _
        {
            ///<summary></summary>
            public static readonly Field alitime = FindByName(__.alitime);

            ///<summary></summary>
            public static readonly Field attime = FindByName(__.attime);

            ///<summary></summary>
            public static readonly Field balance = FindByName(__.balance);

            ///<summary></summary>
            public static readonly Field id = FindByName(__.id);

            ///<summary></summary>
            public static readonly Field mcsdb = FindByName(__.mcsdb);

            ///<summary></summary>
            public static readonly Field opt = FindByName(__.opt);

            ///<summary></summary>
            public static readonly Field orderid = FindByName(__.orderid);

            ///<summary></summary>
            public static readonly Field userid = FindByName(__.userid);

            ///<summary></summary>
            public static readonly Field username = FindByName(__.username);

            ///<summary></summary>
            public static readonly Field webid = FindByName(__.webid);

            static Field FindByName(String name) { return Meta.Table.FindByName(name); }
        }

        /// <summary>取得infoAlOrder字段名称的快捷方式</summary>
        partial class __
        {
            ///<summary></summary>
            public const String alitime = "alitime";

            ///<summary></summary>
            public const String attime = "attime";

            ///<summary></summary>
            public const String balance = "balance";

            ///<summary></summary>
            public const String id = "id";

            ///<summary></summary>
            public const String mcsdb = "mcsdb";

            ///<summary></summary>
            public const String opt = "opt";

            ///<summary></summary>
            public const String orderid = "orderid";

            ///<summary></summary>
            public const String userid = "userid";

            ///<summary></summary>
            public const String username = "username";

            ///<summary></summary>
            public const String webid = "webid";

        }
        #endregion
    }

    /// <summary>infoAlOrder接口</summary>
    /// <remarks></remarks>
    public partial interface IinfoAlOrder
    {
        #region 属性
        /// <summary></summary>
        String alitime { get; set; }

        /// <summary></summary>
        DateTime attime { get; set; }

        /// <summary></summary>
        Decimal balance { get; set; }

        /// <summary></summary>
        Int64 id { get; set; }

        /// <summary></summary>
        String mcsdb { get; set; }

        /// <summary></summary>
        String opt { get; set; }

        /// <summary></summary>
        String orderid { get; set; }

        /// <summary></summary>
        Int64 userid { get; set; }

        /// <summary></summary>
        String username { get; set; }

        /// <summary></summary>
        Int64 webid { get; set; }
        #endregion

        #region 获取/设置 字段值
        /// <summary>获取/设置 字段值。</summary>
        /// <param name="name">字段名</param>
        /// <returns></returns>
        Object this[String name] { get; set; }
        #endregion
    }
}