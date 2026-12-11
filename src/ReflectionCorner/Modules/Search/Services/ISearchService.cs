using ReflectionCorner.Modules.Search.Models;

namespace ReflectionCorner.Modules.Search.Services;

public interface ISearchService
{
    /// <summary>
    /// Reviews visible to <paramref name="currentUserId"/> matching every filled criterion, newest first.
    /// Returns an empty list when no criterion is filled.
    /// </summary>
    /// <remarks>
    /// Title and author ignore case and diacritics; the type also accepts small typos
    /// (see <see cref="SearchText"/>).
    /// </remarks>
    Task<List<SearchResult>> SearchReviewsAsync(SearchCriteria criteria, int currentUserId, CancellationToken ct = default);}
