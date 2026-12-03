using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using QuanlyCongviecNhom.ViewModels;
using QuanlyCongviecNhom.Models;
namespace QuanlyCongviecNhom.Views
{
    public partial class KanbanView : UserControl
    {
        public KanbanView()
        {
            InitializeComponent();
        }
        
        private void CboRowStatus_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Chỉ lưu khi người dùng chủ động click đổi giá trị (tránh kích hoạt lúc mới load danh sách)
            if (sender is ComboBox combo && combo.IsDropDownOpen && combo.DataContext is TaskItem task)
            {
                if (DataContext is TaskBoardViewModel vm)
                {
                    vm.UpdateTaskStatus(task);
                }
            }
        }
    }
}
