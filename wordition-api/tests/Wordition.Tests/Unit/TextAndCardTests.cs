using FSRS.Core.Enums;
using Moq;
using Wordition.Application.DTO.Cards;
using Wordition.Application.DTO.Decks;
using Wordition.Application.DTO.Texts;
using Wordition.Application.UseCases.Card.Commands;
using Wordition.Application.UseCases.Card.Queries;
using Wordition.Application.UseCases.Decks.Commands;
using Wordition.Application.UseCases.Decks.Queries;
using Wordition.Application.UseCases.Texts.Commands;
using Wordition.Application.UseCases.Texts.Queries;
using Wordition.Domain.Entities;
using Wordition.Domain.Exceptions;
using Wordition.Tests.Support;

namespace Wordition.Tests.Unit;

[Trait("Category", "Unit")]
public class TextAndCardTests
{
    [Fact]
    public async Task TextOperations_WithMockRepository_KeepOwnerAndCreationDate()
    {
        // Arrange
        var d = new UnitDependencies();
        var owner = Guid.NewGuid();
        var original = new Text
        {
            Id = Guid.NewGuid(),
            UserId = owner,
            Title = "Reading",
            Content = "Hello world!",
            CreatedAt = DateTime.UtcNow.AddDays(-2)
        };
        var request = new TextRequest { Title = "Updated", Text = "Hello again!" };
        Text? updated = null;
        d.Texts.Setup(x => x.GetTextAsync(owner, original.Id)).ReturnsAsync(original);
        d.Texts.Setup(x => x.GetTextsAsync(owner)).ReturnsAsync([original]);
        d.Texts.Setup(x => x.UpdateTextAsync(It.IsAny<Text>())).Callback<Text>(x => updated = x).Returns(Task.CompletedTask);

        // Act
        var created = await new AddTextCommandHandler(d.Work.Object).Handle(new AddTextCommand(request, owner), default);
        var all = await new GetAllTextQueryHandler(d.Work.Object).Handle(new GetAllTextQuery(owner), default);
        var read = await new GetTextQueryHandler(d.Work.Object).Handle(new GetTextQuery(owner, original.Id), default);
        await new UpdateTextCommandHandler(d.Work.Object).Handle(new UpdateTextCommand(request, owner, original.Id), default);
        await new DeleteTextCommandHandler(d.Work.Object).Handle(new DeleteTextCommand(owner, original.Id), default);

        // Assert
        Assert.Equal("Updated", created.Title);
        Assert.Single(all);
        Assert.Equal("Hello world!", string.Concat(read.Tokens.Select(x => x.Content)));
        Assert.NotNull(updated);
        Assert.Equal(original.CreatedAt, updated.CreatedAt);
        Assert.Equal(original.Id, updated.Id);
        Assert.Equal(owner, updated.UserId);
        d.Texts.Verify(x => x.DeleteTextAsync(owner, original.Id), Times.Once);
        d.Work.Verify(x => x.SaveAsync(It.IsAny<CancellationToken>()), Times.Exactly(3));
    }

    [Theory]
    [InlineData("get")]
    [InlineData("update")]
    [InlineData("delete")]
    public async Task TextOperations_MissingText_ThrowWithoutSaving(string operation)
    {
        // Arrange
        var d = new UnitDependencies();
        var owner = Guid.NewGuid();
        var id = Guid.NewGuid();
        var request = new TextRequest { Title = "Reading" };

        // Act
        async Task Run()
        {
            if (operation == "get") await new GetTextQueryHandler(d.Work.Object).Handle(new GetTextQuery(owner, id), default);
            else if (operation == "update") await new UpdateTextCommandHandler(d.Work.Object).Handle(new UpdateTextCommand(request, owner, id), default);
            else await new DeleteTextCommandHandler(d.Work.Object).Handle(new DeleteTextCommand(owner, id), default);
        }
        var exception = await Assert.ThrowsAsync<NotFoundException>(Run);

        // Assert
        Assert.Contains(id.ToString(), exception.Message);
        d.Work.Verify(x => x.SaveAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CardOperations_MockedScheduler_PersistsMappedReviewAndOneLog()
    {
        // Arrange
        var d = new UnitDependencies();
        var owner = Guid.NewGuid();
        var deck = Guid.NewGuid();
        var card = UnitDependencies.Card(owner, deck);
        d.Cards.Setup(x => x.GetCardAsync(owner, card.Id)).ReturnsAsync(card);
        d.Cards.Setup(x => x.GetCardsAsync(owner)).ReturnsAsync([card]);
        d.Cards.Setup(x => x.GetDueCardsAsync(owner, It.IsAny<Guid>())).ReturnsAsync([card]);
        d.Decks.Setup(x => x.GetDeckAsync(owner, deck)).ReturnsAsync(new DeckDto { Id = deck, Name = "Deck" });
        var request = UnitDependencies.Request(deck);
        var review = new CardReviewRequest { Rating = Rating.Good, ReviewDuration = 100 };

        // Act
        var added = await new AddCardCommandHandler(d.Work.Object, d.Schedulers.Object).Handle(new AddCardCommand(request, owner), default);
        var all = await new GetAllCardQueryHandler(d.Work.Object).Handle(new GetAllCardQuery(owner), default);
        var due = await new GetAllDueCardsQueryHandler(d.Work.Object).Handle(new GetAllDueCardsQuery(owner, deck), default);
        var read = await new GetCardQueryHandler(d.Work.Object).Handle(new GetCardQuery(owner, card.Id), default);
        CardResponse reviewed;
        await new UpdateCardCommandHandler(d.Work.Object).Handle(new UpdateCardCommand(request, owner, card.Id), default);
        reviewed = await new ReviewCardCommandHandler(d.Work.Object, d.Schedulers.Object)
            .Handle(new ReviewCardCommand(review, owner, card.Id), default);
        await new DeleteCardCommandHandler(d.Work.Object).Handle(new DeleteCardCommand(owner, card.Id), default);

        // Assert
        Assert.Equal("hello", added.Word);
        Assert.Equal(deck, added.DeckId);
        Assert.Equal("Hello world!", added.ContextSentence);
        Assert.Equal("greeting", added.Definition);
        Assert.Single(all);
        Assert.Single(due);
        Assert.Equal(card.Id, read.Id);
        Assert.Equal(State.Review, reviewed.State);
        Assert.Equal(10, reviewed.Intervals.Good);
        Assert.Equal(3, card.Stability);
        Assert.Equal(4, card.Difficulty);
        d.Cards.Verify(x => x.AddReviewLogAsync(It.Is<CardReviewLog>(l =>
            l.WorditionCardId == card.Id && l.Rating == Rating.Good && l.ReviewDuration == 100)), Times.Once);
        d.Cards.Verify(x => x.DeleteCardAsync(owner, card.Id), Times.Once);
        d.Work.Verify(x => x.SaveAsync(It.IsAny<CancellationToken>()), Times.Exactly(4));
    }

    [Theory]
    [InlineData("get")]
    [InlineData("update")]
    [InlineData("delete")]
    [InlineData("review")]
    public async Task CardOperations_MissingCard_DoNotCallSchedulerOrSave(string operation)
    {
        // Arrange
        var d = new UnitDependencies();
        var owner = Guid.NewGuid();
        var id = Guid.NewGuid();
        var request = UnitDependencies.Request(Guid.NewGuid());
        var review = new CardReviewRequest { Rating = Rating.Good };

        // Act
        async Task Run()
        {
            if (operation == "get") await new GetCardQueryHandler(d.Work.Object).Handle(new GetCardQuery(owner, id), default);
            else if (operation == "update") await new UpdateCardCommandHandler(d.Work.Object).Handle(new UpdateCardCommand(request, owner, id), default);
            else if (operation == "delete") await new DeleteCardCommandHandler(d.Work.Object).Handle(new DeleteCardCommand(owner, id), default);
            else await new ReviewCardCommandHandler(d.Work.Object, d.Schedulers.Object).Handle(new ReviewCardCommand(review, owner, id), default);
        }
        await Assert.ThrowsAsync<NotFoundException>(Run);

        // Assert
        d.Schedulers.Verify(x => x.CreateScheduler(), Times.Never);
        d.Work.Verify(x => x.SaveAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData("get")]
    [InlineData("delete")]
    [InlineData("add-card")]
    public async Task MissingDeck_ThrowsAndDoesNotWrite(string operation)
    {
        // Arrange
        var d = new UnitDependencies();
        var owner = Guid.NewGuid();
        var deck = Guid.NewGuid();
        // Act
        async Task Run()
        {
            if (operation == "get") await new GetDeckQueryHandler(d.Work.Object).Handle(new GetDeckQuery(owner, deck), default);
            else if (operation == "delete") await new DeleteDeckCommandHandler(d.Work.Object).Handle(new DeleteDeckCommand(owner, deck), default);
            else await new AddCardCommandHandler(d.Work.Object, d.Schedulers.Object)
                .Handle(new AddCardCommand(UnitDependencies.Request(deck), owner), default);
        }
        await Assert.ThrowsAsync<NotFoundException>(Run);
        // Assert
        d.Work.Verify(x => x.SaveAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
