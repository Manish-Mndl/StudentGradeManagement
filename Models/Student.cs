
using System.ComponentModel.DataAnnotations;

namespace StudentGradeManagement.Models;

public class Student
{
    public int StudentId { get; set; }

    [Required]
    [MaxLength(30)]
    public string StudentNumber { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [MaxLength(150)]
    public string Email { get; set; } = string.Empty;

    [MaxLength(20)]
    public string? Phone { get; set; }

    public DateTime? DateOfBirth { get; set; }

    [MaxLength(300)]
    public string? Address { get; set; }

    public DateTime AdmissionDate { get; set; } = DateTime.Today;

    public bool IsActive { get; set; } = true;

    // Stores the profile picture as Base64 image data
    [MaxLength(2000000)]
    public string? ProfilePicturePath { get; set; }

    public int ProgrammeId { get; set; }

    public Programme? Programme { get; set; }
}
