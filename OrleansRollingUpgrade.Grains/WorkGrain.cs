using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace OrleansRollingUpgrade.Grains;

public class WorkGrain : Grain, IWorkGrain
{
    private readonly ILogger<WorkGrain> _logger;

    public WorkGrain(ILogger<WorkGrain> logger)
    {
        _logger = logger;
    }

    public async Task<string> ProcessRequest(int durationMs)
    {
        // Simulate CPU work or delay
        await Task.Delay(durationMs);

        // Return version string for the demo
        return "v2";
    }
}
