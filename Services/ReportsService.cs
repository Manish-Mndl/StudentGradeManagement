
using Microsoft.EntityFrameworkCore;
using StudentGradeManagement.Data;
using StudentGradeManagement.Models;

namespace StudentGradeManagement.Services;

public class ReportsService
{
    private readonly ApplicationDbContext _context;
    private readonly GradeCalculationService _gradeService;

    public ReportsService(
        ApplicationDbContext context,
        GradeCalculationService gradeService)
    {
        _context = context;
        _gradeService = gradeService;
    }

    // Individual student report.
    public async Task<AcademicReport> GetStudentReportAsync(
        int studentId,
        int? semesterId = null)
    {
        var student = await _context.Students
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.StudentId == studentId);

        if (student == null)
            throw new InvalidOperationException("Student not found.");

        var results = await _gradeService.GetStudentResultsAsync(studentId);

        if (semesterId.HasValue)
        {
            var semester = await _context.Semesters
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.SemesterId == semesterId.Value);

            if (semester == null)
                throw new InvalidOperationException("Semester not found.");

            results = results
                .Where(r =>
                    r.SemesterName == semester.SemesterName &&
                    r.AcademicYear == semester.AcademicYear)
                .ToList();
        }

        var gpa = await _gradeService.GetGpaAsync(
            studentId,
            semesterId);

        return new AcademicReport
        {
            Title = "Individual Student Academic Report",
            Subtitle = $"{student.StudentNumber} - {student.FullName}",
            Results = results,
            GpaSummary = gpa
        };
    }

    // Subject report across all students.
    public async Task<AcademicReport> GetSubjectReportAsync(
        int subjectId)
    {
        var subject = await _context.Subjects
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.SubjectId == subjectId);

        if (subject == null)
            throw new InvalidOperationException("Subject not found.");

        var results = await GetAllStudentResultsAsync();

        results = results
            .Where(r => r.SubjectCode == subject.SubjectCode)
            .OrderBy(r => r.StudentName)
            .ToList();

        return new AcademicReport
        {
            Title = "Subject Performance Report",
            Subtitle = $"{subject.SubjectCode} - {subject.SubjectName}",
            Results = results
        };
    }

    // Semester report across all students.
    public async Task<AcademicReport> GetSemesterReportAsync(
        int semesterId)
    {
        var semester = await _context.Semesters
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.SemesterId == semesterId);

        if (semester == null)
            throw new InvalidOperationException("Semester not found.");

        var results = await GetAllStudentResultsAsync();

        results = results
            .Where(r =>
                r.SemesterName == semester.SemesterName &&
                r.AcademicYear == semester.AcademicYear)
            .OrderBy(r => r.StudentName)
            .ThenBy(r => r.SubjectName)
            .ToList();

        return new AcademicReport
        {
            Title = "Semester Academic Report",
            Subtitle = $"{semester.SemesterName} - {semester.AcademicYear}",
            Results = results
        };
    }

    // Whole-class academic report.
    public async Task<AcademicReport> GetClassReportAsync()
    {
        var results = await GetAllStudentResultsAsync();

        return new AcademicReport
        {
            Title = "Class Academic Performance Report",
            Subtitle = "Overall student academic performance",
            Results = results
                .OrderBy(r => r.StudentName)
                .ThenBy(r => r.SubjectName)
                .ToList()
        };
    }

    // Collect results for all students.
    private async Task<List<SubjectResult>> GetAllStudentResultsAsync()
    {
        var students = await _gradeService.GetStudentsAsync();

        var allResults = new List<SubjectResult>();

        foreach (var student in students)
        {
            var studentResults =
                await _gradeService.GetStudentResultsAsync(student.StudentId);

            allResults.AddRange(studentResults);
        }

        return allResults;
    }
}
