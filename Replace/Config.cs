using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ExpressTools.helper;

namespace ExpressTools
{
    public enum AppUsageRole
    {
        /// <summary>
        /// 客户核对端：面向发货企业/客户，核对快递公司账单与多快递比价
        /// </summary>
        CustomerAudit = 0,

        /// <summary>
        /// 网点结算端：面向快递网点/承包区，按客户报价表批量算价与维护客户价目表
        /// </summary>
        BranchBilling = 1
    }

    public static class Config
    {
        public const string DefaultRateFileName = "运费设置.xlsx";

        public static string ConfigFilePath { get; set; } = Path.Combine(AppContext.BaseDirectory, "config.ini");

        // ===== 应用偏好设置（持久化在 config.ini 的 [AppSettings] 段） =====
        public static AppUsageRole UsageRole { get; set; } = AppUsageRole.CustomerAudit;
        public static string RateFilePath { get; set; } = DefaultRateFileName;
        public static string DatabasePath { get; set; } = @"data\express.db";
        public static string LastBillFolder { get; set; } = string.Empty;
        public static string DefaultProvince { get; set; } = "广东";
        public static string DefaultCity { get; set; } = "广州";
        public static bool DefaultIsBranchMode
        {
            get => UsageRole == AppUsageRole.BranchBilling;
            set => UsageRole = value ? AppUsageRole.BranchBilling : AppUsageRole.CustomerAudit;
        }
        public static bool AutoBackupBeforeReconcile { get; set; } = true;
        public static bool AutoCheckUpdate { get; set; } = true;
        public static string UpdateUrl { get; set; } = AppUpdateChecker.DefaultUpdateUrl;
        public static string ActiveWorkspaceName { get; set; } = "默认账套";
        public static bool AutoBackupDbOnStartup { get; set; } = true;
        public static int AutoBackupKeepCount { get; set; } = 7;
        public static string BranchCostCompanyName { get; set; } = string.Empty;

        // ===== 大件与偏远附加费智能识别（持久化在 config.ini 的 [SurchargeRules] 段） =====
        public static bool EnableSurchargeAudit { get; set; } = true;
        public static List<string> RemoteAreaKeywords { get; set; } = new() { "新疆", "西藏", "青海", "海南", "内蒙古", "宁夏", "偏远", "村", "镇", "乡", "岛" };
        public static decimal OversizeSingleSideCm { get; set; } = 120m;
        public static decimal OverweightThresholdKg { get; set; } = 30m;
        public static decimal RemoteAreaExtraFee { get; set; } = 5m;
        public static decimal OversizeExtraFee { get; set; } = 10m;

        // ===== 内部对账与低密度核算微调参数（持久化在 config.ini 的 [ReconcileParams] 段） =====
        public static bool EnableLowDenseWeightCheck { get; set; } = true;
        public static bool OnlyFlagOvercharge { get; set; } = true;
        public static bool GenerateExcelSummarySheet { get; set; } = true;
        public static decimal WeightDiffThresholdKg { get; set; } = 0.10m;
        public static decimal LowDenseMinRatio { get; set; } = 0.10m;
        public static int LowDenseMinSampleCount { get; set; } = 3;
        public static int LowDenseExcludeMonthEndDays { get; set; } = 3;
        public static decimal GramToKgThreshold { get; set; } = 100m;
        public static List<string> SkipSheetKeywords { get; set; } = new() { "拦截", "批货", "退改件", "追责", "退改", "退货" };

        // 根据工作表类型判断字段
        public static Dictionary<string, List<string>> SheetTypeSignatures { get; set; } = new();

        // 根据工作表类型更新的数据字段
        public static Dictionary<string, List<string>> UpdateFieldsByType { get; set; } = new();

        // 列别名映射（用于导入内部单号台账）
        public static Dictionary<string, List<string>> ColumnAliases { get; set; } = new();

        /// <summary>
        /// 字段配置类，用于描述对账账单表头字段的属性和别名等信息
        /// </summary>
        public class FieldConfig
        {
            public string FieldName { get; set; }
            public string DisplayName { get; set; }
            public List<string> Aliases { get; set; } = new();
            public bool IsRequired { get; set; }
            public bool IsWeight { get; set; }
        }

        public static List<FieldConfig> FieldConfigs { get; set; } = new();

        public static string GetResolvedRateFilePath()
        {
            var raw = string.IsNullOrWhiteSpace(RateFilePath) ? DefaultRateFileName : RateFilePath.Trim();
            return Path.IsPathRooted(raw) ? raw : Path.Combine(AppContext.BaseDirectory, raw);
        }

        public static string GetResolvedDatabasePath()
        {
            var raw = string.IsNullOrWhiteSpace(DatabasePath) ? @"data\express.db" : DatabasePath.Trim();
            return Path.IsPathRooted(raw) ? raw : Path.Combine(AppContext.BaseDirectory, raw);
        }

        public static string GetFieldDisplayName(string fieldName) => fieldName switch
        {
            "ExpressNumId" => "快递单号",
            "BranchName" => "网点/快递公司",
            "CustomerName" => "订单客户(网点模式)",
            "ToProvince" => "目的省份",
            "ToCity" => "目的城市",
            "VolumetricWeight" => "体积重量",
            "ActualWeight" => "中心称重",
            "Weight" => "计费/结算重量",
            "Amount" => "账单运费金额",
            "CreateTime" => "账单/发货日期",
            "Lengthwidthandheight" => "包裹长宽高",
            _ => fieldName
        };

        /// <summary>
        /// 内部单号台账智能导入可选的目标字段顺序
        /// </summary>
        public static readonly IReadOnlyList<string> ImportableFieldKeys = new[]
        {
            "ExpressNumId",
            "ExpressCompany",
            "BranchName",
            "From",
            "ProductInfo",
            "ProductSpec",
            "ToProvince",
            "ToCity",
            "ToAddress",
            "Weight",
            "ChargeableWeight",
            "VolumetricWeight",
            "CenterWeight",
            "ChargeableAmount",
            "CalculatedFee",
            "CreateTime",
            "DeliveryTime",
            "Status",
            "OrderStatus",
            "Lengthwidthandheight"
        };

        public static string GetImportFieldDisplayName(string fieldName) => fieldName switch
        {
            "" or null => "（忽略此列）",
            "ExpressNumId" => "快递单号（必填）",
            "ExpressCompany" => "快递公司",
            "BranchName" => "网点/承运商",
            "From" => "发件人/店铺/仓库",
            "ProductInfo" => "商品信息/货品摘要",
            "ProductSpec" => "商品规格（合并到商品信息）",
            "ToProvince" => "目的省份",
            "ToCity" => "目的城市",
            "ToAddress" => "详细收货地址",
            "Weight" => "出库/实称重量",
            "ChargeableWeight" => "计费/结算重量",
            "VolumetricWeight" => "体积重/抛重",
            "CenterWeight" => "中心称重",
            "ChargeableAmount" => "账单/实付运费",
            "CalculatedFee" => "核对金额",
            "CreateTime" => "发货/出库/账单时间",
            "DeliveryTime" => "签收/送达时间",
            "Status" => "物流状态",
            "OrderStatus" => "订单/售后状态",
            "Lengthwidthandheight" => "包裹长宽高",
            _ => fieldName
        };

        public static void LoadOrCreateDefault(string path)
        {
            ConfigFilePath = path;
            ApplyDefaults();
            if (File.Exists(path))
            {
                LoadFromIni(path);
            }
            else
            {
                SaveToIni(path);
            }
        }

        public static void Save()
        {
            SaveToIni(ConfigFilePath);
        }

        public static void ResetToDefaults(bool saveImmediately = true)
        {
            ApplyDefaults();
            if (saveImmediately && !string.IsNullOrWhiteSpace(ConfigFilePath))
            {
                SaveToIni(ConfigFilePath);
            }
        }

        public static void ApplyDefaults()
        {
            UsageRole = AppUsageRole.CustomerAudit;
            RateFilePath = DefaultRateFileName;
            DatabasePath = @"data\express.db";
            LastBillFolder = string.Empty;
            DefaultProvince = "广东";
            DefaultCity = "广州";
            AutoBackupBeforeReconcile = true;
            AutoCheckUpdate = true;
            UpdateUrl = AppUpdateChecker.DefaultUpdateUrl;
            ActiveWorkspaceName = "默认账套";
            AutoBackupDbOnStartup = true;
            AutoBackupKeepCount = 7;
            BranchCostCompanyName = string.Empty;

            EnableSurchargeAudit = true;
            RemoteAreaKeywords = new List<string> { "新疆", "西藏", "青海", "海南", "内蒙古", "宁夏", "偏远", "村", "镇", "乡", "岛" };
            OversizeSingleSideCm = 120m;
            OverweightThresholdKg = 30m;
            RemoteAreaExtraFee = 5m;
            OversizeExtraFee = 10m;

            EnableLowDenseWeightCheck = true;
            OnlyFlagOvercharge = true;
            GenerateExcelSummarySheet = true;
            WeightDiffThresholdKg = 0.10m;
            LowDenseMinRatio = 0.10m;
            LowDenseMinSampleCount = 3;
            LowDenseExcludeMonthEndDays = 3;
            GramToKgThreshold = 100m;
            SkipSheetKeywords = new List<string> { "拦截", "批货", "退改件", "追责", "退改", "退货" };

            SheetTypeSignatures = new Dictionary<string, List<string>>
            {
                ["Bill"] = new() { "运费结算", "应收金额", "结算重量", "面单网点", "所属网点", "营销公司" },
                ["Query"] = new() { "物流状态", "当前状态", "最新时间", "最新至今", "时效" },
                ["Outbound"] = new() { "出库日期", "商品信息" }
            };

            UpdateFieldsByType = new Dictionary<string, List<string>>
            {
                ["Bill"] = new() { "CreateTime", "ChargeableAmount", "ChargeableWeight", "DeliveryTime", "Lengthwidthandheight", "CenterWeight", "VolumetricWeight", "BranchName", "ToProvince", "ToCity" },
                ["Query"] = new() { "Status", "DeliveryTime", "OrderStatus", "ExpressCompany" },
                ["Outbound"] = new() { "From", "ProductInfo", "BranchName", "CreateTime", "Weight", "ToProvince", "ToCity", "ToAddress" }
            };

            ColumnAliases = new Dictionary<string, List<string>>
            {
                ["ExpressNumId"] = new()
                {
                    "电子面单号", "物流单号", "快递单号", "运单号", "运单编号", "物流编号",
                    "快递单号/运单号", "主运单号", "物流单号(快递单号)", "快递编号", "快递单", "面单号", "子母单号", "单号"
                },
                ["ExpressCompany"] = new()
                {
                    "快递公司", "物流公司", "承运商", "快递", "物流方式", "物流名称", "快递名称", "承运快递", "快递类型", "配送方式"
                },
                ["From"] = new()
                {
                    "发件人", "寄件人", "发货人", "寄方", "店铺", "店铺名称", "所属店铺", "网店名称",
                    "卖家昵称", "仓库", "发货仓库", "发件仓库", "发货方", "寄件客户"
                },
                ["ProductInfo"] = new()
                {
                    "商品信息", "商品名称", "货品摘要", "商品摘要", "宝贝标题", "选购商品", "商品标题",
                    "货品名称", "品名", "物品名称", "托寄物", "商品简称", "线上商品名", "商品明细",
                    "货品明细", "SKU名称", "商家编码", "商品编码", "货品编号"
                },
                ["ProductSpec"] = new()
                {
                    "商品规格", "规格名称", "规格", "颜色分类", "SKU属性", "属性", "货品规格"
                },
                ["BranchName"] = new()
                {
                    "发货网点", "始发网点", "收件网点", "网点名称", "结算网点", "所属网点", "营销公司名称",
                    "营销公司", "订单/面单网点", "面单网点", "承包区", "快递网点", "网点", "快递公司", "物流公司"
                },
                ["Weight"] = new()
                {
                    "实称重量", "称重重量", "出库重量", "实际重量", "实际重量(kg)", "线上重量", "估算重量",
                    "预估重量", "系统重量", "包裹重量", "重量(kg)", "重量(g)", "重量（kg）", "重量（g）",
                    "称重", "毛重", "净重", "重量"
                },
                ["VolumetricWeight"] = new() { "体积重量", "体积重", "材积重量", "抛重", "计泡重", "泡重" },
                ["ChargeableWeight"] = new() { "总部结算重量", "计费重量", "收费重量", "收费重量(kg)", "结算重量", "计费重", "结算重" },
                ["ChargeableAmount"] = new()
                {
                    "运费结算", "账单金额", "应收金额", "运费合计", "账单运费", "快递费用", "快递费",
                    "物流费用", "实付运费", "预估运费", "基础运费", "总运费", "结算金额", "应付运费", "费用", "运费"
                },
                ["CalculatedFee"] = new() { "核对金额", "计算金额", "核价金额" },
                ["Status"] = new() { "物流状态", "当前状态", "快递状态", "签收状态", "轨迹状态", "派件状态" },
                ["OrderStatus"] = new() { "订单状态", "售后状态", "退款状态", "系统状态", "平台状态", "单据状态", "状态", "退货", "退件" },
                ["DeliveryTime"] = new() { "送达时间", "签收时间", "签收日期", "送达日期", "物流签收时间", "完成时间", "最新时间" },
                ["ToProvince"] = new() { "目的省", "目的省份", "收件省", "收件省份", "收货省", "收货省份", "收件人省", "收件人省份", "省/直辖市", "目的地", "省份", "省" },
                ["ToCity"] = new() { "目的城市", "目的市", "收件市", "收件城市", "收货市", "收货城市", "收件人市", "收件人城市", "地级市", "城市", "市", "目的地市" },
                ["ToAddress"] = new() { "详细地址", "收货地址", "收件地址", "收件人地址", "收货详细地址", "目的地址", "联系地址", "地址明细", "完整地址", "地址" },
                ["CreateTime"] = new()
                {
                    "发货时间", "出库时间", "出库日期", "发货日期", "揽收时间", "揽件时间", "称重时间", "打单时间",
                    "下单时间", "付款时间", "订单创建时间", "创建时间", "生成时间", "业务时间", "账单日期", "寄件时间", "寄件日期", "打印时间"
                },
                ["Lengthwidthandheight"] = new() { "包裹长宽高", "长宽高", "尺寸", "外箱尺寸" },
                ["CenterWeight"] = new() { "中心称重", "首称重中心重量", "分拨称重", "网点称重" }
            };

            FieldConfigs = new List<FieldConfig>
            {
                new()
                {
                    FieldName = "ExpressNumId",
                    DisplayName = GetFieldDisplayName("ExpressNumId"),
                    Aliases = new() { "电子面单号", "运单号", "物流单号", "快递单号", "单号" },
                    IsRequired = true,
                    IsWeight = false
                },
                new()
                {
                    FieldName = "BranchName",
                    DisplayName = GetFieldDisplayName("BranchName"),
                    Aliases = new() { "订单/面单网点", "面单网点", "营销公司名称", "发货网点", "始发网点", "收件网点", "所属网点", "营销公司", "快递公司", "物流公司" },
                    IsRequired = true,
                    IsWeight = false
                },
                new()
                {
                    FieldName = "CustomerName",
                    DisplayName = GetFieldDisplayName("CustomerName"),
                    Aliases = new() { "订单客户", "发件客户" },
                    IsRequired = false,
                    IsWeight = false
                },
                new()
                {
                    FieldName = "ToProvince",
                    DisplayName = GetFieldDisplayName("ToProvince"),
                    Aliases = new() { "目的地省", "收件省份", "目的省", "收件省", "目的地", "省份", "省" },
                    IsRequired = true,
                    IsWeight = false
                },
                new()
                {
                    FieldName = "ToCity",
                    DisplayName = GetFieldDisplayName("ToCity"),
                    // 移除单字 "区"，避免误匹配 "区域分组" / "大区"
                    Aliases = new() { "目的城市", "收件城市", "目的市", "收件市", "目的区", "收件区", "城市", "市" },
                    IsRequired = false,
                    IsWeight = false
                },
                new()
                {
                    FieldName = "VolumetricWeight",
                    DisplayName = GetFieldDisplayName("VolumetricWeight"),
                    Aliases = new() { "体积重量", "体积重", "材积重量", "计泡重", "抛重" },
                    IsRequired = false,
                    IsWeight = true
                },
                new()
                {
                    FieldName = "ActualWeight",
                    DisplayName = GetFieldDisplayName("ActualWeight"),
                    Aliases = new() { "首称重中心重量", "中心称重" },
                    IsRequired = false,
                    IsWeight = true
                },
                new()
                {
                    FieldName = "Weight",
                    DisplayName = GetFieldDisplayName("Weight"),
                    Aliases = new() { "总部结算重量", "计费重量", "结算重量", "重量(kg)", "重量" },
                    IsRequired = true,
                    IsWeight = true
                },
                new()
                {
                    FieldName = "Amount",
                    DisplayName = GetFieldDisplayName("Amount"),
                    Aliases = new() { "运费结算", "结算金额", "运费核算", "账单运费", "应收金额", "运费", "邮资", "费用", "金额" },
                    IsRequired = true,
                    IsWeight = false
                },
                new()
                {
                    FieldName = "CreateTime",
                    DisplayName = GetFieldDisplayName("CreateTime"),
                    Aliases = new() { "账单日期", "业务时间", "发货时间", "揽收时间", "寄件时间", "出库日期", "发件日期", "时间", "日期" },
                    // 无日期列时自动使用当天日期，避免误跳过整张有效账单
                    IsRequired = false,
                    IsWeight = false
                },
                new()
                {
                    FieldName = "Lengthwidthandheight",
                    DisplayName = GetFieldDisplayName("Lengthwidthandheight"),
                    Aliases = new() { "长宽高" },
                    IsRequired = false,
                    IsWeight = false
                }
            };
        }

        public static void LoadFromIni(string path)
        {
            if (SheetTypeSignatures.Count == 0 || UpdateFieldsByType.Count == 0 ||
                ColumnAliases.Count == 0 || FieldConfigs.Count == 0)
            {
                ApplyDefaults();
            }

            var data = IniFileHelper.Read(path);

            if (data.TryGetValue("AppSettings", out var appSection))
            {
                if (appSection.TryGetValue("UsageRole", out var ur) && Enum.TryParse<AppUsageRole>(ur, ignoreCase: true, out var urVal))
                    UsageRole = urVal;
                else if (appSection.TryGetValue("DefaultIsBranchMode", out var bmLegacy) && bool.TryParse(bmLegacy, out var bmLegacyVal))
                    UsageRole = bmLegacyVal ? AppUsageRole.BranchBilling : AppUsageRole.CustomerAudit;
                if (appSection.TryGetValue("RateFilePath", out var rfp) && !string.IsNullOrWhiteSpace(rfp))
                    RateFilePath = rfp.Trim();
                if (appSection.TryGetValue("DatabasePath", out var dbp) && !string.IsNullOrWhiteSpace(dbp))
                    DatabasePath = dbp.Trim();
                if (appSection.TryGetValue("LastBillFolder", out var lbf))
                    LastBillFolder = lbf.Trim();
                if (appSection.TryGetValue("DefaultProvince", out var dp) && !string.IsNullOrWhiteSpace(dp))
                    DefaultProvince = dp.Trim();
                if (appSection.TryGetValue("DefaultCity", out var dc))
                    DefaultCity = dc.Trim();
                if (appSection.TryGetValue("AutoBackupBeforeReconcile", out var ab) && bool.TryParse(ab, out var abVal))
                    AutoBackupBeforeReconcile = abVal;
                if (appSection.TryGetValue("AutoCheckUpdate", out var acu) && bool.TryParse(acu, out var acuVal))
                    AutoCheckUpdate = acuVal;
                if (appSection.TryGetValue("UpdateUrl", out var uUrl) && !string.IsNullOrWhiteSpace(uUrl))
                    UpdateUrl = uUrl.Trim();
                if (appSection.TryGetValue("ActiveWorkspaceName", out var awn) && !string.IsNullOrWhiteSpace(awn))
                    ActiveWorkspaceName = awn.Trim();
                if (appSection.TryGetValue("AutoBackupDbOnStartup", out var abdb) && bool.TryParse(abdb, out var abdbVal))
                    AutoBackupDbOnStartup = abdbVal;
                if (appSection.TryGetValue("AutoBackupKeepCount", out var abkc) && int.TryParse(abkc, out var abkcVal) && abkcVal >= 1 && abkcVal <= 100)
                    AutoBackupKeepCount = abkcVal;
                if (appSection.TryGetValue("BranchCostCompanyName", out var bccn))
                    BranchCostCompanyName = bccn.Trim();
            }

            if (data.TryGetValue("SurchargeRules", out var srSection))
            {
                if (srSection.TryGetValue("EnableSurchargeAudit", out var esa) && bool.TryParse(esa, out var esaVal))
                    EnableSurchargeAudit = esaVal;
                if (srSection.TryGetValue("RemoteAreaKeywords", out var rak))
                    RemoteAreaKeywords = SplitCommaList(rak);
                if (srSection.TryGetValue("OversizeSingleSideCm", out var oss) &&
                    decimal.TryParse(oss, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var ossVal) && ossVal > 0m)
                    OversizeSingleSideCm = ossVal;
                if (srSection.TryGetValue("OverweightThresholdKg", out var owt) &&
                    decimal.TryParse(owt, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var owtVal) && owtVal > 0m)
                    OverweightThresholdKg = owtVal;
                if (srSection.TryGetValue("RemoteAreaExtraFee", out var raf) &&
                    decimal.TryParse(raf, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var rafVal) && rafVal >= 0m)
                    RemoteAreaExtraFee = rafVal;
                if (srSection.TryGetValue("OversizeExtraFee", out var oef) &&
                    decimal.TryParse(oef, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var oefVal) && oefVal >= 0m)
                    OversizeExtraFee = oefVal;
            }

            if (data.TryGetValue("ReconcileParams", out var rpSection))
            {
                if (rpSection.TryGetValue("EnableLowDenseWeightCheck", out var eld) && bool.TryParse(eld, out var eldVal))
                    EnableLowDenseWeightCheck = eldVal;
                if (rpSection.TryGetValue("OnlyFlagOvercharge", out var ofo) && bool.TryParse(ofo, out var ofoVal))
                    OnlyFlagOvercharge = ofoVal;
                if (rpSection.TryGetValue("GenerateExcelSummarySheet", out var ges) && bool.TryParse(ges, out var gesVal))
                    GenerateExcelSummarySheet = gesVal;
                if (rpSection.TryGetValue("WeightDiffThresholdKg", out var wdt) &&
                    decimal.TryParse(wdt, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var wdtVal) && wdtVal >= 0m)
                    WeightDiffThresholdKg = wdtVal;
                if (rpSection.TryGetValue("LowDenseMinRatio", out var ldr) &&
                    decimal.TryParse(ldr, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var ldrVal) && ldrVal >= 0.01m && ldrVal <= 1m)
                    LowDenseMinRatio = ldrVal;
                if (rpSection.TryGetValue("LowDenseMinSampleCount", out var lds) &&
                    int.TryParse(lds, out var ldsVal) && ldsVal >= 1)
                    LowDenseMinSampleCount = ldsVal;
                if (rpSection.TryGetValue("LowDenseExcludeMonthEndDays", out var lde) &&
                    int.TryParse(lde, out var ldeVal) && ldeVal >= 0 && ldeVal <= 15)
                    LowDenseExcludeMonthEndDays = ldeVal;
                if (rpSection.TryGetValue("GramToKgThreshold", out var gkt) &&
                    decimal.TryParse(gkt, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var gktVal) && gktVal >= 0m)
                    GramToKgThreshold = gktVal;
                if (rpSection.TryGetValue("SkipSheetKeywords", out var ssk))
                    SkipSheetKeywords = SplitCommaList(ssk);
            }

            if (data.TryGetValue("SheetTypeSignatures", out var sigSection) && sigSection.Count > 0)
            {
                SheetTypeSignatures = sigSection.ToDictionary(
                    kv => kv.Key,
                    kv => SplitCommaList(kv.Value));
            }

            if (data.TryGetValue("UpdateFieldsByType", out var updateSection) && updateSection.Count > 0)
            {
                UpdateFieldsByType = updateSection.ToDictionary(
                    kv => kv.Key,
                    kv => SplitCommaList(kv.Value));
            }

            if (data.TryGetValue("ColumnAliases", out var aliasSection) && aliasSection.Count > 0)
            {
                var defaultAliases = ColumnAliases;
                var mergedAliases = new Dictionary<string, List<string>>(StringComparer.Ordinal);
                foreach (var kv in aliasSection)
                {
                    mergedAliases[kv.Key] = SplitCommaList(kv.Value);
                }

                // 兼容老版本 config.ini：保留用户自定义顺序在前，自动去重补全新增的 ERP / 平台默认别名及新字段
                foreach (var defKv in defaultAliases)
                {
                    if (!mergedAliases.TryGetValue(defKv.Key, out var list))
                    {
                        mergedAliases[defKv.Key] = new List<string>(defKv.Value);
                        continue;
                    }

                    var seen = new HashSet<string>(list, StringComparer.OrdinalIgnoreCase);
                    foreach (var defAlias in defKv.Value)
                    {
                        if (seen.Add(defAlias))
                            list.Add(defAlias);
                    }
                }

                ColumnAliases = mergedAliases;
            }

            if (data.TryGetValue("FieldConfigs", out var fieldSection) && fieldSection.Count > 0)
            {
                var loadedFields = new List<FieldConfig>();
                foreach (var kv in fieldSection)
                {
                    var parts = kv.Value.Split('|');
                    var aliases = SplitCommaList(parts[0]);
                    var attrs = parts.Length > 1
                        ? SplitCommaList(parts[1]).Select(s => s.ToLowerInvariant()).ToHashSet()
                        : new HashSet<string>();

                    loadedFields.Add(new FieldConfig
                    {
                        FieldName = kv.Key,
                        DisplayName = GetFieldDisplayName(kv.Key),
                        Aliases = aliases,
                        IsRequired = attrs.Contains("required"),
                        IsWeight = attrs.Contains("weight")
                    });
                }
                FieldConfigs = loadedFields;
            }
        }

        public static void SaveToIni(string path)
        {
            var data = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase)
            {
                ["AppSettings"] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    ["UsageRole"] = UsageRole.ToString(),
                    ["RateFilePath"] = RateFilePath ?? DefaultRateFileName,
                    ["DatabasePath"] = DatabasePath ?? @"data\express.db",
                    ["LastBillFolder"] = LastBillFolder ?? string.Empty,
                    ["DefaultProvince"] = DefaultProvince ?? "广东",
                    ["DefaultCity"] = DefaultCity ?? "广州",
                    ["DefaultIsBranchMode"] = DefaultIsBranchMode.ToString(),
                    ["AutoBackupBeforeReconcile"] = AutoBackupBeforeReconcile.ToString(),
                    ["AutoCheckUpdate"] = AutoCheckUpdate.ToString(),
                    ["UpdateUrl"] = UpdateUrl ?? AppUpdateChecker.DefaultUpdateUrl,
                    ["ActiveWorkspaceName"] = ActiveWorkspaceName ?? "默认账套",
                    ["AutoBackupDbOnStartup"] = AutoBackupDbOnStartup.ToString(),
                    ["AutoBackupKeepCount"] = AutoBackupKeepCount.ToString(),
                    ["BranchCostCompanyName"] = BranchCostCompanyName ?? string.Empty
                },
                ["SurchargeRules"] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    ["EnableSurchargeAudit"] = EnableSurchargeAudit.ToString(),
                    ["RemoteAreaKeywords"] = string.Join(",", RemoteAreaKeywords ?? new List<string>()),
                    ["OversizeSingleSideCm"] = OversizeSingleSideCm.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    ["OverweightThresholdKg"] = OverweightThresholdKg.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    ["RemoteAreaExtraFee"] = RemoteAreaExtraFee.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    ["OversizeExtraFee"] = OversizeExtraFee.ToString(System.Globalization.CultureInfo.InvariantCulture)
                },
                ["ReconcileParams"] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    ["EnableLowDenseWeightCheck"] = EnableLowDenseWeightCheck.ToString(),
                    ["OnlyFlagOvercharge"] = OnlyFlagOvercharge.ToString(),
                    ["GenerateExcelSummarySheet"] = GenerateExcelSummarySheet.ToString(),
                    ["WeightDiffThresholdKg"] = WeightDiffThresholdKg.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    ["LowDenseMinRatio"] = LowDenseMinRatio.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    ["LowDenseMinSampleCount"] = LowDenseMinSampleCount.ToString(),
                    ["LowDenseExcludeMonthEndDays"] = LowDenseExcludeMonthEndDays.ToString(),
                    ["GramToKgThreshold"] = GramToKgThreshold.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    ["SkipSheetKeywords"] = string.Join(",", SkipSheetKeywords ?? new List<string>())
                },
                ["SheetTypeSignatures"] = SheetTypeSignatures.ToDictionary(
                    kv => kv.Key,
                    kv => string.Join(",", kv.Value)),
                ["UpdateFieldsByType"] = UpdateFieldsByType.ToDictionary(
                    kv => kv.Key,
                    kv => string.Join(",", kv.Value)),
                ["ColumnAliases"] = ColumnAliases.ToDictionary(
                    kv => kv.Key,
                    kv => string.Join(",", kv.Value))
            };

            var fieldDict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (FieldConfigs != null)
            {
                foreach (var fc in FieldConfigs)
                {
                    var aliasPart = string.Join(",", fc.Aliases ?? new List<string>());
                    var attrList = new List<string>();
                    if (fc.IsRequired) attrList.Add("required");
                    if (fc.IsWeight) attrList.Add("weight");
                    var attrPart = attrList.Count > 0 ? " | " + string.Join(",", attrList) : string.Empty;
                    fieldDict[fc.FieldName] = aliasPart + attrPart;
                }
            }
            data["FieldConfigs"] = fieldDict;

            IniFileHelper.Write(path, data);
        }

        private static List<string> SplitCommaList(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return new List<string>();

            return value.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(s => s.Trim())
                .Where(s => !string.IsNullOrEmpty(s))
                .ToList();
        }
    }
}
