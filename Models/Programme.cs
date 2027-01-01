
using System.ComponentModel.DataAnnotations;

namespace StudentGradeManagement.Models;

public class Programme
{
    public int ProgrammeId { get; set; }

    [Required]
    [MaxLength(100)]
    public string ProgrammeName { get; set; } = string.Empty;

    [Required]
    [MaxLength(20)]
    public string ProgrammeCode { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    public ICollection<Student> Students { get; set; } = new List<Student>();
}
