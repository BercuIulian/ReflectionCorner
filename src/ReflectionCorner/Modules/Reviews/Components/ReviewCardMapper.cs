using ReflectionCorner.Modules.Reviews.Models;
using ReflectionCorner.Shared.Components;

namespace ReflectionCorner.Modules.Reviews.Components;

/// <summary>Maps Reviews module DTOs to the shared, module-agnostic <see cref="ReviewCardModel"/>.</summary>
public static class ReviewCardMapper
{
    public static ReviewCardModel ToCard(this ReviewListItem item) => new(
        item.Id,
        item.Title,
        ToKind(item.Type),
        item.Type == ReviewType.TVShow ? "TV Show" : item.TypeName,
        item.Rating,
        item.Content,
        item.Username,
        item.CreatedAt,
        item.IsPublic);

    public static ReviewCardKind ToKind(ReviewType type) => type switch
    {
        ReviewType.Movie => ReviewCardKind.Movie,
        ReviewType.TVShow => ReviewCardKind.TvShow,
        ReviewType.Episode => ReviewCardKind.Episode,
        _ => ReviewCardKind.Custom,
    };
}
