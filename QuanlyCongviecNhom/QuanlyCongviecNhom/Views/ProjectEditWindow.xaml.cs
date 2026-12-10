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
using System.Windows.Shapes;

namespace QuanlyCongviecNhom.Views
{
    public partial class ProjectEditWindow : Window
    {
        public ProjectEditWindow()
        {
            InitializeComponent();
        }

        // Cho phép giữ chuột ở phần tiêu đề để kéo di chuyển cửa sổ popup
        private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                this.DragMove();
            }
        }
    }
}
