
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
        int? semesterId = null,
        string? academicYear = null,
        DateTime? startDate = null,
        DateTime? endDate = null)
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

        results = await ApplyFiltersAsync(
            results, academicYear, startDate, endDate);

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
        int subjectId,
        string? academicYear = null,
        DateTime? startDate = null,
        DateTime? endDate = null)
    {
        var subject = await _context.Subjects
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.SubjectId == subjectId);

        if (subject == null)
            throw new InvalidOperationException("Subject not found.");

        var results = await GetAllStudentResultsAsync();

        results = results
            .Where(r => r.SubjectCode == subject.SubjectCode)
            .ToList();

        results = await ApplyFiltersAsync(
            results, academicYear, startDate, endDate);

        return new AcademicReport
        {
            Title = "Subject Performance Report",
            Subtitle = $"{subject.SubjectCode} - {subject.SubjectName}",
            Results = results
                .OrderBy(r => r.StudentName)
                .ToList()
        };
    }

    // Semester report across all students.
    public async Task<AcademicReport> GetSemesterReportAsync(
        int semesterId,
        DateTime? startDate = null,
        DateTime? endDate = null)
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
            .ToList();

        results = await ApplyFiltersAsync(
            results, null, startDate, endDate);

        return new AcademicReport
        {
            Title = "Semester Academic Report",
            Subtitle = $"{semester.SemesterName} - {semester.AcademicYear}",
            Results = results
                .OrderBy(r => r.StudentName)
                .ThenBy(r => r.SubjectName)
                .ToList()
        };
    }

    // Whole-class academic report.
    public async Task<AcademicReport> GetClassReportAsync(
        string? academicYear = null,
        DateTime? startDate = null,
        DateTime? endDate = null)
    {
        var results = await GetAllStudentResultsAsync();

        results = await ApplyFiltersAsync(
            results, academicYear, startDate, endDate);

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

    // Apply academic year and assessment date filters.
    private async Task<List<SubjectResult>> ApplyFiltersAsync(
        List<SubjectResult> results,
        string? academicYear,
        DateTime? startDate,
        DateTime? endDate)
    {
        if (startDate.HasValue &&
            endDate.HasValue &&
            startDate.Value.Date > endDate.Value.Date)
        {
            throw new InvalidOperationException(
                "The start date cannot be later than the end date.");
        }

        if (!string.IsNullOrWhiteSpace(academicYear))
        {
            results = results
                .Where(r => r.AcademicYear == academicYear)
                .ToList();
        }

        if (!startDate.HasValue && !endDate.HasValue)
            return results;

        if (results.Count == 0)
            return results;

        var enrollmentIds = results
            .Select(r => r.EnrollmentId)
            .Distinct()
            .ToList();

        var enrollments = await _context.Enrollments
            .AsNoTracking()
            .Where(e => enrollmentIds.Contains(e.EnrollmentId))
            .Select(e => new
            {
                e.EnrollmentId,
                e.OfferingId
            })
            .ToListAsync();

        var offeringIds = enrollments
            .Select(e => e.OfferingId)
            .Distinct()
            .ToList();

        var assessments = await _context.Assessments
            .AsNoTracking()
            .Where(a => offeringIds.Contains(a.OfferingId))
            .Select(a => new
            {
                a.AssessmentId,
                a.OfferingId,
                a.AssessmentDate
            })
            .ToListAsync();

        var marks = await _context.Marks
            .AsNoTracking()
            .Where(m => enrollmentIds.Contains(m.EnrollmentId))
            .Select(m => new
            {
                m.EnrollmentId,
                m.AssessmentId,
                m.RecordedAt
            })
            .ToListAsync();

        var matchingEnrollmentIds = new HashSet<int>();

        foreach (var enrollment in enrollments)
        {
            var enrollmentAssessments = assessments
                .Where(a => a.OfferingId == enrollment.OfferingId)
                .ToList();

            foreach (var assessment in enrollmentAssessments)
            {
                var assessmentMarks = marks
                    .Where(m =>
                        m.EnrollmentId == enrollment.EnrollmentId &&
                        m.AssessmentId == assessment.AssessmentId)
                    .ToList();

                // Prefer the assessment date.
                // If it is unavailable, use the mark recording date.
                var relevantDates = assessment.AssessmentDate.HasValue
                    ? new List<DateTime>
                    {
                        assessment.AssessmentDate.Value
                    }
                    : assessmentMarks
                        .Select(m => m.RecordedAt)
                        .ToList();

                bool dateMatches = relevantDates.Any(date =>
                    (!startDate.HasValue ||
                     date.Date >= startDate.Value.Date) &&
                    (!endDate.HasValue ||
                     date.Date <= endDate.Value.Date));

                if (dateMatches)
                {
                    matchingEnrollmentIds.Add(
                        enrollment.EnrollmentId);

                    break;
                }
            }
        }

        return results
            .Where(r => matchingEnrollmentIds.Contains(r.EnrollmentId))
            .ToList();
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
