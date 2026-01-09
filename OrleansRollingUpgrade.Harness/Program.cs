using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Serilog;

namespace OrleansRollingUpgrade.Harness;

class Program
{
    // Configuration
    private static readonly string[] ApiUrls = { "http://localhost:5001", "http://localhost:5002" };
    private static readonly HttpClient _httpClient = new HttpClient();
    private static readonly ConcurrentDictionary<string, int> _versionCounts = new();
    private static long _requestCount = 0;
    private static long _successCount = 0;

    static async Task Main(string[] args)
    {
        Log.Logger = new LoggerConfiguration()
            .WriteTo.Console()
            .CreateLogger();

        Log.Information("Starting Harness...");

        // Start reporting loop
        _ = ReportStats();

        // Start load generator
        var cts = new CancellationTokenSource();
        // Adaptive scaling loop
        _ = Task.Run(async () =>
        {
            var tasks = new List<Task>();
            int concurrency = 1;

            while (!cts.Token.IsCancellationRequested)
            {
                // Simple heuristic: If latency is low (< 50ms) and success is high, increase load.
                // If latency is high (> 200ms), decrease load (not implemented for simplicity, just capped growth).

                // For this demo, we just ramp up to a target concurrency to generate load
                if (tasks.Count < 50)
                {
                    tasks.Add(LoadGenerator(cts.Token));
                    concurrency++;
                    Log.Information("Increasing concurrency to {Concurrency}", concurrency);
                }

                await Task.Delay(1000);
            }
        });

        Console.CancelKeyPress += (s, e) => cts.Cancel();

        // Keep main alive
        try { await Task.Delay(-1, cts.Token); } catch { }
    }

    static async Task LoadGenerator(CancellationToken token)
    {
        var random = new Random();
        while (!token.IsCancellationRequested)
        {
            var url = ApiUrls[random.Next(ApiUrls.Length)];
            var start = Stopwatch.GetTimestamp();
            try
            {
                Interlocked.Increment(ref _requestCount);
                var response = await _httpClient.GetFromJsonAsync<WorkResponse>($"{url}/work", token);

                if (response != null)
                {
                    Interlocked.Increment(ref _successCount);
                    _versionCounts.AddOrUpdate(response.Version, 1, (k, v) => v + 1);
                }
            }
            catch
            {
                // Ignore transient errors
            }

            // Basic rate limiting/think time
            await Task.Delay(50);
        }
    }

    static async Task ReportStats()
    {
        while (true)
        {
            await Task.Delay(1000);
            var reqs = Interlocked.Read(ref _requestCount);
            var succ = Interlocked.Read(ref _successCount);
            var versions = new Dictionary<string, int>(_versionCounts);

            // clear for next interval (approximate)
            _versionCounts.Clear();
            Interlocked.Exchange(ref _requestCount, 0);
            Interlocked.Exchange(ref _successCount, 0);

            var total = versions.Values.Sum();
            var distribution = string.Join(" | ", versions.Select(kv => $"{kv.Key}: {kv.Value} ({kv.Value * 100.0 / (total == 0 ? 1 : total):F0}%)"));

            Log.Information("RPS: {RPS} | Success: {Success}% | Dist: {Distribution}",
                reqs,
                reqs > 0 ? (succ * 100.0 / reqs).ToString("F0") : "0",
                distribution);
        }
    }
}

public class WorkResponse
{
    public string Version { get; set; } = string.Empty;
}
