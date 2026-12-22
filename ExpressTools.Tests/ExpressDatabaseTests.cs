using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Xunit;

namespace ExpressTools.Tests
{
    public class ExpressDatabaseTests : IDisposable
    {
        private readonly string _dbPath;
        private readonly ExpressDatabase _db;

        public ExpressDatabaseTests()
        {
            _dbPath = Path.Combine(Path.GetTempPath(), $"express_test_{Guid.NewGuid():N}.db");
            _db = new ExpressDatabase(_dbPath);
        }

        public void Dispose()
        {
            _db.Dispose();
            try
            {
                if (File.Exists(_dbPath)) File.Delete(_dbPath);
                if (File.Exists(_dbPath + "-wal")) File.Delete(_dbPath + "-wal");
                if (File.Exists(_dbPath + "-shm")) File.Delete(_dbPath + "-shm");
            }
            catch { }
        }

        [Fact]
        public async Task MonthFilter_IncludesLastDayOfMonth()
        {
            _db.BulkUpsertExpressInfos(new[]
            {
                new ExpressInfo { ExpressNumId = "A1", ExpressCompany = "中通", CreateTime = new DateTime(2025, 5, 1, 0, 0, 0) },
                new ExpressInfo { ExpressNumId = "A2", ExpressCompany = "中通", CreateTime = new DateTime(2025, 5, 31, 23, 59, 59) },
                new ExpressInfo { ExpressNumId = "A3", ExpressCompany = "中通", CreateTime = new DateTime(2025, 6, 1, 0, 0, 0) },
            });

            var filter = new ExpressQueryFilter
            {
                StartTime = new DateTime(2025, 5, 1),
                EndTimeExclusive = new DateTime(2025, 6, 1)
            };

            var count = await _db.GetCountAsync(filter);
            var rows = await _db.GetSortedPagedExpressInfosAsync(1, 10, "CreateTime", true, filter);

            Assert.Equal(2, count);
            Assert.Equal(2, rows.Count);
            Assert.Contains(rows, r => r.ExpressNumId == "A2");
        }

        [Fact]
        public void BulkUpsert_MergesFields_NormalizesDimensionsAndGrams()
        {
            var r1 = _db.BulkUpsertExpressInfos(new[]
            {
                new ExpressInfo
                {
                    ExpressNumId = "Z001",
                    ExpressCompany = "申通",
                    ProductInfo = "礼盒",
                    Weight = 2500m, // 克 -> 2.5kg
                    Lengthwidthandheight = "10x20x30"
                }
            });
            Assert.Equal((1, 0, 0), r1);

            var r2 = _db.BulkUpsertExpressInfos(new[]
            {
                new ExpressInfo
                {
                    ExpressNumId = "Z001",
                    ChargeableAmount = 12.5m,
                    ChargeableWeight = 3m,
                    BranchName = "昆明网点"
                }
            }, updateExisting: true);
            Assert.Equal((0, 1, 0), r2);

            var saved = _db.GetExpressInfo("Z001");
            Assert.NotNull(saved);
            Assert.Equal("申通", saved.ExpressCompany);
            Assert.Equal("礼盒", saved.ProductInfo);
            Assert.Equal("昆明网点", saved.BranchName);
            Assert.Equal(2.5m, saved.Weight);
            Assert.Equal("10*20*30", saved.Lengthwidthandheight);
            Assert.Equal(12.5m, saved.ChargeableAmount);
        }

        [Fact]
        public void UpdateAllWeights_HandlesNullStrings_AndSavesTrimmedSpaces()
        {
            _db.AddExpressInfo(new ExpressInfo
            {
                ExpressNumId = "W1",
                BranchName = null,
                ProductInfo = null,
                Weight = 1500m
            });
            _db.AddExpressInfo(new ExpressInfo
            {
                ExpressNumId = "W2",
                BranchName = " 网 点 A ",
                ProductInfo = " 产 品 B ",
                Weight = 2m
            });

            var updated = _db.UpdateAllWeights();
            Assert.True(updated >= 2);

            var w1 = _db.GetExpressInfo("W1");
            var w2 = _db.GetExpressInfo("W2");
            Assert.Equal(1.5m, w1.Weight);
            Assert.Equal("网点A", w2.BranchName);
            Assert.Equal("产品B", w2.ProductInfo);
        }

        [Fact]
        public void GetLowDenseWeightZone_ExcludesSamplesAndEndOfMonth()
        {
            _db.BulkUpsertExpressInfos(new[]
            {
                new ExpressInfo
                {
                    ExpressNumId = "S1", BranchName = "网点1", ProductInfo = "样品礼盒",
                    Weight = 1m, ChargeableWeight = 1m, CreateTime = new DateTime(2025, 4, 10)
                },
                new ExpressInfo
                {
                    ExpressNumId = "M1", BranchName = "网点1", ProductInfo = "标准箱",
                    Weight = 2m, ChargeableWeight = 2.5m, CreateTime = new DateTime(2025, 4, 10)
                },
                new ExpressInfo
                {
                    ExpressNumId = "M2", BranchName = "网点1", ProductInfo = "标准箱",
                    Weight = 2m, ChargeableWeight = 2.4m, CreateTime = new DateTime(2025, 4, 15)
                },
                new ExpressInfo
                {
                    // 4月30日（月末3天内，应被排除）
                    ExpressNumId = "M3", BranchName = "网点1", ProductInfo = "标准箱",
                    Weight = 2m, ChargeableWeight = 1.1m, CreateTime = new DateTime(2025, 4, 30)
                }
            });

            var sampleRes = _db.GetLowDenseWeightZone(new ExpressInfo { BranchName = "网点1", ProductInfo = "样品礼盒" }, out _);
            Assert.Equal(0m, sampleRes);

            var normalRes = _db.GetLowDenseWeightZone(new ExpressInfo { BranchName = "网点1", ProductInfo = "标准箱" }, out var detail);
            Assert.Equal(2.4m, normalRes);
            Assert.Contains("M2", detail);
        }

        [Fact]
        public async Task ConcurrentReadsAndWrites_DoNotThrow()
        {
            var writeTask = Task.Run(() =>
            {
                for (int i = 0; i < 10; i++)
                {
                    var batch = new List<ExpressInfo>();
                    for (int j = 0; j < 20; j++)
                    {
                        batch.Add(new ExpressInfo
                        {
                            ExpressNumId = $"C_{i}_{j}",
                            ExpressCompany = "中通",
                            CreateTime = DateTime.Now
                        });
                    }
                    _db.BulkUpsertExpressInfos(batch);
                }
            });

            var readTask = Task.Run(() =>
            {
                for (int i = 0; i < 20; i++)
                {
                    _ = _db.GetTotalCount();
                }
            });

            await Task.WhenAll(writeTask, readTask);
            Assert.Equal(200, _db.GetTotalCount());
        }
    }
}
