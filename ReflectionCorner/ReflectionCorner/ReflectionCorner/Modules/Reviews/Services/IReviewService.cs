using ReflectionCorner.Modules.Reviews.Models;

namespace ReflectionCorner.Modules.Reviews.Services;

public interface IReviewService
{
    /// <summary>The review as an editable form, or null when it does not exist or is not owned by the user.</summary>
    Task<ReviewFormModel?> GetForEditAsync(int reviewId, int userId, CancellationToken ct = default);

    /// <summary>Creates (Id null) or updates (Id set, owner only) a review after validating it.</summary>
    Task<ReviewSaveResult> SaveAsync(int userId, ReviewFormModel form, CancellationToken ct = default);

    Task<IReadOnlyList<ReviewListItem>> GetMineAsync(int userId, CancellationToken ct = default);

    /// <summary>The user's TV show reviews, used as parents for new episodes.</summary>
    Task<IReadOnlyList<TvShowOption>> GetMyTvShowsAsync(int userId, CancellationToken ct = default);

    /// <summary>Deletes an owned review. Episodes of a deleted TV show are kept, detached from it.</summary>
    Task<ReviewDeleteOutcome> DeleteAsync(int reviewId, int userId, CancellationToken ct = default);

    /// <summary>
    /// Public reviews by public users. <paramref name="filter"/>: "" (all), Movie, TVShow, Episode, Custom.
    /// <paramref name="sort"/>: newest (default), oldest, rating.
    /// </summary>
    Task<IReadOnlyList<ReviewListItem>> GetLatestAsync(string? filter, string? sort, int take = 3, CancellationToken ct = default);
}
