using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using ExpressTools;

[DesignerCategory("Code")]
public class BatchAddTestDataForm : Form
{
    private readonly ExpressDatabase _db;
    private BackgroundWorker _worker;

    // 控件定义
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
        // 窗体设置
        Text = "批量添加测试数据";
        ClientSize = new Size(400, 200);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;

        // 记录数量选择
        label1 = new Label
        {
            Text = "要添加的记录数量:",
            Location = new Point(20, 20),
            AutoSize = true
        };

        numRecordCount = new NumericUpDown
        {
            Minimum = 1,
            Maximum = 1000000,
            Value = 10000,
            Location = new Point(150, 18),
            Width = 100
        };

        // 进度条
        progressBar1 = new ProgressBar
        {
            Location = new Point(20, 60),
            Width = 360,
            Height = 20,
            Style = ProgressBarStyle.Continuous
        };

        // 状态标签
        lblStatus = new Label
        {
            Text = "准备就绪",
            Location = new Point(20, 90),
            AutoSize = true
        };

        // 开始按钮
        btnStart = new Button
        {
            Text = "开始",
            Location = new Point(120, 130),
            Width = 80,
            Height = 30
        };
        btnStart.Click += btnStart_Click;

        // 取消按钮
        btnCancel = new Button
        {
            Text = "取消",
            Location = new Point(220, 130),
            Width = 80,
            Height = 30,
            Enabled = false
        };
        btnCancel.Click += btnCancel_Click;

        // 添加控件到窗体
        Controls.Add(label1);
        Controls.Add(numRecordCount);
        Controls.Add(progressBar1);
        Controls.Add(lblStatus);
        Controls.Add(btnStart);
        Controls.Add(btnCancel);

        // 初始化BackgroundWorker
        _worker = new BackgroundWorker
        {
            WorkerReportsProgress = true,
            WorkerSupportsCancellation = true
        };

        _worker.DoWork += Worker_DoWork;
        _worker.ProgressChanged += Worker_ProgressChanged;
        _worker.RunWorkerCompleted += Worker_RunWorkerCompleted;
    }

    private void btnStart_Click(object sender, EventArgs e)
    {
        var count = (int)numRecordCount.Value;

        if (_worker.IsBusy)
        {
            MessageBox.Show("正在执行批量添加，请稍候...", "提示",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        btnStart.Enabled = false;
        btnCancel.Enabled = true;
        progressBar1.Value = 0;
        lblStatus.Text = "准备生成测试数据...";

        // 开始后台任务
        _worker.RunWorkerAsync(count);
    }

    private void btnCancel_Click(object sender, EventArgs e)
    {
        if (_worker.IsBusy)
        {
            _worker.CancelAsync();
            btnCancel.Enabled = false;
            lblStatus.Text = "正在取消操作...";
        }
    }

    private void Worker_DoWork(object sender, DoWorkEventArgs e)
    {
        var worker = sender as BackgroundWorker;
        var totalCount = (int)e.Argument;
        var batchSize = 500; // 每批处理500条
        var processed = 0;

        // 生成测试数据
        worker.ReportProgress(0, "生成测试数据中...");
        var testData = ExpressInfoTestDataGenerator.GenerateTestData(totalCount);

        // 分批插入
        for (var i = 0; i < testData.Count; i += batchSize)
        {
            if (worker.CancellationPending)
            {
                e.Cancel = true;
                return;
            }

            var count = Math.Min(batchSize, testData.Count - i);
            var batch = testData.GetRange(i, count);

            // 插入当前批次
            _db.AddExpressInfos(batch);
            processed += count;
            // 报告进度
            var percent = (int)((double)processed / totalCount * 100);
            worker.ReportProgress(percent, $"已添加 {processed}/{totalCount} 条记录");
        }

        e.Result = processed;
    }

    private void Worker_ProgressChanged(object sender, ProgressChangedEventArgs e)
    {
        progressBar1.Value = e.ProgressPercentage;
        lblStatus.Text = e.UserState as string;
    }

    private void Worker_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
    {
        btnStart.Enabled = true;
        btnCancel.Enabled = false;

        if (e.Cancelled)
        {
            lblStatus.Text = "操作已取消";
            MessageBox.Show("批量添加操作已取消", "提示",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        else if (e.Error != null)
        {
            lblStatus.Text = "操作失败";
            MessageBox.Show($"批量添加失败: {e.Error.Message}", "错误",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        else
        {
            var addedCount = (int)e.Result;
            lblStatus.Text = $"操作完成，共添加 {addedCount} 条记录";
            progressBar1.Value = 100;

            MessageBox.Show($"成功添加 {addedCount} 条测试数据", "完成",
                MessageBoxButtons.OK, MessageBoxIcon.Information);

            // 关闭窗体
            DialogResult = DialogResult.OK;
        }
    }
}