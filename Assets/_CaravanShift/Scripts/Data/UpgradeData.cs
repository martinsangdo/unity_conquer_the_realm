using UnityEngine;

namespace CaravanShift
{
    [System.Serializable]
    public sealed class UpgradeData
    {
        public const int MaxLevel = 10;
        public string title;
        [Min(1)] public int baseCost = 50;
        public int Cost(int level) => baseCost * (level + 1);
    }
}
