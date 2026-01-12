using System.Threading.Tasks;
using Orleans;

namespace OrleansRollingUpgrade.Grains
{
    public interface IVersionGrain : IGrainWithIntegerKey
    {
        Task<string> GetVersionAsync();
        Task<string> GetVersion2Async();
    }
}
