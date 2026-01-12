using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Configuration;
using Serilog;
using Orleans.Configuration;
using System.Net;
using Microsoft.Data.SqlClient;

var connectionString = "Server=supportsql01;Database=OrleansDemoAntigravity;User Id=angravlogin;Password=Password2!;TrustServerCertificate=True;";

var builder = WebApplication.CreateBuilder(args);

Console.WriteLine("DEBUG CHECK: Starting with appsettings.json logic...");

// Configure Serilog
builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .WriteTo.Console()
    .WriteTo.Async(a => a.File("logs/silo-.log", rollingInterval: RollingInterval.Day))
    .WriteTo.MSSqlServer(
        connectionString: connectionString,
        sinkOptions: new Serilog.Sinks.MSSqlServer.MSSqlServerSinkOptions
        {
            TableName = "Logs",
            AutoCreateSqlTable = true
        }));

// Configure Orleans
builder.Host.UseOrleans((context, silo) =>
{
    // Connection string is now defined at the top level


    silo.UseAdoNetClustering(options =>
    {
        options.Invariant = "Microsoft.Data.SqlClient";
        options.ConnectionString = connectionString;
    })
    .Configure<ClusterOptions>(options =>
    {
        options.ClusterId = "rolling-upgrade-demo";
        options.ServiceId = "OrleansRollingUpgrade";
    })
    .AddAdoNetGrainStorage("OrleansStorage", options =>
    {
        options.Invariant = "Microsoft.Data.SqlClient";
        options.ConnectionString = connectionString;
    })
    .ConfigureEndpoints(siloPort: context.Configuration.GetValue<int>("SiloPort", 11111),
                        gatewayPort: context.Configuration.GetValue<int>("GatewayPort", 30000))
    .UseDashboard(options =>
    {
        options.Port = context.Configuration.GetValue<int>("DashboardPort", 8080);
        options.HostSelf = true;
    });
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll",
        builder => builder
            .AllowAnyOrigin()
            .AllowAnyMethod()
            .AllowAnyHeader());
});

builder.Services.AddHealthChecks()
    .AddSqlServer(connectionString);

var app = builder.Build();

// Startup Connectivity Check
try
{
    using var conn = new SqlConnection(connectionString);
    conn.Open();
    Console.WriteLine("SQL Server connection test: SUCCESS");
}
catch (Exception ex)
{
    Console.Error.WriteLine($"SQL Server connection test: FAILED. Error: {ex.Message}");
    // Optionally: throw; // to stop startup
}

app.UseSerilogRequestLogging(options =>
{
    options.GetLevel = (httpContext, elapsed, ex) => Serilog.Events.LogEventLevel.Debug;
});

app.UseCors("AllowAll");

app.MapHealthChecks("/health");

app.MapGet("/", () => "Orleans Rolling Upgrade API is running.");

app.MapGet("/player/{id}", async (IClusterClient client, long id) =>
{
    var grain = client.GetGrain<OrleansRollingUpgrade.Grains.IPlayerGrain>(id);
    var credits = await grain.GetCredits();
    var points = await grain.GetPoints();
    return Results.Ok(new { Credits = credits, Points = points });
});

app.MapPost("/player/{id}/play", async (IClusterClient client, long id) =>
{
    var grain = client.GetGrain<OrleansRollingUpgrade.Grains.IPlayerGrain>(id);
    await grain.Play();
    var credits = await grain.GetCredits();
    return Results.Ok(new { Credits = credits });
});

app.MapGet("/game/{id}", async (IClusterClient client, long id) =>
{
    var grain = client.GetGrain<OrleansRollingUpgrade.Grains.IGameGrain>(id);
    var stats = await grain.GetStats();
    return Results.Ok(new { TotalCreditsIn = stats.TotalCreditsIn, TotalCreditsOut = stats.TotalCreditsOut });
});

app.MapGet("/version", async (IClusterClient client) =>
{
    var grain = client.GetGrain<OrleansRollingUpgrade.Grains.IVersionGrain>(0);
    var version = await grain.GetVersionAsync();
    return Results.Ok(new { Version = version });
});

app.MapGet("/version/v2", async (IClusterClient client) =>
{
    var grain = client.GetGrain<OrleansRollingUpgrade.Grains.IVersionGrain>(0);
    var version = await grain.GetVersion2Async();
    return Results.Ok(new { Version = version });
});

app.MapPost("/admin/stop", (IHostApplicationLifetime lifetime) =>
{
    lifetime.StopApplication();
    return Results.Ok("Stopping...");
});

app.Run();
