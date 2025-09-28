namespace Arti365.API.Domain.Repositories;

using Arti365.API.Domain.Entities;
using System;
using System.Threading;
using System.Threading.Tasks;

public interface IJobRepository
{
    Task<Job> CreateAsync(Job job, CancellationToken cancellationToken);

    Task<Job?> GetByIdAsync(Guid jobId, CancellationToken cancellationToken);

    Task UpdateAsync(Job job, CancellationToken cancellationToken);
}
