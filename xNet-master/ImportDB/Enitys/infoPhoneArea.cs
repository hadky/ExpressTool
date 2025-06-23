using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Xml.Serialization;
using XCode;
using XCode.Configuration;
using XCode.DataAccessLayer;

namespace yikaPoJie.Yika.Entity
{
    /// <summary>infoPhoneArea</summary>
    /// <remarks></remarks>
    [Serializable]
    [DataObject]
    [Description("")]
    [BindTable("infoPhoneArea", Description = "", ConnName = "Yika", DbType = DatabaseType.SqlServer)]
    public abstract partial class infoPhoneArea<TEntity> : IinfoPhoneArea
    {
        #region 属性
        private String _MobileArea;
        /// <summary></summary>
        [DisplayName("MobileArea")]
        [Description("")]
        [DataObjectField(false, false, false, 20)]
        [BindColumn(1, "MobileArea", "", null, "varchar(20)", 0, 0, true)]
        public virtual String MobileArea
        {
            get { return _MobileArea; }
            set { if (OnPropertyChanging(__.MobileArea, value)) { _MobileArea = value; OnPropertyChanged(__.MobileArea); } }
        }

        private String _MobileCity;
        /// <summary></summary>
        [DisplayName("MobileCity")]
        [Description("")]
        [DataObjectField(false, false, true, 20)]
        [BindColumn(2, "MobileCity", "", null, "varchar(20)", 0, 0, true)]
        public virtual String MobileCity
        {
            get { return _MobileCity; }
            set { if (OnPropertyChanging(__.MobileCity, value)) { _MobileCity = value; OnPropertyChanged(__.MobileCity); } }
        }

        private String _MobileNumber;
        /// <summary></summary>
        [DisplayName("MobileNumber")]
        [Description("")]
        [DataObjectField(false, false, false, 11)]
        [BindColumn(3, "MobileNumber", "", null, "varchar(11)", 0, 0, true)]
        public virtual String MobileNumber
        {
            get { return _MobileNumber; }
            set { if (OnPropertyChanging(__.MobileNumber, value)) { _MobileNumber = value; OnPropertyChanged(__.MobileNumber); } }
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
                    case __.MobileArea : return _MobileArea;
                    case __.MobileCity : return _MobileCity;
                    case __.MobileNumber : return _MobileNumber;
                    default: return base[name];
                }
            }
            set
            {
                switch (name)
                {
                    case __.MobileArea : _MobileArea = Convert.ToString(value); break;
                    case __.MobileCity : _MobileCity = Convert.ToString(value); break;
                    case __.MobileNumber : _MobileNumber = Convert.ToString(value); break;
                    default: base[name] = value; break;
                }
            }
        }
        #endregion

        #region 字段名
        /// <summary>取得infoPhoneArea字段信息的快捷方式</summary>
        partial class _
        {
            ///<summary></summary>
            public static readonly Field MobileArea = FindByName(__.MobileArea);

            ///<summary></summary>
            public static readonly Field MobileCity = FindByName(__.MobileCity);

            ///<summary></summary>
            public static readonly Field MobileNumber = FindByName(__.MobileNumber);

            static Field FindByName(String name) { return Meta.Table.FindByName(name); }
        }

        /// <summary>取得infoPhoneArea字段名称的快捷方式</summary>
        partial class __
        {
            ///<summary></summary>
            public const String MobileArea = "MobileArea";

            ///<summary></summary>
            public const String MobileCity = "MobileCity";

            ///<summary></summary>
            public const String MobileNumber = "MobileNumber";

        }
        #endregion
    }

    /// <summary>infoPhoneArea接口</summary>
    /// <remarks></remarks>
    public partial interface IinfoPhoneArea
    {
        #region 属性
        /// <summary></summary>
        String MobileArea { get; set; }

        /// <summary></summary>
        String MobileCity { get; set; }

        /// <summary></summary>
        String MobileNumber { get; set; }
        #endregion

        #region 获取/设置 字段值
        /// <summary>获取/设置 字段值。</summary>
        /// <param name="name">字段名</param>
        /// <returns></returns>
        Object this[String name] { get; set; }
        #endregion
    }
}