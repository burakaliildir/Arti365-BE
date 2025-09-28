using Arti365.API.Domain.Entities;
using Arti365.API.Domain.Repositories;
using System.Collections.Concurrent;

namespace Arti365.API.Infrastructure.Repositories;

public class InMemoryJobRepository : IJobRepository
{
    private readonly ConcurrentDictionary<Guid, Job> _jobs = new();

    public Task<Job> CreateAsync(Job job, CancellationToken cancellationToken)
    {
        if (!_jobs.TryAdd(job.Id, job))
        {
            throw new InvalidOperationException($"Zaten böyle bir JobId deðeri bulunmakta. | {job.Id}");
        }

        return Task.FromResult(job);
    }

    public Task<Job?> GetByIdAsync(Guid jobId, CancellationToken cancellationToken)
    {
        _jobs.TryGetValue(jobId, out var job);
        return Task.FromResult(job);
    }

    public Task UpdateAsync(Job job, CancellationToken cancellationToken)
    {
        _jobs.AddOrUpdate(job.Id, job, (_, _) => job);
        return Task.CompletedTask;
    }
}
