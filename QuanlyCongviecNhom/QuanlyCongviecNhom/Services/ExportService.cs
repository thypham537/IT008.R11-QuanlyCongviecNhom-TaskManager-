using ClosedXML.Excel;
using Microsoft.Win32;
using QuanlyCongviecNhom.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;

namespace QuanlyCongviecNhom.Services
{
    public static class ExportService
    {
        // 1. XUẤT EXCEL (.xlsx)
        public static void ExportTasksToExcel(string projectName, List<TaskItem> tasks)
        {
            var sfd = new SaveFileDialog
            {
                Filter = "Excel Workbook (*.xlsx)|*.xlsx",
                FileName = $"BaoCao_{SanitizeFileName(projectName)}_{DateTime.Now:yyyyMMdd}.xlsx"
            };

            if (sfd.ShowDialog() != true) return;

            try
            {
                using var workbook = new XLWorkbook();
                var ws = workbook.Worksheets.Add("DanhSachCongViec");

                // Tiêu đề báo cáo
                ws.Cell(1, 1).Value = $"BÁO CÁO TIẾN ĐỘ DỰ ÁN: {projectName.ToUpper()}";
                ws.Range(1, 1, 1, 7).Merge().Style
                    .Font.SetBold().Font.SetFontSize(14)
                    .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

                ws.Cell(2, 1).Value = $"Ngày xuất: {DateTime.Now:dd/MM/yyyy HH:mm}";
                ws.Range(2, 1, 2, 7).Merge().Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

                // Header bảng
                string[] headers = { "STT", "Tên công việc", "Người đảm nhận", "Ưu tiên", "Trạng thái", "Ngày tạo", "Hạn chót" };
                for (int i = 0; i < headers.Length; i++)
                {
                    var cell = ws.Cell(4, i + 1);
                    cell.Value = headers[i];
                    cell.Style.Font.SetBold();
                    cell.Style.Fill.SetBackgroundColor(XLColor.FromHtml("#1E3A8A"));
                    cell.Style.Font.SetFontColor(XLColor.White);
                }

                // Đổ dữ liệu
                int row = 5;
                for (int i = 0; i < tasks.Count; i++)
                {
                    var t = tasks[i];
                    ws.Cell(row, 1).Value = i + 1;
                    ws.Cell(row, 2).Value = t.Tieude;
                    ws.Cell(row, 3).Value = t.Assignee?.HovaTen ?? "Chưa giao";
                    ws.Cell(row, 4).Value = t.STTUutien;
                    ws.Cell(row, 5).Value = t.Trangthai;
                    ws.Cell(row, 6).Value = t.Tgtaotask?.ToString("dd/MM/yyyy");
                    ws.Cell(row, 7).Value = t.Hanchot?.ToString("dd/MM/yyyy") ?? "--/--/----";
                    row++;
                }

                ws.Columns().AdjustToContents();
                workbook.SaveAs(sfd.FileName);

                MessageBox.Show("Xuất báo cáo Excel thành công!", "Hoàn tất", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi xuất Excel: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // 2. XUẤT PDF (.pdf)
        public static void ExportTasksToPdf(string projectName, List<TaskItem> tasks)
        {
            var sfd = new SaveFileDialog
            {
                Filter = "PDF Document (*.pdf)|*.pdf",
                FileName = $"BaoCao_{SanitizeFileName(projectName)}_{DateTime.Now:yyyyMMdd}.pdf"
            };

            if (sfd.ShowDialog() != true) return;

            try
            {
                QuestPDF.Settings.License = LicenseType.Community;
                QuestPDF.Settings.UseSystemFonts = true;

                Document.Create(container =>
                {
                    container.Page(page =>
                    {
                        page.Size(PageSizes.A4.Landscape());
                        page.Margin(1.5f, Unit.Centimetre);
                        page.DefaultTextStyle(x => x.FontSize(10).FontFamily("Arial"));

                        page.Header().Column(col =>
                        {
                            col.Item().Text($"BÁO CÁO TIẾN ĐỘ DỰ ÁN: {projectName}").FontSize(16).Bold().FontColor("#1E3A8A");
                            col.Item().Text($"Ngày xuất: {DateTime.Now:dd/MM/yyyy HH:mm} | Tổng số công việc: {tasks.Count}").FontSize(10).FontColor(Colors.Grey.Darken2);
                            col.Item().PaddingVertical(8).LineHorizontal(1).LineColor(Colors.Grey.Lighten2);
                        });

                        page.Content().Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.ConstantColumn(35);  // STT
                                columns.RelativeColumn(3);   // Tên công việc
                                columns.RelativeColumn(2);   // Người làm
                                columns.RelativeColumn(1.2f);// Ưu tiên
                                columns.RelativeColumn(1.3f);// Trạng thái
                                columns.RelativeColumn(1.2f);// Hạn chót
                            });

                            table.Header(header =>
                            {
                                header.Cell().Background("#1E3A8A").Padding(5).Text("STT").FontColor(Colors.White).Bold();
                                header.Cell().Background("#1E3A8A").Padding(5).Text("Tên công việc").FontColor(Colors.White).Bold();
                                header.Cell().Background("#1E3A8A").Padding(5).Text("Người đảm nhận").FontColor(Colors.White).Bold();
                                header.Cell().Background("#1E3A8A").Padding(5).Text("Ưu tiên").FontColor(Colors.White).Bold();
                                header.Cell().Background("#1E3A8A").Padding(5).Text("Trạng thái").FontColor(Colors.White).Bold();
                                header.Cell().Background("#1E3A8A").Padding(5).Text("Hạn chót").FontColor(Colors.White).Bold();
                            });

                            for (int i = 0; i < tasks.Count; i++)
                            {
                                var t = tasks[i];
                                string bg = i % 2 == 0 ? "#FFFFFF" : "#F8FAFC";
                                table.Cell().Background(bg).Padding(5).Text((i + 1).ToString());
                                table.Cell().Background(bg).Padding(5).Text(t.Tieude);
                                table.Cell().Background(bg).Padding(5).Text(t.Assignee?.HovaTen ?? "Chưa giao");
                                table.Cell().Background(bg).Padding(5).Text(t.STTUutien);
                                table.Cell().Background(bg).Padding(5).Text(t.Trangthai);
                                table.Cell().Background(bg).Padding(5).Text(t.Hanchot?.ToString("dd/MM/yyyy") ?? "--/--");
                            }
                        });

                        page.Footer().AlignCenter().Text(x =>
                        {
                            x.Span("Trang ");
                            x.CurrentPageNumber();
                            x.Span(" / ");
                            x.TotalPages();
                        });
                    });
                }).GeneratePdf(sfd.FileName);

                MessageBox.Show("Xuất báo cáo PDF thành công!", "Hoàn tất", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi xuất PDF: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private static string SanitizeFileName(string name)
        {
            foreach (var c in Path.GetInvalidFileNameChars())
                name = name.Replace(c, '_');
            return name;
        }
    }
}
