using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using Microsoft.EntityFrameworkCore;
using QuanlyCongviecNhom.Data;
using QuanlyCongviecNhom.Services;
using SkiaSharp;
using System.Linq;

namespace QuanlyCongviecNhom.ViewModels
{
    public class DashboardViewModel : BaseViewModel
    {
        private ISeries[] _series = System.Array.Empty<ISeries>();
        public ISeries[] Series
        {
            get => _series;
            set => SetProperty(ref _series, value);
        }

        private ISeries[] _pieSeries = System.Array.Empty<ISeries>();
        public ISeries[] PieSeries
        {
            get => _pieSeries;
            set => SetProperty(ref _pieSeries, value);
        }

        private Axis[] _xAxes = System.Array.Empty<Axis>();
        public Axis[] XAxes
        {
            get => _xAxes;
            set => SetProperty(ref _xAxes, value);
        }

        private Axis[] _yAxes = System.Array.Empty<Axis>();
        public Axis[] YAxes
        {
            get => _yAxes;
            set => SetProperty(ref _yAxes, value);
        }

        private SolidColorPaint _legendTextPaint = new SolidColorPaint(SKColor.Parse("#334155"));
        public SolidColorPaint LegendTextPaint
        {
            get => _legendTextPaint;
            set => SetProperty(ref _legendTextPaint, value);
        }

        public DashboardViewModel()
        {
            LoadChartData();
        }

        public void LoadChartData()
        {
            bool isDark = ThemeService.IsDarkMode;

            // Màu chữ & đường kẻ tự động theo Light / Dark Mode
            var primaryTextColor = isDark ? SKColor.Parse("#E2E8F0") : SKColor.Parse("#334155");
            var secondaryTextColor = isDark ? SKColor.Parse("#94A3B8") : SKColor.Parse("#64748B");
            var separatorColor = isDark ? SKColor.Parse("#334155") : SKColor.Parse("#E2E8F0");

            LegendTextPaint = new SolidColorPaint(primaryTextColor);

            using var db = new AppDbContext();

            var tasks = db.TaskItems
                .AsNoTracking()
                .Include(t => t.Assignee)
                .ToList();

            // 1. Biểu đồ cột: Số task theo thành viên
            var grouped = tasks
                .GroupBy(t => t.Assignee?.HovaTen ?? "Chưa giao")
                .Select(g => new
                {
                    MemberName = g.Key,
                    TaskCount = g.Count()
                })
                .OrderByDescending(x => x.TaskCount)
                .ToList();

            var labels = grouped.Select(x => x.MemberName).ToArray();
            var values = grouped.Select(x => x.TaskCount).ToArray();

            Series = new ISeries[]
            {
                new ColumnSeries<int>
                {
                    Name = "Số task",
                    Values = values,
                    Fill = new SolidColorPaint(SKColor.Parse("#2563EB")),
                    MaxBarWidth = 48,
                    Rx = 6,
                    Ry = 6
                }
            };

            XAxes = new Axis[]
            {
                new Axis
                {
                    Labels = labels,
                    LabelsPaint = new SolidColorPaint(primaryTextColor),
                    TextSize = 13,
                    SeparatorsPaint = null
                }
            };

            YAxes = new Axis[]
            {
                new Axis
                {
                    Name = "Số lượng công việc",
                    NamePaint = new SolidColorPaint(secondaryTextColor),
                    LabelsPaint = new SolidColorPaint(secondaryTextColor),
                    MinLimit = 0,
                    MinStep = 1,
                    SeparatorsPaint = new SolidColorPaint(separatorColor)
                }
            };

            // 2. Biểu đồ tròn: Tiến độ dự án (Todo / Doing / Done)
            int todoCount = tasks.Count(t => t.Trangthai == "Cần làm");
            int doingCount = tasks.Count(t => t.Trangthai == "Đang làm");
            int doneCount = tasks.Count(t => t.Trangthai == "Hoàn thành");

            PieSeries = new ISeries[]
            {
                new PieSeries<int>
                {
                    Name = "Cần làm",
                    Values = new[] { todoCount },
                    Fill = new SolidColorPaint(SKColor.Parse("#64748B")),
                    DataLabelsSize = 13,
                    DataLabelsPaint = new SolidColorPaint(SKColors.White),
                    DataLabelsPosition = LiveChartsCore.Measure.PolarLabelsPosition.Middle,
                    DataLabelsFormatter = point => point.Coordinate.PrimaryValue > 0 ? $"{point.Coordinate.PrimaryValue}" : ""
                },
                new PieSeries<int>
                {
                    Name = "Đang làm",
                    Values = new[] { doingCount },
                    Fill = new SolidColorPaint(SKColor.Parse("#2563EB")),
                    DataLabelsSize = 13,
                    DataLabelsPaint = new SolidColorPaint(SKColors.White),
                    DataLabelsPosition = LiveChartsCore.Measure.PolarLabelsPosition.Middle,
                    DataLabelsFormatter = point => point.Coordinate.PrimaryValue > 0 ? $"{point.Coordinate.PrimaryValue}" : ""
                },
                new PieSeries<int>
                {
                    Name = "Hoàn thành",
                    Values = new[] { doneCount },
                    Fill = new SolidColorPaint(SKColor.Parse("#16A34A")),
                    DataLabelsSize = 13,
                    DataLabelsPaint = new SolidColorPaint(SKColors.White),
                    DataLabelsPosition = LiveChartsCore.Measure.PolarLabelsPosition.Middle,
                    DataLabelsFormatter = point => point.Coordinate.PrimaryValue > 0 ? $"{point.Coordinate.PrimaryValue}" : ""
                }
            };
        }
    }
}