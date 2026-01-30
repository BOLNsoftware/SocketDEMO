using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;

namespace SocketLib
{
    /// <summary>
    /// Socket 工作模式
    /// </summary>
    public enum SocketMode
    {
        /// <summary>
        /// 客户端模式
        /// </summary>
        Client,
        /// <summary>
        /// 服务端模式
        /// </summary>
        Server
    }

    /// <summary>
    /// 网络配置参数类（用于序列化）
    /// </summary>
    public class SocketConfig
    {
        public SocketMode Mode { get; set; } = SocketMode.Client;
        public string ServerIP { get; set; } = string.Empty;
        public int Port { get; set; } = 1215;
        public int Timeout { get; set; } = 5000;
        public int BufferSize { get; set; } = 1024;
        public string EncodingName { get; set; } = "ASCII";
    }

    /// <summary>
    /// Socket 通讯帮助类
    /// </summary>
    public class SocketHelper : IDisposable
    {
        #region 字段和属性

        private Socket? _socket;
        private bool _isConnected;
        private bool _disposed;

        // 网络连接参数
        private SocketMode _mode = SocketMode.Client;
        private string _serverIP = string.Empty;
        private int _port = 8080;
        private int _timeout = 5000;
        private int _bufferSize = 1024;
        private string _encodingName = "ASCII";

        // 自动应答映射表（请求内容 -> 响应内容）
        private readonly Dictionary<string, string> _autoReplyMap = new();

        // 配置文件路径
        private static readonly string DefaultConfigPath = Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory, "SocketConfig.json");

        // 动态生成的控件引用
        private ComboBox? _cmbMode;
        private ComboBox? _cmbEncoding;
        private TextBox? _txtServerIP;
        private TextBox? _txtPort;
        private TextBox? _txtTimeout;
        private TextBox? _txtBufferSize;
        private StackPanel? _ipPanel;

        /// <summary>
        /// 是否已连接
        /// </summary>
        public bool IsConnected => _isConnected && _socket?.Connected == true;



        /// <summary>
        /// 服务器IP地址
        /// </summary>
        public string ServerIP => _serverIP;

        /// <summary>
        /// 端口号
        /// </summary>
        public int Port => _port;

        /// <summary>
        /// 超时时间（毫秒）
        /// </summary>
        public int Timeout => _timeout;

        /// <summary>
        /// 缓冲区大小
        /// </summary>
        public int BufferSize => _bufferSize;

        /// <summary>
        /// 工作模式（客户端/服务端）
        /// </summary>
        public SocketMode Mode => _mode;

        /// <summary>
        /// 编码格式名称
        /// </summary>
        public string EncodingName => _encodingName;

        /// <summary>
        /// 获取当前编码对象
        /// </summary>
        public Encoding CurrentEncoding => GetEncodingByName(_encodingName);

        /// <summary>
        /// 最后一次错误信息
        /// </summary>
        public string? LastError { get; private set; }

        #endregion

        #region 构造函数

        public SocketHelper()
        {
        }

        public SocketHelper(string serverIP, int port, int timeout = 5000, int bufferSize = 1024)
        {
            _serverIP = serverIP;
            _port = port;
            _timeout = timeout;
            _bufferSize = bufferSize;
        }

        #endregion

        #region 配置文件读写

        /// <summary>
        /// 从配置文件中读取网络参数
        /// </summary>
        /// <param name="configPath">配置文件路径，为空则使用默认路径</param>
        /// <returns>是否成功读取</returns>
        public bool GetConfiguration(string? configPath = null)
        {
            try
            {
                var path = configPath ?? DefaultConfigPath;

                if (!File.Exists(path))
                {
                    CreateDefaultConfigFile(path);
                    return false;
                }

                var json = File.ReadAllText(path);
                var config = JsonSerializer.Deserialize<SocketConfig>(json);

                if (config == null)
                {
                    return false;
                }

                _mode = config.Mode;
                _serverIP = config.ServerIP;
                _port = config.Port;
                _timeout = config.Timeout;
                _bufferSize = config.BufferSize;
                _encodingName = config.EncodingName;

                return true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"读取配置文件失败: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 保存网络参数至配置文件
        /// </summary>
        /// <param name="configPath">配置文件路径，为空则使用默认路径</param>
        /// <returns>是否成功保存</returns>
        public bool SaveConfiguration(string? configPath = null)
        {
            try
            {
                var path = configPath ?? DefaultConfigPath;

                var directory = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                var config = new SocketConfig
                {
                    Mode = _mode,
                    ServerIP = _serverIP,
                    Port = _port,
                    Timeout = _timeout,
                    BufferSize = _bufferSize,
                    EncodingName = _encodingName
                };

                var options = new JsonSerializerOptions
                {
                    WriteIndented = true
                };

                var json = JsonSerializer.Serialize(config, options);
                File.WriteAllText(path, json);

                return true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"保存配置文件失败: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 创建默认配置文件
        /// </summary>
        private void CreateDefaultConfigFile(string path)
        {
            try
            {
                var directory = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                var defaultConfig = new SocketConfig
                {
                    Mode = SocketMode.Client,
                    ServerIP = "127.0.0.1",
                    Port = 1215,
                    Timeout = 5000,
                    BufferSize = 1024,
                    EncodingName = "ASCII"
                };

                var options = new JsonSerializerOptions { WriteIndented = true };
                var json = JsonSerializer.Serialize(defaultConfig, options);
                File.WriteAllText(path, json);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"创建默认配置文件失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 将配置参数同步到控件（用于界面显示）
        /// </summary>
        public void SyncConfigToControls()
        {
            if (_cmbMode != null) _cmbMode.SelectedIndex = (int)_mode;
            if (_cmbEncoding != null) SetEncodingComboBoxSelection(_encodingName);
            if (_txtServerIP != null) _txtServerIP.Text = _serverIP;
            if (_txtPort != null) _txtPort.Text = _port.ToString();
            if (_txtTimeout != null) _txtTimeout.Text = _timeout.ToString();
            if (_txtBufferSize != null) _txtBufferSize.Text = _bufferSize.ToString();
            UpdateControlsVisibility();
        }

        /// <summary>
        /// 从控件同步参数到配置（用于保存前调用）
        /// </summary>
        public void SyncControlsToConfig()
        {
            _mode = _cmbMode?.SelectedIndex == 1 ? SocketMode.Server : SocketMode.Client;
            _encodingName = (_cmbEncoding?.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "UTF-8";
            _serverIP = _txtServerIP?.Text.Trim() ?? string.Empty;
            int.TryParse(_txtPort?.Text.Trim(), out _port);
            int.TryParse(_txtTimeout?.Text.Trim(), out _timeout);
            int.TryParse(_txtBufferSize?.Text.Trim(), out _bufferSize);
        }

        #endregion

        #region 初始化控件

        /// <summary>
        /// 在指定容器中初始化网络配置控件
        /// </summary>
        /// <param name="container">容器控件（如 Grid、StackPanel）</param>
        public void InitializeControls(Panel container)
        {
            container.Children.Clear();

            var mainPanel = new StackPanel
            {
                Margin = new Thickness(10)
            };

            // 工作模式选择
            var modePanel = new StackPanel { Margin = new Thickness(0, 0, 0, 10) };
            modePanel.Children.Add(new TextBlock { Text = "工作模式:", Margin = new Thickness(0, 0, 0, 5) });
            _cmbMode = new ComboBox { Width = 200, HorizontalAlignment = HorizontalAlignment.Left };
            _cmbMode.Items.Add(new ComboBoxItem { Content = "客户端", Tag = SocketMode.Client });
            _cmbMode.Items.Add(new ComboBoxItem { Content = "服务端", Tag = SocketMode.Server });
            _cmbMode.SelectedIndex = 0;
            _cmbMode.SelectionChanged += CmbMode_SelectionChanged;
            modePanel.Children.Add(_cmbMode);
            mainPanel.Children.Add(modePanel);

            // 服务器IP地址（客户端模式显示）
            _ipPanel = new StackPanel { Margin = new Thickness(0, 0, 0, 10) };
            _ipPanel.Children.Add(new TextBlock { Text = "服务器IP地址:", Margin = new Thickness(0, 0, 0, 5) });
            _txtServerIP = new TextBox { Width = 200, HorizontalAlignment = HorizontalAlignment.Left, Text = "127.0.0.1" };
            _ipPanel.Children.Add(_txtServerIP);
            mainPanel.Children.Add(_ipPanel);

            // 端口号
            var portPanel = new StackPanel { Margin = new Thickness(0, 0, 0, 10) };
            portPanel.Children.Add(new TextBlock { Text = "端口号:", Margin = new Thickness(0, 0, 0, 5) });
            _txtPort = new TextBox { Width = 100, HorizontalAlignment = HorizontalAlignment.Left, Text = "8080" };
            portPanel.Children.Add(_txtPort);
            mainPanel.Children.Add(portPanel);

            // 超时时间
            var timeoutPanel = new StackPanel { Margin = new Thickness(0, 0, 0, 10) };
            timeoutPanel.Children.Add(new TextBlock { Text = "超时时间(毫秒):", Margin = new Thickness(0, 0, 0, 5) });
            _txtTimeout = new TextBox { Width = 100, HorizontalAlignment = HorizontalAlignment.Left, Text = "5000" };
            timeoutPanel.Children.Add(_txtTimeout);
            mainPanel.Children.Add(timeoutPanel);

            // 缓冲区大小
            var bufferPanel = new StackPanel { Margin = new Thickness(0, 0, 0, 10) };
            bufferPanel.Children.Add(new TextBlock { Text = "缓冲区大小(字节):", Margin = new Thickness(0, 0, 0, 5) });
            _txtBufferSize = new TextBox { Width = 100, HorizontalAlignment = HorizontalAlignment.Left, Text = "1024" };
            bufferPanel.Children.Add(_txtBufferSize);
            mainPanel.Children.Add(bufferPanel);

            // 编码格式选择
            var encodingPanel = new StackPanel { Margin = new Thickness(0, 0, 0, 10) };
            encodingPanel.Children.Add(new TextBlock { Text = "编码格式:", Margin = new Thickness(0, 0, 0, 5) });
            _cmbEncoding = new ComboBox { Width = 200, HorizontalAlignment = HorizontalAlignment.Left };
            _cmbEncoding.Items.Add(new ComboBoxItem { Content = "ASCII", Tag = "ASCII" });
            _cmbEncoding.Items.Add(new ComboBoxItem { Content = "HEX (十六进制)", Tag = "HEX" });
            _cmbEncoding.SelectedIndex = 0;
            encodingPanel.Children.Add(_cmbEncoding);
            mainPanel.Children.Add(encodingPanel);

            // 测试连接按钮
            var testButtonPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 10, 0, 0)
            };
            var btnTest = new Button
            {
                Content = "测试连接",
                Padding = new Thickness(15, 5, 15, 5),
                Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(59, 130, 246)),
                Foreground = System.Windows.Media.Brushes.White
            };
            btnTest.Click += BtnTest_Click;
            testButtonPanel.Children.Add(btnTest);
            mainPanel.Children.Add(testButtonPanel);

            container.Children.Add(mainPanel);
        }

        /// <summary>
        /// 工作模式选择变更事件
        /// </summary>
        private void CmbMode_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateControlsVisibility();
        }

        /// <summary>
        /// 根据工作模式更新控件可见性
        /// </summary>
        private void UpdateControlsVisibility()
        {
            if (_ipPanel == null || _cmbMode == null) return;

            // 服务端模式不需要输入服务器IP地址
            var isServer = _cmbMode.SelectedIndex == 1;
            _ipPanel.Visibility = isServer ? Visibility.Collapsed : Visibility.Visible;
        }

        /// <summary>
        /// 设置编码下拉框的选中项
        /// </summary>
        private void SetEncodingComboBoxSelection(string encodingName)
        {
            if (_cmbEncoding == null) return;

            for (int i = 0; i < _cmbEncoding.Items.Count; i++)
            {
                if (_cmbEncoding.Items[i] is ComboBoxItem item && 
                    item.Tag?.ToString() == encodingName)
                {
                    _cmbEncoding.SelectedIndex = i;
                    return;
                }
            }
            _cmbEncoding.SelectedIndex = 0; // 默认 UTF-8
        }

        /// <summary>
        /// 根据编码名称获取 Encoding 对象
        /// </summary>
        private static Encoding GetEncodingByName(string encodingName)
        {
            return encodingName.ToUpperInvariant() switch
            {
                "ASCII" => Encoding.ASCII,
                "HEX" => Encoding.ASCII, // HEX 模式下底层仍使用 ASCII
                _ => Encoding.ASCII
            };
        }

        /// <summary>
        /// 是否为 HEX 模式
        /// </summary>
        public bool IsHexMode => _encodingName.Equals("HEX", StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// 将十六进制字符串转换为字节数组
        /// </summary>
        /// <param name="hex">十六进制字符串（如 "48 65 6C 6C 6F" 或 "48656C6C6F"）</param>
        /// <returns>字节数组</returns>
        public static byte[] HexStringToBytes(string hex)
        {
            // 移除空格和其他分隔符
            hex = hex.Replace(" ", "").Replace("-", "").Replace("0x", "").Replace("0X", "");
            
            if (hex.Length % 2 != 0)
            {
                hex = "0" + hex; // 补齐奇数长度
            }

            byte[] bytes = new byte[hex.Length / 2];
            for (int i = 0; i < bytes.Length; i++)
            {
                bytes[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
            }
            return bytes;
        }

        /// <summary>
        /// 将字节数组转换为十六进制字符串
        /// </summary>
        /// <param name="bytes">字节数组</param>
        /// <param name="length">要转换的长度</param>
        /// <returns>十六进制字符串（空格分隔）</returns>
        public static string BytesToHexString(byte[] bytes, int length)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < length; i++)
            {
                if (i > 0) sb.Append(' ');
                sb.Append(bytes[i].ToString("X2"));
            }
            return sb.ToString();
        }

        /// <summary>
        /// 测试连接按钮点击事件
        /// </summary>
        private void BtnTest_Click(object sender, RoutedEventArgs e)
        {
            if (BuildConnectionFromControls())
            {
                var (success, error) = TestConnection();
                MessageBox.Show(success ? "连接成功！" : $"连接失败: {error}",
                    success ? "成功" : "失败",
                    MessageBoxButton.OK,
                    success ? MessageBoxImage.Information : MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 从控件构建连接参数
        /// </summary>
        /// <returns>参数是否有效</returns>
        public bool BuildConnectionFromControls()
        {
            SyncControlsToConfig();

            // 客户端模式需要验证服务器IP
            if (_mode == SocketMode.Client && string.IsNullOrEmpty(_serverIP))
            {
                MessageBox.Show("服务器IP地址不能为空", "验证失败", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            if (_port <= 0 || _port > 65535)
            {
                MessageBox.Show("端口号必须在1-65535之间", "验证失败", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            if (_timeout <= 0)
            {
                MessageBox.Show("超时时间必须大于0", "验证失败", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            if (_bufferSize <= 0)
            {
                MessageBox.Show("缓冲区大小必须大于0", "验证失败", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            return true;
        }

        /// <summary>
        /// 测试连接
        /// </summary>
        private (bool Success, string? Error) TestConnection()
        {
            try
            {
                using var testSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                testSocket.ReceiveTimeout = _timeout;
                testSocket.SendTimeout = _timeout;

                var result = testSocket.BeginConnect(new IPEndPoint(IPAddress.Parse(_serverIP), _port), null, null);
                var success = result.AsyncWaitHandle.WaitOne(_timeout, true);

                if (success && testSocket.Connected)
                {
                    testSocket.Shutdown(SocketShutdown.Both);
                    testSocket.Close();
                    return (true, null);
                }
                else
                {
                    testSocket.Close();
                    return (false, "连接超时");
                }
            }
            catch (Exception ex)
            {
                return (false, ex.Message);
            }
        }

        #endregion

        #region 网络连接初始化

        /// <summary>
        /// 初始化网络连接（统一入口）
        /// 自动读取配置文件、验证参数、建立连接
        /// </summary>
        /// <param name="configPath">配置文件路径，为空则使用默认路径</param>
        /// <returns>连接初始化结果</returns>
        public (bool Success, string Message) Initialize(string? configPath = null)
        {
            try
            {
                var path = configPath ?? DefaultConfigPath;
                if (!File.Exists(path))
                {
                    CreateDefaultConfigFile(path);
                    _isConnected = false;
                    LastError = $"配置文件已创建，请配置网络连接: {path}";
                    return (false, LastError);
                }

                var json = File.ReadAllText(path);
                var config = JsonSerializer.Deserialize<SocketConfig>(json);
                if (config == null)
                {
                    _isConnected = false;
                    LastError = "配置文件格式错误";
                    return (false, LastError);
                }

                _serverIP = config.ServerIP;
                _port = config.Port;
                _timeout = config.Timeout;
                _bufferSize = config.BufferSize;

                // 验证参数
                if (string.IsNullOrEmpty(_serverIP))
                {
                    _isConnected = false;
                    LastError = "服务器IP地址不能为空";
                    return (false, LastError);
                }

                // 尝试连接
                var (success, error) = Connect(_serverIP, _port);
                if (success)
                {
                    return (true, $"网络连接成功 [{_serverIP}:{_port}]");
                }
                else
                {
                    return (false, error ?? "连接失败");
                }
            }
            catch (Exception ex)
            {
                _isConnected = false;
                LastError = $"初始化失败: {ex.Message}";
                return (false, LastError);
            }
        }

        #endregion

        #region 网络通讯方法（作为客户端）

        /// <summary>
        /// 获取服务端信息（发送请求并接收响应）
        /// </summary>
        /// <param name="sendText">要发送的数据</param>
        /// <param name="timeout">超时时间（毫秒），为0时使用配置的超时时间</param>
        /// <param name="expectedString">期望匹配的响应字符串，为空则不验证</param>
        /// <param name="waitReceive">是否等待接收响应</param>
        /// <param name="receiveText">输出：接收到的响应文本</param>
        /// <returns>是否成功</returns>
        public bool GetServerReceive(
            string sendText,
            int timeout,
            string? expectedString,
            bool waitReceive,
            out string? receiveText)
        {
            receiveText = null;

            try
            {
                int actualTimeout = timeout > 0 ? timeout : _timeout;

                if (!IsConnected || _socket == null)
                {
                    LastError = "未连接到服务器";
                    return false;
                }

                _socket.SendTimeout = actualTimeout;
                _socket.ReceiveTimeout = actualTimeout;

                // 发送
                _socket.Send(ConvertToBytes(sendText));

                if (!waitReceive) return true;

                // 接收
                byte[] buffer = new byte[_bufferSize];
                int received = _socket.Receive(buffer);
                receiveText = ConvertFromBytes(buffer, received);

                // 验证
                if (!string.IsNullOrEmpty(expectedString) && 
                    (receiveText == null || !receiveText.Contains(expectedString)))
                {
                    LastError = $"响应不匹配，期望包含: {expectedString}";
                    return false;
                }

                return true;
            }
            catch (SocketException ex) when (ex.SocketErrorCode == SocketError.TimedOut)
            {
                LastError = "接收响应超时";
                return false;
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
                return false;
            }
        }

        #endregion

        #region 自动应答（作为服务端）

        /// <summary>
        /// 添加自动应答规则
        /// </summary>
        /// <param name="request">请求内容（支持精确匹配或包含匹配）</param>
        /// <param name="response">响应内容</param>
        public void AddAutoReply(string request, string response)
        {
            _autoReplyMap[request] = response;
        }

        /// <summary>
        /// 批量添加自动应答规则
        /// </summary>
        /// <param name="rules">规则字典（请求内容 -> 响应内容）</param>
        public void AddAutoReplyRange(Dictionary<string, string> rules)
        {
            foreach (var rule in rules)
            {
                _autoReplyMap[rule.Key] = rule.Value;
            }
        }

        /// <summary>
        /// 移除自动应答规则
        /// </summary>
        /// <param name="request">请求内容</param>
        public void RemoveAutoReply(string request)
        {
            _autoReplyMap.Remove(request);
        }

        /// <summary>
        /// 清空所有自动应答规则
        /// </summary>
        public void ClearAutoReply()
        {
            _autoReplyMap.Clear();
        }

        /// <summary>
        /// 获取自动应答内容
        /// </summary>
        /// <param name="receivedText">收到的内容</param>
        /// <param name="exactMatch">是否精确匹配（false则为包含匹配）</param>
        /// <returns>匹配的响应内容，未匹配返回null</returns>
        public string? GetAutoReply(string receivedText, bool exactMatch = false)
        {
            if (exactMatch)
            {
                // 精确匹配
                return _autoReplyMap.TryGetValue(receivedText, out var response) ? response : null;
            }
            else
            {
                // 包含匹配（按键长度降序，优先匹配更长的规则）
                foreach (var rule in _autoReplyMap.OrderByDescending(r => r.Key.Length))
                {
                    if (receivedText.Contains(rule.Key))
                    {
                        return rule.Value;
                    }
                }
                return null;
            }
        }

        /// <summary>
        /// 处理接收并自动应答（用于服务端模式）
        /// </summary>
        /// <param name="timeout">超时时间</param>
        /// <param name="exactMatch">是否精确匹配</param>
        /// <param name="receivedText">输出：收到的内容</param>
        /// <param name="repliedText">输出：回复的内容（如果有匹配）</param>
        /// <returns>是否成功接收</returns>
        public bool ReceiveAndAutoReply(
            int timeout,
            bool exactMatch,
            out string? receivedText,
            out string? repliedText)
        {
            receivedText = null;
            repliedText = null;

            try
            {
                int actualTimeout = timeout > 0 ? timeout : _timeout;

                if (!IsConnected || _socket == null)
                {
                    LastError = "未连接";
                    return false;
                }

                _socket.ReceiveTimeout = actualTimeout;

                // 接收数据
                byte[] buffer = new byte[_bufferSize];
                int received = _socket.Receive(buffer);
                receivedText = ConvertFromBytes(buffer, received);

                // 查找匹配的自动应答
                repliedText = GetAutoReply(receivedText, exactMatch);

                // 如果有匹配的应答，发送回复
                if (repliedText != null)
                {
                    _socket.Send(ConvertToBytes(repliedText));
                }

                return true;
            }
            catch (SocketException ex) when (ex.SocketErrorCode == SocketError.TimedOut)
            {
                LastError = "接收超时";
                return false;
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
                return false;
            }
        }

        #endregion

        #region 连接管理

        /// <summary>
        /// 连接到服务器
        /// </summary>
        public (bool Success, string? Error) Connect(string ip, int port)
        {
            try
            {
                _socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                _socket.Connect(new IPEndPoint(IPAddress.Parse(ip), port));
                _isConnected = true;
                return (true, null);
            }
            catch (Exception ex)
            {
                _isConnected = false;
                return (false, $"连接失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 异步连接到服务器
        /// </summary>
        public async Task<(bool Success, string? Error)> ConnectAsync(string ip, int port, int timeout = 5000)
        {
            try
            {
                _socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                using var cts = new CancellationTokenSource(timeout);
                await _socket.ConnectAsync(new IPEndPoint(IPAddress.Parse(ip), port), cts.Token);
                _isConnected = true;
                return (true, null);
            }
            catch (OperationCanceledException)
            {
                _isConnected = false;
                return (false, "连接超时");
            }
            catch (Exception ex)
            {
                _isConnected = false;
                return (false, $"连接失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 发送数据
        /// </summary>
        public (bool Success, string? Error) Send(string data)
        {
            if (!IsConnected || _socket == null)
                return (false, "未连接到服务器");

            try
            {
                _socket.Send(ConvertToBytes(data));
                return (true, null);
            }
            catch (Exception ex)
            {
                return (false, $"发送失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 发送字节数据
        /// </summary>
        public (bool Success, string? Error) Send(byte[] data)
        {
            if (!IsConnected || _socket == null)
                return (false, "未连接到服务器");

            try
            {
                _socket.Send(data);
                return (true, null);
            }
            catch (Exception ex)
            {
                return (false, $"发送失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 接收数据
        /// </summary>
        public (string? Data, string? Error) Receive(int bufferSize = 0)
        {
            if (!IsConnected || _socket == null)
                return (null, "未连接到服务器");

            try
            {
                int size = bufferSize > 0 ? bufferSize : _bufferSize;
                byte[] buffer = new byte[size];
                int received = _socket.Receive(buffer);
                return (ConvertFromBytes(buffer, received), null);
            }
            catch (Exception ex)
            {
                return (null, $"接收失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 断开连接
        /// </summary>
        public void Disconnect()
        {
            try
            {
                if (_socket != null)
                {
                    if (_socket.Connected)
                        _socket.Shutdown(SocketShutdown.Both);
                    _socket.Close();
                    _socket.Dispose();
                    _socket = null;
                }
                _isConnected = false;
            }
            catch { }
        }

        /// <summary>
        /// 释放资源
        /// </summary>
        public void Dispose()
        {
            if (!_disposed)
            {
                Disconnect();
                _disposed = true;
            }
            GC.SuppressFinalize(this);
        }

        #endregion

        #region 私有辅助方法

        /// <summary>
        /// 将字符串转换为字节数组（根据编码模式）
        /// </summary>
        private byte[] ConvertToBytes(string data)
            => IsHexMode ? HexStringToBytes(data) : CurrentEncoding.GetBytes(data);

        /// <summary>
        /// 将字节数组转换为字符串（根据编码模式）
        /// </summary>
        private string ConvertFromBytes(byte[] buffer, int length)
            => IsHexMode ? BytesToHexString(buffer, length) : CurrentEncoding.GetString(buffer, 0, length);

        #endregion
    }
}
