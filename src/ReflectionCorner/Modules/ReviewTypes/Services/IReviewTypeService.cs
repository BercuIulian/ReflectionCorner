using ReflectionCorner.Modules.ReviewTypes.Models;

namespace ReflectionCorner.Modules.ReviewTypes.Services;

public interface IReviewTypeService
{
    /// <summary>The user's custom review types ordered by name.</summary>
    Task<IReadOnlyList<ReviewTypeDto>> GetMineAsync(int userId, CancellationToken ct = default);

    Task<ReviewTypeResult> CreateAsync(int userId, CreateReviewTypeRequest request, CancellationToken ct = default);

    /// <summary>Renames a type owned by the user; the new name must stay unique for that user.</summary>
    Task<ReviewTypeResult> UpdateAsync(int reviewTypeId, int userId, UpdateReviewTypeRequest request, CancellationToken ct = default);

    /// <summary>Deletes a type owned by the user; refused while any review still uses it.</summary>
    Task<ReviewTypeResult> DeleteAsync(int reviewTypeId, int userId, CancellationToken ct = default);

    Task<bool> IsOwnedByAsync(int reviewTypeId, int userId, CancellationToken ct = default);
}
