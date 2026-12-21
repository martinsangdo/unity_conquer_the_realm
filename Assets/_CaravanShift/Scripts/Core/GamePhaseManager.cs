using UnityEngine;

namespace CaravanShift
{
    public enum Phase { Menu, Phase1_Prep, Phase2_Road, Phase3_Boss, Summary }

    [RequireComponent(typeof(HUDController), typeof(AudioManager))]
    public sealed class GamePhaseManager : MonoBehaviour
    {
        public GameConfig config;
        public Phase State { get; private set; }
        public Progress Data { get; private set; }
        public readonly PrepPhaseController Prep = new PrepPhaseController();
        public readonly RoadPhaseController Road = new RoadPhaseController();
        public readonly BossPhaseController Boss = new BossPhaseController();
        public int Gate { get; private set; }
        public int Gold { get; private set; }
        public int Score { get; private set; }
        public bool Won { get; private set; }
        public bool Reviving { get; private set; }
        public bool Doubled { get; private set; }
        public BiomeData Biome => config.biomes[Data.runs % config.biomes.Length];
        public ShiftModifier Modifier => config.modifiers[modifier];
        public float Remaining => State == Phase.Phase1_Prep ? Prep.Remaining :
            State == Phase.Phase2_Road ? Road.Remaining : Boss.Remaining;

        readonly IAdService ads = new MockAdService();
        HUDController hud;
        AudioManager sound;
        int modifier;
        bool usedRevive, pending;
        float stop;
        bool Locked => Reviving || pending;

        // A Play Mode script reload recreates the UI tree and discards runtime pools.
        // Rebuild from the saved menu instead of resuming a partially restored run.
        [System.NonSerialized] bool initialized;
        void Start()
        {
            State = Phase.Menu;
            Reviving = pending = false;
            Application.targetFrameRate = 60;
            if (Application.isMobilePlatform) Screen.orientation = ScreenOrientation.Portrait;
            sound = GetComponent<AudioManager>();
            hud = GetComponent<HUDController>();
            Data = SaveSystem.Load();
            hud.Bind(this);
            initialized = true;
            Menu();
        }

        public void Menu()
        {
            if (pending || (State != Phase.Summary && State != Phase.Menu)) return;
            Data.RefreshDay();
            modifier = Random.Range(0, config.modifiers.Length);
            State = Phase.Menu;
            hud.Show();
        }

        public void Reroll()
        {
            if (State != Phase.Menu || pending || config.modifiers.Length < 2) return;
            pending = true;
            ads.ShowRewarded_RerollModifier(ok =>
            {
                pending = false;
                if (ok) modifier = (modifier + Random.Range(1, config.modifiers.Length)) % config.modifiers.Length;
                hud.Show();
            });
        }

        public void Buy(int i)
        {
            if (pending || (State != Phase.Menu && State != Phase.Summary)) return;
            int level = Data.levels[i], price = config.upgrades[i].Cost(level);
            if (level >= UpgradeData.MaxLevel || Data.gold < price) return;
            Data.gold -= price;
            Data.levels[i]++;
            SaveSystem.Write(Data);
            hud.Show();
        }

        public void Begin()
        {
            if (State != Phase.Menu || pending) return;
            Gate = 100;
            usedRevive = Doubled = Won = false;
            stop = 0;
            Gold = Score = 0;
            Prep.Begin(Data.caravanRank, Biome, Modifier, Data.levels[0]);
            State = Phase.Phase1_Prep;
            hud.Show();
        }

        void Update()
        {
            if (!initialized) Start();
            Step(Time.deltaTime);
        }

        public void Step(float dt)
        {
            if (Locked || State == Phase.Menu || State == Phase.Summary) return;
            // Freeze the action briefly on impact without extending the phase clock.
            if (stop > 0)
            {
                float pause = Mathf.Min(dt, stop);
                stop -= pause;
            }
            switch (State)
            {
                case Phase.Phase1_Prep:
                    Prep.Tick(dt);
                    if (Remaining <= 0)
                    {
                        Road.Begin(Data.caravanRank, Biome, Modifier, Data.levels[1], Prep.Boost);
                        State = Phase.Phase2_Road;
                        hud.Show();
                    }
                    break;
                case Phase.Phase2_Road:
                    Hurt(Road.Tick(dt));
                    if (State == Phase.Phase2_Road && !Locked && Remaining <= 0)
                    {
                        Boss.Begin(Data.caravanRank, Biome, Modifier, Data.levels[2], Prep.Boost);
                        State = Phase.Phase3_Boss;
                        hud.Show();
                    }
                    break;
                case Phase.Phase3_Boss:
                    int damage = Boss.Tick(dt);
                    if (Remaining <= 0) Finish(false);
                    else Hurt(damage);
                    break;
            }
            if (!Locked && State != Phase.Summary && stop <= 0) hud.Draw();
        }

        public void Match(int hero)
        {
            if (Locked || State != Phase.Phase1_Prep) return;
            bool ok = Prep.Tap(hero);
            sound.Play(ok ? sound.match : sound.hurt);
            hud.Cards(ok);
        }

        public void Strike(int lane)
        {
            if (Locked || State != Phase.Phase2_Road) return;
            int hit = Road.Tap(lane);
            hud.Strike(lane, hit);
            if (hit == 0) return;
            sound.Play(sound.strike);
            stop = .035f;
        }

        public void Breath()
        {
            if (Locked || State != Phase.Phase2_Road || !Road.Breath()) return;
            sound.Play(sound.breath);
            hud.Impact("DRAGON BREATH", true);
            hud.Draw();
        }

        public void Parry()
        {
            if (Locked || State != Phase.Phase3_Boss) return;
            var result = Boss.Tap();
            if (result == ParryResult.None) return;
            if (result == ParryResult.Miss) { Hurt(BossPhaseController.MissDamage); return; }
            sound.Play(sound.parry);
            hud.Impact((result == ParryResult.Perfect ? "PERFECT! " : "GOOD ") + Boss.Damage, true);
            if (Boss.HP == 0) Finish(true);
            else stop = .055f;
        }

        void Hurt(int damage)
        {
            if (damage <= 0) return;
            Gate = Mathf.Max(0, Gate - damage);
            sound.Play(sound.hurt);
            hud.Impact("-" + damage + " GATE", false);
            if (Gate > 0) return;
            if (usedRevive) Finish(false);
            else { Reviving = true; hud.Show(); }
        }

        public void Revive()
        {
            if (!Reviving || pending) return;
            pending = true;
            ads.ShowRewarded_Revive(ok =>
            {
                pending = false;
                if (!ok) return;
                usedRevive = true;
                Gate = 50;
                Reviving = false;
                hud.Show();
            });
        }

        public void Decline()
        {
            if (Reviving && !pending) Finish(false);
        }

        void Finish(bool won)
        {
            bool reachedBoss = State == Phase.Phase3_Boss;
            int reflected = reachedBoss ? BossPhaseController.MaxHP - Boss.HP : 0;
            Score = Prep.Matches * 10 + Road.Kills * 25 + reflected + (won ? 500 : 0);
            Gold = Mathf.RoundToInt((Prep.Matches + Road.Kills * 2 + reflected / 20 + (won ? 50 : 0)) * Biome.goldMultiplier);
            Won = won;
            Reviving = false;
            State = Phase.Summary;
            Data.RefreshDay();
            Data.gold += Gold;
            Data.best = Mathf.Max(Data.best, Score);
            Data.daily = Mathf.Max(Data.daily, Score);
            Data.runs++;
            if (won) { Data.caravanRank++; sound.Play(sound.victory); }
            SaveSystem.Write(Data);
            hud.Show();
            if (Data.runs % 3 == 0) ads.ShowInterstitial_IfReady();
        }

        public void DoubleGold()
        {
            if (State != Phase.Summary || Doubled || pending) return;
            pending = true;
            ads.ShowRewarded_DoubleGold(ok =>
            {
                pending = false;
                if (!ok) return;
                Data.gold += Gold;
                Gold *= 2;
                Doubled = true;
                SaveSystem.Write(Data);
                hud.Show();
            });
        }
    }
}
