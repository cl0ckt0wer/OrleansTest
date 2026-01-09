using System.Threading.Tasks;
using Orleans;
using Orleans.Runtime;

namespace OrleansRollingUpgrade.Grains
{
    public class PlayerState
    {
        public int Credits { get; set; }
        public int Points { get; set; }
    }

    public class PlayerGrain : Grain, IPlayerGrain
    {
        private readonly IPersistentState<PlayerState> _state;
        private readonly IClusterClient _client;

        public PlayerGrain(
            [PersistentState("PlayerState", "OrleansStorage")] IPersistentState<PlayerState> state,
            IClusterClient client)
        {
            _state = state;
            _client = client;
        }

        public override Task OnActivateAsync(CancellationToken cancellationToken)
        {
            if (_state.State.Credits == 0 && _state.State.Points == 0)
            {
                _state.State.Credits = 100; // Give initial credits
                return _state.WriteStateAsync();
            }
            return base.OnActivateAsync(cancellationToken);
        }

        public async Task Play()
        {
            // Wager 1 credit (allow negative)
            _state.State.Credits -= 1;

            // Earn 1 point per credit spent
            _state.State.Points += 1;

            // Call GameGrain (ID 0 for global game)
            var game = _client.GetGrain<IGameGrain>(0);
            var winnings = await game.Play();

            _state.State.Credits += winnings;

            await _state.WriteStateAsync();
        }

        public Task<int> GetPoints()
        {
            return Task.FromResult(_state.State.Points);
        }

        public Task<int> GetCredits()
        {
            return Task.FromResult(_state.State.Credits);
        }
    }
}
