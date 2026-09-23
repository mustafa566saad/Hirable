using MediatR;
using Microsoft.Extensions.Logging;

namespace Hirable.Application.Common.Behaviours;

/// <summary>
/// MediatR pipeline behaviour that logs the start and completion of every request,
/// including elapsed time for performance monitoring.
/// </summary>
public sealed class LoggingBehaviour<TRequest, TResponse>(ILogger<LoggingBehaviour<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken ct)
    {
        var requestName = typeof(TRequest).Name;

        logger.LogInformation("Handling {RequestName}", requestName);

        var start = System.Diagnostics.Stopwatch.GetTimestamp();
        TResponse response;

        try
        {
            response = await next(ct);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Request {RequestName} failed after {ElapsedMs}ms",
                requestName, GetElapsedMs(start));
            throw;
        }

        logger.LogInformation("Handled {RequestName} in {ElapsedMs}ms",
            requestName, GetElapsedMs(start));

        return response;
    }

    private static long GetElapsedMs(long start) =>
        (long)((System.Diagnostics.Stopwatch.GetTimestamp() - start) * 1000.0
               / System.Diagnostics.Stopwatch.Frequency);
}
