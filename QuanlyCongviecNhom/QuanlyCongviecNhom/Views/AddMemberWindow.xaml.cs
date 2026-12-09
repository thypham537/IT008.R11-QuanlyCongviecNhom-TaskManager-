using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using QuanlyCongviecNhom.Data;
using QuanlyCongviecNhom.Models;
using QuanlyCongviecNhom.Services;

namespace QuanlyCongviecNhom.Views
{
    public partial class AddMemberWindow : Window
    {
        private readonly int _projectId;

        public AddMemberWindow(int projectId)
        {
            InitializeComponent();
            _projectId = projectId;
            LoadAvailableUsers();
        }

        // Chỉ nạp những User trong bảng Users chưa tham gia vào dự án này
        private void LoadAvailableUsers()
        {
            using var db = new AppDbContext();

            var existingMemberIds = db.ProjectMembers
                .Where(pm => pm.ProjectID == _projectId)
                .Select(pm => pm.UserID)
                .ToList();

            var availableUsers = db.Users
                .Where(u => !existingMemberIds.Contains(u.UserID))
                .OrderBy(u => u.HovaTen)
                .ToList();

            CboUsers.ItemsSource = availableUsers;

            if (availableUsers.Any())
            {
                CboUsers.SelectedIndex = 0;
                TxtNoUsersNotice.Visibility = Visibility.Collapsed;
                BtnSave.IsEnabled = true;
            }
            else
            {
                CboUsers.IsEnabled = false;
                TxtNoUsersNotice.Visibility = Visibility.Visible;
                BtnSave.IsEnabled = false;
            }
        }

        private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                this.DragMove();
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
            this.Close();
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (CboUsers.SelectedItem is not User selectedUser)
            {
                MessageBox.Show("Vui lòng chọn thành viên muốn thêm!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string role = (CboRole.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Thành viên";

            using var db = new AppDbContext();

            // Kiểm tra lại lần nữa tránh lỗi trùng khóa chính (ProjectID, UserID)
            bool alreadyExists = db.ProjectMembers.Any(pm => pm.ProjectID == _projectId && pm.UserID == selectedUser.UserID);
            if (alreadyExists)
            {
                MessageBox.Show("Người dùng này đã có trong dự án!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            db.ProjectMembers.Add(new ProjectMember
            {
                ProjectID = _projectId,
                UserID = selectedUser.UserID,
                Vaitro = role
            });
            db.SaveChanges();

            // Ghi vào lịch sử hoạt động (Dòng 25)
            ActivityLogService.WriteLog(_projectId, $"Đã thêm {selectedUser.HovaTen} vào dự án với vai trò {role}");

            this.DialogResult = true;
            this.Close();
        }
    }
}