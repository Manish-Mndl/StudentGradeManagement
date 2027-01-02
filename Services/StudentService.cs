
using Microsoft.EntityFrameworkCore;
using StudentGradeManagement.Data;
using StudentGradeManagement.Models;

namespace StudentGradeManagement.Services;

/// <summary>
/// Handles student-related database operations, including
/// registration, searching, updating, deactivation and deletion.
/// </summary>
public class StudentService
{
    private readonly ApplicationDbContext _context;

    public StudentService(ApplicationDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Retrieves all students with their associated programme details.
    /// </summary>
    public async Task<List<Student>> GetAllStudentsAsync()
    {
        return await _context.Students
            .Include(s => s.Programme)
            .AsNoTracking()
            .OrderBy(s => s.FullName)
            .ToListAsync();
    }

    /// <summary>
    /// Searches students by name, student number or email address.
    /// Returns all students when the search term is empty.
    /// </summary>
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

    /// <summary>
    /// Retrieves a single student using their unique ID.
    /// </summary>
    public async Task<Student?> GetStudentByIdAsync(int studentId)
    {
        return await _context.Students
            .Include(s => s.Programme)
            .FirstOrDefaultAsync(s => s.StudentId == studentId);
    }

    /// <summary>
    /// Adds a new student after checking for duplicate
    /// student numbers and email addresses.
    /// </summary>
    public async Task AddStudentAsync(Student student)
    {
        ArgumentNullException.ThrowIfNull(student);

        student.StudentNumber = student.StudentNumber?.Trim() ?? string.Empty;
        student.FullName = student.FullName?.Trim() ?? string.Empty;
        student.Email = student.Email?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(student.StudentNumber) ||
            string.IsNullOrWhiteSpace(student.FullName) ||
            string.IsNullOrWhiteSpace(student.Email))
        {
            throw new InvalidOperationException(
                "Student number, full name and email are required.");
        }

        bool numberExists = await _context.Students
            .AnyAsync(s => s.StudentNumber == student.StudentNumber);

        if (numberExists)
        {
            throw new InvalidOperationException(
                "This student number already exists.");
        }

        bool emailExists = await _context.Students
            .AnyAsync(s => s.Email == student.Email);

        if (emailExists)
        {
            throw new InvalidOperationException(
                "This email address is already registered.");
        }

        // Ensure EF Core creates a new student record.
        student.StudentId = 0;
        student.Programme = null;

        await _context.Students.AddAsync(student);
        await _context.SaveChangesAsync();
    }

    /// <summary>
    /// Updates an existing student while preserving data
    /// such as their profile picture.
    /// </summary>
    public async Task UpdateStudentAsync(Student student)
    {
        ArgumentNullException.ThrowIfNull(student);

        if (student.StudentId <= 0)
        {
            throw new InvalidOperationException(
                "A valid student ID is required.");
        }

        student.StudentNumber = student.StudentNumber?.Trim() ?? string.Empty;
        student.FullName = student.FullName?.Trim() ?? string.Empty;
        student.Email = student.Email?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(student.StudentNumber) ||
            string.IsNullOrWhiteSpace(student.FullName) ||
            string.IsNullOrWhiteSpace(student.Email))
        {
            throw new InvalidOperationException(
                "Student number, full name and email are required.");
        }

        var existingStudent = await _context.Students
            .FirstOrDefaultAsync(s => s.StudentId == student.StudentId);

        if (existingStudent == null)
        {
            throw new InvalidOperationException(
                "Student record was not found.");
        }

        // Prevent duplicate student numbers.
        bool duplicateNumber = await _context.Students
            .AnyAsync(s =>
                s.StudentNumber == student.StudentNumber &&
                s.StudentId != student.StudentId);

        if (duplicateNumber)
        {
            throw new InvalidOperationException(
                "This student number already belongs to another student.");
        }

        // Prevent duplicate email addresses.
        bool duplicateEmail = await _context.Students
            .AnyAsync(s =>
                s.Email == student.Email &&
                s.StudentId != student.StudentId);

        if (duplicateEmail)
        {
            throw new InvalidOperationException(
                "This email address already belongs to another student.");
        }

        // Update the student's personal and academic details.
        existingStudent.StudentNumber = student.StudentNumber;
        existingStudent.FullName = student.FullName;
        existingStudent.Email = student.Email;
        existingStudent.Phone = student.Phone;
        existingStudent.DateOfBirth = student.DateOfBirth;
        existingStudent.Address = student.Address;
        existingStudent.AdmissionDate = student.AdmissionDate;
        existingStudent.IsActive = student.IsActive;
        existingStudent.ProgrammeId = student.ProgrammeId;

        // Preserve or update the profile picture.
        existingStudent.ProfilePicturePath = student.ProfilePicturePath;

        await _context.SaveChangesAsync();
    }

    /// <summary>
    /// Deactivates a student without permanently removing
    /// their academic history.
    /// </summary>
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

    /// <summary>
    /// Permanently deletes a student only when they have
    /// no academic enrolment records.
    /// </summary>
    public async Task DeleteStudentAsync(int studentId)
    {
        if (studentId <= 0)
        {
            throw new InvalidOperationException(
                "A valid student ID is required.");
        }

        var student = await _context.Students
            .FirstOrDefaultAsync(s => s.StudentId == studentId);

        if (student == null)
        {
            throw new InvalidOperationException(
                "Student record was not found.");
        }

        // Protect the student's academic history.
        bool hasEnrollments = await _context.Enrollments
            .AnyAsync(e => e.StudentId == studentId);

        if (hasEnrollments)
        {
            throw new InvalidOperationException(
                "This student has academic records and cannot be permanently deleted. Please deactivate the student instead.");
        }

        _context.Students.Remove(student);

        await _context.SaveChangesAsync();
    }

    /// <summary>
    /// Retrieves all available programmes for the student form.
    /// </summary>
    public async Task<List<Programme>> GetAllProgrammesAsync()
    {
        return await _context.Programmes
            .AsNoTracking()
            .OrderBy(p => p.ProgrammeName)
            .ToListAsync();
    }
}
