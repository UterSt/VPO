using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FSRS.Core.Configurations;
using FSRS.Core.Interfaces;
using FSRS.Core.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;
using Wordition.API.Controllers;
using Wordition.Application.DTO.Cards;
using Wordition.Application.Interfaces.Services;
using Wordition.Infrastructure.Context;
using Wordition.Infrastructure.Services;

namespace Wordition.Tests.Support;

// xUnit constructs and disposes a separate instance (and DB) for every test case.
public abstract class ApiTest : IAsyncLifetime
{
    private readonly string database = "wordition_test_" + Guid.NewGuid().ToString("N");
    private string adminConnection = "";
    private bool created;
    protected string Connection { get; private set; } = "";
    protected TestFactory Factory { get; private set; } = null!;
    protected HttpClient Client { get; private set; } = null!;
    protected HttpStub External { get; } = new();

    public async Task InitializeAsync()
    {
        var setting = Environment.GetEnvironmentVariable("WORDITION_TEST_POSTGRES");
        if (string.IsNullOrWhiteSpace(setting))
        {
            // Native dotnet test / IDE runs use the existing API setting too.
            // Read this project's secrets only, and never print credentials.
            var config = new ConfigurationBuilder()
                .AddUserSecrets("3311c4a1-63bf-4e1e-8d1d-2ad37ac23096")
                .Build();
            setting = config.GetConnectionString("DefaultConnection");
        }
        if (string.IsNullOrWhiteSpace(setting))
            throw new InvalidOperationException("Set WORDITION_TEST_POSTGRES or ConnectionStrings:DefaultConnection in API user-secrets. PostgreSQL with CREATE DATABASE permission is required.");
        var builder = new NpgsqlConnectionStringBuilder(setting) { Database = "postgres", Pooling = false };
        adminConnection = builder.ConnectionString;
        await using var admin = new NpgsqlConnection(adminConnection);
        await admin.OpenAsync();
        await using var command = new NpgsqlCommand($"CREATE DATABASE \"{database}\"", admin);
        await command.ExecuteNonQueryAsync();
        created = true;
        builder.Database = database;
        Connection = builder.ConnectionString;
        try
        {
            Factory = new TestFactory(Connection, External);
            Client = NewClient();
        }
        catch
        {
            await DisposeAsync();
            throw;
        }
    }

    protected HttpClient NewClient() => Factory.CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
        AllowAutoRedirect = false,
        HandleCookies = true
    });

    protected WorditionDbContext OpenDb() => new(new DbContextOptionsBuilder<WorditionDbContext>()
        .UseNpgsql(Connection).Options);

    protected async Task Login(HttpClient? client = null, string login = "reader")
    {
        client ??= Client;
        var registration = await client.PostAsJsonAsync("/api/v1/auth/register",
            new { login, password = "Password123!", email = new { value = login + "@example.com" } });
        Assert.Equal(HttpStatusCode.OK, registration.StatusCode);
        var response = await client.PostAsJsonAsync("/api/v1/auth/login", new { login, password = "Password123!" });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var token = (await response.Content.ReadAsStringAsync()).Trim('"');
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    protected async Task<Guid> Deck(HttpClient? client = null, string name = "Vocabulary")
    {
        var response = await (client ?? Client).PostAsJsonAsync("/api/v1/decks", new { name });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<Guid>());
    }

    protected async Task<CardResponse> Card(Guid deck, HttpClient? client = null)
    {
        var response = await (client ?? Client).PostAsJsonAsync("/api/v1/cards", UnitDependencies.Request(deck));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        return (await response.Content.ReadFromJsonAsync<CardResponse>())!;
    }

    protected static MultipartFormDataContent TextForm(string title = "Reading", string text = "Hello world!") => new()
    {
        { new StringContent(title), "Title" }, { new StringContent(text), "Text" },
        { new StringContent("1"), "Language" }, { new StringContent("false"), "IsPublic" }
    };

    public async Task DisposeAsync()
    {
        Client?.Dispose();
        if (Factory is not null) await Factory.DisposeAsync();
        if (!created) return;
        // The name is generated here, never taken from user configuration.
        if (!database.StartsWith("wordition_test_") || database.Length != 47)
            throw new InvalidOperationException("Unexpected temporary database name.");
        await using var admin = new NpgsqlConnection(adminConnection);
        await admin.OpenAsync();
        await using var command = new NpgsqlCommand($"DROP DATABASE \"{database}\" WITH (FORCE)", admin);
        await command.ExecuteNonQueryAsync();
        created = false;
    }
}

public sealed class TestFactory(string connection, HttpStub stub) : WebApplicationFactory<AuthController>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = connection,
            ["Jwt:Key"] = "test-only-jwt-key-at-least-thirty-two-bytes-2026",
            ["Jwt:Issuer"] = "wordition-tests",
            ["Jwt:Audience"] = "wordition-tests",
            ["Translator:BaseAddress"] = "https://translation.invalid"
        }));
        builder.ConfigureLogging(logging => logging.ClearProviders());
        builder.ConfigureServices(services =>
        {
            // Replace the HTTP transport, not ITranslatorService: production parsing executes.
            services.AddHttpClient<ITranslatorService, MyMemoryTranslatorService>()
                .ConfigurePrimaryHttpMessageHandler(() => stub);
            services.AddSingleton<ISchedulerFactory>(new SchedulerFactory(new SchedulerOptions
            {
                DesiredRetention = 0.9,
                MaximumInterval = 365,
                EnableFuzzing = false
            }));
        });
    }
}

public sealed class HttpStub : HttpMessageHandler
{
    public Uri? LastUri { get; private set; }
    public HttpStatusCode Status { get; set; } = HttpStatusCode.OK;
    public string Body { get; set; } = "{\"responseData\":{\"translatedText\":\"привет\"},\"responseStatus\":200}";
    public Exception? Failure { get; set; }
    public int Requests { get; private set; }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        LastUri = request.RequestUri;
        Requests++;
        if (Failure is not null) return Task.FromException<HttpResponseMessage>(Failure);
        return Task.FromResult(new HttpResponseMessage(Status)
        {
            Content = new StringContent(Body,
            System.Text.Encoding.UTF8, "application/json")
        });
    }
}
