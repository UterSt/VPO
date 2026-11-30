using MediatR;
using Wordition.Application.Interfaces.Repositories;
using Wordition.Application.Interfaces.Services;

namespace Wordition.Application.UseCases.Auth.Commands;

public record LogoutCommand(string RefreshToken) : IRequest;

public class LogoutCommandHandler : IRequestHandler<LogoutCommand>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITokenService _tokenService;

    public LogoutCommandHandler(IUnitOfWork unitOfWork, ITokenService tokenService)
    {
        _unitOfWork = unitOfWork;
        _tokenService = tokenService;
    }

    public async Task Handle(LogoutCommand request, CancellationToken cancellationToken)
    {
        await _unitOfWork.User.RemoveRefreshTokenAsync(_tokenService.GetHashToken(request.RefreshToken));
        await _unitOfWork.SaveAsync(cancellationToken);
    }
}