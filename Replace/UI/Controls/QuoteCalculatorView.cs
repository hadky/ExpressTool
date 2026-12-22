using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using ExpressTools.ExcelFeeChecker;
using ExpressTools.helper;

namespace ExpressTools.UI.Controls
{
    [DesignerCategory("Code")]
    public sealed class QuoteCalculatorView : UserControl
    {
        private sealed class QuoteRowItem
        {
            public int Rank { get; set; }
            public string RankText => Rank > 0 ? $"#{Rank}" : "-";
            public string Company { get; set; }
            public decimal RoundedWeight { get; set; }
            public decimal FirstFee { get; set; }
            public decimal ExtraFee { get; set; }
            public decimal AdditionalFee { get; set; }
            public decimal TotalFee { get; set; }
            public string TotalFeeText => IsValid ? $"{TotalFee:0.##} 元" : (Status ?? "无匹配规则");
            public string DiffText { get; set; }
            public string Status { get; set; }
            public bool IsValid { get; set; }
            public FeeCalculationResult Detail { get; set; }
        }

        private static readonly decimal[] QuickWeights = { 0.5m, 1m, 2m, 3m, 5m, 10m, 20m };

        // 输入控件
        private ComboBox _cmbProvince;
        private ComboBox _cmbCity;
        private Label _lblCompanyField;
        private ComboBox _cmbCompany;
        private TextBox _txtWeight;
        private DateTimePicker _dtpDate;
        private CheckBox _chkOnlySelected;
        private CheckBox _chkAutoCalc;
        private Button _btnCalculate;
        private Button _btnExportAll;
        private Label _lblRankingTitle;
        private readonly List<Button> _quickWeightButtons = new();
        private bool _isBranchRole;

        // 最优方案/客户核算横幅
        private Panel _bestBanner;
        private Panel _bestAccent;
        private Label _lblBestTag;
        private Label _lblBestCompany;
        private Label _lblPriceTag;
        private Label _lblBestPrice;
        private Label _lblBestSummary;
        private Label _lblSavings;

        // 排行榜与明细
        private DataGridView _gridRanking;
        private RichTextBox _richDetail;
        private Button _btnCopyDetail;
        private Button _btnCopyTable;

        private bool _suppressAutoCalc;
        private bool _isExporting;
        private List<QuoteRowItem> _currentRows = new();

        public event Action<string> StatusReported;
        public event Action<string, string> EditRuleRequested;

        public QuoteCalculatorView()
        {
            BackColor = UiTheme.PageBg;
            Font = UiTheme.FontBody;
            BuildLayout();
            InitializeProvinceCity();
        }

        private void BuildLayout()
        {
            var root = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(16, 12, 16, 14),
                BackColor = UiTheme.PageBg
            };

            // 1. 试算条件卡片（固定 DPI 高度 + 单行不换行，彻底杜绝 AutoSize 撑出大片空白）
            var filterCard = UiTheme.CreateCardPanel(new Padding(14, 8, 14, 8));
            filterCard.Dock = DockStyle.Top;
            UiTheme.ApplyDpiHeight(filterCard, 124);

            // 第一行：省/市/日期/重量/按钮
            var row1 = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0, 2, 0, 0)
            };
            UiTheme.ApplyDpiHeight(row1, 36);

            row1.Controls.Add(MakeFieldLabel("收件省"));
            _cmbProvince = new ComboBox { Width = 100, DropDownStyle = ComboBoxStyle.DropDown };
            UiTheme.StyleComboBox(_cmbProvince);
            _cmbProvince.SelectedIndexChanged += CmbProvince_SelectedIndexChanged;
            row1.Controls.Add(_cmbProvince);

            row1.Controls.Add(MakeFieldLabel("收件市", 12));
            _cmbCity = new ComboBox { Width = 128, DropDownStyle = ComboBoxStyle.DropDown };
            UiTheme.StyleComboBox(_cmbCity);
            _cmbCity.SelectedIndexChanged += TriggerAutoCalculate;
            row1.Controls.Add(_cmbCity);

            row1.Controls.Add(MakeFieldLabel("重量(kg)", 12));
            _txtWeight = new TextBox { Width = 78, Text = "2.55" };
            UiTheme.StyleTextBox(_txtWeight);
            _txtWeight.KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    CalculateQuotes();
                }
            };
            _txtWeight.TextChanged += (_, _) => HighlightMatchingQuickWeight();
            row1.Controls.Add(_txtWeight);

            row1.Controls.Add(MakeFieldLabel("发货日期", 12));
            _dtpDate = new DateTimePicker { Width = 120, Format = DateTimePickerFormat.Short, Font = UiTheme.FontBody };
            _dtpDate.ValueChanged += TriggerAutoCalculate;
            row1.Controls.Add(_dtpDate);

            _btnCalculate = new Button { Text = "立即试算", Width = 96, Height = 30, Margin = new Padding(14, -2, 6, 0) };
            UiTheme.StylePrimaryButton(_btnCalculate, 30);
            _btnCalculate.Click += (_, _) => CalculateQuotes();
            row1.Controls.Add(_btnCalculate);

            _btnExportAll = new Button { Text = "导出全国最优表", Width = 142, Height = 30, Margin = new Padding(0, -2, 0, 0) };
            UiTheme.StyleSecondaryButton(_btnExportAll, 30);
            _btnExportAll.Click += BtnExportAll_Click;
            row1.Controls.Add(_btnExportAll);

            // 第二行：结算对象与选项
            var row2 = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0, 3, 0, 0)
            };
            UiTheme.ApplyDpiHeight(row2, 34);
            _lblCompanyField = MakeFieldLabel("快递公司");
            row2.Controls.Add(_lblCompanyField);
            _cmbCompany = new ComboBox { Width = 160, DropDownStyle = ComboBoxStyle.DropDownList };
            UiTheme.StyleComboBox(_cmbCompany);
            _cmbCompany.SelectedIndexChanged += TriggerAutoCalculate;
            row2.Controls.Add(_cmbCompany);

            _chkOnlySelected = new CheckBox
            {
                Text = "仅计算选中对象",
                AutoSize = true,
                Font = UiTheme.FontBody,
                ForeColor = UiTheme.TextBody,
                Margin = new Padding(14, 4, 16, 0),
                Cursor = Cursors.Hand
            };
            _chkOnlySelected.CheckedChanged += TriggerAutoCalculate;
            row2.Controls.Add(_chkOnlySelected);

            _chkAutoCalc = new CheckBox
            {
                Text = "条件变化自动试算",
                AutoSize = true,
                Checked = true,
                Font = UiTheme.FontBody,
                ForeColor = UiTheme.TextBody,
                Margin = new Padding(0, 4, 0, 0),
                Cursor = Cursors.Hand
            };
            row2.Controls.Add(_chkAutoCalc);

            // 第三行：快捷重量胶囊
            var row3 = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0, 3, 0, 0)
            };
            UiTheme.ApplyDpiHeight(row3, 34);
            row3.Controls.Add(MakeFieldLabel("快捷重量"));
            foreach (var w in QuickWeights)
            {
                var btn = new Button
                {
                    Text = $"{w:0.##} kg",
                    Width = 64,
                    Height = 28,
                    Tag = w,
                    Margin = new Padding(0, 0, 6, 0)
                };
                UiTheme.StylePillButton(btn, false);
                btn.Height = 28;
                btn.Click += (_, _) =>
                {
                    _txtWeight.Text = w.ToString("0.##");
                    HighlightMatchingQuickWeight();
                    CalculateQuotes();
                };
                _quickWeightButtons.Add(btn);
                row3.Controls.Add(btn);
            }

            // WinForms DockTop 添加顺序：先加底部行，最后加顶部行
            filterCard.Controls.Add(row3);
            filterCard.Controls.Add(row2);
            filterCard.Controls.Add(row1);

            // 2. 最优方案 / 客户核算横幅
            _bestBanner = UiTheme.CreateCardPanel(new Padding(0), UiTheme.SuccessBg, Color.FromArgb(187, 247, 208));
            _bestBanner.Dock = DockStyle.Top;
            UiTheme.ApplyDpiHeight(_bestBanner, 66);

            _bestAccent = new Panel { Dock = DockStyle.Left, Width = 5, BackColor = UiTheme.Success };
            var bestBody = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 2,
                Padding = new Padding(14, 8, 16, 8),
                BackColor = Color.Transparent
            };
            bestBody.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
            bestBody.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 26));
            bestBody.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32));
            bestBody.RowStyles.Add(new RowStyle(SizeType.Percent, 40));
            bestBody.RowStyles.Add(new RowStyle(SizeType.Percent, 60));

            _lblBestTag = new Label
            {
                Text = "当前最优推荐方案",
                Font = UiTheme.FontSmall,
                ForeColor = Color.FromArgb(21, 128, 61),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.BottomLeft
            };
            _lblBestCompany = new Label
            {
                Text = "等待试算...",
                Font = new Font(UiTheme.FontFamilyName, 13.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(20, 83, 45),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            };

            _lblPriceTag = new Label
            {
                Text = "预计最低总价",
                Font = UiTheme.FontSmall,
                ForeColor = Color.FromArgb(21, 128, 61),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.BottomLeft
            };
            _lblBestPrice = new Label
            {
                Text = "-- 元",
                Font = new Font(UiTheme.FontFamilyName, 13.5f, FontStyle.Bold),
                ForeColor = UiTheme.Success,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            };

            _lblSavings = new Label
            {
                Text = "",
                Font = UiTheme.FontBodyBold,
                ForeColor = Color.FromArgb(21, 128, 61),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.BottomRight
            };
            _lblBestSummary = new Label
            {
                Text = "选择条件后自动计算",
                Font = UiTheme.FontSmall,
                ForeColor = Color.FromArgb(22, 101, 52),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleRight
            };

            bestBody.Controls.Add(_lblBestTag, 0, 0);
            bestBody.Controls.Add(_lblBestCompany, 0, 1);
            bestBody.Controls.Add(_lblPriceTag, 1, 0);
            bestBody.Controls.Add(_lblBestPrice, 1, 1);
            bestBody.Controls.Add(_lblSavings, 2, 0);
            bestBody.Controls.Add(_lblBestSummary, 2, 1);

            _bestBanner.Controls.Add(bestBody);
            _bestBanner.Controls.Add(_bestAccent);

            // 3. 左右分栏：比价排行榜 + 公式拆解明细
            var split = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                SplitterWidth = 8,
                BackColor = UiTheme.PageBg
            };
            bool splitInitialized = false;
            void ConfigureSplitSizes()
            {
                if (splitInitialized || split.Width < 720) return;
                splitInitialized = true;
                split.Panel1MinSize = 400;
                split.Panel2MinSize = 240;
                int desired = (int)(split.Width * 0.64);
                split.SplitterDistance = Math.Max(split.Panel1MinSize, Math.Min(desired, split.Width - split.Panel2MinSize - split.SplitterWidth));
            }
            split.HandleCreated += (_, _) => ConfigureSplitSizes();
            split.Resize += (_, _) => ConfigureSplitSizes();

            // 左侧排行榜卡片
            var rankCard = UiTheme.CreateCardPanel(new Padding(12, 10, 12, 10));
            rankCard.Dock = DockStyle.Fill;

            var rankHeader = new TableLayoutPanel { Dock = DockStyle.Top, Height = 30, ColumnCount = 3 };
            rankHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            rankHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 114));
            rankHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 112));
            _lblRankingTitle = new Label
            {
                Text = "全快递资费比价排行（点击行查看计费拆解）",
                Font = UiTheme.FontCardTitle,
                ForeColor = UiTheme.TextPrimary,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            };
            rankHeader.Controls.Add(_lblRankingTitle, 0, 0);
            var btnEditRule = new Button { Text = "查看/编辑规则", Dock = DockStyle.Fill, Margin = new Padding(0, 1, 6, 2) };
            UiTheme.StyleSecondaryButton(btnEditRule, 0);
            btnEditRule.Click += (_, _) =>
            {
                var item = _gridRanking.SelectedRows.Count > 0 ? _gridRanking.SelectedRows[0].DataBoundItem as QuoteRowItem : _currentRows.FirstOrDefault();
                var targetCompany = item?.Company ?? _cmbCompany.Text;
                EditRuleRequested?.Invoke(targetCompany, _cmbProvince.Text.Trim());
            };
            rankHeader.Controls.Add(btnEditRule, 1, 0);
            _btnCopyTable = new Button { Text = "复制比价表", Dock = DockStyle.Fill, Margin = new Padding(0, 1, 0, 2) };
            UiTheme.StyleSecondaryButton(_btnCopyTable, 0);
            _btnCopyTable.Click += BtnCopyTable_Click;
            rankHeader.Controls.Add(_btnCopyTable, 2, 0);

            _gridRanking = new DataGridView
            {
                Dock = DockStyle.Fill,
                AutoGenerateColumns = false,
                MultiSelect = false
            };
            UiTheme.StyleModernGrid(_gridRanking, 32, fullRowSelect: true);
            ConfigureRankingColumns();
            _gridRanking.SelectionChanged += GridRanking_SelectionChanged;
            _gridRanking.CellFormatting += GridRanking_CellFormatting;

            rankCard.Controls.Add(_gridRanking);
            rankCard.Controls.Add(rankHeader);
            split.Panel1.Controls.Add(rankCard);

            // 右侧公式拆解卡片
            var detailCard = UiTheme.CreateCardPanel(new Padding(12, 10, 12, 10));
            detailCard.Dock = DockStyle.Fill;

            var detailHeader = new TableLayoutPanel { Dock = DockStyle.Top, Height = 30, ColumnCount = 2 };
            detailHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            detailHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96));
            detailHeader.Controls.Add(new Label
            {
                Text = "计费公式拆解明细",
                Font = UiTheme.FontCardTitle,
                ForeColor = UiTheme.TextPrimary,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            }, 0, 0);
            _btnCopyDetail = new Button { Text = "复制明细", Dock = DockStyle.Fill, Margin = new Padding(0, 1, 0, 2) };
            UiTheme.StyleSecondaryButton(_btnCopyDetail, 0);
            _btnCopyDetail.Click += (_, _) =>
            {
                if (!string.IsNullOrEmpty(_richDetail.Text))
                    Clipboard.SetText(_richDetail.Text);
            };
            detailHeader.Controls.Add(_btnCopyDetail, 1, 0);

            _richDetail = new RichTextBox
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = UiTheme.SubtleBg,
                ForeColor = UiTheme.TextPrimary,
                Font = new Font(UiTheme.FontFamilyName, 9.5f),
                Padding = new Padding(8)
            };

            detailCard.Controls.Add(_richDetail);
            detailCard.Controls.Add(detailHeader);
            split.Panel2.Controls.Add(detailCard);

            var spacer1 = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = UiTheme.PageBg };
            var spacer2 = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = UiTheme.PageBg };

            root.Controls.Add(split);
            root.Controls.Add(spacer2);
            root.Controls.Add(_bestBanner);
            root.Controls.Add(spacer1);
            root.Controls.Add(filterCard);
            Controls.Add(root);
        }

        private void ConfigureRankingColumns()
        {
            // 全部采用 Fill + 合理 FillWeight，彻底消除左侧表格水平滚动条和半截文字
            _gridRanking.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            _gridRanking.ScrollBars = ScrollBars.Vertical;
            _gridRanking.Columns.AddRange(
                new DataGridViewTextBoxColumn { Name = "RankText", HeaderText = "排名", DataPropertyName = "RankText", FillWeight = 46, MinimumWidth = 44, DefaultCellStyle = { Alignment = DataGridViewContentAlignment.MiddleCenter } },
                new DataGridViewTextBoxColumn { Name = "Company", HeaderText = "快递公司", DataPropertyName = "Company", FillWeight = 132, MinimumWidth = 100 },
                new DataGridViewTextBoxColumn { Name = "RoundedWeight", HeaderText = "计费重", DataPropertyName = "RoundedWeight", FillWeight = 78, MinimumWidth = 68, DefaultCellStyle = { Format = "0.##kg", Alignment = DataGridViewContentAlignment.MiddleRight } },
                new DataGridViewTextBoxColumn { Name = "FirstFee", HeaderText = "首重", DataPropertyName = "FirstFee", FillWeight = 56, MinimumWidth = 48, DefaultCellStyle = { Format = "0.##", Alignment = DataGridViewContentAlignment.MiddleRight } },
                new DataGridViewTextBoxColumn { Name = "ExtraFee", HeaderText = "续重", DataPropertyName = "ExtraFee", FillWeight = 56, MinimumWidth = 48, DefaultCellStyle = { Format = "0.##", Alignment = DataGridViewContentAlignment.MiddleRight } },
                new DataGridViewTextBoxColumn { Name = "AdditionalFee", HeaderText = "加收", DataPropertyName = "AdditionalFee", FillWeight = 52, MinimumWidth = 44, DefaultCellStyle = { Format = "0.##", Alignment = DataGridViewContentAlignment.MiddleRight } },
                new DataGridViewTextBoxColumn { Name = "TotalFeeText", HeaderText = "预计总价", DataPropertyName = "TotalFeeText", FillWeight = 82, MinimumWidth = 72, DefaultCellStyle = { Alignment = DataGridViewContentAlignment.MiddleRight, Font = UiTheme.FontBodyBold } },
                new DataGridViewTextBoxColumn { Name = "DiffText", HeaderText = "较最优", DataPropertyName = "DiffText", FillWeight = 72, MinimumWidth = 60, DefaultCellStyle = { Alignment = DataGridViewContentAlignment.MiddleRight } }
            );
        }

        public void ApplyRole(AppUsageRole role)
        {
            _isBranchRole = role == AppUsageRole.BranchBilling;
            _suppressAutoCalc = true;
            try
            {
                if (_isBranchRole)
                {
                    _lblCompanyField.Text = "结算客户";
                    _chkOnlySelected.Text = "仅计算选中客户";
                    _chkOnlySelected.Checked = true;
                    _btnExportAll.Text = "导出当前客户报价表";
                    _lblRankingTitle.Text = "客户报价核算明细（点击行查看计费拆解）";
                    _gridRanking.Columns["Company"].HeaderText = "结算客户";
                    _gridRanking.Columns["TotalFeeText"].HeaderText = "预计报价";
                    // 网点模式下隐藏"排名"和"较最优"，避免误将不同客户互相比较
                    _gridRanking.Columns["RankText"].Visible = false;
                    _gridRanking.Columns["DiffText"].Visible = false;

                    _bestBanner.BackColor = UiTheme.InfoBg;
                    _bestAccent.BackColor = UiTheme.Info;
                    _lblBestTag.Text = "当前客户报价核算";
                    _lblBestTag.ForeColor = Color.FromArgb(12, 74, 110);
                    _lblPriceTag.Text = "预计应收运费";
                    _lblPriceTag.ForeColor = Color.FromArgb(12, 74, 110);
                    _lblBestCompany.ForeColor = Color.FromArgb(12, 74, 110);
                    _lblBestPrice.ForeColor = UiTheme.Info;
                    _lblSavings.ForeColor = Color.FromArgb(12, 74, 110);
                    _lblBestSummary.ForeColor = Color.FromArgb(12, 74, 110);
                }
                else
                {
                    _lblCompanyField.Text = "快递公司";
                    _chkOnlySelected.Text = "仅计算选中对象";
                    _chkOnlySelected.Checked = false;
                    _btnExportAll.Text = "导出全国最优表";
                    _lblRankingTitle.Text = "全快递资费比价排行（点击行查看计费拆解）";
                    _gridRanking.Columns["Company"].HeaderText = "快递公司";
                    _gridRanking.Columns["TotalFeeText"].HeaderText = "预计总价";
                    _gridRanking.Columns["RankText"].Visible = true;
                    _gridRanking.Columns["DiffText"].Visible = true;

                    _bestBanner.BackColor = UiTheme.SuccessBg;
                    _bestAccent.BackColor = UiTheme.Success;
                    _lblBestTag.Text = "当前最优推荐方案";
                    _lblBestTag.ForeColor = Color.FromArgb(21, 128, 61);
                    _lblPriceTag.Text = "预计最低总价";
                    _lblPriceTag.ForeColor = Color.FromArgb(21, 128, 61);
                    _lblBestCompany.ForeColor = Color.FromArgb(20, 83, 45);
                    _lblBestPrice.ForeColor = UiTheme.Success;
                    _lblSavings.ForeColor = Color.FromArgb(21, 128, 61);
                    _lblBestSummary.ForeColor = Color.FromArgb(22, 101, 52);
                }
            }
            finally
            {
                _suppressAutoCalc = false;
            }

            if (ExpressTool.KdFreeSet.Count > 0)
                CalculateQuotes(silentOnInvalidWeight: true);
        }

        private static Label MakeFieldLabel(string text, int leftMargin = 0)
        {
            return new Label
            {
                Text = text,
                AutoSize = true,
                Font = UiTheme.FontBodyBold,
                ForeColor = UiTheme.TextBody,
                Margin = new Padding(leftMargin, 6, 6, 0)
            };
        }

        public void ApplyDefaultDestination()
        {
            InitializeProvinceCity();
        }

        private void InitializeProvinceCity()
        {
            _suppressAutoCalc = true;
            try
            {
                _cmbProvince.Items.Clear();
                foreach (var prov in CityDict.ProvinceCityDict.Keys)
                    _cmbProvince.Items.Add(prov);

                var defaultProv = AppHelpers.NormalizeRegion(Config.DefaultProvince);
                int idx = !string.IsNullOrEmpty(defaultProv) ? _cmbProvince.FindStringExact(defaultProv) : -1;
                if (idx < 0 && _cmbProvince.Items.Count > 0) idx = 0;

                if (idx >= 0)
                {
                    _cmbProvince.SelectedIndex = idx;
                    PopulateCities(_cmbProvince.Text);
                    var defaultCity = Config.DefaultCity?.Trim();
                    if (!string.IsNullOrEmpty(defaultCity))
                    {
                        int cityIdx = _cmbCity.FindStringExact(defaultCity);
                        if (cityIdx < 0) cityIdx = _cmbCity.FindString(AppHelpers.NormalizeRegion(defaultCity));
                        if (cityIdx >= 0) _cmbCity.SelectedIndex = cityIdx;
                    }
                }
            }
            finally
            {
                _suppressAutoCalc = false;
            }
        }

        private void CmbProvince_SelectedIndexChanged(object sender, EventArgs e)
        {
            PopulateCities(_cmbProvince.Text);
            TriggerAutoCalculate(sender, e);
        }

        private void PopulateCities(string province)
        {
            _cmbCity.Items.Clear();
            if (!string.IsNullOrEmpty(province) && CityDict.ProvinceCityDict.TryGetValue(province, out var cities))
            {
                foreach (var c in cities)
                    _cmbCity.Items.Add(c);
                if (_cmbCity.Items.Count > 0)
                    _cmbCity.SelectedIndex = 0;
            }
        }

        private void TriggerAutoCalculate(object sender, EventArgs e)
        {
            if (_suppressAutoCalc || !_chkAutoCalc.Checked)
                return;
            if (ExpressTool.KdFreeSet.Count > 0)
                CalculateQuotes(silentOnInvalidWeight: true);
        }

        private void HighlightMatchingQuickWeight()
        {
            bool parsed = decimal.TryParse(_txtWeight.Text.Trim(), out var w);
            foreach (var btn in _quickWeightButtons)
            {
                var bw = (decimal)btn.Tag;
                UiTheme.StylePillButton(btn, parsed && Math.Abs(w - bw) < 0.0001m);
                btn.Height = 28;
            }
        }

        public void RefreshCompanies(IEnumerable<string> companies)
        {
            _suppressAutoCalc = true;
            try
            {
                var previous = _cmbCompany.SelectedItem as string;
                _cmbCompany.Items.Clear();
                foreach (var name in companies ?? Enumerable.Empty<string>())
                {
                    if (!string.IsNullOrWhiteSpace(name))
                        _cmbCompany.Items.Add(name);
                }

                if (!string.IsNullOrEmpty(previous))
                {
                    int idx = _cmbCompany.FindStringExact(previous);
                    if (idx >= 0) _cmbCompany.SelectedIndex = idx;
                }
                if (_cmbCompany.SelectedIndex < 0 && _cmbCompany.Items.Count > 0)
                    _cmbCompany.SelectedIndex = 0;
            }
            finally
            {
                _suppressAutoCalc = false;
            }

            if (_cmbCompany.Items.Count > 0)
                CalculateQuotes(silentOnInvalidWeight: true);
        }

        /// <summary>
        /// 供其他模块（单号台账、资费规则）一键带入参数并立即试算比价
        /// </summary>
        public void ApplyQuoteAndCalculate(
            string company,
            string province,
            string city,
            decimal weight,
            DateTime? date = null)
        {
            _suppressAutoCalc = true;
            try
            {
                if (!string.IsNullOrWhiteSpace(province))
                {
                    var normProv = AppHelpers.NormalizeRegion(province);
                    int pIdx = _cmbProvince.FindStringExact(normProv);
                    if (pIdx >= 0)
                    {
                        _cmbProvince.SelectedIndex = pIdx;
                        PopulateCities(normProv);
                    }
                    else
                    {
                        _cmbProvince.Text = normProv;
                    }
                }

                if (!string.IsNullOrWhiteSpace(city))
                {
                    var rawCity = city.Trim();
                    var normCity = AppHelpers.NormalizeRegion(rawCity);
                    int cIdx = _cmbCity.FindStringExact(rawCity);
                    if (cIdx < 0 && !string.IsNullOrEmpty(normCity))
                        cIdx = _cmbCity.FindString(normCity);
                    if (cIdx >= 0)
                        _cmbCity.SelectedIndex = cIdx;
                    else
                        _cmbCity.Text = rawCity;
                }

                if (!string.IsNullOrWhiteSpace(company))
                {
                    int coIdx = _cmbCompany.FindStringExact(company.Trim());
                    if (coIdx >= 0)
                        _cmbCompany.SelectedIndex = coIdx;
                }

                _txtWeight.Text = weight > 0 ? weight.ToString("0.##") : "1";
                var targetDate = date ?? DateTime.Today;
                if (targetDate >= _dtpDate.MinDate && targetDate <= _dtpDate.MaxDate)
                    _dtpDate.Value = targetDate;

                _chkOnlySelected.Checked = false;
            }
            finally
            {
                _suppressAutoCalc = false;
            }

            HighlightMatchingQuickWeight();
            CalculateQuotes(silentOnInvalidWeight: true);
            StatusReported?.Invoke($"已带入试算：{province}{city} · {weight:0.##}kg");
        }

        public void CalculateQuotes(bool silentOnInvalidWeight = false)
        {
            if (!decimal.TryParse(_txtWeight.Text.Trim(), out var weight) || weight <= 0)
            {
                if (!silentOnInvalidWeight)
                {
                    MessageBox.Show("请输入有效的正数重量（kg）。", "提示",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    _txtWeight.Focus();
                }
                return;
            }

            var province = _cmbProvince.Text.Trim();
            var city = _cmbCity.Text.Trim();
            var date = _dtpDate.Value;

            IEnumerable<string> targets;
            if (_chkOnlySelected.Checked && !string.IsNullOrWhiteSpace(_cmbCompany.Text))
            {
                targets = new[] { _cmbCompany.Text };
            }
            else
            {
                targets = ExpressTool.GetDistinctExpressCompanyNames();
            }

            var rawItems = new List<QuoteRowItem>();
            foreach (var company in targets)
            {
                var calc = ExpressTool.CalculateDetailed(company, province, city, weight, date);
                rawItems.Add(new QuoteRowItem
                {
                    Company = company,
                    IsValid = calc.IsValid,
                    RoundedWeight = calc.IsValid ? calc.RoundedWeight : 0m,
                    FirstFee = calc.IsValid ? calc.FirstFee : 0m,
                    ExtraFee = calc.IsValid ? calc.ExtraFee : 0m,
                    AdditionalFee = calc.IsValid ? calc.AdditionalFee : 0m,
                    TotalFee = calc.IsValid ? calc.TotalFee : 0m,
                    Status = calc.IsValid ? "匹配成功" : (calc.ErrorMessage ?? "无规则"),
                    Detail = calc
                });
            }

            var validOrdered = rawItems.Where(x => x.IsValid).OrderBy(x => x.TotalFee).ToList();
            var invalidItems = rawItems.Where(x => !x.IsValid).OrderBy(x => x.Company).ToList();

            decimal? minFee = validOrdered.Count > 0 ? validOrdered[0].TotalFee : null;
            for (int i = 0; i < validOrdered.Count; i++)
            {
                validOrdered[i].Rank = i + 1;
                var diff = validOrdered[i].TotalFee - minFee.Value;
                validOrdered[i].DiffText = i == 0 ? "最低价" : $"+{diff:0.##} 元";
            }

            foreach (var inv in invalidItems)
            {
                inv.Rank = 0;
                inv.DiffText = "--";
            }

            _currentRows = validOrdered.Concat(invalidItems).ToList();
            _gridRanking.DataSource = null;
            _gridRanking.DataSource = _currentRows;

            // 更新最优方案 / 客户核算横幅
            _lblBestSummary.Text = $"{province}{(string.IsNullOrEmpty(city) ? "" : " · " + city)}  |  {weight:0.##} kg  |  {date:yyyy-MM-dd}";
            if (validOrdered.Count > 0)
            {
                if (_isBranchRole)
                {
                    var selected = validOrdered.FirstOrDefault(x => string.Equals(x.Company, _cmbCompany.Text, StringComparison.OrdinalIgnoreCase)) ?? validOrdered[0];
                    _lblBestCompany.Text = selected.Company;
                    _lblBestPrice.Text = $"{selected.TotalFee:0.##} 元";
                    _lblSavings.Text = _chkOnlySelected.Checked ? "按该客户协议价计算" : $"共核算 {validOrdered.Count} 位客户";
                }
                else
                {
                    _lblBestCompany.Text = validOrdered[0].Company;
                    _lblBestPrice.Text = $"{validOrdered[0].TotalFee:0.##} 元";
                    if (validOrdered.Count > 1)
                    {
                        var saveNext = validOrdered[1].TotalFee - validOrdered[0].TotalFee;
                        var saveMax = validOrdered[^1].TotalFee - validOrdered[0].TotalFee;
                        _lblSavings.Text = saveNext > 0
                            ? $"比次优省 {saveNext:0.##} 元 | 月发千单较最贵省 {saveMax * 1000m:N0} 元"
                            : (saveMax > 0 ? $"多家同价最优 | 月发千单较最贵省 {saveMax * 1000m:N0} 元" : "多家同价最优");
                    }
                    else
                    {
                        _lblSavings.Text = "唯一匹配规则";
                    }
                }

                _gridRanking.Rows[0].Selected = true;
                ShowDetailForItem(validOrdered[0]);
            }
            else
            {
                _lblBestCompany.Text = "无匹配资费规则";
                _lblBestPrice.Text = "-- 元";
                _lblSavings.Text = "";
                _richDetail.Text = "当前目的地与日期下未匹配到可用资费规则，请检查「资费规则管理」页面中的省份、城市和有效期配置。";
            }
        }

        private void GridRanking_SelectionChanged(object sender, EventArgs e)
        {
            if (_gridRanking.SelectedRows.Count == 0)
                return;
            if (_gridRanking.SelectedRows[0].DataBoundItem is QuoteRowItem item)
                ShowDetailForItem(item);
        }

        private void ShowDetailForItem(QuoteRowItem item)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"【{item.Company}】");
            if (item.IsValid && item.Detail != null)
            {
                var r = item.Detail.Rule;
                if (r != null)
                {
                    sb.AppendLine($"匹配区域：{r.省份}{(string.IsNullOrEmpty(r.市) ? "（全省通用）" : " · " + r.市)}");
                    sb.AppendLine($"规则来源：{r.Remark}");
                    if (r.生效日期 != DateTime.MinValue || r.过期日期 != DateTime.MaxValue)
                        sb.AppendLine($"有效期：{r.生效日期:yyyy-MM-dd} 至 {r.过期日期:yyyy-MM-dd}");
                }
                sb.AppendLine(new string('-', 32));
                sb.AppendLine(item.Detail.Description);
            }
            else
            {
                sb.AppendLine($"状态：{item.Status}");
            }

            _richDetail.Text = sb.ToString();
        }

        private void GridRanking_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= _currentRows.Count)
                return;

            var item = _currentRows[e.RowIndex];
            var row = _gridRanking.Rows[e.RowIndex];
            if (item.Rank == 1 && item.IsValid && !_isBranchRole)
            {
                row.DefaultCellStyle.BackColor = UiTheme.SuccessBg;
                row.DefaultCellStyle.ForeColor = Color.FromArgb(20, 83, 45);
            }
            else if (!item.IsValid)
            {
                row.DefaultCellStyle.BackColor = UiTheme.SubtleBg;
                row.DefaultCellStyle.ForeColor = UiTheme.TextMuted;
            }
        }

        private void BtnCopyTable_Click(object sender, EventArgs e)
        {
            if (_currentRows.Count == 0)
                return;

            var sb = new StringBuilder();
            sb.AppendLine("排名\t快递公司\t计费重(kg)\t首重费\t续重费\t加收\t预计总价\t较最优差价\t状态");
            foreach (var r in _currentRows)
            {
                sb.AppendLine($"{r.RankText}\t{r.Company}\t{r.RoundedWeight:0.##}\t{r.FirstFee:0.##}\t{r.ExtraFee:0.##}\t{r.AdditionalFee:0.##}\t{r.TotalFee:0.##}\t{r.DiffText}\t{r.Status}");
            }
            Clipboard.SetText(sb.ToString());
            StatusReported?.Invoke("已复制全快递比价表到剪贴板");
        }

        private async void BtnExportAll_Click(object sender, EventArgs e)
        {
            if (_isExporting) return;

            if (ExpressTool.KdFreeSet.Count == 0)
            {
                MessageBox.Show("尚未加载资费规则，无法导出报价表。", "提示",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (_isBranchRole)
            {
                var customer = _cmbCompany.SelectedItem as string;
                if (string.IsNullOrWhiteSpace(customer))
                {
                    MessageBox.Show("请先选择要导出报价表的客户。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                using var save = new SaveFileDialog
                {
                    Filter = "Excel 文件(*.xlsx)|*.xlsx",
                    FileName = $"{customer}_专属报价表_{DateTime.Now:yyyyMMdd}.xlsx"
                };
                if (save.ShowDialog(this) != DialogResult.OK)
                    return;

                _isExporting = true;
                _btnExportAll.Enabled = false;
                try
                {
                    StatusReported?.Invoke($"正在生成 {customer} 专属报价表...");
                    var targetDate = _dtpDate.Value;
                    await Task.Run(() => Eppplushelpr.ExportSingleCompanyRatesToFile(save.FileName, customer, targetDate));
                    if (!IsDisposed)
                    {
                        StatusReported?.Invoke($"已导出 {customer} 报价表");
                        MessageBox.Show($"客户「{customer}」全国 1~30kg 专属报价表已导出：\n{save.FileName}",
                            "导出完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"导出客户报价表失败：{ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                finally
                {
                    _isExporting = false;
                    if (!IsDisposed) _btnExportAll.Enabled = true;
                }
                return;
            }

            _isExporting = true;
            _btnExportAll.Enabled = false;
            try
            {
                StatusReported?.Invoke("正在计算全国各省 1~30kg 最优资费...");
                var targetDate = _dtpDate.Value;
                var optimalDict = await Task.Run(() =>
                    ExpressTool.GetOptimalFeeForProvincesAndWeights(null, targetDate));

                if (!IsDisposed)
                {
                    Eppplushelpr.ExportToExcelFinal(optimalDict);
                    StatusReported?.Invoke("全国最优资费表导出流程完成");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"生成全国最优资费表失败：{ex.Message}", "错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _isExporting = false;
                if (!IsDisposed)
                    _btnExportAll.Enabled = true;
            }
        }
    }
}
