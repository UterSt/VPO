using System.Text;
using Asp.Versioning;
using FSRS.Core.Configurations;
using FSRS.Core.Extensions;
using FSRS.Core.Interfaces;
using FSRS.Core.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;
using Wordition.API.OpenApi;
using Wordition.API.Middleware;
using Wordition.Application.DTO;
using Wordition.Application.Interfaces;
using Wordition.Application.Interfaces.Repositories;
using Wordition.Application.Interfaces.Services;
using Wordition.Application.Services;
using Wordition.Infrastructure.Context;
using Wordition.Infrastructure.ExceptionHandlers;
using Wordition.Infrastructure.Repositories;
using Wordition.Infrastructure.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<WorditionDbContext>(option =>
    option.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddProblemDetails();

builder.Services.AddExceptionHandler<NotFoundExceptionHandler>();
builder.Services.AddExceptionHandler<NotUniqueLoginHandler>();
builder.Services.AddExceptionHandler<ForbiddenExceptionHandler>();
builder.Services.AddExceptionHandler<BadGatewayExceptionHandler>();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddOpenApi("v1", options =>
    options.AddDocumentTransformer<BearerSecuritySchemeTransformer>()
);

builder.Services.AddApiVersioning(option =>
    {
        option.DefaultApiVersion = new ApiVersion(1);
        option.AssumeDefaultVersionWhenUnspecified = true;
        option.ReportApiVersions = true;

        option.ApiVersionReader = ApiVersionReader.Combine(
            new UrlSegmentApiVersionReader()
        );
    })
    .AddApiExplorer(options =>
    {
        options.GroupNameFormat = "'v'VVV";
        options.SubstituteApiVersionInUrl = true;
    });

builder.Services.AddControllers();
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        policy.WithOrigins("https://wordition.kilbas.net")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});
builder.Services.AddAuthorization();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(option =>
    {
        option.TokenValidationParameters = new TokenValidationParameters()
        {
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audience"],
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!)),
            ValidateLifetime = true
        };
    });

builder.Services.AddMediatR(configuration =>
{
    configuration.RegisterServicesFromAssemblyContaining<IApplicationAssemblyMarker>();
});
builder.Services.AddScoped<IUnitOfWork, EfUnitOfWork>();
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddHttpClient<ITranslatorService, MyMemoryTranslatorService>(f =>
{
    f.BaseAddress = new Uri(builder.Configuration["Translator:BaseAddress"]!);
});
builder.Services.AddSingleton<ISchedulerFactory>(new SchedulerFactory(new SchedulerOptions()
{
    DesiredRetention = 0.9,
    MaximumInterval = 365,
    EnableFuzzing = true,
}));
//builder.Services.AddScoped<ICardService, CardService>();

var app = builder.Build();

app.UseMiddleware<RequestAuditMiddleware>();
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options =>
    {
        options.DisableAgent();

        var apiVersionDescriptions = app.DescribeApiVersions();

        foreach (var description in apiVersionDescriptions)
        {
            var version = description.GroupName;

            options.AddDocument(
                documentName: version,
                title: $"Wordition API {version.ToUpper()}",
                isDefault: version == "v1"
                );
        }
    });
}

app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();
app.UseHttpsRedirection();
app.MapControllers();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<WorditionDbContext>();
    db.Database.Migrate();
}

app.Run();
