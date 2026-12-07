using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using QuanlyCongviecNhom.Data;
using QuanlyCongviecNhom.Helpers;
using QuanlyCongviecNhom.Models;

namespace QuanlyCongviecNhom.ViewModels
{
    public class TaskDetailViewModel : BaseViewModel
    {
        private readonly AppDbContext _context;
        private readonly int _projectId;
        private readonly TaskItem? _editingTask;

        public bool IsEditMode => _editingTask != null;
        public string WindowTitle => IsEditMode ? "CHỈNH SỬA CÔNG VIỆC" : "THÊM CÔNG VIỆC MỚI";

        private string _title = string.Empty;
        public string Title
        {
            get => _title;
            set { _title = value; OnPropertyChanged(); }
        }

        private string _description = string.Empty;
        public string Description
        {
            get => _description;
            set { _description = value; OnPropertyChanged(); }
        }

        private DateTime? _dueDate = DateTime.Now.AddDays(3);
        public DateTime? DueDate
        {
            get => _dueDate;
            set { _dueDate = value; OnPropertyChanged(); }
        }

        //4 mức ưu tiên ghi chú trong TaskItem.cs
        public List<string> Priorities { get; } = new List<string> { "Khẩn cấp", "Cao", "Trung bình", "Thấp" };

        public List<string> Statuses { get; } = new List<string> { "Cần làm", "Đang làm", "Hoàn thành" };

        private string _selectedStatus = "Cần làm";
        public string SelectedStatus
        {
            get => _selectedStatus;
            set { _selectedStatus = value; OnPropertyChanged(); }
        }
        private string _selectedPriority = "Trung bình";
        public string SelectedPriority
        {
            get => _selectedPriority;
            set { _selectedPriority = value; OnPropertyChanged(); }
        }

        public ObservableCollection<User> ProjectMembers { get; set; } = new ObservableCollection<User>();

        private User? _selectedAssignee;
        public User? SelectedAssignee
        {
            get => _selectedAssignee;
            set { _selectedAssignee = value; OnPropertyChanged(); }
        }

        public ICommand SaveCommand { get; }
        public Action? CloseWindowAction { get; set; }

        // Constructor 1: THÊM MỚI
        public TaskDetailViewModel(int projectId)
        {
            _context = new AppDbContext();
            _projectId = projectId;
            LoadProjectMembers();
            SaveCommand = new RelayCommand(ExecuteSave);
        }

        // Constructor 2: CHỈNH SỬA
        public TaskDetailViewModel(TaskItem taskToEdit)
        {
            _context = new AppDbContext();
            _editingTask = _context.TaskItems.Find(taskToEdit.TaskID);
            _projectId = taskToEdit.ProjectID;

            LoadProjectMembers();

            if (_editingTask != null)
            {
                Title = _editingTask.Tieude;
                Description = _editingTask.MotaChitiet ?? string.Empty;
                DueDate = _editingTask.Hanchot;
                SelectedPriority = string.IsNullOrEmpty(_editingTask.STTUutien) ? "Trung bình" : _editingTask.STTUutien;
                SelectedStatus = string.IsNullOrEmpty(_editingTask.Trangthai) ? "Cần làm" : _editingTask.Trangthai;
                SelectedAssignee = ProjectMembers.FirstOrDefault(u => u.UserID == taskToEdit.AssigneeID);
            }

            SaveCommand = new RelayCommand(ExecuteSave);
        }

        private void LoadProjectMembers()
        {
            var members = _context.ProjectMembers
                .Where(pm => pm.ProjectID == _projectId && pm.User != null)
                .Select(pm => pm.User!)
                .ToList();

            // nếu dự án chưa gán thành viên trong ProjectMembers
            if (!members.Any())
            {
                members = _context.Users.ToList();
            }

            ProjectMembers = new ObservableCollection<User>(members);
            OnPropertyChanged(nameof(ProjectMembers));
        }

        private void ExecuteSave(object? parameter)
        {
            if (string.IsNullOrWhiteSpace(Title))
            {
                MessageBox.Show("Vui lòng nhập tiêu đề công việc!", "Thiếu thông tin", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                if (!IsEditMode)
                {
                    // Kiểm tra ProjectID có tồn tại trong DB chưa, nếu chưa thì lấy Project đầu tiên (hoặc tạo mới)
                    //int validProjectId = _projectId;
                    int validProjectId = 9999; // Đổi tạm để test, nhớ sửa lại thành _projectId sau khi xong
                    if (!_context.Projects.Any(p => p.ProjectID == validProjectId))
                    {
                        var firstProject = _context.Projects.FirstOrDefault();
                        if (firstProject == null)
                        {
                            var firstUser = _context.Users.FirstOrDefault();
                            if (firstUser == null)
                            {
                                MessageBox.Show("Database chưa có tài khoản người dùng nào trong bảng Users để tạo dự án mặc định!", "Thiếu dữ liệu gốc", MessageBoxButton.OK, MessageBoxImage.Warning);
                                return;
                            }

                            firstProject = new Project
                            {
                                TenProject = "Dự án mặc định",
                                Ngaybatdau = DateTime.Now,
                                UserIDdk = firstUser.UserID
                            };
                            _context.Projects.Add(firstProject);
                            _context.SaveChanges();
                        }
                        validProjectId = firstProject.ProjectID;
                    }

                    // THÊM MỚI TASK
                    var newTask = new TaskItem
                    {
                        ProjectID = validProjectId,
                        Tieude = Title.Trim(),
                        MotaChitiet = string.IsNullOrWhiteSpace(Description) ? null : Description.Trim(),
                        Hanchot = DueDate,
                        STTUutien = SelectedPriority,
                        Trangthai = SelectedStatus,
                        AssigneeID = SelectedAssignee?.UserID,
                        Tgtaotask = DateTime.Now
                    };
                    _context.TaskItems.Add(newTask);
                }
                else if (_editingTask != null)
                {
                    // CẬP NHẬT TASK ĐANG SỬA
                    _editingTask.Tieude = Title.Trim();
                    _editingTask.MotaChitiet = string.IsNullOrWhiteSpace(Description) ? null : Description.Trim();
                    _editingTask.Hanchot = DueDate;
                    _editingTask.STTUutien = SelectedPriority;
                    _editingTask.Trangthai = SelectedStatus;
                    _editingTask.AssigneeID = SelectedAssignee?.UserID;
                }

                _context.SaveChanges();
                CloseWindowAction?.Invoke();
            }
            catch (Exception ex)
            {
                string detail = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                MessageBox.Show($"Lỗi khi lưu công việc: {detail}", "Lỗi Database", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}