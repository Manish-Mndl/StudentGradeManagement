
using Microsoft.EntityFrameworkCore;
using StudentGradeManagement.Data;
using StudentGradeManagement.Models;

namespace StudentGradeManagement.Services;

public class GradeCalculationService
{
    private readonly ApplicationDbContext _context;

    public GradeCalculationService(ApplicationDbContext context)
    {
        _context = context;
    }

    // Calculate subject results for one student.
    public async Task<List<SubjectResult>> GetStudentResultsAsync(
        int studentId)
    {
        var student = await _context.Students
            .FirstOrDefaultAsync(s => s.StudentId == studentId);

        if (student == null)
            return new List<SubjectResult>();

        var gradingScheme = await _context.GradingSchemes
            .Include(g => g.GradeBoundaries)
            .FirstOrDefaultAsync(g => g.ProgrammeId == student.ProgrammeId);

        var enrollments = await _context.Enrollments
            .Include(e => e.Student)
            .Include(e => e.SubjectOffering!)
                .ThenInclude(o => o.Subject)
            .Include(e => e.SubjectOffering!)
                .ThenInclude(o => o.Semester)
            .Where(e => e.StudentId == studentId &&
                        e.Status != "Inactive")
            .OrderBy(e => e.SubjectOffering!.Semester!.StartDate)
            .ToListAsync();

        var results = new List<SubjectResult>();

        foreach (var enrollment in enrollments)
        {
            var offering = enrollment.SubjectOffering;

            if (offering?.Subject == null || offering.Semester == null)
                continue;

            var assessments = await _context.Assessments
                .Where(a => a.OfferingId == enrollment.OfferingId)
                .OrderBy(a => a.AssessmentId)
                .ToListAsync();

            var marks = await _context.Marks
                .Where(m => m.EnrollmentId == enrollment.EnrollmentId)
                .ToListAsync();

            decimal totalWeighting = assessments.Sum(a => a.Weighting);

            bool hasAssessments = assessments.Count > 0;

            bool validWeighting =
                totalWeighting == 100m;

            bool allMarksEntered = hasAssessments &&
                assessments.All(a =>
                    marks.Any(m => m.AssessmentId == a.AssessmentId));

            bool complete = validWeighting && allMarksEntered;

            decimal percentage = 0;

            if (complete)
            {
                foreach (var assessment in assessments)
                {
                    var mark = marks.First(m =>
                        m.AssessmentId == assessment.AssessmentId);

                    if (assessment.MaximumMarks <= 0)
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
            decimal gradePoint = 0;

            if (complete && gradingScheme != null)
            {
                var boundary = gradingScheme.GradeBoundaries
                    .FirstOrDefault(b =>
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
            else if (complete)
            {
                grade = "No grading scheme";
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

    // Calculate semester GPA and cumulative CGPA.
    public async Task<GpaResult> GetGpaAsync(
        int studentId,
        int? semesterId = null)
    {
        var student = await _context.Students
            .FirstOrDefaultAsync(s => s.StudentId == studentId);

        if (student == null)
            throw new InvalidOperationException("Student not found.");

        var results = await GetStudentResultsAsync(studentId);

        var completedResults = results
            .Where(r => r.IsComplete && r.CreditValue > 0)
            .ToList();

        var semesterResults = semesterId.HasValue
            ? completedResults.Where(r =>
                _context.Enrollments
                    .Any(e => e.EnrollmentId == r.EnrollmentId &&
                        e.SubjectOffering!.SemesterId == semesterId.Value))
                .ToList()
            : completedResults;

        decimal semesterCredits = semesterResults.Sum(r => r.CreditValue);

        decimal semesterPoints = semesterResults.Sum(r =>
            r.GradePoint * r.CreditValue);

        decimal gpa = semesterCredits > 0
            ? semesterPoints / semesterCredits
            : 0;

        decimal totalCredits = completedResults.Sum(r => r.CreditValue);

        decimal totalPoints = completedResults.Sum(r =>
            r.GradePoint * r.CreditValue);

        decimal cgpa = totalCredits > 0
            ? totalPoints / totalCredits
            : 0;

        string semesterName = "All Semesters";
        string academicYear = string.Empty;

        if (semesterId.HasValue)
        {
            var semester = await _context.Semesters
                .FirstOrDefaultAsync(s => s.SemesterId == semesterId.Value);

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

    // Get students for the results page.
    public async Task<List<Student>> GetStudentsAsync()
    {
        return await _context.Students
            .OrderBy(s => s.FullName)
            .ToListAsync();
    }

    // Get semesters for the results page.
    public async Task<List<Semester>> GetSemestersAsync()
    {
        return await _context.Semesters
            .OrderByDescending(s => s.StartDate)
            .ToListAsync();
    }

}
