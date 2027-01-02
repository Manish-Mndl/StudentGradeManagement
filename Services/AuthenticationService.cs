
using Microsoft.EntityFrameworkCore;
using StudentGradeManagement.Data;
using StudentGradeManagement.Models;
using StudentGradeManagement.Authentication;
using System.Security.Cryptography;

namespace StudentGradeManagement.Services;

public class AuthenticationService
{
    private readonly ApplicationDbContext _context;
    private readonly CustomAuthenticationStateProvider _authProvider;

    private const int Iterations = 210000;
    private const int SaltSize = 16;
    private const int HashSize = 32;

    public AuthenticationService(
        ApplicationDbContext context,
        CustomAuthenticationStateProvider authProvider)
    {
        _context = context;
        _authProvider = authProvider;
    }

    public async Task<bool> HasUsersAsync()
    {
        return await _context.ApplicationUsers.AnyAsync();
    }

    private static string HashPassword(string password)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);

        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            Iterations,
            HashAlgorithmName.SHA256,
            HashSize
        );

        return $"PBKDF2-SHA256${Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    private static bool VerifyPassword(string password, string storedHash)
    {
        try
        {
            string[] parts = storedHash.Split('$');

            if (parts.Length != 4 || parts[0] != "PBKDF2-SHA256")
                return false;

            int iterations = int.Parse(parts[1]);
            byte[] salt = Convert.FromBase64String(parts[2]);
            byte[] expectedHash = Convert.FromBase64String(parts[3]);

            byte[] actualHash = Rfc2898DeriveBytes.Pbkdf2(
                password,
                salt,
                iterations,
                HashAlgorithmName.SHA256,
                expectedHash.Length
            );

            return CryptographicOperations.FixedTimeEquals(
                actualHash,
                expectedHash
            );
        }
        catch
        {
            return false;
        }
    }

    private static bool IsValidPin(string pin)
    {
        return !string.IsNullOrWhiteSpace(pin)
            && pin.Length >= 4
            && pin.Length <= 6
            && pin.All(char.IsAsciiDigit);
    }

    public async Task<bool> SetupInitialAdminAsync(
        string username,
        string email,
        string password)
    {
        if (await _context.ApplicationUsers.AnyAsync())
            return false;

        username = username.Trim().ToLowerInvariant();
        email = email.Trim().ToLowerInvariant();

        if (string.IsNullOrWhiteSpace(username) ||
            string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(password) ||
            password.Length < 8)
            return false;

        var user = new ApplicationUser
        {
            Username = username,
            Email = email,
            PasswordHash = HashPassword(password),
            Role = "Administrator",
            IsActive = true,
            CreatedAt = DateTime.Now
        };

        _context.ApplicationUsers.Add(user);

        await _context.SaveChangesAsync();

        return true;
    }

    public async Task<bool> LoginAsync(
        string username,
        string password)
    {
        username = username.Trim().ToLowerInvariant();

        var user = await _context.ApplicationUsers
            .FirstOrDefaultAsync(u => u.Username == username);

        if (user == null || !user.IsActive)
            return false;

        if (!VerifyPassword(password, user.PasswordHash))
            return false;

        _authProvider.SignIn(user.Username);

        return true;
    }

    public void Logout()
    {
        _authProvider.SignOut();
    }

    public async Task<bool> ChangePasswordAsync(
        string username,
        string currentPassword,
        string newPassword)
    {
        username = username.Trim().ToLowerInvariant();

        var user = await _context.ApplicationUsers
            .FirstOrDefaultAsync(u => u.Username == username);

        if (user == null || !user.IsActive)
            return false;

        if (!VerifyPassword(currentPassword, user.PasswordHash))
            return false;

        if (string.IsNullOrWhiteSpace(newPassword) ||
            newPassword.Length < 8)
            return false;

        user.PasswordHash = HashPassword(newPassword);

        await _context.SaveChangesAsync();

        return true;
    }

    // Set or change the security PIN after confirming account password.
    public async Task<bool> SetSecurityPinAsync(
        string username,
        string accountPassword,
        string newPin)
    {
        username = username.Trim().ToLowerInvariant();

        var user = await _context.ApplicationUsers
            .FirstOrDefaultAsync(u => u.Username == username);

        if (user == null || !user.IsActive)
            return false;

        if (!VerifyPassword(accountPassword, user.PasswordHash))
            return false;

        if (!IsValidPin(newPin))
            return false;

        user.PinHash = HashPassword(newPin);

        await _context.SaveChangesAsync();

        return true;
    }

    // Check whether a security PIN has been configured.
    public async Task<bool> HasSecurityPinAsync(string username)
    {
        username = username.Trim().ToLowerInvariant();

        var user = await _context.ApplicationUsers
            .FirstOrDefaultAsync(u => u.Username == username);

        return user != null &&
               user.IsActive &&
               !string.IsNullOrWhiteSpace(user.PinHash);
    }

    // Verify the security PIN.
    public async Task<bool> VerifySecurityPinAsync(
        string username,
        string pin)
    {
        username = username.Trim().ToLowerInvariant();

        var user = await _context.ApplicationUsers
            .FirstOrDefaultAsync(u => u.Username == username);

        if (user == null ||
            !user.IsActive ||
            string.IsNullOrWhiteSpace(user.PinHash) ||
            !IsValidPin(pin))
            return false;

        return VerifyPassword(pin, user.PinHash);
    }

    // Recover or reset PIN using the account password.
    public async Task<bool> ResetSecurityPinAsync(
        string username,
        string accountPassword,
        string newPin)
    {
        return await SetSecurityPinAsync(
            username,
            accountPassword,
            newPin
        );
    }
}
