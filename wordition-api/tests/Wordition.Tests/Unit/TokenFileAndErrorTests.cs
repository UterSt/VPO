using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.IdentityModel.Tokens;
using Wordition.Application.DTO;
using Wordition.Application.DTO.Texts;
using Wordition.Application.UseCases;
using Wordition.Application.UseCases.Texts.Factory;
using Wordition.Domain.Entities;
using Wordition.Domain.Enums;
using Wordition.Domain.Exceptions;
using Wordition.Domain.ValueObjects;
using Wordition.Infrastructure.ExceptionHandlers;
using Wordition.Infrastructure.Services;

namespace Wordition.Tests.Unit;

[Trait("Category", "Unit")]
public class TokenFileAndErrorTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Jwt_GeneratedToken_HasValidSignatureOwnerExpiryAndOptionalEmail(bool hasEmail)
    {
        // Arrange
        const string key = "test-secret-longer-than-thirty-two-bytes";
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        { ["Jwt:Key"] = key, ["Jwt:Issuer"] = "issuer", ["Jwt:Audience"] = "audience" }).Build();
        var user = new User
        {
            Id = Guid.NewGuid(),
            Login = "reader",
            Email = hasEmail ? new Email { Value = "reader@example.com" } : null
        };
        var before = DateTime.UtcNow;
        // Act
        var encoded = new TokenService(config).GenerateJwtToken(user);
        var handler = new JwtSecurityTokenHandler();
        var principal = handler.ValidateToken(encoded, new TokenValidationParameters
        {
            ValidIssuer = "issuer",
            ValidAudience = "audience",
            ValidateLifetime = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
            ValidateIssuerSigningKey = true,
            ClockSkew = TimeSpan.Zero
        }, out var token);
        // Assert
        Assert.Equal(user.Id.ToString(), principal.FindFirstValue(ClaimTypes.NameIdentifier));
        Assert.Equal(user.Login, principal.FindFirstValue(ClaimTypes.Name));
        Assert.Equal(hasEmail ? user.Email!.Value : null, principal.FindFirstValue(ClaimTypes.Email));
        Assert.Equal(SecurityAlgorithms.HmacSha256, ((JwtSecurityToken)token).Header.Alg);
        Assert.InRange(token.ValidTo, before.AddMinutes(30).AddSeconds(-1), DateTime.UtcNow.AddMinutes(30));
    }

    [Fact]
    public void Refresh_Generation_ReturnsDistinctUrlSafeCookiesAndSha256Hashes()
    {
        // Arrange
        var service = new TokenService(new ConfigurationBuilder().Build());
        // Act
        var first = service.GenerateRefreshToken();
        var second = service.GenerateRefreshToken();
        // Assert
        Assert.NotEqual(first.tokenForCookie, second.tokenForCookie);
        Assert.Matches("^[A-Za-z0-9_-]{43}$", first.tokenForCookie);
        Assert.Equal(Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(first.tokenForCookie))), first.token);
        Assert.Equal(first.token, service.GetHashToken(first.tokenForCookie));
        Assert.NotEqual(first.token, second.token);
    }

    [Theory]
    [InlineData("", 0)]
    [InlineData("Hello world!", 4)]
    [InlineData("123 45", 3)]
    [InlineData("\r\n", 1)]
    public void Tokenizer_SupportedInput_PreservesContentOffsetsAndTypes(string text, int count)
    {
        // Arrange / Act
        var tokens = TextTokenizer.Tokenize(text);
        // Assert
        Assert.Equal(count, tokens.Count);
        Assert.Equal(text, string.Concat(tokens.Select(t => t.Content)));
        Assert.All(tokens, t => Assert.Equal(t.Content, text.Substring(t.Position, t.Content.Length)));
        if (text == "Hello world!")
            Assert.Equal(new[] { WordTokenType.Word, WordTokenType.Space, WordTokenType.Word, WordTokenType.Point }, tokens.Select(t => t.Type));
    }

    [Theory]
    [InlineData("file.TXT", ".txt")]
    [InlineData("file.docx", ".docx")]
    [InlineData("noextension", "")]
    public void FileExtension_SupportedOrAbsent_IsNormalized(string name, string expected)
    {
        // Arrange
        var request = new TextRequest { Title = "Reading", File = new FormFile(Stream.Null, 0, 0, "File", name) };
        // Act
        var extension = FileExtensionValidation.GetExtension(request);
        // Assert
        Assert.Equal(expected, extension);
    }

    [Fact]
    public void FileExtension_Unsupported_ThrowsValidationException()
    {
        // Arrange
        var request = new TextRequest { Title = "Reading", File = new FormFile(Stream.Null, 0, 0, "File", "file.pdf") };
        // Act / Assert
        Assert.Throws<ValidationException>(() => FileExtensionValidation.GetExtension(request));
        Assert.Equal("", FileExtensionValidation.GetExtension(new TextRequest { Title = "Reading" }));
    }

    [Fact]
    public async Task TxtStrategy_ReadsUtf8AndFactorySelectsReaders()
    {
        // Arrange
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("Hello мир!"));
        var reader = FileReaderFactory.GetStrategy(".txt");
        // Act
        var text = await reader.ReadFile(stream, default);
        // Assert
        Assert.Equal("Hello мир!", text);
        Assert.IsType<TxtReaderStrategy>(reader);
        Assert.IsType<DocxReaderStrategy>(FileReaderFactory.GetStrategy(".docx"));
        Assert.Throws<Exception>(() => FileReaderFactory.GetStrategy(""));
    }

    [Theory]
    [InlineData(Language.Russian, "ru")]
    [InlineData(Language.English, "en")]
    [InlineData((Language)99, "99")]
    public void LanguageReduction_UsesDeclaredCodeOrFallsBack(Language value, string expected)
    {
        // Arrange / Act
        var reduction = value.GetReduction();
        // Assert
        Assert.Equal(expected, reduction);
    }

    [Theory]
    [InlineData("not-found", 404)]
    [InlineData("duplicate", 409)]
    [InlineData("forbidden", 403)]
    [InlineData("gateway", 502)]
    [InlineData("global", 500)]
    public async Task ExceptionHandlers_MatchingException_WriteSafeStructuredResponse(string kind, int status)
    {
        // Arrange
        var (handler, exception) = Handler(kind);
        var context = new DefaultHttpContext { TraceIdentifier = "test-trace" };
        context.Response.Body = new MemoryStream();
        // Act
        var handled = await handler.TryHandleAsync(context, exception, default);
        // Assert
        Assert.True(handled);
        Assert.Equal(status, context.Response.StatusCode);
        context.Response.Body.Position = 0;
        var json = await System.Text.Json.JsonDocument.ParseAsync(context.Response.Body);
        Assert.Equal(status, json.RootElement.GetProperty("statusCode").GetInt32());
        Assert.Equal("test-trace", json.RootElement.GetProperty("traceId").GetString());
        Assert.False(string.IsNullOrEmpty(json.RootElement.GetProperty("message").GetString()));
        Assert.DoesNotContain("private-details", json.RootElement.ToString());
    }

    [Theory]
    [InlineData("not-found")]
    [InlineData("duplicate")]
    [InlineData("forbidden")]
    [InlineData("gateway")]
    public async Task ExceptionHandlers_UnrelatedException_DelegateWithoutWriting(string kind)
    {
        // Arrange
        var (handler, _) = Handler(kind);
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        // Act
        var handled = await handler.TryHandleAsync(context, new Exception("private-details"), default);
        // Assert
        Assert.False(handled);
        Assert.Equal(0, context.Response.Body.Length);
    }

    private static (IExceptionHandler, Exception) Handler(string kind) => kind switch
    {
        "not-found" => (new NotFoundExceptionHandler(NullLogger<NotFoundExceptionHandler>.Instance), new NotFoundException("private-details", 1)),
        "duplicate" => (new NotUniqueLoginHandler(NullLogger<NotUniqueLoginHandler>.Instance), new NotUniqueLoginException("private-details")),
        "forbidden" => (new ForbiddenExceptionHandler(NullLogger<ForbiddenExceptionHandler>.Instance), new ForbiddenException(Guid.NewGuid(), "private-details", "1")),
        "gateway" => (new BadGatewayExceptionHandler(NullLogger<BadGatewayExceptionHandler>.Instance), new BadGatewayException("private-details")),
        _ => (new GlobalExceptionHandler(NullLogger<GlobalExceptionHandler>.Instance), new Exception("private-details"))
    };
}
