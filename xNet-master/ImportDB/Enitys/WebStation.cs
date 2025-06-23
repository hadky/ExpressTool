using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Xml.Serialization;
using XCode;
using XCode.Configuration;
using XCode.DataAccessLayer;

namespace yikaPoJie.Yika.Entity
{
    /// <summary>WebStation</summary>
    /// <remarks></remarks>
    [Serializable]
    [DataObject]
    [Description("")]
    [BindTable("WebStation", Description = "", ConnName = "Yika", DbType = DatabaseType.SqlServer)]
    public abstract partial class WebStation<TEntity> : IWebStation
    {
        #region 属性
        private String _AliMoney;
        /// <summary></summary>
        [DisplayName("AliMoney")]
        [Description("")]
        [DataObjectField(false, false, true, 100)]
        [BindColumn(1, "AliMoney", "", null, "nvarchar(100)", 0, 0, true)]
        public virtual String AliMoney
        {
            get { return _AliMoney; }
            set { if (OnPropertyChanging(__.AliMoney, value)) { _AliMoney = value; OnPropertyChanged(__.AliMoney); } }
        }

        private String _Alipay;
        /// <summary></summary>
        [DisplayName("Alipay")]
        [Description("")]
        [DataObjectField(false, false, true, 100)]
        [BindColumn(2, "Alipay", "", null, "nvarchar(100)", 0, 0, true)]
        public virtual String Alipay
        {
            get { return _Alipay; }
            set { if (OnPropertyChanging(__.Alipay, value)) { _Alipay = value; OnPropertyChanged(__.Alipay); } }
        }

        private Int32 _IsDefault;
        /// <summary></summary>
        [DisplayName("IsDefault")]
        [Description("")]
        [DataObjectField(false, false, true, 10)]
        [BindColumn(3, "IsDefault", "", null, "int", 10, 0, false)]
        public virtual Int32 IsDefault
        {
            get { return _IsDefault; }
            set { if (OnPropertyChanging(__.IsDefault, value)) { _IsDefault = value; OnPropertyChanged(__.IsDefault); } }
        }

        private Int32 _SMState;
        /// <summary></summary>
        [DisplayName("SMState")]
        [Description("")]
        [DataObjectField(false, false, true, 10)]
        [BindColumn(4, "SMState", "", null, "int", 10, 0, false)]
        public virtual Int32 SMState
        {
            get { return _SMState; }
            set { if (OnPropertyChanging(__.SMState, value)) { _SMState = value; OnPropertyChanged(__.SMState); } }
        }

        private String _Status;
        /// <summary></summary>
        [DisplayName("Status")]
        [Description("")]
        [DataObjectField(false, false, false, 10)]
        [BindColumn(5, "Status", "", null, "nvarchar(10)", 0, 0, true)]
        public virtual String Status
        {
            get { return _Status; }
            set { if (OnPropertyChanging(__.Status, value)) { _Status = value; OnPropertyChanged(__.Status); } }
        }

        private String _TenMoney;
        /// <summary></summary>
        [DisplayName("TenMoney")]
        [Description("")]
        [DataObjectField(false, false, true, 100)]
        [BindColumn(6, "TenMoney", "", null, "nvarchar(100)", 0, 0, true)]
        public virtual String TenMoney
        {
            get { return _TenMoney; }
            set { if (OnPropertyChanging(__.TenMoney, value)) { _TenMoney = value; OnPropertyChanged(__.TenMoney); } }
        }

        private String _Tenpay;
        /// <summary></summary>
        [DisplayName("Tenpay")]
        [Description("")]
        [DataObjectField(false, false, true, 100)]
        [BindColumn(7, "Tenpay", "", null, "nvarchar(100)", 0, 0, true)]
        public virtual String Tenpay
        {
            get { return _Tenpay; }
            set { if (OnPropertyChanging(__.Tenpay, value)) { _Tenpay = value; OnPropertyChanged(__.Tenpay); } }
        }

        private String _WebStationDesc;
        /// <summary></summary>
        [DisplayName("WebStationDesc")]
        [Description("")]
        [DataObjectField(false, false, true, 200)]
        [BindColumn(8, "WebStationDesc", "", null, "nvarchar(200)", 0, 0, true)]
        public virtual String WebStationDesc
        {
            get { return _WebStationDesc; }
            set { if (OnPropertyChanging(__.WebStationDesc, value)) { _WebStationDesc = value; OnPropertyChanged(__.WebStationDesc); } }
        }

        private Int32 _WebStationId;
        /// <summary></summary>
        [DisplayName("WebStationId")]
        [Description("")]
        [DataObjectField(false, false, false, 10)]
        [BindColumn(9, "WebStationId", "", null, "int", 10, 0, false)]
        public virtual Int32 WebStationId
        {
            get { return _WebStationId; }
            set { if (OnPropertyChanging(__.WebStationId, value)) { _WebStationId = value; OnPropertyChanged(__.WebStationId); } }
        }

        private String _WebStationName;
        /// <summary></summary>
        [DisplayName("WebStationName")]
        [Description("")]
        [DataObjectField(false, false, false, 50)]
        [BindColumn(10, "WebStationName", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String WebStationName
        {
            get { return _WebStationName; }
            set { if (OnPropertyChanging(__.WebStationName, value)) { _WebStationName = value; OnPropertyChanged(__.WebStationName); } }
        }

        private String _WebStationUrl;
        /// <summary></summary>
        [DisplayName("WebStationUrl")]
        [Description("")]
        [DataObjectField(false, false, false, 100)]
        [BindColumn(11, "WebStationUrl", "", null, "nvarchar(100)", 0, 0, true)]
        public virtual String WebStationUrl
        {
            get { return _WebStationUrl; }
            set { if (OnPropertyChanging(__.WebStationUrl, value)) { _WebStationUrl = value; OnPropertyChanged(__.WebStationUrl); } }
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
                    case __.AliMoney : return _AliMoney;
                    case __.Alipay : return _Alipay;
                    case __.IsDefault : return _IsDefault;
                    case __.SMState : return _SMState;
                    case __.Status : return _Status;
                    case __.TenMoney : return _TenMoney;
                    case __.Tenpay : return _Tenpay;
                    case __.WebStationDesc : return _WebStationDesc;
                    case __.WebStationId : return _WebStationId;
                    case __.WebStationName : return _WebStationName;
                    case __.WebStationUrl : return _WebStationUrl;
                    default: return base[name];
                }
            }
            set
            {
                switch (name)
                {
                    case __.AliMoney : _AliMoney = Convert.ToString(value); break;
                    case __.Alipay : _Alipay = Convert.ToString(value); break;
                    case __.IsDefault : _IsDefault = Convert.ToInt32(value); break;
                    case __.SMState : _SMState = Convert.ToInt32(value); break;
                    case __.Status : _Status = Convert.ToString(value); break;
                    case __.TenMoney : _TenMoney = Convert.ToString(value); break;
                    case __.Tenpay : _Tenpay = Convert.ToString(value); break;
                    case __.WebStationDesc : _WebStationDesc = Convert.ToString(value); break;
                    case __.WebStationId : _WebStationId = Convert.ToInt32(value); break;
                    case __.WebStationName : _WebStationName = Convert.ToString(value); break;
                    case __.WebStationUrl : _WebStationUrl = Convert.ToString(value); break;
                    default: base[name] = value; break;
                }
            }
        }
        #endregion

        #region 字段名
        /// <summary>取得WebStation字段信息的快捷方式</summary>
        partial class _
        {
            ///<summary></summary>
            public static readonly Field AliMoney = FindByName(__.AliMoney);

            ///<summary></summary>
            public static readonly Field Alipay = FindByName(__.Alipay);

            ///<summary></summary>
            public static readonly Field IsDefault = FindByName(__.IsDefault);

            ///<summary></summary>
            public static readonly Field SMState = FindByName(__.SMState);

            ///<summary></summary>
            public static readonly Field Status = FindByName(__.Status);

            ///<summary></summary>
            public static readonly Field TenMoney = FindByName(__.TenMoney);

            ///<summary></summary>
            public static readonly Field Tenpay = FindByName(__.Tenpay);

            ///<summary></summary>
            public static readonly Field WebStationDesc = FindByName(__.WebStationDesc);

            ///<summary></summary>
            public static readonly Field WebStationId = FindByName(__.WebStationId);

            ///<summary></summary>
            public static readonly Field WebStationName = FindByName(__.WebStationName);

            ///<summary></summary>
            public static readonly Field WebStationUrl = FindByName(__.WebStationUrl);

            static Field FindByName(String name) { return Meta.Table.FindByName(name); }
        }

        /// <summary>取得WebStation字段名称的快捷方式</summary>
        partial class __
        {
            ///<summary></summary>
            public const String AliMoney = "AliMoney";

            ///<summary></summary>
            public const String Alipay = "Alipay";

            ///<summary></summary>
            public const String IsDefault = "IsDefault";

            ///<summary></summary>
            public const String SMState = "SMState";

            ///<summary></summary>
            public const String Status = "Status";

            ///<summary></summary>
            public const String TenMoney = "TenMoney";

            ///<summary></summary>
            public const String Tenpay = "Tenpay";

            ///<summary></summary>
            public const String WebStationDesc = "WebStationDesc";

            ///<summary></summary>
            public const String WebStationId = "WebStationId";

            ///<summary></summary>
            public const String WebStationName = "WebStationName";

            ///<summary></summary>
            public const String WebStationUrl = "WebStationUrl";

        }
        #endregion
    }

    /// <summary>WebStation接口</summary>
    /// <remarks></remarks>
    public partial interface IWebStation
    {
        #region 属性
        /// <summary></summary>
        String AliMoney { get; set; }

        /// <summary></summary>
        String Alipay { get; set; }

        /// <summary></summary>
        Int32 IsDefault { get; set; }

        /// <summary></summary>
        Int32 SMState { get; set; }

        /// <summary></summary>
        String Status { get; set; }

        /// <summary></summary>
        String TenMoney { get; set; }

        /// <summary></summary>
        String Tenpay { get; set; }

        /// <summary></summary>
        String WebStationDesc { get; set; }

        /// <summary></summary>
        Int32 WebStationId { get; set; }

        /// <summary></summary>
        String WebStationName { get; set; }

        /// <summary></summary>
        String WebStationUrl { get; set; }
        #endregion

        #region 获取/设置 字段值
        /// <summary>获取/设置 字段值。</summary>
        /// <param name="name">字段名</param>
        /// <returns></returns>
        Object this[String name] { get; set; }
        #endregion
    }
}