
namespace StudentGradeManagement.Models;

public class SubjectOffering
{
    public int OfferingId { get; set; }

    public int SubjectId { get; set; }

    public Subject? Subject { get; set; }

    public int SemesterId { get; set; }

    public Semester? Semester { get; set; }

    public ICollection<Enrollment> Enrollments { get; set; }
        = new List<Enrollment>();
}
