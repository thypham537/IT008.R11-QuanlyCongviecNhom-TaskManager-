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
using QuanlyCongviecNhom.ViewModels;

namespace QuanlyCongviecNhom
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            Services.ThemeService.ApplySavedTheme();
            InitializeComponent();
            var vm = new ViewModels.MainWindowViewModel();
            DataContext = vm;
            Closed += (_, _) => vm.NotificationPanel.Stop();
        }

        private void OpenProfile_Click(object sender, MouseButtonEventArgs e)
        {
            if (DataContext is ViewModels.MainWindowViewModel vm)
            {
                vm.IsSidebarVisible = false;
                vm.CurrentView = new ViewModels.ProfileViewModel();
            }
        }
    }
}