
using Microsoft.EntityFrameworkCore;
using StudentGradeManagement.Data;
using StudentGradeManagement.Models;

namespace StudentGradeManagement.Services;

/// <summary>
/// Manages student marks and validates marks against assessments
/// and the student's subject enrolment.
/// </summary>
public class MarkService
{
    private readonly ApplicationDbContext _context;

    public MarkService(ApplicationDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Retrieves marks with student, subject and assessment details.
    /// </summary>
    public async Task<List<Mark>> GetMarksAsync()
    {
        return await _context.Marks
            .AsNoTracking()
            .Include(m => m.Enrollment)
                .ThenInclude(e => e!.Student)
            .Include(m => m.Enrollment)
                .ThenInclude(e => e!.SubjectOffering)
                    .ThenInclude(o => o!.Subject)
            .Include(m => m.Enrollment)
                .ThenInclude(e => e!.SubjectOffering)
                    .ThenInclude(o => o!.Semester)
            .Include(m => m.Assessment)
            .OrderBy(m => m.Enrollment!.Student!.FullName)
            .ThenBy(m => m.Assessment!.AssessmentName)
            .ToListAsync();
    }

    /// <summary>
    /// Retrieves enrolments that can be used to record marks.
    /// Inactive enrolments are excluded.
    /// </summary>
    public async Task<List<Enrollment>> GetEligibleEnrollmentsAsync()
    {
        return await _context.Enrollments
            .AsNoTracking()
            .Include(e => e.Student)
            .Include(e => e.SubjectOffering)
                .ThenInclude(o => o!.Subject)
            .Include(e => e.SubjectOffering)
                .ThenInclude(o => o!.Semester)
            .Where(e => e.Status != "Inactive")
            .OrderBy(e => e.Student!.FullName)
            .ToListAsync();
    }

    /// <summary>
    /// Retrieves assessments with their subject offering details.
    /// </summary>
    public async Task<List<Assessment>> GetAvailableAssessmentsAsync()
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
    /// Searches marks by student, subject or assessment details.
    /// </summary>
    public async Task<List<Mark>> SearchMarksAsync(string searchTerm)
    {
        if (string.IsNullOrWhiteSpace(searchTerm))
        {
            return await GetMarksAsync();
        }

        searchTerm = searchTerm.Trim();

        return await _context.Marks
            .AsNoTracking()
            .Include(m => m.Enrollment)
                .ThenInclude(e => e!.Student)
            .Include(m => m.Enrollment)
                .ThenInclude(e => e!.SubjectOffering)
                    .ThenInclude(o => o!.Subject)
            .Include(m => m.Enrollment)
                .ThenInclude(e => e!.SubjectOffering)
                    .ThenInclude(o => o!.Semester)
            .Include(m => m.Assessment)
            .Where(m =>
                m.Enrollment!.Student!.FullName.Contains(searchTerm) ||
                m.Enrollment.Student.StudentNumber.Contains(searchTerm) ||
                m.Enrollment.SubjectOffering!.Subject!.SubjectCode.Contains(searchTerm) ||
                m.Enrollment.SubjectOffering.Subject.SubjectName.Contains(searchTerm) ||
                m.Assessment!.AssessmentName.Contains(searchTerm) ||
                m.Assessment.AssessmentType.Contains(searchTerm))
            .OrderBy(m => m.Enrollment!.Student!.FullName)
            .ToListAsync();
    }

    /// <summary>
    /// Records marks after validating the enrolment, assessment,
    /// subject offering and maximum marks.
    /// </summary>
    public async Task<(bool Success, string Error)> AddMarkAsync(Mark mark)
    {
        if (mark.EnrollmentId <= 0 || mark.AssessmentId <= 0)
        {
            return (false, "Please select a student enrolment and assessment.");
        }

        var enrollment = await _context.Enrollments
            .FirstOrDefaultAsync(e => e.EnrollmentId == mark.EnrollmentId);

        if (enrollment == null)
        {
            return (false, "The selected enrolment could not be found.");
        }

        if (enrollment.Status == "Inactive")
        {
            return (false, "Marks cannot be recorded for an inactive enrolment.");
        }

        var assessment = await _context.Assessments
            .FirstOrDefaultAsync(a => a.AssessmentId == mark.AssessmentId);

        if (assessment == null)
        {
            return (false, "The selected assessment could not be found.");
        }

        // A student can only receive marks for an assessment
        // belonging to the subject offering they are enrolled in.
        if (assessment.OfferingId != enrollment.OfferingId)
        {
            return (false,
                "This assessment does not belong to the student's enrolled subject.");
        }

        if (mark.MarksObtained < 0 ||
            mark.MarksObtained > assessment.MaximumMarks)
        {
            return (false,
                $"Marks must be between 0 and {assessment.MaximumMarks}.");
        }

        bool duplicateExists = await _context.Marks
            .AnyAsync(m =>
                m.EnrollmentId == mark.EnrollmentId &&
                m.AssessmentId == mark.AssessmentId);

        if (duplicateExists)
        {
            return (false,
                "Marks have already been recorded for this student and assessment.");
        }

        var newMark = new Mark
        {
            EnrollmentId = mark.EnrollmentId,
            AssessmentId = mark.AssessmentId,
            MarksObtained = mark.MarksObtained,
            Remarks = mark.Remarks?.Trim(),
            RecordedAt = DateTime.Now
        };

        _context.Marks.Add(newMark);
        await _context.SaveChangesAsync();

        return (true, string.Empty);
    }

    /// <summary>
    /// Updates an existing mark after validating its maximum value.
    /// The student and assessment assignments cannot be changed here.
    /// </summary>
    public async Task<(bool Success, string Error)> UpdateMarkAsync(
        int markId,
        decimal marksObtained,
        string? remarks)
    {
        var existing = await _context.Marks
            .Include(m => m.Assessment)
            .FirstOrDefaultAsync(m => m.MarkId == markId);

        if (existing == null)
        {
            return (false, "Mark record was not found.");
        }

        decimal maximumMarks = existing.Assessment!.MaximumMarks;

        if (marksObtained < 0 || marksObtained > maximumMarks)
        {
            return (false,
                $"Marks must be between 0 and {maximumMarks}.");
        }

        existing.MarksObtained = marksObtained;
        existing.Remarks = remarks?.Trim();
        existing.RecordedAt = DateTime.Now;

        await _context.SaveChangesAsync();

        return (true, string.Empty);
    }

    /// <summary>
    /// Deletes a selected mark record.
    /// </summary>
    public async Task<bool> DeleteMarkAsync(int markId)
    {
        var mark = await _context.Marks
            .FirstOrDefaultAsync(m => m.MarkId == markId);

        if (mark == null)
        {
            return false;
        }

        _context.Marks.Remove(mark);
        await _context.SaveChangesAsync();

        return true;
    }
}
