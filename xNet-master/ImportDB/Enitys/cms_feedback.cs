using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Xml.Serialization;
using XCode;
using XCode.Configuration;
using XCode.DataAccessLayer;

namespace yikaPoJie.Yika.Entity
{
    /// <summary>cms_feedback</summary>
    /// <remarks></remarks>
    [Serializable]
    [DataObject]
    [Description("")]
    [BindTable("cms_feedback", Description = "", ConnName = "Yika", DbType = DatabaseType.SqlServer)]
    public abstract partial class cms_feedback<TEntity> : Icms_feedback
    {
        #region 属性
        private DateTime _CreateTime;
        /// <summary></summary>
        [DisplayName("CreateTime")]
        [Description("")]
        [DataObjectField(false, false, true, 3)]
        [BindColumn(1, "CreateTime", "", null, "datetime", 3, 0, false)]
        public virtual DateTime CreateTime
        {
            get { return _CreateTime; }
            set { if (OnPropertyChanging(__.CreateTime, value)) { _CreateTime = value; OnPropertyChanged(__.CreateTime); } }
        }

        private String _FeedbackContent;
        /// <summary></summary>
        [DisplayName("FeedbackContent")]
        [Description("")]
        [DataObjectField(false, false, true, 500)]
        [BindColumn(2, "FeedbackContent", "", null, "nvarchar(500)", 0, 0, true)]
        public virtual String FeedbackContent
        {
            get { return _FeedbackContent; }
            set { if (OnPropertyChanging(__.FeedbackContent, value)) { _FeedbackContent = value; OnPropertyChanged(__.FeedbackContent); } }
        }

        private Int32 _FeedbackId;
        /// <summary></summary>
        [DisplayName("FeedbackId")]
        [Description("")]
        [DataObjectField(false, false, false, 10)]
        [BindColumn(3, "FeedbackId", "", null, "int", 10, 0, false)]
        public virtual Int32 FeedbackId
        {
            get { return _FeedbackId; }
            set { if (OnPropertyChanging(__.FeedbackId, value)) { _FeedbackId = value; OnPropertyChanged(__.FeedbackId); } }
        }

        private String _FeedbackUserEmail;
        /// <summary></summary>
        [DisplayName("FeedbackUserEmail")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(4, "FeedbackUserEmail", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String FeedbackUserEmail
        {
            get { return _FeedbackUserEmail; }
            set { if (OnPropertyChanging(__.FeedbackUserEmail, value)) { _FeedbackUserEmail = value; OnPropertyChanged(__.FeedbackUserEmail); } }
        }

        private String _FeedbackUserName;
        /// <summary></summary>
        [DisplayName("FeedbackUserName")]
        [Description("")]
        [DataObjectField(false, false, true, 10)]
        [BindColumn(5, "FeedbackUserName", "", null, "nvarchar(10)", 0, 0, true)]
        public virtual String FeedbackUserName
        {
            get { return _FeedbackUserName; }
            set { if (OnPropertyChanging(__.FeedbackUserName, value)) { _FeedbackUserName = value; OnPropertyChanged(__.FeedbackUserName); } }
        }

        private String _FeedbackUserPhone;
        /// <summary></summary>
        [DisplayName("FeedbackUserPhone")]
        [Description("")]
        [DataObjectField(false, false, true, 20)]
        [BindColumn(6, "FeedbackUserPhone", "", null, "nvarchar(20)", 0, 0, true)]
        public virtual String FeedbackUserPhone
        {
            get { return _FeedbackUserPhone; }
            set { if (OnPropertyChanging(__.FeedbackUserPhone, value)) { _FeedbackUserPhone = value; OnPropertyChanged(__.FeedbackUserPhone); } }
        }

        private String _FeedbackUserQQ;
        /// <summary></summary>
        [DisplayName("FeedbackUserQQ")]
        [Description("")]
        [DataObjectField(false, false, true, 20)]
        [BindColumn(7, "FeedbackUserQQ", "", null, "nvarchar(20)", 0, 0, true)]
        public virtual String FeedbackUserQQ
        {
            get { return _FeedbackUserQQ; }
            set { if (OnPropertyChanging(__.FeedbackUserQQ, value)) { _FeedbackUserQQ = value; OnPropertyChanged(__.FeedbackUserQQ); } }
        }

        private String _Ip;
        /// <summary></summary>
        [DisplayName("Ip")]
        [Description("")]
        [DataObjectField(false, false, true, 30)]
        [BindColumn(8, "Ip", "", null, "nvarchar(30)", 0, 0, true)]
        public virtual String Ip
        {
            get { return _Ip; }
            set { if (OnPropertyChanging(__.Ip, value)) { _Ip = value; OnPropertyChanged(__.Ip); } }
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
                    case __.CreateTime : return _CreateTime;
                    case __.FeedbackContent : return _FeedbackContent;
                    case __.FeedbackId : return _FeedbackId;
                    case __.FeedbackUserEmail : return _FeedbackUserEmail;
                    case __.FeedbackUserName : return _FeedbackUserName;
                    case __.FeedbackUserPhone : return _FeedbackUserPhone;
                    case __.FeedbackUserQQ : return _FeedbackUserQQ;
                    case __.Ip : return _Ip;
                    default: return base[name];
                }
            }
            set
            {
                switch (name)
                {
                    case __.CreateTime : _CreateTime = Convert.ToDateTime(value); break;
                    case __.FeedbackContent : _FeedbackContent = Convert.ToString(value); break;
                    case __.FeedbackId : _FeedbackId = Convert.ToInt32(value); break;
                    case __.FeedbackUserEmail : _FeedbackUserEmail = Convert.ToString(value); break;
                    case __.FeedbackUserName : _FeedbackUserName = Convert.ToString(value); break;
                    case __.FeedbackUserPhone : _FeedbackUserPhone = Convert.ToString(value); break;
                    case __.FeedbackUserQQ : _FeedbackUserQQ = Convert.ToString(value); break;
                    case __.Ip : _Ip = Convert.ToString(value); break;
                    default: base[name] = value; break;
                }
            }
        }
        #endregion

        #region 字段名
        /// <summary>取得cms_feedback字段信息的快捷方式</summary>
        partial class _
        {
            ///<summary></summary>
            public static readonly Field CreateTime = FindByName(__.CreateTime);

            ///<summary></summary>
            public static readonly Field FeedbackContent = FindByName(__.FeedbackContent);

            ///<summary></summary>
            public static readonly Field FeedbackId = FindByName(__.FeedbackId);

            ///<summary></summary>
            public static readonly Field FeedbackUserEmail = FindByName(__.FeedbackUserEmail);

            ///<summary></summary>
            public static readonly Field FeedbackUserName = FindByName(__.FeedbackUserName);

            ///<summary></summary>
            public static readonly Field FeedbackUserPhone = FindByName(__.FeedbackUserPhone);

            ///<summary></summary>
            public static readonly Field FeedbackUserQQ = FindByName(__.FeedbackUserQQ);

            ///<summary></summary>
            public static readonly Field Ip = FindByName(__.Ip);

            static Field FindByName(String name) { return Meta.Table.FindByName(name); }
        }

        /// <summary>取得cms_feedback字段名称的快捷方式</summary>
        partial class __
        {
            ///<summary></summary>
            public const String CreateTime = "CreateTime";

            ///<summary></summary>
            public const String FeedbackContent = "FeedbackContent";

            ///<summary></summary>
            public const String FeedbackId = "FeedbackId";

            ///<summary></summary>
            public const String FeedbackUserEmail = "FeedbackUserEmail";

            ///<summary></summary>
            public const String FeedbackUserName = "FeedbackUserName";

            ///<summary></summary>
            public const String FeedbackUserPhone = "FeedbackUserPhone";

            ///<summary></summary>
            public const String FeedbackUserQQ = "FeedbackUserQQ";

            ///<summary></summary>
            public const String Ip = "Ip";

        }
        #endregion
    }

    /// <summary>cms_feedback接口</summary>
    /// <remarks></remarks>
    public partial interface Icms_feedback
    {
        #region 属性
        /// <summary></summary>
        DateTime CreateTime { get; set; }

        /// <summary></summary>
        String FeedbackContent { get; set; }

        /// <summary></summary>
        Int32 FeedbackId { get; set; }

        /// <summary></summary>
        String FeedbackUserEmail { get; set; }

        /// <summary></summary>
        String FeedbackUserName { get; set; }

        /// <summary></summary>
        String FeedbackUserPhone { get; set; }

        /// <summary></summary>
        String FeedbackUserQQ { get; set; }

        /// <summary></summary>
        String Ip { get; set; }
        #endregion

        #region 获取/设置 字段值
        /// <summary>获取/设置 字段值。</summary>
        /// <param name="name">字段名</param>
        /// <returns></returns>
        Object this[String name] { get; set; }
        #endregion
    }
}