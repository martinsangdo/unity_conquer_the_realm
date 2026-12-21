using UnityEngine;
namespace GuardTheRelic
{
    public sealed class HeroUnit
    {
        public bool Active => HP > 0;
        public int Type, Level;
        public Vector2 Position, Home;
        public bool Moving { get; private set; }
        public bool Held;
        public float Facing { get; private set; } = 1;
        public float HP, MaxHP, AttackTime, Flash;
        public float Range => data.range;
        public float AggroRange => Range + (Ranged ? 60 : 90);
        bool Ranged => Type == 1 || Type == 2;
        HeroData data;
        float cooldown, rest;
        bool patrolling;
        Vector2 waypoint;
        bool ordered;
        EnemyUnit target;
        int generation;

        internal void Deploy(HeroData stats, int type, int level)
        {
            data = stats;
            Type = type;
            Level = level;
            HP = MaxHP = stats.hp * level;
            cooldown = Flash = 0;
            SetHome(Position, true);
        }

        // The node remains occupied while pursuing. Manual orders take precedence
        // over pursuit until the unit reaches the newly assigned guard position.
        public void SetHome(Vector2 home, bool instant)
        {
            Home = home;
            patrolling = false;
            rest = 1.2f + Type * .2f;
            target = null;
            AttackTime = 0;
            Held = false;
            if (instant)
            {
                Position = home;
                Facing = 1;
            }
            Moving = ordered = Position != Home;
            if (Moving) Face(Home);
        }

        void Face(Vector2 point)
        {
            if (Mathf.Abs(point.x - Position.x) > 1) Facing = point.x < Position.x ? -1 : 1;
        }

        void Walk(Vector2 point, float dt)
        {
            Face(point);
            float speed = Type == 3 ? 270 : Type == 0 ? 205 : 185;
            Position = Vector2.MoveTowards(Position, point, speed * dt);
            Moving = Position != point;
        }

        void Acquire(BattleModel game)
        {
            // A small release margin prevents flicker at the leash boundary. A
            // recycled enemy slot must never inherit the previous occupant's lock.
            float leash = AggroRange + 20;
            if (target != null && target.Active && generation == target.Generation &&
                (target.Position - Home).sqrMagnitude <= leash * leash) return;

            target = null;
            float best = float.PositiveInfinity;
            float radius = AggroRange;
            foreach (var enemy in game.Enemies)
            {
                if (!enemy.Active || (enemy.Position - Home).sqrMagnitude > radius * radius) continue;
                float distance = (enemy.Position - Position).sqrMagnitude;
                if (distance >= best) continue;
                best = distance;
                target = enemy;
                generation = enemy.Generation;
            }
        }

        internal void Tick(BattleModel game, float dt)
        {
            Flash = Mathf.Max(0, Flash - dt);
            AttackTime = Mathf.Max(0, AttackTime - dt);
            cooldown -= dt;
            Moving = false;
            if (Held) return;
            if (ordered)
            {
                Walk(Home, dt);
                ordered = Moving;
                return;
            }

            Acquire(game);
            if (target == null)
            {
                if (AttackTime > 0) return;
                if (patrolling)
                {
                    Walk(waypoint, dt * .42f);
                    patrolling = Moving;
                }
                else if (Position != Home) Walk(Home, dt);
                else if ((rest -= dt) <= 0)
                {
                    waypoint = Home + Random.insideUnitCircle.normalized * 34;
                    patrolling = game.CanGuard(waypoint, System.Array.IndexOf(game.Heroes, this));
                    rest = 1.6f + Type * .25f;
                }
                return;
            }

            patrolling = false;
            rest = 1.6f;
            Face(target.Position);
            float reach = Ranged ? Range : Mathf.Min(52, Range);
            Vector2 delta = target.Position - Position;
            if (delta.sqrMagnitude > reach * reach)
            {
                // Aim slightly inside reach so a small sideways step doesn't
                // restart the run cycle on every frame.
                Walk(target.Position - delta.normalized * (reach * .9f), dt);
                return;
            }
            if (cooldown > 0) return;
            float damage = data.damage * game.Training * (Level == 1 ? 1 : Level == 2 ? 1.9f : 3.6f);
            if (Ranged)
            {
                if (!game.Shoot(this, target, damage)) return;
            }
            else
            {
                if (Type == 3 && Random.value < .25f) damage *= 2;
                game.Hit(target, damage);
            }
            cooldown = data.interval / (1 + .18f * (Level - 1));
            AttackTime = .32f;
        }
    }
}
