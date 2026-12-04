using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using QuanlyCongviecNhom.ViewModels;

namespace QuanlyCongviecNhom.Views
{
    public partial class ProfileView : UserControl
    {
        public ProfileView()
        {
            InitializeComponent();
        }

        // Chuyển sang mục Hồ sơ
        private void SelectProfileTab_Click(object sender, RoutedEventArgs e)
        {
            ProfileSection.Visibility = Visibility.Visible;
            PasswordSection.Visibility = Visibility.Collapsed;

            TabProfileBtn.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#DBEAFE"));
            TabProfileBtn.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1D4ED8"));

            TabPasswordBtn.Background = Brushes.Transparent;
            TabPasswordBtn.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#475569"));
        }

        // Chuyển sang mục Cài đặt lại mật khẩu
        private void SelectPasswordTab_Click(object sender, RoutedEventArgs e)
        {
            ProfileSection.Visibility = Visibility.Collapsed;
            PasswordSection.Visibility = Visibility.Visible;

            TabPasswordBtn.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#DBEAFE"));
            TabPasswordBtn.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1D4ED8"));

            TabProfileBtn.Background = Brushes.Transparent;
            TabProfileBtn.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#475569"));
        }

        private void SaveProfile_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is ProfileViewModel vm && vm.UpdateProfile())
            {
                MessageBox.Show("Cập nhật thông tin hồ sơ thành công!", "Thông báo",
                                MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void ChangePassword_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is ProfileViewModel vm)
            {
                bool ok = vm.ChangePassword(OldPwdBox.Password, NewPwdBox.Password, ConfirmNewPwdBox.Password);
                if (ok)
                {
                    MessageBox.Show("Đổi mật khẩu thành công!", "Thông báo",
                                    MessageBoxButton.OK, MessageBoxImage.Information);
                    OldPwdBox.Clear();
                    NewPwdBox.Clear();
                    ConfirmNewPwdBox.Clear();
                }
            }
        }
        private void BackToMain_Click(object sender, RoutedEventArgs e)
        {
            var parentWindow = Window.GetWindow(this);
            if (parentWindow?.DataContext is MainWindowViewModel mainVm)
            {
                mainVm.IsSidebarVisible = true;
                mainVm.CurrentView = new ProjectListViewModel();
            }
        }
    }
}