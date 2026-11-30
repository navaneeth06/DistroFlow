using DistroFlow.Api.Extensions;
using DistroFlow.Application;
using DistroFlow.Infrastructure;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);

// ---- Services (what the app is made of) ----
builder.Services.AddOpenApi();
builder.Services.AddApiControllers();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddJwtAuthentication();
builder.Services.AddCurrentTenant();
builder.Services.AddFrontendLinks(builder.Configuration);

var app = builder.Build();

// ---- Request pipeline (what happens to each request, in order) ----
app.UseExceptionHandler();
app.UseStatusCodePages();

// Probed by Docker/monitoring, which have no token.
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false }).AllowAnonymous();
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = c => c.Tags.Contains("ready") }).AllowAnonymous();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

// Lets the integration tests reference Program in WebApplicationFactory<Program>.
public partial class Program { }
