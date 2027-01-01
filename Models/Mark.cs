
using System.ComponentModel.DataAnnotations;

namespace StudentGradeManagement.Models;

public class Mark
{
    public int MarkId { get; set; }

    public int EnrollmentId { get; set; }

    public Enrollment? Enrollment { get; set; }

    public int AssessmentId { get; set; }

    public Assessment? Assessment { get; set; }

    [Range(0, 1000)]
    public decimal MarksObtained { get; set; }

    [MaxLength(300)]
    public string? Remarks { get; set; }

    public DateTime RecordedAt { get; set; } = DateTime.Now;
}
