using System.Net;
using System.Net.Http.Json;
using FSRS.Core.Enums;
using Microsoft.EntityFrameworkCore;
using Wordition.Application.DTO.Cards;
using Wordition.Application.DTO.Decks;
using Wordition.Application.DTO.Texts;
using Wordition.Tests.Support;

namespace Wordition.Tests.Integration;

[Trait("Category", "Scenario")]
public class ApiScenarios : ApiTest
{
    [Theory]
    [InlineData(State.Review, Rating.Hard, State.Review)]
    [InlineData(State.Review, Rating.Good, State.Review)]
    [InlineData(State.Review, Rating.Easy, State.Review)]
    [InlineData(State.Relearning, Rating.Again, State.Relearning)]
    [InlineData(State.Relearning, Rating.Hard, State.Relearning)]
    [InlineData(State.Relearning, Rating.Good, State.Review)]
    [InlineData(State.Relearning, Rating.Easy, State.Review)]
    public async Task Review_ExistingState_TransitionsAccordingToLifecycle(State initial, Rating rating, State expected)
    {
        // Arrange: reach the starting state through HTTP operations.
        await Login();
        var card = await Card(await Deck());
        var graduate = await Client.PutAsJsonAsync($"/api/v1/cards/{card.Id}/review", new { rating = 4, reviewDuration = 100 });
        Assert.Equal(HttpStatusCode.OK, graduate.StatusCode);
        var priorLogs = 1;
        if (initial == State.Relearning)
        {
            var forget = await Client.PutAsJsonAsync($"/api/v1/cards/{card.Id}/review", new { rating = 1, reviewDuration = 100 });
            Assert.Equal(State.Relearning, (await forget.Content.ReadFromJsonAsync<CardResponse>())!.State);
            priorLogs++;
        }
        // Act
        var response = await Client.PutAsJsonAsync($"/api/v1/cards/{card.Id}/review", new { rating = (int)rating, reviewDuration = 100 });
        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(expected, (await response.Content.ReadFromJsonAsync<CardResponse>())!.State);
        await using var db = OpenDb();
        Assert.Equal(priorLogs + 1, await db.CardReviewLogs.CountAsync());
    }

    [Fact]
    public async Task CardLifecycle_GoodGoodAgainGood_TransitionsAndPersistsOneLogPerReview()
    {
        // Arrange
        await Login();
        var deck = await Deck();
        var card = await Card(deck);
        Assert.Equal(State.Learning, card.State);
        Assert.Null(card.LastReviewedAt);
        var ratings = new[] { Rating.Good, Rating.Good, Rating.Again, Rating.Good };
        var states = new[] { State.Learning, State.Review, State.Relearning, State.Review };

        // Act / Assert: each action has a separate observable checkpoint.
        for (var i = 0; i < ratings.Length; i++)
        {
            var response = await Client.PutAsJsonAsync($"/api/v1/cards/{card.Id}/review",
                new { rating = (int)ratings[i], reviewDuration = 100 + i });
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var reviewed = (await response.Content.ReadFromJsonAsync<CardResponse>())!;
            Assert.Equal(states[i], reviewed.State);
            Assert.NotNull(reviewed.LastReviewedAt);
            Assert.True(reviewed.Due > reviewed.LastReviewedAt);
            var persisted = (await Client.GetFromJsonAsync<CardResponse>($"/api/v1/cards/{card.Id}"))!;
            Assert.Equal(reviewed.State, persisted.State);
            Assert.InRange(Math.Abs((persisted.Due - reviewed.Due).Ticks), 0, 10);
            await using var db = OpenDb();
            var logs = await db.CardReviewLogs.Where(x => x.WorditionCardId == card.Id)
                .OrderBy(x => x.ReviewDate).ToListAsync();
            Assert.Equal(i + 1, logs.Count);
            Assert.Equal(ratings[i], logs[^1].Rating);
            Assert.Equal(100 + i, logs[^1].ReviewDuration);
            var entity = await db.Cards.SingleAsync(x => x.Id == card.Id);
            Assert.NotNull(entity.Stability);
            Assert.NotNull(entity.Difficulty);
        }
    }

    [Theory]
    [InlineData(1, State.Learning)]
    [InlineData(2, State.Learning)]
    [InlineData(3, State.Learning)]
    [InlineData(4, State.Review)]
    public async Task Review_NewCard_UsesAllFourValidRatings(int rating, State expected)
    {
        // Arrange
        await Login();
        var card = await Card(await Deck());

        // Act
        var response = await Client.PutAsJsonAsync($"/api/v1/cards/{card.Id}/review", new { rating, reviewDuration = 0 });

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(expected, (await response.Content.ReadFromJsonAsync<CardResponse>())!.State);
        await using var db = OpenDb();
        Assert.Equal(1, await db.CardReviewLogs.CountAsync());
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public async Task DeleteCard_FromEveryPersistedState_ReachesTerminalAbsenceAndDeletesLogs(int state)
    {
        // Arrange
        await Login();
        var card = await Card(await Deck());
        await Client.PutAsJsonAsync($"/api/v1/cards/{card.Id}/review", new { rating = 4, reviewDuration = 20 });
        await using (var db = OpenDb())
            await db.Cards.Where(x => x.Id == card.Id).ExecuteUpdateAsync(x => x.SetProperty(c => c.State, (State)state));

        // Act
        var deletion = await Client.DeleteAsync($"/api/v1/cards/{card.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, deletion.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Client.GetAsync($"/api/v1/cards/{card.Id}")).StatusCode);
        await using var check = OpenDb();
        Assert.Empty(await check.CardReviewLogs.ToListAsync());
    }

    [Fact]
    public async Task Auth_LoginRefreshReplayLogout_PreviousRefreshCannotBeReused()
    {
        // Arrange
        await Login();
        // A second login gives a cookie we can replay independently of the cookie jar.
        var response = await Client.PostAsJsonAsync("/api/v1/auth/login", new { login = "reader", password = "Password123!" });
        var cookie = response.Headers.GetValues("Set-Cookie").Single().Split(';')[0];
        using var replayClient = Factory.CreateClient(new() { BaseAddress = new Uri("https://localhost"), HandleCookies = false });

        // Act
        var refresh = await Client.PostAsync("/api/v1/auth/refresh", null);
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh");
        request.Headers.Add("Cookie", cookie);
        var replay = await replayClient.SendAsync(request);
        var logout = await Client.PostAsync("/api/v1/auth/logout", null);
        var afterLogout = await Client.PostAsync("/api/v1/auth/refresh", null);
        var repeatedLogout = await Client.PostAsync("/api/v1/auth/logout", null);

        // Assert
        Assert.Equal(HttpStatusCode.OK, refresh.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, replay.StatusCode);
        Assert.Equal(HttpStatusCode.OK, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, afterLogout.StatusCode);
        Assert.Equal(HttpStatusCode.OK, repeatedLogout.StatusCode);
        await using var db = OpenDb();
        Assert.Empty(await db.RefreshTokens.ToListAsync());
    }

    [Fact]
    public async Task TextCrud_CreateEditReadDelete_PreservesCreationDateAndEndsIn404()
    {
        // Arrange
        await Login();
        using var form = TextForm();
        var create = await Client.PostAsync("/api/v1/texts", form);
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var text = (await create.Content.ReadFromJsonAsync<TextResponse>())!;

        // Act
        using var edit = TextForm("Updated", "Hello again!");
        var update = await Client.PutAsync($"/api/v1/texts/{text.Id}", edit);
        var read = (await Client.GetFromJsonAsync<TextResponse>($"/api/v1/texts/{text.Id}"))!;
        var list = (await Client.GetFromJsonAsync<List<TextResponse>>("/api/v1/texts/all"))!;
        var deletion = await Client.DeleteAsync($"/api/v1/texts/{text.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        Assert.Equal("Updated", read.Title);
        Assert.InRange(Math.Abs((read.CreatedAt - text.CreatedAt).Ticks), 0, 10);
        Assert.Equal("Hello again!", string.Concat(read.Tokens.Select(x => x.Content)));
        Assert.Single(list);
        Assert.Equal(HttpStatusCode.OK, deletion.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Client.GetAsync($"/api/v1/texts/{text.Id}")).StatusCode);
    }

    [Fact]
    public async Task CardCrud_MoveBetweenOwnDecks_DeleteDeckCascadesCardAndReviewLog()
    {
        // Arrange
        await Login();
        var first = await Deck();
        var second = await Deck(name: "Second");
        var card = await Card(first);
        await Client.PutAsJsonAsync($"/api/v1/cards/{card.Id}/review", new { rating = 4, reviewDuration = 10 });
        var before = (await Client.GetFromJsonAsync<CardResponse>($"/api/v1/cards/{card.Id}"))!;

        // Act
        var body = UnitDependencies.Request(second);
        body.Word = "world";
        body.Translation = "мир";
        var update = await Client.PutAsJsonAsync($"/api/v1/cards/{card.Id}", body);
        var after = (await Client.GetFromJsonAsync<CardResponse>($"/api/v1/cards/{card.Id}"))!;
        var stats = (await Client.GetFromJsonAsync<DeckResponse>($"/api/v1/decks/{second}"))!;
        var all = (await Client.GetFromJsonAsync<List<CardResponse>>("/api/v1/cards"))!;
        var decks = (await Client.GetFromJsonAsync<List<DeckResponse>>("/api/v1/decks"))!;
        var deletion = await Client.DeleteAsync($"/api/v1/decks/{second}");

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);
        Assert.Equal(second, after.DeckId);
        Assert.Equal("world", after.Word);
        Assert.Equal("мир", after.Translation);
        Assert.Equal(before.State, after.State);
        Assert.Equal(before.Due, after.Due);
        Assert.Equal(1, stats.CountAllCards);
        Assert.Equal(1, stats.CountCardsReview);
        Assert.Single(all);
        Assert.Equal(2, decks.Count);
        Assert.Equal(HttpStatusCode.NoContent, deletion.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Client.GetAsync($"/api/v1/cards/{card.Id}")).StatusCode);
        await using var db = OpenDb();
        Assert.Empty(await db.CardReviewLogs.ToListAsync());
    }
}
