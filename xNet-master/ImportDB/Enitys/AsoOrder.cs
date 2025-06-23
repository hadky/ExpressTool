using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Xml.Serialization;
using XCode;
using XCode.Configuration;
using XCode.DataAccessLayer;

namespace yikaPoJie.Yika.Entity
{
    /// <summary>AsoOrder</summary>
    /// <remarks></remarks>
    [Serializable]
    [DataObject]
    [Description("")]
    [BindTable("AsoOrder", Description = "", ConnName = "Yika", DbType = DatabaseType.SqlServer)]
    public abstract partial class AsoOrder<TEntity> : IAsoOrder
    {
        #region 属性
        private String _AppID;
        /// <summary></summary>
        [DisplayName("AppID")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(1, "AppID", "", null, "varchar(50)", 0, 0, true)]
        public virtual String AppID
        {
            get { return _AppID; }
            set { if (OnPropertyChanging(__.AppID, value)) { _AppID = value; OnPropertyChanged(__.AppID); } }
        }

        private String _AppURL;
        /// <summary></summary>
        [DisplayName("AppURL")]
        [Description("")]
        [DataObjectField(false, false, true, 250)]
        [BindColumn(2, "AppURL", "", null, "nvarchar(250)", 0, 0, true)]
        public virtual String AppURL
        {
            get { return _AppURL; }
            set { if (OnPropertyChanging(__.AppURL, value)) { _AppURL = value; OnPropertyChanged(__.AppURL); } }
        }

        private Int64 _AsoID;
        /// <summary></summary>
        [DisplayName("AsoID")]
        [Description("")]
        [DataObjectField(false, false, true, 19)]
        [BindColumn(3, "AsoID", "", null, "bigint", 20, 0, false)]
        public virtual Int64 AsoID
        {
            get { return _AsoID; }
            set { if (OnPropertyChanging(__.AsoID, value)) { _AsoID = value; OnPropertyChanged(__.AsoID); } }
        }

        private String _AsoName;
        /// <summary></summary>
        [DisplayName("AsoName")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(4, "AsoName", "", null, "varchar(50)", 0, 0, true)]
        public virtual String AsoName
        {
            get { return _AsoName; }
            set { if (OnPropertyChanging(__.AsoName, value)) { _AsoName = value; OnPropertyChanged(__.AsoName); } }
        }

        private DateTime _AtTime;
        /// <summary></summary>
        [DisplayName("AtTime")]
        [Description("")]
        [DataObjectField(false, false, true, 3)]
        [BindColumn(5, "AtTime", "", null, "datetime", 3, 0, false)]
        public virtual DateTime AtTime
        {
            get { return _AtTime; }
            set { if (OnPropertyChanging(__.AtTime, value)) { _AtTime = value; OnPropertyChanged(__.AtTime); } }
        }

        private String _Business;
        /// <summary></summary>
        [DisplayName("Business")]
        [Description("")]
        [DataObjectField(false, false, true, 250)]
        [BindColumn(6, "Business", "", null, "nvarchar(250)", 0, 0, true)]
        public virtual String Business
        {
            get { return _Business; }
            set { if (OnPropertyChanging(__.Business, value)) { _Business = value; OnPropertyChanged(__.Business); } }
        }

        private String _Company;
        /// <summary></summary>
        [DisplayName("Company")]
        [Description("")]
        [DataObjectField(false, false, true, 250)]
        [BindColumn(7, "Company", "", null, "nvarchar(250)", 0, 0, true)]
        public virtual String Company
        {
            get { return _Company; }
            set { if (OnPropertyChanging(__.Company, value)) { _Company = value; OnPropertyChanged(__.Company); } }
        }

        private String _Demand;
        /// <summary></summary>
        [DisplayName("Demand")]
        [Description("")]
        [DataObjectField(false, false, true, 250)]
        [BindColumn(8, "Demand", "", null, "nvarchar(250)", 0, 0, true)]
        public virtual String Demand
        {
            get { return _Demand; }
            set { if (OnPropertyChanging(__.Demand, value)) { _Demand = value; OnPropertyChanged(__.Demand); } }
        }

        private Int64 _id;
        /// <summary></summary>
        [DisplayName("id")]
        [Description("")]
        [DataObjectField(false, false, false, 19)]
        [BindColumn(9, "id", "", null, "bigint", 20, 0, false)]
        public virtual Int64 id
        {
            get { return _id; }
            set { if (OnPropertyChanging(__.id, value)) { _id = value; OnPropertyChanged(__.id); } }
        }

        private String _Name;
        /// <summary></summary>
        [DisplayName("Name")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(10, "Name", "", null, "varchar(50)", 0, 0, true, Master=true)]
        public virtual String Name
        {
            get { return _Name; }
            set { if (OnPropertyChanging(__.Name, value)) { _Name = value; OnPropertyChanged(__.Name); } }
        }

        private String _Phone;
        /// <summary></summary>
        [DisplayName("Phone")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(11, "Phone", "", null, "varchar(50)", 0, 0, true)]
        public virtual String Phone
        {
            get { return _Phone; }
            set { if (OnPropertyChanging(__.Phone, value)) { _Phone = value; OnPropertyChanged(__.Phone); } }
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
                    case __.AppID : return _AppID;
                    case __.AppURL : return _AppURL;
                    case __.AsoID : return _AsoID;
                    case __.AsoName : return _AsoName;
                    case __.AtTime : return _AtTime;
                    case __.Business : return _Business;
                    case __.Company : return _Company;
                    case __.Demand : return _Demand;
                    case __.id : return _id;
                    case __.Name : return _Name;
                    case __.Phone : return _Phone;
                    default: return base[name];
                }
            }
            set
            {
                switch (name)
                {
                    case __.AppID : _AppID = Convert.ToString(value); break;
                    case __.AppURL : _AppURL = Convert.ToString(value); break;
                    case __.AsoID : _AsoID = Convert.ToInt64(value); break;
                    case __.AsoName : _AsoName = Convert.ToString(value); break;
                    case __.AtTime : _AtTime = Convert.ToDateTime(value); break;
                    case __.Business : _Business = Convert.ToString(value); break;
                    case __.Company : _Company = Convert.ToString(value); break;
                    case __.Demand : _Demand = Convert.ToString(value); break;
                    case __.id : _id = Convert.ToInt64(value); break;
                    case __.Name : _Name = Convert.ToString(value); break;
                    case __.Phone : _Phone = Convert.ToString(value); break;
                    default: base[name] = value; break;
                }
            }
        }
        #endregion

        #region 字段名
        /// <summary>取得AsoOrder字段信息的快捷方式</summary>
        partial class _
        {
            ///<summary></summary>
            public static readonly Field AppID = FindByName(__.AppID);

            ///<summary></summary>
            public static readonly Field AppURL = FindByName(__.AppURL);

            ///<summary></summary>
            public static readonly Field AsoID = FindByName(__.AsoID);

            ///<summary></summary>
            public static readonly Field AsoName = FindByName(__.AsoName);

            ///<summary></summary>
            public static readonly Field AtTime = FindByName(__.AtTime);

            ///<summary></summary>
            public static readonly Field Business = FindByName(__.Business);

            ///<summary></summary>
            public static readonly Field Company = FindByName(__.Company);

            ///<summary></summary>
            public static readonly Field Demand = FindByName(__.Demand);

            ///<summary></summary>
            public static readonly Field id = FindByName(__.id);

            ///<summary></summary>
            public static readonly Field Name = FindByName(__.Name);

            ///<summary></summary>
            public static readonly Field Phone = FindByName(__.Phone);

            static Field FindByName(String name) { return Meta.Table.FindByName(name); }
        }

        /// <summary>取得AsoOrder字段名称的快捷方式</summary>
        partial class __
        {
            ///<summary></summary>
            public const String AppID = "AppID";

            ///<summary></summary>
            public const String AppURL = "AppURL";

            ///<summary></summary>
            public const String AsoID = "AsoID";

            ///<summary></summary>
            public const String AsoName = "AsoName";

            ///<summary></summary>
            public const String AtTime = "AtTime";

            ///<summary></summary>
            public const String Business = "Business";

            ///<summary></summary>
            public const String Company = "Company";

            ///<summary></summary>
            public const String Demand = "Demand";

            ///<summary></summary>
            public const String id = "id";

            ///<summary></summary>
            public const String Name = "Name";

            ///<summary></summary>
            public const String Phone = "Phone";

        }
        #endregion
    }

    /// <summary>AsoOrder接口</summary>
    /// <remarks></remarks>
    public partial interface IAsoOrder
    {
        #region 属性
        /// <summary></summary>
        String AppID { get; set; }

        /// <summary></summary>
        String AppURL { get; set; }

        /// <summary></summary>
        Int64 AsoID { get; set; }

        /// <summary></summary>
        String AsoName { get; set; }

        /// <summary></summary>
        DateTime AtTime { get; set; }

        /// <summary></summary>
        String Business { get; set; }

        /// <summary></summary>
        String Company { get; set; }

        /// <summary></summary>
        String Demand { get; set; }

        /// <summary></summary>
        Int64 id { get; set; }

        /// <summary></summary>
        String Name { get; set; }

        /// <summary></summary>
        String Phone { get; set; }
        #endregion

        #region 获取/设置 字段值
        /// <summary>获取/设置 字段值。</summary>
        /// <param name="name">字段名</param>
        /// <returns></returns>
        Object this[String name] { get; set; }
        #endregion
    }
}