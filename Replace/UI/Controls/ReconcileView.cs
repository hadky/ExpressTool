using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using ExpressTools.ExcelFeeChecker;
using System.Collections.Generic;
using System.Linq;

namespace ExpressTools.UI.Controls
{
    [DesignerCategory("Code")]
    public sealed class ReconcileView : UserControl
    {
        private const int MaxLogCharacters = 120_000;

        private ExpressDatabase _db;
        private CancellationTokenSource _batchCts;
        private bool _isRunning;

        // 统计卡片标签
        private Label _lblRuleCountValue;
        private Label _lblRuleCountSub;
        private Label _lblCompanyTitle;
        private Label _lblCompanyCountValue;
        private Label _lblOrderTitle;
        private Label _lblOrderCountValue;
        private Label _lblModeValue;
        private Label _lblModeSub;
        private Panel _infoBanner;

        // 操作区控件
        private TextBox _txtFolderPath;
        private Button _btnBrowse;
        private Button _btnOpenFolder;
        private RadioButton _rbStandard;
        private RadioButton _rbBranch;
        private CheckBox _chkAutoBackup;
        private Button _btnStart;
        private Button _btnReloadRules;
        private Button _btnGotoLedger;

        // 缺少资费表时的新手引导条
        private Panel _setupGuideBar;
        private readonly Queue<string> _pendingLogs = new();

        // 日志区与核对分析报表页签
        private TabControl _bottomTabs;
        private RichTextBox _richLog;
        private Button _btnClearLog;
        private Button _btnCopyLog;
        private Panel _guideStepBar;
        private Label _lblStep1;
        private Label _lblStep2;
        private Label _lblStep3;

        private ReconcileBatchReport _lastReport;
        private string _anomalyFilterMode = "all"; // all | overcharge | unmatched
        private Label _lblInsightsText;
        private TextBox _txtAnomalySearch;
        private Button _btnFilterAll;
        private Button _btnFilterOver;
        private Button _btnFilterUnmatched;
        private Button _btnFilterAudit;
        private Label _lblAnomalyCountHint;
        private DataGridView _gridAnomalies;
        private DataGridView _gridProvinceRank;

        // 网点结算模式专属：总部成本价表（毛利核算）与按客户拆表
        private Label _lblBranchCostTitle;
        private ComboBox _cmbBranchCost;
        private Button _btnSplitByCustomer;

        // 跨模块导航与通知事件
        public event Action NavigateToRulesRequested;
        public event Action NavigateToQuoteRequested;
        public event Action NavigateToLedgerRequested;
        public event Action ReloadRulesRequested;
        public event Action CreateTemplateRequested;
        public event Action SelectRateFileRequested;
        public event Action ReconcileCompleted;
        public event EventHandler<QuoteRequestEventArgs> AnomalyQuoteRequested;
        public event Action<string> AnomalyLedgerRequested;
        public event Action DisputesExported;
        public event Action<int, int> ProgressReported;
        public event Action<string> StatusReported;

        public ReconcileView(ExpressDatabase db)
        {
            _db = db;
            BackColor = UiTheme.PageBg;
            Font = UiTheme.FontBody;
            AllowDrop = true;
            BuildLayout();
            ApplyConfigPreferences();
            HandleCreated += (_, _) => FlushPendingLogs();
        }

        public void SetDatabase(ExpressDatabase db)
        {
            _db = db;
        }

        private void BuildLayout()
        {
            var root = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(16, 12, 16, 14),
                BackColor = UiTheme.PageBg
            };

            // 1. 顶部 4 张可点击概览统计卡片（固定 DPI 高度）
            var statsGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                ColumnCount = 4,
                RowCount = 1,
                BackColor = Color.Transparent
            };
            UiTheme.ApplyDpiHeight(statsGrid, 90);
            for (int i = 0; i < 4; i++)
                statsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
            statsGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            var (ruleCard, ruleVal, ruleSub) = UiTheme.CreateStatCard(
                "已加载资费规则", "0 条", "点击管理资费规则 →", UiTheme.Primary,
                () => NavigateToRulesRequested?.Invoke());
            ruleCard.AutoSize = false;
            ruleCard.Dock = DockStyle.Fill;
            _lblRuleCountValue = ruleVal;
            _lblRuleCountSub = ruleSub;

            var (companyCard, compVal, _) = UiTheme.CreateStatCard(
                "覆盖快递公司", "0 家", "点击进入比价试算 →", UiTheme.Info,
                () => NavigateToQuoteRequested?.Invoke());
            companyCard.AutoSize = false;
            companyCard.Dock = DockStyle.Fill;
            _lblCompanyTitle = FindCardTitle(companyCard);
            _lblCompanyCountValue = compVal;

            var (orderCard, orderVal, _) = UiTheme.CreateStatCard(
                "内部单号台账", "0 条", "点击查看与维护单号 →", UiTheme.Success,
                () => NavigateToLedgerRequested?.Invoke());
            orderCard.AutoSize = false;
            orderCard.Dock = DockStyle.Fill;
            _lblOrderTitle = FindCardTitle(orderCard);
            _lblOrderCountValue = orderVal;

            var (modeCard, modeVal, modeSub) = UiTheme.CreateStatCard(
                "当前对账模式", "标准核对", "输出 5 列差异明细", UiTheme.Warning, null);
            modeCard.AutoSize = false;
            modeCard.Dock = DockStyle.Fill;
            modeCard.Margin = new Padding(0);
            _lblModeValue = modeVal;
            _lblModeSub = modeSub;

            statsGrid.Controls.Add(ruleCard, 0, 0);
            statsGrid.Controls.Add(companyCard, 1, 0);
            statsGrid.Controls.Add(orderCard, 2, 0);
            statsGrid.Controls.Add(modeCard, 3, 0);

            // 2. 操作与拖拽卡片（固定 DPI 高度）
            var actionCard = UiTheme.CreateCardPanel(new Padding(16, 10, 16, 10));
            actionCard.Dock = DockStyle.Top;
            actionCard.AllowDrop = true;
            UiTheme.ApplyDpiHeight(actionCard, 194);

            var actionLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 4,
                BackColor = Color.Transparent
            };
            actionLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            actionLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 22f)); // 提示横幅
            actionLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 27f)); // 目录选择
            actionLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 23f)); // 模式切换
            actionLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 28f)); // 主按钮行

            _infoBanner = UiTheme.CreateBanner(
                "提示：可直接将账单文件夹或 Excel 文件拖放到本窗口；默认自动备份原文件并转换旧版 .xls 为 .xlsx。",
                UiTheme.InfoBg, UiTheme.Info, Color.FromArgb(12, 74, 110), 32);
            _infoBanner.Dock = DockStyle.Fill;
            _infoBanner.Margin = new Padding(0, 0, 0, 4);

            // 新手引导横幅（仅当未检测到资费配置文件时显示）
            _setupGuideBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 42,
                BackColor = UiTheme.WarningBg,
                Visible = false,
                Margin = new Padding(0, 0, 0, 10)
            };
            var guideAccent = new Panel { Dock = DockStyle.Left, Width = 4, BackColor = UiTheme.Warning };
            var guideLbl = new Label
            {
                Text = "首次使用引导：尚未检测到资费配置文件（运费设置.xlsx），请先生成标准模板或选择已有表格。",
                Font = UiTheme.FontBodyBold,
                ForeColor = Color.FromArgb(146, 64, 14),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(12, 0, 8, 0)
            };
            var guideBtns = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                Width = 250,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(0, 6, 10, 0),
                BackColor = Color.Transparent
            };
            var btnGuideSelect = new Button { Text = "选择已有表格", Width = 108, Height = 28, Margin = new Padding(0, 0, 8, 0) };
            UiTheme.StyleSecondaryButton(btnGuideSelect, 28);
            btnGuideSelect.Click += (_, _) => SelectRateFileRequested?.Invoke();
            var btnGuideTemplate = new Button { Text = "一键生成模板", Width = 108, Height = 28, Margin = new Padding(0) };
            UiTheme.StylePrimaryButton(btnGuideTemplate, 28);
            btnGuideTemplate.Click += (_, _) => CreateTemplateRequested?.Invoke();
            guideBtns.Controls.Add(btnGuideSelect);
            guideBtns.Controls.Add(btnGuideTemplate);
            _setupGuideBar.Controls.Add(guideLbl);
            _setupGuideBar.Controls.Add(guideBtns);
            _setupGuideBar.Controls.Add(guideAccent);

            // 目录行
            var folderPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 4,
                RowCount = 1,
                Margin = new Padding(0, 4, 0, 4)
            };
            folderPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
            folderPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            folderPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96));
            folderPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96));

            var lblFolder = new Label
            {
                Text = "账单目录：",
                Font = UiTheme.FontBodyBold,
                ForeColor = UiTheme.TextPrimary,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            };
            _txtFolderPath = new TextBox
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 4, 8, 4),
                PlaceholderText = "请选择或拖入包含快递账单的文件夹...",
                AllowDrop = true
            };
            UiTheme.StyleTextBox(_txtFolderPath);

            _btnBrowse = new Button { Text = "浏览目录", Dock = DockStyle.Fill, Margin = new Padding(0, 2, 6, 2) };
            UiTheme.StyleSecondaryButton(_btnBrowse, 0);
            _btnBrowse.Click += BtnBrowse_Click;

            _btnOpenFolder = new Button { Text = "打开目录", Dock = DockStyle.Fill, Margin = new Padding(0, 2, 0, 2) };
            UiTheme.StyleSecondaryButton(_btnOpenFolder, 0);
            _btnOpenFolder.Click += BtnOpenFolder_Click;

            folderPanel.Controls.Add(lblFolder, 0, 0);
            folderPanel.Controls.Add(_txtFolderPath, 1, 0);
            folderPanel.Controls.Add(_btnBrowse, 2, 0);
            folderPanel.Controls.Add(_btnOpenFolder, 3, 0);

            // 模式选择行
            var modePanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0, 4, 0, 0)
            };
            var lblModeTitle = new Label
            {
                Text = "核对模式：",
                Font = UiTheme.FontBodyBold,
                ForeColor = UiTheme.TextPrimary,
                AutoSize = true,
                Margin = new Padding(0, 5, 16, 0)
            };
            _rbStandard = new RadioButton
            {
                Text = "标准核对模式（对比账单价，输出 5 列：核对重量/核对价格/差价/提示/运算方法）",
                Font = UiTheme.FontBody,
                ForeColor = UiTheme.TextBody,
                AutoSize = true,
                Checked = true,
                Margin = new Padding(0, 3, 24, 0),
                Cursor = Cursors.Hand
            };
            _rbBranch = new RadioButton
            {
                Text = "网点结算模式（按客户算价，输出 3 列）",
                Font = UiTheme.FontBody,
                ForeColor = UiTheme.TextBody,
                AutoSize = true,
                Margin = new Padding(0, 3, 0, 0),
                Cursor = Cursors.Hand
            };
            _rbStandard.CheckedChanged += Mode_CheckedChanged;
            _rbBranch.CheckedChanged += Mode_CheckedChanged;

            _chkAutoBackup = new CheckBox
            {
                Text = "核对前自动备份原文件",
                Font = UiTheme.FontBody,
                ForeColor = UiTheme.Success,
                AutoSize = true,
                Checked = true,
                Margin = new Padding(24, 3, 0, 0),
                Cursor = Cursors.Hand
            };
            _chkAutoBackup.CheckedChanged += (_, _) =>
            {
                Config.AutoBackupBeforeReconcile = _chkAutoBackup.Checked;
                Config.Save();
            };

            modePanel.Controls.Add(lblModeTitle);
            modePanel.Controls.Add(_rbStandard);
            modePanel.Controls.Add(_rbBranch);
            modePanel.Controls.Add(_chkAutoBackup);

            // 主按钮行
            var btnRow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0, 4, 0, 0)
            };
            _btnStart = new Button { Text = "▶  开始批量核对", Width = 160, Height = 36, Margin = new Padding(0, 0, 12, 0) };
            UiTheme.StylePrimaryButton(_btnStart, 36);
            _btnStart.Click += BtnStart_Click;

            _btnReloadRules = new Button { Text = "重载资费规则", Width = 128, Height = 36, Margin = new Padding(0, 0, 10, 0) };
            UiTheme.StyleSecondaryButton(_btnReloadRules, 36);
            _btnReloadRules.Click += (_, _) => ReloadRulesRequested?.Invoke();

            _btnGotoLedger = new Button { Text = "查看内部单号台账", Width = 148, Height = 36, Margin = new Padding(0, 0, 10, 0) };
            UiTheme.StyleSecondaryButton(_btnGotoLedger, 36);
            _btnGotoLedger.Click += (_, _) => NavigateToLedgerRequested?.Invoke();

            _lblBranchCostTitle = new Label
            {
                Text = "总部成本：",
                Font = UiTheme.FontBodyBold,
                ForeColor = UiTheme.TextBody,
                AutoSize = true,
                Margin = new Padding(6, 9, 4, 0),
                Visible = false
            };
            _cmbBranchCost = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Width = 142,
                Font = UiTheme.FontBody,
                Margin = new Padding(0, 5, 10, 0),
                Visible = false
            };
            _cmbBranchCost.Items.Add("不核算毛利");
            _cmbBranchCost.SelectedIndex = 0;
            _cmbBranchCost.SelectedIndexChanged += (_, _) =>
            {
                Config.BranchCostCompanyName = _cmbBranchCost.SelectedIndex > 0 ? (_cmbBranchCost.SelectedItem?.ToString() ?? string.Empty) : string.Empty;
                Config.Save();
            };

            _btnSplitByCustomer = new Button { Text = "按客户拆表导出", Width = 128, Height = 36, Margin = new Padding(0), Visible = false };
            UiTheme.StyleSuccessButton(_btnSplitByCustomer, 36);
            _btnSplitByCustomer.Click += BtnSplitByCustomer_Click;

            btnRow.Controls.Add(_btnStart);
            btnRow.Controls.Add(_btnReloadRules);
            btnRow.Controls.Add(_btnGotoLedger);
            btnRow.Controls.Add(_lblBranchCostTitle);
            btnRow.Controls.Add(_cmbBranchCost);
            btnRow.Controls.Add(_btnSplitByCustomer);

            actionLayout.Controls.Add(_infoBanner, 0, 0);
            actionLayout.Controls.Add(folderPanel, 0, 1);
            actionLayout.Controls.Add(modePanel, 0, 2);
            actionLayout.Controls.Add(btnRow, 0, 3);
            actionCard.Controls.Add(actionLayout);

            // 绑定拖放事件
            WireDragDrop(this);
            WireDragDrop(actionCard);
            WireDragDrop(_txtFolderPath);

            // 3. 底部双页签卡片：核对分析报表与异常明细 + 实时运行日志
            var bottomCard = UiTheme.CreateCardPanel(new Padding(10, 8, 10, 8));
            bottomCard.Dock = DockStyle.Fill;

            _bottomTabs = new TabControl
            {
                Dock = DockStyle.Fill,
                Font = UiTheme.FontBodyBold,
                Padding = new Point(12, 4)
            };

            var tabReport = new TabPage("核对分析报表与异常明细") { BackColor = UiTheme.CardBg, Padding = new Padding(4, 6, 4, 4) };
            var tabLog = new TabPage("实时运行日志") { BackColor = UiTheme.CardBg, Padding = new Padding(4, 6, 4, 4) };

            BuildReportTab(tabReport);

            var logHeader = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 32,
                ColumnCount = 3,
                RowCount = 1,
                Margin = new Padding(0, 0, 0, 6)
            };
            logHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            logHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 84));
            logHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 80));

            var lblLogTitle = new Label
            {
                Text = "运行日志",
                Font = UiTheme.FontCardTitle,
                ForeColor = UiTheme.TextPrimary,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            };
            _btnCopyLog = new Button { Text = "复制日志", Dock = DockStyle.Fill, Margin = new Padding(0, 2, 6, 2) };
            UiTheme.StyleSecondaryButton(_btnCopyLog, 0);
            _btnCopyLog.Click += (_, _) =>
            {
                if (!string.IsNullOrEmpty(_richLog.Text))
                    Clipboard.SetText(_richLog.Text);
            };

            _btnClearLog = new Button { Text = "清空日志", Dock = DockStyle.Fill, Margin = new Padding(0, 2, 0, 2) };
            UiTheme.StyleSecondaryButton(_btnClearLog, 0);
            _btnClearLog.Click += (_, _) => _richLog.Clear();

            logHeader.Controls.Add(lblLogTitle, 0, 0);
            logHeader.Controls.Add(_btnCopyLog, 1, 0);
            logHeader.Controls.Add(_btnClearLog, 2, 0);

            _richLog = new RichTextBox
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = UiTheme.SubtleBg,
                ForeColor = UiTheme.TextBody,
                Font = UiTheme.FontLog,
                ScrollBars = RichTextBoxScrollBars.Vertical
            };

            tabLog.Controls.Add(_richLog);
            tabLog.Controls.Add(logHeader);

            _bottomTabs.TabPages.Add(tabLog);
            _bottomTabs.TabPages.Add(tabReport);
            bottomCard.Controls.Add(_bottomTabs);

            // 新手 3 步快速上手引导条（可一键收起）
            _guideStepBar = new Panel
            {
                Dock = DockStyle.Top,
                BackColor = Color.FromArgb(239, 246, 255)
            };
            UiTheme.ApplyDpiHeight(_guideStepBar, 38);
            var guideLeftBar = new Panel { Dock = DockStyle.Left, Width = 4, BackColor = UiTheme.Primary };
            var guideClose = new Button
            {
                Text = "收起",
                Dock = DockStyle.Right,
                Width = 56,
                FlatStyle = FlatStyle.Flat,
                Font = UiTheme.FontSmall,
                ForeColor = UiTheme.TextMuted,
                Cursor = Cursors.Hand
            };
            guideClose.FlatAppearance.BorderSize = 0;
            guideClose.Click += (_, _) => _guideStepBar.Visible = false;

            var guideStepsFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                WrapContents = false,
                Padding = new Padding(10, 7, 0, 0),
                BackColor = Color.Transparent
            };
            var lblGuideTitle = new Label { Text = "新手 3 步上手：", AutoSize = true, Font = UiTheme.FontBodyBold, ForeColor = UiTheme.Primary, Margin = new Padding(0, 2, 10, 0) };
            _lblStep1 = new Label { Text = "① 左侧切换身份(客户/网点)", AutoSize = true, Font = UiTheme.FontSmall, ForeColor = UiTheme.TextBody, Margin = new Padding(0, 3, 14, 0) };
            _lblStep2 = new Label { Text = "② 确认资费表已就绪", AutoSize = true, Font = UiTheme.FontSmall, ForeColor = UiTheme.TextBody, Margin = new Padding(0, 3, 14, 0) };
            _lblStep3 = new Label { Text = "③ 拖入账单目录点「开始批量核对」", AutoSize = true, Font = UiTheme.FontSmall, ForeColor = UiTheme.TextBody, Margin = new Padding(0, 3, 0, 0) };
            guideStepsFlow.Controls.AddRange(new Control[] { lblGuideTitle, _lblStep1, _lblStep2, _lblStep3 });
            _guideStepBar.Controls.Add(guideStepsFlow);
            _guideStepBar.Controls.Add(guideClose);
            _guideStepBar.Controls.Add(guideLeftBar);

            var spacer1 = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = UiTheme.PageBg };
            var spacer2 = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = UiTheme.PageBg };

            root.Controls.Add(bottomCard);
            root.Controls.Add(spacer2);
            root.Controls.Add(actionCard);
            root.Controls.Add(spacer1);
            root.Controls.Add(statsGrid);
            Controls.Add(root);
            Controls.Add(_guideStepBar);
            Controls.Add(_setupGuideBar);
        }

        private void BuildReportTab(TabPage page)
        {
            // 顶部智能分析结论卡
            var insightCard = new Panel
            {
                Dock = DockStyle.Top,
                BackColor = Color.FromArgb(239, 246, 255),
                Padding = new Padding(10, 6, 10, 6)
            };
            UiTheme.ApplyDpiHeight(insightCard, 54);
            var insightAccent = new Panel { Dock = DockStyle.Left, Width = 4, BackColor = UiTheme.Primary };
            _lblInsightsText = new Label
            {
                Dock = DockStyle.Fill,
                Font = UiTheme.FontSmall,
                ForeColor = Color.FromArgb(30, 58, 138),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(10, 0, 6, 0),
                Text = "尚未执行批量核对：选择或拖入账单目录点击「开始批量核对」后，此处将自动展示智能分析结论、可追回金额与异常省份排行。"
            };
            insightCard.Controls.Add(_lblInsightsText);
            insightCard.Controls.Add(insightAccent);

            // 筛选与互动操作栏
            var bar = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                WrapContents = false,
                Padding = new Padding(0, 6, 0, 2)
            };
            UiTheme.ApplyDpiHeight(bar, 36);

            _btnFilterAll = new Button { Text = "全部异常", Width = 78, Margin = new Padding(0, 0, 6, 0) };
            UiTheme.StylePillButton(_btnFilterAll, true);
            _btnFilterAll.Click += (_, _) => SetAnomalyFilter("all");

            _btnFilterOver = new Button { Text = "仅多收差价", Width = 86, Margin = new Padding(0, 0, 6, 0) };
            UiTheme.StylePillButton(_btnFilterOver, false);
            _btnFilterOver.Click += (_, _) => SetAnomalyFilter("overcharge");

            _btnFilterUnmatched = new Button { Text = "仅未匹配规则", Width = 96, Margin = new Padding(0, 0, 6, 0) };
            UiTheme.StylePillButton(_btnFilterUnmatched, false);
            _btnFilterUnmatched.Click += (_, _) => SetAnomalyFilter("unmatched");

            _btnFilterAudit = new Button { Text = "重复/幽灵/退件", Width = 108, Margin = new Padding(0, 0, 10, 0) };
            UiTheme.StylePillButton(_btnFilterAudit, false);
            _btnFilterAudit.Click += (_, _) => SetAnomalyFilter("audit");

            _txtAnomalySearch = new TextBox { Width = 150, PlaceholderText = "搜单号/省市/网点/商品", Margin = new Padding(0, 1, 8, 0) };
            UiTheme.StyleTextBox(_txtAnomalySearch);
            _txtAnomalySearch.TextChanged += (_, _) => RefreshAnomalyGrid();

            var btnQuoteAnomaly = new Button { Text = "带入试算复核", Width = 98, Height = 26, Margin = new Padding(0, 0, 6, 0) };
            UiTheme.StyleSuccessButton(btnQuoteAnomaly, 26);
            btnQuoteAnomaly.Click += (_, _) => TriggerAnomalyQuote();

            var btnViewLedger = new Button { Text = "查看台账", Width = 72, Height = 26, Margin = new Padding(0, 0, 6, 0) };
            UiTheme.StyleSecondaryButton(btnViewLedger, 26);
            btnViewLedger.Click += (_, _) => TriggerAnomalyLedger();

            var btnExportDispute = new Button { Text = "导出申诉核减表并入库", Width = 154, Height = 26, Margin = new Padding(0, 0, 6, 0) };
            UiTheme.StylePrimaryButton(btnExportDispute, 26);
            btnExportDispute.Click += (_, _) => TriggerExportDisputes();

            var btnOpenExcel = new Button { Text = "打开报表 Excel", Width = 102, Height = 26, Margin = new Padding(0, 0, 8, 0) };
            UiTheme.StyleSecondaryButton(btnOpenExcel, 26);
            btnOpenExcel.Click += (_, _) => TriggerOpenAnomalyExcel();

            _lblAnomalyCountHint = new Label
            {
                Text = "",
                AutoSize = true,
                Font = UiTheme.FontSmall,
                ForeColor = UiTheme.TextMuted,
                Margin = new Padding(0, 6, 0, 0)
            };

            bar.Controls.AddRange(new Control[] { _btnFilterAll, _btnFilterOver, _btnFilterUnmatched, _btnFilterAudit, _txtAnomalySearch, btnQuoteAnomaly, btnViewLedger, btnExportDispute, btnOpenExcel, _lblAnomalyCountHint });

            // 左右分栏：左侧异常明细 + 右侧异常省份 Top 排行
            var split = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                SplitterWidth = 8,
                BackColor = UiTheme.CardBg
            };
            bool splitReady = false;
            void SetupSplit()
            {
                if (splitReady || split.Width < 520) return;
                splitReady = true;
                split.Panel1MinSize = 320;
                split.Panel2MinSize = 180;
                split.SplitterDistance = Math.Max(split.Panel1MinSize, (int)(split.Width * 0.72));
            }
            split.HandleCreated += (_, _) => SetupSplit();
            split.Resize += (_, _) => SetupSplit();

            _gridAnomalies = new DataGridView
            {
                Dock = DockStyle.Fill,
                AutoGenerateColumns = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None,
                ScrollBars = ScrollBars.Both,
                MultiSelect = false
            };
            UiTheme.StyleModernGrid(_gridAnomalies, 28, fullRowSelect: true);
            _gridAnomalies.Columns.AddRange(
                new DataGridViewTextBoxColumn { HeaderText = "状态", DataPropertyName = "StatusText", Width = 84 },
                new DataGridViewTextBoxColumn { HeaderText = "运单号", DataPropertyName = "TrackingId", Width = 152 },
                new DataGridViewTextBoxColumn { HeaderText = "网点/客户", DataPropertyName = "EntityName", Width = 120 },
                new DataGridViewTextBoxColumn { HeaderText = "省份", DataPropertyName = "Province", Width = 68 },
                new DataGridViewTextBoxColumn { HeaderText = "城市", DataPropertyName = "City", Width = 72 },
                new DataGridViewTextBoxColumn { HeaderText = "账单重", DataPropertyName = "BillWeight", Width = 68, DefaultCellStyle = { Format = "0.##", Alignment = DataGridViewContentAlignment.MiddleRight } },
                new DataGridViewTextBoxColumn { HeaderText = "核算重", DataPropertyName = "FinalWeight", Width = 68, DefaultCellStyle = { Format = "0.##", Alignment = DataGridViewContentAlignment.MiddleRight } },
                new DataGridViewTextBoxColumn { HeaderText = "账单价", DataPropertyName = "BillAmount", Width = 70, DefaultCellStyle = { Format = "0.00", Alignment = DataGridViewContentAlignment.MiddleRight } },
                new DataGridViewTextBoxColumn { HeaderText = "核算价", DataPropertyName = "CalculatedAmount", Width = 70, DefaultCellStyle = { Format = "0.00", Alignment = DataGridViewContentAlignment.MiddleRight } },
                new DataGridViewTextBoxColumn { HeaderText = "差价", DataPropertyName = "Diff", Width = 72, DefaultCellStyle = { Format = "0.00", Alignment = DataGridViewContentAlignment.MiddleRight, Font = UiTheme.FontBodyBold } },
                new DataGridViewTextBoxColumn { HeaderText = "来源工作表", DataPropertyName = "SheetName", Width = 110 }
            );
            _gridAnomalies.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) TriggerAnomalyQuote(); };
            _gridAnomalies.CellFormatting += (_, e) =>
            {
                if (e.RowIndex < 0 || _gridAnomalies.Rows[e.RowIndex].DataBoundItem is not ReconcileAnomalyItem item) return;
                if (item.IsUnmatched)
                    _gridAnomalies.Rows[e.RowIndex].DefaultCellStyle.BackColor = UiTheme.WarningBg;
                else if (item.Diff < 0)
                    _gridAnomalies.Rows[e.RowIndex].DefaultCellStyle.BackColor = Color.FromArgb(255, 241, 242);
            };
            split.Panel1.Controls.Add(_gridAnomalies);

            var provPanel = new Panel { Dock = DockStyle.Fill };
            var lblProvTitle = new Label
            {
                Text = "异常省份 Top 10",
                Dock = DockStyle.Top,
                Font = UiTheme.FontBodyBold,
                ForeColor = UiTheme.TextPrimary,
                TextAlign = ContentAlignment.MiddleLeft
            };
            UiTheme.ApplyDpiHeight(lblProvTitle, 24);
            _gridProvinceRank = new DataGridView
            {
                Dock = DockStyle.Fill,
                AutoGenerateColumns = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                MultiSelect = false
            };
            UiTheme.StyleModernGrid(_gridProvinceRank, 26, fullRowSelect: true);
            _gridProvinceRank.Columns.AddRange(
                new DataGridViewTextBoxColumn { HeaderText = "省份", DataPropertyName = "Name", FillWeight = 36 },
                new DataGridViewTextBoxColumn { HeaderText = "异常票", DataPropertyName = "OverchargeCount", FillWeight = 28, DefaultCellStyle = { Alignment = DataGridViewContentAlignment.MiddleRight } },
                new DataGridViewTextBoxColumn { HeaderText = "多收(元)", DataPropertyName = "OverchargeAmount", FillWeight = 36, DefaultCellStyle = { Format = "0.00", Alignment = DataGridViewContentAlignment.MiddleRight } }
            );
            _gridProvinceRank.CellDoubleClick += (_, e) =>
            {
                if (e.RowIndex >= 0 && _gridProvinceRank.Rows[e.RowIndex].DataBoundItem is ReconcileGroupSummary g)
                    _txtAnomalySearch.Text = g.Name;
            };
            provPanel.Controls.Add(_gridProvinceRank);
            provPanel.Controls.Add(lblProvTitle);
            split.Panel2.Controls.Add(provPanel);

            var repSpacer = new Panel { Dock = DockStyle.Top, Height = 6, BackColor = UiTheme.CardBg };
            page.Controls.Add(split);
            page.Controls.Add(bar);
            page.Controls.Add(repSpacer);
            page.Controls.Add(insightCard);
        }

        private void SetAnomalyFilter(string mode)
        {
            _anomalyFilterMode = mode;
            UiTheme.StylePillButton(_btnFilterAll, mode == "all");
            UiTheme.StylePillButton(_btnFilterOver, mode == "overcharge");
            UiTheme.StylePillButton(_btnFilterUnmatched, mode == "unmatched");
            if (_btnFilterAudit != null) UiTheme.StylePillButton(_btnFilterAudit, mode == "audit");
            RefreshAnomalyGrid();
        }

        private void DisplayReport(ReconcileBatchReport report, bool isBranch)
        {
            _lastReport = report;
            if (report == null) return;

            var insights = report.GenerateInsights(isBranch);
            _lblInsightsText.Text = string.Join("   |   ", insights.Take(3));
            _gridProvinceRank.DataSource = report.GetTopProvinces(10);
            RefreshAnomalyGrid();
            if (report.TotalRows > 0)
                _bottomTabs.SelectedIndex = 1; // 自动切换到「核对分析报表与异常明细」
        }

        private void RefreshAnomalyGrid()
        {
            if (_gridAnomalies == null) return;
            if (_lastReport == null)
            {
                _gridAnomalies.DataSource = null;
                return;
            }

            var kw = _txtAnomalySearch?.Text?.Trim() ?? string.Empty;
            var allMatched = _lastReport.Anomalies.Where(a =>
            {
                if (_anomalyFilterMode == "overcharge" && (a.IsUnmatched || a.Diff >= 0)) return false;
                if (_anomalyFilterMode == "unmatched" && !a.IsUnmatched) return false;
                if (_anomalyFilterMode == "audit" && a.AnomalyCategory is not ("重复结算" or "幽灵单号" or "退件错收" or "超SKU标准重" or "负毛利倒贴")) return false;
                if (!string.IsNullOrEmpty(kw))
                {
                    return (a.TrackingId?.Contains(kw, StringComparison.OrdinalIgnoreCase) ?? false) ||
                           (a.Province?.Contains(kw, StringComparison.OrdinalIgnoreCase) ?? false) ||
                           (a.City?.Contains(kw, StringComparison.OrdinalIgnoreCase) ?? false) ||
                           (a.EntityName?.Contains(kw, StringComparison.OrdinalIgnoreCase) ?? false) ||
                           (a.ProductInfo?.Contains(kw, StringComparison.OrdinalIgnoreCase) ?? false);
                }
                return true;
            }).ToList();

            var filtered = allMatched.Take(500).ToList();
            if (_lblAnomalyCountHint != null)
            {
                _lblAnomalyCountHint.Text = allMatched.Count > 500
                    ? $"显示前 500 / 共 {allMatched.Count:N0} 条（完整见 Excel）"
                    : $"共 {allMatched.Count:N0} 条";
            }

            _gridAnomalies.DataSource = null;
            _gridAnomalies.DataSource = filtered;
        }

        private ReconcileAnomalyItem GetSelectedAnomaly() =>
            _gridAnomalies?.SelectedRows.Count > 0 ? _gridAnomalies.SelectedRows[0].DataBoundItem as ReconcileAnomalyItem : null;

        private void TriggerAnomalyQuote()
        {
            var item = GetSelectedAnomaly();
            if (item == null)
            {
                MessageBox.Show("请先选择一条异常明细记录。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            AnomalyQuoteRequested?.Invoke(this, new QuoteRequestEventArgs
            {
                Company = item.EntityName,
                Province = item.Province,
                City = item.City,
                Weight = item.FinalWeight > 0 ? item.FinalWeight : (item.BillWeight > 0 ? item.BillWeight : 1m),
                Date = item.BillDate > DateTime.MinValue ? item.BillDate : DateTime.Today
            });
        }

        private void TriggerAnomalyLedger()
        {
            var item = GetSelectedAnomaly();
            if (item == null || string.IsNullOrWhiteSpace(item.TrackingId))
            {
                MessageBox.Show("请先选择一条带运单号的异常记录。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            AnomalyLedgerRequested?.Invoke(item.TrackingId);
        }

        private void TriggerOpenAnomalyExcel()
        {
            var path = GetSelectedAnomaly()?.FilePath;
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                BtnOpenFolder_Click(this, EventArgs.Empty);
                return;
            }
            try
            {
                Process.Start(new ProcessStartInfo { FileName = path, UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"打开 Excel 失败：{ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void WireDragDrop(Control control)
        {
            control.AllowDrop = true;
            control.DragEnter += (_, e) =>
            {
                if (e.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop))
                    e.Effect = DragDropEffects.Copy;
                else
                    e.Effect = DragDropEffects.None;
            };
            control.DragDrop += (_, e) =>
            {
                if (e.Data?.GetData(DataFormats.FileDrop) is not string[] paths || paths.Length == 0)
                    return;

                var first = paths[0];
                string folder = Directory.Exists(first) ? first : Path.GetDirectoryName(first);
                if (!string.IsNullOrEmpty(folder) && Directory.Exists(folder))
                {
                    _txtFolderPath.Text = folder;
                    SaveFolder(folder);
                    AppendLog($"已通过拖放选择目录：{folder}");
                }
            };
        }

        private static Label FindCardTitle(Panel card)
        {
            foreach (Control child in card.Controls)
            {
                if (child is Panel inner && inner.Controls.Count > 0 && inner.Controls[0] is Label lbl)
                    return lbl;
            }
            return null;
        }

        public void ApplyRole(AppUsageRole role)
        {
            bool isBranch = role == AppUsageRole.BranchBilling;
            _rbBranch.Checked = isBranch;
            _rbStandard.Checked = !isBranch;

            if (_lblCompanyTitle != null)
                _lblCompanyTitle.Text = isBranch ? "已配置客户数" : "覆盖快递公司";
            if (_lblOrderTitle != null)
                _lblOrderTitle.Text = isBranch ? "客户发货台账" : "内部单号台账";

            if (_lblBranchCostTitle != null) _lblBranchCostTitle.Visible = isBranch;
            if (_cmbBranchCost != null) _cmbBranchCost.Visible = isBranch;
            if (_btnSplitByCustomer != null) _btnSplitByCustomer.Visible = isBranch;

            if (_infoBanner != null)
            {
                var lbl = _infoBanner.Controls.OfType<Label>().FirstOrDefault();
                if (lbl != null)
                {
                    lbl.Text = isBranch
                        ? "网点结算端：按账单中的「订单客户/发件客户」匹配客户报价表，批量算出应收费用（输出 3 列）；支持拖入文件夹。"
                        : "客户核对端：对比快递公司账单价与协议规则，自动识别差价与低密度重量差异（输出 5 列）；支持拖入文件夹。";
                }
            }
        }

        public void ApplyConfigPreferences()
        {
            if (!string.IsNullOrEmpty(Config.LastBillFolder))
                _txtFolderPath.Text = Config.LastBillFolder;
            ApplyRole(Config.UsageRole);
            _chkAutoBackup.Checked = Config.AutoBackupBeforeReconcile;
        }

        private static void SaveFolder(string path)
        {
            try
            {
                Config.LastBillFolder = path;
                Config.Save();
            }
            catch
            {
                // 测试环境忽略保存异常
            }
        }

        private void Mode_CheckedChanged(object sender, EventArgs e)
        {
            if (_rbBranch.Checked)
            {
                _lblModeValue.Text = "网点结算";
                _lblModeSub.Text = "输出 3 列算价明细";
            }
            else
            {
                _lblModeValue.Text = "标准核对";
                _lblModeSub.Text = "输出 5 列差异明细";
            }
        }

        private void BtnBrowse_Click(object sender, EventArgs e)
        {
            using var dialog = new FolderBrowserDialog
            {
                SelectedPath = Directory.Exists(_txtFolderPath.Text) ? _txtFolderPath.Text : string.Empty,
                Description = "请选择包含快递账单 Excel 文件的目录"
            };

            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                _txtFolderPath.Text = dialog.SelectedPath;
                SaveFolder(dialog.SelectedPath);
                AppendLog($"已选择账单目录：{dialog.SelectedPath}");
            }
        }

        private void BtnOpenFolder_Click(object sender, EventArgs e)
        {
            var path = _txtFolderPath.Text.Trim();
            if (string.IsNullOrEmpty(path) || !Directory.Exists(path))
            {
                MessageBox.Show("目录不存在，请先选择有效的账单目录。", "提示",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = path,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"打开目录失败：{ex.Message}", "错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void BtnStart_Click(object sender, EventArgs e)
        {
            if (_isRunning)
            {
                _batchCts?.Cancel();
                _btnStart.Enabled = false;
                AppendLog("正在请求取消核对...");
                return;
            }

            var folder = _txtFolderPath.Text.Trim();
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
            {
                MessageBox.Show("请先选择或拖入有效的账单目录。", "提示",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (ExpressTool.KdFreeSet.Count == 0)
            {
                var cont = MessageBox.Show(
                    "当前尚未加载任何资费规则，是否先重载资费规则再继续？",
                    "未加载规则",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning);
                if (cont == DialogResult.Yes)
                {
                    ReloadRulesRequested?.Invoke();
                    return;
                }
            }

            SaveFolder(folder);
            _isRunning = true;
            _batchCts = new CancellationTokenSource();
            var cts = _batchCts;
            bool isBranch = _rbBranch.Checked;

            _btnStart.Text = "■  取消核对";
            UiTheme.StyleDangerButton(_btnStart, 36);
            _btnBrowse.Enabled = false;
            _btnReloadRules.Enabled = false;
            _rbStandard.Enabled = false;
            _rbBranch.Enabled = false;

            try
            {
                var processor = new ExcelFeeProcessor(
                    _db,
                    logMessage: AppendLog,
                    progressUpdate: (p, t) => ProgressReported?.Invoke(p, t),
                    shouldCancel: () => cts.IsCancellationRequested);

                var costEntity = isBranch && _cmbBranchCost != null && _cmbBranchCost.SelectedIndex > 0
                    ? _cmbBranchCost.SelectedItem?.ToString()
                    : null;

                StatusReported?.Invoke("正在批量核对账单...");
                var report = await processor.ProcessExcelFilesAsync(folder, isBranch, costEntity, cts.Token);
                if (!IsDisposed)
                    DisplayReport(report, isBranch);
                ReconcileCompleted?.Invoke();
            }
            catch (Exception ex)
            {
                AppendLog($"批量核对异常: {ex.Message}");
            }
            finally
            {
                _isRunning = false;
                if (!IsDisposed)
                {
                    _btnStart.Text = "▶  开始批量核对";
                    UiTheme.StylePrimaryButton(_btnStart, 36);
                    _btnStart.Enabled = true;
                    _btnBrowse.Enabled = true;
                    _btnReloadRules.Enabled = true;
                    _rbStandard.Enabled = true;
                    _rbBranch.Enabled = true;
                }
                if (ReferenceEquals(_batchCts, cts))
                    _batchCts = null;
                cts.Dispose();
            }
        }

        private void RefreshCostCompanyDropdown()
        {
            if (_cmbBranchCost == null) return;
            var prev = !string.IsNullOrWhiteSpace(Config.BranchCostCompanyName)
                ? Config.BranchCostCompanyName
                : (_cmbBranchCost.SelectedIndex > 0 ? _cmbBranchCost.SelectedItem?.ToString() : string.Empty);

            _cmbBranchCost.Items.Clear();
            _cmbBranchCost.Items.Add("不核算毛利");
            foreach (var c in ExpressTool.GetDistinctExpressCompanyNames().OrderBy(x => x))
                _cmbBranchCost.Items.Add(c);

            int idx = !string.IsNullOrEmpty(prev) ? _cmbBranchCost.FindStringExact(prev) : 0;
            _cmbBranchCost.SelectedIndex = idx >= 0 ? idx : 0;
        }

        private void TriggerExportDisputes()
        {
            if (_lastReport == null || _lastReport.Anomalies.Count == 0)
            {
                MessageBox.Show(this, "当前没有可导出的异常记录，请先完成一次批量核对。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using var sfd = new SaveFileDialog
            {
                Title = "导出申诉核减明细表",
                Filter = "Excel 工作簿 (*.xlsx)|*.xlsx",
                FileName = $"快递运费申诉核减表_{DateTime.Now:yyyyMMdd}.xlsx"
            };
            if (sfd.ShowDialog(this) != DialogResult.OK) return;

            BillingExportService.ExportDisputeClaimExcel(_lastReport, sfd.FileName);
            var disputeItems = BillingExportService.BuildDisputeRecordsFromReport(_lastReport);
            var (added, updated) = _db.UpsertDisputeRecords(disputeItems);
            DisputesExported?.Invoke();

            if (MessageBox.Show(this,
                $"已导出申诉核减明细表：\n{sfd.FileName}\n\n并同步写入申诉追踪台账（新增 {added} 条，更新 {updated} 条）。\n可在「经营看板与决策 → 申诉核减追踪台账」持续跟踪退回进度。\n\n是否立即打开 Excel？",
                "导出并入库成功", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
            {
                Process.Start(new ProcessStartInfo { FileName = sfd.FileName, UseShellExecute = true });
            }
        }

        private async void BtnSplitByCustomer_Click(object sender, EventArgs e)
        {
            var source = _txtFolderPath.Text.Trim();
            if (string.IsNullOrEmpty(source) || !Directory.Exists(source))
            {
                MessageBox.Show(this, "请先选择包含客户总账单的目录。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using var outDlg = new FolderBrowserDialog
            {
                Description = "选择拆分后各个客户对账单的输出目录",
                SelectedPath = source
            };
            if (outDlg.ShowDialog(this) != DialogResult.OK) return;

            var targetDir = outDlg.SelectedPath;
            try
            {
                AppendLog($"开始按客户拆分账单至：{targetDir}");
                var (custCount, totalRows, files) = await Task.Run(
                    () => BillingExportService.SplitBillsByCustomer(source, targetDir, AppendLog));

                if (custCount == 0)
                {
                    MessageBox.Show(this, "未找到包含「订单客户/发件客户」列的可拆分 Excel 文件。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (MessageBox.Show(this,
                    $"拆分完成！共生成 {custCount} 份客户独立对账单（合计 {totalRows:N0} 票）。\n输出目录：{targetDir}\n\n是否立即打开输出目录？",
                    "拆表导出成功", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                {
                    Process.Start(new ProcessStartInfo { FileName = targetDir, UseShellExecute = true });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, $"按客户拆表失败：{ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        public void CancelRunningTask()
        {
            _batchCts?.Cancel();
        }

        public void UpdateRuleStats(int ruleCount, int companyCount, bool configExists)
        {
            if (IsDisposed) return;
            _lblRuleCountValue.Text = $"{ruleCount} 条";
            _lblRuleCountSub.Text = configExists ? $"{Path.GetFileName(Config.GetResolvedRateFilePath())} 已就绪 →" : "缺少资费配置文件 →";
            _lblCompanyCountValue.Text = $"{companyCount} 家";
            _setupGuideBar.Visible = !configExists;
            RefreshCostCompanyDropdown();
            if (_lblStep2 != null)
            {
                _lblStep2.Text = ruleCount > 0 ? $"② 资费表已就绪 ({ruleCount}条) ✓" : "② 请先加载或生成资费表";
                _lblStep2.ForeColor = ruleCount > 0 ? UiTheme.Success : UiTheme.Warning;
            }
        }

        public void UpdateOrderCountStat(int orderCount)
        {
            if (IsDisposed) return;
            _lblOrderCountValue.Text = $"{orderCount:N0} 条";
        }

        public void ClearLog()
        {
            if (IsDisposed) return;
            _pendingLogs.Clear();
            if (!IsHandleCreated) return;
            if (InvokeRequired)
            {
                BeginInvoke(new Action(ClearLog));
                return;
            }
            _richLog.Clear();
        }

        private void FlushPendingLogs()
        {
            if (IsDisposed || !IsHandleCreated) return;
            while (_pendingLogs.Count > 0)
            {
                var line = _pendingLogs.Dequeue();
                AppendLog(line);
            }
        }

        public void AppendLog(string message)
        {
            if (IsDisposed) return;

            if (!IsHandleCreated)
            {
                _pendingLogs.Enqueue(message);
                return;
            }

            if (_richLog.InvokeRequired)
            {
                BeginInvoke(new Action<string>(AppendLog), message);
                return;
            }

            if (_richLog.TextLength > MaxLogCharacters)
            {
                _richLog.Clear();
                AppendColoredLine($"[{DateTime.Now:HH:mm:ss}] （日志过长已自动清理历史内容）", UiTheme.TextMuted);
            }

            Color lineColor = UiTheme.TextBody;
            if (message.Contains("失败") || message.Contains("错误") || message.Contains("异常"))
                lineColor = UiTheme.Danger;
            else if (message.Contains("跳过") || message.Contains("取消") || message.Contains("缺少") || message.Contains("未找到"))
                lineColor = UiTheme.Warning;
            else if (message.Contains("完成") || message.Contains("成功") || message.Contains("已保存"))
                lineColor = UiTheme.Success;

            AppendColoredLine($"[{DateTime.Now:HH:mm:ss}] {message}", lineColor);
        }

        private void AppendColoredLine(string text, Color color)
        {
            _richLog.SelectionStart = _richLog.TextLength;
            _richLog.SelectionLength = 0;
            _richLog.SelectionColor = color;
            _richLog.AppendText(text + Environment.NewLine);
            _richLog.SelectionColor = _richLog.ForeColor;
            _richLog.ScrollToCaret();
        }
    }
}
