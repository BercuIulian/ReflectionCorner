using ReflectionCorner.Modules.Reviews.Models;
using ReflectionCorner.Modules.ReviewTypes.Models;
using ReflectionCorner.Modules.Accounts.Models;
using ReflectionCorner.Infrastructure.Data;
using ReflectionCorner.Models;

namespace ReflectionCorner.Tests.TestSupport;

/// <summary>Small helpers to seed entities with sensible defaults.</summary>
public static class TestData
{
    public static User AddUser(ApplicationDbContext db, string username = "alice", bool isPublic = true, string password = "secret123")
    {
        var user = new User
        {
            Username = username,
            Email = $"{username}@example.com",
            Password = password,
            IsPublic = isPublic
        };
        db.Users.Add(user);
        db.SaveChanges();
        return user;
    }

    public static Review AddReview(
        ApplicationDbContext db,
        int userId,
        string title,
        ReviewType type = ReviewType.Movie,
        bool isPublic = true,
        int? rating = 4,
        string? content = "content",
        DateTime? createdAt = null,
        int? customReviewTypeId = null,
        int? parentId = null)
    {
        var review = new Review
        {
            UserId = userId,
            Title = title,
            Type = type,
            IsPublic = isPublic,
            Rating = rating,
            Content = content,
            CreatedAt = createdAt ?? DateTime.UtcNow,
            CustomReviewTypeId = customReviewTypeId,
            ParentId = parentId
        };
        db.Reviews.Add(review);
        db.SaveChanges();
        return review;
    }

    public static CustomReviewType AddReviewType(ApplicationDbContext db, int userId, string name, string? description = "desc")
    {
        var type = new CustomReviewType { UserId = userId, Name = name, Description = description };
        db.CustomReviewTypes.Add(type);
        db.SaveChanges();
        return type;
    }
}
