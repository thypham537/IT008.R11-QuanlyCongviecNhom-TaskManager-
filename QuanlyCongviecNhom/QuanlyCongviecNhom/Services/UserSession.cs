using QuanlyCongviecNhom.Models;

namespace QuanlyCongviecNhom.Services
{
    public static class UserSession
    {
        public static User? CurrentUser { get; set; }

        public static bool IsLoggedIn => CurrentUser != null;
        public static bool IsLeader
        {
            get
            {
                var role = CurrentUser?.Nhiemvu?.Trim();
                return string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(role, "Leader", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(role, "Trưởng nhóm", StringComparison.OrdinalIgnoreCase);
            }
        }

        public static bool IsMember => !IsLeader;
        public static void Clear()
        {
            CurrentUser = null;
        }
    }
}