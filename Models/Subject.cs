
using System.ComponentModel.DataAnnotations;

namespace StudentGradeManagement.Models;

public class Subject
{
    public int SubjectId { get; set; }

    [Required]
    [MaxLength(20)]
    public string SubjectCode { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string SubjectName { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    public int CreditValue { get; set; }

    public ICollection<SubjectOffering> SubjectOfferings { get; set; }
        = new List<SubjectOffering>();
}
