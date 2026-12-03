using System.Linq;
using QuanlyCongviecNhom.Data;
using QuanlyCongviecNhom.Helpers;
using QuanlyCongviecNhom.Services;

namespace QuanlyCongviecNhom.ViewModels
{
    public class ProfileViewModel : BaseViewModel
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

        private string _role = string.Empty;
        public string Role
        {
            get => _role;
            set { _role = value; OnPropertyChanged(); }
        }

        private string _statusMessage = string.Empty;
        public string StatusMessage
        {
            get => _statusMessage;
            set { _statusMessage = value; OnPropertyChanged(); }
        }

        public ProfileViewModel()
        {
            // Nạp thông tin từ UserSession hiện tại lên form
            var current = UserSession.CurrentUser;
            if (current != null)
            {
                HoTen = current.HovaTen;
                TenUser = current.TenUser;
                Email = current.Email;
                Role = current.Nhiemvu;
            }
        }

        // 1. Cập nhật thông tin cá nhân (Họ tên, Email)
        public bool UpdateProfile()
        {
            if (UserSession.CurrentUser == null) return false;

            if (string.IsNullOrWhiteSpace(HoTen) || string.IsNullOrWhiteSpace(Email))
            {
                StatusMessage = "Họ tên và Email không được để trống!";
                return false;
            }

            using (var db = new AppDbContext())
            {
                // Kiểm tra trùng Email với tài khoản khác
                bool isEmailUsed = db.Users.Any(u => u.Email == Email.Trim() && u.TenUser != TenUser);
                if (isEmailUsed)
                {
                    StatusMessage = "Email này đã được sử dụng bởi tài khoản khác!";
                    return false;
                }

                var userInDb = db.Users.FirstOrDefault(u => u.TenUser == TenUser);
                if (userInDb != null)
                {
                    userInDb.HovaTen = HoTen.Trim();
                    userInDb.Email = Email.Trim();
                    db.SaveChanges();

                    // Cập nhật lại UserSession dùng chung
                    UserSession.CurrentUser.HovaTen = userInDb.HovaTen;
                    UserSession.CurrentUser.Email = userInDb.Email;
                }
            }

            StatusMessage = string.Empty;
            return true;
        }

        // 2. Đổi mật khẩu (kiểm tra mật khẩu cũ + băm SHA256 mật khẩu mới)
        public bool ChangePassword(string oldPassword, string newPassword, string confirmNewPassword)
        {
            if (UserSession.CurrentUser == null) return false;

            if (string.IsNullOrWhiteSpace(oldPassword) || string.IsNullOrWhiteSpace(newPassword))
            {
                StatusMessage = "Vui lòng nhập đầy đủ mật khẩu cũ và mật khẩu mới!";
                return false;
            }

            if (newPassword.Length < 6)
            {
                StatusMessage = "Mật khẩu mới phải có ít nhất 6 ký tự!";
                return false;
            }

            if (newPassword != confirmNewPassword)
            {
                StatusMessage = "Mật khẩu mới xác nhận không khớp!";
                return false;
            }

            string hashedOld = PasswordHelper.HashPassword(oldPassword);

            using (var db = new AppDbContext())
            {
                var userInDb = db.Users.FirstOrDefault(u => u.TenUser == TenUser);
                if (userInDb == null || userInDb.Password != hashedOld)
                {
                    StatusMessage = "Mật khẩu hiện tại không chính xác!";
                    return false;
                }

                userInDb.Password = PasswordHelper.HashPassword(newPassword);
                db.SaveChanges();

                UserSession.CurrentUser.Password = userInDb.Password;
            }

            StatusMessage = string.Empty;
            return true;
        }
    }
}