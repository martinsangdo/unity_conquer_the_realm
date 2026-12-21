using UnityEngine;

namespace CaravanShift
{
    public enum ParryResult { None, Miss, Good, Perfect }

    public sealed class BossPhaseController
    {
        public const int MaxHP = 800;
        public const int MissDamage = 12;
        const float GoodWindow = .2f;
        const float PerfectWindow = .08f;
        public int HP { get; private set; }
        public int Combo { get; private set; }
        public int Damage { get; private set; }
        public float Remaining { get; private set; }
        public float RingScale => 1f + (period - .3f - elapsed) / (period - .3f);
        float elapsed, period, power;
        bool attempted;
        public bool Attempted => attempted;

        public void Begin(int rank, BiomeData biome, ShiftModifier mod, int level, float boost = 1f)
        {
            Remaining = 25f;
            HP = MaxHP;
            Combo = Damage = 0;
            elapsed = 0f;
            attempted = false;
            power = 100f * boost * (1f + .1f * level);
            float speed = biome.ringSpeed * mod.ringSpeed * (1f + .45f * GameConfig.Difficulty(rank));
            period = Mathf.Max(1f, 2f / speed);
        }

        public int Tick(float dt)
        {
            if (HP == 0) return 0;
            dt = Mathf.Min(dt, Remaining);
            Remaining -= dt;
            elapsed += dt;
            int damage = 0;
            while (elapsed >= period)
            {
                if (!attempted)
                {
                    Combo = Damage = 0;
                    damage += MissDamage;
                }
                elapsed -= period;
                attempted = false;
            }
            return damage;
        }

        public ParryResult Tap()
        {
            if (attempted || HP == 0 || Remaining <= 0f) return ParryResult.None;
            attempted = true;
            // Leave a short late window after the rings cross, before resetting.
            float offset = Mathf.Abs(period - .3f - elapsed);
            if (offset > GoodWindow + .00001f)
            {
                Combo = Damage = 0;
                return ParryResult.Miss;
            }

            Combo++;
            bool perfect = offset <= PerfectWindow + .00001f;
            Damage = Mathf.RoundToInt(power * (perfect ? 1.5f : 1f));
            HP = Mathf.Max(0, HP - Damage);
            return perfect ? ParryResult.Perfect : ParryResult.Good;
        }
    }
}
