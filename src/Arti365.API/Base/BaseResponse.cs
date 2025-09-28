namespace Arti365.API.Base;

public class BaseResponse
{
    public bool Success { get; set; }
    public int Code { get; set; }
    public int HttpStatusCode { get; set; } = StatusCodes.Status200OK;
    public string? Message { get; set; }
    public object? Data { get; set; }
}
