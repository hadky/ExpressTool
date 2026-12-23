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
