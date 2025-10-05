using System.Diagnostics;
using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace EVCharging.Middleware
{
    public class RequestLoggingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<RequestLoggingMiddleware> _logger;

        public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task Invoke(HttpContext context)
        {
            var sw = Stopwatch.StartNew();
            var method = context.Request.Method;
            var path = context.Request.Path;

            var userId = context.User?.FindFirst("nic")?.Value
                         ?? context.User?.FindFirst(ClaimTypes.Name)?.Value
                         ?? "anonymous";
            var role = context.User?.FindFirst(ClaimTypes.Role)?.Value ?? "none";

            try
            {
                _logger.LogInformation("HTTP {Method} {Path} started User={UserId} Role={Role} TraceId={TraceId}",
                    method, path, userId, role, context.TraceIdentifier);

                await _next(context);

                sw.Stop();
                _logger.LogInformation("HTTP {Method} {Path} finished {StatusCode} in {ElapsedMs}ms User={UserId} Role={Role} TraceId={TraceId}",
                    method, path, context.Response.StatusCode, sw.ElapsedMilliseconds, userId, role, context.TraceIdentifier);
            }
            catch (Exception ex)
            {
                sw.Stop();
                _logger.LogError(ex, "HTTP {Method} {Path} failed after {ElapsedMs}ms User={UserId} Role={Role} TraceId={TraceId}",
                    method, path, sw.ElapsedMilliseconds, userId, role, context.TraceIdentifier);
                throw;
            }
        }
    }

    public static class RequestLoggingMiddlewareExtensions
    {
        public static IApplicationBuilder UseRequestLogging(this IApplicationBuilder app)
            => app.UseMiddleware<RequestLoggingMiddleware>();
    }
}