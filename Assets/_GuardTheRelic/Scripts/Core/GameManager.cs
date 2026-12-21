using UnityEngine;

namespace GuardTheRelic
{
    public enum GameState { MainMenu, LevelSelect, Battle, Victory, Defeat }

    [RequireComponent(typeof(HUDController), typeof(AudioManager))]
    public sealed class GameManager : MonoBehaviour
    {
        public MapData[] maps;
        public HeroData[] heroes;
        public EnemyData[] enemies;
        public Sprite menuArt, coin, flame, fire;
        public Sprite[] fireFrames;
        public UpgradeData[] upgrades =
        {
            new UpgradeData { title = "Relic Fortify" },
            new UpgradeData { title = "Starting Treasury" },
            new UpgradeData { title = "Hero Training" },
            new UpgradeData { title = "Breath Charge" }
        };

        public const int MaxUpgrade = UpgradeData.MaxLevel;
        public GameState State { get; private set; }
        public Progress Data { get; private set; }
        public BattleModel Battle { get; } = new BattleModel();
        public AudioManager Audio { get; private set; }
        public int Level { get; private set; }
        public MapData Map => maps[Level];
        public int Stars { get; private set; }
        public int Reward { get; private set; }
        public bool CanPlay => State == GameState.Battle && !pending;
        public bool CanReinforce => CanPlay && !reinforced && Battle.HasOpenSlot;
        public bool CanRevive => State == GameState.Defeat && !revived && !pending;
        public bool CanDouble => State == GameState.Victory && !doubled && !pending;

        readonly IAdService ads = new MockAdService();
        HUDController hud;
        bool pending, reinforced, revived, doubled;

        void Start()
        {
            Application.targetFrameRate = 60;
            if (Application.isMobilePlatform) Screen.orientation = ScreenOrientation.LandscapeLeft;
            Data = SaveSystem.Load(maps.Length);
            Audio = GetComponent<AudioManager>();
            Audio.SoundOn = Data.sound;
            hud = GetComponent<HUDController>();
            hud.Bind(this);
            Transition(GameState.MainMenu);
        }

        void Transition(GameState state)
        {
            State = state;
            hud.Refresh();
        }

        // A recoverable defeat is not final until the player leaves the result screen.
        void FinishLevel()
        {
            Data.completed++;
            SaveSystem.Write(Data);
            if (Data.completed % 3 == 0) ads.ShowInterstitial_IfReady();
        }

        public void Menu()
        {
            if (pending) return;
            if (State == GameState.Defeat && !revived) FinishLevel();
            Transition(GameState.MainMenu);
        }

        public void Select()
        {
            if (pending) return;
            if (State == GameState.Defeat && !revived) FinishLevel();
            Transition(GameState.LevelSelect);
        }

        public void StartLevel(int index)
        {
            if (pending || index < 0 || index >= Data.unlocked || index >= maps.Length || !maps[index]) return;
            if (State == GameState.Defeat && !revived) FinishLevel();
            Level = index;
            Stars = Reward = 0;
            reinforced = revived = doubled = false;
            Battle.Begin(Map, heroes, enemies, Data.upgrades);
            Transition(GameState.Battle);
        }

        void Update()
        {
            if (!CanPlay) return;
            Battle.Tick(Time.deltaTime);
            if (Battle.Lost)
            {
                if (revived) FinishLevel();
                Audio.Play(Audio.defeat);
                Transition(GameState.Defeat);
            }
            else if (Battle.Won)
            {
                Stars = Battle.Stars;
                Reward = 40 + 15 * Level + 20 * Stars;
                Data.stars[Level] = Mathf.Max(Data.stars[Level], Stars);
                Data.unlocked = Mathf.Max(Data.unlocked, Mathf.Min(Level + 2, maps.Length));
                Data.gold += Reward;
                FinishLevel();
                Audio.Play(Audio.victory);
                Transition(GameState.Victory);
            }
        }

        public int Cost(int index) => upgrades[index].Cost(Data.upgrades[index]);

        public void Upgrade(int index)
        {
            if (State != GameState.MainMenu || index < 0 || index >= upgrades.Length ||
                Data.upgrades[index] >= MaxUpgrade || Data.gold < Cost(index)) return;
            Data.gold -= Cost(index);
            Data.upgrades[index]++;
            SaveSystem.Write(Data);
            Audio.Play(Audio.upgrade);
            hud.Refresh();
        }

        public void ToggleSound()
        {
            Data.sound = !Data.sound;
            Audio.SoundOn = Data.sound;
            SaveSystem.Write(Data);
            hud.Refresh();
        }

        public bool DropAt(int type, int source, Vector2 point)
        {
            if (!CanPlay) return false;
            bool merge = Battle.MergeTarget(source, point) >= 0;
            if (!Battle.DropAt(type, source, point)) return false;
            Audio.Play(merge ? Audio.merge : Audio.deploy);
            return true;
        }

        public bool Breath()
        {
            if (!CanPlay || !Battle.Breath()) return false;
            Audio.Play(Audio.breath);
            return true;
        }

        public void Reinforce()
        {
            if (!CanReinforce) return;
            pending = true;
            ads.ShowRewarded_Reinforcements(ok =>
            {
                pending = false;
                if (!ok || !CanReinforce || !Battle.Reinforce()) return;
                reinforced = true;
                Audio.Play(Audio.deploy);
                hud.Refresh();
            });
        }

        public void Revive()
        {
            if (!CanRevive) return;
            pending = true;
            ads.ShowRewarded_Revive(ok =>
            {
                pending = false;
                if (!ok || !CanRevive || !Battle.Revive()) return;
                revived = true;
                Audio.Play(Audio.revive);
                Transition(GameState.Battle);
            });
        }

        public void DoubleGold()
        {
            if (!CanDouble) return;
            pending = true;
            ads.ShowRewarded_DoubleGold(ok =>
            {
                pending = false;
                if (!ok || !CanDouble) return;
                doubled = true;
                Data.gold += Reward;
                Reward *= 2;
                SaveSystem.Write(Data);
                hud.Refresh();
            });
        }
    }
}
