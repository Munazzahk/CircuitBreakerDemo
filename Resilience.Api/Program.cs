
using System.Diagnostics;
using Resilience.Api.Resilience;
using Resilience.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var downstreamUrl = builder.Configuration[
    "Downstream:BaseUrl"] ?? "http://localhost:5002";

builder.Services.AddHttpClient<DownstreamClient>(client =>
{
    client.BaseAddress = new Uri(downstreamUrl);
    client.Timeout = Timeout.InfiniteTimeSpan;
});

builder.Services.AddSingleton<RetryPolicy>();
builder.Services.AddSingleton<CircuitBreaker>();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

// Basic retry: no circuit breaker and no explicit timeout
app.MapGet("/demo/basic", async (
    DownstreamClient client,
    RetryPolicy retry) =>
{
    var stopwatch = Stopwatch.StartNew();

    try
    {
        var result = await retry.ExecuteAsync(
            ct => client.GetDataAsync(ct),
            maxRetries: 2);

        stopwatch.Stop();

        return Results.Ok(new
        {
            strategy = "Basic retry",
            result,
            elapsedMs = stopwatch.ElapsedMilliseconds
        });
    }
    catch (Exception ex)
    {
        stopwatch.Stop();

        return Results.Problem(
            ex.Message,
            statusCode: 503,
            extensions: new Dictionary<string, object?>
            {
                ["strategy"] = "Basic retry",
                ["elapsedMs"] = stopwatch.ElapsedMilliseconds
            });
    }
});

// Protected: circuit breaker + bounded retries + timeout
app.MapGet("/demo/protected", async (
    DownstreamClient client,
    RetryPolicy retry,
    CircuitBreaker breaker) =>
{
    var stopwatch = Stopwatch.StartNew();

    if (!breaker.TryEnter())
    {
        return Results.Problem(
            "Circuit breaker is open. Request blocked.",
            statusCode: 503,
            extensions: new Dictionary<string, object?>
            {
                ["circuitState"] = breaker.State
            });
    }

    try
    {
        var result = await retry.ExecuteAsync(
            ct => client.GetDataAsync(ct),
            maxRetries: 2,
            timeout: TimeSpan.FromMilliseconds(200));

        breaker.RecordSuccess();
        stopwatch.Stop();

        return Results.Ok(new
        {
            strategy = "Protected retry",
            result,
            elapsedMs = stopwatch.ElapsedMilliseconds,
            circuitState = breaker.State
        });
    }
    catch (Exception ex)
    {
        breaker.RecordFailure();
        stopwatch.Stop();

        return Results.Problem(
            ex.Message,
            statusCode: 503,
            extensions: new Dictionary<string, object?>
            {
                ["strategy"] = "Protected retry",
                ["elapsedMs"] = stopwatch.ElapsedMilliseconds,
                ["circuitState"] = breaker.State
            });
    }
});

app.MapGet("/circuit/status", (CircuitBreaker breaker) =>
    Results.Ok(new { state = breaker.State }));

app.MapPost("/circuit/reset", (CircuitBreaker breaker) =>
{
    breaker.Reset();
    return Results.Ok(new { message = "Circuit breaker reset." });
});

app.Run();
