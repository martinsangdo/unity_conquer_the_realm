using UnityEngine;

namespace CaravanShift
{
    public sealed class Enemy
    {
        public bool Active;
        public int Lane;
        public int HP;
        public float X;
    }

    public sealed class RoadPhaseController
    {
        public const int Capacity = 24;
        const int HitsToCharge = 10;
        public Enemy[] Enemies { get; } = new Enemy[Capacity];
        public int Kills { get; private set; }
        public int Damage { get; private set; }
        public float Remaining { get; private set; }
        public float Charge => hits / (float)HitsToCharge;
        public int EnemyMaxHP => enemyHP;
        int hits, enemyHP;
        float speed, interval, untilSpawn;

        public RoadPhaseController()
        {
            for (int i = 0; i < Capacity; i++) Enemies[i] = new Enemy();
        }

        public void Begin(int rank, BiomeData biome, ShiftModifier mod, int level, float boost = 1f)
        {
            Remaining = 45f;
            hits = Kills = 0;
            foreach (Enemy enemy in Enemies) enemy.Active = false;
            float difficulty = GameConfig.Difficulty(rank);
            Damage = Mathf.RoundToInt(50f * boost * (1f + .1f * level));
            speed = biome.enemySpeed / 6f;
            interval = 1.2f / (1f + difficulty);
            enemyHP = Mathf.RoundToInt(90f * mod.enemyHP * (1f + difficulty));
            untilSpawn = interval;
            Spawn(0f);
        }

        // Reuse only vacant slots. Visuals can keep a stable index for each slot.
        void Spawn(float age)
        {
            foreach (Enemy enemy in Enemies)
            {
                if (enemy.Active) continue;
                enemy.Active = true;
                enemy.HP = enemyHP;
                enemy.X = 1f - age * speed;
                enemy.Lane = Random.Range(0, 3);
                return;
            }
        }

        public int Tick(float dt)
        {
            dt = Mathf.Min(dt, Remaining);
            Remaining -= dt;
            int damage = 0;
            foreach (Enemy enemy in Enemies)
            {
                if (!enemy.Active) continue;
                enemy.X -= speed * dt;
                if (enemy.X > 0f) continue;
                enemy.Active = false;
                damage += 10;
            }

            untilSpawn -= dt;
            while (untilSpawn <= 0f)
            {
                Spawn(-untilSpawn);
                untilSpawn += interval;
            }
            return damage;
        }

        public int Tap(int lane)
        {
            if (Remaining <= 0f) return 0;
            Enemy target = null;
            foreach (Enemy enemy in Enemies)
                if (enemy.Active && enemy.Lane == lane && (target == null || enemy.X < target.X))
                    target = enemy;

            if (target == null) return 0;
            hits = Mathf.Min(hits + 1, HitsToCharge);
            target.HP -= Damage;
            if (target.HP <= 0)
            {
                target.Active = false;
                Kills++;
            }
            return Damage;
        }

        public bool HasTargets
        {
            get
            {
                foreach (Enemy enemy in Enemies)
                    if (enemy.Active) return true;
                return false;
            }
        }

        public bool Breath()
        {
            if (hits < HitsToCharge || Remaining <= 0f || !HasTargets) return false;
            hits = 0;
            foreach (Enemy enemy in Enemies)
            {
                if (!enemy.Active) continue;
                enemy.Active = false;
                Kills++;
            }
            return true;
        }
    }
}
