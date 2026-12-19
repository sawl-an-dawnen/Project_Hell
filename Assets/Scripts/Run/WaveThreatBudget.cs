using System.Collections.Generic;

namespace ProjectHell
{
    internal sealed class WaveThreatBudget
    {
        private readonly bool[] spendable;

        public WaveThreatBudget(int requested, IReadOnlyList<int> costs, int reserved = 0)
        {
            spendable = new bool[requested + 1];
            spendable[0] = true;
            for (int amount = 1; amount <= requested; amount++)
            {
                foreach (int cost in costs)
                {
                    if (cost > 0 && cost <= amount && spendable[amount - cost])
                    {
                        spendable[amount] = true;
                        break;
                    }
                }
            }

            int budget = requested;
            while (!spendable[budget])
                budget--;
            Reserved = reserved;
            Total = Remaining = budget + Reserved;
        }

        public int Total { get; }
        public int Remaining { get; private set; }
        public int Reserved { get; private set; }
        public bool IsCleared(int livingEnemies) => Remaining == 0 && livingEnemies == 0;

        public bool CanSpend(int cost) =>
            cost > 0 && cost <= Remaining - Reserved && spendable[Remaining - Reserved - cost];

        public void SpendReserved()
        {
            Remaining -= Reserved;
            Reserved = 0;
        }

        public bool TrySpend(int cost)
        {
            if (!CanSpend(cost))
                return false;
            Remaining -= cost;
            return true;
        }
    }
}
