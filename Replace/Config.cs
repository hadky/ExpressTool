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
                ["ExpressNumId"] = new() { "电子面单号", "物流单号", "快递单号", "运单号", "单号", "快递编号" },
                ["ExpressCompany"] = new() { "快递公司", "物流公司", "承运商" },
                ["From"] = new() { "发件人", "寄件人", "发货人", "寄方" },
                ["ProductInfo"] = new() { "商品信息", "商品名称" },
                ["BranchName"] = new() { "发货网点", "始发网点", "收件网点", "快递公司", "所属网点", "物流公司", "营销公司", "营销公司名称", "订单/面单网点", "面单网点" },
                ["Weight"] = new() { "重量", "实际重量", "线上重量", "重量(kg)" },
                ["VolumetricWeight"] = new() { "体积重量", "体积重", "材积重量" },
                ["ChargeableWeight"] = new() { "总部结算重量", "计费重量", "收费重量", "结算重量" },
                ["ChargeableAmount"] = new() { "运费结算", "账单金额", "应收金额", "运费合计", "费用", "运费", "账单运费" },
                ["CalculatedFee"] = new() { "核对金额", "计算金额", "核价金额" },
                ["Status"] = new() { "物流状态", "当前状态", "快递状态" },
                ["OrderStatus"] = new() { "订单状态", "状态", "退货", "退件" },
                ["DeliveryTime"] = new() { "送达时间", "签收时间", "完成时间", "最新时间" },
                ["ToProvince"] = new() { "目的省", "收件省", "目的地", "省份", "收件省份", "省", "目的地省" },
                ["ToCity"] = new() { "目的城市", "目的市", "收件市", "城市", "收件城市", "市", "目的地市" },
                ["ToAddress"] = new() { "详细地址", "地址", "收件地址", "完整地址" },
                ["CreateTime"] = new() { "发货时间", "揽收时间", "创建时间", "出库日期", "生成时间", "业务时间", "账单日期", "寄件时间" },
                ["Lengthwidthandheight"] = new() { "长宽高" },
                ["CenterWeight"] = new() { "中心称重", "首称重中心重量" }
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
                ColumnAliases = aliasSection.ToDictionary(
                    kv => kv.Key,
                    kv => SplitCommaList(kv.Value));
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
                    ["UpdateUrl"] = UpdateUrl ?? AppUpdateChecker.DefaultUpdateUrl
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
