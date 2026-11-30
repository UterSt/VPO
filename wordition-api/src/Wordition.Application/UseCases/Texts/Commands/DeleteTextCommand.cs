using MediatR;
using Wordition.Application.Interfaces.Repositories;
using Wordition.Domain.Exceptions;

namespace Wordition.Application.UseCases.Texts.Commands;

public record DeleteTextCommand(Guid UserId, Guid TextId) : IRequest;

public class DeleteTextCommandHandler : IRequestHandler<DeleteTextCommand>
{
    private readonly IUnitOfWork _unitOfWork;

    public DeleteTextCommandHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(DeleteTextCommand request, CancellationToken cancellationToken)
    {
        var text = await _unitOfWork.Text.GetTextAsync(request.UserId, request.TextId);
        if (text == null)
            throw new NotFoundException("Text", request.TextId);
        await _unitOfWork.Text.DeleteTextAsync(request.UserId, request.TextId);
        await _unitOfWork.SaveAsync(cancellationToken);
    }
}