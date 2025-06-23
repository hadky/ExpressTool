using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using xNet.Extensions;

namespace xNet.Helper
{
    /// <summary>
    /// 随机数据生成工具
    /// </summary>
    public static class RandomGenerator
    {
        private static readonly ThreadLocal<Random> _random =
            new ThreadLocal<Random>(() => new Random(Guid.NewGuid().GetHashCode()));

        /// <summary>
        /// 生成随机中文姓名
        /// </summary>
        public static string GenerateChineseName(bool isMale = true)
        {
            // 随机选择姓氏
            int surnameIndex = _random.Value.Next(0, CommonConstants.ChineseSurnames.Length);
            char surname = CommonConstants.ChineseSurnames[surnameIndex];

            // 根据性别选择名字库
            string namePool = isMale ?
                CommonConstants.MaleCommonNames :
                CommonConstants.FemaleCommonNames;

            // 随机生成名字（1-2个汉字）
            int nameLength = _random.Value.Next(1, 3);
            var nameChars = new char[nameLength];
            for (int i = 0; i < nameLength; i++)
            {
                nameChars[i] = namePool[_random.Value.Next(0, namePool.Length)];
            }

            return surname + new string(nameChars);
        }

        /// <summary>
        /// 生成随机邮箱地址
        /// </summary>
        public static string GenerateEmail(string prefix = null)
        {
            prefix ??= PinYin.ConverStrToPinying(GenerateChineseName());

            // 随机组合邮箱格式
            int formatType = _random.Value.Next(0, 100);
            string email;

            if (formatType < 20) // 20% 姓名+年份
            {
                email = $"{prefix}_{_random.Value.Next(1970, 2000)}";
            }
            else if (formatType < 40) // 20% 纯姓名
            {
                email = prefix;
            }
            else // 60% 姓名+随机数
            {
                email = $"{prefix}{_random.Value.Next(1000, 9999)}";
            }

            // 随机选择邮箱服务商
            string provider = CommonConstants.EmailProviders[
                _random.Value.Next(0, CommonConstants.EmailProviders.Length)];

            return $"{email}@{provider}";
        }

        /// <summary>
        /// 生成随机IMEI码
        /// </summary>
        public static string GenerateImei(string seed = "", string tac = "")
        {
            // 预定义的TAC码
            string[] drived =
            {
                "86774701", "86489502", "99000311", "35714304", "86103400",
                "35714304", "86040400", "86095502", "35853704", "35624503"
            };

            // 处理种子值
            uint hashValue = (uint)Math.Abs(seed.GetHashCode());
            string hash = (hashValue % 999999).ToString();

            // 确保哈希长度为6位
            if (hash.Length > 6)
                hash = hash.Substring(0, 3) + hash.Substring(hash.Length - 3);
            hash = hash.PadLeft(6, '0');

            // 组合IMEI前14位
            tac = string.IsNullOrEmpty(tac) ? drived[hash[0] - '0'] : tac;
            string imeiBase = tac + hash;

            // 计算校验位
            return imeiBase + GetImeiCheckDigit(imeiBase);
        }

        /// <summary>
        /// 计算IMEI校验位
        /// </summary>
        private static string GetImeiCheckDigit(string ppImei)
        {
            int sum1 = 0, sum2 = 0, total = 0;
            for (int i = 0; i < 14; i++)
            {
                int digit = ppImei[i] - '0';
                if (i % 2 == 0) // 奇数位
                {
                    sum1 += digit;
                }
                else // 偶数位
                {
                    int temp = digit * 2;
                    sum2 += temp < 10 ? temp : 1 + temp - 10;
                }
            }
            total = sum1 + sum2;
            return (total % 10 == 0 ? 0 : 10 - total % 10).ToString();
        }
    }
}