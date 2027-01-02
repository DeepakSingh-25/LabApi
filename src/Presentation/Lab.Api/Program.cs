using Lab.Api.Extensions;
using Lab.Api.Middleware;
using Lab.Api.Services;
using Lab.Application;
using Lab.Application.Interfaces.IService;
using Lab.Domain.Common;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using Lab.Persistence;
using Lab.Persistence.Context;
using Serilog;

Log.Logger = new LoggerConfiguration().WriteTo.Console().CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    // Logging (appsettings.json -> "Serilog" section)
    builder.Host.UseSerilog((context, config) => config.ReadFrom.Configuration(context.Configuration));

    // Layers
    builder.Services.AddHttpContextAccessor();
    builder.Services.AddApplicationServices();
    builder.Services.AddPersistenceServices(builder.Configuration);
    builder.Services.AddScoped<IAuthSessionService, AuthSessionService>();

    // Api
    builder.Services.AddControllers(o => o.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true)
        .ConfigureApiBehaviorOptions(o =>
        {
            // Model binding fail (bad JSON) bhi ApiResponse format me 400
            o.InvalidModelStateResponseFactory = ctx =>
            {
                var errors = ctx.ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage) ? "Invalid request." : e.ErrorMessage);
                return new BadRequestObjectResult(
                    ApiResponse<string>.Fail(string.Join(", ", errors), HttpStatusCode.BadRequest));
            };
        });
    builder.Services.AddForwardedHeadersSupport(builder.Configuration);
    builder.Services.AddRateLimiting();
    builder.Services.AddCorsPolicy(builder.Configuration);
    builder.Services.AddJwtAuthentication(builder.Configuration);
    builder.Services.AddSwaggerDocs();

    var app = builder.Build();

    if (app.Configuration.GetValue<bool>("Database:ApplyMigrationsOnStartup"))
    {
        // Finish schema changes before accepting requests. EF applies only migrations
        // missing from __EFMigrationsHistory; a failed migration stops startup.
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await db.ApplyPendingMigrationsAsync(app.Logger, app.Lifetime.ApplicationStopping);
    }
    else
    {
        app.Logger.LogWarning("Database:ApplyMigrationsOnStartup is off; pending migrations are not applied");
    }

    // Sabse pehle: rate limiter aur RefreshToken.CreatedByIp ko asli client IP mile
    app.UseForwardedHeaders();

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
    }
    else
    {
        app.UseHsts();
    }

    // Request log pehle: exception middleware andar hai, to log tak raw exception text (PII) nahi pahunchta
    app.UseSerilogRequestLogging();
    app.UseMiddleware<ExceptionHandlingMiddleware>();
    // Dev: Angular calls the plain-http port (environment.ts) directly — redirecting it to the
    // https port is a cross-origin 307 the browser can't follow (CORS + untrusted dev cert), which
    // broke every anonymous GET (me, captcha) called straight from the browser. Prod keeps HSTS + redirect.
    if (!app.Environment.IsDevelopment())
    {
        app.UseHttpsRedirection();
    }
    // Online par Angular (wwwroot) isi site se chalta hai. Dev mein wwwroot khaali, web 4200 par
    app.UseDefaultFiles();
    app.UseStaticFiles();
    app.UseCors(ServiceExtensions.CorsPolicy);
    app.UseRateLimiter();
    app.UseAuthentication();
    app.UseAuthorization();
    app.MapControllers();
    // Galat /api path par 404 hi mile; baaki har path Angular ka route hai (page refresh ke liye)
    app.MapFallback("/api/{**path}", () => Results.NotFound());
    app.MapFallbackToFile("index.html");

    app.Run();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "Lab.Api failed to start");
    Environment.ExitCode = 1;
}
finally
{
    Log.CloseAndFlush();
}

// WebApplicationFactory (tests) ke liye
public partial class Program;
