using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;
using SQLite;

namespace ExpressTools
{
    /// <summary>
    /// 快递信息数据库管理类（同步版本）
    /// </summary>
    public class ExpressDatabase
    {
        private readonly SQLiteConnection _database;

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="dbPath">数据库文件路径</param>
        public ExpressDatabase(string dbPath)
        {
            // 创建数据库连接
            _database = new SQLiteConnection(dbPath);

            // 创建数据表（如果不存在）
            _database.CreateTable<ExpressInfo>();

            // 创建索引
            CreateIndexes();
        }

        /// <summary>
        /// 创建数据库索引
        /// </summary>
        private void CreateIndexes()
        {
            // 省份索引（用于按省份查询）
            _database.CreateIndex("express_info", "ToProvince");

            // 快递公司索引（用于按快递公司统计）
            _database.CreateIndex("express_info", "ExpressCompany");

            // 状态索引（用于按状态查询）
            _database.CreateIndex("express_info", "Status");
        }

        // ==================== 基本CRUD操作 ====================

        /// <summary>
        /// 添加快递信息
        /// </summary>
        /// <param name="info">快递信息对象</param>
        /// <returns>添加成功的记录数</returns>
        public int AddExpressInfo(ExpressInfo info)
        {
            // 设置更新时间
            info.UpdateTime = DateTime.Now;
            return _database.Insert(info);
        }

        /// <summary>
        /// 更新信息
        /// </summary>
        /// <param name="info">快递信息对象</param>
        /// <returns>更新成功的记录数</returns>
        public int UpdateExpressInfo(ExpressInfo info)
        {
            // 设置更新时间
            info.UpdateTime = DateTime.Now;
            return _database.Update(info); }


        /// <summary>
        /// 只更新存在的值,空的不更新,单号必需传过来
        /// </summary>
        /// <param name="newData"></param>
        /// <summary>
        /// 只更新存在的值，空值或默认值不更新（单号必须传过来）
        /// </summary>
        /// <param name="newData">包含更新数据的新对象</param>
        public void UpdateExistingInfo(ExpressInfo newData)
        {
            if (string.IsNullOrEmpty(newData.ExpressNumId))
                throw new ArgumentException("快递单号不能为空");

            var existing = GetExpressInfo(newData.ExpressNumId);
            if (existing == null)
                throw new KeyNotFoundException($"找不到单号为 {newData.ExpressNumId} 的快递记录");

            // 字符串类型字段（非空更新）
            if (!string.IsNullOrEmpty(newData.ExpressCompany))
                existing.ExpressCompany = newData.ExpressCompany;

            if (!string.IsNullOrEmpty(newData.From))
                existing.From = newData.From;

            if (!string.IsNullOrEmpty(newData.Status))
                existing.Status = newData.Status;

            if (!string.IsNullOrEmpty(newData.OrderStatus))
                existing.OrderStatus = newData.OrderStatus;

            if (!string.IsNullOrEmpty(newData.ProductInfo))  // 新增产品类型
                existing.ProductInfo = newData.ProductInfo;

            if (!string.IsNullOrEmpty(newData.BranchName))   // 新增网点名称
                existing.BranchName = newData.BranchName;

            if (!string.IsNullOrEmpty(newData.ToProvince))
                existing.ToProvince = newData.ToProvince;

            if (!string.IsNullOrEmpty(newData.ToCity))
                existing.ToCity = newData.ToCity;

            if (!string.IsNullOrEmpty(newData.ToAddress))
                existing.ToAddress = newData.ToAddress;

            // 数值类型字段（大于0更新）
            if (newData.Weight > 0)
                existing.Weight = newData.Weight;

            if (newData.VolumetricWeight > 0)
                existing.VolumetricWeight = newData.VolumetricWeight;

            if (newData.ChargeableWeight > 0)  // 新增计费重量
                existing.ChargeableWeight = newData.ChargeableWeight;

            if (newData.ChargeableAmount > 0)  // 新增账单金额
                existing.ChargeableAmount = newData.ChargeableAmount;

            if (newData.CalculatedFee > 0)     // 新增核对金额
                existing.CalculatedFee = newData.CalculatedFee;

            // 特殊类型字段
            if (newData.DeliveryTime.HasValue)  // 送达时间
                existing.DeliveryTime = newData.DeliveryTime;

            // 特殊类型字段
            if (newData.CreateTime.HasValue)  // 揽收时间 
                existing.CreateTime = newData.CreateTime;

             
            

            // 必须更新的字段
            existing.UpdateTime = DateTime.Now;

            _database.Update(existing);
        }

        /// <summary>
        /// 删除快递信息
        /// </summary>
        /// <param name="expressNumId">快递单号</param>
        /// <returns>删除成功的记录数</returns>
        public int DeleteExpressInfo(string expressNumId)
        {
            return _database.Delete<ExpressInfo>(expressNumId);
        }

        /// <summary>
        /// 删除所有快递信息（危险操作）
        /// </summary>
        /// <returns>删除的记录数</returns>
        public int DeleteAllExpressInfos()
        {
            return _database.DeleteAll<ExpressInfo>();
        }

        /// <summary>
        /// 异步删除所有快递信息
        /// </summary>
        public async Task<int> DeleteAllExpressInfosAsync()
        {
            return await Task.Run(() => _database.DeleteAll<ExpressInfo>());
        }

        /// <summary>
        /// 根据快递单号查询
        /// </summary>
        /// <param name="expressNumId">快递单号</param>
        /// <returns>快递信息对象</returns>
        public ExpressInfo GetExpressInfo(string expressNumId)
        {
            return _database.Find<ExpressInfo>(expressNumId);
        }

        /// <summary>
        /// 获取所有快递信息
        /// </summary>
        /// <returns>快递信息列表</returns>
        public List<ExpressInfo> GetAllExpressInfos()
        {
            return _database.Table<ExpressInfo>().ToList();
        }

        // ==================== 扩展查询功能 ====================

        /// <summary>
        /// 按快递公司查询
        /// </summary>
        /// <param name="company">快递公司名称</param>
        /// <returns>该公司的所有快递信息</returns>
        public List<ExpressInfo> GetByCompany(string company)
        {
            return _database.Table<ExpressInfo>()
                .Where(x => x.ExpressCompany == company)
                .ToList();
        }

        /// <summary>
        /// 按省份查询
        /// </summary>
        /// <param name="province">省份名称</param>
        /// <returns>发往该省份的所有快递信息</returns>
        public List<ExpressInfo> GetByProvince(string province)
        {
            return _database.Table<ExpressInfo>()
                .Where(x => x.ToProvince == province)
                .ToList();
        }



        /// <summary>
        /// 获取相同产品账单信息
        /// </summary>
        /// <param name="productInfo"></param>
        /// <returns></returns>
        public List<ExpressInfo> GetByProductInfo(string productInfo)
        {
            return _database.Table<ExpressInfo>()
                .Where(x => x.ProductInfo == productInfo && x.ChargeableWeight>0)
                .ToList();
        }


        /// <summary>
        /// 按状态查询
        /// </summary>
        /// <param name="status">状态名称</param>
        /// <returns>该状态的所有快递信息</returns>
        public List<ExpressInfo> GetByStatus(string status)
        {
            return _database.Table<ExpressInfo>()
                .Where(x => x.Status == status)
                .ToList();
        }

        /// <summary>
        /// 查询指定日期范围内的快递信息
        /// </summary>
        /// <param name="startDate">开始日期</param>
        /// <param name="endDate">结束日期</param>
        /// <returns>日期范围内的快递信息</returns>
        public List<ExpressInfo> GetByDateRange(DateTime startDate, DateTime endDate)
        {
            return _database.Table<ExpressInfo>()
                .Where(x => x.CreateTime >= startDate && x.CreateTime <= endDate)
                .ToList();
        }


         

            // ==================== 统计功能 ====================

            /// <summary>
            /// 获取快递总数
            /// </summary>
            /// <returns>快递总数</returns>
            public int GetTotalCount()
        {
            return _database.Table<ExpressInfo>().Count();
        }

        /// <summary>
        /// 按快递公司统计数量
        /// </summary>
        /// <returns>公司名称和对应的快递数量</returns>
        public Dictionary<string, int> GetCountByCompany()
        {
            return _database.Table<ExpressInfo>()
                .GroupBy(x => x.ExpressCompany)
                .ToDictionary(g => g.Key, g => g.Count());
        }

        /// <summary>
        /// 按省份统计数量
        /// </summary>
        /// <returns>省份名称和对应的快递数量</returns>
        public Dictionary<string, int> GetCountByProvince()
        {
            return _database.Table<ExpressInfo>()
                .GroupBy(x => x.ToProvince)
                .ToDictionary(g => g.Key, g => g.Count());
        }

        /// <summary>
        /// 计算总运费
        /// </summary>
        /// <returns>所有快递的总运费</returns>
        public decimal GetTotalChargeableAmount()
        {
            return _database.Table<ExpressInfo>().Sum(x => x.ChargeableAmount);
        }

        /// <summary>
        /// 按快递公司计算总运费
        /// </summary>
        /// <returns>公司名称和对应的总运费</returns>
        public Dictionary<string, decimal> GetChargeableAmountByCompany()
        {
            return _database.Table<ExpressInfo>()
                .GroupBy(x => x.ExpressCompany)
                .ToDictionary(g => g.Key, g => g.Sum(x => x.ChargeableAmount));
        }

        // ==================== 批量操作 ====================

        /// <summary>
        /// 批量添加快递信息
        /// </summary>
        /// <param name="infos">快递信息列表</param>
        /// <returns>添加成功的记录数</returns>
        public int AddExpressInfos(List<ExpressInfo> infos)
        {
            int count = 0;
            _database.RunInTransaction(() =>
            {
                foreach (var info in infos)
                {
                    info.UpdateTime = DateTime.Now;
                    count += _database.Insert(info);
                }
            });
            return count;
        }

        /// <summary>
        /// 批量更新快递信息
        /// </summary>
        /// <param name="infos">快递信息列表</param>
        /// <returns>更新成功的记录数</returns>
        public int UpdateExpressInfos(List<ExpressInfo> infos)
        {
            int count = 0;
            _database.RunInTransaction(() =>
            {
                foreach (var info in infos)
                {
                    info.UpdateTime = DateTime.Now;
                    count += _database.Update(info);
                }
            });
            return count;
        }

        /// <summary>
        /// 批量删除快递信息
        /// </summary>
        /// <param name="expressNumIds">快递单号列表</param>
        /// <returns>删除成功的记录数</returns>
        public int DeleteExpressInfos(List<string> expressNumIds)
        {
            int count = 0;
            _database.RunInTransaction(() =>
            {
                foreach (var id in expressNumIds)
                {
                    count += _database.Delete<ExpressInfo>(id);
                }
            });
            return count;
        }

        // ==================== 分页查询功能 ====================

        /// <summary>
        /// 分页查询所有快递信息
        /// </summary>
        /// <param name="page">页码（从1开始）</param>
        /// <param name="pageSize">每页记录数</param>
        /// <returns>分页数据列表</returns>
        public List<ExpressInfo> GetPagedExpressInfos(int page, int pageSize)
        {
            return _database.Table<ExpressInfo>()
                .OrderBy(x => x.CreateTime)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();
        }

        /// <summary>
        /// 按快递公司分页查询
        /// </summary>
        public List<ExpressInfo> GetPagedByCompany(string company, int page, int pageSize)
        {
            return _database.Table<ExpressInfo>()
                .Where(x => x.ExpressCompany == company)
                .OrderBy(x => x.CreateTime)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();
        }

        /// <summary>
        /// 按省份分页查询
        /// </summary>
        public List<ExpressInfo> GetPagedByProvince(string province, int page, int pageSize)
        {
            return _database.Table<ExpressInfo>()
                .Where(x => x.ToProvince == province)
                .OrderBy(x => x.CreateTime)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();
        }

        /// <summary>
        /// 按状态分页查询
        /// </summary>
        public List<ExpressInfo> GetPagedByStatus(string status, int page, int pageSize)
        {
            return _database.Table<ExpressInfo>()
                .Where(x => x.Status == status)
                .OrderBy(x => x.CreateTime)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();
        }

        /// <summary>
        /// 按日期范围分页查询
        /// </summary>
        public List<ExpressInfo> GetPagedByDateRange(DateTime startDate, DateTime endDate, int page, int pageSize)
        {
            return _database.Table<ExpressInfo>()
                .Where(x => x.CreateTime >= startDate && x.CreateTime <= endDate)
                .OrderBy(x => x.CreateTime)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();
        }


        // ==================== 异步操作支持 ====================

        /// <summary>
        /// 异步分页查询所有快递信息
        /// </summary>
        public async Task<List<ExpressInfo>> GetPagedExpressInfosAsync(int page, int pageSize)
        {
            return await Task.Run(() =>
                _database.Table<ExpressInfo>()
                    .OrderBy(x => x.CreateTime)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToList());
        }

        /// <summary>
        /// 异步获取总记录数
        /// </summary>
        public async Task<int> GetTotalCountAsync()
        {
            return await Task.Run(() => _database.Table<ExpressInfo>().Count());
        }

        /// <summary>
        /// 异步按条件获取记录数
        /// </summary>
        public async Task<int> GetCountByConditionAsync(Expression<Func<ExpressInfo, bool>> predicate)
        {
            return await Task.Run(() => _database.Table<ExpressInfo>().Where(predicate).Count());
        }
        // ==================== 排序查询支持 ====================


        public async Task<List<ExpressInfo>> GetSortedPagedExpressInfosAsync(
    int page,
    int pageSize,
    string sortColumn,
    bool ascending,
    Expression<Func<ExpressInfo, bool>> predicate)
        {
            return await Task.Run(() =>
            {
                var query = predicate == null
                    ? _database.Table<ExpressInfo>()
                    : _database.Table<ExpressInfo>().Where(predicate);

                // 必须添加排序规则！
                query = sortColumn switch
                {
                    "CreateTime" => ascending ? query.OrderBy(x => x.CreateTime) : query.OrderByDescending(x => x.CreateTime),
                    "ExpressNumId" => ascending ? query.OrderBy(x => x.ExpressNumId) : query.OrderByDescending(x => x.ExpressNumId),
                    "ExpressCompany" => ascending ? query.OrderBy(x => x.ExpressCompany) : query.OrderByDescending(x => x.ExpressCompany),
                    "From" => ascending ? query.OrderBy(x => x.From) : query.OrderByDescending(x => x.From),
                    "BranchName" => ascending ? query.OrderBy(x => x.BranchName) : query.OrderByDescending(x => x.BranchName),
                    "ToProvince" => ascending ? query.OrderBy(x => x.ToProvince) : query.OrderByDescending(x => x.ToProvince),
                    "ToCity" => ascending ? query.OrderBy(x => x.ToCity) : query.OrderByDescending(x => x.ToCity),
                    "ToAddress" => ascending ? query.OrderBy(x => x.ToAddress) : query.OrderByDescending(x => x.ToAddress),
                    "ProductInfo" => ascending ? query.OrderBy(x => x.ProductInfo) : query.OrderByDescending(x => x.ProductInfo),
                    "Status" => ascending ? query.OrderBy(x => x.Status) : query.OrderByDescending(x => x.Status),
                    "OrderStatus" => ascending ? query.OrderBy(x => x.OrderStatus) : query.OrderByDescending(x => x.OrderStatus),
                    "Weight" => ascending ? query.OrderBy(x => x.Weight) : query.OrderByDescending(x => x.Weight),
                    "VolumetricWeight" => ascending ? query.OrderBy(x => x.VolumetricWeight) : query.OrderByDescending(x => x.VolumetricWeight),
                    "ChargeableWeight" => ascending ? query.OrderBy(x => x.ChargeableWeight) : query.OrderByDescending(x => x.ChargeableWeight),
                    "ChargeableAmount" => ascending ? query.OrderBy(x => x.ChargeableAmount) : query.OrderByDescending(x => x.ChargeableAmount),
                    "CalculatedFee" => ascending ? query.OrderBy(x => x.CalculatedFee) : query.OrderByDescending(x => x.CalculatedFee),
                    "DeliveryTime" => ascending ? query.OrderBy(x => x.DeliveryTime) : query.OrderByDescending(x => x.DeliveryTime),
                    _ => query.OrderBy(x => x.CreateTime) // 默认排序
                };

                return query
                    .Skip((page - 1) * pageSize) // 注意：page从1开始
                    .Take(pageSize)
                    .ToList();
            });
        }


        public async Task<int> GetCountAsync(Expression<Func<ExpressInfo, bool>> predicate = null)
        {
            return await Task.Run(() =>
            {
                return predicate == null
                    ? _database.Table<ExpressInfo>().Count()
                    : _database.Table<ExpressInfo>().Where(predicate).Count();
            });
        }
    }
}