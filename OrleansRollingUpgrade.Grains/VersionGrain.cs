using System.Threading.Tasks;
using Orleans;

namespace OrleansRollingUpgrade.Grains
{
    public class VersionGrain : Grain, IVersionGrain
    {
        public Task<string> GetVersionAsync()
        {
            return Task.FromResult("2.0.0");
        }

        public Task<string> GetVersion2Async()
        {
            // Simulate "old" grain not having new feature or working differently
            return Task.FromResult("2.0.0 (V2)");
        }
    }
}
