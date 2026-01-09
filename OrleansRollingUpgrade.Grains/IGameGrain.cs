using System.Threading.Tasks;
using Orleans;

namespace OrleansRollingUpgrade.Grains
{
    public interface IGameGrain : IGrainWithIntegerKey
    {
        // Plays one round (1 credit wager)
        Task<int> Play();
        Task<(long TotalCreditsIn, long TotalCreditsOut)> GetStats();
    }
}
