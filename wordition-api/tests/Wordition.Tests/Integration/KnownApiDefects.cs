using System.Net;
using System.Net.Http.Json;
using FSRS.Core.Enums;
using Microsoft.EntityFrameworkCore;
using Wordition.Application.DTO.Cards;
using Wordition.Tests.Support;

namespace Wordition.Tests.Integration;

[Trait("Category", "Integration")]
[Trait("KnownDefect", "true")]
public class KnownApiDefects : ApiTest
{
    [Theory]
    [InlineData(99, 100)]
    [InlineData(0, 100)]
    [InlineData(3, -1)]
    [Trait("Issue", "DEF-04")]
    public async Task Review_InvalidInput_Return400WithoutChangingCardOrJournal(int rating, int duration)
    {
        // Arrange
        await Login();
        var card = await Card(await Deck());
        // Act
        var response = await Client.PutAsJsonAsync($"/api/v1/cards/{card.Id}/review", new { rating, reviewDuration = duration });
        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await using var db = OpenDb();
        Assert.Equal(State.Learning, (await db.Cards.SingleAsync()).State);
        Assert.Empty(await db.CardReviewLogs.ToListAsync());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [Trait("Issue", "DEF-05")]
    public async Task Deck_EmptyOrWhitespaceName_Return400(string name)
    {
        // Arrange
        await Login();
        // Act
        var response = await Client.PostAsJsonAsync("/api/v1/decks", new { name });
        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    [Trait("Issue", "DEF-03")]
    public async Task Card_MoveToForeignDeck_Return404AndPreserveOwnerCollection()
    {
        // Arrange
        await Login();
        var ownDeck = await Deck();
        var card = await Card(ownDeck);
        using var other = NewClient();
        await Login(other, "other");
        var foreignDeck = await Deck(other);
        // Act
        var response = await Client.PutAsJsonAsync($"/api/v1/cards/{card.Id}", UnitDependencies.Request(foreignDeck));
        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(ownDeck, (await Client.GetFromJsonAsync<CardResponse>($"/api/v1/cards/{card.Id}"))!.DeckId);
    }

    [Theory]
    [InlineData("word")]
    [InlineData("translation")]
    [Trait("Issue", "DEF-06")]
    public async Task Card_FieldExceedingDatabaseLimit_Return400InsteadOf500(string field)
    {
        // Arrange
        await Login();
        var request = UnitDependencies.Request(await Deck());
        if (field == "word") request.Word = new string('a', 21);
        else request.Translation = new string('a', 31);
        // Act
        var response = await Client.PostAsJsonAsync("/api/v1/cards", request);
        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("bad.pdf")]
    [InlineData("noextension")]
    [Trait("Issue", "DEF-06")]
    public async Task Text_InvalidFileExtension_Return400(string filename)
    {
        // Arrange
        await Login();
        using var form = TextForm();
        form.Add(new ByteArrayContent([1, 2, 3]), "File", filename);
        // Act
        var response = await Client.PostAsync("/api/v1/texts", form);
        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("server")]
    [InlineData("timeout")]
    [InlineData("json")]
    [InlineData("missing-data")]
    [Trait("Issue", "DEF-07")]
    public async Task Translation_ProviderFailure_Return502(string failure)
    {
        // Arrange
        await Login();
        if (failure == "server") External.Status = HttpStatusCode.InternalServerError;
        else if (failure == "timeout") External.Failure = new TaskCanceledException("Provider timeout");
        else if (failure == "json") External.Body = "{invalid";
        else External.Body = "{}";
        // Act
        var response = await Client.GetAsync("/api/v1/translation?Word=hello&OriginalLanguage=1&TargetLanguage=0");
        // Assert
        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
    }

    [Theory]
    [InlineData("a&b")]
    [InlineData("C++")]
    [InlineData("#tag")]
    [Trait("Issue", "DEF-08")]
    public async Task Translation_SpecialCharacters_ArePreservedAsOneQueryParameter(string word)
    {
        // Arrange
        await Login();
        // Act
        var response = await Client.GetAsync($"/api/v1/translation?Word={Uri.EscapeDataString(word)}&OriginalLanguage=1&TargetLanguage=0");
        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var query = Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(External.LastUri!.Query);
        Assert.Equal(word, query["q"].ToString());
        Assert.Equal(2, query.Count);
    }

    [Fact]
    [Trait("Issue", "DEF-10")]
    public async Task Auth_HttpsLogin_RefreshCookieHasSecureAttribute()
    {
        // Arrange
        await Login();
        // Act
        var response = await Client.PostAsJsonAsync("/api/v1/auth/login", new { login = "reader", password = "Password123!" });
        // Assert: boolean avoids printing the refresh token in a failure report.
        var secure = response.Headers.GetValues("Set-Cookie").Any(x => x.Split(';')
            .Any(part => part.Trim().Equals("secure", StringComparison.OrdinalIgnoreCase)));
        Assert.True(secure, "Refresh cookie must have Secure on HTTPS (DEF-10).");
    }

    [Fact]
    [Trait("Issue", "DEF-12")]
    public async Task Review_JournalInsertFails_RollsBackScheduleAndState()
    {
        // Arrange
        await Login();
        var card = await Card(await Deck());
        await using (var db = OpenDb())
            await db.Database.ExecuteSqlRawAsync("""
                CREATE FUNCTION reject_test_review() RETURNS trigger AS $$
                BEGIN RAISE EXCEPTION 'Test journal failure'; END; $$ LANGUAGE plpgsql;
                CREATE TRIGGER reject_review BEFORE INSERT ON "CardReviewLogs"
                FOR EACH ROW EXECUTE FUNCTION reject_test_review();
                """);
        // Act
        var response = await Client.PutAsJsonAsync($"/api/v1/cards/{card.Id}/review", new { rating = 4, reviewDuration = 100 });
        // Assert
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        await using var check = OpenDb();
        var saved = await check.Cards.SingleAsync();
        Assert.Equal(State.Learning, saved.State);
        Assert.Null(saved.LastReviewedAt);
        Assert.Empty(await check.CardReviewLogs.ToListAsync());
    }
}
