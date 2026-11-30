using Wordition.Domain.Entities;

namespace Wordition.Application.DTO.Decks;

public static class DeckMapping
{
    public static Deck ToDeck(this DeckRequest deckRequest, Guid userId) => new()
    {
        Name = deckRequest.Name,
        UserId = userId
    };
    public static DeckResponse ToResponse(this DeckDto deck) => new()
    {
        Id = deck.Id,
        Name = deck.Name,
        CountCardsLearning = deck.CountCardsLearning,
        CountCardsReview = deck.CountCardsReview,
        CountAllCards = deck.CountAllCards,
        CountCardsRelearning = deck.CountCardsRelearning,
    };
}