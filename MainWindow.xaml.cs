using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using SocketLib;
using ScannerLib;
using KeyenceScannerLib;
using CameraLib;

namespace SocketDEMO
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        // Socket 通讯
        public SocketHelper socketHelper = new SocketHelper();

        // 基恩士扫码枪
        public KeyenceScanner scanner = new KeyenceScanner();

        // 通用相机/扫码枪
        public Camera camera = new Camera();

        public MainWindow()
        {
            InitializeComponent();

            // 初始化 Socket 配置控件
            socketHelper.InitializeControls(nihao);
            if (socketHelper.GetConfiguration())
            {
                socketHelper.SyncConfigToControls();
            }

            // 初始化扫码枪配置控件
            scanner.InitializeControls(scannerConfigPanel);
            if (scanner.GetConfig())
            {
                scanner.SyncConfigToControls();
            }

            // 初始化通用相机/扫码枪配置控件
            camera.InitializeControls(cameraConfigPanel);
            if (camera.GetConfig())
            {
                camera.SyncConfigToControls();
            }
        }

        #region Socket 通讯

        /// <summary>
        /// 发送按钮点击事件
        /// </summary>
        private void BtnSend_Click(object sender, RoutedEventArgs e)
        {
            string sendData = txtSend.Text.Trim();
            if (string.IsNullOrEmpty(sendData))
            {
                MessageBox.Show("发送内容不能为空", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // 同步控件配置
            socketHelper.SyncControlsToConfig();
            socketHelper.SaveConfiguration();

            // 检查连接状态，未连接则先初始化连接
            if (!socketHelper.IsConnected)
            {
                var (success, message) = socketHelper.Initialize();
                if (!success)
                {
                    AppendReceiveText($"[连接失败] {message}");
                    return;
                }
                AppendReceiveText($"[连接成功] {message}");
            }

            // 禁用发送按钮
            btnSend.IsEnabled = false;
            txtStatus.Text = "发送中...";

            try
            {
                bool success = socketHelper.GetServerReceive(
                    sendText: sendData,
                    timeout: 0,
                    expectedString: null,
                    waitReceive: true,
                    out string? receiveText
                );

                if (success)
                {
                    AppendReceiveText($"[发送] {sendData}");
                    AppendReceiveText($"[接收] {receiveText}");
                    AppendReceiveText("--------------------");
                    txtStatus.Text = "发送成功";
                }
                else
                {
                    AppendReceiveText($"[错误] {socketHelper.LastError}");
                    AppendReceiveText("--------------------");
                    txtStatus.Text = "发送失败";
                }
            }
            catch (Exception ex)
            {
                AppendReceiveText($"[异常] {ex.Message}");
                txtStatus.Text = "发送异常";
            }
            finally
            {
                btnSend.IsEnabled = true;
            }
        }

        private void AppendReceiveText(string text)
        {
            txtReceive.AppendText($"{DateTime.Now:HH:mm:ss} {text}{Environment.NewLine}");
            txtReceive.ScrollToEnd();
        }

        private void BtnClearReceive_Click(object sender, RoutedEventArgs e)
        {
            txtReceive.Clear();
        }

        private void BtnClearSend_Click(object sender, RoutedEventArgs e)
        {
            txtSend.Clear();
        }

        #endregion

        #region 扫码枪

        /// <summary>
        /// 触发扫描
        /// </summary>
        private void BtnScan_Click(object sender, RoutedEventArgs e)
        {
            if (!scanner.IsConnected)
            {
                MessageBox.Show("请先连接扫码枪", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            btnScan.IsEnabled = false;
            AppendScanLog("正在扫描...");

            try
            {
                var result = scanner.Scan();

                txtBarcodeContent.Text = scanner.ScannerContent;
                txtBarcodeGrade.Text = scanner.ScannerGrade;
                txtScanResultStatus.Text = scanner.GetLastResultDescription();
                txtScanElapsed.Text = $"{result.ElapsedMilliseconds} ms";

                if (result.Success)
                {
                    AppendScanLog($"扫描成功: {result.Barcode}");
                    txtScanResultStatus.Background = new SolidColorBrush(Color.FromRgb(220, 252, 231)); // 绿色背景
                }
                else
                {
                    AppendScanLog($"扫描失败: {result.Error}");
                    txtScanResultStatus.Background = new SolidColorBrush(Color.FromRgb(254, 226, 226)); // 红色背景
                }
            }
            catch (Exception ex)
            {
                AppendScanLog($"扫描异常: {ex.Message}");
            }
            finally
            {
                btnScan.IsEnabled = true;
            }
        }

        /// <summary>
        /// 扫描并比对
        /// </summary>
        private void BtnScanWithCompare_Click(object sender, RoutedEventArgs e)
        {
            if (!scanner.IsConnected)
            {
                MessageBox.Show("请先连接扫码枪", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string comparison = txtComparison.Text.Trim();
            AppendScanLog($"正在扫描并比对 [{comparison}]...");

            try
            {
                var resultCode = scanner.GetBarCodeContent(comparison: comparison);

                txtBarcodeContent.Text = scanner.ScannerContent;
                txtBarcodeGrade.Text = scanner.ScannerGrade;
                txtScanResultStatus.Text = scanner.GetLastResultDescription();

                if (resultCode == ScanResultCode.Success)
                {
                    AppendScanLog($"扫描成功: {scanner.ScannerContent}");
                    txtScanResultStatus.Background = new SolidColorBrush(Color.FromRgb(220, 252, 231));
                }
                else
                {
                    AppendScanLog($"扫描结果: {scanner.GetLastResultDescription()}");
                    txtScanResultStatus.Background = new SolidColorBrush(Color.FromRgb(254, 226, 226));
                }
            }
            catch (Exception ex)
            {
                AppendScanLog($"扫描异常: {ex.Message}");
            }
        }

        /// <summary>
        /// 开始扫描（不等待）
        /// </summary>
        private void BtnTriggerOn_Click(object sender, RoutedEventArgs e)
        {
            if (!scanner.IsConnected)
            {
                MessageBox.Show("请先连接扫码枪", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (scanner.TriggerOn())
            {
                AppendScanLog("已发送触发指令");
            }
            else
            {
                AppendScanLog($"发送失败: {scanner.LastError}");
            }
        }

        /// <summary>
        /// 停止扫描
        /// </summary>
        private void BtnTriggerOff_Click(object sender, RoutedEventArgs e)
        {
            if (!scanner.IsConnected)
            {
                MessageBox.Show("请先连接扫码枪", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (scanner.TriggerOff())
            {
                AppendScanLog("已发送停止指令");
            }
            else
            {
                AppendScanLog($"发送失败: {scanner.LastError}");
            }
        }

        /// <summary>
        /// 复位扫码枪
        /// </summary>
        private void BtnReset_Click(object sender, RoutedEventArgs e)
        {
            if (!scanner.IsConnected)
            {
                MessageBox.Show("请先连接扫码枪", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (scanner.ResetScanner())
            {
                AppendScanLog("已发送复位指令");
            }
            else
            {
                AppendScanLog($"发送失败: {scanner.LastError}");
            }
        }

        /// <summary>
        /// 追加扫描日志
        /// </summary>
        private void AppendScanLog(string text)
        {
            txtScanLog.AppendText($"{DateTime.Now:HH:mm:ss.fff} {text}{Environment.NewLine}");
            txtScanLog.ScrollToEnd();
        }

        /// <summary>
        /// 清空扫描日志
        /// </summary>
        private void BtnClearScanLog_Click(object sender, RoutedEventArgs e)
        {
            txtScanLog.Clear();
        }

        #endregion

        #region 通用相机/扫码枪

        /// <summary>
        /// 触发拍照/扫描
        /// </summary>
        private void BtnCameraScan_Click(object sender, RoutedEventArgs e)
        {
            if (!camera.IsConnected)
            {
                MessageBox.Show("请先连接设备", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            btnCameraScan.IsEnabled = false;
            AppendCameraLog("正在拍照/扫描...");

            try
            {
                var resultCode = camera.GetCameraContent();

                txtCameraContent.Text = camera.CameraContent;
                txtCameraGrade.Text = camera.CameraGrade;
                txtCameraResultStatus.Text = camera.GetLastResultDescription();

                if (resultCode == CameraResultCode.Success)
                {
                    AppendCameraLog($"成功: {camera.CameraContent}");
                    txtCameraResultStatus.Background = new SolidColorBrush(Color.FromRgb(220, 252, 231));
                }
                else
                {
                    AppendCameraLog($"失败: {camera.GetLastResultDescription()}");
                    txtCameraResultStatus.Background = new SolidColorBrush(Color.FromRgb(254, 226, 226));
                }
            }
            catch (Exception ex)
            {
                AppendCameraLog($"异常: {ex.Message}");
            }
            finally
            {
                btnCameraScan.IsEnabled = true;
            }
        }

        /// <summary>
        /// 扫描并比对
        /// </summary>
        private void BtnCameraScanWithCompare_Click(object sender, RoutedEventArgs e)
        {
            if (!camera.IsConnected)
            {
                MessageBox.Show("请先连接设备", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string comparison = txtCameraComparison.Text.Trim();
            AppendCameraLog($"正在扫描并比对 [{comparison}]...");

            try
            {
                var resultCode = camera.GetCameraContent(comparison);

                txtCameraContent.Text = camera.CameraContent;
                txtCameraGrade.Text = camera.CameraGrade;
                txtCameraResultStatus.Text = camera.GetLastResultDescription();

                if (resultCode == CameraResultCode.Success)
                {
                    AppendCameraLog($"成功: {camera.CameraContent}");
                    txtCameraResultStatus.Background = new SolidColorBrush(Color.FromRgb(220, 252, 231));
                }
                else
                {
                    AppendCameraLog($"结果: {camera.GetLastResultDescription()}");
                    txtCameraResultStatus.Background = new SolidColorBrush(Color.FromRgb(254, 226, 226));
                }
            }
            catch (Exception ex)
            {
                AppendCameraLog($"异常: {ex.Message}");
            }
        }

        /// <summary>
        /// 发送开始指令
        /// </summary>
        private void BtnCameraSendStart_Click(object sender, RoutedEventArgs e)
        {
            if (!camera.IsConnected)
            {
                MessageBox.Show("请先连接设备", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                camera.SyncControlsToConfig();
                byte[] data = camera.StartCommandHex
                    ? SocketHelper.HexStringToBytes(camera.StartCommand)
                    : System.Text.Encoding.ASCII.GetBytes(camera.StartCommand);

                var (success, error) = camera.IsConnected ? SendCameraData(data) : (false, "未连接");

                if (success)
                {
                    AppendCameraLog($"已发送开始指令: {camera.StartCommand.Replace("\r", "\\r").Replace("\n", "\\n")}");
                }
                else
                {
                    AppendCameraLog($"发送失败: {error}");
                }
            }
            catch (Exception ex)
            {
                AppendCameraLog($"发送异常: {ex.Message}");
            }
        }

        /// <summary>
        /// 发送停止指令
        /// </summary>
        private void BtnCameraSendStop_Click(object sender, RoutedEventArgs e)
        {
            if (!camera.IsConnected)
            {
                MessageBox.Show("请先连接设备", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                camera.SyncControlsToConfig();
                byte[] data = camera.StopCommandHex
                    ? SocketHelper.HexStringToBytes(camera.StopCommand)
                    : System.Text.Encoding.ASCII.GetBytes(camera.StopCommand);

                var (success, error) = SendCameraData(data);

                if (success)
                {
                    AppendCameraLog($"已发送停止指令: {camera.StopCommand.Replace("\r", "\\r").Replace("\n", "\\n")}");
                }
                else
                {
                    AppendCameraLog($"发送失败: {error}");
                }
            }
            catch (Exception ex)
            {
                AppendCameraLog($"发送异常: {ex.Message}");
            }
        }

        /// <summary>
        /// 发送自定义指令
        /// </summary>
        private void BtnCameraSendCustom_Click(object sender, RoutedEventArgs e)
        {
            if (!camera.IsConnected)
            {
                MessageBox.Show("请先连接设备", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string command = txtCameraCustomCommand.Text;
            if (string.IsNullOrEmpty(command))
            {
                MessageBox.Show("请输入指令", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                // 处理转义字符
                command = command.Replace("\\r", "\r").Replace("\\n", "\n");
                bool isHex = chkCameraCustomHex.IsChecked ?? false;

                byte[] data = isHex
                    ? SocketHelper.HexStringToBytes(command)
                    : System.Text.Encoding.ASCII.GetBytes(command);

                var (success, error) = SendCameraData(data);

                if (success)
                {
                    AppendCameraLog($"已发送自定义指令: {txtCameraCustomCommand.Text}");
                }
                else
                {
                    AppendCameraLog($"发送失败: {error}");
                }
            }
            catch (Exception ex)
            {
                AppendCameraLog($"发送异常: {ex.Message}");
            }
        }

        /// <summary>
        /// 发送数据到相机（内部使用反射访问 _socketHelper）
        /// </summary>
        private (bool Success, string? Error) SendCameraData(byte[] data)
        {
            // 通过反射访问 camera 内部的 _socketHelper
            var field = typeof(Camera).GetField("_socketHelper", 
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var socketHelper = field?.GetValue(camera) as SocketHelper;
            
            if (socketHelper != null)
            {
                return socketHelper.Send(data);
            }
            return (false, "无法访问 SocketHelper");
        }

        /// <summary>
        /// 追加相机日志
        /// </summary>
        private void AppendCameraLog(string text)
        {
            txtCameraLog.AppendText($"{DateTime.Now:HH:mm:ss.fff} {text}{Environment.NewLine}");
            txtCameraLog.ScrollToEnd();
        }

        /// <summary>
        /// 清空相机日志
        /// </summary>
        private void BtnClearCameraLog_Click(object sender, RoutedEventArgs e)
        {
            txtCameraLog.Clear();
        }

        #endregion

        /// <summary>
        /// 窗口关闭时断开连接
        /// </summary>
        protected override void OnClosed(EventArgs e)
        {
            socketHelper.Disconnect();
            socketHelper.Dispose();
            scanner.Disconnect();
            scanner.Dispose();
            camera.Disconnect();
            camera.Dispose();
            base.OnClosed(e);
        }
    }
}