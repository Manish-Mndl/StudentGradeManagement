
namespace StudentGradeManagement.Models;

public class GpaResult
{
    public int StudentId { get; set; }

    public string StudentNumber { get; set; } = string.Empty;

    public string StudentName { get; set; } = string.Empty;

    public string SemesterName { get; set; } = string.Empty;

    public string AcademicYear { get; set; } = string.Empty;

    public decimal GPA { get; set; }

    public decimal CGPA { get; set; }

    public int TotalCredits { get; set; }

    public int CompletedSubjects { get; set; }
}
