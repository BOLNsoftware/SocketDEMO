using System;
using System.Diagnostics;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using SocketLib;
using ScannerLib;
using IOPath = System.IO.Path;
using File = System.IO.File;
using Directory = System.IO.Directory;

namespace CameraLib
{
    /// <summary>
    /// 设备类型
    /// </summary>
    public enum CameraType
    {
        /// <summary>
        /// 相机
        /// </summary>
        Camera = 0,

        /// <summary>
        /// 扫码枪
        /// </summary>
        Scanner = 1
    }

    /// <summary>
    /// 相机/扫码枪通讯方式
    /// </summary>
    public enum CameraCommunicationMode
    {
        /// <summary>
        /// 不连接
        /// </summary>
        None = 0,

        /// <summary>
        /// Ethernet 网络通讯
        /// </summary>
        Ethernet = 1,

        /// <summary>
        /// RS232 串口通讯
        /// </summary>
        RS232 = 2
    }

    /// <summary>
    /// 相机/扫码枪结果代码
    /// </summary>
    public enum CameraResultCode
    {
        /// <summary>
        /// 读码成功
        /// </summary>
        Success = 0,

        /// <summary>
        /// 未扫出条码
        /// </summary>
        NoBarcode = 1,

        /// <summary>
        /// 条码等级不足
        /// </summary>
        GradeInsufficient = 2,

        /// <summary>
        /// 条码等级异常
        /// </summary>
        GradeAbnormal = 3,

        /// <summary>
        /// 扫码枪未通讯
        /// </summary>
        NotConnected = 4,

        /// <summary>
        /// 扫码信息不匹配
        /// </summary>
        ContentMismatch = 5,

        /// <summary>
        /// 未设置连接方式
        /// </summary>
        ModeNotSet = 6,

        /// <summary>
        /// 连接方式设置异常
        /// </summary>
        ModeAbnormal = 7,

        /// <summary>
        /// 网络通讯异常
        /// </summary>
        NetworkError = 8
    }

    /// <summary>
    /// 相机等级判定
    /// </summary>
    public enum CameraGradeDetermination
    {
        /// <summary>
        /// 不进行等级判定
        /// </summary>
        None = 0,

        /// <summary>
        /// A级以上
        /// </summary>
        GradeA = 1,

        /// <summary>
        /// B级以上
        /// </summary>
        GradeB = 2,

        /// <summary>
        /// C级以上
        /// </summary>
        GradeC = 3,

        /// <summary>
        /// D级以上
        /// </summary>
        GradeD = 4,

        /// <summary>
        /// F级（不做判定）
        /// </summary>
        GradeF = 5
    }

    /// <summary>
    /// 相机/扫码枪配置类
    /// </summary>
    public class CameraConfig
    {
        /// <summary>
        /// 设备类型（0-相机，1-扫码枪）
        /// </summary>
        public CameraType CameraType { get; set; } = CameraType.Scanner;

        /// <summary>
        /// 识别名称
        /// </summary>
        public string Section { get; set; } = string.Empty;

        /// <summary>
        /// 通讯方式
        /// </summary>
        public CameraCommunicationMode CommunicationMode { get; set; } = CameraCommunicationMode.Ethernet;

        /// <summary>
        /// IP地址
        /// </summary>
        public string Host { get; set; } = "192.168.1.100";

        /// <summary>
        /// 端口号
        /// </summary>
        public int Port { get; set; } = 9004;

        /// <summary>
        /// 等级判定
        /// </summary>
        public CameraGradeDetermination CameraGradeDetermination { get; set; } = CameraGradeDetermination.None;

        /// <summary>
        /// 超时时间（毫秒）
        /// </summary>
        public int Timeout { get; set; } = 5000;

        /// <summary>
        /// 拍照/扫码前延时（毫秒）
        /// </summary>
        public int FrontDelay { get; set; } = 500;

        /// <summary>
        /// 拍照/扫码后延时（毫秒）
        /// </summary>
        public int AfterDelay { get; set; } = 500;

        /// <summary>
        /// 重复拍照/扫码次数
        /// </summary>
        public int RetryCount { get; set; } = 3;

        /// <summary>
        /// 缓冲区大小
        /// </summary>
        public int BufferSize { get; set; } = 1024;

        /// <summary>
        /// 开始拍照/扫码指令
        /// </summary>
        public string StartCommand { get; set; } = "LON\r";

        /// <summary>
        /// 开始指令是否为HEX格式
        /// </summary>
        public bool StartCommandHex { get; set; } = false;

        /// <summary>
        /// 停止拍照/扫码指令
        /// </summary>
        public string StopCommand { get; set; } = "LOFF\r";

        /// <summary>
        /// 停止指令是否为HEX格式
        /// </summary>
        public bool StopCommandHex { get; set; } = false;
    }

    /// <summary>
    /// 相机/扫码枪通用类
    /// </summary>
    public class Camera : IDisposable
    {
        #region 字段和属性


        protected SocketHelper _socketHelper;
        private bool _disposed;

        // 配置文件路径
        private static readonly string DefaultConfigPath = IOPath.Combine(
            AppDomain.CurrentDomain.BaseDirectory, "CameraConfig.json");

        // 动态生成的控件引用
        private ComboBox? _cmbCameraType;
        private ComboBox? _cmbCommunicationMode;
        private ComboBox? _cmbCameraGradeDetermination;
        private TextBox? _txtSection;
        private TextBox? _txtHost;
        private TextBox? _txtPort;
        private TextBox? _txtTimeout;
        private TextBox? _txtFrontDelay;
        private TextBox? _txtAfterDelay;
        private TextBox? _txtRetryCount;
        private TextBox? _txtStartCommand;
        private TextBox? _txtStopCommand;
        private CheckBox? _chkStartCommandHex;
        private CheckBox? _chkStopCommandHex;
        private Button? _btnConnect;
        private Button? _btnDisconnect;
        private Ellipse? _indicatorStatus;
        private TextBlock? _txtConnectStatus;
        private StackPanel? _panelEthernet;

        /// <summary>
        /// 设备类型（0-相机，1-扫码枪）
        /// </summary>
        public CameraType CameraType { get; set; } = CameraType.Scanner;

        /// <summary>
        /// 用于区别多个设备连接时的识别名称
        /// </summary>
        public string Section { get; set; } = string.Empty;

        /// <summary>
        /// 连接状态
        /// </summary>
        public bool IsConnected => _socketHelper?.IsConnected ?? false;

        /// <summary>
        /// 通讯方式
        /// </summary>
        public CameraCommunicationMode CommunicationMode { get; set; } = CameraCommunicationMode.Ethernet;

        /// <summary>
        /// IP地址
        /// </summary>
        public string Host { get; set; } = "192.168.1.100";

        /// <summary>
        /// 端口号
        /// </summary>
        public int Port { get; set; } = 9004;

        /// <summary>
        /// 等级判定
        /// </summary>
        public CameraGradeDetermination CameraGradeDetermination { get; set; } = CameraGradeDetermination.None;

        /// <summary>
        /// 超时时间（毫秒）
        /// </summary>
        public int Timeout { get; set; } = 5000;

        /// <summary>
        /// 拍照/扫码前延时（毫秒）
        /// </summary>
        public int FrontDelay { get; set; } = 500;

        /// <summary>
        /// 拍照/扫码后延时（毫秒）
        /// </summary>
        public int AfterDelay { get; set; } = 500;

        /// <summary>
        /// 重复拍照/扫码次数
        /// </summary>
        public int RetryCount { get; set; } = 3;

        /// <summary>
        /// 开始拍照/扫码指令
        /// </summary>
        public string StartCommand { get; set; } = "LON\r";

        /// <summary>
        /// 开始指令是否为HEX格式
        /// </summary>
        public bool StartCommandHex { get; set; } = false;

        /// <summary>
        /// 停止拍照/扫码指令
        /// </summary>
        public string StopCommand { get; set; } = "LOFF\r";

        /// <summary>
        /// 停止指令是否为HEX格式
        /// </summary>
        public bool StopCommandHex { get; set; } = false;

        /// <summary>
        /// 最后一次结果代码
        /// </summary>
        public CameraResultCode LastResultCode { get; private set; }

        /// <summary>
        /// 扫码/拍照内容（全局）
        /// </summary>
        public string CameraContent { get; private set; } = string.Empty;

        /// <summary>
        /// 扫码等级（全局）
        /// </summary>
        public string CameraGrade { get; private set; } = string.Empty;

        /// <summary>
        /// 最后一次错误信息
        /// </summary>
        public string? LastError => _socketHelper?.LastError;

        /// <summary>
        /// 等级数组
        /// </summary>
        public readonly string[] GradeArray = { "A", "B", "C", "D", "F", "0", "1", "2", "3", "4", "5", "6", "7" };

        /// <summary>
        /// 等级对应的数值
        /// </summary>
        public readonly int[] GradeValueArray = { 1, 2, 3, 4, 5, 0, 1, 2, 3, 4, 5, 6, 7 };

        #endregion

        #region 构造函数

        public Camera()
        {
            _socketHelper = new SocketHelper();
        }

        public Camera(string section) : this()
        {
            Section = section;
        }

        public Camera(string ip, int port, int timeout = 5000) : this()
        {
            Host = ip;
            Port = port;
            Timeout = timeout;
        }

        #endregion

        #region 配置读写

        /// <summary>
        /// 获取相机/扫码枪的配置参数
        /// </summary>
        public bool GetConfig(string? configPath = null)
        {
            try
            {
                var path = configPath ?? GetConfigPath();

                if (!File.Exists(path))
                {
                    SaveConfig(path);
                    return false;
                }

                var json = File.ReadAllText(path);
                var config = JsonSerializer.Deserialize<CameraConfig>(json);

                if (config == null) return false;

                CameraType = config.CameraType;
                Section = config.Section;
                CommunicationMode = config.CommunicationMode;
                Host = config.Host;
                Port = config.Port;
                CameraGradeDetermination = config.CameraGradeDetermination;
                Timeout = config.Timeout;
                FrontDelay = config.FrontDelay;
                AfterDelay = config.AfterDelay;
                RetryCount = config.RetryCount;
                StartCommand = config.StartCommand;
                StartCommandHex = config.StartCommandHex;
                StopCommand = config.StopCommand;
                StopCommandHex = config.StopCommandHex;

                return true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"读取配置失败: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 保存相机/扫码枪的配置参数
        /// </summary>
        public bool SaveConfig(string? configPath = null)
        {
            try
            {
                var path = configPath ?? GetConfigPath();

                var directory = IOPath.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                var config = new CameraConfig
                {
                    CameraType = CameraType,
                    Section = Section,
                    CommunicationMode = CommunicationMode,
                    Host = Host,
                    Port = Port,
                    CameraGradeDetermination = CameraGradeDetermination,
                    Timeout = Timeout,
                    FrontDelay = FrontDelay,
                    AfterDelay = AfterDelay,
                    RetryCount = RetryCount,
                    StartCommand = StartCommand,
                    StartCommandHex = StartCommandHex,
                    StopCommand = StopCommand,
                    StopCommandHex = StopCommandHex
                };

                var options = new JsonSerializerOptions { WriteIndented = true };
                var json = JsonSerializer.Serialize(config, options);
                File.WriteAllText(path, json);

                return true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"保存配置失败: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 获取配置文件路径
        /// </summary>
        private string GetConfigPath()
        {
            if (string.IsNullOrEmpty(Section))
                return DefaultConfigPath;

            return IOPath.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                $"CameraConfig_{Section}.json");
        }

        #endregion

        #region 初始化控件

        /// <summary>
        /// 在指定容器中初始化配置控件
        /// </summary>
        public void InitializeControls(Panel container)
        {
            container.Children.Clear();

            var mainPanel = new StackPanel { Margin = new Thickness(10) };

            // 设备类型
            var typePanel = new StackPanel { Margin = new Thickness(0, 0, 0, 10) };
            typePanel.Children.Add(new TextBlock { Text = "设备类型:", Margin = new Thickness(0, 0, 0, 3) });
            _cmbCameraType = new ComboBox { Width = 200, HorizontalAlignment = HorizontalAlignment.Left };
            _cmbCameraType.Items.Add(new ComboBoxItem { Content = "相机", Tag = CameraType.Camera });
            _cmbCameraType.Items.Add(new ComboBoxItem { Content = "扫码枪", Tag = CameraType.Scanner });
            _cmbCameraType.SelectedIndex = (int)CameraType;
            typePanel.Children.Add(_cmbCameraType);
            mainPanel.Children.Add(typePanel);

            // 识别名称
            AddTextBoxControl(mainPanel, "识别名称:", out _txtSection, "", 200);

            // 通讯方式
            var commPanel = new StackPanel { Margin = new Thickness(0, 0, 0, 10) };
            commPanel.Children.Add(new TextBlock { Text = "通讯方式:", Margin = new Thickness(0, 0, 0, 3) });
            _cmbCommunicationMode = new ComboBox { Width = 200, HorizontalAlignment = HorizontalAlignment.Left };
            _cmbCommunicationMode.Items.Add(new ComboBoxItem { Content = "不连接", Tag = CameraCommunicationMode.None });
            _cmbCommunicationMode.Items.Add(new ComboBoxItem { Content = "Ethernet 网络", Tag = CameraCommunicationMode.Ethernet });
            _cmbCommunicationMode.Items.Add(new ComboBoxItem { Content = "RS232 串口", Tag = CameraCommunicationMode.RS232 });
            _cmbCommunicationMode.SelectedIndex = (int)CommunicationMode;
            _cmbCommunicationMode.SelectionChanged += CmbCommunicationMode_SelectionChanged;
            commPanel.Children.Add(_cmbCommunicationMode);
            mainPanel.Children.Add(commPanel);

            // Ethernet 配置面板
            _panelEthernet = new StackPanel();
            AddTextBoxControl(_panelEthernet, "IP地址:", out _txtHost, "192.168.1.100", 200);
            AddTextBoxControl(_panelEthernet, "端口号:", out _txtPort, "9004", 100);
            mainPanel.Children.Add(_panelEthernet);

            // 等级判定
            var gradePanel = new StackPanel { Margin = new Thickness(0, 0, 0, 10) };
            gradePanel.Children.Add(new TextBlock { Text = "等级判定:", Margin = new Thickness(0, 0, 0, 3) });
            _cmbCameraGradeDetermination = new ComboBox { Width = 200, HorizontalAlignment = HorizontalAlignment.Left };
            _cmbCameraGradeDetermination.Items.Add(new ComboBoxItem { Content = "不进行等级判定", Tag = CameraGradeDetermination.None });
            _cmbCameraGradeDetermination.Items.Add(new ComboBoxItem { Content = "A级以上", Tag = CameraGradeDetermination.GradeA });
            _cmbCameraGradeDetermination.Items.Add(new ComboBoxItem { Content = "B级以上", Tag = CameraGradeDetermination.GradeB });
            _cmbCameraGradeDetermination.Items.Add(new ComboBoxItem { Content = "C级以上", Tag = CameraGradeDetermination.GradeC });
            _cmbCameraGradeDetermination.Items.Add(new ComboBoxItem { Content = "D级以上", Tag = CameraGradeDetermination.GradeD });
            _cmbCameraGradeDetermination.Items.Add(new ComboBoxItem { Content = "F级（不判定）", Tag = CameraGradeDetermination.GradeF });
            _cmbCameraGradeDetermination.SelectedIndex = 0;
            gradePanel.Children.Add(_cmbCameraGradeDetermination);
            mainPanel.Children.Add(gradePanel);

            // 超时和延时
            AddTextBoxControl(mainPanel, "超时时间(ms):", out _txtTimeout, "5000", 100);
            AddTextBoxControl(mainPanel, "前延时(ms):", out _txtFrontDelay, "500", 100);
            AddTextBoxControl(mainPanel, "后延时(ms):", out _txtAfterDelay, "500", 100);
            AddTextBoxControl(mainPanel, "重试次数:", out _txtRetryCount, "3", 100);

            // 开始指令
            var startCmdPanel = new StackPanel { Margin = new Thickness(0, 0, 0, 10) };
            startCmdPanel.Children.Add(new TextBlock { Text = "开始指令:", Margin = new Thickness(0, 0, 0, 3) });
            var startCmdRow = new StackPanel { Orientation = Orientation.Horizontal };
            _txtStartCommand = new TextBox { Width = 150, Text = "LON\\r" };
            startCmdRow.Children.Add(_txtStartCommand);
            _chkStartCommandHex = new CheckBox { Content = "HEX", Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            startCmdRow.Children.Add(_chkStartCommandHex);
            startCmdPanel.Children.Add(startCmdRow);
            mainPanel.Children.Add(startCmdPanel);

            // 停止指令
            var stopCmdPanel = new StackPanel { Margin = new Thickness(0, 0, 0, 10) };
            stopCmdPanel.Children.Add(new TextBlock { Text = "停止指令:", Margin = new Thickness(0, 0, 0, 3) });
            var stopCmdRow = new StackPanel { Orientation = Orientation.Horizontal };
            _txtStopCommand = new TextBox { Width = 150, Text = "LOFF\\r" };
            stopCmdRow.Children.Add(_txtStopCommand);
            _chkStopCommandHex = new CheckBox { Content = "HEX", Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            stopCmdRow.Children.Add(_chkStopCommandHex);
            stopCmdPanel.Children.Add(stopCmdRow);
            mainPanel.Children.Add(stopCmdPanel);

            // 连接按钮
            var buttonPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 15, 0, 0)
            };

            _btnConnect = new Button
            {
                Content = "连接",
                Width = 80,
                Height = 30,
                Background = new SolidColorBrush(Color.FromRgb(34, 197, 94)),
                Foreground = Brushes.White,
                FontWeight = FontWeights.Bold
            };
            _btnConnect.Click += BtnConnect_Click;
            buttonPanel.Children.Add(_btnConnect);

            _btnDisconnect = new Button
            {
                Content = "断开",
                Width = 80,
                Height = 30,
                Margin = new Thickness(10, 0, 0, 0),
                Background = new SolidColorBrush(Color.FromRgb(239, 68, 68)),
                Foreground = Brushes.White,
                FontWeight = FontWeights.Bold
            };
            _btnDisconnect.Click += BtnDisconnect_Click;
            buttonPanel.Children.Add(_btnDisconnect);

            mainPanel.Children.Add(buttonPanel);

            // 连接状态
            var statusPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 10, 0, 0)
            };
            statusPanel.Children.Add(new TextBlock { Text = "连接状态: ", VerticalAlignment = VerticalAlignment.Center });

            _indicatorStatus = new Ellipse
            {
                Width = 12,
                Height = 12,
                Fill = Brushes.Gray,
                Margin = new Thickness(5, 0, 5, 0)
            };
            statusPanel.Children.Add(_indicatorStatus);

            _txtConnectStatus = new TextBlock
            {
                Text = "未连接",
                VerticalAlignment = VerticalAlignment.Center
            };
            statusPanel.Children.Add(_txtConnectStatus);

            mainPanel.Children.Add(statusPanel);

            container.Children.Add(mainPanel);

            // 更新控件可见性
            UpdateControlsVisibility();
        }

        /// <summary>
        /// 添加文本框控件
        /// </summary>
        private void AddTextBoxControl(StackPanel parent, string label,
            out TextBox textBox, string defaultValue, double width)
        {
            var panel = new StackPanel { Margin = new Thickness(0, 0, 0, 10) };
            panel.Children.Add(new TextBlock { Text = label, Margin = new Thickness(0, 0, 0, 3) });
            textBox = new TextBox
            {
                Width = width,
                HorizontalAlignment = HorizontalAlignment.Left,
                Text = defaultValue
            };
            panel.Children.Add(textBox);
            parent.Children.Add(panel);
        }

        /// <summary>
        /// 通讯方式变更事件
        /// </summary>
        private void CmbCommunicationMode_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateControlsVisibility();
        }

        /// <summary>
        /// 根据通讯方式更新控件可见性
        /// </summary>
        private void UpdateControlsVisibility()
        {
            if (_panelEthernet == null || _cmbCommunicationMode == null) return;

            var mode = (CameraCommunicationMode)_cmbCommunicationMode.SelectedIndex;

            switch (mode)
            {
                case CameraCommunicationMode.None:
                    _panelEthernet.Visibility = Visibility.Collapsed;
                    break;
                case CameraCommunicationMode.Ethernet:
                    _panelEthernet.Visibility = Visibility.Visible;
                    break;
                case CameraCommunicationMode.RS232:
                    _panelEthernet.Visibility = Visibility.Collapsed;
                    // TODO: 显示RS232配置面板
                    break;
            }
        }

        /// <summary>
        /// 将配置参数同步到控件
        /// </summary>
        public void SyncConfigToControls()
        {
            if (_cmbCameraType != null) _cmbCameraType.SelectedIndex = (int)CameraType;
            if (_txtSection != null) _txtSection.Text = Section;
            if (_cmbCommunicationMode != null) _cmbCommunicationMode.SelectedIndex = (int)CommunicationMode;
            if (_txtHost != null) _txtHost.Text = Host;
            if (_txtPort != null) _txtPort.Text = Port.ToString();
            if (_cmbCameraGradeDetermination != null) _cmbCameraGradeDetermination.SelectedIndex = (int)CameraGradeDetermination;
            if (_txtTimeout != null) _txtTimeout.Text = Timeout.ToString();
            if (_txtFrontDelay != null) _txtFrontDelay.Text = FrontDelay.ToString();
            if (_txtAfterDelay != null) _txtAfterDelay.Text = AfterDelay.ToString();
            if (_txtRetryCount != null) _txtRetryCount.Text = RetryCount.ToString();
            if (_txtStartCommand != null) _txtStartCommand.Text = StartCommand.Replace("\r", "\\r").Replace("\n", "\\n");
            if (_chkStartCommandHex != null) _chkStartCommandHex.IsChecked = StartCommandHex;
            if (_txtStopCommand != null) _txtStopCommand.Text = StopCommand.Replace("\r", "\\r").Replace("\n", "\\n");
            if (_chkStopCommandHex != null) _chkStopCommandHex.IsChecked = StopCommandHex;
            UpdateControlsVisibility();
            UpdateConnectionStatus();
        }

        /// <summary>
        /// 从控件同步参数到配置
        /// </summary>
        public void SyncControlsToConfig()
        {
            CameraType = (CameraType)(_cmbCameraType?.SelectedIndex ?? 1);
            Section = _txtSection?.Text.Trim() ?? string.Empty;
            CommunicationMode = (CameraCommunicationMode)(_cmbCommunicationMode?.SelectedIndex ?? 1);
            Host = _txtHost?.Text.Trim() ?? "192.168.1.100";
            int.TryParse(_txtPort?.Text.Trim(), out int port);
            Port = port > 0 ? port : 9004;
            CameraGradeDetermination = (CameraGradeDetermination)(_cmbCameraGradeDetermination?.SelectedIndex ?? 0);
            int.TryParse(_txtTimeout?.Text.Trim(), out int timeout);
            Timeout = timeout > 0 ? timeout : 5000;
            int.TryParse(_txtFrontDelay?.Text.Trim(), out int frontDelay);
            FrontDelay = frontDelay >= 0 ? frontDelay : 500;
            int.TryParse(_txtAfterDelay?.Text.Trim(), out int afterDelay);
            AfterDelay = afterDelay >= 0 ? afterDelay : 500;
            int.TryParse(_txtRetryCount?.Text.Trim(), out int retry);
            RetryCount = retry > 0 ? retry : 3;
            StartCommand = (_txtStartCommand?.Text ?? "LON\\r").Replace("\\r", "\r").Replace("\\n", "\n");
            StartCommandHex = _chkStartCommandHex?.IsChecked ?? false;
            StopCommand = (_txtStopCommand?.Text ?? "LOFF\\r").Replace("\\r", "\r").Replace("\\n", "\n");
            StopCommandHex = _chkStopCommandHex?.IsChecked ?? false;
        }

        /// <summary>
        /// 更新连接状态显示
        /// </summary>
        public void UpdateConnectionStatus()
        {
            if (_indicatorStatus == null || _txtConnectStatus == null) return;

            if (IsConnected)
            {
                _indicatorStatus.Fill = new SolidColorBrush(Colors.LimeGreen);
                _txtConnectStatus.Text = "已连接";
            }
            else
            {
                _indicatorStatus.Fill = new SolidColorBrush(Colors.Gray);
                _txtConnectStatus.Text = "未连接";
            }
        }

        /// <summary>
        /// 连接按钮点击事件
        /// </summary>
        private void BtnConnect_Click(object sender, RoutedEventArgs e)
        {
            SyncControlsToConfig();
            SaveConfig();

            var result = InitConnect();
            UpdateConnectionStatus();

            if (result == CameraResultCode.Success)
            {
                MessageBox.Show($"连接成功!\n{Host}:{Port}", "成功",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                MessageBox.Show($"连接失败!\n{GetCameraResult(result)}", "失败",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 断开按钮点击事件
        /// </summary>
        private void BtnDisconnect_Click(object sender, RoutedEventArgs e)
        {
            Disconnect();
            UpdateConnectionStatus();
        }

        #endregion

        #region 连接管理

        /// <summary>
        /// 初始化连接
        /// </summary>
        public CameraResultCode InitConnect()
        {
            CameraContent = string.Empty;
            CameraGrade = string.Empty;

            switch (CommunicationMode)
            {
                case CameraCommunicationMode.None:
                    LastResultCode = CameraResultCode.ModeNotSet;
                    return LastResultCode;

                case CameraCommunicationMode.Ethernet:
                    if (string.IsNullOrEmpty(Host) || Port <= 0)
                    {
                        LastResultCode = CameraResultCode.ModeAbnormal;
                        return LastResultCode;
                    }

                    var (success, _) = _socketHelper.Connect(Host, Port);
                    LastResultCode = success ? CameraResultCode.Success : CameraResultCode.NetworkError;
                    return LastResultCode;

                case CameraCommunicationMode.RS232:
                    // TODO: RS232 连接实现
                    LastResultCode = CameraResultCode.ModeAbnormal;
                    return LastResultCode;

                default:
                    LastResultCode = CameraResultCode.ModeAbnormal;
                    return LastResultCode;
            }
        }

        /// <summary>
        /// 断开连接
        /// </summary>
        public void Disconnect()
        {
            _socketHelper?.Disconnect();
        }

        #endregion

        #region 扫描/拍照方法

        /// <summary>
        /// 获取相机/扫码枪内容
        /// </summary>
        /// <param name="comparison">比对内容（为空则不比对）</param>
        /// <returns>结果代码</returns>
        public CameraResultCode GetCameraContent(string? comparison = null)
        {
            CameraContent = string.Empty;
            CameraGrade = string.Empty;

            // 检查通讯方式
            if (CommunicationMode == CameraCommunicationMode.None)
            {
                LastResultCode = CameraResultCode.ModeNotSet;
                return LastResultCode;
            }

            // 检查连接状态
            if (!IsConnected)
            {
                var connectResult = InitConnect();
                if (connectResult != CameraResultCode.Success)
                {
                    return connectResult;
                }
            }

            // 前延时
            if (FrontDelay > 0)
            {
                System.Threading.Thread.Sleep(FrontDelay);
            }

            // 重试扫描
            for (int i = 0; i < RetryCount; i++)
            {
                LastResultCode = GetBaseCameraContent(comparison);

                if (LastResultCode == CameraResultCode.Success)
                {
                    break;
                }
            }

            // 后延时
            if (AfterDelay > 0)
            {
                System.Threading.Thread.Sleep(AfterDelay);
            }

            return LastResultCode;
        }

        /// <summary>
        /// 基础扫描/拍照方法
        /// </summary>
        private CameraResultCode GetBaseCameraContent(string? comparison)
        {
            try
            {
                if (CommunicationMode == CameraCommunicationMode.Ethernet)
                {
                    // 发送开始指令
                    byte[] startData = StartCommandHex
                        ? SocketHelper.HexStringToBytes(StartCommand)
                        : System.Text.Encoding.ASCII.GetBytes(StartCommand);

                    var (sendSuccess, _) = _socketHelper.Send(startData);
                    if (!sendSuccess)
                    {
                        return CameraResultCode.NetworkError;
                    }

                    // 接收响应
                    var (receiveData, receiveError) = _socketHelper.Receive();
                    if (receiveData == null)
                    {
                        return CameraResultCode.NoBarcode;
                    }

                    // 发送停止指令
                    byte[] stopData = StopCommandHex
                        ? SocketHelper.HexStringToBytes(StopCommand)
                        : System.Text.Encoding.ASCII.GetBytes(StopCommand);
                    _socketHelper.Send(stopData);

                    // 解析结果
                    return GetScannerGrade(receiveData, comparison);
                }
                else if (CommunicationMode == CameraCommunicationMode.RS232)
                {
                    // TODO: RS232 实现
                    return CameraResultCode.ModeAbnormal;
                }

                return CameraResultCode.ModeAbnormal;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"扫描异常: {ex.Message}");
                return CameraResultCode.NetworkError;
            }
        }

        /// <summary>
        /// 解析扫码等级
        /// </summary>
        private CameraResultCode GetScannerGrade(string sourceScanner, string? comparison)
        {
            if (string.IsNullOrEmpty(sourceScanner))
            {
                return CameraResultCode.NoBarcode;
            }

            // 检查是否返回 ERROR
            if (sourceScanner.Equals("ERROR", StringComparison.OrdinalIgnoreCase) ||
                sourceScanner.StartsWith("NG", StringComparison.OrdinalIgnoreCase))
            {
                return CameraResultCode.NoBarcode;
            }

            // 解析内容和等级（格式：内容,等级 或 内容:等级）
            string[] parts = sourceScanner.Split(new[] { ',', ':' }, StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length >= 1)
            {
                CameraContent = parts[0].Trim();
            }

            if (parts.Length >= 2)
            {
                CameraGrade = parts[parts.Length - 1].Trim();
            }

            // 比对内容
            if (!string.IsNullOrEmpty(comparison))
            {
                if (!CameraContent.Contains(comparison))
                {
                    return CameraResultCode.ContentMismatch;
                }
            }

            // 等级判定
            if (CameraGradeDetermination == CameraGradeDetermination.None || string.IsNullOrEmpty(CameraGrade))
            {
                return string.IsNullOrEmpty(CameraContent)
                    ? CameraResultCode.NoBarcode
                    : CameraResultCode.Success;
            }

            return ValidateGrade(CameraGrade);
        }

        /// <summary>
        /// 验证等级
        /// </summary>
        private CameraResultCode ValidateGrade(string grade)
        {
            int gradeValue = GetGradeValue(grade);

            if (gradeValue < 0)
            {
                return CameraResultCode.GradeAbnormal;
            }

            int requiredGrade = (int)CameraGradeDetermination;

            if (gradeValue <= requiredGrade)
            {
                return CameraResultCode.Success;
            }
            else
            {
                return CameraResultCode.GradeInsufficient;
            }
        }

        /// <summary>
        /// 获取等级数值
        /// </summary>
        private int GetGradeValue(string grade)
        {
            for (int i = 0; i < GradeArray.Length; i++)
            {
                if (GradeArray[i].Equals(grade, StringComparison.OrdinalIgnoreCase))
                {
                    return GradeValueArray[i];
                }
            }
            return -1;
        }

        #endregion

        #region 结果描述

        /// <summary>
        /// 根据结果代码获取描述
        /// </summary>
        public static string GetCameraResult(CameraResultCode resultCode)
        {
            return resultCode switch
            {
                CameraResultCode.Success => "读码成功",
                CameraResultCode.NoBarcode => "未扫出二维码信息",
                CameraResultCode.GradeInsufficient => "二维码等级不足",
                CameraResultCode.GradeAbnormal => "二维码等级异常",
                CameraResultCode.NotConnected => "扫码枪未通讯",
                CameraResultCode.ContentMismatch => "扫码信息不匹配",
                CameraResultCode.ModeNotSet => "未设置扫码枪连接方式",
                CameraResultCode.ModeAbnormal => "扫码枪连接方式设置异常",
                CameraResultCode.NetworkError => "网络通讯异常",
                _ => $"返回值异常，返回值：{(int)resultCode}"
            };
        }

        /// <summary>
        /// 获取最后一次结果描述
        /// </summary>
        public string GetLastResultDescription()
        {
            return GetCameraResult(LastResultCode);
        }

        #endregion

        #region 资源释放

        /// <summary>
        /// 释放资源
        /// </summary>
        public void Dispose()
        {
            if (!_disposed)
            {
                Disconnect();
                _socketHelper?.Dispose();
                _disposed = true;
            }
            GC.SuppressFinalize(this);
        }

        #endregion
    }
}
