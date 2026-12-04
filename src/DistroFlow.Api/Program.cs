using DistroFlow.Api.Extensions;
using DistroFlow.Application;
using DistroFlow.Infrastructure;
using DistroFlow.Infrastructure.Storage;
using Microsoft.Extensions.FileProviders;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSerilog((services, logger) => logger
    .ReadFrom.Configuration(builder.Configuration)
    .ReadFrom.Services(services));

builder.Services.AddOpenApi();
builder.Services.AddApiControllers();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddJwtAuthentication();
builder.Services.AddCurrentTenant();
builder.Services.AddFrontendLinks(builder.Configuration);
builder.Services.AddAuthRateLimiting(builder.Configuration);

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseSerilogRequestLogging();

// Probed by Docker/monitoring, which have no token.
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false }).AllowAnonymous();
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = c => c.Tags.Contains("ready") }).AllowAnonymous();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
}

app.UseHttpsRedirection();

// Uploaded images. Public on purpose so <img> tags work without a token; the random file names
// can't be guessed or listed. Its own branch, so a missing file is a plain 404 and never reaches auth.
app.Map(LocalFileStorage.UrlPath, media => media.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(app.Services.GetRequiredService<LocalFileStorage>().RootPath),
    OnPrepareResponse = context =>
    {
        // A name never changes content, so browsers may cache it for a year.
        context.Context.Response.Headers.CacheControl = "public, max-age=31536000, immutable";
        context.Context.Response.Headers.XContentTypeOptions = "nosniff";
    }
}));

app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

// For WebApplicationFactory<Program> in the integration tests.
public partial class Program { }
