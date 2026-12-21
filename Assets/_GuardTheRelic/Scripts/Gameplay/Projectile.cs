using UnityEngine;
namespace GuardTheRelic
{
    public sealed class Projectile : PooledItem
    {
        public int Type;
        public Vector2 Position, Velocity;
        EnemyUnit target;
        int generation;
        float damage;

        internal void Launch(HeroUnit hero, EnemyUnit enemy, float power)
        {
            Position = hero.Position;
            Type = hero.Type;
            target = enemy;
            generation = target.Generation;
            damage = power;
            Velocity = Vector2.zero;
        }

        internal void Tick(BattleModel game, float dt)
        {
            // A projectile must not follow a dead enemy's recycled pool slot.
            if (!target.Active || target.Generation != generation) { Active = false; return; }
            var delta = target.Position - Position;
            float speed = Type == 1 ? 820 : 610;
            Velocity = delta.normalized * speed;
            if (delta.magnitude > speed * dt) { Position += Velocity * dt; return; }
            Active = false;
            if (Type == 1) game.Hit(target, damage);
            else
            {
                foreach (var enemy in game.Enemies)
                    if (enemy.Active && (enemy.Position - target.Position).sqrMagnitude <= 95 * 95)
                        game.Hit(enemy, damage);
            }
        }
    }
}
