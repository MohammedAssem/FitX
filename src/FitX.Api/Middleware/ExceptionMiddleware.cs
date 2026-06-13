using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

namespace FitX.Api.Middleware;

/// <summary>
/// Last-resort exception handler. Emits an RFC 7807 ProblemDetails so the
/// shape is consistent with validation 400s. The structured log line (with the
/// same TraceId) is written by Serilog via UseSerilogRequestLogging, so we
/// don't double-log here.
/// </summary>
public class ExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _logger;

    public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public async Task Invoke(HttpContext ctx)
    {
        try
        {
            await _next(ctx);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception for {Path} (TraceId={TraceId})",
                ctx.Request.Path, ctx.TraceIdentifier);

            if (ctx.Response.HasStarted)
            {
                // Can't change the response now; just bail. Serilog already recorded the failure.
                return;
            }

            ctx.Response.ContentType = "application/problem+json";
            ctx.Response.StatusCode = (int)HttpStatusCode.InternalServerError;

            var isDev = ctx.RequestServices.GetService<IHostEnvironment>()?.IsDevelopment() == true;

            var problem = new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc9110#section-15.6.1",
                Title = "An unexpected error occurred.",
                Status = StatusCodes.Status500InternalServerError,
                Detail = isDev ? ex.Message : "An unexpected error occurred. Please try again later.",
                Instance = ctx.Request.Path
            };
            problem.Extensions["traceId"] = ctx.TraceIdentifier;
            if (isDev)
            {
                problem.Extensions["exceptionType"] = ex.GetType().FullName;
                problem.Extensions["stack"] = ex.StackTrace;
            }
            // Mirror the legacy `error` field so existing client code that scans for it still works.
            problem.Extensions["error"] = problem.Detail;

            await ctx.Response.WriteAsync(JsonSerializer.Serialize(problem, JsonOpts));
        }
    }
}
