using UnityEngine;
namespace GuardTheRelic
{
    public sealed class RelicController
    {
        public float HP { get; private set; }
        public float MaxHP { get; private set; }
        public float Flash { get; private set; }
        internal void Begin(int fortify)
        {
            HP = MaxHP = 100 + 20 * fortify;
            Flash = 0;
        }
        internal void Tick(float dt) => Flash = Mathf.Max(0, Flash - dt);
        internal void Hurt(float damage)
        {
            HP = Mathf.Max(0, HP - damage);
            Flash = .15f;
        }
        internal void Revive()
        {
            HP = MaxHP * .5f;
            Flash = 0;
        }
    }
}
