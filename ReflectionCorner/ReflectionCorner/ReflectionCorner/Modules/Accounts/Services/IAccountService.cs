using ReflectionCorner.Modules.Accounts.Models;

namespace ReflectionCorner.Modules.Accounts.Services;

public interface IAccountService
{
    Task<AccountResult> RegisterAsync(RegisterRequest request, CancellationToken ct = default);

    /// <summary>Exact (case-sensitive) username match; returns null on bad credentials.</summary>
    Task<UserSummary?> ValidateCredentialsAsync(string username, string password, CancellationToken ct = default);

    Task<UserSummary?> GetUserSummaryAsync(int userId, CancellationToken ct = default);

    Task<ProfileDto?> GetProfileAsync(int userId, CancellationToken ct = default);

    Task<AccountResult> UpdateProfileAsync(int userId, UpdateProfileRequest request, CancellationToken ct = default);

    Task<bool> VerifyPasswordAsync(int userId, string password, CancellationToken ct = default);

    /// <summary>Deletes the user with all their reviews and custom review types after re-checking the password.</summary>
    Task<AccountResult> DeleteAccountAsync(int userId, string password, CancellationToken ct = default);
}
