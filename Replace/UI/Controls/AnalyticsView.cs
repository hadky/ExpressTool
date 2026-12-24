using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using ExpressTools.ExcelFeeChecker;

namespace ExpressTools.UI.Controls
{
    /// <summary>
    /// 经营看板与决策中心：月度经营趋势 + 换快递降本模拟测算 + 申诉核减追踪台账
    /// </summary>
    [DesignerCategory("Code")]
    public sealed class AnalyticsView : UserControl
    {
        private ExpressDatabase _db;
        private TabControl _tabs;

        // Tab 1: 月度经营看板
        private ComboBox _cmbMonthsRange;
        private Label _kpiOrdersVal;
        private Label _kpiAmountVal;
        private Label _kpiAvgPriceVal;
        private Label _kpiRecoveredVal;
        private Panel _chartPanel;
        private List<MonthlyTrendStat> _monthlyData = new();
        private DataGridView _gridCompanies;
        private DataGridView _gridProvinces;
        private DataGridView _gridTopSkus;

        // Tab 2: 换快递降本模拟测算
        private ComboBox _cmbSimSource;
        private string _externalSimFilePath;
        private Label _lblSimFileHint;
        private Label _lblSimSummary;
        private DataGridView _gridSimCarriers;
        private DataGridView _gridSimRoutes;
        private CarrierSimulationReport _lastSimReport;

        // Tab 3: 申诉核减追踪
        private ComboBox _cmbDisputeStatus;
        private TextBox _txtDisputeSearch;
        private Label _lblDisputeSummary;
        private DataGridView _gridDisputes;

        public event Action<string> StatusReported;

        public AnalyticsView(ExpressDatabase db)
        {
            _db = db;
            BackColor = UiTheme.PageBg;
            Font = UiTheme.FontBody;
            BuildLayout();
        }

        public void SetDatabase(ExpressDatabase db)
        {
            _db = db;
            RefreshMonthSources();
            RefreshDashboard();
            RefreshDisputeGrid();
        }

        public void RefreshAll()
        {
            if (IsDisposed || _db == null) return;
            RefreshMonthSources();
            RefreshDashboard();
            RefreshDisputeGrid();
        }

        public void ShowDisputesTab()
        {
            if (_tabs != null && _tabs.TabPages.Count >= 3)
            {
                _tabs.SelectedIndex = 2;
                RefreshDisputeGrid();
            }
        }

        private void BuildLayout()
        {
            var root = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(14, 10, 14, 12),
                BackColor = UiTheme.PageBg
            };

            _tabs = new TabControl
            {
                Dock = DockStyle.Fill,
                Font = UiTheme.FontBodyBold,
                Padding = new Point(14, 5)
            };

            var tabDashboard = new TabPage("月度经营看板") { BackColor = UiTheme.PageBg, Padding = new Padding(8) };
            var tabSimulator = new TabPage("换快递降本模拟测算") { BackColor = UiTheme.PageBg, Padding = new Padding(8) };
            var tabDisputes = new TabPage("申诉核减追踪台账") { BackColor = UiTheme.PageBg, Padding = new Padding(8) };

            BuildDashboardTab(tabDashboard);
            BuildSimulatorTab(tabSimulator);
            BuildDisputesTab(tabDisputes);

            _tabs.TabPages.AddRange(new[] { tabDashboard, tabSimulator, tabDisputes });
            _tabs.SelectedIndexChanged += (_, _) =>
            {
                if (_tabs.SelectedIndex == 0) RefreshDashboard();
                else if (_tabs.SelectedIndex == 1) RefreshMonthSources();
                else if (_tabs.SelectedIndex == 2) RefreshDisputeGrid();
            };

            root.Controls.Add(_tabs);
            Controls.Add(root);
        }

        #region Tab 1: 月度经营看板

        private void BuildDashboardTab(TabPage page)
        {
            var topBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0, 2, 0, 4)
            };
            UiTheme.ApplyDpiHeight(topBar, 38);

            topBar.Controls.Add(new Label
            {
                Text = "统计周期：",
                Font = UiTheme.FontBodyBold,
                ForeColor = UiTheme.TextBody,
                AutoSize = true,
                Margin = new Padding(0, 7, 4, 0)
            });

            _cmbMonthsRange = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Width = 132,
                Font = UiTheme.FontBody,
                Margin = new Padding(0, 3, 10, 0)
            };
            _cmbMonthsRange.Items.AddRange(new object[] { "近 6 个月", "近 12 个月", "全部历史" });
            _cmbMonthsRange.SelectedIndex = 1;
            _cmbMonthsRange.SelectedIndexChanged += (_, _) => RefreshDashboard();
            topBar.Controls.Add(_cmbMonthsRange);

            var btnRefresh = new Button { Text = "刷新看板数据", Width = 114, Height = 30, Margin = new Padding(0, 1, 0, 0) };
            UiTheme.StylePrimaryButton(btnRefresh, 30);
            btnRefresh.Click += (_, _) => RefreshDashboard();
            topBar.Controls.Add(btnRefresh);

            // KPI 卡片行
            var kpiGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                ColumnCount = 4,
                RowCount = 1,
                BackColor = Color.Transparent
            };
            UiTheme.ApplyDpiHeight(kpiGrid, 84);
            for (int i = 0; i < 4; i++)
                kpiGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
            kpiGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            var (c1, v1, _) = UiTheme.CreateStatCard("周期总单量", "0 票", "来自内部单号台账", UiTheme.Primary);
            c1.AutoSize = false; c1.Dock = DockStyle.Fill; _kpiOrdersVal = v1;

            var (c2, v2, _) = UiTheme.CreateStatCard("周期总运费", "0.00 元", "账单实收合计", UiTheme.Info);
            c2.AutoSize = false; c2.Dock = DockStyle.Fill; _kpiAmountVal = v2;

            var (c3, v3, _) = UiTheme.CreateStatCard("单票平均运费", "0.00 元", "总运费 ÷ 总单量", UiTheme.Warning);
            c3.AutoSize = false; c3.Dock = DockStyle.Fill; _kpiAvgPriceVal = v3;

            var (c4, v4, _) = UiTheme.CreateStatCard("累计已追回申诉", "0.00 元", "点击查看追踪台账 →", UiTheme.Success, ShowDisputesTab);
            c4.AutoSize = false; c4.Dock = DockStyle.Fill; c4.Margin = new Padding(0); _kpiRecoveredVal = v4;

            kpiGrid.Controls.Add(c1, 0, 0);
            kpiGrid.Controls.Add(c2, 1, 0);
            kpiGrid.Controls.Add(c3, 2, 0);
            kpiGrid.Controls.Add(c4, 3, 0);

            // 月度趋势图卡片（GDI+ 自绘高清双轴柱线图）
            var chartCard = UiTheme.CreateCardPanel(new Padding(12, 8, 12, 8));
            chartCard.Dock = DockStyle.Top;
            UiTheme.ApplyDpiHeight(chartCard, 210);

            var lblChartTitle = new Label
            {
                Text = "月度总运费趋势（柱状：总运费 元，标注：单量 / 单票均价）",
                Font = UiTheme.FontBodyBold,
                ForeColor = UiTheme.TextPrimary,
                Dock = DockStyle.Top
            };
            UiTheme.ApplyDpiHeight(lblChartTitle, 24);

            _chartPanel = new Panel { Dock = DockStyle.Fill, BackColor = UiTheme.CardBg };
            UiTheme.EnableDoubleBuffering(_chartPanel);
            _chartPanel.Paint += ChartPanel_Paint;
            _chartPanel.Resize += (_, _) => _chartPanel.Invalidate();
            chartCard.Controls.Add(_chartPanel);
            chartCard.Controls.Add(lblChartTitle);

            // 下部三栏排行榜
            var bottomGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 1,
                BackColor = Color.Transparent,
                Padding = new Padding(0, 8, 0, 0)
            };
            bottomGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35f));
            bottomGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30f));
            bottomGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35f));
            bottomGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            _gridCompanies = CreateDimGrid(new[]
            {
                ("快递公司/网点", "Name", 34),
                ("单量", "OrderCount", 18),
                ("均价", "AvgUnitPrice", 20),
                ("异常率", "OverchargeRate", 28)
            });
            _gridProvinces = CreateDimGrid(new[]
            {
                ("Top 10 省份", "Name", 36),
                ("单量", "OrderCount", 22),
                ("总运费", "TotalBillAmount", 22),
                ("均价", "AvgUnitPrice", 20)
            });
            _gridTopSkus = CreateDimGrid(new[]
            {
                ("高成本 SKU", "Name", 46),
                ("单量", "OrderCount", 16),
                ("均价", "AvgUnitPrice", 19),
                ("总运费", "TotalBillAmount", 19)
            });

            bottomGrid.Controls.Add(WrapGridCard("各快递公司单量 / 均价 / 异常率", _gridCompanies), 0, 0);
            bottomGrid.Controls.Add(WrapGridCard("发货省份 Top 10", _gridProvinces), 1, 0);
            bottomGrid.Controls.Add(WrapGridCard("单票成本最高 SKU Top 15", _gridTopSkus, noRightMargin: true), 2, 0);

            var sp1 = new Panel { Dock = DockStyle.Top, Height = 8, BackColor = UiTheme.PageBg };
            var sp2 = new Panel { Dock = DockStyle.Top, Height = 8, BackColor = UiTheme.PageBg };

            page.Controls.Add(bottomGrid);
            page.Controls.Add(sp2);
            page.Controls.Add(chartCard);
            page.Controls.Add(sp1);
            page.Controls.Add(kpiGrid);
            page.Controls.Add(topBar);
        }

        private static Panel WrapGridCard(string title, DataGridView grid, bool noRightMargin = false)
        {
            var card = UiTheme.CreateCardPanel(new Padding(8, 6, 8, 6));
            card.Dock = DockStyle.Fill;
            card.Margin = new Padding(0, 0, noRightMargin ? 0 : 8, 0);
            var lbl = new Label
            {
                Text = title,
                Font = UiTheme.FontBodyBold,
                ForeColor = UiTheme.TextPrimary,
                Dock = DockStyle.Top
            };
            UiTheme.ApplyDpiHeight(lbl, 24);
            card.Controls.Add(grid);
            card.Controls.Add(lbl);
            return card;
        }

        private static DataGridView CreateDimGrid((string Header, string Prop, int Weight)[] cols)
        {
            var g = new DataGridView
            {
                Dock = DockStyle.Fill,
                AutoGenerateColumns = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                MultiSelect = false
            };
            UiTheme.StyleModernGrid(g, 26, fullRowSelect: true);
            foreach (var (header, prop, weight) in cols)
            {
                var col = new DataGridViewTextBoxColumn
                {
                    HeaderText = header,
                    DataPropertyName = prop,
                    FillWeight = weight
                };
                if (prop is "TotalBillAmount" or "AvgUnitPrice")
                {
                    col.DefaultCellStyle.Format = "0.00";
                    col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                }
                else if (prop == "OverchargeRate")
                {
                    col.DefaultCellStyle.Format = "0.0%";
                    col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                }
                else if (prop == "OrderCount")
                {
                    col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                }
                g.Columns.Add(col);
            }
            return g;
        }

        public void RefreshDashboard()
        {
            if (IsDisposed || _db == null) return;
            int months = _cmbMonthsRange?.SelectedIndex switch
            {
                0 => 6,
                1 => 12,
                _ => 0
            };

            try
            {
                var (monthly, companies, provinces, skus) = _db.GetAnalyticsSnapshot(months);
                var disputeSum = _db.GetDisputeSummary();

                _monthlyData = monthly;
                int totalOrders = monthly.Sum(m => m.OrderCount);
                decimal totalAmount = monthly.Sum(m => m.TotalBillAmount);
                decimal avgPrice = totalOrders > 0 ? totalAmount / totalOrders : 0m;

                _kpiOrdersVal.Text = $"{totalOrders:N0} 票";
                _kpiAmountVal.Text = $"{totalAmount:N2} 元";
                _kpiAvgPriceVal.Text = $"{avgPrice:0.00} 元";
                _kpiRecoveredVal.Text = $"{disputeSum.TotalRecoveredAmount:N2} 元";

                _gridCompanies.DataSource = companies;
                _gridProvinces.DataSource = provinces;
                _gridTopSkus.DataSource = skus;
                _chartPanel.Invalidate();
            }
            catch (Exception ex)
            {
                StatusReported?.Invoke($"刷新经营看板失败：{ex.Message}");
            }
        }

        private void ChartPanel_Paint(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(UiTheme.CardBg);

            if (_monthlyData == null || _monthlyData.Count == 0)
            {
                TextRenderer.DrawText(g, "暂无带日期与运费的历史台账数据，导入账单或出库记录后将自动呈现月度趋势图。",
                    UiTheme.FontBody, _chartPanel.ClientRectangle, UiTheme.TextMuted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                return;
            }

            int padLeft = 56, padRight = 24, padTop = 26, padBottom = 36;
            var rect = new Rectangle(padLeft, padTop,
                Math.Max(40, _chartPanel.Width - padLeft - padRight),
                Math.Max(40, _chartPanel.Height - padTop - padBottom));

            decimal maxVal = Math.Max(1m, _monthlyData.Max(x => x.TotalBillAmount));
            using var gridPen = new Pen(Color.FromArgb(226, 232, 240), 1f) { DashStyle = DashStyle.Dash };
            for (int i = 0; i <= 3; i++)
            {
                int y = rect.Bottom - (int)(rect.Height * i / 3.0);
                g.DrawLine(gridPen, rect.Left, y, rect.Right, y);
                var tickText = $"{(maxVal * i / 3m):N0}";
                TextRenderer.DrawText(g, tickText, UiTheme.FontSmall,
                    new Rectangle(0, y - 8, padLeft - 6, 16), UiTheme.TextMuted,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
            }

            int n = _monthlyData.Count;
            float slotW = (float)rect.Width / n;
            float barW = Math.Max(14f, Math.Min(46f, slotW * 0.56f));
            var linePts = new List<PointF>(n);

            using var barBrush = new SolidBrush(Color.FromArgb(59, 130, 246));
            using var barHiBrush = new SolidBrush(UiTheme.Primary);

            for (int i = 0; i < n; i++)
            {
                var item = _monthlyData[i];
                float cx = rect.Left + slotW * i + slotW / 2f;
                float barH = (float)(item.TotalBillAmount / maxVal) * rect.Height;
                float bx = cx - barW / 2f;
                float by = rect.Bottom - barH;

                g.FillRectangle(i == n - 1 ? barHiBrush : barBrush, bx, by, barW, Math.Max(2f, barH));
                linePts.Add(new PointF(cx, by));

                var labelTop = $"{item.TotalBillAmount:N0}";
                TextRenderer.DrawText(g, labelTop, UiTheme.FontSmall,
                    new Rectangle((int)(cx - slotW / 2f), (int)Math.Max(2, by - 18), (int)slotW, 16),
                    UiTheme.TextPrimary, TextFormatFlags.HorizontalCenter | TextFormatFlags.Bottom);

                var monthLabel = item.YearMonth.Length >= 7 ? item.YearMonth.Substring(2) : item.YearMonth;
                var subLabel = $"{monthLabel}\n均{item.AvgUnitPrice:0.0}";
                TextRenderer.DrawText(g, subLabel, UiTheme.FontSmall,
                    new Rectangle((int)(cx - slotW / 2f), rect.Bottom + 3, (int)slotW, 30),
                    UiTheme.TextMuted, TextFormatFlags.HorizontalCenter | TextFormatFlags.Top);
            }

            if (linePts.Count >= 2)
            {
                using var linePen = new Pen(UiTheme.Success, 2f);
                g.DrawLines(linePen, linePts.ToArray());
                using var dotBrush = new SolidBrush(UiTheme.Success);
                foreach (var pt in linePts)
                    g.FillEllipse(dotBrush, pt.X - 3f, pt.Y - 3f, 6f, 6f);
            }
        }

        #endregion

        #region Tab 2: 换快递降本模拟测算

        private void BuildSimulatorTab(TabPage page)
        {
            var topCard = UiTheme.CreateCardPanel(new Padding(12, 8, 12, 8));
            topCard.Dock = DockStyle.Top;
            UiTheme.ApplyDpiHeight(topCard, 74);

            var row1 = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                BackColor = Color.Transparent
            };
            UiTheme.ApplyDpiHeight(row1, 34);

            row1.Controls.Add(new Label
            {
                Text = "测算数据源：",
                Font = UiTheme.FontBodyBold,
                ForeColor = UiTheme.TextBody,
                AutoSize = true,
                Margin = new Padding(0, 6, 4, 0)
            });

            _cmbSimSource = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Width = 170,
                Font = UiTheme.FontBody,
                Margin = new Padding(0, 2, 8, 0)
            };
            _cmbSimSource.SelectedIndexChanged += (_, _) =>
            {
                if (_cmbSimSource.SelectedIndex >= 0 && _cmbSimSource.SelectedItem?.ToString() != "（使用外部文件）")
                {
                    _externalSimFilePath = null;
                    _lblSimFileHint.Text = "将直接使用内部单号台账中的有效省市与重量数据进行全快递横向重算。";
                }
            };
            row1.Controls.Add(_cmbSimSource);

            var btnPickFile = new Button { Text = "选择外部账单/出库表…", Width = 154, Height = 29, Margin = new Padding(0, 0, 10, 0) };
            UiTheme.StyleSecondaryButton(btnPickFile, 29);
            btnPickFile.Click += BtnPickSimFile_Click;
            row1.Controls.Add(btnPickFile);

            var btnRun = new Button { Text = "▶ 开始模拟测算", Width = 132, Height = 29, Margin = new Padding(0, 0, 8, 0) };
            UiTheme.StylePrimaryButton(btnRun, 29);
            btnRun.Click += BtnRunSimulation_Click;
            row1.Controls.Add(btnRun);

            var btnExport = new Button { Text = "导出测算报表 Excel", Width = 142, Height = 29, Margin = new Padding(0) };
            UiTheme.StyleSuccessButton(btnExport, 29);
            btnExport.Click += BtnExportSim_Click;
            row1.Controls.Add(btnExport);

            _lblSimFileHint = new Label
            {
                Text = "选择历史月份或外部 .xlsx / .xls / .csv 文件，使用当前资费库全部快递公司重新试算对比。",
                Font = UiTheme.FontSmall,
                ForeColor = UiTheme.TextMuted,
                Dock = DockStyle.Top,
                TextAlign = ContentAlignment.MiddleLeft
            };
            UiTheme.ApplyDpiHeight(_lblSimFileHint, 22);

            topCard.Controls.Add(_lblSimFileHint);
            topCard.Controls.Add(row1);

            var summaryCard = UiTheme.CreateCardPanel(new Padding(12, 8, 12, 8), UiTheme.SuccessBg, UiTheme.Success);
            summaryCard.Dock = DockStyle.Top;
            UiTheme.ApplyDpiHeight(summaryCard, 48);

            _lblSimSummary = new Label
            {
                Text = "点击「开始模拟测算」，即可获得整月最省钱的单家快递及「分省最优组合路由」年度降本测算。",
                Font = UiTheme.FontBodyBold,
                ForeColor = Color.FromArgb(22, 101, 52),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            };
            summaryCard.Controls.Add(_lblSimSummary);

            var split = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                SplitterWidth = 8,
                BackColor = UiTheme.PageBg
            };
            bool sReady = false;
            void SetupSplit()
            {
                if (sReady || split.Width < 500) return;
                sReady = true;
                split.Panel1MinSize = 260;
                split.Panel2MinSize = 260;
                split.SplitterDistance = (int)(split.Width * 0.48);
            }
            split.HandleCreated += (_, _) => SetupSplit();
            split.Resize += (_, _) => SetupSplit();

            _gridSimCarriers = new DataGridView
            {
                Dock = DockStyle.Fill,
                AutoGenerateColumns = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                MultiSelect = false
            };
            UiTheme.StyleModernGrid(_gridSimCarriers, 27, fullRowSelect: true);
            _gridSimCarriers.Columns.AddRange(
                new DataGridViewTextBoxColumn { HeaderText = "快递公司", DataPropertyName = "CompanyName", FillWeight = 28 },
                new DataGridViewTextBoxColumn { HeaderText = "覆盖票数", DataPropertyName = "MatchedCount", FillWeight = 16, DefaultCellStyle = { Alignment = DataGridViewContentAlignment.MiddleRight } },
                new DataGridViewTextBoxColumn { HeaderText = "模拟总价(元)", DataPropertyName = "TotalFee", FillWeight = 20, DefaultCellStyle = { Format = "0.00", Alignment = DataGridViewContentAlignment.MiddleRight } },
                new DataGridViewTextBoxColumn { HeaderText = "均价", DataPropertyName = "AvgFee", FillWeight = 16, DefaultCellStyle = { Format = "0.00", Alignment = DataGridViewContentAlignment.MiddleRight } },
                new DataGridViewTextBoxColumn { HeaderText = "较最低多花", DataPropertyName = "DiffVsBest", FillWeight = 20, DefaultCellStyle = { Format = "+0.00;-0.00;0.00", Alignment = DataGridViewContentAlignment.MiddleRight } }
            );

            _gridSimRoutes = new DataGridView
            {
                Dock = DockStyle.Fill,
                AutoGenerateColumns = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                MultiSelect = false
            };
            UiTheme.StyleModernGrid(_gridSimRoutes, 27, fullRowSelect: true);
            _gridSimRoutes.Columns.AddRange(
                new DataGridViewTextBoxColumn { HeaderText = "省份", DataPropertyName = "Province", FillWeight = 18 },
                new DataGridViewTextBoxColumn { HeaderText = "票数", DataPropertyName = "OrderCount", FillWeight = 12, DefaultCellStyle = { Alignment = DataGridViewContentAlignment.MiddleRight } },
                new DataGridViewTextBoxColumn { HeaderText = "推荐最优快递", DataPropertyName = "BestCompany", FillWeight = 22 },
                new DataGridViewTextBoxColumn { HeaderText = "最优总价", DataPropertyName = "BestTotalFee", FillWeight = 16, DefaultCellStyle = { Format = "0.00", Alignment = DataGridViewContentAlignment.MiddleRight } },
                new DataGridViewTextBoxColumn { HeaderText = "次优快递", DataPropertyName = "SecondBestCompany", FillWeight = 18 },
                new DataGridViewTextBoxColumn { HeaderText = "省钱空间", DataPropertyName = "PotentialSaving", FillWeight = 14, DefaultCellStyle = { Format = "0.00", Alignment = DataGridViewContentAlignment.MiddleRight } }
            );

            split.Panel1.Controls.Add(WrapGridCard("全快递整月总价横向对比（越靠上越省钱）", _gridSimCarriers, noRightMargin: true));
            split.Panel2.Controls.Add(WrapGridCard("分省最优路由推荐方案", _gridSimRoutes, noRightMargin: true));

            var sp1 = new Panel { Dock = DockStyle.Top, Height = 8, BackColor = UiTheme.PageBg };
            var sp2 = new Panel { Dock = DockStyle.Top, Height = 8, BackColor = UiTheme.PageBg };

            page.Controls.Add(split);
            page.Controls.Add(sp2);
            page.Controls.Add(summaryCard);
            page.Controls.Add(sp1);
            page.Controls.Add(topCard);

            RefreshMonthSources();
        }

        private void RefreshMonthSources()
        {
            if (_cmbSimSource == null || _db == null) return;
            var prev = _cmbSimSource.SelectedItem?.ToString();
            _cmbSimSource.Items.Clear();
            _cmbSimSource.Items.Add("全部月份");
            foreach (var m in _db.GetAvailableMonths())
                _cmbSimSource.Items.Add(m);
            if (!string.IsNullOrEmpty(_externalSimFilePath))
                _cmbSimSource.Items.Add("（使用外部文件）");

            int idx = !string.IsNullOrEmpty(prev) ? _cmbSimSource.FindStringExact(prev) : 0;
            _cmbSimSource.SelectedIndex = idx >= 0 ? idx : 0;
        }

        private void BtnPickSimFile_Click(object sender, EventArgs e)
        {
            using var dlg = new OpenFileDialog
            {
                Title = "选择用于换快递模拟测算的历史账单或出库表",
                Filter = "订单/账单文件 (*.xlsx;*.xls;*.csv)|*.xlsx;*.xls;*.csv|所有文件 (*.*)|*.*"
            };
            if (dlg.ShowDialog(this) != DialogResult.OK) return;

            _externalSimFilePath = dlg.FileName;
            if (!_cmbSimSource.Items.Contains("（使用外部文件）"))
                _cmbSimSource.Items.Add("（使用外部文件）");
            _cmbSimSource.SelectedItem = "（使用外部文件）";
            _lblSimFileHint.Text = $"已选外部文件：{dlg.FileName}";
        }

        private async void BtnRunSimulation_Click(object sender, EventArgs e)
        {
            if (ExpressTool.GetDistinctExpressCompanyNames().Count == 0)
            {
                MessageBox.Show(this, "当前未加载任何资费规则，请先在「资费规则管理」加载或新建报价表。",
                    "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                _lblSimSummary.Text = "正在全量重算对比所有快递公司报价，请稍候…";
                var extPath = _externalSimFilePath;
                var month = _cmbSimSource.SelectedItem?.ToString();

                var report = await Task.Run(() =>
                {
                    List<SimulationOrderInput> inputs;
                    string srcName;
                    if (!string.IsNullOrEmpty(extPath) && File.Exists(extPath))
                    {
                        inputs = CarrierSimulationService.LoadOrdersFromFile(extPath);
                        srcName = Path.GetFileName(extPath);
                    }
                    else
                    {
                        var records = _db.GetLedgerRecordsForSimulation(month);
                        inputs = CarrierSimulationService.ConvertFromLedger(records);
                        srcName = $"内部台账（{month ?? "全部月份"}）";
                    }
                    return CarrierSimulationService.SimulateOrders(inputs, srcName);
                });

                _lastSimReport = report;
                if (report.TotalOrders == 0)
                {
                    _lblSimSummary.Text = "未找到有效测算样本（需要包含目的省份和大于 0 的重量列）。";
                    _gridSimCarriers.DataSource = null;
                    _gridSimRoutes.DataSource = null;
                    return;
                }

                _gridSimCarriers.DataSource = report.CarrierRanking;
                _gridSimRoutes.DataSource = report.ProvinceRoutes;

                var extra = report.ComboSavingVsBaseline > 0m
                    ? $"  |  较原账单省 {report.ComboSavingVsBaseline:N2} 元（年化约 {report.ComboSavingVsBaseline * 12m:N0} 元）"
                    : string.Empty;
                _lblSimSummary.Text = $"样本 {report.TotalOrders:N0} 票  |  单一最低：{report.BestSingleCompany}（{report.BestSingleTotalFee:N2} 元）  |  分省最优组合：{report.OptimalComboTotalFee:N2} 元（再省 {report.ComboSavingVsBestSingle:N2} 元）{extra}";
                StatusReported?.Invoke("换快递模拟测算已完成");
            }
            catch (Exception ex)
            {
                _lblSimSummary.Text = $"模拟测算失败：{ex.Message}";
                MessageBox.Show(this, $"模拟测算失败：{ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnExportSim_Click(object sender, EventArgs e)
        {
            if (_lastSimReport == null || _lastSimReport.TotalOrders == 0)
            {
                MessageBox.Show(this, "请先执行一次模拟测算。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using var sfd = new SaveFileDialog
            {
                Title = "导出换快递降本模拟测算报表",
                Filter = "Excel 工作簿 (*.xlsx)|*.xlsx",
                FileName = $"换快递降本模拟测算_{DateTime.Now:yyyyMMdd}.xlsx"
            };
            if (sfd.ShowDialog(this) != DialogResult.OK) return;

            CarrierSimulationService.ExportSimulationReportExcel(_lastSimReport, sfd.FileName);
            if (MessageBox.Show(this, $"已导出测算报表：\n{sfd.FileName}\n\n是否立即打开查看？",
                "导出成功", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
            {
                Process.Start(new ProcessStartInfo { FileName = sfd.FileName, UseShellExecute = true });
            }
        }

        #endregion

        #region Tab 3: 申诉核减追踪台账

        private void BuildDisputesTab(TabPage page)
        {
            var topCard = UiTheme.CreateCardPanel(new Padding(12, 8, 12, 8));
            topCard.Dock = DockStyle.Top;
            UiTheme.ApplyDpiHeight(topCard, 72);

            var tools = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                BackColor = Color.Transparent
            };
            UiTheme.ApplyDpiHeight(tools, 34);

            tools.Controls.Add(new Label { Text = "状态：", Font = UiTheme.FontBodyBold, AutoSize = true, Margin = new Padding(0, 6, 4, 0) });
            _cmbDisputeStatus = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 100, Margin = new Padding(0, 2, 10, 0) };
            _cmbDisputeStatus.Items.AddRange(new object[] { "全部", "待申诉", "已核减", "已驳回" });
            _cmbDisputeStatus.SelectedIndex = 0;
            _cmbDisputeStatus.SelectedIndexChanged += (_, _) => RefreshDisputeGrid();
            tools.Controls.Add(_cmbDisputeStatus);

            _txtDisputeSearch = new TextBox { Width = 180, PlaceholderText = "搜单号/网点/分类/商品", Margin = new Padding(0, 2, 10, 0) };
            UiTheme.StyleTextBox(_txtDisputeSearch);
            _txtDisputeSearch.TextChanged += (_, _) => RefreshDisputeGrid();
            tools.Controls.Add(_txtDisputeSearch);

            var btnMarkRecovered = new Button { Text = "标记已核减", Width = 96, Height = 29, Margin = new Padding(0, 0, 6, 0) };
            UiTheme.StyleSuccessButton(btnMarkRecovered, 29);
            btnMarkRecovered.Click += (_, _) => UpdateSelectedDisputes(DisputeRecord.StatusRecovered);
            tools.Controls.Add(btnMarkRecovered);

            var btnMarkRejected = new Button { Text = "标记已驳回", Width = 96, Height = 29, Margin = new Padding(0, 0, 6, 0) };
            UiTheme.StyleSecondaryButton(btnMarkRejected, 29);
            btnMarkRejected.Click += (_, _) => UpdateSelectedDisputes(DisputeRecord.StatusRejected);
            tools.Controls.Add(btnMarkRejected);

            var btnExport = new Button { Text = "导出追踪表 Excel", Width = 128, Height = 29, Margin = new Padding(0, 0, 6, 0) };
            UiTheme.StylePrimaryButton(btnExport, 29);
            btnExport.Click += BtnExportDisputes_Click;
            tools.Controls.Add(btnExport);

            var btnDelete = new Button { Text = "删除", Width = 66, Height = 29, Margin = new Padding(0) };
            UiTheme.StyleDangerButton(btnDelete, 29);
            btnDelete.Click += BtnDeleteDisputes_Click;
            tools.Controls.Add(btnDelete);

            _lblDisputeSummary = new Label
            {
                Text = "暂无申诉核减记录。在「批量对账中心」核对完成后，点击「导出申诉核减表并入库」即可在此持续跟踪。",
                Font = UiTheme.FontSmall,
                ForeColor = UiTheme.TextMuted,
                Dock = DockStyle.Top,
                TextAlign = ContentAlignment.MiddleLeft
            };
            UiTheme.ApplyDpiHeight(_lblDisputeSummary, 22);

            topCard.Controls.Add(_lblDisputeSummary);
            topCard.Controls.Add(tools);

            var gridCard = UiTheme.CreateCardPanel(new Padding(8));
            gridCard.Dock = DockStyle.Fill;

            _gridDisputes = new DataGridView
            {
                Dock = DockStyle.Fill,
                AutoGenerateColumns = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None,
                ScrollBars = ScrollBars.Both,
                MultiSelect = true
            };
            UiTheme.StyleModernGrid(_gridDisputes, 28, fullRowSelect: true);
            _gridDisputes.Columns.AddRange(
                new DataGridViewTextBoxColumn { HeaderText = "状态", DataPropertyName = "StatusDisplay", Width = 72 },
                new DataGridViewTextBoxColumn { HeaderText = "异常分类", DataPropertyName = "Category", Width = 96 },
                new DataGridViewTextBoxColumn { HeaderText = "快递单号", DataPropertyName = "TrackingId", Width = 152 },
                new DataGridViewTextBoxColumn { HeaderText = "网点/快递", DataPropertyName = "EntityName", Width = 110 },
                new DataGridViewTextBoxColumn { HeaderText = "省份", DataPropertyName = "Province", Width = 64 },
                new DataGridViewTextBoxColumn { HeaderText = "账单价", DataPropertyName = "BillAmount", Width = 70, DefaultCellStyle = { Format = "0.00", Alignment = DataGridViewContentAlignment.MiddleRight } },
                new DataGridViewTextBoxColumn { HeaderText = "核对价", DataPropertyName = "CalculatedAmount", Width = 70, DefaultCellStyle = { Format = "0.00", Alignment = DataGridViewContentAlignment.MiddleRight } },
                new DataGridViewTextBoxColumn { HeaderText = "预期核减", DataPropertyName = "ClaimAmount", Width = 78, DefaultCellStyle = { Format = "0.00", Alignment = DataGridViewContentAlignment.MiddleRight, Font = UiTheme.FontBodyBold } },
                new DataGridViewTextBoxColumn { HeaderText = "已追回", DataPropertyName = "ActualRecovered", Width = 74, DefaultCellStyle = { Format = "0.00", Alignment = DataGridViewContentAlignment.MiddleRight } },
                new DataGridViewTextBoxColumn { HeaderText = "举证说明", DataPropertyName = "Evidence", Width = 280 },
                new DataGridViewTextBoxColumn { HeaderText = "备注", DataPropertyName = "Remark", Width = 150 }
            );
            _gridDisputes.CellFormatting += (_, e) =>
            {
                if (e.RowIndex < 0 || _gridDisputes.Rows[e.RowIndex].DataBoundItem is not DisputeRecord d) return;
                if (d.Status == DisputeRecord.StatusRecovered)
                    _gridDisputes.Rows[e.RowIndex].DefaultCellStyle.BackColor = UiTheme.SuccessBg;
                else if (d.Status == DisputeRecord.StatusRejected)
                    _gridDisputes.Rows[e.RowIndex].DefaultCellStyle.BackColor = UiTheme.SubtleBg;
                else
                    _gridDisputes.Rows[e.RowIndex].DefaultCellStyle.BackColor = Color.FromArgb(255, 247, 237);
            };
            gridCard.Controls.Add(_gridDisputes);

            var sp = new Panel { Dock = DockStyle.Top, Height = 8, BackColor = UiTheme.PageBg };
            page.Controls.Add(gridCard);
            page.Controls.Add(sp);
            page.Controls.Add(topCard);
        }

        public void RefreshDisputeGrid()
        {
            if (IsDisposed || _db == null || _gridDisputes == null) return;
            var status = _cmbDisputeStatus.SelectedIndex switch
            {
                1 => DisputeRecord.StatusPending,
                2 => DisputeRecord.StatusRecovered,
                3 => DisputeRecord.StatusRejected,
                _ => "All"
            };
            var list = _db.QueryDisputeRecords(status, _txtDisputeSearch.Text);
            _gridDisputes.DataSource = list;

            var sum = _db.GetDisputeSummary();
            _lblDisputeSummary.Text = $"总计 {sum.TotalCount:N0} 笔  |  待申诉：{sum.PendingCount:N0} 笔（{sum.PendingClaimAmount:N2} 元）  |  已核减追回：{sum.RecoveredCount:N0} 笔（{sum.TotalRecoveredAmount:N2} 元）  |  已驳回：{sum.RejectedCount:N0} 笔";
        }

        private List<long> GetSelectedDisputeIds() =>
            _gridDisputes.SelectedRows.Cast<DataGridViewRow>()
                .Select(r => r.DataBoundItem as DisputeRecord)
                .Where(d => d != null)
                .Select(d => d.Id)
                .ToList();

        private void UpdateSelectedDisputes(string newStatus)
        {
            var ids = GetSelectedDisputeIds();
            if (ids.Count == 0)
            {
                MessageBox.Show(this, "请先选择至少一条申诉记录。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            _db.UpdateDisputeStatus(ids, newStatus);
            RefreshDisputeGrid();
            RefreshDashboard();
        }

        private void BtnDeleteDisputes_Click(object sender, EventArgs e)
        {
            var ids = GetSelectedDisputeIds();
            if (ids.Count == 0) return;
            if (MessageBox.Show(this, $"确定要删除选中的 {ids.Count} 条申诉追踪记录吗？",
                "确认删除", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;
            _db.DeleteDisputeRecords(ids);
            RefreshDisputeGrid();
        }

        private void BtnExportDisputes_Click(object sender, EventArgs e)
        {
            var list = _db.QueryDisputeRecords("All", _txtDisputeSearch.Text);
            if (list.Count == 0)
            {
                MessageBox.Show(this, "当前没有可导出的申诉追踪记录。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using var sfd = new SaveFileDialog
            {
                Title = "导出申诉核减追踪表",
                Filter = "Excel 工作簿 (*.xlsx)|*.xlsx",
                FileName = $"申诉核减追踪表_{DateTime.Now:yyyyMMdd}.xlsx"
            };
            if (sfd.ShowDialog(this) != DialogResult.OK) return;

            BillingExportService.ExportDisputeRecordsExcel(list, sfd.FileName);
            if (MessageBox.Show(this, $"已导出：\n{sfd.FileName}\n\n是否立即打开查看？",
                "导出成功", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
            {
                Process.Start(new ProcessStartInfo { FileName = sfd.FileName, UseShellExecute = true });
            }
        }

        #endregion
    }
}
