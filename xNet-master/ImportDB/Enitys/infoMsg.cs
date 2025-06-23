using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Xml.Serialization;
using XCode;
using XCode.Configuration;
using XCode.DataAccessLayer;

namespace yikaPoJie.Yika.Entity
{
    /// <summary>infoMsg</summary>
    /// <remarks></remarks>
    [Serializable]
    [DataObject]
    [Description("")]
    [BindTable("infoMsg", Description = "", ConnName = "Yika", DbType = DatabaseType.SqlServer)]
    public abstract partial class infoMsg<TEntity> : IinfoMsg
    {
        #region 属性
        private DateTime _attime;
        /// <summary></summary>
        [DisplayName("attime")]
        [Description("")]
        [DataObjectField(false, false, true, 3)]
        [BindColumn(1, "attime", "", null, "datetime", 3, 0, false)]
        public virtual DateTime attime
        {
            get { return _attime; }
            set { if (OnPropertyChanging(__.attime, value)) { _attime = value; OnPropertyChanged(__.attime); } }
        }

        private Int64 _devid;
        /// <summary></summary>
        [DisplayName("devid")]
        [Description("")]
        [DataObjectField(false, false, false, 19)]
        [BindColumn(2, "devid", "", null, "bigint", 20, 0, false)]
        public virtual Int64 devid
        {
            get { return _devid; }
            set { if (OnPropertyChanging(__.devid, value)) { _devid = value; OnPropertyChanged(__.devid); } }
        }

        private Int64 _id;
        /// <summary></summary>
        [DisplayName("id")]
        [Description("")]
        [DataObjectField(false, false, false, 19)]
        [BindColumn(3, "id", "", null, "bigint", 20, 0, false)]
        public virtual Int64 id
        {
            get { return _id; }
            set { if (OnPropertyChanging(__.id, value)) { _id = value; OnPropertyChanged(__.id); } }
        }

        private String _msg;
        /// <summary></summary>
        [DisplayName("msg")]
        [Description("")]
        [DataObjectField(false, false, false, 1000)]
        [BindColumn(4, "msg", "", null, "varchar(1000)", 0, 0, true)]
        public virtual String msg
        {
            get { return _msg; }
            set { if (OnPropertyChanging(__.msg, value)) { _msg = value; OnPropertyChanged(__.msg); } }
        }

        private String _phone;
        /// <summary></summary>
        [DisplayName("phone")]
        [Description("")]
        [DataObjectField(false, false, false, 20)]
        [BindColumn(5, "phone", "", null, "varchar(20)", 0, 0, true)]
        public virtual String phone
        {
            get { return _phone; }
            set { if (OnPropertyChanging(__.phone, value)) { _phone = value; OnPropertyChanged(__.phone); } }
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
                    case __.attime : return _attime;
                    case __.devid : return _devid;
                    case __.id : return _id;
                    case __.msg : return _msg;
                    case __.phone : return _phone;
                    default: return base[name];
                }
            }
            set
            {
                switch (name)
                {
                    case __.attime : _attime = Convert.ToDateTime(value); break;
                    case __.devid : _devid = Convert.ToInt64(value); break;
                    case __.id : _id = Convert.ToInt64(value); break;
                    case __.msg : _msg = Convert.ToString(value); break;
                    case __.phone : _phone = Convert.ToString(value); break;
                    default: base[name] = value; break;
                }
            }
        }
        #endregion

        #region 字段名
        /// <summary>取得infoMsg字段信息的快捷方式</summary>
        partial class _
        {
            ///<summary></summary>
            public static readonly Field attime = FindByName(__.attime);

            ///<summary></summary>
            public static readonly Field devid = FindByName(__.devid);

            ///<summary></summary>
            public static readonly Field id = FindByName(__.id);

            ///<summary></summary>
            public static readonly Field msg = FindByName(__.msg);

            ///<summary></summary>
            public static readonly Field phone = FindByName(__.phone);

            static Field FindByName(String name) { return Meta.Table.FindByName(name); }
        }

        /// <summary>取得infoMsg字段名称的快捷方式</summary>
        partial class __
        {
            ///<summary></summary>
            public const String attime = "attime";

            ///<summary></summary>
            public const String devid = "devid";

            ///<summary></summary>
            public const String id = "id";

            ///<summary></summary>
            public const String msg = "msg";

            ///<summary></summary>
            public const String phone = "phone";

        }
        #endregion
    }

    /// <summary>infoMsg接口</summary>
    /// <remarks></remarks>
    public partial interface IinfoMsg
    {
        #region 属性
        /// <summary></summary>
        DateTime attime { get; set; }

        /// <summary></summary>
        Int64 devid { get; set; }

        /// <summary></summary>
        Int64 id { get; set; }

        /// <summary></summary>
        String msg { get; set; }

        /// <summary></summary>
        String phone { get; set; }
        #endregion

        #region 获取/设置 字段值
        /// <summary>获取/设置 字段值。</summary>
        /// <param name="name">字段名</param>
        /// <returns></returns>
        Object this[String name] { get; set; }
        #endregion
    }
}