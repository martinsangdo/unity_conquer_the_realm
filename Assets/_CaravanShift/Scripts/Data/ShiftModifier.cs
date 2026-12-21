using UnityEngine;

namespace CaravanShift
{
    [System.Serializable]
    public sealed class ShiftModifier
    {
        public string title;
        public string description;
        [Min(.1f)] public float prepRate = 1f;
        [Min(.1f)] public float enemyHP = 1f;
        [Min(.1f)] public float ringSpeed = 1f;
    }
}
