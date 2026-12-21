using UnityEngine;

namespace CaravanShift
{
    [CreateAssetMenu(menuName = "Caravan Shift/Game Config")]
    public sealed class GameConfig : ScriptableObject
    {
        [Header("Sword, Magic, Axe, Ranged")]
        public Sprite[] heroes = new Sprite[4];
        public Sprite[] monsters = new Sprite[4];
        public Sprite dragon;
        public Sprite gate;
        public Sprite board, battlefield, fortress, coin;
        public Sprite[] portraits = new Sprite[3];
        public Sprite home;
        public Sprite[] fighters = new Sprite[3], foes = new Sprite[3];
        [Header("Four frames per row, same order as road lanes")]
        public Sprite[] attacks, strides, dragonPoses, fireFrames;
        public BiomeData[] biomes = new BiomeData[3];

        public ShiftModifier[] modifiers =
        {
            new ShiftModifier { title = "Frenzy Clock", description = "Double boost per match", prepRate = 2f },
            new ShiftModifier { title = "Shielded Swarm", description = "Enemies have 35% more HP", enemyHP = 1.35f },
            new ShiftModifier { title = "Double Strike", description = "Dragon attacks 30% faster", ringSpeed = 1.3f }
        };

        public UpgradeData[] upgrades =
        {
            new UpgradeData { title = "Prep Multiplier" },
            new UpgradeData { title = "Lane Attack Power" },
            new UpgradeData { title = "Parry Damage" }
        };

        // Approach the difficulty cap gradually so late ranks remain playable.
        internal static float Difficulty(int rank)
        {
            float steps = Mathf.Max(0, rank - 1);
            return steps / (steps + 15f);
        }
    }
}
