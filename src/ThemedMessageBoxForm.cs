using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Media;
using System.Windows.Forms;

namespace GalleryFtpTransfer
{
    internal sealed class ThemedMessageBoxForm : Form
    {
        private readonly bool _dark;
        private readonly MessageBoxButtons _buttons;
        private readonly MessageBoxIcon _icon;
        private readonly MessageBoxDefaultButton _defaultButton;

        private ThemedMessageBoxForm(
            string text,
            string caption,
            MessageBoxButtons buttons,
            MessageBoxIcon icon,
            MessageBoxDefaultButton defaultButton,
            bool dark,
            bool muted)
        {
            _dark = dark;
            _buttons = buttons;
            _icon = icon;
            _defaultButton = defaultButton;
            Muted = muted;
            Build(text ?? "", caption ?? "");
        }

        private bool Muted { get; set; }

        public static DialogResult Show(
            IWin32Window owner,
            string text,
            string caption,
            MessageBoxButtons buttons,
            MessageBoxIcon icon,
            MessageBoxDefaultButton defaultButton,
            bool dark,
            bool muted)
        {
            using (ThemedMessageBoxForm form = new ThemedMessageBoxForm(
                text,
                caption,
                buttons,
                icon,
                defaultButton,
                dark,
                muted))
            {
                if (owner != null)
                {
                    return form.ShowDialog(owner);
                }
                return form.ShowDialog();
            }
        }

        internal static ThemedMessageBoxForm CreatePreview(
            string text,
            string caption,
            bool dark)
        {
            return new ThemedMessageBoxForm(
                text,
                caption,
                MessageBoxButtons.OK,
                MessageBoxIcon.Information,
                MessageBoxDefaultButton.Button1,
                dark,
                true);
        }

        private void Build(string text, string caption)
        {
            Color background = _dark ? Color.FromArgb(43, 45, 48) : Color.White;
            Color header = _dark ? Color.FromArgb(30, 31, 34) : Color.FromArgb(245, 247, 251);
            Color textColor = _dark ? Color.FromArgb(223, 225, 229) : Color.FromArgb(15, 23, 42);
            Color mutedColor = _dark ? Color.FromArgb(157, 160, 168) : Color.FromArgb(100, 116, 139);
            Color borderColor = _dark ? Color.FromArgb(78, 81, 87) : Color.FromArgb(203, 213, 225);
            Color accent = IconColor();

            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            BackColor = background;
            ForeColor = textColor;
            Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(560, 230);
            MinimumSize = new Size(420, 180);
            Padding = new Padding(1);
            DoubleBuffered = true;

            Panel titleBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 44,
                BackColor = header,
                Padding = new Padding(16, 0, 8, 0)
            };
            Controls.Add(titleBar);
            Label title = new Label
            {
                Text = String.IsNullOrWhiteSpace(caption) ? "通知" : caption,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold, GraphicsUnit.Point),
                ForeColor = textColor
            };
            titleBar.Controls.Add(title);
            Button close = new Button
            {
                Text = "×",
                Dock = DockStyle.Right,
                Width = 36,
                FlatStyle = FlatStyle.Flat,
                BackColor = header,
                ForeColor = mutedColor,
                Font = new Font("Segoe UI", 14F, FontStyle.Regular, GraphicsUnit.Point),
                TabStop = false
            };
            close.FlatAppearance.BorderSize = 0;
            close.Click += delegate
            {
                DialogResult = _buttons == MessageBoxButtons.YesNo
                    ? DialogResult.No
                    : DialogResult.Cancel;
                Close();
            };
            titleBar.Controls.Add(close);

            Panel iconPanel = new Panel
            {
                Location = new Point(22, 62),
                Size = new Size(42, 42),
                BackColor = background
            };
            iconPanel.Paint += delegate(object sender, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (SolidBrush brush = new SolidBrush(accent))
                {
                    e.Graphics.FillEllipse(brush, 2, 2, 38, 38);
                }
                string symbol = _icon == MessageBoxIcon.Question ? "?"
                    : _icon == MessageBoxIcon.Error ? "!"
                    : _icon == MessageBoxIcon.Warning ? "!"
                    : "i";
                using (Font font = new Font("Segoe UI", 16F, FontStyle.Bold, GraphicsUnit.Point))
                {
                    TextRenderer.DrawText(
                        e.Graphics,
                        symbol,
                        font,
                        new Rectangle(2, 2, 38, 38),
                        Color.White,
                        TextFormatFlags.HorizontalCenter |
                        TextFormatFlags.VerticalCenter |
                        TextFormatFlags.NoPrefix);
                }
            };
            Controls.Add(iconPanel);

            Size textSize = TextRenderer.MeasureText(
                text,
                Font,
                new Size(460, 1000),
                TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl);
            int messageHeight = Math.Max(90, Math.Min(260, textSize.Height + 12));
            TextBox message = new TextBox
            {
                Text = text,
                Location = new Point(80, 60),
                Size = new Size(ClientSize.Width - 104, messageHeight),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                ForeColor = textColor,
                BackColor = background,
                Multiline = true,
                ReadOnly = true,
                WordWrap = true,
                ScrollBars = messageHeight >= 240 ? ScrollBars.Vertical : ScrollBars.None,
                BorderStyle = BorderStyle.None
            };
            Controls.Add(message);

            Panel footer = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 60,
                BackColor = background
            };
            Controls.Add(footer);
            int buttonWidth = _buttons == MessageBoxButtons.YesNo ? 96 : 104;
            int totalWidth = _buttons == MessageBoxButtons.YesNo ? 204 : buttonWidth;
            int left = (ClientSize.Width - totalWidth) / 2;
            if (_buttons == MessageBoxButtons.YesNo)
            {
                Button yes = CreateButton("确认", left, 14, buttonWidth, true, background, textColor, borderColor, accent);
                yes.Click += delegate { DialogResult = DialogResult.Yes; Close(); };
                Button no = CreateButton("取消", left + buttonWidth + 12, 14, buttonWidth, false, background, textColor, borderColor, accent);
                no.Click += delegate { DialogResult = DialogResult.No; Close(); };
                footer.Controls.Add(yes);
                footer.Controls.Add(no);
                AcceptButton = _defaultButton == MessageBoxDefaultButton.Button2 ? no : yes;
                CancelButton = no;
                if (_defaultButton == MessageBoxDefaultButton.Button2)
                {
                    no.Focus();
                }
                else
                {
                    yes.Focus();
                }
            }
            else
            {
                Button ok = CreateButton("确定", left, 14, buttonWidth, true, background, textColor, borderColor, accent);
                ok.Click += delegate { DialogResult = DialogResult.OK; Close(); };
                footer.Controls.Add(ok);
                AcceptButton = ok;
                CancelButton = ok;
                ok.Focus();
            }

            ClientSize = new Size(560, 44 + Math.Max(128, messageHeight + 20) + 60);
            using (GraphicsPath path = RoundedRectangle(ClientRectangle, 10))
            {
                Region = new Region(path);
            }
            Paint += delegate(object sender, PaintEventArgs e)
            {
                using (Pen pen = new Pen(borderColor))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
                }
            };
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (Muted)
            {
                return;
            }
            if (_icon == MessageBoxIcon.Error)
            {
                SystemSounds.Hand.Play();
            }
            else if (_icon == MessageBoxIcon.Warning)
            {
                SystemSounds.Exclamation.Play();
            }
            else if (_icon == MessageBoxIcon.Question)
            {
                SystemSounds.Question.Play();
            }
            else if (_icon != MessageBoxIcon.None)
            {
                SystemSounds.Asterisk.Play();
            }
        }

        private Color IconColor()
        {
            if (_icon == MessageBoxIcon.Error)
            {
                return Color.FromArgb(220, 70, 70);
            }
            if (_icon == MessageBoxIcon.Warning)
            {
                return Color.FromArgb(220, 150, 50);
            }
            if (_icon == MessageBoxIcon.Question)
            {
                return Color.FromArgb(72, 120, 210);
            }
            return Color.FromArgb(53, 116, 240);
        }

        private Button CreateButton(
            string text,
            int x,
            int y,
            int width,
            bool primary,
            Color background,
            Color textColor,
            Color borderColor,
            Color accent)
        {
            if (primary)
            {
                ThemeButton button = new ThemeButton
                {
                    Text = text,
                    Location = new Point(x, y),
                    Size = new Size(width, 32),
                    Kind = StyledButtonKind.Primary,
                    DarkMode = _dark,
                    TabIndex = 0
                };
                return button;
            }
            ThemeButton secondary = new ThemeButton
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(width, 32),
                Kind = StyledButtonKind.Secondary,
                DarkMode = _dark,
                TabIndex = 1
            };
            return secondary;
        }

        private static GraphicsPath RoundedRectangle(Rectangle bounds, int radius)
        {
            int diameter = radius * 2;
            Rectangle arc = new Rectangle(bounds.Location, new Size(diameter, diameter));
            GraphicsPath path = new GraphicsPath();
            path.AddArc(arc, 180, 90);
            arc.X = bounds.Right - diameter - 1;
            path.AddArc(arc, 270, 90);
            arc.Y = bounds.Bottom - diameter - 1;
            path.AddArc(arc, 0, 90);
            arc.X = bounds.Left;
            path.AddArc(arc, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
