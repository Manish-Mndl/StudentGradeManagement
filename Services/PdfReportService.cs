
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using StudentGradeManagement.Models;

using QColors = QuestPDF.Helpers.Colors;
using QContainer = QuestPDF.Infrastructure.IContainer;

namespace StudentGradeManagement.Services;

public class PdfReportService
{
    public byte[] GeneratePdf(AcademicReport report)
    {
        ArgumentNullException.ThrowIfNull(report);

        QuestPDF.Settings.License = LicenseType.Community;

        return Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(25);
                page.DefaultTextStyle(style => style.FontSize(9));

                page.Header().Column(column =>
                {
                    column.Item()
                        .Text("STUDENT GRADE MANAGEMENT SYSTEM")
                        .FontSize(18)
                        .Bold()
                        .FontColor(QColors.Blue.Darken2);

                    column.Item()
                        .PaddingTop(8)
                        .Text(report.Title)
                        .FontSize(15)
                        .Bold();

                    column.Item().Text(report.Subtitle);

                    column.Item()
                        .PaddingTop(5)
                        .Text($"Generated: {report.GeneratedAt:dd MMMM yyyy HH:mm}")
                        .FontSize(8);
                });

                page.Content().PaddingVertical(15).Column(column =>
                {
                    column.Item().Row(row =>
                    {
                        row.RelativeItem().Text($"Students: {report.TotalStudents}").Bold();
                        row.RelativeItem().Text($"Completed: {report.CompletedSubjects}").Bold();
                        row.RelativeItem().Text($"Pending: {report.PendingSubjects}").Bold();
                        row.RelativeItem().Text($"Average: {report.ClassAverage:F2}%").Bold();
                        row.RelativeItem().Text($"Pass: {report.PassCount}").Bold();
                        row.RelativeItem().Text($"Fail: {report.FailCount}").Bold();
                    });

                    if (report.GpaSummary != null)
                    {
                        column.Item().PaddingTop(12).Text(
                            $"GPA: {report.GpaSummary.GPA:F2} | " +
                            $"CGPA: {report.GpaSummary.CGPA:F2} | " +
                            $"Credits: {report.GpaSummary.TotalCredits}")
                            .Bold();
                    }

                    if (report.Results.Count == 0)
                    {
                        column.Item().PaddingTop(15)
                            .Text("No academic records found.");
                    }
                    else
                    {
                        column.Item().PaddingTop(15).Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn(1.2f);
                                columns.RelativeColumn(1.8f);
                                columns.RelativeColumn(1.2f);
                                columns.RelativeColumn(1.8f);
                                columns.RelativeColumn(1.5f);
                                columns.RelativeColumn(1);
                                columns.RelativeColumn(1);
                                columns.RelativeColumn(1);
                            });

                            table.Header(header =>
                            {
                                header.Cell()
                                    .Background(QColors.Blue.Darken2)
                                    .Padding(5)
                                    .Text("Student ID")
                                    .Bold().FontColor(QColors.White);

                                header.Cell()
                                    .Background(QColors.Blue.Darken2)
                                    .Padding(5)
                                    .Text("Student Name")
                                    .Bold().FontColor(QColors.White);

                                header.Cell()
                                    .Background(QColors.Blue.Darken2)
                                    .Padding(5)
                                    .Text("Subject Code")
                                    .Bold().FontColor(QColors.White);

                                header.Cell()
                                    .Background(QColors.Blue.Darken2)
                                    .Padding(5)
                                    .Text("Subject")
                                    .Bold().FontColor(QColors.White);

                                header.Cell()
                                    .Background(QColors.Blue.Darken2)
                                    .Padding(5)
                                    .Text("Semester")
                                    .Bold().FontColor(QColors.White);

                                header.Cell()
                                    .Background(QColors.Blue.Darken2)
                                    .Padding(5)
                                    .Text("Percentage")
                                    .Bold().FontColor(QColors.White);

                                header.Cell()
                                    .Background(QColors.Blue.Darken2)
                                    .Padding(5)
                                    .Text("Grade")
                                    .Bold().FontColor(QColors.White);

                                header.Cell()
                                    .Background(QColors.Blue.Darken2)
                                    .Padding(5)
                                    .Text("Status")
                                    .Bold().FontColor(QColors.White);
                            });

                            foreach (var result in report.Results)
                            {
                                table.Cell().BorderBottom(0.5f)
                                    .BorderColor(QColors.Grey.Lighten2)
                                    .Padding(5).Text(result.StudentNumber);

                                table.Cell().BorderBottom(0.5f)
                                    .BorderColor(QColors.Grey.Lighten2)
                                    .Padding(5).Text(result.StudentName);

                                table.Cell().BorderBottom(0.5f)
                                    .BorderColor(QColors.Grey.Lighten2)
                                    .Padding(5).Text(result.SubjectCode);

                                table.Cell().BorderBottom(0.5f)
                                    .BorderColor(QColors.Grey.Lighten2)
                                    .Padding(5).Text(result.SubjectName);

                                table.Cell().BorderBottom(0.5f)
                                    .BorderColor(QColors.Grey.Lighten2)
                                    .Padding(5).Text(
                                        $"{result.SemesterName} {result.AcademicYear}");

                                table.Cell().BorderBottom(0.5f)
                                    .BorderColor(QColors.Grey.Lighten2)
                                    .Padding(5).Text(
                                        result.IsComplete
                                            ? $"{result.FinalPercentage:F2}%"
                                            : "Pending");

                                table.Cell().BorderBottom(0.5f)
                                    .BorderColor(QColors.Grey.Lighten2)
                                    .Padding(5).Text(result.Grade);

                                table.Cell().BorderBottom(0.5f)
                                    .BorderColor(QColors.Grey.Lighten2)
                                    .Padding(5).Text(result.Status);
                            }
                        });
                    }
                });

                page.Footer().AlignCenter().Text(text =>
                {
                    text.Span("Student Grade Management System | Page ");
                    text.CurrentPageNumber();
                    text.Span(" of ");
                    text.TotalPages();
                });
            });
        }).GeneratePdf();
    }
}

