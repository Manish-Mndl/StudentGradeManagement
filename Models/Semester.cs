
using System.ComponentModel.DataAnnotations;

namespace StudentGradeManagement.Models;

public class Semester
{
    public int SemesterId { get; set; }

    [Required]
    [MaxLength(50)]
    public string SemesterName { get; set; } = string.Empty;

    [Required]
    [MaxLength(20)]
    public string AcademicYear { get; set; } = string.Empty;

    public DateTime StartDate { get; set; }

    public DateTime EndDate { get; set; }

    public ICollection<SubjectOffering> SubjectOfferings { get; set; }
        = new List<SubjectOffering>();
}
