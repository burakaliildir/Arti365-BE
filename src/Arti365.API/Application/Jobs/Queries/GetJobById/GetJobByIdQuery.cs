using Arti365.API.Base;
using Arti365.API.Domain.Enums;
using Arti365.API.Domain.Repositories;
using FluentValidation;
using MediatR;

namespace Arti365.API.Application.Jobs.Queries.GetJobById;

public sealed record GetJobByIdQuery(Guid JobId) : IRequest<BaseResponse>;

public sealed class GetJobByIdQueryValidator : AbstractValidator<GetJobByIdQuery>
{
    public GetJobByIdQueryValidator()
    {
        RuleFor(x => x.JobId).NotEmpty().WithMessage("Id alanı zorunlu.");
    }
}

public sealed class GetJobByIdQueryHandler(IJobRepository jobRepository) : IRequestHandler<GetJobByIdQuery, BaseResponse>
{
    private readonly IJobRepository _jobRepository = jobRepository;

    public async Task<BaseResponse> Handle(GetJobByIdQuery request, CancellationToken cancellationToken)
    {
        var job = await _jobRepository.GetByIdAsync(request.JobId, cancellationToken);

        if (job is null)
        {
            return new BaseResponse
            {
                Success = false,
                Code = 1011,
                HttpStatusCode = StatusCodes.Status404NotFound,
                Message = $"{request.JobId} Id'li iş bulunamadı.",
                Data = null
            };
        }

        return new BaseResponse
        {
            Success = true,
            Code = 1010,
            HttpStatusCode = StatusCodes.Status200OK,
            Message = "Başarılı.",
            Data = new
            {
                job.Id,
                job.Title,
                Status = job.Status.ToSignalValue(),
                job.CreatedAt
            }
        };
    }
}
