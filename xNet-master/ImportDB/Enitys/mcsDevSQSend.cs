using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Xml.Serialization;
using XCode;
using XCode.Configuration;
using XCode.DataAccessLayer;

namespace yikaPoJie.Yika.Entity
{
    /// <summary>mcsDevSQSend</summary>
    /// <remarks></remarks>
    [Serializable]
    [DataObject]
    [Description("")]
    [BindTable("mcsDevSQSend", Description = "", ConnName = "Yika", DbType = DatabaseType.SqlServer)]
    public abstract partial class mcsDevSQSend<TEntity> : ImcsDevSQSend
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

        private String _devid;
        /// <summary></summary>
        [DisplayName("devid")]
        [Description("")]
        [DataObjectField(false, false, false, 50)]
        [BindColumn(2, "devid", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String devid
        {
            get { return _devid; }
            set { if (OnPropertyChanging(__.devid, value)) { _devid = value; OnPropertyChanged(__.devid); } }
        }

        private String _DevName;
        /// <summary></summary>
        [DisplayName("DevName")]
        [Description("")]
        [DataObjectField(false, false, false, 255)]
        [BindColumn(3, "DevName", "", null, "nvarchar(255)", 0, 0, true)]
        public virtual String DevName
        {
            get { return _DevName; }
            set { if (OnPropertyChanging(__.DevName, value)) { _DevName = value; OnPropertyChanged(__.DevName); } }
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

        private String _ka;
        /// <summary></summary>
        [DisplayName("ka")]
        [Description("")]
        [DataObjectField(false, false, true, 2147483647)]
        [BindColumn(5, "ka", "", null, "text", 0, 0, true)]
        public virtual String ka
        {
            get { return _ka; }
            set { if (OnPropertyChanging(__.ka, value)) { _ka = value; OnPropertyChanged(__.ka); } }
        }

        private String _kb;
        /// <summary></summary>
        [DisplayName("kb")]
        [Description("")]
        [DataObjectField(false, false, true, 2147483647)]
        [BindColumn(6, "kb", "", null, "text", 0, 0, true)]
        public virtual String kb
        {
            get { return _kb; }
            set { if (OnPropertyChanging(__.kb, value)) { _kb = value; OnPropertyChanged(__.kb); } }
        }

        private String _kc;
        /// <summary></summary>
        [DisplayName("kc")]
        [Description("")]
        [DataObjectField(false, false, true, 2147483647)]
        [BindColumn(7, "kc", "", null, "text", 0, 0, true)]
        public virtual String kc
        {
            get { return _kc; }
            set { if (OnPropertyChanging(__.kc, value)) { _kc = value; OnPropertyChanged(__.kc); } }
        }

        private String _kd;
        /// <summary></summary>
        [DisplayName("kd")]
        [Description("")]
        [DataObjectField(false, false, true, 2147483647)]
        [BindColumn(8, "kd", "", null, "text", 0, 0, true)]
        public virtual String kd
        {
            get { return _kd; }
            set { if (OnPropertyChanging(__.kd, value)) { _kd = value; OnPropertyChanged(__.kd); } }
        }

        private String _knum;
        /// <summary></summary>
        [DisplayName("knum")]
        [Description("")]
        [DataObjectField(false, false, true, 10)]
        [BindColumn(9, "knum", "", null, "nchar(10)", 0, 0, true)]
        public virtual String knum
        {
            get { return _knum; }
            set { if (OnPropertyChanging(__.knum, value)) { _knum = value; OnPropertyChanged(__.knum); } }
        }

        private Int32 _kra;
        /// <summary></summary>
        [DisplayName("kra")]
        [Description("")]
        [DataObjectField(false, false, true, 10)]
        [BindColumn(10, "kra", "", null, "int", 10, 0, false)]
        public virtual Int32 kra
        {
            get { return _kra; }
            set { if (OnPropertyChanging(__.kra, value)) { _kra = value; OnPropertyChanged(__.kra); } }
        }

        private Int32 _krb;
        /// <summary></summary>
        [DisplayName("krb")]
        [Description("")]
        [DataObjectField(false, false, true, 10)]
        [BindColumn(11, "krb", "", null, "int", 10, 0, false)]
        public virtual Int32 krb
        {
            get { return _krb; }
            set { if (OnPropertyChanging(__.krb, value)) { _krb = value; OnPropertyChanged(__.krb); } }
        }

        private Int32 _krc;
        /// <summary></summary>
        [DisplayName("krc")]
        [Description("")]
        [DataObjectField(false, false, true, 10)]
        [BindColumn(12, "krc", "", null, "int", 10, 0, false)]
        public virtual Int32 krc
        {
            get { return _krc; }
            set { if (OnPropertyChanging(__.krc, value)) { _krc = value; OnPropertyChanged(__.krc); } }
        }

        private String _opt;
        /// <summary></summary>
        [DisplayName("opt")]
        [Description("")]
        [DataObjectField(false, false, true, 255)]
        [BindColumn(13, "opt", "", null, "nvarchar(255)", 0, 0, true)]
        public virtual String opt
        {
            get { return _opt; }
            set { if (OnPropertyChanging(__.opt, value)) { _opt = value; OnPropertyChanged(__.opt); } }
        }

        private String _Start;
        /// <summary></summary>
        [DisplayName("Start")]
        [Description("")]
        [DataObjectField(false, false, false, 50)]
        [BindColumn(14, "Start", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String Start
        {
            get { return _Start; }
            set { if (OnPropertyChanging(__.Start, value)) { _Start = value; OnPropertyChanged(__.Start); } }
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
                    case __.devid : return _devid;
                    case __.DevName : return _DevName;
                    case __.id : return _id;
                    case __.ka : return _ka;
                    case __.kb : return _kb;
                    case __.kc : return _kc;
                    case __.kd : return _kd;
                    case __.knum : return _knum;
                    case __.kra : return _kra;
                    case __.krb : return _krb;
                    case __.krc : return _krc;
                    case __.opt : return _opt;
                    case __.Start : return _Start;
                    default: return base[name];
                }
            }
            set
            {
                switch (name)
                {
                    case __.attime : _attime = Convert.ToDateTime(value); break;
                    case __.devid : _devid = Convert.ToString(value); break;
                    case __.DevName : _DevName = Convert.ToString(value); break;
                    case __.id : _id = Convert.ToInt64(value); break;
                    case __.ka : _ka = Convert.ToString(value); break;
                    case __.kb : _kb = Convert.ToString(value); break;
                    case __.kc : _kc = Convert.ToString(value); break;
                    case __.kd : _kd = Convert.ToString(value); break;
                    case __.knum : _knum = Convert.ToString(value); break;
                    case __.kra : _kra = Convert.ToInt32(value); break;
                    case __.krb : _krb = Convert.ToInt32(value); break;
                    case __.krc : _krc = Convert.ToInt32(value); break;
                    case __.opt : _opt = Convert.ToString(value); break;
                    case __.Start : _Start = Convert.ToString(value); break;
                    default: base[name] = value; break;
                }
            }
        }
        #endregion

        #region 字段名
        /// <summary>取得mcsDevSQSend字段信息的快捷方式</summary>
        partial class _
        {
            ///<summary></summary>
            public static readonly Field attime = FindByName(__.attime);

            ///<summary></summary>
            public static readonly Field devid = FindByName(__.devid);

            ///<summary></summary>
            public static readonly Field DevName = FindByName(__.DevName);

            ///<summary></summary>
            public static readonly Field id = FindByName(__.id);

            ///<summary></summary>
            public static readonly Field ka = FindByName(__.ka);

            ///<summary></summary>
            public static readonly Field kb = FindByName(__.kb);

            ///<summary></summary>
            public static readonly Field kc = FindByName(__.kc);

            ///<summary></summary>
            public static readonly Field kd = FindByName(__.kd);

            ///<summary></summary>
            public static readonly Field knum = FindByName(__.knum);

            ///<summary></summary>
            public static readonly Field kra = FindByName(__.kra);

            ///<summary></summary>
            public static readonly Field krb = FindByName(__.krb);

            ///<summary></summary>
            public static readonly Field krc = FindByName(__.krc);

            ///<summary></summary>
            public static readonly Field opt = FindByName(__.opt);

            ///<summary></summary>
            public static readonly Field Start = FindByName(__.Start);

            static Field FindByName(String name) { return Meta.Table.FindByName(name); }
        }

        /// <summary>取得mcsDevSQSend字段名称的快捷方式</summary>
        partial class __
        {
            ///<summary></summary>
            public const String attime = "attime";

            ///<summary></summary>
            public const String devid = "devid";

            ///<summary></summary>
            public const String DevName = "DevName";

            ///<summary></summary>
            public const String id = "id";

            ///<summary></summary>
            public const String ka = "ka";

            ///<summary></summary>
            public const String kb = "kb";

            ///<summary></summary>
            public const String kc = "kc";

            ///<summary></summary>
            public const String kd = "kd";

            ///<summary></summary>
            public const String knum = "knum";

            ///<summary></summary>
            public const String kra = "kra";

            ///<summary></summary>
            public const String krb = "krb";

            ///<summary></summary>
            public const String krc = "krc";

            ///<summary></summary>
            public const String opt = "opt";

            ///<summary></summary>
            public const String Start = "Start";

        }
        #endregion
    }

    /// <summary>mcsDevSQSend接口</summary>
    /// <remarks></remarks>
    public partial interface ImcsDevSQSend
    {
        #region 属性
        /// <summary></summary>
        DateTime attime { get; set; }

        /// <summary></summary>
        String devid { get; set; }

        /// <summary></summary>
        String DevName { get; set; }

        /// <summary></summary>
        Int64 id { get; set; }

        /// <summary></summary>
        String ka { get; set; }

        /// <summary></summary>
        String kb { get; set; }

        /// <summary></summary>
        String kc { get; set; }

        /// <summary></summary>
        String kd { get; set; }

        /// <summary></summary>
        String knum { get; set; }

        /// <summary></summary>
        Int32 kra { get; set; }

        /// <summary></summary>
        Int32 krb { get; set; }

        /// <summary></summary>
        Int32 krc { get; set; }

        /// <summary></summary>
        String opt { get; set; }

        /// <summary></summary>
        String Start { get; set; }
        #endregion

        #region 获取/设置 字段值
        /// <summary>获取/设置 字段值。</summary>
        /// <param name="name">字段名</param>
        /// <returns></returns>
        Object this[String name] { get; set; }
        #endregion
    }
}