using Arti365.API.Application.Jobs.Commands.CreateJob;
using Arti365.API.Application.Jobs.Queries.GetJobById;
using Arti365.API.Base;
using Arti365.API.Consts;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Arti365.API.Controllers;

[Authorize(Policy = AuthorizationPolicyNames.ApiKey)]
public sealed class JobsController : BaseController
{
    public JobsController(IMediator mediator) : base(mediator)
    {
    }

    [HttpPost]
    public async Task<IActionResult> CreateJob([FromBody] CreateJobCommand? request, CancellationToken cancellationToken)
    {
        var response = await SendAsync(request!, cancellationToken);
        return HandleResponse(response);
    }

    [HttpGet("{jobId:guid}")]
    public async Task<IActionResult> GetJobById(Guid jobId, CancellationToken cancellationToken)
    {
        var response = await SendAsync(new GetJobByIdQuery(jobId), cancellationToken);
        return HandleResponse(response);
    }

}
