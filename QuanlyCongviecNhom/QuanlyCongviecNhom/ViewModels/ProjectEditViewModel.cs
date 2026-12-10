using System;
using System.Collections.Generic;
using System.Text;
using System.Collections;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using QuanlyCongviecNhom.Data;
using QuanlyCongviecNhom.Helpers;
using QuanlyCongviecNhom.Models;
using QuanlyCongviecNhom.Services;

namespace QuanlyCongviecNhom.ViewModels
{
    public class ProjectEditViewModel : BaseViewModel, INotifyDataErrorInfo
    {
        private readonly Project? _editingProject;
        private readonly Dictionary<string, List<string>> _errors = new();

        public bool IsEditMode => _editingProject != null;
        public string FormTitle => IsEditMode ? "Chỉnh sửa dự án" : "Tạo dự án mới";

        private string _tenProject = string.Empty;
        public string TenProject
        {
            get => _tenProject;
            set
            {
                if (SetProperty(ref _tenProject, value))
                    ValidateProperty(nameof(TenProject));
            }
        }

        private string _mota = string.Empty;
        public string Mota
        {
            get => _mota;
            set => SetProperty(ref _mota, value);
        }

        private DateTime _ngayBatDau = DateTime.Today;
        public DateTime NgayBatDau
        {
            get => _ngayBatDau;
            set
            {
                if (SetProperty(ref _ngayBatDau, value))
                {
                    ValidateProperty(nameof(NgayBatDau));
                    ValidateProperty(nameof(NgayKetThuc));
                }
            }
        }

        private DateTime? _ngayKetThuc = DateTime.Today.AddDays(14);
        public DateTime? NgayKetThuc
        {
            get => _ngayKetThuc;
            set
            {
                if (SetProperty(ref _ngayKetThuc, value))
                {
                    ValidateProperty(nameof(NgayBatDau));
                    ValidateProperty(nameof(NgayKetThuc));
                }
            }
        }

        public ICommand SaveCommand { get; }
        public ICommand DeleteCommand { get; }
        public ICommand CancelCommand { get; }
        public Action<bool>? CloseAction { get; set; }

        public ProjectEditViewModel(Project? project)
        {
            _editingProject = project;
            if (project != null)
            {
                _tenProject = project.TenProject;
                _mota = project.Mota ?? string.Empty;
                _ngayBatDau = project.Ngaybatdau;
                _ngayKetThuc = project.Ngayketthuc;
            }

            // CanExecute = !HasErrors: Nếu đang có lỗi validation thì nút Lưu tự động disable
            SaveCommand = new RelayCommand(_ => ExecuteSave(), _ => !HasErrors);
            DeleteCommand = new RelayCommand(_ => { if (DeleteProjectFromOutside()) CloseAction?.Invoke(true); }, _ => IsEditMode);
            CancelCommand = new RelayCommand(_ => CloseAction?.Invoke(false));

            ValidateAll();
        }

        // ==================== INotifyDataErrorInfo ====================
        public bool HasErrors => _errors.Any();
        public event EventHandler<DataErrorsChangedEventArgs>? ErrorsChanged;

        public IEnumerable GetErrors(string? propertyName)
        {
            if (string.IsNullOrEmpty(propertyName)) return Enumerable.Empty<string>();
            return _errors.TryGetValue(propertyName, out var list) ? list : Enumerable.Empty<string>();
        }

        private void ValidateAll()
        {
            ValidateProperty(nameof(TenProject));
            ValidateProperty(nameof(NgayBatDau));
            ValidateProperty(nameof(NgayKetThuc));
        }

        private void ValidateProperty(string propertyName)
        {
            _errors.Remove(propertyName);

            if (propertyName == nameof(TenProject))
            {
                if (string.IsNullOrWhiteSpace(TenProject))
                    _errors[propertyName] = new List<string> { "Tên dự án không được để trống." };
            }
            else if (propertyName == nameof(NgayBatDau) || propertyName == nameof(NgayKetThuc))
            {
                if (NgayKetThuc.HasValue && NgayBatDau.Date >= NgayKetThuc.Value.Date)
                    _errors[nameof(NgayKetThuc)] = new List<string> { "Ngày kết thúc phải lớn hơn ngày bắt đầu." };
                else
                    _errors.Remove(nameof(NgayKetThuc));
            }

            ErrorsChanged?.Invoke(this, new DataErrorsChangedEventArgs(propertyName));
            ErrorsChanged?.Invoke(this, new DataErrorsChangedEventArgs(nameof(NgayKetThuc)));
            OnPropertyChanged(nameof(HasErrors));
        }

        // ==================== LƯU & XÓA DATABASE ====================
        private void ExecuteSave()
        {
            ValidateAll();
            if (HasErrors) return;

            using var db = new AppDbContext();
            int currentUserId = UserSession.CurrentUser?.UserID
                                ?? db.Users.Select(u => u.UserID).FirstOrDefault();

            if (currentUserId == 0)
            {
                MessageBox.Show("Chưa có tài khoản trong CSDL để làm người tạo dự án.", "Lỗi");
                return;
            }

            if (_editingProject == null)
            {
                var newProj = new Project
                {
                    TenProject = TenProject.Trim(),
                    Mota = Mota.Trim(),
                    Ngaybatdau = NgayBatDau,
                    Ngayketthuc = NgayKetThuc,
                    UserIDdk = currentUserId
                };
                db.Projects.Add(newProj);
                db.SaveChanges();

                // Tự động thêm người tạo vào bảng ProjectMembers với vai trò Trưởng nhóm
                db.ProjectMembers.Add(new ProjectMember
                {
                    ProjectID = newProj.ProjectID,
                    UserID = currentUserId,
                    Vaitro = "Trưởng nhóm"
                });
                db.SaveChanges();

                ActivityLogService.WriteLog(newProj.ProjectID, $"Tạo mới dự án \"{newProj.TenProject}\"");
            }
            else
            {
                var proj = db.Projects.Find(_editingProject.ProjectID);
                if (proj != null)
                {
                    proj.TenProject = TenProject.Trim();
                    proj.Mota = Mota.Trim();
                    proj.Ngaybatdau = NgayBatDau;
                    proj.Ngayketthuc = NgayKetThuc;
                    db.SaveChanges();

                    ActivityLogService.WriteLog(proj.ProjectID, $"Cập nhật thông tin dự án \"{proj.TenProject}\"");
                }
            }

            CloseAction?.Invoke(true);
        }

        public bool DeleteProjectFromOutside()
        {
            if (_editingProject == null) return false;
            var confirm = MessageBox.Show(
                $"Bạn có chắc chắn muốn xóa dự án \"{_editingProject.TenProject}\" và toàn bộ dữ liệu liên quan?",
                "Xác nhận xóa", MessageBoxButton.YesNo, MessageBoxImage.Warning);

            if (confirm != MessageBoxResult.Yes) return false;

            using var db = new AppDbContext();
            int pid = _editingProject.ProjectID;

            // QUAN TRỌNG: AppDbContext của A cấu hình DeleteBehavior.Restrict nên phải xóa bảng con trước!
            var taskIds = db.TaskItems.Where(t => t.ProjectID == pid).Select(t => t.TaskID).ToList();
            var comments = db.Comments.Where(c => taskIds.Contains(c.TaskID));
            db.Comments.RemoveRange(comments);

            db.TaskItems.RemoveRange(db.TaskItems.Where(t => t.ProjectID == pid));
            db.ProjectMembers.RemoveRange(db.ProjectMembers.Where(pm => pm.ProjectID == pid));
            db.Notifications.RemoveRange(db.Notifications.Where(n => n.ProjectID == pid));

            var proj = db.Projects.Find(pid);
            if (proj != null) db.Projects.Remove(proj);

            db.SaveChanges();
            return true;
        }
    }
}