using System;
using System.ComponentModel;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using ExpressTools;
using ExpressTools.UI;

[DesignerCategory("Code")]
public class BatchAddTestDataForm : Form
{
    private readonly ExpressDatabase _db;
    private CancellationTokenSource _cts;
    private bool _isRunning;

    private NumericUpDown numRecordCount;
    private ProgressBar progressBar1;
    private Label lblStatus;
    private Button btnStart;
    private Button btnCancel;
    private Label label1;

    public BatchAddTestDataForm(ExpressDatabase db)
    {
        _db = db;
        InitializeComponent();
    }

    private void InitializeComponent()
    {
        Text = "批量添加测试数据";
        BackColor = UiTheme.CardBg;
        Font = UiTheme.FontBody;
        ClientSize = new Size(420, 196);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;

        label1 = new Label
        {
            Text = "要添加的记录数量：",
            Font = UiTheme.FontBodyBold,
            ForeColor = UiTheme.TextPrimary,
            Location = new Point(24, 24),
            AutoSize = true
        };

        numRecordCount = new NumericUpDown
        {
            Minimum = 1,
            Maximum = 1000000,
            Value = 10000,
            Location = new Point(164, 21),
            Width = 120,
            Font = UiTheme.FontBody
        };

        progressBar1 = new ProgressBar
        {
            Location = new Point(24, 66),
            Width = 372,
            Height = 18,
            Style = ProgressBarStyle.Continuous
        };

        lblStatus = new Label
        {
            Text = "准备就绪",
            ForeColor = UiTheme.TextMuted,
            Location = new Point(24, 96),
            AutoSize = true
        };

        btnStart = new Button
        {
            Text = "开始生成",
            Location = new Point(210, 140),
            Width = 92,
            Height = 32
        };
        UiTheme.StylePrimaryButton(btnStart, 32);
        btnStart.Click += BtnStart_Click;

        btnCancel = new Button
        {
            Text = "取消",
            Location = new Point(312, 140),
            Width = 84,
            Height = 32,
            Enabled = false
        };
        UiTheme.StyleSecondaryButton(btnCancel, 32);
        btnCancel.Click += BtnCancel_Click;

        Controls.Add(label1);
        Controls.Add(numRecordCount);
        Controls.Add(progressBar1);
        Controls.Add(lblStatus);
        Controls.Add(btnStart);
        Controls.Add(btnCancel);
    }

    private async void BtnStart_Click(object sender, EventArgs e)
    {
        if (_isRunning)
        {
            MessageBox.Show("正在执行批量添加，请稍候...", "提示",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        int totalCount = (int)numRecordCount.Value;
        const int batchSize = 2000;

        _isRunning = true;
        _cts = new CancellationTokenSource();
        var token = _cts.Token;

        btnStart.Enabled = false;
        btnCancel.Enabled = true;
        progressBar1.Value = 0;
        lblStatus.Text = "准备生成测试数据...";

        var progress = new Progress<(int Percent, string Status)>(p =>
        {
            if (IsDisposed) return;
            progressBar1.Value = Math.Max(0, Math.Min(100, p.Percent));
            lblStatus.Text = p.Status;
        });

        try
        {
            int added = await Task.Run(() =>
            {
                ((IProgress<(int, string)>)progress).Report((0, "生成测试数据中..."));
                var testData = ExpressInfoTestDataGenerator.GenerateTestData(totalCount);

                int processed = 0;
                for (int i = 0; i < testData.Count; i += batchSize)
                {
                    token.ThrowIfCancellationRequested();

                    int count = Math.Min(batchSize, testData.Count - i);
                    var batch = testData.GetRange(i, count);
                    _db.BulkUpsertExpressInfos(batch, updateExisting: true, token);
                    processed += count;

                    int percent = (int)((double)processed / totalCount * 100);
                    ((IProgress<(int, string)>)progress).Report((percent, $"已添加 {processed}/{totalCount} 条记录"));
                }

                return processed;
            }, token);

            if (IsDisposed) return;
            progressBar1.Value = 100;
            lblStatus.Text = $"操作完成，共添加 {added} 条记录";
            MessageBox.Show($"成功添加 {added} 条测试数据", "完成",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            DialogResult = DialogResult.OK;
        }
        catch (OperationCanceledException)
        {
            if (!IsDisposed)
            {
                lblStatus.Text = "操作已取消";
                MessageBox.Show("批量添加操作已取消", "提示",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
            {
                lblStatus.Text = "操作失败";
                MessageBox.Show($"批量添加失败: {ex.Message}", "错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        finally
        {
            _isRunning = false;
            if (!IsDisposed)
            {
                btnStart.Enabled = true;
                btnCancel.Enabled = false;
            }
            _cts?.Dispose();
            _cts = null;
        }
    }

    private void BtnCancel_Click(object sender, EventArgs e)
    {
        if (_isRunning)
        {
            _cts?.Cancel();
            btnCancel.Enabled = false;
            lblStatus.Text = "正在取消操作...";
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _cts?.Cancel();
        base.OnFormClosing(e);
    }
}
