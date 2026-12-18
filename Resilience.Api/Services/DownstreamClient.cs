
namespace Resilience.Api.Services;

public class DownstreamClient(HttpClient httpClient)
{
    public async Task<string> GetDataAsync(
        CancellationToken cancellationToken)
    {
        var response = await httpClient.GetAsync(
            "/data", cancellationToken);

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadAsStringAsync(
            cancellationToken);
    }
}
