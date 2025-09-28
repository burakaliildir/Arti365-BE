using Arti365.API.Domain.Entities;

namespace Arti365.API.Application.Common.Interfaces.Notifications;
public interface IJobStatusNotifier
{
    Task NotifyStatusChangedAsync(Job job, CancellationToken cancellationToken = default);
}
