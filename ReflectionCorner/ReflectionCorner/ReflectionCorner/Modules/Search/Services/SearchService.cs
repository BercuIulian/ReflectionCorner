using Microsoft.EntityFrameworkCore;
using ReflectionCorner.Infrastructure.Data;
using ReflectionCorner.Modules.Reviews.Models;
using ReflectionCorner.Modules.Search.Models;

namespace ReflectionCorner.Modules.Search.Services;

internal sealed class SearchService(
    IDbContextFactory<ApplicationDbContext> dbFactory,
    ILogger<SearchService> logger) : ISearchService
{
    public async Task<List<SearchResult>> SearchReviewsAsync(SearchCriteria criteria, int currentUserId, CancellationToken ct = default)
    {
        if (!criteria.HasCriteria)
            return [];

        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var query = db.Reviews.AsNoTracking().VisibleTo(currentUserId);

        // Filter by review title (case-insensitive substring)
        if (!string.IsNullOrWhiteSpace(criteria.ReviewTitle))
        {
            var title = criteria.ReviewTitle.ToLower();
            query = query.Where(r => r.Title.ToLower().Contains(title));
        }

        // Filter by username (case-insensitive substring)
        if (!string.IsNullOrWhiteSpace(criteria.Username))
        {
            var username = criteria.Username.ToLower();
            query = query.Where(r => r.User!.Username.ToLower().Contains(username));
        }

        // Filter by review type. Built-in types match when the typed text is part of the type name
        // ("mov" finds movies); custom types match when their name contains the typed text.
        if (!string.IsNullOrWhiteSpace(criteria.ReviewType))
        {
            var typeFilter = criteria.ReviewType.ToLower();
            query = query.Where(r =>
                (r.Type == ReviewType.Movie && "movie".Contains(typeFilter)) ||
                (r.Type == ReviewType.TVShow && ("tvshow".Contains(typeFilter) || "tv show".Contains(typeFilter))) ||
                (r.Type == ReviewType.Episode && "episode".Contains(typeFilter)) ||
                (r.Type == ReviewType.Custom && r.CustomReviewType != null &&
                 r.CustomReviewType.Name.ToLower().Contains(typeFilter)));
        }

        var results = await query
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
            "[SearchService.SearchReviewsAsync] User {UserId} searched (title={HasTitle}, username={HasUsername}, type={HasType}) -> {Count} results",
            currentUserId,
            !string.IsNullOrWhiteSpace(criteria.ReviewTitle),
            !string.IsNullOrWhiteSpace(criteria.Username),
            !string.IsNullOrWhiteSpace(criteria.ReviewType),
            results.Count);

        return results;
    }
}
