using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using ExpressTools.ExcelFeeChecker;

namespace ExpressTools.UI.Dialogs
{
    /// <summary>
    /// 整套报价批量复制与统一调价弹窗（适合网点快速为新客户建价，或客户克隆类似网点报价）
    /// </summary>
    [DesignerCategory("Code")]
    public sealed class CopyRatesDialog : Form
    {
        private readonly IReadOnlyList<Express> _sourceAllRules;
        private readonly bool _isBranchRole;

        private ComboBox _cmbSourceCompany;
        private TextBox _txtTargetCompany;
        private TextBox _txtTargetSheet;
        private NumericUpDown _numFirstFeeDelta;
        private NumericUpDown _numExtraFeeDelta;
        private Label _lblSourceCount;

        public List<Express> ClonedRules { get; private set; } = new();

        public CopyRatesDialog(IReadOnlyList<Express> allRules, bool isBranchRole = false)
        {
            _sourceAllRules = allRules ?? Array.Empty<Express>();
            _isBranchRole = isBranchRole;
            BuildLayout();
        }

        private void BuildLayout()
        {
            var roleWord = _isBranchRole ? "客户" : "快递/网点";
            Text = $"整套报价批量复制与调价（{roleWord}）";
            ClientSize = new Size(470, 320);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = UiTheme.CardBg;
            Font = UiTheme.FontBody;

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 7,
                Padding = new Padding(20, 18, 20, 14)
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 138));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            _cmbSourceCompany = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(0, 4, 0, 4) };
            UiTheme.StyleComboBox(_cmbSourceCompany);
            foreach (var c in _sourceAllRules.Select(r => r.快递公司名称).Where(s => !string.IsNullOrWhiteSpace(s)).Distinct().OrderBy(s => s))
                _cmbSourceCompany.Items.Add(c);
            _cmbSourceCompany.SelectedIndexChanged += (_, _) => UpdateSourceCount();

            _lblSourceCount = new Label { Text = "将复制 0 条规则", Font = UiTheme.FontSmall, ForeColor = UiTheme.TextMuted, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };

            _txtTargetCompany = new TextBox { Dock = DockStyle.Fill, Margin = new Padding(0, 4, 0, 4), PlaceholderText = $"输入新{roleWord}名称" };
            UiTheme.StyleTextBox(_txtTargetCompany);

            _txtTargetSheet = new TextBox { Dock = DockStyle.Fill, Margin = new Padding(0, 4, 0, 4), PlaceholderText = "留空则保留原工作表名" };
            UiTheme.StyleTextBox(_txtTargetSheet);

            _numFirstFeeDelta = new NumericUpDown
            {
                Minimum = -100,
                Maximum = 100,
                DecimalPlaces = 2,
                Increment = 0.5m,
                Width = 120,
                Font = UiTheme.FontBody,
                Margin = new Padding(0, 5, 0, 4)
            };

            _numExtraFeeDelta = new NumericUpDown
            {
                Minimum = -100,
                Maximum = 100,
                DecimalPlaces = 2,
                Increment = 0.5m,
                Width = 120,
                Font = UiTheme.FontBody,
                Margin = new Padding(0, 5, 0, 4)
            };

            var footer = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, 12, 0, 0) };
            var btnCancel = new Button { Text = "取消", Width = 88, Height = 32, Margin = new Padding(0) };
            UiTheme.StyleSecondaryButton(btnCancel, 32);
            btnCancel.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };

            var btnConfirm = new Button { Text = "执行复制", Width = 104, Height = 32, Margin = new Padding(0, 0, 10, 0) };
            UiTheme.StylePrimaryButton(btnConfirm, 32);
            btnConfirm.Click += BtnConfirm_Click;
            footer.Controls.Add(btnCancel);
            footer.Controls.Add(btnConfirm);

            layout.Controls.Add(MakeLabel($"源{roleWord}名称"), 0, 0);
            layout.Controls.Add(_cmbSourceCompany, 1, 0);
            layout.Controls.Add(new Label(), 0, 1);
            layout.Controls.Add(_lblSourceCount, 1, 1);
            layout.Controls.Add(MakeLabel($"新{roleWord}名称 *"), 0, 2);
            layout.Controls.Add(_txtTargetCompany, 1, 2);
            layout.Controls.Add(MakeLabel("目标工作表名"), 0, 3);
            layout.Controls.Add(_txtTargetSheet, 1, 3);
            layout.Controls.Add(MakeLabel("首重费统一增减(元)"), 0, 4);
            layout.Controls.Add(_numFirstFeeDelta, 1, 4);
            layout.Controls.Add(MakeLabel("续重费统一增减(元)"), 0, 5);
            layout.Controls.Add(_numExtraFeeDelta, 1, 5);
            layout.Controls.Add(footer, 0, 6);
            layout.SetColumnSpan(footer, 2);

            Controls.Add(layout);

            if (_cmbSourceCompany.Items.Count > 0)
                _cmbSourceCompany.SelectedIndex = 0;
        }

        private static Label MakeLabel(string text) => new()
        {
            Text = text,
            Font = UiTheme.FontBodyBold,
            ForeColor = UiTheme.TextBody,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };

        private void UpdateSourceCount()
        {
            var src = _cmbSourceCompany.SelectedItem as string;
            int cnt = string.IsNullOrEmpty(src) ? 0 : _sourceAllRules.Count(r => r.快递公司名称 == src);
            _lblSourceCount.Text = $"源规则共 {cnt} 条（调价结果最低保护为 0 元）";
        }

        private void BtnConfirm_Click(object sender, EventArgs e)
        {
            var src = _cmbSourceCompany.SelectedItem as string;
            var target = _txtTargetCompany.Text.Trim();
            if (string.IsNullOrEmpty(src))
            {
                MessageBox.Show("请选择源对象。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (string.IsNullOrEmpty(target))
            {
                MessageBox.Show("请输入新对象名称。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _txtTargetCompany.Focus();
                return;
            }

            var targetSheet = _txtTargetSheet.Text.Trim();
            var firstDelta = _numFirstFeeDelta.Value;
            var extraDelta = _numExtraFeeDelta.Value;

            ClonedRules = _sourceAllRules
                .Where(r => r.快递公司名称 == src)
                .Select(r => new Express
                {
                    快递公司名称 = target,
                    Remark = string.IsNullOrEmpty(targetSheet) ? r.Remark : targetSheet,
                    区域分组 = r.区域分组,
                    省份 = r.省份,
                    市 = r.市,
                    生效日期 = r.生效日期,
                    过期日期 = r.过期日期,
                    区间费用 = (r.区间费用 ?? new List<区间费用>()).Select(iv => new 区间费用
                    {
                        重量区间 = iv.重量区间,
                        首重重量 = iv.首重重量,
                        首重费用 = Math.Max(0m, iv.首重费用 + firstDelta),
                        续重重量 = iv.续重重量,
                        续重费用 = Math.Max(0m, iv.续重费用 + extraDelta),
                        加收规则列表 = (iv.加收规则列表 ?? new List<加收规则明细>()).Select(a => new 加收规则明细
                        {
                            起始重量 = a.起始重量,
                            结束重量 = a.结束重量,
                            加收金额 = a.加收金额,
                            按公斤加收 = a.按公斤加收
                        }).ToList()
                    }).ToList()
                }).ToList();

            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
