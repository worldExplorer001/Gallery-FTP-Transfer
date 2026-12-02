using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace GalleryFtpTransfer
{
    internal enum StyledButtonKind
    {
        Primary,
        Secondary,
        Header
    }

    internal sealed class ThemeButton : Button
    {
        public bool DarkMode = true;
        public StyledButtonKind Kind = StyledButtonKind.Secondary;

        public ThemeButton()
        {
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            UseVisualStyleBackColor = false;
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Color background;
            Color border;
            Color foreground;
            if (Kind == StyledButtonKind.Primary)
            {
                background = DarkMode ? Color.FromArgb(53, 116, 240) : Color.FromArgb(37, 99, 235);
                border = background;
                foreground = Color.White;
            }
            else if (Kind == StyledButtonKind.Header)
            {
                background = DarkMode ? Color.FromArgb(43, 45, 48) : Color.FromArgb(30, 41, 59);
                border = DarkMode ? Color.FromArgb(78, 81, 87) : Color.FromArgb(71, 85, 105);
                foreground = DarkMode ? Color.FromArgb(223, 225, 229) : Color.FromArgb(226, 232, 240);
            }
            else
            {
                background = DarkMode ? Color.FromArgb(43, 45, 48) : Color.White;
                border = DarkMode ? Color.FromArgb(78, 81, 87) : Color.FromArgb(203, 213, 225);
                foreground = DarkMode ? Color.FromArgb(223, 225, 229) : Color.FromArgb(30, 41, 59);
            }

            if (!Enabled)
            {
                background = DarkMode ? Color.FromArgb(38, 40, 43) : Color.FromArgb(241, 245, 249);
                border = DarkMode ? Color.FromArgb(58, 61, 66) : Color.FromArgb(226, 232, 240);
                foreground = DarkMode ? Color.FromArgb(120, 124, 132) : Color.FromArgb(148, 163, 184);
            }
            else if (ClientRectangle.Contains(PointToClient(Cursor.Position)))
            {
                background = Adjust(background, DarkMode ? 12 : -8);
            }

            using (GraphicsPath path = RoundedRectangle(ClientRectangle, 5))
            using (SolidBrush fill = new SolidBrush(background))
            using (Pen pen = new Pen(border))
            {
                e.Graphics.FillPath(fill, path);
                e.Graphics.DrawPath(pen, path);
            }

            TextRenderer.DrawText(
                e.Graphics,
                Text,
                Font,
                ClientRectangle,
                foreground,
                TextFormatFlags.HorizontalCenter |
                TextFormatFlags.VerticalCenter |
                TextFormatFlags.EndEllipsis |
                TextFormatFlags.NoPrefix);
            if (Focused && ShowFocusCues)
            {
                Rectangle focus = Rectangle.Inflate(ClientRectangle, -4, -4);
                ControlPaint.DrawFocusRectangle(e.Graphics, focus, foreground, background);
            }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            Invalidate();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }

        private static Color Adjust(Color color, int offset)
        {
            return Color.FromArgb(
                color.A,
                Math.Max(0, Math.Min(255, color.R + offset)),
                Math.Max(0, Math.Min(255, color.G + offset)),
                Math.Max(0, Math.Min(255, color.B + offset)));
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

    internal sealed class ThemeProgressBar : Control
    {
        private readonly Timer _timer;
        private int _value;
        private int _minimum;
        private int _maximum = 100;
        private int _animationOffset;
        private ProgressBarStyle _style = ProgressBarStyle.Continuous;
        private int _marqueeAnimationSpeed = 24;
        public bool DarkMode = true;

        public ThemeProgressBar()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
            _timer = new Timer { Interval = 45 };
            _timer.Tick += delegate
            {
                _animationOffset = (_animationOffset + Math.Max(2, _marqueeAnimationSpeed / 4)) % Math.Max(1, Width);
                Invalidate();
            };
        }

        public int Minimum
        {
            get { return _minimum; }
            set { _minimum = value; Invalidate(); }
        }

        public int Maximum
        {
            get { return _maximum; }
            set { _maximum = Math.Max(value, _minimum + 1); Invalidate(); }
        }

        public int Value
        {
            get { return _value; }
            set { _value = Math.Max(_minimum, Math.Min(Maximum, value)); Invalidate(); }
        }

        public ProgressBarStyle Style
        {
            get { return _style; }
            set
            {
                _style = value;
                _timer.Enabled = value == ProgressBarStyle.Marquee && Visible;
                Invalidate();
            }
        }

        public int MarqueeAnimationSpeed
        {
            get { return _marqueeAnimationSpeed; }
            set { _marqueeAnimationSpeed = Math.Max(1, value); }
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            _timer.Enabled = Visible && _style == ProgressBarStyle.Marquee;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _timer.Dispose();
            }
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Color track = DarkMode ? Color.FromArgb(49, 51, 53) : Color.FromArgb(226, 232, 240);
            Color fill = DarkMode ? Color.FromArgb(53, 116, 240) : Color.FromArgb(37, 99, 235);
            Rectangle trackRect = new Rectangle(0, 0, Math.Max(1, Width - 1), Math.Max(1, Height - 1));
            using (GraphicsPath path = RoundedRectangle(trackRect, Math.Max(1, Height / 2)))
            using (SolidBrush trackBrush = new SolidBrush(track))
            {
                e.Graphics.FillPath(trackBrush, path);
            }
            if (_style == ProgressBarStyle.Marquee)
            {
                int segment = Math.Max(40, Width / 4);
                int left = (_animationOffset % (Width + segment)) - segment;
                RectangleF fillRect = new RectangleF(left, 0, segment, Height);
                using (GraphicsPath path = RoundedRectangle(Rectangle.Round(fillRect), Math.Max(1, Height / 2)))
                using (SolidBrush brush = new SolidBrush(fill))
                {
                    e.Graphics.FillPath(brush, path);
                }
            }
            else
            {
                int range = Math.Max(1, Maximum - Minimum);
                int width = (int)Math.Round((Value - Minimum) * (Width - 1.0) / range);
                if (width > 0)
                {
                    Rectangle fillRect = new Rectangle(0, 0, width, Math.Max(1, Height - 1));
                    using (GraphicsPath path = RoundedRectangle(fillRect, Math.Max(1, Height / 2)))
                    using (SolidBrush brush = new SolidBrush(fill))
                    {
                        e.Graphics.FillPath(brush, path);
                    }
                }
            }
        }

        private static GraphicsPath RoundedRectangle(Rectangle bounds, int radius)
        {
            int diameter = Math.Max(2, radius * 2);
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

    internal static class ThemeHelper
    {
        private const int DwmUseImmersiveDarkModeBefore20H1 = 19;
        private const int DwmUseImmersiveDarkMode = 20;
        private const int DwmBorderColor = 34;
        private const int DwmCaptionColor = 35;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(
            IntPtr hwnd,
            int attribute,
            ref int attributeValue,
            int attributeSize);

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(
            IntPtr hwnd,
            string subApplicationName,
            string subIdList);

        public static void ApplyWindowChrome(Form form, bool dark)
        {
            if (form == null || !form.IsHandleCreated)
            {
                return;
            }
            try
            {
                int enabled = dark ? 1 : 0;
                int result = DwmSetWindowAttribute(
                    form.Handle,
                    DwmUseImmersiveDarkMode,
                    ref enabled,
                    sizeof(int));
                if (result != 0)
                {
                    DwmSetWindowAttribute(
                        form.Handle,
                        DwmUseImmersiveDarkModeBefore20H1,
                        ref enabled,
                        sizeof(int));
                }
                Color caption = dark
                    ? Color.FromArgb(30, 31, 34)
                    : Color.FromArgb(245, 247, 251);
                int colorRef = caption.R | (caption.G << 8) | (caption.B << 16);
                DwmSetWindowAttribute(form.Handle, DwmCaptionColor, ref colorRef, sizeof(int));
                DwmSetWindowAttribute(form.Handle, DwmBorderColor, ref colorRef, sizeof(int));
            }
            catch
            {
            }
        }

        public static void ApplyNativeTheme(Control control, bool dark)
        {
            if (control == null || !control.IsHandleCreated)
            {
                return;
            }
            try
            {
                SetWindowTheme(control.Handle, dark ? "DarkMode_Explorer" : "Explorer", null);
            }
            catch
            {
            }
        }

        public static void ApplyNativeThemeRecursive(Control parent, bool dark)
        {
            if (parent == null)
            {
                return;
            }
            foreach (Control child in parent.Controls)
            {
                if (child is TreeView ||
                    child is DataGridView ||
                    child is TextBox ||
                    child is ComboBox ||
                    child is StatusStrip)
                {
                    ApplyNativeTheme(child, dark);
                }
                ApplyNativeThemeRecursive(child, dark);
            }
        }

        public static Color Adjust(Color color, int offset)
        {
            return Color.FromArgb(
                color.A,
                Math.Max(0, Math.Min(255, color.R + offset)),
                Math.Max(0, Math.Min(255, color.G + offset)),
                Math.Max(0, Math.Min(255, color.B + offset)));
        }
    }
}
