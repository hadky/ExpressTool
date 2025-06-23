using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using ExpressTools;
using ExpressTools.ExcelFeeChecker;
using ExpressTools.Properties;
using FSLib.App.SimpleUpdater;
using FSLib.App.SimpleUpdater.Defination;
using OfficeOpenXml;
using Register;
using xNet.Extensions;

// ReSharper disable All
namespace Replace
{
    public partial class MainForm : Form
    {
        private const string DefaultExcelFileName = "运费设置.xlsx";
        private RegInfo reginfo;

        public MainForm()
        {
            InitializeComponent();
        }


        /// <summary>
        ///     加载运费规则
        /// </summary>
        private void LoadRateRule()
        {
            try
            {
                comboBox1.Items.Clear();
                richLog.Clear();
                UpdateLog("清除所有规则");
                ExpressTool.KdFreeSet.Clear();
                ExpressRateLoader.InitializeHandlers(UpdateLog, UpdateProgress);
                ExpressRateLoader.LoadRatesFromExcel("运费设置.xlsx"); //加载运费
                var expressCompanyNames = ExpressTool.GetDistinctExpressCompanyNames();
                comboBox1.Items.AddRange(expressCompanyNames.ToArray());
                comboBox1.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"加载运费设置失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }


        private ExpressDatabase _db;

        private void MainForm_Load(object sender, EventArgs e)
        {
            // 设置最小和最大尺寸相同，间接禁止调整大小
            //this.MinimumSize = this.Size;
            //this.MaximumSize = this.Size;

            //Updater.CheckUpdateSimple("http://soft.gzmiyue.cn/ExpressTools/{0}", "update.xml");
            update();
            // ExcelPackage.License.SetNonCommercialPersonal("My Name"); //授权个人
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            LoadRateRule();
            comboBoxProvince.DataSource = new BindingSource(CityDict.ProvinceCityDict.Keys, null);
            InitializeComboBoxes();
            int guangdongIndex = comboBoxProvince.FindStringExact("云南");
            if (guangdongIndex != -1)
            {
                comboBoxProvince.SelectedIndex = guangdongIndex;
                // 触发省份SelectedIndexChanged事件来加载城市（假设之前事件处理中有加载城市逻辑）
                comboBoxProvince_SelectedIndexChanged(comboBoxProvince, EventArgs.Empty);
                // 再找到“深圳市”并选中（假设城市数据已加载到comboBoxCity）
                int shenzhenIndex = comboBoxCity.FindStringExact("文山");
                if (shenzhenIndex != -1)
                {
                    comboBoxCity.SelectedIndex = shenzhenIndex;
                }
            }
            // 数据库文件路径
            string dbPath = "data/express.db";

            // 从路径中提取目录部分
            string directoryPath = Path.GetDirectoryName(dbPath);

            // 如果目录不为空且不存在，则创建它
            if (!string.IsNullOrEmpty(directoryPath) && !Directory.Exists(directoryPath))
            {
                Directory.CreateDirectory(directoryPath);
            }

            // 现在可以安全地初始化数据库了
            _db = new ExpressDatabase(dbPath);
        }


        private void update()
        {
            var updater = Updater.CreateUpdaterInstance(
                new UpdateServerInfo[]
                {
                    new UpdateServerInfo("http://soft.gzmiyue.cn/ExpressTools/{0}", "update.xml"),
                    new UpdateServerInfo("http://soft.gzmiyue.cn:2010/ExpressTools/{0}", "update.xml"),
                    new UpdateServerInfo("http://soft2.gzmiyue.cn:2010/ExpressTools/{0}", "update.xml")
                });
            updater.Error += (s, ex) => { lblStatus.Text = ("更新发生了错误：" + updater.Context.Exception.Message); };
            updater.UpdatesFound += (s, ex) =>
            {
                this.Invoke((MethodInvoker)(() =>
                {
                    lblStatus.Text = ("发现了新版本：" + updater.Context.UpdateInfo.AppVersion);
                }));

                //确认更新？
                updater.StartExternalUpdater();
            };


            updater.NoUpdatesFound += (s, ex) =>
            {
                this.Invoke((MethodInvoker)(() =>
                {
                    lblStatus.Text = ($"已经是最新版本了！\t当前版本:{updater.Context.UpdateInfo.AppVersion} ");
                }));
            };
            updater.MinmumVersionRequired += (s, ex) =>
            {
                this.Invoke((MethodInvoker)(() => { lblStatus.Text = "当前版本过低无法使用自动更新！"; }));
            };
            updater.BeginCheckUpdateInProcess();
            updater.EnsureNoUpdate(); //打开强制更新才给用

            ////后台保持校验
            //new Thread(() =>
            //    {
            //        while (true)
            //        {
            //            Thread.Sleep(1000 * 2);
            //            Register.Validate.Check(false, out reginfo); //授权信息更新
            //            this.Invoke((MethodInvoker)(() =>
            //            {
            //                if (reginfo != null)
            //                    this.Text = $"觅悦快递对账助手  {reginfo.RegBase.OrganizationName}专用";
            //            }));

            //            //updater.Context.EnableEmbedDialog = false;
            //            Thread.Sleep(1000 * 120);
            //            //   updater.BeginCheckUpdateInProcess();
            //        }
            //    })
            //    { IsBackground = true }.Start();
        }

        private void InitializeComboBoxes()
        {
            if (comboBox1.Items.Count > 0)
            {
                comboBox1.SelectedIndex = 0;
            }

            if (comboBoxProvince.Items.Count > 0)
            {
                comboBoxProvince.SelectedIndex = 0;
            }
        }


        private void Button1_Click_1(object sender, EventArgs e)
        {
            //if (!textBox1.Text.IsNullOrEmpty() && LstKD.Count > 0)
            //{
            //    var Kdinfo = LstKD.FirstOrDefault(sss => sss.快递单号 == textBox1.Text); //判断电子面单号是否是自己的


            //    if (Kdinfo != null)
            //    {
            //        textBox2.Text = "内部重量:" + Kdinfo.内部重量 + "\r\n网点名称:" + Kdinfo.网点名称 + "\r\n收件地址:" + Kdinfo.收件省;
            //    }
            //    else
            //    {
            //        textBox2.Text = "内部记录单号未找到";
            //    }
            //}
            //else
            //{
            //    textBox2.Text = "信息未初如化";
            //}
        }

        private void button4_Click_1(object sender, EventArgs e)
        {
            richTextBox1.Clear();
            string result = "";
            var (optimalExpress, optimalCost) =
                ExpressTool.QueryOptimalFee(comboBoxProvince.Text, comboBoxCity.Text, ZL.Text.ToDecimal(),
                    dateTimePicker1.Value);
            result = ($"最优资费的快递公司：{optimalExpress}\r\n") +
                     ($"对应的费用：{optimalCost}\r\n-------------------------------------------------------\r\n\r\n");
            foreach (var KDGS in comboBox1.Items)
            {
                var str = ExpressTool.GetRuleStr(
                    ExpressTool.SelectRule(KDGS.ToString(), comboBoxProvince.Text, comboBoxCity.Text,
                        dateTimePicker1.Value), ZL.Text.ToDecimal());
                //result += str;
                result += KDGS.ToString() + "到" + comboBoxProvince.Text + comboBoxCity.Text + ZL.Text.ToDecimal() +
                          "公斤" + @"预计费用:" +
                          ExpressTool.Calac(KDGS.ToString(), comboBoxProvince.Text, comboBoxCity.Text,
                              ZL.Text.ToDecimal(), dateTimePicker1.Value) +
                          "\r\n" + str + "\r\n-------------------------------------------------------\r\n";
            }

            richTextBox1.Text += result;
            //foreach (var KDGS in comboBox1.Items)
            //{
            //    var (optimalExpress, optimalCost) = ExpressTool.QueryOptimalFee(comboBoxProvince.Text, comboBoxCity.Text, ZL.Text.ToDecimal(), dateTimePicker1.Value);
            //    richTextBox1.Text += ($"最优资费的快递公司：{optimalExpress}\r\n") + ($"对应的费用：{optimalCost}\r\n-------------------------------------------------------\r\n\r\n");

            //    richTextBox1.Text += ExpressTool.Calac(KDGS.ToString(), comboBoxProvince.Text, comboBoxCity.Text, ZL.Text.ToDecimal(), dateTimePicker1.Value).ToString();
            //    richTextBox1.Text += "\r\n";

            //}
        }


        private void comboBoxProvince_SelectedIndexChanged(object sender, EventArgs e)
        {
            string selectedProvince = comboBoxProvince.SelectedItem as string;
            if (selectedProvince != null && CityDict.ProvinceCityDict.ContainsKey(selectedProvince))
            {
                // 根据选择的省份更新城市Combox
                comboBoxCity.DataSource = new BindingSource(CityDict.ProvinceCityDict[selectedProvince], null);
            }
            else
            {
                comboBoxCity.DataSource = null;
            }
        }


        private async void button5_Click(object sender, EventArgs e)
        {
            var dialog = new FolderBrowserDialog();
            dialog.SelectedPath = GetDefaultFolderPath();
            var _cts = new CancellationTokenSource();
            if (dialog.ShowDialog() == DialogResult.OK)
            {
                SaveSelectedFolderPath(dialog.SelectedPath);

                var _cancellationTokenSource = new CancellationTokenSource();

                // 创建处理器实例，传入委托
                var _processor = new ExcelFeeProcessor(
                    logMessage: UpdateLog,
                    progressUpdate: UpdateProgress,
                    shouldCancel: () => _cancellationTokenSource.IsCancellationRequested
                );

                // 在后台线程执行处理
                Task.Run(() => { _processor.ProcessExcelFiles(dialog.SelectedPath); }, _cancellationTokenSource.Token);
            }
        }


        private void UpdateLog(string message)
        {
            if (richLog.InvokeRequired)
            {
                richLog.Invoke(new Action<string>(UpdateLog), message);
            }
            else
            {
                richLog.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}");
                richLog.ScrollToCaret();
            }
        }

        private void UpdateProgress(int processed, int total)
        {
            if (this.InvokeRequired)
            {
                this.Invoke(new Action<int, int>(UpdateProgress), processed, total);
            }
            else
            {
                // 首先设置Maximum，然后设置Value
                progressBar.Maximum = total;
                progressBar.Minimum = 0; // 明确设置Minimum
                progressBar.Value = Math.Max(0, Math.Min(processed, total)); // 确保值在范围内
                progressBar.Text = $"处理进度: {processed}/{total}";
            }
        }

        /// <summary>
        ///     获取上次选择的文件夹路径
        /// </summary>
        private string GetDefaultFolderPath()
        {
            return !string.IsNullOrEmpty(Settings.Default.LastSelectedFolderPath)
                ? Settings.Default.LastSelectedFolderPath
                : string.Empty;
        }

        /// <summary>
        ///     保存本次选择的文件夹路径
        /// </summary>
        private void SaveSelectedFolderPath(string path)
        {
            Settings.Default.LastSelectedFolderPath = path;
            Settings.Default.Save();
        }


        private void button3_Click(object sender, EventArgs e)
        {
            if (Register.Validate.Check(true, out reginfo))
                MessageBox.Show($"谢谢{reginfo.RegBase.OrganizationName}的支持");
            else
            {
            }

            //    if (Register.Validate.Check(false))
            //        MessageBox.Show("验证成功");
            //    else
            //        MessageBox.Show("验证失败"); 
        }

        private void button6_Click(object sender, EventArgs e)
        {
            LoadRateRule();
        }

        private void button6_Click_1(object sender, EventArgs e)
        {
            richTextBox1.Text = "";
            var optimalFeeDict = ExpressTool.GetOptimalFeeForProvincesAndWeights(null, dateTimePicker1.Value);
            //richTextBox1.Text += ("省份\t\t重量段(kg)\t最优快递\t费用(元)\r\n");
            //richTextBox1.Text += ("-----------------------------------------------------------\r\n");

            //foreach (var kvp in optimalFeeDict)
            //{
            //    string[] parts = kvp.Key.Split('_');
            //    string province = parts[0];
            //    decimal weight = decimal.Parse(parts[1]);
            //    string expressCompanyName = kvp.Value.expressCompanyName;
            //    decimal cost = kvp.Value.cost;

            //    richTextBox1.Text += ($"{province}\t\t{weight}\t\t{expressCompanyName}\t\t{cost}\r\n");
            //}

            Eppplushelpr.ExportToExcelFinal(optimalFeeDict);
        }

        private void btAddcatalog_Click(object sender, EventArgs e)
        {
            using (var form = new FrmData(_db))
            {
                form.ShowDialog();
            }
        }
    }
}