
using Microsoft.EntityFrameworkCore;
using StudentGradeManagement.Data;
using StudentGradeManagement.Models;

namespace StudentGradeManagement.Services;

/// <summary>
/// Handles semester creation, retrieval, searching, updating and deletion.
/// Keeps database operations separate from the user interface.
/// </summary>
public class SemesterService
{
    private readonly ApplicationDbContext _context;

    public SemesterService(ApplicationDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Retrieves all semesters, ordered by academic year and start date.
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
    /// Searches semesters by name or academic year.
    /// </summary>
    public async Task<List<Semester>> SearchSemestersAsync(string searchTerm)
    {
        if (string.IsNullOrWhiteSpace(searchTerm))
        {
            return await GetSemestersAsync();
        }

        searchTerm = searchTerm.Trim();

        return await _context.Semesters
            .AsNoTracking()
            .Where(s =>
                s.SemesterName.Contains(searchTerm) ||
                s.AcademicYear.Contains(searchTerm))
            .OrderByDescending(s => s.AcademicYear)
            .ThenBy(s => s.StartDate)
            .ToListAsync();
    }

    /// <summary>
    /// Retrieves one semester by its primary key.
    /// </summary>
    public async Task<Semester?> GetSemesterByIdAsync(int id)
    {
        return await _context.Semesters
            .FirstOrDefaultAsync(s => s.SemesterId == id);
    }

    /// <summary>
    /// Adds a semester after checking its dates and duplicate details.
    /// </summary>
    public async Task<bool> AddSemesterAsync(Semester semester)
    {
        if (!HasValidDates(semester))
        {
            return false;
        }

        string name = semester.SemesterName.Trim();
        string year = semester.AcademicYear.Trim();

        bool alreadyExists = await _context.Semesters.AnyAsync(s =>
            s.SemesterName == name &&
            s.AcademicYear == year);

        if (alreadyExists)
        {
            return false;
        }

        semester.SemesterName = name;
        semester.AcademicYear = year;

        _context.Semesters.Add(semester);
        await _context.SaveChangesAsync();

        return true;
    }

    /// <summary>
    /// Updates a semester while preventing duplicate name/year combinations.
    /// </summary>
    public async Task<bool> UpdateSemesterAsync(Semester semester)
    {
        if (!HasValidDates(semester))
        {
            return false;
        }

        string name = semester.SemesterName.Trim();
        string year = semester.AcademicYear.Trim();

        bool alreadyExists = await _context.Semesters.AnyAsync(s =>
            s.SemesterName == name &&
            s.AcademicYear == year &&
            s.SemesterId != semester.SemesterId);

        if (alreadyExists)
        {
            return false;
        }

        var existing = await _context.Semesters
            .FirstOrDefaultAsync(s => s.SemesterId == semester.SemesterId);

        if (existing == null)
        {
            return false;
        }

        existing.SemesterName = name;
        existing.AcademicYear = year;
        existing.StartDate = semester.StartDate;
        existing.EndDate = semester.EndDate;

        await _context.SaveChangesAsync();

        return true;
    }

    /// <summary>
    /// Deletes a semester only when it has no subject offerings.
    /// </summary>
    public async Task<bool> DeleteSemesterAsync(int id)
    {
        var semester = await _context.Semesters
            .Include(s => s.SubjectOfferings)
            .FirstOrDefaultAsync(s => s.SemesterId == id);

        if (semester == null || semester.SubjectOfferings.Any())
        {
            return false;
        }

        _context.Semesters.Remove(semester);
        await _context.SaveChangesAsync();

        return true;
    }

    /// <summary>
    /// Ensures that the semester end date is not earlier than its start date.
    /// </summary>
    private static bool HasValidDates(Semester semester)
    {
        return !string.IsNullOrWhiteSpace(semester.SemesterName) &&
               !string.IsNullOrWhiteSpace(semester.AcademicYear) &&
               semester.EndDate >= semester.StartDate;
    }
}
