using System.ComponentModel.DataAnnotations;

namespace ReflectionCorner.Modules.Accounts.Models;

/// <summary>Sign-up form. Validation rules and messages match the original SignUp page.</summary>
public sealed class RegisterRequest
{
    [Required]
    [StringLength(50, MinimumLength = 3, ErrorMessage = "Username must be between 3 and 50 characters")]
    public string Username { get; set; } = "";

    [Required]
    [EmailAddress(ErrorMessage = "Please enter a valid email address")]
    [StringLength(100)]
    public string Email { get; set; } = "";

    [Required]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Password must be at least 6 characters")]
    public string Password { get; set; } = "";

    [Required]
    [Compare(nameof(Password), ErrorMessage = "Passwords do not match")]
    public string ConfirmPassword { get; set; } = "";
}

/// <summary>Login form. Validation messages match the original Login page.</summary>
public sealed class LoginRequest
{
    [Required(ErrorMessage = "Username is required")]
    public string Username { get; set; } = "";

    [Required(ErrorMessage = "Password is required")]
    public string Password { get; set; } = "";
}

/// <summary>Editable profile fields (username, email and password are not editable here).</summary>
public sealed class UpdateProfileRequest
{
    [StringLength(50)]
    public string? FirstName { get; set; }

    [StringLength(50)]
    public string? LastName { get; set; }

    [StringLength(20)]
    public string? Contact { get; set; }

    public bool IsPublic { get; set; }
}

public sealed record ProfileDto(
    int Id,
    string Username,
    string Email,
    string? FirstName,
    string? LastName,
    string? Contact,
    bool IsPublic);

public sealed record UserSummary(int Id, string Username, string Email);

/// <summary>Outcome of an account operation; <see cref="Error"/> is a user-facing message.</summary>
public sealed record AccountResult(bool Succeeded, string? Error = null)
{
    public static AccountResult Success() => new(true);
    public static AccountResult Failure(string error) => new(false, error);
}
