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
    .ConfigureEndpoints(siloPort: context.Configuration.GetValue<int>("SiloPort", 11111),
                        gatewayPort: context.Configuration.GetValue<int>("GatewayPort", 30000));
});

var app = builder.Build();

app.MapGet("/", () => "Orleans Rolling Upgrade API is running.");

app.MapGet("/work", async (IClusterClient client, int? duration) =>
{
    var grain = client.GetGrain<OrleansRollingUpgrade.Grains.IWorkGrain>(Random.Shared.Next());
    var version = await grain.ProcessRequest(duration ?? 10);
    return Results.Ok(new { Version = version });
});

app.Run();
