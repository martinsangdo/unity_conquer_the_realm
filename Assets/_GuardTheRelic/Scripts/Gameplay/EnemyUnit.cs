using UnityEngine;
namespace GuardTheRelic
{
    public sealed class EnemyUnit : PooledItem
    {
        public int Type;
        public Vector2 Position;
        public float HP, MaxHP, AttackTime, Flash;
        internal int Generation, Gold;
        EnemyData data;
        Vector2[] route;
        int next;
        float cooldown, speed;

        internal void Spawn(EnemyData stats, int type, MapData map, int lane)
        {
            Generation++;
            data = stats;
            Type = type;
            route = map.paths[lane].waypoints;
            Position = route[0];
            next = 1;
            HP = MaxHP = stats.hp;
            cooldown = AttackTime = Flash = 0;
            speed = stats.speed * map.speedMultiplier;
            Gold = Mathf.RoundToInt(stats.gold * map.goldMultiplier);
        }

        // Trace the original route in reverse, including across corners.
        internal void Push(float distance)
        {
            while (next > 0)
            {
                Vector2 previous = route[next - 1];
                float segment = Vector2.Distance(Position, previous);
                if (distance < segment || next == 1)
                {
                    Position = Vector2.MoveTowards(Position, previous, distance);
                    break;
                }
                Position = previous;
                next--;
                distance -= segment;
            }
            AttackTime = 0;
            cooldown = .6f;
        }

        internal void Tick(BattleModel game, float dt)
        {
            Flash = Mathf.Max(0, Flash - dt);
            AttackTime = Mathf.Max(0, AttackTime - dt);
            cooldown -= dt;
            HeroUnit blocker = null;
            float best = 54 * 54;
            foreach (var hero in game.Heroes)
            {
                if (!hero.Active || hero.Type != 0) continue;
                float d = (hero.Position - Position).sqrMagnitude;
                if (d > best || d > hero.Range * hero.Range) continue;
                blocker = hero;
                best = d;
            }
            if (blocker == null && (Position - game.Map.relicPosition).sqrMagnitude > 32 * 32)
            {
                var target = next < route.Length ? route[next] : game.Map.relicPosition;
                Position = Vector2.MoveTowards(Position, target, speed * dt);
                if (Position == target && next < route.Length) next++;
                return;
            }
            if (cooldown > 0) return;
            AttackTime = .32f;
            cooldown = data.interval;
            if (blocker == null) game.Relic.Hurt(data.damage);
            else
            {
                blocker.HP = Mathf.Max(0, blocker.HP - data.damage);
                blocker.Flash = .15f;
            }
        }
    }
}
