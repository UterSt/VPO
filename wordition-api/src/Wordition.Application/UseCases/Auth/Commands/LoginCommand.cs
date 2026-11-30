using MediatR;
using Microsoft.AspNetCore.Identity;
using Wordition.Application.DTO.Auth;
using Wordition.Application.Interfaces.Repositories;
using Wordition.Application.Interfaces.Services;
using Wordition.Domain.Entities;

namespace Wordition.Application.UseCases.Auth.Commands;

public record LoginCommand(string Username, string Password) : IRequest<AuthTokenDto>;

public class LoginCommandHandler : IRequestHandler<LoginCommand, AuthTokenDto>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly PasswordHasher<User> _passwordHasher;
    private readonly ITokenService _tokenService;

    public LoginCommandHandler(IUnitOfWork unitOfWork, ITokenService tokenService)
    {
        _unitOfWork = unitOfWork;
        _tokenService = tokenService;
        _passwordHasher = new PasswordHasher<User>();
    }

    public async Task<AuthTokenDto> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var user = await _unitOfWork.User.GetByLoginAsync(request.Username);
        if (user == null) return new AuthTokenDto()
        {
            JwtToken = null,
            RefreshToken = null,
        };
        var passwordVerificationResult = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (passwordVerificationResult == PasswordVerificationResult.Success)
        {
            await _unitOfWork.User.RemoveRefreshTokenAsync(user.Id);
            var jwtToken = _tokenService.GenerateJwtToken(user);
            var generateResult = _tokenService.GenerateRefreshToken();
            var refreshToken = new RefreshToken()
            {
                Id = Guid.NewGuid(),
                Token = generateResult.token,
                UserId = user.Id,
                User = user
            };
            await _unitOfWork.User.AddRefreshTokenAsync(refreshToken);
            await _unitOfWork.SaveAsync(cancellationToken);
            return new AuthTokenDto()
            {
                JwtToken = jwtToken,
                RefreshToken = generateResult.tokenForCookie,
            };
        }
        return new AuthTokenDto()
        {
            JwtToken = null,
            RefreshToken = null,
        };
    }
}