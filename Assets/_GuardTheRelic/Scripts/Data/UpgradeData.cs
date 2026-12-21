namespace GuardTheRelic
{
    [System.Serializable]
    public sealed class UpgradeData
    {
        public string title;
        public int baseCost = 50;
        public const int MaxLevel = 10;
        public int Cost(int level) => baseCost * (level + 1);
    }
}
