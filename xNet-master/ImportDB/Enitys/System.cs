using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Xml.Serialization;
using XCode;
using XCode.Configuration;
using XCode.DataAccessLayer;

namespace yikaPoJie.Yika.Entity
{
    /// <summary>System</summary>
    /// <remarks></remarks>
    [Serializable]
    [DataObject]
    [Description("")]
    [BindTable("System", Description = "", ConnName = "Yika", DbType = DatabaseType.SqlServer)]
    public abstract partial class System<TEntity> : ISystem
    {
        #region 属性
        private String _alipayurl;
        /// <summary></summary>
        [DisplayName("alipayurl")]
        [Description("")]
        [DataObjectField(false, false, true, 255)]
        [BindColumn(1, "alipayurl", "", null, "nvarchar(255)", 0, 0, true)]
        public virtual String alipayurl
        {
            get { return _alipayurl; }
            set { if (OnPropertyChanging(__.alipayurl, value)) { _alipayurl = value; OnPropertyChanged(__.alipayurl); } }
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

        private String _name;
        /// <summary></summary>
        [DisplayName("name")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(3, "name", "", null, "nvarchar(50)", 0, 0, true, Master=true)]
        public virtual String name
        {
            get { return _name; }
            set { if (OnPropertyChanging(__.name, value)) { _name = value; OnPropertyChanged(__.name); } }
        }

        private String _openurl;
        /// <summary></summary>
        [DisplayName("openurl")]
        [Description("")]
        [DataObjectField(false, false, true, 255)]
        [BindColumn(4, "openurl", "", null, "nvarchar(255)", 0, 0, true)]
        public virtual String openurl
        {
            get { return _openurl; }
            set { if (OnPropertyChanging(__.openurl, value)) { _openurl = value; OnPropertyChanged(__.openurl); } }
        }

        private String _token;
        /// <summary></summary>
        [DisplayName("token")]
        [Description("")]
        [DataObjectField(false, false, true, 255)]
        [BindColumn(5, "token", "", null, "nvarchar(255)", 0, 0, true)]
        public virtual String token
        {
            get { return _token; }
            set { if (OnPropertyChanging(__.token, value)) { _token = value; OnPropertyChanged(__.token); } }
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
                    case __.alipayurl : return _alipayurl;
                    case __.id : return _id;
                    case __.name : return _name;
                    case __.openurl : return _openurl;
                    case __.token : return _token;
                    default: return base[name];
                }
            }
            set
            {
                switch (name)
                {
                    case __.alipayurl : _alipayurl = Convert.ToString(value); break;
                    case __.id : _id = Convert.ToInt64(value); break;
                    case __.name : _name = Convert.ToString(value); break;
                    case __.openurl : _openurl = Convert.ToString(value); break;
                    case __.token : _token = Convert.ToString(value); break;
                    default: base[name] = value; break;
                }
            }
        }
        #endregion

        #region 字段名
        /// <summary>取得System字段信息的快捷方式</summary>
        partial class _
        {
            ///<summary></summary>
            public static readonly Field alipayurl = FindByName(__.alipayurl);

            ///<summary></summary>
            public static readonly Field id = FindByName(__.id);

            ///<summary></summary>
            public static readonly Field name = FindByName(__.name);

            ///<summary></summary>
            public static readonly Field openurl = FindByName(__.openurl);

            ///<summary></summary>
            public static readonly Field token = FindByName(__.token);

            static Field FindByName(String name) { return Meta.Table.FindByName(name); }
        }

        /// <summary>取得System字段名称的快捷方式</summary>
        partial class __
        {
            ///<summary></summary>
            public const String alipayurl = "alipayurl";

            ///<summary></summary>
            public const String id = "id";

            ///<summary></summary>
            public const String name = "name";

            ///<summary></summary>
            public const String openurl = "openurl";

            ///<summary></summary>
            public const String token = "token";

        }
        #endregion
    }

    /// <summary>System接口</summary>
    /// <remarks></remarks>
    public partial interface ISystem
    {
        #region 属性
        /// <summary></summary>
        String alipayurl { get; set; }

        /// <summary></summary>
        Int64 id { get; set; }

        /// <summary></summary>
        String name { get; set; }

        /// <summary></summary>
        String openurl { get; set; }

        /// <summary></summary>
        String token { get; set; }
        #endregion

        #region 获取/设置 字段值
        /// <summary>获取/设置 字段值。</summary>
        /// <param name="name">字段名</param>
        /// <returns></returns>
        Object this[String name] { get; set; }
        #endregion
    }
}