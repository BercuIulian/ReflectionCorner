using System.ComponentModel.DataAnnotations;

namespace ReflectionCorner.Modules.ReviewTypes.Models;

public sealed record ReviewTypeDto(int Id, string Name, string? Description, DateTime CreatedAt);

/// <summary>Add form for a custom review type.</summary>
public sealed class CreateReviewTypeRequest
{
    [Required]
    [StringLength(50)]
    public string Name { get; set; } = "";

    [StringLength(200)]
    public string? Description { get; set; }
}

/// <summary>Edit form for a custom review type (only the name can change).</summary>
public sealed class UpdateReviewTypeRequest
{
    [Required]
    [StringLength(50)]
    public string Name { get; set; } = "";
}

/// <summary>Outcome of a review type operation; <see cref="Error"/> is a user-facing message.</summary>
public sealed record ReviewTypeResult(bool Succeeded, string? Error = null)
{
    public static ReviewTypeResult Success() => new(true);
    public static ReviewTypeResult Failure(string error) => new(false, error);
}
