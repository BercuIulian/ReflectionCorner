using Microsoft.EntityFrameworkCore;
using ReflectionCorner.Infrastructure.Data;
using ReflectionCorner.Modules.ReviewTypes.Models;

namespace ReflectionCorner.Modules.ReviewTypes.Services;

internal sealed class ReviewTypeService(
    IDbContextFactory<ApplicationDbContext> dbFactory,
    ILogger<ReviewTypeService> logger) : IReviewTypeService
{
    internal const string DuplicateName = "You already have a review type with this name.";
    internal const string NotFound = "Review type not found.";

    public async Task<IReadOnlyList<ReviewTypeDto>> GetMineAsync(int userId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.CustomReviewTypes
            .AsNoTracking()
            .Where(t => t.UserId == userId)
            .OrderBy(t => t.Name)
            .Select(t => new ReviewTypeDto(t.Id, t.Name, t.Description, t.CreatedAt))
            .ToListAsync(ct);
    }

    public async Task<ReviewTypeResult> CreateAsync(int userId, CreateReviewTypeRequest request, CancellationToken ct = default)
    {
        var name = request.Name.Trim();
        var description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();

        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var normalized = name.ToLower();
        if (await db.CustomReviewTypes.AnyAsync(t => t.UserId == userId && t.Name.ToLower() == normalized, ct))
        {
            logger.LogWarning("[ReviewTypeService.CreateAsync] Duplicate type name {Name} for user {UserId}", name, userId);
            return ReviewTypeResult.Failure(DuplicateName);
        }

        var type = new CustomReviewType
        {
            UserId = userId,
            Name = name,
            Description = description,
            IsDefault = false,
        };
        db.CustomReviewTypes.Add(type);
        await db.SaveChangesAsync(ct);

        logger.LogInformation("[ReviewTypeService.CreateAsync] Review type {ReviewTypeId} created by user {UserId}", type.Id, userId);
        return ReviewTypeResult.Success();
    }

    public async Task<ReviewTypeResult> UpdateAsync(int reviewTypeId, int userId, UpdateReviewTypeRequest request, CancellationToken ct = default)
    {
        var name = request.Name.Trim();

        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var type = await db.CustomReviewTypes.FirstOrDefaultAsync(t => t.Id == reviewTypeId && t.UserId == userId, ct);
        if (type is null)
        {
            logger.LogWarning("[ReviewTypeService.UpdateAsync] Type {ReviewTypeId} not found or not owned by user {UserId}", reviewTypeId, userId);
            return ReviewTypeResult.Failure(NotFound);
        }

        var normalized = name.ToLower();
        if (await db.CustomReviewTypes.AnyAsync(t => t.UserId == userId && t.Id != reviewTypeId && t.Name.ToLower() == normalized, ct))
        {
            logger.LogWarning("[ReviewTypeService.UpdateAsync] Duplicate type name {Name} for user {UserId}", name, userId);
            return ReviewTypeResult.Failure(DuplicateName);
        }

        type.Name = name;
        await db.SaveChangesAsync(ct);

        logger.LogInformation("[ReviewTypeService.UpdateAsync] Review type {ReviewTypeId} renamed by user {UserId}", reviewTypeId, userId);
        return ReviewTypeResult.Success();
    }

    public async Task<ReviewTypeResult> DeleteAsync(int reviewTypeId, int userId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var type = await db.CustomReviewTypes.FirstOrDefaultAsync(t => t.Id == reviewTypeId && t.UserId == userId, ct);
        if (type is null)
        {
            logger.LogWarning("[ReviewTypeService.DeleteAsync] Type {ReviewTypeId} not found or not owned by user {UserId}", reviewTypeId, userId);
            return ReviewTypeResult.Failure(NotFound);
        }

        var usage = await db.Reviews.CountAsync(r => r.CustomReviewTypeId == reviewTypeId, ct);
        if (usage > 0)
        {
            logger.LogWarning("[ReviewTypeService.DeleteAsync] Type {ReviewTypeId} still used by {Count} reviews", reviewTypeId, usage);
            return ReviewTypeResult.Failure($"This review type is used by {usage} review(s) and cannot be deleted.");
        }

        db.CustomReviewTypes.Remove(type);
        await db.SaveChangesAsync(ct);

        logger.LogInformation("[ReviewTypeService.DeleteAsync] Review type {ReviewTypeId} deleted by user {UserId}", reviewTypeId, userId);
        return ReviewTypeResult.Success();
    }

    public async Task<bool> IsOwnedByAsync(int reviewTypeId, int userId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.CustomReviewTypes.AnyAsync(t => t.Id == reviewTypeId && t.UserId == userId, ct);
    }
}
