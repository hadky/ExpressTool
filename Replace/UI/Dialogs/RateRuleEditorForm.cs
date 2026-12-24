using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using ExpressTools.ExcelFeeChecker;
using ExpressTools.helper;

namespace ExpressTools.UI.Dialogs
{
    /// <summary>
    /// 3 步引导式可视化资费规则新增/编辑弹窗
    /// 内置 8 套从简单到复杂的分类计费模板、快捷调价工具、实时大白话资费解读与多档试算核验
    /// </summary>
    [DesignerCategory("Code")]
    public sealed class RateRuleEditorForm : Form
    {
        private sealed class IntervalRow
        {
            public decimal MaxWeight { get; set; }
            public decimal FirstWeight { get; set; }
            public decimal FirstFee { get; set; }
            public decimal ExtraWeight { get; set; }
            public decimal ExtraFee { get; set; }
            public string PlainText { get; set; } = string.Empty;
        }

        private sealed class AdditionalRow
        {
            public decimal StartWeight { get; set; }
            public string EndWeightText { get; set; }
            public decimal Fee { get; set; }
            public bool IsPerKg { get; set; }
            public string PlainText { get; set; } = string.Empty;
        }

        private bool _isRefreshingPlainText;

        public sealed class RatePresetInfo
        {
            public string Key { get; init; }
            public string Category { get; init; }
            public string Name { get; init; }
            public string Description { get; init; }
            public override string ToString() => $"[{Category}] {Name}";
        }

        public static readonly IReadOnlyList<RatePresetInfo> AllPresets = new List<RatePresetInfo>
        {
            new() { Key = "flat_plus_extra", Category = "常用基础", Name = "通票一口价 + 超重续重", Description = "≤3kg 一口价 2.5 元；>3kg 按首重 3kg=2.5 元，超出每 1kg 收 0.8 元" },
            new() { Key = "first1_extra1", Category = "常用基础", Name = "标准首重 1kg + 续重", Description = "首重 1kg=3.5 元，超出每 1kg 收 1.0 元（最常见通用报价）" },
            new() { Key = "half_kg", Category = "常用基础", Name = "半公斤阶梯计费 (0.5kg)", Description = "首重 1kg=4.0 元，超出每 0.5kg 收 1.2 元（适合小件精密计费）" },
            new() { Key = "ecom_3tier", Category = "电商多段阶梯", Name = "电商 3 段小件一口价 + 续重", Description = "0.5kg内 1.5 元；0.5~1kg 1.8 元；1~3kg 2.5 元；3kg以上起步 2.5 元 + 每 1kg 0.7 元" },
            new() { Key = "ecom_5tier_zero", Category = "电商多段阶梯", Name = "电商 5 段精细阶梯 + 大货全重", Description = "1/2/3/5kg 分段一口价；5kg以上起步 3.09 元 + 全重每 1kg 收 0.69 元（首重填 0）" },
            new() { Key = "zero_first_perkg", Category = "电商多段阶梯", Name = "操作费 + 全重按公斤", Description = "不限重，固定操作费 2.5 元 + 全重每 1kg 收 0.5 元（大件/快运常用）" },
            new() { Key = "remote_perkg", Category = "偏远与附加费", Name = "偏远地区 + 阶梯每kg加收", Description = "首重 1kg=12 元 + 续重 6 元；3~10kg 每kg加收 2 元，满 10kg 每kg加收 3 元" },
            new() { Key = "dual_surcharge", Category = "偏远与附加费", Name = "常规价 + 旺季/超重双加收", Description = "≤3kg 1.9 元；>3kg 续重 0.8 元/kg；0~5kg 每票加收 0.3 元 + 满 10kg 每票加收 5 元" }
        };

        private readonly bool _isEditMode;
        private readonly bool _isBranchRole;
        private readonly ToolTip _toolTip = new();

        private ComboBox _cmbCompany;
        private ComboBox _cmbRemark;
        private TextBox _txtRegionGroup;
        private ComboBox _cmbProvince;
        private ComboBox _cmbCity;
        private CheckBox _chkNoStart;
        private DateTimePicker _dtpEffective;
        private CheckBox _chkNoEnd;
        private DateTimePicker _dtpExpiry;

        private ComboBox _cmbPresets;
        private Label _lblPresetDesc;

        private DataGridView _gridIntervals;
        private BindingList<IntervalRow> _intervalRows = new();

        private DataGridView _gridAdditional;
        private BindingList<AdditionalRow> _additionalRows = new();

        private RichTextBox _richPlainExplain;
        private TextBox _txtTestWeight;
        private Label _lblTestResult;
        private Label _lblMultiPreview;

        public List<Express> ResultRules { get; private set; } = new();

        public RateRuleEditorForm(
            Express existingRule,
            IEnumerable<string> existingCompanies,
            IEnumerable<string> existingRemarks,
            bool isBranchRole = false)
        {
            _isEditMode = existingRule != null;
            _isBranchRole = isBranchRole;

            InitializeLayout(existingCompanies, existingRemarks);
            if (_isEditMode)
                LoadRule(existingRule);
            else
                LoadDefaults();

            RecalculatePreview();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _toolTip.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeLayout(IEnumerable<string> existingCompanies, IEnumerable<string> existingRemarks)
        {
            var roleWord = _isBranchRole ? "客户" : "快递/网点";
            Text = _isEditMode ? $"编辑资费规则（{roleWord}） - 向导模式" : $"新增资费规则（{roleWord}） - 向导模式";
            ClientSize = new Size(920, 750);
            MinimumSize = new Size(820, 660);
            StartPosition = FormStartPosition.CenterParent;
            BackColor = UiTheme.PageBg;
            Font = UiTheme.FontBody;
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = true;
            MinimizeBox = false;

            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 5,
                Padding = new Padding(14, 10, 14, 10),
                BackColor = UiTheme.PageBg
            };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, UiTheme.Scale(this, 134))); // ① 基本信息
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, UiTheme.Scale(this, 78)));  // ② 模板选择库
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));                       // ② 分段区间 + 加收规则（上下分栏）
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, UiTheme.Scale(this, 148))); // ③ 大白话解读 + 实时试算
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, UiTheme.Scale(this, 44)));  // 底部按钮

            // === ① 基本信息卡片 ===
            var infoCard = UiTheme.CreateCardPanel(new Padding(14, 8, 14, 8));
            infoCard.Dock = DockStyle.Fill;
            infoCard.Margin = new Padding(0, 0, 0, 8);

            var lblStep1 = MakeStepTitle($"① 基本信息：设置{roleWord}、覆盖地区与有效期");
            var infoGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 4,
                RowCount = 3,
                BackColor = Color.Transparent
            };
            infoGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100));
            infoGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            infoGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 106));
            infoGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            infoGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 33.33f));
            infoGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 33.33f));
            infoGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 33.34f));

            _cmbCompany = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDown, Margin = new Padding(0, 3, 14, 3) };
            UiTheme.StyleComboBox(_cmbCompany);
            foreach (var c in (existingCompanies ?? Enumerable.Empty<string>()).Where(s => !string.IsNullOrWhiteSpace(s)).Distinct().OrderBy(s => s))
                _cmbCompany.Items.Add(c);

            _cmbRemark = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDown, Margin = new Padding(0, 3, 0, 3) };
            UiTheme.StyleComboBox(_cmbRemark);
            foreach (var r in (existingRemarks ?? Enumerable.Empty<string>()).Where(s => !string.IsNullOrWhiteSpace(s)).Distinct().OrderBy(s => s))
                _cmbRemark.Items.Add(r);

            var provPanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = _isEditMode ? 1 : 2, Margin = new Padding(0, 2, 14, 2) };
            provPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            _cmbProvince = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDown, Margin = new Padding(0, 1, 0, 1) };
            UiTheme.StyleComboBox(_cmbProvince);
            _cmbProvince.Items.Add("默认");
            foreach (var p in CityDict.ProvinceCityDict.Keys)
                _cmbProvince.Items.Add(p);
            _cmbProvince.SelectedIndexChanged += (_, _) => PopulateCities(_cmbProvince.Text);
            provPanel.Controls.Add(_cmbProvince, 0, 0);

            if (!_isEditMode)
            {
                provPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96));
                var cmbQuickRegion = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(4, 1, 0, 1) };
                UiTheme.StyleComboBox(cmbQuickRegion);
                cmbQuickRegion.Items.AddRange(new object[] { "快捷选区", "江浙沪", "华南四省", "华北三地", "东北三省", "偏远五省", "全国默认" });
                cmbQuickRegion.SelectedIndex = 0;
                cmbQuickRegion.SelectedIndexChanged += (_, _) =>
                {
                    switch (cmbQuickRegion.SelectedIndex)
                    {
                        case 1: _cmbProvince.Text = "江苏|浙江|上海"; _txtRegionGroup.Text = "江浙沪"; break;
                        case 2: _cmbProvince.Text = "广东|广西|福建|海南"; _txtRegionGroup.Text = "华南"; break;
                        case 3: _cmbProvince.Text = "北京|天津|河北"; _txtRegionGroup.Text = "华北"; break;
                        case 4: _cmbProvince.Text = "辽宁|吉林|黑龙江"; _txtRegionGroup.Text = "东北"; break;
                        case 5: _cmbProvince.Text = "新疆|西藏|青海|宁夏|甘肃"; _txtRegionGroup.Text = "偏远地区"; break;
                        case 6: _cmbProvince.Text = "默认"; _txtRegionGroup.Text = "全国默认"; break;
                    }
                    cmbQuickRegion.SelectedIndex = 0;
                };
                _toolTip.SetToolTip(cmbQuickRegion, "一键填入多个省份，自动用 | 分隔批量生成规则");
                provPanel.Controls.Add(cmbQuickRegion, 1, 0);
            }

            _cmbCity = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDown, Margin = new Padding(0, 3, 0, 3) };
            UiTheme.StyleComboBox(_cmbCity);

            var dateStartPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Margin = new Padding(0, 2, 10, 0) };
            _chkNoStart = new CheckBox { Text = "不限", AutoSize = true, Checked = true, Margin = new Padding(0, 3, 6, 0) };
            _dtpEffective = new DateTimePicker { Width = 112, Format = DateTimePickerFormat.Short, Enabled = false };
            _chkNoStart.CheckedChanged += (_, _) => _dtpEffective.Enabled = !_chkNoStart.Checked;
            dateStartPanel.Controls.Add(_chkNoStart);
            dateStartPanel.Controls.Add(_dtpEffective);

            var dateEndPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Margin = new Padding(0, 2, 0, 0) };
            _chkNoEnd = new CheckBox { Text = "长期", AutoSize = true, Checked = true, Margin = new Padding(0, 3, 6, 0) };
            _dtpExpiry = new DateTimePicker { Width = 112, Format = DateTimePickerFormat.Short, Enabled = false };
            _chkNoEnd.CheckedChanged += (_, _) => _dtpExpiry.Enabled = !_chkNoEnd.Checked;
            dateEndPanel.Controls.Add(_chkNoEnd);
            dateEndPanel.Controls.Add(_dtpExpiry);

            infoGrid.Controls.Add(MakeLabel($"{roleWord}名称 *"), 0, 0);
            infoGrid.Controls.Add(_cmbCompany, 1, 0);
            infoGrid.Controls.Add(MakeLabel("工作表/分组"), 2, 0);
            infoGrid.Controls.Add(_cmbRemark, 3, 0);
            infoGrid.Controls.Add(MakeLabel("目的省份 *"), 0, 1);
            infoGrid.Controls.Add(provPanel, 1, 1);
            infoGrid.Controls.Add(MakeLabel("城市(空=全省)"), 2, 1);
            infoGrid.Controls.Add(_cmbCity, 3, 1);
            infoGrid.Controls.Add(MakeLabel("生效日期"), 0, 2);
            infoGrid.Controls.Add(dateStartPanel, 1, 2);
            infoGrid.Controls.Add(MakeLabel("过期日期"), 2, 2);
            infoGrid.Controls.Add(dateEndPanel, 3, 2);

            infoCard.Controls.Add(infoGrid);
            infoCard.Controls.Add(lblStep1);

            // === ② 分类模板库（含 8 套简单/复杂模板 + 一句话说明） ===
            var presetCard = UiTheme.CreateCardPanel(new Padding(14, 7, 14, 6), Color.FromArgb(239, 246, 255), Color.FromArgb(191, 219, 254));
            presetCard.Dock = DockStyle.Fill;
            presetCard.Margin = new Padding(0, 0, 0, 8);

            var presetTop = new FlowLayoutPanel { Dock = DockStyle.Top, WrapContents = false, BackColor = Color.Transparent };
            UiTheme.ApplyDpiHeight(presetTop, 32);
            presetTop.Controls.Add(new Label
            {
                Text = "② 一键套用计费模板：",
                AutoSize = true,
                Font = UiTheme.FontBodyBold,
                ForeColor = UiTheme.Primary,
                Margin = new Padding(0, 5, 6, 0)
            });

            _cmbPresets = new ComboBox { Width = 285, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(0, 2, 8, 0) };
            UiTheme.StyleComboBox(_cmbPresets);
            foreach (var p in AllPresets)
                _cmbPresets.Items.Add(p);
            _cmbPresets.SelectedIndexChanged += (_, _) =>
            {
                if (_cmbPresets.SelectedItem is RatePresetInfo info && _lblPresetDesc != null)
                    _lblPresetDesc.Text = $"模板说明：{info.Description}";
            };
            presetTop.Controls.Add(_cmbPresets);

            var btnApplyPreset = new Button { Text = "套用所选模板", Width = 104, Height = 26, Margin = new Padding(0, 1, 14, 0) };
            UiTheme.StylePrimaryButton(btnApplyPreset, 26);
            btnApplyPreset.Click += (_, _) =>
            {
                if (_cmbPresets.SelectedItem is RatePresetInfo info)
                    ApplyPreset(info.Key);
            };
            presetTop.Controls.Add(btnApplyPreset);

            void AddQuickChip(string label, string key)
            {
                var chip = new Button { Text = label, AutoSize = true, Height = 24, Padding = new Padding(6, 0, 6, 0), Margin = new Padding(0, 2, 5, 0) };
                UiTheme.StylePillButton(chip, false);
                chip.Height = 24;
                chip.Click += (_, _) => ApplyPreset(key);
                presetTop.Controls.Add(chip);
            }
            AddQuickChip("通票+续重", "flat_plus_extra");
            AddQuickChip("电商3段", "ecom_3tier");
            AddQuickChip("电商5段", "ecom_5tier_zero");
            AddQuickChip("双加收", "dual_surcharge");

            var btnFaq = new Button { Text = "？ 大白话说明", Width = 104, Height = 24, Margin = new Padding(10, 2, 0, 0) };
            UiTheme.StylePillButton(btnFaq, true);
            btnFaq.Height = 24;
            btnFaq.Click += (_, _) => MessageBox.Show(ExpressTool.PlainChineseFaqText, "资费计费规则大白话说明", MessageBoxButtons.OK, MessageBoxIcon.Information);
            presetTop.Controls.Add(btnFaq);

            _lblPresetDesc = new Label
            {
                Dock = DockStyle.Fill,
                Font = UiTheme.FontSmall,
                ForeColor = Color.FromArgb(30, 64, 175),
                TextAlign = ContentAlignment.MiddleLeft,
                Text = "新手建议：先在上方选一个最接近的模板套用，再直接在下方表格里改数字即可；底部会实时用大白话翻译给你核对。"
            };

            presetCard.Controls.Add(_lblPresetDesc);
            presetCard.Controls.Add(presetTop);

            // === ② 明细编辑区（区间表 + 加收表） ===
            var gridsSplit = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Horizontal,
                SplitterWidth = 8,
                BackColor = UiTheme.PageBg,
                Margin = new Padding(0, 0, 0, 8)
            };
            bool splitReady = false;
            void ConfigureSplit()
            {
                if (splitReady || gridsSplit.Height < 220) return;
                splitReady = true;
                gridsSplit.Panel1MinSize = 110;
                gridsSplit.Panel2MinSize = 85;
                gridsSplit.SplitterDistance = Math.Max(120, (int)(gridsSplit.Height * 0.60));
            }
            gridsSplit.HandleCreated += (_, _) => ConfigureSplit();
            gridsSplit.Resize += (_, _) => ConfigureSplit();

            // 分段重量区间卡片
            var intervalCard = UiTheme.CreateCardPanel(new Padding(12, 8, 12, 8));
            intervalCard.Dock = DockStyle.Fill;

            var intervalHeader = new FlowLayoutPanel { Dock = DockStyle.Top, WrapContents = false, BackColor = Color.Transparent, Padding = new Padding(0, 0, 0, 4) };
            UiTheme.ApplyDpiHeight(intervalHeader, 32);
            intervalHeader.Controls.Add(new Label
            {
                Text = "分段计费区间",
                AutoSize = true,
                Font = UiTheme.FontCardTitle,
                ForeColor = UiTheme.TextPrimary,
                Margin = new Padding(0, 5, 10, 0)
            });

            _txtRegionGroup = new TextBox { Width = 118, PlaceholderText = "区域备注(可选)", Margin = new Padding(0, 2, 10, 0) };
            UiTheme.StyleTextBox(_txtRegionGroup);
            intervalHeader.Controls.Add(_txtRegionGroup);

            Button MakeToolBtn(string text, int w, Action onClick, bool success = false)
            {
                var b = new Button { Text = text, Width = w, Height = 26, Margin = new Padding(0, 1, 6, 0) };
                if (success) UiTheme.StyleSuccessButton(b, 26);
                else UiTheme.StyleSecondaryButton(b, 26);
                b.Click += (_, _) => onClick();
                return b;
            }

            intervalHeader.Controls.Add(MakeToolBtn("＋ 一口价段", 86, () =>
            {
                decimal nextMax = _intervalRows.Count == 0 ? 1m : (_intervalRows.Where(r => r.MaxWeight > 0).Select(r => r.MaxWeight).DefaultIfEmpty(1m).Max() + 1m);
                _intervalRows.Add(new IntervalRow { MaxWeight = nextMax, FirstWeight = nextMax, FirstFee = 2.5m, ExtraWeight = 0m, ExtraFee = 0m });
                RecalculatePreview();
            }, success: true));
            intervalHeader.Controls.Add(MakeToolBtn("＋ 首续重段", 86, () =>
            {
                _intervalRows.Add(new IntervalRow { MaxWeight = 0, FirstWeight = 1, FirstFee = 4, ExtraWeight = 1, ExtraFee = 1.5m });
                RecalculatePreview();
            }, success: true));
            intervalHeader.Controls.Add(MakeToolBtn("＋ 起步+全重", 90, () =>
            {
                _intervalRows.Add(new IntervalRow { MaxWeight = 0, FirstWeight = 0, FirstFee = 2.5m, ExtraWeight = 1, ExtraFee = 0.6m });
                RecalculatePreview();
            }));
            intervalHeader.Controls.Add(MakeToolBtn("复制段", 64, CloneSelectedInterval));
            intervalHeader.Controls.Add(MakeToolBtn("+0.5元", 62, () => AdjustAllIntervalFees(0.5m)));
            intervalHeader.Controls.Add(MakeToolBtn("-0.5元", 62, () => AdjustAllIntervalFees(-0.5m)));
            intervalHeader.Controls.Add(MakeToolBtn("删除", 54, () =>
            {
                if (_gridIntervals.CurrentRow?.DataBoundItem is IntervalRow row)
                {
                    _intervalRows.Remove(row);
                    RecalculatePreview();
                }
            }));

            _gridIntervals = new DataGridView
            {
                Dock = DockStyle.Fill,
                AutoGenerateColumns = false,
                ReadOnly = false,
                EditMode = DataGridViewEditMode.EditOnEnter
            };
            UiTheme.StyleModernGrid(_gridIntervals, 28, fullRowSelect: false);
            _gridIntervals.ReadOnly = false;
            _gridIntervals.Columns.AddRange(
                new DataGridViewTextBoxColumn { HeaderText = "上限(kg, 0=不封顶)", DataPropertyName = "MaxWeight", Width = 122 },
                new DataGridViewTextBoxColumn { HeaderText = "首重(kg, 0=全重)", DataPropertyName = "FirstWeight", Width = 114 },
                new DataGridViewTextBoxColumn { HeaderText = "首/起步价(元)", DataPropertyName = "FirstFee", Width = 104 },
                new DataGridViewTextBoxColumn { HeaderText = "步长(kg, 0=一口价)", DataPropertyName = "ExtraWeight", Width = 124 },
                new DataGridViewTextBoxColumn { HeaderText = "续重单价(元)", DataPropertyName = "ExtraFee", Width = 98 },
                new DataGridViewTextBoxColumn { HeaderText = "本段大白话解读（自动生成）", DataPropertyName = "PlainText", ReadOnly = true, AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, DefaultCellStyle = { BackColor = Color.FromArgb(248, 250, 252), ForeColor = UiTheme.Primary } }
            );
            _gridIntervals.DataSource = _intervalRows;
            _gridIntervals.CellValueChanged += (_, _) => { if (!_isRefreshingPlainText) RecalculatePreview(); };
            _gridIntervals.DataError += (_, e) => { e.ThrowException = false; };

            intervalCard.Controls.Add(_gridIntervals);
            intervalCard.Controls.Add(intervalHeader);
            gridsSplit.Panel1.Controls.Add(intervalCard);

            // 可选附加费卡片
            var addCard = UiTheme.CreateCardPanel(new Padding(12, 8, 12, 8));
            addCard.Dock = DockStyle.Fill;

            var addHeader = new FlowLayoutPanel { Dock = DockStyle.Top, WrapContents = false, BackColor = Color.Transparent, Padding = new Padding(0, 0, 0, 4) };
            UiTheme.ApplyDpiHeight(addHeader, 32);
            addHeader.Controls.Add(new Label
            {
                Text = "可选额外加收规则（旺季/超重/偏远等）",
                AutoSize = true,
                Font = UiTheme.FontCardTitle,
                ForeColor = UiTheme.TextPrimary,
                Margin = new Padding(0, 5, 14, 0)
            });
            addHeader.Controls.Add(MakeToolBtn("＋ 按票固定加收", 114, () =>
            {
                _additionalRows.Add(new AdditionalRow { StartWeight = 0, EndWeightText = "", Fee = 1m, IsPerKg = false });
                RecalculatePreview();
            }));
            addHeader.Controls.Add(MakeToolBtn("＋ 按公斤加收", 104, () =>
            {
                _additionalRows.Add(new AdditionalRow { StartWeight = 3, EndWeightText = "", Fee = 2m, IsPerKg = true });
                RecalculatePreview();
            }));
            addHeader.Controls.Add(MakeToolBtn("删除选中", 76, () =>
            {
                if (_gridAdditional.CurrentRow?.DataBoundItem is AdditionalRow row)
                {
                    _additionalRows.Remove(row);
                    RecalculatePreview();
                }
            }));

            _gridAdditional = new DataGridView
            {
                Dock = DockStyle.Fill,
                AutoGenerateColumns = false,
                ReadOnly = false,
                EditMode = DataGridViewEditMode.EditOnEnter
            };
            UiTheme.StyleModernGrid(_gridAdditional, 28, fullRowSelect: false);
            _gridAdditional.ReadOnly = false;
            _gridAdditional.Columns.AddRange(
                new DataGridViewTextBoxColumn { HeaderText = "起始(kg, 含)", DataPropertyName = "StartWeight", Width = 104 },
                new DataGridViewTextBoxColumn { HeaderText = "结束(kg, 不含, 空=无上限)", DataPropertyName = "EndWeightText", Width = 152 },
                new DataGridViewTextBoxColumn { HeaderText = "加收金额(元)", DataPropertyName = "Fee", Width = 100 },
                new DataGridViewCheckBoxColumn { HeaderText = "按整kg累加", DataPropertyName = "IsPerKg", Width = 90 },
                new DataGridViewTextBoxColumn { HeaderText = "加收大白话解读（自动生成）", DataPropertyName = "PlainText", ReadOnly = true, AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, DefaultCellStyle = { BackColor = Color.FromArgb(248, 250, 252), ForeColor = Color.FromArgb(146, 64, 14) } }
            );
            _gridAdditional.DataSource = _additionalRows;
            _gridAdditional.CellValueChanged += (_, _) => { if (!_isRefreshingPlainText) RecalculatePreview(); };
            _gridAdditional.DataError += (_, e) => { e.ThrowException = false; };

            addCard.Controls.Add(_gridAdditional);
            addCard.Controls.Add(addHeader);
            gridsSplit.Panel2.Controls.Add(addCard);

            // === ③ 左右分栏：大白话资费解读 + 实时试算核验 ===
            var bottomPreview = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Margin = new Padding(0, 0, 0, 6)
            };
            bottomPreview.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
            bottomPreview.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));

            var explainCard = UiTheme.CreateCardPanel(new Padding(10, 6, 10, 6), Color.FromArgb(248, 250, 252), UiTheme.CardBorder);
            explainCard.Dock = DockStyle.Fill;
            explainCard.Margin = new Padding(0, 0, 8, 0);
            var lblExplainTitle = new Label
            {
                Text = "③ 大白话资费解读（随表格修改实时翻译）",
                Dock = DockStyle.Top,
                Font = UiTheme.FontBodyBold,
                ForeColor = UiTheme.Primary,
                TextAlign = ContentAlignment.MiddleLeft
            };
            UiTheme.ApplyDpiHeight(lblExplainTitle, 22);
            _richPlainExplain = new RichTextBox
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                BorderStyle = BorderStyle.None,
                BackColor = Color.FromArgb(248, 250, 252),
                ForeColor = UiTheme.TextPrimary,
                Font = UiTheme.FontSmall,
                ScrollBars = RichTextBoxScrollBars.Vertical
            };
            explainCard.Controls.Add(_richPlainExplain);
            explainCard.Controls.Add(lblExplainTitle);

            var previewCard = UiTheme.CreateCardPanel(new Padding(12, 8, 12, 8), UiTheme.SuccessBg, Color.FromArgb(187, 247, 208));
            previewCard.Dock = DockStyle.Fill;

            var lblTryTitle = new Label
            {
                Text = "实时试算核验",
                Dock = DockStyle.Top,
                Font = UiTheme.FontBodyBold,
                ForeColor = Color.FromArgb(20, 83, 45),
                TextAlign = ContentAlignment.MiddleLeft
            };
            UiTheme.ApplyDpiHeight(lblTryTitle, 22);

            var tryInputRow = new FlowLayoutPanel { Dock = DockStyle.Top, WrapContents = false, BackColor = Color.Transparent, Padding = new Padding(0, 4, 0, 2) };
            UiTheme.ApplyDpiHeight(tryInputRow, 30);
            tryInputRow.Controls.Add(new Label { Text = "测试重量(kg):", AutoSize = true, Font = UiTheme.FontBodyBold, ForeColor = Color.FromArgb(20, 83, 45), Margin = new Padding(0, 4, 6, 0) });
            _txtTestWeight = new TextBox { Text = "2.5", Width = 68, Margin = new Padding(0, 1, 8, 0) };
            UiTheme.StyleTextBox(_txtTestWeight);
            _txtTestWeight.TextChanged += (_, _) => RecalculatePreview();
            tryInputRow.Controls.Add(_txtTestWeight);

            foreach (var q in new[] { 1m, 3m, 5m, 10m })
            {
                var qb = new Button { Text = $"{q:0}kg", Width = 42, Height = 22, Margin = new Padding(0, 1, 4, 0) };
                UiTheme.StylePillButton(qb, false);
                qb.Height = 22;
                qb.Click += (_, _) => _txtTestWeight.Text = q.ToString("0");
                tryInputRow.Controls.Add(qb);
            }

            _lblTestResult = new Label
            {
                Dock = DockStyle.Top,
                Font = UiTheme.FontBodyBold,
                ForeColor = Color.FromArgb(20, 83, 45),
                TextAlign = ContentAlignment.MiddleLeft
            };
            UiTheme.ApplyDpiHeight(_lblTestResult, 34);

            _lblMultiPreview = new Label
            {
                Dock = DockStyle.Fill,
                Font = UiTheme.FontSmall,
                ForeColor = Color.FromArgb(21, 128, 61),
                TextAlign = ContentAlignment.TopLeft
            };

            previewCard.Controls.Add(_lblMultiPreview);
            previewCard.Controls.Add(_lblTestResult);
            previewCard.Controls.Add(tryInputRow);
            previewCard.Controls.Add(lblTryTitle);

            bottomPreview.Controls.Add(explainCard, 0, 0);
            bottomPreview.Controls.Add(previewCard, 1, 0);

            // === 底部按钮栏 ===
            var footer = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(0, 4, 0, 0)
            };
            var btnCancel = new Button { Text = "取消", Width = 92, Height = 34, Margin = new Padding(0) };
            UiTheme.StyleSecondaryButton(btnCancel, 34);
            btnCancel.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };

            var btnSave = new Button { Text = _isEditMode ? "保存修改" : "确认添加规则", Width = 122, Height = 34, Margin = new Padding(0, 0, 10, 0) };
            UiTheme.StylePrimaryButton(btnSave, 34);
            btnSave.Click += BtnSave_Click;

            var lblBatchTip = new Label
            {
                Text = _isEditMode
                    ? "提示：保存修改后，别忘了点击规则页右上角绿色「保存到 Excel」持久化写入。"
                    : "提示：对象或省份可用 | 分隔批量生成多条规则（如 江苏|浙江|上海）",
                Font = UiTheme.FontSmall,
                ForeColor = UiTheme.TextMuted,
                AutoSize = true,
                Margin = new Padding(0, 10, 16, 0)
            };

            footer.Controls.Add(btnCancel);
            footer.Controls.Add(btnSave);
            footer.Controls.Add(lblBatchTip);

            root.Controls.Add(infoCard, 0, 0);
            root.Controls.Add(presetCard, 0, 1);
            root.Controls.Add(gridsSplit, 0, 2);
            root.Controls.Add(bottomPreview, 0, 3);
            root.Controls.Add(footer, 0, 4);
            Controls.Add(root);
        }

        private static Label MakeStepTitle(string text)
        {
            var lbl = new Label
            {
                Text = text,
                Dock = DockStyle.Top,
                Font = UiTheme.FontCardTitle,
                ForeColor = UiTheme.Primary,
                TextAlign = ContentAlignment.MiddleLeft
            };
            UiTheme.ApplyDpiHeight(lbl, 22);
            return lbl;
        }

        private void CloneSelectedInterval()
        {
            if (_gridIntervals.CurrentRow?.DataBoundItem is not IntervalRow src)
                return;

            _intervalRows.Add(new IntervalRow
            {
                MaxWeight = src.MaxWeight == 0 ? 0 : src.MaxWeight + 2m,
                FirstWeight = src.FirstWeight,
                FirstFee = src.FirstFee,
                ExtraWeight = src.ExtraWeight,
                ExtraFee = src.ExtraFee
            });
            RecalculatePreview();
        }

        private void AdjustAllIntervalFees(decimal delta)
        {
            foreach (var r in _intervalRows)
            {
                r.FirstFee = Math.Max(0m, r.FirstFee + delta);
                if (r.ExtraWeight > 0)
                    r.ExtraFee = Math.Max(0m, r.ExtraFee + delta);
            }
            _gridIntervals.Refresh();
            RecalculatePreview();
        }

        /// <summary>
        /// 新手一键套用常见/复杂计费模板（覆盖 8 套真实业务场景）
        /// </summary>
        public void ApplyPreset(string presetKey)
        {
            _intervalRows.Clear();
            _additionalRows.Clear();

            switch (presetKey)
            {
                case "flat_plus_extra":
                    _intervalRows.Add(new IntervalRow { MaxWeight = 3m, FirstWeight = 3m, FirstFee = 2.5m, ExtraWeight = 0m, ExtraFee = 0m });
                    _intervalRows.Add(new IntervalRow { MaxWeight = 0m, FirstWeight = 3m, FirstFee = 2.5m, ExtraWeight = 1m, ExtraFee = 0.8m });
                    break;
                case "first1_extra1":
                    _intervalRows.Add(new IntervalRow { MaxWeight = 0m, FirstWeight = 1m, FirstFee = 3.5m, ExtraWeight = 1m, ExtraFee = 1.0m });
                    break;
                case "half_kg":
                    _intervalRows.Add(new IntervalRow { MaxWeight = 0m, FirstWeight = 1m, FirstFee = 4.0m, ExtraWeight = 0.5m, ExtraFee = 1.2m });
                    break;
                case "ecom_3tier":
                    _intervalRows.Add(new IntervalRow { MaxWeight = 0.5m, FirstWeight = 0.5m, FirstFee = 1.5m, ExtraWeight = 0m, ExtraFee = 0m });
                    _intervalRows.Add(new IntervalRow { MaxWeight = 1m, FirstWeight = 1m, FirstFee = 1.8m, ExtraWeight = 0m, ExtraFee = 0m });
                    _intervalRows.Add(new IntervalRow { MaxWeight = 3m, FirstWeight = 3m, FirstFee = 2.5m, ExtraWeight = 0m, ExtraFee = 0m });
                    _intervalRows.Add(new IntervalRow { MaxWeight = 0m, FirstWeight = 3m, FirstFee = 2.5m, ExtraWeight = 1m, ExtraFee = 0.7m });
                    break;
                case "ecom_5tier_zero":
                    _intervalRows.Add(new IntervalRow { MaxWeight = 1m, FirstWeight = 1m, FirstFee = 1.8m, ExtraWeight = 0m, ExtraFee = 0m });
                    _intervalRows.Add(new IntervalRow { MaxWeight = 2m, FirstWeight = 2m, FirstFee = 2.2m, ExtraWeight = 0m, ExtraFee = 0m });
                    _intervalRows.Add(new IntervalRow { MaxWeight = 3m, FirstWeight = 3m, FirstFee = 2.8m, ExtraWeight = 0m, ExtraFee = 0m });
                    _intervalRows.Add(new IntervalRow { MaxWeight = 5m, FirstWeight = 5m, FirstFee = 3.9m, ExtraWeight = 0m, ExtraFee = 0m });
                    _intervalRows.Add(new IntervalRow { MaxWeight = 0m, FirstWeight = 0m, FirstFee = 3.09m, ExtraWeight = 1m, ExtraFee = 0.69m });
                    break;
                case "zero_first_perkg":
                    _intervalRows.Add(new IntervalRow { MaxWeight = 0m, FirstWeight = 0m, FirstFee = 2.5m, ExtraWeight = 1m, ExtraFee = 0.5m });
                    break;
                case "remote_perkg":
                    _intervalRows.Add(new IntervalRow { MaxWeight = 0m, FirstWeight = 1m, FirstFee = 12.0m, ExtraWeight = 1m, ExtraFee = 6.0m });
                    _additionalRows.Add(new AdditionalRow { StartWeight = 3m, EndWeightText = "10", Fee = 2.0m, IsPerKg = true });
                    _additionalRows.Add(new AdditionalRow { StartWeight = 10m, EndWeightText = "", Fee = 3.0m, IsPerKg = true });
                    break;
                case "dual_surcharge":
                    _intervalRows.Add(new IntervalRow { MaxWeight = 3m, FirstWeight = 3m, FirstFee = 1.9m, ExtraWeight = 0m, ExtraFee = 0m });
                    _intervalRows.Add(new IntervalRow { MaxWeight = 0m, FirstWeight = 3m, FirstFee = 1.9m, ExtraWeight = 1m, ExtraFee = 0.8m });
                    _additionalRows.Add(new AdditionalRow { StartWeight = 0m, EndWeightText = "5", Fee = 0.3m, IsPerKg = false });
                    _additionalRows.Add(new AdditionalRow { StartWeight = 10m, EndWeightText = "", Fee = 5.0m, IsPerKg = false });
                    break;
                default:
                    _intervalRows.Add(new IntervalRow { MaxWeight = 3m, FirstWeight = 1m, FirstFee = 5m, ExtraWeight = 1m, ExtraFee = 1.5m });
                    break;
            }

            if (_lblPresetDesc != null)
            {
                var found = AllPresets.FirstOrDefault(p => p.Key == presetKey);
                if (found != null)
                    _lblPresetDesc.Text = $"已套用「{found.Name}」：{found.Description}";
            }

            RecalculatePreview();
        }

        private static Label MakeLabel(string text) => new()
        {
            Text = text,
            Font = UiTheme.FontBodyBold,
            ForeColor = UiTheme.TextBody,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };

        private void PopulateCities(string province)
        {
            var prev = _cmbCity.Text;
            _cmbCity.Items.Clear();
            var normProv = AppHelpers.NormalizeRegion(province);
            if (!string.IsNullOrEmpty(normProv) && CityDict.ProvinceCityDict.TryGetValue(normProv, out var cities))
            {
                foreach (var c in cities)
                    _cmbCity.Items.Add(c);
            }
            _cmbCity.Text = prev;
        }

        private void LoadDefaults()
        {
            if (_cmbRemark.Items.Count > 0) _cmbRemark.SelectedIndex = 0;
            else _cmbRemark.Text = "资费规则表";

            if (_cmbCompany.Items.Count > 0) _cmbCompany.SelectedIndex = 0;

            var pIdx = _cmbProvince.FindStringExact(AppHelpers.NormalizeRegion(Config.DefaultProvince));
            if (pIdx >= 0) _cmbProvince.SelectedIndex = pIdx;
            else if (_cmbProvince.Items.Count > 0) _cmbProvince.SelectedIndex = 0;

            if (_cmbPresets.Items.Count > 0) _cmbPresets.SelectedIndex = 0;
            ApplyPreset("flat_plus_extra");
        }

        private void LoadRule(Express rule)
        {
            _cmbCompany.Text = rule.快递公司名称 ?? string.Empty;
            _cmbRemark.Text = rule.Remark ?? "资费规则表";
            _txtRegionGroup.Text = rule.区域分组 ?? string.Empty;
            _cmbProvince.Text = string.IsNullOrWhiteSpace(rule.省份) ? "默认" : rule.省份;
            PopulateCities(_cmbProvince.Text);
            _cmbCity.Text = rule.市 ?? string.Empty;

            if (rule.生效日期 == DateTime.MinValue)
            {
                _chkNoStart.Checked = true;
            }
            else
            {
                _chkNoStart.Checked = false;
                if (rule.生效日期 >= _dtpEffective.MinDate && rule.生效日期 <= _dtpEffective.MaxDate)
                    _dtpEffective.Value = rule.生效日期;
            }

            if (rule.过期日期 == DateTime.MaxValue)
            {
                _chkNoEnd.Checked = true;
            }
            else
            {
                _chkNoEnd.Checked = false;
                if (rule.过期日期 >= _dtpExpiry.MinDate && rule.过期日期 <= _dtpExpiry.MaxDate)
                    _dtpExpiry.Value = rule.过期日期;
            }

            _intervalRows.Clear();
            foreach (var iv in (rule.区间费用 ?? new List<区间费用>()).OrderBy(x => x.重量区间))
            {
                _intervalRows.Add(new IntervalRow
                {
                    MaxWeight = iv.重量区间 >= 9999m ? 0m : iv.重量区间,
                    FirstWeight = iv.首重重量,
                    FirstFee = iv.首重费用,
                    ExtraWeight = iv.续重重量,
                    ExtraFee = iv.续重费用
                });
            }

            _additionalRows.Clear();
            var firstAdd = rule.区间费用?.FirstOrDefault(i => i.加收规则列表 != null && i.加收规则列表.Count > 0)?.加收规则列表;
            if (firstAdd != null)
            {
                foreach (var a in firstAdd)
                {
                    _additionalRows.Add(new AdditionalRow
                    {
                        StartWeight = a.起始重量,
                        EndWeightText = a.结束重量.HasValue ? a.结束重量.Value.ToString("0.####", CultureInfo.InvariantCulture) : string.Empty,
                        Fee = a.加收金额,
                        IsPerKg = a.按公斤加收
                    });
                }
            }
            if (_cmbPresets.Items.Count > 0) _cmbPresets.SelectedIndex = 0;
        }

        private List<区间费用> BuildIntervalsFromUi()
        {
            var additional = _additionalRows
                .Where(a => a.Fee != 0)
                .Select(a => new 加收规则明细
                {
                    起始重量 = a.StartWeight,
                    结束重量 = string.IsNullOrWhiteSpace(a.EndWeightText) ? null : AppHelpers.ToDecimalSafe(a.EndWeightText),
                    加收金额 = a.Fee,
                    按公斤加收 = a.IsPerKg
                }).ToList();

            return _intervalRows
                .Select(r => new 区间费用
                {
                    重量区间 = r.MaxWeight <= 0 ? 9999m : r.MaxWeight,
                    首重重量 = r.FirstWeight,
                    首重费用 = r.FirstFee,
                    续重重量 = r.ExtraWeight,
                    续重费用 = r.ExtraFee,
                    加收规则列表 = new List<加收规则明细>(additional)
                })
                .OrderBy(i => i.重量区间)
                .ToList();
        }

        private void RecalculatePreview()
        {
            if (_lblTestResult == null) return;

            var intervals = BuildIntervalsFromUi();
            var tempRule = new Express
            {
                快递公司名称 = _cmbCompany.Text,
                区间费用 = intervals
            };

            // 同步更新两张表每一行的只读「大白话解读」列（加防重入标记）
            _isRefreshingPlainText = true;
            try
            {
                var orderedWithRow = _intervalRows
                    .Select(r => (Row: r, Key: r.MaxWeight <= 0 ? 9999m : r.MaxWeight))
                    .OrderBy(x => x.Key)
                    .ToList();
                decimal prevMax = 0m;
                foreach (var (row, key) in orderedWithRow)
                {
                    var iv = new 区间费用
                    {
                        重量区间 = key,
                        首重重量 = row.FirstWeight,
                        首重费用 = row.FirstFee,
                        续重重量 = row.ExtraWeight,
                        续重费用 = row.ExtraFee
                    };
                    row.PlainText = ExpressTool.ExplainIntervalPlainChinese(prevMax, iv);
                    prevMax = key;
                }
                foreach (var a in _additionalRows)
                {
                    var model = new 加收规则明细
                    {
                        起始重量 = a.StartWeight,
                        结束重量 = string.IsNullOrWhiteSpace(a.EndWeightText) ? null : AppHelpers.ToDecimalSafe(a.EndWeightText),
                        加收金额 = a.Fee,
                        按公斤加收 = a.IsPerKg
                    };
                    a.PlainText = ExpressTool.ExplainAdditionalRulePlainChinese(model);
                }
                _gridIntervals?.Refresh();
                _gridAdditional?.Refresh();
            }
            finally
            {
                _isRefreshingPlainText = false;
            }

            // 实时刷新大白话解读
            if (_richPlainExplain != null)
            {
                _richPlainExplain.Text = ExpressTool.ExplainRulePlainChinese(tempRule, includeSamplePrices: false);
            }

            if (intervals.Count == 0)
            {
                _lblTestResult.Text = "请先套用模板或新增至少一段计费区间";
                if (_lblMultiPreview != null) _lblMultiPreview.Text = string.Empty;
                return;
            }

            if (!decimal.TryParse(_txtTestWeight.Text.Trim(), out var testW) || testW <= 0)
            {
                _lblTestResult.Text = "请输入有效测试重量 (>0)";
                return;
            }

            var res = ExpressTool.CalculateDetailed(tempRule, testW);
            if (!res.IsValid)
            {
                _lblTestResult.Text = $"试算失败：{res.ErrorMessage}";
                return;
            }

            _lblTestResult.Text = $"预计总价：{res.TotalFee:0.##} 元（计费重 {res.RoundedWeight:0.##}kg = 首/起步 {res.FirstFee:0.##} + 续重 {res.ExtraFee:0.##} + 加收 {res.AdditionalFee:0.##}）";

            if (_lblMultiPreview != null)
            {
                var samples = new[] { 0.5m, 1m, 2m, 3m, 5m, 10m, 20m };
                var parts = samples.Select(w =>
                {
                    var r = ExpressTool.CalculateDetailed(tempRule, w);
                    return r.IsValid ? $"{w:0.##}kg={r.TotalFee:0.##}元" : $"{w:0.##}kg=超限";
                });
                _lblMultiPreview.Text = "各重量速览：" + string.Join("  |  ", parts);
            }
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            _gridIntervals.EndEdit();
            _gridAdditional.EndEdit();

            var rawCompany = _cmbCompany.Text.Trim();
            var rawProvince = _cmbProvince.Text.Trim();
            if (string.IsNullOrWhiteSpace(rawCompany))
            {
                MessageBox.Show("请填写快递公司或客户名称。", "校验提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _cmbCompany.Focus();
                return;
            }
            if (string.IsNullOrWhiteSpace(rawProvince))
            {
                MessageBox.Show("请选择或填写目的省份（兜底规则请填“默认”）。", "校验提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _cmbProvince.Focus();
                return;
            }

            var intervals = BuildIntervalsFromUi();
            if (intervals.Count == 0)
            {
                MessageBox.Show("请至少添加一条分段重量资费区间。", "校验提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var effDate = _chkNoStart.Checked ? DateTime.MinValue : _dtpEffective.Value.Date;
            var expDate = _chkNoEnd.Checked ? DateTime.MaxValue : _dtpExpiry.Value.Date;
            if (effDate > expDate)
            {
                MessageBox.Show("生效日期不能晚于过期日期。", "校验提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // 主动防呆提醒：发现常见易错/歧义配置时先给大白话提示确认
            var warnings = ExpressTool.ValidateRuleWarnings(new Express { 区间费用 = intervals });
            if (warnings.Count > 0)
            {
                var warnText = string.Join("\n• ", warnings);
                var confirm = MessageBox.Show(
                    $"检测到以下可能容易出错或有歧义的地方：\n\n• {warnText}\n\n是否仍要继续保存？\n（点「否」返回修改）",
                    "规则防呆提醒",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button2);
                if (confirm != DialogResult.Yes)
                    return;
            }

            var remark = string.IsNullOrWhiteSpace(_cmbRemark.Text) ? "资费规则表" : _cmbRemark.Text.Trim();
            var regionGroup = _txtRegionGroup.Text.Trim();
            var cityRaw = _cmbCity.Text.Trim();

            var companies = _isEditMode
                ? new[] { rawCompany }
                : rawCompany.Split('|', StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim()).Where(s => s.Length > 0).ToArray();
            var provinces = _isEditMode
                ? new[] { AppHelpers.NormalizeRegion(rawProvince) }
                : rawProvince.Split('|', StringSplitOptions.RemoveEmptyEntries).Select(AppHelpers.NormalizeRegion).Where(s => s.Length > 0).ToArray();
            var cities = string.IsNullOrWhiteSpace(cityRaw)
                ? new[] { string.Empty }
                : (_isEditMode
                    ? new[] { AppHelpers.NormalizeRegion(cityRaw) }
                    : cityRaw.Split('|', StringSplitOptions.RemoveEmptyEntries).Select(AppHelpers.NormalizeRegion).ToArray());

            ResultRules = new List<Express>();
            foreach (var co in companies)
            {
                foreach (var p in provinces)
                {
                    foreach (var c in cities)
                    {
                        ResultRules.Add(new Express
                        {
                            快递公司名称 = co,
                            Remark = remark,
                            区域分组 = regionGroup,
                            省份 = p,
                            市 = c,
                            生效日期 = effDate,
                            过期日期 = expDate,
                            区间费用 = intervals.Select(iv => new 区间费用
                            {
                                重量区间 = iv.重量区间,
                                首重重量 = iv.首重重量,
                                首重费用 = iv.首重费用,
                                续重重量 = iv.续重重量,
                                续重费用 = iv.续重费用,
                                加收规则列表 = iv.加收规则列表.Select(a => new 加收规则明细
                                {
                                    起始重量 = a.起始重量,
                                    结束重量 = a.结束重量,
                                    加收金额 = a.加收金额,
                                    按公斤加收 = a.按公斤加收
                                }).ToList()
                            }).ToList()
                        });
                    }
                }
            }

            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
