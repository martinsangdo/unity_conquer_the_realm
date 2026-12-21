using UnityEngine;

namespace CaravanShift
{
    public sealed class PrepPhaseController
    {
        public int[] Cards { get; } = new int[3];
        public int Combo { get; private set; }
        public int Matches { get; private set; }
        public float Remaining { get; private set; }
        public float Boost { get; private set; }
        float gain;

        public void Begin(int rank, BiomeData biome, ShiftModifier mod, int level, float boost = 1f)
        {
            Remaining = 20f;
            Combo = Matches = 0;
            Boost = 1f;
            gain = .075f * mod.prepRate * (1f + .1f * level);
            for (int i = 0; i < Cards.Length; i++) Cards[i] = Random.Range(0, 4);
        }

        public int Tick(float dt)
        {
            Remaining = Mathf.Max(0f, Remaining - dt);
            return 0;
        }

        public bool Tap(int hero)
        {
            if (Remaining <= 0f) return false;
            if (hero != Cards[0])
            {
                Combo = 0;
                return false;
            }

            Combo++;
            Matches++;
            Boost = Mathf.Min(2.5f, 1f + Matches * gain);
            for (int i = 1; i < Cards.Length; i++) Cards[i - 1] = Cards[i];
            Cards[Cards.Length - 1] = Random.Range(0, 4);
            return true;
        }
    }
}
