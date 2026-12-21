using UnityEngine;

namespace CaravanShift
{
    [CreateAssetMenu(menuName = "Caravan Shift/Biome")]
    public sealed class BiomeData : ScriptableObject
    {
        public string title;
        public Color tint = Color.white;
        public Sprite background;
        [Min(.5f)] public float enemySpeed = 1f;
        [Min(.1f)] public float goldMultiplier = 1f;
        [Min(.5f)] public float ringSpeed = 1f;
    }
}
