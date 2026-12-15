using Microsoft.EntityFrameworkCore;
using ReflectionCorner.Infrastructure.Data;
using ReflectionCorner.Modules.Reviews.Models;
using ReflectionCorner.Modules.Search.Models;

namespace ReflectionCorner.Modules.Search.Services;

internal sealed class SearchService(
    IDbContextFactory<ApplicationDbContext> dbFactory,
    ILogger<SearchService> logger) : ISearchService
{
    /// <summary>Display names of the built-in types, matched by the type filter.</summary>
    private static readonly (ReviewType Type, string Name)[] BuiltInTypes =
    [
        (ReviewType.Movie, "Movie"),
        (ReviewType.TVShow, "TV Show"),
        (ReviewType.Episode, "Episode"),
    ];

    public async Task<List<SearchResult>> SearchReviewsAsync(SearchCriteria criteria, int currentUserId, CancellationToken ct = default)
    {
        if (!criteria.HasCriteria)
            return [];

        await using var db = await dbFactory.CreateDbContextAsync(ct);

        // Matching ignores diacritics and (for types) small typos, which SQL LIKE cannot do without
        // database extensions. So the visible reviews are matched in memory on a light projection,
        // then only the matching reviews are loaded in full.
        var candidates = await db.Reviews.AsNoTracking()
            .VisibleTo(currentUserId)
            .Select(r => new
            {
                r.Id,
                r.Title,
                r.User!.Username,
                r.Type,
                CustomTypeName = r.CustomReviewType != null ? r.CustomReviewType.Name : null,
            })
            .ToListAsync(ct);

        var matchingIds = candidates
            .Where(r => string.IsNullOrWhiteSpace(criteria.ReviewTitle) || SearchText.Contains(r.Title, criteria.ReviewTitle))
            .Where(r => string.IsNullOrWhiteSpace(criteria.Username) || SearchText.Contains(r.Username, criteria.Username))
            .Where(r => string.IsNullOrWhiteSpace(criteria.ReviewType) || MatchesType(r.Type, r.CustomTypeName, criteria.ReviewType))
            .Select(r => r.Id)
            .ToList();

        var results = matchingIds.Count == 0
            ? []
            : await db.Reviews.AsNoTracking()
                .Where(r => matchingIds.Contains(r.Id))
                .OrderByDescending(r => r.CreatedAt)
                .Select(r => new SearchResult
                {
                    Id = r.Id,
                    Title = r.Title,
                    Content = r.Content,
                    Rating = r.Rating,
                    CreatedAt = r.CreatedAt,
                    Username = r.User!.Username,
                    ReviewType = r.Type,
                    ReviewTypeName = r.Type == ReviewType.Custom && r.CustomReviewType != null
                        ? r.CustomReviewType.Name
                        : r.Type.ToString()
                })
                .ToListAsync(ct);

        logger.LogInformation(
            "[SearchService.SearchReviewsAsync] User {UserId} searched (title={HasTitle}, username={HasUsername}, type={HasType}) -> {Count} of {Candidates} visible reviews",
            currentUserId,
            !string.IsNullOrWhiteSpace(criteria.ReviewTitle),
            !string.IsNullOrWhiteSpace(criteria.Username),
            !string.IsNullOrWhiteSpace(criteria.ReviewType),
            results.Count,
            candidates.Count);

        return results;
    }

    private static bool MatchesType(ReviewType type, string? customTypeName, string query)
    {
        if (type == ReviewType.Custom)
            return SearchText.MatchesTypeName(customTypeName, query);

        var builtInName = BuiltInTypes.FirstOrDefault(t => t.Type == type).Name;
        return SearchText.MatchesTypeName(builtInName, query);
    }
}
