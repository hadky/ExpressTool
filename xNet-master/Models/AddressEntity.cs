using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Formatters.Binary;

namespace xNet.Models
{
    /// <summary>
    ///     地址类通用模型
    /// </summary>
    [Serializable]
    public class AddressEntity
    {
        /// <summary>
        ///     省 CN-42
        /// </summary>
        public KeyValuePair<string, string> prov { get; set; }

        /// <summary>
        ///     市
        /// </summary>
        public KeyValuePair<string, string> city { get; set; }

        /// <summary>
        ///     县/区
        /// </summary>
        public KeyValuePair<string, string> countyDistrict { get; set; }


        /// <summary>
        ///     街道
        /// </summary>
        public KeyValuePair<string, string> town { get; set; }


        //public Dictionary<string,string > LastTown { get; set; }


        /// <summary>
        ///     详细地址
        /// </summary>
        public string address1 { get; set; }

        /// <summary>
        ///     邮编
        /// </summary>
        public string postalCode { get; set; }

        /// <summary>
        ///     邮箱
        /// </summary>
        public string mail { get; set; }

        public bool mailRandom { get; set; }

        /// <summary>
        ///     手机号
        /// </summary>
        public string phoneNumber { get; set; }

        public bool phoneRandom { get; set; }

        /// <summary>
        ///     名
        /// </summary>
        public string firstName { get; set; }

        public bool firstNameRandom { get; set; }

        /// <summary>
        ///     姓
        /// </summary>
        public string lastName { get; set; }

        /// <summary>
        ///     姓随机
        /// </summary>
        public bool lastNameRandom { get; set; }


        /// <summary>
        ///     克隆自己
        /// </summary>
        /// <returns></returns>
        public AddressEntity Clone()
        {
            using (var ms = new MemoryStream())
            {
                var bf = new BinaryFormatter(null, new StreamingContext(StreamingContextStates.Clone));
                bf.Serialize(ms, this);
                ms.Seek(0, SeekOrigin.Begin);
                // 反序列化至另一个对象(即创建了一个原对象的深表副本) 
                var cloneObject = (AddressEntity) bf.Deserialize(ms);
                // 关闭流 
                ms.Close();
                return cloneObject;
            }
        }
    }
}