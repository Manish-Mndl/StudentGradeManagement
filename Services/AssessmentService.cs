
using Microsoft.EntityFrameworkCore;
using StudentGradeManagement.Data;
using StudentGradeManagement.Models;

namespace StudentGradeManagement.Services;

/// <summary>
/// Handles assessment management and enforces assessment rules
/// for each subject offering.
/// </summary>
public class AssessmentService
{
    private readonly ApplicationDbContext _context;

    public AssessmentService(ApplicationDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Retrieves assessments with their subject and semester information.
    /// </summary>
    public async Task<List<Assessment>> GetAssessmentsAsync()
    {
        return await _context.Assessments
            .AsNoTracking()
            .Include(a => a.SubjectOffering)
                .ThenInclude(o => o!.Subject)
            .Include(a => a.SubjectOffering)
                .ThenInclude(o => o!.Semester)
            .OrderBy(a => a.SubjectOffering!.Subject!.SubjectCode)
            .ThenBy(a => a.AssessmentName)
            .ToListAsync();
    }

    /// <summary>
    /// Retrieves all offerings for the assessment selection dropdown.
    /// </summary>
    public async Task<List<SubjectOffering>> GetOfferingsAsync()
    {
        return await _context.SubjectOfferings
            .AsNoTracking()
            .Include(o => o.Subject)
            .Include(o => o.Semester)
            .OrderBy(o => o.Subject!.SubjectCode)
            .ThenBy(o => o.Semester!.AcademicYear)
            .ToListAsync();
    }

    /// <summary>
    /// Searches by assessment name, type, subject or semester.
    /// </summary>
    public async Task<List<Assessment>> SearchAssessmentsAsync(string searchTerm)
    {
        if (string.IsNullOrWhiteSpace(searchTerm))
        {
            return await GetAssessmentsAsync();
        }

        searchTerm = searchTerm.Trim();

        return await _context.Assessments
            .AsNoTracking()
            .Include(a => a.SubjectOffering)
                .ThenInclude(o => o!.Subject)
            .Include(a => a.SubjectOffering)
                .ThenInclude(o => o!.Semester)
            .Where(a =>
                a.AssessmentName.Contains(searchTerm) ||
                a.AssessmentType.Contains(searchTerm) ||
                a.SubjectOffering!.Subject!.SubjectCode.Contains(searchTerm) ||
                a.SubjectOffering.Subject.SubjectName.Contains(searchTerm) ||
                a.SubjectOffering.Semester!.SemesterName.Contains(searchTerm) ||
                a.SubjectOffering.Semester.AcademicYear.Contains(searchTerm))
            .OrderBy(a => a.SubjectOffering!.Subject!.SubjectCode)
            .ThenBy(a => a.AssessmentName)
            .ToListAsync();
    }

    /// <summary>
    /// Retrieves one assessment for editing.
    /// </summary>
    public async Task<Assessment?> GetAssessmentByIdAsync(int id)
    {
        return await _context.Assessments
            .FirstOrDefaultAsync(a => a.AssessmentId == id);
    }

    /// <summary>
    /// Creates an assessment after validating its details and weighting.
    /// </summary>
    public async Task<(bool Success, string Error)> AddAssessmentAsync(
        Assessment assessment)
    {
        string validationError = ValidateAssessment(assessment);

        if (!string.IsNullOrEmpty(validationError))
        {
            return (false, validationError);
        }

        bool offeringExists = await _context.SubjectOfferings
            .AnyAsync(o => o.OfferingId == assessment.OfferingId);

        if (!offeringExists)
        {
            return (false, "Please select a valid subject offering.");
        }

        string name = assessment.AssessmentName.Trim();

        bool duplicateExists = await _context.Assessments.AnyAsync(a =>
            a.OfferingId == assessment.OfferingId &&
            a.AssessmentName.ToLower() == name.ToLower());

        if (duplicateExists)
        {
            return (false, "An assessment with this name already exists for this offering.");
        }

        decimal existingWeighting = await _context.Assessments
            .Where(a => a.OfferingId == assessment.OfferingId)
            .SumAsync(a => (decimal?)a.Weighting) ?? 0m;

        if (existingWeighting + assessment.Weighting > 100m)
        {
            return (false,
                $"Total weighting cannot exceed 100%. Available weighting: {100m - existingWeighting:0.##}%.");
        }

        assessment.AssessmentName = name;
        assessment.AssessmentType = assessment.AssessmentType.Trim();

        _context.Assessments.Add(assessment);
        await _context.SaveChangesAsync();

        return (true, string.Empty);
    }

    /// <summary>
    /// Updates an assessment while preserving its existing database record.
    /// </summary>
    public async Task<(bool Success, string Error)> UpdateAssessmentAsync(
        Assessment assessment)
    {
        string validationError = ValidateAssessment(assessment);

        if (!string.IsNullOrEmpty(validationError))
        {
            return (false, validationError);
        }

        var existing = await _context.Assessments
            .FirstOrDefaultAsync(a => a.AssessmentId == assessment.AssessmentId);

        if (existing == null)
        {
            return (false, "Assessment could not be found.");
        }

        bool offeringExists = await _context.SubjectOfferings
            .AnyAsync(o => o.OfferingId == assessment.OfferingId);

        if (!offeringExists)
        {
            return (false, "Please select a valid subject offering.");
        }

        string name = assessment.AssessmentName.Trim();

        bool duplicateExists = await _context.Assessments.AnyAsync(a =>
            a.OfferingId == assessment.OfferingId &&
            a.AssessmentName.ToLower() == name.ToLower() &&
            a.AssessmentId != assessment.AssessmentId);

        if (duplicateExists)
        {
            return (false, "An assessment with this name already exists for this offering.");
        }

        // Exclude the current assessment when calculating available weighting.
        decimal otherWeighting = await _context.Assessments
            .Where(a =>
                a.OfferingId == assessment.OfferingId &&
                a.AssessmentId != assessment.AssessmentId)
            .SumAsync(a => (decimal?)a.Weighting) ?? 0m;

        if (otherWeighting + assessment.Weighting > 100m)
        {
            return (false,
                $"Total weighting cannot exceed 100%. Available weighting: {100m - otherWeighting:0.##}%.");
        }

        existing.OfferingId = assessment.OfferingId;
        existing.AssessmentName = name;
        existing.AssessmentType = assessment.AssessmentType.Trim();
        existing.MaximumMarks = assessment.MaximumMarks;
        existing.Weighting = assessment.Weighting;
        existing.AssessmentDate = assessment.AssessmentDate;

        await _context.SaveChangesAsync();

        return (true, string.Empty);
    }

    /// <summary>
    /// Deletes an assessment only if no student marks have been recorded.
    /// </summary>
    public async Task<bool> DeleteAssessmentAsync(int id)
    {
        var assessment = await _context.Assessments
            .Include(a => a.Marks)
            .FirstOrDefaultAsync(a => a.AssessmentId == id);

        if (assessment == null || assessment.Marks.Any())
        {
            return false;
        }

        _context.Assessments.Remove(assessment);
        await _context.SaveChangesAsync();

        return true;
    }

    /// <summary>
    /// Validates required assessment values before database operations.
    /// </summary>
    private static string ValidateAssessment(Assessment assessment)
    {
        if (assessment.OfferingId <= 0)
        {
            return "Please select a subject offering.";
        }

        if (string.IsNullOrWhiteSpace(assessment.AssessmentName))
        {
            return "Assessment name is required.";
        }

        if (string.IsNullOrWhiteSpace(assessment.AssessmentType))
        {
            return "Assessment type is required.";
        }

        if (assessment.MaximumMarks <= 0 || assessment.MaximumMarks > 1000)
        {
            return "Maximum marks must be between 0 and 1000.";
        }

        if (assessment.Weighting <= 0 || assessment.Weighting > 100)
        {
            return "Weighting must be greater than 0 and cannot exceed 100%.";
        }

        return string.Empty;
    }
}
