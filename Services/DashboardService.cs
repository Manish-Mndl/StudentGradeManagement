using Microsoft.EntityFrameworkCore;
using StudentGradeManagement.Data;
using StudentGradeManagement.Models;

namespace StudentGradeManagement.Services;

public class DashboardService
{
    private readonly ApplicationDbContext _context;

    public DashboardService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<DashboardSummary> GetDashboardSummaryAsync()
    {
        return new DashboardSummary
        {
            TotalStudents = await _context.Students.CountAsync(),
            TotalProgrammes = await _context.Programmes.CountAsync(),
            TotalSubjects = await _context.Subjects.CountAsync(),
            TotalSemesters = await _context.Semesters.CountAsync(),
            TotalEnrollments = await _context.Enrollments.CountAsync(),
            TotalAssessments = await _context.Assessments.CountAsync(),
            TotalMarks = await _context.Marks.CountAsync()
        };
    }
}