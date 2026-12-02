using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace GalleryFtpTransfer
{
    internal static class MessageBox
    {
        internal static bool Muted;
        internal static bool DarkTheme = true;

        public static DialogResult Show(
            IWin32Window owner,
            string text,
            string caption,
            MessageBoxButtons buttons,
            MessageBoxIcon icon)
        {
            MainForm main = owner as MainForm;
            if (main != null &&
                buttons == MessageBoxButtons.OK &&
                !main.IsDisposed &&
                !main.Disposing)
            {
                main.ShowInAppNotification(caption, text, icon);
                return DialogResult.OK;
            }
            return ThemedMessageBoxForm.Show(
                owner,
                text,
                caption,
                buttons,
                icon,
                MessageBoxDefaultButton.Button1,
                DarkTheme,
                Muted);
        }

        public static DialogResult Show(
            IWin32Window owner,
            string text,
            string caption,
            MessageBoxButtons buttons,
            MessageBoxIcon icon,
            MessageBoxDefaultButton defaultButton)
        {
            MainForm main = owner as MainForm;
            if (main != null &&
                buttons == MessageBoxButtons.OK &&
                !main.IsDisposed &&
                !main.Disposing)
            {
                main.ShowInAppNotification(caption, text, icon);
                return DialogResult.OK;
            }
            return ThemedMessageBoxForm.Show(
                owner,
                text,
                caption,
                buttons,
                icon,
                defaultButton,
                DarkTheme,
                Muted);
        }

        public static DialogResult Show(
            string text,
            string caption,
            MessageBoxButtons buttons,
            MessageBoxIcon icon)
        {
            return ThemedMessageBoxForm.Show(
                null,
                text,
                caption,
                buttons,
                icon,
                MessageBoxDefaultButton.Button1,
                DarkTheme,
                Muted);
        }
    }

    internal sealed class CueTextBox : TextBox
    {
        private const int EmSetCueBanner = 0x1501;
        public string CueText = "";

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(
            IntPtr handle,
            int message,
            IntPtr wParam,
            string lParam);

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (!String.IsNullOrWhiteSpace(CueText))
            {
                SendMessage(Handle, EmSetCueBanner, new IntPtr(1), CueText);
            }
        }
    }

    internal sealed class PasswordEyeButton : Button
    {
        public bool ShowPassword;
        public bool DarkMode;

        public PasswordEyeButton()
        {
            FlatStyle = FlatStyle.Flat;
            BackColor = Color.White;
            Cursor = Cursors.Hand;
            FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            FlatAppearance.BorderSize = 1;
            TabStop = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Color color = DarkMode
                ? Color.FromArgb(200, 203, 209)
                : Color.FromArgb(71, 85, 105);
            using (Pen pen = new Pen(color, 1.7F))
            {
                RectangleF eye = new RectangleF(8, Height / 2F - 5, Width - 16, 10);
                using (GraphicsPath path = new GraphicsPath())
                {
                    path.AddBezier(eye.Left, eye.Top + eye.Height / 2,
                        eye.Left + eye.Width * 0.22F, eye.Top - 2,
                        eye.Left + eye.Width * 0.78F, eye.Top - 2,
                        eye.Right, eye.Top + eye.Height / 2);
                    path.AddBezier(eye.Right, eye.Top + eye.Height / 2,
                        eye.Left + eye.Width * 0.78F, eye.Bottom + 2,
                        eye.Left + eye.Width * 0.22F, eye.Bottom + 2,
                        eye.Left, eye.Top + eye.Height / 2);
                    e.Graphics.DrawPath(pen, path);
                }
                e.Graphics.DrawEllipse(
                    pen,
                    Width / 2F - 2.3F,
                    Height / 2F - 2.3F,
                    4.6F,
                    4.6F);
                if (!ShowPassword)
                {
                    e.Graphics.DrawLine(pen, 8, Height - 8, Width - 8, 8);
                }
            }
        }
    }

    internal sealed class CopyExampleButton : Button
    {
        public bool DarkMode;
        public CopyExampleButton()
        {
            FlatStyle = FlatStyle.Flat;
            BackColor = Color.White;
            Cursor = Cursors.Hand;
            FlatAppearance.BorderSize = 0;
            TabStop = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Color color = DarkMode
                ? Color.FromArgb(200, 203, 209)
                : Color.FromArgb(71, 85, 105);
            using (Pen pen = new Pen(color, 1.4F))
            {
                Rectangle back = new Rectangle(Width / 2 - 6, Height / 2 - 4, 9, 9);
                Rectangle front = new Rectangle(Width / 2 - 3, Height / 2 - 7, 9, 9);
                e.Graphics.DrawRectangle(pen, back);
                e.Graphics.DrawRectangle(pen, front);
            }
        }
    }

    internal sealed class BufferedDataGridView : DataGridView
    {
        public BufferedDataGridView()
        {
            DoubleBuffered = true;
        }
    }

    internal sealed class FolderNodeComparer : IComparer
    {
        public int Compare(object x, object y)
        {
            TreeNode left = x as TreeNode;
            TreeNode right = y as TreeNode;
            if (left == null || right == null)
            {
                return 0;
            }
            return StringComparer.CurrentCultureIgnoreCase.Compare(left.Name, right.Name);
        }
    }

    internal sealed class MainForm : Form
    {
        private enum WorkKind
        {
            None,
            Connecting,
            Scanning,
            Transferring,
            Previewing
        }

        private Color _navy = Color.FromArgb(15, 23, 42);
        private Color _blue = Color.FromArgb(37, 99, 235);
        private Color _background = Color.FromArgb(245, 247, 251);
        private Color _muted = Color.FromArgb(100, 116, 139);
        private Color _green = Color.FromArgb(22, 128, 61);
        private Color _red = Color.FromArgb(185, 28, 28);

        private TextBox _addressBox;
        private TextBox _portBox;
        private TextBox _userBox;
        private TextBox _passwordBox;
        private PasswordEyeButton _eyeButton;
        private CopyExampleButton _sampleIpButton;
        private Button _muteButton;
        private Button _themeButton;
        private Button _automationButton;
        private Button _connectButton;
        private Button _scanButton;
        private Button _cancelButton;
        private Button _deviceButton;
        private Button _refreshFoldersButton;
        private Button _refreshFilesButton;
        private Label _folderTitleLabel;
        private Label _deviceLabel;
        private Label _selectedLabel;
        private Label _visibleLabel;
        private TextBox _folderDetailLabel;
        private TextBox _searchBox;
        private ComboBox _typeFilter;
        private TreeView _folderTree;
        private SplitContainer _split;
        private DataGridView _grid;
        private ContextMenuStrip _gridMenu;
        private TextBox _destinationBox;
        private Button _browseButton;
        private Button _openDestinationButton;
        private Button _copyButton;
        private Button _reportButton;
        private CheckBox _preserveFolders;
        private ComboBox _conflictPolicy;
        private RadioButton _copyMode;
        private RadioButton _moveMode;
        private ThemeProgressBar _progress;
        private Label _readSpeedLabel;
        private Label _transferSpeedLabel;
        private Label _writeSpeedLabel;
        private Label _warningLabel;
        private ToolStripStatusLabel _statusLabel;
        private ToolStripStatusLabel _progressLabel;
        private ToolStripStatusLabel _scanCountLabel;
        private ThemeProgressBar _scanProgress;
        private ToolStripControlHost _scanProgressHost;
        private Panel _notificationPanel;
        private Label _notificationTitle;
        private TextBox _notificationMessage;
        private System.Windows.Forms.Timer _notificationTimer;
        private bool _notificationAutoHide;
        private Color _notificationAccent = Color.FromArgb(53, 116, 240);
        private System.Windows.Forms.Timer _uiTimer;
        private ToolTip _toolTip;

        private readonly List<MediaItem> _items = new List<MediaItem>();
        private readonly HashSet<string> _itemPaths =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, TreeNode> _folderNodes =
            new Dictionary<string, TreeNode>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, FolderInfo> _folderData =
            new Dictionary<string, FolderInfo>(StringComparer.OrdinalIgnoreCase);
        private readonly Queue<Action> _uiActions = new Queue<Action>();
        private readonly object _uiActionLock = new object();
        private readonly object _logLock = new object();
        private InitialPhoneListing _initialListing;
        private ScanReport _report;
        private DeviceInfo _device;
        private ConnectionSpec _connection;
        private ReportPaths _lastReport;
        private FtpClient _activeClient;
        private FtpClient _scanClient;
        private FtpClient _transferClient;
        private Thread _worker;
        private volatile bool _busy;
        private volatile bool _scanBusy;
        private volatile bool _transferBusy;
        private volatile bool _cancelRequested;
        private WorkKind _workKind;
        private bool _closingAfterWork;
        private bool _suppressGridEvents;
        private bool _suppressTreeChecks;
        private bool _passwordVisible;
        private bool _suppressDialogs;
        private string _selectedFolderPath = "/";
        private string _refreshScanRoot;
        private int _shiftAnchorIndex = -1;
        private bool _filtersDirty;
        private int _scanPercent;
        private int _sortColumnIndex = -1;
        private bool _sortAscending = true;
        private double _lastReadRate;
        private double _lastTransferRate;
        private double _lastWriteRate;
        private readonly List<string> _prefillFolders = new List<string>();
        private readonly List<string> _prefillTypes = new List<string>();
        private bool _prefillAutoStart;
        private bool _prefillSelectAll;
        private bool _folderOperationMode;
        private bool _darkTheme = true;
        private readonly HashSet<string> _folderOperationPaths =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public MainForm()
        {
            Text = "Gallery-FTP-传输工具";
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(1220, 800);
            MinimumSize = new Size(1080, 650);
            BackColor = _background;
            Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            DoubleBuffered = true;
            AutoScaleMode = AutoScaleMode.Dpi;
            KeyPreview = true;
            _toolTip = new ToolTip();
            BuildInterface();
            ApplyTheme(true);
            _uiTimer = new System.Windows.Forms.Timer { Interval = 120 };
            _uiTimer.Tick += UiTimer_Tick;
            _uiTimer.Start();
            FormClosing += MainForm_FormClosing;
            Shown += MainForm_Shown;
        }

        private void MainForm_Shown(object sender, EventArgs e)
        {
            Rectangle area = Screen.FromControl(this).WorkingArea;
            int width = Math.Min(1220, Math.Max(1080, area.Width - 36));
            int height = Math.Min(800, Math.Max(650, area.Height - 36));
            Size = new Size(width, height);
            Location = new Point(
                area.Left + Math.Max(0, (area.Width - Width) / 2),
                area.Top + Math.Max(0, (area.Height - Height) / 2));
            _addressBox.Focus();
            ApplyTheme(_darkTheme);
            if (_prefillAutoStart)
            {
                StartConnect();
            }
        }

        private void BuildInterface()
        {
            Panel header = new Panel
            {
                Name = "HeaderPanel",
                Dock = DockStyle.Top,
                Height = 72,
                BackColor = _navy
            };
            Controls.Add(header);

            Label title = new Label
            {
                Text = "Gallery-FTP-传输工具",
                AutoSize = true,
                ForeColor = Color.White,
                Font = new Font("Microsoft YaHei UI", 16F, FontStyle.Bold, GraphicsUnit.Point),
                Location = new Point(20, 11)
            };
            header.Controls.Add(title);
            Label subtitle = new Label
            {
                Text = "连接后先查看设备和文件夹，可勾选优先扫描；媒体会边扫描边显示。",
                AutoSize = true,
                ForeColor = Color.FromArgb(203, 213, 225),
                Location = new Point(22, 44)
            };
            header.Controls.Add(subtitle);
            Button logButton = CreateOutlineButton("查看日志");
            logButton.Size = new Size(92, 30);
            logButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            logButton.Location = new Point(ClientSize.Width - 112, 20);
            logButton.Click += delegate { OpenLog(); };
            header.Controls.Add(logButton);
            _muteButton = CreateOutlineButton("提示音：开");
            _muteButton.Size = new Size(100, 30);
            _muteButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _muteButton.Location = new Point(ClientSize.Width - 228, 20);
            _muteButton.Click += delegate { ToggleNotificationSound(); };
            header.Controls.Add(_muteButton);
            _themeButton = CreateOutlineButton("主题：深色");
            _themeButton.Size = new Size(112, 30);
            _themeButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _themeButton.Location = new Point(ClientSize.Width - 350, 20);
            _themeButton.Click += delegate { ApplyTheme(!_darkTheme); };
            header.Controls.Add(_themeButton);
            _automationButton = CreateOutlineButton("自动化配置");
            _automationButton.Size = new Size(100, 30);
            _automationButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _automationButton.Location = new Point(ClientSize.Width - 460, 20);
            _automationButton.Click += delegate { OpenAutomationDialog(); };
            header.Controls.Add(_automationButton);

            GroupBox connectionGroup = new GroupBox
            {
                Text = "1. 连接与扫描",
                Location = new Point(12, 82),
                Size = new Size(ClientSize.Width - 24, 113),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                BackColor = Color.White
            };
            Controls.Add(connectionGroup);

            connectionGroup.Controls.Add(CreateLabel("IP/地址", 14, 31));
            Panel addressHost = new Panel
            {
                Name = "AddressHost",
                Location = new Point(79, 27),
                Size = new Size(156, 27),
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };
            connectionGroup.Controls.Add(addressHost);
            CueTextBox address = new CueTextBox
            {
                CueText = "例如：192.168.1.100",
                Location = new Point(3, 3),
                Size = new Size(120, 22),
                BorderStyle = BorderStyle.None
            };
            _addressBox = address;
            _addressBox.TabIndex = 0;
            addressHost.Controls.Add(_addressBox);
            _sampleIpButton = new CopyExampleButton
            {
                Location = new Point(123, 1),
                Size = new Size(29, 24),
                TabIndex = 1
            };
            _toolTip.SetToolTip(_sampleIpButton, "复制示例 IP：192.168.1.100");
            _sampleIpButton.Click += delegate { CopyExampleIp(); };
            addressHost.Controls.Add(_sampleIpButton);

            connectionGroup.Controls.Add(CreateLabel("端口", 245, 31));
            _portBox = CreateTextBox(281, 27, 48);
            _portBox.Text = "自动";
            _portBox.TextAlign = HorizontalAlignment.Center;
            _portBox.TabIndex = 1;
            connectionGroup.Controls.Add(_portBox);

            connectionGroup.Controls.Add(CreateLabel("账号", 339, 31));
            _userBox = CreateTextBox(379, 27, 105);
            _userBox.TabIndex = 2;
            connectionGroup.Controls.Add(_userBox);

            connectionGroup.Controls.Add(CreateLabel("密码", 494, 31));
            Panel passwordHost = new Panel
            {
                Name = "PasswordHost",
                Location = new Point(532, 27),
                Size = new Size(136, 27),
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };
            connectionGroup.Controls.Add(passwordHost);
            _passwordBox = CreateTextBox(3, 3, 100);
            _passwordBox.BorderStyle = BorderStyle.None;
            _passwordBox.Size = new Size(100, 22);
            _passwordBox.UseSystemPasswordChar = true;
            _passwordBox.TabIndex = 3;
            passwordHost.Controls.Add(_passwordBox);

            _eyeButton = new PasswordEyeButton
            {
                Location = new Point(104, 1),
                Size = new Size(30, 24),
                TabIndex = 4
            };
            _toolTip.SetToolTip(_eyeButton, "显示密码");
            _eyeButton.Click += delegate { TogglePasswordVisibility(); };
            passwordHost.Controls.Add(_eyeButton);

            _connectButton = CreatePrimaryButton("连接并读取", 0, 25, 123);
            _connectButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _connectButton.Location = new Point(connectionGroup.ClientSize.Width - 319, 25);
            _connectButton.TabIndex = 5;
            _connectButton.Click += delegate { StartConnect(); };
            connectionGroup.Controls.Add(_connectButton);

            _scanButton = CreatePrimaryButton("开始扫描", 0, 25, 95);
            _scanButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _scanButton.Location = new Point(connectionGroup.ClientSize.Width - 191, 25);
            _scanButton.Enabled = false;
            _scanButton.Click += delegate { StartScan(); };
            connectionGroup.Controls.Add(_scanButton);

            _cancelButton = CreateSecondaryButton("停止", 0, 25, 66);
            _cancelButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _cancelButton.Location = new Point(connectionGroup.ClientSize.Width - 90, 25);
            _cancelButton.Enabled = false;
            _cancelButton.Click += delegate { RequestCancel(); };
            connectionGroup.Controls.Add(_cancelButton);

            _deviceLabel = CreateLabel(
                "尚未连接。请在手机文件管理“连接电脑/远程管理”中启动密码保护服务。",
                14,
                68);
            _deviceLabel.AutoSize = false;
            _deviceLabel.Size = new Size(connectionGroup.ClientSize.Width - 145, 22);
            _deviceLabel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            _deviceLabel.ForeColor = _muted;
            connectionGroup.Controls.Add(_deviceLabel);

            _deviceButton = CreateSecondaryButton("设备详情", 0, 63, 101);
            _deviceButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _deviceButton.Location = new Point(connectionGroup.ClientSize.Width - 116, 63);
            _deviceButton.Enabled = false;
            _deviceButton.Visible = false;
            _deviceButton.Click += delegate { ShowDeviceDetails(); };
            connectionGroup.Controls.Add(_deviceButton);

            _addressBox.TextChanged += ConnectionFieldChanged;
            _portBox.TextChanged += ConnectionFieldChanged;
            _userBox.TextChanged += ConnectionFieldChanged;
            _passwordBox.TextChanged += ConnectionFieldChanged;

            Panel tools = new Panel
            {
                Name = "ToolsPanel",
                Location = new Point(12, 200),
                Size = new Size(ClientSize.Width - 24, 40),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                BackColor = _background
            };
            Controls.Add(tools);
            tools.Controls.Add(CreateLabel("搜索", 2, 10));
            _searchBox = CreateTextBox(43, 5, 160);
            _searchBox.TextChanged += delegate { RefreshFilters(); };
            tools.Controls.Add(_searchBox);
            tools.Controls.Add(CreateLabel("类型", 218, 10));
            _typeFilter = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(257, 4),
                Size = new Size(112, 28)
            };
            _typeFilter.Items.Add("全部类型");
            _typeFilter.SelectedIndex = 0;
            _typeFilter.SelectedIndexChanged += delegate { RefreshFilters(); };
            tools.Controls.Add(_typeFilter);

            _selectedLabel = CreateLabel("已选 0 项", 385, 10);
            _selectedLabel.ForeColor = _blue;
            _selectedLabel.Font = new Font(Font, FontStyle.Bold);
            tools.Controls.Add(_selectedLabel);
            _visibleLabel = CreateLabel("显示 0 项", 474, 10);
            _visibleLabel.ForeColor = _muted;
            tools.Controls.Add(_visibleLabel);

            Button selectVisible = CreateSecondaryButton("全选当前", 0, 3, 94);
            selectVisible.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            selectVisible.Location = new Point(tools.ClientSize.Width - 290, 3);
            selectVisible.Click += delegate { SetVisibleSelection(true); };
            tools.Controls.Add(selectVisible);
            Button clearSelection = CreateSecondaryButton("清空选择", 0, 3, 94);
            clearSelection.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            clearSelection.Location = new Point(tools.ClientSize.Width - 188, 3);
            clearSelection.Click += delegate { SetAllSelection(false); };
            tools.Controls.Add(clearSelection);
            Button invertSelection = CreateSecondaryButton("反选", 0, 3, 74);
            invertSelection.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            invertSelection.Location = new Point(tools.ClientSize.Width - 86, 3);
            invertSelection.Click += delegate { InvertVisibleSelection(); };
            tools.Controls.Add(invertSelection);
            _refreshFoldersButton = CreateSecondaryButton("刷新目录", 0, 3, 86);
            _refreshFoldersButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _refreshFoldersButton.Location = new Point(tools.ClientSize.Width - 478, 3);
            _refreshFoldersButton.Enabled = false;
            _refreshFoldersButton.Click += delegate { RefreshPhoneFolders(); };
            tools.Controls.Add(_refreshFoldersButton);
            _refreshFilesButton = CreateSecondaryButton("刷新文件", 0, 3, 80);
            _refreshFilesButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _refreshFilesButton.Location = new Point(tools.ClientSize.Width - 384, 3);
            _refreshFilesButton.Enabled = false;
            _refreshFilesButton.Click += delegate { RefreshSelectedFolder(); };
            tools.Controls.Add(_refreshFilesButton);

            GroupBox destinationGroup = new GroupBox
            {
                Text = "2. 选择保存位置并传输",
                Location = new Point(12, ClientSize.Height - 178),
                Size = new Size(ClientSize.Width - 24, 154),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                BackColor = Color.White
            };
            Controls.Add(destinationGroup);

            destinationGroup.Controls.Add(CreateLabel("电脑文件夹", 14, 29));
            _destinationBox = CreateTextBox(91, 25, destinationGroup.ClientSize.Width - 322);
            _destinationBox.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            destinationGroup.Controls.Add(_destinationBox);
            _browseButton = CreateSecondaryButton("选择...", 0, 24, 78);
            _browseButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _browseButton.Location = new Point(destinationGroup.ClientSize.Width - 217, 24);
            _browseButton.Click += delegate { BrowseDestination(); };
            destinationGroup.Controls.Add(_browseButton);
            _openDestinationButton = CreateSecondaryButton("打开", 0, 24, 62);
            _openDestinationButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _openDestinationButton.Location = new Point(destinationGroup.ClientSize.Width - 131, 24);
            _openDestinationButton.Click += delegate { OpenDestination(); };
            destinationGroup.Controls.Add(_openDestinationButton);

            _preserveFolders = new CheckBox
            {
                Text = "保留手机相册目录",
                AutoSize = true,
                Checked = true,
                Location = new Point(14, 60)
            };
            destinationGroup.Controls.Add(_preserveFolders);

            destinationGroup.Controls.Add(CreateLabel("同名文件", 164, 61));
            _conflictPolicy = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(224, 56),
                Size = new Size(136, 28)
            };
            _conflictPolicy.Items.AddRange(new object[] { "自动重命名", "跳过", "覆盖" });
            _conflictPolicy.SelectedIndex = 0;
            destinationGroup.Controls.Add(_conflictPolicy);

            destinationGroup.Controls.Add(CreateLabel("操作", 378, 61));
            _copyMode = new RadioButton
            {
                Text = "复制",
                AutoSize = true,
                Checked = true,
                Location = new Point(414, 58)
            };
            _moveMode = new RadioButton
            {
                Text = "移动到电脑",
                AutoSize = true,
                Location = new Point(473, 58)
            };
            _copyMode.CheckedChanged += delegate { UpdateActionMode(); };
            _moveMode.CheckedChanged += delegate { UpdateActionMode(); };
            destinationGroup.Controls.Add(_copyMode);
            destinationGroup.Controls.Add(_moveMode);

            _reportButton = CreateSecondaryButton("打开扫描报告", 0, 56, 126);
            _reportButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _reportButton.Location = new Point(destinationGroup.ClientSize.Width - 282, 56);
            _reportButton.Enabled = false;
            _reportButton.Click += delegate { OpenLatestReport(); };
            destinationGroup.Controls.Add(_reportButton);

            _readSpeedLabel = CreateLabel("读取：--", 14, 91);
            _readSpeedLabel.AutoSize = false;
            _readSpeedLabel.Size = new Size(144, 20);
            _readSpeedLabel.ForeColor = _muted;
            destinationGroup.Controls.Add(_readSpeedLabel);
            _transferSpeedLabel = CreateLabel("传输：--", 164, 91);
            _transferSpeedLabel.AutoSize = false;
            _transferSpeedLabel.Size = new Size(148, 20);
            _transferSpeedLabel.ForeColor = _muted;
            destinationGroup.Controls.Add(_transferSpeedLabel);
            _writeSpeedLabel = CreateLabel("写入：--", 318, 91);
            _writeSpeedLabel.AutoSize = false;
            _writeSpeedLabel.Size = new Size(152, 20);
            _writeSpeedLabel.ForeColor = _muted;
            destinationGroup.Controls.Add(_writeSpeedLabel);

            _progress = new ThemeProgressBar
            {
                Location = new Point(480, 91),
                Size = new Size(destinationGroup.ClientSize.Width - 678, 20),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                Style = ProgressBarStyle.Continuous
            };
            destinationGroup.Controls.Add(_progress);
            _copyButton = CreatePrimaryButton("开始复制选中项", 0, 82, 170);
            _copyButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _copyButton.Location = new Point(destinationGroup.ClientSize.Width - 184, 82);
            _copyButton.Enabled = false;
            _copyButton.Click += delegate { BeginTransfer(SelectedItems(), _moveMode.Checked); };
            destinationGroup.Controls.Add(_copyButton);

            _warningLabel = new Label
            {
                Text = "FTP 为未加密局域网连接。复制不会删除手机文件；断线时会保留已完成项目并清理临时文件。",
                AutoSize = false,
                Location = new Point(14, 118),
                Size = new Size(destinationGroup.ClientSize.Width - 28, 25),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                ForeColor = Color.FromArgb(146, 64, 14)
            };
            destinationGroup.Controls.Add(_warningLabel);

            _split = new SplitContainer
            {
                Location = new Point(12, 245),
                Size = new Size(ClientSize.Width - 24, ClientSize.Height - 433),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                SplitterDistance = 330,
                BorderStyle = BorderStyle.None,
                BackColor = _background
            };
            Controls.Add(_split);
            _split.Panel1.Padding = new Padding(0, 0, 8, 0);
            _split.Panel2.Padding = new Padding(8, 0, 0, 0);

            Panel folderPanel = new Panel
            {
                Name = "FolderPanel",
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };
            _split.Panel1.Controls.Add(folderPanel);
            _folderTitleLabel = new Label
            {
                Dock = DockStyle.Top,
                Height = 35,
                Margin = new Padding(0),
                Text = "手机文件夹（勾选为优先扫描）",
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(8, 0, 0, 0),
                BackColor = Color.FromArgb(241, 245, 249),
                ForeColor = _navy,
                Font = new Font(Font, FontStyle.Bold)
            };
            folderPanel.Controls.Add(_folderTitleLabel);
            _folderDetailLabel = new TextBox
            {
                Dock = DockStyle.Bottom,
                Height = 68,
                Text = "选择文件夹后显示完整路径、媒体和大小信息。",
                BackColor = Color.FromArgb(248, 250, 252),
                ForeColor = _muted,
                BorderStyle = BorderStyle.FixedSingle,
                Multiline = true,
                ReadOnly = true,
                WordWrap = true,
                ScrollBars = ScrollBars.Vertical,
                Font = new Font("Microsoft YaHei UI", 8.8F, FontStyle.Regular, GraphicsUnit.Point)
            };
            folderPanel.Controls.Add(_folderDetailLabel);
            _folderTree = new TreeView
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.None,
                CheckBoxes = true,
                HideSelection = false,
                ShowLines = true,
                ShowPlusMinus = true,
                ItemHeight = 25,
                Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point)
            };
            _folderTree.TreeViewNodeSorter = new FolderNodeComparer();
            _folderTree.AfterSelect += FolderTree_AfterSelect;
            _folderTree.AfterCheck += FolderTree_AfterCheck;
            _folderTree.NodeMouseClick += delegate(object sender, TreeNodeMouseClickEventArgs e)
            {
                if (e.Button == MouseButtons.Right && e.Node != null)
                {
                    _folderTree.SelectedNode = e.Node;
                }
            };
            ContextMenuStrip folderMenu = new ContextMenuStrip();
            ToolStripMenuItem selectFolderFiles = new ToolStripMenuItem("选择此文件夹内全部文件");
            selectFolderFiles.Click += delegate { SelectAllItemsInSelectedFolder(); };
            ToolStripMenuItem copyFolder = new ToolStripMenuItem("复制此文件夹");
            copyFolder.Click += delegate { TransferSelectedFolder(false); };
            ToolStripMenuItem moveFolder = new ToolStripMenuItem("移动此文件夹");
            moveFolder.Click += delegate { TransferSelectedFolder(true); };
            folderMenu.Items.Add(selectFolderFiles);
            folderMenu.Items.Add(new ToolStripSeparator());
            folderMenu.Items.Add(copyFolder);
            folderMenu.Items.Add(moveFolder);
            _folderTree.ContextMenuStrip = folderMenu;
            folderPanel.Controls.Add(_folderTree);
            _folderDetailLabel.BringToFront();
            _folderTree.BringToFront();
            _folderTitleLabel.BringToFront();

            Panel mediaPanel = new Panel
            {
                Name = "MediaPanel",
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };
            _split.Panel2.Controls.Add(mediaPanel);
            _grid = new BufferedDataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                ReadOnly = false,
                RowHeadersVisible = false,
                MultiSelect = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                EditMode = DataGridViewEditMode.EditProgrammatically,
                AutoGenerateColumns = false,
                GridColor = Color.FromArgb(226, 232, 240),
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                ColumnHeadersHeight = 35,
                RowTemplate = { Height = 29 }
            };
            _grid.DefaultCellStyle.Padding = new Padding(4, 0, 4, 0);
            _grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(219, 234, 254);
            _grid.DefaultCellStyle.SelectionForeColor = _navy;
            _grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
            _grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(241, 245, 249);
            _grid.ColumnHeadersDefaultCellStyle.ForeColor = _navy;
            _grid.ColumnHeadersDefaultCellStyle.Font = new Font(Font, FontStyle.Bold);
            _grid.EnableHeadersVisualStyles = false;
            _grid.CellContentClick += Grid_CellContentClick;
            _grid.CellValueChanged += Grid_CellValueChanged;
            _grid.CellDoubleClick += Grid_CellDoubleClick;
            _grid.CellMouseDown += Grid_CellMouseDown;
            _grid.ColumnHeaderMouseClick += Grid_ColumnHeaderMouseClick;
            mediaPanel.Controls.Add(_grid);

            AddGridColumn("选择", 46, DataGridViewAutoSizeColumnMode.None, false);
            AddGridColumn("类型", 58, DataGridViewAutoSizeColumnMode.None, true);
            AddGridColumn("文件名", 220, DataGridViewAutoSizeColumnMode.Fill, true);
            AddGridColumn("扩展名", 62, DataGridViewAutoSizeColumnMode.None, true);
            AddGridColumn("大小", 82, DataGridViewAutoSizeColumnMode.None, true);
            AddGridColumn("修改时间", 132, DataGridViewAutoSizeColumnMode.None, true);
            AddGridColumn("手机位置", 300, DataGridViewAutoSizeColumnMode.Fill, true);
            foreach (DataGridViewColumn column in _grid.Columns)
            {
                column.SortMode = column.Index == 0
                    ? DataGridViewColumnSortMode.NotSortable
                    : DataGridViewColumnSortMode.Programmatic;
            }
            _grid.Columns[1].HeaderCell.ToolTipText = "按文件类型排序";
            _grid.Columns[2].HeaderCell.ToolTipText = "按文件名排序";
            _grid.Columns[3].HeaderCell.ToolTipText = "按扩展名排序";
            _grid.Columns[4].HeaderCell.ToolTipText = "按文件大小排序";
            _grid.Columns[5].HeaderCell.ToolTipText = "按修改时间排序";
            _grid.Columns[6].HeaderCell.ToolTipText = "按手机路径排序";
            _grid.Columns[1].Frozen = true;
            _grid.Columns[2].Frozen = true;
            _grid.Columns[2].FillWeight = 29;
            _grid.Columns[6].FillWeight = 38;
            _grid.Columns[1].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            _grid.Columns[3].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            _grid.Columns[4].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

            _gridMenu = new ContextMenuStrip();
            ToolStripMenuItem copyOne = new ToolStripMenuItem("立即复制此文件");
            copyOne.Click += delegate { TransferCurrentRow(false); };
            ToolStripMenuItem moveOne = new ToolStripMenuItem("立即移动此文件");
            moveOne.Click += delegate { TransferCurrentRow(true); };
            ToolStripMenuItem openOne = new ToolStripMenuItem("下载并打开");
            openOne.Click += delegate { PreviewCurrentRow(); };
            _gridMenu.Items.Add(copyOne);
            _gridMenu.Items.Add(moveOne);
            _gridMenu.Items.Add(openOne);
            _grid.ContextMenuStrip = _gridMenu;

            StatusStrip statusStrip = new StatusStrip
            {
                SizingGrip = false,
                BackColor = Color.White
            };
            _statusLabel = new ToolStripStatusLabel("就绪")
            {
                Spring = true,
                TextAlign = ContentAlignment.MiddleLeft
            };
            _progressLabel = new ToolStripStatusLabel("");
            _scanCountLabel = new ToolStripStatusLabel("")
            {
                Visible = false
            };
            _scanProgress = new ThemeProgressBar
            {
                Size = new Size(120, 6),
                Style = ProgressBarStyle.Marquee,
                MarqueeAnimationSpeed = 24,
                DarkMode = _darkTheme
            };
            _scanProgressHost = new ToolStripControlHost(_scanProgress)
            {
                AutoSize = false,
                Size = new Size(126, 8),
                Visible = false
            };
            statusStrip.Items.Add(_statusLabel);
            statusStrip.Items.Add(_scanCountLabel);
            statusStrip.Items.Add(_scanProgressHost);
            statusStrip.Items.Add(_progressLabel);
            Controls.Add(statusStrip);

            _notificationPanel = new Panel
            {
                Name = "NotificationPanel",
                Size = new Size(500, 92),
                Visible = false,
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.White
            };
            _notificationTitle = new Label
            {
                Location = new Point(14, 10),
                AutoSize = true,
                Font = new Font(Font, FontStyle.Bold),
                ForeColor = _navy
            };
            _notificationMessage = new TextBox
            {
                Location = new Point(14, 34),
                Size = new Size(470, 46),
                Multiline = true,
                ReadOnly = true,
                WordWrap = true,
                ScrollBars = ScrollBars.Vertical,
                BorderStyle = BorderStyle.None,
                BackColor = Color.White,
                ForeColor = _navy
            };
            Button noticeClose = new Button
            {
                Text = "×",
                Size = new Size(30, 28),
                Location = new Point(466, 3),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                ForeColor = _muted,
                TabStop = false
            };
            noticeClose.FlatAppearance.BorderSize = 0;
            noticeClose.Click += delegate { HideInAppNotification(); };
            _notificationPanel.Controls.Add(_notificationTitle);
            _notificationPanel.Controls.Add(_notificationMessage);
            _notificationPanel.Controls.Add(noticeClose);
            Controls.Add(_notificationPanel);
            _notificationPanel.BringToFront();
            _notificationTimer = new System.Windows.Forms.Timer { Interval = 7000 };
            _notificationTimer.Tick += delegate
            {
                if (_notificationAutoHide)
                {
                    HideInAppNotification();
                }
            };
            Resize += delegate { PositionNotificationPanel(); };
            UpdateActionMode();
        }

        private void StartConnect()
        {
            if (_busy)
            {
                return;
            }
            string error;
            ConnectionSpec spec;
            if (!TryParseConnection(out spec, out error))
            {
                MessageBox.Show(this, error, "连接参数", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            _connection = null;
            _device = null;
            _initialListing = null;
            _folderOperationMode = false;
            _folderOperationPaths.Clear();
            _folderTitleLabel.Text = "手机文件夹（扫描前勾选 = 优先扫描）";
            ResetSpeedLabels();
            _report = null;
            _lastReport = null;
            _items.Clear();
            _itemPaths.Clear();
            _grid.Rows.Clear();
            ResetFolderTree("正在读取手机文件夹...");
            RebuildTypeOptions();
            _deviceButton.Enabled = false;
            _refreshFoldersButton.Enabled = false;
            _refreshFilesButton.Enabled = false;
            _deviceButton.Visible = false;
            _scanButton.Enabled = false;
            _reportButton.Enabled = false;
            _cancelRequested = false;
            SetScanIndicatorVisible(false);
            _scanCountLabel.Visible = false;
            _busy = true;
            _workKind = WorkKind.Connecting;
            SetBusyState();
            SetStatus("正在连接 " + spec.Host + "...");
            _deviceLabel.Text = "正在连接手机 FTP 服务...";
            _deviceLabel.ForeColor = _muted;
            AppendLog("开始连接，目标 " + spec.Host + "。");
            ConnectionSpec copy = spec;
            _worker = new Thread(new ThreadStart(delegate { ConnectWorker(copy); }));
            _worker.IsBackground = true;
            _worker.Start();
        }

        private void ConnectWorker(ConnectionSpec spec)
        {
            FtpClient selected = null;
            try
            {
                List<string> failures = new List<string>();
                foreach (int port in PortCandidates(spec.Port))
                {
                    if (_cancelRequested)
                    {
                        return;
                    }
                    FtpClient client = new FtpClient(spec.Host, port, spec.User, spec.Password);
                    _activeClient = client;
                    try
                    {
                        UpdateStatus("正在尝试 FTP 端口 " + port + "...");
                        client.Connect();
                        selected = client;
                        spec.Port = port;
                        break;
                    }
                    catch (OperationCanceledException)
                    {
                        client.Dispose();
                        return;
                    }
                    catch (FtpException ex)
                    {
                        failures.Add(port + "：" + ex.Message.Split('\n')[0]);
                        client.Dispose();
                        if (ex.Code == 530 || ex.Code == 531 || ex.Code == 532)
                        {
                            break;
                        }
                    }
                    catch (Exception ex)
                    {
                        failures.Add(port + "：" + FriendlyNetworkError(ex));
                        client.Dispose();
                    }
                }
                if (selected == null)
                {
                    PostUi(delegate
                    {
                        FinishConnectError(
                            "无法连接手机的 FTP 远程管理。\n\n" +
                            String.Join("\n", failures.ToArray()) +
                            "\n\n请确认手机服务已启动、手机与电脑在同一 Wi-Fi，" +
                            "账号密码正确，并关闭路由器的 AP/访客网络隔离。");
                    });
                    return;
                }

                UpdateStatus("已连接，正在读取设备信息...");
                DeviceInfo device = PhoneScanner.DetectDevice(selected);
                UpdateStatus("正在读取顶层文件夹...");
                InitialPhoneListing listing = PhoneScanner.BrowseRoot(selected, device);
                ConnectionSpec resolved = new ConnectionSpec
                {
                    Host = spec.Host,
                    Port = spec.Port,
                    User = spec.User,
                    Password = spec.Password
                };
                PostUi(delegate { FinishConnectSuccess(listing, resolved); });
            }
            catch (Exception ex)
            {
                if (!_cancelRequested)
                {
                    string message = ex is FtpException
                        ? ex.Message
                        : FriendlyNetworkError(ex);
                    AppendLog("连接失败：" + ex);
                    PostUi(delegate { FinishConnectError(message); });
                }
                else
                {
                    PostUi(delegate { FinishConnectCancelled(); });
                }
            }
            finally
            {
                if (selected != null)
                {
                    selected.Dispose();
                }
                _activeClient = null;
            }
        }

        private void FinishConnectSuccess(InitialPhoneListing listing, ConnectionSpec spec)
        {
            _connection = spec;
            _device = listing.Device;
            _initialListing = listing;
            _busy = false;
            _workKind = WorkKind.None;
            SetBusyState();
            PopulateInitialTree(listing);
            foreach (MediaItem item in listing.RootMedia)
            {
                AddMediaRow(item);
            }
            RefreshTypeOptions();
            RefreshFilters();
            _deviceButton.Enabled = true;
            _refreshFoldersButton.Enabled = true;
            _refreshFilesButton.Enabled = true;
            _deviceButton.Visible = true;
            _scanButton.Enabled = true;
            string systemVersion = String.IsNullOrWhiteSpace(_device.SystemVersion)
                ? ""
                : " · " + _device.SystemVersion;
            _deviceLabel.Text = String.Format(
                CultureInfo.CurrentCulture,
                "连接成功：{0} · {1}{2} · {3} · 顶层文件夹 {4} 个",
                _device.DisplayName(),
                _device.SystemName(),
                systemVersion,
                _device.Endpoint,
                listing.Folders.Count);
            _deviceLabel.ForeColor = _green;
            SetStatus("连接成功。可勾选需要优先扫描的文件夹，然后点击“开始扫描”。");
            ShowConnectionSuccess(listing);
            AppendLog("连接成功，设备=" + _device.DisplayName() + "，顶层文件夹=" + listing.Folders.Count);
            if (_prefillAutoStart)
            {
                _prefillAutoStart = false;
                BeginInvoke(new Action(StartScan));
            }
        }

        private void ShowConnectionSuccess(InitialPhoneListing listing)
        {
            if (_suppressDialogs)
            {
                return;
            }
            string modelNote = String.IsNullOrWhiteSpace(_device.Model)
                ? "\n型号/系统属性未被手机 FTP 开放。小米远程管理通常只共享存储目录，这不影响扫描。"
                : "";
            MessageBox.Show(
                this,
                "已成功连接手机。\n\n" +
                "设备：" + _device.DisplayName() + "\n" +
                "系统：" + _device.SystemName() +
                (String.IsNullOrWhiteSpace(_device.SystemVersion) ? "" : " / " + _device.SystemVersion) + "\n" +
                "地址：" + _device.Endpoint + "\n" +
                "顶层文件夹：" + listing.Folders.Count + " 个\n\n" +
                "可勾选文件夹作为优先扫描对象；未勾选的文件夹也会在后续自动扫描。" +
                modelNote,
                "连接成功",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        private void FinishConnectError(string message)
        {
            _busy = false;
            _workKind = WorkKind.None;
            SetBusyState();
            _deviceLabel.Text = "连接失败。请检查远程管理服务、IP、端口和账号密码。";
            _deviceLabel.ForeColor = _red;
            SetStatus("连接失败");
            ResetFolderTree("未连接");
            MessageBox.Show(this, message, "连接失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
            if (_closingAfterWork)
            {
                Close();
            }
        }

        private void FinishConnectCancelled()
        {
            _busy = false;
            _workKind = WorkKind.None;
            SetBusyState();
            _deviceLabel.Text = "连接已停止。";
            SetStatus("连接已停止。");
            ResetFolderTree("未连接");
            if (_closingAfterWork)
            {
                Close();
            }
        }

        private void RefreshPhoneFolders()
        {
            if (_busy || _connection == null)
            {
                return;
            }
            _cancelRequested = false;
            _busy = true;
            _workKind = WorkKind.Connecting;
            SetBusyState();
            SetStatus("正在刷新手机顶层文件夹...");
            ConnectionSpec spec = _connection;
            _worker = new Thread(new ThreadStart(delegate { RefreshFoldersWorker(spec); }));
            _worker.IsBackground = true;
            _worker.Start();
        }

        private void RefreshFoldersWorker(ConnectionSpec spec)
        {
            FtpClient client = null;
            try
            {
                client = new FtpClient(spec.Host, spec.Port, spec.User, spec.Password);
                _activeClient = client;
                client.Connect();
                DeviceInfo device = PhoneScanner.DetectDevice(client);
                InitialPhoneListing listing = PhoneScanner.BrowseRoot(client, device);
                PostUi(delegate { FinishRefreshFolders(listing); });
            }
            catch (Exception ex)
            {
                if (!_cancelRequested)
                {
                    string message = ex is FtpException ? ex.Message : FriendlyNetworkError(ex);
                    AppendLog("刷新手机目录失败：" + ex);
                    PostUi(delegate { FinishRefreshFoldersError(message); });
                }
                else
                {
                    PostUi(delegate
                    {
                        _busy = false;
                        _workKind = WorkKind.None;
                        SetBusyState();
                        SetStatus("刷新手机目录已停止。");
                    });
                }
            }
            finally
            {
                if (client != null)
                {
                    client.Dispose();
                }
                _activeClient = null;
            }
        }

        private void FinishRefreshFolders(InitialPhoneListing listing)
        {
            _busy = false;
            _workKind = WorkKind.None;
            _device = listing.Device;
            _initialListing = listing;
            PopulateInitialTree(listing);
            if (_report != null && _report.RootPath == "/")
            {
                foreach (FolderInfo folder in _report.Folders)
                {
                    bool belongsToCurrentTopLevel = folder.RemotePath == "/" ||
                        listing.Folders.Any(top =>
                            folder.RemotePath.Equals(top.RemotePath, StringComparison.OrdinalIgnoreCase) ||
                            folder.RemotePath.StartsWith(
                                top.RemotePath + "/",
                                StringComparison.OrdinalIgnoreCase));
                    if (belongsToCurrentTopLevel)
                    {
                        AddOrUpdateFolderNode(folder);
                    }
                }
                UpdateFolderDetails(_selectedFolderPath);
            }
            SetBusyState();
            _deviceButton.Enabled = true;
            _refreshFoldersButton.Enabled = true;
            _refreshFilesButton.Enabled = true;
            _scanButton.Enabled = true;
            _deviceLabel.Text = String.Format(
                CultureInfo.CurrentCulture,
                "连接成功：{0} · {1} · {2} · 顶层文件夹 {3} 个",
                _device.DisplayName(),
                _device.SystemName(),
                _device.Endpoint,
                listing.Folders.Count);
            _deviceLabel.ForeColor = _green;
            SetStatus("手机文件夹已刷新，共读取 " + listing.Folders.Count + " 个顶层文件夹。现有扫描结果保持不变。");
        }

        private void FinishRefreshFoldersError(string message)
        {
            _busy = false;
            _workKind = WorkKind.None;
            SetBusyState();
            SetStatus("刷新手机目录失败");
            MessageBox.Show(this, message, "刷新手机目录失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private void RefreshSelectedFolder()
        {
            if (_busy || _connection == null)
            {
                return;
            }
            string folderPath = NormalizePath(_selectedFolderPath);
            FolderInfo selectedFolder;
            if (_folderData.TryGetValue(folderPath, out selectedFolder) &&
                (selectedFolder.IsExcluded || selectedFolder.IsLink))
            {
                MessageBox.Show(
                    this,
                    "该文件夹属于缓存、应用数据或符号链接，扫描时会被主动排除。",
                    "无法刷新",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            RemoveMediaUnder(folderPath);
            ResetFolderSubtree(folderPath);
            _refreshScanRoot = folderPath;
            _cancelRequested = false;
            _busy = true;
            _scanBusy = true;
            _folderOperationMode = true;
            _folderOperationPaths.Clear();
            _folderTitleLabel.Text = "手机文件夹（勾选 = 选择其中文件）";
            ResetSpeedLabels();
            _workKind = WorkKind.Scanning;
            _scanProgress.Style = ProgressBarStyle.Continuous;
            _scanProgress.Minimum = 0;
            _scanProgress.Maximum = 100;
            _scanProgress.Value = 0;
            SetScanIndicatorVisible(true);
            _scanCountLabel.Visible = true;
            _scanCountLabel.Text = "扫描：准备中";
            _scanPercent = 0;
            _progressLabel.Text = "";
            SetBusyState();
            SetStatus("正在刷新文件夹：" + folderPath);
            ConnectionSpec spec = _connection;
            _worker = new Thread(new ThreadStart(delegate
            {
                ScanWorker(spec, new List<string>(), folderPath);
            }));
            _worker.IsBackground = true;
            _worker.Start();
        }

        private void RemoveMediaUnder(string folderPath)
        {
            string normalized = NormalizePath(folderPath);
            for (int index = _grid.Rows.Count - 1; index >= 0; index--)
            {
                MediaItem item = _grid.Rows[index].Tag as MediaItem;
                if (item == null)
                {
                    continue;
                }
                bool inFolder = normalized == "/" ||
                    item.RemotePath.Equals(normalized, StringComparison.OrdinalIgnoreCase) ||
                    item.RemotePath.StartsWith(normalized + "/", StringComparison.OrdinalIgnoreCase);
                if (inFolder)
                {
                    _itemPaths.Remove(NormalizePath(item.RemotePath));
                    _items.Remove(item);
                    _grid.Rows.RemoveAt(index);
                }
            }
            UpdateSelectedCount();
        }

        private void ResetFolderSubtree(string folderPath)
        {
            string normalized = NormalizePath(folderPath);
            List<string> paths = _folderNodes.Keys
                .Where(path =>
                    path.Equals(normalized, StringComparison.OrdinalIgnoreCase) ||
                    path.StartsWith(normalized + "/", StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(path => path.Length)
                .ToList();
            foreach (string path in paths)
            {
                if (path.Equals(normalized, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                TreeNode node;
                if (_folderNodes.TryGetValue(path, out node) && node.Parent != null)
                {
                    node.Parent.Nodes.Remove(node);
                }
                _folderNodes.Remove(path);
                _folderData.Remove(path);
            }
            TreeNode selected;
            if (_folderNodes.TryGetValue(normalized, out selected))
            {
                selected.Nodes.Clear();
                selected.Text = (normalized == "/" ? "手机存储（全部）" : selected.Text.Split('·')[0].Trim()) +
                    " · 正在刷新";
                selected.ForeColor = _blue;
            }
            RefreshFilters();
        }

        private void StartScan()
        {
            if (_busy || _connection == null)
            {
                return;
            }
            List<string> priorityFolders = new List<string>();
            foreach (KeyValuePair<string, TreeNode> pair in _folderNodes)
            {
                if (pair.Key != "/" && pair.Value.Checked)
                {
                    priorityFolders.Add(pair.Key);
                }
            }

            _items.Clear();
            _itemPaths.Clear();
            _grid.Rows.Clear();
            _report = null;
            _refreshScanRoot = null;
            _lastReport = null;
            _reportButton.Enabled = false;
            _selectedFolderPath = "/";
            RebuildTypeOptions();
            ResetTopLevelTreeForScan();
            _cancelRequested = false;
            _busy = true;
            _scanBusy = true;
            _folderOperationMode = true;
            _folderOperationPaths.Clear();
            _folderTitleLabel.Text = "手机文件夹（勾选 = 选择其中文件）";
            ResetSpeedLabels();
            _workKind = WorkKind.Scanning;
            _scanProgress.Style = ProgressBarStyle.Continuous;
            _scanProgress.Minimum = 0;
            _scanProgress.Maximum = 100;
            _scanProgress.Value = 0;
            SetScanIndicatorVisible(true);
            _scanCountLabel.Visible = true;
            _scanCountLabel.Text = "扫描：准备中";
            _scanPercent = 0;
            _progressLabel.Text = "";
            SetBusyState();
            SetStatus(
                priorityFolders.Count > 0
                    ? "正在优先扫描勾选文件夹，然后自动扫描其余文件夹..."
                    : "正在按媒体文件夹优先扫描，其余文件夹最后自动补充...");
            ConnectionSpec spec = _connection;
            List<string> priorityCopy = priorityFolders;
            _worker = new Thread(new ThreadStart(delegate { ScanWorker(spec, priorityCopy, "/"); }));
            _worker.IsBackground = true;
            _worker.Start();
        }

        private void ScanWorker(ConnectionSpec spec, List<string> priorityFolders, string startFolder)
        {
            FtpClient client = null;
            try
            {
                client = new FtpClient(spec.Host, spec.Port, spec.User, spec.Password);
                _activeClient = client;
                _scanClient = client;
                client.Connect();
                ScanCallbacks callbacks = new ScanCallbacks
                {
                    FolderDiscovered = delegate(FolderInfo folder)
                    {
                        PostUi(delegate { AddOrUpdateFolderNode(folder); });
                    },
                    FolderUpdated = delegate(FolderInfo folder)
                    {
                        PostUi(delegate { UpdateFolderNode(folder); });
                    },
                    MediaFound = delegate(MediaItem item)
                    {
                        PostUi(delegate { AddOrUpdateMediaRow(item); });
                    },
                    Progress = delegate(ScanProgress progress)
                    {
                        PostUi(delegate
                        {
                            _scanPercent = Math.Max(_scanPercent, progress.EstimatedPercent);
                            _scanProgress.Style = ProgressBarStyle.Continuous;
                            _scanProgress.Value = Math.Min(100, _scanPercent);
                            _scanCountLabel.Visible = true;
                            _scanCountLabel.Text = String.Format(
                                CultureInfo.CurrentCulture,
                                "扫描：约 {0}% · {1} 文件夹 / {2} 文件 / {3} 问题",
                                _scanPercent,
                                progress.FolderCount,
                                progress.MediaCount,
                                progress.ErrorCount);
                            SetStatus(String.Format(
                                CultureInfo.CurrentCulture,
                                "正在扫描第 {0} 个文件夹 · 已发现文件 {1} 个 · 读取问题 {2} 个",
                                progress.FolderCount,
                                progress.MediaCount,
                                progress.ErrorCount));
                        });
                    }
                };
                ScanReport report = PhoneScanner.ScanIncremental(
                    client,
                    priorityFolders,
                    callbacks,
                    delegate { return _cancelRequested; },
                    startFolder);
                PostUi(delegate { FinishScan(report); });
            }
            catch (Exception ex)
            {
                if (!_cancelRequested)
                {
                    string message = ex is FtpException
                        ? ex.Message
                        : FriendlyNetworkError(ex);
                    AppendLog("扫描失败：" + ex);
                    PostUi(delegate { FinishScanError(message); });
                }
                else
                {
                    PostUi(delegate { FinishScanCancelledWithoutReport(); });
                }
            }
            finally
            {
                if (client != null)
                {
                    client.Dispose();
                }
                if (_scanClient == client)
                {
                    _scanClient = null;
                }
                _activeClient = null;
            }
        }

        private void FinishScan(ScanReport report)
        {
            if (!String.IsNullOrWhiteSpace(_refreshScanRoot))
            {
                string refreshedRoot = _refreshScanRoot;
                _refreshScanRoot = null;
                _scanBusy = false;
                _busy = _transferBusy;
                _workKind = _transferBusy ? WorkKind.Transferring : WorkKind.None;
                _scanProgress.Value = 100;
                SetScanIndicatorVisible(false);
                _scanCountLabel.Text = String.Format(
                    CultureInfo.CurrentCulture,
                    "刷新完成：100% · {0} 文件夹 / {1} 文件",
                    report.Folders.Count,
                    report.Media.Count);
                foreach (FolderInfo folder in report.Folders)
                {
                    AddOrUpdateFolderNode(folder);
                }
                RefreshTypeOptions();
                if (_sortColumnIndex >= 0)
                {
                    ApplyMediaSort();
                }
                else
                {
                    RefreshFilters();
                }
                SetBusyState();
                SetStatus(String.Format(
                    CultureInfo.CurrentCulture,
                    "文件夹刷新完成：{0} · {1} 个子文件夹 · {2} 个文件 · 读取问题 {3} 个。",
                    refreshedRoot,
                    report.Folders.Count,
                    report.Media.Count,
                    report.Errors.Count));
                if (!_suppressDialogs && report.Errors.Count > 0)
                {
                    MessageBox.Show(
                        this,
                        "文件夹已刷新，但有 " + report.Errors.Count + " 个读取问题：\n\n" +
                        String.Join("\n", report.Errors.Take(5).ToArray()),
                        "刷新完成，部分失败",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                }
                if (_closingAfterWork)
                {
                    Close();
                }
                return;
            }
            _scanBusy = false;
            _busy = _transferBusy;
            _workKind = _transferBusy ? WorkKind.Transferring : WorkKind.None;
            _report = report;
            _scanProgress.Value = 100;
            SetScanIndicatorVisible(false);
            _scanCountLabel.Text = String.Format(
                CultureInfo.CurrentCulture,
                "扫描完成：100% · {0} 文件夹 / {1} 文件",
                report.Folders.Count,
                report.Media.Count);
            foreach (FolderInfo folder in report.Folders)
            {
                AddOrUpdateFolderNode(folder);
            }
            RefreshTypeOptions();
            if (_sortColumnIndex >= 0)
            {
                ApplyMediaSort();
            }
            else
            {
                RefreshFilters();
            }
            ApplyPrefilledFolderSelection();
            SetBusyState();
            SaveReportAutomatically();
            int emptyFolders = report.Folders.Count(folder =>
                !folder.IsExcluded && !folder.IsLink && folder.MediaCount == 0);
            if (!_transferBusy)
            {
                SetStatus(String.Format(
                CultureInfo.CurrentCulture,
                "{0}：{1} 个文件夹，{2} 个媒体文件；无媒体文件夹 {3} 个，读取问题 {4} 个。",
                report.Cancelled ? "扫描已停止" : "扫描完成",
                report.Folders.Count,
                report.Media.Count,
                emptyFolders,
                report.Errors.Count));
            }
            if (!_suppressDialogs && report.Errors.Count > 0)
            {
                StringBuilder errorMessage = new StringBuilder();
                errorMessage.AppendLine("扫描完成，但有 " + report.Errors.Count + " 个文件夹读取失败。");
                errorMessage.AppendLine();
                foreach (string error in report.Errors.Take(5))
                {
                    errorMessage.AppendLine("• " + error);
                }
                if (report.Errors.Count > 5)
                {
                    errorMessage.AppendLine("其余问题已写入扫描报告。");
                }
                if (_lastReport != null)
                {
                    errorMessage.AppendLine();
                    errorMessage.AppendLine("报告：" + _lastReport.TextPath);
                }
                MessageBox.Show(
                    this,
                    errorMessage.ToString(),
                    "部分文件夹读取失败",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
            else if (!_suppressDialogs && report.Media.Count == 0 && !report.Cancelled)
            {
                MessageBox.Show(
                    this,
                    "扫描完成，但没有发现图片、视频或音频。\n\n" +
                    "可在左侧展开文件夹查看扫描结果，或打开扫描报告核对无媒体文件夹。" +
                    "缓存和 Android/data 等应用目录会被主动排除。",
                    "扫描结果",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            if (_closingAfterWork)
            {
                Close();
            }
        }

        private void FinishScanError(string message)
        {
            _refreshScanRoot = null;
            _scanBusy = false;
            _busy = _transferBusy;
            _workKind = _transferBusy ? WorkKind.Transferring : WorkKind.None;
            SetScanIndicatorVisible(false);
            _scanCountLabel.Text = "扫描失败";
            SetBusyState();
            SetStatus("扫描失败");
            MessageBox.Show(this, message, "扫描失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
            if (_closingAfterWork)
            {
                Close();
            }
        }

        private void FinishScanCancelledWithoutReport()
        {
            _refreshScanRoot = null;
            _scanBusy = false;
            _busy = _transferBusy;
            _workKind = _transferBusy ? WorkKind.Transferring : WorkKind.None;
            SetScanIndicatorVisible(false);
            _scanCountLabel.Text = "扫描已停止";
            SetBusyState();
            SetStatus("扫描已停止，已发现的内容仍保留在列表中。");
            if (_closingAfterWork)
            {
                Close();
            }
        }

        private void PopulateInitialTree(InitialPhoneListing listing)
        {
            _suppressTreeChecks = true;
            _folderTree.BeginUpdate();
            try
            {
                _folderTree.Nodes.Clear();
                _folderNodes.Clear();
                _folderData.Clear();
                TreeNode root = new TreeNode("手机存储（全部）")
                {
                    Name = "/",
                    Tag = "/",
                    Checked = false,
                    ToolTipText = "/"
                };
                _folderTree.Nodes.Add(root);
                _folderNodes["/"] = root;
                foreach (FolderInfo folder in listing.Folders)
                {
                    _folderData[folder.RemotePath] = folder;
                    TreeNode node = new TreeNode(FormatFolderNode(folder))
                    {
                        Name = folder.RemotePath,
                        Tag = folder.RemotePath,
                        ToolTipText = folder.RemotePath
                    };
                    root.Nodes.Add(node);
                    _folderNodes[folder.RemotePath] = node;
                    ApplyFolderNodeStyle(node, folder);
                }
                root.Expand();
                _folderTree.SelectedNode = root;
            }
            finally
            {
                _folderTree.EndUpdate();
                _suppressTreeChecks = false;
            }
        }

        private void ResetFolderTree(string rootText)
        {
            _suppressTreeChecks = true;
            _folderNodes.Clear();
            _folderData.Clear();
            _folderTree.Nodes.Clear();
            TreeNode root = new TreeNode(rootText) { Name = "/", Tag = "/", ToolTipText = "/" };
            _folderTree.Nodes.Add(root);
            _folderNodes["/"] = root;
            _selectedFolderPath = "/";
            _suppressTreeChecks = false;
        }

        private void ResetTopLevelTreeForScan()
        {
            if (_initialListing == null)
            {
                ResetFolderTree("正在扫描...");
                return;
            }
            _suppressTreeChecks = true;
            _folderTree.BeginUpdate();
            try
            {
                _folderTree.Nodes.Clear();
                _folderNodes.Clear();
                _folderData.Clear();
                TreeNode root = new TreeNode("手机存储（全部）")
                {
                    Name = "/",
                    Tag = "/",
                    Checked = false,
                    ToolTipText = "/"
                };
                _folderTree.Nodes.Add(root);
                _folderNodes["/"] = root;
                foreach (FolderInfo template in _initialListing.Folders)
                {
                    FolderInfo folder = new FolderInfo
                    {
                        Name = template.Name,
                        RemotePath = template.RemotePath,
                        ParentPath = "/",
                        Depth = 1,
                        Modified = template.Modified,
                        IsExcluded = template.IsExcluded,
                        IsLink = template.IsLink,
                        IsScanned = template.IsExcluded || template.IsLink,
                        Status = template.Status
                    };
                    TreeNode node = new TreeNode(FormatFolderNode(folder))
                    {
                        Name = folder.RemotePath,
                        Tag = folder.RemotePath,
                        ToolTipText = folder.RemotePath
                    };
                    root.Nodes.Add(node);
                    _folderNodes[folder.RemotePath] = node;
                    _folderData[folder.RemotePath] = folder;
                    ApplyFolderNodeStyle(node, folder);
                }
                root.Expand();
                _folderTree.SelectedNode = root;
            }
            finally
            {
                _folderTree.EndUpdate();
                _suppressTreeChecks = false;
            }
        }

        private void AddOrUpdateFolderNode(FolderInfo folder)
        {
            if (folder == null)
            {
                return;
            }
            string path = NormalizePath(folder.RemotePath);
            _folderData[path] = folder;
            TreeNode node;
            if (!_folderNodes.TryGetValue(path, out node))
            {
                string parentPath = path == "/" ? "" : NormalizePath(folder.ParentPath);
                TreeNode parent;
                if (parentPath.Length == 0 || !_folderNodes.TryGetValue(parentPath, out parent))
                {
                    parent = _folderNodes.ContainsKey("/") ? _folderNodes["/"] : null;
                }
                if (parent == null)
                {
                    return;
                }
                node = new TreeNode(FormatFolderNode(folder))
                {
                    Name = path,
                    Tag = path,
                    ToolTipText = path
                };
                parent.Nodes.Add(node);
                _folderNodes[path] = node;
                if (_folderOperationMode &&
                    path != "/" &&
                    IsPathUnderOperationFolders(path))
                {
                    _suppressTreeChecks = true;
                    node.Checked = true;
                    _suppressTreeChecks = false;
                }
            }
            node.Tag = path;
            node.Text = path == "/" ? "手机存储（全部） · " + FolderSummary(folder, true) : FormatFolderNode(folder);
            node.ToolTipText = folder.RemotePath +
                (String.IsNullOrWhiteSpace(folder.ErrorMessage) ? "" : "\n" + folder.ErrorMessage);
            ApplyFolderNodeStyle(node, folder);
            if (_selectedFolderPath == path)
            {
                UpdateFolderDetails(path);
            }
        }

        private void UpdateFolderNode(FolderInfo folder)
        {
            if (folder == null)
            {
                return;
            }
            string path = NormalizePath(folder.RemotePath);
            _folderData[path] = folder;
            TreeNode node;
            if (_folderNodes.TryGetValue(path, out node))
            {
                node.Text = path == "/" ? "手机存储（全部） · " + FolderSummary(folder, true) : FormatFolderNode(folder);
                node.ToolTipText = folder.RemotePath +
                    (String.IsNullOrWhiteSpace(folder.ErrorMessage) ? "" : "\n" + folder.ErrorMessage);
                ApplyFolderNodeStyle(node, folder);
                if (_selectedFolderPath == path)
                {
                    UpdateFolderDetails(path);
                }
            }
            else
            {
                AddOrUpdateFolderNode(folder);
            }
        }

        private static string FormatFolderNode(FolderInfo folder)
        {
            return folder.Name + " · " + FolderSummary(folder, false);
        }

        private static string FolderSummary(FolderInfo folder, bool root)
        {
            if (folder.IsExcluded)
            {
                return "已排除 · 大小未读取";
            }
            if (folder.IsLink)
            {
                return "符号链接已跳过 · 大小未读取";
            }
            if (folder.IsError)
            {
                return "读取失败 · 大小未知";
            }
            if (!folder.IsScanned)
            {
                return folder.IsDeferred ? "稍后扫描 · 大小待计算" : "待扫描 · 大小待计算";
            }
            if (folder.MediaCount == 0)
            {
                return "无媒体 · 总 " + MediaRules.FormatSize(folder.TotalFileBytes);
            }
            return folder.MediaCount + " 个媒体 · 文件夹大小 " +
                MediaRules.FormatSize(folder.TotalFileBytes);
        }

        private void ApplyFolderNodeStyle(TreeNode node, FolderInfo folder)
        {
            if (folder.IsExcluded || folder.IsLink)
            {
                node.ForeColor = _muted;
            }
            else if (folder.IsError)
            {
                node.ForeColor = _red;
            }
            else if (folder.MediaCount > 0)
            {
                node.ForeColor = _green;
            }
            else
            {
                node.ForeColor = _navy;
            }
        }

        private void FolderTree_AfterSelect(object sender, TreeViewEventArgs e)
        {
            if (e.Node == null || e.Node.Tag == null)
            {
                _selectedFolderPath = "/";
            }
            else
            {
                _selectedFolderPath = NormalizePath(Convert.ToString(e.Node.Tag, CultureInfo.InvariantCulture));
            }
            UpdateFolderDetails(_selectedFolderPath);
            RefreshFilters();
        }

        private void UpdateFolderDetails(string path)
        {
            if (_folderDetailLabel == null)
            {
                return;
            }
            FolderInfo folder;
            if (!_folderData.TryGetValue(NormalizePath(path), out folder))
            {
                _folderDetailLabel.Text = "选择文件夹后显示完整路径、媒体和大小信息。";
                _folderDetailLabel.ForeColor = _muted;
                return;
            }
            string size = folder.MediaCount > 0
                ? "媒体：" + folder.MediaCount + " 个 | 媒体大小：" +
                    MediaRules.FormatSize(folder.MediaBytes) +
                    " | 文件夹总大小：" + MediaRules.FormatSize(folder.TotalFileBytes)
                : "媒体：0 个 | 文件夹总大小：" +
                    MediaRules.FormatSize(folder.TotalFileBytes);
            _folderDetailLabel.Text =
                folder.RemotePath + Environment.NewLine +
                size + Environment.NewLine +
                "状态：" + folder.Status +
                (String.IsNullOrWhiteSpace(folder.ErrorMessage)
                    ? ""
                    : Environment.NewLine + "问题：" + folder.ErrorMessage);
            _folderDetailLabel.SelectionStart = 0;
            _folderDetailLabel.SelectionLength = 0;
            _folderDetailLabel.ForeColor = folder.IsError
                ? _red
                : folder.MediaCount > 0 ? _green : _muted;
        }

        private void FolderTree_AfterCheck(object sender, TreeViewEventArgs e)
        {
            if (_suppressTreeChecks)
            {
                return;
            }
            string path = NormalizePath(Convert.ToString(e.Node.Tag, CultureInfo.InvariantCulture));
            if (!_folderOperationMode)
            {
                if (path == "/")
                {
                    _suppressTreeChecks = true;
                    e.Node.Checked = false;
                    _suppressTreeChecks = false;
                    return;
                }
                SetStatus(e.Node.Checked
                    ? "已将 " + path + " 设为优先扫描。"
                    : "已取消该文件夹的优先扫描；它仍会在后续自动扫描。");
                return;
            }

            string affectedRoot = path;
            _suppressTreeChecks = true;
            try
            {
                if (e.Node.Checked)
                {
                    AddFolderSelectionRecursive(e.Node);
                }
                else
                {
                    RemoveFolderSelectionRecursive(e.Node);
                    TreeNode ancestor = e.Node.Parent;
                    while (ancestor != null)
                    {
                        string ancestorPath = NormalizePath(
                            Convert.ToString(ancestor.Tag, CultureInfo.InvariantCulture));
                        if (ancestorPath != "/" || affectedRoot != "/")
                        {
                            ancestor.Checked = false;
                            _folderOperationPaths.Remove(ancestorPath);
                            affectedRoot = ancestorPath;
                        }
                        ancestor = ancestor.Parent;
                    }
                }
            }
            finally
            {
                _suppressTreeChecks = false;
            }
            ApplyFolderSelectionToVisibleRows(affectedRoot);
            SetStatus(e.Node.Checked
                ? "已勾选文件夹 " + path + "，其中已发现和后续发现的文件都会加入选择。"
                : "已取消文件夹 " + path + " 的文件选择。");
        }

        private void AddFolderSelectionRecursive(TreeNode node)
        {
            string path = NormalizePath(Convert.ToString(node.Tag, CultureInfo.InvariantCulture));
            node.Checked = true;
            _folderOperationPaths.Add(path);
            foreach (TreeNode child in node.Nodes)
            {
                AddFolderSelectionRecursive(child);
            }
        }

        private void RemoveFolderSelectionRecursive(TreeNode node)
        {
            string path = NormalizePath(Convert.ToString(node.Tag, CultureInfo.InvariantCulture));
            node.Checked = false;
            _folderOperationPaths.Remove(path);
            foreach (TreeNode child in node.Nodes)
            {
                RemoveFolderSelectionRecursive(child);
            }
        }

        private bool IsPathUnderOperationFolders(string path)
        {
            string normalized = NormalizePath(path);
            return _folderOperationPaths.Any(folder =>
                folder == "/" ||
                normalized.Equals(folder, StringComparison.OrdinalIgnoreCase) ||
                normalized.StartsWith(folder + "/", StringComparison.OrdinalIgnoreCase));
        }

        private void ApplyFolderSelectionToVisibleRows(string affectedRoot)
        {
            string root = NormalizePath(affectedRoot);
            _suppressGridEvents = true;
            try
            {
                foreach (DataGridViewRow row in _grid.Rows)
                {
                    MediaItem item = row.Tag as MediaItem;
                    if (item == null)
                    {
                        continue;
                    }
                    bool affected = root == "/" ||
                        item.RemotePath.Equals(root, StringComparison.OrdinalIgnoreCase) ||
                        item.RemotePath.StartsWith(root + "/", StringComparison.OrdinalIgnoreCase);
                    if (!affected)
                    {
                        continue;
                    }
                    row.Cells[0].Value = IsPathUnderOperationFolders(item.RemotePath);
                }
            }
            finally
            {
                _suppressGridEvents = false;
            }
            UpdateSelectedCount();
        }

        private void SelectRootFolder()
        {
            TreeNode root;
            if (_folderNodes.TryGetValue("/", out root))
            {
                _folderTree.SelectedNode = root;
            }
        }

        private void TransferSelectedFolder(bool move)
        {
            string folder = NormalizePath(_selectedFolderPath);
            List<MediaItem> folderItems = _items
                .Where(item => folder == "/" ||
                    item.RemotePath.Equals(folder, StringComparison.OrdinalIgnoreCase) ||
                    item.RemotePath.StartsWith(folder + "/", StringComparison.OrdinalIgnoreCase))
                .ToList();
            BeginTransfer(folderItems, move);
        }

        private void SelectAllItemsInSelectedFolder()
        {
            string folder = NormalizePath(_selectedFolderPath);
            TreeNode node;
            if (!_folderOperationMode)
            {
                SetStatus("开始扫描后，勾选文件夹即可选择其中文件。");
                return;
            }
            if (_folderNodes.TryGetValue(folder, out node))
            {
                _suppressTreeChecks = true;
                AddFolderSelectionRecursive(node);
                _suppressTreeChecks = false;
                ApplyFolderSelectionToVisibleRows(folder);
            }
        }

        private void ApplyPrefilledFolderSelection()
        {
            if (_prefillFolders.Count == 0 && !_prefillSelectAll && _prefillTypes.Count == 0)
            {
                return;
            }
            _suppressTreeChecks = true;
            if (_prefillSelectAll || (_prefillFolders.Count == 0 && _prefillTypes.Count > 0))
            {
                TreeNode root;
                if (_folderNodes.TryGetValue("/", out root))
                {
                    AddFolderSelectionRecursive(root);
                }
            }
            else
            {
                foreach (string folder in _prefillFolders)
                {
                    TreeNode node;
                    if (_folderNodes.TryGetValue(folder, out node))
                    {
                        AddFolderSelectionRecursive(node);
                    }
                }
            }
            _suppressTreeChecks = false;
            ApplyFolderSelectionToVisibleRows("/");
            if (_prefillTypes.Count > 0)
            {
                _suppressGridEvents = true;
                foreach (DataGridViewRow row in _grid.Rows)
                {
                    MediaItem item = row.Tag as MediaItem;
                    if (item != null && !_prefillTypes.Contains(item.Category))
                    {
                        row.Cells[0].Value = false;
                    }
                }
                _suppressGridEvents = false;
                UpdateSelectedCount();
            }
            _prefillFolders.Clear();
            _prefillTypes.Clear();
            _prefillSelectAll = false;
        }

        private void AddGridColumn(
            string header,
            int width,
            DataGridViewAutoSizeColumnMode mode,
            bool readOnly)
        {
            DataGridViewColumn column;
            if (header == "选择")
            {
                column = new DataGridViewCheckBoxColumn
                {
                    HeaderText = header,
                    Width = width,
                    AutoSizeMode = mode,
                    ReadOnly = readOnly,
                    TrueValue = true,
                    FalseValue = false
                };
                column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
                column.DefaultCellStyle.NullValue = false;
                column.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
            }
            else
            {
                column = new DataGridViewTextBoxColumn
                {
                    HeaderText = header,
                    Width = width,
                    AutoSizeMode = mode,
                    ReadOnly = readOnly
                };
            }
            _grid.Columns.Add(column);
        }

        private void AddOrUpdateMediaRow(MediaItem item)
        {
            if (item == null)
            {
                return;
            }
            if (_itemPaths.Contains(NormalizePath(item.RemotePath)))
            {
                return;
            }
            DataGridViewRow row = AddMediaRow(item);
            if (row == null)
            {
                return;
            }
            if (!String.IsNullOrEmpty(item.Category) && !_typeFilter.Items.Contains(item.Category))
            {
                _typeFilter.Items.Add(item.Category);
                if (_typeFilter.SelectedIndex < 0)
                {
                    _typeFilter.SelectedIndex = 0;
                }
            }
            _filtersDirty = true;
        }

        private DataGridViewRow AddMediaRow(MediaItem item)
        {
            string path = NormalizePath(item.RemotePath);
            if (!_itemPaths.Add(path))
            {
                return null;
            }
            _items.Add(item);
            bool selectedByFolder =
                _folderOperationMode && IsPathUnderOperationFolders(item.RemotePath);
            return CreateMediaRow(item, selectedByFolder);
        }

        private DataGridViewRow CreateMediaRow(MediaItem item, bool selected)
        {
            _suppressGridEvents = true;
            try
            {
                int index = _grid.Rows.Add(
                    selected,
                    item.Category,
                    item.Name,
                    item.Extension,
                    MediaRules.FormatSize(item.Size),
                    item.Modified == DateTime.MinValue
                        ? "未知"
                        : item.Modified.ToString("yyyy-MM-dd HH:mm", CultureInfo.CurrentCulture),
                    item.RemotePath);
                DataGridViewRow row = _grid.Rows[index];
                row.Tag = item;
                _filtersDirty = true;
                return row;
            }
            finally
            {
                _suppressGridEvents = false;
            }
        }

        private void RebuildTypeOptions()
        {
            string selected = _typeFilter.SelectedItem as string;
            _typeFilter.Items.Clear();
            _typeFilter.Items.Add("全部类型");
            string[] order = { "图片", "视频", "音频", "文档", "压缩包", "安装包" };
            foreach (string category in order)
            {
                if (_items.Any(item => item.Category == category))
                {
                    _typeFilter.Items.Add(category);
                }
            }
            foreach (string category in _items
                .Select(item => item.Category)
                .Where(value => !String.IsNullOrWhiteSpace(value))
                .Distinct(StringComparer.CurrentCultureIgnoreCase))
            {
                if (!_typeFilter.Items.Contains(category))
                {
                    _typeFilter.Items.Add(category);
                }
            }
            int index = selected == null ? 0 : _typeFilter.Items.IndexOf(selected);
            _typeFilter.SelectedIndex = index >= 0 ? index : 0;
        }

        private void RefreshTypeOptions()
        {
            RebuildTypeOptions();
            RefreshFilters();
        }

        private void RefreshFilters()
        {
            if (_grid == null)
            {
                return;
            }
            string search = (_searchBox.Text ?? "").Trim();
            string type = _typeFilter.SelectedItem as string;
            string folder = NormalizePath(_selectedFolderPath);
            int visible = 0;
            _grid.SuspendLayout();
            try
            {
                foreach (DataGridViewRow row in _grid.Rows)
                {
                    MediaItem item = row.Tag as MediaItem;
                    if (item == null)
                    {
                        row.Visible = false;
                        continue;
                    }
                    bool matchesType = type == null || type == "全部类型" || item.Category == type;
                    bool matchesSearch = search.Length == 0 ||
                        item.Name.IndexOf(search, StringComparison.CurrentCultureIgnoreCase) >= 0 ||
                        item.RemotePath.IndexOf(search, StringComparison.CurrentCultureIgnoreCase) >= 0 ||
                        item.Album.IndexOf(search, StringComparison.CurrentCultureIgnoreCase) >= 0;
                    bool matchesFolder = folder == "/" ||
                        item.RemotePath.Equals(folder, StringComparison.OrdinalIgnoreCase) ||
                        item.RemotePath.StartsWith(folder + "/", StringComparison.OrdinalIgnoreCase);
                    row.Visible = matchesType && matchesSearch && matchesFolder;
                    if (row.Visible)
                    {
                        visible++;
                    }
                }
            }
            finally
            {
                _grid.ResumeLayout();
            }
            _visibleLabel.Text = "显示 " + visible.ToString("N0") + " 项";
            UpdateSelectedCount();
        }

        private void Grid_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex != 0 || e.RowIndex >= _grid.Rows.Count)
            {
                return;
            }
            DataGridViewCheckBoxCell cell = _grid.Rows[e.RowIndex].Cells[0] as DataGridViewCheckBoxCell;
            if (cell == null)
            {
                return;
            }
            bool current = cell.Value != null && Convert.ToBoolean(cell.Value);
            bool target = !current;
            bool shift = (ModifierKeys & Keys.Shift) == Keys.Shift;
            if (shift && _shiftAnchorIndex >= 0 && _shiftAnchorIndex < _grid.Rows.Count)
            {
                int start = Math.Min(_shiftAnchorIndex, e.RowIndex);
                int end = Math.Max(_shiftAnchorIndex, e.RowIndex);
                _suppressGridEvents = true;
                try
                {
                    for (int index = start; index <= end; index++)
                    {
                        if (_grid.Rows[index].Visible)
                        {
                            _grid.Rows[index].Cells[0].Value = target;
                        }
                    }
                }
                finally
                {
                    _suppressGridEvents = false;
                }
            }
            else
            {
                cell.Value = target;
                _shiftAnchorIndex = e.RowIndex;
            }
            UpdateSelectedCount();
        }

        private void Grid_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            if (!_suppressGridEvents && e.ColumnIndex == 0)
            {
                UpdateSelectedCount();
            }
        }

        private void Grid_CellMouseDown(object sender, DataGridViewCellMouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right && e.RowIndex >= 0)
            {
                _grid.CurrentCell = _grid.Rows[e.RowIndex].Cells[Math.Max(1, e.ColumnIndex)];
            }
        }

        private void Grid_ColumnHeaderMouseClick(object sender, DataGridViewCellMouseEventArgs e)
        {
            if (e.ColumnIndex <= 0 || e.ColumnIndex >= _grid.Columns.Count)
            {
                return;
            }
            if (_sortColumnIndex == e.ColumnIndex)
            {
                _sortAscending = !_sortAscending;
            }
            else
            {
                _sortColumnIndex = e.ColumnIndex;
                _sortAscending = e.ColumnIndex != 4 && e.ColumnIndex != 5;
            }
            ApplyMediaSort();
        }

        private void ApplyMediaSort()
        {
            if (_sortColumnIndex < 0)
            {
                return;
            }
            HashSet<string> selected = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (DataGridViewRow row in _grid.Rows)
            {
                if (row.Cells[0].Value != null && Convert.ToBoolean(row.Cells[0].Value))
                {
                    MediaItem selectedItem = row.Tag as MediaItem;
                    if (selectedItem != null)
                    {
                        selected.Add(NormalizePath(selectedItem.RemotePath));
                    }
                }
            }

            List<MediaItem> sorted = new List<MediaItem>(_items);
            sorted.Sort(delegate(MediaItem left, MediaItem right)
            {
                int comparison = CompareMedia(left, right, _sortColumnIndex);
                if (!_sortAscending)
                {
                    comparison = -comparison;
                }
                if (comparison == 0)
                {
                    comparison = StringComparer.CurrentCultureIgnoreCase.Compare(
                        left.RemotePath,
                        right.RemotePath);
                }
                return comparison;
            });

            _suppressGridEvents = true;
            _grid.SuspendLayout();
            try
            {
                _grid.Rows.Clear();
                foreach (MediaItem item in sorted)
                {
                    CreateMediaRow(
                        item,
                        selected.Contains(NormalizePath(item.RemotePath)));
                }
                foreach (DataGridViewColumn column in _grid.Columns)
                {
                    column.HeaderCell.SortGlyphDirection = SortOrder.None;
                }
                _grid.Columns[_sortColumnIndex].HeaderCell.SortGlyphDirection =
                    _sortAscending ? SortOrder.Ascending : SortOrder.Descending;
            }
            finally
            {
                _grid.ResumeLayout();
                _suppressGridEvents = false;
            }
            _shiftAnchorIndex = -1;
            _filtersDirty = false;
            RefreshFilters();
        }

        private static int CompareMedia(MediaItem left, MediaItem right, int columnIndex)
        {
            switch (columnIndex)
            {
                case 1:
                    return StringComparer.CurrentCultureIgnoreCase.Compare(left.Category, right.Category);
                case 2:
                    return StringComparer.CurrentCultureIgnoreCase.Compare(left.Name, right.Name);
                case 3:
                    return StringComparer.CurrentCultureIgnoreCase.Compare(left.Extension, right.Extension);
                case 4:
                    return left.Size.CompareTo(right.Size);
                case 5:
                    DateTime leftDate = left.Modified == DateTime.MinValue
                        ? DateTime.MinValue
                        : left.Modified;
                    DateTime rightDate = right.Modified == DateTime.MinValue
                        ? DateTime.MinValue
                        : right.Modified;
                    return leftDate.CompareTo(rightDate);
                case 6:
                    return StringComparer.CurrentCultureIgnoreCase.Compare(left.RemotePath, right.RemotePath);
                default:
                    return StringComparer.CurrentCultureIgnoreCase.Compare(left.Name, right.Name);
            }
        }

        private void Grid_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0 && e.ColumnIndex != 0)
            {
                PreviewCurrentRow();
            }
        }

        private void SetVisibleSelection(bool selected)
        {
            if (_transferBusy || (_busy && !_scanBusy))
            {
                return;
            }
            _suppressGridEvents = true;
            try
            {
                foreach (DataGridViewRow row in _grid.Rows)
                {
                    if (row.Visible)
                    {
                        row.Cells[0].Value = selected;
                    }
                }
            }
            finally
            {
                _suppressGridEvents = false;
            }
            _shiftAnchorIndex = -1;
            UpdateSelectedCount();
        }

        private void SetAllSelection(bool selected)
        {
            if (_transferBusy || (_busy && !_scanBusy))
            {
                return;
            }
            _suppressGridEvents = true;
            try
            {
                foreach (DataGridViewRow row in _grid.Rows)
                {
                    row.Cells[0].Value = selected;
                }
            }
            finally
            {
                _suppressGridEvents = false;
            }
            _shiftAnchorIndex = -1;
            UpdateSelectedCount();
        }

        private void InvertVisibleSelection()
        {
            if (_transferBusy || (_busy && !_scanBusy))
            {
                return;
            }
            _suppressGridEvents = true;
            try
            {
                foreach (DataGridViewRow row in _grid.Rows)
                {
                    if (row.Visible)
                    {
                        bool current = row.Cells[0].Value != null &&
                            Convert.ToBoolean(row.Cells[0].Value);
                        row.Cells[0].Value = !current;
                    }
                }
            }
            finally
            {
                _suppressGridEvents = false;
            }
            UpdateSelectedCount();
        }

        private List<MediaItem> SelectedItems()
        {
            List<MediaItem> result = new List<MediaItem>();
            foreach (DataGridViewRow row in _grid.Rows)
            {
                bool selected = row.Cells[0].Value != null &&
                    Convert.ToBoolean(row.Cells[0].Value);
                MediaItem item = row.Tag as MediaItem;
                if (selected && item != null)
                {
                    result.Add(item);
                }
            }
            return result;
        }

        private void UpdateSelectedCount()
        {
            int selected = 0;
            if (_grid != null)
            {
                foreach (DataGridViewRow row in _grid.Rows)
                {
                    if (row.Cells[0].Value != null && Convert.ToBoolean(row.Cells[0].Value))
                    {
                        selected++;
                    }
                }
            }
            if (_selectedLabel != null)
            {
                _selectedLabel.Text = "已选 " + selected.ToString("N0") + " 项";
            }
            if (_copyButton != null)
            {
                _copyButton.Enabled =
                    (!_busy || (_scanBusy && !_transferBusy)) && selected > 0;
            }
        }

        private void TogglePasswordVisibility()
        {
            _passwordVisible = !_passwordVisible;
            _passwordBox.UseSystemPasswordChar = !_passwordVisible;
            _eyeButton.ShowPassword = _passwordVisible;
            _eyeButton.Invalidate();
            _toolTip.SetToolTip(_eyeButton, _passwordVisible ? "隐藏密码" : "显示密码");
            _passwordBox.Focus();
            _passwordBox.SelectionStart = _passwordBox.TextLength;
        }

        private void ToggleNotificationSound()
        {
            MessageBox.Muted = !MessageBox.Muted;
            _muteButton.Text = MessageBox.Muted ? "提示音：静音" : "提示音：开";
            ShowInAppNotification(
                "提示音测试",
                MessageBox.Muted
                    ? "当前为静音状态：通知继续在软件内显示，但不会播放系统提示音。"
                    : "当前提示音已开启：本次通知应伴随系统提示音。",
                MessageBoxIcon.Information);
        }

        internal void ShowInAppNotification(string title, string message, MessageBoxIcon icon)
        {
            if (IsDisposed || Disposing)
            {
                return;
            }
            if (InvokeRequired)
            {
                BeginInvoke(new Action(delegate
                {
                    ShowInAppNotification(title, message, icon);
                }));
                return;
            }

            _notificationTitle.Text = String.IsNullOrWhiteSpace(title) ? "通知" : title;
            _notificationMessage.Text = message ?? "";
            Color accent = icon == MessageBoxIcon.Error
                ? _red
                : icon == MessageBoxIcon.Warning
                    ? Color.FromArgb(220, 150, 50)
                    : _blue;
            _notificationAccent = accent;
            _notificationTitle.ForeColor = accent;

            int width = Math.Min(540, Math.Max(340, ClientSize.Width - 32));
            int textWidth = width - 54;
            Size measured = TextRenderer.MeasureText(
                _notificationMessage.Text,
                _notificationMessage.Font,
                new Size(textWidth, 800),
                TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl);
            int height = Math.Min(210, Math.Max(82, 50 + measured.Height));
            _notificationPanel.Size = new Size(width, height);
            _notificationMessage.Size = new Size(width - 46, height - 45);
            _notificationMessage.ScrollBars =
                measured.Height > height - 45 ? ScrollBars.Vertical : ScrollBars.None;
            _notificationMessage.SelectionStart = 0;
            _notificationMessage.SelectionLength = 0;
            _notificationPanel.Location = new Point(
                Math.Max(12, ClientSize.Width - width - 18),
                82);
            _notificationPanel.BackColor = _darkTheme
                ? Color.FromArgb(43, 45, 48)
                : Color.White;
            _notificationMessage.BackColor = _notificationPanel.BackColor;
            _notificationMessage.ForeColor = _navy;
            _notificationPanel.Visible = true;
            _notificationPanel.BringToFront();
            Controls.SetChildIndex(_notificationPanel, 0);
            _notificationAutoHide = icon == MessageBoxIcon.Information;
            _notificationTimer.Stop();
            if (_notificationAutoHide)
            {
                _notificationTimer.Interval = 5000;
                _notificationTimer.Start();
            }

            if (!MessageBox.Muted && icon != MessageBoxIcon.None)
            {
                try
                {
                    if (icon == MessageBoxIcon.Error)
                    {
                        System.Media.SystemSounds.Hand.Play();
                    }
                    else if (icon == MessageBoxIcon.Warning)
                    {
                        System.Media.SystemSounds.Exclamation.Play();
                    }
                    else
                    {
                        System.Media.SystemSounds.Asterisk.Play();
                    }
                }
                catch
                {
                }
            }
        }

        private void HideInAppNotification()
        {
            _notificationTimer.Stop();
            _notificationPanel.Visible = false;
        }

        private void PositionNotificationPanel()
        {
            if (_notificationPanel == null || !_notificationPanel.Visible)
            {
                return;
            }
            _notificationPanel.Left = Math.Max(
                12,
                ClientSize.Width - _notificationPanel.Width - 18);
        }

        private void ApplyTheme(bool dark)
        {
            _darkTheme = dark;
            MessageBox.DarkTheme = dark;
            Color headerColor;
            Color surfaceColor;
            Color inputColor;
            Color borderColor;
            Color textColor;
            Color selectionColor;
            if (dark)
            {
                _background = Color.FromArgb(30, 31, 34);
                _navy = Color.FromArgb(223, 225, 229);
                _muted = Color.FromArgb(157, 160, 168);
                _blue = Color.FromArgb(53, 116, 240);
                _green = Color.FromArgb(106, 171, 115);
                _red = Color.FromArgb(247, 84, 100);
                headerColor = Color.FromArgb(30, 31, 34);
                surfaceColor = Color.FromArgb(43, 45, 48);
                inputColor = Color.FromArgb(30, 31, 34);
                borderColor = Color.FromArgb(78, 81, 87);
                textColor = _navy;
                selectionColor = Color.FromArgb(33, 66, 131);
            }
            else
            {
                _background = Color.FromArgb(245, 247, 251);
                _navy = Color.FromArgb(15, 23, 42);
                _muted = Color.FromArgb(100, 116, 139);
                _blue = Color.FromArgb(37, 99, 235);
                _green = Color.FromArgb(22, 128, 61);
                _red = Color.FromArgb(185, 28, 28);
                headerColor = Color.FromArgb(15, 23, 42);
                surfaceColor = Color.White;
                inputColor = Color.White;
                borderColor = Color.FromArgb(203, 213, 225);
                textColor = _navy;
                selectionColor = Color.FromArgb(219, 234, 254);
            }

            SuspendLayout();
            BackColor = _background;
            foreach (Control control in AllControls(this))
            {
                if (control.Name == "HeaderPanel")
                {
                    control.BackColor = headerColor;
                }
                else if (control.Name == "ToolsPanel")
                {
                    control.BackColor = _background;
                }
                else if (control.Name == "AddressHost" || control.Name == "PasswordHost")
                {
                    control.BackColor = inputColor;
                }
                else if (control.Name == "FolderPanel" || control.Name == "MediaPanel")
                {
                    control.BackColor = surfaceColor;
                }
                else if (control.Name == "FolderHeader")
                {
                    control.BackColor = dark
                        ? Color.FromArgb(43, 45, 48)
                        : Color.FromArgb(241, 245, 249);
                }
                else if (control.Name == "NotificationPanel")
                {
                    control.BackColor = surfaceColor;
                }
                else if (control is SplitContainer)
                {
                    control.BackColor = _background;
                    SplitContainer split = (SplitContainer)control;
                    split.Panel1.BackColor = _background;
                    split.Panel2.BackColor = _background;
                }
                else if (control is GroupBox)
                {
                    control.BackColor = surfaceColor;
                    control.ForeColor = textColor;
                }
                else if (control is Label)
                {
                    if (control.Parent != null && control.Parent.Name == "HeaderPanel")
                    {
                        control.ForeColor = Color.FromArgb(223, 225, 229);
                    }
                    else
                    {
                        control.ForeColor = textColor;
                    }
                }
                else if (control is TextBox)
                {
                    control.BackColor = inputColor;
                    control.ForeColor = textColor;
                    if (control.Parent != null && control.Parent is Panel &&
                        (control.Parent.Name == "AddressHost" || control.Parent.Name == "PasswordHost"))
                    {
                        control.Parent.BackColor = inputColor;
                    }
                }
                else if (control is ComboBox)
                {
                    control.BackColor = inputColor;
                    control.ForeColor = textColor;
                    ((ComboBox)control).FlatStyle = FlatStyle.Flat;
                }
                else if (control is CheckBox || control is RadioButton)
                {
                    control.BackColor = surfaceColor;
                    control.ForeColor = textColor;
                }
                else if (control is Button)
                {
                    Button button = (Button)control;
                    if (button is ThemeButton)
                    {
                        ((ThemeButton)button).DarkMode = dark;
                        button.Invalidate();
                    }
                    if (control.Parent != null && control.Parent.Name == "HeaderPanel")
                    {
                        button.BackColor = headerColor;
                        button.ForeColor = Color.FromArgb(203, 213, 225);
                        button.FlatAppearance.BorderColor = borderColor;
                    }
                    else if (control.Parent != null &&
                        (control.Parent.Name == "AddressHost" || control.Parent.Name == "PasswordHost"))
                    {
                        button.BackColor = inputColor;
                        button.ForeColor = textColor;
                    }
                    else if (button == _connectButton || button == _scanButton || button == _copyButton)
                    {
                        button.BackColor = _blue;
                        button.ForeColor = Color.White;
                    }
                    else
                    {
                        button.BackColor = surfaceColor;
                        button.ForeColor = textColor;
                        button.FlatAppearance.BorderColor = borderColor;
                    }
                }
                else if (control is TreeView)
                {
                    control.BackColor = inputColor;
                    control.ForeColor = textColor;
                }
                else if (control is DataGridView)
                {
                    DataGridView grid = (DataGridView)control;
                    grid.BackgroundColor = surfaceColor;
                    grid.GridColor = dark ? Color.FromArgb(67, 69, 74) : Color.FromArgb(226, 232, 240);
                    grid.DefaultCellStyle.BackColor = surfaceColor;
                    grid.DefaultCellStyle.ForeColor = textColor;
                    grid.DefaultCellStyle.SelectionBackColor = selectionColor;
                    grid.DefaultCellStyle.SelectionForeColor = textColor;
                    grid.AlternatingRowsDefaultCellStyle.BackColor =
                        dark ? Color.FromArgb(35, 37, 40) : Color.FromArgb(248, 250, 252);
                    grid.AlternatingRowsDefaultCellStyle.ForeColor = textColor;
                    grid.ColumnHeadersDefaultCellStyle.BackColor =
                        dark ? Color.FromArgb(43, 45, 48) : Color.FromArgb(241, 245, 249);
                    grid.ColumnHeadersDefaultCellStyle.ForeColor = textColor;
                }
                else if (control is StatusStrip)
                {
                    control.BackColor = surfaceColor;
                    control.ForeColor = textColor;
                }
                else if (control is Panel && control.Parent != null && control.Parent.Name == "HeaderPanel")
                {
                    control.BackColor = headerColor;
                }
            }

            _folderTitleLabel.BackColor = dark ? Color.FromArgb(43, 45, 48) : Color.FromArgb(241, 245, 249);
            _folderTitleLabel.ForeColor = textColor;
            _folderDetailLabel.BackColor = dark ? Color.FromArgb(35, 37, 40) : Color.FromArgb(248, 250, 252);
            _folderDetailLabel.ForeColor = _muted;
            _selectedLabel.ForeColor = _blue;
            _visibleLabel.ForeColor = _muted;
            _readSpeedLabel.ForeColor = _blue;
            _transferSpeedLabel.ForeColor = _green;
            _writeSpeedLabel.ForeColor = _muted;
            if (_notificationPanel != null)
            {
                _notificationPanel.BackColor = surfaceColor;
                _notificationMessage.BackColor = surfaceColor;
                _notificationMessage.ForeColor = textColor;
                _notificationTitle.ForeColor = _notificationAccent;
                if (_notificationPanel.Visible)
                {
                    PositionNotificationPanel();
                }
            }
            _deviceLabel.ForeColor = _connection == null ? _muted : _green;
            _statusLabel.ForeColor = textColor;
            _progressLabel.ForeColor = textColor;
            _scanCountLabel.ForeColor = _muted;
            _themeButton.Text = dark ? "主题：深色" : "主题：浅色";
            _eyeButton.DarkMode = dark;
            _eyeButton.Invalidate();
            _sampleIpButton.DarkMode = dark;
            _sampleIpButton.Invalidate();
            _progress.DarkMode = dark;
            _progress.Invalidate();
            _scanProgress.DarkMode = dark;
            _scanProgress.Invalidate();
            UpdateActionMode();
            UpdateFolderDetails(_selectedFolderPath);
            RefreshAllFolderNodeStyles();
            if (IsHandleCreated)
            {
                ThemeHelper.ApplyWindowChrome(this, dark);
                ApplyNativeThemeRecursive(this, dark);
            }
            ResumeLayout(true);
            Invalidate(true);
        }

        private void RefreshAllFolderNodeStyles()
        {
            foreach (TreeNode root in _folderTree.Nodes)
            {
                ApplyThemeToFolderNodeTree(root);
            }
        }

        private void ApplyThemeToFolderNodeTree(TreeNode node)
        {
            string path = NormalizePath(Convert.ToString(node.Tag, CultureInfo.InvariantCulture));
            FolderInfo folder;
            if (_folderData.TryGetValue(path, out folder))
            {
                ApplyFolderNodeStyle(node, folder);
            }
            else
            {
                node.ForeColor = _navy;
            }
            foreach (TreeNode child in node.Nodes)
            {
                ApplyThemeToFolderNodeTree(child);
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ThemeHelper.ApplyWindowChrome(this, _darkTheme);
            ApplyNativeThemeRecursive(this, _darkTheme);
        }

        private static void ApplyNativeThemeRecursive(Control parent, bool dark)
        {
            foreach (Control child in parent.Controls)
            {
                if (child is TreeView ||
                    child is DataGridView ||
                    child is TextBox ||
                    child is ComboBox ||
                    child is StatusStrip)
                {
                    ThemeHelper.ApplyNativeTheme(child, dark);
                }
                ApplyNativeThemeRecursive(child, dark);
            }
        }

        private static IEnumerable<Control> AllControls(Control parent)
        {
            foreach (Control child in parent.Controls)
            {
                yield return child;
                foreach (Control descendant in AllControls(child))
                {
                    yield return descendant;
                }
            }
        }

        private void CopyExampleIp()
        {
            try
            {
                Clipboard.SetText("192.168.1.100");
                SetStatus("已复制示例 IP：192.168.1.100，可粘贴到 IP/地址 输入框。");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "复制示例 IP", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void UpdateActionMode()
        {
            bool move = _moveMode != null && _moveMode.Checked;
            if (_copyButton != null)
            {
                _copyButton.Text = move ? "开始移动选中项" : "开始复制选中项";
            }
            if (_warningLabel != null)
            {
                _warningLabel.ForeColor = move ? _red : Color.FromArgb(146, 64, 14);
                _warningLabel.Text = move
                    ? "危险：移动会先完整下载并校验，再删除手机原文件，无法撤销。断线时只保留已完成的本地文件。"
                    : "FTP 为未加密局域网连接。复制不会删除手机文件；断线时会保留已完成项目并清理临时文件。";
            }
        }

        private void BrowseDestination()
        {
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = "选择媒体保存到的电脑文件夹，也可以直接输入如 W:\\1";
                dialog.ShowNewFolderButton = true;
                string current = (_destinationBox.Text ?? "").Trim().Trim('"');
                if (Directory.Exists(current))
                {
                    dialog.SelectedPath = current;
                }
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    _destinationBox.Text = dialog.SelectedPath;
                }
            }
        }

        private void OpenDestination()
        {
            string path = (_destinationBox.Text ?? "").Trim().Trim('"');
            if (!Directory.Exists(path))
            {
                MessageBox.Show(this, "目标文件夹尚不存在。", "打开文件夹", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            try
            {
                Process.Start("explorer.exe", "\"" + path + "\"");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "打开文件夹", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BeginTransfer(List<MediaItem> items, bool move)
        {
            if (_transferBusy || (_busy && !_scanBusy))
            {
                return;
            }
            if (items == null || items.Count == 0)
            {
                MessageBox.Show(this, "请先勾选要操作的媒体文件。", "传输", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (_connection == null)
            {
                MessageBox.Show(this, "连接信息已失效，请重新连接手机。", "传输", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            string destination = (_destinationBox.Text ?? "").Trim().Trim('"');
            if (destination.Length == 0)
            {
                BrowseDestination();
                destination = (_destinationBox.Text ?? "").Trim().Trim('"');
                if (destination.Length == 0)
                {
                    return;
                }
            }
            try
            {
                destination = Path.GetFullPath(destination);
                Directory.CreateDirectory(destination);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    this,
                    "无法使用目标文件夹：\n" + ex.Message,
                    "目标文件夹",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }
            if (move)
            {
                DialogResult answer = MessageBox.Show(
                    this,
                    "你选择了“移动”，不是“复制”。\n\n" +
                    "工具会先下载每个文件并校验大小，校验成功后才删除手机上的原文件。" +
                    "删除无法撤销；如果连接中断，已完成的项目会保留，未完成项目不会删除。\n\n" +
                    "确定继续移动 " + items.Count + " 个文件吗？",
                    "确认移动并删除手机原文件",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button2);
                if (answer != DialogResult.Yes)
                {
                    return;
                }
            }

            _destinationBox.Text = destination;
            bool preserve = _preserveFolders.Checked;
            string conflict = _conflictPolicy.SelectedItem as string;
            _cancelRequested = false;
            _transferBusy = true;
            _busy = true;
            _workKind = WorkKind.Transferring;
            _progress.Style = ProgressBarStyle.Continuous;
            _progress.Minimum = 0;
            _progress.Maximum = 1000;
            _progress.Value = 0;
            _progressLabel.Text = "0 / " + items.Count;
            ResetSpeedLabels();
            SetBusyState();
            SetStatus(
                (_scanBusy ? "扫描继续运行；" : "") +
                (move ? "正在准备移动..." : "正在准备复制..."));
            AppendLog((move ? "开始移动 " : "开始复制 ") + items.Count + " 个文件到 " + destination);
            List<MediaItem> selected = new List<MediaItem>(items);
            ConnectionSpec connection = _connection;
            _worker = new Thread(new ThreadStart(delegate
            {
                TransferWorker(connection, selected, destination, preserve, conflict, move);
            }));
            _worker.IsBackground = true;
            _worker.Start();
        }

        private void TransferWorker(
            ConnectionSpec spec,
            List<MediaItem> items,
            string destination,
            bool preserveFolders,
            string conflictPolicy,
            bool move)
        {
            FtpClient client = null;
            try
            {
                client = new FtpClient(spec.Host, spec.Port, spec.User, spec.Password);
                _activeClient = client;
                _transferClient = client;
                client.Connect();
                CopyResult result = CopyService.CopySelected(
                    client,
                    items,
                    destination,
                    preserveFolders,
                    conflictPolicy,
                    move,
                    delegate(TransferProgress progress)
                    {
                        ReportTransferProgress(progress);
                    },
                    delegate { return _cancelRequested; });
                foreach (string error in result.Errors)
                {
                    AppendLog("传输问题：" + error);
                }
                PostUi(delegate
                {
                    FinishTransfer(result, items.Count, destination, move);
                });
            }
            catch (Exception ex)
            {
                AppendLog("传输会话失败：" + ex);
                string message = FriendlyNetworkError(ex);
                PostUi(delegate { FinishTransferError(message); });
            }
            finally
            {
                if (client != null)
                {
                    client.Dispose();
                }
                if (_transferClient == client)
                {
                    _transferClient = null;
                }
                _activeClient = null;
            }
        }

        private void ReportTransferProgress(TransferProgress progress)
        {
            PostUi(delegate
            {
                double overall = progress.Total <= 0
                    ? 0
                    : (progress.FileIndex + progress.FileFraction) / progress.Total;
                int value = (int)Math.Max(0, Math.Min(1000, Math.Round(overall * 1000)));
                _lastReadRate = progress.Meter.ReadBytesPerSecond;
                _lastTransferRate = progress.Meter.TransferBytesPerSecond;
                _lastWriteRate = progress.Meter.WriteBytesPerSecond;
                _progress.Maximum = 1000;
                _progress.Value = value;
                int current = Math.Min(progress.Total, progress.FileIndex + 1);
                _progressLabel.Text = String.Format(
                    CultureInfo.CurrentCulture,
                    "{0}/{1} · {2}%",
                    current,
                    progress.Total,
                    (int)Math.Round(overall * 100));
                _readSpeedLabel.Text = "读取：" +
                    MediaRules.FormatRate(progress.Meter.ReadBytesPerSecond);
                _transferSpeedLabel.Text = "传输：" +
                    MediaRules.FormatRate(progress.Meter.TransferBytesPerSecond);
                _writeSpeedLabel.Text = "写入：" +
                    MediaRules.FormatRate(progress.Meter.WriteBytesPerSecond);
                SetStatus(String.Format(
                    CultureInfo.CurrentCulture,
                    "{0}：{1} · {2}",
                    progress.State,
                    progress.FileName,
                    progress.Album));
            });
        }

        private void ResetSpeedLabels()
        {
            _readSpeedLabel.Text = "读取：--";
            _transferSpeedLabel.Text = "传输：--";
            _writeSpeedLabel.Text = "写入：--";
            _lastReadRate = 0;
            _lastTransferRate = 0;
            _lastWriteRate = 0;
        }

        private void FinishTransfer(CopyResult result, int requested, string destination, bool move)
        {
            _transferBusy = false;
            _busy = _scanBusy;
            _workKind = _scanBusy ? WorkKind.Scanning : WorkKind.None;
            SetBusyState();
            _progress.Style = ProgressBarStyle.Continuous;
            if (result.ConnectionLost)
            {
                _progress.Value = Math.Min(_progress.Maximum, _progress.Value);
            }
            else
            {
                _progress.Value = _progress.Maximum;
            }
            _progressLabel.Text = String.Format(
                CultureInfo.CurrentCulture,
                "完成 {0}%",
                result.ConnectionLost ? (int)Math.Round(_progress.Value * 100.0 / _progress.Maximum) : 100);
            _readSpeedLabel.Text = "读取：--";
            _transferSpeedLabel.Text = "传输：--";
            _writeSpeedLabel.Text = "写入：--";
            string title = move ? "移动结果" : "复制结果";
            String status = String.Format(
                CultureInfo.CurrentCulture,
                "{0}：成功 {1}，跳过 {2}，失败 {3}。",
                move ? "移动完成" : "复制完成",
                result.Success,
                result.Skipped,
                result.Failed);
            if (move)
            {
                status += " 已删除手机文件 " + result.Deleted + " 个";
                if (result.DeleteFailed > 0)
                {
                    status += "，删除失败 " + result.DeleteFailed + " 个";
                }
            }
            if (result.ConnectionLost)
            {
                status += "，连接中途断开";
            }
            SetStatus(status);

            StringBuilder summary = new StringBuilder();
            summary.AppendLine(move ? "移动任务已结束。" : "复制任务已结束。");
            summary.AppendLine();
            summary.AppendLine("成功写入电脑：" + result.Success + " 个");
            summary.AppendLine("跳过：" + result.Skipped + " 个");
            summary.AppendLine("失败：" + result.Failed + " 个");
            summary.AppendLine("复制大小：" + MediaRules.FormatSize(result.Bytes));
            summary.AppendLine("读取速度：" + MediaRules.FormatRate(_lastReadRate));
            summary.AppendLine("传输速度：" + MediaRules.FormatRate(_lastTransferRate));
            summary.AppendLine("写入速度：" + MediaRules.FormatRate(_lastWriteRate));
            if (move)
            {
                summary.AppendLine("已从手机删除：" + result.Deleted + " 个");
                summary.AppendLine("电脑已保存但手机删除失败：" + result.DeleteFailed + " 个");
            }
            if (result.ConnectionLost)
            {
                summary.AppendLine();
                summary.AppendLine("警告：手机连接意外中断。已完成的文件保留在电脑，当前未完成文件已清理，手机原文件不会被误删。请重新连接后继续。");
            }
            summary.AppendLine("保存位置：" + destination);
            if (result.Errors.Count > 0)
            {
                summary.AppendLine();
                summary.AppendLine("部分问题：");
                foreach (string error in result.Errors.Take(8))
                {
                    summary.AppendLine("• " + error);
                }
                if (result.Errors.Count > 8)
                {
                    summary.AppendLine("更多内容请打开日志。");
                }
            }
            AppendLog(summary.ToString());
            if (result.Success > 0)
            {
                if (!_suppressDialogs)
                {
                    MessageBox.Show(
                        this,
                        summary.ToString(),
                        title,
                        MessageBoxButtons.OK,
                        result.ConnectionLost ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
                }
            }
            else
            {
                if (!_suppressDialogs)
                {
                    MessageBox.Show(
                        this,
                        summary.ToString(),
                        title,
                        MessageBoxButtons.OK,
                        result.Failed > 0 || result.ConnectionLost ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
                }
            }
            if (_closingAfterWork)
            {
                Close();
            }
        }

        private void FinishTransferError(string message)
        {
            _transferBusy = false;
            _busy = _scanBusy;
            _workKind = _scanBusy ? WorkKind.Scanning : WorkKind.None;
            SetBusyState();
            _progress.Style = ProgressBarStyle.Continuous;
            _readSpeedLabel.Text = "读取：--";
            _transferSpeedLabel.Text = "传输：--";
            _writeSpeedLabel.Text = "写入：--";
            SetStatus("传输失败");
            if (!_suppressDialogs)
            {
                MessageBox.Show(
                    this,
                    "传输连接中断或失败。已完成文件不会被删除；当前临时文件会清理。\n\n" + message,
                    "传输失败",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            if (_closingAfterWork)
            {
                Close();
            }
        }

        private void TransferCurrentRow(bool move)
        {
            if (_grid.CurrentRow == null)
            {
                return;
            }
            MediaItem item = _grid.CurrentRow.Tag as MediaItem;
            if (item != null)
            {
                BeginTransfer(new List<MediaItem> { item }, move);
            }
        }

        private void PreviewCurrentRow()
        {
            if (_grid.CurrentRow == null)
            {
                return;
            }
            MediaItem item = _grid.CurrentRow.Tag as MediaItem;
            if (item != null)
            {
                PreviewItem(item);
            }
        }

        private void PreviewItem(MediaItem item)
        {
            if (_busy || _connection == null)
            {
                return;
            }
            string previewRoot = Path.Combine(Path.GetTempPath(), "GalleryFTPTransferPreview");
            string localPath = Path.Combine(previewRoot, MediaRules.SafeRelativePath(item.RemotePath));
            if (File.Exists(localPath) && item.Size >= 0 && new FileInfo(localPath).Length == item.Size)
            {
                OpenLocalFile(localPath);
                return;
            }
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(localPath));
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "无法打开预览", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            _cancelRequested = false;
            _busy = true;
            _workKind = WorkKind.Previewing;
            SetBusyState();
            SetStatus("正在下载并在本机打开：" + item.Name);
            ConnectionSpec connection = _connection;
            _worker = new Thread(new ThreadStart(delegate
            {
                FtpClient client = null;
                try
                {
                    client = new FtpClient(connection.Host, connection.Port, connection.User, connection.Password);
                    _activeClient = client;
                    client.Connect();
                    string partial = localPath + ".part";
                    client.DownloadFile(item.RemotePath, partial);
                    if (File.Exists(localPath))
                    {
                        File.Delete(localPath);
                    }
                    File.Move(partial, localPath);
                    PostUi(delegate { FinishPreview(localPath); });
                }
                catch (Exception ex)
                {
                    PostUi(delegate { FinishPreviewError(ex.Message); });
                }
                finally
                {
                    if (client != null)
                    {
                        client.Dispose();
                    }
                    _activeClient = null;
                }
            }));
            _worker.IsBackground = true;
            _worker.Start();
        }

        private void FinishPreview(string localPath)
        {
            _busy = false;
            _workKind = WorkKind.None;
            SetBusyState();
            SetStatus("已下载预览：" + localPath);
            OpenLocalFile(localPath);
        }

        private void FinishPreviewError(string message)
        {
            _busy = false;
            _workKind = WorkKind.None;
            SetBusyState();
            SetStatus("打开文件失败");
            MessageBox.Show(this, message, "下载并打开失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private void OpenLocalFile(string path)
        {
            try
            {
                Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "打开文件", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void RequestCancel()
        {
            if (!_busy)
            {
                return;
            }
            _cancelRequested = true;
            _cancelButton.Enabled = false;
            SetStatus("正在停止，请稍候...");
            FtpClient client = _activeClient;
            if (client != null)
            {
                client.Cancel();
            }
            if (_scanClient != null)
            {
                _scanClient.Cancel();
            }
            if (_transferClient != null)
            {
                _transferClient.Cancel();
            }
        }

        private void SaveReportAutomatically()
        {
            if (_report == null)
            {
                return;
            }
            try
            {
                _lastReport = ReportWriter.Save(_report, ReportWriter.DefaultDirectory());
                _reportButton.Enabled = true;
                AppendLog("扫描报告已保存：" + _lastReport.TextPath);
            }
            catch (Exception ex)
            {
                try
                {
                    string fallback = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                        "GalleryFTPTransfer",
                        "Reports");
                    _lastReport = ReportWriter.Save(_report, fallback);
                    _reportButton.Enabled = true;
                    AppendLog("扫描报告已保存到备用目录：" + _lastReport.TextPath);
                }
                catch (Exception fallbackError)
                {
                    AppendLog("扫描报告保存失败：" + ex + Environment.NewLine + fallbackError);
                    _reportButton.Enabled = true;
                }
            }
        }

        private void OpenLatestReport()
        {
            if (_lastReport == null && _report != null)
            {
                SaveReportAutomatically();
            }
            if (_lastReport == null)
            {
                MessageBox.Show(this, "当前还没有扫描报告。请先完成一次扫描。", "扫描报告", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            try
            {
                Process.Start("notepad.exe", "\"" + _lastReport.TextPath + "\"");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "打开扫描报告", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ShowDeviceDetails()
        {
            if (_device == null)
            {
                return;
            }
            StringBuilder text = new StringBuilder();
            text.AppendLine("连接地址：" + _device.Endpoint);
            text.AppendLine("设备名称：" + _device.DisplayName());
            text.AppendLine("品牌：" + ShowValue(_device.Brand));
            text.AppendLine("厂商：" + ShowValue(_device.Manufacturer));
            text.AppendLine("型号代码：" + ShowValue(_device.Model));
            text.AppendLine("产品名：" + ShowValue(_device.Product));
            text.AppendLine("设备代号：" + ShowValue(_device.Device));
            text.AppendLine("CPU ABI：" + ShowValue(_device.Abi));
            text.AppendLine("Android：" + _device.SystemName());
            text.AppendLine("API：" + ShowValue(_device.Sdk));
            text.AppendLine("系统版本：" + ShowValue(_device.SystemVersion));
            text.AppendLine("安全补丁：" + ShowValue(_device.SecurityPatch));
            text.AppendLine("主机名：" + ShowValue(_device.HostName));
            text.AppendLine("FTP 服务：" + ShowValue(CleanOneLine(_device.ServerSystem)));
            text.AppendLine("FTP 欢迎信息：" + ShowValue(CleanOneLine(_device.ServerGreeting)));
            text.AppendLine("Build 指纹：" + ShowValue(_device.BuildFingerprint));
            text.AppendLine();
            text.AppendLine("说明：手机必须通过 FTP 暴露 build.prop 才能读取详细型号。" +
                "多数小米远程管理只开放存储目录，因此型号或系统显示“未公开”属于正常情况。");
            MessageBox.Show(this, text.ToString(), "设备详情", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private static string ShowValue(string value)
        {
            return String.IsNullOrWhiteSpace(value) ? "未公开" : value;
        }

        private static string CleanOneLine(string value)
        {
            return (value ?? "").Replace("\r", " ").Replace("\n", " ").Trim();
        }

        private void SetBusyState()
        {
            _addressBox.Enabled = !_busy;
            _portBox.Enabled = !_busy;
            _userBox.Enabled = !_busy;
            _passwordBox.Enabled = !_busy;
            _eyeButton.Enabled = !_busy;
            _sampleIpButton.Enabled = !_busy;
            _connectButton.Enabled = !_busy;
            _scanButton.Enabled = !_busy && _connection != null;
            _refreshFoldersButton.Enabled = !_busy && _connection != null;
            _refreshFilesButton.Enabled = !_busy && _connection != null;
            _cancelButton.Enabled = _busy;
            bool selectionEditable = !_busy || (_scanBusy && !_transferBusy);
            _browseButton.Enabled = selectionEditable;
            _openDestinationButton.Enabled = selectionEditable;
            _preserveFolders.Enabled = selectionEditable;
            _conflictPolicy.Enabled = selectionEditable;
            _copyMode.Enabled = selectionEditable;
            _moveMode.Enabled = selectionEditable;
            _searchBox.Enabled = selectionEditable;
            _typeFilter.Enabled = selectionEditable;
            _reportButton.Enabled = !_busy && _lastReport != null;
            UpdateSelectedCount();
        }

        private bool TryParseConnection(out ConnectionSpec spec, out string error)
        {
            spec = null;
            error = null;
            string raw = (_addressBox.Text ?? "").Trim();
            if (raw.Length == 0)
            {
                error = "请输入手机“远程管理”页面显示的 IP，例如 192.168.1.100。";
                return false;
            }
            string host = raw;
            int uriPort = 0;
            if (raw.StartsWith("ftp://", StringComparison.OrdinalIgnoreCase))
            {
                Uri uri;
                if (!Uri.TryCreate(raw, UriKind.Absolute, out uri))
                {
                    error = "FTP 地址格式不正确。示例：ftp://192.168.1.100:2121";
                    return false;
                }
                host = uri.Host;
                uriPort = uri.IsDefaultPort ? 21 : uri.Port;
            }
            else if (raw.StartsWith("\\\\", StringComparison.Ordinal))
            {
                host = raw.TrimStart('\\').Split('\\')[0];
            }
            else if (raw.Count(character => character == ':') == 1)
            {
                string[] pieces = raw.Split(':');
                int parsedPort;
                if (Int32.TryParse(pieces[1], out parsedPort) && parsedPort > 0 && parsedPort <= 65535)
                {
                    host = pieces[0];
                    uriPort = parsedPort;
                }
            }
            host = host.Trim().TrimStart('\\').TrimEnd('/');
            if (host.Length == 0 || host.Any(character => Char.IsWhiteSpace(character)))
            {
                error = "IP 或主机名格式不正确。";
                return false;
            }
            string portText = (_portBox.Text ?? "").Trim();
            int port = 0;
            if (portText.Length > 0 &&
                !portText.Equals("自动", StringComparison.OrdinalIgnoreCase) &&
                !portText.Equals("auto", StringComparison.OrdinalIgnoreCase))
            {
                if (!Int32.TryParse(portText, out port) || port <= 0 || port > 65535)
                {
                    error = "端口必须是 1 到 65535，或填写“自动”。";
                    return false;
                }
            }
            else
            {
                port = uriPort;
            }
            spec = new ConnectionSpec
            {
                Host = host,
                Port = port,
                User = (_userBox.Text ?? "").Trim(),
                Password = _passwordBox.Text ?? ""
            };
            return true;
        }

        private static int[] PortCandidates(int requestedPort)
        {
            return requestedPort > 0 ? new int[] { requestedPort } : new int[] { 2121, 21 };
        }

        internal bool AutomationBusy
        {
            get { return _busy; }
        }

        internal int AutomationMediaCount
        {
            get { return _items.Count; }
        }

        internal int AutomationSelectedCount
        {
            get { return SelectedItems().Count; }
        }

        internal void ApplyAutomationPrefill(AutomationOptions options)
        {
            _prefillAutoStart = options.AutoStart;
            _prefillFolders.Clear();
            _prefillFolders.AddRange(options.Folders);
            _prefillTypes.Clear();
            _prefillTypes.AddRange(options.Types);
            _prefillSelectAll = options.SelectAll;
            _addressBox.Text = options.Host;
            _portBox.Text = options.Port;
            _userBox.Text = options.User;
            _passwordBox.Text = options.Password;
            _destinationBox.Text = options.Destination;
            _moveMode.Checked = options.Move;
            _copyMode.Checked = !options.Move;
            int conflictIndex = _conflictPolicy.Items.IndexOf(options.ConflictPolicy);
            _conflictPolicy.SelectedIndex = conflictIndex >= 0 ? conflictIndex : 0;
            if (options.Silent)
            {
                MessageBox.Muted = true;
                _muteButton.Text = "提示音：静音";
            }
            UpdateActionMode();
        }

        internal void AutomationConnect(string host, string port, string user, string password)
        {
            _suppressDialogs = true;
            _addressBox.Text = host;
            _portBox.Text = port;
            _userBox.Text = user;
            _passwordBox.Text = password;
            StartConnect();
        }

        internal void AutomationStartScan()
        {
            StartScan();
        }

        internal void AutomationTransfer(string destination)
        {
            _suppressDialogs = true;
            _destinationBox.Text = destination;
            SetAllSelection(true);
            BeginTransfer(SelectedItems(), false);
        }

        internal void AutomationTransferCurrentSelection(string destination)
        {
            _suppressDialogs = true;
            _destinationBox.Text = destination;
            BeginTransfer(SelectedItems(), false);
        }

        internal bool AutomationCheckSelectedFolder(bool selected)
        {
            TreeNode node;
            if (!_folderNodes.TryGetValue(_selectedFolderPath, out node))
            {
                return false;
            }
            node.Checked = selected;
            return true;
        }

        internal bool AutomationSelectFolder(string path)
        {
            TreeNode node;
            string normalized = NormalizePath(path);
            if (!_folderNodes.TryGetValue(normalized, out node))
            {
                return false;
            }
            _folderTree.SelectedNode = node;
            return true;
        }

        internal void AutomationRefreshSelectedFolder()
        {
            RefreshSelectedFolder();
        }

        internal void AutomationRefreshPhoneFolders()
        {
            RefreshPhoneFolders();
        }

        internal void AutomationSortBySize(bool ascending)
        {
            _sortColumnIndex = 4;
            _sortAscending = ascending;
            ApplyMediaSort();
        }

        internal void AutomationSetTheme(bool dark)
        {
            ApplyTheme(dark);
        }

        internal void AutomationShowNotification(string title, string message)
        {
            ShowInAppNotification(title, message, MessageBoxIcon.Information);
        }

        internal void AutomationSanitizePreviewData()
        {
            _addressBox.Text = "192.168.1.100";
            _portBox.Text = "2121";
            _userBox.Text = "demo";
            _passwordBox.Text = "demo1234";
            _destinationBox.Text = @"D:\PhoneBackup";
            _deviceLabel.Text =
                "连接成功：示例 Android 手机 · Android 15 · 192.168.1.100:2121 · 顶层文件夹 7 个";
            _deviceLabel.ForeColor = _green;
            _deviceButton.Visible = true;
            _refreshFoldersButton.Enabled = true;
            _refreshFilesButton.Enabled = true;
        }

        internal string AutomationNotificationState
        {
            get
            {
                if (_notificationPanel == null)
                {
                    return "none";
                }
                return _notificationPanel.Visible +
                    "|" + _notificationPanel.Bounds +
                    "|" + _notificationTitle.Text +
                    "|" + _notificationMessage.Text;
            }
        }

        internal bool AutomationSizeSortIsCorrect()
        {
            long previous = AscendingStartValue();
            foreach (DataGridViewRow row in _grid.Rows)
            {
                MediaItem item = row.Tag as MediaItem;
                if (item == null)
                {
                    continue;
                }
                if (_sortAscending && item.Size < previous)
                {
                    return false;
                }
                if (!_sortAscending && item.Size > previous)
                {
                    return false;
                }
                previous = item.Size;
            }
            return true;
        }

        private long AscendingStartValue()
        {
            return _sortAscending ? Int64.MinValue : Int64.MaxValue;
        }

        private void ConnectionFieldChanged(object sender, EventArgs e)
        {
            if (!_busy)
            {
                _connection = null;
                _scanButton.Enabled = false;
                _deviceButton.Enabled = false;
                _refreshFoldersButton.Enabled = false;
                _refreshFilesButton.Enabled = false;
            _deviceButton.Visible = false;
            }
        }

        private void PostUi(Action action)
        {
            if (action == null)
            {
                return;
            }
            lock (_uiActionLock)
            {
                _uiActions.Enqueue(action);
            }
        }

        private void UiTimer_Tick(object sender, EventArgs e)
        {
            bool batchLayout = _workKind == WorkKind.Scanning;
            if (batchLayout)
            {
                _grid.SuspendLayout();
                _folderTree.BeginUpdate();
            }
            try
            {
                for (int i = 0; i < 800; i++)
                {
                    Action action;
                    lock (_uiActionLock)
                    {
                        if (_uiActions.Count == 0)
                        {
                            break;
                        }
                        action = _uiActions.Dequeue();
                    }
                    try
                    {
                        action();
                    }
                    catch (Exception ex)
                    {
                        AppendLog("界面更新异常：" + ex);
                        SetStatus("界面更新失败，详细信息已写入日志。");
                    }
                }
            }
            finally
            {
                if (batchLayout)
                {
                    _folderTree.EndUpdate();
                    _grid.ResumeLayout();
                }
            }
            if (_filtersDirty)
            {
                _filtersDirty = false;
                RefreshFilters();
            }
        }

        private void UpdateStatus(string text)
        {
            PostUi(delegate { SetStatus(text); });
        }

        private void SetStatus(string text)
        {
            if (_statusLabel != null)
            {
                _statusLabel.Text = text;
            }
        }

        private void SetScanIndicatorVisible(bool visible)
        {
            if (_scanProgressHost != null)
            {
                _scanProgressHost.Visible = visible;
            }
            if (_scanProgress != null)
            {
                _scanProgress.Visible = visible;
            }
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (!_busy)
            {
                if (_uiTimer != null)
                {
                    _uiTimer.Stop();
                }
                return;
            }
            DialogResult answer = MessageBox.Show(
                this,
                (_workKind == WorkKind.Scanning
                    ? "当前仍在扫描手机文件夹。"
                    : _workKind == WorkKind.Transferring
                        ? "当前仍在复制或移动文件。"
                        : "当前任务仍在运行。") +
                "\n\n停止任务并关闭程序吗？已完成的本地文件会保留，未完成临时文件会清理。",
                "任务尚未结束",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2);
            if (answer != DialogResult.Yes)
            {
                e.Cancel = true;
                return;
            }
            _closingAfterWork = true;
            e.Cancel = true;
            RequestCancel();
        }

        private string LogPath()
        {
            string directory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "GalleryFTPTransfer");
            Directory.CreateDirectory(directory);
            return Path.Combine(directory, "app.log");
        }

        private void AppendLog(string message)
        {
            try
            {
                lock (_logLock)
                {
                    File.AppendAllText(
                        LogPath(),
                        DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) +
                        "  " + message + Environment.NewLine,
                        new UTF8Encoding(true));
                }
            }
            catch
            {
            }
        }

        private void OpenLog()
        {
            try
            {
                string path = LogPath();
                if (!File.Exists(path))
                {
                    File.WriteAllText(path, "", new UTF8Encoding(true));
                }
                Process.Start("notepad.exe", "\"" + path + "\"");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "打开日志", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OpenAutomationDialog()
        {
            using (AutomationDialog dialog = new AutomationDialog(
                _connection,
                _destinationBox.Text,
                _darkTheme))
            {
                dialog.ShowDialog(this);
            }
        }

        private string FriendlyNetworkError(Exception ex)
        {
            if (ex is OperationCanceledException)
            {
                return "操作已取消。";
            }
            if (ex is FtpException)
            {
                return ex.Message;
            }
            if (ex is SocketException)
            {
                SocketException socket = (SocketException)ex;
                if (socket.SocketErrorCode == SocketError.TimedOut)
                {
                    return "连接超时。请确认手机和电脑连接同一个 Wi-Fi，且手机远程管理仍在运行。";
                }
                if (socket.SocketErrorCode == SocketError.ConnectionRefused)
                {
                    return "连接被拒绝。请核对手机页面显示的端口，通常为 2121。";
                }
                return "网络连接失败：" + socket.Message;
            }
            if (ex is UnauthorizedAccessException)
            {
                return "电脑没有写入目标文件夹的权限，请换一个文件夹。";
            }
            return ex.Message;
        }

        private static string NormalizePath(string value)
        {
            string path = (value ?? "").Replace('\\', '/').Trim();
            if (path.Length == 0)
            {
                return "/";
            }
            if (!path.StartsWith("/", StringComparison.Ordinal))
            {
                path = "/" + path;
            }
            path = path.TrimEnd('/');
            return path.Length == 0 ? "/" : path;
        }

        private static Label CreateLabel(string text, int x, int y)
        {
            return new Label
            {
                Text = text,
                AutoSize = true,
                Location = new Point(x, y),
                ForeColor = Color.FromArgb(51, 65, 85)
            };
        }

        private static TextBox CreateTextBox(int x, int y, int width)
        {
            return new TextBox
            {
                Location = new Point(x, y),
                Size = new Size(width, 27),
                BorderStyle = BorderStyle.FixedSingle
            };
        }

        private static Button CreatePrimaryButton(string text, int x, int y, int width)
        {
            Button button = new ThemeButton
            {
                Kind = StyledButtonKind.Primary,
                DarkMode = true,
                Text = text,
                Location = new Point(x, y),
                Size = new Size(width, 31),
                BackColor = Color.FromArgb(37, 99, 235),
                ForeColor = Color.White,
                Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold, GraphicsUnit.Point),
                Cursor = Cursors.Hand
            };
            button.FlatAppearance.BorderSize = 0;
            return button;
        }

        private static Button CreateSecondaryButton(string text, int x, int y, int width)
        {
            Button button = new ThemeButton
            {
                Kind = StyledButtonKind.Secondary,
                DarkMode = true,
                Text = text,
                Location = new Point(x, y),
                Size = new Size(width, 30),
                BackColor = Color.White,
                ForeColor = Color.FromArgb(30, 41, 59),
                Cursor = Cursors.Hand
            };
            button.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            button.FlatAppearance.BorderSize = 1;
            return button;
        }

        private static Button CreateOutlineButton(string text)
        {
            Button button = new ThemeButton
            {
                Kind = StyledButtonKind.Header,
                DarkMode = true,
                Text = text,
                BackColor = Color.FromArgb(15, 23, 42),
                ForeColor = Color.FromArgb(203, 213, 225),
                Cursor = Cursors.Hand
            };
            button.FlatAppearance.BorderColor = Color.FromArgb(71, 85, 105);
            return button;
        }
    }
}
