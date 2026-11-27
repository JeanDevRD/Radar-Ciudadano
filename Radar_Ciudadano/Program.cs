using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Radar_Ciudadano.Application.Abstractions;
using Radar_Ciudadano.Application.Institutions;
using Radar_Ciudadano.Application.Reports;
using RadarCiudadano.Core.Application;
using RadarCiudadano.Infraestructure.Persistence;
using RadarCiudadano.Infrastructure.Shared;
using RadareCiudadano.Infraestructure.Identity;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddHttpContextAccessor();

// Capas compartidas (sin AddBackgroundJobs ni RunIdentitySeedAsync: los jobs y el seed viven solo en el MVC).
builder.Services.AddPersistenceServices(builder.Configuration);
builder.Services.AddSharedLayer(builder.Configuration);
builder.Services.AddIdentityLayer(builder.Configuration);
builder.Services.AddApplicationLayer();

// CQRS exclusivo para la Web API.
builder.Services.AddScoped<IDispatcher, Dispatcher>();
builder.Services.AddScoped<IQueryHandler<GetActiveInstitutionsQuery, IReadOnlyList<InstitutionSummaryDto>>, GetActiveInstitutionsHandler>();
builder.Services.AddScoped<IQueryHandler<GetReportByCodeQuery, ReportTrackingResponse?>, GetReportByCodeHandler>();
builder.Services.AddScoped<ICommandHandler<CreateReportCommand, CreateReportCommandResult>, CreateReportHandler>();

// Errores estandarizados en formato RFC 7807 Problem Details.
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = ctx =>
    {
        ctx.ProblemDetails.Instance ??= ctx.HttpContext.Request.Path;
    };
});

// CORS configurable desde appsettings (por defecto ningún origen permitido).
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
{
    options.AddPolicy("ConfiguredOrigins", policy =>
    {
        if (allowedOrigins.Length > 0)
        {
            policy.WithOrigins(allowedOrigins)
                  .WithMethods("GET", "POST")
                  .WithHeaders("Content-Type", "Accept");
        }
    });
});

// Rate limiting por IP con 3 límites distintos según sensibilidad del endpoint.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, token) =>
    {
        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status429TooManyRequests,
            Title = "Demasiadas solicitudes",
            Detail = "Se superó el límite de peticiones permitido para tu dirección IP. Intenta nuevamente en unos segundos.",
            Instance = context.HttpContext.Request.Path
        };
        context.HttpContext.Response.ContentType = "application/problem+json";
        await context.HttpContext.Response.WriteAsJsonAsync(problem, token);
    };

    options.AddPolicy("reports-track", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 10,
            Window = TimeSpan.FromMinutes(1)
        }));

    options.AddPolicy("reports-create", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 15,
            Window = TimeSpan.FromMinutes(1)
        }));

    options.AddPolicy("institutions", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 60,
            Window = TimeSpan.FromMinutes(1)
        }));
});

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseCors("ConfiguredOrigins");
app.UseRateLimiter();
app.UseAuthorization();

app.MapMethods("/health", ["GET", "HEAD"], () => Results.Ok(new { status = "ok" })).AllowAnonymous();
app.MapControllers();

app.Run();
