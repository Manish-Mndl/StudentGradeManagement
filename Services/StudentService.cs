
using Microsoft.EntityFrameworkCore;
using StudentGradeManagement.Data;
using StudentGradeManagement.Models;

namespace StudentGradeManagement.Services;

public class StudentService
{
    private readonly ApplicationDbContext _context;

    public StudentService(ApplicationDbContext context)
    {
        _context = context;
    }

    // Get all students
    public async Task<List<Student>> GetAllStudentsAsync()
    {
        return await _context.Students
            .Include(s => s.Programme)
            .AsNoTracking()
            .OrderBy(s => s.FullName)
            .ToListAsync();
    }

    // Search students by name or student number
    public async Task<List<Student>> SearchStudentsAsync(string searchTerm)
    {
        if (string.IsNullOrWhiteSpace(searchTerm))
        {
            return await GetAllStudentsAsync();
        }

        searchTerm = searchTerm.Trim();

        return await _context.Students
            .Include(s => s.Programme)
            .AsNoTracking()
            .Where(s =>
                s.FullName.Contains(searchTerm) ||
                s.StudentNumber.Contains(searchTerm) ||
                s.Email.Contains(searchTerm))
            .OrderBy(s => s.FullName)
            .ToListAsync();
    }

    // Get a student using their ID
    public async Task<Student?> GetStudentByIdAsync(int studentId)
    {
        return await _context.Students
            .Include(s => s.Programme)
            .FirstOrDefaultAsync(s => s.StudentId == studentId);
    }

    // Add a new student
    public async Task AddStudentAsync(Student student)
    {
        bool exists = await _context.Students
            .AnyAsync(s => s.StudentNumber == student.StudentNumber);

        if (exists)
        {
            throw new InvalidOperationException(
                "This student number already exists.");
        }

        student.StudentId = 0;
        student.Programme = null;

        await _context.Students.AddAsync(student);
        await _context.SaveChangesAsync();
    }

    // Update an existing student

    public async Task UpdateStudentAsync(Student student)
    {
        var existingStudent = await _context.Students
            .FirstOrDefaultAsync(s => s.StudentId == student.StudentId);

        if (existingStudent == null)
        {
            throw new InvalidOperationException(
                "Student record was not found.");
        }

        bool duplicateNumber = await _context.Students
            .AnyAsync(s =>
                s.StudentNumber == student.StudentNumber &&
                s.StudentId != student.StudentId);

        if (duplicateNumber)
        {
            throw new InvalidOperationException(
                "This student number already belongs to another student.");
        }

        bool duplicateEmail = await _context.Students
            .AnyAsync(s =>
                s.Email == student.Email &&
                s.StudentId != student.StudentId);

        if (duplicateEmail)
        {
            throw new InvalidOperationException(
                "This email address already belongs to another student.");
        }

        existingStudent.StudentNumber = student.StudentNumber.Trim();
        existingStudent.FullName = student.FullName.Trim();
        existingStudent.Email = student.Email.Trim();
        existingStudent.Phone = student.Phone;
        existingStudent.DateOfBirth = student.DateOfBirth;
        existingStudent.Address = student.Address;
        existingStudent.AdmissionDate = student.AdmissionDate;
        existingStudent.IsActive = student.IsActive;
        existingStudent.ProgrammeId = student.ProgrammeId;

        await _context.SaveChangesAsync();
    }


    // Deactivate a student instead of permanently deleting their record
    public async Task DeactivateStudentAsync(int studentId)
    {
        var student = await _context.Students
            .FirstOrDefaultAsync(s => s.StudentId == studentId);

        if (student == null)
        {
            throw new InvalidOperationException(
                "Student record was not found.");
        }

        student.IsActive = false;

        await _context.SaveChangesAsync();
    }
    // Get all programmes for the student form
    public async Task<List<Programme>> GetAllProgrammesAsync()
    {
        return await _context.Programmes
            .AsNoTracking()
            .OrderBy(p => p.ProgrammeName)
            .ToListAsync();
    }
}
