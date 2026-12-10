using System;
using System.Collections.Generic;
using System.Text;
using QuanlyCongviecNhom.Models;

// Tính toán sẵn các thông số hiển thị cho UI (số task, % tiến độ, danh sách avatar, trạng thái 

namespace QuanlyCongviecNhom.ViewModels
{
    public class ProjectItemViewModel : BaseViewModel
    {
        public Project Model { get; }

        public int ProjectID => Model.ProjectID;
        public string IndexString => ProjectID.ToString("D2");
        public string TenProject => Model.TenProject;
        public string Mota => Model.Mota ?? string.Empty;
        public DateTime Ngaybatdau => Model.Ngaybatdau;
        public DateTime? Ngayketthuc => Model.Ngayketthuc;
        public string DeadlineText => Model.Ngayketthuc?.ToString("dd/MM/yyyy") ?? "Chưa đặt hạn";

        public int TaskCount { get; set; }
        public int CompletedTaskCount { get; set; }
        public int ProgressPercent => TaskCount == 0 ? 0 : (int)Math.Round((double)CompletedTaskCount * 100 / TaskCount);

        // Nếu có task và hoàn thành 100% -> "Hoàn thành", ngược lại -> "Đang chạy"
        public string Status => (TaskCount > 0 && ProgressPercent == 100) ? "Hoàn thành" : "Đang chạy";

        public List<string> MemberAvatars { get; set; } = new();

        public ProjectItemViewModel(Project model)
        {
            Model = model;
        }
    }
}