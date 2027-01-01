
using Microsoft.EntityFrameworkCore;
using StudentGradeManagement.Data;
using StudentGradeManagement.Models;

namespace StudentGradeManagement.Services;

/// <summary>
/// Handles student enrolments in subject offerings.
/// Enforces student eligibility and prevents duplicate enrolments.
/// </summary>
public class EnrollmentService
{
    private readonly ApplicationDbContext _context;

    public EnrollmentService(ApplicationDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Retrieves enrolments with student, subject and semester details.
    /// </summary>
    public async Task<List<Enrollment>> GetEnrollmentsAsync()
    {
        return await _context.Enrollments
            .AsNoTracking()
            .Include(e => e.Student)
            .Include(e => e.SubjectOffering)
                .ThenInclude(o => o!.Subject)
            .Include(e => e.SubjectOffering)
                .ThenInclude(o => o!.Semester)
            .OrderBy(e => e.Student!.FullName)
            .ToListAsync();
    }

    /// <summary>
    /// Retrieves active students for the enrolment dropdown.
    /// </summary>
    public async Task<List<Student>> GetActiveStudentsAsync()
    {
        return await _context.Students
            .AsNoTracking()
            .Where(s => s.IsActive)
            .OrderBy(s => s.FullName)
            .ToListAsync();
    }

    /// <summary>
    /// Retrieves subject offerings for the enrolment dropdown.
    /// </summary>
    public async Task<List<SubjectOffering>> GetOfferingsAsync()
    {
        return await _context.SubjectOfferings
            .AsNoTracking()
            .Include(o => o.Subject)
            .Include(o => o.Semester)
            .OrderBy(o => o.Subject!.SubjectCode)
            .ToListAsync();
    }

    /// <summary>
    /// Searches enrolments by student or subject information.
    /// </summary>
    public async Task<List<Enrollment>> SearchEnrollmentsAsync(
        string searchTerm)
    {
        if (string.IsNullOrWhiteSpace(searchTerm))
        {
            return await GetEnrollmentsAsync();
        }

        searchTerm = searchTerm.Trim();

        return await _context.Enrollments
            .AsNoTracking()
            .Include(e => e.Student)
            .Include(e => e.SubjectOffering)
                .ThenInclude(o => o!.Subject)
            .Include(e => e.SubjectOffering)
                .ThenInclude(o => o!.Semester)
            .Where(e =>
                e.Student!.FullName.Contains(searchTerm) ||
                e.Student.StudentNumber.Contains(searchTerm) ||
                e.SubjectOffering!.Subject!.SubjectCode.Contains(searchTerm) ||
                e.SubjectOffering.Subject.SubjectName.Contains(searchTerm) ||
                e.SubjectOffering.Semester!.SemesterName.Contains(searchTerm) ||
                e.SubjectOffering.Semester.AcademicYear.Contains(searchTerm) ||
                e.Status.Contains(searchTerm))
            .OrderBy(e => e.Student!.FullName)
            .ToListAsync();
    }

    /// <summary>
    /// Adds an enrolment after checking student eligibility
    /// and preventing duplicate student-offering combinations.
    /// </summary>
    public async Task<(bool Success, string Error)> AddEnrollmentAsync(
        Enrollment enrollment)
    {
        if (enrollment.StudentId <= 0 || enrollment.OfferingId <= 0)
        {
            return (false, "Please select a student and subject offering.");
        }

        var student = await _context.Students
            .FirstOrDefaultAsync(s => s.StudentId == enrollment.StudentId);

        if (student == null || !student.IsActive)
        {
            return (false, "The selected student does not exist or is inactive.");
        }

        bool offeringExists = await _context.SubjectOfferings
            .AnyAsync(o => o.OfferingId == enrollment.OfferingId);

        if (!offeringExists)
        {
            return (false, "Please select a valid subject offering.");
        }

        bool duplicateExists = await _context.Enrollments
            .AnyAsync(e =>
                e.StudentId == enrollment.StudentId &&
                e.OfferingId == enrollment.OfferingId);

        if (duplicateExists)
        {
            return (false,
                "This student is already enrolled in the selected subject.");
        }

        if (enrollment.EnrollmentDate == default)
        {
            return (false, "Please select a valid enrolment date.");
        }

        var newEnrollment = new Enrollment
        {
            StudentId = enrollment.StudentId,
            OfferingId = enrollment.OfferingId,
            EnrollmentDate = enrollment.EnrollmentDate,
            Status = "Active"
        };

        _context.Enrollments.Add(newEnrollment);
        await _context.SaveChangesAsync();

        return (true, string.Empty);
    }

    /// <summary>
    /// Updates an existing enrolment's status and date.
    /// Student and offering assignments remain unchanged.
    /// </summary>
    public async Task<(bool Success, string Error)> UpdateEnrollmentAsync(
        int enrollmentId,
        DateTime enrollmentDate,
        string status)
    {
        var existing = await _context.Enrollments
            .FirstOrDefaultAsync(e => e.EnrollmentId == enrollmentId);

        if (existing == null)
        {
            return (false, "Enrolment record was not found.");
        }

        if (enrollmentDate == default)
        {
            return (false, "Please select a valid enrolment date.");
        }

        if (status != "Active" &&
            status != "Inactive" &&
            status != "Completed")
        {
            return (false, "Please select a valid enrolment status.");
        }

        existing.EnrollmentDate = enrollmentDate;
        existing.Status = status;

        await _context.SaveChangesAsync();

        return (true, string.Empty);
    }

    /// <summary>
    /// Deletes an enrolment only when no marks have been recorded.
    /// </summary>
    public async Task<(bool Success, string Error)> DeleteEnrollmentAsync(
        int enrollmentId)
    {
        var enrollment = await _context.Enrollments
            .FirstOrDefaultAsync(e => e.EnrollmentId == enrollmentId);

        if (enrollment == null)
        {
            return (false, "Enrolment record was not found.");
        }

        bool hasMarks = await _context.Marks
            .AnyAsync(m => m.EnrollmentId == enrollmentId);

        if (hasMarks)
        {
            return (false,
                "This enrolment cannot be deleted because marks have already been recorded.");
        }

        _context.Enrollments.Remove(enrollment);
        await _context.SaveChangesAsync();

        return (true, string.Empty);
    }
}
