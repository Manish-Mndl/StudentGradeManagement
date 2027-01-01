
namespace StudentGradeManagement.Models;

public class SubjectResult
{
    public int EnrollmentId { get; set; }

    public int StudentId { get; set; }

    public string StudentNumber { get; set; } = string.Empty;

    public string StudentName { get; set; } = string.Empty;

    public string SubjectCode { get; set; } = string.Empty;

    public string SubjectName { get; set; } = string.Empty;

    public string SemesterName { get; set; } = string.Empty;

    public string AcademicYear { get; set; } = string.Empty;

    public int CreditValue { get; set; }

    public decimal FinalPercentage { get; set; }

    public string Grade { get; set; } = string.Empty;

    public decimal GradePoint { get; set; }

    public bool IsComplete { get; set; }

    public string Status { get; set; } = string.Empty;
}
