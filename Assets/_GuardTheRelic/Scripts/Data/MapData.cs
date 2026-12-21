using System.Collections.Generic;
using UnityEngine;
namespace GuardTheRelic
{
    [System.Serializable]
    public sealed class EnemyPath
    {
        [Tooltip("Entry point first. The relic is automatically appended.")]
        public Vector2[] waypoints;
    }

    [CreateAssetMenu(menuName = "Guard the Relic/Map")]
    public sealed class MapData : ScriptableObject
    {
        public int mapId;
        public string mapName;
        public Sprite backgroundSprite, relicSprite;
        public Color tintColor = Color.white;
        [Tooltip("Design pixels, measured from top left.")]
        public Vector2 relicPosition;
        public List<EnemyPath> paths = new List<EnemyPath>();
        public List<Vector2> placementNodes = new List<Vector2>();
        public int startingGold = 120;
        [Min(.1f)] public float goldMultiplier = 1, speedMultiplier = 1;
        public List<WaveData> waves = new List<WaveData>();
    }
}
