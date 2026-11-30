using FSRS.Core.Enums;
using FSRS.Core.Interfaces;
using FSRS.Core.Models;
using Moq;
using Wordition.Application.DTO.Cards;
using Wordition.Application.Interfaces.Repositories;
using Wordition.Application.Interfaces.Services;
using Wordition.Domain.Entities;
using Wordition.Domain.Enums;

namespace Wordition.Tests.Support;

public sealed class UnitDependencies
{
    public Mock<IUnitOfWork> Work { get; } = new();
    public Mock<IUserRepository> Users { get; } = new();
    public Mock<ITextRepository> Texts { get; } = new();
    public Mock<IDeckRepository> Decks { get; } = new();
    public Mock<ICardRepository> Cards { get; } = new();
    public Mock<ITokenService> Tokens { get; } = new();
    public Mock<ISchedulerFactory> Schedulers { get; } = new();
    public Mock<IScheduler> Scheduler { get; } = new();

    public UnitDependencies()
    {
        Work.SetupGet(x => x.User).Returns(Users.Object);
        Work.SetupGet(x => x.Text).Returns(Texts.Object);
        Work.SetupGet(x => x.Deck).Returns(Decks.Object);
        Work.SetupGet(x => x.Card).Returns(Cards.Object);
        Work.Setup(x => x.SaveAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        Schedulers.Setup(x => x.CreateScheduler()).Returns(Scheduler.Object);
        // A predictable scheduler double keeps the test independent of FSRS randomness/time.
        Scheduler.Setup(x => x.ReviewCard(It.IsAny<Card>(), It.IsAny<Rating>(),
                It.IsAny<DateTime?>(), It.IsAny<int?>()))
            .Returns((Card card, Rating rating, DateTime? now, int? duration) =>
            {
                var time = now ?? DateTime.UtcNow;
                return (new Card
                {
                    CardId = card.CardId,
                    State = State.Review,
                    Due = time.AddMinutes(10),
                    LastReview = time,
                    Step = null,
                    Stability = 3,
                    Difficulty = 4
                },
                    new ReviewLog(card.CardId, rating, time, duration));
            });
    }

    public static CardRequest Request(Guid deckId) => new()
    {
        DeckId = deckId,
        Word = "hello",
        Translation = "привет",
        SourceLanguage = Language.English,
        TranslationLanguage = Language.Russian,
        ContextSentence = "Hello world!",
        Definition = "greeting"
    };

    public static WorditionCard Card(Guid userId, Guid deckId) => new()
    {
        Id = Guid.NewGuid(),
        UserId = userId,
        DeckId = deckId,
        Word = new Word { Value = "hello", Language = Language.English },
        Translation = new WordTranslation { Translation = "привет", Language = Language.Russian },
        State = State.Learning,
        Step = 0,
        Due = DateTime.UtcNow,
        Intervals = new LengthRepetitionIntervals { Again = 1, Hard = 5, Good = 10, Easy = 1440 }
    };
}
