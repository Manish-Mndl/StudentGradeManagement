
namespace StudentGradeManagement.Models;

public class AcademicReport
{
    public string Title { get; set; } = string.Empty;

    public string Subtitle { get; set; } = string.Empty;

    public DateTime GeneratedAt { get; set; } = DateTime.Now;

    public List<SubjectResult> Results { get; set; } = new();

    public GpaResult? GpaSummary { get; set; }

    public int TotalStudents =>
        Results.Select(r => r.StudentId).Distinct().Count();

    public int CompletedSubjects =>
        Results.Count(r => r.IsComplete);

    public int PendingSubjects =>
        Results.Count(r => !r.IsComplete);

    public decimal ClassAverage =>
        Results.Where(r => r.IsComplete)
            .Select(r => r.FinalPercentage)
            .DefaultIfEmpty(0)
            .Average();

    public int PassCount =>
        Results.Count(r => r.IsComplete && r.GradePoint > 0);

    public int FailCount =>
        Results.Count(r => r.IsComplete && r.GradePoint == 0);
}
