
using System.ComponentModel.DataAnnotations;

namespace StudentGradeManagement.Models;

public class Assessment
{
    public int AssessmentId { get; set; }

    public int OfferingId { get; set; }

    public SubjectOffering? SubjectOffering { get; set; }

    [Required]
    [MaxLength(100)]
    public string AssessmentName { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string AssessmentType { get; set; } = string.Empty;

    [Range(1, 1000)]
    public decimal MaximumMarks { get; set; }

    [Range(0.01, 100)]
    public decimal Weighting { get; set; }

    public DateTime? AssessmentDate { get; set; }

    public ICollection<Mark> Marks { get; set; } = new List<Mark>();
}
