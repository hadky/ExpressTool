using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Xml.Serialization;
using XCode;
using XCode.Configuration;
using XCode.DataAccessLayer;

namespace yikaPoJie.Yika.Entity
{
    /// <summary>infoNotion</summary>
    /// <remarks></remarks>
    [Serializable]
    [DataObject]
    [Description("")]
    [BindTable("infoNotion", Description = "", ConnName = "Yika", DbType = DatabaseType.SqlServer)]
    public abstract partial class infoNotion<TEntity> : IinfoNotion
    {
        #region 属性
        private String _devNotion;
        /// <summary></summary>
        [DisplayName("devNotion")]
        [Description("")]
        [DataObjectField(false, false, true, 200)]
        [BindColumn(1, "devNotion", "", null, "varchar(200)", 0, 0, true)]
        public virtual String devNotion
        {
            get { return _devNotion; }
            set { if (OnPropertyChanging(__.devNotion, value)) { _devNotion = value; OnPropertyChanged(__.devNotion); } }
        }

        private String _devNotionB;
        /// <summary></summary>
        [DisplayName("devNotionB")]
        [Description("")]
        [DataObjectField(false, false, true, 200)]
        [BindColumn(2, "devNotionB", "", null, "varchar(200)", 0, 0, true)]
        public virtual String devNotionB
        {
            get { return _devNotionB; }
            set { if (OnPropertyChanging(__.devNotionB, value)) { _devNotionB = value; OnPropertyChanged(__.devNotionB); } }
        }

        private String _userNotion;
        /// <summary></summary>
        [DisplayName("userNotion")]
        [Description("")]
        [DataObjectField(false, false, true, 200)]
        [BindColumn(3, "userNotion", "", null, "varchar(200)", 0, 0, true)]
        public virtual String userNotion
        {
            get { return _userNotion; }
            set { if (OnPropertyChanging(__.userNotion, value)) { _userNotion = value; OnPropertyChanged(__.userNotion); } }
        }

        private String _userNotionB;
        /// <summary></summary>
        [DisplayName("userNotionB")]
        [Description("")]
        [DataObjectField(false, false, true, 200)]
        [BindColumn(4, "userNotionB", "", null, "varchar(200)", 0, 0, true)]
        public virtual String userNotionB
        {
            get { return _userNotionB; }
            set { if (OnPropertyChanging(__.userNotionB, value)) { _userNotionB = value; OnPropertyChanged(__.userNotionB); } }
        }

        private Int64 _webId;
        /// <summary></summary>
        [DisplayName("webId")]
        [Description("")]
        [DataObjectField(false, false, true, 19)]
        [BindColumn(5, "webId", "", null, "bigint", 20, 0, false)]
        public virtual Int64 webId
        {
            get { return _webId; }
            set { if (OnPropertyChanging(__.webId, value)) { _webId = value; OnPropertyChanged(__.webId); } }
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
                    case __.devNotion : return _devNotion;
                    case __.devNotionB : return _devNotionB;
                    case __.userNotion : return _userNotion;
                    case __.userNotionB : return _userNotionB;
                    case __.webId : return _webId;
                    default: return base[name];
                }
            }
            set
            {
                switch (name)
                {
                    case __.devNotion : _devNotion = Convert.ToString(value); break;
                    case __.devNotionB : _devNotionB = Convert.ToString(value); break;
                    case __.userNotion : _userNotion = Convert.ToString(value); break;
                    case __.userNotionB : _userNotionB = Convert.ToString(value); break;
                    case __.webId : _webId = Convert.ToInt64(value); break;
                    default: base[name] = value; break;
                }
            }
        }
        #endregion

        #region 字段名
        /// <summary>取得infoNotion字段信息的快捷方式</summary>
        partial class _
        {
            ///<summary></summary>
            public static readonly Field devNotion = FindByName(__.devNotion);

            ///<summary></summary>
            public static readonly Field devNotionB = FindByName(__.devNotionB);

            ///<summary></summary>
            public static readonly Field userNotion = FindByName(__.userNotion);

            ///<summary></summary>
            public static readonly Field userNotionB = FindByName(__.userNotionB);

            ///<summary></summary>
            public static readonly Field webId = FindByName(__.webId);

            static Field FindByName(String name) { return Meta.Table.FindByName(name); }
        }

        /// <summary>取得infoNotion字段名称的快捷方式</summary>
        partial class __
        {
            ///<summary></summary>
            public const String devNotion = "devNotion";

            ///<summary></summary>
            public const String devNotionB = "devNotionB";

            ///<summary></summary>
            public const String userNotion = "userNotion";

            ///<summary></summary>
            public const String userNotionB = "userNotionB";

            ///<summary></summary>
            public const String webId = "webId";

        }
        #endregion
    }

    /// <summary>infoNotion接口</summary>
    /// <remarks></remarks>
    public partial interface IinfoNotion
    {
        #region 属性
        /// <summary></summary>
        String devNotion { get; set; }

        /// <summary></summary>
        String devNotionB { get; set; }

        /// <summary></summary>
        String userNotion { get; set; }

        /// <summary></summary>
        String userNotionB { get; set; }

        /// <summary></summary>
        Int64 webId { get; set; }
        #endregion

        #region 获取/设置 字段值
        /// <summary>获取/设置 字段值。</summary>
        /// <param name="name">字段名</param>
        /// <returns></returns>
        Object this[String name] { get; set; }
        #endregion
    }
}