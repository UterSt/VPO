using Wordition.Application.DTO.Decks;
using Wordition.Domain.Entities;

namespace Wordition.Application.Interfaces.Repositories;

public interface IDeckRepository
{
    public Task AddDeckAsync(Deck deck);
    public Task<List<DeckDto>> GetDecksAsync(Guid userId);
    public Task<DeckDto?> GetDeckAsync(Guid userId, Guid deckId);
    public Task DeleteDeckAsync(Guid userId, Guid deckId);
}