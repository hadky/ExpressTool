using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Xml.Serialization;
using XCode;
using XCode.Configuration;
using XCode.DataAccessLayer;

namespace yikaPoJie.Yika.Entity
{
    /// <summary>CardNum</summary>
    /// <remarks></remarks>
    [Serializable]
    [DataObject]
    [Description("")]
    [BindTable("CardNum", Description = "", ConnName = "Yika", DbType = DatabaseType.SqlServer)]
    public abstract partial class CardNum<TEntity> : ICardNum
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

        private String _CardCom;
        /// <summary></summary>
        [DisplayName("CardCom")]
        [Description("")]
        [DataObjectField(false, false, false, 50)]
        [BindColumn(2, "CardCom", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String CardCom
        {
            get { return _CardCom; }
            set { if (OnPropertyChanging(__.CardCom, value)) { _CardCom = value; OnPropertyChanged(__.CardCom); } }
        }

        private String _CardNum;
        /// <summary></summary>
        [DisplayName("CardNum")]
        [Description("")]
        [DataObjectField(false, false, false, 50)]
        [BindColumn(3, "CardNum", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String CardNum
        {
            get { return _CardNum; }
            set { if (OnPropertyChanging(__.CardNum, value)) { _CardNum = value; OnPropertyChanged(__.CardNum); } }
        }

        private Int64 _DevID;
        /// <summary></summary>
        [DisplayName("DevID")]
        [Description("")]
        [DataObjectField(false, false, false, 19)]
        [BindColumn(4, "DevID", "", null, "bigint", 20, 0, false)]
        public virtual Int64 DevID
        {
            get { return _DevID; }
            set { if (OnPropertyChanging(__.DevID, value)) { _DevID = value; OnPropertyChanged(__.DevID); } }
        }

        private Int64 _id;
        /// <summary></summary>
        [DisplayName("id")]
        [Description("")]
        [DataObjectField(false, false, false, 19)]
        [BindColumn(5, "id", "", null, "bigint", 20, 0, false)]
        public virtual Int64 id
        {
            get { return _id; }
            set { if (OnPropertyChanging(__.id, value)) { _id = value; OnPropertyChanged(__.id); } }
        }

        private Int64 _ManageId;
        /// <summary></summary>
        [DisplayName("ManageId")]
        [Description("")]
        [DataObjectField(false, false, false, 19)]
        [BindColumn(6, "ManageId", "", null, "bigint", 20, 0, false)]
        public virtual Int64 ManageId
        {
            get { return _ManageId; }
            set { if (OnPropertyChanging(__.ManageId, value)) { _ManageId = value; OnPropertyChanged(__.ManageId); } }
        }

        private String _Phone;
        /// <summary></summary>
        [DisplayName("Phone")]
        [Description("")]
        [DataObjectField(false, false, false, 50)]
        [BindColumn(7, "Phone", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String Phone
        {
            get { return _Phone; }
            set { if (OnPropertyChanging(__.Phone, value)) { _Phone = value; OnPropertyChanged(__.Phone); } }
        }

        private String _PhoneCom;
        /// <summary></summary>
        [DisplayName("PhoneCom")]
        [Description("")]
        [DataObjectField(false, false, false, 50)]
        [BindColumn(8, "PhoneCom", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String PhoneCom
        {
            get { return _PhoneCom; }
            set { if (OnPropertyChanging(__.PhoneCom, value)) { _PhoneCom = value; OnPropertyChanged(__.PhoneCom); } }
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
                    case __.CardCom : return _CardCom;
                    case __.CardNum : return _CardNum;
                    case __.DevID : return _DevID;
                    case __.id : return _id;
                    case __.ManageId : return _ManageId;
                    case __.Phone : return _Phone;
                    case __.PhoneCom : return _PhoneCom;
                    default: return base[name];
                }
            }
            set
            {
                switch (name)
                {
                    case __.attime : _attime = Convert.ToDateTime(value); break;
                    case __.CardCom : _CardCom = Convert.ToString(value); break;
                    case __.CardNum : _CardNum = Convert.ToString(value); break;
                    case __.DevID : _DevID = Convert.ToInt64(value); break;
                    case __.id : _id = Convert.ToInt64(value); break;
                    case __.ManageId : _ManageId = Convert.ToInt64(value); break;
                    case __.Phone : _Phone = Convert.ToString(value); break;
                    case __.PhoneCom : _PhoneCom = Convert.ToString(value); break;
                    default: base[name] = value; break;
                }
            }
        }
        #endregion

        #region 字段名
        /// <summary>取得CardNum字段信息的快捷方式</summary>
        partial class _
        {
            ///<summary></summary>
            public static readonly Field attime = FindByName(__.attime);

            ///<summary></summary>
            public static readonly Field CardCom = FindByName(__.CardCom);

            ///<summary></summary>
            public static readonly Field CardNum = FindByName(__.CardNum);

            ///<summary></summary>
            public static readonly Field DevID = FindByName(__.DevID);

            ///<summary></summary>
            public static readonly Field id = FindByName(__.id);

            ///<summary></summary>
            public static readonly Field ManageId = FindByName(__.ManageId);

            ///<summary></summary>
            public static readonly Field Phone = FindByName(__.Phone);

            ///<summary></summary>
            public static readonly Field PhoneCom = FindByName(__.PhoneCom);

            static Field FindByName(String name) { return Meta.Table.FindByName(name); }
        }

        /// <summary>取得CardNum字段名称的快捷方式</summary>
        partial class __
        {
            ///<summary></summary>
            public const String attime = "attime";

            ///<summary></summary>
            public const String CardCom = "CardCom";

            ///<summary></summary>
            public const String CardNum = "CardNum";

            ///<summary></summary>
            public const String DevID = "DevID";

            ///<summary></summary>
            public const String id = "id";

            ///<summary></summary>
            public const String ManageId = "ManageId";

            ///<summary></summary>
            public const String Phone = "Phone";

            ///<summary></summary>
            public const String PhoneCom = "PhoneCom";

        }
        #endregion
    }

    /// <summary>CardNum接口</summary>
    /// <remarks></remarks>
    public partial interface ICardNum
    {
        #region 属性
        /// <summary></summary>
        DateTime attime { get; set; }

        /// <summary></summary>
        String CardCom { get; set; }

        /// <summary></summary>
        String CardNum { get; set; }

        /// <summary></summary>
        Int64 DevID { get; set; }

        /// <summary></summary>
        Int64 id { get; set; }

        /// <summary></summary>
        Int64 ManageId { get; set; }

        /// <summary></summary>
        String Phone { get; set; }

        /// <summary></summary>
        String PhoneCom { get; set; }
        #endregion

        #region 获取/设置 字段值
        /// <summary>获取/设置 字段值。</summary>
        /// <param name="name">字段名</param>
        /// <returns></returns>
        Object this[String name] { get; set; }
        #endregion
    }
}