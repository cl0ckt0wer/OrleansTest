using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Configuration;
using Serilog;
using Orleans.Configuration;
using System.Net;

var builder = WebApplication.CreateBuilder(args);

Console.WriteLine("DEBUG CHECK: Starting with appsettings.json logic...");

// Configure Serilog
//builder.Host.UseSerilog((context, services, configuration) => configuration
//    .ReadFrom.Configuration(context.Configuration));

// Configure Orleans
builder.Host.UseOrleans((context, silo) =>
{
    var connectionString = "Server=supportsql01;Database=OrleansDemoAntigravity;User Id=angravlogin;Password=Password2!;TrustServerCertificate=True;";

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
                        gatewayPort: context.Configuration.GetValue<int>("GatewayPort", 30000));
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll",
        builder => builder
            .AllowAnyOrigin()
            .AllowAnyMethod()
            .AllowAnyHeader());
});

var app = builder.Build();

app.UseCors("AllowAll");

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

app.Run();
