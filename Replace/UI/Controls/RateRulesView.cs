using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using ExpressTools.ExcelFeeChecker;
using ExpressTools.helper;
using ExpressTools.UI.Dialogs;

namespace ExpressTools.UI.Controls
{
    [DesignerCategory("Code")]
    public sealed class RateRulesView : UserControl
    {
        private sealed class RuleDisplayRow
        {
            public string Status { get; set; }
            public string Company { get; set; }
            public string Remark { get; set; }
            public string RegionGroup { get; set; }
            public string Province { get; set; }
            public string City { get; set; }
            public string EffectiveText { get; set; }
            public string ExpiryText { get; set; }
            public int IntervalCount { get; set; }
            public string RateSummary { get; set; }
            public Express RawRule { get; set; }
        }

        private sealed class FieldMappingRow
        {
            public string FieldName { get; set; }
            public string DisplayName { get; set; }
            public string AliasesText { get; set; }
            public bool IsRequired { get; set; }
            public bool IsWeight { get; set; }
        }

        private bool _isBranchRole;
        private bool _hasUnsavedChanges;
        private string _currentRateFilePath;
        private List<Express> _workingRules = new();
        private List<RuleDisplayRow> _allRows = new();

        private TabControl _mainTabs;
        // Tab 1: 资费规则一览与编辑
        private Label _lblFileInfo;
        private Label _lblFilterCompany;
        private ComboBox _cmbFilterCompany;
        private TextBox _txtSearch;
        private Label _lblCount;
        private DataGridView _gridRules;
        private DataGridViewTextBoxColumn _colCompany;
        private RichTextBox _richRuleExplain;
        private Button _btnSaveExcel;
        private ContextMenuStrip _ruleContextMenu;

        // Tab 2: 系统偏好与表头映射
        private ComboBox _cmbUsageRole;
        private Label _lblDatabasePath;
        private ComboBox _cmbDefaultProvince;
        private ComboBox _cmbDefaultCity;
        private CheckBox _chkAutoBackup;
        private CheckBox _chkAutoCheckUpdate;
        private TextBox _txtUpdateUrl;

        // 内部对账微调参数控件
        private CheckBox _chkEnableLowDense;
        private CheckBox _chkOnlyFlagOvercharge;
        private CheckBox _chkGenerateSummarySheet;
        private NumericUpDown _numWeightDiffThreshold;
        private NumericUpDown _numLowDenseMinRatio;
        private NumericUpDown _numLowDenseMinSample;
        private NumericUpDown _numExcludeMonthEndDays;
        private NumericUpDown _numGramToKgThreshold;
        private TextBox _txtSkipSheetKeywords;

        // 大件与偏远附加费智能提醒
        private CheckBox _chkEnableSurcharge;
        private TextBox _txtRemoteKeywords;
        private NumericUpDown _numOversizeCm;
        private NumericUpDown _numOverweightKg;
        private NumericUpDown _numRemoteFee;
        private NumericUpDown _numOversizeFee;

        // 多账套与自动压缩备份
        private ComboBox _cmbWorkspace;
        private CheckBox _chkAutoBackupDb;
        private NumericUpDown _numBackupKeepCount;

        private DataGridView _gridFieldMapping;
        private BindingList<FieldMappingRow> _mappingRows = new();

        // 跨模块事件
        public event Action ReloadRulesRequested;
        public event Action RulesModified;
        public event Action CheckUpdateRequested;
        public event Action SettingsSaved;
        public event Action<string> DatabaseChanged;
        public event Action<WorkspaceProfile> WorkspaceSwitched;
        public event Action<string> StatusReported;
        public event EventHandler<QuoteRequestEventArgs> RuleQuoteRequested;
        public event Action NavigateToReconcileRequested;
        public event Action NavigateToLedgerRequested;
        public event Action NavigateToQuoteRequested;

        public RateRulesView()
        {
            BackColor = UiTheme.PageBg;
            Font = UiTheme.FontBody;
            _currentRateFilePath = Config.GetResolvedRateFilePath();
            BuildLayout();
            LoadSettingsToUi();
            ApplyRole(Config.UsageRole);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _ruleContextMenu?.Dispose();
            base.Dispose(disposing);
        }

        public void ApplyRole(AppUsageRole role)
        {
            _isBranchRole = role == AppUsageRole.BranchBilling;
            var labelText = _isBranchRole ? "结算客户" : "快递公司";
            if (_lblFilterCompany != null)
                _lblFilterCompany.Text = $"{labelText}：";
            if (_colCompany != null)
                _colCompany.HeaderText = labelText;

            if (_cmbFilterCompany != null && _cmbFilterCompany.Items.Count > 0)
            {
                int prevIdx = _cmbFilterCompany.SelectedIndex;
                _cmbFilterCompany.Items[0] = _isBranchRole ? "全部客户" : "全部快递公司";
                if (prevIdx >= 0) _cmbFilterCompany.SelectedIndex = prevIdx;
            }

            if (_cmbUsageRole != null)
            {
                int roleIdx = _isBranchRole ? 1 : 0;
                if (_cmbUsageRole.SelectedIndex != roleIdx)
                    _cmbUsageRole.SelectedIndex = roleIdx;
            }
        }

        private void BuildLayout()
        {
            var root = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(16, 10, 16, 12),
                BackColor = UiTheme.PageBg
            };

            _mainTabs = new TabControl
            {
                Dock = DockStyle.Fill,
                Font = UiTheme.FontBodyBold,
                Padding = new Point(14, 6)
            };

            var tabRules = new TabPage("资费规则维护") { BackColor = UiTheme.PageBg, Padding = new Padding(0, 8, 0, 0) };
            var tabSettings = new TabPage("系统偏好与表头映射") { BackColor = UiTheme.PageBg, Padding = new Padding(0, 8, 0, 0) };
            var tabGuide = new TabPage("快速上手与快捷键") { BackColor = UiTheme.PageBg, Padding = new Padding(0, 8, 0, 0) };

            BuildRulesTab(tabRules);
            BuildSettingsTab(tabSettings);
            BuildGuideTab(tabGuide);

            _mainTabs.TabPages.Add(tabRules);
            _mainTabs.TabPages.Add(tabSettings);
            _mainTabs.TabPages.Add(tabGuide);

            root.Controls.Add(_mainTabs);
            Controls.Add(root);
        }

        /// <summary>
        /// 供运费试算等模块一键跳转并筛选到指定公司与省份的资费规则
        /// </summary>
        public void FocusCompanyAndProvince(string company, string province)
        {
            if (_mainTabs != null) _mainTabs.SelectedIndex = 0;

            if (!string.IsNullOrWhiteSpace(company))
            {
                int idx = _cmbFilterCompany.FindStringExact(company.Trim());
                _cmbFilterCompany.SelectedIndex = idx >= 0 ? idx : 0;
            }
            else
            {
                _cmbFilterCompany.SelectedIndex = 0;
            }

            _txtSearch.Text = string.IsNullOrWhiteSpace(province) ? string.Empty : province.Trim();
            ApplyFilter();
        }

        #region Tab 1: 资费规则维护

        private void BuildRulesTab(TabPage page)
        {
            var layout = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UiTheme.PageBg
            };

            var actionCard = UiTheme.CreateCardPanel(new Padding(14, 8, 14, 8));
            actionCard.Dock = DockStyle.Top;
            UiTheme.ApplyDpiHeight(actionCard, 114);

            // 第一行：可视化增删改与写回 Excel
            var editBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                WrapContents = false,
                Padding = new Padding(0, 2, 0, 0)
            };
            UiTheme.ApplyDpiHeight(editBar, 36);

            var btnAddRule = new Button { Text = "＋ 新增规则", Width = 104, Height = 30, Margin = new Padding(0, 0, 6, 0) };
            UiTheme.StylePrimaryButton(btnAddRule, 30);
            btnAddRule.Click += (_, _) => OpenRuleEditor(null);

            var btnEditRule = new Button { Text = "编辑规则", Width = 86, Height = 30, Margin = new Padding(0, 0, 6, 0) };
            UiTheme.StyleSecondaryButton(btnEditRule, 30);
            btnEditRule.Click += (_, _) => EditSelectedRule();

            var btnCopyBatch = new Button { Text = "整套复制/调价", Width = 114, Height = 30, Margin = new Padding(0, 0, 6, 0) };
            UiTheme.StyleSecondaryButton(btnCopyBatch, 30);
            btnCopyBatch.Click += BtnCopyBatch_Click;

            var btnDeleteRule = new Button { Text = "删除规则", Width = 84, Height = 30, Margin = new Padding(0, 0, 14, 0) };
            UiTheme.StyleDangerButton(btnDeleteRule, 30);
            btnDeleteRule.Click += (_, _) => DeleteSelectedRule();

            _btnSaveExcel = new Button { Text = "保存到 Excel", Width = 122, Height = 30, Margin = new Padding(0) };
            UiTheme.StyleSuccessButton(_btnSaveExcel, 30);
            _btnSaveExcel.Click += BtnSaveToExcel_Click;

            editBar.Controls.AddRange(new Control[] { btnAddRule, btnEditRule, btnCopyBatch, btnDeleteRule, _btnSaveExcel });

            // 第二行：文件管理与工具
            var fileBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                WrapContents = false,
                Padding = new Padding(0, 2, 0, 0)
            };
            UiTheme.ApplyDpiHeight(fileBar, 34);

            var btnSelectFile = new Button { Text = "选择资费表...", Width = 108, Height = 28, Margin = new Padding(0, 0, 6, 0) };
            UiTheme.StyleSecondaryButton(btnSelectFile, 28);
            btnSelectFile.Click += (_, _) => SelectAndLoadRateFile();

            var btnReload = new Button { Text = "重新加载", Width = 84, Height = 28, Margin = new Padding(0, 0, 6, 0) };
            UiTheme.StyleSecondaryButton(btnReload, 28);
            btnReload.Click += (_, _) => ReloadRulesRequested?.Invoke();

            var btnCreateTemplate = new Button { Text = "生成标准模板", Width = 108, Height = 28, Margin = new Padding(0, 0, 6, 0) };
            UiTheme.StyleSecondaryButton(btnCreateTemplate, 28);
            btnCreateTemplate.Click += (_, _) => CreateAndLoadTemplate();

            var btnConvertOld = new Button { Text = "旧版格式转换", Width = 108, Height = 28, Margin = new Padding(0, 0, 6, 0) };
            UiTheme.StyleSecondaryButton(btnConvertOld, 28);
            btnConvertOld.Click += BtnConvertOldFormat_Click;

            var btnOpenExcel = new Button { Text = "打开当前表格", Width = 108, Height = 28, Margin = new Padding(0, 0, 10, 0) };
            UiTheme.StyleSecondaryButton(btnOpenExcel, 28);
            btnOpenExcel.Click += (_, _) => OpenFullPath(Config.GetResolvedRateFilePath());

            var btnRuleFaq = new Button { Text = "？ 规则大白话说明", Width = 132, Height = 28, Margin = new Padding(0) };
            UiTheme.StylePillButton(btnRuleFaq, true);
            btnRuleFaq.Height = 28;
            btnRuleFaq.Click += (_, _) => MessageBox.Show(ExpressTool.PlainChineseFaqText, "资费计费规则大白话说明", MessageBoxButtons.OK, MessageBoxIcon.Information);

            fileBar.Controls.AddRange(new Control[] { btnSelectFile, btnReload, btnCreateTemplate, btnConvertOld, btnOpenExcel, btnRuleFaq });

            _lblFileInfo = new Label
            {
                Text = $"当前配置文件：{_currentRateFilePath}",
                Font = UiTheme.FontSmall,
                ForeColor = UiTheme.TextMuted,
                Dock = DockStyle.Top,
                TextAlign = ContentAlignment.MiddleLeft
            };
            UiTheme.ApplyDpiHeight(_lblFileInfo, 24);

            actionCard.Controls.Add(_lblFileInfo);
            actionCard.Controls.Add(fileBar);
            actionCard.Controls.Add(editBar);

            var tableCard = UiTheme.CreateCardPanel(new Padding(12, 8, 12, 10));
            tableCard.Dock = DockStyle.Fill;

            var filterBar = new TableLayoutPanel { Dock = DockStyle.Top, Height = 40, ColumnCount = 2, Margin = new Padding(0, 0, 0, 4) };
            filterBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            filterBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 210));

            var leftFilter = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Padding = new Padding(0, 3, 0, 0) };
            _lblFilterCompany = new Label { Text = "快递公司：", Font = UiTheme.FontBodyBold, ForeColor = UiTheme.TextBody, AutoSize = true, Margin = new Padding(0, 5, 4, 0) };
            leftFilter.Controls.Add(_lblFilterCompany);

            _cmbFilterCompany = new ComboBox { Width = 148, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(0, 1, 14, 0) };
            UiTheme.StyleComboBox(_cmbFilterCompany);
            _cmbFilterCompany.SelectedIndexChanged += (_, _) => ApplyFilter();
            leftFilter.Controls.Add(_cmbFilterCompany);

            leftFilter.Controls.Add(new Label { Text = "搜索：", Font = UiTheme.FontBodyBold, ForeColor = UiTheme.TextBody, AutoSize = true, Margin = new Padding(0, 5, 4, 0) });
            _txtSearch = new TextBox { Width = 210, PlaceholderText = "省份 / 城市 / 备注 / 分组", Margin = new Padding(0, 1, 10, 0) };
            UiTheme.StyleTextBox(_txtSearch);
            _txtSearch.TextChanged += (_, _) => ApplyFilter();
            leftFilter.Controls.Add(_txtSearch);

            var btnQuoteRule = new Button { Text = "试算此规则", Width = 98, Height = 28, Margin = new Padding(0, -1, 0, 0) };
            UiTheme.StyleSuccessButton(btnQuoteRule, 28);
            btnQuoteRule.Click += (_, _) => TriggerQuoteSelectedRule();
            leftFilter.Controls.Add(btnQuoteRule);

            _lblCount = new Label
            {
                Text = "共 0 条规则（双击行试算）",
                Font = UiTheme.FontSmall,
                ForeColor = UiTheme.TextMuted,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleRight
            };

            filterBar.Controls.Add(leftFilter, 0, 0);
            filterBar.Controls.Add(_lblCount, 1, 0);

            _ruleContextMenu = new ContextMenuStrip { Font = UiTheme.FontBody };
            _ruleContextMenu.Items.Add("编辑此规则...", null, (_, _) => EditSelectedRule());
            _ruleContextMenu.Items.Add("复制并新建...", null, (_, _) => CloneSelectedRule());
            _ruleContextMenu.Items.Add("试算此规则", null, (_, _) => TriggerQuoteSelectedRule());
            _ruleContextMenu.Items.Add(new ToolStripSeparator());
            var delMenuItem = _ruleContextMenu.Items.Add("删除此规则", null, (_, _) => DeleteSelectedRule());
            delMenuItem.ForeColor = UiTheme.Danger;

            _gridRules = new DataGridView
            {
                Dock = DockStyle.Fill,
                AutoGenerateColumns = false,
                MultiSelect = false,
                ContextMenuStrip = _ruleContextMenu
            };
            // 关键修复：传入 fullRowSelect: true，不再被覆盖为 CellSelect！
            UiTheme.StyleModernGrid(_gridRules, 30, fullRowSelect: true);

            _colCompany = new DataGridViewTextBoxColumn { HeaderText = "快递公司", DataPropertyName = "Company", Width = 118, MinimumWidth = 96 };
            _gridRules.Columns.AddRange(
                new DataGridViewTextBoxColumn { HeaderText = "状态", DataPropertyName = "Status", Width = 74, MinimumWidth = 68, DefaultCellStyle = { Alignment = DataGridViewContentAlignment.MiddleCenter } },
                _colCompany,
                new DataGridViewTextBoxColumn { HeaderText = "工作表/备注", DataPropertyName = "Remark", Width = 128, MinimumWidth = 96 },
                new DataGridViewTextBoxColumn { HeaderText = "区域分组", DataPropertyName = "RegionGroup", Width = 92, MinimumWidth = 76 },
                new DataGridViewTextBoxColumn { HeaderText = "省份", DataPropertyName = "Province", Width = 76, MinimumWidth = 64 },
                new DataGridViewTextBoxColumn { HeaderText = "城市", DataPropertyName = "City", Width = 84, MinimumWidth = 70 },
                new DataGridViewTextBoxColumn { HeaderText = "生效日期", DataPropertyName = "EffectiveText", Width = 94, MinimumWidth = 84 },
                new DataGridViewTextBoxColumn { HeaderText = "过期日期", DataPropertyName = "ExpiryText", Width = 94, MinimumWidth = 84 },
                new DataGridViewTextBoxColumn { HeaderText = "区间数", DataPropertyName = "IntervalCount", Width = 76, MinimumWidth = 68, DefaultCellStyle = { Alignment = DataGridViewContentAlignment.MiddleCenter } },
                new DataGridViewTextBoxColumn { HeaderText = "费率大白话摘要", DataPropertyName = "RateSummary", MinimumWidth = 220, AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill }
            );
            _gridRules.CellFormatting += GridRules_CellFormatting;
            _gridRules.SelectionChanged += (_, _) => UpdateSelectedRuleExplain();
            _gridRules.CellMouseDown += (_, e) =>
            {
                if (e.Button == MouseButtons.Right && e.RowIndex >= 0)
                {
                    _gridRules.ClearSelection();
                    _gridRules.Rows[e.RowIndex].Selected = true;
                    _gridRules.CurrentCell = _gridRules.Rows[e.RowIndex].Cells[Math.Max(0, e.ColumnIndex)];
                }
            };
            _gridRules.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) EditSelectedRule(); };

            // 底部选中规则「大白话资费解读」预览卡片
            var explainCard = UiTheme.CreateCardPanel(new Padding(12, 6, 12, 6), Color.FromArgb(248, 250, 252), UiTheme.CardBorder);
            explainCard.Dock = DockStyle.Bottom;
            UiTheme.ApplyDpiHeight(explainCard, 108);

            var explainHeader = new FlowLayoutPanel { Dock = DockStyle.Top, WrapContents = false, BackColor = Color.Transparent };
            UiTheme.ApplyDpiHeight(explainHeader, 28);
            explainHeader.Controls.Add(new Label
            {
                Text = "选中规则 · 大白话资费解读与快捷操作",
                AutoSize = true,
                Font = UiTheme.FontBodyBold,
                ForeColor = UiTheme.Primary,
                Margin = new Padding(0, 4, 14, 0)
            });

            var btnQuickEdit = new Button { Text = "编辑此规则", Width = 86, Height = 24, Margin = new Padding(0, 0, 6, 0) };
            UiTheme.StylePrimaryButton(btnQuickEdit, 24);
            btnQuickEdit.Click += (_, _) => EditSelectedRule();

            var btnQuickClone = new Button { Text = "复制新建", Width = 78, Height = 24, Margin = new Padding(0, 0, 6, 0) };
            UiTheme.StyleSecondaryButton(btnQuickClone, 24);
            btnQuickClone.Click += (_, _) => CloneSelectedRule();

            var btnQuickQuote = new Button { Text = "带入比价试算", Width = 98, Height = 24, Margin = new Padding(0) };
            UiTheme.StyleSuccessButton(btnQuickQuote, 24);
            btnQuickQuote.Click += (_, _) => TriggerQuoteSelectedRule();

            explainHeader.Controls.AddRange(new Control[] { btnQuickEdit, btnQuickClone, btnQuickQuote });

            _richRuleExplain = new RichTextBox
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                BorderStyle = BorderStyle.None,
                BackColor = Color.FromArgb(248, 250, 252),
                ForeColor = UiTheme.TextPrimary,
                Font = UiTheme.FontSmall,
                ScrollBars = RichTextBoxScrollBars.Vertical,
                Text = "点击上方任意一条资费规则，即可在此查看逐段大白话解读与常用重量报价速览（双击行直接打开编辑向导）。"
            };
            explainCard.Controls.Add(_richRuleExplain);
            explainCard.Controls.Add(explainHeader);

            var explainSpacer = new Panel { Dock = DockStyle.Bottom, Height = 8, BackColor = UiTheme.PageBg };

            tableCard.Controls.Add(_gridRules);
            tableCard.Controls.Add(filterBar);

            var beginnerBanner = UiTheme.CreateBanner(
                "新手 3 步维护资费：① 点「＋ 新增规则」或双击行打开编辑向导（内置 8 套简单/复杂计费模板 + 一键填省）  →  ② 下方实时看懂大白话解读  →  ③ 改完点右上绿色「保存到 Excel」",
                Color.FromArgb(239, 246, 255), UiTheme.Primary, Color.FromArgb(30, 58, 138), 32);
            UiTheme.ApplyDpiHeight(beginnerBanner, 32);

            var rulesSpacer = new Panel { Dock = DockStyle.Top, Height = 8, BackColor = UiTheme.PageBg };
            var rulesSpacerTop = new Panel { Dock = DockStyle.Top, Height = 8, BackColor = UiTheme.PageBg };
            layout.Controls.Add(tableCard);
            layout.Controls.Add(explainSpacer);
            layout.Controls.Add(explainCard);
            layout.Controls.Add(rulesSpacer);
            layout.Controls.Add(actionCard);
            layout.Controls.Add(rulesSpacerTop);
            layout.Controls.Add(beginnerBanner);
            page.Controls.Add(layout);
        }

        private void UpdateSelectedRuleExplain()
        {
            if (_richRuleExplain == null) return;
            var row = GetSelectedRuleRow();
            if (row?.RawRule == null)
            {
                _richRuleExplain.Text = "点击上方任意一条资费规则，即可在此查看逐段大白话解读与常用重量报价速览。";
                return;
            }
            var r = row.RawRule;
            string priorityHint = string.IsNullOrWhiteSpace(r.省份) || r.省份 == "默认"
                ? "优先级：全国兜底规则（未单独配置的省份走此条）"
                : (string.IsNullOrWhiteSpace(r.市)
                    ? "优先级：全省通用（若配有具体城市规则，同城优先）"
                    : "优先级：同城精确匹配（优先级最高）");
            var title = $"【{r.快递公司名称} · {row.Province}{(string.IsNullOrEmpty(r.市) ? "（全省）" : "·" + r.市)}】  {priorityHint}";
            _richRuleExplain.Text = title + "\r\n" + ExpressTool.ExplainRulePlainChinese(r, includeSamplePrices: true);
        }

        private RuleDisplayRow GetSelectedRuleRow()
        {
            var row = _gridRules.SelectedRows.Count > 0 ? _gridRules.SelectedRows[0] : _gridRules.CurrentRow;
            return row?.DataBoundItem as RuleDisplayRow;
        }

        private void GridRules_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= _gridRules.Rows.Count) return;
            if (_gridRules.Rows[e.RowIndex].DataBoundItem is not RuleDisplayRow item) return;

            var row = _gridRules.Rows[e.RowIndex];
            if (item.Status == "已过期")
            {
                row.DefaultCellStyle.BackColor = UiTheme.DangerBg;
                row.DefaultCellStyle.ForeColor = UiTheme.Danger;
            }
            else if (item.Status == "未生效")
            {
                row.DefaultCellStyle.BackColor = UiTheme.InfoBg;
                row.DefaultCellStyle.ForeColor = Color.FromArgb(12, 74, 110);
            }
        }

        private void MarkDirty(bool dirty)
        {
            _hasUnsavedChanges = dirty;
            if (_btnSaveExcel == null) return;
            if (dirty)
            {
                _btnSaveExcel.Text = "保存到 Excel *";
                UiTheme.StylePrimaryButton(_btnSaveExcel, 30);
            }
            else
            {
                _btnSaveExcel.Text = "保存到 Excel";
                UiTheme.StyleSuccessButton(_btnSaveExcel, 30);
            }
        }

        private void OpenRuleEditor(Express targetToEdit)
        {
            var companies = _workingRules.Select(r => r.快递公司名称).Distinct();
            var remarks = _workingRules.Select(r => r.Remark).Distinct();
            using var dlg = new RateRuleEditorForm(targetToEdit, companies, remarks, _isBranchRole);
            if (dlg.ShowDialog(this) != DialogResult.OK || dlg.ResultRules.Count == 0)
                return;

            if (targetToEdit != null)
            {
                int idx = _workingRules.IndexOf(targetToEdit);
                if (idx >= 0) _workingRules[idx] = dlg.ResultRules[0];
                else _workingRules.Add(dlg.ResultRules[0]);
            }
            else
            {
                _workingRules.AddRange(dlg.ResultRules);
            }

            ExpressTool.LoadRules(_workingRules);
            RefreshRules(_workingRules, _currentRateFilePath, keepDirtyFlag: true);
            MarkDirty(true);
            RulesModified?.Invoke();
            StatusReported?.Invoke(targetToEdit != null ? "规则已在内存中更新（别忘了点击“保存到 Excel”）" : $"已新增 {dlg.ResultRules.Count} 条规则（别忘了点击“保存到 Excel”）");
        }

        private void EditSelectedRule()
        {
            var row = GetSelectedRuleRow();
            if (row?.RawRule == null)
            {
                MessageBox.Show("请先选择一条资费规则。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            OpenRuleEditor(row.RawRule);
        }

        private void CloneSelectedRule()
        {
            var row = GetSelectedRuleRow();
            if (row?.RawRule == null)
            {
                MessageBox.Show("请先选择一条资费规则。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var src = row.RawRule;
            var clone = new Express
            {
                快递公司名称 = src.快递公司名称,
                Remark = src.Remark,
                区域分组 = src.区域分组,
                省份 = src.省份,
                市 = src.市,
                生效日期 = src.生效日期,
                过期日期 = src.过期日期,
                区间费用 = (src.区间费用 ?? new List<区间费用>()).Select(iv => new 区间费用
                {
                    重量区间 = iv.重量区间,
                    首重重量 = iv.首重重量,
                    首重费用 = iv.首重费用,
                    续重重量 = iv.续重重量,
                    续重费用 = iv.续重费用,
                    加收规则列表 = (iv.加收规则列表 ?? new List<加收规则明细>()).Select(a => new 加收规则明细
                    {
                        起始重量 = a.起始重量,
                        结束重量 = a.结束重量,
                        加收金额 = a.加收金额,
                        按公斤加收 = a.按公斤加收
                    }).ToList()
                }).ToList()
            };

            var companies = _workingRules.Select(r => r.快递公司名称).Distinct();
            var remarks = _workingRules.Select(r => r.Remark).Distinct();
            using var dlg = new RateRuleEditorForm(clone, companies, remarks, _isBranchRole);
            dlg.Text = "复制并新建资费规则";
            if (dlg.ShowDialog(this) != DialogResult.OK || dlg.ResultRules.Count == 0)
                return;

            _workingRules.AddRange(dlg.ResultRules);
            ExpressTool.LoadRules(_workingRules);
            RefreshRules(_workingRules, _currentRateFilePath, keepDirtyFlag: true);
            MarkDirty(true);
            RulesModified?.Invoke();
        }

        private void BtnCopyBatch_Click(object sender, EventArgs e)
        {
            if (_workingRules.Count == 0)
            {
                MessageBox.Show("当前没有可复制的资费规则。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using var dlg = new CopyRatesDialog(_workingRules, _isBranchRole);
            if (dlg.ShowDialog(this) != DialogResult.OK || dlg.ClonedRules.Count == 0)
                return;

            _workingRules.AddRange(dlg.ClonedRules);
            ExpressTool.LoadRules(_workingRules);
            RefreshRules(_workingRules, _currentRateFilePath, keepDirtyFlag: true);
            MarkDirty(true);
            RulesModified?.Invoke();
            StatusReported?.Invoke($"已批量复制 {dlg.ClonedRules.Count} 条规则，请点击“保存到 Excel”持久化");
        }

        private void DeleteSelectedRule()
        {
            var row = GetSelectedRuleRow();
            if (row?.RawRule == null)
            {
                MessageBox.Show("请先选择一条资费规则。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (MessageBox.Show(
                $"确定要删除规则：{row.Company} - {row.Province}{row.City} 吗？\n（删除后点击“保存到 Excel”才会写入文件）",
                "确认删除", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            _workingRules.Remove(row.RawRule);
            ExpressTool.LoadRules(_workingRules);
            RefreshRules(_workingRules, _currentRateFilePath, keepDirtyFlag: true);
            MarkDirty(true);
            RulesModified?.Invoke();
        }

        private void BtnSaveToExcel_Click(object sender, EventArgs e)
        {
            try
            {
                var targetPath = Config.GetResolvedRateFilePath();
                ExpressRateLoader.SaveRatesToExcel(targetPath, _workingRules, createBackup: true);
                MarkDirty(false);
                RulesModified?.Invoke();
                StatusReported?.Invoke($"已成功保存 {_workingRules.Count} 条规则到 {Path.GetFileName(targetPath)}");
                MessageBox.Show(
                    $"已成功保存 {_workingRules.Count} 条资费规则至：\n{targetPath}\n\n（原文件已自动备份为 .bak）",
                    "保存成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"保存资费规则失败：{ex.Message}\n若 Excel 正打开该文件，请先关闭后重试。",
                    "保存失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        #endregion

        #region Tab 2: 系统偏好与表头映射

        private void BuildSettingsTab(TabPage page)
        {
            var layout = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UiTheme.PageBg
            };

            // 底部统一操作栏
            var footerBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0, 8, 0, 0)
            };
            UiTheme.ApplyDpiHeight(footerBar, 46);

            var btnSave = new Button { Text = "保存并应用设置", Width = 132, Height = 34, Margin = new Padding(0, 0, 10, 0) };
            UiTheme.StylePrimaryButton(btnSave, 34);
            btnSave.Click += BtnSaveSettings_Click;

            var btnReset = new Button { Text = "恢复默认设置", Width = 112, Height = 34, Margin = new Padding(0, 0, 10, 0) };
            UiTheme.StyleSecondaryButton(btnReset, 34);
            btnReset.Click += BtnResetSettings_Click;

            var btnOpenIni = new Button { Text = "打开 config.ini", Width = 114, Height = 34, Margin = new Padding(0, 0, 8, 0) };
            UiTheme.StyleSecondaryButton(btnOpenIni, 34);
            btnOpenIni.Click += (_, _) => OpenFullPath(Config.ConfigFilePath);

            var btnOpenDir = new Button { Text = "打开程序目录", Width = 112, Height = 34, Margin = new Padding(0, 0, 8, 0) };
            UiTheme.StyleSecondaryButton(btnOpenDir, 34);
            btnOpenDir.Click += (_, _) => OpenFullPath(AppContext.BaseDirectory);

            var btnCheckUpdate = new Button { Text = "手动检查更新", Width = 112, Height = 34, Margin = new Padding(0) };
            UiTheme.StyleSecondaryButton(btnCheckUpdate, 34);
            btnCheckUpdate.Click += (_, _) => CheckUpdateRequested?.Invoke();

            footerBar.Controls.AddRange(new Control[] { btnSave, btnReset, btnOpenIni, btnOpenDir, btnCheckUpdate });

            // 二级子页签：清晰隔离「常规与对账微调参数」和「账单表头别名映射」
            var subTabs = new TabControl
            {
                Dock = DockStyle.Fill,
                Font = UiTheme.FontBody,
                Padding = new Point(12, 4)
            };

            var subPref = new TabPage("常规偏好与对账参数微调") { BackColor = UiTheme.PageBg, Padding = new Padding(4, 8, 4, 4), AutoScroll = true };
            var subMap = new TabPage("账单表头别名映射") { BackColor = UiTheme.PageBg, Padding = new Padding(4, 8, 4, 4) };

            // === 子页签 A：常规偏好 ===
            var prefCard = UiTheme.CreateCardPanel(new Padding(16, 10, 16, 10));
            prefCard.Dock = DockStyle.Top;
            UiTheme.ApplyDpiHeight(prefCard, 210);

            var lblPrefTitle = new Label
            {
                Text = "常规偏好、数据库与更新源",
                Font = UiTheme.FontCardTitle,
                ForeColor = UiTheme.TextPrimary,
                Dock = DockStyle.Top,
                TextAlign = ContentAlignment.MiddleLeft
            };
            UiTheme.ApplyDpiHeight(lblPrefTitle, 26);

            var roleRow = new FlowLayoutPanel { Dock = DockStyle.Top, WrapContents = false, Padding = new Padding(0, 2, 0, 0) };
            UiTheme.ApplyDpiHeight(roleRow, 34);
            roleRow.Controls.Add(new Label { Text = "默认使用身份：", Font = UiTheme.FontBodyBold, ForeColor = UiTheme.TextBody, AutoSize = true, Margin = new Padding(0, 5, 6, 0) });
            _cmbUsageRole = new ComboBox { Width = 280, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(0, 1, 20, 0) };
            UiTheme.StyleComboBox(_cmbUsageRole);
            _cmbUsageRole.Items.Add("客户核对端（核对快递账单，输出 5 列）");
            _cmbUsageRole.Items.Add("网点结算端（按客户算价，输出 3 列）");
            roleRow.Controls.Add(_cmbUsageRole);

            var destRow = new FlowLayoutPanel { Dock = DockStyle.Top, WrapContents = false, Padding = new Padding(0, 2, 0, 0) };
            UiTheme.ApplyDpiHeight(destRow, 34);
            destRow.Controls.Add(new Label { Text = "默认试算省份：", Font = UiTheme.FontBody, ForeColor = UiTheme.TextBody, AutoSize = true, Margin = new Padding(0, 5, 4, 0) });
            _cmbDefaultProvince = new ComboBox { Width = 110, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(0, 1, 16, 0) };
            UiTheme.StyleComboBox(_cmbDefaultProvince);
            foreach (var p in CityDict.ProvinceCityDict.Keys)
                _cmbDefaultProvince.Items.Add(p);
            _cmbDefaultProvince.SelectedIndexChanged += (_, _) => PopulateDefaultCities(_cmbDefaultProvince.Text);
            destRow.Controls.Add(_cmbDefaultProvince);

            destRow.Controls.Add(new Label { Text = "默认试算城市：", Font = UiTheme.FontBody, ForeColor = UiTheme.TextBody, AutoSize = true, Margin = new Padding(0, 5, 4, 0) });
            _cmbDefaultCity = new ComboBox { Width = 140, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(0, 1, 16, 0) };
            UiTheme.StyleComboBox(_cmbDefaultCity);
            destRow.Controls.Add(_cmbDefaultCity);

            var dbRow = new FlowLayoutPanel { Dock = DockStyle.Top, WrapContents = false, Padding = new Padding(0, 2, 0, 0) };
            UiTheme.ApplyDpiHeight(dbRow, 34);
            dbRow.Controls.Add(new Label { Text = "当前数据库文件：", Font = UiTheme.FontBodyBold, ForeColor = UiTheme.TextBody, AutoSize = true, Margin = new Padding(0, 5, 4, 0) });
            var btnSwitchDb = new Button { Text = "切换/加载老数据库(.db)...", Width = 180, Height = 26, Margin = new Padding(0, 1, 12, 0) };
            UiTheme.StyleSecondaryButton(btnSwitchDb, 26);
            btnSwitchDb.Click += BtnSwitchDatabase_Click;
            dbRow.Controls.Add(btnSwitchDb);
            _lblDatabasePath = new Label
            {
                Text = Config.GetResolvedDatabasePath(),
                Font = UiTheme.FontSmall,
                ForeColor = UiTheme.TextMuted,
                AutoSize = true,
                Margin = new Padding(0, 6, 0, 0)
            };
            dbRow.Controls.Add(_lblDatabasePath);

            var updateRow = new FlowLayoutPanel { Dock = DockStyle.Top, WrapContents = false, Padding = new Padding(0, 2, 0, 0) };
            UiTheme.ApplyDpiHeight(updateRow, 32);
            updateRow.Controls.Add(new Label { Text = "更新源地址：", Font = UiTheme.FontBody, ForeColor = UiTheme.TextBody, AutoSize = true, Margin = new Padding(0, 5, 4, 0) });
            _txtUpdateUrl = new TextBox { Width = 460, PlaceholderText = ExpressTools.helper.AppUpdateChecker.DefaultUpdateUrl, Margin = new Padding(0, 2, 0, 0) };
            UiTheme.StyleTextBox(_txtUpdateUrl);
            updateRow.Controls.Add(_txtUpdateUrl);

            var optsRow = new FlowLayoutPanel { Dock = DockStyle.Top, WrapContents = false, Padding = new Padding(0, 3, 0, 0) };
            UiTheme.ApplyDpiHeight(optsRow, 30);
            _chkAutoBackup = new CheckBox
            {
                Text = "批量核对前自动备份原文件（推荐）",
                AutoSize = true,
                Font = UiTheme.FontBody,
                ForeColor = UiTheme.TextPrimary,
                Margin = new Padding(0, 2, 24, 0),
                Cursor = Cursors.Hand
            };
            _chkAutoCheckUpdate = new CheckBox
            {
                Text = "启动时自动检查 GitHub 新版本",
                AutoSize = true,
                Font = UiTheme.FontBody,
                ForeColor = UiTheme.TextBody,
                Margin = new Padding(0, 2, 0, 0),
                Cursor = Cursors.Hand
            };
            optsRow.Controls.AddRange(new Control[] { _chkAutoBackup, _chkAutoCheckUpdate });

            prefCard.Controls.Add(optsRow);
            prefCard.Controls.Add(updateRow);
            prefCard.Controls.Add(dbRow);
            prefCard.Controls.Add(destRow);
            prefCard.Controls.Add(roleRow);
            prefCard.Controls.Add(lblPrefTitle);

            // === 子页签 A 下半卡片：内部对账与低密度核算参数微调 ===
            var paramsCard = UiTheme.CreateCardPanel(new Padding(16, 10, 16, 12));
            paramsCard.Dock = DockStyle.Top;
            UiTheme.ApplyDpiHeight(paramsCard, 250);

            var lblParamsTitle = new Label
            {
                Text = "内部对账与低密度核算参数微调（改完点击底部「保存并应用设置」立即生效）",
                Font = UiTheme.FontCardTitle,
                ForeColor = UiTheme.Primary,
                Dock = DockStyle.Top,
                TextAlign = ContentAlignment.MiddleLeft
            };
            UiTheme.ApplyDpiHeight(lblParamsTitle, 26);

            var pChecks = new FlowLayoutPanel { Dock = DockStyle.Top, WrapContents = false, Padding = new Padding(0, 2, 0, 4) };
            UiTheme.ApplyDpiHeight(pChecks, 32);
            _chkEnableLowDense = new CheckBox { Text = "启用历史相似品低密度重量参考", AutoSize = true, Margin = new Padding(0, 3, 22, 0), Cursor = Cursors.Hand };
            _chkOnlyFlagOvercharge = new CheckBox { Text = "客户模式仅标出多收差价（关闭则多/少收都显示）", AutoSize = true, Margin = new Padding(0, 3, 22, 0), Cursor = Cursors.Hand };
            _chkGenerateSummarySheet = new CheckBox { Text = "自动生成 Excel「核对分析报表」首页", AutoSize = true, Margin = new Padding(0, 3, 0, 0), Cursor = Cursors.Hand };
            pChecks.Controls.AddRange(new Control[] { _chkEnableLowDense, _chkOnlyFlagOvercharge, _chkGenerateSummarySheet });

            var pGrid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 4, BackColor = Color.Transparent };
            pGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 168));
            pGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            pGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 178));
            pGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            for (int r = 0; r < 4; r++)
                pGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 25));

            NumericUpDown MakeNum(decimal min, decimal max, decimal inc, int decimals) => new()
            {
                Minimum = min,
                Maximum = max,
                Increment = inc,
                DecimalPlaces = decimals,
                Width = 96,
                Font = UiTheme.FontBody,
                Margin = new Padding(0, 4, 8, 2)
            };
            Label MakeParamLbl(string text) => new()
            {
                Text = text,
                Font = UiTheme.FontBodyBold,
                ForeColor = UiTheme.TextBody,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            };
            Control WrapWithHint(Control ctrl, string hint)
            {
                var fp = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, BackColor = Color.Transparent };
                fp.Controls.Add(ctrl);
                fp.Controls.Add(new Label { Text = hint, AutoSize = true, Font = UiTheme.FontSmall, ForeColor = UiTheme.TextMuted, Margin = new Padding(0, 7, 0, 0) });
                return fp;
            }

            _numWeightDiffThreshold = MakeNum(0m, 50m, 0.05m, 2);
            _numLowDenseMinRatio = MakeNum(1m, 100m, 1m, 0);
            _numLowDenseMinSample = MakeNum(1m, 100m, 1m, 0);
            _numExcludeMonthEndDays = MakeNum(0m, 15m, 1m, 0);
            _numGramToKgThreshold = MakeNum(0m, 10000m, 50m, 0);
            _txtSkipSheetKeywords = new TextBox { Dock = DockStyle.Fill, Margin = new Padding(0, 5, 0, 5), PlaceholderText = "英文逗号分隔，如：拦截,批货,退改件,追责,退改,退货" };
            UiTheme.StyleTextBox(_txtSkipSheetKeywords);

            pGrid.Controls.Add(MakeParamLbl("重量差异提醒阈值(kg)："), 0, 0);
            pGrid.Controls.Add(WrapWithHint(_numWeightDiffThreshold, "大于此值提示重量差异"), 1, 0);
            pGrid.Controls.Add(MakeParamLbl("低密度区间最小占比(%)："), 2, 0);
            pGrid.Controls.Add(WrapWithHint(_numLowDenseMinRatio, "过滤偶发极低重异常单"), 3, 0);

            pGrid.Controls.Add(MakeParamLbl("低密度最小保留样本数："), 0, 1);
            pGrid.Controls.Add(WrapWithHint(_numLowDenseMinSample, "样本超此数则不受占比限制"), 1, 1);
            pGrid.Controls.Add(MakeParamLbl("低密度排除月末天数："), 2, 1);
            pGrid.Controls.Add(WrapWithHint(_numExcludeMonthEndDays, "0=不排除月末冲量单"), 3, 1);

            pGrid.Controls.Add(MakeParamLbl("克→千克自动换算阈值："), 0, 2);
            pGrid.Controls.Add(WrapWithHint(_numGramToKgThreshold, "0=关闭(重货>100kg必改0)"), 1, 2);

            pGrid.Controls.Add(MakeParamLbl("跳过工作表关键词："), 0, 3);
            pGrid.Controls.Add(_txtSkipSheetKeywords, 1, 3);
            pGrid.SetColumnSpan(_txtSkipSheetKeywords, 3);

            paramsCard.Controls.Add(pGrid);
            paramsCard.Controls.Add(pChecks);
            paramsCard.Controls.Add(lblParamsTitle);

            // 大件与偏远附加费智能识别卡片
            var surchargeCard = UiTheme.CreateCardPanel(new Padding(16, 10, 16, 10));
            surchargeCard.Dock = DockStyle.Top;
            UiTheme.ApplyDpiHeight(surchargeCard, 178);

            var lblSurchargeTitle = new Label
            {
                Text = "大件 / 超重 / 偏远地区附加费智能提醒",
                Font = UiTheme.FontCardTitle,
                ForeColor = UiTheme.TextPrimary,
                Dock = DockStyle.Top,
                TextAlign = ContentAlignment.MiddleLeft
            };
            UiTheme.ApplyDpiHeight(lblSurchargeTitle, 26);

            _chkEnableSurcharge = new CheckBox
            {
                Text = "对账时自动识别超长件、超重件及偏远/乡镇地址并提示参考附加费",
                AutoSize = true,
                Dock = DockStyle.Top,
                ForeColor = UiTheme.TextBody,
                Cursor = Cursors.Hand
            };
            UiTheme.ApplyDpiHeight(_chkEnableSurcharge, 26);

            var sGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 4,
                RowCount = 3,
                BackColor = Color.Transparent,
                Padding = new Padding(0, 4, 0, 0)
            };
            sGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 148));
            sGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            sGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 148));
            sGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            for (int i = 0; i < 3; i++)
                sGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));

            _numOversizeCm = new NumericUpDown { Width = 86, DecimalPlaces = 0, Minimum = 10, Maximum = 1000, Increment = 10 };
            _numOverweightKg = new NumericUpDown { Width = 86, DecimalPlaces = 1, Minimum = 1, Maximum = 500, Increment = 5 };
            _numOversizeFee = new NumericUpDown { Width = 86, DecimalPlaces = 2, Minimum = 0, Maximum = 999, Increment = 1 };
            _numRemoteFee = new NumericUpDown { Width = 86, DecimalPlaces = 2, Minimum = 0, Maximum = 999, Increment = 1 };
            _txtRemoteKeywords = new TextBox { Dock = DockStyle.Fill, Margin = new Padding(0, 3, 0, 3), PlaceholderText = "逗号分隔，如：新疆,西藏,青海,村,镇" };
            UiTheme.StyleTextBox(_txtRemoteKeywords);

            sGrid.Controls.Add(MakeParamLbl("单边超长阈值(cm)："), 0, 0);
            sGrid.Controls.Add(WrapWithHint(_numOversizeCm, "解析长宽高最大值"), 1, 0);
            sGrid.Controls.Add(MakeParamLbl("超重提醒阈值(kg)："), 2, 0);
            sGrid.Controls.Add(WrapWithHint(_numOverweightKg, "超过提示大件费"), 3, 0);

            sGrid.Controls.Add(MakeParamLbl("超长参考附加费(元)："), 0, 1);
            sGrid.Controls.Add(WrapWithHint(_numOversizeFee, "仅提示不改算价"), 1, 1);
            sGrid.Controls.Add(MakeParamLbl("偏远参考派费(元)："), 2, 1);
            sGrid.Controls.Add(WrapWithHint(_numRemoteFee, "仅提示不改算价"), 3, 1);

            sGrid.Controls.Add(MakeParamLbl("偏远/乡镇关键词："), 0, 2);
            sGrid.Controls.Add(_txtRemoteKeywords, 1, 2);
            sGrid.SetColumnSpan(_txtRemoteKeywords, 3);

            surchargeCard.Controls.Add(sGrid);
            surchargeCard.Controls.Add(_chkEnableSurcharge);
            surchargeCard.Controls.Add(lblSurchargeTitle);

            // 多账套管理与数据库自动压缩备份卡片
            var wsCard = UiTheme.CreateCardPanel(new Padding(16, 10, 16, 10));
            wsCard.Dock = DockStyle.Top;
            UiTheme.ApplyDpiHeight(wsCard, 128);

            var lblWsTitle = new Label
            {
                Text = "多账套切换与数据库自动压缩备份（.zip）",
                Font = UiTheme.FontCardTitle,
                ForeColor = UiTheme.TextPrimary,
                Dock = DockStyle.Top,
                TextAlign = ContentAlignment.MiddleLeft
            };
            UiTheme.ApplyDpiHeight(lblWsTitle, 26);

            var wsRow = new FlowLayoutPanel { Dock = DockStyle.Top, WrapContents = false, Padding = new Padding(0, 4, 0, 0) };
            UiTheme.ApplyDpiHeight(wsRow, 36);
            wsRow.Controls.Add(new Label { Text = "当前账套：", Font = UiTheme.FontBodyBold, ForeColor = UiTheme.TextBody, AutoSize = true, Margin = new Padding(0, 6, 6, 0) });
            _cmbWorkspace = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 190, Margin = new Padding(0, 2, 8, 0) };
            UiTheme.StyleComboBox(_cmbWorkspace);
            var btnSwitchWs = new Button { Text = "切换账套", Width = 86, Height = 28, Margin = new Padding(0, 1, 6, 0) };
            UiTheme.StylePrimaryButton(btnSwitchWs, 28);
            btnSwitchWs.Click += BtnSwitchWorkspace_Click;
            var btnNewWs = new Button { Text = "新建账套", Width = 86, Height = 28, Margin = new Padding(0, 1, 6, 0) };
            UiTheme.StyleSecondaryButton(btnNewWs, 28);
            btnNewWs.Click += BtnNewWorkspace_Click;
            var btnDelWs = new Button { Text = "删除账套", Width = 86, Height = 28, Margin = new Padding(0, 1, 0, 0) };
            UiTheme.StyleSecondaryButton(btnDelWs, 28);
            btnDelWs.Click += BtnDeleteWorkspace_Click;
            wsRow.Controls.AddRange(new Control[] { _cmbWorkspace, btnSwitchWs, btnNewWs, btnDelWs });

            var bkRow = new FlowLayoutPanel { Dock = DockStyle.Top, WrapContents = false, Padding = new Padding(0, 4, 0, 0) };
            UiTheme.ApplyDpiHeight(bkRow, 36);
            _chkAutoBackupDb = new CheckBox { Text = "启动时自动压缩备份数据库", AutoSize = true, ForeColor = UiTheme.TextBody, Margin = new Padding(0, 5, 14, 0), Cursor = Cursors.Hand };
            bkRow.Controls.Add(_chkAutoBackupDb);
            bkRow.Controls.Add(new Label { Text = "保留份数：", AutoSize = true, ForeColor = UiTheme.TextBody, Margin = new Padding(0, 6, 4, 0) });
            _numBackupKeepCount = new NumericUpDown { Width = 60, Minimum = 1, Maximum = 100, Value = 7, Margin = new Padding(0, 2, 14, 0) };
            bkRow.Controls.Add(_numBackupKeepCount);
            var btnBackupNow = new Button { Text = "立即压缩备份 (.zip)", Width = 144, Height = 28, Margin = new Padding(0, 1, 8, 0) };
            UiTheme.StyleSuccessButton(btnBackupNow, 28);
            btnBackupNow.Click += BtnBackupNow_Click;
            var btnOpenBkDir = new Button { Text = "打开备份目录", Width = 106, Height = 28, Margin = new Padding(0, 1, 0, 0) };
            UiTheme.StyleSecondaryButton(btnOpenBkDir, 28);
            btnOpenBkDir.Click += (_, _) =>
            {
                Directory.CreateDirectory(WorkspaceProfileManager.DefaultBackupDirectory);
                OpenFullPath(WorkspaceProfileManager.DefaultBackupDirectory);
            };
            bkRow.Controls.Add(btnBackupNow);
            bkRow.Controls.Add(btnOpenBkDir);

            wsCard.Controls.Add(bkRow);
            wsCard.Controls.Add(wsRow);
            wsCard.Controls.Add(lblWsTitle);

            var prefSpacer = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = UiTheme.PageBg };
            var prefSpacer2 = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = UiTheme.PageBg };
            var prefSpacer3 = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = UiTheme.PageBg };
            subPref.Controls.Add(wsCard);
            subPref.Controls.Add(prefSpacer3);
            subPref.Controls.Add(surchargeCard);
            subPref.Controls.Add(prefSpacer2);
            subPref.Controls.Add(paramsCard);
            subPref.Controls.Add(prefSpacer);
            subPref.Controls.Add(prefCard);

            // === 子页签 B：表头别名映射（宽敞全屏编辑） ===
            var mapCard = UiTheme.CreateCardPanel(new Padding(14, 10, 14, 10));
            mapCard.Dock = DockStyle.Fill;

            var mapHeader = new Label
            {
                Text = "账单表头别名映射（可直接双击单元格修改，多个别名用英文逗号 , 分隔；已支持精确优先防抢占匹配）",
                Font = UiTheme.FontCardTitle,
                ForeColor = UiTheme.TextPrimary,
                Dock = DockStyle.Top,
                Height = 28
            };

            _gridFieldMapping = new DataGridView
            {
                Dock = DockStyle.Fill,
                AutoGenerateColumns = false,
                ReadOnly = false,
                EditMode = DataGridViewEditMode.EditOnEnter
            };
            UiTheme.StyleModernGrid(_gridFieldMapping, 30, fullRowSelect: false);
            _gridFieldMapping.ReadOnly = false;
            _gridFieldMapping.Columns.AddRange(
                new DataGridViewTextBoxColumn { HeaderText = "字段标识", DataPropertyName = "FieldName", Width = 156, ReadOnly = true },
                new DataGridViewTextBoxColumn { HeaderText = "中文说明", DataPropertyName = "DisplayName", Width = 152, ReadOnly = true },
                new DataGridViewTextBoxColumn { HeaderText = "可识别表头别名（逗号分隔）", DataPropertyName = "AliasesText", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill },
                new DataGridViewCheckBoxColumn { HeaderText = "必填", DataPropertyName = "IsRequired", Width = 64 },
                new DataGridViewCheckBoxColumn { HeaderText = "重量列", DataPropertyName = "IsWeight", Width = 72 }
            );

            mapCard.Controls.Add(_gridFieldMapping);
            mapCard.Controls.Add(mapHeader);
            subMap.Controls.Add(mapCard);

            subTabs.TabPages.Add(subPref);
            subTabs.TabPages.Add(subMap);

            layout.Controls.Add(subTabs);
            layout.Controls.Add(footerBar);
            page.Controls.Add(layout);
        }

        private void PopulateDefaultCities(string province)
        {
            _cmbDefaultCity.Items.Clear();
            if (!string.IsNullOrEmpty(province) && CityDict.ProvinceCityDict.TryGetValue(province, out var cities))
            {
                foreach (var c in cities)
                    _cmbDefaultCity.Items.Add(c);
                if (_cmbDefaultCity.Items.Count > 0)
                    _cmbDefaultCity.SelectedIndex = 0;
            }
        }

        public void LoadSettingsToUi()
        {
            _cmbUsageRole.SelectedIndex = Config.UsageRole == AppUsageRole.BranchBilling ? 1 : 0;

            int pIdx = _cmbDefaultProvince.FindStringExact(Config.DefaultProvince);
            if (pIdx < 0 && _cmbDefaultProvince.Items.Count > 0) pIdx = 0;
            if (pIdx >= 0)
            {
                _cmbDefaultProvince.SelectedIndex = pIdx;
                PopulateDefaultCities(_cmbDefaultProvince.Text);
                int cIdx = _cmbDefaultCity.FindString(Config.DefaultCity);
                if (cIdx >= 0) _cmbDefaultCity.SelectedIndex = cIdx;
            }

            _chkAutoBackup.Checked = Config.AutoBackupBeforeReconcile;
            _chkAutoCheckUpdate.Checked = Config.AutoCheckUpdate;
            if (_txtUpdateUrl != null)
                _txtUpdateUrl.Text = Config.UpdateUrl ?? ExpressTools.helper.AppUpdateChecker.DefaultUpdateUrl;

            if (_chkEnableLowDense != null) _chkEnableLowDense.Checked = Config.EnableLowDenseWeightCheck;
            if (_chkOnlyFlagOvercharge != null) _chkOnlyFlagOvercharge.Checked = Config.OnlyFlagOvercharge;
            if (_chkGenerateSummarySheet != null) _chkGenerateSummarySheet.Checked = Config.GenerateExcelSummarySheet;
            if (_numWeightDiffThreshold != null) _numWeightDiffThreshold.Value = Math.Clamp(Config.WeightDiffThresholdKg, _numWeightDiffThreshold.Minimum, _numWeightDiffThreshold.Maximum);
            if (_numLowDenseMinRatio != null) _numLowDenseMinRatio.Value = Math.Clamp(Config.LowDenseMinRatio * 100m, _numLowDenseMinRatio.Minimum, _numLowDenseMinRatio.Maximum);
            if (_numLowDenseMinSample != null) _numLowDenseMinSample.Value = Math.Clamp(Config.LowDenseMinSampleCount, (int)_numLowDenseMinSample.Minimum, (int)_numLowDenseMinSample.Maximum);
            if (_numExcludeMonthEndDays != null) _numExcludeMonthEndDays.Value = Math.Clamp(Config.LowDenseExcludeMonthEndDays, (int)_numExcludeMonthEndDays.Minimum, (int)_numExcludeMonthEndDays.Maximum);
            if (_numGramToKgThreshold != null) _numGramToKgThreshold.Value = Math.Clamp(Config.GramToKgThreshold, _numGramToKgThreshold.Minimum, _numGramToKgThreshold.Maximum);
            if (_txtSkipSheetKeywords != null) _txtSkipSheetKeywords.Text = string.Join(",", Config.SkipSheetKeywords ?? new List<string>());
            if (_lblDatabasePath != null)
            {
                var dbPath = Config.GetResolvedDatabasePath();
                _lblDatabasePath.Text = File.Exists(dbPath) ? dbPath : $"{dbPath}（新建/未找到）";
            }

            if (_chkEnableSurcharge != null) _chkEnableSurcharge.Checked = Config.EnableSurchargeAudit;
            if (_txtRemoteKeywords != null) _txtRemoteKeywords.Text = string.Join(",", Config.RemoteAreaKeywords ?? new List<string>());
            if (_numOversizeCm != null) _numOversizeCm.Value = Math.Clamp(Config.OversizeSingleSideCm, _numOversizeCm.Minimum, _numOversizeCm.Maximum);
            if (_numOverweightKg != null) _numOverweightKg.Value = Math.Clamp(Config.OverweightThresholdKg, _numOverweightKg.Minimum, _numOverweightKg.Maximum);
            if (_numRemoteFee != null) _numRemoteFee.Value = Math.Clamp(Config.RemoteAreaExtraFee, _numRemoteFee.Minimum, _numRemoteFee.Maximum);
            if (_numOversizeFee != null) _numOversizeFee.Value = Math.Clamp(Config.OversizeExtraFee, _numOversizeFee.Minimum, _numOversizeFee.Maximum);

            if (_chkAutoBackupDb != null) _chkAutoBackupDb.Checked = Config.AutoBackupDbOnStartup;
            if (_numBackupKeepCount != null) _numBackupKeepCount.Value = Math.Clamp(Config.AutoBackupKeepCount, (int)_numBackupKeepCount.Minimum, (int)_numBackupKeepCount.Maximum);
            RefreshWorkspaceCombo();

            _mappingRows = new BindingList<FieldMappingRow>(
                Config.FieldConfigs.Select(fc => new FieldMappingRow
                {
                    FieldName = fc.FieldName,
                    DisplayName = Config.GetFieldDisplayName(fc.FieldName),
                    AliasesText = string.Join(",", fc.Aliases ?? new List<string>()),
                    IsRequired = fc.IsRequired,
                    IsWeight = fc.IsWeight
                }).ToList());
            _gridFieldMapping.DataSource = _mappingRows;
        }

        private void RefreshWorkspaceCombo()
        {
            if (_cmbWorkspace == null) return;
            var list = WorkspaceProfileManager.LoadWorkspaces();
            _cmbWorkspace.Items.Clear();
            int selIdx = 0;
            for (int i = 0; i < list.Count; i++)
            {
                _cmbWorkspace.Items.Add(list[i].Name);
                if (string.Equals(list[i].Name, Config.ActiveWorkspaceName, StringComparison.OrdinalIgnoreCase))
                    selIdx = i;
            }
            if (_cmbWorkspace.Items.Count > 0)
                _cmbWorkspace.SelectedIndex = selIdx;
        }

        private void BtnSwitchWorkspace_Click(object sender, EventArgs e)
        {
            var selected = _cmbWorkspace?.SelectedItem?.ToString();
            if (string.IsNullOrWhiteSpace(selected)) return;
            var profile = WorkspaceProfileManager.LoadWorkspaces()
                .FirstOrDefault(w => string.Equals(w.Name, selected, StringComparison.OrdinalIgnoreCase));
            if (profile == null) return;

            WorkspaceProfileManager.ApplyWorkspaceToConfig(profile);
            WorkspaceSwitched?.Invoke(profile);
            StatusReported?.Invoke($"已切换至账套：{profile.Name}");
        }

        private void BtnNewWorkspace_Click(object sender, EventArgs e)
        {
            using var dlg = new Form
            {
                Text = "新建独立账套",
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                ClientSize = new Size(440, 210),
                Font = UiTheme.FontBody,
                BackColor = UiTheme.CardBg
            };
            var lblName = new Label { Text = "账套名称：", Left = 20, Top = 22, Width = 96 };
            var txtName = new TextBox { Left = 120, Top = 18, Width = 290, PlaceholderText = "例如：2027旗舰店 / B客户结算" };
            var lblRole = new Label { Text = "默认身份：", Left = 20, Top = 64, Width = 96 };
            var cmbRole = new ComboBox { Left = 120, Top = 60, Width = 290, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbRole.Items.AddRange(new object[] { "客户核对端", "网点结算端" });
            cmbRole.SelectedIndex = (int)Config.UsageRole;
            var lblHint = new Label { Text = "将自动创建独立的 SQLite 数据库文件，与当前账套数据完全隔离。", Left = 20, Top = 104, Width = 390, ForeColor = UiTheme.TextMuted };
            var btnOk = new Button { Text = "创建并切换", Left = 216, Top = 154, Width = 98, Height = 32, DialogResult = DialogResult.OK };
            var btnCancel = new Button { Text = "取消", Left = 324, Top = 154, Width = 86, Height = 32, DialogResult = DialogResult.Cancel };
            UiTheme.StylePrimaryButton(btnOk, 32);
            UiTheme.StyleSecondaryButton(btnCancel, 32);
            dlg.Controls.AddRange(new Control[] { lblName, txtName, lblRole, cmbRole, lblHint, btnOk, btnCancel });
            dlg.AcceptButton = btnOk;
            dlg.CancelButton = btnCancel;

            if (dlg.ShowDialog(this) != DialogResult.OK || string.IsNullOrWhiteSpace(txtName.Text))
                return;

            var name = txtName.Text.Trim();
            var safe = new string(name.Select(ch => Path.GetInvalidFileNameChars().Contains(ch) ? '_' : ch).ToArray());
            var dbRelPath = Path.Combine("data", $"express_{safe}.db");
            var profile = new WorkspaceProfile
            {
                Name = name,
                DatabasePath = dbRelPath,
                RateFilePath = Config.RateFilePath,
                UsageRole = cmbRole.SelectedIndex == 1 ? AppUsageRole.BranchBilling : AppUsageRole.CustomerAudit,
                CreatedAt = DateTime.Now
            };
            WorkspaceProfileManager.AddOrUpdateWorkspace(profile);
            WorkspaceProfileManager.ApplyWorkspaceToConfig(profile);
            RefreshWorkspaceCombo();
            WorkspaceSwitched?.Invoke(profile);
        }

        private void BtnDeleteWorkspace_Click(object sender, EventArgs e)
        {
            var selected = _cmbWorkspace?.SelectedItem?.ToString();
            if (string.IsNullOrWhiteSpace(selected)) return;
            if (WorkspaceProfileManager.LoadWorkspaces().Count <= 1)
            {
                MessageBox.Show(this, "至少需要保留一个账套。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (MessageBox.Show(this, $"确定要移除账套「{selected}」配置吗？\n（仅移除列表项，不会删除磁盘上的数据库文件）",
                "确认移除", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            WorkspaceProfileManager.DeleteWorkspace(selected);
            var remaining = WorkspaceProfileManager.LoadWorkspaces()[0];
            WorkspaceProfileManager.ApplyWorkspaceToConfig(remaining);
            RefreshWorkspaceCombo();
            WorkspaceSwitched?.Invoke(remaining);
        }

        private void BtnBackupNow_Click(object sender, EventArgs e)
        {
            try
            {
                var dbPath = Config.GetResolvedDatabasePath();
                var zipPath = WorkspaceProfileManager.BackupDatabaseToZip(dbPath, keepCount: (int)_numBackupKeepCount.Value);
                if (string.IsNullOrEmpty(zipPath))
                {
                    MessageBox.Show(this, "当前数据库文件尚不存在，无法备份。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                MessageBox.Show(this, $"已生成压缩备份：\n{zipPath}", "备份成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
                StatusReported?.Invoke($"数据库已备份至：{Path.GetFileName(zipPath)}");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, $"备份失败：{ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnSwitchDatabase_Click(object sender, EventArgs e)
        {
            using var open = new OpenFileDialog
            {
                Filter = "SQLite 数据库文件 (*.db;*.sqlite)|*.db;*.sqlite|所有文件 (*.*)|*.*",
                Title = "选择历史或现有快递单号数据库（express.db）"
            };
            if (open.ShowDialog(this) != DialogResult.OK)
                return;

            Config.DatabasePath = open.FileName;
            Config.Save();
            if (_lblDatabasePath != null)
                _lblDatabasePath.Text = open.FileName;
            DatabaseChanged?.Invoke(open.FileName);
        }

        private void BtnSaveSettings_Click(object sender, EventArgs e)
        {
            _gridFieldMapping.EndEdit();

            Config.UsageRole = _cmbUsageRole.SelectedIndex == 1 ? AppUsageRole.BranchBilling : AppUsageRole.CustomerAudit;
            Config.DefaultProvince = _cmbDefaultProvince.Text;
            Config.DefaultCity = _cmbDefaultCity.Text;
            Config.AutoBackupBeforeReconcile = _chkAutoBackup.Checked;
            Config.AutoCheckUpdate = _chkAutoCheckUpdate.Checked;
            if (_txtUpdateUrl != null && !string.IsNullOrWhiteSpace(_txtUpdateUrl.Text))
                Config.UpdateUrl = _txtUpdateUrl.Text.Trim();

            if (_chkEnableLowDense != null) Config.EnableLowDenseWeightCheck = _chkEnableLowDense.Checked;
            if (_chkOnlyFlagOvercharge != null) Config.OnlyFlagOvercharge = _chkOnlyFlagOvercharge.Checked;
            if (_chkGenerateSummarySheet != null) Config.GenerateExcelSummarySheet = _chkGenerateSummarySheet.Checked;
            if (_numWeightDiffThreshold != null) Config.WeightDiffThresholdKg = _numWeightDiffThreshold.Value;
            if (_numLowDenseMinRatio != null) Config.LowDenseMinRatio = _numLowDenseMinRatio.Value / 100m;
            if (_numLowDenseMinSample != null) Config.LowDenseMinSampleCount = (int)_numLowDenseMinSample.Value;
            if (_numExcludeMonthEndDays != null) Config.LowDenseExcludeMonthEndDays = (int)_numExcludeMonthEndDays.Value;
            if (_numGramToKgThreshold != null) Config.GramToKgThreshold = _numGramToKgThreshold.Value;
            if (_txtSkipSheetKeywords != null)
            {
                Config.SkipSheetKeywords = _txtSkipSheetKeywords.Text
                    .Split(new[] { ',', '，' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(s => s.Trim())
                    .Where(s => !string.IsNullOrEmpty(s))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();
            }

            if (_chkEnableSurcharge != null) Config.EnableSurchargeAudit = _chkEnableSurcharge.Checked;
            if (_txtRemoteKeywords != null)
            {
                Config.RemoteAreaKeywords = _txtRemoteKeywords.Text
                    .Split(new[] { ',', '，' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(s => s.Trim())
                    .Where(s => !string.IsNullOrEmpty(s))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();
            }
            if (_numOversizeCm != null) Config.OversizeSingleSideCm = _numOversizeCm.Value;
            if (_numOverweightKg != null) Config.OverweightThresholdKg = _numOverweightKg.Value;
            if (_numRemoteFee != null) Config.RemoteAreaExtraFee = _numRemoteFee.Value;
            if (_numOversizeFee != null) Config.OversizeExtraFee = _numOversizeFee.Value;
            if (_chkAutoBackupDb != null) Config.AutoBackupDbOnStartup = _chkAutoBackupDb.Checked;
            if (_numBackupKeepCount != null) Config.AutoBackupKeepCount = (int)_numBackupKeepCount.Value;

            Config.FieldConfigs = _mappingRows.Select(row => new Config.FieldConfig
            {
                FieldName = row.FieldName,
                DisplayName = row.DisplayName,
                Aliases = (row.AliasesText ?? string.Empty)
                    .Split(new[] { ',', '，' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(s => s.Trim())
                    .Where(s => !string.IsNullOrEmpty(s))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList(),
                IsRequired = row.IsRequired,
                IsWeight = row.IsWeight
            }).ToList();

            Config.Save();
            SettingsSaved?.Invoke();
            StatusReported?.Invoke("设置已保存并立即生效");
            MessageBox.Show("系统偏好与表头映射已保存至 config.ini 并立即生效。", "保存成功",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void BtnResetSettings_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show(
                "确定要将使用身份、默认试算地区、备份开关与全部表头映射恢复为出厂推荐默认值吗？",
                "确认恢复默认",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            Config.ResetToDefaults(saveImmediately: true);
            LoadSettingsToUi();
            SettingsSaved?.Invoke();
            StatusReported?.Invoke("已恢复推荐默认设置");
        }

        #endregion

        #region Tab 3: 快速上手与快捷键

        private void BuildGuideTab(TabPage page)
        {
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                BackColor = UiTheme.PageBg
            };
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var stepsGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 3,
                RowCount = 1,
                Margin = new Padding(0, 0, 0, 12)
            };
            stepsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            stepsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            stepsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34f));

            stepsGrid.Controls.Add(CreateStepCard(
                "第 1 步", "准备与可视化编辑资费",
                "可直接在本页点“＋ 新增规则”或“整套复制/调价”可视化维护邮费，改完点“保存到 Excel”即可，也支持一键生成标准模板。",
                "新增资费规则", UiTheme.Primary,
                () => OpenRuleEditor(null)), 0, 0);

            stepsGrid.Controls.Add(CreateStepCard(
                "第 2 步", "切换使用身份",
                "左侧导航上方可一键切换「客户核对端」（核对快递账单/找最低价）与「网点结算端」（按客户算价/导出客户专属价目表）。",
                "前往单号台账", UiTheme.Info,
                () => NavigateToLedgerRequested?.Invoke()), 1, 0);

            var step3 = CreateStepCard(
                "第 3 步", "拖入账单批量处理",
                "将账单文件夹拖入「批量对账中心」，自动备份原文件、转换 .xls 并输出核对重量、核对价、差价与公式说明。",
                "前往批量对账", UiTheme.Success,
                () => NavigateToReconcileRequested?.Invoke());
            step3.Margin = new Padding(0);
            stepsGrid.Controls.Add(step3, 2, 0);

            var tipsCard = UiTheme.CreateCardPanel(new Padding(16, 12, 16, 12));
            tipsCard.Dock = DockStyle.Fill;
            var tipsHeader = new TableLayoutPanel { Dock = DockStyle.Top, Height = 30, ColumnCount = 2 };
            tipsHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            tipsHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
            tipsHeader.Controls.Add(new Label
            {
                Text = "快捷键与高效操作技巧",
                Font = UiTheme.FontCardTitle,
                ForeColor = UiTheme.TextPrimary,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            }, 0, 0);
            var btnTryQuote = new Button { Text = "前往运费试算", Dock = DockStyle.Fill, Margin = new Padding(0, 1, 0, 2) };
            UiTheme.StyleSecondaryButton(btnTryQuote, 0);
            btnTryQuote.Click += (_, _) => NavigateToQuoteRequested?.Invoke();
            tipsHeader.Controls.Add(btnTryQuote, 1, 0);

            var lblTips = new Label
            {
                Dock = DockStyle.Fill,
                Font = new Font(UiTheme.FontFamilyName, 9.5f),
                ForeColor = UiTheme.TextBody,
                Padding = new Padding(2, 8, 2, 2),
                Text =
                    "【客户核对端 3 步流程】 ① 左上角选「客户核对」 → ② 在本页维护快递协议价 → ③ 拖入账单到「批量对账中心」，自动生成「核对分析报表」与申诉建议\r\n" +
                    "【网点结算端 3 步流程】 ① 左上角选「网点结算」 → ② 用「整套复制/调价」快速给客户建价 → ③ 拖入发货表自动算价，或到试算页一键导出客户全国报价表\r\n\r\n" +
                    "•  Ctrl + 1 / 2 / 3 / 4 ：快速切换「批量对账」「运费试算」「单号台账」「资费规则与设置」\r\n" +
                    "•  F5 ：刷新当前页面数据（规则管理/对账中心会重载资费规则，台账会刷新当前分页）\r\n" +
                    "•  全链路联动 ：核对异常单双击即可带入试算复核；试算页点「查看/编辑规则」直达规则表；单号台账实时显示全量筛选账单/核对总额与均重\r\n" +
                    "•  GitHub 自动更新 ：系统设置中点击「手动检查更新」可自动连接 GitHub Releases 获取最新版与更新说明\r\n" +
                    "•  双层备份安全 ：批处理前自动备份账单至 _backup_时间戳 目录；重复核对会自动清理旧结果列，绝不叠加脏列"
            };

            tipsCard.Controls.Add(lblTips);
            tipsCard.Controls.Add(tipsHeader);

            layout.Controls.Add(stepsGrid, 0, 0);
            layout.Controls.Add(tipsCard, 0, 1);
            page.Controls.Add(layout);
        }

        private static Panel CreateStepCard(string stepBadge, string title, string desc, string btnText, Color accent, Action onClick)
        {
            var card = UiTheme.CreateCardPanel(new Padding(16, 14, 16, 14));
            card.Dock = DockStyle.Fill;
            card.AutoSize = true;
            card.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            card.Margin = new Padding(0, 0, 10, 0);

            var inner = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                RowCount = 4,
                BackColor = Color.Transparent
            };
            inner.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            inner.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            inner.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            inner.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            inner.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var lblBadge = new Label { Text = stepBadge, Font = UiTheme.FontSmall, ForeColor = accent, AutoSize = true, Margin = new Padding(0, 0, 0, 4) };
            var lblTitle = new Label { Text = title, Font = new Font(UiTheme.FontFamilyName, 11.5f, FontStyle.Bold), ForeColor = UiTheme.TextPrimary, AutoSize = true, Margin = new Padding(0, 0, 0, 6) };
            var lblDesc = new Label { Text = desc, Font = UiTheme.FontBody, ForeColor = UiTheme.TextMuted, AutoSize = true, MaximumSize = new Size(340, 0), Margin = new Padding(0, 0, 0, 12) };
            var btn = new Button { Text = btnText, Height = 32, Width = 132, Margin = new Padding(0) };
            UiTheme.StylePrimaryButton(btn, 32);
            btn.BackColor = accent;
            btn.FlatAppearance.MouseOverBackColor = ControlPaint.Dark(accent, 0.1f);
            btn.Click += (_, _) => onClick();

            inner.Controls.Add(lblBadge, 0, 0);
            inner.Controls.Add(lblTitle, 0, 1);
            inner.Controls.Add(lblDesc, 0, 2);
            inner.Controls.Add(btn, 0, 3);
            card.Controls.Add(inner);
            return card;
        }

        #endregion

        #region 规则加载与过滤

        public void RefreshRules(IEnumerable<Express> rules, string rateFilePath)
        {
            RefreshRules(rules, rateFilePath, keepDirtyFlag: false);
        }

        private void RefreshRules(IEnumerable<Express> rules, string rateFilePath, bool keepDirtyFlag)
        {
            _currentRateFilePath = rateFilePath ?? Config.GetResolvedRateFilePath();
            _workingRules = (rules ?? Enumerable.Empty<Express>()).ToList();
            if (!keepDirtyFlag)
                MarkDirty(false);

            bool exists = !string.IsNullOrEmpty(_currentRateFilePath) && File.Exists(_currentRateFilePath);
            _lblFileInfo.Text = exists
                ? $"当前配置文件：{_currentRateFilePath}（支持上方直接增删改，改完点击“保存到 Excel”写回文件）"
                : $"未找到配置文件：{_currentRateFilePath}（可点击“＋ 新增规则”、“生成标准模板”或“选择资费表...”）";
            _lblFileInfo.ForeColor = exists ? UiTheme.TextMuted : UiTheme.Danger;

            var today = DateTime.Today;
            _allRows = _workingRules.Select(r =>
            {
                string status = "生效中";
                if (r.过期日期.Date < today) status = "已过期";
                else if (r.生效日期.Date > today) status = "未生效";

                var summary = ExpressTool.ExplainRuleSummary(r);

                return new RuleDisplayRow
                {
                    Status = status,
                    Company = r.快递公司名称 ?? "",
                    Remark = r.Remark ?? "",
                    RegionGroup = r.区域分组 ?? "",
                    Province = string.IsNullOrEmpty(r.省份) ? "默认" : r.省份,
                    City = string.IsNullOrEmpty(r.市) ? "全省通用" : r.市,
                    EffectiveText = r.生效日期 == DateTime.MinValue ? "不限" : r.生效日期.ToString("yyyy-MM-dd"),
                    ExpiryText = r.过期日期 == DateTime.MaxValue ? "长期" : r.过期日期.ToString("yyyy-MM-dd"),
                    IntervalCount = r.区间费用?.Count ?? 0,
                    RateSummary = summary,
                    RawRule = r
                };
            }).ToList();

            var prevCompany = _cmbFilterCompany.SelectedItem as string;
            _cmbFilterCompany.Items.Clear();
            _cmbFilterCompany.Items.Add(_isBranchRole ? "全部客户" : "全部快递公司");
            foreach (var c in _allRows.Select(x => x.Company).Where(x => !string.IsNullOrEmpty(x)).Distinct().OrderBy(x => x))
                _cmbFilterCompany.Items.Add(c);

            int selIdx = !string.IsNullOrEmpty(prevCompany) ? _cmbFilterCompany.FindStringExact(prevCompany) : 0;
            _cmbFilterCompany.SelectedIndex = selIdx >= 0 ? selIdx : 0;
            ApplyFilter();
        }

        private void ApplyFilter()
        {
            var company = _cmbFilterCompany.SelectedIndex > 0 ? _cmbFilterCompany.SelectedItem as string : null;
            var keyword = _txtSearch.Text.Trim();

            var filtered = _allRows.Where(r =>
            {
                if (!string.IsNullOrEmpty(company) && !string.Equals(r.Company, company, StringComparison.OrdinalIgnoreCase))
                    return false;

                if (!string.IsNullOrEmpty(keyword))
                {
                    return r.Province.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                           r.City.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                           r.Remark.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                           r.RegionGroup.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                           r.Company.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                           r.Status.Contains(keyword, StringComparison.OrdinalIgnoreCase);
                }
                return true;
            }).ToList();

            _gridRules.DataSource = null;
            _gridRules.DataSource = filtered;
            _lblCount.Text = $"显示 {filtered.Count}/{_allRows.Count} 条（双击行试算）";
        }

        private void TriggerQuoteSelectedRule()
        {
            var row = GetSelectedRuleRow();
            if (row?.RawRule == null)
            {
                MessageBox.Show("请先选择一条资费规则。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            DateTime? date = row.RawRule.生效日期 > DateTime.MinValue ? row.RawRule.生效日期 : DateTime.Today;
            RuleQuoteRequested?.Invoke(this, new QuoteRequestEventArgs
            {
                Company = row.RawRule.快递公司名称,
                Province = row.RawRule.省份 == "默认" ? "" : row.RawRule.省份,
                City = row.RawRule.市,
                Weight = 2m,
                Date = date
            });
        }

        public void SelectAndLoadRateFile()
        {
            using var dialog = new OpenFileDialog
            {
                Filter = "Excel 资费配置文件 (*.xlsx)|*.xlsx",
                Title = "选择运费设置 Excel 文件"
            };
            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;

            Config.RateFilePath = dialog.FileName;
            Config.Save();
            ReloadRulesRequested?.Invoke();
        }

        public void CreateAndLoadTemplate()
        {
            using var save = new SaveFileDialog
            {
                Filter = "Excel 文件 (*.xlsx)|*.xlsx",
                FileName = Config.DefaultRateFileName,
                InitialDirectory = AppContext.BaseDirectory,
                Title = "生成标准资费规则模板"
            };
            if (save.ShowDialog(this) != DialogResult.OK)
                return;

            try
            {
                ExpressRateLoader.CreateTemplateFile(save.FileName);
                Config.RateFilePath = save.FileName;
                Config.Save();
                ReloadRulesRequested?.Invoke();

                if (MessageBox.Show(
                    $"标准资费模板已生成并自动加载：\n{save.FileName}\n\n是否立即打开编辑？",
                    "模板生成成功", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                {
                    OpenFullPath(save.FileName);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"生成模板失败：{ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnConvertOldFormat_Click(object sender, EventArgs e)
        {
            using var open = new OpenFileDialog
            {
                Filter = "Excel 文件 (*.xlsx)|*.xlsx",
                Title = "选择旧版资费配置文件"
            };
            if (open.ShowDialog(this) != DialogResult.OK)
                return;

            try
            {
                if (!ExcelConfigConverter.IsOldFormat(open.FileName))
                {
                    MessageBox.Show("所选文件看起来已经是新版格式（或不含旧版工作表结构），无需转换。",
                        "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                var newPath = ExcelConfigConverter.ConvertToNewFormat(open.FileName, msg => StatusReported?.Invoke(msg));
                if (MessageBox.Show(
                    $"旧版配置已升级保存至：\n{newPath}\n\n是否立即切换并加载此新配置文件？",
                    "转换完成", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                {
                    Config.RateFilePath = newPath;
                    Config.Save();
                    ReloadRulesRequested?.Invoke();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"转换失败：{ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static void OpenFullPath(string target)
        {
            if (string.IsNullOrWhiteSpace(target) || (!File.Exists(target) && !Directory.Exists(target)))
            {
                MessageBox.Show($"未找到：{target}", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                Process.Start(new ProcessStartInfo { FileName = target, UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"打开失败：{ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        #endregion
    }
}
