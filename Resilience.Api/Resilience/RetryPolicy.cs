
namespace Resilience.Api.Resilience;

public class RetryPolicy
{
    public async Task<T> ExecuteAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        int maxRetries,
        TimeSpan? timeout = null)
    {
        for (int attempt = 0; ; attempt++)
        {
            try
            {
                using var cts = timeout.HasValue
                    ? new CancellationTokenSource(timeout.Value)
                    : new CancellationTokenSource();

                return await operation(cts.Token);
            }
            catch (Exception ex) when (
                (ex is HttpRequestException ||
                 ex is TaskCanceledException) &&
                attempt < maxRetries)
            {
                // Retry the request.
            }
        }
    }
}
