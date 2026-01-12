using System.Diagnostics;

using System.Diagnostics;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;

using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.Async(a => a.File("logs/manager-.log", rollingInterval: RollingInterval.Day))
    .WriteTo.MSSqlServer(
        connectionString: "Server=supportsql01;Database=OrleansDemoAntigravity;User Id=angravlogin;Password=Password2!;TrustServerCertificate=True;",
        sinkOptions: new Serilog.Sinks.MSSqlServer.MSSqlServerSinkOptions
        {
            TableName = "Logs",
            AutoCreateSqlTable = true
        })
    .CreateLogger();

builder.Host.UseSerilog();

builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();

var app = builder.Build();

app.UseBlazorFrameworkFiles();
app.UseStaticFiles();

app.UseSerilogRequestLogging(options =>
{
    options.GetLevel = (httpContext, elapsed, ex) => Serilog.Events.LogEventLevel.Debug;
});

app.UseRouting();

app.MapRazorPages();
app.MapControllers();
app.MapFallbackToFile("index.html");

// Process State Management
var state = new ProcessState();

// Control API
app.MapGet("/api/status", () =>
{
    // Check if processes are actually alive based on PID
    if (state.V1Running && state.V1Pid > 0)
    {
        try { Process.GetProcessById(state.V1Pid); } catch { state.V1Running = false; }
    }
    if (state.V2Running && state.V2Pid > 0)
    {
        try { Process.GetProcessById(state.V2Pid); } catch { state.V2Running = false; }
    }
    return Results.Ok(state);
});

app.MapPost("/api/control/v1/start", () =>
{
    if (state.V1Running) return Results.Conflict("V1 already running");
    
    var startInfo = new ProcessStartInfo
    {
        FileName = @"c:\Users\clock\source\repos\OrleansTest\v1_verified\OrleansRollingUpgrade.Api.exe",
        Arguments = "--urls \"http://localhost:5001\" --SiloPort 11111 --GatewayPort 30000 --DashboardPort 8080",
        UseShellExecute = false,
        CreateNoWindow = true,
        WorkingDirectory = @"c:\Users\clock\source\repos\OrleansTest\v1_verified",
        RedirectStandardOutput = true,
        RedirectStandardError = true
    };
    
    try 
    {
        var p = new Process();
        p.StartInfo = startInfo;
        p.OutputDataReceived += (s, e) => { if (!string.IsNullOrEmpty(e.Data)) Log.Information("[V1 OUT] {Data}", e.Data); };
        p.ErrorDataReceived += (s, e) => { if (!string.IsNullOrEmpty(e.Data)) Log.Error("[V1 ERR] {Data}", e.Data); };
        p.Start();
        p.BeginOutputReadLine();
        p.BeginErrorReadLine();

        state.V1Running = true;
        state.V1Pid = p.Id;
        Log.Information("Started V1 with PID {Pid}", p.Id);
        return Results.Ok("Started V1");
    }
    catch (Exception ex) 
    { 
        Log.Error(ex, "Failed to start V1");
        return Results.Problem(ex.Message); 
    }
});

app.MapPost("/api/control/v2/start", () =>
{
    if (state.V2Running) return Results.Conflict("V2 already running");
    
    var startInfo = new ProcessStartInfo
    {
        FileName = @"c:\Users\clock\source\repos\OrleansTest\v2_verified\OrleansRollingUpgrade.Api.exe",
        Arguments = "--urls \"http://localhost:5002\" --SiloPort 11112 --GatewayPort 30001 --DashboardPort 8081",
        UseShellExecute = false,
        CreateNoWindow = true,
        WorkingDirectory = @"c:\Users\clock\source\repos\OrleansTest\v2_verified",
        RedirectStandardOutput = true,
        RedirectStandardError = true
    };
    
    try 
    {
        var p = new Process();
        p.StartInfo = startInfo;
        p.OutputDataReceived += (s, e) => { if (!string.IsNullOrEmpty(e.Data)) Log.Information("[V2 OUT] {Data}", e.Data); };
        p.ErrorDataReceived += (s, e) => { if (!string.IsNullOrEmpty(e.Data)) Log.Error("[V2 ERR] {Data}", e.Data); };
        p.Start();
        p.BeginOutputReadLine();
        p.BeginErrorReadLine();

        state.V2Running = true;
        state.V2Pid = p.Id;
        Log.Information("Started V2 with PID {Pid}", p.Id);
        return Results.Ok("Started V2");
    }
    catch (Exception ex) 
    { 
        Log.Error(ex, "Failed to start V2");
        return Results.Problem(ex.Message); 
    }
});

app.MapPost("/api/control/v1/stop", async () =>
{
    if (!state.V1Running && state.V1Pid == 0) return Results.Ok("V1 not running");
    
    try
    {
        using var client = new HttpClient();
        var response = await client.PostAsync("http://localhost:5001/admin/stop", null);
        if (response.IsSuccessStatusCode)
        {
             await Task.Delay(2000);
             state.V1Running = false;
             state.V1Pid = 0;
             Log.Information("Stopped V1 (Graceful)");
             return Results.Ok("Stopped V1 (Graceful)");
        }
    }
    catch (Exception ex)
    {
        Log.Warning(ex, "[StopV1] Graceful stop failed");
    }
    
    // Fallback kill
    try
    {
        if (state.V1Pid > 0) 
        {
            Log.Information("[StopV1] Killing PID {Pid}", state.V1Pid);
            Process.GetProcessById(state.V1Pid).Kill();
        }
    }
    catch (Exception ex)
    {
        Log.Error(ex, "[StopV1] Kill failed");
    }
    state.V1Running = false;
    state.V1Pid = 0;
    return Results.Ok("Stopped V1 (Force)");
});

app.MapPost("/api/control/v2/stop", async () =>
{
    if (!state.V2Running && state.V2Pid == 0) return Results.Ok("V2 not running");
    
    try
    {
        using var client = new HttpClient();
        var response = await client.PostAsync("http://localhost:5002/admin/stop", null);
        if (response.IsSuccessStatusCode)
        {
             await Task.Delay(2000);
             state.V2Running = false;
             state.V2Pid = 0;
             Log.Information("Stopped V2 (Graceful)");
             return Results.Ok("Stopped V2 (Graceful)");
        }
    }
    catch (Exception ex)
    {
        Log.Warning(ex, "[StopV2] Graceful stop failed");
    }
    
    // Fallback kill
    try
    {
        if (state.V2Pid > 0) 
        {
            Log.Information("[StopV2] Killing PID {Pid}", state.V2Pid);
            Process.GetProcessById(state.V2Pid).Kill();
        }
    }
    catch (Exception ex)
    {
        Log.Error(ex, "[StopV2] Kill failed");
    }
    state.V2Running = false;
    state.V2Pid = 0;
    return Results.Ok("Stopped V2 (Force)");
});

Log.Information("===================================================");
Log.Information("Manager Service Started");
Log.Information("GUI available at: http://localhost:8888");
Log.Information("===================================================");

app.Run();

class ProcessState
{
    public bool V1Running { get; set; }
    public int V1Pid { get; set; }
    public bool V2Running { get; set; }
    public int V2Pid { get; set; }
}
