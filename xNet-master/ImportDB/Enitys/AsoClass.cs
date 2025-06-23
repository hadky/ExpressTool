using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Xml.Serialization;
using XCode;
using XCode.Configuration;
using XCode.DataAccessLayer;

namespace yikaPoJie.Yika.Entity
{
    /// <summary>AsoClass</summary>
    /// <remarks></remarks>
    [Serializable]
    [DataObject]
    [Description("")]
    [BindTable("AsoClass", Description = "", ConnName = "Yika", DbType = DatabaseType.SqlServer)]
    public abstract partial class AsoClass<TEntity> : IAsoClass
    {
        #region 属性
        private DateTime _AtTime;
        /// <summary></summary>
        [DisplayName("AtTime")]
        [Description("")]
        [DataObjectField(false, false, true, 3)]
        [BindColumn(1, "AtTime", "", null, "datetime", 3, 0, false)]
        public virtual DateTime AtTime
        {
            get { return _AtTime; }
            set { if (OnPropertyChanging(__.AtTime, value)) { _AtTime = value; OnPropertyChanged(__.AtTime); } }
        }

        private Int64 _Classid;
        /// <summary></summary>
        [DisplayName("Classid")]
        [Description("")]
        [DataObjectField(false, false, false, 19)]
        [BindColumn(2, "Classid", "", null, "bigint", 20, 0, false)]
        public virtual Int64 Classid
        {
            get { return _Classid; }
            set { if (OnPropertyChanging(__.Classid, value)) { _Classid = value; OnPropertyChanged(__.Classid); } }
        }

        private String _ClassName;
        /// <summary></summary>
        [DisplayName("ClassName")]
        [Description("")]
        [DataObjectField(false, false, false, 50)]
        [BindColumn(3, "ClassName", "", null, "varchar(50)", 0, 0, true)]
        public virtual String ClassName
        {
            get { return _ClassName; }
            set { if (OnPropertyChanging(__.ClassName, value)) { _ClassName = value; OnPropertyChanged(__.ClassName); } }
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
                    case __.AtTime : return _AtTime;
                    case __.Classid : return _Classid;
                    case __.ClassName : return _ClassName;
                    case __.id : return _id;
                    default: return base[name];
                }
            }
            set
            {
                switch (name)
                {
                    case __.AtTime : _AtTime = Convert.ToDateTime(value); break;
                    case __.Classid : _Classid = Convert.ToInt64(value); break;
                    case __.ClassName : _ClassName = Convert.ToString(value); break;
                    case __.id : _id = Convert.ToInt64(value); break;
                    default: base[name] = value; break;
                }
            }
        }
        #endregion

        #region 字段名
        /// <summary>取得AsoClass字段信息的快捷方式</summary>
        partial class _
        {
            ///<summary></summary>
            public static readonly Field AtTime = FindByName(__.AtTime);

            ///<summary></summary>
            public static readonly Field Classid = FindByName(__.Classid);

            ///<summary></summary>
            public static readonly Field ClassName = FindByName(__.ClassName);

            ///<summary></summary>
            public static readonly Field id = FindByName(__.id);

            static Field FindByName(String name) { return Meta.Table.FindByName(name); }
        }

        /// <summary>取得AsoClass字段名称的快捷方式</summary>
        partial class __
        {
            ///<summary></summary>
            public const String AtTime = "AtTime";

            ///<summary></summary>
            public const String Classid = "Classid";

            ///<summary></summary>
            public const String ClassName = "ClassName";

            ///<summary></summary>
            public const String id = "id";

        }
        #endregion
    }

    /// <summary>AsoClass接口</summary>
    /// <remarks></remarks>
    public partial interface IAsoClass
    {
        #region 属性
        /// <summary></summary>
        DateTime AtTime { get; set; }

        /// <summary></summary>
        Int64 Classid { get; set; }

        /// <summary></summary>
        String ClassName { get; set; }

        /// <summary></summary>
        Int64 id { get; set; }
        #endregion

        #region 获取/设置 字段值
        /// <summary>获取/设置 字段值。</summary>
        /// <param name="name">字段名</param>
        /// <returns></returns>
        Object this[String name] { get; set; }
        #endregion
    }
}