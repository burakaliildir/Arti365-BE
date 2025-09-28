using Microsoft.AspNetCore.Authorization;

namespace Arti365.API.Infrastructure.Auth;
public sealed class ApiKeyRequirement : IAuthorizationRequirement
{
    public const string HeaderName = "X-Api-Key"; // http için
    public const string QueryParameterName = "api_key"; // signalR için
}
