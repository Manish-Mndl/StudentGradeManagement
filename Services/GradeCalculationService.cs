
using Microsoft.EntityFrameworkCore;
using StudentGradeManagement.Data;
using StudentGradeManagement.Models;

namespace StudentGradeManagement.Services;

/// <summary>
/// Calculates student subject results, grades, GPA and CGPA
/// using assessment weightings and the programme grading scheme.
/// </summary>
public class GradeCalculationService
{
    private readonly ApplicationDbContext _context;

    public GradeCalculationService(ApplicationDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Calculates weighted subject results for a student.
    /// Results remain pending until all assessments have valid marks
    /// and the assessment weightings total exactly 100%.
    /// </summary>
    public async Task<List<SubjectResult>> GetStudentResultsAsync(
        int studentId)
    {
        if (studentId <= 0)
            return new List<SubjectResult>();

        var student = await _context.Students
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.StudentId == studentId);

        if (student == null)
            return new List<SubjectResult>();

        var gradingScheme = await _context.GradingSchemes
            .AsNoTracking()
            .Include(g => g.GradeBoundaries)
            .FirstOrDefaultAsync(g => g.ProgrammeId == student.ProgrammeId);

        var enrollments = await _context.Enrollments
            .AsNoTracking()
            .Include(e => e.SubjectOffering!)
                .ThenInclude(o => o.Subject)
            .Include(e => e.SubjectOffering!)
                .ThenInclude(o => o.Semester)
            .Where(e =>
                e.StudentId == studentId &&
                e.Status != "Inactive")
            .OrderBy(e => e.SubjectOffering!.Semester!.StartDate)
            .ToListAsync();

        if (enrollments.Count == 0)
            return new List<SubjectResult>();

        var offeringIds = enrollments
            .Select(e => e.OfferingId)
            .Distinct()
            .ToList();

        var enrollmentIds = enrollments
            .Select(e => e.EnrollmentId)
            .ToList();

        // Retrieve all relevant assessments in one database query.
        var assessments = await _context.Assessments
            .AsNoTracking()
            .Where(a => offeringIds.Contains(a.OfferingId))
            .OrderBy(a => a.AssessmentId)
            .ToListAsync();

        // Retrieve all relevant marks in one database query.
        var marks = await _context.Marks
            .AsNoTracking()
            .Where(m => enrollmentIds.Contains(m.EnrollmentId))
            .ToListAsync();

        var assessmentsByOffering = assessments
            .GroupBy(a => a.OfferingId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var marksByEnrollment = marks
            .GroupBy(m => m.EnrollmentId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var boundaries = gradingScheme?.GradeBoundaries
            .OrderByDescending(b => b.MinimumPercentage)
            .ToList();

        var results = new List<SubjectResult>();

        foreach (var enrollment in enrollments)
        {
            var offering = enrollment.SubjectOffering;

            if (offering?.Subject == null || offering.Semester == null)
                continue;

            assessmentsByOffering.TryGetValue(
                enrollment.OfferingId, out var offeringAssessments);

            marksByEnrollment.TryGetValue(
                enrollment.EnrollmentId, out var enrollmentMarks);

            offeringAssessments ??= new List<Assessment>();
            enrollmentMarks ??= new List<Mark>();

            decimal totalWeighting = offeringAssessments.Sum(a => a.Weighting);

            bool hasAssessments = offeringAssessments.Count > 0;

            bool validWeighting =
                hasAssessments && totalWeighting == 100m;

            bool allMarksEntered = validWeighting &&
                offeringAssessments.All(a =>
                    enrollmentMarks.Any(m =>
                        m.AssessmentId == a.AssessmentId));

            bool complete = validWeighting && allMarksEntered;

            decimal percentage = 0m;

            if (complete)
            {
                foreach (var assessment in offeringAssessments)
                {
                    var mark = enrollmentMarks.FirstOrDefault(m =>
                        m.AssessmentId == assessment.AssessmentId);

                    if (mark == null ||
                        assessment.MaximumMarks <= 0 ||
                        mark.MarksObtained < 0 ||
                        mark.MarksObtained > assessment.MaximumMarks)
                    {
                        complete = false;
                        break;
                    }

                    decimal assessmentPercentage =
                        mark.MarksObtained /
                        assessment.MaximumMarks * 100m;

                    decimal weightedContribution =
                        assessmentPercentage *
                        assessment.Weighting / 100m;

                    percentage += weightedContribution;
                }
            }

            percentage = Math.Round(percentage, 2);

            string grade = "Pending";
            decimal gradePoint = 0m;

            if (complete)
            {
                if (boundaries == null || boundaries.Count == 0)
                {
                    grade = "No grading scheme";
                }
                else
                {
                    var boundary = boundaries.FirstOrDefault(b =>
                        percentage >= b.MinimumPercentage &&
                        percentage <= b.MaximumPercentage);

                    if (boundary != null)
                    {
                        grade = boundary.Grade;
                        gradePoint = boundary.GradePoint;
                    }
                    else
                    {
                        grade = "Unclassified";
                    }
                }
            }

            results.Add(new SubjectResult
            {
                EnrollmentId = enrollment.EnrollmentId,
                StudentId = student.StudentId,
                StudentNumber = student.StudentNumber,
                StudentName = student.FullName,
                SubjectCode = offering.Subject.SubjectCode,
                SubjectName = offering.Subject.SubjectName,
                SemesterName = offering.Semester.SemesterName,
                AcademicYear = offering.Semester.AcademicYear,
                CreditValue = offering.Subject.CreditValue,
                FinalPercentage = percentage,
                Grade = grade,
                GradePoint = gradePoint,
                IsComplete = complete,
                Status = complete ? "Completed" : "Pending"
            });
        }

        return results;
    }

    /// <summary>
    /// Calculates semester GPA and overall cumulative GPA.
    /// GPA is weighted by subject credit values.
    /// </summary>
    public async Task<GpaResult> GetGpaAsync(
        int studentId,
        int? semesterId = null)
    {
        if (studentId <= 0)
            throw new InvalidOperationException("Invalid student ID.");

        var student = await _context.Students
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.StudentId == studentId);

        if (student == null)
            throw new InvalidOperationException("Student not found.");

        var results = await GetStudentResultsAsync(studentId);

        var completedResults = results
            .Where(r => r.IsComplete && r.CreditValue > 0)
            .ToList();

        var semesterIds = completedResults
            .Select(r => r.EnrollmentId)
            .ToList();

        var enrollmentSemesters = await _context.Enrollments
            .AsNoTracking()
            .Where(e => semesterIds.Contains(e.EnrollmentId))
            .Select(e => new
            {
                e.EnrollmentId,
                e.SubjectOffering!.SemesterId
            })
            .ToDictionaryAsync(e => e.EnrollmentId, e => e.SemesterId);

        var semesterResults = semesterId.HasValue
            ? completedResults
                .Where(r =>
                    enrollmentSemesters.TryGetValue(
                        r.EnrollmentId, out var resultSemesterId) &&
                    resultSemesterId == semesterId.Value)
                .ToList()
            : completedResults;

        decimal semesterCredits =
            semesterResults.Sum(r => r.CreditValue);

        decimal semesterPoints =
            semesterResults.Sum(r => r.GradePoint * r.CreditValue);

        decimal gpa = semesterCredits > 0
            ? semesterPoints / semesterCredits
            : 0m;

        decimal totalCredits =
            completedResults.Sum(r => r.CreditValue);

        decimal totalPoints =
            completedResults.Sum(r => r.GradePoint * r.CreditValue);

        decimal cgpa = totalCredits > 0
            ? totalPoints / totalCredits
            : 0m;

        string semesterName = "All Semesters";
        string academicYear = string.Empty;

        if (semesterId.HasValue)
        {
            var semester = await _context.Semesters
                .AsNoTracking()
                .FirstOrDefaultAsync(s =>
                    s.SemesterId == semesterId.Value);

            if (semester != null)
            {
                semesterName = semester.SemesterName;
                academicYear = semester.AcademicYear;
            }
        }

        return new GpaResult
        {
            StudentId = student.StudentId,
            StudentNumber = student.StudentNumber,
            StudentName = student.FullName,
            SemesterName = semesterName,
            AcademicYear = academicYear,
            GPA = Math.Round(gpa, 2),
            CGPA = Math.Round(cgpa, 2),
            TotalCredits = (int)totalCredits,
            CompletedSubjects = semesterResults.Count
        };
    }

    /// <summary>
    /// Retrieves students for academic results pages.
    /// </summary>
    public async Task<List<Student>> GetStudentsAsync()
    {
        return await _context.Students
            .AsNoTracking()
            .OrderBy(s => s.FullName)
            .ToListAsync();
    }

    /// <summary>
    /// Retrieves semesters for academic results pages.
    /// </summary>
    public async Task<List<Semester>> GetSemestersAsync()
    {
        return await _context.Semesters
            .AsNoTracking()
            .OrderByDescending(s => s.StartDate)
            .ToListAsync();
    }
}
