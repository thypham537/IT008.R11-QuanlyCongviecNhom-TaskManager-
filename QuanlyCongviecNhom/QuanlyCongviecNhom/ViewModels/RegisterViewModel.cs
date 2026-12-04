using System;
using System.Linq;
using System.Windows;
using QuanlyCongviecNhom.Data;
using QuanlyCongviecNhom.Helpers;
using QuanlyCongviecNhom.Models;

namespace QuanlyCongviecNhom.ViewModels
{
    public class RegisterViewModel : BaseViewModel
    {
        private string _hoTen = string.Empty;
        public string HoTen
        {
            get => _hoTen;
            set { _hoTen = value; OnPropertyChanged(); }
        }

        private string _tenUser = string.Empty;
        public string TenUser
        {
            get => _tenUser;
            set { _tenUser = value; OnPropertyChanged(); }
        }

        private string _email = string.Empty;
        public string Email
        {
            get => _email;
            set { _email = value; OnPropertyChanged(); }
        }

        private string _errorMessage = string.Empty;
        public string ErrorMessage
        {
            get => _errorMessage;
            set { _errorMessage = value; OnPropertyChanged(); }
        }

        public bool Register(string password, string confirmPassword)
        {
            // 1. Kiểm tra dữ liệu trống
            if (string.IsNullOrWhiteSpace(HoTen) || string.IsNullOrWhiteSpace(TenUser) ||
                string.IsNullOrWhiteSpace(Email) || string.IsNullOrWhiteSpace(password))
            {
                ErrorMessage = "Vui lòng nhập đầy đủ tất cả thông tin!";
                return false;
            }

            // 2. Kiểm tra độ dài và xác nhận mật khẩu
            if (password.Length < 6)
            {
                ErrorMessage = "Mật khẩu phải có ít nhất 6 ký tự!";
                return false;
            }

            if (password != confirmPassword)
            {
                ErrorMessage = "Mật khẩu xác nhận không khớp!";
                return false;
            }

            using (var db = new AppDbContext())
            {
                // 3. Kiểm tra trùng Tên đăng nhập hoặc Email trong SQL Server
                bool isExist = db.Users.Any(u => u.TenUser == TenUser.Trim() || u.Email == Email.Trim());
                if (isExist)
                {
                    ErrorMessage = "Tên đăng nhập hoặc Email này đã được sử dụng!";
                    return false;
                }

                // 4. Tạo User mới với mật khẩu đã băm SHA256
                var newUser = new User
                {
                    HovaTen = HoTen.Trim(), // Lưu ý: Kiểm tra lại tên cột Họ tên trong file User.cs nếu báo lỗi đỏ ở dòng này
                    TenUser = TenUser.Trim(),
                    Email = Email.Trim(),
                    Password = PasswordHelper.HashPassword(password),
                    Nhiemvu = "Member" // Mặc định tài khoản mới đăng ký là Thành viên
                };

                db.Users.Add(newUser);
                db.SaveChanges();
                return true;
            }
        }
    }
}