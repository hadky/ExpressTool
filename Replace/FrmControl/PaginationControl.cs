using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace ExpressTools
{
    [DesignerCategory("Code")]
    public sealed class PaginationControl : UserControl
    {
        // 控件元素
        private Button btnFirst;
        private Button btnPrevious;
        private Label lblPageInfo;
        private Button btnNext;
        private Button btnLast;
        private ComboBox cmbPageSize;
        private TextBox txtGoToPage;
        private Button btnGo;
        private Label lblTotalRecords;
        private ToolTip toolTip;

        // 分页状态
        private int _currentPage = 1;
        private int _totalPages = 1;
        private int _pageSize = 100;
        private int _totalRecords;
        private bool _isSyncing;

        // 事件
        public event Action<int> PageChanged;
        public event Action<int> PageSizeChanged;

        public PaginationControl()
        {
            InitializeComponent();
            InitializeToolTip();
            UpdateControls();
        }

        private void InitializeComponent()
        {
            SuspendLayout();
            // 控件初始化
            btnFirst = new Button { Text = "|<", Size = new Size(40, 20), Margin = new Padding(2) };
            btnPrevious = new Button { Text = "<", Size = new Size(40, 20), Margin = new Padding(2) };
            lblPageInfo = new Label { AutoSize = true, TextAlign = ContentAlignment.MiddleCenter, Margin = new Padding(5) };
            btnNext = new Button { Text = ">", Size = new Size(40, 20), Margin = new Padding(2) };
            btnLast = new Button { Text = ">|", Size = new Size(40, 20), Margin = new Padding(2) };
            cmbPageSize = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Size = new Size(60, 20), Margin = new Padding(2) };
            txtGoToPage = new TextBox { Size = new Size(40, 20), Margin = new Padding(2), TextAlign = HorizontalAlignment.Center };
            btnGo = new Button { Text = "跳转", Size = new Size(60, 20), Margin = new Padding(2) };
            lblTotalRecords = new Label { AutoSize = true, Margin = new Padding(5) };

            // 页数选项
            cmbPageSize.Items.AddRange(new object[] { 50, 100, 500, 1000, 10000 });
            cmbPageSize.SelectedIndex = 1;

            // 布局
            var flowLayout = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(5)
            };

            flowLayout.Controls.AddRange(new Control[]
            {
                btnFirst, btnPrevious, lblPageInfo, btnNext, btnLast,
                new Label { Text = "每页:", AutoSize = true, Margin = new Padding(5) },
                cmbPageSize,
                new Label { Text = "跳至:", AutoSize = true, Margin = new Padding(10, 5, 0, 0) },
                txtGoToPage, btnGo, lblTotalRecords
            });

            Controls.Add(flowLayout);

            // 事件绑定
            btnFirst.Click += (s, e) => GoToPage(1);
            btnPrevious.Click += (s, e) => GoToPage(_currentPage - 1);
            btnNext.Click += (s, e) => GoToPage(_currentPage + 1);
            btnLast.Click += (s, e) => GoToPage(_totalPages);
            btnGo.Click += BtnGo_Click;
            cmbPageSize.SelectedIndexChanged += CmbPageSize_SelectedIndexChanged;
            txtGoToPage.KeyPress += TxtGoToPage_KeyPress;

            ResumeLayout(false);
        }

        private void InitializeToolTip()
        {
            toolTip = new ToolTip
            {
                AutoPopDelay = 5000,
                ShowAlways = true,
                IsBalloon = true
            };
            toolTip.SetToolTip(btnFirst, "第一页");
            toolTip.SetToolTip(btnPrevious, "上一页");
            toolTip.SetToolTip(btnNext, "下一页");
            toolTip.SetToolTip(btnLast, "最后一页");
            toolTip.SetToolTip(txtGoToPage, $"输入页码 (1-{_totalPages})");
        }

        // 核心方法 ==============================================

        /// <summary>
        /// 安全跳转到指定页（会触发PageChanged事件）
        /// </summary>
        public void GoToPage(int page)
        {
            if (_isSyncing) return;

            page = Clamp(page, 1, _totalPages);
            if (_currentPage == page) return;

            _currentPage = page;
            UpdateControls();
            PageChanged?.Invoke(page);
        }

        /// <summary>
        /// 设置分页信息（不触发事件）
        /// </summary>
        public void SetPagingInfo(int totalRecords, bool keepCurrentPage = false)
        {
            _isSyncing = true;
            try
            {
                _totalRecords = totalRecords;
                _totalPages = CalculateTotalPages(totalRecords, _pageSize);

                // 修复逻辑：明确处理无数据情况
                if (_totalRecords == 0)
                {
                    _currentPage = 0;
                    _totalPages = 0;
                }
                else if (  _currentPage > _totalPages)
                {
                    _currentPage = 1; // 有数据时总是重置到第1页
                }

                UpdateControls();
                UpdateToolTips();
            }
            finally
            {
                _isSyncing = false;
            }
        }

        /// <summary>
        /// 静默设置当前页（不触发事件）
        /// </summary>
        public void SetCurrentPageSilent(int page)
        {
            // 处理无数据情况
            if (_totalRecords <= 0)
            {
                _currentPage = 0;
                return;
            }

            // 确保总页数至少为1（即使只有0条记录也显示第1页）
            int safeTotalPages = Math.Max(1, _totalPages);

            // 动态调整最大页码（防止数据变化导致的越界）
            int maxPage = Math.Max(1, Math.Min(safeTotalPages, _totalPages));
            _currentPage = Clamp(page, 1, maxPage);

            // 调试日志
            Debug.WriteLine($"页码设置: 请求{page} 实际{_currentPage} 总页{safeTotalPages}");
        }

        private static int Clamp(int value, int min, int max)
        {
            return (value < min) ? min : (value > max) ? max : value;
        }

        // 辅助方法 ==============================================

        private int CalculateTotalPages(int totalRecords, int pageSize)
        {
            return pageSize > 0 ? (int)Math.Ceiling((double)totalRecords / pageSize) : 0;
        }

        private void UpdateControls()
        {
            lblPageInfo.Text = $"第 {_currentPage} 页 / 共 {_totalPages} 页";
            lblTotalRecords.Text = $"共 {_totalRecords} 条";
            txtGoToPage.Text = _currentPage.ToString();

            btnFirst.Enabled = _currentPage > 1;
            btnPrevious.Enabled = _currentPage > 1;
            btnNext.Enabled = _currentPage < _totalPages;
            btnLast.Enabled = _currentPage < _totalPages;
        }

        private void UpdateToolTips()
        {
            toolTip.SetToolTip(txtGoToPage, $"输入页码 (1-{_totalPages})");
        }

        // 事件处理 ==============================================

        private void BtnGo_Click(object sender, EventArgs e)
        {
            if (int.TryParse(txtGoToPage.Text, out int page))
            {
                GoToPage(page);
            }
            else
            {
                MessageBox.Show("请输入有效页码", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void CmbPageSize_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_isSyncing || cmbPageSize.SelectedItem == null) return;

            _pageSize = (int)cmbPageSize.SelectedItem;
            _totalPages = CalculateTotalPages(_totalRecords, _pageSize);

            if (_currentPage > _totalPages)
            {
                _currentPage = _totalPages;
            }

            UpdateControls();
            PageSizeChanged?.Invoke(_pageSize);
        }

        private void TxtGoToPage_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
            {
                e.Handled = true;
            }

            if (e.KeyChar == (char)Keys.Enter)
            {
                BtnGo_Click(null, null);
            }
        }

        // 公共属性 ==============================================
        public int CurrentPage => _currentPage;
        public int PageSize
        {
            get => _pageSize;
            set => _pageSize = value;
        }

        public int TotalPages => _totalPages;
        public int TotalRecords => _totalRecords;

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                toolTip?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}