using System;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using SocketLib;
using ScannerLib;

namespace KeyenceScannerLib
{
    /// <summary>
    /// 扫码结果代码
    /// </summary>
    public enum ScanResultCode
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
        ContentMismatch = 5
    }

    /// <summary>
    /// 通讯方式
    /// </summary>
    public enum CommunicationMode
    {
        /// <summary>
        /// 不连接扫码枪
        /// </summary>
        None = 0,

        /// <summary>
        /// 网络通讯方式
        /// </summary>
        Network = 1
    }

    /// <summary>
    /// 条码等级判定
    /// </summary>
    public enum GradeDetermination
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
    /// 基恩士扫码枪配置
    /// </summary>
    public class KeyenceScannerConfig
    {
        public string Section { get; set; } = string.Empty;
        public CommunicationMode CommunicationMode { get; set; } = CommunicationMode.Network;
        public string Host { get; set; } = "192.168.1.100";
        public int Port { get; set; } = 9004;
        public GradeDetermination GradeDetermination { get; set; } = GradeDetermination.None;
        public int Timeout { get; set; } = 5000;
        public int ExtendDelay { get; set; } = 500;
        public int ResetDelay { get; set; } = 500;
        public int ScanRetryCount { get; set; } = 3;
        public int BufferSize { get; set; } = 1024;
    }

    /// <summary>
    /// 基恩士(Keyence)扫码枪
    /// </summary>
    public class KeyenceScanner : ScannerBase
    {
        #region 基恩士指令常量

        /// <summary>
        /// 触发扫描指令
        /// </summary>
        protected override string TriggerCommand => "LON\r";

        /// <summary>
        /// 停止扫描指令
        /// </summary>
        protected override string StopCommand => "LOFF\r";

        /// <summary>
        /// 读取条码指令（单次触发读取）
        /// </summary>
        public const string CMD_TRIGGER_ON = "LON\r";

        /// <summary>
        /// 停止读取指令
        /// </summary>
        public const string CMD_TRIGGER_OFF = "LOFF\r";

        /// <summary>
        /// 复位指令
        /// </summary>
        public const string CMD_RESET = "RESET\r";

        /// <summary>
        /// 获取设备状态
        /// </summary>
        public const string CMD_STATUS = "STAT\r";

        #endregion

        #region 字段和属性

        // 配置文件路径
        private static readonly string DefaultConfigPath = Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory, "KeyenceScannerConfig.json");

        // 动态生成的控件引用
        private System.Windows.Controls.TextBox? _txtSection;
        private System.Windows.Controls.TextBox? _txtHost;
        private System.Windows.Controls.TextBox? _txtPort;
        private System.Windows.Controls.TextBox? _txtTimeout;
        private System.Windows.Controls.TextBox? _txtRetryCount;
        private System.Windows.Controls.TextBox? _txtExtendDelay;
        private System.Windows.Controls.TextBox? _txtResetDelay;
        private System.Windows.Controls.ComboBox? _cmbCommunicationMode;
        private System.Windows.Controls.ComboBox? _cmbGradeDetermination;
        private System.Windows.Controls.Button? _btnConnect;
        private System.Windows.Controls.Button? _btnDisconnect;
        private System.Windows.Shapes.Ellipse? _indicatorStatus;
        private System.Windows.Controls.TextBlock? _txtConnectStatus;

        /// <summary>
        /// 用于区别多个扫码枪连接时的识别名称
        /// </summary>
        public string Section { get; set; } = string.Empty;

        /// <summary>
        /// 扫码枪通讯方式
        /// </summary>
        public CommunicationMode CommunicationMode { get; set; } = CommunicationMode.Network;

        /// <summary>
        /// 扫码枪IP地址
        /// </summary>
        public string Host { get; set; } = "192.168.1.100";

        /// <summary>
        /// 扫码枪端口号
        /// </summary>
        public int PortNumber { get; set; } = 9004;

        /// <summary>
        /// 扫码枪等级判定
        /// </summary>
        public GradeDetermination GradeDetermination { get; set; } = GradeDetermination.None;

        /// <summary>
        /// 扫码超时时间（毫秒）
        /// </summary>
        public int ScannerTimeout { get; set; } = 5000;

        /// <summary>
        /// 气缸伸出延时（毫秒）
        /// </summary>
        public int ExtendDelay { get; set; } = 500;

        /// <summary>
        /// 气缸复位延时（毫秒）
        /// </summary>
        public int ResetDelay { get; set; } = 500;

        /// <summary>
        /// 重复扫码次数
        /// </summary>
        public int ScanRetryCount { get; set; } = 3;

        /// <summary>
        /// 最后一次扫码结果代码
        /// </summary>
        public ScanResultCode LastResultCode { get; private set; }

        /// <summary>
        /// 扫码内容（全局）
        /// </summary>
        public string ScannerContent { get; private set; } = string.Empty;

        /// <summary>
        /// 扫码等级（全局）
        /// </summary>
        public string ScannerGrade { get; private set; } = string.Empty;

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

        public KeyenceScanner() : base()
        {
        }

        public KeyenceScanner(string section) : base()
        {
            Section = section;
        }

        public KeyenceScanner(string ip, int port, int timeout = 5000, int bufferSize = 1024)
            : base(ip, port, timeout, bufferSize)
        {
            Host = ip;
            PortNumber = port;
            ScannerTimeout = timeout;
        }

        #endregion

        #region 配置读写

        /// <summary>
        /// 获取基恩士扫码枪的配置参数
        /// </summary>
        /// <param name="configPath">配置文件路径，为空则使用默认路径</param>
        /// <returns>是否成功读取</returns>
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
                var config = JsonSerializer.Deserialize<KeyenceScannerConfig>(json);

                if (config == null) return false;

                Section = config.Section;
                CommunicationMode = config.CommunicationMode;
                Host = config.Host;
                PortNumber = config.Port;
                GradeDetermination = config.GradeDetermination;
                ScannerTimeout = config.Timeout;
                ExtendDelay = config.ExtendDelay;
                ResetDelay = config.ResetDelay;
                ScanRetryCount = config.ScanRetryCount;

                return true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"读取配置失败: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 保存基恩士扫码枪的配置参数
        /// </summary>
        /// <param name="configPath">配置文件路径，为空则使用默认路径</param>
        /// <returns>是否成功保存</returns>
        public bool SaveConfig(string? configPath = null)
        {
            try
            {
                var path = configPath ?? GetConfigPath();

                var directory = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                var config = new KeyenceScannerConfig
                {
                    Section = Section,
                    CommunicationMode = CommunicationMode,
                    Host = Host,
                    Port = PortNumber,
                    GradeDetermination = GradeDetermination,
                    Timeout = ScannerTimeout,
                    ExtendDelay = ExtendDelay,
                    ResetDelay = ResetDelay,
                    ScanRetryCount = ScanRetryCount
                };

                var options = new JsonSerializerOptions { WriteIndented = true };
                var json = JsonSerializer.Serialize(config, options);
                File.WriteAllText(path, json);

                return true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"保存配置失败: {ex.Message}");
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

            return Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                $"KeyenceScannerConfig_{Section}.json");
        }

        #endregion

        #region 初始化控件

        /// <summary>
        /// 在指定容器中初始化扫码枪配置控件
        /// </summary>
        /// <param name="container">容器控件（如 Grid、StackPanel）</param>
        public void InitializeControls(System.Windows.Controls.Panel container)
        {
            container.Children.Clear();

            var mainPanel = new System.Windows.Controls.StackPanel
            {
                Margin = new System.Windows.Thickness(10)
            };

            // 识别名称
            AddTextBoxControl(mainPanel, "识别名称:", out _txtSection, "Scanner1", 200);

            // 通讯方式
            var commPanel = new System.Windows.Controls.StackPanel { Margin = new System.Windows.Thickness(0, 0, 0, 10) };
            commPanel.Children.Add(new System.Windows.Controls.TextBlock { Text = "通讯方式:", Margin = new System.Windows.Thickness(0, 0, 0, 3) });
            _cmbCommunicationMode = new System.Windows.Controls.ComboBox { Width = 200, HorizontalAlignment = System.Windows.HorizontalAlignment.Left };
            _cmbCommunicationMode.Items.Add(new System.Windows.Controls.ComboBoxItem { Content = "不连接", Tag = CommunicationMode.None });
            _cmbCommunicationMode.Items.Add(new System.Windows.Controls.ComboBoxItem { Content = "网络通讯", Tag = CommunicationMode.Network });
            _cmbCommunicationMode.SelectedIndex = 1;
            commPanel.Children.Add(_cmbCommunicationMode);
            mainPanel.Children.Add(commPanel);

            // IP地址
            AddTextBoxControl(mainPanel, "IP地址:", out _txtHost, "192.168.1.100", 200);

            // 端口号
            AddTextBoxControl(mainPanel, "端口号:", out _txtPort, "9004", 100);

            // 超时时间
            AddTextBoxControl(mainPanel, "超时时间(ms):", out _txtTimeout, "5000", 100);

            // 重试次数
            AddTextBoxControl(mainPanel, "重试次数:", out _txtRetryCount, "3", 100);

            // 气缸伸出延时
            AddTextBoxControl(mainPanel, "气缸伸出延时(ms):", out _txtExtendDelay, "500", 100);

            // 气缸复位延时
            AddTextBoxControl(mainPanel, "气缸复位延时(ms):", out _txtResetDelay, "500", 100);

            // 等级判定
            var gradePanel = new System.Windows.Controls.StackPanel { Margin = new System.Windows.Thickness(0, 0, 0, 10) };
            gradePanel.Children.Add(new System.Windows.Controls.TextBlock { Text = "等级判定:", Margin = new System.Windows.Thickness(0, 0, 0, 3) });
            _cmbGradeDetermination = new System.Windows.Controls.ComboBox { Width = 200, HorizontalAlignment = System.Windows.HorizontalAlignment.Left };
            _cmbGradeDetermination.Items.Add(new System.Windows.Controls.ComboBoxItem { Content = "不进行等级判定", Tag = GradeDetermination.None });
            _cmbGradeDetermination.Items.Add(new System.Windows.Controls.ComboBoxItem { Content = "A级以上", Tag = GradeDetermination.GradeA });
            _cmbGradeDetermination.Items.Add(new System.Windows.Controls.ComboBoxItem { Content = "B级以上", Tag = GradeDetermination.GradeB });
            _cmbGradeDetermination.Items.Add(new System.Windows.Controls.ComboBoxItem { Content = "C级以上", Tag = GradeDetermination.GradeC });
            _cmbGradeDetermination.Items.Add(new System.Windows.Controls.ComboBoxItem { Content = "D级以上", Tag = GradeDetermination.GradeD });
            _cmbGradeDetermination.Items.Add(new System.Windows.Controls.ComboBoxItem { Content = "F级（不判定）", Tag = GradeDetermination.GradeF });
            _cmbGradeDetermination.SelectedIndex = 0;
            gradePanel.Children.Add(_cmbGradeDetermination);
            mainPanel.Children.Add(gradePanel);

            // 连接按钮
            var buttonPanel = new System.Windows.Controls.StackPanel
            {
                Orientation = System.Windows.Controls.Orientation.Horizontal,
                Margin = new System.Windows.Thickness(0, 15, 0, 0)
            };

            _btnConnect = new System.Windows.Controls.Button
            {
                Content = "连接",
                Width = 80,
                Height = 30,
                Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(34, 197, 94)),
                Foreground = System.Windows.Media.Brushes.White,
                FontWeight = System.Windows.FontWeights.Bold
            };
            _btnConnect.Click += BtnConnect_Click;
            buttonPanel.Children.Add(_btnConnect);

            _btnDisconnect = new System.Windows.Controls.Button
            {
                Content = "断开",
                Width = 80,
                Height = 30,
                Margin = new System.Windows.Thickness(10, 0, 0, 0),
                Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(239, 68, 68)),
                Foreground = System.Windows.Media.Brushes.White,
                FontWeight = System.Windows.FontWeights.Bold
            };
            _btnDisconnect.Click += BtnDisconnect_Click;
            buttonPanel.Children.Add(_btnDisconnect);

            mainPanel.Children.Add(buttonPanel);

            // 连接状态
            var statusPanel = new System.Windows.Controls.StackPanel
            {
                Orientation = System.Windows.Controls.Orientation.Horizontal,
                Margin = new System.Windows.Thickness(0, 10, 0, 0)
            };
            statusPanel.Children.Add(new System.Windows.Controls.TextBlock { Text = "连接状态: ", VerticalAlignment = System.Windows.VerticalAlignment.Center });

            _indicatorStatus = new System.Windows.Shapes.Ellipse
            {
                Width = 12,
                Height = 12,
                Fill = System.Windows.Media.Brushes.Gray,
                Margin = new System.Windows.Thickness(5, 0, 5, 0)
            };
            statusPanel.Children.Add(_indicatorStatus);

            _txtConnectStatus = new System.Windows.Controls.TextBlock
            {
                Text = "未连接",
                VerticalAlignment = System.Windows.VerticalAlignment.Center
            };
            statusPanel.Children.Add(_txtConnectStatus);

            mainPanel.Children.Add(statusPanel);

            container.Children.Add(mainPanel);
        }

        /// <summary>
        /// 添加文本框控件
        /// </summary>
        private void AddTextBoxControl(System.Windows.Controls.StackPanel parent, string label,
            out System.Windows.Controls.TextBox textBox, string defaultValue, double width)
        {
            var panel = new System.Windows.Controls.StackPanel { Margin = new System.Windows.Thickness(0, 0, 0, 10) };
            panel.Children.Add(new System.Windows.Controls.TextBlock { Text = label, Margin = new System.Windows.Thickness(0, 0, 0, 3) });
            textBox = new System.Windows.Controls.TextBox
            {
                Width = width,
                HorizontalAlignment = System.Windows.HorizontalAlignment.Left,
                Text = defaultValue
            };
            panel.Children.Add(textBox);
            parent.Children.Add(panel);
        }

        /// <summary>
        /// 将配置参数同步到控件
        /// </summary>
        public void SyncConfigToControls()
        {
            if (_txtSection != null) _txtSection.Text = Section;
            if (_txtHost != null) _txtHost.Text = Host;
            if (_txtPort != null) _txtPort.Text = PortNumber.ToString();
            if (_txtTimeout != null) _txtTimeout.Text = ScannerTimeout.ToString();
            if (_txtRetryCount != null) _txtRetryCount.Text = ScanRetryCount.ToString();
            if (_txtExtendDelay != null) _txtExtendDelay.Text = ExtendDelay.ToString();
            if (_txtResetDelay != null) _txtResetDelay.Text = ResetDelay.ToString();
            if (_cmbCommunicationMode != null) _cmbCommunicationMode.SelectedIndex = (int)CommunicationMode;
            if (_cmbGradeDetermination != null) _cmbGradeDetermination.SelectedIndex = (int)GradeDetermination;
            UpdateConnectionStatus();
        }

        /// <summary>
        /// 从控件同步参数到配置
        /// </summary>
        public void SyncControlsToConfig()
        {
            Section = _txtSection?.Text.Trim() ?? string.Empty;
            Host = _txtHost?.Text.Trim() ?? "192.168.1.100";
            int.TryParse(_txtPort?.Text.Trim(), out int port);
            PortNumber = port > 0 ? port : 9004;
            int.TryParse(_txtTimeout?.Text.Trim(), out int timeout);
            ScannerTimeout = timeout > 0 ? timeout : 5000;
            int.TryParse(_txtRetryCount?.Text.Trim(), out int retry);
            ScanRetryCount = retry > 0 ? retry : 3;
            int.TryParse(_txtExtendDelay?.Text.Trim(), out int extend);
            ExtendDelay = extend >= 0 ? extend : 500;
            int.TryParse(_txtResetDelay?.Text.Trim(), out int reset);
            ResetDelay = reset >= 0 ? reset : 500;
            CommunicationMode = (CommunicationMode)(_cmbCommunicationMode?.SelectedIndex ?? 1);
            GradeDetermination = (GradeDetermination)(_cmbGradeDetermination?.SelectedIndex ?? 0);
        }

        /// <summary>
        /// 更新连接状态显示
        /// </summary>
        public void UpdateConnectionStatus()
        {
            if (_indicatorStatus == null || _txtConnectStatus == null) return;

            if (IsConnected)
            {
                _indicatorStatus.Fill = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Colors.LimeGreen);
                _txtConnectStatus.Text = "已连接";
            }
            else
            {
                _indicatorStatus.Fill = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Colors.Gray);
                _txtConnectStatus.Text = "未连接";
            }
        }

        /// <summary>
        /// 连接按钮点击事件
        /// </summary>
        private void BtnConnect_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            SyncControlsToConfig();
            SaveConfig();

            if (CommunicationMode == CommunicationMode.None)
            {
                System.Windows.MessageBox.Show("通讯方式设置为不连接", "提示",
                    System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
                return;
            }

            if (Connect(Host, PortNumber))
            {
                UpdateConnectionStatus();
                System.Windows.MessageBox.Show($"连接成功!\n{Host}:{PortNumber}", "成功",
                    System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
            }
            else
            {
                UpdateConnectionStatus();
                System.Windows.MessageBox.Show($"连接失败!\n{LastError}", "失败",
                    System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 断开按钮点击事件
        /// </summary>
        private void BtnDisconnect_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            Disconnect();
            UpdateConnectionStatus();
        }

        #endregion

        #region 连接管理

        /// <summary>
        /// 初始化基恩士扫码枪的连接
        /// </summary>
        /// <returns>连接成功返回true，失败返回false</returns>
        public bool InitConnect()
        {
            if (CommunicationMode == CommunicationMode.None)
            {
                return false;
            }

            return Connect(Host, PortNumber);
        }

        /// <summary>
        /// 初始化基恩士扫码枪的连接（从配置文件）
        /// </summary>
        /// <param name="configPath">配置文件路径</param>
        /// <returns>连接成功返回true，失败返回false</returns>
        public bool InitConnectFromConfig(string? configPath = null)
        {
            GetConfig(configPath);
            return InitConnect();
        }

        #endregion

        #region 扫描方法

        /// <summary>
        /// 触发扫描并获取条码
        /// </summary>
        /// <param name="timeout">超时时间（毫秒）</param>
        /// <returns>扫描结果</returns>
        public override ScanResult Scan(int timeout = 0)
        {
            int actualTimeout = timeout > 0 ? timeout : ScannerTimeout;
            var result = new ScanResult();
            var stopwatch = Stopwatch.StartNew();

            try
            {
                if (!IsConnected)
                {
                    result.Success = false;
                    result.Error = "未连接到扫码枪";
                    LastResultCode = ScanResultCode.NotConnected;
                    return result;
                }

                // 发送触发指令并等待响应
                bool success = _socketHelper.GetServerReceive(
                    TriggerCommand,
                    actualTimeout,
                    null,
                    true,
                    out string? response
                );

                stopwatch.Stop();
                result.ElapsedMilliseconds = stopwatch.ElapsedMilliseconds;

                if (success && !string.IsNullOrEmpty(response))
                {
                    result.Barcode = ParseBarcode(response);
                    result.Success = !string.IsNullOrEmpty(result.Barcode);

                    if (result.Success)
                    {
                        ScannerContent = result.Barcode!;
                        LastResultCode = ScanResultCode.Success;
                    }
                    else
                    {
                        result.Error = "未读取到条码";
                        LastResultCode = ScanResultCode.NoBarcode;
                    }
                }
                else
                {
                    result.Success = false;
                    result.Error = _socketHelper.LastError ?? "扫描失败";
                    LastResultCode = ScanResultCode.NoBarcode;
                }
            }
            catch (Exception ex)
            {
                stopwatch.Stop();
                result.Success = false;
                result.Error = ex.Message;
                result.ElapsedMilliseconds = stopwatch.ElapsedMilliseconds;
                LastResultCode = ScanResultCode.NoBarcode;
            }

            return result;
        }

        /// <summary>
        /// 读取基恩士扫码枪的内容（带重试）
        /// </summary>
        /// <param name="comparison">需要比对信息（为空时则不比对）</param>
        /// <param name="deleteStr">需要删除的字符串信息</param>
        /// <param name="timeout">超时时间</param>
        /// <returns>扫码结果代码</returns>
        public ScanResultCode GetBarCodeContent(
            string? comparison = null,
            string? deleteStr = null,
            int timeout = 0)
        {
            int actualTimeout = timeout > 0 ? timeout : ScannerTimeout;

            // 检查连接状态
            if (CommunicationMode == CommunicationMode.None || !IsConnected)
            {
                LastResultCode = ScanResultCode.NotConnected;
                return LastResultCode;
            }

            // 重试扫码
            for (int i = 0; i < ScanRetryCount; i++)
            {
                var result = Scan(actualTimeout);

                if (result.Success && !string.IsNullOrEmpty(result.Barcode))
                {
                    string barcode = result.Barcode;

                    // 删除指定字符串
                    if (!string.IsNullOrEmpty(deleteStr))
                    {
                        barcode = barcode.Replace(deleteStr, "");
                    }

                    // 解析等级
                    LastResultCode = GetBarCodeGrade(barcode);

                    // 如果读码成功且需要比对
                    if (LastResultCode == ScanResultCode.Success &&
                        !string.IsNullOrEmpty(comparison))
                    {
                        if (!ScannerContent.Contains(comparison))
                        {
                            LastResultCode = ScanResultCode.ContentMismatch;
                        }
                    }

                    // 成功则返回
                    if (LastResultCode == ScanResultCode.Success)
                    {
                        return LastResultCode;
                    }
                }
            }

            // 重试后仍失败
            if (LastResultCode == ScanResultCode.Success)
            {
                LastResultCode = ScanResultCode.NoBarcode;
            }

            return LastResultCode;
        }

        /// <summary>
        /// 读取基恩士扫码枪的内容（带自定义指令）
        /// </summary>
        /// <param name="onCommand">开始扫描指令</param>
        /// <param name="offCommand">停止扫描指令</param>
        /// <param name="comparison">需要比对信息</param>
        /// <param name="deleteStr">需要删除的字符串</param>
        /// <param name="timeout">超时时间</param>
        /// <returns>扫码结果代码</returns>
        public ScanResultCode GetBarCodeContentWithCommand(
            string onCommand,
            string offCommand,
            string? comparison = null,
            string? deleteStr = null,
            int timeout = 0)
        {
            int actualTimeout = timeout > 0 ? timeout : ScannerTimeout;

            if (CommunicationMode == CommunicationMode.None || !IsConnected)
            {
                LastResultCode = ScanResultCode.NotConnected;
                return LastResultCode;
            }

            for (int i = 0; i < ScanRetryCount; i++)
            {
                // 发送自定义触发指令
                bool success = _socketHelper.GetServerReceive(
                    onCommand,
                    actualTimeout,
                    null,
                    true,
                    out string? response
                );

                if (success && !string.IsNullOrEmpty(response))
                {
                    string barcode = ParseBarcode(response) ?? string.Empty;

                    if (!string.IsNullOrEmpty(deleteStr))
                    {
                        barcode = barcode.Replace(deleteStr, "");
                    }

                    LastResultCode = GetBarCodeGrade(barcode);

                    if (LastResultCode == ScanResultCode.Success &&
                        !string.IsNullOrEmpty(comparison) &&
                        !ScannerContent.Contains(comparison))
                    {
                        LastResultCode = ScanResultCode.ContentMismatch;
                    }

                    if (LastResultCode == ScanResultCode.Success)
                    {
                        // 发送停止指令
                        _socketHelper.GetServerReceive(offCommand, 1000, null, false, out _);
                        return LastResultCode;
                    }
                }
            }

            // 发送停止指令
            _socketHelper.GetServerReceive(offCommand, 1000, null, false, out _);

            if (LastResultCode == ScanResultCode.Success)
            {
                LastResultCode = ScanResultCode.NoBarcode;
            }

            return LastResultCode;
        }

        /// <summary>
        /// 触发扫描（不等待结果）
        /// </summary>
        public bool TriggerOn()
        {
            return _socketHelper.GetServerReceive(CMD_TRIGGER_ON, 1000, null, false, out _);
        }

        /// <summary>
        /// 停止扫描
        /// </summary>
        public bool TriggerOff()
        {
            return _socketHelper.GetServerReceive(CMD_TRIGGER_OFF, 1000, null, false, out _);
        }

        /// <summary>
        /// 复位扫码枪
        /// </summary>
        public bool ResetScanner()
        {
            return _socketHelper.GetServerReceive(CMD_RESET, 2000, null, false, out _);
        }

        /// <summary>
        /// 获取设备状态
        /// </summary>
        public string? GetStatus()
        {
            _socketHelper.GetServerReceive(CMD_STATUS, 2000, null, true, out string? response);
            return response;
        }

        #endregion

        #region 等级解析

        /// <summary>
        /// 输入扫码枪原始数据，获取相应内容和等级
        /// </summary>
        /// <param name="sourceBarCode">扫码枪原始数据</param>
        /// <returns>扫码结果代码</returns>
        public ScanResultCode GetBarCodeGrade(string sourceBarCode)
        {
            ScannerContent = string.Empty;
            ScannerGrade = string.Empty;

            if (string.IsNullOrEmpty(sourceBarCode))
            {
                return ScanResultCode.NoBarcode;
            }

            // 基恩士返回格式通常为: 条码内容,等级
            // 例如: "1234567890,A" 或 "1234567890,1"
            string[] parts = sourceBarCode.Split(',');

            if (parts.Length >= 1)
            {
                ScannerContent = parts[0].Trim();
            }

            if (parts.Length >= 2)
            {
                ScannerGrade = parts[1].Trim();
            }

            // 如果没有等级信息或不进行等级判定
            if (string.IsNullOrEmpty(ScannerGrade) || GradeDetermination == GradeDetermination.None)
            {
                return string.IsNullOrEmpty(ScannerContent) 
                    ? ScanResultCode.NoBarcode 
                    : ScanResultCode.Success;
            }

            // 验证等级
            return ValidateGrade(ScannerGrade);
        }

        /// <summary>
        /// 验证条码等级是否满足要求
        /// </summary>
        private ScanResultCode ValidateGrade(string grade)
        {
            int gradeValue = GetGradeValue(grade);

            if (gradeValue < 0)
            {
                return ScanResultCode.GradeAbnormal;
            }

            int requiredGrade = (int)GradeDetermination;

            if (gradeValue <= requiredGrade)
            {
                return ScanResultCode.Success;
            }
            else
            {
                return ScanResultCode.GradeInsufficient;
            }
        }

        /// <summary>
        /// 获取等级对应的数值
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
            return -1; // 未知等级
        }

        #endregion

        #region 结果描述

        /// <summary>
        /// 根据扫码的反馈值，获取相应的扫码结果描述
        /// </summary>
        /// <param name="resultCode">结果代码</param>
        /// <returns>结果描述</returns>
        public static string GetScannerResult(ScanResultCode resultCode)
        {
            return resultCode switch
            {
                ScanResultCode.Success => "读码成功",
                ScanResultCode.NoBarcode => "未扫出条码",
                ScanResultCode.GradeInsufficient => "条码等级不足",
                ScanResultCode.GradeAbnormal => "条码等级异常",
                ScanResultCode.NotConnected => "扫码枪未通讯",
                ScanResultCode.ContentMismatch => "扫码信息不匹配",
                _ => "未知错误"
            };
        }

        /// <summary>
        /// 获取最后一次扫码结果描述
        /// </summary>
        public string GetLastResultDescription()
        {
            return GetScannerResult(LastResultCode);
        }

        #endregion

        #region 解析方法

        /// <summary>
        /// 解析基恩士返回的条码数据
        /// </summary>
        protected override string? ParseBarcode(string? rawResponse)
        {
            if (string.IsNullOrEmpty(rawResponse))
                return null;

            // 移除回车换行和前后空格
            string barcode = rawResponse.Trim().Replace("\r", "").Replace("\n", "");

            // 基恩士读取失败通常返回 "ERROR" 或 "NG"
            if (barcode.Equals("ERROR", StringComparison.OrdinalIgnoreCase) ||
                barcode.Equals("NG", StringComparison.OrdinalIgnoreCase) ||
                barcode.StartsWith("NG,", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            return barcode;
        }

        #endregion

        #region 便捷方法

        /// <summary>
        /// 连接并扫描（一次性操作）
        /// </summary>
        public static ScanResult ScanOnce(string ip, int port, int timeout = 5000)
        {
            using var scanner = new KeyenceScanner();

            if (!scanner.Connect(ip, port))
            {
                return new ScanResult
                {
                    Success = false,
                    Error = scanner.LastError ?? "连接失败"
                };
            }

            return scanner.Scan(timeout);
        }

        #endregion
    }
}
