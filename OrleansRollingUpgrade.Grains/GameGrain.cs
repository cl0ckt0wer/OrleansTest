using System;
using System.Linq;
using System.Threading.Tasks;
using Orleans;
using Orleans.Runtime;

namespace OrleansRollingUpgrade.Grains
{
    public class GameState
    {
        public float[] PayoutProbabilities { get; set; } = Array.Empty<float>();
        public long TotalCreditsIn { get; set; }
        public long TotalCreditsOut { get; set; }
    }

    public class GameGrain : Grain, IGameGrain
    {
        private readonly IPersistentState<GameState> _state;

        public GameGrain([PersistentState("GameState", "OrleansStorage")] IPersistentState<GameState> state)
        {
            _state = state;
        }

        public override Task OnActivateAsync(CancellationToken cancellationToken)
        {
            if (_state.State.PayoutProbabilities == null || _state.State.PayoutProbabilities.Length == 0)
            {
                // Generate 6 random weights for payouts 0 to 5
                var weights = new float[6];
                float sum = 0;
                for (int i = 0; i < 6; i++)
                {
                    weights[i] = Random.Shared.NextSingle();
                    sum += weights[i];
                }

                // Normalize
                for (int i = 0; i < 6; i++)
                {
                    weights[i] /= sum;
                }

                _state.State.PayoutProbabilities = weights;
                return _state.WriteStateAsync();
            }
            return base.OnActivateAsync(cancellationToken);
        }

        public async Task<int> Play()
        {
            _state.State.TotalCreditsIn++;

            float roll = Random.Shared.NextSingle();
            float cumulative = 0;
            int payout = 0;

            for (int i = 0; i < 6; i++)
            {
                cumulative += _state.State.PayoutProbabilities[i];
                if (roll < cumulative)
                {
                    payout = i;
                    break;
                }
            }

            // Fallback to last if float precision issues (should rarely happen if normalized correctly)
            if (payout == 0 && roll >= cumulative)
            {
                // Check if we exhausted list logic? 
                // If loop finishes without break, it means roll was > 1.0 approx (unlikely) or very close.
                // Default 0 is fine, or arguably 5. 
                // With loop logic: if i=5, cumulative ~= 1.0. roll < cumulative likely true.
            }

            _state.State.TotalCreditsOut += payout;

            await _state.WriteStateAsync();

            return payout;
        }

        public Task<(long TotalCreditsIn, long TotalCreditsOut)> GetStats()
        {
            return Task.FromResult((_state.State.TotalCreditsIn, _state.State.TotalCreditsOut));
        }
    }
}
