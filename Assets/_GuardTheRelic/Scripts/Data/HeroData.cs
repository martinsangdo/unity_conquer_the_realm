using UnityEngine;
namespace GuardTheRelic
{
    [CreateAssetMenu(menuName = "Guard the Relic/Hero")]
    public sealed class HeroData : ScriptableObject
    {
        public string title;
        public Sprite portrait;
        public Sprite[] frames;
        public Sprite[] runFrames;
        [Min(1)] public int cost = 35;
        [Min(1)] public float hp = 120, damage = 14, range = 135;
        [Min(.1f)] public float interval = .65f;
    }
}
