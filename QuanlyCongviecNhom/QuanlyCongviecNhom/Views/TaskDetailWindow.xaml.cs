using System;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using Microsoft.EntityFrameworkCore;
using QuanlyCongviecNhom.Data;
using QuanlyCongviecNhom.Models;
using QuanlyCongviecNhom.ViewModels;

namespace QuanlyCongviecNhom.Views
{
    public partial class TaskDetailWindow : Window
    {
        private readonly TaskItem? _editingTask;

        public TaskDetailWindow()
        {
            InitializeComponent();
        }

        // Mở cửa sổ để THÊM MỚI
        public TaskDetailWindow(int projectId) : this()
        {
            var vm = new TaskDetailViewModel(projectId);
            vm.CloseWindowAction = () => { this.DialogResult = true; this.Close(); };
            DataContext = vm;

            CommentSection.Visibility = Visibility.Collapsed;
        }

        // Mở cửa sổ để CHỈNH SỬA
        public TaskDetailWindow(TaskItem taskToEdit) : this()
        {
            _editingTask = taskToEdit;
            var vm = new TaskDetailViewModel(taskToEdit);
            vm.CloseWindowAction = () => { this.DialogResult = true; this.Close(); };
            DataContext = vm;

            LoadComments();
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
            this.Close();
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void LoadComments()
        {
            if (_editingTask == null)
            {
                CommentSection.Visibility = Visibility.Collapsed;
                return;
            }

            CommentSection.Visibility = Visibility.Visible;

            using var db = new AppDbContext();
            var comments = db.Comments
                .Include(c => c.User)
                .Where(c => c.TaskID == _editingTask.TaskID)
                .OrderBy(c => c.TgCmt)
                .ToList();

            IcComments.ItemsSource = comments;
        }

        private void BtnSendComment_Click(object sender, RoutedEventArgs e)
        {
            if (_editingTask == null) return;

            string content = TxtNewComment.Text.Trim();
            if (string.IsNullOrEmpty(content)) return;

            using var db = new AppDbContext();
            int currentUserId = _editingTask.AssigneeID
                ?? db.Users.Select(u => u.UserID).FirstOrDefault();

            if (currentUserId == 0)
            {
                MessageBox.Show("Chưa có tài khoản User nào trong database để gửi bình luận!", "Thiếu dữ liệu", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var newComment = new Comment
            {
                TaskID = _editingTask.TaskID,
                UserID = currentUserId,
                Noidung = content,
                TgCmt = DateTime.Now
            };

            db.Comments.Add(newComment);
            db.SaveChanges();

            TxtNewComment.Clear();
            LoadComments();
        }
    }
}