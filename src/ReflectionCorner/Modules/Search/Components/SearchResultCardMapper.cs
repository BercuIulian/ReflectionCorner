using ReflectionCorner.Modules.Reviews.Components;
using ReflectionCorner.Modules.Reviews.Models;
using ReflectionCorner.Modules.Search.Models;
using ReflectionCorner.Shared.Components;

namespace ReflectionCorner.Modules.Search.Components;

/// <summary>Maps search results to the shared <see cref="ReviewCardModel"/>.</summary>
public static class SearchResultCardMapper
{
    // Search results carry no visibility, so IsPublic stays null and the card shows author + date only.
    public static ReviewCardModel ToCard(this SearchResult result) => new(
        result.Id,
        result.Title,
        ReviewCardMapper.ToKind(result.ReviewType),
        result.ReviewType == ReviewType.TVShow ? "TV Show" : result.ReviewTypeName,
        result.Rating,
        result.Content,
        result.Username,
        result.CreatedAt,
        null);
}
