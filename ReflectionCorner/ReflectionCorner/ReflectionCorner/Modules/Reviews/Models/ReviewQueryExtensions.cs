namespace ReflectionCorner.Modules.Reviews.Models;

/// <summary>The single source of truth for who may see which reviews.</summary>
public static class ReviewQueryExtensions
{
    /// <summary>
    /// Reviews visible to <paramref name="currentUserId"/>: their own reviews (public or private),
    /// plus public reviews written by users with a public profile. Used by Search.
    /// </summary>
    public static IQueryable<Review> VisibleTo(this IQueryable<Review> query, int currentUserId) =>
        query.Where(r => (r.IsPublic || r.UserId == currentUserId)
                         && (r.User!.IsPublic || r.UserId == currentUserId));

    /// <summary>Public reviews by users with a public profile only (own private reviews excluded). Used by Latest.</summary>
    public static IQueryable<Review> PublicOnly(this IQueryable<Review> query) =>
        query.Where(r => r.IsPublic && r.User!.IsPublic);
}
