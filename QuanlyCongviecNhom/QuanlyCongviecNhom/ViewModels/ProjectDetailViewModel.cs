using System;
using System.Collections.Generic;
using System.Text;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using Microsoft.EntityFrameworkCore;
using QuanlyCongviecNhom.Data;
using QuanlyCongviecNhom.Helpers;
using QuanlyCongviecNhom.Models;
using QuanlyCongviecNhom.Services;
using QuanlyCongviecNhom.Views;

namespace QuanlyCongviecNhom.ViewModels
{
    public class ProjectMemberItemViewModel : BaseViewModel
    {
        public int ProjectID { get; set; }
        public int UserID { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Role { get; set; } = "Thành viên";
        public string AvatarLetter => string.IsNullOrEmpty(FullName) ? "U" : FullName[0].ToString().ToUpper();
    }

    public class ProjectDetailViewModel : BaseViewModel
    {
        public int ProjectID { get; }
        public string ProjectName { get; private set; } = string.Empty;
        public string Description { get; private set; } = string.Empty;
        public string DeadlineText { get; private set; } = string.Empty;
        public int TotalTasks { get; private set; }
        public int CompletedTasks { get; private set; }
        public int ProgressPercent => TotalTasks == 0 ? 0 : (int)Math.Round((double)CompletedTasks * 100 / TotalTasks);

        // Kiểm tra quyền: Chỉ Admin hoặc Trưởng nhóm trong dự án mới được Thêm/Xóa thành viên
        private bool _canManageMembers;
        public bool CanManageMembers
        {
            get => _canManageMembers;
            private set => SetProperty(ref _canManageMembers, value);
        }

        public ObservableCollection<ProjectMemberItemViewModel> Members { get; } = new();
        public ObservableCollection<ActivityLogEntry> ActivityLogs { get; } = new();

        public ICommand BackCommand { get; }
        public ICommand OpenKanbanCommand { get; }
        public ICommand OpenAddMemberCommand { get; }
        public ICommand RemoveMemberCommand { get; }

        public Action? NavigateBack { get; set; }
        public Action<int>? NavigateToKanban { get; set; }

        public ProjectDetailViewModel(int projectId)
        {
            ProjectID = projectId;

            BackCommand = new RelayCommand(_ => NavigateBack?.Invoke());
            OpenKanbanCommand = new RelayCommand(_ => NavigateToKanban?.Invoke(ProjectID));
            OpenAddMemberCommand = new RelayCommand(_ => ExecuteOpenAddMember(), _ => CanManageMembers);
            RemoveMemberCommand = new RelayCommand(p => ExecuteRemoveMember(p as ProjectMemberItemViewModel), _ => CanManageMembers);

            LoadProjectDetail();
        }

        public void LoadProjectDetail()
        {
            using var db = new AppDbContext();
            var proj = db.Projects
                .Include(p => p.Tasks)
                .Include(p => p.ProjectMembers).ThenInclude(pm => pm.User)
                .FirstOrDefault(p => p.ProjectID == ProjectID);

            if (proj == null) return;

            ProjectName = proj.TenProject;
            Description = proj.Mota ?? "Chưa có mô tả";
            DeadlineText = proj.Ngayketthuc?.ToString("dd/MM/yyyy") ?? "Chưa đặt hạn";
            TotalTasks = proj.Tasks.Count;
            CompletedTasks = proj.Tasks.Count(t => t.Trangthai == "Hoàn thành");

            Members.Clear();
            foreach (var pm in proj.ProjectMembers)
            {
                Members.Add(new ProjectMemberItemViewModel
                {
                    ProjectID = pm.ProjectID,
                    UserID = pm.UserID,
                    FullName = pm.User?.HovaTen ?? "Không rõ",
                    Email = pm.User?.Email ?? "",
                    Role = pm.Vaitro
                });
            }

            // Phân quyền Dòng 24: Cho phép Admin, Leader, Trưởng nhóm hệ thống HOẶC Trưởng nhóm trong dự án
            var currentUser = UserSession.CurrentUser;
            if (currentUser == null)
            {
                CanManageMembers = true; // Khi chạy test bỏ qua LoginWindow
            }
            else
            {
                bool isSystemLeader = currentUser.Nhiemvu.Equals("Admin", StringComparison.OrdinalIgnoreCase)
                                   || currentUser.Nhiemvu.Equals("Leader", StringComparison.OrdinalIgnoreCase)
                                   || currentUser.Nhiemvu.Equals("Trưởng nhóm", StringComparison.OrdinalIgnoreCase);

                bool isProjectLeader = proj.ProjectMembers.Any(pm =>
                    pm.UserID == currentUser.UserID &&
                    (pm.Vaitro == "Trưởng nhóm" || pm.Vaitro == "Leader"));

                CanManageMembers = isSystemLeader || isProjectLeader;
            }

            // Nạp Log hoạt động (Dòng 25)
            ActivityLogs.Clear();
            foreach (var log in ActivityLogService.GetLogs(ProjectID))
                ActivityLogs.Add(log);

            OnPropertyChanged(string.Empty); // Cập nhật toàn bộ properties lên UI
        }

        private void ExecuteOpenAddMember()
        {
            var dialog = new AddMemberWindow(ProjectID);
            if (dialog.ShowDialog() == true)
                LoadProjectDetail();
        }

        private void ExecuteRemoveMember(ProjectMemberItemViewModel? member)
        {
            if (member == null || !CanManageMembers) return;

            var confirm = MessageBox.Show($"Xóa thành viên {member.FullName} khỏi dự án?",
                "Xác nhận", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (confirm != MessageBoxResult.Yes) return;

            using var db = new AppDbContext();
            var pm = db.ProjectMembers.Find(member.ProjectID, member.UserID);
            if (pm != null)
            {
                db.ProjectMembers.Remove(pm);
                db.SaveChanges();
                ActivityLogService.WriteLog(ProjectID, $"Đã xóa thành viên {member.FullName} ({member.Role})");
                LoadProjectDetail();
            }
        }
    }
}