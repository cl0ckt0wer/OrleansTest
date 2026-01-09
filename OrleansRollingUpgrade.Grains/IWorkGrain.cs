using System.Threading.Tasks;

namespace OrleansRollingUpgrade.Grains;

public interface IWorkGrain : IGrainWithIntegerKey
{
    Task<string> ProcessRequest(int durationMs);
}
