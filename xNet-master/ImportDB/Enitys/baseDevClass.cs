using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Xml.Serialization;
using XCode;
using XCode.Configuration;
using XCode.DataAccessLayer;

namespace yikaPoJie.Yika.Entity
{
    /// <summary>baseDevClass</summary>
    /// <remarks></remarks>
    [Serializable]
    [DataObject]
    [Description("")]
    [BindTable("baseDevClass", Description = "", ConnName = "Yika", DbType = DatabaseType.SqlServer)]
    public abstract partial class baseDevClass<TEntity> : IbaseDevClass
    {
        #region 属性
        private String _doItem;
        /// <summary></summary>
        [DisplayName("doItem")]
        [Description("")]
        [DataObjectField(false, false, true, 2147483647)]
        [BindColumn(1, "doItem", "", null, "text", 0, 0, true)]
        public virtual String doItem
        {
            get { return _doItem; }
            set { if (OnPropertyChanging(__.doItem, value)) { _doItem = value; OnPropertyChanged(__.doItem); } }
        }

        private Int32 _id;
        /// <summary></summary>
        [DisplayName("id")]
        [Description("")]
        [DataObjectField(false, false, false, 10)]
        [BindColumn(2, "id", "", null, "int", 10, 0, false)]
        public virtual Int32 id
        {
            get { return _id; }
            set { if (OnPropertyChanging(__.id, value)) { _id = value; OnPropertyChanged(__.id); } }
        }

        private String _name;
        /// <summary></summary>
        [DisplayName("name")]
        [Description("")]
        [DataObjectField(false, false, false, 50)]
        [BindColumn(3, "name", "", null, "varchar(50)", 0, 0, true, Master=true)]
        public virtual String name
        {
            get { return _name; }
            set { if (OnPropertyChanging(__.name, value)) { _name = value; OnPropertyChanged(__.name); } }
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
                    case __.doItem : return _doItem;
                    case __.id : return _id;
                    case __.name : return _name;
                    default: return base[name];
                }
            }
            set
            {
                switch (name)
                {
                    case __.doItem : _doItem = Convert.ToString(value); break;
                    case __.id : _id = Convert.ToInt32(value); break;
                    case __.name : _name = Convert.ToString(value); break;
                    default: base[name] = value; break;
                }
            }
        }
        #endregion

        #region 字段名
        /// <summary>取得baseDevClass字段信息的快捷方式</summary>
        partial class _
        {
            ///<summary></summary>
            public static readonly Field doItem = FindByName(__.doItem);

            ///<summary></summary>
            public static readonly Field id = FindByName(__.id);

            ///<summary></summary>
            public static readonly Field name = FindByName(__.name);

            static Field FindByName(String name) { return Meta.Table.FindByName(name); }
        }

        /// <summary>取得baseDevClass字段名称的快捷方式</summary>
        partial class __
        {
            ///<summary></summary>
            public const String doItem = "doItem";

            ///<summary></summary>
            public const String id = "id";

            ///<summary></summary>
            public const String name = "name";

        }
        #endregion
    }

    /// <summary>baseDevClass接口</summary>
    /// <remarks></remarks>
    public partial interface IbaseDevClass
    {
        #region 属性
        /// <summary></summary>
        String doItem { get; set; }

        /// <summary></summary>
        Int32 id { get; set; }

        /// <summary></summary>
        String name { get; set; }
        #endregion

        #region 获取/设置 字段值
        /// <summary>获取/设置 字段值。</summary>
        /// <param name="name">字段名</param>
        /// <returns></returns>
        Object this[String name] { get; set; }
        #endregion
    }
}