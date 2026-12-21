using UnityEngine;
namespace GuardTheRelic
{
    [CreateAssetMenu(menuName = "Guard the Relic/Enemy")]
    public sealed class EnemyData : ScriptableObject
    {
        public string title;
        public Sprite portrait;
        public Sprite[] frames;
        [Min(1)] public int gold = 10;
        [Min(1)] public float hp = 50, damage = 8, speed = 65;
        [Min(.1f)] public float interval = 1f;
    }
}
