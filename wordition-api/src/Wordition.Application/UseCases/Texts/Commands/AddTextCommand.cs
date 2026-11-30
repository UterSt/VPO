using MediatR;
using Wordition.Application.DTO.Texts;
using Wordition.Application.Interfaces.Repositories;
using Wordition.Application.UseCases.Texts.Factory;

namespace Wordition.Application.UseCases.Texts.Commands;

public record AddTextCommand(TextRequest TextRequest, Guid UserId) : IRequest<TextResponse>;

public class AddTextCommandHandler : IRequestHandler<AddTextCommand, TextResponse>
{
    private readonly IUnitOfWork _unitOfWork;

    public AddTextCommandHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<TextResponse> Handle(AddTextCommand request, CancellationToken cancellationToken)
    {
        var text = request.TextRequest.ToEntity(DateTime.UtcNow, request.UserId);
        if (request.TextRequest.File != null)
        {
            var extension = FileExtensionValidation.GetExtension(request.TextRequest);
            var fileReaderStrategy = FileReaderFactory.GetStrategy(extension);
            await using var stream = request.TextRequest.File.OpenReadStream();
            var textFromFile = await fileReaderStrategy.ReadFile(stream, cancellationToken);
            text.Content = textFromFile;
        }
        await _unitOfWork.Text.AddTextAsync(text);
        await _unitOfWork.SaveAsync(cancellationToken);
        return text.ToResponse();
    }
}