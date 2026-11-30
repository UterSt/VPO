using System.Net;
using System.Net.Http.Json;
using System.Text;
using FSRS.Core.Enums;
using Microsoft.EntityFrameworkCore;
using Wordition.Application.DTO.Cards;
using Wordition.Application.DTO.Decks;
using Wordition.Tests.Support;

namespace Wordition.Tests.Integration;

[Trait("Category", "Integration")]
public class Lab3AcceptanceTests : ApiTest
{
    [Fact]
    public async Task Deck_ThreeStates_CountsAndListsOnlyOwnerCards()
    {
        // Arrange
        await Login();
        var deck = await Deck(name: "Vocabulary");
        var learning = await Card(deck);
        var review = await Card(deck);
        var relearning = await Card(deck);
        await using (var db = OpenDb())
        {
            await db.Cards.Where(c => c.Id == review.Id).ExecuteUpdateAsync(s => s.SetProperty(c => c.State, State.Review));
            await db.Cards.Where(c => c.Id == relearning.Id).ExecuteUpdateAsync(s => s.SetProperty(c => c.State, State.Relearning));
        }
        using var other = NewClient();
        await Login(other, "other");
        await Deck(other, "Private");

        // Act
        var stats = (await Client.GetFromJsonAsync<DeckResponse>($"/api/v1/decks/{deck}"))!;
        var decks = (await Client.GetFromJsonAsync<List<DeckResponse>>("/api/v1/decks"))!;
        var cards = (await Client.GetFromJsonAsync<List<CardResponse>>($"/api/v1/decks/{deck}/cards"))!;

        // Assert
        Assert.Equal(3, stats.CountAllCards);
        Assert.Equal(1, stats.CountCardsLearning);
        Assert.Equal(1, stats.CountCardsReview);
        Assert.Equal(1, stats.CountCardsRelearning);
        Assert.Single(decks);
        Assert.Equal(deck, decks[0].Id);
        Assert.Equal(new[] { learning.Id, review.Id, relearning.Id }.Order(), cards.Select(c => c.Id).Order());
    }

    [Fact]
    public async Task Card_NewCardAndTwoDeckLists_PreserveInitialFieldsAndScope()
    {
        // Arrange
        await Login();
        var first = await Deck();
        var second = await Deck(name: "Second");
        var before = DateTime.UtcNow;

        // Act
        var card = await Card(first);
        var after = DateTime.UtcNow;
        var another = await Card(second);
        var read = (await Client.GetFromJsonAsync<CardResponse>($"/api/v1/cards/{card.Id}"))!;
        var all = (await Client.GetFromJsonAsync<List<CardResponse>>("/api/v1/cards"))!;
        var selected = (await Client.GetFromJsonAsync<List<CardResponse>>($"/api/v1/decks/{first}/cards"))!;

        // Assert
        Assert.Equal(State.Learning, read.State);
        Assert.Null(read.LastReviewedAt);
        Assert.InRange(read.Due, before.AddSeconds(-5), after.AddSeconds(5));
        Assert.Equal(card.Word, read.Word);
        Assert.Equal(card.Translation, read.Translation);
        Assert.True(read.Intervals.Again >= 0);
        Assert.True(read.Intervals.Hard >= 0);
        Assert.True(read.Intervals.Good >= 0);
        Assert.True(read.Intervals.Easy >= 0);
        Assert.Equal(new[] { card.Id, another.Id }.Order(), all.Select(c => c.Id).Order());
        Assert.Equal(card.Id, Assert.Single(selected).Id);
    }

    [Fact]
    public async Task Card_CreateInForeignDeck_Return404WithoutInserting()
    {
        // Arrange
        await Login();
        using var other = NewClient();
        await Login(other, "other");
        var foreign = await Deck(other);

        // Act
        var response = await Client.PostAsJsonAsync("/api/v1/cards", UnitDependencies.Request(foreign));

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        await using var db = OpenDb();
        Assert.Empty(await db.Cards.ToListAsync());
    }

    [Fact]
    [Trait("KnownDefect", "true")]
    [Trait("Issue", "DEF-11")]
    public async Task Registration_LoginUniqueness_IsEnforcedByDatabase()
    {
        // Arrange
        await using var db = OpenDb();
        await db.Database.OpenConnectionAsync();
        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.CommandText = """
            SELECT count(*) FROM pg_index i
            JOIN pg_class t ON t.oid = i.indrelid
            JOIN pg_attribute a ON a.attrelid = t.oid AND a.attnum = ANY(i.indkey)
            WHERE t.relname = 'Users' AND a.attname = 'Login'
              AND i.indisunique AND i.indisvalid AND i.indnkeyatts = 1;
            """;

        // Act
        var uniqueIndexes = Convert.ToInt64(await command.ExecuteScalarAsync());

        // Assert: a read-only schema check, not proof of a reproduced registration race.
        Assert.True(uniqueIndexes > 0, "Users.Login has no single-column unique index (DEF-11); concurrency protection is absent at the database boundary.");
    }

    [Fact]
    [Trait("KnownDefect", "true")]
    [Trait("Issue", "DEF-06")]
    public async Task Text_ImportedContentAboveLimit_Return400WithoutSaving()
    {
        // Arrange
        await Login();
        using var form = TextForm();
        form.Add(new ByteArrayContent(Encoding.UTF8.GetBytes(new string('a', 1_000_001))), "File", "large.txt");

        // Act
        var response = await Client.PostAsync("/api/v1/texts", form);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await using var db = OpenDb();
        Assert.Empty(await db.Texts.ToListAsync());
    }
}
