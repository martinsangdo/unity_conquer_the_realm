using UnityEngine;
namespace GuardTheRelic
{
    public sealed class WaveSpawner
    {
        public int Wave { get; private set; }
        public float Countdown { get; private set; }
        int index;
        MapData map;
        internal void Begin(MapData level)
        {
            map = level;
            Wave = 1;
            index = 0;
            Countdown = level.waves[0].delay;
        }

        internal bool Tick(BattleModel game, float dt)
        {
            WaveData wave = map.waves[Wave - 1];
            if (index >= wave.enemies.Length)
            {
                foreach (var enemy in game.Enemies) if (enemy.Active) return false;
                if (Wave == map.waves.Count) return true;
                index = 0;
                Countdown = map.waves[Wave++].delay;
                return false;
            }
            Countdown = Mathf.Max(0, Countdown - dt);
            if (Countdown > 0) return false;
            int lane = wave.lanes == null || wave.lanes.Length == 0 ? index : wave.lanes[index % wave.lanes.Length];
            if (game.Spawn(wave.enemies[index], lane % map.paths.Count))
            {
                index++;
                Countdown = index < wave.enemies.Length ? wave.interval : 0;
            }
            return false;
        }
    }
}
