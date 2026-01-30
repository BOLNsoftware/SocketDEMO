using System.Windows;
using SocketLib;

namespace SocketDEMO
{
    public partial class SocketConfigWindow : Window
    {
        private readonly SocketHelper _socketHelper;

        /// <summary>
        /// 配置完成后的Socket对象
        /// </summary>
        public SocketHelper ConfiguredSocket => _socketHelper;

        /// <summary>
        /// 是否配置成功
        /// </summary>
        public bool IsConfigured { get; private set; }

        public SocketConfigWindow(SocketHelper? existingSocket = null)
        {
            InitializeComponent();

            _socketHelper = existingSocket ?? new SocketHelper();
            _socketHelper.InitializeControls(ConfigContainer);
            _socketHelper.GetConfiguration();
            _socketHelper.SyncConfigToControls();
        }

        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
            if (_socketHelper.BuildConnectionFromControls())
            {
                // 保存配置到文件
                if (_socketHelper.SaveConfiguration())
                {
                    IsConfigured = true;
                    DialogResult = true;
                    Close();
                }
                else
                {
                    MessageBox.Show("配置保存失败，请检查文件权限。", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
