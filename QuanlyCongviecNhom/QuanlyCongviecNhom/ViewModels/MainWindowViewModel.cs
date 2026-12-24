using QuanlyCongviecNhom.Data;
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
        private int? _lastProjectId;
        private BaseViewModel? _currentView;
        public BaseViewModel? CurrentView
        {
            get => _currentView;
            set
            {
                if (value is ProjectListViewModel plvm && plvm.NavigateToDetail == null)
                {
                    plvm.NavigateToDetail = OpenProjectDetail;
                }
                if (SetProperty(ref _currentView, value))
                {
                    OnPropertyChanged(nameof(CurrentUserName));
                    OnPropertyChanged(nameof(CurrentUserRole));
                    OnPropertyChanged(nameof(UserAvatarLetter));
                    OnPropertyChanged(nameof(IsLeader));
                    // Tự động đồng bộ nút đang sáng trên Sidebar theo CurrentView

                    OnPropertyChanged(nameof(IsProjectsSelected));
                    OnPropertyChanged(nameof(IsTaskBoardSelected));
                    OnPropertyChanged(nameof(IsCalendarSelected));
                    OnPropertyChanged(nameof(IsDashboardSelected));
                }
            }
        }


        // Các property điều khiển trạng thái sáng của menu Sidebar
        public bool IsProjectsSelected
        {
            get => CurrentView is ProjectListViewModel || CurrentView is ProjectDetailViewModel;
            set { }
        }
        public bool IsTaskBoardSelected
        {
            get => CurrentView is TaskBoardViewModel;
            set { }
        }
        public bool IsCalendarSelected
        {
            get => CurrentView is CalendarViewModel;
            set { }
        }
        public bool IsDashboardSelected
        {
            get => CurrentView is DashboardViewModel;
            set { }
        }

        private bool _isSidebarVisible = true;
        public bool IsSidebarVisible
        {
            get => _isSidebarVisible;
            set { _isSidebarVisible = value; OnPropertyChanged(); }
        }

        // Thông tin người dùng hiển thị dưới góc trái
        public string CurrentUserName => UserSession.CurrentUser?.HovaTen ?? "Tên của tài khoản";
        public string CurrentUserRole => UserSession.CurrentUser?.Nhiemvu ?? "Thành viên";
        public string UserAvatarLetter => string.IsNullOrEmpty(CurrentUserName) ? "U" : CurrentUserName.Substring(0, 1).ToUpper();
        public new bool IsLeader => CurrentUserRole == "Leader" || CurrentUserRole == "Trưởng nhóm" || CurrentUserRole == "Admin";

        public ICommand NavigateProjectsCommand { get; }
        public ICommand NavigateTaskBoardCommand { get; }
        public ICommand NavigateCalendarCommand { get; }
        public ICommand NavigateDashboardCommand { get; }
        public ICommand LogoutCommand { get; }
        public ICommand NavigateProfileCommand { get; }
        public ICommand ShowUserManagementCommand { get; }
        public NotificationPanelViewModel NotificationPanel { get; } = new();
        private bool _isDarkMode = ThemeService.IsDarkMode;
        public bool IsDarkMode
        {
            get => _isDarkMode;
            set
            {
                if (SetProperty(ref _isDarkMode, value))
                {
                    ThemeService.ApplyTheme(value);
                }
            }
        }

        public MainWindowViewModel()
        {
            NavigateProjectsCommand = new RelayCommand(_ => OpenProjectList());
            NavigateTaskBoardCommand = new RelayCommand(_ => OpenTaskBoardFromSidebar());
            NavigateCalendarCommand = new RelayCommand(_ => { IsSidebarVisible = true; CurrentView = new CalendarViewModel(); });
            NavigateDashboardCommand = new RelayCommand(_ => { IsSidebarVisible = true; CurrentView = new DashboardViewModel(); });
            NavigateProfileCommand = new RelayCommand(_ => { IsSidebarVisible = false; CurrentView = new ProfileViewModel(); });
            LogoutCommand = new RelayCommand(_ => ExecuteLogout());


            ShowUserManagementCommand = new RelayCommand(_ =>
            {
                if (IsLeader)
                {
                    IsSidebarVisible = true;
                    CurrentView = new UserManagementViewModel();
                }
            });

            // Mặc định khi mở app sẽ vào màn hình Danh sách Project đầu tiên
            OpenProjectList();

            NotificationPanel.Start();
        }

        private void ExecuteLogout()
        {
            var result = MessageBox.Show(
                "Bạn có chắc chắn muốn đăng xuất khỏi tài khoản này không?",
                "Xác nhận đăng xuất",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);
            if (result != MessageBoxResult.Yes) return;

            NotificationPanel.Stop();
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
            _lastProjectId = projectId;
            var detailVm = new ProjectDetailViewModel(projectId);
            detailVm.NavigateBack = OpenProjectList;
            detailVm.NavigateToKanban = pid =>
            {
                _lastProjectId = pid;
                CurrentView = new TaskBoardViewModel(pid);
            };
            CurrentView = detailVm;
        }

        private void OpenTaskBoardFromSidebar()
        {
            IsSidebarVisible = true;
            int targetProjectId = 0;
            try
            {
                using var db = new AppDbContext();
                if (_lastProjectId.HasValue && db.Projects.Any(p => p.ProjectID == _lastProjectId.Value))
                {
                    targetProjectId = _lastProjectId.Value;
                }
                else
                {
                    targetProjectId = db.Projects
                        .OrderByDescending(p => p.ProjectID)
                        .Select(p => p.ProjectID)
                        .FirstOrDefault();
                }
            }
            catch
            {
            }

            if (targetProjectId == 0)
            {
                MessageBox.Show("Chưa có dự án nào trong cơ sở dữ liệu. Vui lòng tạo dự án trước!",
                    "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                OpenProjectList();
                return;
            }

            _lastProjectId = targetProjectId;
            CurrentView = new TaskBoardViewModel(targetProjectId);
        }
    }
}