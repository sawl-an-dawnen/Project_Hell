using System;

namespace ProjectHell
{
    public interface IUpgrade
    {
        string Label { get; }
        bool IsAvailable { get; }
        void Apply();
    }

    internal sealed class UpgradeOption : IUpgrade
    {
        private readonly Func<bool> isAvailable;
        private readonly Action apply;

        public UpgradeOption(string label, Func<bool> isAvailable, Action apply)
        {
            Label = label;
            this.isAvailable = isAvailable;
            this.apply = apply;
        }

        public string Label { get; }
        public bool IsAvailable => isAvailable();

        public void Apply()
        {
            if (IsAvailable)
                apply();
        }
    }

    internal sealed class RankedUpgrade : IUpgrade
    {
        private readonly Action apply;
        private readonly int maxRank;
        private int rank;

        public RankedUpgrade(string label, int maxRank, Action apply)
        {
            Label = label;
            this.maxRank = maxRank;
            this.apply = apply;
        }

        public string Label { get; }
        public bool IsAvailable => rank < maxRank;
        internal int Rank => rank;
        internal int MaxRank => maxRank;

        public void Apply()
        {
            if (!IsAvailable)
                return;
            rank++;
            apply();
        }
    }
}
