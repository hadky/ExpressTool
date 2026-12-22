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
    /// 可视化资费规则新增/编辑弹窗（支持分段区间表、加收规则表、实时试算验证）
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
        }

        private sealed class AdditionalRow
        {
            public decimal StartWeight { get; set; }
            public string EndWeightText { get; set; }
            public decimal Fee { get; set; }
            public bool IsPerKg { get; set; }
        }

        private readonly bool _isEditMode;
        private readonly bool _isBranchRole;

        private ComboBox _cmbCompany;
        private ComboBox _cmbRemark;
        private TextBox _txtRegionGroup;
        private ComboBox _cmbProvince;
        private ComboBox _cmbCity;
        private CheckBox _chkNoStart;
        private DateTimePicker _dtpEffective;
        private CheckBox _chkNoEnd;
        private DateTimePicker _dtpExpiry;

        private DataGridView _gridIntervals;
        private BindingList<IntervalRow> _intervalRows = new();

        private DataGridView _gridAdditional;
        private BindingList<AdditionalRow> _additionalRows = new();

        private TextBox _txtTestWeight;
        private Label _lblTestResult;

        /// <summary>
        /// 确认保存后生成的规则列表（新增模式下支持用 | 分隔多公司/多省批量生成）
        /// </summary>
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

        private void InitializeLayout(IEnumerable<string> existingCompanies, IEnumerable<string> existingRemarks)
        {
            var roleWord = _isBranchRole ? "客户" : "快递/网点";
            Text = _isEditMode ? $"编辑资费规则（{roleWord}）" : $"新增资费规则（{roleWord}）";
            ClientSize = new Size(780, 650);
            MinimumSize = new Size(720, 580);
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
                Padding = new Padding(14, 12, 14, 12),
                BackColor = UiTheme.PageBg
            };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 146)); // 基础信息
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 58));   // 分段资费区间
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 42));   // 加收规则
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 62));  // 实时试算预览
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));  // 确定/取消

            // 1. 基础信息卡片
            var infoCard = UiTheme.CreateCardPanel(new Padding(14, 10, 14, 10));
            infoCard.Dock = DockStyle.Fill;
            infoCard.Margin = new Padding(0, 0, 0, 10);

            var infoGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 4,
                RowCount = 3,
                BackColor = Color.Transparent
            };
            infoGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92));
            infoGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            infoGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92));
            infoGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            infoGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 33.33f));
            infoGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 33.33f));
            infoGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 33.34f));

            _cmbCompany = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDown, Margin = new Padding(0, 5, 14, 5) };
            UiTheme.StyleComboBox(_cmbCompany);
            foreach (var c in (existingCompanies ?? Enumerable.Empty<string>()).Where(s => !string.IsNullOrWhiteSpace(s)).Distinct().OrderBy(s => s))
                _cmbCompany.Items.Add(c);

            _cmbRemark = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDown, Margin = new Padding(0, 5, 0, 5) };
            UiTheme.StyleComboBox(_cmbRemark);
            foreach (var r in (existingRemarks ?? Enumerable.Empty<string>()).Where(s => !string.IsNullOrWhiteSpace(s)).Distinct().OrderBy(s => s))
                _cmbRemark.Items.Add(r);

            _cmbProvince = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDown, Margin = new Padding(0, 5, 14, 5) };
            UiTheme.StyleComboBox(_cmbProvince);
            _cmbProvince.Items.Add("默认");
            foreach (var p in CityDict.ProvinceCityDict.Keys)
                _cmbProvince.Items.Add(p);
            _cmbProvince.SelectedIndexChanged += (_, _) => PopulateCities(_cmbProvince.Text);

            _cmbCity = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDown, Margin = new Padding(0, 5, 0, 5) };
            UiTheme.StyleComboBox(_cmbCity);

            var dateStartPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Margin = new Padding(0, 4, 8, 2) };
            _chkNoStart = new CheckBox { Text = "不限", AutoSize = true, Checked = true, Margin = new Padding(0, 3, 6, 0) };
            _dtpEffective = new DateTimePicker { Width = 112, Format = DateTimePickerFormat.Short, Enabled = false };
            _chkNoStart.CheckedChanged += (_, _) => _dtpEffective.Enabled = !_chkNoStart.Checked;
            dateStartPanel.Controls.Add(_chkNoStart);
            dateStartPanel.Controls.Add(_dtpEffective);

            var dateEndPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Margin = new Padding(0, 4, 0, 2) };
            _chkNoEnd = new CheckBox { Text = "长期", AutoSize = true, Checked = true, Margin = new Padding(0, 3, 6, 0) };
            _dtpExpiry = new DateTimePicker { Width = 112, Format = DateTimePickerFormat.Short, Enabled = false };
            _chkNoEnd.CheckedChanged += (_, _) => _dtpExpiry.Enabled = !_chkNoEnd.Checked;
            dateEndPanel.Controls.Add(_chkNoEnd);
            dateEndPanel.Controls.Add(_dtpExpiry);

            _txtRegionGroup = new TextBox { PlaceholderText = "如：华南/江浙沪/偏远" };

            infoGrid.Controls.Add(MakeLabel($"{roleWord} *"), 0, 0);
            infoGrid.Controls.Add(_cmbCompany, 1, 0);
            infoGrid.Controls.Add(MakeLabel("工作表/分组"), 2, 0);
            infoGrid.Controls.Add(_cmbRemark, 3, 0);

            infoGrid.Controls.Add(MakeLabel("目的省份 *"), 0, 1);
            infoGrid.Controls.Add(_cmbProvince, 1, 1);
            infoGrid.Controls.Add(MakeLabel("城市(空=全省)"), 2, 1);
            infoGrid.Controls.Add(_cmbCity, 3, 1);

            infoGrid.Controls.Add(MakeLabel("生效日期"), 0, 2);
            infoGrid.Controls.Add(dateStartPanel, 1, 2);
            infoGrid.Controls.Add(MakeLabel("过期日期"), 2, 2);
            infoGrid.Controls.Add(dateEndPanel, 3, 2);

            infoCard.Controls.Add(infoGrid);

            // 2. 分段资费区间表
            var intervalCard = UiTheme.CreateCardPanel(new Padding(12, 8, 12, 10));
            intervalCard.Dock = DockStyle.Fill;
            intervalCard.Margin = new Padding(0, 0, 0, 10);

            var intervalHeader = new TableLayoutPanel { Dock = DockStyle.Top, Height = 34, ColumnCount = 4 };
            intervalHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            intervalHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
            intervalHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96));
            intervalHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 88));

            intervalHeader.Controls.Add(new Label
            {
                Text = "分段重量资费区间（上限填 0 表示无限大，续重填 0 表示固定价）",
                Font = UiTheme.FontCardTitle,
                ForeColor = UiTheme.TextPrimary,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            }, 0, 0);

            _txtRegionGroup.Dock = DockStyle.Fill;
            _txtRegionGroup.Margin = new Padding(0, 3, 8, 3);
            UiTheme.StyleTextBox(_txtRegionGroup);
            intervalHeader.Controls.Add(_txtRegionGroup, 1, 0);

            var btnAddInterval = new Button { Text = "＋ 新增区间", Dock = DockStyle.Fill, Margin = new Padding(0, 2, 6, 2) };
            UiTheme.StyleSuccessButton(btnAddInterval, 0);
            btnAddInterval.Click += (_, _) =>
            {
                _intervalRows.Add(new IntervalRow { MaxWeight = 0, FirstWeight = 1, FirstFee = 5, ExtraWeight = 1, ExtraFee = 2 });
                RecalculatePreview();
            };
            var btnDelInterval = new Button { Text = "删除选中", Dock = DockStyle.Fill, Margin = new Padding(0, 2, 0, 2) };
            UiTheme.StyleSecondaryButton(btnDelInterval, 0);
            btnDelInterval.Click += (_, _) =>
            {
                if (_gridIntervals.CurrentRow?.DataBoundItem is IntervalRow row)
                {
                    _intervalRows.Remove(row);
                    RecalculatePreview();
                }
            };
            intervalHeader.Controls.Add(btnAddInterval, 2, 0);
            intervalHeader.Controls.Add(btnDelInterval, 3, 0);

            _gridIntervals = new DataGridView
            {
                Dock = DockStyle.Fill,
                AutoGenerateColumns = false,
                ReadOnly = false,
                EditMode = DataGridViewEditMode.EditOnEnter
            };
            UiTheme.StyleModernGrid(_gridIntervals, 30, fullRowSelect: false);
            _gridIntervals.ReadOnly = false;
            _gridIntervals.Columns.AddRange(
                new DataGridViewTextBoxColumn { HeaderText = "重量上限(kg, 0=不限)", DataPropertyName = "MaxWeight", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill },
                new DataGridViewTextBoxColumn { HeaderText = "首重重量(kg)", DataPropertyName = "FirstWeight", Width = 120 },
                new DataGridViewTextBoxColumn { HeaderText = "首重费用(元)", DataPropertyName = "FirstFee", Width = 120 },
                new DataGridViewTextBoxColumn { HeaderText = "续重单位(kg)", DataPropertyName = "ExtraWeight", Width = 120 },
                new DataGridViewTextBoxColumn { HeaderText = "续重单价(元)", DataPropertyName = "ExtraFee", Width = 120 }
            );
            _gridIntervals.DataSource = _intervalRows;
            _gridIntervals.CellValueChanged += (_, _) => RecalculatePreview();
            _gridIntervals.DataError += (_, e) => { e.ThrowException = false; };

            intervalCard.Controls.Add(_gridIntervals);
            intervalCard.Controls.Add(intervalHeader);

            // 3. 加收规则表
            var addCard = UiTheme.CreateCardPanel(new Padding(12, 8, 12, 10));
            addCard.Dock = DockStyle.Fill;
            addCard.Margin = new Padding(0, 0, 0, 10);

            var addHeader = new TableLayoutPanel { Dock = DockStyle.Top, Height = 32, ColumnCount = 3 };
            addHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            addHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96));
            addHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 88));
            addHeader.Controls.Add(new Label
            {
                Text = "可选加收规则（按票固定加收 或 按公斤累加）",
                Font = UiTheme.FontCardTitle,
                ForeColor = UiTheme.TextPrimary,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            }, 0, 0);
            var btnAddFee = new Button { Text = "＋ 新增加收", Dock = DockStyle.Fill, Margin = new Padding(0, 2, 6, 2) };
            UiTheme.StyleSecondaryButton(btnAddFee, 0);
            btnAddFee.Click += (_, _) =>
            {
                _additionalRows.Add(new AdditionalRow { StartWeight = 0, EndWeightText = "", Fee = 1, IsPerKg = false });
                RecalculatePreview();
            };
            var btnDelFee = new Button { Text = "删除选中", Dock = DockStyle.Fill, Margin = new Padding(0, 2, 0, 2) };
            UiTheme.StyleSecondaryButton(btnDelFee, 0);
            btnDelFee.Click += (_, _) =>
            {
                if (_gridAdditional.CurrentRow?.DataBoundItem is AdditionalRow row)
                {
                    _additionalRows.Remove(row);
                    RecalculatePreview();
                }
            };
            addHeader.Controls.Add(btnAddFee, 1, 0);
            addHeader.Controls.Add(btnDelFee, 2, 0);

            _gridAdditional = new DataGridView
            {
                Dock = DockStyle.Fill,
                AutoGenerateColumns = false,
                ReadOnly = false,
                EditMode = DataGridViewEditMode.EditOnEnter
            };
            UiTheme.StyleModernGrid(_gridAdditional, 30, fullRowSelect: false);
            _gridAdditional.ReadOnly = false;
            _gridAdditional.Columns.AddRange(
                new DataGridViewTextBoxColumn { HeaderText = "起始重量(kg, 含)", DataPropertyName = "StartWeight", Width = 140 },
                new DataGridViewTextBoxColumn { HeaderText = "结束重量(kg, 空=无上限)", DataPropertyName = "EndWeightText", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill },
                new DataGridViewTextBoxColumn { HeaderText = "加收金额(元)", DataPropertyName = "Fee", Width = 140 },
                new DataGridViewCheckBoxColumn { HeaderText = "按公斤加收", DataPropertyName = "IsPerKg", Width = 110 }
            );
            _gridAdditional.DataSource = _additionalRows;
            _gridAdditional.CellValueChanged += (_, _) => RecalculatePreview();
            _gridAdditional.DataError += (_, e) => { e.ThrowException = false; };

            addCard.Controls.Add(_gridAdditional);
            addCard.Controls.Add(addHeader);

            // 4. 实时试算预览栏
            var previewCard = UiTheme.CreateCardPanel(new Padding(12, 6, 12, 6), UiTheme.SuccessBg, Color.FromArgb(187, 247, 208));
            previewCard.Dock = DockStyle.Fill;
            previewCard.Margin = new Padding(0, 0, 0, 8);

            var previewRow = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3 };
            previewRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 118));
            previewRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 80));
            previewRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            previewRow.Controls.Add(new Label
            {
                Text = "实时试算重量(kg):",
                Font = UiTheme.FontBodyBold,
                ForeColor = Color.FromArgb(20, 83, 45),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            }, 0, 0);
            _txtTestWeight = new TextBox { Text = "2.5", Dock = DockStyle.Fill, Margin = new Padding(0, 8, 12, 8) };
            UiTheme.StyleTextBox(_txtTestWeight);
            _txtTestWeight.TextChanged += (_, _) => RecalculatePreview();
            previewRow.Controls.Add(_txtTestWeight, 1, 0);

            _lblTestResult = new Label
            {
                Text = "",
                Font = UiTheme.FontBodyBold,
                ForeColor = Color.FromArgb(20, 83, 45),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            };
            previewRow.Controls.Add(_lblTestResult, 2, 0);
            previewCard.Controls.Add(previewRow);

            // 5. 底部确认按钮栏
            var footer = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(0, 6, 0, 0)
            };
            var btnCancel = new Button { Text = "取消", Width = 96, Height = 34, Margin = new Padding(0) };
            UiTheme.StyleSecondaryButton(btnCancel, 34);
            btnCancel.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };

            var btnSave = new Button { Text = _isEditMode ? "保存修改" : "确认添加", Width = 112, Height = 34, Margin = new Padding(0, 0, 10, 0) };
            UiTheme.StylePrimaryButton(btnSave, 34);
            btnSave.Click += BtnSave_Click;

            var lblBatchTip = new Label
            {
                Text = _isEditMode ? "提示：修改后请点击规则页的“保存到 Excel”写入文件。" : "提示：省份或对象可用 | 分隔批量新增（如：广东|广西）",
                Font = UiTheme.FontSmall,
                ForeColor = UiTheme.TextMuted,
                AutoSize = true,
                Margin = new Padding(0, 10, 20, 0)
            };

            footer.Controls.Add(btnCancel);
            footer.Controls.Add(btnSave);
            footer.Controls.Add(lblBatchTip);

            root.Controls.Add(infoCard, 0, 0);
            root.Controls.Add(intervalCard, 0, 1);
            root.Controls.Add(addCard, 0, 2);
            root.Controls.Add(previewCard, 0, 3);
            root.Controls.Add(footer, 0, 4);
            Controls.Add(root);
        }

        private static Label MakeLabel(string text)
        {
            return new Label
            {
                Text = text,
                Font = UiTheme.FontBodyBold,
                ForeColor = UiTheme.TextBody,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            };
        }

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

            _intervalRows.Add(new IntervalRow { MaxWeight = 3m, FirstWeight = 1m, FirstFee = 5m, ExtraWeight = 1m, ExtraFee = 1.5m });
            _intervalRows.Add(new IntervalRow { MaxWeight = 0m, FirstWeight = 1m, FirstFee = 6m, ExtraWeight = 1m, ExtraFee = 2m });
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

            if (!decimal.TryParse(_txtTestWeight.Text.Trim(), out var testW) || testW <= 0)
            {
                _lblTestResult.Text = "请输入有效测试重量 (>0)";
                return;
            }

            var intervals = BuildIntervalsFromUi();
            if (intervals.Count == 0)
            {
                _lblTestResult.Text = "请至少添加一个分段资费区间";
                return;
            }

            var tempRule = new Express
            {
                快递公司名称 = _cmbCompany.Text,
                区间费用 = intervals
            };
            var res = ExpressTool.CalculateDetailed(tempRule, testW);
            if (!res.IsValid)
            {
                _lblTestResult.Text = $"试算失败：{res.ErrorMessage}";
                return;
            }

            _lblTestResult.Text = $"预计总价：{res.TotalFee:0.##} 元  （计费重 {res.RoundedWeight:0.##}kg = 首重 {res.FirstFee:0.##} + 续重 {res.ExtraFee:0.##} + 加收 {res.AdditionalFee:0.##}）";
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
                MessageBox.Show("请选择或填写目的省份（默认规则请填“默认”）。", "校验提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
