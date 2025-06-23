using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Xml.Serialization;
using XCode;
using XCode.Configuration;
using XCode.DataAccessLayer;

namespace yikaPoJie.Yika.Entity
{
    /// <summary>badSql</summary>
    /// <remarks></remarks>
    [Serializable]
    [DataObject]
    [Description("")]
    [BindTable("badSql", Description = "", ConnName = "Yika", DbType = DatabaseType.SqlServer)]
    public abstract partial class badSql<TEntity> : IbadSql
    {
        #region 属性
        private Int32 _id;
        /// <summary></summary>
        [DisplayName("id")]
        [Description("")]
        [DataObjectField(false, false, false, 10)]
        [BindColumn(1, "id", "", null, "int", 10, 0, false)]
        public virtual Int32 id
        {
            get { return _id; }
            set { if (OnPropertyChanging(__.id, value)) { _id = value; OnPropertyChanged(__.id); } }
        }

        private Int32 _逻辑读取总次数;
        /// <summary></summary>
        [DisplayName("逻辑读取总次数")]
        [Description("")]
        [DataObjectField(false, false, true, 10)]
        [BindColumn(2, "逻辑读取总次数", "", null, "int", 10, 0, false)]
        public virtual Int32 逻辑读取总次数
        {
            get { return _逻辑读取总次数; }
            set { if (OnPropertyChanging(__.逻辑读取总次数, value)) { _逻辑读取总次数 = value; OnPropertyChanged(__.逻辑读取总次数); } }
        }

        private Int32 _逻辑写入总次数;
        /// <summary></summary>
        [DisplayName("逻辑写入总次数")]
        [Description("")]
        [DataObjectField(false, false, true, 10)]
        [BindColumn(3, "逻辑写入总次数", "", null, "int", 10, 0, false)]
        public virtual Int32 逻辑写入总次数
        {
            get { return _逻辑写入总次数; }
            set { if (OnPropertyChanging(__.逻辑写入总次数, value)) { _逻辑写入总次数 = value; OnPropertyChanged(__.逻辑写入总次数); } }
        }

        private Int32 _每次逻辑读次数;
        /// <summary></summary>
        [DisplayName("每次逻辑读次数")]
        [Description("")]
        [DataObjectField(false, false, true, 10)]
        [BindColumn(4, "每次逻辑读次数", "", null, "int", 10, 0, false)]
        public virtual Int32 每次逻辑读次数
        {
            get { return _每次逻辑读次数; }
            set { if (OnPropertyChanging(__.每次逻辑读次数, value)) { _每次逻辑读次数 = value; OnPropertyChanged(__.每次逻辑读次数); } }
        }

        private Int32 _平均时间ms;
        /// <summary></summary>
        [DisplayName("平均时间ms")]
        [Description("")]
        [DataObjectField(false, false, true, 10)]
        [BindColumn(5, "平均时间ms", "", null, "int", 10, 0, false)]
        public virtual Int32 平均时间ms
        {
            get { return _平均时间ms; }
            set { if (OnPropertyChanging(__.平均时间ms, value)) { _平均时间ms = value; OnPropertyChanged(__.平均时间ms); } }
        }

        private DateTime _上次执行时间;
        /// <summary></summary>
        [DisplayName("上次执行时间")]
        [Description("")]
        [DataObjectField(false, false, true, 3)]
        [BindColumn(6, "上次执行时间", "", null, "datetime", 3, 0, false)]
        public virtual DateTime 上次执行时间
        {
            get { return _上次执行时间; }
            set { if (OnPropertyChanging(__.上次执行时间, value)) { _上次执行时间 = value; OnPropertyChanged(__.上次执行时间); } }
        }

        private Int32 _所用的CPU总时间ms;
        /// <summary></summary>
        [DisplayName("所用的CPU总时间ms")]
        [Description("")]
        [DataObjectField(false, false, true, 10)]
        [BindColumn(7, "所用的CPU总时间ms", "", null, "int", 10, 0, false)]
        public virtual Int32 所用的CPU总时间ms
        {
            get { return _所用的CPU总时间ms; }
            set { if (OnPropertyChanging(__.所用的CPU总时间ms, value)) { _所用的CPU总时间ms = value; OnPropertyChanged(__.所用的CPU总时间ms); } }
        }

        private Int32 _物理读取总次数;
        /// <summary></summary>
        [DisplayName("物理读取总次数")]
        [Description("")]
        [DataObjectField(false, false, true, 10)]
        [BindColumn(8, "物理读取总次数", "", null, "int", 10, 0, false)]
        public virtual Int32 物理读取总次数
        {
            get { return _物理读取总次数; }
            set { if (OnPropertyChanging(__.物理读取总次数, value)) { _物理读取总次数 = value; OnPropertyChanged(__.物理读取总次数); } }
        }

        private DateTime _语句编译时间;
        /// <summary></summary>
        [DisplayName("语句编译时间")]
        [Description("")]
        [DataObjectField(false, false, true, 3)]
        [BindColumn(9, "语句编译时间", "", null, "datetime", 3, 0, false)]
        public virtual DateTime 语句编译时间
        {
            get { return _语句编译时间; }
            set { if (OnPropertyChanging(__.语句编译时间, value)) { _语句编译时间 = value; OnPropertyChanged(__.语句编译时间); } }
        }

        private Int32 _执行次数;
        /// <summary></summary>
        [DisplayName("执行次数")]
        [Description("")]
        [DataObjectField(false, false, true, 10)]
        [BindColumn(10, "执行次数", "", null, "int", 10, 0, false)]
        public virtual Int32 执行次数
        {
            get { return _执行次数; }
            set { if (OnPropertyChanging(__.执行次数, value)) { _执行次数 = value; OnPropertyChanged(__.执行次数); } }
        }

        private String _执行语句;
        /// <summary></summary>
        [DisplayName("执行语句")]
        [Description("")]
        [DataObjectField(false, false, true, -1)]
        [BindColumn(11, "执行语句", "", null, "ntext", 0, 0, true)]
        public virtual String 执行语句
        {
            get { return _执行语句; }
            set { if (OnPropertyChanging(__.执行语句, value)) { _执行语句 = value; OnPropertyChanged(__.执行语句); } }
        }

        private Int32 _总花费时间ms;
        /// <summary></summary>
        [DisplayName("总花费时间ms")]
        [Description("")]
        [DataObjectField(false, false, true, 10)]
        [BindColumn(12, "总花费时间ms", "", null, "int", 10, 0, false)]
        public virtual Int32 总花费时间ms
        {
            get { return _总花费时间ms; }
            set { if (OnPropertyChanging(__.总花费时间ms, value)) { _总花费时间ms = value; OnPropertyChanged(__.总花费时间ms); } }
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
                    case __.id : return _id;
                    case __.逻辑读取总次数 : return _逻辑读取总次数;
                    case __.逻辑写入总次数 : return _逻辑写入总次数;
                    case __.每次逻辑读次数 : return _每次逻辑读次数;
                    case __.平均时间ms : return _平均时间ms;
                    case __.上次执行时间 : return _上次执行时间;
                    case __.所用的CPU总时间ms : return _所用的CPU总时间ms;
                    case __.物理读取总次数 : return _物理读取总次数;
                    case __.语句编译时间 : return _语句编译时间;
                    case __.执行次数 : return _执行次数;
                    case __.执行语句 : return _执行语句;
                    case __.总花费时间ms : return _总花费时间ms;
                    default: return base[name];
                }
            }
            set
            {
                switch (name)
                {
                    case __.id : _id = Convert.ToInt32(value); break;
                    case __.逻辑读取总次数 : _逻辑读取总次数 = Convert.ToInt32(value); break;
                    case __.逻辑写入总次数 : _逻辑写入总次数 = Convert.ToInt32(value); break;
                    case __.每次逻辑读次数 : _每次逻辑读次数 = Convert.ToInt32(value); break;
                    case __.平均时间ms : _平均时间ms = Convert.ToInt32(value); break;
                    case __.上次执行时间 : _上次执行时间 = Convert.ToDateTime(value); break;
                    case __.所用的CPU总时间ms : _所用的CPU总时间ms = Convert.ToInt32(value); break;
                    case __.物理读取总次数 : _物理读取总次数 = Convert.ToInt32(value); break;
                    case __.语句编译时间 : _语句编译时间 = Convert.ToDateTime(value); break;
                    case __.执行次数 : _执行次数 = Convert.ToInt32(value); break;
                    case __.执行语句 : _执行语句 = Convert.ToString(value); break;
                    case __.总花费时间ms : _总花费时间ms = Convert.ToInt32(value); break;
                    default: base[name] = value; break;
                }
            }
        }
        #endregion

        #region 字段名
        /// <summary>取得badSql字段信息的快捷方式</summary>
        partial class _
        {
            ///<summary></summary>
            public static readonly Field id = FindByName(__.id);

            ///<summary></summary>
            public static readonly Field 逻辑读取总次数 = FindByName(__.逻辑读取总次数);

            ///<summary></summary>
            public static readonly Field 逻辑写入总次数 = FindByName(__.逻辑写入总次数);

            ///<summary></summary>
            public static readonly Field 每次逻辑读次数 = FindByName(__.每次逻辑读次数);

            ///<summary></summary>
            public static readonly Field 平均时间ms = FindByName(__.平均时间ms);

            ///<summary></summary>
            public static readonly Field 上次执行时间 = FindByName(__.上次执行时间);

            ///<summary></summary>
            public static readonly Field 所用的CPU总时间ms = FindByName(__.所用的CPU总时间ms);

            ///<summary></summary>
            public static readonly Field 物理读取总次数 = FindByName(__.物理读取总次数);

            ///<summary></summary>
            public static readonly Field 语句编译时间 = FindByName(__.语句编译时间);

            ///<summary></summary>
            public static readonly Field 执行次数 = FindByName(__.执行次数);

            ///<summary></summary>
            public static readonly Field 执行语句 = FindByName(__.执行语句);

            ///<summary></summary>
            public static readonly Field 总花费时间ms = FindByName(__.总花费时间ms);

            static Field FindByName(String name) { return Meta.Table.FindByName(name); }
        }

        /// <summary>取得badSql字段名称的快捷方式</summary>
        partial class __
        {
            ///<summary></summary>
            public const String id = "id";

            ///<summary></summary>
            public const String 逻辑读取总次数 = "逻辑读取总次数";

            ///<summary></summary>
            public const String 逻辑写入总次数 = "逻辑写入总次数";

            ///<summary></summary>
            public const String 每次逻辑读次数 = "每次逻辑读次数";

            ///<summary></summary>
            public const String 平均时间ms = "平均时间ms";

            ///<summary></summary>
            public const String 上次执行时间 = "上次执行时间";

            ///<summary></summary>
            public const String 所用的CPU总时间ms = "所用的CPU总时间ms";

            ///<summary></summary>
            public const String 物理读取总次数 = "物理读取总次数";

            ///<summary></summary>
            public const String 语句编译时间 = "语句编译时间";

            ///<summary></summary>
            public const String 执行次数 = "执行次数";

            ///<summary></summary>
            public const String 执行语句 = "执行语句";

            ///<summary></summary>
            public const String 总花费时间ms = "总花费时间ms";

        }
        #endregion
    }

    /// <summary>badSql接口</summary>
    /// <remarks></remarks>
    public partial interface IbadSql
    {
        #region 属性
        /// <summary></summary>
        Int32 id { get; set; }

        /// <summary></summary>
        Int32 逻辑读取总次数 { get; set; }

        /// <summary></summary>
        Int32 逻辑写入总次数 { get; set; }

        /// <summary></summary>
        Int32 每次逻辑读次数 { get; set; }

        /// <summary></summary>
        Int32 平均时间ms { get; set; }

        /// <summary></summary>
        DateTime 上次执行时间 { get; set; }

        /// <summary></summary>
        Int32 所用的CPU总时间ms { get; set; }

        /// <summary></summary>
        Int32 物理读取总次数 { get; set; }

        /// <summary></summary>
        DateTime 语句编译时间 { get; set; }

        /// <summary></summary>
        Int32 执行次数 { get; set; }

        /// <summary></summary>
        String 执行语句 { get; set; }

        /// <summary></summary>
        Int32 总花费时间ms { get; set; }
        #endregion

        #region 获取/设置 字段值
        /// <summary>获取/设置 字段值。</summary>
        /// <param name="name">字段名</param>
        /// <returns></returns>
        Object this[String name] { get; set; }
        #endregion
    }
}