using System.Collections.Generic;
using xNet.Helper;
using xNet.Models;

namespace xNet.Commons
{
    /// <summary>
    ///     抢购地址配置类
    /// </summary>
    public class AddressConfig
    {
        public Dictionary<string, AddressEntity> AddressEntities = new Dictionary<string, AddressEntity>();
        public string Name = string.Empty;

        /// <summary>
        ///     从配置的地址里生成第详细地址
        /// </summary>
        /// <returns></returns>
        public AddressEntity CreateUseEntity()
        {
            return CreateUseEntity(AddressEntities[Name]);
        }

        /// <summary>
        ///     从传入的模型的地址里生成第详细地址
        /// </summary>
        /// <param name="addressEntity"></param>
        /// <returns></returns>
        public static AddressEntity CreateUseEntity(AddressEntity addressEntity)
        {
            var x = addressEntity ?? new AddressEntity(); 
             //x = addressEntity.Clone();// XSerializable.CloneObjectByMs<AddressEntity>(addressEntity);
            if (x.firstNameRandom)
                x.firstName = Utility.RandFistrName();
            if (x.lastNameRandom)
                x.lastName = Utility.RandlastName();
            if (x.mailRandom)
                x.mail = Utility.RandMail(x.lastName, x.firstName);
            if (x.phoneRandom)
                x.phoneNumber = Utility.RandPhone();
            x.address1 = Utility.RandTagReplace(x.address1);
            x.postalCode = Utility.RandTagReplace(x.postalCode);
            x.firstName = Utility.RandTagReplace(x.firstName);
            x.lastName = Utility.RandTagReplace(x.lastName);
            x.mail = Utility.RandTagReplace(x.mail);
            x.phoneNumber = Utility.RandTagReplace(x.phoneNumber);
            return x;
        }
    }
}