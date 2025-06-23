using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Xml.Serialization;
using XCode;
using XCode.Configuration;
using XCode.DataAccessLayer;

namespace yikaPoJie.Yika.Entity
{
    /// <summary>baseItem</summary>
    /// <remarks></remarks>
    [Serializable]
    [DataObject]
    [Description("")]
    [BindTable("baseItem", Description = "", ConnName = "Yika", DbType = DatabaseType.SqlServer)]
    public abstract partial class baseItem<TEntity> : IbaseItem
    {
        #region 属性
        private Int32 _ableCount;
        /// <summary></summary>
        [DisplayName("ableCount")]
        [Description("")]
        [DataObjectField(false, false, false, 10)]
        [BindColumn(1, "ableCount", "", null, "int", 10, 0, false)]
        public virtual Int32 ableCount
        {
            get { return _ableCount; }
            set { if (OnPropertyChanging(__.ableCount, value)) { _ableCount = value; OnPropertyChanged(__.ableCount); } }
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

        private Int32 _devIncome;
        /// <summary></summary>
        [DisplayName("devIncome")]
        [Description("")]
        [DataObjectField(false, false, false, 10)]
        [BindColumn(3, "devIncome", "", null, "int", 10, 0, false)]
        public virtual Int32 devIncome
        {
            get { return _devIncome; }
            set { if (OnPropertyChanging(__.devIncome, value)) { _devIncome = value; OnPropertyChanged(__.devIncome); } }
        }

        private Int32 _extime;
        /// <summary></summary>
        [DisplayName("extime")]
        [Description("")]
        [DataObjectField(false, false, false, 10)]
        [BindColumn(4, "extime", "", null, "int", 10, 0, false)]
        public virtual Int32 extime
        {
            get { return _extime; }
            set { if (OnPropertyChanging(__.extime, value)) { _extime = value; OnPropertyChanged(__.extime); } }
        }

        private Int32 _id;
        /// <summary></summary>
        [DisplayName("id")]
        [Description("")]
        [DataObjectField(false, false, false, 10)]
        [BindColumn(5, "id", "", null, "int", 10, 0, false)]
        public virtual Int32 id
        {
            get { return _id; }
            set { if (OnPropertyChanging(__.id, value)) { _id = value; OnPropertyChanged(__.id); } }
        }

        private Int32 _isUse;
        /// <summary></summary>
        [DisplayName("isUse")]
        [Description("")]
        [DataObjectField(false, false, false, 10)]
        [BindColumn(6, "isUse", "", null, "int", 10, 0, false)]
        public virtual Int32 isUse
        {
            get { return _isUse; }
            set { if (OnPropertyChanging(__.isUse, value)) { _isUse = value; OnPropertyChanged(__.isUse); } }
        }

        private String _name;
        /// <summary></summary>
        [DisplayName("name")]
        [Description("")]
        [DataObjectField(false, false, false, 100)]
        [BindColumn(7, "name", "", null, "varchar(100)", 0, 0, true, Master=true)]
        public virtual String name
        {
            get { return _name; }
            set { if (OnPropertyChanging(__.name, value)) { _name = value; OnPropertyChanged(__.name); } }
        }

        private Decimal _price;
        /// <summary></summary>
        [DisplayName("price")]
        [Description("")]
        [DataObjectField(false, false, false, 9)]
        [BindColumn(8, "price", "", null, "decimal", 9, 2, false)]
        public virtual Decimal price
        {
            get { return _price; }
            set { if (OnPropertyChanging(__.price, value)) { _price = value; OnPropertyChanged(__.price); } }
        }

        private String _Receiv;
        /// <summary></summary>
        [DisplayName("Receiv")]
        [Description("")]
        [DataObjectField(false, false, true, 100)]
        [BindColumn(9, "Receiv", "", null, "varchar(100)", 0, 0, true)]
        public virtual String Receiv
        {
            get { return _Receiv; }
            set { if (OnPropertyChanging(__.Receiv, value)) { _Receiv = value; OnPropertyChanged(__.Receiv); } }
        }

        private String _sendDX;
        /// <summary></summary>
        [DisplayName("sendDX")]
        [Description("")]
        [DataObjectField(false, false, true, 30)]
        [BindColumn(10, "sendDX", "", null, "varchar(30)", 0, 0, true)]
        public virtual String sendDX
        {
            get { return _sendDX; }
            set { if (OnPropertyChanging(__.sendDX, value)) { _sendDX = value; OnPropertyChanged(__.sendDX); } }
        }

        private String _sendLT;
        /// <summary></summary>
        [DisplayName("sendLT")]
        [Description("")]
        [DataObjectField(false, false, true, 30)]
        [BindColumn(11, "sendLT", "", null, "varchar(30)", 0, 0, true)]
        public virtual String sendLT
        {
            get { return _sendLT; }
            set { if (OnPropertyChanging(__.sendLT, value)) { _sendLT = value; OnPropertyChanged(__.sendLT); } }
        }

        private String _sendOther;
        /// <summary></summary>
        [DisplayName("sendOther")]
        [Description("")]
        [DataObjectField(false, false, true, 30)]
        [BindColumn(12, "sendOther", "", null, "varchar(30)", 0, 0, true)]
        public virtual String sendOther
        {
            get { return _sendOther; }
            set { if (OnPropertyChanging(__.sendOther, value)) { _sendOther = value; OnPropertyChanged(__.sendOther); } }
        }

        private String _sendYD;
        /// <summary></summary>
        [DisplayName("sendYD")]
        [Description("")]
        [DataObjectField(false, false, true, 30)]
        [BindColumn(13, "sendYD", "", null, "varchar(30)", 0, 0, true)]
        public virtual String sendYD
        {
            get { return _sendYD; }
            set { if (OnPropertyChanging(__.sendYD, value)) { _sendYD = value; OnPropertyChanged(__.sendYD); } }
        }

        private String _template;
        /// <summary></summary>
        [DisplayName("template")]
        [Description("")]
        [DataObjectField(false, false, false, 1250)]
        [BindColumn(14, "template", "", null, "nvarchar(1250)", 0, 0, true)]
        public virtual String template
        {
            get { return _template; }
            set { if (OnPropertyChanging(__.template, value)) { _template = value; OnPropertyChanged(__.template); } }
        }

        private Int32 _type;
        /// <summary></summary>
        [DisplayName("type")]
        [Description("")]
        [DataObjectField(false, false, false, 10)]
        [BindColumn(15, "type", "", null, "int", 10, 0, false)]
        public virtual Int32 type
        {
            get { return _type; }
            set { if (OnPropertyChanging(__.type, value)) { _type = value; OnPropertyChanged(__.type); } }
        }

        private String _url;
        /// <summary></summary>
        [DisplayName("url")]
        [Description("")]
        [DataObjectField(false, false, true, 100)]
        [BindColumn(16, "url", "", null, "varchar(100)", 0, 0, true)]
        public virtual String url
        {
            get { return _url; }
            set { if (OnPropertyChanging(__.url, value)) { _url = value; OnPropertyChanged(__.url); } }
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
                    case __.ableCount : return _ableCount;
                    case __.attime : return _attime;
                    case __.devIncome : return _devIncome;
                    case __.extime : return _extime;
                    case __.id : return _id;
                    case __.isUse : return _isUse;
                    case __.name : return _name;
                    case __.price : return _price;
                    case __.Receiv : return _Receiv;
                    case __.sendDX : return _sendDX;
                    case __.sendLT : return _sendLT;
                    case __.sendOther : return _sendOther;
                    case __.sendYD : return _sendYD;
                    case __.template : return _template;
                    case __.type : return _type;
                    case __.url : return _url;
                    default: return base[name];
                }
            }
            set
            {
                switch (name)
                {
                    case __.ableCount : _ableCount = Convert.ToInt32(value); break;
                    case __.attime : _attime = Convert.ToDateTime(value); break;
                    case __.devIncome : _devIncome = Convert.ToInt32(value); break;
                    case __.extime : _extime = Convert.ToInt32(value); break;
                    case __.id : _id = Convert.ToInt32(value); break;
                    case __.isUse : _isUse = Convert.ToInt32(value); break;
                    case __.name : _name = Convert.ToString(value); break;
                    case __.price : _price = Convert.ToDecimal(value); break;
                    case __.Receiv : _Receiv = Convert.ToString(value); break;
                    case __.sendDX : _sendDX = Convert.ToString(value); break;
                    case __.sendLT : _sendLT = Convert.ToString(value); break;
                    case __.sendOther : _sendOther = Convert.ToString(value); break;
                    case __.sendYD : _sendYD = Convert.ToString(value); break;
                    case __.template : _template = Convert.ToString(value); break;
                    case __.type : _type = Convert.ToInt32(value); break;
                    case __.url : _url = Convert.ToString(value); break;
                    default: base[name] = value; break;
                }
            }
        }
        #endregion

        #region 字段名
        /// <summary>取得baseItem字段信息的快捷方式</summary>
        partial class _
        {
            ///<summary></summary>
            public static readonly Field ableCount = FindByName(__.ableCount);

            ///<summary></summary>
            public static readonly Field attime = FindByName(__.attime);

            ///<summary></summary>
            public static readonly Field devIncome = FindByName(__.devIncome);

            ///<summary></summary>
            public static readonly Field extime = FindByName(__.extime);

            ///<summary></summary>
            public static readonly Field id = FindByName(__.id);

            ///<summary></summary>
            public static readonly Field isUse = FindByName(__.isUse);

            ///<summary></summary>
            public static readonly Field name = FindByName(__.name);

            ///<summary></summary>
            public static readonly Field price = FindByName(__.price);

            ///<summary></summary>
            public static readonly Field Receiv = FindByName(__.Receiv);

            ///<summary></summary>
            public static readonly Field sendDX = FindByName(__.sendDX);

            ///<summary></summary>
            public static readonly Field sendLT = FindByName(__.sendLT);

            ///<summary></summary>
            public static readonly Field sendOther = FindByName(__.sendOther);

            ///<summary></summary>
            public static readonly Field sendYD = FindByName(__.sendYD);

            ///<summary></summary>
            public static readonly Field template = FindByName(__.template);

            ///<summary></summary>
            public static readonly Field type = FindByName(__.type);

            ///<summary></summary>
            public static readonly Field url = FindByName(__.url);

            static Field FindByName(String name) { return Meta.Table.FindByName(name); }
        }

        /// <summary>取得baseItem字段名称的快捷方式</summary>
        partial class __
        {
            ///<summary></summary>
            public const String ableCount = "ableCount";

            ///<summary></summary>
            public const String attime = "attime";

            ///<summary></summary>
            public const String devIncome = "devIncome";

            ///<summary></summary>
            public const String extime = "extime";

            ///<summary></summary>
            public const String id = "id";

            ///<summary></summary>
            public const String isUse = "isUse";

            ///<summary></summary>
            public const String name = "name";

            ///<summary></summary>
            public const String price = "price";

            ///<summary></summary>
            public const String Receiv = "Receiv";

            ///<summary></summary>
            public const String sendDX = "sendDX";

            ///<summary></summary>
            public const String sendLT = "sendLT";

            ///<summary></summary>
            public const String sendOther = "sendOther";

            ///<summary></summary>
            public const String sendYD = "sendYD";

            ///<summary></summary>
            public const String template = "template";

            ///<summary></summary>
            public const String type = "type";

            ///<summary></summary>
            public const String url = "url";

        }
        #endregion
    }

    /// <summary>baseItem接口</summary>
    /// <remarks></remarks>
    public partial interface IbaseItem
    {
        #region 属性
        /// <summary></summary>
        Int32 ableCount { get; set; }

        /// <summary></summary>
        DateTime attime { get; set; }

        /// <summary></summary>
        Int32 devIncome { get; set; }

        /// <summary></summary>
        Int32 extime { get; set; }

        /// <summary></summary>
        Int32 id { get; set; }

        /// <summary></summary>
        Int32 isUse { get; set; }

        /// <summary></summary>
        String name { get; set; }

        /// <summary></summary>
        Decimal price { get; set; }

        /// <summary></summary>
        String Receiv { get; set; }

        /// <summary></summary>
        String sendDX { get; set; }

        /// <summary></summary>
        String sendLT { get; set; }

        /// <summary></summary>
        String sendOther { get; set; }

        /// <summary></summary>
        String sendYD { get; set; }

        /// <summary></summary>
        String template { get; set; }

        /// <summary></summary>
        Int32 type { get; set; }

        /// <summary></summary>
        String url { get; set; }
        #endregion

        #region 获取/设置 字段值
        /// <summary>获取/设置 字段值。</summary>
        /// <param name="name">字段名</param>
        /// <returns></returns>
        Object this[String name] { get; set; }
        #endregion
    }
}