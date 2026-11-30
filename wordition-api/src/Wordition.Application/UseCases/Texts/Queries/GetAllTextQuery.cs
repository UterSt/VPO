using MediatR;
using Wordition.Application.DTO.Texts;
using Wordition.Application.Interfaces.Repositories;

namespace Wordition.Application.UseCases.Texts.Queries;

public record GetAllTextQuery(Guid UserId) : IRequest<List<TextResponse>>;

public class GetAllTextQueryHandler : IRequestHandler<GetAllTextQuery, List<TextResponse>>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetAllTextQueryHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<List<TextResponse>> Handle(GetAllTextQuery request, CancellationToken cancellationToken)
    {
        var texts = await _unitOfWork.Text.GetTextsAsync(request.UserId);
        return texts.Select(t => t.ToResponse()).ToList();
    }
}