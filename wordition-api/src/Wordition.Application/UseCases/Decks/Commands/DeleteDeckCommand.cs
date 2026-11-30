using MediatR;
using Wordition.Application.DTO.Cards;
using Wordition.Application.Interfaces.Repositories;
using Wordition.Domain.Exceptions;

namespace Wordition.Application.UseCases.Decks.Commands;

public record DeleteDeckCommand(Guid UserId, Guid DeckId) : IRequest;

public class DeleteDeckCommandHandler : IRequestHandler<DeleteDeckCommand>
{
    private readonly IUnitOfWork _unitOfWork;

    public DeleteDeckCommandHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(DeleteDeckCommand request, CancellationToken cancellationToken)
    {
        var deck = await _unitOfWork.Deck.GetDeckAsync(request.UserId, request.DeckId);
        if (deck == null)
            throw new NotFoundException("Deck", request.DeckId);
        await _unitOfWork.Deck.DeleteDeckAsync(request.UserId, request.DeckId);
        await _unitOfWork.SaveAsync();
    }
}