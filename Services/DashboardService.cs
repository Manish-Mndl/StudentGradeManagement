
using Microsoft.EntityFrameworkCore;
using StudentGradeManagement.Data;
using StudentGradeManagement.Models;

namespace StudentGradeManagement.Services;

public class DashboardService
{
    private readonly ApplicationDbContext _context;
    private readonly GradeCalculationService _gradeService;

    public DashboardService(
        ApplicationDbContext context,
        GradeCalculationService gradeService)
    {
        _context = context;
        _gradeService = gradeService;
    }

    public async Task<DashboardSummary> GetDashboardSummaryAsync()
    {
        var summary = new DashboardSummary
        {
            TotalStudents = await _context.Students.CountAsync(),
            TotalProgrammes = await _context.Programmes.CountAsync(),
            TotalSubjects = await _context.Subjects.CountAsync(),
            TotalSemesters = await _context.Semesters.CountAsync(),
            TotalEnrollments = await _context.Enrollments.CountAsync(),
            TotalAssessments = await _context.Assessments.CountAsync(),
            TotalMarks = await _context.Marks.CountAsync()
        };

        var students = await _gradeService.GetStudentsAsync();

        var allResults = new List<SubjectResult>();

        foreach (var student in students)
        {
            var results = await _gradeService.GetStudentResultsAsync(
                student.StudentId);

            allResults.AddRange(results.Where(r => r.IsComplete));
        }

        summary.CompletedResults = allResults.Count;

        summary.PassCount = allResults.Count(r => r.GradePoint > 0);

        summary.FailCount = allResults.Count(r => r.GradePoint == 0);

        if (allResults.Count > 0)
        {
            summary.ClassAverage = Math.Round(
                allResults.Average(r => r.FinalPercentage), 2);

            summary.PassPercentage = Math.Round(
                (decimal)summary.PassCount / allResults.Count * 100m, 2);

            summary.FailPercentage = Math.Round(
                (decimal)summary.FailCount / allResults.Count * 100m, 2);

            var mostCommon = allResults
                .GroupBy(r => r.Grade)
                .OrderByDescending(g => g.Count())
                .ThenBy(g => g.Key)
                .FirstOrDefault();

            summary.MostCommonGrade = mostCommon?.Key ?? "N/A";

            summary.GradeDistribution = allResults
                .GroupBy(r => r.Grade)
                .Select(g => new GradeDistributionItem
                {
                    Grade = g.Key,
                    Count = g.Count(),
                    Percentage = Math.Round(
                        (decimal)g.Count() / allResults.Count * 100m, 2)
                })
                .OrderByDescending(g => g.Count)
                .ToList();

            summary.SubjectPerformance = allResults
                .GroupBy(r => new { r.SubjectCode, r.SubjectName })
                .Select(g => new SubjectPerformanceItem
                {
                    SubjectCode = g.Key.SubjectCode,
                    SubjectName = g.Key.SubjectName,
                    AveragePercentage = Math.Round(
                        g.Average(r => r.FinalPercentage), 2),
                    PassCount = g.Count(r => r.GradePoint > 0),
                    FailCount = g.Count(r => r.GradePoint == 0)
                })
                .OrderByDescending(s => s.AveragePercentage)
                .ToList();
        }

        return summary;
    }
}
