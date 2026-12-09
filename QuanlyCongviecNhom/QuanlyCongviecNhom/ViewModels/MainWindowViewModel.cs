using QuanlyCongviecNhom.Helpers;
using QuanlyCongviecNhom.Services;
using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Input;


namespace QuanlyCongviecNhom.ViewModels
{
    public class MainWindowViewModel : BaseViewModel
    {
        
        private BaseViewModel? _currentView;
        public BaseViewModel? CurrentView
        {
            get => _currentView;
            set => SetProperty(ref _currentView, value);
        }
        private bool _isSidebarVisible = true;
        public bool IsSidebarVisible
        {
            get => _isSidebarVisible;
            set { _isSidebarVisible = value; OnPropertyChanged(); }

        }

        // Thông tin người dùng hiển thị dưới góc trái
        public string CurrentUserName => Services.UserSession.CurrentUser?.HovaTen ?? "Tên của tài khoản";
        public string CurrentUserRole => Services.UserSession.CurrentUser?.Nhiemvu ?? "Thành viên";
        public string UserAvatarLetter => string.IsNullOrEmpty(CurrentUserName) ? "U" : CurrentUserName.Substring(0, 1).ToUpper();

        // Các lệnh chuyển màn hình
        public ICommand NavigateProjectsCommand { get; }
        public ICommand NavigateTaskBoardCommand { get; }
        public ICommand NavigateCalendarCommand { get; }
        public ICommand LogoutCommand { get; }
        public ICommand NavigateProfileCommand { get; }
        public ICommand ShowUserManagementCommand { get; }
        public MainWindowViewModel()
        {
            // Khởi tạo các Command
            NavigateProjectsCommand = new RelayCommand(_ => { IsSidebarVisible = true; CurrentView = new ProjectListViewModel(); });
            NavigateTaskBoardCommand = new RelayCommand(_ => { IsSidebarVisible = true; CurrentView = new TaskBoardViewModel(); });
            NavigateCalendarCommand = new RelayCommand(_ => { IsSidebarVisible = true; CurrentView = new CalendarViewModel(); });
            NavigateProfileCommand = new RelayCommand(_ => { IsSidebarVisible = false; CurrentView = new ProfileViewModel(); });
            LogoutCommand = new RelayCommand(_ => ExecuteLogout());
            // Mặc định khi mở app sẽ vào màn hình Danh sách Project đầu tiên
            CurrentView = new ProjectListViewModel();

            NavigateProfileCommand = new RelayCommand(_ => CurrentView = new ProfileViewModel());

            //Chuyển sang màn hình
            ShowUserManagementCommand = new RelayCommand(_ =>
            {
                if (IsLeader)
                    CurrentView = new UserManagementViewModel();
            });
        }
        private void ExecuteLogout()
        {
            // 1. Hiện hộp thoại hỏi xác nhận trước khi thoát
            var result = MessageBox.Show(
                "Bạn có chắc chắn muốn đăng xuất khỏi tài khoản này không?",
                "Xác nhận đăng xuất",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            // 2. Nếu người dùng chọn "No" (Không), dừng hàm lại và giữ nguyên màn hình hiện tại
            if (result != MessageBoxResult.Yes)
            {
                return;
            }

            // 3. Nếu chọn "Yes", tiến hành xóa phiên đăng nhập và quay về màn hình Login
            Services.UserSession.Clear();

            var loginWindow = new Views.LoginWindow();
            loginWindow.Show();

            Application.Current.Windows.OfType<Window>()
                .FirstOrDefault(w => w is MainWindow)?.Close();
        }
    }
}


