using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ExpressTools.ExcelFeeChecker;
using Xunit;

namespace ExpressTools.Tests
{
    [Collection("ExpressToolSequential")]
    public class ExpressToolTests
    {
        private static Express CreateRule(
            string company,
            string province,
            string city,
            decimal firstFee,
            decimal extraFee,
            DateTime? start = null,
            DateTime? end = null,
            string remark = "备注",
            decimal extraStep = 1m,
            decimal firstWeight = 1m,
            decimal maxWeight = 50m,
            List<加收规则明细> additional = null)
        {
            return new Express
            {
                快递公司名称 = company,
                Remark = remark,
                省份 = province,
                市 = city,
                生效日期 = start ?? DateTime.MinValue,
                过期日期 = end ?? DateTime.MaxValue,
                区间费用 = new List<区间费用>
                {
                    new()
                    {
                        重量区间 = maxWeight,
                        首重重量 = firstWeight,
                        首重费用 = firstFee,
                        续重重量 = extraStep,
                        续重费用 = extraFee,
                        加收规则列表 = additional ?? new List<加收规则明细>()
                    }
                }
            };
        }

        [Fact]
        public void SelectRule_RespectsExactCityAndProvincePriority_WithoutMatchingOtherCity()
        {
            ExpressTool.LoadRules(new[]
            {
                CreateRule("中通", "默认", "", 15m, 5m),
                CreateRule("中通", "广东", "", 8m, 2m),
                CreateRule("中通", "广东", "深圳", 6m, 1.5m),
                CreateRule("中通", "广东", "珠海", 12m, 4m),
            });

            var szRule = ExpressTool.SelectRule("中通", "广东省", "深圳市", DateTime.Today);
            Assert.NotNull(szRule);
            Assert.Equal("深圳", szRule.市);

            // 广州不应误匹配深圳或珠海，而应回退到广东省通用规则
            var gzRule = ExpressTool.SelectRule("中通", "广东省", "广州市", DateTime.Today);
            Assert.NotNull(gzRule);
            Assert.Equal("广东", gzRule.省份);
            Assert.Equal("", gzRule.市);

            // 未知省份应回退到默认规则
            var otherRule = ExpressTool.SelectRule("中通", "黑龙江省", "哈尔滨市", DateTime.Today);
            Assert.NotNull(otherRule);
            Assert.Equal("默认", otherRule.省份);
        }

        [Fact]
        public void SelectRule_PrefersShorterValidityRange()
        {
            ExpressTool.LoadRules(new[]
            {
                CreateRule("圆通", "浙江", "", 8m, 2m, new DateTime(2025, 1, 1), new DateTime(2025, 12, 31)),
                CreateRule("圆通", "浙江", "", 10m, 3m, new DateTime(2025, 6, 1), new DateTime(2025, 6, 30)),
            });

            var juneRule = ExpressTool.SelectRule("圆通", "浙江", "", new DateTime(2025, 6, 15));
            Assert.Equal(10m, juneRule.区间费用[0].首重费用);

            var mayRule = ExpressTool.SelectRule("圆通", "浙江", "", new DateTime(2025, 5, 15));
            Assert.Equal(8m, mayRule.区间费用[0].首重费用);
        }

        [Fact]
        public void SelectRule_ResolvesRemarkAlias_AndHandlesNullSafely()
        {
            ExpressTool.LoadRules(new[]
            {
                CreateRule("申通A", "云南", "文山", 7m, 2m, remark: "申通别名")
            });

            Assert.Null(ExpressTool.SelectRule(null, "云南", "文山", DateTime.Today));
            Assert.Null(ExpressTool.SelectRule("   ", "云南", "文山", DateTime.Today));

            var byAlias = ExpressTool.SelectRule("申通别名", "云南", "文山", DateTime.Today);
            Assert.NotNull(byAlias);
            Assert.Equal("申通A", byAlias.快递公司名称);
        }

        [Fact]
        public void CalculateDetailed_And_Calac_AreConsistent_WithAdditionalFees()
        {
            var rule = CreateRule(
                "韵达", "江苏", "", 5m, 2m,
                extraStep: 1m, firstWeight: 1m,
                additional: new List<加收规则明细>
                {
                    new() { 起始重量 = 2m, 结束重量 = 10m, 加收金额 = 1m, 按公斤加收 = false },
                    new() { 起始重量 = 0m, 结束重量 = null, 加收金额 = 0.5m, 按公斤加收 = true }
                });
            ExpressTool.LoadRules(new[] { rule });

            // 原重 2.3kg -> 计费重 3kg -> 首重5 + 续重2*2=4 + 加收(按票1 + 按公斤0.5*3=1.5)=2.5 => 总计 11.5
            var fee = ExpressTool.Calac("韵达", "江苏", "", 2.3m, DateTime.Today);
            var detailed = ExpressTool.CalculateDetailed("韵达", "江苏", "", 2.3m, DateTime.Today);

            Assert.True(detailed.IsValid);
            Assert.Equal(11.5m, fee);
            Assert.Equal(fee, detailed.TotalFee);
            Assert.Contains("11.5", detailed.Description);
        }

        [Fact]
        public void QueryOptimalFee_DoesNotThrow_WhenNoRuleMatches()
        {
            ExpressTool.LoadRules(new[]
            {
                CreateRule("顺丰", "北京", "", 12m, 4m)
            });

            var (company, cost) = ExpressTool.QueryOptimalFee("西藏", "拉萨", 2m, DateTime.Today);
            Assert.Equal("无可用快递", company);
            Assert.Equal(0m, cost);
        }

        [Fact]
        public void ConcurrentQueries_AreThreadSafe()
        {
            ExpressTool.LoadRules(new[]
            {
                CreateRule("中通", "广东", "", 6m, 2m),
                CreateRule("申通", "广东", "", 5.5m, 2.2m),
                CreateRule("圆通", "浙江", "", 5m, 1.8m)
            });

            Parallel.For(0, 1000, i =>
            {
                var (company, cost) = ExpressTool.QueryOptimalFee("广东", "广州", 1m + (i % 5), DateTime.Today);
                Assert.False(string.IsNullOrEmpty(company));
                Assert.True(cost > 0);
            });
        }
    }
}
