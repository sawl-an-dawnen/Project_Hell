namespace ProjectHell
{
    internal sealed class TeamProgression
    {
        public int Level { get; private set; } = 1;
        public int Experience { get; private set; }
        public int NextLevelAt { get; private set; } = 5;

        public void AwardExperience(int amount)
        {
            Experience += amount;
            while (Experience >= NextLevelAt)
            {
                Experience -= NextLevelAt;
                Level++;
                NextLevelAt++;
            }
        }
    }
}
