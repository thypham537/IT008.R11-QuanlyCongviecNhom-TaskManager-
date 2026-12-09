using QuanlyCongviecNhom.Helpers;
using QuanlyCongviecNhom.Services;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System;
using System.Collections.Generic;
using System.Text;
namespace QuanlyCongviecNhom.ViewModels
{
    public class MainWindowViewModel : BaseViewModel
    {
        private BaseViewModel? _currentView;
        public BaseViewModel? CurrentView
        {
            get => _currentView;
            set
            {
                // Tự động gắn NavigateToDetail nếu ProfileView (của A) quay lại bằng new ProjectListViewModel()
                if (value is ProjectListViewModel plvm && plvm.NavigateToDetail == null)
                {
                    plvm.NavigateToDetail = OpenProjectDetail;
                }

                if (SetProperty(ref _currentView, value))
                {
                    OnPropertyChanged(nameof(CurrentUserName));
                    OnPropertyChanged(nameof(CurrentUserRole));
                    OnPropertyChanged(nameof(UserAvatarLetter));
                }
            }
        }

        private bool _isSidebarVisible = true;
        public bool IsSidebarVisible
        {
            get => _isSidebarVisible;
            set { _isSidebarVisible = value; OnPropertyChanged(); }

        }

        // Thông tin người dùng hiển thị dưới góc trái
        public string CurrentUserName => UserSession.CurrentUser?.HovaTen ?? "Khách (Chế độ Test)";
        public string CurrentUserRole => UserSession.CurrentUser?.Nhiemvu ?? "Thành viên";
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
            NavigateProjectsCommand = new RelayCommand(_ => OpenProjectList());
            NavigateTaskBoardCommand = new RelayCommand(_ => { IsSidebarVisible = true; CurrentView = new TaskBoardViewModel(); });
            NavigateCalendarCommand = new RelayCommand(_ => { IsSidebarVisible = true; CurrentView = new CalendarViewModel(); });
            NavigateProfileCommand = new RelayCommand(_ => { IsSidebarVisible = false; CurrentView = new ProfileViewModel(); });
            LogoutCommand = new RelayCommand(_ => ExecuteLogout());

<<<<<<< HEAD
            // Mặc định khi mở app sẽ vào màn hình Danh sách Project đầu tiên
            OpenProjectList();
=======
            NavigateProfileCommand = new RelayCommand(_ => CurrentView = new ProfileViewModel());

            //Chuyển sang màn hình
            ShowUserManagementCommand = new RelayCommand(_ =>
            {
                if (IsLeader)
                    CurrentView = new UserManagementViewModel();
            });
>>>>>>> origin/dev-a
        }

        private void ExecuteLogout()
        {
            var result = MessageBox.Show(
                "Bạn có chắc chắn muốn đăng xuất khỏi tài khoản này không?",
                "Xác nhận đăng xuất",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes) return;

            UserSession.Clear();

            var loginWindow = new Views.LoginWindow();
            loginWindow.Show();

            Application.Current.Windows.OfType<Window>()
                .FirstOrDefault(w => w is MainWindow)?.Close();
        }

        private void OpenProjectList()
        {
            IsSidebarVisible = true;
            var vm = new ProjectListViewModel();
            vm.NavigateToDetail = OpenProjectDetail;
            CurrentView = vm;
        }

        private void OpenProjectDetail(int projectId)
        {
            IsSidebarVisible = true;
            var detailVm = new ProjectDetailViewModel(projectId);
            detailVm.NavigateBack = OpenProjectList;
            detailVm.NavigateToKanban = pid => CurrentView = new TaskBoardViewModel(pid);
            CurrentView = detailVm;
        }
    }
}