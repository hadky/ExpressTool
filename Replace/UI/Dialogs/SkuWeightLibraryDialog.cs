using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace ExpressTools.UI.Dialogs
{
    /// <summary>
    /// SKU 标准重量档案管理弹窗（自动聚合中位数 + 人工锁定标准重保护）
    /// </summary>
    [DesignerCategory("Code")]
    public sealed class SkuWeightLibraryDialog : Form
    {
        private readonly ExpressDatabase _db;
        private TextBox _txtSearch;
        private DataGridView _grid;
        private Label _lblStats;
        private List<SkuWeightStandard> _items = new();
        private bool _dirty;

        public SkuWeightLibraryDialog(ExpressDatabase db)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
            InitializeForm();
            BuildLayout();
            LoadData();
        }

        private void InitializeForm()
        {
            Text = "SKU 标准重量库（商品体重档案）";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.Sizable;
            MinimizeBox = false;
            MaximizeBox = true;
            BackColor = UiTheme.PageBg;
            Font = UiTheme.FontBody;
            AutoScaleMode = AutoScaleMode.Dpi;
            MinimumSize = new Size(820, 520);
            ClientSize = new Size(980, 620);
        }

        private void BuildLayout()
        {
            var root = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(14, 12, 14, 12),
                BackColor = UiTheme.PageBg
            };

            // 顶部工具栏
            var topCard = UiTheme.CreateCardPanel(new Padding(12, 10, 12, 10));
            topCard.Dock = DockStyle.Top;
            UiTheme.ApplyDpiHeight(topCard, 56);

            var tools = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                BackColor = Color.Transparent
            };

            var lblSearch = new Label
            {
                Text = "搜索商品：",
                Font = UiTheme.FontBodyBold,
                ForeColor = UiTheme.TextBody,
                AutoSize = true,
                Margin = new Padding(0, 7, 4, 0)
            };
            _txtSearch = new TextBox
            {
                Width = 220,
                PlaceholderText = "输入 SKU/商品名称或备注",
                Margin = new Padding(0, 3, 10, 0)
            };
            UiTheme.StyleTextBox(_txtSearch);
            _txtSearch.TextChanged += (_, _) => LoadData(_txtSearch.Text);

            var btnRebuild = new Button { Text = "从台账一键聚合生成", Width = 152, Height = 30, Margin = new Padding(0, 1, 8, 0) };
            UiTheme.StylePrimaryButton(btnRebuild, 30);
            btnRebuild.Click += BtnRebuild_Click;

            var btnAdd = new Button { Text = "新增标准重", Width = 100, Height = 30, Margin = new Padding(0, 1, 8, 0) };
            UiTheme.StyleSecondaryButton(btnAdd, 30);
            btnAdd.Click += BtnAdd_Click;

            var btnDelete = new Button { Text = "删除选中", Width = 88, Height = 30, Margin = new Padding(0, 1, 0, 0) };
            UiTheme.StyleSecondaryButton(btnDelete, 30);
            btnDelete.Click += BtnDelete_Click;

            tools.Controls.Add(lblSearch);
            tools.Controls.Add(_txtSearch);
            tools.Controls.Add(btnRebuild);
            tools.Controls.Add(btnAdd);
            tools.Controls.Add(btnDelete);
            topCard.Controls.Add(tools);

            // 底部操作栏
            var bottomBar = new Panel
            {
                Dock = DockStyle.Bottom,
                BackColor = UiTheme.CardBg,
                Padding = new Padding(12, 8, 12, 8)
            };
            UiTheme.ApplyDpiHeight(bottomBar, 52);

            var bottomGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Color.Transparent
            };
            bottomGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            bottomGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220));
            bottomGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            _lblStats = new Label
            {
                Text = "共 0 个 SKU。提示：修改“标准重量(kg)”会自动勾选人工锁定，后续聚合不会覆盖已锁定值。",
                Font = UiTheme.FontSmall,
                ForeColor = UiTheme.TextMuted,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            };

            var rightBtns = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                BackColor = Color.Transparent
            };

            var btnClose = new Button { Text = "关闭", Width = 82, Height = 32, Margin = new Padding(8, 2, 0, 0) };
            UiTheme.StyleSecondaryButton(btnClose, 32);
            btnClose.Click += (_, _) => Close();

            var btnSave = new Button { Text = "保存修改", Width = 110, Height = 32, Margin = new Padding(0, 2, 0, 0) };
            UiTheme.StyleSuccessButton(btnSave, 32);
            btnSave.Click += BtnSave_Click;

            rightBtns.Controls.Add(btnClose);
            rightBtns.Controls.Add(btnSave);
            bottomGrid.Controls.Add(_lblStats, 0, 0);
            bottomGrid.Controls.Add(rightBtns, 1, 0);
            bottomBar.Controls.Add(bottomGrid);

            // 中部表格
            var gridWrap = UiTheme.CreateCardPanel(new Padding(8));
            gridWrap.Dock = DockStyle.Fill;

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = true,
                AutoGenerateColumns = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                ScrollBars = ScrollBars.Both
            };
            UiTheme.StyleModernGrid(_grid, 28);
            _grid.ReadOnly = false;

            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "ProductInfo", HeaderText = "商品信息 / SKU", ReadOnly = true, FillWeight = 34 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "StandardWeightKg", HeaderText = "标准重量(kg)", FillWeight = 13 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "MedianWeightKg", HeaderText = "历史中位(kg)", ReadOnly = true, FillWeight = 12 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "SampleCount", HeaderText = "样本数", ReadOnly = true, FillWeight = 9 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "WeightRange", HeaderText = "历史区间(kg)", ReadOnly = true, FillWeight = 14 });
            _grid.Columns.Add(new DataGridViewCheckBoxColumn { Name = "IsLocked", HeaderText = "人工锁定", FillWeight = 9 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Remark", HeaderText = "备注", FillWeight = 16 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "UpdatedAt", HeaderText = "更新时间", ReadOnly = true, FillWeight = 14 });

            _grid.CellValueChanged += Grid_CellValueChanged;
            _grid.CurrentCellDirtyStateChanged += (_, _) =>
            {
                if (_grid.IsCurrentCellDirty && _grid.CurrentCell is DataGridViewCheckBoxCell)
                    _grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
            };
            _grid.DataError += (_, e) => { e.ThrowException = false; };

            gridWrap.Controls.Add(_grid);

            var spacer = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = UiTheme.PageBg };
            var spacer2 = new Panel { Dock = DockStyle.Bottom, Height = 10, BackColor = UiTheme.PageBg };

            root.Controls.Add(gridWrap);
            root.Controls.Add(spacer2);
            root.Controls.Add(bottomBar);
            root.Controls.Add(spacer);
            root.Controls.Add(topCard);

            Controls.Add(root);
        }

        private void LoadData(string keyword = null)
        {
            _items = _db.GetAllSkuWeightStandards(keyword);
            _grid.Rows.Clear();
            foreach (var item in _items)
            {
                int idx = _grid.Rows.Add(
                    item.ProductInfo,
                    item.StandardWeightKg.ToString("0.###", CultureInfo.InvariantCulture),
                    item.MedianWeightKg.ToString("0.###", CultureInfo.InvariantCulture),
                    item.SampleCount,
                    $"{item.MinWeightKg:0.##} ~ {item.MaxWeightKg:0.##}",
                    item.IsLocked,
                    item.Remark ?? string.Empty,
                    item.UpdatedAt.ToString("yyyy-MM-dd HH:mm"));
                _grid.Rows[idx].Tag = item;
                if (item.IsLocked)
                    _grid.Rows[idx].DefaultCellStyle.BackColor = UiTheme.PrimaryLight;
            }
            _dirty = false;
            UpdateStats();
        }

        private void UpdateStats()
        {
            int locked = _items.Count(x => x.IsLocked);
            _lblStats.Text = $"共 {_items.Count:N0} 个 SKU（已人工锁定 {locked:N0} 个）{(_dirty ? " · 有未保存修改" : "")}。对账时超过阈值将自动标红提醒。";
        }

        private void Grid_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= _grid.Rows.Count) return;
            var row = _grid.Rows[e.RowIndex];
            if (row.Tag is not SkuWeightStandard item) return;

            var colName = _grid.Columns[e.ColumnIndex].Name;
            if (colName == "StandardWeightKg")
            {
                if (decimal.TryParse(row.Cells["StandardWeightKg"].Value?.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var w) && w >= 0m)
                {
                    item.StandardWeightKg = Math.Round(w, 3);
                    item.IsLocked = true;
                    row.Cells["IsLocked"].Value = true;
                    row.DefaultCellStyle.BackColor = UiTheme.PrimaryLight;
                    _dirty = true;
                }
            }
            else if (colName == "IsLocked")
            {
                item.IsLocked = row.Cells["IsLocked"].Value is true;
                row.DefaultCellStyle.BackColor = item.IsLocked ? UiTheme.PrimaryLight : UiTheme.CardBg;
                _dirty = true;
            }
            else if (colName == "Remark")
            {
                item.Remark = row.Cells["Remark"].Value?.ToString()?.Trim() ?? string.Empty;
                _dirty = true;
            }
            UpdateStats();
        }

        private void BtnRebuild_Click(object sender, EventArgs e)
        {
            var (added, updated, lockedSkipped) = _db.RebuildSkuWeightStandardsFromLedger();
            LoadData(_txtSearch.Text);
            MessageBox.Show(this,
                $"聚合完成：新增 {added} 个，刷新 {updated} 个，保留人工锁定 {lockedSkipped} 个。",
                "SKU 标准重聚合", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void BtnAdd_Click(object sender, EventArgs e)
        {
            using var dlg = new Form
            {
                Text = "新增 SKU 标准重量",
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                ClientSize = new Size(420, 210),
                Font = UiTheme.FontBody,
                BackColor = UiTheme.CardBg
            };

            var lblName = new Label { Text = "商品信息/SKU：", Left = 20, Top = 24, Width = 110 };
            var txtName = new TextBox { Left = 135, Top = 20, Width = 255 };
            var lblW = new Label { Text = "标准重量(kg)：", Left = 20, Top = 68, Width = 110 };
            var numW = new NumericUpDown { Left = 135, Top = 65, Width = 140, DecimalPlaces = 3, Maximum = 9999, Increment = 0.05m, Value = 0.500m };
            var lblR = new Label { Text = "备注说明：", Left = 20, Top = 112, Width = 110 };
            var txtR = new TextBox { Left = 135, Top = 108, Width = 255 };
            var btnOk = new Button { Text = "保存", Left = 205, Top = 158, Width = 86, Height = 32, DialogResult = DialogResult.OK };
            var btnCancel = new Button { Text = "取消", Left = 304, Top = 158, Width = 86, Height = 32, DialogResult = DialogResult.Cancel };
            UiTheme.StylePrimaryButton(btnOk, 32);
            UiTheme.StyleSecondaryButton(btnCancel, 32);

            dlg.Controls.AddRange(new Control[] { lblName, txtName, lblW, numW, lblR, txtR, btnOk, btnCancel });
            dlg.AcceptButton = btnOk;
            dlg.CancelButton = btnCancel;

            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            if (string.IsNullOrWhiteSpace(txtName.Text))
            {
                MessageBox.Show(this, "商品信息不能为空。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _db.UpsertSkuWeightStandard(new SkuWeightStandard
            {
                ProductInfo = txtName.Text.Trim(),
                StandardWeightKg = numW.Value,
                MedianWeightKg = numW.Value,
                MinWeightKg = numW.Value,
                MaxWeightKg = numW.Value,
                SampleCount = 1,
                IsLocked = true,
                Remark = string.IsNullOrWhiteSpace(txtR.Text) ? "人工录入锁定" : txtR.Text.Trim()
            });
            LoadData(_txtSearch.Text);
        }

        private void BtnDelete_Click(object sender, EventArgs e)
        {
            if (_grid.SelectedRows.Count == 0) return;
            if (MessageBox.Show(this, $"确定要删除选中的 {_grid.SelectedRows.Count} 条 SKU 标准重记录吗？",
                "确认删除", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            foreach (DataGridViewRow row in _grid.SelectedRows)
            {
                if (row.Tag is SkuWeightStandard item)
                    _db.DeleteSkuWeightStandard(item.ProductInfo);
            }
            LoadData(_txtSearch.Text);
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            _grid.EndEdit();
            int count = 0;
            foreach (DataGridViewRow row in _grid.Rows)
            {
                if (row.Tag is SkuWeightStandard item)
                {
                    _db.UpsertSkuWeightStandard(item);
                    count++;
                }
            }
            _dirty = false;
            UpdateStats();
            MessageBox.Show(this, $"已保存 {count} 条 SKU 标准重档案。", "保存成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
