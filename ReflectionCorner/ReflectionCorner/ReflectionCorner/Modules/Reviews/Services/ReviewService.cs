using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using ReflectionCorner.Infrastructure.Data;
using ReflectionCorner.Modules.Reviews.Models;
using ReflectionCorner.Modules.ReviewTypes.Services;

namespace ReflectionCorner.Modules.Reviews.Services;

internal sealed partial class ReviewService(
    IDbContextFactory<ApplicationDbContext> dbFactory,
    IReviewTypeService reviewTypes,
    ILogger<ReviewService> logger) : IReviewService
{
    internal const int MaxTitleLength = 100;
    internal const string ReviewNotFound = "Review not found.";

    public async Task<ReviewFormModel?> GetForEditAsync(int reviewId, int userId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var review = await db.Reviews.AsNoTracking().FirstOrDefaultAsync(r => r.Id == reviewId, ct);
        if (review is null)
            return null;

        if (review.UserId != userId)
        {
            logger.LogWarning("[ReviewService.GetForEditAsync] User {UserId} tried to open review {ReviewId} owned by another user", userId, reviewId);
            return null;
        }

        var form = new ReviewFormModel
        {
            Id = review.Id,
            Type = review.Type,
            CustomReviewTypeId = review.CustomReviewTypeId,
            ParentId = review.ParentId,
            Title = review.Title,
            EpisodeNumber = review.EpisodeNumber,
            Content = review.Content,
            Rating = review.Rating,
            IsPublic = review.IsPublic,
        };

        // Episodes are edited as number + name; the stored title is "Episode N: Name".
        if (review.Type == ReviewType.Episode && review.EpisodeNumber is int number)
        {
            var prefix = EpisodePrefix(number);
            if (review.Title.StartsWith(prefix, StringComparison.Ordinal))
                form.Title = review.Title[prefix.Length..];
            else
                form.EpisodeNumber = null; // title was edited by hand in the past; keep it as-is
        }

        return form;
    }

    public async Task<ReviewSaveResult> SaveAsync(int userId, ReviewFormModel form, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);

        Review? existing = null;
        if (form.Id is int reviewId)
        {
            existing = await db.Reviews.FirstOrDefaultAsync(r => r.Id == reviewId, ct);
            if (existing is null || existing.UserId != userId)
            {
                logger.LogWarning("[ReviewService.SaveAsync] User {UserId} cannot update review {ReviewId} (missing or not owned)", userId, reviewId);
                return ReviewSaveResult.Failure(ReviewNotFound);
            }
        }

        // Type, parent and custom type are fixed once a review exists (the edit form does not show them).
        var type = existing?.Type ?? form.Type;
        var isCreate = existing is null;

        // An episode that already has a number must keep one; otherwise the "Episode N: " prefix would be lost.
        // Legacy episodes without a parsed number stay editable as a plain title.
        var requireEpisodeNumber = type == ReviewType.Episode && (isCreate || existing!.EpisodeNumber is not null);

        var error = await ValidateAsync(db, userId, form, type, isCreate, requireEpisodeNumber, ct);
        if (error is not null)
        {
            logger.LogWarning("[ReviewService.SaveAsync] Validation failed for user {UserId}, type {Type}: {Error}", userId, type, error);
            return ReviewSaveResult.Failure(error);
        }

        var title = BuildTitle(type, form);
        var review = existing ?? new Review { UserId = userId, Type = type, CreatedAt = DateTime.UtcNow };

        review.Title = title;
        review.Content = form.Content;
        review.Rating = form.Rating;
        review.IsPublic = form.IsPublic;
        review.EpisodeNumber = type == ReviewType.Episode ? form.EpisodeNumber : null;

        if (isCreate)
        {
            review.CustomReviewTypeId = type == ReviewType.Custom ? form.CustomReviewTypeId : null;
            review.ParentId = type == ReviewType.Episode ? form.ParentId : null;
            db.Reviews.Add(review);
        }

        await db.SaveChangesAsync(ct);
        logger.LogInformation(
            "[ReviewService.SaveAsync] Review {ReviewId} {Action} by user {UserId} (type {Type})",
            review.Id, isCreate ? "created" : "updated", userId, type);
        return ReviewSaveResult.Success(review.Id);
    }

    public async Task<IReadOnlyList<ReviewListItem>> GetMineAsync(int userId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await ToListItems(db.Reviews.AsNoTracking()
                .Where(r => r.UserId == userId)
                .OrderByDescending(r => r.CreatedAt))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<TvShowOption>> GetMyTvShowsAsync(int userId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.Reviews.AsNoTracking()
            .Where(r => r.Type == ReviewType.TVShow && r.UserId == userId)
            .OrderBy(r => r.Title)
            .Select(r => new TvShowOption(r.Id, r.Title))
            .ToListAsync(ct);
    }

    public async Task<ReviewDeleteOutcome> DeleteAsync(int reviewId, int userId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var review = await db.Reviews.FirstOrDefaultAsync(r => r.Id == reviewId, ct);
        if (review is null || review.UserId != userId)
        {
            if (review is not null)
                logger.LogWarning("[ReviewService.DeleteAsync] User {UserId} tried to delete review {ReviewId} owned by another user", userId, reviewId);
            return ReviewDeleteOutcome.NotFound;
        }

        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        // Same observable result as before: episodes of a deleted TV show survive without a parent.
        var detached = await db.Reviews
            .Where(r => r.ParentId == reviewId)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.ParentId, (int?)null), ct);

        db.Reviews.Remove(review);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        logger.LogInformation(
            "[ReviewService.DeleteAsync] Review {ReviewId} deleted by user {UserId} ({DetachedCount} episodes detached)",
            reviewId, userId, detached);
        return ReviewDeleteOutcome.Deleted;
    }

    public async Task<IReadOnlyList<ReviewListItem>> GetLatestAsync(string? filter, string? sort, int take = 3, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var query = db.Reviews.AsNoTracking().PublicOnly();

        query = filter switch
        {
            "Movie" => query.Where(r => r.Type == ReviewType.Movie),
            "TVShow" => query.Where(r => r.Type == ReviewType.TVShow),
            "Episode" => query.Where(r => r.Type == ReviewType.Episode),
            "Custom" => query.Where(r => r.Type == ReviewType.Custom),
            _ => query,
        };

        query = sort switch
        {
            "oldest" => query.OrderBy(r => r.CreatedAt),
            "rating" => query.OrderByDescending(r => r.Rating ?? 0).ThenByDescending(r => r.CreatedAt),
            _ => query.OrderByDescending(r => r.CreatedAt),
        };

        return await ToListItems(query.Take(take)).ToListAsync(ct);
    }

    private async Task<string?> ValidateAsync(
        ApplicationDbContext db, int userId, ReviewFormModel form, ReviewType type, bool isCreate, bool requireEpisodeNumber, CancellationToken ct)
    {
        if (type == ReviewType.None)
            return "Please select a type.";

        if (string.IsNullOrWhiteSpace(form.Title))
            return type switch
            {
                ReviewType.TVShow => "TV show name is required.",
                ReviewType.Episode => "Episode name is required.",
                _ => "Title is required.",
            };

        if (isCreate && type == ReviewType.Custom)
        {
            if (form.CustomReviewTypeId is not int typeId)
                return "Please select a custom review type.";
            if (!await reviewTypes.IsOwnedByAsync(typeId, userId, ct))
                return "The selected custom review type was not found.";
        }

        if (type is ReviewType.Movie or ReviewType.Episode or ReviewType.Custom)
        {
            if (string.IsNullOrWhiteSpace(form.Content))
                return "Please write your review.";
            if (form.Rating is not int rating)
                return "Please select a rating.";
            if (rating is < 1 or > 5)
                return "Rating must be between 1 and 5.";
        }

        if (type == ReviewType.Episode)
        {
            if (isCreate)
            {
                if (form.ParentId is not int parentId)
                    return "Please select a TV show.";

                var parentIsOwnShow = await db.Reviews.AnyAsync(
                    r => r.Id == parentId && r.UserId == userId && r.Type == ReviewType.TVShow, ct);
                if (!parentIsOwnShow)
                    return "The selected TV show was not found.";
            }

            if (requireEpisodeNumber && form.EpisodeNumber is null)
                return "Please enter the episode number.";

            if (form.EpisodeNumber is < 1)
                return "Episode number must be 1 or greater.";
        }

        if (BuildTitle(type, form).Length > MaxTitleLength)
            return $"Title is too long (max {MaxTitleLength} characters including the episode prefix).";

        return null;
    }

    private static string BuildTitle(ReviewType type, ReviewFormModel form)
    {
        var name = form.Title.Trim();
        return type == ReviewType.Episode && form.EpisodeNumber is int number
            ? EpisodePrefix(number) + name
            : name;
    }

    internal static string EpisodePrefix(int number) => $"Episode {number}: ";

    /// <summary>Extracts N from a stored "Episode N: Name" title (used by the backfill migration logic and tests).</summary>
    internal static int? ParseEpisodeNumber(string title)
    {
        var match = EpisodeTitleRegex().Match(title);
        return match.Success && int.TryParse(match.Groups[1].Value, out var number) ? number : null;
    }

    [GeneratedRegex(@"^Episode\s+(\d+):")]
    private static partial Regex EpisodeTitleRegex();

    private static IQueryable<ReviewListItem> ToListItems(IQueryable<Review> query) =>
        query.Select(r => new ReviewListItem(
            r.Id,
            r.Title,
            r.Type,
            r.Type == ReviewType.Custom && r.CustomReviewType != null ? r.CustomReviewType.Name : r.Type.ToString(),
            r.Rating,
            r.Content,
            r.CreatedAt,
            r.IsPublic,
            r.User!.Username));
}
