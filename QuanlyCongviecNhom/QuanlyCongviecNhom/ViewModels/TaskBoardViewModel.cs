using Microsoft.EntityFrameworkCore;
using QuanlyCongviecNhom.Data;
using QuanlyCongviecNhom.Helpers;
using QuanlyCongviecNhom.Models;
using QuanlyCongviecNhom.Services;
using QuanlyCongviecNhom.Views;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Input;

namespace QuanlyCongviecNhom.ViewModels
{
    public class TaskBoardViewModel : BaseViewModel
    {
        private readonly AppDbContext _context;
        public int CurrentProjectId { get; set; }

        // Kiểm tra quyền: Admin/Leader/Trưởng nhóm hệ thống HOẶC Trưởng nhóm/Leader của dự án hiện tại
        public new bool IsLeader
        {
            get
            {
                var user = UserSession.CurrentUser;
                if (user == null) return true; // Cho phép test khi bỏ qua LoginWindow

                var role = user.Nhiemvu ?? string.Empty;
                bool isSystemLeader = role.Equals("Admin", StringComparison.OrdinalIgnoreCase)
                                   || role.Equals("Leader", StringComparison.OrdinalIgnoreCase)
                                   || role.Equals("Trưởng nhóm", StringComparison.OrdinalIgnoreCase);

                if (isSystemLeader) return true;

                return _context.ProjectMembers.Any(pm =>
                    pm.ProjectID == CurrentProjectId &&
                    pm.UserID == user.UserID &&
                    (pm.Vaitro == "Trưởng nhóm" || pm.Vaitro == "Leader"));
            }
        }
        private List<TaskItem> _allTasks = new List<TaskItem>();

        // Danh sách hiển thị chế độ Bảng
        public ObservableCollection<TaskItem> Tasks { get; set; } = new ObservableCollection<TaskItem>();

        // 3 danh sách hiển thị chế độ Bảng Kanban 3 cột (Kéo thả)
        public ObservableCollection<TaskItem> TodoTasks { get; set; } = new ObservableCollection<TaskItem>();
        public ObservableCollection<TaskItem> InProgressTasks { get; set; } = new ObservableCollection<TaskItem>();
        public ObservableCollection<TaskItem> DoneTasks { get; set; } = new ObservableCollection<TaskItem>();

        // Chuyển đổi giữa chế độ Bảng (false) và Kanban 3 cột (true)
        private bool _isKanbanMode = true;
        public bool IsKanbanMode
        {
            get => _isKanbanMode;
            set
            {
                if (SetProperty(ref _isKanbanMode, value))
                    OnPropertyChanged(nameof(IsTableMode));
            }
        }

        public bool IsTableMode
        {
            get => !_isKanbanMode;
            set => IsKanbanMode = !value;
        }

        public List<string> StatusOptions { get; } = new List<string> { "Cần làm", "Đang làm", "Hoàn thành" };

        public ObservableCollection<string> FilterAssignees { get; set; } = new ObservableCollection<string>();
        public List<string> FilterPriorities { get; } = new List<string> { "Tất cả ưu tiên", "Khẩn cấp", "Cao", "Trung bình", "Thấp" };
        public List<string> FilterStatuses { get; } = new List<string> { "Tất cả trạng thái", "Cần làm", "Đang làm", "Hoàn thành" };

        private string _projectName = string.Empty;
        public string ProjectName
        {
            get => _projectName;
            set => SetProperty(ref _projectName, value);
        }

        private string _projectDescription = string.Empty;
        public string ProjectDescription
        {
            get => _projectDescription;
            set => SetProperty(ref _projectDescription, value);
        }

        private string _projectDeadline = "--/--/----";
        public string ProjectDeadline
        {
            get => _projectDeadline;
            set => SetProperty(ref _projectDeadline, value);
        }

        private string _progressText = "0%";
        public string ProgressText
        {
            get => _progressText;
            set => SetProperty(ref _progressText, value);
        }

        private string _memberCountText = "0 thành viên tham gia";
        public string MemberCountText
        {
            get => _memberCountText;
            set => SetProperty(ref _memberCountText, value);
        }

        private string _memberNamesText = "Chưa có thành viên";
        public string MemberNamesText
        {
            get => _memberNamesText;
            set => SetProperty(ref _memberNamesText, value);
        }

        private string _projectStatus = "Đang thực hiện";
        public string ProjectStatus
        {
            get => _projectStatus;
            set => SetProperty(ref _projectStatus, value);
        }

        public ObservableCollection<string> MemberInitials { get; set; } = new ObservableCollection<string>();

        private string _searchKeyword = string.Empty;
        public string SearchKeyword
        {
            get => _searchKeyword;
            set
            {
                if (SetProperty(ref _searchKeyword, value))
                    ApplyFilter();
            }
        }

        private string _selectedAssigneeFilter = "Tất cả người làm";
        public string SelectedAssigneeFilter
        {
            get => _selectedAssigneeFilter;
            set
            {
                if (SetProperty(ref _selectedAssigneeFilter, value))
                    ApplyFilter();
            }
        }

        private string _selectedPriorityFilter = "Tất cả ưu tiên";
        public string SelectedPriorityFilter
        {
            get => _selectedPriorityFilter;
            set
            {
                if (SetProperty(ref _selectedPriorityFilter, value))
                    ApplyFilter();
            }
        }

        private string _selectedStatusFilter = "Tất cả trạng thái";
        public string SelectedStatusFilter
        {
            get => _selectedStatusFilter;
            set
            {
                if (SetProperty(ref _selectedStatusFilter, value))
                    ApplyFilter();
            }
        }

        public ICommand AddTaskCommand { get; }
        public ICommand EditTaskCommand { get; }
        public ICommand DeleteTaskCommand { get; }
        public ICommand ResetFilterCommand { get; }
        public ICommand ExportExcelCommand { get; } 
        public ICommand ExportPdfCommand { get; }

        public TaskBoardViewModel() : this(1) { }

        public TaskBoardViewModel(int projectId)
        {
            _context = new AppDbContext();

            if (!DesignerProperties.GetIsInDesignMode(new DependencyObject()))
            {
                if (projectId <= 0)
                {
                    var firstProject = _context.Projects.FirstOrDefault();
                    CurrentProjectId = firstProject != null ? firstProject.ProjectID : 0;
                }
                else
                {
                    CurrentProjectId = projectId;
                }
            }

            AddTaskCommand = new RelayCommand(ExecuteAddTask);
            EditTaskCommand = new RelayCommand(ExecuteEditTask);
            DeleteTaskCommand = new RelayCommand(ExecuteDeleteTask);
            ResetFilterCommand = new RelayCommand(ExecuteResetFilter);
            ExportExcelCommand = new RelayCommand(_ => ExportService.ExportTasksToExcel(ProjectName, _allTasks)); 
            ExportPdfCommand = new RelayCommand(_ => ExportService.ExportTasksToPdf(ProjectName, _allTasks));   

            if (!DesignerProperties.GetIsInDesignMode(new DependencyObject()) && CurrentProjectId > 0)
            {
                LoadProjectInfo();
                LoadTasks();
            }
        }
        public void LoadProjectInfo()
        {
            var project = _context.Projects.FirstOrDefault(p => p.ProjectID == CurrentProjectId);
            if (project != null)
            {
                ProjectName = project.TenProject;
                ProjectDescription = string.IsNullOrWhiteSpace(project.Mota) ? "Chưa có mô tả dự án" : project.Mota;
                ProjectDeadline = project.Ngayketthuc.HasValue ? project.Ngayketthuc.Value.ToString("dd/MM/yyyy") : "Không giới hạn";
            }

            var members = _context.ProjectMembers
                .Include(pm => pm.User)
                .Where(pm => pm.ProjectID == CurrentProjectId && pm.User != null)
                .Select(pm => pm.User!)
                .ToList();

            if (members.Count == 0)
            {
                members = _context.Users.ToList();
            }

            MemberCountText = $"{members.Count} thành viên tham gia";
            MemberNamesText = members.Count > 0
                ? string.Join(", ", members.Select(u => u.HovaTen))
                : "Chưa có thành viên";

            MemberInitials.Clear();
            FilterAssignees.Clear();
            FilterAssignees.Add("Tất cả người làm");
            FilterAssignees.Add("Chưa giao");

            foreach (var user in members)
            {
                if (!string.IsNullOrWhiteSpace(user.HovaTen))
                {
                    FilterAssignees.Add(user.HovaTen);
                }
            }

            foreach (var user in members.Take(4))
            {
                var parts = (user.HovaTen ?? "").Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
                string initials = parts.Length >= 2
                    ? $"{parts[0][0]}{parts[^1][0]}".ToUpper()
                    : (user.HovaTen?.Length >= 2 ? user.HovaTen[..2].ToUpper() : "TV");
                MemberInitials.Add(initials);
            }
        }

        private void UpdateProgress()
        {
            if (_allTasks == null || _allTasks.Count == 0)
            {
                ProgressText = "0%";
                ProjectStatus = "Chưa bắt đầu";
                return;
            }

            int doneCount = _allTasks.Count(t => t.Trangthai == "Hoàn thành");
            int percent = (int)Math.Round((double)doneCount * 100 / _allTasks.Count);
            ProgressText = $"{percent}%";

            ProjectStatus = percent == 100 ? "Đã hoàn thành" : "Đang thực hiện";
        }

        public void LoadTasks()
        {
            _allTasks = _context.TaskItems
                .AsNoTracking()
                .Include(t => t.Assignee)
                .Where(t => t.ProjectID == CurrentProjectId)
                .OrderByDescending(t => t.Tgtaotask)
                .ToList();

            ApplyFilter();
            UpdateProgress();
        }

        public void ApplyFilter()
        {
            IEnumerable<TaskItem> query = _allTasks;

            if (!string.IsNullOrWhiteSpace(SearchKeyword))
            {
                string kw = SearchKeyword.Trim().ToLower();
                query = query.Where(t =>
                    (t.Tieude != null && t.Tieude.ToLower().Contains(kw)) ||
                    (t.MotaChitiet != null && t.MotaChitiet.ToLower().Contains(kw)));
            }

            if (!string.IsNullOrEmpty(SelectedAssigneeFilter) && SelectedAssigneeFilter != "Tất cả người làm")
            {
                if (SelectedAssigneeFilter == "Chưa giao")
                    query = query.Where(t => t.Assignee == null);
                else
                    query = query.Where(t => t.Assignee != null && t.Assignee.HovaTen == SelectedAssigneeFilter);
            }

            if (!string.IsNullOrEmpty(SelectedPriorityFilter) && SelectedPriorityFilter != "Tất cả ưu tiên")
            {
                query = query.Where(t => t.STTUutien == SelectedPriorityFilter);
            }

            if (!string.IsNullOrEmpty(SelectedStatusFilter) && SelectedStatusFilter != "Tất cả trạng thái")
            {
                query = query.Where(t => t.Trangthai == SelectedStatusFilter);
            }

            var filteredList = query.ToList();

            Tasks = new ObservableCollection<TaskItem>(filteredList);
            TodoTasks = new ObservableCollection<TaskItem>(filteredList.Where(t => t.Trangthai == "Cần làm"));
            InProgressTasks = new ObservableCollection<TaskItem>(filteredList.Where(t => t.Trangthai == "Đang làm"));
            DoneTasks = new ObservableCollection<TaskItem>(filteredList.Where(t => t.Trangthai == "Hoàn thành"));

            OnPropertyChanged(nameof(Tasks));
            OnPropertyChanged(nameof(TodoTasks));
            OnPropertyChanged(nameof(InProgressTasks));
            OnPropertyChanged(nameof(DoneTasks));
        }

        private void ExecuteResetFilter(object? parameter)
        {
            _searchKeyword = string.Empty;
            _selectedAssigneeFilter = "Tất cả người làm";
            _selectedPriorityFilter = "Tất cả ưu tiên";
            _selectedStatusFilter = "Tất cả trạng thái";

            OnPropertyChanged(nameof(SearchKeyword));
            OnPropertyChanged(nameof(SelectedAssigneeFilter));
            OnPropertyChanged(nameof(SelectedPriorityFilter));
            OnPropertyChanged(nameof(SelectedStatusFilter));

            ApplyFilter();
        }

        // Lưu tự động khi người dùng đổi trạng thái trực tiếp trên ComboBox
        public void UpdateTaskStatus(TaskItem task)
        {
            var taskInDb = _context.TaskItems.Find(task.TaskID);
            if (taskInDb != null)
            {
                taskInDb.Trangthai = task.Trangthai;
                _context.SaveChanges();
                _context.Entry(taskInDb).State = EntityState.Detached;
                ApplyFilter();
                UpdateProgress();
            }
        }

        // Cập nhật trạng thái khi kéo thả thẻ task sang cột mới
        public void MoveTaskToStatus(TaskItem task, string newStatus)
        {
            if (task == null || string.IsNullOrWhiteSpace(newStatus) || task.Trangthai == newStatus)
                return;

            try
            {
                var taskInDb = _context.TaskItems.Find(task.TaskID);
                if (taskInDb != null)
                {
                    taskInDb.Trangthai = newStatus;
                    _context.SaveChanges();
                }

                // Cập nhật đồng bộ trên danh sách trong bộ nhớ
                task.Trangthai = newStatus;
                var cached = _allTasks.FirstOrDefault(t => t.TaskID == task.TaskID);
                if (cached != null)
                {
                    cached.Trangthai = newStatus;
                }

                ApplyFilter();
                UpdateProgress();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Không thể cập nhật trạng thái công việc: {ex.Message}", "Lỗi Database", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ExecuteAddTask(object? parameter)
        {
            if (!IsLeader) return;

            if (CurrentProjectId <= 0)
            {
                MessageBox.Show("Chưa có dự án nào trong hệ thống. Vui lòng tạo dự án trước khi thêm công việc!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                var dialog = new TaskDetailWindow(CurrentProjectId);
                if (dialog.ShowDialog() == true)
                {
                    LoadTasks();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi mở cửa sổ thêm công việc: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ExecuteEditTask(object? parameter)
        {
            if (parameter is TaskItem selectedTask)
            {
                var dialog = new TaskDetailWindow(selectedTask);
                if (dialog.ShowDialog() == true)
                {
                    LoadTasks();
                }
            }
        }

        private void ExecuteDeleteTask(object? parameter)
        {
            if (!IsLeader) return;
            if (parameter is TaskItem selectedTask)
            {
                var confirm = MessageBox.Show(
                    $"Bạn có chắc chắn muốn xóa công việc \"{selectedTask.Tieude}\" không?",
                    "Xác nhận xóa",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (confirm == MessageBoxResult.Yes)
                {
                    var taskInDb = _context.TaskItems.Find(selectedTask.TaskID);
                    if (taskInDb != null)
                    {
                        _context.TaskItems.Remove(taskInDb);
                        _context.SaveChanges();
                        _allTasks.Remove(selectedTask);
                        ApplyFilter();
                        UpdateProgress();
                    }
                }
            }
        }
    }
}