using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Xml.Serialization;
using XCode;
using XCode.Configuration;
using XCode.DataAccessLayer;

namespace yikaPoJie.Yika.Entity
{
    /// <summary>infoLink</summary>
    /// <remarks></remarks>
    [Serializable]
    [DataObject]
    [Description("")]
    [BindTable("infoLink", Description = "", ConnName = "Yika", DbType = DatabaseType.SqlServer)]
    public abstract partial class infoLink<TEntity> : IinfoLink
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

        private String _mcsdb;
        /// <summary></summary>
        [DisplayName("mcsdb")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(3, "mcsdb", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String mcsdb
        {
            get { return _mcsdb; }
            set { if (OnPropertyChanging(__.mcsdb, value)) { _mcsdb = value; OnPropertyChanged(__.mcsdb); } }
        }

        private String _name;
        /// <summary></summary>
        [DisplayName("name")]
        [Description("")]
        [DataObjectField(false, false, false, 50)]
        [BindColumn(4, "name", "", null, "nvarchar(50)", 0, 0, true, Master=true)]
        public virtual String name
        {
            get { return _name; }
            set { if (OnPropertyChanging(__.name, value)) { _name = value; OnPropertyChanged(__.name); } }
        }

        private Int64 _opt;
        /// <summary></summary>
        [DisplayName("opt")]
        [Description("")]
        [DataObjectField(false, false, false, 19)]
        [BindColumn(5, "opt", "", null, "bigint", 20, 0, false)]
        public virtual Int64 opt
        {
            get { return _opt; }
            set { if (OnPropertyChanging(__.opt, value)) { _opt = value; OnPropertyChanged(__.opt); } }
        }

        private String _url;
        /// <summary></summary>
        [DisplayName("url")]
        [Description("")]
        [DataObjectField(false, false, false, 250)]
        [BindColumn(6, "url", "", null, "nvarchar(250)", 0, 0, true)]
        public virtual String url
        {
            get { return _url; }
            set { if (OnPropertyChanging(__.url, value)) { _url = value; OnPropertyChanged(__.url); } }
        }

        private Int64 _WebID;
        /// <summary></summary>
        [DisplayName("WebID")]
        [Description("")]
        [DataObjectField(false, false, true, 19)]
        [BindColumn(7, "WebID", "", null, "bigint", 20, 0, false)]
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
                    case __.id : return _id;
                    case __.mcsdb : return _mcsdb;
                    case __.name : return _name;
                    case __.opt : return _opt;
                    case __.url : return _url;
                    case __.WebID : return _WebID;
                    default: return base[name];
                }
            }
            set
            {
                switch (name)
                {
                    case __.attime : _attime = Convert.ToDateTime(value); break;
                    case __.id : _id = Convert.ToInt64(value); break;
                    case __.mcsdb : _mcsdb = Convert.ToString(value); break;
                    case __.name : _name = Convert.ToString(value); break;
                    case __.opt : _opt = Convert.ToInt64(value); break;
                    case __.url : _url = Convert.ToString(value); break;
                    case __.WebID : _WebID = Convert.ToInt64(value); break;
                    default: base[name] = value; break;
                }
            }
        }
        #endregion

        #region 字段名
        /// <summary>取得infoLink字段信息的快捷方式</summary>
        partial class _
        {
            ///<summary></summary>
            public static readonly Field attime = FindByName(__.attime);

            ///<summary></summary>
            public static readonly Field id = FindByName(__.id);

            ///<summary></summary>
            public static readonly Field mcsdb = FindByName(__.mcsdb);

            ///<summary></summary>
            public static readonly Field name = FindByName(__.name);

            ///<summary></summary>
            public static readonly Field opt = FindByName(__.opt);

            ///<summary></summary>
            public static readonly Field url = FindByName(__.url);

            ///<summary></summary>
            public static readonly Field WebID = FindByName(__.WebID);

            static Field FindByName(String name) { return Meta.Table.FindByName(name); }
        }

        /// <summary>取得infoLink字段名称的快捷方式</summary>
        partial class __
        {
            ///<summary></summary>
            public const String attime = "attime";

            ///<summary></summary>
            public const String id = "id";

            ///<summary></summary>
            public const String mcsdb = "mcsdb";

            ///<summary></summary>
            public const String name = "name";

            ///<summary></summary>
            public const String opt = "opt";

            ///<summary></summary>
            public const String url = "url";

            ///<summary></summary>
            public const String WebID = "WebID";

        }
        #endregion
    }

    /// <summary>infoLink接口</summary>
    /// <remarks></remarks>
    public partial interface IinfoLink
    {
        #region 属性
        /// <summary></summary>
        DateTime attime { get; set; }

        /// <summary></summary>
        Int64 id { get; set; }

        /// <summary></summary>
        String mcsdb { get; set; }

        /// <summary></summary>
        String name { get; set; }

        /// <summary></summary>
        Int64 opt { get; set; }

        /// <summary></summary>
        String url { get; set; }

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