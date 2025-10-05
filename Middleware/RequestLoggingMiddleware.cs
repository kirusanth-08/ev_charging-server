using System.Diagnostics;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;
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
            var path = context.Request.Path + context.Request.QueryString;

            // Determine environment so we only log bodies in Development
            var env = context.RequestServices.GetService(typeof(IWebHostEnvironment)) as IWebHostEnvironment;
            var isDev = env?.IsDevelopment() ?? false;

            var userId = context.User?.FindFirst("nic")?.Value
                         ?? context.User?.FindFirst(ClaimTypes.Name)?.Value
                         ?? "anonymous";
            var role = context.User?.FindFirst(ClaimTypes.Role)?.Value ?? "none";

            try
            {
                // If in development and content exists, read and sanitize body
                string? sanitizedBody = null;
                if (isDev && context.Request.ContentLength > 0 &&
                    (context.Request.ContentType?.Contains("application/json", StringComparison.OrdinalIgnoreCase) == true ||
                     context.Request.ContentType?.Contains("text/", StringComparison.OrdinalIgnoreCase) == true))
                {
                    // Allow downstream to read the body
                    context.Request.EnableBuffering();
                    using var reader = new StreamReader(context.Request.Body, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, leaveOpen: true);
                    var body = await reader.ReadToEndAsync();
                    context.Request.Body.Position = 0;

                    if (!string.IsNullOrWhiteSpace(body))
                    {
                        try
                        {
                            if (context.Request.ContentType?.Contains("application/json", StringComparison.OrdinalIgnoreCase) == true)
                            {
                                // Log raw JSON (truncated) in development
                                sanitizedBody = body.Length > 2000 ? body.Substring(0, 2000) + "...[truncated]" : body;
                            }
                            else
                            {
                                // For text content types, just truncate long bodies
                                sanitizedBody = body.Length > 2000 ? body.Substring(0, 2000) + "...[truncated]" : body;
                            }
                        }
                        catch (Exception ex)
                        {
                            // If parsing fails, fall back to raw truncated body
                            _logger.LogDebug(ex, "Failed to parse request body for logging");
                            sanitizedBody = body.Length > 2000 ? body.Substring(0, 2000) + "...[truncated]" : body;
                        }
                    }
                }

                _logger.LogInformation("HTTP {Method} {Path} started User={UserId} Role={Role} TraceId={TraceId} Body={RequestBody}",
                    method, path, userId, role, context.TraceIdentifier, isDev ? (sanitizedBody ?? "") : "[omitted]");

                // Swap the response body so we can read it after the pipeline writes to it
                var originalBodyStream = context.Response.Body;
                await using var responseBodyStream = new MemoryStream();
                context.Response.Body = responseBodyStream;

                try
                {
                    await _next(context);

                    // Read response body
                    responseBodyStream.Position = 0;

                    string responseBodyText = string.Empty;
                    if (isDev && responseBodyStream.Length > 0)
                    {
                        using var reader = new StreamReader(responseBodyStream, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, leaveOpen: true);
                        responseBodyText = await reader.ReadToEndAsync();
                        responseBodyStream.Position = 0;

                        // Log the exact response body in Development. Cap extremely large bodies to avoid OOMs.
                        const int MaxResponseLogLength = 200_000; // 200 KB cap for safety
                        var loggedResponse = responseBodyText.Length > MaxResponseLogLength
                            ? responseBodyText.Substring(0, MaxResponseLogLength) + "...[truncated]"
                            : responseBodyText;

                        // Pick log level by status code
                        if (context.Response.StatusCode >= 500)
                        {
                            _logger.LogError("HTTP {Method} {Path} responded {StatusCode} in {ElapsedMs}ms User={UserId} Role={Role} TraceId={TraceId} ResponseBody={ResponseBody}",
                                method, path, context.Response.StatusCode, sw.ElapsedMilliseconds, userId, role, context.TraceIdentifier, loggedResponse);
                        }
                        else if (context.Response.StatusCode >= 400)
                        {
                            _logger.LogWarning("HTTP {Method} {Path} responded {StatusCode} in {ElapsedMs}ms User={UserId} Role={Role} TraceId={TraceId} ResponseBody={ResponseBody}",
                                method, path, context.Response.StatusCode, sw.ElapsedMilliseconds, userId, role, context.TraceIdentifier, loggedResponse);
                        }
                        else
                        {
                            _logger.LogInformation("HTTP {Method} {Path} responded {StatusCode} in {ElapsedMs}ms User={UserId} Role={Role} TraceId={TraceId} ResponseBody={ResponseBody}",
                                method, path, context.Response.StatusCode, sw.ElapsedMilliseconds, userId, role, context.TraceIdentifier, loggedResponse);
                        }
                    }

                    sw.Stop();
                    _logger.LogInformation("HTTP {Method} {Path} finished {StatusCode} in {ElapsedMs}ms User={UserId} Role={Role} TraceId={TraceId}",
                        method, path, context.Response.StatusCode, sw.ElapsedMilliseconds, userId, role, context.TraceIdentifier);
                }
                finally
                {
                    // Copy the contents of the new memory stream (which contains the response) to the original stream.
                    responseBodyStream.Position = 0;
                    await responseBodyStream.CopyToAsync(originalBodyStream);
                    context.Response.Body = originalBodyStream;
                }
            }
            catch (Exception ex)
            {
                sw.Stop();
                _logger.LogError(ex, "HTTP {Method} {Path} failed after {ElapsedMs}ms User={UserId} Role={Role} TraceId={TraceId}",
                    method, path, sw.ElapsedMilliseconds, userId, role, context.TraceIdentifier);
                throw;
            }
        }

        // NOTE: Sanitization removed by request. Bodies are logged raw (truncated) in Development only.
    }

    public static class RequestLoggingMiddlewareExtensions
    {
        public static IApplicationBuilder UseRequestLogging(this IApplicationBuilder app)
            => app.UseMiddleware<RequestLoggingMiddleware>();
    }
}