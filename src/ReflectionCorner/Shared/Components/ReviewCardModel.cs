namespace ReflectionCorner.Shared.Components;

/// <summary>
/// UI-only input for <see cref="ReviewCard"/>. Each module maps its own DTO to this type,
/// so Shared/ never depends on Modules/* (ARCHITECTURE.md dependency rules).
/// </summary>
/// <param name="IsPublic">Null when the source has no visibility information (search results).</param>
public sealed record ReviewCardModel(
    int Id,
    string Title,
    ReviewCardKind Kind,
    string TypeName,
    int? Rating,
    string? Excerpt,
    string Author,
    DateTime CreatedAt,
    bool? IsPublic);

public enum ReviewCardKind
{
    Movie,
    TvShow,
    Episode,
    Custom,
}

public enum ReviewCardVariant
{
    /// <summary>Public feed: author + date in the footer.</summary>
    Feed,

    /// <summary>The current user's own review: visibility + date, optional Edit/Delete.</summary>
    Mine,

    /// <summary>Search result: author + date (no visibility information available).</summary>
    Search,
}
