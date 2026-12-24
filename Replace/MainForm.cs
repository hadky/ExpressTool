using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using ExpressTools.ExcelFeeChecker;
using ExpressTools.helper;
using ExpressTools.UI;
using ExpressTools.UI.Controls;
using OfficeOpenXml;

namespace ExpressTools
{
    public partial class MainForm : Form
    {
        private enum NavPage
        {
            Reconcile,
            Quote,
            Ledger,
            Analytics,
            Rules
        }

        private sealed class NavButtonItem
        {
            public NavPage Page { get; init; }
            public Panel Container { get; init; }
            public Panel Indicator { get; init; }
            public Button Button { get; init; }
            public string Title { get; set; }
            public string Subtitle { get; set; }
            public Control View { get; set; }
        }

        private ExpressDatabase _db;
        private CancellationTokenSource _updateCts;

        private Panel _sidebarPanel;
        private Panel _headerPanel;
        private Label _lblPageTitle;
        private Label _lblPageSubtitle;
        private Label _lblSidebarStatus;
        private Button _btnRoleCustomer;
        private Button _btnRoleBranch;
        private Panel _contentHost;

        private ReconcileView _reconcileView;
        private QuoteCalculatorView _quoteView;
        private OrderLedgerView _ledgerView;
        private AnalyticsView _analyticsView;
        private RateRulesView _rulesView;

        private readonly List<NavButtonItem> _navItems = new();
        private NavPage _currentPage = NavPage.Reconcile;
        private bool _isLoadingRules;

        public MainForm()
        {
            InitializeComponent();
            var version = Assembly.GetExecutingAssembly().GetName().Version;
            lblVersion.Text = version != null ? $"v{version.Major}.{version.Minor}.{version.Build}" : "v1.1.1";

            // 初始化数据库（优先读取 Config.DatabasePath，支持直接挂载历史老库）
            string dbPath = Config.GetResolvedDatabasePath();
            string directoryPath = Path.GetDirectoryName(dbPath);
            if (!string.IsNullOrEmpty(directoryPath))
                Directory.CreateDirectory(directoryPath);
            _db = new ExpressDatabase(dbPath);

            BuildShellLayout();
            WireCrossModuleEvents();
            SwitchToPage(NavPage.Reconcile);

            // 全局快捷键支持：Ctrl+1~4 切换模块，F5 刷新当前模块
            KeyPreview = true;
            KeyDown += MainForm_KeyDown;
        }

        private async void MainForm_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Control && e.KeyCode == Keys.D1) { SwitchToPage(NavPage.Reconcile); e.Handled = true; }
            else if (e.Control && e.KeyCode == Keys.D2) { SwitchToPage(NavPage.Quote); e.Handled = true; }
            else if (e.Control && e.KeyCode == Keys.D3) { SwitchToPage(NavPage.Ledger); e.Handled = true; }
            else if (e.Control && e.KeyCode == Keys.D4) { SwitchToPage(NavPage.Analytics); e.Handled = true; }
            else if (e.Control && e.KeyCode == Keys.D5) { SwitchToPage(NavPage.Rules); e.Handled = true; }
            else if (e.KeyCode == Keys.F5)
            {
                e.Handled = true;
                if (_currentPage == NavPage.Ledger)
                    await _ledgerView.RefreshDataAsync();
                else if (_currentPage == NavPage.Analytics)
                    _analyticsView.RefreshAll();
                else if (_currentPage == NavPage.Quote)
                    _quoteView.CalculateQuotes(silentOnInvalidWeight: true);
                else
                    await LoadRateRuleAsync();
            }
        }

        private void BuildShellLayout()
        {
            SuspendLayout();
            BackColor = UiTheme.PageBg;
            Font = UiTheme.FontBody;
            UiTheme.EnableDoubleBuffering(this);

            // 左侧导航栏
            _sidebarPanel = new Panel
            {
                Dock = DockStyle.Left,
                Width = 216,
                BackColor = UiTheme.SidebarBg
            };

            var brandPanel = new Panel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                BackColor = UiTheme.SidebarBg
            };
            var brandLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                RowCount = 2,
                Padding = new Padding(16, 14, 10, 12),
                BackColor = UiTheme.SidebarBg
            };
            brandLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            brandLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            brandLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var lblBrand = new Label
            {
                Text = "快递对账助手",
                Font = UiTheme.FontBrand,
                ForeColor = Color.White,
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 3)
            };
            var lblSubBrand = new Label
            {
                Text = "智能资费核算与台账系统",
                Font = UiTheme.FontSmall,
                ForeColor = UiTheme.SidebarMuted,
                AutoSize = true,
                Margin = new Padding(1, 0, 0, 0)
            };
            var brandDivider = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 1,
                BackColor = UiTheme.SidebarBorder
            };
            brandLayout.Controls.Add(lblBrand, 0, 0);
            brandLayout.Controls.Add(lblSubBrand, 0, 1);
            brandPanel.Controls.Add(brandLayout);
            brandPanel.Controls.Add(brandDivider);

            // 使用身份切换卡片（客户核对端 / 网点结算端）
            var roleCard = new Panel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                BackColor = Color.FromArgb(24, 33, 47)
            };
            var roleLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                RowCount = 2,
                Padding = new Padding(12, 8, 12, 10),
                BackColor = Color.Transparent
            };
            roleLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            roleLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            roleLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var lblRoleHint = new Label
            {
                Text = "当前使用身份",
                Font = UiTheme.FontSmall,
                ForeColor = UiTheme.SidebarMuted,
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 5)
            };
            var roleTogglePanel = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                ColumnCount = 2,
                RowCount = 1,
                Height = 30,
                Margin = new Padding(0),
                BackColor = Color.Transparent
            };
            roleTogglePanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            roleTogglePanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

            _btnRoleCustomer = new Button { Text = "客户核对", Dock = DockStyle.Fill, Margin = new Padding(0, 0, 2, 0), FlatStyle = FlatStyle.Flat, Font = UiTheme.FontSmall, Cursor = Cursors.Hand };
            _btnRoleCustomer.FlatAppearance.BorderSize = 0;
            _btnRoleCustomer.Click += (_, _) => SetUsageRole(AppUsageRole.CustomerAudit, saveToConfig: true);

            _btnRoleBranch = new Button { Text = "网点结算", Dock = DockStyle.Fill, Margin = new Padding(2, 0, 0, 0), FlatStyle = FlatStyle.Flat, Font = UiTheme.FontSmall, Cursor = Cursors.Hand };
            _btnRoleBranch.FlatAppearance.BorderSize = 0;
            _btnRoleBranch.Click += (_, _) => SetUsageRole(AppUsageRole.BranchBilling, saveToConfig: true);

            roleTogglePanel.Controls.Add(_btnRoleCustomer, 0, 0);
            roleTogglePanel.Controls.Add(_btnRoleBranch, 1, 0);
            var roleDivider = new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = UiTheme.SidebarBorder };
            roleLayout.Controls.Add(lblRoleHint, 0, 0);
            roleLayout.Controls.Add(roleTogglePanel, 0, 1);
            roleCard.Controls.Add(roleLayout);
            roleCard.Controls.Add(roleDivider);

            var navHost = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(0, 12, 0, 0),
                BackColor = UiTheme.SidebarBg
            };

            AddNavCategory(navHost, "核心作业");
            AddNavItem(navHost, NavPage.Reconcile, "批量对账中心", "批量核对中心", "拖入或选择账单目录，自动识别差异并生成分析报表");
            AddNavItem(navHost, NavPage.Quote, "运费试算比价", "运费试算与比价", "多快递横向实时比价，逐项拆解首重、续重与加收公式");
            AddNavCategory(navHost, "数据与配置");
            AddNavItem(navHost, NavPage.Ledger, "内部单号台账", "内部单号台账", "历史单号检索、多格式 ERP 智能导入、SKU 标准重与维护");
            AddNavItem(navHost, NavPage.Analytics, "经营看板决策", "经营看板与决策", "月度经营趋势、换快递降本模拟测算与申诉核减追踪");
            AddNavItem(navHost, NavPage.Rules, "资费规则管理", "资费规则与系统设置", "集中查看与可视化编辑资费规则，多账套切换与备份");

            var sideFooter = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 56,
                BackColor = Color.FromArgb(24, 33, 47),
                Padding = new Padding(16, 8, 12, 8)
            };
            var footerDivider = new Panel
            {
                Dock = DockStyle.Top,
                Height = 1,
                BackColor = UiTheme.SidebarBorder
            };
            _lblSidebarStatus = new Label
            {
                Text = "● 正在初始化...",
                Font = UiTheme.FontSmall,
                ForeColor = UiTheme.SidebarMuted,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            };
            sideFooter.Controls.Add(_lblSidebarStatus);
            sideFooter.Controls.Add(footerDivider);

            _sidebarPanel.Controls.Add(navHost);
            _sidebarPanel.Controls.Add(roleCard);
            _sidebarPanel.Controls.Add(brandPanel);
            _sidebarPanel.Controls.Add(sideFooter);

            // 右侧主区域
            var rightHost = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UiTheme.PageBg
            };

            _headerPanel = new Panel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                BackColor = UiTheme.CardBg
            };
            var headerLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                RowCount = 2,
                Padding = new Padding(20, 10, 20, 10),
                BackColor = UiTheme.CardBg
            };
            headerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            headerLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            headerLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var headerDivider = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 1,
                BackColor = UiTheme.CardBorder
            };
            _lblPageTitle = new Label
            {
                Text = "批量对账中心",
                Font = UiTheme.FontPageTitle,
                ForeColor = UiTheme.TextPrimary,
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 3)
            };
            _lblPageSubtitle = new Label
            {
                Text = "",
                Font = UiTheme.FontSmall,
                ForeColor = UiTheme.TextMuted,
                AutoSize = true,
                Margin = new Padding(2, 0, 0, 0)
            };
            headerLayout.Controls.Add(_lblPageTitle, 0, 0);
            headerLayout.Controls.Add(_lblPageSubtitle, 0, 1);
            _headerPanel.Controls.Add(headerLayout);
            _headerPanel.Controls.Add(headerDivider);

            _contentHost = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UiTheme.PageBg
            };

            // 创建五大工作区视图
            _reconcileView = new ReconcileView(_db) { Dock = DockStyle.Fill };
            _quoteView = new QuoteCalculatorView { Dock = DockStyle.Fill, Visible = false };
            _ledgerView = new OrderLedgerView(_db) { Dock = DockStyle.Fill, Visible = false };
            _analyticsView = new AnalyticsView(_db) { Dock = DockStyle.Fill, Visible = false };
            _rulesView = new RateRulesView { Dock = DockStyle.Fill, Visible = false };

            _navItems[0].View = _reconcileView;
            _navItems[1].View = _quoteView;
            _navItems[2].View = _ledgerView;
            _navItems[3].View = _analyticsView;
            _navItems[4].View = _rulesView;

            _contentHost.Controls.Add(_reconcileView);
            _contentHost.Controls.Add(_quoteView);
            _contentHost.Controls.Add(_ledgerView);
            _contentHost.Controls.Add(_analyticsView);
            _contentHost.Controls.Add(_rulesView);

            rightHost.Controls.Add(_contentHost);
            rightHost.Controls.Add(_headerPanel);

            // Dock 顺序：statusStrip1(Bottom) 先占位，再 Left 导航，再 Fill 主内容
            Controls.Add(rightHost);
            Controls.Add(_sidebarPanel);
            statusStrip1.SendToBack();
            _sidebarPanel.BringToFront();
            rightHost.BringToFront();

            ResumeLayout(false);
            PerformLayout();
        }

        private static void AddNavCategory(FlowLayoutPanel host, string title)
        {
            host.Controls.Add(new Label
            {
                Text = title,
                Width = 216,
                Height = 26,
                Padding = new Padding(18, 8, 0, 0),
                Font = UiTheme.FontSmall,
                ForeColor = UiTheme.SidebarMuted,
                BackColor = UiTheme.SidebarBg,
                TextAlign = ContentAlignment.MiddleLeft
            });
        }

        private void AddNavItem(FlowLayoutPanel host, NavPage page, string navText, string title, string subtitle)
        {
            var container = new Panel
            {
                Width = 216,
                Height = 46,
                Margin = new Padding(0, 2, 0, 2),
                BackColor = UiTheme.SidebarBg
            };

            var indicator = new Panel
            {
                Dock = DockStyle.Left,
                Width = 4,
                BackColor = Color.Transparent
            };

            var btn = new Button
            {
                Text = "    " + navText,
                Dock = DockStyle.Fill,
                FlatStyle = FlatStyle.Flat,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = UiTheme.FontNav,
                ForeColor = UiTheme.SidebarText,
                BackColor = UiTheme.SidebarBg,
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.MouseOverBackColor = UiTheme.SidebarHover;
            btn.FlatAppearance.MouseDownBackColor = UiTheme.Primary;
            btn.Click += (_, _) => SwitchToPage(page);

            container.Controls.Add(btn);
            container.Controls.Add(indicator);
            host.Controls.Add(container);

            _navItems.Add(new NavButtonItem
            {
                Page = page,
                Container = container,
                Indicator = indicator,
                Button = btn,
                Title = title,
                Subtitle = subtitle
            });
        }

        private void WireCrossModuleEvents()
        {
            // 对账中心统计卡片与快捷按钮跳转
            _reconcileView.NavigateToRulesRequested += () => SwitchToPage(NavPage.Rules);
            _reconcileView.NavigateToQuoteRequested += () => SwitchToPage(NavPage.Quote);
            _reconcileView.NavigateToLedgerRequested += () => SwitchToPage(NavPage.Ledger);
            _reconcileView.ReloadRulesRequested += async () => await LoadRateRuleAsync();
            _reconcileView.CreateTemplateRequested += () => _rulesView.CreateAndLoadTemplate();
            _reconcileView.SelectRateFileRequested += () => _rulesView.SelectAndLoadRateFile();
            _reconcileView.ProgressReported += UpdateProgress;
            _reconcileView.StatusReported += UpdateStatusText;
            _reconcileView.ReconcileCompleted += async () =>
            {
                await RefreshOrderCountStatAsync();
                await _ledgerView.RefreshDataAsync();
                UpdateStatusText("批量核对完成，已生成分析报表并同步更新台账");
            };
            _reconcileView.AnomalyQuoteRequested += (_, args) => OpenQuoteWithArgs(args);
            _reconcileView.AnomalyLedgerRequested += async trackingId =>
            {
                SwitchToPage(NavPage.Ledger);
                await _ledgerView.FilterByTrackingIdAsync(trackingId);
                UpdateStatusText($"已在台账中定位单号：{trackingId}");
            };

            // 试算页状态提示与直达规则编辑
            _quoteView.StatusReported += UpdateStatusText;
            _quoteView.EditRuleRequested += (company, province) =>
            {
                SwitchToPage(NavPage.Rules);
                _rulesView.FocusCompanyAndProvince(company, province);
                UpdateStatusText($"已定位资费规则：{company} {province}");
            };

            // 单号台账联动：一键带入试算 & 数据变更刷新概览
            _ledgerView.QuoteRequested += (_, args) => OpenQuoteWithArgs(args);
            _ledgerView.DataChanged += async () => await RefreshOrderCountStatAsync();
            _ledgerView.StatusReported += UpdateStatusText;

            // 资费规则与设置页联动
            _rulesView.ReloadRulesRequested += async () => await LoadRateRuleAsync();
            _rulesView.RulesModified += () =>
            {
                var companies = ExpressTool.GetDistinctExpressCompanyNames();
                _reconcileView.UpdateRuleStats(ExpressTool.KdFreeSet.Count, companies.Count, File.Exists(Config.GetResolvedRateFilePath()));
                _quoteView.RefreshCompanies(companies);
                _lblSidebarStatus.Text = $"● 已就绪 ({companies.Count} 个 / {ExpressTool.KdFreeSet.Count} 条)";
            };
            _rulesView.RuleQuoteRequested += (_, args) => OpenQuoteWithArgs(args);
            _rulesView.CheckUpdateRequested += async () => await CheckForUpdatesAsync(CancellationToken.None, showNoUpdateDialog: true);
            _rulesView.StatusReported += UpdateStatusText;
            _rulesView.SettingsSaved += () =>
            {
                SetUsageRole(Config.UsageRole, saveToConfig: false);
                _reconcileView.ApplyConfigPreferences();
                _quoteView.ApplyDefaultDestination();
                _quoteView.CalculateQuotes(silentOnInvalidWeight: true);
            };
            _reconcileView.DisputesExported += () => _analyticsView.RefreshDisputeGrid();
            _analyticsView.StatusReported += UpdateStatusText;
            _rulesView.DatabaseChanged += async newDbPath => await SwitchDatabaseAsync(newDbPath);
            _rulesView.WorkspaceSwitched += async profile =>
            {
                await SwitchDatabaseAsync(Config.GetResolvedDatabasePath());
                SetUsageRole(profile.UsageRole, saveToConfig: false);
                await LoadRateRuleAsync();
            };
            _rulesView.NavigateToReconcileRequested += () => SwitchToPage(NavPage.Reconcile);
            _rulesView.NavigateToLedgerRequested += () => SwitchToPage(NavPage.Ledger);
            _rulesView.NavigateToQuoteRequested += () => SwitchToPage(NavPage.Quote);

            // 启动时应用当前保存的角色
            SetUsageRole(Config.UsageRole, saveToConfig: false);
        }

        private async Task SwitchDatabaseAsync(string newDbPath)
        {
            if (string.IsNullOrWhiteSpace(newDbPath)) return;
            try
            {
                _reconcileView?.CancelRunningTask();
                var dir = Path.GetDirectoryName(newDbPath);
                if (!string.IsNullOrEmpty(dir))
                    Directory.CreateDirectory(dir);

                var nextDb = new ExpressDatabase(newDbPath);
                var oldDb = _db;
                _db = nextDb;

                _reconcileView.SetDatabase(_db);
                _ledgerView.SetDatabase(_db);
                _analyticsView.SetDatabase(_db);
                oldDb?.Dispose();

                await RefreshOrderCountStatAsync();
                await _ledgerView.RefreshDataAsync();
                _rulesView.LoadSettingsToUi();
                UpdateStatusText($"已切换数据库：{newDbPath}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"切换数据库失败：{ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SetUsageRole(AppUsageRole role, bool saveToConfig)
        {
            Config.UsageRole = role;
            if (saveToConfig)
                Config.Save();

            bool isBranch = role == AppUsageRole.BranchBilling;

            // 高亮侧边栏身份按钮
            _btnRoleCustomer.BackColor = isBranch ? Color.FromArgb(40, 52, 70) : UiTheme.Primary;
            _btnRoleCustomer.ForeColor = isBranch ? UiTheme.SidebarMuted : Color.White;
            _btnRoleBranch.BackColor = isBranch ? UiTheme.Success : Color.FromArgb(40, 52, 70);
            _btnRoleBranch.ForeColor = isBranch ? Color.White : UiTheme.SidebarMuted;

            // 更新导航项标题适配当前身份
            _navItems[0].Title = isBranch ? "客户批量算价中心" : "批量对账中心";
            _navItems[0].Subtitle = isBranch ? "按客户报价表批量核算应收运费，自动生成 3 列结果" : "对比快递公司账单与协议规则，自动识别差价与异常";
            _navItems[1].Title = isBranch ? "客户报价查询与导出" : "运费试算与比价";
            _navItems[1].Subtitle = isBranch ? "快速核算指定客户运费，一键导出客户专属全国价目表" : "多快递横向实时比价，逐项拆解首重、续重与加收公式";
            _navItems[2].Title = isBranch ? "客户发货记录台账" : "内部单号台账";
            _navItems[3].Title = "经营看板与决策";
            _navItems[4].Title = isBranch ? "客户报价与系统设置" : "资费规则与系统设置";

            // 同步四大视图
            _reconcileView.ApplyRole(role);
            _quoteView.ApplyRole(role);
            _ledgerView.ApplyRole(role);
            _rulesView.ApplyRole(role);

            // 更新当前页头部标题
            var currentItem = _navItems[(int)_currentPage];
            _lblPageTitle.Text = currentItem.Title;
            _lblPageSubtitle.Text = currentItem.Subtitle;

            if (saveToConfig)
                UpdateStatusText(isBranch ? "已切换为：网点结算端" : "已切换为：客户核对端");
        }

        private void OpenQuoteWithArgs(QuoteRequestEventArgs args)
        {
            if (args == null) return;
            SwitchToPage(NavPage.Quote);
            _quoteView.ApplyQuoteAndCalculate(args.Company, args.Province, args.City, args.Weight, args.Date);
        }

        private void SwitchToPage(NavPage targetPage)
        {
            _currentPage = targetPage;
            foreach (var item in _navItems)
            {
                bool active = item.Page == targetPage;
                if (item.View != null)
                    item.View.Visible = active;

                item.Indicator.BackColor = active ? UiTheme.Primary : Color.Transparent;
                item.Button.BackColor = active ? Color.FromArgb(37, 52, 74) : UiTheme.SidebarBg;
                item.Button.ForeColor = active ? Color.White : UiTheme.SidebarText;
                item.Button.Font = active ? UiTheme.FontNavActive : UiTheme.FontNav;
                item.Button.FlatAppearance.MouseOverBackColor = active ? Color.FromArgb(37, 52, 74) : UiTheme.SidebarHover;

                if (active)
                {
                    _lblPageTitle.Text = item.Title;
                    _lblPageSubtitle.Text = item.Subtitle;
                }
            }

            if (targetPage == NavPage.Ledger)
            {
                _ = _ledgerView.EnsureLoadedAsync();
            }
            else if (targetPage == NavPage.Analytics)
            {
                _analyticsView.RefreshAll();
            }
        }

        private async void MainForm_Load(object sender, EventArgs e)
        {
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

#if !DEBUG
            if (Config.AutoCheckUpdate)
            {
                _updateCts = new CancellationTokenSource();
                _ = CheckForUpdatesAsync(_updateCts.Token, showNoUpdateDialog: false);
            }
#endif

            await RefreshOrderCountStatAsync();
            await LoadRateRuleAsync();

            // 启动时后台静默自动压缩备份数据库（每天最多一次）
            var dbFile = _db?.DatabaseFilePath;
            if (Config.AutoBackupDbOnStartup && !string.IsNullOrEmpty(dbFile))
            {
                _ = Task.Run(() =>
                {
                    try { WorkspaceProfileManager.RunStartupAutoBackupIfNeeded(dbFile); }
                    catch { /* 静默忽略启动自动备份异常 */ }
                });
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _reconcileView?.CancelRunningTask();
            _updateCts?.Cancel();
            _updateCts?.Dispose();
            _updateCts = null;
            _db?.Dispose();
            base.OnFormClosing(e);
        }

        private async Task RefreshOrderCountStatAsync()
        {
            try
            {
                var total = await _db.GetTotalCountAsync();
                if (!IsDisposed)
                {
                    _reconcileView.UpdateOrderCountStat(total);
                }
            }
            catch
            {
                // ignore
            }
        }

        private async Task LoadRateRuleAsync()
        {
            if (_isLoadingRules) return;
            _isLoadingRules = true;

            string rateFilePath = Config.GetResolvedRateFilePath();
            bool autoCreatedDefault = false;
            if (!File.Exists(rateFilePath))
            {
                try
                {
                    ExpressRateLoader.CreateTemplateFile(rateFilePath);
                    autoCreatedDefault = true;
                    _reconcileView.AppendLog($"首次使用：已自动生成默认资费模板 {rateFilePath}");
                }
                catch (Exception ex)
                {
                    _reconcileView.AppendLog($"未找到资费配置文件，且自动创建默认模板失败：{ex.Message}");
                    _reconcileView.UpdateRuleStats(0, 0, configExists: false);
                    _rulesView.RefreshRules(Array.Empty<Express>(), rateFilePath);
                    _lblSidebarStatus.Text = "● 缺少资费配置文件";
                    _lblSidebarStatus.ForeColor = Color.FromArgb(251, 191, 36);
                    UpdateStatusText("缺少资费配置文件，请在顶部引导条一键生成模板或选择已有表格");
                    _isLoadingRules = false;
                    return;
                }
            }

            try
            {
                if (!autoCreatedDefault)
                    _reconcileView.ClearLog();
                _reconcileView.AppendLog("开始加载运费规则...");
                UpdateStatusText("正在加载资费规则...");

                var (rules, companies) = await Task.Run(() =>
                {
                    ExpressRateLoader.InitializeHandlers(_reconcileView.AppendLog, UpdateProgress);
                    var loaded = ExpressRateLoader.LoadRatesFromExcel(rateFilePath);
                    return (loaded, ExpressTool.GetDistinctExpressCompanyNames());
                });

                if (IsDisposed) return;

                _reconcileView.UpdateRuleStats(rules.Count, companies.Count, configExists: true);
                _quoteView.RefreshCompanies(companies);
                _rulesView.RefreshRules(rules, rateFilePath);

                _lblSidebarStatus.Text = $"● 已就绪 ({companies.Count} 家 / {rules.Count} 条)";
                _lblSidebarStatus.ForeColor = Color.FromArgb(74, 222, 128);
                UpdateStatusText(autoCreatedDefault
                    ? $"已为新用户自动创建默认模板（{Path.GetFileName(rateFilePath)}），共加载 {rules.Count} 条示例规则"
                    : $"资费规则加载完成：{companies.Count} 家快递，共 {rules.Count} 条规则");
            }
            catch (Exception ex)
            {
                _reconcileView.AppendLog($"加载运费设置失败：{ex.Message}");
                _lblSidebarStatus.Text = "● 规则加载失败";
                _lblSidebarStatus.ForeColor = Color.FromArgb(248, 113, 113);
                MessageBox.Show($"加载运费设置失败：{ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _isLoadingRules = false;
            }
        }

        private async Task CheckForUpdatesAsync(CancellationToken cancellationToken, bool showNoUpdateDialog)
        {
            if (showNoUpdateDialog)
                UpdateStatusText("正在检查软件更新...");

            var result = await AppUpdateChecker.CheckForUpdatesAsync(Config.UpdateUrl, cancellationToken: cancellationToken);
            if (IsDisposed || !IsHandleCreated) return;

            BeginInvoke(new Action(() =>
            {
                if (IsDisposed) return;

                // 静默启动检查失败时不覆盖底部正常状态栏文字
                if (result.HasUpdate || showNoUpdateDialog)
                {
                    lblStatus.Text = result.Message;
                }

                if (showNoUpdateDialog || result.HasUpdate)
                {
                    if (result.HasUpdate)
                    {
                        var notes = string.IsNullOrWhiteSpace(result.ReleaseNotes)
                            ? ""
                            : "\n\n更新内容：\n" + (result.ReleaseNotes.Length > 360 ? result.ReleaseNotes.Substring(0, 360) + "..." : result.ReleaseNotes);
                        var canAutoDownload = !string.IsNullOrWhiteSpace(result.DownloadUrl) &&
                                              (result.DownloadUrl.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ||
                                               result.DownloadUrl.EndsWith(".zip", StringComparison.OrdinalIgnoreCase));

                        if (canAutoDownload)
                        {
                            var fileHint = !string.IsNullOrWhiteSpace(result.AssetName) ? result.AssetName : Path.GetFileName(result.DownloadUrl);
                            var choice = MessageBox.Show(
                                $"{result.Message}{notes}\n\n安装包：{fileHint}\n\n是否立即全自动下载并替换更新（完成后自动重启）？",
                                "发现新版本",
                                MessageBoxButtons.YesNo,
                                MessageBoxIcon.Information);
                            if (choice == DialogResult.Yes)
                            {
                                _ = PerformAutoUpdateAsync(result);
                            }
                        }
                        else
                        {
                            var targetUrl = !string.IsNullOrWhiteSpace(result.ReleaseUrl) ? result.ReleaseUrl : AppUpdateChecker.DefaultReleasesPageUrl;
                            var choice = MessageBox.Show(
                                $"{result.Message}{notes}\n\n是否立即打开 GitHub 发布页面下载最新版本？",
                                "发现新版本",
                                MessageBoxButtons.YesNo,
                                MessageBoxIcon.Information);
                            if (choice == DialogResult.Yes)
                                OpenExternalUrl(targetUrl);
                        }
                    }
                    else
                    {
                        MessageBox.Show(result.Message, "检查更新", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
            }));
        }

        private async Task PerformAutoUpdateAsync(UpdateCheckResult result)
        {
            using var progressForm = new ProgressForm { TitlePrefix = "下载更新" };
            using var cts = new CancellationTokenSource();
            progressForm.ResetCancellation();
            progressForm.CancellationRequested += () => { if (!cts.IsCancellationRequested) cts.Cancel(); };
            progressForm.Show(this);
            progressForm.UpdateProgress(0, $"正在连接 GitHub 下载 v{AppUpdateChecker.FormatVersion(result.RemoteVersion)}...");

            try
            {
                var progress = new Progress<(long Downloaded, long Total)>(p =>
                {
                    if (progressForm.IsDisposed || cts.IsCancellationRequested) return;
                    double dlMb = p.Downloaded / 1024d / 1024d;
                    if (p.Total > 0)
                    {
                        int pct = (int)Math.Clamp(p.Downloaded * 100L / p.Total, 0, 100);
                        double totalMb = p.Total / 1024d / 1024d;
                        progressForm.UpdateProgress(pct, $"正在下载 {result.AssetName}：{dlMb:0.0} / {totalMb:0.0} MB");
                    }
                    else
                    {
                        progressForm.UpdateProgress(50, $"正在下载 {result.AssetName}：{dlMb:0.0} MB");
                    }
                });

                var downloadedPath = await AppUpdateChecker.DownloadUpdateAsync(
                    result.DownloadUrl, result.AssetName, progress, cts.Token);

                if (IsDisposed) return;
                progressForm.UpdateProgress(100, "下载与完整性校验完成，正在自动替换并重启...");
                await Task.Delay(350);

                AppUpdateChecker.LaunchSelfReplaceAndExit(downloadedPath);
                Application.Exit();
            }
            catch (OperationCanceledException)
            {
                UpdateStatusText("已取消自动更新下载");
            }
            catch (Exception ex)
            {
                progressForm.Close();
                var fallback = MessageBox.Show(
                    $"自动下载更新失败：{ex.Message}\n\n是否改为打开浏览器前往 GitHub 发布页手动下载？",
                    "更新失败",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning);
                if (fallback == DialogResult.Yes)
                {
                    OpenExternalUrl(!string.IsNullOrWhiteSpace(result.ReleaseUrl) ? result.ReleaseUrl : AppUpdateChecker.DefaultReleasesPageUrl);
                }
            }
        }

        private static void OpenExternalUrl(string targetUrl)
        {
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = targetUrl,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"无法打开浏览器：{ex.Message}\n下载地址：{targetUrl}", "提示",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void UpdateStatusText(string text)
        {
            if (IsDisposed || !IsHandleCreated) return;
            if (InvokeRequired)
            {
                BeginInvoke(new Action<string>(UpdateStatusText), text);
                return;
            }
            lblStatus.Text = text;
        }

        private void UpdateProgress(int processed, int total)
        {
            if (IsDisposed || !IsHandleCreated) return;
            if (InvokeRequired)
            {
                BeginInvoke(new Action<int, int>(UpdateProgress), processed, total);
                return;
            }

            int safeTotal = Math.Max(1, total);
            int safeProcessed = Math.Max(0, Math.Min(processed, safeTotal));
            progressBar.Minimum = 0;
            progressBar.Maximum = safeTotal;
            progressBar.Value = safeProcessed;
            progressBar.ToolTipText = $"进度：{safeProcessed}/{safeTotal}";
        }
    }
}
