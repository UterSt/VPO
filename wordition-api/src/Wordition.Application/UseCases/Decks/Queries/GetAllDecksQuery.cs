using MediatR;
using Wordition.Application.DTO.Decks;
using Wordition.Application.Interfaces.Repositories;

namespace Wordition.Application.UseCases.Decks.Queries;

public record GetAllDecksQuery(Guid UserId) : IRequest<List<DeckResponse>>;

public class GetAllDecksQueryHandler : IRequestHandler<GetAllDecksQuery, List<DeckResponse>>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetAllDecksQueryHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }


    public async Task<List<DeckResponse>> Handle(GetAllDecksQuery request, CancellationToken cancellationToken)
    {
        var response = await _unitOfWork.Deck.GetDecksAsync(request.UserId);
        var result = response
            .Select(deck => deck.ToResponse())
            .ToList();
        return result;
    }
}