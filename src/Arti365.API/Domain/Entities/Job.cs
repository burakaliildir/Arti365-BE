using Arti365.API.Domain.Enums;

namespace Arti365.API.Domain.Entities;

public class Job
{
    public Guid Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public JobStatus Status { get; set; } = JobStatus.Queued;
    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;
}
