using System;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;

namespace ExpressTools.UI
{
    /// <summary>
    /// 统一现代 Fluent 风格视觉设计系统（原生 WinForms + HighDPI 友好，零第三方皮肤依赖）
    /// </summary>
    public static class UiTheme
    {
        // 品牌与导航色
        public static readonly Color SidebarBg = Color.FromArgb(30, 41, 59);        // #1E293B
        public static readonly Color SidebarHover = Color.FromArgb(51, 65, 85);     // #334155
        public static readonly Color SidebarText = Color.FromArgb(226, 232, 240);   // #E2E8F0
        public static readonly Color SidebarMuted = Color.FromArgb(148, 163, 184);  // #94A3B8
        public static readonly Color SidebarBorder = Color.FromArgb(51, 65, 85);    // #334155

        // 工作区与卡片色
        public static readonly Color PageBg = Color.FromArgb(241, 245, 249);        // #F1F5F9
        public static readonly Color CardBg = Color.White;                          // #FFFFFF
        public static readonly Color CardBorder = Color.FromArgb(226, 232, 240);    // #E2E8F0
        public static readonly Color SubtleBg = Color.FromArgb(248, 250, 252);      // #F8FAFC
        public static readonly Color HeaderBg = Color.FromArgb(248, 250, 252);      // #F8FAFC
        public static readonly Color HoverBg = Color.FromArgb(241, 245, 249);       // #F1F5F9

        // 主强调色
        public static readonly Color Primary = Color.FromArgb(37, 99, 235);         // #2563EB
        public static readonly Color PrimaryHover = Color.FromArgb(29, 78, 216);    // #1D4ED8
        public static readonly Color PrimaryPressed = Color.FromArgb(30, 64, 175);  // #1E40AF
        public static readonly Color PrimaryLight = Color.FromArgb(219, 234, 254);  // #DBEAFE

        // 文本层级
        public static readonly Color TextPrimary = Color.FromArgb(15, 23, 42);      // #0F172A
        public static readonly Color TextBody = Color.FromArgb(51, 65, 85);         // #334155
        public static readonly Color TextMuted = Color.FromArgb(100, 116, 139);     // #64748B

        // 语义色
        public static readonly Color Success = Color.FromArgb(22, 163, 74);         // #16A34A
        public static readonly Color SuccessHover = Color.FromArgb(21, 128, 61);    // #15803D
        public static readonly Color SuccessBg = Color.FromArgb(220, 252, 231);     // #DCFCE7
        public static readonly Color Warning = Color.FromArgb(217, 119, 6);         // #D97706
        public static readonly Color WarningBg = Color.FromArgb(254, 243, 199);     // #FEF3C7
        public static readonly Color Danger = Color.FromArgb(220, 38, 38);          // #DC2626
        public static readonly Color DangerHover = Color.FromArgb(185, 28, 28);     // #B91C1C
        public static readonly Color DangerBg = Color.FromArgb(254, 226, 226);      // #FEE2E2
        public static readonly Color Info = Color.FromArgb(2, 132, 199);            // #0284C7
        public static readonly Color InfoBg = Color.FromArgb(224, 242, 254);        // #E0F2FE

        // 统一字体
        public const string FontFamilyName = "Microsoft YaHei UI";
        public static readonly Font FontBrand = new(FontFamilyName, 12.5f, FontStyle.Bold);
        public static readonly Font FontPageTitle = new(FontFamilyName, 14f, FontStyle.Bold);
        public static readonly Font FontCardTitle = new(FontFamilyName, 10f, FontStyle.Bold);
        public static readonly Font FontStatValue = new(FontFamilyName, 16f, FontStyle.Bold);
        public static readonly Font FontBody = new(FontFamilyName, 9.2f, FontStyle.Regular);
        public static readonly Font FontBodyBold = new(FontFamilyName, 9.2f, FontStyle.Bold);
        public static readonly Font FontSmall = new(FontFamilyName, 8.5f, FontStyle.Regular);
        public static readonly Font FontNav = new(FontFamilyName, 9.8f, FontStyle.Regular);
        public static readonly Font FontNavActive = new(FontFamilyName, 9.8f, FontStyle.Bold);
        public static readonly Font FontLog = new("Consolas", 9.2f, FontStyle.Regular);

        public static void EnableDoubleBuffering(Control control)
        {
            if (control == null) return;
            var prop = typeof(Control).GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic);
            prop?.SetValue(control, true, null);
        }

        public static int Scale(Control control, int pxAt96Dpi)
        {
            float factor = control != null && control.DeviceDpi > 0 ? control.DeviceDpi / 96f : 1f;
            return (int)Math.Ceiling(pxAt96Dpi * factor);
        }

        public static void ApplyDpiHeight(Control control, int pxAt96Dpi)
        {
            if (control == null) return;
            void Update() => control.Height = Scale(control, pxAt96Dpi);
            Update();
            control.HandleCreated += (_, _) => Update();
            control.DpiChangedAfterParent += (_, _) => Update();
        }

        public static Panel CreateCardPanel(Padding? padding = null, Color? backColor = null, Color? borderColor = null)
        {
            var bg = backColor ?? CardBg;
            var border = borderColor ?? CardBorder;
            var panel = new Panel
            {
                BackColor = bg,
                Padding = padding ?? new Padding(14, 12, 14, 12)
            };
            EnableDoubleBuffering(panel);

            panel.Paint += (s, e) =>
            {
                var p = (Panel)s;
                using var pen = new Pen(border, 1f);
                e.Graphics.DrawRectangle(pen, 0, 0, Math.Max(0, p.Width - 1), Math.Max(0, p.Height - 1));
            };
            panel.Resize += (s, _) => ((Panel)s).Invalidate();
            return panel;
        }

        public static (Panel Card, Label ValueLabel, Label SubLabel) CreateStatCard(
            string title,
            string initialValue,
            string subtitle,
            Color accentColor,
            Action onClick = null)
        {
            var card = new Panel
            {
                BackColor = CardBg,
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(0, 0, 10, 0),
                Cursor = onClick != null ? Cursors.Hand : Cursors.Default
            };
            EnableDoubleBuffering(card);

            var accentBar = new Panel
            {
                BackColor = accentColor,
                Dock = DockStyle.Left,
                Width = 4,
                Cursor = card.Cursor
            };

            var content = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(12, 8, 10, 8),
                BackColor = Color.Transparent,
                Cursor = card.Cursor
            };
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            content.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            content.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            content.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var lblTitle = new Label
            {
                Text = title,
                Font = FontSmall,
                ForeColor = TextMuted,
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 2),
                Cursor = card.Cursor
            };

            var lblValue = new Label
            {
                Text = initialValue,
                Font = FontStatValue,
                ForeColor = TextPrimary,
                AutoSize = true,
                Margin = new Padding(-2, 0, 0, 2),
                Cursor = card.Cursor
            };

            var lblSub = new Label
            {
                Text = subtitle,
                Font = FontSmall,
                ForeColor = onClick != null ? accentColor : TextMuted,
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 0),
                Cursor = card.Cursor
            };

            content.Controls.Add(lblTitle, 0, 0);
            content.Controls.Add(lblValue, 0, 1);
            content.Controls.Add(lblSub, 0, 2);
            card.Controls.Add(content);
            card.Controls.Add(accentBar);

            card.Paint += (s, e) =>
            {
                var p = (Panel)s;
                using var pen = new Pen(CardBorder, 1f);
                e.Graphics.DrawRectangle(pen, 0, 0, Math.Max(0, p.Width - 1), Math.Max(0, p.Height - 1));
            };
            card.Resize += (s, _) => ((Panel)s).Invalidate();

            if (onClick != null)
            {
                void AttachEvents(Control c)
                {
                    c.MouseEnter += (_, _) => card.BackColor = SubtleBg;
                    c.MouseLeave += (_, _) => card.BackColor = CardBg;
                    c.Click += (_, _) => onClick();
                }

                AttachEvents(card);
                AttachEvents(content);
                AttachEvents(accentBar);
                AttachEvents(lblTitle);
                AttachEvents(lblValue);
                AttachEvents(lblSub);
            }

            return (card, lblValue, lblSub);
        }

        public static void StylePrimaryButton(Button btn, int height = 32)
        {
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.MouseOverBackColor = PrimaryHover;
            btn.FlatAppearance.MouseDownBackColor = PrimaryPressed;
            btn.BackColor = Primary;
            btn.ForeColor = Color.White;
            btn.Font = FontBodyBold;
            btn.Cursor = Cursors.Hand;
            btn.UseVisualStyleBackColor = false;
            if (height > 0) btn.Height = height;
        }

        public static void StyleSuccessButton(Button btn, int height = 32)
        {
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.MouseOverBackColor = SuccessHover;
            btn.FlatAppearance.MouseDownBackColor = Color.FromArgb(22, 101, 52);
            btn.BackColor = Success;
            btn.ForeColor = Color.White;
            btn.Font = FontBodyBold;
            btn.Cursor = Cursors.Hand;
            btn.UseVisualStyleBackColor = false;
            if (height > 0) btn.Height = height;
        }

        public static void StyleDangerButton(Button btn, int height = 32)
        {
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.MouseOverBackColor = DangerHover;
            btn.FlatAppearance.MouseDownBackColor = Color.FromArgb(153, 27, 27);
            btn.BackColor = Danger;
            btn.ForeColor = Color.White;
            btn.Font = FontBodyBold;
            btn.Cursor = Cursors.Hand;
            btn.UseVisualStyleBackColor = false;
            if (height > 0) btn.Height = height;
        }

        public static void StyleSecondaryButton(Button btn, int height = 32)
        {
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 1;
            btn.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            btn.FlatAppearance.MouseOverBackColor = HoverBg;
            btn.FlatAppearance.MouseDownBackColor = Color.FromArgb(226, 232, 240);
            btn.BackColor = CardBg;
            btn.ForeColor = TextBody;
            btn.Font = FontBody;
            btn.Cursor = Cursors.Hand;
            btn.UseVisualStyleBackColor = false;
            if (height > 0) btn.Height = height;
        }

        public static void StylePillButton(Button btn, bool active = false)
        {
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 1;
            btn.FlatAppearance.BorderColor = active ? Primary : Color.FromArgb(203, 213, 225);
            btn.FlatAppearance.MouseOverBackColor = PrimaryLight;
            btn.BackColor = active ? PrimaryLight : SubtleBg;
            btn.ForeColor = active ? Primary : TextBody;
            btn.Font = FontSmall;
            btn.Cursor = Cursors.Hand;
            btn.UseVisualStyleBackColor = false;
            btn.Height = 25;
        }

        public static void StyleTextBox(TextBox tb)
        {
            tb.Font = FontBody;
            tb.ForeColor = TextPrimary;
            tb.BackColor = CardBg;
            tb.BorderStyle = BorderStyle.FixedSingle;
        }

        public static void StyleComboBox(ComboBox cb)
        {
            cb.Font = FontBody;
            cb.ForeColor = TextPrimary;
            cb.BackColor = CardBg;
            cb.FlatStyle = FlatStyle.Flat;
        }

        public static void StyleModernGrid(DataGridView grid, int rowHeight = 30, bool fullRowSelect = false)
        {
            EnableDoubleBuffering(grid);

            grid.BackgroundColor = CardBg;
            grid.BorderStyle = BorderStyle.None;
            grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            grid.GridColor = CardBorder;
            grid.RowHeadersVisible = false;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.ReadOnly = true;
            grid.SelectionMode = fullRowSelect
                ? DataGridViewSelectionMode.FullRowSelect
                : DataGridViewSelectionMode.CellSelect;
            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.ColumnHeadersHeight = 34;
            grid.RowTemplate.Height = rowHeight;

            grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = HeaderBg,
                ForeColor = TextPrimary,
                Font = FontBodyBold,
                Alignment = DataGridViewContentAlignment.MiddleLeft,
                Padding = new Padding(6, 0, 6, 0),
                SelectionBackColor = HeaderBg,
                SelectionForeColor = TextPrimary
            };

            grid.DefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = CardBg,
                ForeColor = TextBody,
                Font = FontBody,
                SelectionBackColor = PrimaryLight,
                SelectionForeColor = TextPrimary,
                Padding = new Padding(6, 0, 6, 0)
            };

            grid.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = SubtleBg,
                ForeColor = TextBody,
                Font = FontBody,
                SelectionBackColor = PrimaryLight,
                SelectionForeColor = TextPrimary,
                Padding = new Padding(6, 0, 6, 0)
            };
        }

        public static Panel CreateBanner(string text, Color bgColor, Color accentColor, Color textColor, int height = 38)
        {
            var banner = new Panel
            {
                BackColor = bgColor,
                Height = height,
                Dock = DockStyle.Top,
                Margin = new Padding(0)
            };
            var bar = new Panel
            {
                BackColor = accentColor,
                Dock = DockStyle.Left,
                Width = 4
            };
            var lbl = new Label
            {
                Text = text,
                Font = FontSmall,
                ForeColor = textColor,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(10, 0, 10, 0)
            };
            banner.Controls.Add(lbl);
            banner.Controls.Add(bar);
            return banner;
        }
    }
}
