using MediatR;
using Wordition.Application.DTO.Cards;
using Wordition.Application.Interfaces.Repositories;

namespace Wordition.Application.UseCases.Card.Queries;

public record GetCardFromDeckQuery(Guid DeckId, Guid UserId) : IRequest<List<CardResponse>>;

public class GetCardFromDeckQueryHandler : IRequestHandler<GetCardFromDeckQuery, List<CardResponse>>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetCardFromDeckQueryHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<List<CardResponse>> Handle(GetCardFromDeckQuery request, CancellationToken cancellationToken)
    {
        var response = await _unitOfWork.Card.GetCardsFromDeckAsync(request.DeckId, request.UserId);
        return response
            .Select(card => card.ToResponse())
            .ToList();
    }
}
