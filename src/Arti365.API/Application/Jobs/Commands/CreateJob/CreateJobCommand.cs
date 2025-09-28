using Arti365.API.Application.Common.Interfaces.Messaging;
using Arti365.API.Application.Common.Interfaces.Notifications;
using Arti365.API.Base;
using Arti365.API.Domain.Entities;
using Arti365.API.Domain.Enums;
using Arti365.API.Domain.Repositories;
using FluentValidation;
using MediatR;

namespace Arti365.API.Application.Jobs.Commands.CreateJob;

public sealed record CreateJobCommand(string Title) : IRequest<BaseResponse>;

public sealed class CreateJobCommandValidator : AbstractValidator<CreateJobCommand>
{
    public CreateJobCommandValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("İş başlığı alanı zorunludur.")
            .MaximumLength(150).WithMessage("En fazla 150 karakter uzunluğunda olabilir.");
    }
}

public sealed class CreateJobCommandHandler(
    IJobRepository jobRepository,
    IJobQueuePublisher jobQueuePublisher,
    IJobStatusNotifier jobStatusNotifier) : IRequestHandler<CreateJobCommand, BaseResponse>
{
    private readonly IJobRepository _jobRepository = jobRepository;
    private readonly IJobQueuePublisher _jobQueuePublisher = jobQueuePublisher;
    private readonly IJobStatusNotifier _jobStatusNotifier = jobStatusNotifier;

    public async Task<BaseResponse> Handle(CreateJobCommand request, CancellationToken cancellationToken)
    {
        var job = new Job
        {
            Id = Guid.NewGuid(),
            Title = request.Title.Trim(),
            Status = JobStatus.Queued,
            CreatedAt = DateTime.UtcNow
        };

        await _jobRepository.CreateAsync(job, cancellationToken);

        await _jobStatusNotifier.NotifyStatusChangedAsync(job, cancellationToken);

        try
        {
            await _jobQueuePublisher.PublishJobCreatedAsync(job, cancellationToken);
        }
        catch (Exception)
        {
            job.Status = JobStatus.Failed;
            await _jobRepository.UpdateAsync(job, cancellationToken);
            await _jobStatusNotifier.NotifyStatusChangedAsync(job, cancellationToken);

            return new BaseResponse
            {
                Success = false,
                Code = 1001,
                HttpStatusCode = StatusCodes.Status500InternalServerError,
                Message = "Kuyruğa gönderilirken sorun oluştu.",
                Data = new { jobId = job.Id }
            };
        }

        return new BaseResponse
        {
            Success = true,
            Code = 1000,
            HttpStatusCode = StatusCodes.Status202Accepted,
            Message = "Başarılı.",
            Data = new { jobId = job.Id }
        };
    }
}
