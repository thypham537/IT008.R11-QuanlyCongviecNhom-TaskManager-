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
                    // Tự động đồng bộ nút đang sáng trên Sidebar theo CurrentView
                    OnPropertyChanged(nameof(IsProjectsSelected));
                    OnPropertyChanged(nameof(IsTaskBoardSelected));
                    OnPropertyChanged(nameof(IsCalendarSelected));
                }
            }
        }
        // 3 property điều khiển trạng thái sáng của menu Sidebar (dùng set rỗng để TwoWay binding không bị WPF ghi đè)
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
        private bool _isSidebarVisible = true;
        public bool IsSidebarVisible
        {
            get => _isSidebarVisible;
            set { _isSidebarVisible = value; OnPropertyChanged(); }

        }
<<<<<<< HEAD

        // Thông tin người dùng hiển thị dưới góc trái
        public string CurrentUserName => Services.UserSession.CurrentUser?.HovaTen ?? "Tên của tài khoản";
        public string CurrentUserRole => Services.UserSession.CurrentUser?.Nhiemvu ?? "Thành viên";
=======
        public string CurrentUserName => UserSession.CurrentUser?.HovaTen ?? "Khách (Chế độ Test)";
        public string CurrentUserRole => UserSession.CurrentUser?.Nhiemvu ?? "Thành viên";
>>>>>>> 8ea039dd9ed64743c4d68c600c795cb7b167e0c9
        public string UserAvatarLetter => string.IsNullOrEmpty(CurrentUserName) ? "U" : CurrentUserName.Substring(0, 1).ToUpper();
        public ICommand NavigateProjectsCommand { get; }
        public ICommand NavigateTaskBoardCommand { get; }
        public ICommand NavigateCalendarCommand { get; }
        public ICommand LogoutCommand { get; }
        public ICommand NavigateProfileCommand { get; }
<<<<<<< HEAD
        public ICommand ShowUserManagementCommand { get; }
=======
>>>>>>> 8ea039dd9ed64743c4d68c600c795cb7b167e0c9
        public MainWindowViewModel()
        {
            NavigateProjectsCommand = new RelayCommand(_ => OpenProjectList());
            NavigateTaskBoardCommand = new RelayCommand(_ => OpenTaskBoardFromSidebar());
            NavigateCalendarCommand = new RelayCommand(_ => { IsSidebarVisible = true; CurrentView = new CalendarViewModel(); });
            NavigateProfileCommand = new RelayCommand(_ => { IsSidebarVisible = false; CurrentView = new ProfileViewModel(); });
            LogoutCommand = new RelayCommand(_ => ExecuteLogout());
<<<<<<< HEAD
            // Mặc định khi mở app sẽ vào màn hình Danh sách Project đầu tiên
            CurrentView = new ProjectListViewModel();

            NavigateProfileCommand = new RelayCommand(_ => CurrentView = new ProfileViewModel());

            //Chuyển sang màn hình
            ShowUserManagementCommand = new RelayCommand(_ =>
            {
                if (IsLeader)
                    CurrentView = new UserManagementViewModel();
            });
=======
            OpenProjectList();
>>>>>>> 8ea039dd9ed64743c4d68c600c795cb7b167e0c9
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
                // Ưu tiên dự án vừa xem gần nhất; nếu chưa xem thì lấy dự án mới nhất đang có trong DB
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