
using Microsoft.EntityFrameworkCore;
using StudentGradeManagement.Data;
using StudentGradeManagement.Models;

namespace StudentGradeManagement.Services;

public class SubjectService
{
    private readonly ApplicationDbContext _context;

    public SubjectService(ApplicationDbContext context)
    {
        _context = context;
    }

    // Get all subjects
    public async Task<List<Subject>> GetSubjectsAsync()
    {
        return await _context.Subjects
            .OrderBy(s => s.SubjectCode)
            .ToListAsync();
    }

    // Search subjects
    public async Task<List<Subject>> SearchSubjectsAsync(string searchTerm)
    {
        if (string.IsNullOrWhiteSpace(searchTerm))
        {
            return await GetSubjectsAsync();
        }

        searchTerm = searchTerm.Trim();

        return await _context.Subjects
            .Where(s =>
                s.SubjectCode.Contains(searchTerm) ||
                s.SubjectName.Contains(searchTerm))
            .OrderBy(s => s.SubjectCode)
            .ToListAsync();
    }

    // Get subject by ID
    public async Task<Subject?> GetSubjectByIdAsync(int id)
    {
        return await _context.Subjects
            .FirstOrDefaultAsync(s => s.SubjectId == id);
    }

    // Add subject
    public async Task<bool> AddSubjectAsync(Subject subject)
    {
        bool codeExists = await _context.Subjects
            .AnyAsync(s => s.SubjectCode == subject.SubjectCode);

        if (codeExists)
        {
            return false;
        }

        _context.Subjects.Add(subject);
        await _context.SaveChangesAsync();

        return true;
    }

    // Update subject
    public async Task<bool> UpdateSubjectAsync(Subject subject)
    {
        bool codeExists = await _context.Subjects
            .AnyAsync(s =>
                s.SubjectCode == subject.SubjectCode &&
                s.SubjectId != subject.SubjectId);

        if (codeExists)
        {
            return false;
        }

        _context.Subjects.Update(subject);
        await _context.SaveChangesAsync();

        return true;
    }

    // Delete subject
    public async Task<bool> DeleteSubjectAsync(int id)
    {
        var subject = await _context.Subjects
            .Include(s => s.SubjectOfferings)
            .FirstOrDefaultAsync(s => s.SubjectId == id);

        if (subject == null)
        {
            return false;
        }

        // Prevent deletion if the subject is already used
        if (subject.SubjectOfferings.Any())
        {
            return false;
        }

        _context.Subjects.Remove(subject);
        await _context.SaveChangesAsync();

        return true;
    }
}
