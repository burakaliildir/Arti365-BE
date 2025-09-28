using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.SignalR;

namespace Arti365.API.Infrastructure.Auth;

public sealed class ApiKeyAuthorizationHandler(
    IConfiguration configuration,
    ILogger<ApiKeyAuthorizationHandler> logger) : AuthorizationHandler<ApiKeyRequirement>
{
    private readonly string _configuredApiKey = configuration["BASIC_AUTH_API_KEY"] ?? string.Empty;
    private readonly ILogger<ApiKeyAuthorizationHandler> _logger = logger;

    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, ApiKeyRequirement requirement)
    {
        if (string.IsNullOrWhiteSpace(_configuredApiKey))
        {
            _logger.LogWarning("API key ayarlarda bulunamadı.");
            context.Fail(new AuthorizationFailureReason(this, "API key ayarlarda bulunamadı."));
            return Task.CompletedTask;
        }

        var httpContext = GetHttpContext(context.Resource);

        if (httpContext is null)
        {
            context.Fail();
            return Task.CompletedTask;
        }

        var providedApiKey = ExtractApiKey(httpContext);

        if (string.IsNullOrWhiteSpace(providedApiKey))
        {
            _logger.LogWarning("API key sağlanmadı.");
            httpContext.Response.StatusCode = StatusCodes.Status401Unauthorized;
            context.Fail();
            return Task.CompletedTask;
        }

        if (!string.Equals(providedApiKey, _configuredApiKey, StringComparison.Ordinal))
        {
            _logger.LogWarning("Geçersiz API key sağlandı.");
            httpContext.Response.StatusCode = StatusCodes.Status401Unauthorized;
            context.Fail();
            return Task.CompletedTask;
        }

        context.Succeed(requirement);
        return Task.CompletedTask;
    }

    private static string? ExtractApiKey(HttpContext httpContext)
    {
        if (httpContext.Request.Headers.TryGetValue(ApiKeyRequirement.HeaderName, out var headerValues))
        {
            foreach (var value in headerValues)
            {
                if (!string.IsNullOrWhiteSpace(value))
                {
                    return value;
                }
            }
        }

        if (httpContext.Request.Query.TryGetValue(ApiKeyRequirement.QueryParameterName, out var queryValues))
        {
            foreach (var value in queryValues)
            {
                if (!string.IsNullOrWhiteSpace(value))
                {
                    return value;
                }
            }
        }

        return null;
    }

    private static HttpContext? GetHttpContext(object? resource)
    {
        return resource switch
        {
            HttpContext context => context,
            AuthorizationFilterContext filterContext => filterContext.HttpContext,
            HubInvocationContext hubInvocationContext => hubInvocationContext.Context.GetHttpContext(),
            HubConnectionContext hubConnectionContext => hubConnectionContext.GetHttpContext(),
            _ => null
        };
    }
}
