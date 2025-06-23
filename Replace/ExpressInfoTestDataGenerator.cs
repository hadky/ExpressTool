using System;
using System.Collections.Generic;

namespace ExpressTools
{
    public class ExpressInfoTestDataGenerator
    {
        private static readonly string[] Companies = { "顺丰", "中通", "圆通", "申通", "韵达", "EMS", "京东物流", "德邦", "极兔", "百世" };

        private static readonly string[] Provinces =
            { "北京", "上海", "广东", "江苏", "浙江", "四川", "湖北", "湖南", "福建", "山东", "辽宁", "陕西", "新疆", "西藏" };

        private static readonly string[] Cities =
            { "市辖区", "天河区", "朝阳区", "浦东新区", "福田区", "武侯区", "江岸区", "岳麓区", "鼓楼区", "历下区" };

        private static readonly string[] Statuses = { "已创建", "运输中", "派送中", "已签收", "退回中", "已退回" };

        private static readonly string[] OrederStatuses = { "已出库", "取消", "作废"};

        private static readonly string[] Senders = { "张三", "李四", "王五", "赵六", "钱七", "孙八", "周九", "吴十" };

        public static List<ExpressInfo> GenerateTestData(int count)
        {
            var random = new Random();
            var testData = new List<ExpressInfo>();
            var startDate = DateTime.Now.AddDays(-30);

            for (var i = 0; i < count; i++)
            {
                var company = Companies[random.Next(Companies.Length)];
                var province = Provinces[random.Next(Provinces.Length)];
                var isRemote = province == "新疆" || province == "西藏";

                var info = new ExpressInfo
                {
                    ExpressNumId = GenerateExpressNum(company, random),
                    ExpressCompany = company,
                    From = Senders[random.Next(Senders.Length)],
                    Weight = Math.Round((decimal)(random.NextDouble() * 10), 2),
                    VolumetricWeight = Math.Round((decimal)(random.NextDouble() * 12), 2),
                    ChargeableWeight = Math.Round((decimal)(random.NextDouble() * 11), 2),
                    ChargeableAmount = CalculateFee(company, province, random),
                    CalculatedFee = 0, // 实际应用中可以根据规则计算
                    Status = Statuses[random.Next(Statuses.Length)],
                    DeliveryTime = random.Next(5) == 0 ? null : DateTime.Now.AddDays(-random.Next(30)),
                    OrderStatus = OrederStatuses[random.Next(OrederStatuses.Length)],
                    ToProvince = province,
                    ToCity = Cities[random.Next(Cities.Length)],
                    ToAddress = "测试地址" + random.Next(1000),
                    CreateTime = startDate.AddDays(random.Next(30))
                };

                // 计算计费重量（取实际重量和体积重量较大值）
                info.ChargeableWeight = Math.Max(info.Weight, info.VolumetricWeight);

                testData.Add(info);
            }

            return testData;
        }

        private static string GenerateExpressNum(string company, Random random)
        {
            return company switch
            {
                "顺丰" => "SF" + random.Next(100000000, 999999999) + random.Next(100000000, 999999999),
                "中通" => "ZT" + random.Next(100000000, 999999999) + random.Next(100000000, 999999999),
                "圆通" => "YT" + random.Next(100000000, 999999999) + random.Next(100000000, 999999999),
                "申通" => "ST" + random.Next(100000000, 999999999) + random.Next(100000000, 999999999),
                "韵达" => "YD" + random.Next(100000000, 999999999) + random.Next(100000000, 999999999),
                "EMS" => "EM" + random.Next(100000000, 999999999) + random.Next(100000000, 999999999),
                "京东物流" => "JD" + random.Next(100000000, 999999999) + random.Next(100000000, 999999999),
                "德邦" => "DB" + random.Next(100000000, 999999999) + random.Next(100000000, 999999999),
                "极兔" => "JT" + random.Next(100000000, 999999999) + random.Next(100000000, 999999999),
                "百世" => "BS" + random.Next(100000000, 999999999) + random.Next(100000000, 999999999),
                _ => "XX" + random.Next(100000000, 999999999) + random.Next(100000000, 999999999)
            };
        }

        private static decimal CalculateFee(string company, string province, Random random)
        {
            var baseFee = company switch
            {
                "顺丰" => 12m,
                "京东物流" => 10m,
                "EMS" => 15m,
                "德邦" => 8m,
                _ => 6m
            };

            // 偏远地区加价
            if (province == "新疆" || province == "西藏") baseFee += 10m;

            // 随机波动
            return baseFee + (decimal)(random.NextDouble() * 5);
        }
    }
}