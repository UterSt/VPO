using MediatR;
using Wordition.Application.DTO.Texts;
using Wordition.Application.Interfaces.Repositories;
using Wordition.Domain.Exceptions;

namespace Wordition.Application.UseCases.Texts.Commands;

public record UpdateTextCommand(TextRequest TextRequest, Guid UserId, Guid TextId) : IRequest;

public class UpdateTextCommandHandler : IRequestHandler<UpdateTextCommand>
{
    private readonly IUnitOfWork _unitOfWork;

    public UpdateTextCommandHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(UpdateTextCommand request, CancellationToken cancellationToken)
    {
        var text = await _unitOfWork.Text.GetTextAsync(request.UserId, request.TextId);
        if (text == null)
            throw new NotFoundException("Text", request.TextId);
        text = request.TextRequest.ToEntity(text.CreatedAt, request.UserId);
        text.Id = request.TextId;
        await _unitOfWork.Text.UpdateTextAsync(text);
        await _unitOfWork.SaveAsync(cancellationToken);
    }
}