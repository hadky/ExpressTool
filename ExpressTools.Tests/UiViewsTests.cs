using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using ExpressTools.ExcelFeeChecker;
using ExpressTools.UI;
using ExpressTools.UI.Controls;
using Xunit;

namespace ExpressTools.Tests
{
    [Collection("ExpressToolSequential")]
    public class UiViewsTests
    {
        private static void RunInSta(Action action)
        {
            Exception caught = null;
            var thread = new Thread(() =>
            {
                try
                {
                    action();
                }
                catch (Exception ex)
                {
                    caught = ex;
                }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();

            if (caught != null)
                throw new AggregateException("STA UI test failed", caught);
        }

        [Fact]
        public void AllViews_And_CrossModuleQuoteLinkage_WorkWithoutErrors()
        {
            ExpressTool.LoadRules(new[]
            {
                new Express
                {
                    快递公司名称 = "中通测试",
                    Remark = "测试表",
                    省份 = "广东",
                    市 = "",
                    区间费用 = new List<区间费用>
                    {
                        new() { 重量区间 = 50m, 首重重量 = 1m, 首重费用 = 6m, 续重重量 = 1m, 续重费用 = 2m }
                    }
                },
                new Express
                {
                    快递公司名称 = "申通测试",
                    Remark = "测试表",
                    省份 = "广东",
                    市 = "",
                    区间费用 = new List<区间费用>
                    {
                        new() { 重量区间 = 50m, 首重重量 = 1m, 首重费用 = 5m, 续重重量 = 1m, 续重费用 = 1.5m }
                    }
                }
            });

            var tempDb = Path.Combine(Path.GetTempPath(), $"ui_test_{Guid.NewGuid():N}.db");
            try
            {
                RunInSta(() =>
                {
                    using var db = new ExpressDatabase(tempDb);

                    using var reconcile = new ReconcileView(db);
                    reconcile.UpdateRuleStats(2, 2, configExists: true);
                    reconcile.UpdateOrderCountStat(128);

                    using var quote = new QuoteCalculatorView();
                    quote.RefreshCompanies(ExpressTool.GetDistinctExpressCompanyNames());
                    quote.ApplyQuoteAndCalculate("中通测试", "广东省", "广州市", 3m, DateTime.Today);

                    using var rules = new RateRulesView();
                    rules.RefreshRules(ExpressTool.KdFreeSet, "运费设置.xlsx");

                    using var ledger = new OrderLedgerView(db);
                    using var frmData = new FrmData(db);
                    using var main = new MainForm();

                    Assert.NotNull(reconcile);
                    Assert.NotNull(quote);
                    Assert.NotNull(rules);
                    Assert.NotNull(ledger);
                    Assert.NotNull(frmData);
                    Assert.NotNull(main);
                    Assert.True(UiTheme.Primary.A == 255);
                });
            }
            finally
            {
                try
                {
                    if (File.Exists(tempDb)) File.Delete(tempDb);
                    if (File.Exists(tempDb + "-wal")) File.Delete(tempDb + "-wal");
                    if (File.Exists(tempDb + "-shm")) File.Delete(tempDb + "-shm");
                }
                catch { }
            }
        }
    }
}
