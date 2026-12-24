using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using QuanlyCongviecNhom.Data;
using QuanlyCongviecNhom.Models;

namespace QuanlyCongviecNhom.Services
{
    public static class DeadlineNotificationService
    {
        /// <summary>
        /// Quét các task sắp đến hạn (trong 24h tới) của user hiện tại và ghi vào bảng Notifications nếu chưa có.
        /// Trả về danh sách thông báo vừa được tạo mới trong lượt quét này.
        /// </summary>
        public static List<Notification> CheckAndCreateNotifications(int currentUserId)
        {
            var newlyCreated = new List<Notification>();
            if (currentUserId <= 0) return newlyCreated;

            DateTime now = DateTime.Now;
            DateTime next24h = now.AddHours(24);

            using var db = new AppDbContext();

            var candidateTasks = db.TaskItems
                .Include(t => t.Project)
                .Where(t => t.Trangthai != "Hoàn thành"
                            && t.Hanchot != null
                            && t.Hanchot <= next24h
                            && t.Hanchot >= now.AddHours(-24)
                            && (t.AssigneeID == currentUserId
                                || (t.AssigneeID == null && t.Project != null && t.Project.UserIDdk == currentUserId)))
                .ToList();

            if (candidateTasks.Count == 0) return newlyCreated;

            var existingMessages = db.Notifications
                .Where(n => n.UserID == currentUserId)
                .Select(n => n.Thongbao)
                .ToList();

            foreach (var task in candidateTasks)
            {
                bool isOverdue = task.Hanchot!.Value < now;
                string projectName = task.Project?.TenProject ?? "Dự án";
                string timeText = task.Hanchot.Value.ToString("dd/MM/yyyy HH:mm");

                string content = isOverdue
                    ? $"Công việc \"{task.Tieude}\" (Dự án: {projectName}) đã quá hạn\nHạn chót: {timeText}"
                    : $"Công việc \"{task.Tieude}\" (Dự án: {projectName}) sắp đến hạn\nHạn chót: {timeText}";

                if (content.Length > 500) content = content.Substring(0, 497) + "...";

                // Chống trùng lặp dựa trên đúng nội dung (nếu đổi hạn chót mới sẽ tự nhắc lại)
                if (existingMessages.Any(m => m == content)) continue;

                var noti = new Notification
                {
                    UserID = currentUserId,
                    ProjectID = task.ProjectID,
                    Thongbao = content,
                    Trangthaidoc = false,
                    TgNote = now
                };

                db.Notifications.Add(noti);
                newlyCreated.Add(noti);
                existingMessages.Add(content);
            }

            if (newlyCreated.Count > 0)
            {
                db.SaveChanges();
            }

            return newlyCreated;
        }

        public static List<Notification> GetUserNotifications(int userId)
        {
            if (userId <= 0) return new List<Notification>();

            using var db = new AppDbContext();
            return db.Notifications
                .Where(n => n.UserID == userId)
                .OrderByDescending(n => n.TgNote)
                .Take(30)
                .ToList();
        }

        public static void MarkAsRead(int notificationId)
        {
            using var db = new AppDbContext();
            var item = db.Notifications.FirstOrDefault(n => n.NotificationID == notificationId);
            if (item != null && !item.Trangthaidoc)
            {
                item.Trangthaidoc = true;
                db.SaveChanges();
            }
        }

        public static void MarkAllAsRead(int userId)
        {
            if (userId <= 0) return;

            using var db = new AppDbContext();
            var unread = db.Notifications.Where(n => n.UserID == userId && !n.Trangthaidoc).ToList();
            if (unread.Count == 0) return;

            foreach (var item in unread)
                item.Trangthaidoc = true;

            db.SaveChanges();
        }
    }
}