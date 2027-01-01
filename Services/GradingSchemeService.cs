
using Microsoft.EntityFrameworkCore;
using StudentGradeManagement.Data;
using StudentGradeManagement.Models;

namespace StudentGradeManagement.Services;

public class GradingSchemeService
{
    private readonly ApplicationDbContext _context;

    public GradingSchemeService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<GradingScheme>> GetAllSchemesAsync()
    {
        return await _context.GradingSchemes
            .Include(s => s.Programme)
            .Include(s => s.GradeBoundaries)
            .OrderBy(s => s.SchemeName)
            .ToListAsync();
    }

    public async Task<List<Programme>> GetProgrammesAsync()
    {
        return await _context.Programmes
            .OrderBy(p => p.ProgrammeName)
            .ToListAsync();
    }

    public async Task<string?> AddSchemeAsync(GradingScheme scheme)
    {
        bool programmeExists = await _context.Programmes
            .AnyAsync(p => p.ProgrammeId == scheme.ProgrammeId);

        if (!programmeExists)
            return "Please select a valid programme.";

        bool duplicate = await _context.GradingSchemes.AnyAsync(s =>
            s.ProgrammeId == scheme.ProgrammeId &&
            s.SchemeName.ToLower() == scheme.SchemeName.Trim().ToLower());

        if (duplicate)
            return "This programme already has a grading scheme with that name.";

        scheme.SchemeName = scheme.SchemeName.Trim();
        scheme.Description = scheme.Description?.Trim();

        _context.GradingSchemes.Add(scheme);
        await _context.SaveChangesAsync();

        return null;
    }

    public async Task<string?> UpdateSchemeAsync(GradingScheme scheme)
    {
        var existing = await _context.GradingSchemes
            .FirstOrDefaultAsync(s =>
                s.GradingSchemeId == scheme.GradingSchemeId);

        if (existing == null)
            return "Grading scheme not found.";

        bool programmeExists = await _context.Programmes
            .AnyAsync(p => p.ProgrammeId == scheme.ProgrammeId);

        if (!programmeExists)
            return "Please select a valid programme.";

        bool duplicate = await _context.GradingSchemes.AnyAsync(s =>
            s.GradingSchemeId != scheme.GradingSchemeId &&
            s.ProgrammeId == scheme.ProgrammeId &&
            s.SchemeName.ToLower() == scheme.SchemeName.Trim().ToLower());

        if (duplicate)
            return "Another grading scheme with this name already exists for this programme.";

        existing.ProgrammeId = scheme.ProgrammeId;
        existing.SchemeName = scheme.SchemeName.Trim();
        existing.Description = scheme.Description?.Trim();

        await _context.SaveChangesAsync();
        return null;
    }

    public async Task<string?> DeleteSchemeAsync(int schemeId)
    {
        var scheme = await _context.GradingSchemes
            .Include(s => s.GradeBoundaries)
            .FirstOrDefaultAsync(s => s.GradingSchemeId == schemeId);

        if (scheme == null)
            return "Grading scheme not found.";

        if (scheme.GradeBoundaries.Any())
            return "Delete this scheme's grade boundaries before deleting the scheme.";

        _context.GradingSchemes.Remove(scheme);
        await _context.SaveChangesAsync();

        return null;
    }

    public async Task<string?> AddBoundaryAsync(GradeBoundary boundary)
    {
        string? error = await ValidateBoundaryAsync(boundary);

        if (error != null)
            return error;

        boundary.Grade = boundary.Grade.Trim();

        _context.GradeBoundaries.Add(boundary);
        await _context.SaveChangesAsync();

        return null;
    }

    public async Task<string?> UpdateBoundaryAsync(GradeBoundary boundary)
    {
        var existing = await _context.GradeBoundaries
            .FirstOrDefaultAsync(b =>
                b.GradeBoundaryId == boundary.GradeBoundaryId);

        if (existing == null)
            return "Grade boundary not found.";

        string? error = await ValidateBoundaryAsync(
            boundary, boundary.GradeBoundaryId);

        if (error != null)
            return error;

        existing.GradingSchemeId = boundary.GradingSchemeId;
        existing.Grade = boundary.Grade.Trim();
        existing.MinimumPercentage = boundary.MinimumPercentage;
        existing.MaximumPercentage = boundary.MaximumPercentage;
        existing.GradePoint = boundary.GradePoint;

        await _context.SaveChangesAsync();
        return null;
    }

    public async Task<string?> DeleteBoundaryAsync(int boundaryId)
    {
        var boundary = await _context.GradeBoundaries
            .FirstOrDefaultAsync(b => b.GradeBoundaryId == boundaryId);

        if (boundary == null)
            return "Grade boundary not found.";

        _context.GradeBoundaries.Remove(boundary);
        await _context.SaveChangesAsync();

        return null;
    }

    private async Task<string?> ValidateBoundaryAsync(
        GradeBoundary boundary,
        int? excludedBoundaryId = null)
    {
        if (string.IsNullOrWhiteSpace(boundary.Grade))
            return "Grade name is required.";

        if (boundary.MinimumPercentage < 0 ||
            boundary.MaximumPercentage > 100 ||
            boundary.MinimumPercentage > boundary.MaximumPercentage)
            return "Enter a valid percentage range between 0 and 100.";

        if (boundary.GradePoint < 0 || boundary.GradePoint > 4)
            return "Grade point must be between 0 and 4.";

        bool schemeExists = await _context.GradingSchemes.AnyAsync(
            s => s.GradingSchemeId == boundary.GradingSchemeId);

        if (!schemeExists)
            return "Please select a valid grading scheme.";

        var otherBoundaries = await _context.GradeBoundaries
            .Where(b =>
                b.GradingSchemeId == boundary.GradingSchemeId &&
                (!excludedBoundaryId.HasValue ||
                 b.GradeBoundaryId != excludedBoundaryId.Value))
            .ToListAsync();

        if (otherBoundaries.Any(b =>
            b.Grade.Trim().ToLower() == boundary.Grade.Trim().ToLower()))
            return "This grade already exists in the selected scheme.";

        bool overlaps = otherBoundaries.Any(b =>
            !(boundary.MaximumPercentage < b.MinimumPercentage ||
              boundary.MinimumPercentage > b.MaximumPercentage));

        if (overlaps)
            return "This percentage range overlaps another grade boundary.";

        return null;
    }
}
