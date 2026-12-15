using ReflectionCorner.Modules.Reviews.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using ReflectionCorner.Modules.ReviewTypes.Models;
using ReflectionCorner.Modules.ReviewTypes.Services;
using ReflectionCorner.Tests.TestSupport;

namespace ReflectionCorner.Tests.ReviewTypes;

public sealed class ReviewTypeServiceTests : IDisposable
{
    private readonly SqliteDbContextFactory _factory = new();
    private readonly ReviewTypeService _service;
    private readonly int _aliceId;
    private readonly int _bobId;

    public ReviewTypeServiceTests()
    {
        _service = new ReviewTypeService(_factory, NullLogger<ReviewTypeService>.Instance);
        using var db = _factory.CreateDbContext();
        _aliceId = TestData.AddUser(db, "alice").Id;
        _bobId = TestData.AddUser(db, "bob").Id;
    }

    public void Dispose() => _factory.Dispose();

    private static CreateReviewTypeRequest Request(string name, string? description = null) =>
        new() { Name = name, Description = description };

    [Fact]
    public async Task Create_WithoutDescription_Succeeds_AndListsOrderedByName()
    {
        Assert.True((await _service.CreateAsync(_aliceId, Request("Podcasts"))).Succeeded);
        Assert.True((await _service.CreateAsync(_aliceId, Request("Books", "Paper and e-books"))).Succeeded);

        var mine = await _service.GetMineAsync(_aliceId);

        Assert.Equal(["Books", "Podcasts"], mine.Select(t => t.Name));
        Assert.Null(mine.Single(t => t.Name == "Podcasts").Description);
    }

    [Fact]
    public async Task Create_DuplicateNameDifferentCase_IsRejected()
    {
        await _service.CreateAsync(_aliceId, Request("Books"));

        var result = await _service.CreateAsync(_aliceId, Request("  books "));

        Assert.False(result.Succeeded);
        Assert.Equal(ReviewTypeService.DuplicateName, result.Error);
    }

    [Fact]
    public async Task Create_SameNameForAnotherUser_IsAllowed()
    {
        await _service.CreateAsync(_aliceId, Request("Books"));

        Assert.True((await _service.CreateAsync(_bobId, Request("Books"))).Succeeded);
    }

    [Fact]
    public async Task Update_OwnType_RenamesAndTrims()
    {
        await _service.CreateAsync(_aliceId, Request("Books"));
        var id = (await _service.GetMineAsync(_aliceId)).Single().Id;

        var result = await _service.UpdateAsync(id, _aliceId, new UpdateReviewTypeRequest { Name = "  Novels " });

        Assert.True(result.Succeeded);
        Assert.Equal("Novels", (await _service.GetMineAsync(_aliceId)).Single().Name);
    }

    [Fact]
    public async Task Update_ChangingOnlyCase_IsAllowed()
    {
        await _service.CreateAsync(_aliceId, Request("books"));
        var id = (await _service.GetMineAsync(_aliceId)).Single().Id;

        Assert.True((await _service.UpdateAsync(id, _aliceId, new UpdateReviewTypeRequest { Name = "Books" })).Succeeded);
        Assert.Equal("Books", (await _service.GetMineAsync(_aliceId)).Single().Name);
    }

    [Fact]
    public async Task Update_ToNameOfAnotherOwnType_IsRejected()
    {
        await _service.CreateAsync(_aliceId, Request("Books"));
        await _service.CreateAsync(_aliceId, Request("Podcasts"));
        var podcastsId = (await _service.GetMineAsync(_aliceId)).Single(t => t.Name == "Podcasts").Id;

        var result = await _service.UpdateAsync(podcastsId, _aliceId, new UpdateReviewTypeRequest { Name = "BOOKS" });

        Assert.False(result.Succeeded);
        Assert.Equal(ReviewTypeService.DuplicateName, result.Error);
    }

    [Fact]
    public async Task Update_OtherUsersType_IsRejected()
    {
        await _service.CreateAsync(_aliceId, Request("Books"));
        var id = (await _service.GetMineAsync(_aliceId)).Single().Id;

        var result = await _service.UpdateAsync(id, _bobId, new UpdateReviewTypeRequest { Name = "Hacked" });

        Assert.False(result.Succeeded);
        Assert.Equal(ReviewTypeService.NotFound, result.Error);
        Assert.Equal("Books", (await _service.GetMineAsync(_aliceId)).Single().Name);
    }

    [Fact]
    public async Task Delete_OwnUnusedType_Succeeds()
    {
        await _service.CreateAsync(_aliceId, Request("Books"));
        var id = (await _service.GetMineAsync(_aliceId)).Single().Id;

        Assert.True((await _service.DeleteAsync(id, _aliceId)).Succeeded);
        Assert.Empty(await _service.GetMineAsync(_aliceId));
    }

    [Fact]
    public async Task Delete_OtherUsersType_IsRejected()
    {
        await _service.CreateAsync(_aliceId, Request("Books"));
        var id = (await _service.GetMineAsync(_aliceId)).Single().Id;

        var result = await _service.DeleteAsync(id, _bobId);

        Assert.False(result.Succeeded);
        Assert.Single(await _service.GetMineAsync(_aliceId));
    }

    [Fact]
    public async Task Delete_TypeInUse_ReturnsUsageMessage_AndKeepsType()
    {
        int typeId;
        using (var db = _factory.CreateDbContext())
        {
            typeId = TestData.AddReviewType(db, _aliceId, "Books").Id;
            TestData.AddReview(db, _aliceId, "Dune", ReviewType.Custom, customReviewTypeId: typeId);
            TestData.AddReview(db, _aliceId, "Emma", ReviewType.Custom, customReviewTypeId: typeId);
        }

        var result = await _service.DeleteAsync(typeId, _aliceId);

        Assert.False(result.Succeeded);
        Assert.Equal("This review type is used by 2 review(s) and cannot be deleted.", result.Error);
        Assert.Single(await _service.GetMineAsync(_aliceId));
    }

    [Fact]
    public async Task FailedOperation_DoesNotBreakFollowingOperations()
    {
        int typeId;
        using (var db = _factory.CreateDbContext())
        {
            typeId = TestData.AddReviewType(db, _aliceId, "Books").Id;
            TestData.AddReview(db, _aliceId, "Dune", ReviewType.Custom, customReviewTypeId: typeId);
        }

        Assert.False((await _service.DeleteAsync(typeId, _aliceId)).Succeeded);

        // Previously a failed delete stayed pending in the circuit's DbContext and broke every later save.
        Assert.True((await _service.CreateAsync(_aliceId, Request("Podcasts"))).Succeeded);
    }

    [Fact]
    public async Task IsOwnedBy_ReflectsOwnership()
    {
        await _service.CreateAsync(_aliceId, Request("Books"));
        var id = (await _service.GetMineAsync(_aliceId)).Single().Id;

        Assert.True(await _service.IsOwnedByAsync(id, _aliceId));
        Assert.False(await _service.IsOwnedByAsync(id, _bobId));
    }
}
