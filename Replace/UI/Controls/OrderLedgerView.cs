using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using ExpressTools.UI.Dialogs;
using Timer = System.Threading.Timer;

namespace ExpressTools.UI.Controls
{
    public sealed class QuoteRequestEventArgs : EventArgs
    {
        public string Company { get; init; }
        public string Province { get; init; }
        public string City { get; init; }
        public decimal Weight { get; init; }
        public DateTime? Date { get; init; }
    }

    [DesignerCategory("Code")]
    public sealed class OrderLedgerView : UserControl
    {
        private const float StandardDpi = 96f;

        private ExpressDatabase _db;
        private readonly BindingSource _bindingSource = new();
        private Timer _filterDebounceTimer;
        private CancellationTokenSource _queryCts;

        private string _currentSortColumn = "CreateTime";
        private bool _sortAscending;
        private bool _initialized;
        private bool _isBranchRole;

        private static readonly HashSet<string> ValidSortColumns = typeof(ExpressInfo)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Select(p => p.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        // 筛选控件
        private TextBox _txtTracking;
        private TextBox _txtDelivery;
        private CheckBox _chkMonth;
        private MonthOnlyDateTimePicker _dtpMonth;
        private CheckBox _chkWeight;
        private CheckBox _chkAmount;
        private Button _btnResetFilter;

        // 工具栏控件
        private Button _btnImport;
        private Button _btnRefresh;
        private Button _btnSendToQuote;
        private Button _btnMaintenance;
        private ContextMenuStrip _maintenanceMenu;
        private ToolTip _toolTip;
        private Label _lblHitCount;
        private Panel _statsStrip;
        private Label _lblStatsSummary;

        // 表格与详情
        private DataGridView _gridOrders;
        private ContextMenuStrip _rowContextMenu;
        private PaginationControl _pagination;
        private TabControl _detailTabs;
        private SplitContainer _splitContainer;

        public event EventHandler<QuoteRequestEventArgs> QuoteRequested;
        public event Action DataChanged;
        public event Action<string> StatusReported;

        public OrderLedgerView(ExpressDatabase db)
        {
            _db = db;
            BackColor = UiTheme.PageBg;
            Font = UiTheme.FontBody;
            BuildLayout();
            SetupMenus();
            SetupDataGridView();
            SetupDragAndDrop();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _filterDebounceTimer?.Dispose();
                _filterDebounceTimer = null;
                _queryCts?.Cancel();
                _queryCts?.Dispose();
                _queryCts = null;
                _toolTip?.Dispose();
                _toolTip = null;
                _maintenanceMenu?.Dispose();
                _rowContextMenu?.Dispose();
                _bindingSource.Dispose();
            }
            base.Dispose(disposing);
        }

        public void SetDatabase(ExpressDatabase db)
        {
            _db = db;
            _initialized = false;
        }

        public async Task EnsureLoadedAsync()
        {
            if (_initialized) return;
            _initialized = true;
            await RefreshDataAsync();
        }

        public async Task RefreshDataAsync()
        {
            if (IsDisposed || _db == null) return;
            await LoadPageDataAsync();
        }

        private void BuildLayout()
        {
            var root = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(16, 12, 16, 12),
                BackColor = UiTheme.PageBg
            };

            // 1. 筛选卡片（固定 DPI 高度，彻底杜绝 AutoSize 撑出大片空白）
            var filterCard = UiTheme.CreateCardPanel(new Padding(12, 8, 12, 8));
            filterCard.Dock = DockStyle.Top;
            UiTheme.ApplyDpiHeight(filterCard, 92);

            var filterGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 6,
                RowCount = 2,
                BackColor = Color.Transparent
            };
            filterGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 84));
            filterGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36));
            filterGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 84));
            filterGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
            filterGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 214));
            filterGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92));
            filterGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            filterGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 50));

            var lblTrack = new Label
            {
                Text = "省/市/公司\r\n发件人：",
                Font = UiTheme.FontBodyBold,
                ForeColor = UiTheme.TextBody,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            };
            _txtTracking = new TextBox
            {
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 2, 12, 2),
                PlaceholderText = "每行一个关键词（如：广东、中通）"
            };
            UiTheme.StyleTextBox(_txtTracking);
            _txtTracking.TextChanged += OnFilterChanged;

            var lblDeliv = new Label
            {
                Text = "单号/商品\r\n关键词：",
                Font = UiTheme.FontBodyBold,
                ForeColor = UiTheme.TextBody,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            };
            _txtDelivery = new TextBox
            {
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 2, 12, 2),
                PlaceholderText = "支持多行粘贴运单号或商品名称批量筛选"
            };
            UiTheme.StyleTextBox(_txtDelivery);
            _txtDelivery.TextChanged += OnFilterChanged;

            var monthPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0, 5, 0, 0)
            };
            _chkMonth = new CheckBox
            {
                Text = "按月份",
                AutoSize = true,
                Font = UiTheme.FontBody,
                ForeColor = UiTheme.TextBody,
                Margin = new Padding(0, 3, 6, 0),
                Cursor = Cursors.Hand
            };
            _chkMonth.CheckedChanged += OnFilterChanged;
            _dtpMonth = new MonthOnlyDateTimePicker
            {
                Width = 96,
                Enabled = false,
                Font = UiTheme.FontBody
            };
            _dtpMonth.ValueChanged += OnFilterChanged;
            monthPanel.Controls.Add(_chkMonth);
            monthPanel.Controls.Add(_dtpMonth);

            var checkPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0, 5, 0, 0)
            };
            _chkWeight = new CheckBox
            {
                Text = "重量 > 0",
                AutoSize = true,
                Font = UiTheme.FontBody,
                ForeColor = UiTheme.TextBody,
                Margin = new Padding(0, 3, 12, 0),
                Cursor = Cursors.Hand
            };
            _chkWeight.CheckedChanged += OnFilterChanged;
            _chkAmount = new CheckBox
            {
                Text = "金额 > 0",
                AutoSize = true,
                Font = UiTheme.FontBody,
                ForeColor = UiTheme.TextBody,
                Margin = new Padding(0, 3, 0, 0),
                Cursor = Cursors.Hand
            };
            _chkAmount.CheckedChanged += OnFilterChanged;
            checkPanel.Controls.Add(_chkWeight);
            checkPanel.Controls.Add(_chkAmount);

            _btnResetFilter = new Button
            {
                Text = "重置筛选",
                Dock = DockStyle.Fill,
                Margin = new Padding(4, 14, 0, 14)
            };
            UiTheme.StyleSecondaryButton(_btnResetFilter, 0);
            _btnResetFilter.Click += BtnResetFilter_Click;

            filterGrid.Controls.Add(lblTrack, 0, 0);
            filterGrid.SetRowSpan(lblTrack, 2);
            filterGrid.Controls.Add(_txtTracking, 1, 0);
            filterGrid.SetRowSpan(_txtTracking, 2);
            filterGrid.Controls.Add(lblDeliv, 2, 0);
            filterGrid.SetRowSpan(lblDeliv, 2);
            filterGrid.Controls.Add(_txtDelivery, 3, 0);
            filterGrid.SetRowSpan(_txtDelivery, 2);
            filterGrid.Controls.Add(monthPanel, 4, 0);
            filterGrid.Controls.Add(checkPanel, 4, 1);
            filterGrid.Controls.Add(_btnResetFilter, 5, 0);
            filterGrid.SetRowSpan(_btnResetFilter, 2);

            filterCard.Controls.Add(filterGrid);

            // 2. 操作工具栏（固定 DPI 高度）
            var toolbar = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                ColumnCount = 2,
                RowCount = 1
            };
            UiTheme.ApplyDpiHeight(toolbar, 42);
            toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220));
            toolbar.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var leftTools = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0, 2, 0, 0)
            };

            _toolTip = new ToolTip();
            _btnImport = new Button { Text = "智能导入订单/账单", Width = 154, Height = 32, Margin = new Padding(0, 0, 8, 0) };
            UiTheme.StylePrimaryButton(_btnImport, 32);
            _btnImport.Click += BtnImport_Click;
            _toolTip.SetToolTip(_btnImport, "支持 .xlsx / .xls / .csv；自动识别聚水潭、旺店通、淘宝、拼多多、抖音、京东及快递网点账单；支持多选或直接拖拽文件到列表导入");

            _btnRefresh = new Button { Text = "刷新", Width = 74, Height = 32, Margin = new Padding(0, 0, 8, 0) };
            UiTheme.StyleSecondaryButton(_btnRefresh, 32);
            _btnRefresh.Click += async (_, _) => await RefreshDataAsync();

            _btnSendToQuote = new Button { Text = "带入运费试算", Width = 114, Height = 32, Margin = new Padding(0, 0, 8, 0) };
            UiTheme.StyleSuccessButton(_btnSendToQuote, 32);
            _btnSendToQuote.Click += (_, _) => SendSelectedOrderToQuote();

            _btnMaintenance = new Button { Text = "数据维护 ▾", Width = 104, Height = 32, Margin = new Padding(0, 0, 8, 0) };
            UiTheme.StyleSecondaryButton(_btnMaintenance, 32);
            _btnMaintenance.Click += (_, _) => _maintenanceMenu.Show(_btnMaintenance, new Point(0, _btnMaintenance.Height));

            var btnSkuLib = new Button { Text = "SKU 标准重", Width = 104, Height = 32, Margin = new Padding(0) };
            UiTheme.StyleSecondaryButton(btnSkuLib, 32);
            btnSkuLib.Click += (_, _) =>
            {
                using var dlg = new SkuWeightLibraryDialog(_db);
                dlg.ShowDialog(this);
            };
            _toolTip.SetToolTip(btnSkuLib, "管理商品标准重量档案（支持一键聚合历史中位数与人工锁定，对账时自动核查超重）");

            leftTools.Controls.Add(_btnImport);
            leftTools.Controls.Add(_btnRefresh);
            leftTools.Controls.Add(_btnSendToQuote);
            leftTools.Controls.Add(_btnMaintenance);
            leftTools.Controls.Add(btnSkuLib);

            _lblHitCount = new Label
            {
                Text = "当前筛选：0 条",
                Font = UiTheme.FontBody,
                ForeColor = UiTheme.TextMuted,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleRight
            };

            toolbar.Controls.Add(leftTools, 0, 0);
            toolbar.Controls.Add(_lblHitCount, 1, 0);

            // 3. 主内容区（上下分栏）
            _splitContainer = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Horizontal,
                SplitterWidth = 8,
                BackColor = UiTheme.PageBg
            };
            bool splitInitialized = false;
            void ConfigureSplitSizes()
            {
                if (splitInitialized || _splitContainer.Height < 340) return;
                splitInitialized = true;
                _splitContainer.Panel1MinSize = 180;
                _splitContainer.Panel2MinSize = 120;
                int desired = (int)(_splitContainer.Height * 0.62);
                _splitContainer.SplitterDistance = Math.Max(
                    _splitContainer.Panel1MinSize,
                    Math.Min(desired, _splitContainer.Height - _splitContainer.Panel2MinSize - _splitContainer.SplitterWidth));
            }
            _splitContainer.HandleCreated += (_, _) => ConfigureSplitSizes();
            _splitContainer.Resize += (_, _) => ConfigureSplitSizes();

            var gridCard = UiTheme.CreateCardPanel(new Padding(1, 1, 1, 1));
            gridCard.Dock = DockStyle.Fill;

            _gridOrders = new DataGridView { Dock = DockStyle.Fill };
            _pagination = new PaginationControl { Dock = DockStyle.Bottom, Height = 36 };
            _pagination.PageChanged += async _ => await LoadPageDataAsync();
            _pagination.PageSizeChanged += async _ => await LoadPageDataAsync();

            gridCard.Controls.Add(_gridOrders);
            gridCard.Controls.Add(_pagination);
            _splitContainer.Panel1.Controls.Add(gridCard);

            var detailCard = UiTheme.CreateCardPanel(new Padding(6, 4, 6, 4));
            detailCard.Dock = DockStyle.Fill;
            _detailTabs = new TabControl
            {
                Dock = DockStyle.Fill,
                DrawMode = TabDrawMode.OwnerDrawFixed,
                Font = UiTheme.FontBody,
                Padding = new Point(18, 4)
            };
            _detailTabs.DrawItem += DetailTabs_DrawItem;
            _detailTabs.MouseDown += DetailTabs_MouseDown;

            var emptyHint = new Label
            {
                Text = "双击上方任意单号，或右键选择「查看详情与相似品分析」，即可在此查看历史相似品与低密度重量分析。",
                Font = UiTheme.FontBody,
                ForeColor = UiTheme.TextMuted,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Name = "lblEmptyDetailHint"
            };
            detailCard.Controls.Add(_detailTabs);
            detailCard.Controls.Add(emptyHint);
            _detailTabs.Visible = false;
            _splitContainer.Panel2.Controls.Add(detailCard);

            var spacer1 = new Panel { Dock = DockStyle.Top, Height = 8, BackColor = UiTheme.PageBg };
            var spacer2 = new Panel { Dock = DockStyle.Top, Height = 6, BackColor = UiTheme.PageBg };
            var spacer3 = new Panel { Dock = DockStyle.Top, Height = 6, BackColor = UiTheme.PageBg };

            // 当前筛选数据分析条（固定 DPI 高度，实时展示账单总额/核对总额/潜在差价/均重）
            _statsStrip = new Panel
            {
                Dock = DockStyle.Top,
                BackColor = UiTheme.InfoBg
            };
            UiTheme.ApplyDpiHeight(_statsStrip, 30);
            var statsAccent = new Panel { Dock = DockStyle.Left, Width = 4, BackColor = UiTheme.Info };
            _lblStatsSummary = new Label
            {
                Dock = DockStyle.Fill,
                Font = UiTheme.FontSmall,
                ForeColor = Color.FromArgb(12, 74, 110),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(10, 0, 10, 0),
                Text = "数据分析：正在等待加载..."
            };
            _statsStrip.Controls.Add(_lblStatsSummary);
            _statsStrip.Controls.Add(statsAccent);

            root.Controls.Add(_splitContainer);
            root.Controls.Add(spacer3);
            root.Controls.Add(_statsStrip);
            root.Controls.Add(spacer2);
            root.Controls.Add(toolbar);
            root.Controls.Add(spacer1);
            root.Controls.Add(filterCard);
            Controls.Add(root);
        }

        private void SetupMenus()
        {
            _maintenanceMenu = new ContextMenuStrip { Font = UiTheme.FontBody };
            _maintenanceMenu.Items.Add("清理空格与重量单位 (克 → 千克)", null, BtnNormalizeWeights_Click);
            _maintenanceMenu.Items.Add("清零所有账单金额与重量", null, BtnClearBillWeights_Click);
            _maintenanceMenu.Items.Add(new ToolStripSeparator());
            _maintenanceMenu.Items.Add("批量生成虚拟测试数据...", null, BtnAddTestData_Click);
            _maintenanceMenu.Items.Add(new ToolStripSeparator());
            var clearAllItem = _maintenanceMenu.Items.Add("清空全部单号记录", null, BtnDeleteAll_Click);
            clearAllItem.ForeColor = UiTheme.Danger;

            _rowContextMenu = new ContextMenuStrip { Font = UiTheme.FontBody };
            _rowContextMenu.Items.Add("带入运费试算", null, (_, _) => SendSelectedOrderToQuote());
            _rowContextMenu.Items.Add("查看详情与相似品分析", null, (_, _) => OpenSelectedOrderDetail());
            _rowContextMenu.Items.Add(new ToolStripSeparator());
            _rowContextMenu.Items.Add("复制快递单号", null, (_, _) => CopySelectedOrderId());
            _rowContextMenu.Items.Add("复制选中单元格", null, (_, _) => CopySelectedCells());
            _rowContextMenu.Items.Add(new ToolStripSeparator());
            var deleteItem = _rowContextMenu.Items.Add("删除此单号记录", null, BtnDeleteSelected_Click);
            deleteItem.ForeColor = UiTheme.Danger;
        }

        private void SetupDataGridView()
        {
            UiTheme.StyleModernGrid(_gridOrders, 30);
            _gridOrders.AutoGenerateColumns = false;
            _gridOrders.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
            _gridOrders.ScrollBars = ScrollBars.Both;
            _gridOrders.DataSource = _bindingSource;
            _gridOrders.ContextMenuStrip = _rowContextMenu;

            _gridOrders.CellDoubleClick += GridOrders_CellDoubleClick;
            _gridOrders.ColumnHeaderMouseDoubleClick += GridOrders_ColumnHeaderMouseDoubleClick;
            _gridOrders.CellMouseDown += GridOrders_CellMouseDown;

            _gridOrders.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "RowNumber",
                HeaderText = "序号",
                Width = 54,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
                SortMode = DataGridViewColumnSortMode.NotSortable,
                DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleCenter }
            });

            var columns = new[]
            {
                new { Name = "CreateTime", Header = "发货时间", Width = 136, Format = "yyyy-MM-dd HH:mm" },
                new { Name = "ExpressNumId", Header = "快递单号", Width = 165, Format = "" },
                new { Name = "ExpressCompany", Header = "快递公司", Width = 92, Format = "" },
                new { Name = "From", Header = "发件人", Width = 86, Format = "" },
                new { Name = "ToProvince", Header = "省份", Width = 70, Format = "" },
                new { Name = "ToCity", Header = "市", Width = 74, Format = "" },
                new { Name = "ProductInfo", Header = "产品信息", Width = 190, Format = "" },
                new { Name = "OrderStatus", Header = "订单状态", Width = 78, Format = "" },
                new { Name = "Status", Header = "物流状态", Width = 78, Format = "" },
                new { Name = "DeliveryTime", Header = "送达时间", Width = 136, Format = "yyyy-MM-dd HH:mm" },
                new { Name = "Weight", Header = "系统重(kg)", Width = 88, Format = "N2" },
                new { Name = "CalculatedFee", Header = "核对金额", Width = 84, Format = "N2" },
                new { Name = "ChargeableWeight", Header = "账单重(kg)", Width = 88, Format = "N2" },
                new { Name = "ChargeableAmount", Header = "账单金额", Width = 84, Format = "N2" }
            };

            foreach (var col in columns)
            {
                if (!ValidSortColumns.Contains(col.Name))
                    continue;

                var column = new DataGridViewTextBoxColumn
                {
                    Name = col.Name,
                    DataPropertyName = col.Name,
                    HeaderText = col.Header,
                    Width = col.Width,
                    SortMode = DataGridViewColumnSortMode.Automatic,
                    DefaultCellStyle = new DataGridViewCellStyle()
                };

                if (!string.IsNullOrEmpty(col.Format))
                {
                    column.DefaultCellStyle.Format = col.Format;
                    if (col.Format.StartsWith("N"))
                        column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                }

                _gridOrders.Columns.Add(column);
            }

            _gridOrders.RowsAdded += (_, e) =>
            {
                int pageOffset = Math.Max(0, (_pagination.CurrentPage - 1) * _pagination.PageSize);
                for (var i = e.RowIndex; i < e.RowIndex + e.RowCount; i++)
                    _gridOrders.Rows[i].Cells["RowNumber"].Value = pageOffset + i + 1;
            };
        }

        private void GridOrders_CellMouseDown(object sender, DataGridViewCellMouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right && e.RowIndex >= 0 && e.ColumnIndex >= 0)
            {
                if (!_gridOrders.Rows[e.RowIndex].Cells[e.ColumnIndex].Selected)
                {
                    _gridOrders.ClearSelection();
                    _gridOrders.Rows[e.RowIndex].Cells[e.ColumnIndex].Selected = true;
                    _gridOrders.CurrentCell = _gridOrders.Rows[e.RowIndex].Cells[e.ColumnIndex];
                }
            }
        }

        private void OnFilterChanged(object sender, EventArgs e)
        {
            _dtpMonth.Enabled = _chkMonth.Checked;
            _filterDebounceTimer?.Dispose();
            _filterDebounceTimer = new Timer(_ =>
            {
                if (IsDisposed || !IsHandleCreated) return;
                BeginInvoke(new Action(async () =>
                {
                    if (!IsDisposed) await LoadPageDataAsync(resetToFirstPage: true);
                }));
            }, null, 380, Timeout.Infinite);
        }

        private void BtnResetFilter_Click(object sender, EventArgs e)
        {
            _txtTracking.Clear();
            _txtDelivery.Clear();
            _chkMonth.Checked = false;
            _chkWeight.Checked = false;
            _chkAmount.Checked = false;
        }

        private ExpressQueryFilter BuildFilter()
        {
            var filter = new ExpressQueryFilter
            {
                TrackingKeywords = ParseKeywords(_txtTracking.Text),
                DeliveryKeywords = ParseKeywords(_txtDelivery.Text),
                OnlyPositiveChargeableWeight = _chkWeight.Checked,
                OnlyPositiveChargeableAmount = _chkAmount.Checked
            };

            if (_chkMonth.Checked)
            {
                var selected = _dtpMonth.Value;
                var start = new DateTime(selected.Year, selected.Month, 1);
                filter.StartTime = start;
                filter.EndTimeExclusive = start.AddMonths(1);
            }

            return filter;
        }

        private static string[] ParseKeywords(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return Array.Empty<string>();

            return text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(line => line.Trim())
                .Where(line => !string.IsNullOrEmpty(line))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }

        private async Task LoadPageDataAsync(bool resetToFirstPage = false)
        {
            if (IsDisposed || _db == null) return;

            _queryCts?.Cancel();
            _queryCts?.Dispose();
            var cts = new CancellationTokenSource();
            _queryCts = cts;
            var token = cts.Token;

            try
            {
                var filter = BuildFilter();
                var stats = await _db.GetFilterStatsAsync(filter, token);
                if (token.IsCancellationRequested || IsDisposed) return;

                var totalRecords = stats.TotalCount;
                _pagination.SetPagingInfo(totalRecords, keepCurrentPage: !resetToFirstPage);
                _lblHitCount.Text = $"当前筛选：{totalRecords:N0} 条";

                if (_lblStatsSummary != null)
                {
                    if (totalRecords == 0)
                    {
                        _lblStatsSummary.Text = "数据分析：当前筛选下暂无记录";
                    }
                    else
                    {
                        var diffHint = stats.TotalCalculatedFee > 0
                            ? $"  |  差额(账单-核对)：{stats.PotentialDiff:+0.00;-0.00;0.00} 元"
                            : "  |  提示：执行批量核对后自动回写核对金额并显示差额";
                        _lblStatsSummary.Text =
                            $"数据分析（全量筛选）：共 {totalRecords:N0} 票  |  账单总额：{stats.TotalBillAmount:N2} 元  |  核对总额：{stats.TotalCalculatedFee:N2} 元  |  均计费重：{stats.AvgChargeableWeight:0.00} kg{diffHint}";
                    }
                }

                int pageToLoad = Math.Max(1, _pagination.CurrentPage);
                var data = await _db.GetSortedPagedExpressInfosAsync(
                    pageToLoad,
                    _pagination.PageSize,
                    _currentSortColumn,
                    _sortAscending,
                    filter,
                    token);

                if (token.IsCancellationRequested || IsDisposed) return;

                _bindingSource.DataSource = null;
                _bindingSource.DataSource = data;
            }
            catch (OperationCanceledException)
            {
                // 被新查询取代
            }
            catch (Exception ex)
            {
                if (!IsDisposed && !token.IsCancellationRequested)
                    MessageBox.Show($"加载台账数据失败：{ex.Message}", "查询错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void GridOrders_ColumnHeaderMouseDoubleClick(object sender, DataGridViewCellMouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left || e.ColumnIndex < 0) return;

            var column = _gridOrders.Columns[e.ColumnIndex];
            if (column.Name == "RowNumber" || string.IsNullOrEmpty(column.DataPropertyName))
                return;

            var newAscending = _currentSortColumn != column.Name || !_sortAscending;
            _currentSortColumn = column.Name;
            _sortAscending = newAscending;

            await LoadPageDataAsync();
            foreach (DataGridViewColumn col in _gridOrders.Columns)
                col.HeaderCell.SortGlyphDirection = SortOrder.None;
            column.HeaderCell.SortGlyphDirection = newAscending ? SortOrder.Ascending : SortOrder.Descending;
        }

        private ExpressInfo GetSelectedOrder()
        {
            if (_gridOrders.CurrentRow?.DataBoundItem is ExpressInfo info)
                return info;
            return null;
        }

        public void ApplyRole(AppUsageRole role)
        {
            _isBranchRole = role == AppUsageRole.BranchBilling;
            if (_btnSendToQuote != null)
                _btnSendToQuote.Text = _isBranchRole ? "带入客户算价" : "带入运费试算";
        }

        /// <summary>
        /// 供对账中心等外部模块按快递单号一键定位到台账记录
        /// </summary>
        public async Task FilterByTrackingIdAsync(string trackingId)
        {
            if (string.IsNullOrWhiteSpace(trackingId)) return;
            _initialized = true;
            _txtTracking.Clear();
            _chkMonth.Checked = false;
            _chkWeight.Checked = false;
            _chkAmount.Checked = false;
            _txtDelivery.Text = trackingId.Trim();
            _filterDebounceTimer?.Dispose();
            await LoadPageDataAsync(resetToFirstPage: true);
        }

        private void SendSelectedOrderToQuote()
        {
            var info = GetSelectedOrder();
            if (info == null)
            {
                MessageBox.Show("请先在表格中选择一条单号记录。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            decimal weight = info.ChargeableWeight > 0
                ? info.ChargeableWeight
                : (info.VolumetricWeight > 0 ? info.VolumetricWeight : info.Weight);
            if (weight > 100m) weight /= 1000m;
            if (weight <= 0) weight = 1m;

            var targetObj = _isBranchRole
                ? (!string.IsNullOrWhiteSpace(info.From) ? info.From : info.BranchName)
                : (!string.IsNullOrWhiteSpace(info.BranchName) ? info.BranchName : info.ExpressCompany);

            QuoteRequested?.Invoke(this, new QuoteRequestEventArgs
            {
                Company = targetObj,
                Province = info.ToProvince,
                City = info.ToCity,
                Weight = weight,
                Date = info.CreateTime
            });
        }

        private void OpenSelectedOrderDetail()
        {
            var info = GetSelectedOrder();
            if (info == null) return;
            OpenOrderDetail(info.ExpressNumId);
        }

        private void GridOrders_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= _gridOrders.Rows.Count) return;
            var numVal = _gridOrders.Rows[e.RowIndex].Cells["ExpressNumId"].Value?.ToString();
            if (!string.IsNullOrEmpty(numVal))
                OpenOrderDetail(numVal);
        }

        private void OpenOrderDetail(string orderId)
        {
            foreach (TabPage existingTab in _detailTabs.TabPages)
            {
                if (existingTab.Text.Trim() == orderId)
                {
                    _detailTabs.SelectedTab = existingTab;
                    return;
                }
            }

            var info = _db.GetExpressInfo(orderId);
            if (info == null)
            {
                MessageBox.Show("未找到指定的快递信息。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var container = new Panel { Dock = DockStyle.Fill, BackColor = UiTheme.CardBg };
            var tabs = new TabControl { Dock = DockStyle.Fill, Font = UiTheme.FontBody };
            tabs.TabPages.Add(new TabPage("相似品与低密度分析"));
            tabs.TabPages.Add(new TabPage("基本信息"));
            tabs.TabPages.Add(new TabPage("扩展信息"));

            // 相似品分析 Tab
            var similarLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
            similarLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
            similarLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var txtMsg = new TextBox
            {
                Text = $"产品：{info.ProductInfo}   正在分析历史同品低密度重量区间...",
                Multiline = true,
                ReadOnly = true,
                Dock = DockStyle.Fill,
                BackColor = UiTheme.SubtleBg,
                BorderStyle = BorderStyle.FixedSingle,
                ScrollBars = ScrollBars.Vertical,
                Margin = new Padding(4)
            };
            _ = Task.Run(() =>
            {
                _db.GetLowDenseWeightZone(info, out var lowMsg);
                return lowMsg;
            }).ContinueWith(t =>
            {
                if (txtMsg.IsDisposed || IsDisposed || !IsHandleCreated) return;
                BeginInvoke(new Action(() =>
                {
                    if (!txtMsg.IsDisposed)
                    {
                        var text = t.IsFaulted
                            ? $"低密度分析失败：{t.Exception?.GetBaseException().Message}"
                            : t.Result;
                        txtMsg.Text = $"产品：{info.ProductInfo}   提示：[为0可能缺少网点或历史同品账单]\r\n{text}";
                    }
                }));
            });

            var similarGrid = new DataGridView { Dock = DockStyle.Fill, AutoGenerateColumns = false };
            UiTheme.StyleModernGrid(similarGrid, 28);
            similarGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            similarGrid.Columns.AddRange(
                new DataGridViewTextBoxColumn { HeaderText = "日期", DataPropertyName = "CreateTime", Width = 92 },
                new DataGridViewTextBoxColumn { HeaderText = "快递单号", DataPropertyName = "ExpressNumId", Width = 128 },
                new DataGridViewTextBoxColumn { HeaderText = "快递公司", DataPropertyName = "ExpressCompany", Width = 80 },
                new DataGridViewTextBoxColumn { HeaderText = "省份", DataPropertyName = "ToProvince", Width = 62 },
                new DataGridViewTextBoxColumn { HeaderText = "城市", DataPropertyName = "ToCity", Width = 62 },
                new DataGridViewTextBoxColumn { HeaderText = "长宽高", DataPropertyName = "Lengthwidthandheight", Width = 72 },
                new DataGridViewTextBoxColumn { HeaderText = "体积重", DataPropertyName = "VolumetricWeight", Width = 62 },
                new DataGridViewTextBoxColumn { HeaderText = "中心重", DataPropertyName = "CenterWeight", Width = 62 },
                new DataGridViewTextBoxColumn { HeaderText = "账单重", DataPropertyName = "ChargeableWeight", Width = 62 },
                new DataGridViewTextBoxColumn { HeaderText = "账单运费", DataPropertyName = "ChargeableAmount", Width = 66 },
                new DataGridViewTextBoxColumn { HeaderText = "内部重(kg)", DataPropertyName = "Weight", Width = 72 }
            );
            _ = LoadSimilarProductsAsync(info.ProductInfo, similarGrid);

            similarLayout.Controls.Add(txtMsg, 0, 0);
            similarLayout.Controls.Add(similarGrid, 0, 1);
            tabs.TabPages[0].Controls.Add(similarLayout);

            // 基本信息 Tab
            var basicTable = CreateInfoTable(10);
            AddInfoRow(basicTable, 0, "快递单号", info.ExpressNumId);
            AddInfoRow(basicTable, 1, "快递公司", info.ExpressCompany);
            AddInfoRow(basicTable, 2, "发件人/店铺", info.From);
            AddInfoRow(basicTable, 3, "产品信息", info.ProductInfo);
            AddInfoRow(basicTable, 4, "网点名称", info.BranchName);
            AddInfoRow(basicTable, 5, "实际重量", $"{info.Weight:0.##} kg");
            AddInfoRow(basicTable, 6, "体积重量", $"{info.VolumetricWeight:0.##} kg");
            AddInfoRow(basicTable, 7, "计费重量", $"{info.ChargeableWeight:0.##} kg");
            AddInfoRow(basicTable, 8, "运费金额", $"{info.ChargeableAmount:C2}");
            AddInfoRow(basicTable, 9, "核对金额", $"{info.CalculatedFee:C2}");
            tabs.TabPages[1].Controls.Add(basicTable);

            // 扩展信息 Tab
            var extTable = CreateInfoTable(8);
            AddInfoRow(extTable, 0, "收件省份", info.ToProvince);
            AddInfoRow(extTable, 1, "收件城市", info.ToCity);
            AddInfoRow(extTable, 2, "详细地址", info.ToAddress);
            AddInfoRow(extTable, 3, "物流状态", info.Status);
            AddInfoRow(extTable, 4, "订单状态", info.OrderStatus);
            AddInfoRow(extTable, 5, "创建时间", info.CreateTime?.ToString("yyyy-MM-dd HH:mm") ?? "");
            AddInfoRow(extTable, 6, "送达时间", info.DeliveryTime?.ToString("yyyy-MM-dd HH:mm") ?? "未送达");
            AddInfoRow(extTable, 7, "更新时间", info.UpdateTime.ToString("yyyy-MM-dd HH:mm"));
            tabs.TabPages[2].Controls.Add(extTable);

            // 底部按钮栏
            var btnBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 40,
                Padding = new Padding(6, 5, 6, 4),
                BackColor = UiTheme.SubtleBg
            };
            var btnQuote = new Button { Text = "带入运费试算", Width = 112, Height = 28, Margin = new Padding(0, 0, 8, 0) };
            UiTheme.StyleSuccessButton(btnQuote, 28);
            btnQuote.Click += (_, _) =>
            {
                decimal w = info.ChargeableWeight > 0 ? info.ChargeableWeight : (info.VolumetricWeight > 0 ? info.VolumetricWeight : info.Weight);
                if (w > 100m) w /= 1000m;
                QuoteRequested?.Invoke(this, new QuoteRequestEventArgs
                {
                    Company = !string.IsNullOrWhiteSpace(info.BranchName) ? info.BranchName : info.ExpressCompany,
                    Province = info.ToProvince,
                    City = info.ToCity,
                    Weight = w > 0 ? w : 1m,
                    Date = info.CreateTime
                });
            };

            var btnCopyId = new Button { Text = "复制单号", Width = 86, Height = 28, Margin = new Padding(0, 0, 8, 0) };
            UiTheme.StyleSecondaryButton(btnCopyId, 28);
            btnCopyId.Click += (_, _) => { if (!string.IsNullOrEmpty(info.ExpressNumId)) Clipboard.SetText(info.ExpressNumId); };

            var btnCopyProd = new Button { Text = "复制产品", Width = 86, Height = 28, Margin = new Padding(0, 0, 8, 0) };
            UiTheme.StyleSecondaryButton(btnCopyProd, 28);
            btnCopyProd.Click += (_, _) => { if (!string.IsNullOrEmpty(info.ProductInfo)) Clipboard.SetText(info.ProductInfo); };

            var btnCopySim = new Button { Text = "复制相似品", Width = 96, Height = 28, Margin = new Padding(0) };
            UiTheme.StyleSecondaryButton(btnCopySim, 28);
            btnCopySim.Click += (_, _) => CopyGridAllData(similarGrid);

            btnBar.Controls.AddRange(new Control[] { btnQuote, btnCopyId, btnCopyProd, btnCopySim });

            container.Controls.Add(tabs);
            container.Controls.Add(btnBar);

            var page = new TabPage(orderId + "      ");
            page.Controls.Add(container);
            _detailTabs.TabPages.Add(page);
            _detailTabs.SelectedTab = page;
            UpdateDetailTabVisibility();
        }

        private void UpdateDetailTabVisibility()
        {
            bool hasTabs = _detailTabs.TabPages.Count > 0;
            _detailTabs.Visible = hasTabs;
            var hint = _splitContainer.Panel2.Controls.Find("lblEmptyDetailHint", true).FirstOrDefault();
            if (hint != null) hint.Visible = !hasTabs;
        }

        private static TableLayoutPanel CreateInfoTable(int rowCount)
        {
            var table = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = rowCount,
                AutoScroll = true,
                Padding = new Padding(12, 8, 12, 8),
                BackColor = UiTheme.CardBg
            };
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 108));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            return table;
        }

        private static void AddInfoRow(TableLayoutPanel table, int row, string label, string value)
        {
            table.Controls.Add(new Label
            {
                Text = label,
                Font = UiTheme.FontBodyBold,
                ForeColor = UiTheme.TextMuted,
                AutoSize = true,
                Margin = new Padding(4, 6, 4, 6)
            }, 0, row);
            table.Controls.Add(new TextBox
            {
                Text = value ?? string.Empty,
                ReadOnly = true,
                BorderStyle = BorderStyle.None,
                BackColor = UiTheme.CardBg,
                ForeColor = UiTheme.TextPrimary,
                Font = UiTheme.FontBody,
                Dock = DockStyle.Fill,
                Margin = new Padding(4, 6, 4, 6)
            }, 1, row);
        }

        private async Task LoadSimilarProductsAsync(string productInfo, DataGridView grid)
        {
            if (string.IsNullOrWhiteSpace(productInfo)) return;
            try
            {
                var list = await Task.Run(() => _db.GetByProductInfo(productInfo));
                if (grid.IsDisposed || IsDisposed) return;

                grid.CellFormatting += (_, e) =>
                {
                    if (e.Value == null || e.RowIndex < 0) return;
                    switch (grid.Columns[e.ColumnIndex].DataPropertyName)
                    {
                        case "CreateTime" when e.Value is DateTime dt:
                            e.Value = dt.ToString("yyyy-MM-dd");
                            e.FormattingApplied = true;
                            break;
                        case "Weight" or "ChargeableWeight" or "VolumetricWeight" or "CenterWeight" when e.Value is decimal dw:
                            var normW = dw > 100m ? dw / 1000m : dw;
                            e.Value = $"{normW:0.##} kg";
                            e.FormattingApplied = true;
                            break;
                        case "ChargeableAmount" when e.Value is decimal:
                            e.Value = $"{e.Value:C2}";
                            e.FormattingApplied = true;
                            break;
                    }
                };
                grid.DataSource = list;
            }
            catch
            {
                // 静默忽略已关闭详情页异常
            }
        }

        private void CopySelectedOrderId()
        {
            var info = GetSelectedOrder();
            if (!string.IsNullOrEmpty(info?.ExpressNumId))
            {
                Clipboard.SetText(info.ExpressNumId);
                StatusReported?.Invoke($"已复制单号：{info.ExpressNumId}");
            }
        }

        private void CopySelectedCells()
        {
            var sb = new StringBuilder();
            var rows = _gridOrders.SelectedCells.Cast<DataGridViewCell>()
                .Select(c => c.RowIndex)
                .Distinct()
                .OrderBy(i => i);

            foreach (var r in rows)
            {
                var vals = new List<string>();
                foreach (DataGridViewCell cell in _gridOrders.Rows[r].Cells)
                {
                    if (cell.Selected)
                        vals.Add(cell.Value?.ToString() ?? string.Empty);
                }
                if (vals.Count > 0)
                    sb.AppendLine(string.Join("\t", vals));
            }

            if (sb.Length > 0)
            {
                Clipboard.SetText(sb.ToString());
                StatusReported?.Invoke("已复制选中单元格到剪贴板");
            }
        }

        private static void CopyGridAllData(DataGridView grid)
        {
            var sb = new StringBuilder();
            foreach (DataGridViewColumn col in grid.Columns)
                sb.Append(col.HeaderText).Append('\t');
            sb.AppendLine();
            foreach (DataGridViewRow row in grid.Rows)
            {
                if (row.IsNewRow) continue;
                for (int i = 0; i < row.Cells.Count; i++)
                    sb.Append(row.Cells[i].Value).Append('\t');
                sb.AppendLine();
            }
            if (sb.Length > 0)
                Clipboard.SetText(sb.ToString());
        }

        #region 数据导入与维护操作

        private static readonly HashSet<string> SupportedImportExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".xlsx", ".xls", ".csv"
        };

        private void SetupDragAndDrop()
        {
            AllowDrop = true;
            DragEnter += OnImportDragEnter;
            DragDrop += OnImportDragDrop;

            if (_gridOrders != null)
            {
                _gridOrders.AllowDrop = true;
                _gridOrders.DragEnter += OnImportDragEnter;
                _gridOrders.DragDrop += OnImportDragDrop;
            }
        }

        private static void OnImportDragEnter(object sender, DragEventArgs e)
        {
            if (e.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                var files = e.Data.GetData(DataFormats.FileDrop) as string[];
                if (files != null && files.Any(f => SupportedImportExtensions.Contains(Path.GetExtension(f))))
                {
                    e.Effect = DragDropEffects.Copy;
                    return;
                }
            }
            e.Effect = DragDropEffects.None;
        }

        private async void OnImportDragDrop(object sender, DragEventArgs e)
        {
            if (e.Data?.GetData(DataFormats.FileDrop) is not string[] rawFiles)
                return;

            var validFiles = rawFiles
                .Where(f => File.Exists(f) && SupportedImportExtensions.Contains(Path.GetExtension(f)))
                .ToArray();

            if (validFiles.Length == 0)
            {
                MessageBox.Show(this, "未检测到支持的订单/账单文件（支持 .xlsx / .xls / .csv）。",
                    "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            await ImportFilesAsync(validFiles);
        }

        private async void BtnImport_Click(object sender, EventArgs e)
        {
            using var dialog = new OpenFileDialog
            {
                Title = "选择要导入的订单/账单文件（支持多选）",
                Filter = "订单/账单文件 (*.xlsx;*.xls;*.csv)|*.xlsx;*.xls;*.csv|Excel 工作簿 (*.xlsx;*.xls)|*.xlsx;*.xls|CSV 表格 (*.csv)|*.csv|所有文件 (*.*)|*.*",
                Multiselect = true
            };
            if (dialog.ShowDialog(this) != DialogResult.OK || dialog.FileNames.Length == 0)
                return;

            await ImportFilesAsync(dialog.FileNames);
        }

        private async Task ImportFilesAsync(string[] files)
        {
            if (files == null || files.Length == 0)
                return;

            var importService = new ExcelImportService(_db);

            // 单文件：先智能分析并弹出可视化预览与列映射确认窗
            if (files.Length == 1)
            {
                var filePath = files[0];
                StatusReported?.Invoke($"正在智能识别文件：{Path.GetFileName(filePath)}…");
                var analysis = await Task.Run(() => importService.AnalyzeFile(filePath));
                if (!string.IsNullOrEmpty(analysis.ErrorMessage))
                {
                    MessageBox.Show(this, analysis.ErrorMessage, "无法解析文件",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    StatusReported?.Invoke("就绪");
                    return;
                }

                using var previewDlg = new ImportPreviewDialog(analysis, importService);
                if (previewDlg.ShowDialog(this) != DialogResult.OK)
                {
                    StatusReported?.Invoke("已取消导入");
                    return;
                }

                await ExecuteWithProgressAsync(importService, new[] { analysis }, previewDlg.UpdateExisting);
                return;
            }

            // 多文件：自动识别并批量导入
            await ExecuteBatchFilesAsync(importService, files);
        }

        private async Task ExecuteWithProgressAsync(
            ExcelImportService importService,
            IReadOnlyList<ExcelImportService.ImportFileAnalysis> plans,
            bool updateExisting)
        {
            ProgressForm progressForm = null;
            CancellationTokenSource cts = null;
            int totalAdded = 0, totalUpdated = 0;

            try
            {
                progressForm = new ProgressForm();
                progressForm.ResetCancellation();
                cts = new CancellationTokenSource();
                progressForm.CancellationRequested += () => { if (!cts.IsCancellationRequested) cts.Cancel(); };
                progressForm.Show(this);

                int currentIndex = 0;
                ExcelImportService.ProgressHandler handler = (processed, total, msg) =>
                {
                    if (progressForm.IsCancellationRequested || progressForm.IsDisposed) return;
                    var percent = total > 0 ? (int)((double)processed / total * 100) : 0;
                    var prefix = plans.Count > 1 ? $"[{currentIndex}/{plans.Count}] " : string.Empty;
                    progressForm.UpdateProgress(percent, $"{prefix}{msg} ({processed}/{total})");
                };
                importService.ProgressChanged += handler;

                ExcelImportService.ImportResult lastResult = null;
                try
                {
                    for (int i = 0; i < plans.Count; i++)
                    {
                        currentIndex = i + 1;
                        var plan = plans[i];
                        lastResult = await Task.Run(
                            () => importService.ImportWithPlan(plan, updateExisting, cts.Token),
                            cts.Token);
                        totalAdded += lastResult.Added;
                        totalUpdated += lastResult.Updated;
                    }
                }
                finally
                {
                    importService.ProgressChanged -= handler;
                }

                if (lastResult != null)
                {
                    progressForm.Complete(lastResult.Success ? "导入成功完成" : lastResult.Message);
                    MessageBox.Show(this, lastResult.Message, lastResult.Success ? "成功" : "完成",
                        MessageBoxButtons.OK, lastResult.Success ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
                }

                if (totalAdded > 0 || totalUpdated > 0)
                {
                    await RefreshDataAsync();
                    DataChanged?.Invoke();
                }
            }
            catch (OperationCanceledException)
            {
                progressForm?.Complete("导入已取消");
                await RefreshDataAsync();
                DataChanged?.Invoke();
            }
            catch (Exception ex)
            {
                progressForm?.Complete($"导入失败: {ex.Message}");
                MessageBox.Show(this, $"发生错误：{ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (progressForm != null && !progressForm.IsDisposed)
                {
                    await Task.Delay(250);
                    progressForm.Close();
                    progressForm.Dispose();
                }
                cts?.Dispose();
            }
        }

        private async Task ExecuteBatchFilesAsync(ExcelImportService importService, string[] files)
        {
            ProgressForm progressForm = null;
            CancellationTokenSource cts = null;
            int totalAdded = 0, totalUpdated = 0, totalSkipped = 0, totalFailedFiles = 0;
            var fileSummaries = new List<string>();

            try
            {
                progressForm = new ProgressForm();
                progressForm.ResetCancellation();
                cts = new CancellationTokenSource();
                progressForm.CancellationRequested += () => { if (!cts.IsCancellationRequested) cts.Cancel(); };
                progressForm.Show(this);

                int currentIndex = 0;
                string currentFileName = string.Empty;
                ExcelImportService.ProgressHandler handler = (processed, total, msg) =>
                {
                    if (progressForm.IsCancellationRequested || progressForm.IsDisposed) return;
                    var percent = total > 0 ? (int)((double)processed / total * 100) : 0;
                    progressForm.UpdateProgress(percent, $"[{currentIndex}/{files.Length}] {currentFileName} - {msg} ({processed}/{total})");
                };
                importService.ProgressChanged += handler;

                try
                {
                    for (int i = 0; i < files.Length; i++)
                    {
                        cts.Token.ThrowIfCancellationRequested();
                        currentIndex = i + 1;
                        currentFileName = Path.GetFileName(files[i]);
                        progressForm.UpdateProgress(0, $"[{currentIndex}/{files.Length}] 正在分析 {currentFileName}…");

                        var analysis = await Task.Run(() => importService.AnalyzeFile(files[i]), cts.Token);
                        if (!string.IsNullOrEmpty(analysis.ErrorMessage) || !analysis.HasImportableSheet)
                        {
                            totalFailedFiles++;
                            var reason = !string.IsNullOrEmpty(analysis.ErrorMessage)
                                ? analysis.ErrorMessage
                                : "未识别出快递单号列";
                            fileSummaries.Add($"• {currentFileName}：跳过（{reason}）");
                            continue;
                        }

                        var res = await Task.Run(() => importService.ImportWithPlan(analysis, true, cts.Token), cts.Token);
                        totalAdded += res.Added;
                        totalUpdated += res.Updated;
                        totalSkipped += res.Skipped;
                        var profileTag = res.DetectedProfiles.Count > 0 ? string.Join("/", res.DetectedProfiles) : "通用识别";
                        fileSummaries.Add($"• {currentFileName} [{profileTag}]：新增 {res.Added}，更新 {res.Updated}，跳过 {res.Skipped}");
                    }
                }
                finally
                {
                    importService.ProgressChanged -= handler;
                }

                progressForm.Complete($"批量导入完成（{files.Length} 个文件）");
                var summaryMsg = $"批量导入完成：共 {files.Length} 个文件，新增 {totalAdded} 条，更新 {totalUpdated} 条，跳过 {totalSkipped} 条" +
                                 (totalFailedFiles > 0 ? $"，未导入文件 {totalFailedFiles} 个" : string.Empty) +
                                 "\n\n明细：\n" + string.Join("\n", fileSummaries.Take(15)) +
                                 (fileSummaries.Count > 15 ? $"\n…等共 {fileSummaries.Count} 项" : string.Empty);

                MessageBox.Show(this, summaryMsg, "批量导入汇总", MessageBoxButtons.OK,
                    totalFailedFiles > 0 && totalAdded == 0 && totalUpdated == 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);

                if (totalAdded > 0 || totalUpdated > 0)
                {
                    await RefreshDataAsync();
                    DataChanged?.Invoke();
                }
            }
            catch (OperationCanceledException)
            {
                progressForm?.Complete("批量导入已取消");
                await RefreshDataAsync();
                DataChanged?.Invoke();
            }
            catch (Exception ex)
            {
                progressForm?.Complete($"批量导入失败: {ex.Message}");
                MessageBox.Show(this, $"发生错误：{ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (progressForm != null && !progressForm.IsDisposed)
                {
                    await Task.Delay(250);
                    progressForm.Close();
                    progressForm.Dispose();
                }
                cts?.Dispose();
            }
        }

        private async void BtnAddTestData_Click(object sender, EventArgs e)
        {
            using var form = new BatchAddTestDataForm(_db);
            if (form.ShowDialog(this) == DialogResult.OK)
            {
                await RefreshDataAsync();
                DataChanged?.Invoke();
            }
        }

        private async void BtnNormalizeWeights_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show("确定要清理空格并将所有大于 100 的重量字段除以 1000 吗？",
                "确认操作", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            var ret = await Task.Run(() => _db.UpdateAllWeights());
            MessageBox.Show($"成功更新 {ret} 条重量信息", "完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
            await RefreshDataAsync();
        }

        private async void BtnClearBillWeights_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show("确定要清零所有记录的账单重量、体积重量与账单金额吗？",
                "确认清零", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            var ret = await Task.Run(() => _db.ResetAllBillFields());
            MessageBox.Show($"成功清零 {ret} 条账单信息", "完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
            await RefreshDataAsync();
        }

        private async void BtnDeleteAll_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show("确定要删除数据库中的全部快递记录吗？此操作不可撤销！",
                "确认删除", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            var ret = await _db.DeleteAllExpressInfosAsync();
            MessageBox.Show($"成功删除 {ret} 条信息", "完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
            await RefreshDataAsync();
            DataChanged?.Invoke();
        }

        private async void BtnDeleteSelected_Click(object sender, EventArgs e)
        {
            var info = GetSelectedOrder();
            if (info == null) return;

            if (MessageBox.Show($"确定要删除单号 {info.ExpressNumId} 吗？",
                "确认删除", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            await Task.Run(() => _db.DeleteExpressInfo(info.ExpressNumId));
            // 同步关闭已打开的同名详情标签页
            foreach (TabPage tab in _detailTabs.TabPages.Cast<TabPage>().ToList())
            {
                if (tab.Text.Trim() == info.ExpressNumId)
                {
                    _detailTabs.TabPages.Remove(tab);
                    tab.Dispose();
                }
            }
            UpdateDetailTabVisibility();
            await RefreshDataAsync();
            DataChanged?.Invoke();
        }

        #endregion

        #region 详情 Tab 关闭按钮绘制

        private static Rectangle GetCloseRect(Rectangle tabRect, float scaleX)
        {
            int size = (int)(12 * scaleX);
            int margin = (int)(6 * scaleX);
            return new Rectangle(
                tabRect.Right - size - margin,
                tabRect.Top + (tabRect.Height - size) / 2,
                size,
                size);
        }

        private void DetailTabs_DrawItem(object sender, DrawItemEventArgs e)
        {
            var page = _detailTabs.TabPages[e.Index];
            var rect = _detailTabs.GetTabRect(e.Index);
            bool selected = e.Index == _detailTabs.SelectedIndex;

            using var bgBrush = new SolidBrush(selected ? UiTheme.CardBg : UiTheme.SubtleBg);
            e.Graphics.FillRectangle(bgBrush, rect);

            float scaleX = e.Graphics.DpiX / StandardDpi;
            var closeRect = GetCloseRect(rect, scaleX);
            var textRect = new Rectangle(rect.X + 6, rect.Y, rect.Width - closeRect.Width - 14, rect.Height);

            TextRenderer.DrawText(e.Graphics, page.Text.Trim(), selected ? UiTheme.FontBodyBold : UiTheme.FontBody,
                textRect, selected ? UiTheme.Primary : UiTheme.TextBody,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left);

            using var pen = new Pen(selected ? UiTheme.Primary : UiTheme.TextMuted, 1.3f);
            e.Graphics.DrawLine(pen, closeRect.Left + 2, closeRect.Top + 2, closeRect.Right - 2, closeRect.Bottom - 2);
            e.Graphics.DrawLine(pen, closeRect.Right - 2, closeRect.Top + 2, closeRect.Left + 2, closeRect.Bottom - 2);
        }

        private void DetailTabs_MouseDown(object sender, MouseEventArgs e)
        {
            float scaleX = DeviceDpi > 0 ? DeviceDpi / StandardDpi : 1f;
            for (int i = 0; i < _detailTabs.TabPages.Count; i++)
            {
                var closeRect = GetCloseRect(_detailTabs.GetTabRect(i), scaleX);
                closeRect.Inflate(3, 3);
                if (closeRect.Contains(e.Location))
                {
                    var page = _detailTabs.TabPages[i];
                    _detailTabs.TabPages.Remove(page);
                    page.Dispose();
                    UpdateDetailTabVisibility();
                    break;
                }
            }
        }

        #endregion
    }
}
