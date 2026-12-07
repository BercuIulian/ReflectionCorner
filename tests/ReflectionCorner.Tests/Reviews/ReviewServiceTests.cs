using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using ReflectionCorner.Modules.Reviews.Models;
using ReflectionCorner.Modules.Reviews.Services;
using ReflectionCorner.Modules.ReviewTypes.Services;
using ReflectionCorner.Tests.TestSupport;

namespace ReflectionCorner.Tests.Reviews;

public sealed class ReviewServiceTests : IDisposable
{
    private readonly SqliteDbContextFactory _factory = new();
    private readonly ReviewService _service;
    private readonly int _aliceId;
    private readonly int _bobId;

    public ReviewServiceTests()
    {
        var types = new ReviewTypeService(_factory, NullLogger<ReviewTypeService>.Instance);
        _service = new ReviewService(_factory, types, NullLogger<ReviewService>.Instance);
        using var db = _factory.CreateDbContext();
        _aliceId = TestData.AddUser(db, "alice").Id;
        _bobId = TestData.AddUser(db, "bob").Id;
    }

    public void Dispose() => _factory.Dispose();

    private static ReviewFormModel Form(ReviewType type, string title = "Title", string? content = "Great", int? rating = 4) =>
        new() { Type = type, Title = title, Content = content, Rating = rating };

    private int AddTvShow(int userId, string title = "Lost")
    {
        using var db = _factory.CreateDbContext();
        return TestData.AddReview(db, userId, title, ReviewType.TVShow, rating: null, content: null).Id;
    }

    // ---- Validation matrix -------------------------------------------------

    [Fact]
    public async Task TvShow_WithTitleOnly_IsValid()
    {
        var result = await _service.SaveAsync(_aliceId, Form(ReviewType.TVShow, "Lost", content: null, rating: null));

        Assert.True(result.Succeeded);
    }

    [Theory]
    [InlineData(ReviewType.Movie)]
    [InlineData(ReviewType.Custom)]
    [InlineData(ReviewType.Episode)]
    public async Task ContentAndRating_AreRequired_ForRatedTypes(ReviewType type)
    {
        var showId = AddTvShow(_aliceId);
        int? customTypeId = null;
        using (var db = _factory.CreateDbContext())
            customTypeId = TestData.AddReviewType(db, _aliceId, "Books").Id;

        ReviewFormModel Build(string? content, int? rating)
        {
            var form = Form(type, "Name", content, rating);
            form.CustomReviewTypeId = customTypeId;
            form.ParentId = showId;
            form.EpisodeNumber = 1;
            return form;
        }

        Assert.Equal("Please write your review.", (await _service.SaveAsync(_aliceId, Build(null, 4))).Error);
        Assert.Equal("Please select a rating.", (await _service.SaveAsync(_aliceId, Build("text", null))).Error);
        Assert.True((await _service.SaveAsync(_aliceId, Build("text", 5))).Succeeded);
    }

    [Theory]
    [InlineData(ReviewType.Movie, "Title is required.")]
    [InlineData(ReviewType.Custom, "Title is required.")]
    [InlineData(ReviewType.TVShow, "TV show name is required.")]
    [InlineData(ReviewType.Episode, "Episode name is required.")]
    public async Task MissingTitle_IsRejected_WithTypeSpecificMessage(ReviewType type, string expected)
    {
        var result = await _service.SaveAsync(_aliceId, Form(type, title: "   "));

        Assert.False(result.Succeeded);
        Assert.Equal(expected, result.Error);
    }

    [Fact]
    public async Task TypeNone_IsRejected()
    {
        Assert.Equal("Please select a type.", (await _service.SaveAsync(_aliceId, Form(ReviewType.None))).Error);
    }

    [Fact]
    public async Task Custom_RequiresOwnedCustomType()
    {
        int bobsType;
        using (var db = _factory.CreateDbContext())
            bobsType = TestData.AddReviewType(db, _bobId, "Bob's").Id;

        Assert.Equal("Please select a custom review type.", (await _service.SaveAsync(_aliceId, Form(ReviewType.Custom))).Error);

        var form = Form(ReviewType.Custom);
        form.CustomReviewTypeId = bobsType;
        Assert.Equal("The selected custom review type was not found.", (await _service.SaveAsync(_aliceId, form)).Error);
    }

    [Fact]
    public async Task NonCustomType_ClearsCustomTypeId()
    {
        int typeId;
        using (var db = _factory.CreateDbContext())
            typeId = TestData.AddReviewType(db, _aliceId, "Books").Id;

        var form = Form(ReviewType.Movie);
        form.CustomReviewTypeId = typeId; // left over from switching Custom -> Movie in the UI

        var result = await _service.SaveAsync(_aliceId, form);

        await using var check = _factory.CreateDbContext();
        Assert.Null((await check.Reviews.SingleAsync(r => r.Id == result.ReviewId)).CustomReviewTypeId);
    }

    // ---- Episodes ----------------------------------------------------------

    [Fact]
    public async Task Episode_IsStoredWithPrefixedTitleAndNumber()
    {
        var showId = AddTvShow(_aliceId);
        var form = Form(ReviewType.Episode, "Pilot");
        form.ParentId = showId;
        form.EpisodeNumber = 3;

        var result = await _service.SaveAsync(_aliceId, form);

        Assert.True(result.Succeeded);
        await using var check = _factory.CreateDbContext();
        var stored = await check.Reviews.SingleAsync(r => r.Id == result.ReviewId);
        Assert.Equal("Episode 3: Pilot", stored.Title);
        Assert.Equal(3, stored.EpisodeNumber);
        Assert.Equal(showId, stored.ParentId);

        var edit = await _service.GetForEditAsync(stored.Id, _aliceId);
        Assert.Equal("Pilot", edit!.Title);
        Assert.Equal(3, edit.EpisodeNumber);
    }

    [Fact]
    public async Task Episode_RequiresParentAndNumber_AndOwnShow()
    {
        var bobsShow = AddTvShow(_bobId, "Bob's show");

        var noParent = Form(ReviewType.Episode, "Pilot");
        noParent.EpisodeNumber = 1;
        Assert.Equal("Please select a TV show.", (await _service.SaveAsync(_aliceId, noParent)).Error);

        var noNumber = Form(ReviewType.Episode, "Pilot");
        noNumber.ParentId = AddTvShow(_aliceId);
        Assert.Equal("Please enter the episode number.", (await _service.SaveAsync(_aliceId, noNumber)).Error);

        var foreignParent = Form(ReviewType.Episode, "Pilot");
        foreignParent.ParentId = bobsShow;
        foreignParent.EpisodeNumber = 1;
        Assert.Equal("The selected TV show was not found.", (await _service.SaveAsync(_aliceId, foreignParent)).Error);
    }

    [Fact]
    public async Task Episode_TitleLongerThan100WithPrefix_IsRejected()
    {
        var form = Form(ReviewType.Episode, new string('x', 95));
        form.ParentId = AddTvShow(_aliceId);
        form.EpisodeNumber = 1;

        var result = await _service.SaveAsync(_aliceId, form);

        Assert.False(result.Succeeded);
        Assert.StartsWith("Title is too long", result.Error);
    }

    [Fact]
    public async Task EpisodeEdit_ClearingTheNumber_IsRejected_AndTitleKeepsPrefix()
    {
        var form = Form(ReviewType.Episode, "Pilot");
        form.ParentId = AddTvShow(_aliceId);
        form.EpisodeNumber = 3;
        var id = (await _service.SaveAsync(_aliceId, form)).ReviewId!.Value;

        var edit = (await _service.GetForEditAsync(id, _aliceId))!;
        edit.EpisodeNumber = null;
        var result = await _service.SaveAsync(_aliceId, edit);

        Assert.False(result.Succeeded);
        Assert.Equal("Please enter the episode number.", result.Error);
        await using var check = _factory.CreateDbContext();
        Assert.Equal("Episode 3: Pilot", (await check.Reviews.SingleAsync(r => r.Id == id)).Title);
    }

    [Fact]
    public async Task LegacyEpisodeWithoutNumber_CanStillBeEditedAsPlainTitle()
    {
        int id;
        using (var db = _factory.CreateDbContext())
            id = TestData.AddReview(db, _aliceId, "Season finale", ReviewType.Episode, parentId: AddTvShow(_aliceId)).Id;

        var edit = (await _service.GetForEditAsync(id, _aliceId))!;
        Assert.Null(edit.EpisodeNumber);
        edit.Title = "Season finale (rewatch)";

        Assert.True((await _service.SaveAsync(_aliceId, edit)).Succeeded);
    }

    [Theory]
    [InlineData("Episode 12: Pilot", 12)]
    [InlineData("Episode  4: Two spaces", 4)]
    [InlineData("My Episode 3: Not a prefix", null)]
    [InlineData("Lost", null)]
    public void ParseEpisodeNumber_MatchesBackfillRule(string title, int? expected)
    {
        Assert.Equal(expected, ReviewService.ParseEpisodeNumber(title));
    }

    // ---- Ownership ---------------------------------------------------------

    [Fact]
    public async Task OtherUsersReview_CannotBeOpenedEditedOrDeleted()
    {
        int bobsReview;
        using (var db = _factory.CreateDbContext())
            bobsReview = TestData.AddReview(db, _bobId, "Bob's movie").Id;

        Assert.Null(await _service.GetForEditAsync(bobsReview, _aliceId));

        var hijack = Form(ReviewType.Movie, "Hacked");
        hijack.Id = bobsReview;
        Assert.Equal(ReviewService.ReviewNotFound, (await _service.SaveAsync(_aliceId, hijack)).Error);

        Assert.Equal(ReviewDeleteOutcome.NotFound, await _service.DeleteAsync(bobsReview, _aliceId));

        await using var check = _factory.CreateDbContext();
        Assert.Equal("Bob's movie", (await check.Reviews.SingleAsync(r => r.Id == bobsReview)).Title);
    }

    [Fact]
    public async Task Update_KeepsTypeOwnerAndCreatedAt()
    {
        var created = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        int id;
        using (var db = _factory.CreateDbContext())
            id = TestData.AddReview(db, _aliceId, "Old", ReviewType.Movie, createdAt: created).Id;

        var form = (await _service.GetForEditAsync(id, _aliceId))!;
        form.Title = "New";
        form.Type = ReviewType.TVShow; // ignored on update
        Assert.True((await _service.SaveAsync(_aliceId, form)).Succeeded);

        await using var check = _factory.CreateDbContext();
        var stored = await check.Reviews.SingleAsync(r => r.Id == id);
        Assert.Equal("New", stored.Title);
        Assert.Equal(ReviewType.Movie, stored.Type);
        Assert.Equal(_aliceId, stored.UserId);
        Assert.Equal(created, stored.CreatedAt);
    }

    [Fact]
    public async Task DeletingTvShow_KeepsEpisodesWithoutParent()
    {
        var showId = AddTvShow(_aliceId);
        int episodeId;
        using (var db = _factory.CreateDbContext())
            episodeId = TestData.AddReview(db, _aliceId, "Episode 1: Pilot", ReviewType.Episode, parentId: showId).Id;

        Assert.Equal(ReviewDeleteOutcome.Deleted, await _service.DeleteAsync(showId, _aliceId));

        await using var check = _factory.CreateDbContext();
        Assert.False(await check.Reviews.AnyAsync(r => r.Id == showId));
        Assert.Null((await check.Reviews.SingleAsync(r => r.Id == episodeId)).ParentId);
    }

    [Fact]
    public async Task GetMine_ReturnsOwnReviewsNewestFirst_WithCustomTypeName()
    {
        using (var db = _factory.CreateDbContext())
        {
            var type = TestData.AddReviewType(db, _aliceId, "Books");
            TestData.AddReview(db, _aliceId, "Older", createdAt: DateTime.UtcNow.AddDays(-2));
            TestData.AddReview(db, _aliceId, "Newer", ReviewType.Custom, isPublic: false, customReviewTypeId: type.Id);
            TestData.AddReview(db, _bobId, "Bob's");
        }

        var mine = await _service.GetMineAsync(_aliceId);

        Assert.Equal(["Newer", "Older"], mine.Select(r => r.Title));
        Assert.Equal("Books", mine[0].TypeName);
        Assert.Equal("Movie", mine[1].TypeName);
    }

    // ---- Latest feed ---------------------------------------------------------

    [Fact]
    public async Task Latest_ShowsOnlyPublicReviewsOfPublicUsers_Max3_NewestFirst()
    {
        using (var db = _factory.CreateDbContext())
        {
            var hidden = TestData.AddUser(db, "hidden", isPublic: false);
            var now = DateTime.UtcNow;
            TestData.AddReview(db, _aliceId, "A1", createdAt: now.AddMinutes(-5));
            TestData.AddReview(db, _aliceId, "A2", createdAt: now.AddMinutes(-4));
            TestData.AddReview(db, _bobId, "B1", createdAt: now.AddMinutes(-3));
            TestData.AddReview(db, _bobId, "B2", createdAt: now.AddMinutes(-2));
            TestData.AddReview(db, _aliceId, "Private", isPublic: false, createdAt: now);
            TestData.AddReview(db, hidden.Id, "From private profile", createdAt: now);
        }

        var latest = await _service.GetLatestAsync("", "newest");

        Assert.Equal(["B2", "B1", "A2"], latest.Select(r => r.Title));
    }

    [Fact]
    public async Task Latest_FiltersByType_AndSortsByRatingThenNewest()
    {
        using (var db = _factory.CreateDbContext())
        {
            var now = DateTime.UtcNow;
            TestData.AddReview(db, _aliceId, "Movie 3", rating: 3, createdAt: now.AddMinutes(-3));
            TestData.AddReview(db, _aliceId, "Movie 5 old", rating: 5, createdAt: now.AddMinutes(-2));
            TestData.AddReview(db, _aliceId, "Movie 5 new", rating: 5, createdAt: now.AddMinutes(-1));
            TestData.AddReview(db, _aliceId, "Show", ReviewType.TVShow, rating: null, content: null, createdAt: now);
        }

        var byRating = await _service.GetLatestAsync("Movie", "rating");
        Assert.Equal(["Movie 5 new", "Movie 5 old", "Movie 3"], byRating.Select(r => r.Title));

        var oldest = await _service.GetLatestAsync("", "oldest");
        Assert.Equal("Movie 3", oldest[0].Title);

        var shows = await _service.GetLatestAsync("TVShow", "newest");
        Assert.Equal(["Show"], shows.Select(r => r.Title));
    }

    [Fact]
    public async Task Latest_FiltersEpisodeAndCustom()
    {
        using (var db = _factory.CreateDbContext())
        {
            var type = TestData.AddReviewType(db, _aliceId, "Books");
            TestData.AddReview(db, _aliceId, "Movie");
            TestData.AddReview(db, _aliceId, "Episode 1: Pilot", ReviewType.Episode);
            TestData.AddReview(db, _aliceId, "Dune", ReviewType.Custom, customReviewTypeId: type.Id);
        }

        Assert.Equal(["Episode 1: Pilot"], (await _service.GetLatestAsync("Episode", "newest")).Select(r => r.Title));
        var custom = await _service.GetLatestAsync("Custom", "newest");
        Assert.Equal(["Dune"], custom.Select(r => r.Title));
        Assert.Equal("Books", custom[0].TypeName);
    }

    [Fact]
    public async Task Latest_RatingSort_TreatsNullAsZero()
    {
        using (var db = _factory.CreateDbContext())
        {
            var now = DateTime.UtcNow;
            TestData.AddReview(db, _aliceId, "Unrated show", ReviewType.TVShow, rating: null, content: null, createdAt: now);
            TestData.AddReview(db, _aliceId, "One star", rating: 1, createdAt: now.AddMinutes(-10));
            TestData.AddReview(db, _aliceId, "Five stars", rating: 5, createdAt: now.AddMinutes(-20));
        }

        var latest = await _service.GetLatestAsync("", "rating");

        Assert.Equal(["Five stars", "One star", "Unrated show"], latest.Select(r => r.Title));
    }
}
