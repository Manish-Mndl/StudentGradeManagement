
using System.ComponentModel.DataAnnotations;

namespace StudentGradeManagement.Models;

public class GradingScheme
{
    public int GradingSchemeId { get; set; }

    public int ProgrammeId { get; set; }

    public Programme? Programme { get; set; }

    [Required]
    [MaxLength(100)]
    public string SchemeName { get; set; } = string.Empty;

    [MaxLength(300)]
    public string? Description { get; set; }

    public ICollection<GradeBoundary> GradeBoundaries { get; set; }
        = new List<GradeBoundary>();
}
