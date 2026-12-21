using System;
using UnityEngine;

namespace GuardTheRelic
{
    public sealed class BattleModel
    {
        readonly ObjectPool<EnemyUnit> enemies = new ObjectPool<EnemyUnit>(48);
        readonly ObjectPool<Projectile> projectiles = new ObjectPool<Projectile>(64);
        readonly WaveSpawner spawner = new WaveSpawner();
        readonly int[] purchases = new int[4];
        HeroData[] roster;
        EnemyData[] opponents;
        bool revived, reinforced;
        float chargeRate;
        internal float Training { get; private set; }
        public MapData Map { get; private set; }
        public HeroUnit[] Heroes { get; private set; } = Array.Empty<HeroUnit>();
        public EnemyUnit[] Enemies => enemies.Items;
        public Projectile[] Projectiles => projectiles.Items;
        public RelicController Relic { get; } = new RelicController();
        public int Gold { get; private set; }
        public int Wave => spawner.Wave;
        public float Countdown => spawner.Countdown;
        public float Charge { get; private set; }
        public bool Won { get; private set; }
        public bool Lost => Map != null && Relic.HP <= 0;
        public int Stars => !Won ? 0 : Relic.HP >= Relic.MaxHP * .8f ? 3 : Relic.HP >= Relic.MaxHP * .5f ? 2 : 1;
        public bool HasOpenSlot
        {
            get
            {
                foreach (var hero in Heroes) if (!hero.Active) return true;
                return false;
            }
        }
        public event Action<Vector2, int> Damage, Coin;
        public event Action<int> Merged;

        public void Begin(MapData map, HeroData[] heroes, EnemyData[] enemies, int[] upgrades)
        {
            Map = map;
            roster = heroes;
            opponents = enemies;
            this.enemies.Clear();
            projectiles.Clear();
            Array.Clear(purchases, 0, purchases.Length);
            Heroes = new HeroUnit[map.placementNodes.Count];
            for (int i = 0; i < Heroes.Length; i++)
                Heroes[i] = new HeroUnit { Position = map.placementNodes[i] };
            Won = revived = reinforced = false;
            Charge = 0;
            Relic.Begin(upgrades[0]);
            Gold = map.startingGold + upgrades[1] * 10;
            Training = 1 + upgrades[2] * .1f;
            chargeRate = (1 + upgrades[3] * .1f) / 16f;
            spawner.Begin(map);
        }

        public int Cost(int type) => roster[type].cost + 5 * purchases[type];

        public bool CanDrop(int shopType, int fromNode, int toNode)
        {
            if (Lost || Won || toNode < 0 || toNode >= Heroes.Length) return false;
            var target = Heroes[toNode];
            if (fromNode == -1)
                return shopType >= 0 && shopType < roster.Length && Gold >= Cost(shopType) && !target.Active;
            if (fromNode < 0 || fromNode >= Heroes.Length || fromNode == toNode) return false;
            var source = Heroes[fromNode];
            return source.Active && (!target.Active ||
                (target.Type == source.Type && target.Level == source.Level && target.Level < 3));
        }

        // Slots limit squad size. Their map coordinates are suggestions, not movement constraints.
        public int MergeTarget(int source, Vector2 point)
        {
            if (source < 0) return -1;
            float best = 45 * 45;
            int match = -1;
            for (int i = 0; i < Heroes.Length; i++)
            {
                var h = Heroes[i];
                if (!h.Active || !CanDrop(-1, source, i)) continue;
                float d = (h.Position + Vector2.down * 16 - point).sqrMagnitude;
                if (d < best) { best = d; match = i; }
            }
            return match;
        }

        public bool CanGuard(Vector2 point, int source)
        {
            if (point.x < 32 || point.x > 928 || point.y < 107 || point.y > 401 ||
                (point - Map.relicPosition).sqrMagnitude < 55 * 55) return false;
            for (int i = 0; i < Heroes.Length; i++)
                if (i != source && Heroes[i].Active && (Heroes[i].Home - point).sqrMagnitude < 54 * 54)
                    return false;
            return true;
        }

        public bool DropAt(int type, int source, Vector2 point)
        {
            if (Lost || Won || source < -1 || source >= Heroes.Length) return false;
            if (source >= 0)
            {
                if (!Heroes[source].Active) return false;
                int partner = MergeTarget(source, point);
                if (partner >= 0) return Drop(-1, source, partner);
                if (!CanGuard(point, source)) return false;
                Heroes[source].SetHome(point, false);
                return true;
            }
            if (!CanGuard(point, -1)) return false;
            int slot = -1;
            float best = float.MaxValue;
            for (int i = 0; i < Heroes.Length; i++)
            {
                if (Heroes[i].Active) continue;
                float distance = (point - Map.placementNodes[i]).sqrMagnitude;
                if (distance < best) { best = distance; slot = i; }
            }
            if (!CanDrop(type, -1, slot)) return false;
            Gold -= Cost(type);
            purchases[type]++;
            Heroes[slot].Position = point;
            Heroes[slot].Deploy(roster[type], type, 1);
            return true;
        }

        public bool Drop(int shopType, int fromNode, int toNode)
        {
            if (!CanDrop(shopType, fromNode, toNode)) return false;
            var target = Heroes[toNode];
            if (!target.Active) return DropAt(shopType, fromNode, Map.placementNodes[toNode]);
            Heroes[fromNode].HP = 0;
            Vector2 guard = target.Home;
            target.Deploy(roster[target.Type], target.Type, target.Level + 1);
            target.SetHome(guard, false);
            Merged?.Invoke(toNode);
            return true;
        }

        public bool Reinforce()
        {
            if (Lost || Won || reinforced || !HasOpenSlot) return false;
            // Free-form orders may occupy an otherwise vacant slot's suggested point.
            foreach (var point in Map.placementNodes)
                if (CanGuard(point, -1)) return SendReinforcement(point);
            for (int y = 132; y <= 390; y += 80)
                for (int x = 160; x <= 890; x += 90)
                    if (CanGuard(new Vector2(x,y), -1)) return SendReinforcement(new Vector2(x,y));
            return false;
        }

        bool SendReinforcement(Vector2 point)
        {
            foreach (var hero in Heroes)
            {
                if (hero.Active) continue;
                int type = UnityEngine.Random.Range(0, roster.Length);
                hero.Position = point;
                hero.Deploy(roster[type], type, 2);
                reinforced = true;
                return true;
            }
            return false;
        }

        public bool Revive()
        {
            if (!Lost || revived) return false;
            revived = true;
            Relic.Revive();
            foreach (var enemy in Enemies) if (enemy.Active) enemy.Push(260);
            return true;
        }

        public bool Breath()
        {
            if (Lost || Won || Charge < 1) return false;
            bool fired = false;
            foreach (var enemy in Enemies)
            {
                if (!enemy.Active) continue;
                fired = true;
                Hit(enemy, 115);
                if (enemy.Active) enemy.Push(120);
            }
            if (fired) Charge = 0;
            return fired;
        }

        internal bool Spawn(int type, int lane)
        {
            var enemy = enemies.Rent();
            if (enemy == null) return false;
            enemy.Spawn(opponents[type], type, Map, lane);
            return true;
        }

        internal bool Shoot(HeroUnit hero, EnemyUnit target, float power)
        {
            var projectile = projectiles.Rent();
            if (projectile == null) return false;
            projectile.Launch(hero, target, power);
            return true;
        }

        internal void Hit(EnemyUnit enemy, float power)
        {
            int damage = Mathf.Max(1, Mathf.RoundToInt(power));
            enemy.HP = Mathf.Max(0, enemy.HP - damage);
            enemy.Flash = .15f;
            Charge = Mathf.Min(1, Charge + chargeRate);
            Damage?.Invoke(enemy.Position, damage);
            if (enemy.HP > 0) return;
            enemy.Active = false;
            Gold += enemy.Gold;
            Coin?.Invoke(enemy.Position, enemy.Gold);
        }

        public void Tick(float dt)
        {
            // Keep contact checks stable on slower devices.
            while (dt > 0 && !Won && !Lost && Map != null)
            {
                float step = Mathf.Min(dt, 1f / 30f);
                dt -= step;
                Relic.Tick(step);
                if (spawner.Tick(this, step)) { Won = true; break; }
                foreach (var hero in Heroes) if (hero.Active) hero.Tick(this, step);
                foreach (var shot in Projectiles) if (shot.Active) shot.Tick(this, step);
                foreach (var enemy in Enemies)
                {
                    if (enemy.Active) enemy.Tick(this, step);
                    if (Lost) return;
                }
            }
        }
    }
}
