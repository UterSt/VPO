using MediatR;
using Wordition.Application.DTO.Decks;
using Wordition.Application.Interfaces.Repositories;
using Wordition.Domain.Entities;

namespace Wordition.Application.UseCases.Decks.Commands;

public record AddDeckCommand(DeckRequest DeckRequest, Guid UserId) : IRequest<Deck>;

public class AddDeckCommandHandler : IRequestHandler<AddDeckCommand, Deck>
{
    private readonly IUnitOfWork _unitOfWork;

    public AddDeckCommandHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<Deck> Handle(AddDeckCommand request, CancellationToken cancellationToken)
    {
        var deck = request.DeckRequest.ToDeck(request.UserId);
        await _unitOfWork.Deck.AddDeckAsync(deck);
        await _unitOfWork.SaveAsync();
        return deck;
    }
}