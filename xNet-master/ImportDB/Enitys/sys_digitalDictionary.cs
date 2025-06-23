using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Xml.Serialization;
using XCode;
using XCode.Configuration;
using XCode.DataAccessLayer;

namespace yikaPoJie.Yika.Entity
{
    /// <summary>sys_digitalDictionary</summary>
    /// <remarks></remarks>
    [Serializable]
    [DataObject]
    [Description("")]
    [BindTable("sys_digitalDictionary", Description = "", ConnName = "Yika", DbType = DatabaseType.SqlServer)]
    public abstract partial class sys_digitalDictionary<TEntity> : Isys_digitalDictionary
    {
        #region 属性
        private DateTime _CreateDatetime;
        /// <summary></summary>
        [DisplayName("CreateDatetime")]
        [Description("")]
        [DataObjectField(false, false, true, 3)]
        [BindColumn(1, "CreateDatetime", "", null, "datetime", 3, 0, false)]
        public virtual DateTime CreateDatetime
        {
            get { return _CreateDatetime; }
            set { if (OnPropertyChanging(__.CreateDatetime, value)) { _CreateDatetime = value; OnPropertyChanged(__.CreateDatetime); } }
        }

        private Int32 _CreateUserId;
        /// <summary></summary>
        [DisplayName("CreateUserId")]
        [Description("")]
        [DataObjectField(false, false, true, 10)]
        [BindColumn(2, "CreateUserId", "", null, "int", 10, 0, false)]
        public virtual Int32 CreateUserId
        {
            get { return _CreateUserId; }
            set { if (OnPropertyChanging(__.CreateUserId, value)) { _CreateUserId = value; OnPropertyChanged(__.CreateUserId); } }
        }

        private String _DigitalDictionaryDesc;
        /// <summary></summary>
        [DisplayName("DigitalDictionaryDesc")]
        [Description("")]
        [DataObjectField(false, false, false, 50)]
        [BindColumn(3, "DigitalDictionaryDesc", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String DigitalDictionaryDesc
        {
            get { return _DigitalDictionaryDesc; }
            set { if (OnPropertyChanging(__.DigitalDictionaryDesc, value)) { _DigitalDictionaryDesc = value; OnPropertyChanged(__.DigitalDictionaryDesc); } }
        }

        private Int32 _DigitalDictionaryId;
        /// <summary></summary>
        [DisplayName("DigitalDictionaryId")]
        [Description("")]
        [DataObjectField(false, false, false, 10)]
        [BindColumn(4, "DigitalDictionaryId", "", null, "int", 10, 0, false)]
        public virtual Int32 DigitalDictionaryId
        {
            get { return _DigitalDictionaryId; }
            set { if (OnPropertyChanging(__.DigitalDictionaryId, value)) { _DigitalDictionaryId = value; OnPropertyChanged(__.DigitalDictionaryId); } }
        }

        private String _DigitalDictionaryKey;
        /// <summary></summary>
        [DisplayName("DigitalDictionaryKey")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(5, "DigitalDictionaryKey", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String DigitalDictionaryKey
        {
            get { return _DigitalDictionaryKey; }
            set { if (OnPropertyChanging(__.DigitalDictionaryKey, value)) { _DigitalDictionaryKey = value; OnPropertyChanged(__.DigitalDictionaryKey); } }
        }

        private Int32 _DigitalDictionaryLevel;
        /// <summary></summary>
        [DisplayName("DigitalDictionaryLevel")]
        [Description("")]
        [DataObjectField(false, false, true, 10)]
        [BindColumn(6, "DigitalDictionaryLevel", "", null, "int", 10, 0, false)]
        public virtual Int32 DigitalDictionaryLevel
        {
            get { return _DigitalDictionaryLevel; }
            set { if (OnPropertyChanging(__.DigitalDictionaryLevel, value)) { _DigitalDictionaryLevel = value; OnPropertyChanged(__.DigitalDictionaryLevel); } }
        }

        private Int32 _DigitalDictionaryParentId;
        /// <summary></summary>
        [DisplayName("DigitalDictionaryParentId")]
        [Description("")]
        [DataObjectField(false, false, true, 10)]
        [BindColumn(7, "DigitalDictionaryParentId", "", null, "int", 10, 0, false)]
        public virtual Int32 DigitalDictionaryParentId
        {
            get { return _DigitalDictionaryParentId; }
            set { if (OnPropertyChanging(__.DigitalDictionaryParentId, value)) { _DigitalDictionaryParentId = value; OnPropertyChanged(__.DigitalDictionaryParentId); } }
        }

        private Int32 _DigitalDictionarySort;
        /// <summary></summary>
        [DisplayName("DigitalDictionarySort")]
        [Description("")]
        [DataObjectField(false, false, false, 10)]
        [BindColumn(8, "DigitalDictionarySort", "", null, "int", 10, 0, false)]
        public virtual Int32 DigitalDictionarySort
        {
            get { return _DigitalDictionarySort; }
            set { if (OnPropertyChanging(__.DigitalDictionarySort, value)) { _DigitalDictionarySort = value; OnPropertyChanged(__.DigitalDictionarySort); } }
        }

        private String _DigitalDictionaryValue;
        /// <summary></summary>
        [DisplayName("DigitalDictionaryValue")]
        [Description("")]
        [DataObjectField(false, false, false, 50)]
        [BindColumn(9, "DigitalDictionaryValue", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String DigitalDictionaryValue
        {
            get { return _DigitalDictionaryValue; }
            set { if (OnPropertyChanging(__.DigitalDictionaryValue, value)) { _DigitalDictionaryValue = value; OnPropertyChanged(__.DigitalDictionaryValue); } }
        }

        private String _Field1;
        /// <summary></summary>
        [DisplayName("Field1")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(10, "Field1", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String Field1
        {
            get { return _Field1; }
            set { if (OnPropertyChanging(__.Field1, value)) { _Field1 = value; OnPropertyChanged(__.Field1); } }
        }

        private String _Status;
        /// <summary></summary>
        [DisplayName("Status")]
        [Description("")]
        [DataObjectField(false, false, false, 20)]
        [BindColumn(11, "Status", "", null, "nvarchar(20)", 0, 0, true)]
        public virtual String Status
        {
            get { return _Status; }
            set { if (OnPropertyChanging(__.Status, value)) { _Status = value; OnPropertyChanged(__.Status); } }
        }

        private DateTime _UpdateDatetime;
        /// <summary></summary>
        [DisplayName("UpdateDatetime")]
        [Description("")]
        [DataObjectField(false, false, true, 3)]
        [BindColumn(12, "UpdateDatetime", "", null, "datetime", 3, 0, false)]
        public virtual DateTime UpdateDatetime
        {
            get { return _UpdateDatetime; }
            set { if (OnPropertyChanging(__.UpdateDatetime, value)) { _UpdateDatetime = value; OnPropertyChanged(__.UpdateDatetime); } }
        }

        private Int32 _UpdateUserId;
        /// <summary></summary>
        [DisplayName("UpdateUserId")]
        [Description("")]
        [DataObjectField(false, false, true, 10)]
        [BindColumn(13, "UpdateUserId", "", null, "int", 10, 0, false)]
        public virtual Int32 UpdateUserId
        {
            get { return _UpdateUserId; }
            set { if (OnPropertyChanging(__.UpdateUserId, value)) { _UpdateUserId = value; OnPropertyChanged(__.UpdateUserId); } }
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
                    case __.CreateUserId : return _CreateUserId;
                    case __.DigitalDictionaryDesc : return _DigitalDictionaryDesc;
                    case __.DigitalDictionaryId : return _DigitalDictionaryId;
                    case __.DigitalDictionaryKey : return _DigitalDictionaryKey;
                    case __.DigitalDictionaryLevel : return _DigitalDictionaryLevel;
                    case __.DigitalDictionaryParentId : return _DigitalDictionaryParentId;
                    case __.DigitalDictionarySort : return _DigitalDictionarySort;
                    case __.DigitalDictionaryValue : return _DigitalDictionaryValue;
                    case __.Field1 : return _Field1;
                    case __.Status : return _Status;
                    case __.UpdateDatetime : return _UpdateDatetime;
                    case __.UpdateUserId : return _UpdateUserId;
                    default: return base[name];
                }
            }
            set
            {
                switch (name)
                {
                    case __.CreateDatetime : _CreateDatetime = Convert.ToDateTime(value); break;
                    case __.CreateUserId : _CreateUserId = Convert.ToInt32(value); break;
                    case __.DigitalDictionaryDesc : _DigitalDictionaryDesc = Convert.ToString(value); break;
                    case __.DigitalDictionaryId : _DigitalDictionaryId = Convert.ToInt32(value); break;
                    case __.DigitalDictionaryKey : _DigitalDictionaryKey = Convert.ToString(value); break;
                    case __.DigitalDictionaryLevel : _DigitalDictionaryLevel = Convert.ToInt32(value); break;
                    case __.DigitalDictionaryParentId : _DigitalDictionaryParentId = Convert.ToInt32(value); break;
                    case __.DigitalDictionarySort : _DigitalDictionarySort = Convert.ToInt32(value); break;
                    case __.DigitalDictionaryValue : _DigitalDictionaryValue = Convert.ToString(value); break;
                    case __.Field1 : _Field1 = Convert.ToString(value); break;
                    case __.Status : _Status = Convert.ToString(value); break;
                    case __.UpdateDatetime : _UpdateDatetime = Convert.ToDateTime(value); break;
                    case __.UpdateUserId : _UpdateUserId = Convert.ToInt32(value); break;
                    default: base[name] = value; break;
                }
            }
        }
        #endregion

        #region 字段名
        /// <summary>取得sys_digitalDictionary字段信息的快捷方式</summary>
        partial class _
        {
            ///<summary></summary>
            public static readonly Field CreateDatetime = FindByName(__.CreateDatetime);

            ///<summary></summary>
            public static readonly Field CreateUserId = FindByName(__.CreateUserId);

            ///<summary></summary>
            public static readonly Field DigitalDictionaryDesc = FindByName(__.DigitalDictionaryDesc);

            ///<summary></summary>
            public static readonly Field DigitalDictionaryId = FindByName(__.DigitalDictionaryId);

            ///<summary></summary>
            public static readonly Field DigitalDictionaryKey = FindByName(__.DigitalDictionaryKey);

            ///<summary></summary>
            public static readonly Field DigitalDictionaryLevel = FindByName(__.DigitalDictionaryLevel);

            ///<summary></summary>
            public static readonly Field DigitalDictionaryParentId = FindByName(__.DigitalDictionaryParentId);

            ///<summary></summary>
            public static readonly Field DigitalDictionarySort = FindByName(__.DigitalDictionarySort);

            ///<summary></summary>
            public static readonly Field DigitalDictionaryValue = FindByName(__.DigitalDictionaryValue);

            ///<summary></summary>
            public static readonly Field Field1 = FindByName(__.Field1);

            ///<summary></summary>
            public static readonly Field Status = FindByName(__.Status);

            ///<summary></summary>
            public static readonly Field UpdateDatetime = FindByName(__.UpdateDatetime);

            ///<summary></summary>
            public static readonly Field UpdateUserId = FindByName(__.UpdateUserId);

            static Field FindByName(String name) { return Meta.Table.FindByName(name); }
        }

        /// <summary>取得sys_digitalDictionary字段名称的快捷方式</summary>
        partial class __
        {
            ///<summary></summary>
            public const String CreateDatetime = "CreateDatetime";

            ///<summary></summary>
            public const String CreateUserId = "CreateUserId";

            ///<summary></summary>
            public const String DigitalDictionaryDesc = "DigitalDictionaryDesc";

            ///<summary></summary>
            public const String DigitalDictionaryId = "DigitalDictionaryId";

            ///<summary></summary>
            public const String DigitalDictionaryKey = "DigitalDictionaryKey";

            ///<summary></summary>
            public const String DigitalDictionaryLevel = "DigitalDictionaryLevel";

            ///<summary></summary>
            public const String DigitalDictionaryParentId = "DigitalDictionaryParentId";

            ///<summary></summary>
            public const String DigitalDictionarySort = "DigitalDictionarySort";

            ///<summary></summary>
            public const String DigitalDictionaryValue = "DigitalDictionaryValue";

            ///<summary></summary>
            public const String Field1 = "Field1";

            ///<summary></summary>
            public const String Status = "Status";

            ///<summary></summary>
            public const String UpdateDatetime = "UpdateDatetime";

            ///<summary></summary>
            public const String UpdateUserId = "UpdateUserId";

        }
        #endregion
    }

    /// <summary>sys_digitalDictionary接口</summary>
    /// <remarks></remarks>
    public partial interface Isys_digitalDictionary
    {
        #region 属性
        /// <summary></summary>
        DateTime CreateDatetime { get; set; }

        /// <summary></summary>
        Int32 CreateUserId { get; set; }

        /// <summary></summary>
        String DigitalDictionaryDesc { get; set; }

        /// <summary></summary>
        Int32 DigitalDictionaryId { get; set; }

        /// <summary></summary>
        String DigitalDictionaryKey { get; set; }

        /// <summary></summary>
        Int32 DigitalDictionaryLevel { get; set; }

        /// <summary></summary>
        Int32 DigitalDictionaryParentId { get; set; }

        /// <summary></summary>
        Int32 DigitalDictionarySort { get; set; }

        /// <summary></summary>
        String DigitalDictionaryValue { get; set; }

        /// <summary></summary>
        String Field1 { get; set; }

        /// <summary></summary>
        String Status { get; set; }

        /// <summary></summary>
        DateTime UpdateDatetime { get; set; }

        /// <summary></summary>
        Int32 UpdateUserId { get; set; }
        #endregion

        #region 获取/设置 字段值
        /// <summary>获取/设置 字段值。</summary>
        /// <param name="name">字段名</param>
        /// <returns></returns>
        Object this[String name] { get; set; }
        #endregion
    }
}