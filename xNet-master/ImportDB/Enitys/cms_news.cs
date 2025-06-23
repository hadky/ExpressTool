using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Xml.Serialization;
using XCode;
using XCode.Configuration;
using XCode.DataAccessLayer;

namespace yikaPoJie.Yika.Entity
{
    /// <summary>cms_news</summary>
    /// <remarks></remarks>
    [Serializable]
    [DataObject]
    [Description("")]
    [BindTable("cms_news", Description = "", ConnName = "Yika", DbType = DatabaseType.SqlServer)]
    public abstract partial class cms_news<TEntity> : Icms_news
    {
        #region 属性
        private DateTime _CreateDatetime;
        /// <summary></summary>
        [DisplayName("CreateDatetime")]
        [Description("")]
        [DataObjectField(false, false, false, 3)]
        [BindColumn(1, "CreateDatetime", "", null, "datetime", 3, 0, false)]
        public virtual DateTime CreateDatetime
        {
            get { return _CreateDatetime; }
            set { if (OnPropertyChanging(__.CreateDatetime, value)) { _CreateDatetime = value; OnPropertyChanged(__.CreateDatetime); } }
        }

        private Int32 _NewsClickNum;
        /// <summary></summary>
        [DisplayName("NewsClickNum")]
        [Description("")]
        [DataObjectField(false, false, true, 10)]
        [BindColumn(2, "NewsClickNum", "", null, "int", 10, 0, false)]
        public virtual Int32 NewsClickNum
        {
            get { return _NewsClickNum; }
            set { if (OnPropertyChanging(__.NewsClickNum, value)) { _NewsClickNum = value; OnPropertyChanged(__.NewsClickNum); } }
        }

        private String _NewsContent;
        /// <summary></summary>
        [DisplayName("NewsContent")]
        [Description("")]
        [DataObjectField(false, false, false, -1)]
        [BindColumn(3, "NewsContent", "", null, "ntext", 0, 0, true)]
        public virtual String NewsContent
        {
            get { return _NewsContent; }
            set { if (OnPropertyChanging(__.NewsContent, value)) { _NewsContent = value; OnPropertyChanged(__.NewsContent); } }
        }

        private Int32 _NewsId;
        /// <summary></summary>
        [DisplayName("NewsId")]
        [Description("")]
        [DataObjectField(false, false, false, 10)]
        [BindColumn(4, "NewsId", "", null, "int", 10, 0, false)]
        public virtual Int32 NewsId
        {
            get { return _NewsId; }
            set { if (OnPropertyChanging(__.NewsId, value)) { _NewsId = value; OnPropertyChanged(__.NewsId); } }
        }

        private String _NewsName;
        /// <summary></summary>
        [DisplayName("NewsName")]
        [Description("")]
        [DataObjectField(false, false, false, 100)]
        [BindColumn(5, "NewsName", "", null, "nvarchar(100)", 0, 0, true)]
        public virtual String NewsName
        {
            get { return _NewsName; }
            set { if (OnPropertyChanging(__.NewsName, value)) { _NewsName = value; OnPropertyChanged(__.NewsName); } }
        }

        private String _NewsRemark;
        /// <summary></summary>
        [DisplayName("NewsRemark")]
        [Description("")]
        [DataObjectField(false, false, true, 100)]
        [BindColumn(6, "NewsRemark", "", null, "nvarchar(100)", 0, 0, true)]
        public virtual String NewsRemark
        {
            get { return _NewsRemark; }
            set { if (OnPropertyChanging(__.NewsRemark, value)) { _NewsRemark = value; OnPropertyChanged(__.NewsRemark); } }
        }

        private Int32 _NewsType;
        /// <summary></summary>
        [DisplayName("NewsType")]
        [Description("")]
        [DataObjectField(false, false, true, 10)]
        [BindColumn(7, "NewsType", "", null, "int", 10, 0, false)]
        public virtual Int32 NewsType
        {
            get { return _NewsType; }
            set { if (OnPropertyChanging(__.NewsType, value)) { _NewsType = value; OnPropertyChanged(__.NewsType); } }
        }

        private String _SeoDescription;
        /// <summary></summary>
        [DisplayName("SeoDescription")]
        [Description("")]
        [DataObjectField(false, false, true, 1000)]
        [BindColumn(8, "SeoDescription", "", null, "nvarchar(1000)", 0, 0, true)]
        public virtual String SeoDescription
        {
            get { return _SeoDescription; }
            set { if (OnPropertyChanging(__.SeoDescription, value)) { _SeoDescription = value; OnPropertyChanged(__.SeoDescription); } }
        }

        private String _SeoKeywords;
        /// <summary></summary>
        [DisplayName("SeoKeywords")]
        [Description("")]
        [DataObjectField(false, false, true, 1000)]
        [BindColumn(9, "SeoKeywords", "", null, "nvarchar(1000)", 0, 0, true)]
        public virtual String SeoKeywords
        {
            get { return _SeoKeywords; }
            set { if (OnPropertyChanging(__.SeoKeywords, value)) { _SeoKeywords = value; OnPropertyChanged(__.SeoKeywords); } }
        }

        private String _Status;
        /// <summary></summary>
        [DisplayName("Status")]
        [Description("")]
        [DataObjectField(false, false, false, 10)]
        [BindColumn(10, "Status", "", null, "varchar(10)", 0, 0, true)]
        public virtual String Status
        {
            get { return _Status; }
            set { if (OnPropertyChanging(__.Status, value)) { _Status = value; OnPropertyChanged(__.Status); } }
        }

        private Int32 _WebStationId;
        /// <summary></summary>
        [DisplayName("WebStationId")]
        [Description("")]
        [DataObjectField(false, false, false, 10)]
        [BindColumn(11, "WebStationId", "", null, "int", 10, 0, false)]
        public virtual Int32 WebStationId
        {
            get { return _WebStationId; }
            set { if (OnPropertyChanging(__.WebStationId, value)) { _WebStationId = value; OnPropertyChanged(__.WebStationId); } }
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
                    case __.CreateDatetime : return _CreateDatetime;
                    case __.NewsClickNum : return _NewsClickNum;
                    case __.NewsContent : return _NewsContent;
                    case __.NewsId : return _NewsId;
                    case __.NewsName : return _NewsName;
                    case __.NewsRemark : return _NewsRemark;
                    case __.NewsType : return _NewsType;
                    case __.SeoDescription : return _SeoDescription;
                    case __.SeoKeywords : return _SeoKeywords;
                    case __.Status : return _Status;
                    case __.WebStationId : return _WebStationId;
                    default: return base[name];
                }
            }
            set
            {
                switch (name)
                {
                    case __.CreateDatetime : _CreateDatetime = Convert.ToDateTime(value); break;
                    case __.NewsClickNum : _NewsClickNum = Convert.ToInt32(value); break;
                    case __.NewsContent : _NewsContent = Convert.ToString(value); break;
                    case __.NewsId : _NewsId = Convert.ToInt32(value); break;
                    case __.NewsName : _NewsName = Convert.ToString(value); break;
                    case __.NewsRemark : _NewsRemark = Convert.ToString(value); break;
                    case __.NewsType : _NewsType = Convert.ToInt32(value); break;
                    case __.SeoDescription : _SeoDescription = Convert.ToString(value); break;
                    case __.SeoKeywords : _SeoKeywords = Convert.ToString(value); break;
                    case __.Status : _Status = Convert.ToString(value); break;
                    case __.WebStationId : _WebStationId = Convert.ToInt32(value); break;
                    default: base[name] = value; break;
                }
            }
        }
        #endregion

        #region 字段名
        /// <summary>取得cms_news字段信息的快捷方式</summary>
        partial class _
        {
            ///<summary></summary>
            public static readonly Field CreateDatetime = FindByName(__.CreateDatetime);

            ///<summary></summary>
            public static readonly Field NewsClickNum = FindByName(__.NewsClickNum);

            ///<summary></summary>
            public static readonly Field NewsContent = FindByName(__.NewsContent);

            ///<summary></summary>
            public static readonly Field NewsId = FindByName(__.NewsId);

            ///<summary></summary>
            public static readonly Field NewsName = FindByName(__.NewsName);

            ///<summary></summary>
            public static readonly Field NewsRemark = FindByName(__.NewsRemark);

            ///<summary></summary>
            public static readonly Field NewsType = FindByName(__.NewsType);

            ///<summary></summary>
            public static readonly Field SeoDescription = FindByName(__.SeoDescription);

            ///<summary></summary>
            public static readonly Field SeoKeywords = FindByName(__.SeoKeywords);

            ///<summary></summary>
            public static readonly Field Status = FindByName(__.Status);

            ///<summary></summary>
            public static readonly Field WebStationId = FindByName(__.WebStationId);

            static Field FindByName(String name) { return Meta.Table.FindByName(name); }
        }

        /// <summary>取得cms_news字段名称的快捷方式</summary>
        partial class __
        {
            ///<summary></summary>
            public const String CreateDatetime = "CreateDatetime";

            ///<summary></summary>
            public const String NewsClickNum = "NewsClickNum";

            ///<summary></summary>
            public const String NewsContent = "NewsContent";

            ///<summary></summary>
            public const String NewsId = "NewsId";

            ///<summary></summary>
            public const String NewsName = "NewsName";

            ///<summary></summary>
            public const String NewsRemark = "NewsRemark";

            ///<summary></summary>
            public const String NewsType = "NewsType";

            ///<summary></summary>
            public const String SeoDescription = "SeoDescription";

            ///<summary></summary>
            public const String SeoKeywords = "SeoKeywords";

            ///<summary></summary>
            public const String Status = "Status";

            ///<summary></summary>
            public const String WebStationId = "WebStationId";

        }
        #endregion
    }

    /// <summary>cms_news接口</summary>
    /// <remarks></remarks>
    public partial interface Icms_news
    {
        #region 属性
        /// <summary></summary>
        DateTime CreateDatetime { get; set; }

        /// <summary></summary>
        Int32 NewsClickNum { get; set; }

        /// <summary></summary>
        String NewsContent { get; set; }

        /// <summary></summary>
        Int32 NewsId { get; set; }

        /// <summary></summary>
        String NewsName { get; set; }

        /// <summary></summary>
        String NewsRemark { get; set; }

        /// <summary></summary>
        Int32 NewsType { get; set; }

        /// <summary></summary>
        String SeoDescription { get; set; }

        /// <summary></summary>
        String SeoKeywords { get; set; }

        /// <summary></summary>
        String Status { get; set; }

        /// <summary></summary>
        Int32 WebStationId { get; set; }
        #endregion

        #region 获取/设置 字段值
        /// <summary>获取/设置 字段值。</summary>
        /// <param name="name">字段名</param>
        /// <returns></returns>
        Object this[String name] { get; set; }
        #endregion
    }
}