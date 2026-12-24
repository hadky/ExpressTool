using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;

namespace ExpressTools
{
    /// <summary>
    /// 快递信息数据库操作类（基于 Microsoft.Data.Sqlite + WAL + 参数化查询 + 并发安全）
    /// 完全兼容旧 sqlite-net 数据库（DateTime 以 .NET Ticks 整数存储）
    /// </summary>
    public sealed class ExpressDatabase : IDisposable
    {
        private readonly string _connectionString;
        private readonly SemaphoreSlim _writeLock = new(1, 1);
        private bool _disposed;

        public string DatabaseFilePath { get; }

        private static readonly IReadOnlyDictionary<string, string> SortColumnWhitelist =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["CreateTime"] = "CreateTime",
                ["UpdateTime"] = "UpdateTime",
                ["ExpressNumId"] = "ExpressNumId",
                ["ExpressCompany"] = "ExpressCompany",
                ["From"] = "\"From\"",
                ["BranchName"] = "BranchName",
                ["ToProvince"] = "ToProvince",
                ["ToCity"] = "ToCity",
                ["ToAddress"] = "ToAddress",
                ["ProductInfo"] = "ProductInfo",
                ["Status"] = "Status",
                ["OrderStatus"] = "OrderStatus",
                ["Weight"] = "Weight",
                ["VolumetricWeight"] = "VolumetricWeight",
                ["CenterWeight"] = "CenterWeight",
                ["Lengthwidthandheight"] = "Lengthwidthandheight",
                ["ChargeableWeight"] = "ChargeableWeight",
                ["ChargeableAmount"] = "ChargeableAmount",
                ["CalculatedFee"] = "CalculatedFee",
                ["DeliveryTime"] = "DeliveryTime"
            };

        private const string SelectColumns = @"
            ExpressNumId, ExpressCompany, ""From"", BranchName, ProductInfo,
            Weight, VolumetricWeight, Lengthwidthandheight, CenterWeight,
            ChargeableWeight, ChargeableAmount, CalculatedFee,
            Status, OrderStatus, DeliveryTime,
            ToProvince, ToCity, ToAddress,
            CreateTime, UpdateTime";

        private const string InsertOrReplaceSql = @"
            INSERT OR REPLACE INTO express_info (
                ExpressNumId, ExpressCompany, ""From"", BranchName, ProductInfo,
                Weight, VolumetricWeight, Lengthwidthandheight, CenterWeight,
                ChargeableWeight, ChargeableAmount, CalculatedFee,
                Status, OrderStatus, DeliveryTime,
                ToProvince, ToCity, ToAddress,
                CreateTime, UpdateTime
            ) VALUES (
                @ExpressNumId, @ExpressCompany, @From, @BranchName, @ProductInfo,
                @Weight, @VolumetricWeight, @Lengthwidthandheight, @CenterWeight,
                @ChargeableWeight, @ChargeableAmount, @CalculatedFee,
                @Status, @OrderStatus, @DeliveryTime,
                @ToProvince, @ToCity, @ToAddress,
                @CreateTime, @UpdateTime
            )";

        private const string UpdateSql = @"
            UPDATE express_info SET
                ExpressCompany = @ExpressCompany,
                ""From"" = @From,
                BranchName = @BranchName,
                ProductInfo = @ProductInfo,
                Weight = @Weight,
                VolumetricWeight = @VolumetricWeight,
                Lengthwidthandheight = @Lengthwidthandheight,
                CenterWeight = @CenterWeight,
                ChargeableWeight = @ChargeableWeight,
                ChargeableAmount = @ChargeableAmount,
                CalculatedFee = @CalculatedFee,
                Status = @Status,
                OrderStatus = @OrderStatus,
                DeliveryTime = @DeliveryTime,
                ToProvince = @ToProvince,
                ToCity = @ToCity,
                ToAddress = @ToAddress,
                CreateTime = @CreateTime,
                UpdateTime = @UpdateTime
            WHERE ExpressNumId = @ExpressNumId";

        public ExpressDatabase(string dbPath)
        {
            if (string.IsNullOrWhiteSpace(dbPath))
                throw new ArgumentException("数据库路径不能为空", nameof(dbPath));

            var fullPath = Path.GetFullPath(dbPath);
            DatabaseFilePath = fullPath;
            var dir = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            var builder = new SqliteConnectionStringBuilder
            {
                DataSource = fullPath,
                Mode = SqliteOpenMode.ReadWriteCreate,
                Pooling = true,
                DefaultTimeout = 30
            };
            _connectionString = builder.ToString();

            InitializeSchema();
        }

        private SqliteConnection OpenConnection()
        {
            var conn = new SqliteConnection(_connectionString);
            conn.Open();
            using var pragma = conn.CreateCommand();
            pragma.CommandText = "PRAGMA busy_timeout=5000;";
            pragma.ExecuteNonQuery();
            return conn;
        }

        private void InitializeSchema()
        {
            _writeLock.Wait();
            try
            {
                using var conn = OpenConnection();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = @"
                    PRAGMA journal_mode=WAL;
                    PRAGMA synchronous=NORMAL;
                    PRAGMA cache_size=-64000;
                    PRAGMA temp_store=MEMORY;

                    CREATE TABLE IF NOT EXISTS express_info (
                        ExpressNumId TEXT PRIMARY KEY NOT NULL,
                        ExpressCompany TEXT,
                        ""From"" TEXT,
                        BranchName TEXT,
                        ProductInfo TEXT,
                        Weight REAL NOT NULL DEFAULT 0,
                        VolumetricWeight REAL NOT NULL DEFAULT 0,
                        Lengthwidthandheight TEXT,
                        CenterWeight REAL NOT NULL DEFAULT 0,
                        ChargeableWeight REAL NOT NULL DEFAULT 0,
                        ChargeableAmount REAL NOT NULL DEFAULT 0,
                        CalculatedFee REAL NOT NULL DEFAULT 0,
                        Status TEXT,
                        OrderStatus TEXT,
                        DeliveryTime INTEGER,
                        ToProvince TEXT,
                        ToCity TEXT,
                        ToAddress TEXT,
                        CreateTime INTEGER,
                        UpdateTime INTEGER NOT NULL DEFAULT 0
                    );

                    CREATE INDEX IF NOT EXISTS idx_express_product_branch_weight
                        ON express_info (ProductInfo, BranchName, ChargeableWeight);
                    CREATE INDEX IF NOT EXISTS idx_express_createtime ON express_info (CreateTime);
                    CREATE INDEX IF NOT EXISTS idx_express_updatetime ON express_info (UpdateTime);
                    CREATE INDEX IF NOT EXISTS idx_express_province ON express_info (ToProvince);
                    CREATE INDEX IF NOT EXISTS idx_express_company ON express_info (ExpressCompany);
                    CREATE INDEX IF NOT EXISTS idx_express_status ON express_info (Status);
                    CREATE INDEX IF NOT EXISTS idx_express_branch ON express_info (BranchName);
                    CREATE INDEX IF NOT EXISTS idx_express_chargeable_amount ON express_info (ChargeableAmount);

                    CREATE TABLE IF NOT EXISTS sku_weight_standards (
                        ProductInfo TEXT PRIMARY KEY NOT NULL,
                        StandardWeightKg REAL NOT NULL DEFAULT 0,
                        SampleCount INTEGER NOT NULL DEFAULT 0,
                        MedianWeightKg REAL NOT NULL DEFAULT 0,
                        MinWeightKg REAL NOT NULL DEFAULT 0,
                        MaxWeightKg REAL NOT NULL DEFAULT 0,
                        IsLocked INTEGER NOT NULL DEFAULT 0,
                        UpdatedAt INTEGER NOT NULL DEFAULT 0,
                        Remark TEXT
                    );

                    CREATE TABLE IF NOT EXISTS dispute_records (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        TrackingId TEXT NOT NULL,
                        EntityName TEXT,
                        Province TEXT,
                        City TEXT,
                        ProductInfo TEXT,
                        Category TEXT NOT NULL DEFAULT '资费多收',
                        BillAmount REAL NOT NULL DEFAULT 0,
                        CalculatedAmount REAL NOT NULL DEFAULT 0,
                        ClaimAmount REAL NOT NULL DEFAULT 0,
                        ActualRecovered REAL NOT NULL DEFAULT 0,
                        Evidence TEXT,
                        Status TEXT NOT NULL DEFAULT 'Pending',
                        BillDate INTEGER,
                        CreatedAt INTEGER NOT NULL DEFAULT 0,
                        UpdatedAt INTEGER NOT NULL DEFAULT 0,
                        Remark TEXT,
                        UNIQUE(TrackingId, Category)
                    );

                    CREATE INDEX IF NOT EXISTS idx_dispute_status ON dispute_records (Status);
                    CREATE INDEX IF NOT EXISTS idx_dispute_tracking ON dispute_records (TrackingId);
                ";
                cmd.ExecuteNonQuery();
            }
            finally
            {
                _writeLock.Release();
            }
        }

        #region 新增 / 批量新增 / 合并更新

        public int AddExpressInfo(ExpressInfo info)
        {
            if (info == null || string.IsNullOrWhiteSpace(info.ExpressNumId))
                return 0;

            info.UpdateTime = DateTime.Now;
            _writeLock.Wait();
            try
            {
                using var conn = OpenConnection();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = InsertOrReplaceSql;
                BindAllParameters(cmd, info);
                return cmd.ExecuteNonQuery();
            }
            finally
            {
                _writeLock.Release();
            }
        }

        /// <summary>
        /// 批量新增或合并更新（单事务 + 预编译 SQL + 零反射）
        /// </summary>
        public (int Added, int Updated, int Skipped) BulkUpsertExpressInfos(
            IReadOnlyList<ExpressInfo> items,
            bool updateExisting = true,
            CancellationToken cancellationToken = default)
        {
            if (items == null || items.Count == 0)
                return (0, 0, 0);

            int added = 0, updated = 0, skipped = 0;

            // 批次内同单号先合并，避免重复查库
            var validIds = items
                .Where(x => x != null && !string.IsNullOrWhiteSpace(x.ExpressNumId))
                .Select(x => x.ExpressNumId.Trim())
                .Distinct(StringComparer.Ordinal)
                .ToList();

            if (validIds.Count == 0)
                return (0, 0, items.Count);

            _writeLock.Wait(cancellationToken);
            try
            {
                using var conn = OpenConnection();
                var existingMap = FetchByIdsInternal(conn, validIds);

                using var tx = conn.BeginTransaction();
                using var insertCmd = conn.CreateCommand();
                insertCmd.Transaction = tx;
                insertCmd.CommandText = InsertOrReplaceSql;
                CreateAllParameters(insertCmd);
                insertCmd.Prepare();

                using var updateCmd = conn.CreateCommand();
                updateCmd.Transaction = tx;
                updateCmd.CommandText = UpdateSql;
                CreateAllParameters(updateCmd);
                updateCmd.Prepare();

                var now = DateTime.Now;
                foreach (var item in items)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    if (item == null || string.IsNullOrWhiteSpace(item.ExpressNumId))
                    {
                        skipped++;
                        continue;
                    }

                    var id = item.ExpressNumId.Trim();
                    item.ExpressNumId = id;

                    if (existingMap.TryGetValue(id, out var existing))
                    {
                        if (!updateExisting)
                        {
                            skipped++;
                            continue;
                        }

                        MergeExpressInfo(existing, item, now);
                        SetAllParameterValues(updateCmd, existing);
                        updateCmd.ExecuteNonQuery();
                        updated++;
                    }
                    else
                    {
                        NormalizeWeights(item);
                        if (!string.IsNullOrEmpty(item.Lengthwidthandheight))
                            item.Lengthwidthandheight = item.Lengthwidthandheight.Replace('x', '*');
                        item.UpdateTime = now;

                        SetAllParameterValues(insertCmd, item);
                        insertCmd.ExecuteNonQuery();
                        existingMap[id] = item;
                        added++;
                    }
                }

                tx.Commit();
                return (added, updated, skipped);
            }
            finally
            {
                _writeLock.Release();
            }
        }

        public int UpdateExpressInfo(ExpressInfo info)
        {
            if (info == null || string.IsNullOrWhiteSpace(info.ExpressNumId))
                return 0;

            info.UpdateTime = DateTime.Now;
            _writeLock.Wait();
            try
            {
                using var conn = OpenConnection();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = UpdateSql;
                BindAllParameters(cmd, info);
                return cmd.ExecuteNonQuery();
            }
            finally
            {
                _writeLock.Release();
            }
        }

        /// <summary>
        /// 单事务批量回写对账账单字段（仅更新数据库已存在记录）
        /// </summary>
        public int BatchUpdateBillInfo(IReadOnlyList<ExpressInfo> items)
        {
            if (items == null || items.Count == 0)
                return 0;

            int count = 0;
            _writeLock.Wait();
            try
            {
                using var conn = OpenConnection();
                using var tx = conn.BeginTransaction();
                using var cmd = conn.CreateCommand();
                cmd.Transaction = tx;
                cmd.CommandText = @"
                    UPDATE express_info SET
                        BranchName = @BranchName,
                        ToProvince = @ToProvince,
                        ToCity = @ToCity,
                        ChargeableWeight = @ChargeableWeight,
                        ChargeableAmount = @ChargeableAmount,
                        Lengthwidthandheight = @Lengthwidthandheight,
                        CalculatedFee = @CalculatedFee,
                        UpdateTime = @UpdateTime
                    WHERE ExpressNumId = @ExpressNumId";

                cmd.Parameters.Add("@BranchName", SqliteType.Text);
                cmd.Parameters.Add("@ToProvince", SqliteType.Text);
                cmd.Parameters.Add("@ToCity", SqliteType.Text);
                cmd.Parameters.Add("@ChargeableWeight", SqliteType.Real);
                cmd.Parameters.Add("@ChargeableAmount", SqliteType.Real);
                cmd.Parameters.Add("@Lengthwidthandheight", SqliteType.Text);
                cmd.Parameters.Add("@CalculatedFee", SqliteType.Real);
                cmd.Parameters.Add("@UpdateTime", SqliteType.Integer);
                cmd.Parameters.Add("@ExpressNumId", SqliteType.Text);
                cmd.Prepare();

                var nowTicks = DateTime.Now.Ticks;
                foreach (var item in items)
                {
                    if (item == null || string.IsNullOrWhiteSpace(item.ExpressNumId))
                        continue;

                    cmd.Parameters["@BranchName"].Value = (object)item.BranchName ?? DBNull.Value;
                    cmd.Parameters["@ToProvince"].Value = (object)item.ToProvince ?? DBNull.Value;
                    cmd.Parameters["@ToCity"].Value = (object)item.ToCity ?? DBNull.Value;
                    cmd.Parameters["@ChargeableWeight"].Value = (double)item.ChargeableWeight;
                    cmd.Parameters["@ChargeableAmount"].Value = (double)item.ChargeableAmount;
                    cmd.Parameters["@Lengthwidthandheight"].Value = (object)item.Lengthwidthandheight ?? DBNull.Value;
                    cmd.Parameters["@CalculatedFee"].Value = (double)item.CalculatedFee;
                    cmd.Parameters["@UpdateTime"].Value = nowTicks;
                    cmd.Parameters["@ExpressNumId"].Value = item.ExpressNumId;
                    count += cmd.ExecuteNonQuery();
                }

                tx.Commit();
                return count;
            }
            finally
            {
                _writeLock.Release();
            }
        }

        /// <summary>
        /// 清理空格并将异常大于 100（克单位）的重量字段除以 1000（纯 SQL，防 null 崩溃、零内存占用）
        /// </summary>
        public int UpdateAllWeights()
        {
            _writeLock.Wait();
            try
            {
                using var conn = OpenConnection();
                using var tx = conn.BeginTransaction();
                int rows = 0;

                using (var cmdTrim = conn.CreateCommand())
                {
                    cmdTrim.Transaction = tx;
                    cmdTrim.CommandText = @"
                        UPDATE express_info SET
                            BranchName = REPLACE(BranchName, ' ', ''),
                            ProductInfo = REPLACE(ProductInfo, ' ', '')
                        WHERE (BranchName IS NOT NULL AND INSTR(BranchName, ' ') > 0)
                           OR (ProductInfo IS NOT NULL AND INSTR(ProductInfo, ' ') > 0);";
                    rows += cmdTrim.ExecuteNonQuery();
                }

                using (var cmdWeights = conn.CreateCommand())
                {
                    var gramThreshold = Config.GramToKgThreshold;
                    if (gramThreshold > 0)
                    {
                        cmdWeights.Transaction = tx;
                        cmdWeights.CommandText = @"
                            UPDATE express_info SET
                                Weight = CASE WHEN Weight > @Th THEN Weight / 1000.0 ELSE Weight END,
                                VolumetricWeight = CASE WHEN VolumetricWeight > @Th THEN VolumetricWeight / 1000.0 ELSE VolumetricWeight END,
                                ChargeableWeight = CASE WHEN ChargeableWeight > @Th THEN ChargeableWeight / 1000.0 ELSE ChargeableWeight END,
                                CenterWeight = CASE WHEN CenterWeight > @Th THEN CenterWeight / 1000.0 ELSE CenterWeight END,
                                UpdateTime = @Now
                            WHERE Weight > @Th OR VolumetricWeight > @Th OR ChargeableWeight > @Th OR CenterWeight > @Th;";
                        cmdWeights.Parameters.AddWithValue("@Th", (double)gramThreshold);
                        cmdWeights.Parameters.AddWithValue("@Now", DateTime.Now.Ticks);
                        rows += cmdWeights.ExecuteNonQuery();
                    }
                }

                tx.Commit();
                return rows;
            }
            finally
            {
                _writeLock.Release();
            }
        }

        /// <summary>
        /// 清零所有账单字段（单条纯 SQL）
        /// </summary>
        public int ResetAllBillFields()
        {
            _writeLock.Wait();
            try
            {
                using var conn = OpenConnection();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = @"
                    UPDATE express_info SET
                        VolumetricWeight = 0,
                        ChargeableWeight = 0,
                        ChargeableAmount = 0,
                        UpdateTime = @Now
                    WHERE VolumetricWeight > 0 OR ChargeableWeight > 0 OR ChargeableAmount > 0;";
                cmd.Parameters.AddWithValue("@Now", DateTime.Now.Ticks);
                return cmd.ExecuteNonQuery();
            }
            finally
            {
                _writeLock.Release();
            }
        }

        private static void MergeExpressInfo(ExpressInfo target, ExpressInfo source, DateTime now)
        {
            if (!string.IsNullOrEmpty(source.ExpressCompany)) target.ExpressCompany = source.ExpressCompany;
            if (!string.IsNullOrEmpty(source.From)) target.From = source.From;
            if (!string.IsNullOrEmpty(source.BranchName)) target.BranchName = source.BranchName;
            if (!string.IsNullOrEmpty(source.ProductInfo)) target.ProductInfo = source.ProductInfo;
            if (!string.IsNullOrEmpty(source.Status)) target.Status = source.Status;
            if (!string.IsNullOrEmpty(source.OrderStatus)) target.OrderStatus = source.OrderStatus;
            if (!string.IsNullOrEmpty(source.ToProvince)) target.ToProvince = source.ToProvince;
            if (!string.IsNullOrEmpty(source.ToCity)) target.ToCity = source.ToCity;
            if (!string.IsNullOrEmpty(source.ToAddress)) target.ToAddress = source.ToAddress;
            if (!string.IsNullOrEmpty(source.Lengthwidthandheight))
                target.Lengthwidthandheight = source.Lengthwidthandheight.Replace('x', '*');

            var th = Config.GramToKgThreshold;
            if (source.Weight > 0)
                target.Weight = th > 0 && source.Weight > th ? source.Weight / 1000m : source.Weight;
            if (source.ChargeableWeight > 0)
                target.ChargeableWeight = th > 0 && source.ChargeableWeight > th ? source.ChargeableWeight / 1000m : source.ChargeableWeight;
            if (source.CenterWeight > 0)
                target.CenterWeight = th > 0 && source.CenterWeight > th ? source.CenterWeight / 1000m : source.CenterWeight;
            if (source.VolumetricWeight > 0)
                target.VolumetricWeight = th > 0 && source.VolumetricWeight > th ? source.VolumetricWeight / 1000m : source.VolumetricWeight;
            if (source.ChargeableAmount > 0)
                target.ChargeableAmount = source.ChargeableAmount;
            if (source.CalculatedFee > 0)
                target.CalculatedFee = source.CalculatedFee;

            if (source.DeliveryTime.HasValue) target.DeliveryTime = source.DeliveryTime;
            if (source.CreateTime.HasValue) target.CreateTime = source.CreateTime;

            target.UpdateTime = now;
        }

        private static void NormalizeWeights(ExpressInfo item)
        {
            var th = Config.GramToKgThreshold;
            if (th <= 0) return;
            if (item.Weight > th) item.Weight /= 1000m;
            if (item.VolumetricWeight > th) item.VolumetricWeight /= 1000m;
            if (item.ChargeableWeight > th) item.ChargeableWeight /= 1000m;
            if (item.CenterWeight > th) item.CenterWeight /= 1000m;
        }

        #endregion

        #region 删除

        public int DeleteExpressInfo(string expressNumId)
        {
            if (string.IsNullOrWhiteSpace(expressNumId))
                return 0;

            _writeLock.Wait();
            try
            {
                using var conn = OpenConnection();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "DELETE FROM express_info WHERE ExpressNumId = @id";
                cmd.Parameters.AddWithValue("@id", expressNumId);
                return cmd.ExecuteNonQuery();
            }
            finally
            {
                _writeLock.Release();
            }
        }

        public int DeleteAllExpressInfos()
        {
            _writeLock.Wait();
            try
            {
                using var conn = OpenConnection();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "DELETE FROM express_info";
                return cmd.ExecuteNonQuery();
            }
            finally
            {
                _writeLock.Release();
            }
        }

        public Task<int> DeleteAllExpressInfosAsync()
        {
            return Task.Run(DeleteAllExpressInfos);
        }

        #endregion

        #region 查询与低密度区间分析

        public ExpressInfo GetExpressInfo(string expressNumId)
        {
            if (string.IsNullOrWhiteSpace(expressNumId))
                return null;

            using var conn = OpenConnection();
            return GetByIdInternal(conn, expressNumId);
        }

        /// <summary>
        /// 批量按单号查询（分片 IN 参数化查询，避免 N+1）
        /// </summary>
        public Dictionary<string, ExpressInfo> GetExpressInfosByIds(IEnumerable<string> expressNumIds)
        {
            if (expressNumIds == null)
                return new Dictionary<string, ExpressInfo>(StringComparer.Ordinal);

            var ids = expressNumIds
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Select(id => id.Trim())
                .Distinct(StringComparer.Ordinal)
                .ToList();

            if (ids.Count == 0)
                return new Dictionary<string, ExpressInfo>(StringComparer.Ordinal);

            using var conn = OpenConnection();
            return FetchByIdsInternal(conn, ids);
        }

        private static ExpressInfo GetByIdInternal(SqliteConnection conn, string expressNumId)
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = $"SELECT {SelectColumns} FROM express_info WHERE ExpressNumId = @id LIMIT 1";
            cmd.Parameters.AddWithValue("@id", expressNumId);

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapExpressInfo(reader) : null;
        }

        private static Dictionary<string, ExpressInfo> FetchByIdsInternal(SqliteConnection conn, List<string> ids)
        {
            var result = new Dictionary<string, ExpressInfo>(ids.Count, StringComparer.Ordinal);
            const int chunkSize = 500; // 安全低于 SQLite 默认参数上限

            for (int i = 0; i < ids.Count; i += chunkSize)
            {
                int count = Math.Min(chunkSize, ids.Count - i);
                using var cmd = conn.CreateCommand();
                var paramNames = new string[count];
                for (int j = 0; j < count; j++)
                {
                    var name = $"@p{j}";
                    paramNames[j] = name;
                    cmd.Parameters.AddWithValue(name, ids[i + j]);
                }

                cmd.CommandText = $"SELECT {SelectColumns} FROM express_info WHERE ExpressNumId IN ({string.Join(",", paramNames)})";
                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    var entity = MapExpressInfo(reader);
                    if (!string.IsNullOrEmpty(entity.ExpressNumId))
                        result[entity.ExpressNumId] = entity;
                }
            }

            return result;
        }

        public List<ExpressInfo> GetByProductInfo(string productInfo)
        {
            if (string.IsNullOrWhiteSpace(productInfo))
                return new List<ExpressInfo>();

            using var conn = OpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = $"SELECT {SelectColumns} FROM express_info WHERE ProductInfo = @product AND ChargeableWeight > 0";
            cmd.Parameters.AddWithValue("@product", productInfo);
            return ReadList(cmd);
        }

        public int GetTotalCount()
        {
            using var conn = OpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT COUNT(1) FROM express_info";
            return Convert.ToInt32(cmd.ExecuteScalar());
        }

        public Task<int> GetTotalCountAsync(CancellationToken cancellationToken = default)
        {
            return Task.Run(GetTotalCount, cancellationToken);
        }

        public sealed class ExpressFilterStats
        {
            public int TotalCount { get; init; }
            public decimal TotalBillAmount { get; init; }
            public decimal TotalCalculatedFee { get; init; }
            public decimal AvgChargeableWeight { get; init; }
            public decimal PotentialDiff => TotalBillAmount - TotalCalculatedFee;
        }

        public Task<ExpressFilterStats> GetFilterStatsAsync(ExpressQueryFilter filter = null, CancellationToken cancellationToken = default)
        {
            return Task.Run(() =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                using var conn = OpenConnection();
                using var cmd = conn.CreateCommand();
                var whereSql = BuildWhereClause(filter, cmd);
                cmd.CommandText = $@"
                    SELECT
                        COUNT(1),
                        COALESCE(SUM(ChargeableAmount), 0),
                        COALESCE(SUM(CASE WHEN CalculatedFee < 90000 THEN CalculatedFee ELSE 0 END), 0),
                        COALESCE(AVG(CASE WHEN ChargeableWeight > 0 THEN (CASE WHEN ChargeableWeight > 100 THEN ChargeableWeight / 1000.0 ELSE ChargeableWeight END) ELSE NULL END), 0)
                    FROM express_info{whereSql}";
                using var reader = cmd.ExecuteReader();
                if (!reader.Read())
                    return new ExpressFilterStats();

                return new ExpressFilterStats
                {
                    TotalCount = reader.IsDBNull(0) ? 0 : reader.GetInt32(0),
                    TotalBillAmount = ReadDecimal(reader, 1),
                    TotalCalculatedFee = ReadDecimal(reader, 2),
                    AvgChargeableWeight = ReadDecimal(reader, 3)
                };
            }, cancellationToken);
        }

        public Task<int> GetCountAsync(ExpressQueryFilter filter = null, CancellationToken cancellationToken = default)
        {
            return Task.Run(() =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                using var conn = OpenConnection();
                using var cmd = conn.CreateCommand();
                var whereSql = BuildWhereClause(filter, cmd);
                cmd.CommandText = $"SELECT COUNT(1) FROM express_info{whereSql}";
                return Convert.ToInt32(cmd.ExecuteScalar());
            }, cancellationToken);
        }

        public Task<List<ExpressInfo>> GetSortedPagedExpressInfosAsync(
            int page,
            int pageSize,
            string sortColumn,
            bool ascending,
            ExpressQueryFilter filter = null,
            CancellationToken cancellationToken = default)
        {
            return Task.Run(() =>
            {
                cancellationToken.ThrowIfCancellationRequested();

                int safePage = Math.Max(1, page);
                int safePageSize = Math.Max(1, pageSize);
                int offset = (safePage - 1) * safePageSize;

                var orderColumn = !string.IsNullOrEmpty(sortColumn) && SortColumnWhitelist.TryGetValue(sortColumn, out var mapped)
                    ? mapped
                    : "CreateTime";
                var direction = ascending ? "ASC" : "DESC";

                using var conn = OpenConnection();
                using var cmd = conn.CreateCommand();
                var whereSql = BuildWhereClause(filter, cmd);

                cmd.CommandText = $@"
                    SELECT {SelectColumns}
                    FROM express_info{whereSql}
                    ORDER BY {orderColumn} {direction}
                    LIMIT @limit OFFSET @offset";
                cmd.Parameters.AddWithValue("@limit", safePageSize);
                cmd.Parameters.AddWithValue("@offset", offset);

                return ReadList(cmd, cancellationToken);
            }, cancellationToken);
        }

        private static string BuildWhereClause(ExpressQueryFilter filter, SqliteCommand cmd)
        {
            if (filter == null || filter.IsEmpty)
                return string.Empty;

            var clauses = new List<string>();
            int pIndex = 0;

            if (filter.TrackingKeywords != null && filter.TrackingKeywords.Length > 0)
            {
                var orParts = new List<string>();
                foreach (var kw in filter.TrackingKeywords)
                {
                    if (string.IsNullOrWhiteSpace(kw)) continue;
                    var pName = $"@tk{pIndex++}";
                    cmd.Parameters.AddWithValue(pName, kw.Trim());
                    orParts.Add($"(INSTR(COALESCE(ExpressCompany,''), {pName}) > 0 OR INSTR(COALESCE(ToProvince,''), {pName}) > 0 OR INSTR(COALESCE(ToCity,''), {pName}) > 0 OR INSTR(COALESCE(\"From\",''), {pName}) > 0)");
                }
                if (orParts.Count > 0)
                    clauses.Add("(" + string.Join(" OR ", orParts) + ")");
            }

            if (filter.DeliveryKeywords != null && filter.DeliveryKeywords.Length > 0)
            {
                var orParts = new List<string>();
                foreach (var kw in filter.DeliveryKeywords)
                {
                    if (string.IsNullOrWhiteSpace(kw)) continue;
                    var pName = $"@dk{pIndex++}";
                    cmd.Parameters.AddWithValue(pName, kw.Trim());
                    orParts.Add($"(INSTR(COALESCE(ProductInfo,''), {pName}) > 0 OR INSTR(COALESCE(ExpressNumId,''), {pName}) > 0)");
                }
                if (orParts.Count > 0)
                    clauses.Add("(" + string.Join(" OR ", orParts) + ")");
            }

            if (filter.StartTime.HasValue)
            {
                var pName = $"@start{pIndex++}";
                cmd.Parameters.AddWithValue(pName, filter.StartTime.Value.Ticks);
                clauses.Add($"CreateTime >= {pName}");
            }

            if (filter.EndTimeExclusive.HasValue)
            {
                var pName = $"@end{pIndex++}";
                cmd.Parameters.AddWithValue(pName, filter.EndTimeExclusive.Value.Ticks);
                clauses.Add($"CreateTime < {pName}");
            }

            if (filter.OnlyPositiveChargeableWeight)
                clauses.Add("ChargeableWeight > 0");

            if (filter.OnlyPositiveChargeableAmount)
                clauses.Add("ChargeableAmount > 0");

            return clauses.Count > 0 ? " WHERE " + string.Join(" AND ", clauses) : string.Empty;
        }

        /// <summary>
        /// 获取低密度区间的计费重量（单条 SQL 聚合最小值 + 可微调参数 + 克/千克自动归一化）
        /// </summary>
        public decimal GetLowDenseWeightZone(ExpressInfo expressInfo, out string detailStr, decimal? threshold = null)
        {
            detailStr = string.Empty;
            if (expressInfo == null ||
                string.IsNullOrEmpty(expressInfo.ProductInfo) ||
                expressInfo.ProductInfo.Contains("样品"))
            {
                return 0m;
            }

            decimal effectiveThreshold = threshold ?? Config.LowDenseMinRatio;
            int minSampleCount = Math.Max(1, Config.LowDenseMinSampleCount);
            int excludeEndDays = Math.Max(0, Config.LowDenseExcludeMonthEndDays);
            decimal gramTh = Config.GramToKgThreshold;

            string normW = gramTh > 0 ? $"CASE WHEN Weight > @gramTh THEN Weight / 1000.0 ELSE Weight END" : "Weight";
            string normCw = gramTh > 0 ? $"CASE WHEN CenterWeight > @gramTh THEN CenterWeight / 1000.0 ELSE CenterWeight END" : "CenterWeight";
            string normChw = gramTh > 0 ? $"CASE WHEN ChargeableWeight > @gramTh THEN ChargeableWeight / 1000.0 ELSE ChargeableWeight END" : "ChargeableWeight";

            using var conn = OpenConnection();

            // 性能优化：合并两次 MIN 查询为单条 SQL
            decimal minWeight = 0m, minCenterWeight = 0m;
            using (var minCmd = conn.CreateCommand())
            {
                minCmd.CommandText = $@"
                    SELECT
                        COALESCE(MIN(CASE WHEN Weight > 0 THEN {normW} ELSE NULL END), 0),
                        COALESCE(MIN(CASE WHEN CenterWeight > 0 THEN {normCw} ELSE NULL END), 0)
                    FROM express_info
                    WHERE ProductInfo = @product";
                minCmd.Parameters.AddWithValue("@product", expressInfo.ProductInfo);
                if (gramTh > 0) minCmd.Parameters.AddWithValue("@gramTh", (double)gramTh);

                using var reader = minCmd.ExecuteReader();
                if (reader.Read())
                {
                    minWeight = ReadDecimal(reader, 0);
                    minCenterWeight = ReadDecimal(reader, 1);
                }
            }

            var rawData = new List<(DateTime CreateTime, decimal ChargeableWeight, string ExpressNumId)>();
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = $@"
                    SELECT CreateTime,
                           {normChw} AS NormChargeableWeight,
                           ExpressNumId
                    FROM express_info
                    WHERE ChargeableWeight > 0
                      AND ({normChw}) >= @minWeight
                      AND ({normChw}) >= @minCenterWeight
                      AND BranchName = @branchName
                      AND ProductInfo = @product
                      AND CreateTime IS NOT NULL
                    LIMIT 10000";
                cmd.Parameters.AddWithValue("@minWeight", (double)minWeight);
                cmd.Parameters.AddWithValue("@minCenterWeight", (double)minCenterWeight);
                cmd.Parameters.AddWithValue("@branchName", (object)expressInfo.BranchName ?? string.Empty);
                cmd.Parameters.AddWithValue("@product", expressInfo.ProductInfo);
                if (gramTh > 0) cmd.Parameters.AddWithValue("@gramTh", (double)gramTh);

                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    var dt = ReadNullableDateTime(reader, 0);
                    if (!dt.HasValue) continue;
                    var weight = ReadDecimal(reader, 1);
                    var numId = reader.IsDBNull(2) ? string.Empty : reader.GetString(2);
                    rawData.Add((dt.Value, weight, numId));
                }
            }

            if (rawData.Count == 0)
                return 0m;

            // 按配置排除月末 N 天（0 表示不排除）
            var chargeableWeights = excludeEndDays > 0
                ? rawData.Where(x => x.CreateTime.Day <= DateTime.DaysInMonth(x.CreateTime.Year, x.CreateTime.Month) - excludeEndDays).ToList()
                : rawData;

            if (chargeableWeights.Count == 0)
                return 0m;

            var grouped = chargeableWeights
                .GroupBy(w => Math.Floor(w.ChargeableWeight))
                .Select(g => new
                {
                    Zone = g.Key,
                    Count = g.Count(),
                    MinDecimalWeight = g.Where(i => i.ChargeableWeight % 1 != 0)
                        .OrderBy(i => i.ChargeableWeight)
                        .FirstOrDefault(),
                    HasDecimal = g.Any(i => i.ChargeableWeight % 1 != 0),
                    Items = g.OrderByDescending(i => i.CreateTime).ToList()
                })
                .OrderBy(g => g.Zone)
                .ToList();

            if (grouped.Count == 0)
                return 0m;

            int totalCount = chargeableWeights.Count;
            grouped = grouped
                .Where(g => g.Count > 0 && ((decimal)g.Count / totalCount >= effectiveThreshold || g.Count > minSampleCount))
                .ToList();

            if (grouped.Count == 0)
                return 0m;

            if (grouped.Count > 1)
            {
                var minZone = grouped[0];
                var nextZone = grouped[1];
                var actualDiff = nextZone.Items.Select(i => i.ChargeableWeight).DefaultIfEmpty(0).Average() -
                                 minZone.Items.Select(i => i.ChargeableWeight).DefaultIfEmpty(0).Average();
                if (minZone.Count == 1 && actualDiff > 1)
                    grouped.RemoveAt(0);
            }

            var minZoneGroup = grouped[0];
            decimal resultWeight = minZoneGroup.HasDecimal
                ? minZoneGroup.MinDecimalWeight.ChargeableWeight
                : minZoneGroup.Items.Min(i => i.ChargeableWeight);

            var selectedZoneGroup = minZoneGroup;
            if (resultWeight < minWeight)
            {
                var nextZoneGroup = grouped.Skip(1).FirstOrDefault();
                if (nextZoneGroup != null && nextZoneGroup.Items.Count > 0)
                {
                    resultWeight = nextZoneGroup.Items[0].ChargeableWeight;
                    selectedZoneGroup = nextZoneGroup;
                }
            }

            var sb = new StringBuilder();
            sb.AppendLine($"此单目的地:{expressInfo.ToProvince}-{expressInfo.ToCity}根据已有账单从{expressInfo.BranchName}相同产品({expressInfo.ProductInfo})\t的重量{resultWeight}kg\t单号 ");
            foreach (var item in selectedZoneGroup.Items.Take(10))
                sb.AppendLine(item.ExpressNumId);

            detailStr = sb.ToString();
            return resultWeight;
        }

        private static decimal ExecuteScalarDecimal(SqliteConnection conn, string sql, string paramName, string paramValue)
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = sql;
            cmd.Parameters.AddWithValue(paramName, paramValue);
            var val = cmd.ExecuteScalar();
            if (val == null || val == DBNull.Value)
                return 0m;
            return Convert.ToDecimal(val, CultureInfo.InvariantCulture);
        }

        #endregion

        #region 参数绑定与映射辅助

        private static void CreateAllParameters(SqliteCommand cmd)
        {
            cmd.Parameters.Add("@ExpressNumId", SqliteType.Text);
            cmd.Parameters.Add("@ExpressCompany", SqliteType.Text);
            cmd.Parameters.Add("@From", SqliteType.Text);
            cmd.Parameters.Add("@BranchName", SqliteType.Text);
            cmd.Parameters.Add("@ProductInfo", SqliteType.Text);
            cmd.Parameters.Add("@Weight", SqliteType.Real);
            cmd.Parameters.Add("@VolumetricWeight", SqliteType.Real);
            cmd.Parameters.Add("@Lengthwidthandheight", SqliteType.Text);
            cmd.Parameters.Add("@CenterWeight", SqliteType.Real);
            cmd.Parameters.Add("@ChargeableWeight", SqliteType.Real);
            cmd.Parameters.Add("@ChargeableAmount", SqliteType.Real);
            cmd.Parameters.Add("@CalculatedFee", SqliteType.Real);
            cmd.Parameters.Add("@Status", SqliteType.Text);
            cmd.Parameters.Add("@OrderStatus", SqliteType.Text);
            cmd.Parameters.Add("@DeliveryTime", SqliteType.Integer);
            cmd.Parameters.Add("@ToProvince", SqliteType.Text);
            cmd.Parameters.Add("@ToCity", SqliteType.Text);
            cmd.Parameters.Add("@ToAddress", SqliteType.Text);
            cmd.Parameters.Add("@CreateTime", SqliteType.Integer);
            cmd.Parameters.Add("@UpdateTime", SqliteType.Integer);
        }

        private static void BindAllParameters(SqliteCommand cmd, ExpressInfo info)
        {
            CreateAllParameters(cmd);
            SetAllParameterValues(cmd, info);
        }

        private static void SetAllParameterValues(SqliteCommand cmd, ExpressInfo info)
        {
            cmd.Parameters["@ExpressNumId"].Value = (object)info.ExpressNumId ?? DBNull.Value;
            cmd.Parameters["@ExpressCompany"].Value = (object)info.ExpressCompany ?? DBNull.Value;
            cmd.Parameters["@From"].Value = (object)info.From ?? DBNull.Value;
            cmd.Parameters["@BranchName"].Value = (object)info.BranchName ?? DBNull.Value;
            cmd.Parameters["@ProductInfo"].Value = (object)info.ProductInfo ?? DBNull.Value;
            cmd.Parameters["@Weight"].Value = (double)info.Weight;
            cmd.Parameters["@VolumetricWeight"].Value = (double)info.VolumetricWeight;
            cmd.Parameters["@Lengthwidthandheight"].Value = (object)info.Lengthwidthandheight ?? DBNull.Value;
            cmd.Parameters["@CenterWeight"].Value = (double)info.CenterWeight;
            cmd.Parameters["@ChargeableWeight"].Value = (double)info.ChargeableWeight;
            cmd.Parameters["@ChargeableAmount"].Value = (double)info.ChargeableAmount;
            cmd.Parameters["@CalculatedFee"].Value = (double)info.CalculatedFee;
            cmd.Parameters["@Status"].Value = (object)info.Status ?? DBNull.Value;
            cmd.Parameters["@OrderStatus"].Value = (object)info.OrderStatus ?? DBNull.Value;
            cmd.Parameters["@DeliveryTime"].Value = info.DeliveryTime.HasValue ? info.DeliveryTime.Value.Ticks : DBNull.Value;
            cmd.Parameters["@ToProvince"].Value = (object)info.ToProvince ?? DBNull.Value;
            cmd.Parameters["@ToCity"].Value = (object)info.ToCity ?? DBNull.Value;
            cmd.Parameters["@ToAddress"].Value = (object)info.ToAddress ?? DBNull.Value;
            cmd.Parameters["@CreateTime"].Value = info.CreateTime.HasValue ? info.CreateTime.Value.Ticks : DBNull.Value;
            cmd.Parameters["@UpdateTime"].Value = info.UpdateTime.Ticks;
        }

        private static List<ExpressInfo> ReadList(SqliteCommand cmd, CancellationToken cancellationToken = default)
        {
            var list = new List<ExpressInfo>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                cancellationToken.ThrowIfCancellationRequested();
                list.Add(MapExpressInfo(reader));
            }
            return list;
        }

        private static ExpressInfo MapExpressInfo(SqliteDataReader reader)
        {
            return new ExpressInfo
            {
                ExpressNumId = reader.IsDBNull(0) ? null : reader.GetString(0),
                ExpressCompany = reader.IsDBNull(1) ? null : reader.GetString(1),
                From = reader.IsDBNull(2) ? null : reader.GetString(2),
                BranchName = reader.IsDBNull(3) ? null : reader.GetString(3),
                ProductInfo = reader.IsDBNull(4) ? null : reader.GetString(4),
                Weight = ReadDecimal(reader, 5),
                VolumetricWeight = ReadDecimal(reader, 6),
                Lengthwidthandheight = reader.IsDBNull(7) ? null : reader.GetString(7),
                CenterWeight = ReadDecimal(reader, 8),
                ChargeableWeight = ReadDecimal(reader, 9),
                ChargeableAmount = ReadDecimal(reader, 10),
                CalculatedFee = ReadDecimal(reader, 11),
                Status = reader.IsDBNull(12) ? null : reader.GetString(12),
                OrderStatus = reader.IsDBNull(13) ? null : reader.GetString(13),
                DeliveryTime = ReadNullableDateTime(reader, 14),
                ToProvince = reader.IsDBNull(15) ? null : reader.GetString(15),
                ToCity = reader.IsDBNull(16) ? null : reader.GetString(16),
                ToAddress = reader.IsDBNull(17) ? null : reader.GetString(17),
                CreateTime = ReadNullableDateTime(reader, 18),
                UpdateTime = ReadNullableDateTime(reader, 19) ?? DateTime.MinValue
            };
        }

        private static decimal ReadDecimal(SqliteDataReader reader, int ordinal)
        {
            if (reader.IsDBNull(ordinal))
                return 0m;

            var value = reader.GetValue(ordinal);
            return value switch
            {
                decimal d => d,
                double dbl => double.IsNaN(dbl) || double.IsInfinity(dbl) ? 0m : Convert.ToDecimal(dbl),
                float f => float.IsNaN(f) || float.IsInfinity(f) ? 0m : Convert.ToDecimal(f),
                long l => l,
                int i => i,
                _ => decimal.TryParse(value.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed) ? parsed : 0m
            };
        }

        /// <summary>
        /// 兼容读取旧 sqlite-net 存入的 .NET Ticks 整数与字符串/DateTime 格式
        /// </summary>
        private static DateTime? ReadNullableDateTime(SqliteDataReader reader, int ordinal)
        {
            if (reader.IsDBNull(ordinal))
                return null;

            var value = reader.GetValue(ordinal);
            switch (value)
            {
                case long ticks:
                    if (ticks >= DateTime.MinValue.Ticks && ticks <= DateTime.MaxValue.Ticks)
                        return new DateTime(ticks);
                    return null;
                case DateTime dt:
                    return dt;
                case string s:
                    if (string.IsNullOrWhiteSpace(s)) return null;
                    if (long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedTicks) &&
                        parsedTicks >= DateTime.MinValue.Ticks && parsedTicks <= DateTime.MaxValue.Ticks)
                        return new DateTime(parsedTicks);
                    if (DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedInv))
                        return parsedInv;
                    if (DateTime.TryParse(s, CultureInfo.CurrentCulture, DateTimeStyles.None, out var parsedCur))
                        return parsedCur;
                    return null;
                default:
                    return null;
            }
        }

        #endregion

        #region SKU 标准重量库

        public int GetTotalRecordCount()
        {
            using var conn = OpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT COUNT(1) FROM express_info;";
            var obj = cmd.ExecuteScalar();
            return obj != null && obj != DBNull.Value ? Convert.ToInt32(obj) : 0;
        }

        public Dictionary<string, SkuWeightStandard> GetSkuWeightMap()
        {
            var map = new Dictionary<string, SkuWeightStandard>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in GetAllSkuWeightStandards())
            {
                if (!string.IsNullOrWhiteSpace(item.ProductInfo))
                    map[item.ProductInfo.Trim()] = item;
            }
            return map;
        }

        public List<SkuWeightStandard> GetAllSkuWeightStandards(string keyword = null)
        {
            var list = new List<SkuWeightStandard>();
            using var conn = OpenConnection();
            using var cmd = conn.CreateCommand();
            if (string.IsNullOrWhiteSpace(keyword))
            {
                cmd.CommandText = @"
                    SELECT ProductInfo, StandardWeightKg, SampleCount, MedianWeightKg, MinWeightKg, MaxWeightKg, IsLocked, UpdatedAt, Remark
                    FROM sku_weight_standards
                    ORDER BY IsLocked DESC, SampleCount DESC, ProductInfo ASC;";
            }
            else
            {
                cmd.CommandText = @"
                    SELECT ProductInfo, StandardWeightKg, SampleCount, MedianWeightKg, MinWeightKg, MaxWeightKg, IsLocked, UpdatedAt, Remark
                    FROM sku_weight_standards
                    WHERE ProductInfo LIKE @kw OR Remark LIKE @kw
                    ORDER BY IsLocked DESC, SampleCount DESC, ProductInfo ASC;";
                cmd.Parameters.AddWithValue("@kw", $"%{keyword.Trim()}%");
            }

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new SkuWeightStandard
                {
                    ProductInfo = reader.GetString(0),
                    StandardWeightKg = Convert.ToDecimal(reader.GetValue(1)),
                    SampleCount = reader.GetInt32(2),
                    MedianWeightKg = Convert.ToDecimal(reader.GetValue(3)),
                    MinWeightKg = Convert.ToDecimal(reader.GetValue(4)),
                    MaxWeightKg = Convert.ToDecimal(reader.GetValue(5)),
                    IsLocked = reader.GetInt32(6) != 0,
                    UpdatedAt = ReadNullableDateTime(reader, 7) ?? DateTime.Now,
                    Remark = reader.IsDBNull(8) ? string.Empty : reader.GetString(8)
                });
            }
            return list;
        }

        public void UpsertSkuWeightStandard(SkuWeightStandard item)
        {
            if (item == null || string.IsNullOrWhiteSpace(item.ProductInfo))
                return;

            var name = item.ProductInfo.Trim();
            var nowTicks = DateTime.Now.Ticks;
            _writeLock.Wait();
            try
            {
                using var conn = OpenConnection();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = @"
                    INSERT INTO sku_weight_standards (
                        ProductInfo, StandardWeightKg, SampleCount, MedianWeightKg, MinWeightKg, MaxWeightKg, IsLocked, UpdatedAt, Remark
                    ) VALUES (
                        @ProductInfo, @StandardWeightKg, @SampleCount, @MedianWeightKg, @MinWeightKg, @MaxWeightKg, @IsLocked, @UpdatedAt, @Remark
                    )
                    ON CONFLICT(ProductInfo) DO UPDATE SET
                        StandardWeightKg = excluded.StandardWeightKg,
                        SampleCount = excluded.SampleCount,
                        MedianWeightKg = excluded.MedianWeightKg,
                        MinWeightKg = excluded.MinWeightKg,
                        MaxWeightKg = excluded.MaxWeightKg,
                        IsLocked = excluded.IsLocked,
                        UpdatedAt = excluded.UpdatedAt,
                        Remark = excluded.Remark;";
                cmd.Parameters.AddWithValue("@ProductInfo", name);
                cmd.Parameters.AddWithValue("@StandardWeightKg", (double)item.StandardWeightKg);
                cmd.Parameters.AddWithValue("@SampleCount", item.SampleCount);
                cmd.Parameters.AddWithValue("@MedianWeightKg", (double)item.MedianWeightKg);
                cmd.Parameters.AddWithValue("@MinWeightKg", (double)item.MinWeightKg);
                cmd.Parameters.AddWithValue("@MaxWeightKg", (double)item.MaxWeightKg);
                cmd.Parameters.AddWithValue("@IsLocked", item.IsLocked ? 1 : 0);
                cmd.Parameters.AddWithValue("@UpdatedAt", nowTicks);
                cmd.Parameters.AddWithValue("@Remark", item.Remark ?? string.Empty);
                cmd.ExecuteNonQuery();
            }
            finally
            {
                _writeLock.Release();
            }
        }

        public void DeleteSkuWeightStandard(string productInfo)
        {
            if (string.IsNullOrWhiteSpace(productInfo))
                return;

            _writeLock.Wait();
            try
            {
                using var conn = OpenConnection();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "DELETE FROM sku_weight_standards WHERE ProductInfo = @p;";
                cmd.Parameters.AddWithValue("@p", productInfo.Trim());
                cmd.ExecuteNonQuery();
            }
            finally
            {
                _writeLock.Release();
            }
        }

        /// <summary>
        /// 从内部单号台账一键聚合生成 SKU 标准重量档案（已人工锁定的标准重不会被覆盖）
        /// </summary>
        public (int Added, int Updated, int LockedSkipped) RebuildSkuWeightStandardsFromLedger()
        {
            var grouped = new Dictionary<string, List<decimal>>(StringComparer.OrdinalIgnoreCase);
            using (var conn = OpenConnection())
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = @"
                    SELECT ProductInfo, Weight, ChargeableWeight
                    FROM express_info
                    WHERE ProductInfo IS NOT NULL AND TRIM(ProductInfo) <> ''
                      AND (Weight > 0 OR ChargeableWeight > 0);";
                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    var prod = reader.GetString(0).Trim();
                    if (string.IsNullOrEmpty(prod)) continue;

                    decimal w = reader.IsDBNull(1) ? 0m : Convert.ToDecimal(reader.GetValue(1));
                    decimal cw = reader.IsDBNull(2) ? 0m : Convert.ToDecimal(reader.GetValue(2));
                    decimal pick = w > 0m ? w : cw;
                    if (pick <= 0m) continue;
                    // 混合克/千克归一化
                    decimal gramThreshold = Config.GramToKgThreshold > 0m ? Config.GramToKgThreshold : 100m;
                    if (pick > gramThreshold) pick /= 1000m;

                    if (!grouped.TryGetValue(prod, out var list))
                    {
                        list = new List<decimal>();
                        grouped[prod] = list;
                    }
                    list.Add(Math.Round(pick, 3));
                }
            }

            if (grouped.Count == 0)
                return (0, 0, 0);

            int added = 0, updated = 0, lockedSkipped = 0;
            var existingMap = GetSkuWeightMap();
            var nowTicks = DateTime.Now.Ticks;

            _writeLock.Wait();
            try
            {
                using var conn = OpenConnection();
                using var tx = conn.BeginTransaction();
                using var upsertCmd = conn.CreateCommand();
                upsertCmd.Transaction = tx;
                upsertCmd.CommandText = @"
                    INSERT INTO sku_weight_standards (
                        ProductInfo, StandardWeightKg, SampleCount, MedianWeightKg, MinWeightKg, MaxWeightKg, IsLocked, UpdatedAt, Remark
                    ) VALUES (
                        @ProductInfo, @StandardWeightKg, @SampleCount, @MedianWeightKg, @MinWeightKg, @MaxWeightKg, @IsLocked, @UpdatedAt, @Remark
                    )
                    ON CONFLICT(ProductInfo) DO UPDATE SET
                        StandardWeightKg = CASE WHEN sku_weight_standards.IsLocked = 1 THEN sku_weight_standards.StandardWeightKg ELSE excluded.StandardWeightKg END,
                        SampleCount = excluded.SampleCount,
                        MedianWeightKg = excluded.MedianWeightKg,
                        MinWeightKg = excluded.MinWeightKg,
                        MaxWeightKg = excluded.MaxWeightKg,
                        UpdatedAt = excluded.UpdatedAt;";

                var pProd = upsertCmd.Parameters.Add("@ProductInfo", SqliteType.Text);
                var pStd = upsertCmd.Parameters.Add("@StandardWeightKg", SqliteType.Real);
                var pCnt = upsertCmd.Parameters.Add("@SampleCount", SqliteType.Integer);
                var pMed = upsertCmd.Parameters.Add("@MedianWeightKg", SqliteType.Real);
                var pMin = upsertCmd.Parameters.Add("@MinWeightKg", SqliteType.Real);
                var pMax = upsertCmd.Parameters.Add("@MaxWeightKg", SqliteType.Real);
                var pLock = upsertCmd.Parameters.Add("@IsLocked", SqliteType.Integer);
                var pUpd = upsertCmd.Parameters.Add("@UpdatedAt", SqliteType.Integer);
                var pRem = upsertCmd.Parameters.Add("@Remark", SqliteType.Text);

                foreach (var kv in grouped)
                {
                    var weights = kv.Value;
                    weights.Sort();
                    int n = weights.Count;
                    decimal median = n % 2 == 1
                        ? weights[n / 2]
                        : Math.Round((weights[n / 2 - 1] + weights[n / 2]) / 2m, 3);

                    bool exists = existingMap.TryGetValue(kv.Key, out var old);
                    bool isLocked = exists && old.IsLocked;

                    pProd.Value = kv.Key;
                    pStd.Value = (double)(isLocked ? old.StandardWeightKg : median);
                    pCnt.Value = n;
                    pMed.Value = (double)median;
                    pMin.Value = (double)weights[0];
                    pMax.Value = (double)weights[n - 1];
                    pLock.Value = isLocked ? 1 : 0;
                    pUpd.Value = nowTicks;
                    pRem.Value = exists ? (old.Remark ?? string.Empty) : "台账自动聚合";
                    upsertCmd.ExecuteNonQuery();

                    if (!exists) added++;
                    else if (isLocked) lockedSkipped++;
                    else updated++;
                }

                tx.Commit();
            }
            finally
            {
                _writeLock.Release();
            }

            return (added, updated, lockedSkipped);
        }

        #endregion

        #region 申诉核减争议追踪

        public (int Added, int Updated) UpsertDisputeRecords(IEnumerable<DisputeRecord> items)
        {
            if (items == null) return (0, 0);
            var list = items.Where(x => x != null && !string.IsNullOrWhiteSpace(x.TrackingId)).ToList();
            if (list.Count == 0) return (0, 0);

            int added = 0, updated = 0;
            var nowTicks = DateTime.Now.Ticks;

            _writeLock.Wait();
            try
            {
                using var conn = OpenConnection();
                using var tx = conn.BeginTransaction();

                // 读取已存在的 (TrackingId|Category) -> Status
                var existingKeys = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                using (var qCmd = conn.CreateCommand())
                {
                    qCmd.Transaction = tx;
                    qCmd.CommandText = "SELECT TrackingId, Category, Status FROM dispute_records;";
                    using var reader = qCmd.ExecuteReader();
                    while (reader.Read())
                    {
                        var key = $"{reader.GetString(0)}|{reader.GetString(1)}";
                        existingKeys[key] = reader.GetString(2);
                    }
                }

                using var cmd = conn.CreateCommand();
                cmd.Transaction = tx;
                cmd.CommandText = @"
                    INSERT INTO dispute_records (
                        TrackingId, EntityName, Province, City, ProductInfo, Category,
                        BillAmount, CalculatedAmount, ClaimAmount, ActualRecovered,
                        Evidence, Status, BillDate, CreatedAt, UpdatedAt, Remark
                    ) VALUES (
                        @TrackingId, @EntityName, @Province, @City, @ProductInfo, @Category,
                        @BillAmount, @CalculatedAmount, @ClaimAmount, @ActualRecovered,
                        @Evidence, @Status, @BillDate, @CreatedAt, @UpdatedAt, @Remark
                    )
                    ON CONFLICT(TrackingId, Category) DO UPDATE SET
                        EntityName = excluded.EntityName,
                        Province = excluded.Province,
                        City = excluded.City,
                        ProductInfo = excluded.ProductInfo,
                        BillAmount = excluded.BillAmount,
                        CalculatedAmount = excluded.CalculatedAmount,
                        ClaimAmount = excluded.ClaimAmount,
                        Evidence = excluded.Evidence,
                        BillDate = excluded.BillDate,
                        UpdatedAt = excluded.UpdatedAt
                    WHERE dispute_records.Status = 'Pending';";

                var pTrack = cmd.Parameters.Add("@TrackingId", SqliteType.Text);
                var pEnt = cmd.Parameters.Add("@EntityName", SqliteType.Text);
                var pProv = cmd.Parameters.Add("@Province", SqliteType.Text);
                var pCity = cmd.Parameters.Add("@City", SqliteType.Text);
                var pProd = cmd.Parameters.Add("@ProductInfo", SqliteType.Text);
                var pCat = cmd.Parameters.Add("@Category", SqliteType.Text);
                var pBill = cmd.Parameters.Add("@BillAmount", SqliteType.Real);
                var pCalc = cmd.Parameters.Add("@CalculatedAmount", SqliteType.Real);
                var pClaim = cmd.Parameters.Add("@ClaimAmount", SqliteType.Real);
                var pRec = cmd.Parameters.Add("@ActualRecovered", SqliteType.Real);
                var pEv = cmd.Parameters.Add("@Evidence", SqliteType.Text);
                var pStat = cmd.Parameters.Add("@Status", SqliteType.Text);
                var pBillDate = cmd.Parameters.Add("@BillDate", SqliteType.Integer);
                var pCreated = cmd.Parameters.Add("@CreatedAt", SqliteType.Integer);
                var pUpdated = cmd.Parameters.Add("@UpdatedAt", SqliteType.Integer);
                var pRemark = cmd.Parameters.Add("@Remark", SqliteType.Text);

                foreach (var item in list)
                {
                    var cat = string.IsNullOrWhiteSpace(item.Category) ? "资费多收" : item.Category.Trim();
                    var track = item.TrackingId.Trim();
                    var key = $"{track}|{cat}";

                    pTrack.Value = track;
                    pEnt.Value = item.EntityName ?? string.Empty;
                    pProv.Value = item.Province ?? string.Empty;
                    pCity.Value = item.City ?? string.Empty;
                    pProd.Value = item.ProductInfo ?? string.Empty;
                    pCat.Value = cat;
                    pBill.Value = (double)item.BillAmount;
                    pCalc.Value = (double)item.CalculatedAmount;
                    pClaim.Value = (double)item.ClaimAmount;
                    pRec.Value = (double)item.ActualRecovered;
                    pEv.Value = item.Evidence ?? string.Empty;
                    pStat.Value = string.IsNullOrWhiteSpace(item.Status) ? DisputeRecord.StatusPending : item.Status;
                    pBillDate.Value = item.BillDate.HasValue ? item.BillDate.Value.Ticks : DBNull.Value;
                    pCreated.Value = nowTicks;
                    pUpdated.Value = nowTicks;
                    pRemark.Value = item.Remark ?? string.Empty;

                    int rows = cmd.ExecuteNonQuery();
                    if (!existingKeys.ContainsKey(key))
                    {
                        added++;
                        existingKeys[key] = item.Status ?? DisputeRecord.StatusPending;
                    }
                    else if (rows > 0)
                    {
                        updated++;
                    }
                }

                tx.Commit();
            }
            finally
            {
                _writeLock.Release();
            }

            return (added, updated);
        }

        public List<DisputeRecord> QueryDisputeRecords(string statusFilter = null, string keyword = null)
        {
            var list = new List<DisputeRecord>();
            using var conn = OpenConnection();
            using var cmd = conn.CreateCommand();
            var sb = new StringBuilder(@"
                SELECT Id, TrackingId, EntityName, Province, City, ProductInfo, Category,
                       BillAmount, CalculatedAmount, ClaimAmount, ActualRecovered,
                       Evidence, Status, BillDate, CreatedAt, UpdatedAt, Remark
                FROM dispute_records WHERE 1=1 ");

            if (!string.IsNullOrWhiteSpace(statusFilter) && !string.Equals(statusFilter, "All", StringComparison.OrdinalIgnoreCase))
            {
                sb.Append(" AND Status = @st ");
                cmd.Parameters.AddWithValue("@st", statusFilter.Trim());
            }
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                sb.Append(" AND (TrackingId LIKE @kw OR EntityName LIKE @kw OR ProductInfo LIKE @kw OR Category LIKE @kw OR Evidence LIKE @kw) ");
                cmd.Parameters.AddWithValue("@kw", $"%{keyword.Trim()}%");
            }
            sb.Append(" ORDER BY CASE WHEN Status='Pending' THEN 0 ELSE 1 END, ClaimAmount DESC, Id DESC;");
            cmd.CommandText = sb.ToString();

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new DisputeRecord
                {
                    Id = reader.GetInt64(0),
                    TrackingId = reader.GetString(1),
                    EntityName = reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
                    Province = reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
                    City = reader.IsDBNull(4) ? string.Empty : reader.GetString(4),
                    ProductInfo = reader.IsDBNull(5) ? string.Empty : reader.GetString(5),
                    Category = reader.IsDBNull(6) ? string.Empty : reader.GetString(6),
                    BillAmount = Convert.ToDecimal(reader.GetValue(7)),
                    CalculatedAmount = Convert.ToDecimal(reader.GetValue(8)),
                    ClaimAmount = Convert.ToDecimal(reader.GetValue(9)),
                    ActualRecovered = Convert.ToDecimal(reader.GetValue(10)),
                    Evidence = reader.IsDBNull(11) ? string.Empty : reader.GetString(11),
                    Status = reader.IsDBNull(12) ? DisputeRecord.StatusPending : reader.GetString(12),
                    BillDate = ReadNullableDateTime(reader, 13),
                    CreatedAt = ReadNullableDateTime(reader, 14) ?? DateTime.Now,
                    UpdatedAt = ReadNullableDateTime(reader, 15) ?? DateTime.Now,
                    Remark = reader.IsDBNull(16) ? string.Empty : reader.GetString(16)
                });
            }
            return list;
        }

        public int UpdateDisputeStatus(IEnumerable<long> ids, string status, decimal? actualRecovered = null, string remark = null)
        {
            var idList = ids?.Distinct().ToList();
            if (idList == null || idList.Count == 0) return 0;

            var nowTicks = DateTime.Now.Ticks;
            _writeLock.Wait();
            try
            {
                using var conn = OpenConnection();
                using var tx = conn.BeginTransaction();
                using var cmd = conn.CreateCommand();
                cmd.Transaction = tx;

                if (status == DisputeRecord.StatusRecovered && actualRecovered.HasValue)
                {
                    cmd.CommandText = "UPDATE dispute_records SET Status = @st, ActualRecovered = @rec, Remark = COALESCE(@rem, Remark), UpdatedAt = @upd WHERE Id = @id;";
                    cmd.Parameters.AddWithValue("@rec", (double)actualRecovered.Value);
                }
                else if (status == DisputeRecord.StatusRecovered)
                {
                    cmd.CommandText = "UPDATE dispute_records SET Status = @st, ActualRecovered = ClaimAmount, Remark = COALESCE(@rem, Remark), UpdatedAt = @upd WHERE Id = @id;";
                }
                else
                {
                    cmd.CommandText = "UPDATE dispute_records SET Status = @st, ActualRecovered = 0, Remark = COALESCE(@rem, Remark), UpdatedAt = @upd WHERE Id = @id;";
                }

                cmd.Parameters.AddWithValue("@st", status);
                cmd.Parameters.AddWithValue("@rem", string.IsNullOrWhiteSpace(remark) ? DBNull.Value : remark.Trim());
                cmd.Parameters.AddWithValue("@upd", nowTicks);
                var pId = cmd.Parameters.Add("@id", SqliteType.Integer);

                int updated = 0;
                foreach (var id in idList)
                {
                    pId.Value = id;
                    updated += cmd.ExecuteNonQuery();
                }
                tx.Commit();
                return updated;
            }
            finally
            {
                _writeLock.Release();
            }
        }

        public int DeleteDisputeRecords(IEnumerable<long> ids)
        {
            var idList = ids?.Distinct().ToList();
            if (idList == null || idList.Count == 0) return 0;

            _writeLock.Wait();
            try
            {
                using var conn = OpenConnection();
                using var tx = conn.BeginTransaction();
                using var cmd = conn.CreateCommand();
                cmd.Transaction = tx;
                cmd.CommandText = "DELETE FROM dispute_records WHERE Id = @id;";
                var pId = cmd.Parameters.Add("@id", SqliteType.Integer);
                int deleted = 0;
                foreach (var id in idList)
                {
                    pId.Value = id;
                    deleted += cmd.ExecuteNonQuery();
                }
                tx.Commit();
                return deleted;
            }
            finally
            {
                _writeLock.Release();
            }
        }

        public DisputeSummary GetDisputeSummary()
        {
            var summary = new DisputeSummary();
            using var conn = OpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                SELECT Status, COUNT(1), COALESCE(SUM(ClaimAmount), 0), COALESCE(SUM(ActualRecovered), 0)
                FROM dispute_records
                GROUP BY Status;";
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                var st = reader.IsDBNull(0) ? DisputeRecord.StatusPending : reader.GetString(0);
                int cnt = reader.GetInt32(1);
                decimal claim = Convert.ToDecimal(reader.GetValue(2));
                decimal rec = Convert.ToDecimal(reader.GetValue(3));

                summary.TotalCount += cnt;
                summary.TotalClaimAmount += claim;
                summary.TotalRecoveredAmount += rec;

                if (st == DisputeRecord.StatusRecovered) summary.RecoveredCount += cnt;
                else if (st == DisputeRecord.StatusRejected) summary.RejectedCount += cnt;
                else
                {
                    summary.PendingCount += cnt;
                    summary.PendingClaimAmount += claim;
                }
            }
            return summary;
        }

        #endregion

        #region 经营看板与模拟测算查询

        public (
            List<MonthlyTrendStat> Monthly,
            List<DimensionAnalyticsStat> Companies,
            List<DimensionAnalyticsStat> Provinces,
            List<DimensionAnalyticsStat> TopCostSkus) GetAnalyticsSnapshot(int recentMonths = 12)
        {
            var monthMap = new Dictionary<string, MonthlyTrendStat>(StringComparer.Ordinal);
            var companyMap = new Dictionary<string, DimensionAnalyticsStat>(StringComparer.OrdinalIgnoreCase);
            var provinceMap = new Dictionary<string, DimensionAnalyticsStat>(StringComparer.OrdinalIgnoreCase);
            var skuMap = new Dictionary<string, DimensionAnalyticsStat>(StringComparer.OrdinalIgnoreCase);

            DateTime? cutoff = recentMonths > 0
                ? new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1).AddMonths(-(recentMonths - 1))
                : null;

            using var conn = OpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                SELECT CreateTime, ExpressCompany, BranchName, ToProvince, ProductInfo, ChargeableAmount, CalculatedFee
                FROM express_info;";
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                var dt = ReadNullableDateTime(reader, 0);
                if (cutoff.HasValue && (!dt.HasValue || dt.Value < cutoff.Value))
                    continue;

                var ym = dt.HasValue ? dt.Value.ToString("yyyy-MM") : "未知日期";
                var comp = reader.IsDBNull(1) ? string.Empty : reader.GetString(1).Trim();
                if (string.IsNullOrEmpty(comp))
                    comp = reader.IsDBNull(2) ? string.Empty : reader.GetString(2).Trim();
                if (string.IsNullOrEmpty(comp)) comp = "未标注快递";

                var prov = reader.IsDBNull(3) ? string.Empty : reader.GetString(3).Trim();
                if (string.IsNullOrEmpty(prov)) prov = "未知省份";

                var prod = reader.IsDBNull(4) ? string.Empty : reader.GetString(4).Trim();
                decimal bill = reader.IsDBNull(5) ? 0m : Convert.ToDecimal(reader.GetValue(5));
                decimal calc = reader.IsDBNull(6) ? 0m : Convert.ToDecimal(reader.GetValue(6));
                bool isOver = bill > 0m && calc > 0m && bill - calc > 0.01m;
                decimal over = isOver ? bill - calc : 0m;

                if (!monthMap.TryGetValue(ym, out var m))
                {
                    m = new MonthlyTrendStat { YearMonth = ym };
                    monthMap[ym] = m;
                }
                m.OrderCount++;
                m.TotalBillAmount += bill;
                m.TotalCalculatedAmount += calc;
                if (isOver) { m.OverchargeCount++; m.OverchargeAmount += over; }

                AccumulateDimension(companyMap, comp, bill, isOver, over);
                AccumulateDimension(provinceMap, prov, bill, isOver, over);
                if (!string.IsNullOrEmpty(prod) && bill > 0m)
                    AccumulateDimension(skuMap, prod, bill, isOver, over);
            }

            var monthly = monthMap.Values.Where(x => x.YearMonth != "未知日期")
                .OrderBy(x => x.YearMonth)
                .ToList();
            if (recentMonths > 0 && monthly.Count > recentMonths)
                monthly = monthly.Skip(monthly.Count - recentMonths).ToList();

            var companies = companyMap.Values
                .OrderByDescending(x => x.OrderCount)
                .ThenByDescending(x => x.TotalBillAmount)
                .Take(20)
                .ToList();

            var provinces = provinceMap.Values
                .OrderByDescending(x => x.OrderCount)
                .ThenByDescending(x => x.TotalBillAmount)
                .Take(10)
                .ToList();

            var skus = skuMap.Values
                .Where(x => x.OrderCount >= 2)
                .OrderByDescending(x => x.AvgUnitPrice)
                .ThenByDescending(x => x.OrderCount)
                .Take(15)
                .ToList();

            return (monthly, companies, provinces, skus);
        }

        private static void AccumulateDimension(
            Dictionary<string, DimensionAnalyticsStat> map,
            string key,
            decimal billAmount,
            bool isOvercharge,
            decimal overchargeAmount)
        {
            if (!map.TryGetValue(key, out var item))
            {
                item = new DimensionAnalyticsStat { Name = key };
                map[key] = item;
            }
            item.OrderCount++;
            item.TotalBillAmount += billAmount;
            if (isOvercharge)
            {
                item.OverchargeCount++;
                item.OverchargeAmount += overchargeAmount;
            }
        }

        public List<string> GetAvailableMonths()
        {
            var set = new HashSet<string>(StringComparer.Ordinal);
            using var conn = OpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT DISTINCT CreateTime FROM express_info WHERE CreateTime IS NOT NULL;";
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                var dt = ReadNullableDateTime(reader, 0);
                if (dt.HasValue)
                    set.Add(dt.Value.ToString("yyyy-MM"));
            }
            return set.OrderByDescending(x => x).ToList();
        }

        public List<ExpressInfo> GetLedgerRecordsForSimulation(string yearMonth = null, int maxRows = 50000)
        {
            var list = new List<ExpressInfo>();
            using var conn = OpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                SELECT ExpressNumId, ToProvince, ToCity, Weight, ChargeableWeight, ChargeableAmount, CreateTime
                FROM express_info
                WHERE (ToProvince IS NOT NULL AND TRIM(ToProvince) <> '')
                  AND (Weight > 0 OR ChargeableWeight > 0);";
            using var reader = cmd.ExecuteReader();
            while (reader.Read() && list.Count < maxRows)
            {
                var dt = ReadNullableDateTime(reader, 6);
                if (!string.IsNullOrWhiteSpace(yearMonth) && yearMonth != "全部月份")
                {
                    if (!dt.HasValue || dt.Value.ToString("yyyy-MM") != yearMonth)
                        continue;
                }

                list.Add(new ExpressInfo
                {
                    ExpressNumId = reader.GetString(0),
                    ToProvince = reader.IsDBNull(1) ? string.Empty : reader.GetString(1),
                    ToCity = reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
                    Weight = reader.IsDBNull(3) ? 0m : Convert.ToDecimal(reader.GetValue(3)),
                    ChargeableWeight = reader.IsDBNull(4) ? 0m : Convert.ToDecimal(reader.GetValue(4)),
                    ChargeableAmount = reader.IsDBNull(5) ? 0m : Convert.ToDecimal(reader.GetValue(5)),
                    CreateTime = dt
                });
            }
            return list;
        }

        #endregion

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            try
            {
                using var conn = new SqliteConnection(_connectionString);
                SqliteConnection.ClearPool(conn);
            }
            catch
            {
                // ignore
            }

            _writeLock.Dispose();
        }
    }
}
