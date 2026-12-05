using System;
using System.Collections.Generic;
using System.Text;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace QuanlyCongviecNhom.Services
{
    public class ActivityLogEntry
    {
        public int ProjectID { get; set; }
        public string ActorName { get; set; } = string.Empty;
        public string ActionDescription { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public string TimeDisplay => CreatedAt.ToString("HH:mm - dd/MM/yyyy");
    }

    public static class ActivityLogService
    {
        private static readonly string LogFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Flowdesk", "Logs");

        public static void WriteLog(int projectId, string actionDescription)
        {
            Directory.CreateDirectory(LogFolder);
            string actor = UserSession.CurrentUser?.HovaTen ?? "Hệ thống";
            var logs = GetLogs(projectId);
            logs.Insert(0, new ActivityLogEntry
            {
                ProjectID = projectId,
                ActorName = actor,
                ActionDescription = actionDescription,
                CreatedAt = DateTime.Now
            });

            string path = Path.Combine(LogFolder, $"project_{projectId}.json");
            File.WriteAllText(path, JsonSerializer.Serialize(logs));
        }

        public static List<ActivityLogEntry> GetLogs(int projectId)
        {
            string path = Path.Combine(LogFolder, $"project_{projectId}.json");
            if (!File.Exists(path)) return new List<ActivityLogEntry>();
            return JsonSerializer.Deserialize<List<ActivityLogEntry>>(File.ReadAllText(path))
                   ?? new List<ActivityLogEntry>();
        }
    }
}
