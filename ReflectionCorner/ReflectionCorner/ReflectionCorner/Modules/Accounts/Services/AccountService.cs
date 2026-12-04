using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ReflectionCorner.Infrastructure.Data;
using ReflectionCorner.Modules.Accounts.Models;

namespace ReflectionCorner.Modules.Accounts.Services;

internal sealed class AccountService(
    IDbContextFactory<ApplicationDbContext> dbFactory,
    IPasswordHasher<User> passwordHasher,
    ILogger<AccountService> logger) : IAccountService
{
    internal const string UsernameTaken = "This username is already taken. Please choose a different one.";
    internal const string EmailTaken = "This email is already registered. Please use a different email or try logging in.";
    internal const string SignUpFailed = "An error occurred while signing up. Please try again.";
    internal const string IncorrectPassword = "Incorrect password. Please try again.";
    internal const string UserNotFound = "Account not found.";

    public async Task<AccountResult> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);

        // Same order as the original page: username first, then email (exact match).
        if (await db.Users.AnyAsync(u => u.Username == request.Username, ct))
        {
            logger.LogWarning("[AccountService.RegisterAsync] Username {Username} already taken", request.Username);
            return AccountResult.Failure(UsernameTaken);
        }

        if (await db.Users.AnyAsync(u => u.Email == request.Email, ct))
        {
            logger.LogWarning("[AccountService.RegisterAsync] Email already registered for attempted username {Username}", request.Username);
            return AccountResult.Failure(EmailTaken);
        }

        var user = new User
        {
            Username = request.Username,
            Email = request.Email,
        };
        user.Password = passwordHasher.HashPassword(user, request.Password);
        db.Users.Add(user);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex)
        {
            // A concurrent sign-up may have taken the username/email between the check and the insert.
            await using var checkDb = await dbFactory.CreateDbContextAsync(ct);
            if (await checkDb.Users.AnyAsync(u => u.Username == request.Username, ct))
                return AccountResult.Failure(UsernameTaken);
            if (await checkDb.Users.AnyAsync(u => u.Email == request.Email, ct))
                return AccountResult.Failure(EmailTaken);

            logger.LogError(ex, "[AccountService.RegisterAsync] Failed to create user {Username}", request.Username);
            return AccountResult.Failure(SignUpFailed);
        }

        logger.LogInformation("[AccountService.RegisterAsync] User {UserId} registered", user.Id);
        return AccountResult.Success();
    }

    public async Task<UserSummary?> ValidateCredentialsAsync(string username, string password, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var user = await db.Users.FirstOrDefaultAsync(u => u.Username == username, ct);
        if (user is null || !await CheckPasswordAsync(db, user, password, ct))
        {
            logger.LogWarning("[AccountService.ValidateCredentialsAsync] Failed login for username {Username}", username);
            return null;
        }

        logger.LogInformation("[AccountService.ValidateCredentialsAsync] User {UserId} authenticated", user.Id);
        return new UserSummary(user.Id, user.Username, user.Email);
    }

    public async Task<UserSummary?> GetUserSummaryAsync(int userId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new UserSummary(u.Id, u.Username, u.Email))
            .FirstOrDefaultAsync(ct);
    }

    public async Task<ProfileDto?> GetProfileAsync(int userId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new ProfileDto(u.Id, u.Username, u.Email, u.FirstName, u.LastName, u.Contact, u.IsPublic))
            .FirstOrDefaultAsync(ct);
    }

    public async Task<AccountResult> UpdateProfileAsync(int userId, UpdateProfileRequest request, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null)
        {
            logger.LogWarning("[AccountService.UpdateProfileAsync] User {UserId} not found", userId);
            return AccountResult.Failure(UserNotFound);
        }

        user.FirstName = NullIfEmpty(request.FirstName);
        user.LastName = NullIfEmpty(request.LastName);
        user.Contact = NullIfEmpty(request.Contact);
        user.IsPublic = request.IsPublic;
        await db.SaveChangesAsync(ct);

        logger.LogInformation("[AccountService.UpdateProfileAsync] User {UserId} updated profile (IsPublic={IsPublic})", userId, user.IsPublic);
        return AccountResult.Success();
    }

    public async Task<bool> VerifyPasswordAsync(int userId, string password, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);
        var ok = user is not null && await CheckPasswordAsync(db, user, password, ct);
        if (!ok)
            logger.LogWarning("[AccountService.VerifyPasswordAsync] Password verification failed for user {UserId}", userId);
        return ok;
    }

    public async Task<AccountResult> DeleteAccountAsync(int userId, string password, CancellationToken ct = default)
    {
        if (!await VerifyPasswordAsync(userId, password, ct))
            return AccountResult.Failure(IncorrectPassword);

        await using var db = await dbFactory.CreateDbContextAsync(ct);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        try
        {
            var ownReviewIds = db.Reviews.Where(r => r.UserId == userId).Select(r => r.Id);
            var ownTypeIds = db.CustomReviewTypes.Where(t => t.UserId == userId).Select(t => t.Id);

            // Other users' reviews must not keep pointing at rows that are about to disappear.
            await db.Reviews
                .Where(r => r.UserId != userId && r.ParentId != null && ownReviewIds.Contains(r.ParentId.Value))
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.ParentId, (int?)null), ct);
            await db.Reviews
                .Where(r => r.UserId != userId && r.CustomReviewTypeId != null && ownTypeIds.Contains(r.CustomReviewTypeId.Value))
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.CustomReviewTypeId, (int?)null), ct);

            // Episodes first (they reference the user's TV shows), then the remaining reviews.
            var deletedReviews = await db.Reviews.Where(r => r.UserId == userId && r.ParentId != null).ExecuteDeleteAsync(ct);
            deletedReviews += await db.Reviews.Where(r => r.UserId == userId).ExecuteDeleteAsync(ct);
            var deletedTypes = await db.CustomReviewTypes.Where(t => t.UserId == userId).ExecuteDeleteAsync(ct);
            await db.Users.Where(u => u.Id == userId).ExecuteDeleteAsync(ct);

            await transaction.CommitAsync(ct);
            logger.LogInformation(
                "[AccountService.DeleteAccountAsync] User {UserId} deleted with {ReviewCount} reviews and {TypeCount} review types",
                userId, deletedReviews, deletedTypes);
            return AccountResult.Success();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "[AccountService.DeleteAccountAsync] Failed to delete user {UserId}", userId);
            throw;
        }
    }

    /// <summary>
    /// Verifies a password against the stored value. Accounts created before hashing still hold
    /// the plain-text password; those are accepted once and immediately re-hashed.
    /// </summary>
    private async Task<bool> CheckPasswordAsync(ApplicationDbContext db, User user, string password, CancellationToken ct)
    {
        if (IsHashed(user.Password))
        {
            var result = passwordHasher.VerifyHashedPassword(user, user.Password, password);
            if (result == PasswordVerificationResult.SuccessRehashNeeded)
                await RehashAsync(db, user, password, ct);
            return result != PasswordVerificationResult.Failed;
        }

        var matches = CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(user.Password), Encoding.UTF8.GetBytes(password));
        if (matches)
        {
            await RehashAsync(db, user, password, ct);
            logger.LogInformation("[AccountService.CheckPasswordAsync] Migrated legacy plain-text password for user {UserId}", user.Id);
        }
        return matches;
    }

    private async Task RehashAsync(ApplicationDbContext db, User user, string password, CancellationToken ct)
    {
        user.Password = passwordHasher.HashPassword(user, password);
        await db.SaveChangesAsync(ct);
    }

    /// <summary>ASP.NET Core Identity V3 hashes are base64 strings whose first byte is 0x01.</summary>
    internal static bool IsHashed(string stored)
    {
        if (string.IsNullOrEmpty(stored) || stored.Length < 60)
            return false;

        var buffer = new byte[stored.Length];
        return Convert.TryFromBase64String(stored, buffer, out var written) && written > 13 && buffer[0] == 0x01;
    }

    private static string? NullIfEmpty(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
