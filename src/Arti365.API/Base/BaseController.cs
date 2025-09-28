using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.AspNetCore.RateLimiting;

namespace Arti365.API.Base;

[Route("api/[controller]")]
[ApiController]
[EnableRateLimiting("fixed")]
public abstract class BaseController(IMediator mediator) : ControllerBase
{

    protected readonly IMediator Mediator = mediator;

    protected async Task<TResponse> SendAsync<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
    {
        try
        {
            return await Mediator.Send(request, cancellationToken);
        }
        catch (ValidationException exception) when (typeof(BaseResponse).IsAssignableFrom(typeof(TResponse)))
        {
            var response = CreateErrorResponse<TResponse>(exception);
            return response;
        }
    }

    private static TResponse CreateErrorResponse<TResponse>(ValidationException exception)
    {
        var response = Activator.CreateInstance<TResponse>();

        if (response is BaseResponse baseResponse)
        {
            baseResponse.Success = false;
            baseResponse.HttpStatusCode = StatusCodes.Status400BadRequest;
            baseResponse.Message = string.Join(" | ", exception.Errors.Select(error => error.ErrorMessage));
            baseResponse.Data = null;
        }

        return response;
    }

    protected IActionResult HandleResponse<T>(T response) where T : BaseResponse
    {
        return StatusCode(response.HttpStatusCode, response);
    }

}
