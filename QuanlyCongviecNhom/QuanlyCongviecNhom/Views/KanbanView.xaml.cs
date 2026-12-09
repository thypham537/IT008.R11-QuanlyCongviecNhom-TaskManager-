using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using QuanlyCongviecNhom.Models;
using QuanlyCongviecNhom.ViewModels;

namespace QuanlyCongviecNhom.Views
{
    public partial class KanbanView : UserControl
    {
        private Point _dragStartPoint;
        private TaskItem? _draggedTask;

        public KanbanView()
        {
            InitializeComponent();
            this.DataContext = new ViewModels.BaseViewModel();
        }

        private void CboRowStatus_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
<<<<<<< HEAD
            if (sender is ComboBox combo && combo.IsDropDownOpen && combo.DataContext is TaskItem task)
            {
                if (DataContext is TaskBoardViewModel vm)
                {
                    vm.UpdateTaskStatus(task);
                }
            }
        }

        // Bắt đầu ghi nhận điểm nhấn chuột trên thẻ Task
        private void TaskCard_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            // Bỏ qua nếu người dùng đang bấm vào nút Sửa/Xóa hoặc ComboBox đổi trạng thái
            if (IsInteractiveControl(e.OriginalSource as DependencyObject))
            {
                _draggedTask = null;
                return;
            }

            if (sender is FrameworkElement element && element.DataContext is TaskItem task)
            {
                _dragStartPoint = e.GetPosition(null);
                _draggedTask = task;
            }
        }

        // Chỉ kích hoạt kéo thả khi chuột di chuyển vượt ngưỡng tối thiểu của Windows
        private void TaskCard_PreviewMouseMove(object sender, MouseEventArgs e)
        {
            if (e.LeftButton != MouseButtonState.Pressed || _draggedTask == null)
                return;

            Point currentPos = e.GetPosition(null);
            Vector diff = _dragStartPoint - currentPos;

            if (Math.Abs(diff.X) > SystemParameters.MinimumHorizontalDragDistance ||
                Math.Abs(diff.Y) > SystemParameters.MinimumVerticalDragDistance)
            {
                if (sender is DependencyObject dragSource)
                {
                    var taskToMove = _draggedTask;
                    _draggedTask = null;

                    DataObject dragData = new DataObject(typeof(TaskItem), taskToMove);
                    DragDrop.DoDragDrop(dragSource, dragData, DragDropEffects.Move);
                }
            }
        }

        private void TaskCard_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            _draggedTask = null;
        }

        // Cho phép thả vào cột trạng thái
        private void KanbanColumn_DragOver(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(typeof(TaskItem)))
            {
                e.Effects = DragDropEffects.Move;
            }
            else
            {
                e.Effects = DragDropEffects.None;
            }
            e.Handled = true;
        }

        // Xử lý khi thả thẻ Task vào cột đích
        private void KanbanColumn_Drop(object sender, DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(typeof(TaskItem)))
                return;

            if (e.Data.GetData(typeof(TaskItem)) is TaskItem droppedTask &&
                sender is FrameworkElement column &&
                column.Tag is string targetStatus)
            {
                if (DataContext is TaskBoardViewModel vm)
                {
                    vm.MoveTaskToStatus(droppedTask, targetStatus);
                }
            }

            e.Handled = true;
        }

        // Kiểm tra xem phần tử được click có phải là nút bấm/control tương tác hay không
        private static bool IsInteractiveControl(DependencyObject? source)
        {
            while (source != null)
            {
                if (source is ButtonBase || source is ComboBox || source is TextBox)
                    return true;

                source = VisualTreeHelper.GetParent(source);
            }
            return false;
=======
            if (!Services.UserSession.IsLeader) return;
            var taskDetail = new TaskDetailWindow();
            taskDetail.ShowDialog();
>>>>>>> origin/dev-a
        }
    }
}