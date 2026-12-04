using System.ComponentModel.DataAnnotations;

namespace ReflectionCorner.Modules.Reviews.Models;

/// <summary>Add/edit form. For episodes <see cref="Title"/> holds only the episode name.</summary>
public sealed class ReviewFormModel
{
    public int? Id { get; set; }

    public ReviewType Type { get; set; } = ReviewType.None;

    public int? CustomReviewTypeId { get; set; }

    /// <summary>The TV show review an episode belongs to.</summary>
    public int? ParentId { get; set; }

    [Required]
    [StringLength(100)]
    public string Title { get; set; } = "";

    public int? EpisodeNumber { get; set; }

    public string? Content { get; set; }

    public int? Rating { get; set; }

    public bool IsPublic { get; set; } = true;
}

/// <summary>A review card in My Reviews / Latest.</summary>
public sealed record ReviewListItem(
    int Id,
    string Title,
    ReviewType Type,
    string TypeName,
    int? Rating,
    string? Content,
    DateTime CreatedAt,
    bool IsPublic,
    string Username);

public sealed record TvShowOption(int Id, string Title);

public sealed record ReviewSaveResult(bool Succeeded, string? Error = null, int? ReviewId = null)
{
    public static ReviewSaveResult Success(int reviewId) => new(true, ReviewId: reviewId);
    public static ReviewSaveResult Failure(string error) => new(false, error);
}

public enum ReviewDeleteOutcome
{
    Deleted,
    NotFound,
}
