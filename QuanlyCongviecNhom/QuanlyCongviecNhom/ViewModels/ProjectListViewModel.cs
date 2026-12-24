using System;
using System.Collections.Generic;
using System.Text;
using QuanlyCongviecNhom.ViewModels;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Data;
using System.Windows.Input;
using Microsoft.EntityFrameworkCore;
using QuanlyCongviecNhom.Data;
using QuanlyCongviecNhom.Helpers;
using QuanlyCongviecNhom.Services;
using QuanlyCongviecNhom.Views;

namespace QuanlyCongviecNhom.ViewModels
{
    public class ProjectListViewModel : BaseViewModel
    {
        public ObservableCollection<ProjectItemViewModel> Projects { get; } = new();
        public ICollectionView ProjectsView { get; }

        private string _searchText = string.Empty;
        public string SearchText
        {
            get => _searchText;
            set
            {
                if (SetProperty(ref _searchText, value))
                    ProjectsView.Refresh(); // Lọc realtime không cần query lại DB
                OnPropertyChanged(nameof(IsEmpty));
            }
        }

        private string _selectedFilter = "Tất cả";
        public string SelectedFilter
        {
            get => _selectedFilter;
            set
            {
                if (SetProperty(ref _selectedFilter, value))
                    ProjectsView.Refresh();
                OnPropertyChanged(nameof(IsEmpty));
            }
        }

        public bool IsEmpty => ProjectsView.IsEmpty;

        public ICommand CreateProjectCommand { get; }
        public ICommand EditProjectCommand { get; }
        public ICommand DeleteProjectCommand { get; }
        public ICommand FilterCommand { get; }
        public ICommand OpenDetailCommand { get; }

        // Callback báo cho MainWindowViewModel chuyển sang Chi tiết dự án
        public Action<int>? NavigateToDetail { get; set; }

        public ProjectListViewModel()
        {
            ProjectsView = CollectionViewSource.GetDefaultView(Projects);
            ProjectsView.Filter = FilterProjects;

            CreateProjectCommand = new RelayCommand(_ => ExecuteCreateProject());
            EditProjectCommand = new RelayCommand(p => ExecuteEditProject(p as ProjectItemViewModel));
            DeleteProjectCommand = new RelayCommand(p => ExecuteDeleteProject(p as ProjectItemViewModel));
            FilterCommand = new RelayCommand(param => SelectedFilter = param?.ToString() ?? "Tất cả");
            OpenDetailCommand = new RelayCommand(param =>
            {
                if (param is ProjectItemViewModel item)
                    NavigateToDetail?.Invoke(item.ProjectID);
            });

            LoadProjects();
        }

        public void LoadProjects()
        {
            Projects.Clear();
            try
            {
                using var db = new AppDbContext();
                var list = db.Projects
                    .Include(p => p.Tasks)
                    .Include(p => p.ProjectMembers).ThenInclude(pm => pm.User)
                    .OrderByDescending(p => p.ProjectID)
                    .ToList();

                foreach (var p in list)
                {
                    var vm = new ProjectItemViewModel(p)
                    {
                        TaskCount = p.Tasks.Count,
                        CompletedTaskCount = p.Tasks.Count(t => t.Trangthai == "Hoàn thành"),
                        MemberAvatars = p.ProjectMembers
                            .Take(3)
                            .Select(pm => GetInitials(pm.User?.HovaTen ?? "U"))
                            .ToList()
                    };
                    Projects.Add(vm);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Không tải được danh sách dự án: {ex.Message}", "Lỗi CSDL");
            }
            OnPropertyChanged(nameof(IsEmpty));
        }

        private bool FilterProjects(object obj)
        {
            if (obj is not ProjectItemViewModel item) return false;

            bool matchSearch = string.IsNullOrWhiteSpace(SearchText)
                || item.TenProject.Contains(SearchText, StringComparison.OrdinalIgnoreCase);

            bool matchStatus = SelectedFilter == "Tất cả" || item.Status == SelectedFilter;

            return matchSearch && matchStatus;
        }

        private void ExecuteCreateProject()
        {
            if (!IsLeader) return;
            var editVm = new ProjectEditViewModel(null);
            var dialog = new ProjectEditWindow { DataContext = editVm };
            editVm.CloseAction = result => { dialog.DialogResult = result; dialog.Close(); };

            if (dialog.ShowDialog() == true)
                LoadProjects();
        }

        private void ExecuteEditProject(ProjectItemViewModel? item)
        {
            if (!IsLeader) return;
            if (item == null) return;
            var editVm = new ProjectEditViewModel(item.Model);
            var dialog = new ProjectEditWindow { DataContext = editVm };
            editVm.CloseAction = result => { dialog.DialogResult = result; dialog.Close(); };

            if (dialog.ShowDialog() == true)
                LoadProjects();
        }

        private void ExecuteDeleteProject(ProjectItemViewModel? item)
        {
            if (!IsLeader) return;
            if (item == null) return;
            var editVm = new ProjectEditViewModel(item.Model);
            if (editVm.DeleteProjectFromOutside())
                LoadProjects();
        }

        private static string GetInitials(string fullName)
        {
            var parts = fullName.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return "U";
            if (parts.Length == 1) return parts[0][0].ToString().ToUpper();
            return (parts[0][0].ToString() + parts[^1][0].ToString()).ToUpper();
        }
    }
}