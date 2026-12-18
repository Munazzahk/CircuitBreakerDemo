
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

string mode = "success";
int delayMs = 1000;
int requestCount = 0;

// Simulated downstream endpoint
app.MapGet("/data", async () =>
{
    requestCount++;

    if (mode == "failure")
    {
        return Results.Problem(
            "Downstream service is unavailable.",
            statusCode: 503);
    }

    if (mode == "slow")
    {
        await Task.Delay(delayMs);
    }

    return Results.Ok(new
    {
        message = "Data received successfully",
        requestCount
    });
});

// Change the simulated service behavior
app.MapPost("/admin/mode", (ModeRequest request) =>
{
    if (request.Mode != "success" &&
        request.Mode != "failure" &&
        request.Mode != "slow")
    {
        return Results.BadRequest(
            "Mode must be success, failure or slow.");
    }

    mode = request.Mode;

    if (request.DelayMs.HasValue)
        delayMs = request.DelayMs.Value;

    return Results.Ok(new { mode, delayMs });
});

// Show request statistics
app.MapGet("/stats", () =>
    Results.Ok(new { requestCount, mode, delayMs }));

app.Run();

record ModeRequest(string Mode, int? DelayMs);
