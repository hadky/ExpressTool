using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using ExpressTools.helper;
using static ExpressTools.ExcelImportService;

namespace ExpressTools.UI.Dialogs
{
    [DesignerCategory("Code")]
    public sealed class ImportPreviewDialog : Form
    {
        private const string IgnoreLabel = "（忽略此列）";

        private readonly ImportFileAnalysis _analysis;
        private readonly ExcelImportService _previewService;
        private ImportSheetPlan _currentSheet;
        private bool _suppressEvents;

        private readonly List<(string FieldKey, string DisplayText)> _fieldChoices = new();

        private Label _lblFileTitle;
        private Label _lblFormatBadge;
        private Label _lblProfileBadge;
        private Label _lblSheetMeta;
        private Panel _sheetSelectRow;
        private ComboBox _cboSheet;
        private CheckBox _chkIncludeSheet;

        private DataGridView _gridMapping;
        private DataGridView _gridPreview;
        private ComboBox _cboTemplate;
        private CheckBox _chkUpdateExisting;
        private Label _lblSummaryHint;
        private Button _btnConfirm;
        private Button _btnCancel;

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool UpdateExisting => _chkUpdateExisting?.Checked ?? true;

        public ImportPreviewDialog(ImportFileAnalysis analysis, ExcelImportService previewService = null)
        {
            _analysis = analysis ?? throw new ArgumentNullException(nameof(analysis));
            _previewService = previewService ?? new ExcelImportService(null);

            BuildFieldChoices();
            InitializeForm();
            BuildLayout();
            PopulateSheets();
        }

        private void BuildFieldChoices()
        {
            _fieldChoices.Clear();
            _fieldChoices.Add((string.Empty, IgnoreLabel));
            foreach (var key in Config.ImportableFieldKeys)
            {
                _fieldChoices.Add((key, Config.GetImportFieldDisplayName(key)));
            }
        }

        private void InitializeForm()
        {
            Text = "智能导入预览与列映射确认";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = true;
            MinimizeBox = false;
            BackColor = UiTheme.PageBg;
            Font = UiTheme.FontBody;
            AutoScaleMode = AutoScaleMode.Dpi;
            MinimumSize = new Size(880, 600);
            ClientSize = new Size(1060, 720);
        }

        private void BuildLayout()
        {
            var root = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(14, 12, 14, 12),
                BackColor = UiTheme.PageBg
            };

            // 1. 顶部文件与平台识别信息卡片
            var headerCard = UiTheme.CreateCardPanel(new Padding(14, 10, 14, 10));
            headerCard.Dock = DockStyle.Top;
            UiTheme.ApplyDpiHeight(headerCard, _analysis.Sheets.Count > 1 ? 104 : 74);

            var topInfoRow = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                BackColor = Color.Transparent
            };
            UiTheme.ApplyDpiHeight(topInfoRow, 30);

            _lblFileTitle = new Label
            {
                Text = _analysis.FileName ?? string.Empty,
                Font = UiTheme.FontCardTitle,
                ForeColor = UiTheme.TextPrimary,
                AutoSize = true,
                Margin = new Padding(0, 4, 10, 0)
            };

            _lblFormatBadge = new Label
            {
                Text = _analysis.FileFormat,
                Font = UiTheme.FontSmall,
                ForeColor = UiTheme.Primary,
                BackColor = UiTheme.PrimaryLight,
                AutoSize = true,
                Padding = new Padding(6, 2, 6, 2),
                Margin = new Padding(0, 4, 8, 0)
            };

            _lblProfileBadge = new Label
            {
                Text = "识别中…",
                Font = UiTheme.FontBodyBold,
                ForeColor = UiTheme.Success,
                BackColor = UiTheme.SuccessBg,
                AutoSize = true,
                Padding = new Padding(8, 2, 8, 2),
                Margin = new Padding(0, 3, 0, 0)
            };

            topInfoRow.Controls.Add(_lblFileTitle);
            topInfoRow.Controls.Add(_lblFormatBadge);
            topInfoRow.Controls.Add(_lblProfileBadge);

            _lblSheetMeta = new Label
            {
                Text = string.Empty,
                Font = UiTheme.FontSmall,
                ForeColor = UiTheme.TextMuted,
                Dock = DockStyle.Top,
                TextAlign = ContentAlignment.MiddleLeft
            };
            UiTheme.ApplyDpiHeight(_lblSheetMeta, 22);

            _sheetSelectRow = new Panel
            {
                Dock = DockStyle.Top,
                BackColor = Color.Transparent,
                Visible = _analysis.Sheets.Count > 1
            };
            UiTheme.ApplyDpiHeight(_sheetSelectRow, 30);

            var sheetFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                BackColor = Color.Transparent,
                Padding = new Padding(0, 2, 0, 0)
            };

            var lblSheet = new Label
            {
                Text = "当前工作表：",
                Font = UiTheme.FontBodyBold,
                ForeColor = UiTheme.TextBody,
                AutoSize = true,
                Margin = new Padding(0, 5, 4, 0)
            };

            _cboSheet = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Width = 240,
                Font = UiTheme.FontBody,
                Margin = new Padding(0, 2, 14, 0)
            };
            _cboSheet.SelectedIndexChanged += CboSheet_SelectedIndexChanged;

            _chkIncludeSheet = new CheckBox
            {
                Text = "导入此工作表",
                AutoSize = true,
                Font = UiTheme.FontBodyBold,
                ForeColor = UiTheme.TextBody,
                Margin = new Padding(0, 4, 0, 0),
                Cursor = Cursors.Hand
            };
            _chkIncludeSheet.CheckedChanged += ChkIncludeSheet_CheckedChanged;

            sheetFlow.Controls.Add(lblSheet);
            sheetFlow.Controls.Add(_cboSheet);
            sheetFlow.Controls.Add(_chkIncludeSheet);
            _sheetSelectRow.Controls.Add(sheetFlow);

            headerCard.Controls.Add(_sheetSelectRow);
            headerCard.Controls.Add(_lblSheetMeta);
            headerCard.Controls.Add(topInfoRow);

            // 2. 底部操作栏
            var bottomBar = new Panel
            {
                Dock = DockStyle.Bottom,
                BackColor = UiTheme.CardBg,
                Padding = new Padding(14, 8, 14, 8)
            };
            UiTheme.ApplyDpiHeight(bottomBar, 58);
            bottomBar.Paint += (s, e) =>
            {
                using var pen = new Pen(UiTheme.CardBorder, 1f);
                e.Graphics.DrawLine(pen, 0, 0, ((Control)s).Width, 0);
            };

            var bottomGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Color.Transparent
            };
            bottomGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            bottomGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 270));
            bottomGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var leftBottom = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
            _chkUpdateExisting = new CheckBox
            {
                Text = "合并更新已存在单号（推荐：仅补充非空字段，不覆盖原有数据）",
                Checked = true,
                AutoSize = true,
                Font = UiTheme.FontBody,
                ForeColor = UiTheme.TextBody,
                Location = new Point(0, 2),
                Cursor = Cursors.Hand
            };
            _lblSummaryHint = new Label
            {
                Text = string.Empty,
                Font = UiTheme.FontSmall,
                ForeColor = UiTheme.TextMuted,
                AutoSize = true,
                Location = new Point(2, 24)
            };
            leftBottom.Controls.Add(_chkUpdateExisting);
            leftBottom.Controls.Add(_lblSummaryHint);

            var rightButtons = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                Padding = new Padding(0, 4, 0, 0),
                BackColor = Color.Transparent
            };

            _btnCancel = new Button { Text = "取消", Width = 86, Height = 34, Margin = new Padding(8, 0, 0, 0) };
            UiTheme.StyleSecondaryButton(_btnCancel, 34);
            _btnCancel.DialogResult = DialogResult.Cancel;

            _btnConfirm = new Button { Text = "确认开始导入", Width = 140, Height = 34, Margin = new Padding(0) };
            UiTheme.StylePrimaryButton(_btnConfirm, 34);
            _btnConfirm.Click += BtnConfirm_Click;

            rightButtons.Controls.Add(_btnCancel);
            rightButtons.Controls.Add(_btnConfirm);

            bottomGrid.Controls.Add(leftBottom, 0, 0);
            bottomGrid.Controls.Add(rightButtons, 1, 0);
            bottomBar.Controls.Add(bottomGrid);

            // 3. 中部上下分栏：列映射 + 清洗预览
            var splitWrap = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(0, 10, 0, 10),
                BackColor = UiTheme.PageBg
            };

            var split = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Horizontal,
                SplitterWidth = 8,
                BackColor = UiTheme.PageBg,
                Panel1MinSize = 160,
                Panel2MinSize = 140
            };

            // 上半区：列映射卡片
            var mapCard = UiTheme.CreateCardPanel(new Padding(10, 8, 10, 8));
            mapCard.Dock = DockStyle.Fill;

            var mapHeader = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Color.Transparent
            };
            UiTheme.ApplyDpiHeight(mapHeader, 32);
            mapHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            mapHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 530));
            mapHeader.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var lblMapTitle = new Label
            {
                Text = "列映射对照（点击右侧下拉框调整，支持保存自定义 ERP 模板）",
                Font = UiTheme.FontBodyBold,
                ForeColor = UiTheme.TextPrimary,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            };

            var mapTools = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                BackColor = Color.Transparent
            };

            var btnClearMap = new Button { Text = "清除未选", Width = 78, Height = 26, Margin = new Padding(6, 2, 0, 0) };
            UiTheme.StyleSecondaryButton(btnClearMap, 26);
            btnClearMap.Click += (_, _) => ClearOptionalMappings();

            var btnResetMap = new Button { Text = "恢复识别", Width = 78, Height = 26, Margin = new Padding(6, 2, 0, 0) };
            UiTheme.StyleSecondaryButton(btnResetMap, 26);
            btnResetMap.Click += (_, _) =>
            {
                if (_currentSheet == null) return;
                _currentSheet.ResetMappingToDetected();
                BindMappingGrid();
                RefreshPreviewGrid();
                UpdateSummaryAndButtons();
            };

            var btnDeleteTpl = new Button { Text = "删模板", Width = 66, Height = 26, Margin = new Padding(6, 2, 0, 0) };
            UiTheme.StyleSecondaryButton(btnDeleteTpl, 26);
            btnDeleteTpl.Click += BtnDeleteTemplate_Click;

            var btnSaveTpl = new Button { Text = "保存模板", Width = 78, Height = 26, Margin = new Padding(6, 2, 0, 0) };
            UiTheme.StylePrimaryButton(btnSaveTpl, 26);
            btnSaveTpl.Click += BtnSaveTemplate_Click;

            _cboTemplate = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Width = 170,
                Font = UiTheme.FontSmall,
                Margin = new Padding(0, 3, 0, 0)
            };
            _cboTemplate.SelectedIndexChanged += CboTemplate_SelectedIndexChanged;
            RefreshTemplateCombo();

            mapTools.Controls.Add(btnClearMap);
            mapTools.Controls.Add(btnResetMap);
            mapTools.Controls.Add(btnDeleteTpl);
            mapTools.Controls.Add(btnSaveTpl);
            mapTools.Controls.Add(_cboTemplate);
            mapHeader.Controls.Add(lblMapTitle, 0, 0);
            mapHeader.Controls.Add(mapTools, 1, 0);

            _gridMapping = CreateMappingGrid();
            mapCard.Controls.Add(_gridMapping);
            mapCard.Controls.Add(mapHeader);

            // 下半区：前 5 行清洗预览卡片
            var previewCard = UiTheme.CreateCardPanel(new Padding(10, 8, 10, 8));
            previewCard.Dock = DockStyle.Fill;

            var lblPreviewTitle = new Label
            {
                Text = "导入效果预览（前 5 行清洗结果：自动剥离 =\"...\" 单号包裹、科学计数法还原、合并地址拆分省市、规格拼接）",
                Font = UiTheme.FontBodyBold,
                ForeColor = UiTheme.TextPrimary,
                Dock = DockStyle.Top,
                TextAlign = ContentAlignment.MiddleLeft
            };
            UiTheme.ApplyDpiHeight(lblPreviewTitle, 28);

            _gridPreview = CreatePreviewGrid();
            previewCard.Controls.Add(_gridPreview);
            previewCard.Controls.Add(lblPreviewTitle);

            split.Panel1.Controls.Add(mapCard);
            split.Panel2.Controls.Add(previewCard);
            splitWrap.Controls.Add(split);

            Shown += (_, _) =>
            {
                if (split.Height > 320)
                    split.SplitterDistance = (int)(split.Height * 0.56);
            };

            root.Controls.Add(splitWrap);
            root.Controls.Add(bottomBar);
            root.Controls.Add(headerCard);

            Controls.Add(root);
            AcceptButton = _btnConfirm;
            CancelButton = _btnCancel;
        }

        private DataGridView CreateMappingGrid()
        {
            var grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                RowHeadersVisible = false,
                MultiSelect = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                BackgroundColor = UiTheme.CardBg,
                BorderStyle = BorderStyle.FixedSingle,
                GridColor = UiTheme.CardBorder,
                EnableHeadersVisualStyles = false,
                EditMode = DataGridViewEditMode.EditOnEnter,
                ScrollBars = ScrollBars.Both
            };

            UiTheme.StyleModernGrid(grid, 28);
            grid.ReadOnly = false;
            grid.AutoGenerateColumns = false;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "ColIndex",
                Visible = false
            });
            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "RawHeader",
                HeaderText = "原始表头",
                ReadOnly = true,
                FillWeight = 28,
                SortMode = DataGridViewColumnSortMode.NotSortable
            });
            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "SampleValue",
                HeaderText = "首行示例值",
                ReadOnly = true,
                FillWeight = 36,
                SortMode = DataGridViewColumnSortMode.NotSortable
            });

            var comboCol = new DataGridViewComboBoxColumn
            {
                Name = "TargetField",
                HeaderText = "映射到系统字段（点击下拉修改）",
                DisplayMember = "Display",
                ValueMember = "Key",
                DataSource = _fieldChoices.Select(x => new FieldChoiceItem { Key = x.FieldKey, Display = x.DisplayText }).ToList(),
                FillWeight = 36,
                FlatStyle = FlatStyle.Flat,
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            grid.Columns.Add(comboCol);

            grid.CurrentCellDirtyStateChanged += (_, _) =>
            {
                if (grid.IsCurrentCellDirty && grid.CurrentCell is DataGridViewComboBoxCell)
                    grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
            };
            grid.CellValueChanged += GridMapping_CellValueChanged;
            grid.DataError += (_, e) => { e.ThrowException = false; };

            return grid;
        }

        private static DataGridView CreatePreviewGrid()
        {
            var grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                RowHeadersVisible = false,
                ScrollBars = ScrollBars.Both,
                AutoGenerateColumns = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None
            };
            UiTheme.StyleModernGrid(grid, 27);

            var cols = new[]
            {
                ("ExpressNumId", "快递单号", 155),
                ("ExpressCompany", "快递公司", 90),
                ("From", "发件人/店铺", 110),
                ("ToProvince", "目的省", 70),
                ("ToCity", "目的市", 78),
                ("ProductInfo", "商品信息（含规格）", 190),
                ("Weight", "实称重(kg)", 82),
                ("ChargeableWeight", "结算重(kg)", 82),
                ("ChargeableAmount", "账单运费", 78),
                ("CreateTime", "发货/账单时间", 130),
                ("ToAddress", "收货详细地址", 200)
            };

            foreach (var (name, header, width) in cols)
            {
                grid.Columns.Add(new DataGridViewTextBoxColumn
                {
                    Name = name,
                    HeaderText = header,
                    Width = width,
                    SortMode = DataGridViewColumnSortMode.NotSortable
                });
            }

            return grid;
        }

        private void PopulateSheets()
        {
            _suppressEvents = true;
            _cboSheet.Items.Clear();
            foreach (var s in _analysis.Sheets)
            {
                var status = s.ColumnMapping.ContainsKey("ExpressNumId")
                    ? $"{s.ValidRowCount} 条"
                    : "未识别单号列";
                _cboSheet.Items.Add($"{s.SheetName}（{status}）");
            }

            int defaultIndex = _analysis.Sheets.FindIndex(s => s.IncludeInImport && s.ColumnMapping.ContainsKey("ExpressNumId"));
            if (defaultIndex < 0) defaultIndex = 0;

            if (_cboSheet.Items.Count > 0)
            {
                _cboSheet.SelectedIndex = defaultIndex;
                _currentSheet = _analysis.Sheets[defaultIndex];
            }
            _suppressEvents = false;

            RefreshCurrentSheetView();
        }

        private void CboSheet_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_suppressEvents) return;
            int idx = _cboSheet.SelectedIndex;
            if (idx >= 0 && idx < _analysis.Sheets.Count)
            {
                _currentSheet = _analysis.Sheets[idx];
                RefreshCurrentSheetView();
            }
        }

        private void ChkIncludeSheet_CheckedChanged(object sender, EventArgs e)
        {
            if (_suppressEvents || _currentSheet == null) return;
            _currentSheet.IncludeInImport = _chkIncludeSheet.Checked;
            UpdateSummaryAndButtons();
        }

        private void RefreshCurrentSheetView()
        {
            if (_currentSheet == null) return;

            _suppressEvents = true;
            _chkIncludeSheet.Checked = _currentSheet.IncludeInImport;
            _suppressEvents = false;

            bool hasTracking = _currentSheet.ColumnMapping.ContainsKey("ExpressNumId");
            _lblProfileBadge.Text = hasTracking
                ? $"已自动识别：{_currentSheet.DetectedProfile}"
                : "需手动指定「快递单号」列";
            _lblProfileBadge.ForeColor = hasTracking ? UiTheme.Success : UiTheme.Warning;
            _lblProfileBadge.BackColor = hasTracking ? UiTheme.SuccessBg : UiTheme.WarningBg;

            _lblSheetMeta.Text = $"表头位于第 {_currentSheet.HeaderRowIndex + 1} 行  |  共 {_currentSheet.TotalDataRows:N0} 行数据  |  有效单号 {_currentSheet.ValidRowCount:N0} 条  |  已自动匹配 {_currentSheet.ColumnMapping.Count} / {_currentSheet.Headers.Length} 列";

            BindMappingGrid();
            RefreshPreviewGrid();
            UpdateSummaryAndButtons();
        }

        private void BindMappingGrid()
        {
            _suppressEvents = true;
            _gridMapping.Rows.Clear();

            if (_currentSheet != null)
            {
                var colToField = new Dictionary<int, string>();
                foreach (var kv in _currentSheet.ColumnMapping)
                    colToField[kv.Value] = kv.Key;

                for (int c = 0; c < _currentSheet.Headers.Length; c++)
                {
                    var header = _currentSheet.Headers[c];
                    var sample = _currentSheet.SampleValues.TryGetValue(c, out var s) ? s : string.Empty;
                    if (string.IsNullOrEmpty(header) && string.IsNullOrEmpty(sample))
                        continue;

                    var fieldKey = colToField.TryGetValue(c, out var fk) ? fk : string.Empty;
                    int rowIdx = _gridMapping.Rows.Add(
                        c,
                        string.IsNullOrEmpty(header) ? $"（第 {c + 1} 列，无标题）" : header,
                        sample,
                        fieldKey);

                    StyleMappingRow(_gridMapping.Rows[rowIdx], fieldKey);
                }
            }

            _suppressEvents = false;
        }

        private static void StyleMappingRow(DataGridViewRow row, string fieldKey)
        {
            if (fieldKey == "ExpressNumId")
            {
                row.DefaultCellStyle.BackColor = UiTheme.PrimaryLight;
                row.DefaultCellStyle.ForeColor = UiTheme.TextPrimary;
            }
            else if (!string.IsNullOrEmpty(fieldKey))
            {
                row.DefaultCellStyle.BackColor = UiTheme.SuccessBg;
                row.DefaultCellStyle.ForeColor = UiTheme.TextPrimary;
            }
            else
            {
                row.DefaultCellStyle.BackColor = UiTheme.CardBg;
                row.DefaultCellStyle.ForeColor = UiTheme.TextMuted;
            }
        }

        private void GridMapping_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            if (_suppressEvents || _currentSheet == null || e.RowIndex < 0)
                return;

            if (_gridMapping.Columns[e.ColumnIndex].Name != "TargetField")
                return;

            var row = _gridMapping.Rows[e.RowIndex];
            if (row.Cells["ColIndex"].Value is not int colIndex)
                return;

            var newField = row.Cells["TargetField"].Value?.ToString() ?? string.Empty;

            // 先移除该列原本占用的字段
            var oldKeysForCol = _currentSheet.ColumnMapping
                .Where(kv => kv.Value == colIndex)
                .Select(kv => kv.Key)
                .ToList();
            foreach (var k in oldKeysForCol)
                _currentSheet.ColumnMapping.Remove(k);

            _suppressEvents = true;
            if (!string.IsNullOrEmpty(newField))
            {
                // 若目标字段原本分配给其他列，则自动清除旧列映射防止冲突
                if (_currentSheet.ColumnMapping.TryGetValue(newField, out int prevCol) && prevCol != colIndex)
                {
                    foreach (DataGridViewRow other in _gridMapping.Rows)
                    {
                        if (other.Cells["ColIndex"].Value is int otherCol && otherCol == prevCol)
                        {
                            other.Cells["TargetField"].Value = string.Empty;
                            StyleMappingRow(other, string.Empty);
                        }
                    }
                }
                _currentSheet.ColumnMapping[newField] = colIndex;
            }

            StyleMappingRow(row, newField);
            _suppressEvents = false;

            _currentSheet.RecountValidRows();
            if (_currentSheet.ColumnMapping.ContainsKey("ExpressNumId") && !_currentSheet.IncludeInImport)
            {
                _suppressEvents = true;
                _currentSheet.IncludeInImport = true;
                _chkIncludeSheet.Checked = true;
                _suppressEvents = false;
            }

            bool hasTracking = _currentSheet.ColumnMapping.ContainsKey("ExpressNumId");
            _lblProfileBadge.Text = hasTracking
                ? $"已自动识别：{_currentSheet.DetectedProfile}"
                : "需手动指定「快递单号」列";
            _lblProfileBadge.ForeColor = hasTracking ? UiTheme.Success : UiTheme.Warning;
            _lblProfileBadge.BackColor = hasTracking ? UiTheme.SuccessBg : UiTheme.WarningBg;
            _lblSheetMeta.Text = $"表头位于第 {_currentSheet.HeaderRowIndex + 1} 行  |  共 {_currentSheet.TotalDataRows:N0} 行数据  |  有效单号 {_currentSheet.ValidRowCount:N0} 条  |  已映射 {_currentSheet.ColumnMapping.Count} / {_currentSheet.Headers.Length} 列";

            RefreshPreviewGrid();
            UpdateSummaryAndButtons();
        }

        private void ClearOptionalMappings()
        {
            if (_currentSheet == null) return;
            var keepTracking = _currentSheet.ColumnMapping.TryGetValue("ExpressNumId", out int numCol);
            _currentSheet.ColumnMapping.Clear();
            if (keepTracking)
                _currentSheet.ColumnMapping["ExpressNumId"] = numCol;

            BindMappingGrid();
            RefreshPreviewGrid();
            UpdateSummaryAndButtons();
        }

        private void RefreshTemplateCombo(string selectName = null)
        {
            if (_cboTemplate == null) return;
            var prev = _suppressEvents;
            _suppressEvents = true;
            _cboTemplate.Items.Clear();
            _cboTemplate.Items.Add("选择自定义模板…");
            var templates = WorkspaceProfileManager.LoadImportTemplates();
            int selIdx = 0;
            for (int i = 0; i < templates.Count; i++)
            {
                _cboTemplate.Items.Add(templates[i].Name);
                if (!string.IsNullOrEmpty(selectName) && string.Equals(templates[i].Name, selectName, StringComparison.OrdinalIgnoreCase))
                    selIdx = i + 1;
            }
            _cboTemplate.SelectedIndex = selIdx;
            _suppressEvents = prev;
        }

        private void CboTemplate_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_suppressEvents || _currentSheet == null || _cboTemplate.SelectedIndex <= 0)
                return;

            var name = _cboTemplate.SelectedItem?.ToString();
            var tpl = WorkspaceProfileManager.LoadImportTemplates()
                .FirstOrDefault(t => string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase));
            if (tpl == null) return;

            var applied = WorkspaceProfileManager.ApplyTemplateToHeaders(tpl, _currentSheet.Headers);
            if (applied.Count == 0)
            {
                MessageBox.Show(this, $"模板「{name}」与当前表格表头无匹配列。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            _currentSheet.ColumnMapping = applied;
            _currentSheet.DetectedProfile = $"自定义模板：{tpl.Name}";
            _currentSheet.RecountValidRows();
            RefreshCurrentSheetView();
        }

        private void BtnSaveTemplate_Click(object sender, EventArgs e)
        {
            if (_currentSheet == null || _currentSheet.ColumnMapping.Count == 0)
            {
                MessageBox.Show(this, "当前没有可保存的列映射。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using var dlg = new Form
            {
                Text = "保存为自定义导入模板",
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                ClientSize = new Size(380, 140),
                Font = UiTheme.FontBody,
                BackColor = UiTheme.CardBg
            };
            var lbl = new Label { Text = "模板名称（例如：自研ERP出库表）：", Left = 18, Top = 18, AutoSize = true };
            var txt = new TextBox { Left = 18, Top = 44, Width = 344, Text = _currentSheet.DetectedProfile.Replace("自定义模板：", "") };
            var btnOk = new Button { Text = "保存", Left = 182, Top = 88, Width = 86, Height = 32, DialogResult = DialogResult.OK };
            var btnCancel = new Button { Text = "取消", Left = 276, Top = 88, Width = 86, Height = 32, DialogResult = DialogResult.Cancel };
            UiTheme.StylePrimaryButton(btnOk, 32);
            UiTheme.StyleSecondaryButton(btnCancel, 32);
            dlg.Controls.AddRange(new Control[] { lbl, txt, btnOk, btnCancel });
            dlg.AcceptButton = btnOk;
            dlg.CancelButton = btnCancel;

            if (dlg.ShowDialog(this) != DialogResult.OK || string.IsNullOrWhiteSpace(txt.Text))
                return;

            var byHeader = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var kv in _currentSheet.ColumnMapping)
            {
                if (kv.Value >= 0 && kv.Value < _currentSheet.Headers.Length && !string.IsNullOrWhiteSpace(_currentSheet.Headers[kv.Value]))
                    byHeader[_currentSheet.Headers[kv.Value].Trim()] = kv.Key;
            }

            var tpl = new ImportMappingTemplate
            {
                Name = txt.Text.Trim(),
                Headers = _currentSheet.Headers.Where(h => !string.IsNullOrWhiteSpace(h)).Select(h => h.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList(),
                ColumnMappingByHeader = byHeader
            };
            WorkspaceProfileManager.SaveImportTemplate(tpl);
            RefreshTemplateCombo(tpl.Name);
            MessageBox.Show(this, $"已保存模板「{tpl.Name}」，下次导入相似表头将自动匹配。", "保存成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void BtnDeleteTemplate_Click(object sender, EventArgs e)
        {
            if (_cboTemplate.SelectedIndex <= 0)
            {
                MessageBox.Show(this, "请先在下拉框中选择要删除的自定义模板。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            var name = _cboTemplate.SelectedItem?.ToString();
            if (MessageBox.Show(this, $"确定要删除模板「{name}」吗？", "确认删除", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;
            WorkspaceProfileManager.DeleteImportTemplate(name);
            RefreshTemplateCombo();
        }

        private void RefreshPreviewGrid()
        {
            _gridPreview.Rows.Clear();
            if (_currentSheet == null) return;

            var rows = _previewService.BuildPreviewRows(_currentSheet, 5);
            foreach (var r in rows)
            {
                _gridPreview.Rows.Add(
                    r.ExpressNumId,
                    r.ExpressCompany ?? r.BranchName ?? string.Empty,
                    r.From ?? string.Empty,
                    r.ToProvince ?? string.Empty,
                    r.ToCity ?? string.Empty,
                    r.ProductInfo ?? string.Empty,
                    r.Weight > 0 ? r.Weight.ToString("0.###") : string.Empty,
                    r.ChargeableWeight > 0 ? r.ChargeableWeight.ToString("0.###") : string.Empty,
                    r.ChargeableAmount > 0 ? r.ChargeableAmount.ToString("0.00") : string.Empty,
                    r.CreateTime?.ToString("yyyy-MM-dd HH:mm") ?? string.Empty,
                    r.ToAddress ?? string.Empty);
            }
        }

        private void UpdateSummaryAndButtons()
        {
            var readySheets = _analysis.Sheets
                .Where(s => s.IncludeInImport && s.ColumnMapping.ContainsKey("ExpressNumId"))
                .ToList();
            int totalValid = readySheets.Sum(s => s.ValidRowCount);

            if (readySheets.Count == 0)
            {
                _lblSummaryHint.Text = "提示：请至少勾选一个工作表，并为其指定「快递单号（必填）」列。";
                _lblSummaryHint.ForeColor = UiTheme.Warning;
                _btnConfirm.Enabled = false;
            }
            else
            {
                _lblSummaryHint.Text = $"将导入 {readySheets.Count} 个工作表，预计处理 {totalValid:N0} 条有效单号记录。";
                _lblSummaryHint.ForeColor = UiTheme.TextMuted;
                _btnConfirm.Enabled = true;
            }
        }

        private void BtnConfirm_Click(object sender, EventArgs e)
        {
            if (!_analysis.HasImportableSheet)
            {
                MessageBox.Show(this, "请至少为一个已勾选的工作表映射「快递单号（必填）」列。",
                    "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            DialogResult = DialogResult.OK;
            Close();
        }

        private sealed class FieldChoiceItem
        {
            public string Key { get; set; }
            public string Display { get; set; }
        }
    }
}
