using Microsoft.Extensions.Logging.Abstractions;
using ReflectionCorner.Modules.Reviews.Models;
using ReflectionCorner.Modules.Search.Models;
using ReflectionCorner.Modules.Search.Services;
using ReflectionCorner.Tests.TestSupport;

namespace ReflectionCorner.Tests.Search;

public sealed class SearchServiceTests : IDisposable
{
    private readonly SqliteDbContextFactory _factory = new();
    private readonly SearchService _service;
    private readonly int _aliceId;
    private readonly int _bobId;
    private readonly int _hiddenId;

    public SearchServiceTests()
    {
        _service = new SearchService(_factory, NullLogger<SearchService>.Instance);
        using var db = _factory.CreateDbContext();
        _aliceId = TestData.AddUser(db, "alice").Id;
        _bobId = TestData.AddUser(db, "Bobby").Id;
        _hiddenId = TestData.AddUser(db, "hidden", isPublic: false).Id;

        var now = DateTime.UtcNow;
        var books = TestData.AddReviewType(db, _bobId, "Books");
        var podcasts = TestData.AddReviewType(db, _bobId, "Podcasts");

        TestData.AddReview(db, _bobId, "Inception", ReviewType.Movie, createdAt: now.AddMinutes(-6));
        TestData.AddReview(db, _bobId, "Lost", ReviewType.TVShow, rating: null, content: null, createdAt: now.AddMinutes(-5));
        TestData.AddReview(db, _bobId, "Episode 1: Pilot", ReviewType.Episode, createdAt: now.AddMinutes(-4));
        TestData.AddReview(db, _bobId, "Dune", ReviewType.Custom, customReviewTypeId: books.Id, createdAt: now.AddMinutes(-3));
        TestData.AddReview(db, _bobId, "Serial", ReviewType.Custom, customReviewTypeId: podcasts.Id, createdAt: now.AddMinutes(-2));
        TestData.AddReview(db, _bobId, "Bob private", ReviewType.Movie, isPublic: false, createdAt: now.AddMinutes(-1));
        TestData.AddReview(db, _aliceId, "Alice private", ReviewType.Movie, isPublic: false, createdAt: now);
        TestData.AddReview(db, _hiddenId, "Hidden author movie", ReviewType.Movie, createdAt: now);
    }

    public void Dispose() => _factory.Dispose();

    private async Task<string[]> Titles(SearchCriteria criteria, int? asUser = null) =>
        (await _service.SearchReviewsAsync(criteria, asUser ?? _aliceId)).Select(r => r.Title).ToArray();

    [Fact]
    public async Task EmptyCriteria_ReturnsNothing()
    {
        Assert.Empty(await Titles(new SearchCriteria { ReviewTitle = "  " }));
    }

    [Fact]
    public async Task Visibility_OwnPrivateFound_OthersPrivateAndPrivateAuthorsHidden()
    {
        var titles = await Titles(new SearchCriteria { ReviewTitle = "private" });
        Assert.Equal(["Alice private"], titles);

        Assert.Empty(await Titles(new SearchCriteria { ReviewTitle = "hidden author" }));

        // A private-profile author still finds their own reviews.
        Assert.Equal(["Hidden author movie"], await Titles(new SearchCriteria { ReviewTitle = "hidden author" }, _hiddenId));
    }

    [Fact]
    public async Task TitleAndUsername_AreCaseInsensitiveSubstrings_NewestFirst()
    {
        Assert.Equal(["Dune"], await Titles(new SearchCriteria { ReviewTitle = "DUN" }));
        var bobs = await Titles(new SearchCriteria { Username = "bobb" });
        Assert.Equal(["Serial", "Dune", "Episode 1: Pilot", "Lost", "Inception"], bobs);
    }

    [Theory]
    [InlineData("e", new[] { "Episode 1: Pilot", "Inception" })]  // "e" is part of "movie" and "episode"; no custom name contains it
    [InlineData("pod", new[] { "Serial" })]                         // custom type name "Podcasts" contains "pod"
    [InlineData("movies", new[] { "Inception" })]                   // one typo away from "movie" (was: no match)
    [InlineData("v", new[] { "Lost", "Inception" })]
    [InlineData("tv show", new[] { "Lost" })]
    [InlineData("book", new[] { "Dune" })]
    public async Task TypeFilter_KeepsOriginalMatchingRules(string filter, string[] expected)
    {
        var titles = await Titles(new SearchCriteria { ReviewType = filter, Username = "bobby" });

        Assert.Equal(expected, titles);
    }

    [Theory]
    [InlineData("masini")]
    [InlineData("MAȘINI")]
    [InlineData("mașină")]   // diacritics + one typo
    [InlineData("masina")]
    [InlineData("masin")]    // still typing
    public async Task TypeFilter_IgnoresDiacriticsAndSmallTypos(string filter)
    {
        SeedCars("Mașini");

        Assert.Equal(["Dacia 1300"], await Titles(new SearchCriteria { ReviewType = filter }));
    }

    [Theory]
    [InlineData("cars")]      // short words need an exact part: "cars" is not "Mașini"
    [InlineData("masinarie")] // too far from "masini"
    public async Task TypeFilter_DoesNotMatchUnrelatedWords(string filter)
    {
        SeedCars("Mașini");

        Assert.Empty(await Titles(new SearchCriteria { ReviewType = filter }));
    }

    [Fact]
    public async Task TitleAndAuthor_IgnoreDiacritics_ButNotTypos()
    {
        using (var db = _factory.CreateDbContext())
        {
            var ana = TestData.AddUser(db, "Ștefan").Id;
            TestData.AddReview(db, ana, "Amélie", ReviewType.Movie);
        }

        Assert.Equal(["Amélie"], await Titles(new SearchCriteria { ReviewTitle = "amelie" }));
        Assert.Equal(["Amélie"], await Titles(new SearchCriteria { Username = "stefan" }));
        Assert.Empty(await Titles(new SearchCriteria { ReviewTitle = "amelia" }));
    }

    [Theory]
    [InlineData("mașină", "masini", true)]
    [InlineData("  Podcast  ", "Podcasts", true)]
    [InlineData("tvshow", "TV Show", true)]
    [InlineData("podcasd", "Podcasts", true)]
    [InlineData("cats", "Cars", false)]
    [InlineData("", "Movie", false)]
    public void MatchesTypeName_Rules(string query, string typeName, bool expected)
    {
        Assert.Equal(expected, SearchText.MatchesTypeName(typeName, query));
    }

    private void SeedCars(string typeName)
    {
        using var db = _factory.CreateDbContext();
        var cars = TestData.AddReviewType(db, _bobId, typeName);
        TestData.AddReview(db, _bobId, "Dacia 1300", ReviewType.Custom, customReviewTypeId: cars.Id);
    }
}
