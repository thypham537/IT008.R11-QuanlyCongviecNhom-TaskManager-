using System.Windows;
using System.Windows.Input;
using QuanlyCongviecNhom.ViewModels;

namespace QuanlyCongviecNhom.Views
{
    public partial class RegisterWindow : Window
    {
        public RegisterWindow()
        {
            InitializeComponent();
        }

        private void RegisterButton_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is RegisterViewModel vm)
            {
                bool isSuccess = vm.Register(PwdBox.Password, ConfirmPwdBox.Password);
                if (isSuccess)
                {
                    MessageBox.Show("Đăng ký thành công! Bạn có thể đăng nhập ngay bây giờ.",
                                    "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                    this.Close();
                }
            }
        }

        private void BackToLogin_Click(object sender, MouseButtonEventArgs e)
        {
            this.Close();
        }
    }
}