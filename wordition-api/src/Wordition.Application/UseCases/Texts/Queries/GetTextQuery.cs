using MediatR;
using Wordition.Application.DTO.Texts;
using Wordition.Application.Interfaces.Repositories;
using Wordition.Application.Services;
using Wordition.Domain.Exceptions;

namespace Wordition.Application.UseCases.Texts.Queries;

public record GetTextQuery(Guid UserId, Guid TextId) : IRequest<TextResponse>;

public class GetTextQueryHandler : IRequestHandler<GetTextQuery, TextResponse>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetTextQueryHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<TextResponse> Handle(GetTextQuery request, CancellationToken cancellationToken)
    {
        var text = await _unitOfWork.Text.GetTextAsync(request.UserId, request.TextId);
        if (text == null)
            throw new NotFoundException("Text", request.TextId);
        var tokenizerText = TextTokenizer.Tokenize(text.Content);
        var response = text.ToResponse();
        response.Tokens = tokenizerText;
        return response;
    }
}