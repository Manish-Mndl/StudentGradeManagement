
using Microsoft.EntityFrameworkCore;
using StudentGradeManagement.Data;
using StudentGradeManagement.Models;

namespace StudentGradeManagement.Services;

/// <summary>
/// Handles subject retrieval, searching, creation, updates and safe deletion.
/// </summary>
public class SubjectService
{
    private readonly ApplicationDbContext _context;

    public SubjectService(ApplicationDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Retrieves all subjects in subject-code order.
    /// </summary>
    public async Task<List<Subject>> GetSubjectsAsync()
    {
        return await _context.Subjects
            .AsNoTracking()
            .OrderBy(s => s.SubjectCode)
            .ToListAsync();
    }

    /// <summary>
    /// Searches subjects by subject code or subject name.
    /// </summary>
    public async Task<List<Subject>> SearchSubjectsAsync(string searchTerm)
    {
        if (string.IsNullOrWhiteSpace(searchTerm))
        {
            return await GetSubjectsAsync();
        }

        searchTerm = searchTerm.Trim();

        return await _context.Subjects
            .AsNoTracking()
            .Where(s =>
                s.SubjectCode.Contains(searchTerm) ||
                s.SubjectName.Contains(searchTerm))
            .OrderBy(s => s.SubjectCode)
            .ToListAsync();
    }

    /// <summary>
    /// Retrieves a subject using its unique ID.
    /// </summary>
    public async Task<Subject?> GetSubjectByIdAsync(int id)
    {
        return await _context.Subjects
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.SubjectId == id);
    }

    /// <summary>
    /// Adds a subject after validating its details and checking duplicate codes.
    /// </summary>
    public async Task<bool> AddSubjectAsync(Subject subject)
    {
        if (subject == null ||
            string.IsNullOrWhiteSpace(subject.SubjectCode) ||
            string.IsNullOrWhiteSpace(subject.SubjectName) ||
            subject.CreditValue <= 0)
        {
            return false;
        }

        // Standardise the subject code before saving.
        subject.SubjectCode = subject.SubjectCode.Trim().ToUpperInvariant();
        subject.SubjectName = subject.SubjectName.Trim();

        bool codeExists = await _context.Subjects
            .AnyAsync(s => s.SubjectCode == subject.SubjectCode);

        if (codeExists)
        {
            return false;
        }

        subject.SubjectId = 0;

        _context.Subjects.Add(subject);
        await _context.SaveChangesAsync();

        return true;
    }

    /// <summary>
    /// Updates an existing subject without overwriting unrelated properties.
    /// </summary>
    public async Task<bool> UpdateSubjectAsync(Subject subject)
    {
        if (subject == null ||
            subject.SubjectId <= 0 ||
            string.IsNullOrWhiteSpace(subject.SubjectCode) ||
            string.IsNullOrWhiteSpace(subject.SubjectName) ||
            subject.CreditValue <= 0)
        {
            return false;
        }

        string subjectCode = subject.SubjectCode.Trim().ToUpperInvariant();
        string subjectName = subject.SubjectName.Trim();

        bool codeExists = await _context.Subjects
            .AnyAsync(s =>
                s.SubjectCode == subjectCode &&
                s.SubjectId != subject.SubjectId);

        if (codeExists)
        {
            return false;
        }

        // Load the existing database record before changing its values.
        var existingSubject = await _context.Subjects
            .FirstOrDefaultAsync(s => s.SubjectId == subject.SubjectId);

        if (existingSubject == null)
        {
            return false;
        }

        existingSubject.SubjectCode = subjectCode;
        existingSubject.SubjectName = subjectName;
        existingSubject.CreditValue = subject.CreditValue;
        existingSubject.Description = string.IsNullOrWhiteSpace(subject.Description)
            ? null
            : subject.Description.Trim();

        await _context.SaveChangesAsync();

        return true;
    }

    /// <summary>
    /// Deletes a subject only when it has no existing semester offerings.
    /// </summary>
    public async Task<bool> DeleteSubjectAsync(int id)
    {
        if (id <= 0)
        {
            return false;
        }

        var subject = await _context.Subjects
            .FirstOrDefaultAsync(s => s.SubjectId == id);

        if (subject == null)
        {
            return false;
        }

        // Protect academic records by preventing deletion of assigned subjects.
        bool isAssigned = await _context.SubjectOfferings
            .AnyAsync(so => so.SubjectId == id);

        if (isAssigned)
        {
            return false;
        }

        _context.Subjects.Remove(subject);
        await _context.SaveChangesAsync();

        return true;
    }
}
