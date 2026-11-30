using MediatR;
using Microsoft.AspNetCore.Identity;
using Wordition.Application.Interfaces.Repositories;
using Wordition.Domain.Entities;
using Wordition.Domain.Exceptions;
using Wordition.Domain.ValueObjects;

namespace Wordition.Application.UseCases.Auth.Commands;

public record RegisterCommand(string Username, string Password, Email? Email) : IRequest;

public class RegisterCommandHandler : IRequestHandler<RegisterCommand>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly PasswordHasher<User> _passwordHasher;

    public RegisterCommandHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
        _passwordHasher = new PasswordHasher<User>();
    }

    public async Task Handle(RegisterCommand request, CancellationToken cancellationToken)
    {
        var user = await _unitOfWork.User.GetByLoginAsync(request.Username);
        if (user != null)
            throw new NotUniqueLoginException(request.Username);

        user = new User()
        {
            Id = Guid.NewGuid(),
            Login = request.Username,
            Email = request.Email
        };
        var passwordHash = _passwordHasher.HashPassword(user, request.Password);
        user.PasswordHash = passwordHash;
        await _unitOfWork.User.AddUserAsync(user);
        await _unitOfWork.SaveAsync(cancellationToken);
    }
}