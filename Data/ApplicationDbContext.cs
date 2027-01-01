
using Microsoft.EntityFrameworkCore;
using StudentGradeManagement.Models;

namespace StudentGradeManagement.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<ApplicationUser> ApplicationUsers => Set<ApplicationUser>();
    public DbSet<Programme> Programmes => Set<Programme>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<Subject> Subjects => Set<Subject>();
    public DbSet<Semester> Semesters => Set<Semester>();
    public DbSet<SubjectOffering> SubjectOfferings => Set<SubjectOffering>();
    public DbSet<Enrollment> Enrollments => Set<Enrollment>();
    public DbSet<Assessment> Assessments => Set<Assessment>();
    public DbSet<Mark> Marks => Set<Mark>();
    public DbSet<GradingScheme> GradingSchemes => Set<GradingScheme>();
    public DbSet<GradeBoundary> GradeBoundaries => Set<GradeBoundary>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // ==================================
        // 1. PRIMARY KEYS
        // ==================================

        modelBuilder.Entity<ApplicationUser>().HasKey(u => u.UserId);
        modelBuilder.Entity<Programme>().HasKey(p => p.ProgrammeId);
        modelBuilder.Entity<Student>().HasKey(s => s.StudentId);
        modelBuilder.Entity<Subject>().HasKey(s => s.SubjectId);
        modelBuilder.Entity<Semester>().HasKey(s => s.SemesterId);
        modelBuilder.Entity<SubjectOffering>().HasKey(o => o.OfferingId);
        modelBuilder.Entity<Enrollment>().HasKey(e => e.EnrollmentId);
        modelBuilder.Entity<Assessment>().HasKey(a => a.AssessmentId);
        modelBuilder.Entity<Mark>().HasKey(m => m.MarkId);
        modelBuilder.Entity<GradingScheme>().HasKey(g => g.GradingSchemeId);
        modelBuilder.Entity<GradeBoundary>().HasKey(g => g.GradeBoundaryId);

        // ==================================
        // 2. UNIQUE CONSTRAINTS
        // ==================================

        modelBuilder.Entity<Student>()
            .HasIndex(s => s.StudentNumber)
            .IsUnique();

        modelBuilder.Entity<Subject>()
            .HasIndex(s => s.SubjectCode)
            .IsUnique();

        modelBuilder.Entity<ApplicationUser>()
            .HasIndex(u => u.Username)
            .IsUnique();

        modelBuilder.Entity<ApplicationUser>()
            .HasIndex(u => u.Email)
            .IsUnique();

        modelBuilder.Entity<Enrollment>()
            .HasIndex(e => new { e.StudentId, e.OfferingId })
            .IsUnique();

        modelBuilder.Entity<Mark>()
            .HasIndex(m => new { m.EnrollmentId, m.AssessmentId })
            .IsUnique();

        // ==================================
        // 3. PROGRAMME AND STUDENT
        // ==================================

        modelBuilder.Entity<Student>()
            .HasOne(s => s.Programme)
            .WithMany(p => p.Students)
            .HasForeignKey(s => s.ProgrammeId)
            .OnDelete(DeleteBehavior.Restrict);

        // ==================================
        // 4. PROGRAMME AND GRADING SCHEME
        // ==================================

        modelBuilder.Entity<GradingScheme>()
            .HasOne(g => g.Programme)
            .WithMany()
            .HasForeignKey(g => g.ProgrammeId)
            .OnDelete(DeleteBehavior.Restrict);

        // ==================================
        // 5. SUBJECT AND SUBJECT OFFERING
        // ==================================

        modelBuilder.Entity<SubjectOffering>()
            .HasOne(o => o.Subject)
            .WithMany(s => s.SubjectOfferings)
            .HasForeignKey(o => o.SubjectId)
            .OnDelete(DeleteBehavior.Restrict);

        // ==================================
        // 6. SEMESTER AND SUBJECT OFFERING
        // ==================================

        modelBuilder.Entity<SubjectOffering>()
            .HasOne(o => o.Semester)
            .WithMany(s => s.SubjectOfferings)
            .HasForeignKey(o => o.SemesterId)
            .OnDelete(DeleteBehavior.Restrict);

        // ==================================
        // 7. STUDENT AND ENROLLMENT
        // ==================================

        modelBuilder.Entity<Enrollment>()
            .HasOne(e => e.Student)
            .WithMany()
            .HasForeignKey(e => e.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        // ==================================
        // 8. SUBJECT OFFERING AND ENROLLMENT
        // ==================================

        modelBuilder.Entity<Enrollment>()
            .HasOne(e => e.SubjectOffering)
            .WithMany(o => o.Enrollments)
            .HasForeignKey(e => e.OfferingId)
            .OnDelete(DeleteBehavior.Restrict);

        // ==================================
        // 9. SUBJECT OFFERING AND ASSESSMENT
        // ==================================

        modelBuilder.Entity<Assessment>()
            .HasOne(a => a.SubjectOffering)
            .WithMany()
            .HasForeignKey(a => a.OfferingId)
            .OnDelete(DeleteBehavior.Restrict);

        // ==================================
        // 10. ENROLLMENT AND MARK
        // ==================================

        modelBuilder.Entity<Mark>()
            .HasOne(m => m.Enrollment)
            .WithMany()
            .HasForeignKey(m => m.EnrollmentId)
            .OnDelete(DeleteBehavior.Restrict);

        // ==================================
        // 11. ASSESSMENT AND MARK
        // ==================================

        modelBuilder.Entity<Mark>()
            .HasOne(m => m.Assessment)
            .WithMany(a => a.Marks)
            .HasForeignKey(m => m.AssessmentId)
            .OnDelete(DeleteBehavior.Restrict);

        // ==================================
        // 12. GRADING SCHEME AND GRADE BOUNDARY
        // ==================================

        modelBuilder.Entity<GradeBoundary>()
            .HasOne(g => g.GradingScheme)
            .WithMany(s => s.GradeBoundaries)
            .HasForeignKey(g => g.GradingSchemeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
