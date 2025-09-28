namespace Arti365.API.Domain.Enums;

public static class JobStatusExtensions
{
    public static string ToSignalValue(this JobStatus status)
    {
        return status switch
        {
            JobStatus.Queued => "queued",
            JobStatus.Processing => "processing",
            JobStatus.Done => "done",
            JobStatus.Failed => "failed",
            _ => status.ToString().ToLowerInvariant()
        };
    }
}
