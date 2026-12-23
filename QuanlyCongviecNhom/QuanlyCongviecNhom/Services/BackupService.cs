using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Win32;
using QuanlyCongviecNhom.Data;
using System;
using System.Windows;

namespace QuanlyCongviecNhom.Services
{
    public static class BackupService
    {
        private const string DbName = "TaskManagerDB";

        private static string GetMasterConnectionString()
        {
            using var db = new AppDbContext();
            var builder = new SqlConnectionStringBuilder(db.Database.GetConnectionString())
            {
                InitialCatalog = "master"
            };
            return builder.ConnectionString;
        }

        // 1. SAO LƯU DATABASE RA FILE .BAK
        public static void BackupDatabase()
        {
            var sfd = new SaveFileDialog
            {
                Filter = "SQL Backup (*.bak)|*.bak",
                FileName = $"{DbName}_Backup_{DateTime.Now:yyyyMMdd_HHmm}.bak"
            };

            if (sfd.ShowDialog() != true) return;

            try
            {
                using var conn = new SqlConnection(GetMasterConnectionString());
                conn.Open();

                string sql = $"BACKUP DATABASE [{DbName}] TO DISK = @path WITH FORMAT, INIT;";
                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@path", sfd.FileName);
                cmd.ExecuteNonQuery();

                MessageBox.Show($"Sao lưu dữ liệu thành công!\nFile: {sfd.FileName}", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi sao lưu: {ex.Message}\n\nLưu ý: Hãy chọn thư mục mà SQL Server có quyền ghi (ví dụ D:\\Backup\\ thay vì ổ C:\\).", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // 2. PHỤC HỒI DATABASE TỪ FILE .BAK
        public static void RestoreDatabase()
        {
            var ofd = new OpenFileDialog
            {
                Filter = "SQL Backup (*.bak)|*.bak"
            };

            if (ofd.ShowDialog() != true) return;

            var confirm = MessageBox.Show(
                "Phục hồi dữ liệu sẽ ghi đè toàn bộ dữ liệu hiện tại bằng bản sao lưu.\nBạn có chắc chắn muốn tiếp tục?",
                "Cảnh báo phục hồi", MessageBoxButton.YesNo, MessageBoxImage.Warning);

            if (confirm != MessageBoxResult.Yes) return;

            try
            {
                using var conn = new SqlConnection(GetMasterConnectionString());
                conn.Open();

                string sql = $@"
                    ALTER DATABASE [{DbName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                    RESTORE DATABASE [{DbName}] FROM DISK = @path WITH REPLACE;
                    ALTER DATABASE [{DbName}] SET MULTI_USER;";

                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@path", ofd.FileName);
                cmd.ExecuteNonQuery();

                MessageBox.Show("Phục hồi dữ liệu thành công! Vui lòng tải lại trang hoặc đăng nhập lại.", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi phục hồi: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
