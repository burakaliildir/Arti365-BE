using Arti365.API.Domain.Entities;

namespace Arti365.API.Application.Common.Interfaces.Messaging;

public interface IJobQueuePublisher
{
    Task PublishJobCreatedAsync(Job job, CancellationToken cancellationToken);
}
