using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Xml.Serialization;
using XCode;
using XCode.Configuration;
using XCode.DataAccessLayer;

namespace yikaPoJie.Yika.Entity
{
    /// <summary>CardManage</summary>
    /// <remarks></remarks>
    [Serializable]
    [DataObject]
    [Description("")]
    [BindTable("CardManage", Description = "", ConnName = "Yika", DbType = DatabaseType.SqlServer)]
    public abstract partial class CardManage<TEntity> : ICardManage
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

        private String _AuKK;
        /// <summary></summary>
        [DisplayName("AuKK")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(2, "AuKK", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String AuKK
        {
            get { return _AuKK; }
            set { if (OnPropertyChanging(__.AuKK, value)) { _AuKK = value; OnPropertyChanged(__.AuKK); } }
        }

        private String _AukkTime;
        /// <summary></summary>
        [DisplayName("AukkTime")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(3, "AukkTime", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String AukkTime
        {
            get { return _AukkTime; }
            set { if (OnPropertyChanging(__.AukkTime, value)) { _AukkTime = value; OnPropertyChanged(__.AukkTime); } }
        }

        private String _AuMC;
        /// <summary></summary>
        [DisplayName("AuMC")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(4, "AuMC", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String AuMC
        {
            get { return _AuMC; }
            set { if (OnPropertyChanging(__.AuMC, value)) { _AuMC = value; OnPropertyChanged(__.AuMC); } }
        }

        private String _AuTime;
        /// <summary></summary>
        [DisplayName("AuTime")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(5, "AuTime", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String AuTime
        {
            get { return _AuTime; }
            set { if (OnPropertyChanging(__.AuTime, value)) { _AuTime = value; OnPropertyChanged(__.AuTime); } }
        }

        private String _AuTT;
        /// <summary></summary>
        [DisplayName("AuTT")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(6, "AuTT", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String AuTT
        {
            get { return _AuTT; }
            set { if (OnPropertyChanging(__.AuTT, value)) { _AuTT = value; OnPropertyChanged(__.AuTT); } }
        }

        private String _checkfk1;
        /// <summary></summary>
        [DisplayName("checkfk1")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(7, "checkfk1", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String checkfk1
        {
            get { return _checkfk1; }
            set { if (OnPropertyChanging(__.checkfk1, value)) { _checkfk1 = value; OnPropertyChanged(__.checkfk1); } }
        }

        private String _checkfk2;
        /// <summary></summary>
        [DisplayName("checkfk2")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(8, "checkfk2", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String checkfk2
        {
            get { return _checkfk2; }
            set { if (OnPropertyChanging(__.checkfk2, value)) { _checkfk2 = value; OnPropertyChanged(__.checkfk2); } }
        }

        private String _checkfk3;
        /// <summary></summary>
        [DisplayName("checkfk3")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(9, "checkfk3", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String checkfk3
        {
            get { return _checkfk3; }
            set { if (OnPropertyChanging(__.checkfk3, value)) { _checkfk3 = value; OnPropertyChanged(__.checkfk3); } }
        }

        private String _checkfk4;
        /// <summary></summary>
        [DisplayName("checkfk4")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(10, "checkfk4", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String checkfk4
        {
            get { return _checkfk4; }
            set { if (OnPropertyChanging(__.checkfk4, value)) { _checkfk4 = value; OnPropertyChanged(__.checkfk4); } }
        }

        private String _checkfka;
        /// <summary></summary>
        [DisplayName("checkfka")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(11, "checkfka", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String checkfka
        {
            get { return _checkfka; }
            set { if (OnPropertyChanging(__.checkfka, value)) { _checkfka = value; OnPropertyChanged(__.checkfka); } }
        }

        private String _checkfkb;
        /// <summary></summary>
        [DisplayName("checkfkb")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(12, "checkfkb", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String checkfkb
        {
            get { return _checkfkb; }
            set { if (OnPropertyChanging(__.checkfkb, value)) { _checkfkb = value; OnPropertyChanged(__.checkfkb); } }
        }

        private String _checkfkc;
        /// <summary></summary>
        [DisplayName("checkfkc")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(13, "checkfkc", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String checkfkc
        {
            get { return _checkfkc; }
            set { if (OnPropertyChanging(__.checkfkc, value)) { _checkfkc = value; OnPropertyChanged(__.checkfkc); } }
        }

        private String _checkfkd;
        /// <summary></summary>
        [DisplayName("checkfkd")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(14, "checkfkd", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String checkfkd
        {
            get { return _checkfkd; }
            set { if (OnPropertyChanging(__.checkfkd, value)) { _checkfkd = value; OnPropertyChanged(__.checkfkd); } }
        }

        private String _ComA;
        /// <summary></summary>
        [DisplayName("ComA")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(15, "ComA", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String ComA
        {
            get { return _ComA; }
            set { if (OnPropertyChanging(__.ComA, value)) { _ComA = value; OnPropertyChanged(__.ComA); } }
        }

        private String _ComB;
        /// <summary></summary>
        [DisplayName("ComB")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(16, "ComB", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String ComB
        {
            get { return _ComB; }
            set { if (OnPropertyChanging(__.ComB, value)) { _ComB = value; OnPropertyChanged(__.ComB); } }
        }

        private String _ComC;
        /// <summary></summary>
        [DisplayName("ComC")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(17, "ComC", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String ComC
        {
            get { return _ComC; }
            set { if (OnPropertyChanging(__.ComC, value)) { _ComC = value; OnPropertyChanged(__.ComC); } }
        }

        private String _ComD;
        /// <summary></summary>
        [DisplayName("ComD")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(18, "ComD", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String ComD
        {
            get { return _ComD; }
            set { if (OnPropertyChanging(__.ComD, value)) { _ComD = value; OnPropertyChanged(__.ComD); } }
        }

        private String _ComStart;
        /// <summary></summary>
        [DisplayName("ComStart")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(19, "ComStart", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String ComStart
        {
            get { return _ComStart; }
            set { if (OnPropertyChanging(__.ComStart, value)) { _ComStart = value; OnPropertyChanged(__.ComStart); } }
        }

        private String _ComStart2;
        /// <summary></summary>
        [DisplayName("ComStart2")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(20, "ComStart2", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String ComStart2
        {
            get { return _ComStart2; }
            set { if (OnPropertyChanging(__.ComStart2, value)) { _ComStart2 = value; OnPropertyChanged(__.ComStart2); } }
        }

        private String _ComStart3;
        /// <summary></summary>
        [DisplayName("ComStart3")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(21, "ComStart3", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String ComStart3
        {
            get { return _ComStart3; }
            set { if (OnPropertyChanging(__.ComStart3, value)) { _ComStart3 = value; OnPropertyChanged(__.ComStart3); } }
        }

        private String _ComStart4;
        /// <summary></summary>
        [DisplayName("ComStart4")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(22, "ComStart4", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String ComStart4
        {
            get { return _ComStart4; }
            set { if (OnPropertyChanging(__.ComStart4, value)) { _ComStart4 = value; OnPropertyChanged(__.ComStart4); } }
        }

        private String _ComStop;
        /// <summary></summary>
        [DisplayName("ComStop")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(23, "ComStop", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String ComStop
        {
            get { return _ComStop; }
            set { if (OnPropertyChanging(__.ComStop, value)) { _ComStop = value; OnPropertyChanged(__.ComStop); } }
        }

        private String _ComStop2;
        /// <summary></summary>
        [DisplayName("ComStop2")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(24, "ComStop2", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String ComStop2
        {
            get { return _ComStop2; }
            set { if (OnPropertyChanging(__.ComStop2, value)) { _ComStop2 = value; OnPropertyChanged(__.ComStop2); } }
        }

        private String _ComStop3;
        /// <summary></summary>
        [DisplayName("ComStop3")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(25, "ComStop3", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String ComStop3
        {
            get { return _ComStop3; }
            set { if (OnPropertyChanging(__.ComStop3, value)) { _ComStop3 = value; OnPropertyChanged(__.ComStop3); } }
        }

        private String _ComStop4;
        /// <summary></summary>
        [DisplayName("ComStop4")]
        [Description("")]
        [DataObjectField(false, false, true, 50)]
        [BindColumn(26, "ComStop4", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String ComStop4
        {
            get { return _ComStop4; }
            set { if (OnPropertyChanging(__.ComStop4, value)) { _ComStop4 = value; OnPropertyChanged(__.ComStop4); } }
        }

        private Int64 _DevID;
        /// <summary></summary>
        [DisplayName("DevID")]
        [Description("")]
        [DataObjectField(false, false, false, 19)]
        [BindColumn(27, "DevID", "", null, "bigint", 20, 0, false)]
        public virtual Int64 DevID
        {
            get { return _DevID; }
            set { if (OnPropertyChanging(__.DevID, value)) { _DevID = value; OnPropertyChanged(__.DevID); } }
        }

        private String _DevName;
        /// <summary></summary>
        [DisplayName("DevName")]
        [Description("")]
        [DataObjectField(false, false, false, 50)]
        [BindColumn(28, "DevName", "", null, "nvarchar(50)", 0, 0, true)]
        public virtual String DevName
        {
            get { return _DevName; }
            set { if (OnPropertyChanging(__.DevName, value)) { _DevName = value; OnPropertyChanged(__.DevName); } }
        }

        private String _dingding;
        /// <summary></summary>
        [DisplayName("dingding")]
        [Description("")]
        [DataObjectField(false, false, true, 250)]
        [BindColumn(29, "dingding", "", null, "nvarchar(250)", 0, 0, true)]
        public virtual String dingding
        {
            get { return _dingding; }
            set { if (OnPropertyChanging(__.dingding, value)) { _dingding = value; OnPropertyChanged(__.dingding); } }
        }

        private Int64 _id;
        /// <summary></summary>
        [DisplayName("id")]
        [Description("")]
        [DataObjectField(false, false, false, 19)]
        [BindColumn(30, "id", "", null, "bigint", 20, 0, false)]
        public virtual Int64 id
        {
            get { return _id; }
            set { if (OnPropertyChanging(__.id, value)) { _id = value; OnPropertyChanged(__.id); } }
        }

        private String _kuka;
        /// <summary></summary>
        [DisplayName("kuka")]
        [Description("")]
        [DataObjectField(false, false, true, 250)]
        [BindColumn(31, "kuka", "", null, "nvarchar(250)", 0, 0, true)]
        public virtual String kuka
        {
            get { return _kuka; }
            set { if (OnPropertyChanging(__.kuka, value)) { _kuka = value; OnPropertyChanged(__.kuka); } }
        }

        private String _PCName;
        /// <summary></summary>
        [DisplayName("PCName")]
        [Description("")]
        [DataObjectField(false, false, false, 250)]
        [BindColumn(32, "PCName", "", null, "nvarchar(250)", 0, 0, true)]
        public virtual String PCName
        {
            get { return _PCName; }
            set { if (OnPropertyChanging(__.PCName, value)) { _PCName = value; OnPropertyChanged(__.PCName); } }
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
                    case __.AuKK : return _AuKK;
                    case __.AukkTime : return _AukkTime;
                    case __.AuMC : return _AuMC;
                    case __.AuTime : return _AuTime;
                    case __.AuTT : return _AuTT;
                    case __.checkfk1 : return _checkfk1;
                    case __.checkfk2 : return _checkfk2;
                    case __.checkfk3 : return _checkfk3;
                    case __.checkfk4 : return _checkfk4;
                    case __.checkfka : return _checkfka;
                    case __.checkfkb : return _checkfkb;
                    case __.checkfkc : return _checkfkc;
                    case __.checkfkd : return _checkfkd;
                    case __.ComA : return _ComA;
                    case __.ComB : return _ComB;
                    case __.ComC : return _ComC;
                    case __.ComD : return _ComD;
                    case __.ComStart : return _ComStart;
                    case __.ComStart2 : return _ComStart2;
                    case __.ComStart3 : return _ComStart3;
                    case __.ComStart4 : return _ComStart4;
                    case __.ComStop : return _ComStop;
                    case __.ComStop2 : return _ComStop2;
                    case __.ComStop3 : return _ComStop3;
                    case __.ComStop4 : return _ComStop4;
                    case __.DevID : return _DevID;
                    case __.DevName : return _DevName;
                    case __.dingding : return _dingding;
                    case __.id : return _id;
                    case __.kuka : return _kuka;
                    case __.PCName : return _PCName;
                    default: return base[name];
                }
            }
            set
            {
                switch (name)
                {
                    case __.attime : _attime = Convert.ToDateTime(value); break;
                    case __.AuKK : _AuKK = Convert.ToString(value); break;
                    case __.AukkTime : _AukkTime = Convert.ToString(value); break;
                    case __.AuMC : _AuMC = Convert.ToString(value); break;
                    case __.AuTime : _AuTime = Convert.ToString(value); break;
                    case __.AuTT : _AuTT = Convert.ToString(value); break;
                    case __.checkfk1 : _checkfk1 = Convert.ToString(value); break;
                    case __.checkfk2 : _checkfk2 = Convert.ToString(value); break;
                    case __.checkfk3 : _checkfk3 = Convert.ToString(value); break;
                    case __.checkfk4 : _checkfk4 = Convert.ToString(value); break;
                    case __.checkfka : _checkfka = Convert.ToString(value); break;
                    case __.checkfkb : _checkfkb = Convert.ToString(value); break;
                    case __.checkfkc : _checkfkc = Convert.ToString(value); break;
                    case __.checkfkd : _checkfkd = Convert.ToString(value); break;
                    case __.ComA : _ComA = Convert.ToString(value); break;
                    case __.ComB : _ComB = Convert.ToString(value); break;
                    case __.ComC : _ComC = Convert.ToString(value); break;
                    case __.ComD : _ComD = Convert.ToString(value); break;
                    case __.ComStart : _ComStart = Convert.ToString(value); break;
                    case __.ComStart2 : _ComStart2 = Convert.ToString(value); break;
                    case __.ComStart3 : _ComStart3 = Convert.ToString(value); break;
                    case __.ComStart4 : _ComStart4 = Convert.ToString(value); break;
                    case __.ComStop : _ComStop = Convert.ToString(value); break;
                    case __.ComStop2 : _ComStop2 = Convert.ToString(value); break;
                    case __.ComStop3 : _ComStop3 = Convert.ToString(value); break;
                    case __.ComStop4 : _ComStop4 = Convert.ToString(value); break;
                    case __.DevID : _DevID = Convert.ToInt64(value); break;
                    case __.DevName : _DevName = Convert.ToString(value); break;
                    case __.dingding : _dingding = Convert.ToString(value); break;
                    case __.id : _id = Convert.ToInt64(value); break;
                    case __.kuka : _kuka = Convert.ToString(value); break;
                    case __.PCName : _PCName = Convert.ToString(value); break;
                    default: base[name] = value; break;
                }
            }
        }
        #endregion

        #region 字段名
        /// <summary>取得CardManage字段信息的快捷方式</summary>
        partial class _
        {
            ///<summary></summary>
            public static readonly Field attime = FindByName(__.attime);

            ///<summary></summary>
            public static readonly Field AuKK = FindByName(__.AuKK);

            ///<summary></summary>
            public static readonly Field AukkTime = FindByName(__.AukkTime);

            ///<summary></summary>
            public static readonly Field AuMC = FindByName(__.AuMC);

            ///<summary></summary>
            public static readonly Field AuTime = FindByName(__.AuTime);

            ///<summary></summary>
            public static readonly Field AuTT = FindByName(__.AuTT);

            ///<summary></summary>
            public static readonly Field checkfk1 = FindByName(__.checkfk1);

            ///<summary></summary>
            public static readonly Field checkfk2 = FindByName(__.checkfk2);

            ///<summary></summary>
            public static readonly Field checkfk3 = FindByName(__.checkfk3);

            ///<summary></summary>
            public static readonly Field checkfk4 = FindByName(__.checkfk4);

            ///<summary></summary>
            public static readonly Field checkfka = FindByName(__.checkfka);

            ///<summary></summary>
            public static readonly Field checkfkb = FindByName(__.checkfkb);

            ///<summary></summary>
            public static readonly Field checkfkc = FindByName(__.checkfkc);

            ///<summary></summary>
            public static readonly Field checkfkd = FindByName(__.checkfkd);

            ///<summary></summary>
            public static readonly Field ComA = FindByName(__.ComA);

            ///<summary></summary>
            public static readonly Field ComB = FindByName(__.ComB);

            ///<summary></summary>
            public static readonly Field ComC = FindByName(__.ComC);

            ///<summary></summary>
            public static readonly Field ComD = FindByName(__.ComD);

            ///<summary></summary>
            public static readonly Field ComStart = FindByName(__.ComStart);

            ///<summary></summary>
            public static readonly Field ComStart2 = FindByName(__.ComStart2);

            ///<summary></summary>
            public static readonly Field ComStart3 = FindByName(__.ComStart3);

            ///<summary></summary>
            public static readonly Field ComStart4 = FindByName(__.ComStart4);

            ///<summary></summary>
            public static readonly Field ComStop = FindByName(__.ComStop);

            ///<summary></summary>
            public static readonly Field ComStop2 = FindByName(__.ComStop2);

            ///<summary></summary>
            public static readonly Field ComStop3 = FindByName(__.ComStop3);

            ///<summary></summary>
            public static readonly Field ComStop4 = FindByName(__.ComStop4);

            ///<summary></summary>
            public static readonly Field DevID = FindByName(__.DevID);

            ///<summary></summary>
            public static readonly Field DevName = FindByName(__.DevName);

            ///<summary></summary>
            public static readonly Field dingding = FindByName(__.dingding);

            ///<summary></summary>
            public static readonly Field id = FindByName(__.id);

            ///<summary></summary>
            public static readonly Field kuka = FindByName(__.kuka);

            ///<summary></summary>
            public static readonly Field PCName = FindByName(__.PCName);

            static Field FindByName(String name) { return Meta.Table.FindByName(name); }
        }

        /// <summary>取得CardManage字段名称的快捷方式</summary>
        partial class __
        {
            ///<summary></summary>
            public const String attime = "attime";

            ///<summary></summary>
            public const String AuKK = "AuKK";

            ///<summary></summary>
            public const String AukkTime = "AukkTime";

            ///<summary></summary>
            public const String AuMC = "AuMC";

            ///<summary></summary>
            public const String AuTime = "AuTime";

            ///<summary></summary>
            public const String AuTT = "AuTT";

            ///<summary></summary>
            public const String checkfk1 = "checkfk1";

            ///<summary></summary>
            public const String checkfk2 = "checkfk2";

            ///<summary></summary>
            public const String checkfk3 = "checkfk3";

            ///<summary></summary>
            public const String checkfk4 = "checkfk4";

            ///<summary></summary>
            public const String checkfka = "checkfka";

            ///<summary></summary>
            public const String checkfkb = "checkfkb";

            ///<summary></summary>
            public const String checkfkc = "checkfkc";

            ///<summary></summary>
            public const String checkfkd = "checkfkd";

            ///<summary></summary>
            public const String ComA = "ComA";

            ///<summary></summary>
            public const String ComB = "ComB";

            ///<summary></summary>
            public const String ComC = "ComC";

            ///<summary></summary>
            public const String ComD = "ComD";

            ///<summary></summary>
            public const String ComStart = "ComStart";

            ///<summary></summary>
            public const String ComStart2 = "ComStart2";

            ///<summary></summary>
            public const String ComStart3 = "ComStart3";

            ///<summary></summary>
            public const String ComStart4 = "ComStart4";

            ///<summary></summary>
            public const String ComStop = "ComStop";

            ///<summary></summary>
            public const String ComStop2 = "ComStop2";

            ///<summary></summary>
            public const String ComStop3 = "ComStop3";

            ///<summary></summary>
            public const String ComStop4 = "ComStop4";

            ///<summary></summary>
            public const String DevID = "DevID";

            ///<summary></summary>
            public const String DevName = "DevName";

            ///<summary></summary>
            public const String dingding = "dingding";

            ///<summary></summary>
            public const String id = "id";

            ///<summary></summary>
            public const String kuka = "kuka";

            ///<summary></summary>
            public const String PCName = "PCName";

        }
        #endregion
    }

    /// <summary>CardManage接口</summary>
    /// <remarks></remarks>
    public partial interface ICardManage
    {
        #region 属性
        /// <summary></summary>
        DateTime attime { get; set; }

        /// <summary></summary>
        String AuKK { get; set; }

        /// <summary></summary>
        String AukkTime { get; set; }

        /// <summary></summary>
        String AuMC { get; set; }

        /// <summary></summary>
        String AuTime { get; set; }

        /// <summary></summary>
        String AuTT { get; set; }

        /// <summary></summary>
        String checkfk1 { get; set; }

        /// <summary></summary>
        String checkfk2 { get; set; }

        /// <summary></summary>
        String checkfk3 { get; set; }

        /// <summary></summary>
        String checkfk4 { get; set; }

        /// <summary></summary>
        String checkfka { get; set; }

        /// <summary></summary>
        String checkfkb { get; set; }

        /// <summary></summary>
        String checkfkc { get; set; }

        /// <summary></summary>
        String checkfkd { get; set; }

        /// <summary></summary>
        String ComA { get; set; }

        /// <summary></summary>
        String ComB { get; set; }

        /// <summary></summary>
        String ComC { get; set; }

        /// <summary></summary>
        String ComD { get; set; }

        /// <summary></summary>
        String ComStart { get; set; }

        /// <summary></summary>
        String ComStart2 { get; set; }

        /// <summary></summary>
        String ComStart3 { get; set; }

        /// <summary></summary>
        String ComStart4 { get; set; }

        /// <summary></summary>
        String ComStop { get; set; }

        /// <summary></summary>
        String ComStop2 { get; set; }

        /// <summary></summary>
        String ComStop3 { get; set; }

        /// <summary></summary>
        String ComStop4 { get; set; }

        /// <summary></summary>
        Int64 DevID { get; set; }

        /// <summary></summary>
        String DevName { get; set; }

        /// <summary></summary>
        String dingding { get; set; }

        /// <summary></summary>
        Int64 id { get; set; }

        /// <summary></summary>
        String kuka { get; set; }

        /// <summary></summary>
        String PCName { get; set; }
        #endregion

        #region 获取/设置 字段值
        /// <summary>获取/设置 字段值。</summary>
        /// <param name="name">字段名</param>
        /// <returns></returns>
        Object this[String name] { get; set; }
        #endregion
    }
}