using System.Threading.Tasks;
using Orleans;

namespace OrleansRollingUpgrade.Grains
{
    public interface IPlayerGrain : IGrainWithIntegerKey
    {
        // Plays one round
        Task Play();
        Task<int> GetPoints();
        Task<int> GetCredits();
    }
}
