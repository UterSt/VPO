using MediatR;
using Wordition.Application.DTO.Decks;
using Wordition.Application.Interfaces.Repositories;
using Wordition.Domain.Exceptions;

namespace Wordition.Application.UseCases.Decks.Queries;

public record GetDeckQuery(Guid UserId, Guid DeckId) : IRequest<DeckResponse>;

public class GetDeckQueryHandler : IRequestHandler<GetDeckQuery, DeckResponse>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetDeckQueryHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<DeckResponse> Handle(GetDeckQuery request, CancellationToken cancellationToken)
    {
        var result = await _unitOfWork.Deck.GetDeckAsync(request.UserId, request.DeckId);
        if (result == null)
            throw new NotFoundException("Deck", request.DeckId);
        return result.ToResponse();
    }
}