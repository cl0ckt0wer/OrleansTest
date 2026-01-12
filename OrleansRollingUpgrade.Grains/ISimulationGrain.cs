using System.Threading.Tasks;
using Orleans;

namespace OrleansRollingUpgrade.Grains
{
    public interface ISimulationGrain : IGrainWithIntegerKey
    {
        Task StartSimulation(int rounds);
        Task<SimulationStatus> GetStatus();
    }

    [GenerateSerializer]
    public class SimulationStatus
    {
        [Id(0)] public bool IsRunning { get; set; }
        [Id(1)] public int TotalRounds { get; set; }
        [Id(2)] public int CompletedRounds { get; set; }
        [Id(3)] public long TotalIn { get; set; }
        [Id(4)] public long TotalOut { get; set; }
    }
}
