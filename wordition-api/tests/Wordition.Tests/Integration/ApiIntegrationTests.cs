using System.Net;
using System.Net.Http.Json;
using System.Text;
using FSRS.Core.Enums;
using Microsoft.EntityFrameworkCore;
using Wordition.Application.DTO.Cards;
using Wordition.Application.DTO.Texts;
using Wordition.Application.DTO.Translations;
using Wordition.Domain.Entities;
using Wordition.Domain.Enums;
using Wordition.Infrastructure.Repositories;
using Wordition.Tests.Support;

namespace Wordition.Tests.Integration;

[Trait("Category", "Integration")]
public class ApiIntegrationTests : ApiTest
{
    [Theory]
    [InlineData("cards")]
    [InlineData("texts/all")]
    [InlineData("decks")]
    [InlineData("translation?Word=hello&OriginalLanguage=1&TargetLanguage=0")]
    public async Task ProtectedEndpoints_WithoutToken_Return401(string path)
    {
        // Arrange
        Client.DefaultRequestHeaders.Authorization = null;
        // Act
        var response = await Client.GetAsync("/api/v1/" + path);
        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(0, External.Requests);
    }

    [Theory]
    [InlineData("ab", "Password123!", 400)]
    [InlineData("abc", "1234567", 400)]
    [InlineData("abc", "12345678", 200)]
    [InlineData("abcdefghijklmnopqrst", "12345678", 200)]
    [InlineData("abcdefghijklmnopqrstu", "12345678", 400)]
    public async Task Registration_LengthBoundaries_ReturnExpectedStatus(string login, string password, int expected)
    {
        // Arrange
        var body = new { login, password, email = new { value = "reader@example.com" } };
        // Act
        var response = await Client.PostAsJsonAsync("/api/v1/auth/register", body);
        // Assert
        Assert.Equal(expected, (int)response.StatusCode);
        await using var db = OpenDb();
        Assert.Equal(expected == 200 ? 1 : 0, await db.Users.CountAsync());
    }

    [Fact]
    public async Task Register_DuplicateThenInvalidLogin_Return409And401()
    {
        // Arrange
        await Login();
        // Act
        var duplicate = await Client.PostAsJsonAsync("/api/v1/auth/register",
            new { login = "reader", password = "Password123!", email = new { value = "reader@example.com" } });
        var badPassword = await Client.PostAsJsonAsync("/api/v1/auth/login", new { login = "reader", password = "wrongpassword" });
        var missing = await Client.PostAsJsonAsync("/api/v1/auth/login", new { login = "missing", password = "Password123!" });
        var noCookieClient = NewClient();
        using (noCookieClient)
        {
            var noCookie = await noCookieClient.PostAsync("/api/v1/auth/refresh", null);
            // Assert
            Assert.Equal(HttpStatusCode.Unauthorized, noCookie.StatusCode);
        }
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, badPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, missing.StatusCode);
        await using var db = OpenDb();
        Assert.Equal(1, await db.Users.CountAsync());
    }

    [Theory]
    [InlineData("get")]
    [InlineData("edit")]
    [InlineData("delete")]
    [InlineData("review")]
    public async Task Card_ForeignUser_CannotAccessOrMutate(string operation)
    {
        // Arrange
        await Login();
        var deck = await Deck();
        var card = await Card(deck);
        using var other = NewClient();
        await Login(other, "other");
        // Act
        var path = $"/api/v1/cards/{card.Id}";
        var response = operation switch
        {
            "get" => await other.GetAsync(path),
            "edit" => await other.PutAsJsonAsync(path, UnitDependencies.Request(deck)),
            "delete" => await other.DeleteAsync(path),
            _ => await other.PutAsJsonAsync(path + "/review", new { rating = 3, reviewDuration = 100 })
        };
        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        await using var db = OpenDb();
        Assert.Equal(State.Learning, (await db.Cards.SingleAsync()).State);
        Assert.Empty(await db.CardReviewLogs.ToListAsync());
        Assert.Empty((await other.GetFromJsonAsync<List<CardResponse>>("/api/v1/cards"))!);
    }

    [Fact]
    public async Task TextAndDeck_ForeignUser_CannotReadEditOrDelete()
    {
        // Arrange
        await Login();
        var deck = await Deck();
        using var form = TextForm();
        var creation = await Client.PostAsync("/api/v1/texts", form);
        var text = (await creation.Content.ReadFromJsonAsync<TextResponse>())!;
        using var other = NewClient();
        await Login(other, "other");
        // Act
        var deckGet = await other.GetAsync($"/api/v1/decks/{deck}");
        var deckDelete = await other.DeleteAsync($"/api/v1/decks/{deck}");
        var textGet = await other.GetAsync($"/api/v1/texts/{text.Id}");
        using var edit = TextForm("Changed");
        var textEdit = await other.PutAsync($"/api/v1/texts/{text.Id}", edit);
        var textDelete = await other.DeleteAsync($"/api/v1/texts/{text.Id}");
        // Assert
        Assert.All(new[] { deckGet, deckDelete, textGet, textEdit, textDelete },
            x => Assert.Equal(HttpStatusCode.NotFound, x.StatusCode));
        Assert.Empty((await other.GetFromJsonAsync<List<TextResponse>>("/api/v1/texts/all"))!);
        Assert.Equal("Reading", (await Client.GetFromJsonAsync<TextResponse>($"/api/v1/texts/{text.Id}"))!.Title);
    }

    [Fact]
    public async Task CreateCard_MissingDeck_Return404WithoutInsertingWords()
    {
        // Arrange
        await Login();
        // Act
        var response = await Client.PostAsJsonAsync("/api/v1/cards", UnitDependencies.Request(Guid.NewGuid()));
        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        await using var db = OpenDb();
        Assert.Empty(await db.Cards.ToListAsync());
        Assert.Empty(await db.Words.ToListAsync());
    }

    [Theory]
    [InlineData(-1, true)]
    [InlineData(19, true)]
    [InlineData(21, false)]
    public async Task DueCards_DueTime_FiltersWindowAndDeck(int minutes, bool expected)
    {
        // Arrange
        await Login();
        var first = await Deck();
        var card = await Card(first);
        var second = await Deck(name: "Second");
        await Card(second);
        await using (var db = OpenDb())
            await db.Cards.Where(c => c.Id == card.Id).ExecuteUpdateAsync(s => s.SetProperty(c => c.Due, DateTime.UtcNow.AddMinutes(minutes)));
        // Act
        var response = (await Client.GetFromJsonAsync<List<CardResponse>>($"/api/v1/decks/{first}/cards/due"))!;
        // Assert
        Assert.Equal(expected ? 1 : 0, response.Count);
        Assert.All(response, c => Assert.Equal(first, c.DeckId));
    }

    [Theory]
    [InlineData(0, 1, "ru|en")]
    [InlineData(1, 0, "en|ru")]
    public async Task Translation_HttpTransportStub_ReceivesLanguagePairAndReturnsParsedTranslation(int from, int to, string pair)
    {
        // Arrange
        await Login();
        External.Body = "{\"responseData\":{\"translatedText\":\"test translation\"},\"responseStatus\":200}";
        // Act
        var response = await Client.GetAsync($"/api/v1/translation?Word=hello&OriginalLanguage={from}&TargetLanguage={to}");
        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("test translation", (await response.Content.ReadFromJsonAsync<TranslationResponse>())!.Translation);
        Assert.NotNull(External.LastUri);
        Assert.Equal("translation.invalid", External.LastUri.Host);
        Assert.Contains(pair, Uri.UnescapeDataString(External.LastUri.Query));
        Assert.Equal(1, External.Requests);
    }

    [Fact]
    public async Task Translation_JsonNull_MapsDomainExceptionTo502()
    {
        // Arrange
        await Login();
        External.Body = "null";
        // Act
        var response = await Client.GetAsync("/api/v1/translation?Word=hello&OriginalLanguage=1&TargetLanguage=0");
        // Assert
        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        Assert.DoesNotContain("Exception", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task UploadTxt_FileOverridesTextAndPreservesUtf8()
    {
        // Arrange
        await Login();
        using var form = TextForm(text: "ignored");
        form.Add(new ByteArrayContent(Encoding.UTF8.GetBytes("Hello мир!")), "File", "reading.TXT");
        // Act
        var creation = await Client.PostAsync("/api/v1/texts", form);
        // Assert
        Assert.Equal(HttpStatusCode.Created, creation.StatusCode);
        var text = (await creation.Content.ReadFromJsonAsync<TextResponse>())!;
        var read = (await Client.GetFromJsonAsync<TextResponse>($"/api/v1/texts/{text.Id}"))!;
        Assert.Equal("Hello мир!", string.Concat(read.Tokens.Select(t => t.Content)));
    }

    [Theory]
    [InlineData(0, 400)]
    [InlineData(1, 201)]
    [InlineData(100, 201)]
    [InlineData(101, 400)]
    public async Task Text_TitleLength_ValidatesBothBoundaries(int length, int status)
    {
        // Arrange
        await Login();
        using var form = TextForm(new string('a', length));
        // Act
        var response = await Client.PostAsync("/api/v1/texts", form);
        // Assert
        Assert.Equal(status, (int)response.StatusCode);
        await using var db = OpenDb();
        Assert.Equal(status == 201 ? 1 : 0, await db.Texts.CountAsync());
    }

    [Fact]
    public async Task UserRepository_CrudAndAbsentUpdates_PersistsAndCascadesTokens()
    {
        // Arrange
        await using var db = OpenDb();
        var repository = new UserRepository(db);
        var user = new User { Id = Guid.NewGuid(), Login = "repo", PasswordHash = "test-hash" };
        // Act
        await repository.AddUserAsync(user);
        await db.SaveChangesAsync();
        var byLogin = await repository.GetByLoginAsync("repo");
        var byId = await repository.GetByIdAsync(user.Id);
        await repository.UpdateAsync(new User { Id = user.Id, Login = "updated", PasswordHash = "updated-hash" });
        await db.SaveChangesAsync();
        await repository.UpdateAsync(new User { Id = Guid.NewGuid(), Login = "absent", PasswordHash = "hash" });
        await repository.AddRefreshTokenAsync(new RefreshToken { UserId = user.Id, User = user, Token = "hash" });
        await db.SaveChangesAsync();
        var token = await repository.GetRefreshTokenAsync("hash");
        await repository.DeleteAsync(user.Id);
        db.ChangeTracker.Clear();
        // Assert
        Assert.NotNull(byLogin);
        Assert.NotNull(byId);
        Assert.Equal("updated", byLogin.Login);
        Assert.NotNull(token);
        Assert.Null(await repository.GetByIdAsync(user.Id));
        Assert.Null(await repository.GetByLoginAsync("absent"));
        Assert.Null(await repository.GetRefreshTokenAsync("hash"));
    }

    [Fact]
    public async Task Repositories_MissingUpdatesDoNotInsertAndReviewLogsFilterOwner()
    {
        // Arrange
        await Login();
        var card = await Card(await Deck());
        await Client.PutAsJsonAsync($"/api/v1/cards/{card.Id}/review", new { rating = 4, reviewDuration = 20 });
        await using var db = OpenDb();
        var entity = await db.Cards.SingleAsync();
        var cards = new CardRepository(db);
        var texts = new TextRepository(db);
        // Act
        var owned = await cards.GetCardReviewLogsAsync(entity.UserId, entity.Id);
        var foreign = await cards.GetCardReviewLogsAsync(Guid.NewGuid(), entity.Id);
        await cards.UpdateCardContentAsync(UnitDependencies.Card(Guid.NewGuid(), entity.DeckId));
        await texts.UpdateTextAsync(new Text
        {
            Id = Guid.NewGuid(),
            UserId = entity.UserId,
            Title = "absent",
            Content = "text",
            Language = Language.English
        });
        await db.SaveChangesAsync();
        // Assert
        Assert.Single(owned);
        Assert.Empty(foreign);
        Assert.Equal(1, await db.Cards.CountAsync());
        Assert.Empty(await db.Texts.ToListAsync());
    }
}
