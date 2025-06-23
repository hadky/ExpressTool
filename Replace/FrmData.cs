using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Timer = System.Threading.Timer;

namespace ExpressTools
{
    public partial class FrmData : Form
    {
        private readonly ExpressDatabase _db;
        private readonly BindingSource _bindingSource = new();
        private Timer _filterDebounceTimer;
        private const int FormWidth = 1200; // 加宽窗体以适应更多列

        // 当前筛选条件
        private string _currentFilter = "";
        private string _currentFilter1 = "";
        private string _currentSortColumn = "CreateTime";
        private bool _sortAscending;

        public FrmData(ExpressDatabase db)
        {
            InitializeComponent();
            _db = db;
            InitializeDataGridView();
            InitializePagination();
            Width = FormWidth; // 设置窗体宽度
        }
         
        private void InitializePagination()
        {
            _pagination.Dock = DockStyle.Bottom;
            _pagination.PageChanged += OnPageChanged;
            _pagination.PageSizeChanged += OnPageSizeChanged;
            Controls.Add(_pagination);
        }

        private void InitializeDataGridView()
        {
            dataGridView1.AutoGenerateColumns = false;
            dataGridView1.AllowUserToAddRows = false;
            dataGridView1.AllowUserToDeleteRows = false;
            dataGridView1.AllowUserToResizeRows = false;
            dataGridView1.RowHeadersVisible = false;
            dataGridView1.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dataGridView1.MultiSelect = false;
            dataGridView1.ReadOnly = true;
            dataGridView1.DataSource = _bindingSource;
            dataGridView1.Dock = DockStyle.Fill; // 填充整个窗体

            // 设置行高和字体
            //dataGridView1.RowTemplate.Height = 18;
            //dataGridView1.DefaultCellStyle.Font = new Font("Microsoft YaHei", 9.5f);
            //dataGridView1.ColumnHeadersDefaultCellStyle.Font = new Font("Microsoft YaHei", 9.5f, FontStyle.Bold);
            dataGridView1.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(240, 248, 255); // 更柔和的交替行颜色
            // 添加双击排序事件
            dataGridView1.ColumnHeaderMouseDoubleClick += DataGridView_ColumnHeaderMouseDoubleClick;
        } 
        // 新增方法：更新排序图标
        private void UpdateSortGlyph(DataGridViewColumn column, bool ascending)
        {
            // 清除所有列的排序图标
            foreach (DataGridViewColumn col in dataGridView1.Columns)
                col.HeaderCell.SortGlyphDirection = SortOrder.None;
            // 设置当前列的排序图标
            column.HeaderCell.SortGlyphDirection = ascending ? SortOrder.Ascending : SortOrder.Descending;
        }


        private void FrmData_Load(object sender, EventArgs e)
        {
            SetupDataGridView();
            LoadInitialData();
            RefreshData();
            // 绑定事件

            // 首次加载 
        }

        private async void LoadInitialData()
        {
            try
            {
                var totalRecords = await _db.GetTotalCountAsync();
                _pagination.SetPagingInfo(totalRecords);
                await LoadPageData();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"初始化数据失败: {ex.Message}", "错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async Task LoadPageData()
        {
            try
            {
                // 添加null检查
                if (_db == null || _pagination == null || _bindingSource == null)
                {
                    MessageBox.Show("系统未正确初始化");
                    return;
                }

                // 确保PageSize有效
                if (_pagination.PageSize <= 0)
                {
                    _pagination.PageSize = 20;
                    Console.WriteLine("警告：PageSize无效，已重置为20");
                }

                var predicate = BuildFilterPredicate(); //搜索
                var totalRecords = await _db.GetCountAsync(predicate);

                // 计算最大有效页码
                var maxPage = totalRecords == 0 ? 1 : (int)Math.Ceiling((double)totalRecords / _pagination.PageSize);

                // 修正页码越界问题
                if (_pagination.CurrentPage > maxPage) _pagination.GoToPage(maxPage > 0 ? maxPage : 1);

                _pagination.SetPagingInfo(totalRecords);

                // 验证排序列是否存在
                var validProperties = typeof(ExpressInfo).GetProperties().Select(p => p.Name);
                if (!validProperties.Contains(_currentSortColumn))
                {
                    _currentSortColumn = "CreateTime"; // 回退到默认排序列
                    _sortAscending = false;
                }

                var data = await _db.GetSortedPagedExpressInfosAsync(
                    _pagination.CurrentPage,
                    _pagination.PageSize,
                    _currentSortColumn,
                    _sortAscending,
                    predicate);

                // 线程安全的UI更新
                if (InvokeRequired)
                {
                    Invoke(new Action(() =>
                    {
                        _bindingSource.DataSource = null;
                        _bindingSource.DataSource = data;
                    }));
                }
                else
                {
                    _bindingSource.DataSource = null;
                    _bindingSource.DataSource = data;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"排序时出错:\n{ex.StackTrace}\n\n" +
                                $"当前排序列: {_currentSortColumn}\n" +
                                $"有效属性: {string.Join(", ", typeof(ExpressInfo).GetProperties().Select(p => p.Name))}",
                    "排序错误");
            }
        }

        private async void txtFilter_TextChanged(object sender, EventArgs e)
        {
            // 添加防抖处理，避免频繁查询
            const int debounceDelay = 500; // 500毫秒

            // 先取消之前的计时器
            _filterDebounceTimer?.Dispose();

            // 创建新计时器
            _filterDebounceTimer = new Timer(async state =>
            {
                // 在UI线程上执行
                if (InvokeRequired)
                    Invoke(new Action(async () => { await HandleFilterChangeAsync(); }));
                else
                    await HandleFilterChangeAsync();
            }, null, debounceDelay, Timeout.Infinite);
        }

        private async Task HandleFilterChangeAsync()
        {
            try
            {
                _currentFilter = txtFilter.Text.Trim();
                _currentFilter1 = txtFilter1.Text.Trim();
                await LoadPageData();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"筛选数据时出错: {ex.Message}", "错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        #region 查询条件设置

        /// <summary>
        ///     查询条件
        /// </summary>
        ///// <returns></returns>
        //private Expression<Func<ExpressInfo, bool>> BuildFilterPredicate()
        //{
        //    if (string.IsNullOrWhiteSpace(_currentFilter))
        //        return null;
        //    return x => x.ExpressNumId.Contains(_currentFilter) ||
        //                x.ExpressCompany.Contains(_currentFilter) || x.ToProvince.Contains(_currentFilter) ||
        //                x.ToCity.Contains(_currentFilter) || x.ProductInfo.Contains(_currentFilter) ||
        //                x.From.Contains(_currentFilter);
        //}
        private Expression<Func<ExpressInfo, bool>> BuildFilterPredicate()
        {
            var trackingCondition = BuildTrackingFilter();
            var deliveryCondition = BuildDeliveryFilter();

            if (trackingCondition == null) return deliveryCondition;
            if (deliveryCondition == null) return trackingCondition;

            // 使用 ExpressionVisitor 重写表达式树（核心解决方案）

            // 组合成 AND 条件
            var combined = CombineExpressions(ExpressionType.AndAlso, trackingCondition, deliveryCondition);
            return combined;
        }

        /// <summary>
        ///     动态组合多个条件表达式（支持 AND/OR）
        /// </summary>
        /// <typeparam name="T">实体类型</typeparam>
        /// <param name="mergeType">组合类型（AndAlso/OrElse）</param>
        /// <param name="expressions">条件表达式集合</param>
        /// <returns>合并后的表达式</returns>
        public static Expression<Func<T, bool>> CombineExpressions<T>(
            ExpressionType mergeType,
            params Expression<Func<T, bool>>[] expressions)
        {
            if (expressions == null || expressions.Length == 0)
                return x => true; // 默认返回无筛选条件

            // 过滤掉null条件
            var validExpressions = expressions.Where(e => e != null).ToArray();
            if (validExpressions.Length == 0)
                return x => true;

            if (validExpressions.Length == 1)
                return validExpressions[0];

            // 创建统一参数
            var parameter = Expression.Parameter(typeof(T), "x");
            Expression combinedBody = null;

            // 使用表达式访问器重写每个表达式树
            var visitor = new ReplaceExpressionVisitor(parameter);
            for (var index = 0; index < validExpressions.Length; index++)
            {
                var expr = validExpressions[index];
                var currentBody = visitor.Visit(expr.Body);
                combinedBody = combinedBody == null
                    ? currentBody
                    : Expression.MakeBinary(mergeType, combinedBody, currentBody);
            }

            return Expression.Lambda<Func<T, bool>>(combinedBody, parameter);
        }

        /// <summary>
        ///     表达式参数重写器（消除 Invoke 调用）
        /// </summary>
        private class ReplaceExpressionVisitor : ExpressionVisitor
        {
            private readonly Expression _newParameter;

            public ReplaceExpressionVisitor(Expression newParameter)
            {
                _newParameter = newParameter;
            }

            protected override Expression VisitParameter(ParameterExpression node)
            {
                return _newParameter; // 替换所有参数节点
            }
        }

        /// <summary>
        ///     构建收件地址查询条件
        /// </summary>
        private Expression<Func<ExpressInfo, bool>> BuildTrackingFilter()
        {
            if (string.IsNullOrWhiteSpace(_currentFilter))
                return null;

            return x => x.ExpressCompany.Contains(_currentFilter) || x.ToProvince.Contains(_currentFilter) ||
                        x.ToCity.Contains(_currentFilter) || x.From.Contains(_currentFilter);
        }

        /// <summary>
        ///     构建产品信息查询条件
        /// </summary>
        private Expression<Func<ExpressInfo, bool>> BuildDeliveryFilter()
        {
            if (string.IsNullOrWhiteSpace(_currentFilter1))
                return null;

            return x => x.ExpressNumId.Contains(_currentFilter1) || x.ProductInfo.Contains(_currentFilter1);


            //    return x => x.ExpressNumId.Contains(_currentFilter) ||
            //                x.ExpressCompany.Contains(_currentFilter) || x.ToProvince.Contains(_currentFilter) ||
            //                x.ToCity.Contains(_currentFilter) || x.ProductInfo.Contains(_currentFilter) ||
            //                x.From.Contains(_currentFilter);
        }

        #endregion


        private async void OnPageChanged(int page)
        {
            await LoadPageData(); // 触发数据加载
        }

        private async void OnPageSizeChanged(int pageSize)
        {
            //  _pagination.Reset(); // 重置到第一页
            await LoadPageData();
        }

        private void SetupDataGridView()
        {
            // 清除现有列
            dataGridView1.Columns.Clear();

            // 设置基本属性
            dataGridView1.AutoGenerateColumns = false;
            dataGridView1.AllowUserToAddRows = false;
            dataGridView1.AllowUserToDeleteRows = false;
            dataGridView1.AllowUserToResizeRows = false;
            dataGridView1.RowHeadersVisible = false;
            dataGridView1.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dataGridView1.MultiSelect = false;
            dataGridView1.ReadOnly = true;
            dataGridView1.DataSource = _bindingSource;

            // 获取ExpressInfo所有有效属性名（用于验证）
            var validProperties = typeof(ExpressInfo).GetProperties()
                .Select(p => p.Name)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            // 1. 添加行号列（不参与排序）
            dataGridView1.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "RowNumber",
                HeaderText = "序号",
                Width = 50,
                ReadOnly = true,
                SortMode = DataGridViewColumnSortMode.NotSortable,
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    Alignment = DataGridViewContentAlignment.MiddleCenter
                }
            });

            // 2. 添加数据列（确保DataPropertyName与实体类属性名完全匹配）
            var columns = new[]
            {
                new { Name = "CreateTime", Header = "发货时间", Width = 180, Format = "yyyy-MM-dd HH:mm" },
                new { Name = "ExpressNumId", Header = "快递单号", Width = 180, Format = "" },
                new { Name = "ExpressCompany", Header = "快递公司", Width = 120, Format = "" },
                new { Name = "From", Header = "发件人", Width = 100, Format = "" },
                new { Name = "ToProvince", Header = "省份", Width = 80, Format = "" },
                new { Name = "ToCity", Header = "市", Width = 80, Format = "" },
                new { Name = "OrderStatus", Header = "订单状态", Width = 100, Format = "" },
                new { Name = "Status", Header = "物流状态", Width = 100, Format = "" },
                new { Name = "DeliveryTime", Header = "送达时间", Width = 100, Format = "yyyy-MM-dd HH:mm" },
                new { Name = "Weight", Header = "系统重量(kg)", Width = 80, Format = "N2" },
                new { Name = "CalculatedFee", Header = "核对金额", Width = 80, Format = "N2" },
                new { Name = "VolumetricWeight", Header = "体积重量", Width = 80, Format = "N2" },
                new { Name = "ChargeableWeight", Header = "账单重量", Width = 80, Format = "N2" },
                new { Name = "ChargeableAmount", Header = "账单金额", Width = 80, Format = "N2" }
            };

            foreach (var col in columns)
            {
                // 验证属性是否存在
                if (!validProperties.Contains(col.Name))
                    throw new InvalidOperationException($"ExpressInfo类中未找到属性: {col.Name}");

                var column = new DataGridViewTextBoxColumn
                {
                    Name = col.Name,
                    DataPropertyName = col.Name, // 关键点：与实体类属性名精确匹配
                    HeaderText = col.Header,
                    Width = col.Width,
                    SortMode = DataGridViewColumnSortMode.Automatic, // 启用排序
                    DefaultCellStyle = new DataGridViewCellStyle()
                };

                // 设置格式
                if (!string.IsNullOrEmpty(col.Format))
                {
                    column.DefaultCellStyle.Format = col.Format;

                    // 数值类型右对齐
                    if (col.Format.StartsWith("N"))
                        column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                }

                dataGridView1.Columns.Add(column);
            }

            // 3. 设置行号
            dataGridView1.RowsAdded += (s, e) =>
            {
                for (var i = e.RowIndex; i < e.RowIndex + e.RowCount; i++)
                    dataGridView1.Rows[i].Cells["RowNumber"].Value = i + 1;
            };

            // 4. 设置交替行颜色
            dataGridView1.AlternatingRowsDefaultCellStyle.BackColor = Color.Lavender;

            // 5. 绑定双击事件（排序+查看详情）
            dataGridView1.CellDoubleClick += dataGridView1_CellDoubleClick;
            dataGridView1.ColumnHeaderMouseDoubleClick += DataGridView_ColumnHeaderMouseDoubleClick;
        }

        // 列头双击排序（完整实现）
        private async void DataGridView_ColumnHeaderMouseDoubleClick(object sender, DataGridViewCellMouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left || e.ColumnIndex < 0) return;

            var column = dataGridView1.Columns[e.ColumnIndex];

            // 跳过行号列和非数据列
            if (column.Name == "RowNumber" || string.IsNullOrEmpty(column.DataPropertyName))
                return;
            try
            {
                // 切换排序方向（如果是同一列则切换，否则默认升序）
                var newAscending = _currentSortColumn == column.Name ? !_sortAscending : true;

                // 更新排序参数
                _currentSortColumn = column.Name;
                _sortAscending = newAscending;

                // 重新加载数据
                await LoadPageData();
                // 更新排序指示器
                UpdateSortGlyph(column, newAscending);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"排序时出错: {ex.Message}\n列名: {column.Name}", "错误", MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void RefreshData()
        {
            // 获取所有数据（或按条件筛选）
            var data = _db.GetAllExpressInfos();
            _bindingSource.DataSource = data;
        }

        #region 显示快递详情

        private void dataGridView1_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            // 确保点击的是有效数据行（不是标题行或空行）
            if (e.RowIndex < 0 || e.RowIndex >= dataGridView1.Rows.Count)
                return;

            // 获取选中行的快递单号
            var selectedRow = dataGridView1.Rows[e.RowIndex];
            if (selectedRow.Cells["ExpressNumId"].Value == null)
                return;

            try
            {
                var orderId = selectedRow.Cells["ExpressNumId"].Value.ToString();
                var order = _db.GetExpressInfo(orderId);
                if (order != null)
                    // 显示快递详情
                    ShowOrderDetail(order);
                else
                    MessageBox.Show("未找到指定的快递信息", "提示",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"获取快递详情失败: {ex.Message}", "错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ShowOrderDetail(ExpressInfo info)
        {
            if (info == null) return;

            // 创建详情窗体
            var detailForm = new Form
            {
                Text = $"单号详情 - {info.ExpressNumId}",
                StartPosition = FormStartPosition.CenterParent,
                Width = 750,
                Height = 450,
                // MaximizeBox = false,
                MinimizeBox = false,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                Icon = SystemIcons.Information
            };

            // 分页控件
            var tabControl = new TabControl
            {
                Dock = DockStyle.Fill,
                TabPages = { new TabPage("基本信息"), new TabPage("扩展信息"), new TabPage("相同产品信息") } // 新增Tab
            };

            // 基本信息表格
            var basicTable = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 10,
                AutoSize = true,
                CellBorderStyle = TableLayoutPanelCellBorderStyle.None
            };
            basicTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 80));
            basicTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            void AddBasicRow(int row, string label, string value)
            {
                var labelControl = new Label
                {
                    Text = label,
                    TextAlign = ContentAlignment.MiddleLeft,
                    Margin = new Padding(5, 5, 5, 5)
                };
                var valueControl = new TextBox
                {
                    Text = value ?? string.Empty,
                    BorderStyle = BorderStyle.None,
                    Dock = DockStyle.Fill,
                    BackColor = SystemColors.Window,
                    Margin = new Padding(5, 5, 5, 5)
                };
                basicTable.Controls.Add(labelControl, 0, row);
                basicTable.Controls.Add(valueControl, 1, row);
            }

            AddBasicRow(0, "快递单号:", info.ExpressNumId);
            AddBasicRow(1, "快递公司:", info.ExpressCompany ?? "");
            AddBasicRow(2, "发件人/店铺:", info.From ?? "");
            AddBasicRow(3, "产品信息:", info.ProductInfo ?? "");
            AddBasicRow(4, "网点名称:", info.BranchName ?? "");
            AddBasicRow(5, "实际重量:", $"{info.Weight:0.##} kg");
            AddBasicRow(6, "体积重量:", $"{info.VolumetricWeight:0.##} kg");
            AddBasicRow(7, "计费重量:", $"{info.ChargeableWeight:0.##} kg");
            AddBasicRow(8, "运费金额:", $"{info.ChargeableAmount:C2}");
            AddBasicRow(9, "核对金额:", $"{info.CalculatedFee:C2}");

            tabControl.TabPages[0].Controls.Add(basicTable);

            // 扩展信息表格
            var extendedTable = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 9,
                AutoSize = true,
                CellBorderStyle = TableLayoutPanelCellBorderStyle.None
            };
            extendedTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 80));
            extendedTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            void AddExtendedRow(int row, string label, string value)
            {
                var labelControl = new Label
                {
                    Text = label,
                    TextAlign = ContentAlignment.MiddleLeft,
                    Margin = new Padding(5, 5, 5, 5)
                };
                var valueControl = new TextBox
                {
                    Text = value ?? string.Empty,
                    BorderStyle = BorderStyle.None,
                    Dock = DockStyle.Fill,
                    BackColor = SystemColors.Window,
                    Margin = new Padding(5, 5, 5, 5)
                };
                extendedTable.Controls.Add(labelControl, 0, row);
                extendedTable.Controls.Add(valueControl, 1, row);
            }

            AddExtendedRow(0, "收件省份:", info.ToProvince ?? "");
            AddExtendedRow(1, "收件城市:", info.ToCity ?? "");
            AddExtendedRow(2, "详细地址:", info.ToAddress ?? "");
            AddExtendedRow(3, "物流状态:", info.Status ?? "");
            AddExtendedRow(4, "订单状态:", info.OrderStatus ?? "");
            AddExtendedRow(6, "创建时间:",
                info.CreateTime.HasValue ? info.CreateTime.Value.ToString("yyyy - MM - dd HH:mm") : "");
            AddExtendedRow(7, "送达时间:",
                info.DeliveryTime.HasValue ? info.DeliveryTime.Value.ToString("yyyy - MM - dd HH:mm") : "未送达");
            AddExtendedRow(8, "更新时间:", info.UpdateTime.ToString("yyyy - MM - dd HH:mm"));
            tabControl.TabPages[1].Controls.Add(extendedTable);


            // 3. 新增：相同产品信息Tab（核心新增部分）
            var productDataGridView = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                RowHeadersVisible = false,
                AllowUserToResizeRows = false,
                 BackgroundColor = SystemColors.Window
            };


            // 配置列
            productDataGridView.Columns.AddRange(
                new DataGridViewTextBoxColumn { HeaderText = "快递单号", DataPropertyName = "ExpressNumId", Width = 120 },
                new DataGridViewTextBoxColumn { HeaderText = "快递公司", DataPropertyName = "ExpressCompany", Width = 100 },
                new DataGridViewTextBoxColumn { HeaderText = "收件城市", DataPropertyName = "ToCity", Width = 80 },
                new DataGridViewTextBoxColumn { HeaderText = "重量(kg)", DataPropertyName = "Weight", Width = 60 },
                new DataGridViewTextBoxColumn { HeaderText = "运费", DataPropertyName = "ChargeableAmount", Width = 60 },
                new DataGridViewTextBoxColumn { HeaderText = "创建时间", DataPropertyName = "CreateTime", Width = 120 }
            );

            // 绑定数据（异步加载）
            LoadSimilarProductsAsync(info.ProductInfo, productDataGridView);

            tabControl.TabPages[2].Controls.Add(productDataGridView);


            // 按钮面板
            var buttonPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                FlowDirection = FlowDirection.LeftToRight,
                Padding = new Padding(5),
                Height = 50
            };
            var btnCopy = new Button
            {
                Text = "复制单号",
                Size = new Size(100, 30)
            };

            var btnCopyProdouct = new Button
            {
                Text = "复制产品信息",
                Size = new Size(100, 30)
            };
            var btnCopyAll = new Button
            {
                Text = "复制相似品信息",
                Size = new Size(100, 30)
            };
            var btnClose = new Button
            {
                Text = "关闭",
                Size = new Size(100, 30),
                DialogResult = DialogResult.OK
            };
            btnCopy.Click += (s, e) => Clipboard.SetText(info.ExpressNumId);
            btnClose.Click += (s, e) => detailForm.Close();
            btnCopyProdouct.Click += (s, e) => Clipboard.SetText(info.ProductInfo);
            btnCopyAll.Click += (s, e) => CopyAllDataToClipboard(productDataGridView);
            buttonPanel.Controls.Add(btnCopy);
            buttonPanel.Controls.Add(btnCopyProdouct);
            buttonPanel.Controls.Add(btnCopyAll); // 添加按钮
            buttonPanel.Controls.Add(btnClose);

            // 新增：CopyAllDataToClipboard 方法（放在这里）
            void CopyAllDataToClipboard(DataGridView dataGridView)
            {
                var sb = new StringBuilder();
                // 复制列头
                foreach (DataGridViewColumn column in dataGridView.Columns) sb.Append(column.HeaderText + "\t");
                sb.AppendLine();
                // 复制数据行
                foreach (DataGridViewRow row in dataGridView.Rows)
                    if (!row.IsNewRow)
                    {
                        for (var i = 0; i < row.Cells.Count; i++) sb.Append(row.Cells[i].Value + "\t");
                        sb.AppendLine();
                    }

                Clipboard.SetText(sb.ToString());
            }

            // 组装界面
            detailForm.Controls.Add(tabControl);
            detailForm.Controls.Add(buttonPanel);
            detailForm.ShowDialog();
        }

        /// <summary>
        ///     异步加载相同产品信息的订单（与原始代码结构完全兼容版）
        /// </summary>
        private async void LoadSimilarProductsAsync(string productInfo, DataGridView dataGridView)
        {
            if (string.IsNullOrWhiteSpace(productInfo))
            {
                dataGridView.DataSource = new List<ExpressInfo>();
                return;
            }

            try
            {
                // 显示加载状态（保持原始写法）
                dataGridView.DataSource = null;
                dataGridView.Rows.Add(new DataGridViewRow
                {
                    Cells = { new DataGridViewTextBoxCell { Value = "正在加载数据..." } }
                });

                // 异步查询数据库（保持原始调用方式）
                var similarProducts = await Task.Run(() => _db.GetByProductInfo(productInfo));


                // 绑定数据前配置列（确保字段精确匹配）
                dataGridView.AutoGenerateColumns = false; // 禁用自动生成列
                dataGridView.Columns.Clear();

                // 添加列定义（严格对应实体字段）
                dataGridView.Columns.Add(new DataGridViewTextBoxColumn
                {
                    DataPropertyName = "CreateTime",
                    HeaderText = "创建时间",
                    Width = 120,
                    HeaderCell = { Tag = true }
                });
                dataGridView.Columns.Add(new DataGridViewTextBoxColumn
                {
                    DataPropertyName = "ExpressNumId",
                    HeaderText = "快递单号",
                    Width = 160,
                    HeaderCell = { Tag = true }
                });
                dataGridView.Columns.Add(new DataGridViewTextBoxColumn
                {
                    DataPropertyName = "ToProvince",
                    HeaderText = "省份",
                    Tag = true,
                    Width = 50,
                    HeaderCell = { Tag = true }
                });
                dataGridView.Columns.Add(new DataGridViewTextBoxColumn
                {
                    DataPropertyName = "BranchName",
                    HeaderText = "网点信息",
                    Width = 100,
                    HeaderCell = { Tag = true }
                });
                dataGridView.Columns.Add(new DataGridViewTextBoxColumn
                {
                    DataPropertyName = "ProductInfo",
                    HeaderText = "产品信息",
                    Width = 150,
                    HeaderCell = { Tag = true }
                });
                dataGridView.Columns.Add(new DataGridViewTextBoxColumn
                {
                    DataPropertyName = "Weight",
                    HeaderText = "实际重量(kg)",
                    Width = 40,
                    HeaderCell = { Tag = true }
                });
                dataGridView.Columns.Add(new DataGridViewTextBoxColumn
                {
                    DataPropertyName = "ChargeableWeight",
                    HeaderText = "计费重量(kg)",
                    Width = 40,
                    HeaderCell = { Tag = true }
                });
                dataGridView.Columns.Add(new DataGridViewTextBoxColumn
                {
                    DataPropertyName = "ChargeableAmount",
                    HeaderText = "账单金额",
                    Width = 40,
                    HeaderCell = { Tag = true }
                });

                // 绑定数据（保持原始方式）
                dataGridView.DataSource = similarProducts;


                // 绑定双击列头排序事件
                dataGridView.ColumnHeaderMouseDoubleClick += (sender, e) =>
                {
                    var grid = (DataGridView)sender;
                    var list = (List<ExpressInfo>)grid.DataSource;
                    var columnName = grid.Columns[e.ColumnIndex].DataPropertyName;
                    var isAscending = (bool)grid.Columns[e.ColumnIndex].HeaderCell.Tag;


                    switch (columnName)
                    {
                        case "CreateTime":

                            list.Sort((x, y) =>
                            {
                                var xTime = x.CreateTime ?? DateTime.MinValue;
                                var yTime = y.CreateTime ?? DateTime.MinValue;
                                return isAscending ? xTime.CompareTo(yTime) : yTime.CompareTo(xTime);
                            });


                            break;
                        case "ExpressNumId":
                            list.Sort((x, y) =>
                                isAscending
                                    ? string.Compare(x.ExpressNumId, y.ExpressNumId, StringComparison.Ordinal)
                                    : -string.Compare(x.ExpressNumId, y.ExpressNumId, StringComparison.Ordinal));
                            break;
                        case "ToProvince":
                            list.Sort((x, y) =>
                                isAscending
                                    ? string.Compare(x.ToProvince, y.ToProvince, StringComparison.Ordinal)
                                    : -string.Compare(x.ToProvince, y.ToProvince, StringComparison.Ordinal));
                            break;
                        case "BranchName":
                            list.Sort((x, y) =>
                                isAscending
                                    ? string.Compare(x.BranchName, y.BranchName, StringComparison.Ordinal)
                                    : -string.Compare(x.BranchName, y.BranchName, StringComparison.Ordinal));
                            break;
                        case "ProductInfo":
                            list.Sort((x, y) =>
                                isAscending
                                    ? string.Compare(x.ProductInfo, y.ProductInfo, StringComparison.Ordinal)
                                    : -string.Compare(x.ProductInfo, y.ProductInfo, StringComparison.Ordinal));
                            break;
                        case "Weight":
                            list.Sort((x, y) =>
                                isAscending ? x.Weight.CompareTo(y.Weight) : y.Weight.CompareTo(x.Weight));
                            break;
                        case "ChargeableWeight":
                            list.Sort((x, y) =>
                                isAscending
                                    ? x.ChargeableWeight.CompareTo(y.ChargeableWeight)
                                    : y.ChargeableWeight.CompareTo(x.ChargeableWeight));
                            break;
                        case "ChargeableAmount":
                            list.Sort((x, y) =>
                                isAscending
                                    ? x.ChargeableAmount.CompareTo(y.ChargeableAmount)
                                    : y.ChargeableAmount.CompareTo(x.ChargeableAmount));
                            break;
                    }

                    grid.Columns[e.ColumnIndex].HeaderCell.Tag = !isAscending; // 更新排序顺序状态
                    grid.DataSource = null;
                    grid.DataSource = list;
                    grid.Refresh(); // 强制刷新DataGridView显示
                };


                // 格式化显示（优化后的判断逻辑）
                dataGridView.CellFormatting += (s, e) =>
                {
                    if (e.Value == null || e.RowIndex < 0) return;

                    switch (dataGridView.Columns[e.ColumnIndex].DataPropertyName)
                    {
                        case "CreateTime" when e.Value is DateTime:
                            e.Value = ((DateTime)e.Value).ToString("yyyy-MM-dd");
                            e.FormattingApplied = true;
                            break;

                        case "Weight":
                        case "ChargeableWeight" when e.Value is decimal:
                            e.Value = $"{e.Value:0.##} kg";
                            e.FormattingApplied = true;
                            break;

                        case "ChargeableAmount" when e.Value is decimal:
                            e.Value = $"{e.Value:C2}";
                            e.FormattingApplied = true;
                            break;
                    }
                };
            }
            catch (Exception ex)
            {
                // 保持原始错误处理风格
                dataGridView.DataSource = null;
                dataGridView.Rows.Clear();
                dataGridView.Rows.Add(new DataGridViewRow
                {
                    Cells = { new DataGridViewTextBoxCell { Value = $"加载失败: {ex.Message}" } }
                });
            }
        }

        // 辅助方法：添加详情行
        private void AddDetailRow(TableLayoutPanel panel, string label, string value)
        {
            var lbl = new Label
            {
                Text = label,
                TextAlign = ContentAlignment.MiddleRight,
                Font = new Font(panel.Font, FontStyle.Bold),
                Dock = DockStyle.Fill
            };

            var txt = new TextBox
            {
                Text = value,
                BorderStyle = BorderStyle.None,
                ReadOnly = true,
                BackColor = SystemColors.Control,
                Dock = DockStyle.Fill,
                Margin = new Padding(0)
            };

            panel.Controls.Add(lbl);
            panel.Controls.Add(txt);
        }

        #endregion


        private void BtnQuery_Click(object sender, EventArgs e)
        {
            using (var form = new BatchAddTestDataForm(_db))
            {
                if (form.ShowDialog() == DialogResult.OK)
                    // 添加完成后刷新数据
                    RefreshData();
            }
        }

        private async void button1_Click(object sender, EventArgs e)
        {
            using (var openFileDialog = new OpenFileDialog())
            {
                openFileDialog.Filter = "Excel文件|*.xlsx;*.xls";
                if (openFileDialog.ShowDialog() == DialogResult.OK)
                {
                    ProgressForm progressForm = null;
                    CancellationTokenSource cts = null;

                    try
                    {
                        progressForm = new ProgressForm();
                        progressForm.ResetCancellation(); // 重置取消状态
                        cts = new CancellationTokenSource();

                        // 设置取消回调 - 使用强引用避免GC回收
                        Action cancellationHandler = () =>
                        {
                            if (!cts.IsCancellationRequested)
                            {
                                Console.WriteLine("用户请求取消操作");
                                cts.Cancel();
                            }
                        };
                        progressForm.CancellationRequested += cancellationHandler;

                        progressForm.Show(this);

                        var importService = new ExcelImportService(_db);

                        importService.ProgressChanged += (processed, total, msg) =>
                        {
                            if (progressForm.IsCancellationRequested) return;

                            var percent = total > 0 ? (int)((double)processed / total * 100) : 0;
                            progressForm.UpdateProgress(percent, $"{msg} ({processed}/{total})");
                        };

                        // 开始导入任务
                        var importTask = Task.Run(() =>
                            importService.ImportFromExcel(openFileDialog.FileName, true, cts.Token)); //

                        // 添加取消监控
                        var cancellationTask = Task.Delay(Timeout.Infinite, cts.Token);
                        var completedTask = await Task.WhenAny(importTask, cancellationTask);

                        if (completedTask == cancellationTask)
                        {
                            Console.WriteLine("取消操作已生效");
                            throw new OperationCanceledException(cts.Token);
                        }

                        var result = await importTask;

                        if (result.Success)
                        {
                            progressForm.Complete("导入成功完成");
                            MessageBox.Show(result.Message, "成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            if (result.Added > 0 || result.Updated > 0) RefreshData();
                        }
                        else
                        {
                            progressForm.Complete(result.Message);
                            MessageBox.Show(result.Message, "完成", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        }
                    }
                    catch (OperationCanceledException)
                    {
                        Console.WriteLine("捕获到取消异常");
                        progressForm?.Complete("导入已取消");
                        RefreshData();
                        MessageBox.Show("操作已被用户取消", "取消", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"捕获到其他异常: {ex}");
                        progressForm?.Complete($"导入失败: {ex.Message}");
                        MessageBox.Show($"发生错误: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                    finally
                    {
                        if (progressForm != null && !progressForm.IsDisposed)
                        {
                            await Task.Delay(1000);
                            progressForm.Close();
                            progressForm.Dispose();
                        }

                        cts?.Dispose();
                    }
                }
            }
        }

        private void button2_Click(object sender, EventArgs e)
        {
            var ret = _db.DeleteAllExpressInfos();
            MessageBox.Show("成功删除信息" + ret);
            RefreshData();
        }
    }
}