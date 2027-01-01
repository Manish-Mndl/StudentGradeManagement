
using Microsoft.EntityFrameworkCore;
using StudentGradeManagement.Data;
using StudentGradeManagement.Models;

namespace StudentGradeManagement.Services;

public class ProgrammeService
{
    private readonly ApplicationDbContext _context;

    public ProgrammeService(ApplicationDbContext context)
    {
        _context = context;
    }

    // Get all programmes
    public async Task<List<Programme>> GetAllProgrammesAsync()
    {
        return await _context.Programmes
            .AsNoTracking()
            .OrderBy(p => p.ProgrammeName)
            .ToListAsync();
    }

    // Get a programme by ID
    public async Task<Programme?> GetProgrammeByIdAsync(int id)
    {
        return await _context.Programmes
            .FirstOrDefaultAsync(p => p.ProgrammeId == id);
    }

    // Add a new programme
    public async Task AddProgrammeAsync(Programme programme)
    {
        bool exists = await _context.Programmes
            .AnyAsync(p => p.ProgrammeCode == programme.ProgrammeCode);

        if (exists)
        {
            throw new InvalidOperationException(
                "A programme with this code already exists.");
        }

        _context.Programmes.Add(programme);
        await _context.SaveChangesAsync();
    }

    // Update an existing programme
    public async Task UpdateProgrammeAsync(Programme programme)
    {
        bool exists = await _context.Programmes.AnyAsync(
            p => p.ProgrammeCode == programme.ProgrammeCode
                 && p.ProgrammeId != programme.ProgrammeId);

        if (exists)
        {
            throw new InvalidOperationException(
                "Another programme already uses this code.");
        }

        _context.Programmes.Update(programme);
        await _context.SaveChangesAsync();
    }

    // Delete a programme
    public async Task DeleteProgrammeAsync(int id)
    {
        var programme = await _context.Programmes
            .Include(p => p.Students)
            .FirstOrDefaultAsync(p => p.ProgrammeId == id);

        if (programme == null)
        {
            throw new InvalidOperationException(
                "Programme not found.");
        }

        if (programme.Students.Any())
        {
            throw new InvalidOperationException(
                "This programme has students assigned to it. " +
                "You cannot delete it.");
        }

        _context.Programmes.Remove(programme);
        await _context.SaveChangesAsync();
    }
}
