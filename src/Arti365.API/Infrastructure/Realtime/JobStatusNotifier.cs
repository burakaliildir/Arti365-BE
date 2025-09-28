using Arti365.API.Application.Common.Interfaces.Notifications;
using Arti365.API.Domain.Entities;
using Arti365.API.Domain.Enums;
using Microsoft.AspNetCore.SignalR;

namespace Arti365.API.Infrastructure.Realtime;

public sealed class JobStatusNotifier(IHubContext<JobsHub> hubContext) : IJobStatusNotifier
{
    public Task NotifyStatusChangedAsync(Job job, CancellationToken cancellationToken = default)
    {
        return hubContext.Clients.All.SendAsync("JobStatusUpdated",
            new
            {
                job.Id,
                job.Title,
                Status = job.Status.ToSignalValue(),
                job.CreatedAt
            }, cancellationToken);
    }
}
