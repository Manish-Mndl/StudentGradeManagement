
using Microsoft.EntityFrameworkCore;
using StudentGradeManagement.Data;
using StudentGradeManagement.Models;

namespace StudentGradeManagement.Services;

/// <summary>
/// Manages the relationship between subjects and academic semesters.
/// A subject offering represents a subject delivered in a particular semester.
/// </summary>
public class SubjectOfferingService
{
    private readonly ApplicationDbContext _context;

    public SubjectOfferingService(ApplicationDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Retrieves all offerings with their related subject and semester details.
    /// </summary>
    public async Task<List<SubjectOffering>> GetOfferingsAsync()
    {
        return await _context.SubjectOfferings
            .AsNoTracking()
            .Include(o => o.Subject)
            .Include(o => o.Semester)
            .OrderByDescending(o => o.Semester!.AcademicYear)
            .ThenBy(o => o.Subject!.SubjectCode)
            .ToListAsync();
    }

    /// <summary>
    /// Retrieves all available subjects for the offering form.
    /// </summary>
    public async Task<List<Subject>> GetSubjectsAsync()
    {
        return await _context.Subjects
            .AsNoTracking()
            .OrderBy(s => s.SubjectCode)
            .ToListAsync();
    }

    /// <summary>
    /// Retrieves all available semesters for the offering form.
    /// </summary>
    public async Task<List<Semester>> GetSemestersAsync()
    {
        return await _context.Semesters
            .AsNoTracking()
            .OrderByDescending(s => s.AcademicYear)
            .ThenBy(s => s.StartDate)
            .ToListAsync();
    }

    /// <summary>
    /// Searches offerings using subject code, subject name,
    /// semester name or academic year.
    /// </summary>
    public async Task<List<SubjectOffering>> SearchOfferingsAsync(
        string searchTerm)
    {
        if (string.IsNullOrWhiteSpace(searchTerm))
        {
            return await GetOfferingsAsync();
        }

        searchTerm = searchTerm.Trim();

        return await _context.SubjectOfferings
            .AsNoTracking()
            .Include(o => o.Subject)
            .Include(o => o.Semester)
            .Where(o =>
                o.Subject!.SubjectCode.Contains(searchTerm) ||
                o.Subject.SubjectName.Contains(searchTerm) ||
                o.Semester!.SemesterName.Contains(searchTerm) ||
                o.Semester.AcademicYear.Contains(searchTerm))
            .OrderBy(o => o.Subject!.SubjectCode)
            .ToListAsync();
    }

    /// <summary>
    /// Adds an offering if the selected subject and semester exist
    /// and the combination has not already been created.
    /// </summary>
    public async Task<bool> AddOfferingAsync(SubjectOffering offering)
    {
        bool subjectExists = await _context.Subjects
            .AnyAsync(s => s.SubjectId == offering.SubjectId);

        bool semesterExists = await _context.Semesters
            .AnyAsync(s => s.SemesterId == offering.SemesterId);

        if (!subjectExists || !semesterExists)
        {
            return false;
        }

        bool duplicateExists = await _context.SubjectOfferings
            .AnyAsync(o =>
                o.SubjectId == offering.SubjectId &&
                o.SemesterId == offering.SemesterId);

        if (duplicateExists)
        {
            return false;
        }

        // Save only foreign-key values; EF Core handles relationships.
        var newOffering = new SubjectOffering
        {
            SubjectId = offering.SubjectId,
            SemesterId = offering.SemesterId
        };

        _context.SubjectOfferings.Add(newOffering);
        await _context.SaveChangesAsync();

        return true;
    }

    /// <summary>
    /// Deletes an offering only if it has no enrollments or assessments.
    /// </summary>
    public async Task<bool> DeleteOfferingAsync(int offeringId)
    {
        var offering = await _context.SubjectOfferings
            .FirstOrDefaultAsync(o => o.OfferingId == offeringId);

        if (offering == null)
        {
            return false;
        }

        bool hasEnrollments = await _context.Enrollments
            .AnyAsync(e => e.OfferingId == offeringId);

        bool hasAssessments = await _context.Assessments
            .AnyAsync(a => a.OfferingId == offeringId);

        if (hasEnrollments || hasAssessments)
        {
            return false;
        }

        _context.SubjectOfferings.Remove(offering);
        await _context.SaveChangesAsync();

        return true;
    }
}
