using System;
using System.Windows.Forms;
using ExpressTools.UI;
using ExpressTools.UI.Controls;

namespace ExpressTools
{
    /// <summary>
    /// 独立弹出的内部单号台账窗体（直接承载 OrderLedgerView，保持向后兼容）
    /// </summary>
    public partial class FrmData : Form
    {
        private readonly OrderLedgerView _ledgerView;

        public event EventHandler<QuoteRequestEventArgs> QuoteRequested;

        public FrmData(ExpressDatabase db)
        {
            InitializeComponent();
            BackColor = UiTheme.PageBg;
            Font = UiTheme.FontBody;

            _ledgerView = new OrderLedgerView(db) { Dock = DockStyle.Fill };
            _ledgerView.QuoteRequested += (s, e) => QuoteRequested?.Invoke(s, e);
            Controls.Add(_ledgerView);
        }

        private async void FrmData_Load(object sender, EventArgs e)
        {
            await _ledgerView.EnsureLoadedAsync();
        }
    }
}
