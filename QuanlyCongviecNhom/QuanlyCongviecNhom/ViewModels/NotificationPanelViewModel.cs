using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Input;
using System.Windows.Threading;
using QuanlyCongviecNhom.Helpers;
using QuanlyCongviecNhom.Services;

namespace QuanlyCongviecNhom.ViewModels
{
    public class NotificationDisplayItem
    {
        public int NotificationID { get; set; }
        public string Message { get; set; } = string.Empty;
        public bool IsUnread { get; set; }
        public string CreatedTimeText { get; set; } = string.Empty;
    }

    public class NotificationPanelViewModel : BaseViewModel
    {
        private readonly DispatcherTimer _timer;
        private readonly DispatcherTimer _toastHideTimer;

        public ObservableCollection<NotificationDisplayItem> Notifications { get; } = new();

        private bool _isPopupOpen;
        public bool IsPopupOpen
        {
            get => _isPopupOpen;
            set => SetProperty(ref _isPopupOpen, value);
        }

        private int _unreadCount;
        public int UnreadCount
        {
            get => _unreadCount;
            set
            {
                if (SetProperty(ref _unreadCount, value))
                    OnPropertyChanged(nameof(HasUnread));
            }
        }

        public bool HasUnread => UnreadCount > 0;
        public bool IsEmpty => Notifications.Count == 0;

        private string _toastMessage = string.Empty;
        public string ToastMessage
        {
            get => _toastMessage;
            set => SetProperty(ref _toastMessage, value);
        }

        private bool _isToastVisible;
        public bool IsToastVisible
        {
            get => _isToastVisible;
            set => SetProperty(ref _isToastVisible, value);
        }

        public ICommand TogglePopupCommand { get; }
        public ICommand MarkAsReadCommand { get; }
        public ICommand MarkAllAsReadCommand { get; }
        public ICommand RefreshCommand { get; }
        public ICommand CloseToastCommand { get; }

        public NotificationPanelViewModel()
        {
            TogglePopupCommand = new RelayCommand(_ => IsPopupOpen = !IsPopupOpen);
            MarkAsReadCommand = new RelayCommand(p =>
            {
                if (p is NotificationDisplayItem item)
                {
                    DeadlineNotificationService.MarkAsRead(item.NotificationID);
                    ReloadList();
                }
            });
            MarkAllAsReadCommand = new RelayCommand(_ =>
            {
                int uid = UserSession.CurrentUser?.UserID ?? 0;
                DeadlineNotificationService.MarkAllAsRead(uid);
                ReloadList();
            });
            RefreshCommand = new RelayCommand(_ => CheckNow());
            CloseToastCommand = new RelayCommand(_ => IsToastVisible = false);

            _timer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMinutes(1)
            };
            _timer.Tick += (_, _) => CheckNow();

            _toastHideTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(6)
            };
            _toastHideTimer.Tick += (_, _) =>
            {
                IsToastVisible = false;
                _toastHideTimer.Stop();
            };
        }

        public void Start()
        {
            CheckNow();
            _timer.Start();
        }

        public void Stop()
        {
            _timer.Stop();
            _toastHideTimer.Stop();
        }

        public void CheckNow()
        {
            int uid = UserSession.CurrentUser?.UserID ?? 0;
            if (uid <= 0) return;

            try
            {
                var created = DeadlineNotificationService.CheckAndCreateNotifications(uid);
                ReloadList();

                if (created.Count > 0)
                {
                    ToastMessage = created.Count == 1
                        ? CleanPrefix(created[0].Thongbao)
                        : $"Bạn có {created.Count} công việc sắp đến hạn / quá hạn!";
                    IsToastVisible = true;
                    _toastHideTimer.Stop();
                    _toastHideTimer.Start();
                }
            }
            catch
            {
                // Bỏ qua nếu DB tạm thời chưa sẵn sàng
            }
        }

        private void ReloadList()
        {
            int uid = UserSession.CurrentUser?.UserID ?? 0;
            Notifications.Clear();

            var items = DeadlineNotificationService.GetUserNotifications(uid);
            foreach (var item in items)
            {
                Notifications.Add(new NotificationDisplayItem
                {
                    NotificationID = item.NotificationID,
                    Message = CleanPrefix(item.Thongbao),
                    IsUnread = !item.Trangthaidoc,
                    CreatedTimeText = item.TgNote?.ToString("HH:mm dd/MM/yyyy") ?? string.Empty
                });
            }

            UnreadCount = items.Count(x => !x.Trangthaidoc);
            OnPropertyChanged(nameof(IsEmpty));
        }

        private static string CleanPrefix(string text)
        {
            // Loại bỏ tiền tố [#Task...-SDH] / [#Task...-QH] nếu còn dữ liệu cũ trong DB
            return Regex.Replace(text ?? string.Empty, @"^\[#Task\d+-(SDH|QH)\]\s*", string.Empty);
        }
    }
}