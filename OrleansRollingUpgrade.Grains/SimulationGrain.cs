using System.Threading.Tasks;
using Orleans;
using Orleans.Runtime;

namespace OrleansRollingUpgrade.Grains
{
    [GenerateSerializer]
    public class SimulationState
    {
        [Id(0)] public bool IsRunning { get; set; }
        [Id(1)] public int TotalRounds { get; set; }
        [Id(2)] public int CompletedRounds { get; set; }
        [Id(3)] public long TotalIn { get; set; }
        [Id(4)] public long TotalOut { get; set; }
    }

    public class SimulationGrain : Grain, ISimulationGrain
    {
        private readonly IPersistentState<SimulationState> _state;
        private readonly IClusterClient _client;

        public SimulationGrain(
            [PersistentState("SimulationState", "OrleansStorage")] IPersistentState<SimulationState> state,
            IClusterClient client)
        {
            _state = state;
            _client = client;
        }

        public async Task StartSimulation(int rounds)
        {
            if (_state.State.IsRunning) return;

            _state.State.IsRunning = true;
            _state.State.TotalRounds = rounds;
            _state.State.CompletedRounds = 0;
            _state.State.TotalIn = 0;
            _state.State.TotalOut = 0;
            await _state.WriteStateAsync();

            // Fire and forget the simulation loop so we don't block the caller
            _ = RunSimulationSafely();
        }

        private async Task RunSimulationSafely()
        {
            try
            {
                var gameGrain = _client.GetGrain<IGameGrain>(0); // Use global game grain logic

                for (int i = 0; i < _state.State.TotalRounds; i++)
                {
                    // For simulation, we might bypass PlayerGrain and hit GameGrain directly 
                    // to verify Game logic pure RTP, OR hit PlayerGrain to verify full flow.
                    // Let's hit GameGrain directly for speed/RTP check of the Game logic itself.
                    
                    var payout = await gameGrain.Play();
                    
                    _state.State.TotalIn++;
                    _state.State.TotalOut += payout;
                    _state.State.CompletedRounds++;

                    // Checkpoint every 50 rounds to avoid spamming DB
                    if (i % 50 == 0)
                    {
                        await _state.WriteStateAsync();
                    }
                }
            }
            catch
            {
                // Log? 
            }
            finally
            {
                _state.State.IsRunning = false;
                await _state.WriteStateAsync();
            }
        }

        public Task<SimulationStatus> GetStatus()
        {
            return Task.FromResult(new SimulationStatus
            {
                IsRunning = _state.State.IsRunning,
                TotalRounds = _state.State.TotalRounds,
                CompletedRounds = _state.State.CompletedRounds,
                TotalIn = _state.State.TotalIn,
                TotalOut = _state.State.TotalOut
            });
        }
    }
}
