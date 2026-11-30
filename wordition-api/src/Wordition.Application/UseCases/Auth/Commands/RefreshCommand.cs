using MediatR;
using Wordition.Application.DTO.Auth;
using Wordition.Application.Interfaces.Repositories;
using Wordition.Application.Interfaces.Services;
using Wordition.Domain.Entities;

namespace Wordition.Application.UseCases.Auth.Commands;

public record RefreshCommand(string RefreshTokenFromCoockie) : IRequest<AuthTokenDto>;

public class RefreshCommandHandler : IRequestHandler<RefreshCommand, AuthTokenDto>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITokenService _tokenService;

    public RefreshCommandHandler(IUnitOfWork unitOfWork, ITokenService tokenService)
    {
        _unitOfWork = unitOfWork;
        _tokenService = tokenService;
    }

    public async Task<AuthTokenDto> Handle(RefreshCommand request, CancellationToken cancellationToken)
    {
        var refreshTokenResult = await _unitOfWork.User.GetRefreshTokenAsync(_tokenService.GetHashToken(request.RefreshTokenFromCoockie));
        if (refreshTokenResult == null || refreshTokenResult.ExpiresAt < DateTime.UtcNow)
            return new AuthTokenDto()
            {
                JwtToken = null,
                RefreshToken = null,
            };

        var generateResult = _tokenService.GenerateRefreshToken();
        await _unitOfWork.User.RemoveRefreshTokenAsync(refreshTokenResult.Token);
        var newRefreshToken = new RefreshToken()
        {
            Id = Guid.NewGuid(),
            Token = generateResult.token,
            UserId = refreshTokenResult.UserId,
            User = refreshTokenResult.User,
        };
        await _unitOfWork.User.AddRefreshTokenAsync(newRefreshToken);
        var newJwtToken = _tokenService.GenerateJwtToken(newRefreshToken.User);
        await _unitOfWork.SaveAsync(cancellationToken);
        return new AuthTokenDto()
        {
            JwtToken = newJwtToken,
            RefreshToken = generateResult.tokenForCookie,
        };
    }
}