using QuanlyCongviecNhom.Data;
using QuanlyCongviecNhom.Helpers;
using QuanlyCongviecNhom.Models;
using QuanlyCongviecNhom.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Input;

namespace QuanlyCongviecNhom.ViewModels
{
    public class UserManagementViewModel : BaseViewModel
    {
        private List<User> _allUsers = new List<User>();
        private ObservableCollection<User> _filteredUsers = new ObservableCollection<User>();
        private string _searchText = string.Empty;
        private string? _selectedRoleFilter = null;

        public ObservableCollection<User> FilteredUsers
        {
            get => _filteredUsers;
            set { _filteredUsers = value; OnPropertyChanged(); }
        }

        public string SearchText
        {
            get => _searchText;
            set
            {
                _searchText = value;
                OnPropertyChanged();
                ApplyFilter();
            }
        }

        public List<string> RoleFilters { get; } = new List<string> { "Tất cả", "Leader", "Member" };
        public List<string> EditableRoles { get; } = new List<string> { "Leader", "Member" };


        public string? SelectedRoleFilter
        {
            get => _selectedRoleFilter;
            set
            {
                _selectedRoleFilter = value;
                OnPropertyChanged();
                ApplyFilter();
            }
        }

        public ICommand RefreshCommand { get; }
        public ICommand SaveRoleCommand { get; }
        public ICommand DeleteUserCommand { get; }
        public ICommand SearchCommand { get; }
        public ICommand BackupCommand { get; } = new RelayCommand(_ => BackupService.BackupDatabase());
        public ICommand RestoreCommand { get; } = new RelayCommand(_ => BackupService.RestoreDatabase());
        public UserManagementViewModel()
        {
            SearchCommand = new RelayCommand(_ => ApplyFilter());
            RefreshCommand = new RelayCommand(_ =>
            {
                SearchText = string.Empty;
                SelectedRoleFilter = null;
                LoadUsers();
            });
            SaveRoleCommand = new RelayCommand(param => SaveUserRole(param as User));
            DeleteUserCommand = new RelayCommand(param => DeleteUser(param as User));

            LoadUsers();
        }

        public void LoadUsers()
        {

            try
            {
                using (var db = new AppDbContext())
                {
                    _allUsers = db.Users.OrderBy(u => u.UserID).ToList();
                    ApplyFilter();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi tải danh sách người dùng: " + ex.Message, "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ApplyFilter()
        {
            var query = _allUsers.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(SearchText))
            {
                string keyword = SearchText.Trim().ToLower();
                query = query.Where(u =>
                    (u.HovaTen != null && u.HovaTen.ToLower().Contains(keyword)) ||
                    (u.TenUser != null && u.TenUser.ToLower().Contains(keyword)) ||
                    (u.Email != null && u.Email.ToLower().Contains(keyword)));
            }

            if (!string.IsNullOrEmpty(SelectedRoleFilter) && SelectedRoleFilter != "Tất cả")
            {
                query = query.Where(u => string.Equals(u.Nhiemvu?.Trim(), SelectedRoleFilter, StringComparison.OrdinalIgnoreCase));
            }

            FilteredUsers = new ObservableCollection<User>(query.ToList());
        }

        private void SaveUserRole(User? selectedUser)
        {
            if (selectedUser == null || !IsLeader) return;

            if (selectedUser.UserID == Services.UserSession.CurrentUser?.UserID)
            {
                MessageBox.Show("Bạn không thể tự thay đổi quyền của chính mình!", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                LoadUsers();
                return;
            }

            try
            {
                using (var db = new AppDbContext())
                {
                    var userInDb = db.Users.FirstOrDefault(u => u.UserID == selectedUser.UserID);
                    if (userInDb != null)
                    {
                        userInDb.Nhiemvu = selectedUser.Nhiemvu;
                        db.SaveChanges();
                        MessageBox.Show($"Đã cập nhật quyền của {userInDb.HovaTen} thành {userInDb.Nhiemvu}.", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi cập nhật quyền: " + ex.Message, "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void DeleteUser(User? selectedUser)
        {
            if (selectedUser == null || !IsLeader) return;

            if (selectedUser.UserID == Services.UserSession.CurrentUser?.UserID)
            {
                MessageBox.Show("Không thể xóa tài khoản đang đăng nhập!", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var confirm = MessageBox.Show($"Bạn có chắc chắn muốn xóa người dùng '{selectedUser.HovaTen}'?",
                                          "Xác nhận xóa", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (confirm != MessageBoxResult.Yes) return;

            try
            {
                using (var db = new AppDbContext())
                {
                    var userInDb = db.Users.FirstOrDefault(u => u.UserID == selectedUser.UserID);
                    if (userInDb != null)
                    {
                        db.Users.Remove(userInDb);
                        db.SaveChanges();
                        LoadUsers();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không thể xóa người dùng này (có thể đang gắn với dự án hoặc công việc): " + ex.Message,
                                "Lỗi ràng buộc dữ liệu", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}