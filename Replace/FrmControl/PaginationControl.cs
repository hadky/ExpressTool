using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using ExpressTools.UI;

namespace ExpressTools
{
    [DesignerCategory("Code")]
    public sealed class PaginationControl : UserControl
    {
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

        private int _currentPage = 1;
        private int _totalPages = 1;
        private int _pageSize = 1000;
        private int _totalRecords;
        private bool _isSyncing;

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
            BackColor = UiTheme.SubtleBg;
            Height = 36;

            var topDivider = new Panel
            {
                Dock = DockStyle.Top,
                Height = 1,
                BackColor = UiTheme.CardBorder
            };

            btnFirst = new Button { Text = "|<", Size = new Size(34, 24), Margin = new Padding(0, 0, 4, 0) };
            btnPrevious = new Button { Text = "<", Size = new Size(32, 24), Margin = new Padding(0, 0, 6, 0) };
            lblPageInfo = new Label { Size = new Size(124, 24), Font = UiTheme.FontBody, ForeColor = UiTheme.TextBody, TextAlign = ContentAlignment.MiddleCenter, Margin = new Padding(0, 0, 6, 0) };
            btnNext = new Button { Text = ">", Size = new Size(32, 24), Margin = new Padding(0, 0, 4, 0) };
            btnLast = new Button { Text = ">|", Size = new Size(34, 24), Margin = new Padding(0, 0, 14, 0) };

            UiTheme.StyleSecondaryButton(btnFirst, 24);
            UiTheme.StyleSecondaryButton(btnPrevious, 24);
            UiTheme.StyleSecondaryButton(btnNext, 24);
            UiTheme.StyleSecondaryButton(btnLast, 24);

            cmbPageSize = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 72, Margin = new Padding(4, 1, 14, 0) };
            UiTheme.StyleComboBox(cmbPageSize);
            cmbPageSize.Items.AddRange(new object[] { 50, 100, 500, 1000, 5000, 10000 });
            cmbPageSize.SelectedIndex = 3;

            txtGoToPage = new TextBox { Size = new Size(48, 24), Margin = new Padding(4, 1, 6, 0), TextAlign = HorizontalAlignment.Center };
            UiTheme.StyleTextBox(txtGoToPage);

            btnGo = new Button { Text = "跳转", Size = new Size(54, 24), Margin = new Padding(0, 0, 14, 0) };
            UiTheme.StyleSecondaryButton(btnGo, 24);

            lblTotalRecords = new Label { AutoSize = true, Font = UiTheme.FontSmall, ForeColor = UiTheme.TextMuted, Margin = new Padding(0, 5, 0, 0) };

            var flowLayout = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(10, 5, 10, 4),
                BackColor = UiTheme.SubtleBg
            };

            flowLayout.Controls.AddRange(new Control[]
            {
                btnFirst, btnPrevious, lblPageInfo, btnNext, btnLast,
                new Label { Text = "每页", AutoSize = true, Font = UiTheme.FontSmall, ForeColor = UiTheme.TextMuted, Margin = new Padding(0, 5, 0, 0) },
                cmbPageSize,
                new Label { Text = "跳至", AutoSize = true, Font = UiTheme.FontSmall, ForeColor = UiTheme.TextMuted, Margin = new Padding(0, 5, 0, 0) },
                txtGoToPage, btnGo, lblTotalRecords
            });

            Controls.Add(flowLayout);
            Controls.Add(topDivider);
            Margin = new Padding(0);

            btnFirst.Click += (_, _) => GoToPage(1);
            btnPrevious.Click += (_, _) => GoToPage(_currentPage - 1);
            btnNext.Click += (_, _) => GoToPage(_currentPage + 1);
            btnLast.Click += (_, _) => GoToPage(_totalPages);
            btnGo.Click += BtnGo_Click;
            cmbPageSize.SelectedIndexChanged += CmbPageSize_SelectedIndexChanged;
            txtGoToPage.KeyPress += TxtGoToPage_KeyPress;

            ResumeLayout(false);
        }

        private void InitializeToolTip()
        {
            toolTip = new ToolTip { AutoPopDelay = 5000, ShowAlways = true };
            toolTip.SetToolTip(btnFirst, "第一页");
            toolTip.SetToolTip(btnPrevious, "上一页");
            toolTip.SetToolTip(btnNext, "下一页");
            toolTip.SetToolTip(btnLast, "最后一页");
            toolTip.SetToolTip(txtGoToPage, $"输入页码 (1-{_totalPages})");
        }

        public void GoToPage(int page)
        {
            if (_isSyncing || _totalPages <= 0) return;

            page = Clamp(page, 1, _totalPages);
            if (_currentPage == page) return;

            _currentPage = page;
            UpdateControls();
            PageChanged?.Invoke(page);
        }

        public void SetPagingInfo(int totalRecords, bool keepCurrentPage = false)
        {
            _isSyncing = true;
            try
            {
                _totalRecords = Math.Max(0, totalRecords);
                _totalPages = CalculateTotalPages(_totalRecords, _pageSize);

                if (_totalRecords == 0)
                {
                    _currentPage = 0;
                    _totalPages = 0;
                }
                else if (_currentPage <= 0 || (!keepCurrentPage && _currentPage > _totalPages))
                {
                    _currentPage = 1;
                }
                else if (_currentPage > _totalPages)
                {
                    _currentPage = _totalPages;
                }

                UpdateControls();
                UpdateToolTips();
            }
            finally
            {
                _isSyncing = false;
            }
        }

        private static int Clamp(int value, int min, int max) => value < min ? min : value > max ? max : value;

        private static int CalculateTotalPages(int totalRecords, int pageSize) =>
            pageSize > 0 ? (int)Math.Ceiling((double)totalRecords / pageSize) : 0;

        private void UpdateControls()
        {
            lblPageInfo.Text = $"第 {_currentPage} / {_totalPages} 页";
            lblTotalRecords.Text = $"共 {_totalRecords:N0} 条";
            txtGoToPage.Text = _currentPage.ToString();

            btnFirst.Enabled = _currentPage > 1;
            btnPrevious.Enabled = _currentPage > 1;
            btnNext.Enabled = _currentPage > 0 && _currentPage < _totalPages;
            btnLast.Enabled = _currentPage > 0 && _currentPage < _totalPages;
        }

        private void UpdateToolTips()
        {
            toolTip?.SetToolTip(txtGoToPage, $"输入页码 (1-{Math.Max(1, _totalPages)})");
        }

        private void BtnGo_Click(object sender, EventArgs e)
        {
            if (int.TryParse(txtGoToPage.Text, out int page))
                GoToPage(page);
            else
                MessageBox.Show("请输入有效页码", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private void CmbPageSize_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_isSyncing || cmbPageSize.SelectedItem == null) return;

            _pageSize = (int)cmbPageSize.SelectedItem;
            _totalPages = CalculateTotalPages(_totalRecords, _pageSize);
            _currentPage = _totalPages == 0 ? 0 : Math.Min(Math.Max(1, _currentPage), _totalPages);

            UpdateControls();
            PageSizeChanged?.Invoke(_pageSize);
        }

        private void TxtGoToPage_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
                e.Handled = true;

            if (e.KeyChar == (char)Keys.Enter)
                BtnGo_Click(null, null);
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int CurrentPage => _currentPage;

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int PageSize
        {
            get => _pageSize;
            set => _pageSize = value > 0 ? value : 1000;
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int TotalPages => _totalPages;

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int TotalRecords => _totalRecords;

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                toolTip?.Dispose();
            base.Dispose(disposing);
        }
    }
}
