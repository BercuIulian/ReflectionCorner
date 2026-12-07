using ReflectionCorner.Modules.Search.Models;

namespace ReflectionCorner.Modules.Search.Services;

public interface ISearchService
{
    /// <summary>
    /// Reviews visible to <paramref name="currentUserId"/> matching every filled criterion, newest first.
    /// Returns an empty list when no criterion is filled.
    /// </summary>
    Task<List<SearchResult>> SearchReviewsAsync(SearchCriteria criteria, int currentUserId, CancellationToken ct = default);
}
