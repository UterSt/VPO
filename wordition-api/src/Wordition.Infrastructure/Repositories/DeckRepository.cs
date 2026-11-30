using FSRS.Core.Enums;
using Microsoft.EntityFrameworkCore;
using Wordition.Application.DTO.Decks;
using Wordition.Application.Interfaces.Repositories;
using Wordition.Domain.Entities;
using Wordition.Infrastructure.Context;

namespace Wordition.Infrastructure.Repositories;

public class DeckRepository : IDeckRepository
{
    private readonly WorditionDbContext _db;

    public DeckRepository(WorditionDbContext dbContext)
    {
        _db = dbContext;
    }


    public async Task AddDeckAsync(Deck deck)
    {
        await _db.AddAsync(deck);
    }

    public async Task<DeckDto?> GetDeckAsync(Guid userId, Guid deckId)
    {
        var deck = await _db.Decks
            .Where(deck => deck.UserId == userId && deck.Id == deckId)
            .Select(deck => new DeckDto
            {
                Id = deck.Id,
                Name = deck.Name,
                CountAllCards = deck.Cards.Count(card => card.DeckId == deck.Id),
                CountCardsLearning = deck.Cards.Count(card => card.DeckId == deck.Id && card.State == State.Learning),
                CountCardsReview = deck.Cards.Count(card => card.DeckId == deck.Id && card.State == State.Review),
                CountCardsRelearning = deck.Cards.Count(card => card.DeckId == deck.Id && card.State == State.Relearning),
            })
            .FirstOrDefaultAsync();
        return deck;
    }
    public async Task<List<DeckDto>> GetDecksAsync(Guid userId)
    {
        var decks = await _db.Decks
            .Where(deck => deck.UserId == userId)
            .Select(deck => new DeckDto
            {
                Id = deck.Id,
                Name = deck.Name,
                CountAllCards = deck.Cards.Count(card => card.DeckId == deck.Id),
                CountCardsLearning = deck.Cards.Count(card => card.DeckId == deck.Id && card.State == State.Learning),
                CountCardsReview = deck.Cards.Count(card => card.DeckId == deck.Id && card.State == State.Review),
                CountCardsRelearning = deck.Cards.Count(card => card.DeckId == deck.Id && card.State == State.Relearning),
            })
            .ToListAsync();
        return decks;
    }

    public async Task DeleteDeckAsync(Guid userId, Guid deckId)
    {
        await _db.Decks
            .Where(deck => deck.UserId == userId && deck.Id == deckId)
            .ExecuteDeleteAsync();
    }
}