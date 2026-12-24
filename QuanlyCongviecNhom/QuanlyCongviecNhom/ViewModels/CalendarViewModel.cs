using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;
using Microsoft.EntityFrameworkCore;
using QuanlyCongviecNhom.Data;
using QuanlyCongviecNhom.Helpers;
using QuanlyCongviecNhom.Models;
using QuanlyCongviecNhom.Services;

namespace QuanlyCongviecNhom.ViewModels
{
    public class CalendarTaskItem
    {
        public int TaskID { get; set; }
        public string Tieude { get; set; } = string.Empty;
        public string ProjectName { get; set; } = string.Empty;
        public string AssigneeName { get; set; } = "Chưa giao";
        public string Trangthai { get; set; } = "Cần làm";
        public string STTUutien { get; set; } = "Trung bình";
        public DateTime Hanchot { get; set; }

        public bool IsOverdue => Hanchot.Date < DateTime.Today && Trangthai != "Hoàn thành";
        public bool IsDueSoon => !IsOverdue && Trangthai != "Hoàn thành" && Hanchot.Date <= DateTime.Today.AddDays(2);
        public string HanchotText => Hanchot.ToString("dd/MM/yyyy HH:mm");
    }

    public class CalendarDayItem : BaseViewModel
    {
        public DateTime Date { get; set; }
        public int DayNumber => Date.Day;
        public bool IsCurrentMonth { get; set; }
        public bool IsToday => Date.Date == DateTime.Today;

        private bool _isSelected;
        public bool IsSelected
        {
            get => _isSelected;
            set => SetProperty(ref _isSelected, value);
        }

        public ObservableCollection<CalendarTaskItem> Tasks { get; } = new();
        public int TaskCount => Tasks.Count;
        public bool HasTasks => Tasks.Count > 0;
    }

    public class CalendarProjectFilterItem
    {
        public int ProjectID { get; set; } // 0 = Tất cả
        public string TenProject { get; set; } = string.Empty;
    }

    public class CalendarViewModel : BaseViewModel
    {
        private DateTime _currentMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        private DateTime _selectedDate = DateTime.Today;
        private CalendarProjectFilterItem? _selectedProject;
        private string _selectedStatus = "Tất cả";
        private List<CalendarTaskItem> _allTasks = new();

        public string MonthYearTitle => $"Tháng {_currentMonth.Month:00} / {_currentMonth.Year}";
        public string SelectedDateTitle => $"Deadline ngày {_selectedDate:dd/MM/yyyy}";

        public ObservableCollection<CalendarDayItem> Days { get; } = new();
        public ObservableCollection<CalendarTaskItem> SelectedDayTasks { get; } = new();
        public ObservableCollection<CalendarTaskItem> UpcomingTasks { get; } = new();
        public ObservableCollection<CalendarProjectFilterItem> ProjectFilters { get; } = new();
        public List<string> StatusFilters { get; } = new() { "Tất cả", "Cần làm", "Đang làm", "Hoàn thành" };

        public CalendarProjectFilterItem? SelectedProject
        {
            get => _selectedProject;
            set
            {
                if (SetProperty(ref _selectedProject, value))
                    BuildCalendarGrid();
            }
        }

        public string SelectedStatus
        {
            get => _selectedStatus;
            set
            {
                if (SetProperty(ref _selectedStatus, value))
                    BuildCalendarGrid();
            }
        }

        public bool HasNoSelectedDayTasks => SelectedDayTasks.Count == 0;
        public bool HasNoUpcomingTasks => UpcomingTasks.Count == 0;

        public ICommand PrevMonthCommand { get; }
        public ICommand NextMonthCommand { get; }
        public ICommand TodayCommand { get; }
        public ICommand SelectDayCommand { get; }
        public ICommand RefreshCommand { get; }

        public CalendarViewModel()
        {
            PrevMonthCommand = new RelayCommand(_ => ChangeMonth(-1));
            NextMonthCommand = new RelayCommand(_ => ChangeMonth(1));
            TodayCommand = new RelayCommand(_ => JumpToToday());
            SelectDayCommand = new RelayCommand(p =>
            {
                if (p is CalendarDayItem day) SelectDate(day.Date);
            });
            RefreshCommand = new RelayCommand(_ => LoadData());

            LoadData();
        }

        public void LoadData()
        {
            _allTasks.Clear();
            ProjectFilters.Clear();
            ProjectFilters.Add(new CalendarProjectFilterItem { ProjectID = 0, TenProject = "Tất cả dự án" });

            try
            {
                using var db = new AppDbContext();
                int currentUserId = UserSession.CurrentUser?.UserID ?? 0;

                IQueryable<Project> projectQuery = db.Projects;
                if (!IsLeader && currentUserId > 0)
                {
                    projectQuery = projectQuery.Where(p =>
                        p.UserIDdk == currentUserId ||
                        p.ProjectMembers.Any(pm => pm.UserID == currentUserId));
                }

                var projects = projectQuery.OrderBy(p => p.TenProject).ToList();
                var allowedProjectIds = projects.Select(p => p.ProjectID).ToHashSet();

                foreach (var p in projects)
                {
                    ProjectFilters.Add(new CalendarProjectFilterItem
                    {
                        ProjectID = p.ProjectID,
                        TenProject = p.TenProject
                    });
                }

                var query = db.TaskItems
                    .Include(t => t.Project)
                    .Include(t => t.Assignee)
                    .Where(t => t.Hanchot != null);

                if (!IsLeader && currentUserId > 0)
                {
                    query = query.Where(t =>
                        t.AssigneeID == currentUserId ||
                        allowedProjectIds.Contains(t.ProjectID));
                }

                _allTasks = query
                    .OrderBy(t => t.Hanchot)
                    .Select(t => new CalendarTaskItem
                    {
                        TaskID = t.TaskID,
                        Tieude = t.Tieude,
                        ProjectName = t.Project != null ? t.Project.TenProject : "Không rõ",
                        AssigneeName = t.Assignee != null ? t.Assignee.HovaTen : "Chưa giao",
                        Trangthai = t.Trangthai,
                        STTUutien = t.STTUutien,
                        Hanchot = t.Hanchot!.Value
                    })
                    .ToList();
            }
            catch
            {
                // Giữ danh sách rỗng nếu DB chưa kết nối
            }

            _selectedProject = ProjectFilters.FirstOrDefault();
            OnPropertyChanged(nameof(SelectedProject));
            BuildCalendarGrid();
        }

        private void ChangeMonth(int delta)
        {
            _currentMonth = _currentMonth.AddMonths(delta);
            OnPropertyChanged(nameof(MonthYearTitle));
            BuildCalendarGrid();
        }

        private void JumpToToday()
        {
            _currentMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            _selectedDate = DateTime.Today;
            OnPropertyChanged(nameof(MonthYearTitle));
            OnPropertyChanged(nameof(SelectedDateTitle));
            BuildCalendarGrid();
        }

        private void SelectDate(DateTime date)
        {
            _selectedDate = date.Date;
            OnPropertyChanged(nameof(SelectedDateTitle));

            if (date.Month != _currentMonth.Month || date.Year != _currentMonth.Year)
            {
                _currentMonth = new DateTime(date.Year, date.Month, 1);
                OnPropertyChanged(nameof(MonthYearTitle));
                BuildCalendarGrid();
                return;
            }

            foreach (var d in Days)
                d.IsSelected = d.Date.Date == _selectedDate;

            UpdateSelectedDayTasks();
        }

        private IEnumerable<CalendarTaskItem> GetFilteredTasks()
        {
            IEnumerable<CalendarTaskItem> result = _allTasks;

            if (_selectedProject != null && _selectedProject.ProjectID > 0)
            {
                result = result.Where(t => t.ProjectName == _selectedProject.TenProject);
            }

            if (!string.IsNullOrEmpty(SelectedStatus) && SelectedStatus != "Tất cả")
            {
                result = result.Where(t => t.Trangthai == SelectedStatus);
            }

            return result;
        }

        private void BuildCalendarGrid()
        {
            Days.Clear();
            var filtered = GetFilteredTasks().ToList();
            var lookup = filtered.GroupBy(t => t.Hanchot.Date)
                                 .ToDictionary(g => g.Key, g => g.ToList());

            int offset = ((int)_currentMonth.DayOfWeek + 6) % 7; // Thứ 2 = 0 ... Chủ Nhật = 6
            DateTime startDate = _currentMonth.AddDays(-offset);

            for (int i = 0; i < 42; i++)
            {
                DateTime date = startDate.AddDays(i);
                var dayItem = new CalendarDayItem
                {
                    Date = date,
                    IsCurrentMonth = date.Month == _currentMonth.Month && date.Year == _currentMonth.Year,
                    IsSelected = date.Date == _selectedDate.Date
                };

                if (lookup.TryGetValue(date.Date, out var tasksOfDay))
                {
                    foreach (var task in tasksOfDay)
                        dayItem.Tasks.Add(task);
                }

                Days.Add(dayItem);
            }

            UpdateSelectedDayTasks();
            UpdateUpcomingTasks(filtered);
        }

        private void UpdateSelectedDayTasks()
        {
            SelectedDayTasks.Clear();
            var tasks = GetFilteredTasks()
                .Where(t => t.Hanchot.Date == _selectedDate.Date)
                .OrderBy(t => t.Hanchot);

            foreach (var t in tasks)
                SelectedDayTasks.Add(t);

            OnPropertyChanged(nameof(HasNoSelectedDayTasks));
        }

        private void UpdateUpcomingTasks(List<CalendarTaskItem> filtered)
        {
            UpcomingTasks.Clear();
            DateTime today = DateTime.Today;
            DateTime end = today.AddDays(7);

            var upcoming = filtered
                .Where(t => t.Trangthai != "Hoàn thành" && t.Hanchot.Date >= today && t.Hanchot.Date <= end)
                .OrderBy(t => t.Hanchot)
                .Take(8);

            foreach (var t in upcoming)
                UpcomingTasks.Add(t);

            OnPropertyChanged(nameof(HasNoUpcomingTasks));
        }
    }
}