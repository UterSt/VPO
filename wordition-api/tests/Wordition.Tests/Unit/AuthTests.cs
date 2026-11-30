using Microsoft.AspNetCore.Identity;
using Moq;
using Wordition.Application.DTO.Auth;
using Wordition.Application.UseCases.Auth.Commands;
using Wordition.Domain.Entities;
using Wordition.Domain.Exceptions;
using Wordition.Domain.ValueObjects;
using Wordition.Tests.Support;

namespace Wordition.Tests.Unit;

[Trait("Category", "Unit")]
public class AuthTests
{
    [Fact]
    public async Task Register_NewLogin_StoresVerifiableHashAndSaves()
    {
        // Arrange
        var d = new UnitDependencies();
        User? saved = null;
        d.Users.Setup(x => x.AddUserAsync(It.IsAny<User>())).Callback<User>(x => saved = x)
            .Returns(Task.CompletedTask);
        var email = new Email { Value = "reader@example.com" };

        // Act
        await Register(d, email);

        // Assert
        Assert.NotNull(saved);
        Assert.NotEqual(Guid.Empty, saved.Id);
        Assert.Equal("reader", saved.Login);
        Assert.Same(email, saved.Email);
        Assert.NotEqual("password123", saved.PasswordHash);
        Assert.Equal(PasswordVerificationResult.Success,
            new PasswordHasher<User>().VerifyHashedPassword(saved, saved.PasswordHash, "password123"));
        d.Work.Verify(x => x.SaveAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Register_DuplicateLogin_ThrowsWithoutWriting()
    {
        // Arrange
        var d = new UnitDependencies();
        d.Users.Setup(x => x.GetByLoginAsync("reader")).ReturnsAsync(new User());

        // Act
        var exception = await Assert.ThrowsAsync<NotUniqueLoginException>(() => Register(d, null));

        // Assert
        Assert.Contains("reader", exception.Message);
        d.Users.Verify(x => x.AddUserAsync(It.IsAny<User>()), Times.Never);
        d.Work.Verify(x => x.SaveAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData("correct")]
    [InlineData("wrong")]
    [InlineData("missing")]
    public async Task Login_Credentials_IssuesTokensOnlyForMatchingPassword(string input)
    {
        // Arrange
        var d = new UnitDependencies();
        var user = new User { Id = Guid.NewGuid(), Login = "reader" };
        user.PasswordHash = new PasswordHasher<User>().HashPassword(user, "password123");
        d.Users.Setup(x => x.GetByLoginAsync("reader")).ReturnsAsync(input == "missing" ? null : user);
        d.Tokens.Setup(x => x.GenerateJwtToken(user)).Returns("jwt");
        d.Tokens.Setup(x => x.GenerateRefreshToken()).Returns(("cookie", "hash"));

        // Act
        var password = input == "wrong" ? "incorrect" : "password123";
        var result = await new LoginCommandHandler(d.Work.Object, d.Tokens.Object)
                .Handle(new LoginCommand("reader", password), default);

        // Assert
        Assert.Equal(input == "correct" ? "jwt" : null, result.JwtToken);
        Assert.Equal(input == "correct" ? "cookie" : null, result.RefreshToken);
        d.Users.Verify(x => x.AddRefreshTokenAsync(It.Is<RefreshToken>(t =>
            t.UserId == user.Id && t.Token == "hash")), input == "correct" ? Times.Once() : Times.Never());
        d.Work.Verify(x => x.SaveAsync(It.IsAny<CancellationToken>()),
            input == "correct" ? Times.Once() : Times.Never());
    }

    [Theory]
    [InlineData("valid")]
    [InlineData("missing")]
    [InlineData("expired")]
    public async Task Refresh_TokenValidity_RotatesOnlyActiveToken(string validity)
    {
        // Arrange
        var d = new UnitDependencies();
        var user = new User { Id = Guid.NewGuid(), Login = "reader" };
        var token = new RefreshToken { Id = Guid.NewGuid(), UserId = user.Id, User = user, Token = "oldHash" };
        if (validity == "expired")
            typeof(RefreshToken).GetProperty(nameof(RefreshToken.ExpiresAt))!
                .SetValue(token, DateTime.UtcNow.AddDays(-1));
        d.Tokens.Setup(x => x.GetHashToken("oldCookie")).Returns("oldHash");
        d.Users.Setup(x => x.GetRefreshTokenAsync("oldHash")).ReturnsAsync(validity == "missing" ? null : token);
        d.Tokens.Setup(x => x.GenerateRefreshToken()).Returns(("newCookie", "newHash"));
        d.Tokens.Setup(x => x.GenerateJwtToken(user)).Returns("newJwt");

        // Act
        AuthTokenDto result = await new RefreshCommandHandler(d.Work.Object, d.Tokens.Object)
                .Handle(new RefreshCommand("oldCookie"), default);

        // Assert
        Assert.Equal(validity == "valid" ? "newJwt" : null, result.JwtToken);
        Assert.Equal(validity == "valid" ? "newCookie" : null, result.RefreshToken);
        d.Users.Verify(x => x.RemoveRefreshTokenAsync("oldHash"),
            validity == "valid" ? Times.Once() : Times.Never());
        d.Work.Verify(x => x.SaveAsync(It.IsAny<CancellationToken>()),
            validity == "valid" ? Times.Once() : Times.Never());
    }

    [Fact]
    public async Task Logout_RemovesHashRatherThanRawCookie()
    {
        // Arrange
        var d = new UnitDependencies();
        d.Tokens.Setup(x => x.GetHashToken("cookie")).Returns("hash");

        // Act
        await new LogoutCommandHandler(d.Work.Object, d.Tokens.Object).Handle(new LogoutCommand("cookie"), default);

        // Assert
        d.Users.Verify(x => x.RemoveRefreshTokenAsync("hash"), Times.Once);
        d.Users.Verify(x => x.RemoveRefreshTokenAsync("cookie"), Times.Never);
        d.Work.Verify(x => x.SaveAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    private static Task Register(UnitDependencies d, Email? email) => new RegisterCommandHandler(d.Work.Object).Handle(new RegisterCommand("reader", "password123", email), default);
}
