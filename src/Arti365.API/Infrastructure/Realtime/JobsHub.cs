using Arti365.API.Consts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Arti365.API.Infrastructure.Realtime;

[Authorize(Policy = AuthorizationPolicyNames.ApiKey)]
public sealed class JobsHub : Hub
{
}
