using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Xml.Serialization;
using XCode;
using XCode.Configuration;
using XCode.DataAccessLayer;

namespace yikaPoJie.Yika.Entity
{
    /// <summary>baseClass</summary>
    /// <remarks></remarks>
    [Serializable]
    [DataObject]
    [Description("")]
    [BindTable("baseClass", Description = "", ConnName = "Yika", DbType = DatabaseType.SqlServer)]
    public abstract partial class baseClass<TEntity> : IbaseClass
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

        private Int32 _income;
        /// <summary></summary>
        [DisplayName("income")]
        [Description("")]
        [DataObjectField(false, false, true, 10)]
        [BindColumn(3, "income", "", null, "int", 10, 0, false)]
        public virtual Int32 income
        {
            get { return _income; }
            set { if (OnPropertyChanging(__.income, value)) { _income = value; OnPropertyChanged(__.income); } }
        }

        private String _levId;
        /// <summary></summary>
        [DisplayName("levId")]
        [Description("")]
        [DataObjectField(false, false, true, 2147483647)]
        [BindColumn(4, "levId", "", null, "text", 0, 0, true)]
        public virtual String levId
        {
            get { return _levId; }
            set { if (OnPropertyChanging(__.levId, value)) { _levId = value; OnPropertyChanged(__.levId); } }
        }

        private Int32 _maxLogin;
        /// <summary></summary>
        [DisplayName("maxLogin")]
        [Description("")]
        [DataObjectField(false, false, false, 10)]
        [BindColumn(5, "maxLogin", "", null, "int", 10, 0, false)]
        public virtual Int32 maxLogin
        {
            get { return _maxLogin; }
            set { if (OnPropertyChanging(__.maxLogin, value)) { _maxLogin = value; OnPropertyChanged(__.maxLogin); } }
        }

        private Int32 _maxPhone;
        /// <summary></summary>
        [DisplayName("maxPhone")]
        [Description("")]
        [DataObjectField(false, false, false, 10)]
        [BindColumn(6, "maxPhone", "", null, "int", 10, 0, false)]
        public virtual Int32 maxPhone
        {
            get { return _maxPhone; }
            set { if (OnPropertyChanging(__.maxPhone, value)) { _maxPhone = value; OnPropertyChanged(__.maxPhone); } }
        }

        private Int32 _maxSinglePhone;
        /// <summary></summary>
        [DisplayName("maxSinglePhone")]
        [Description("")]
        [DataObjectField(false, false, false, 10)]
        [BindColumn(7, "maxSinglePhone", "", null, "int", 10, 0, false)]
        public virtual Int32 maxSinglePhone
        {
            get { return _maxSinglePhone; }
            set { if (OnPropertyChanging(__.maxSinglePhone, value)) { _maxSinglePhone = value; OnPropertyChanged(__.maxSinglePhone); } }
        }

        private String _name;
        /// <summary></summary>
        [DisplayName("name")]
        [Description("")]
        [DataObjectField(false, false, false, 50)]
        [BindColumn(8, "name", "", null, "varchar(50)", 0, 0, true, Master=true)]
        public virtual String name
        {
            get { return _name; }
            set { if (OnPropertyChanging(__.name, value)) { _name = value; OnPropertyChanged(__.name); } }
        }

        private Double _point;
        /// <summary></summary>
        [DisplayName("point")]
        [Description("")]
        [DataObjectField(false, false, true, 53)]
        [BindColumn(9, "point", "", null, "double", 0, 0, false)]
        public virtual Double point
        {
            get { return _point; }
            set { if (OnPropertyChanging(__.point, value)) { _point = value; OnPropertyChanged(__.point); } }
        }

        private Int32 _sale;
        /// <summary></summary>
        [DisplayName("sale")]
        [Description("")]
        [DataObjectField(false, false, false, 10)]
        [BindColumn(10, "sale", "", null, "int", 10, 0, false)]
        public virtual Int32 sale
        {
            get { return _sale; }
            set { if (OnPropertyChanging(__.sale, value)) { _sale = value; OnPropertyChanged(__.sale); } }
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
                    case __.income : return _income;
                    case __.levId : return _levId;
                    case __.maxLogin : return _maxLogin;
                    case __.maxPhone : return _maxPhone;
                    case __.maxSinglePhone : return _maxSinglePhone;
                    case __.name : return _name;
                    case __.point : return _point;
                    case __.sale : return _sale;
                    default: return base[name];
                }
            }
            set
            {
                switch (name)
                {
                    case __.doItem : _doItem = Convert.ToString(value); break;
                    case __.id : _id = Convert.ToInt32(value); break;
                    case __.income : _income = Convert.ToInt32(value); break;
                    case __.levId : _levId = Convert.ToString(value); break;
                    case __.maxLogin : _maxLogin = Convert.ToInt32(value); break;
                    case __.maxPhone : _maxPhone = Convert.ToInt32(value); break;
                    case __.maxSinglePhone : _maxSinglePhone = Convert.ToInt32(value); break;
                    case __.name : _name = Convert.ToString(value); break;
                    case __.point : _point = Convert.ToDouble(value); break;
                    case __.sale : _sale = Convert.ToInt32(value); break;
                    default: base[name] = value; break;
                }
            }
        }
        #endregion

        #region 字段名
        /// <summary>取得baseClass字段信息的快捷方式</summary>
        partial class _
        {
            ///<summary></summary>
            public static readonly Field doItem = FindByName(__.doItem);

            ///<summary></summary>
            public static readonly Field id = FindByName(__.id);

            ///<summary></summary>
            public static readonly Field income = FindByName(__.income);

            ///<summary></summary>
            public static readonly Field levId = FindByName(__.levId);

            ///<summary></summary>
            public static readonly Field maxLogin = FindByName(__.maxLogin);

            ///<summary></summary>
            public static readonly Field maxPhone = FindByName(__.maxPhone);

            ///<summary></summary>
            public static readonly Field maxSinglePhone = FindByName(__.maxSinglePhone);

            ///<summary></summary>
            public static readonly Field name = FindByName(__.name);

            ///<summary></summary>
            public static readonly Field point = FindByName(__.point);

            ///<summary></summary>
            public static readonly Field sale = FindByName(__.sale);

            static Field FindByName(String name) { return Meta.Table.FindByName(name); }
        }

        /// <summary>取得baseClass字段名称的快捷方式</summary>
        partial class __
        {
            ///<summary></summary>
            public const String doItem = "doItem";

            ///<summary></summary>
            public const String id = "id";

            ///<summary></summary>
            public const String income = "income";

            ///<summary></summary>
            public const String levId = "levId";

            ///<summary></summary>
            public const String maxLogin = "maxLogin";

            ///<summary></summary>
            public const String maxPhone = "maxPhone";

            ///<summary></summary>
            public const String maxSinglePhone = "maxSinglePhone";

            ///<summary></summary>
            public const String name = "name";

            ///<summary></summary>
            public const String point = "point";

            ///<summary></summary>
            public const String sale = "sale";

        }
        #endregion
    }

    /// <summary>baseClass接口</summary>
    /// <remarks></remarks>
    public partial interface IbaseClass
    {
        #region 属性
        /// <summary></summary>
        String doItem { get; set; }

        /// <summary></summary>
        Int32 id { get; set; }

        /// <summary></summary>
        Int32 income { get; set; }

        /// <summary></summary>
        String levId { get; set; }

        /// <summary></summary>
        Int32 maxLogin { get; set; }

        /// <summary></summary>
        Int32 maxPhone { get; set; }

        /// <summary></summary>
        Int32 maxSinglePhone { get; set; }

        /// <summary></summary>
        String name { get; set; }

        /// <summary></summary>
        Double point { get; set; }

        /// <summary></summary>
        Int32 sale { get; set; }
        #endregion

        #region 获取/设置 字段值
        /// <summary>获取/设置 字段值。</summary>
        /// <param name="name">字段名</param>
        /// <returns></returns>
        Object this[String name] { get; set; }
        #endregion
    }
}