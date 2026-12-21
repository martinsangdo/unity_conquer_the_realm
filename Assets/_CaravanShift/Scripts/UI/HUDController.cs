using UnityEngine;
using UnityEngine.UIElements;

namespace CaravanShift
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class HUDController : MonoBehaviour
    {
        static readonly string[] Names = { "Sword", "Magic", "Axe", "Ranged" };
        GamePhaseManager game;
        VisualElement root, frame, cards, ring, boost, effects, play;
        Label phase, stats, combo, dragonHP, clock, score, gateLabel, special, multiplier;
        VisualElement gateFill, bossFill, hall, shield, progress;
        int lastScore;
        readonly VisualElement[] allies = new VisualElement[3];
        Button breath, parry;
        bool waiting, canClear;
        readonly VisualElement[] health = new VisualElement[RoadPhaseController.Capacity];
        readonly int[] lastHealth = new int[RoadPhaseController.Capacity];
        readonly VisualElement[] beasts = new VisualElement[RoadPhaseController.Capacity];
        readonly VisualElement[] lane = new VisualElement[3], monster = new VisualElement[3], weapon = new VisualElement[3];
        readonly Label[] names = new Label[3];
        readonly Button[] shop = new Button[3];
        readonly int[] lastLane = new int[RoadPhaseController.Capacity];
        int second, hp, matches, bossHP, charge;
        float slide, shake, punch;
        Rect safe;
        Vector2 screen;
        class Effect
        {
            public Label label;
            public float life, x, y;
        }
        readonly Effect[] popups = new Effect[12];
        ObjectPool<Effect> pool;

        VisualElement V(string id) => root.Q(id);
        Label L(string id) => root.Q<Label>(id);
        Button B(string id) => root.Q<Button>(id);
        static void Visible(VisualElement e, bool show) => e.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
        static void Move(VisualElement e, float x, float y) => e.style.translate = new Translate(x,y);
        static void Zoom(VisualElement e, float scale) => e.style.scale = new Scale(new Vector3(scale,scale,1));
        static void Art(VisualElement e, Sprite sprite)
        {
            e.style.backgroundImage = sprite ? new StyleBackground(sprite) : StyleKeyword.None;
            e.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
        }

        static VisualElement Icon(VisualElement parent, int size, Sprite sprite = null)
        {
            var icon = new VisualElement { pickingMode = PickingMode.Ignore };
            icon.style.width = icon.style.height = size;
            Art(icon, sprite);
            parent.Add(icon);
            return icon;
        }

        public void Bind(GamePhaseManager manager)
        {
            game = manager;
            var doc = GetComponent<UIDocument>();
            if (doc.rootVisualElement.Q("heroes").childCount > 0)
            {
                doc.rootVisualElement.Clear();
                doc.visualTreeAsset.CloneTree(doc.rootVisualElement);
            }
            root = doc.rootVisualElement;
            frame = V("frame"); cards = V("cards"); ring = V("ring"); boost = V("boost");
            phase = L("phase"); stats = L("stats"); combo = L("combo"); dragonHP = L("dragonHP");
            effects = V("effects");
            progress = V("progress"); multiplier = L("multiplier");
            clock = L("clock"); score = L("score"); gateLabel = L("gateLabel");
            gateFill = V("gateFill"); bossFill = V("bossFill");
            breath = B("breath");
            Art(breath, game.config.dragon);
            special = new Label();
            breath.Add(special);
            parry = B("parry");
            breath.clicked += game.Breath;
            B("start").clicked += () => { if (game.State == Phase.Menu) game.Begin(); else game.Menu(); };
            B("reward").clicked += () => { if (game.State == Phase.Menu) game.Reroll(); else game.DoubleGold(); };
            B("rescue").clicked += game.Revive;
            B("end").clicked += game.Decline;
            play = V("play");
            V("sky").RegisterCallback<PointerDownEvent>(evt =>
            {
                if (evt.button == 0) game.Parry();
            }, TrickleDown.TrickleDown);
            shield = V("shield");
            hall = new VisualElement { name = "hall", pickingMode = PickingMode.Ignore };
            V("camp").Insert(0, hall);
            Art(hall, game.config.home);
            hall.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover);
            var gold = Icon(L("balance"), 26, game.config.coin);
            gold.style.position = Position.Absolute;
            gold.style.left = 25;
            gold.style.top = -3;
            Art(V("crest"), game.config.dragon);
            V("crest").style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover);
            for (int i = 0; i < 4; i++)
            {
                int index = i;
                var hero = new Button(() => game.Match(index));
                hero.AddToClassList("hero");
                var portrait = Icon(hero, 110, game.config.heroes[i]);
                portrait.style.height = 134;
                portrait.AddToClassList("portrait");
                hero.Add(new Label(Names[i]));
                V("heroes").Add(hero);
                if (i == 3) break;
                var card = new VisualElement();
                card.AddToClassList("card");
                if (i == 0) card.AddToClassList("active");
                var caption = new Label(i == 0 ? "MATCH" : "NEXT");
                caption.AddToClassList("small");
                card.Add(caption);
                monster[i] = Icon(card, 112);
                monster[i].AddToClassList("portrait");
                weapon[i] = Icon(card, 64);
                names[i] = new Label();
                card.Add(names[i]);
                cards.Add(card);
                var path = new Button(() => game.Strike(index));
                path.AddToClassList("lane");
                allies[i] = Icon(path, 117, game.config.fighters[i]);
                // Both the lane and its portrait dispatch the same strike.
                var shortcut = new Button(() => game.Strike(index));
                shortcut.AddToClassList("shortcut");
                Art(shortcut, game.config.portraits[i]);
                shortcut.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover);
                shortcut.Add(new Label(Names[i]));
                V("dock").Add(shortcut);
                V("lanes").Add(path);
                lane[i] = path;
                shop[i] = new Button(() => game.Buy(index));
                V("shop").Add(shop[i]);
            }
            for (int i = 0; i < beasts.Length; i++)
            {
                beasts[i] = Icon(lane[0], 91);
                beasts[i].style.position = Position.Absolute;
                beasts[i].style.left = 0;
                beasts[i].style.top = 19;
                var track = new VisualElement { pickingMode = PickingMode.Ignore };
                track.AddToClassList("enemyTrack");
                beasts[i].Add(track);
                health[i] = new VisualElement { pickingMode = PickingMode.Ignore };
                health[i].AddToClassList("enemyFill");
                track.Add(health[i]);
                lastLane[i] = -1;
            }
            int slot = 0;
            pool = new ObjectPool<Effect>(popups.Length, () =>
            {
                var p = new Effect { label = new Label { pickingMode = PickingMode.Ignore } };
                p.label.AddToClassList("popup");
                p.label.style.left = p.label.style.top = 0;
                p.label.style.width = 540;
                effects.Add(p.label);
                return popups[slot++] = p;
            });
            Fit();
        }

        void Fit()
        {
            safe = Screen.safeArea;
            screen = new Vector2(Screen.width, Screen.height);
            Zoom(frame, Mathf.Min(safe.width / 540, safe.height / 960));
            Move(frame, safe.center.x - screen.x / 2, screen.y / 2 - safe.center.y);
        }

        public void Show()
        {
            Move(play, 0, 0);
            Move(cards[0], 0, 0);
            shake = 0;
            var state = game.State;
            bool menu = state == Phase.Menu, camp = menu || state == Phase.Summary;
            Visible(V("camp"), camp);
            Visible(V("play"), !camp);
            Visible(V("revive"), game.Reviving);
            Visible(V("prep"), state == Phase.Phase1_Prep);
            Visible(V("road"), state == Phase.Phase2_Road);
            Visible(V("boss"), state == Phase.Phase3_Boss);
            foreach (var p in popups) { p.life = 0; Visible(p.label, false); }
            bool road = state == Phase.Phase2_Road;
            bool boss = state == Phase.Phase3_Boss;
            var trail = game.Biome.background ? game.Biome.background : game.config.battlefield;
            Art(frame, road ? trail : boss ? game.config.fortress : game.config.board);
            frame.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover);
            frame.style.unityBackgroundImageTintColor = road ? Color.Lerp(Color.white, game.Biome.tint, .14f) : Color.white;
            if (!camp)
            {
                L("balance").text = $"{game.Data.gold:N0} GOLD";
                lastScore = -1;
            }
            if (camp)
            {
                var d = game.Data;
                L("records").text = $"BEST   {d.best}      /      TODAY   {d.daily}";
                L("title").text = menu ? "CARAVAN SHIFT" : game.Won ? "VICTORY" : "SHIFT OVER";
                L("route").text = menu ? game.Biome.title : $"Score   {game.Score}";
                L("modifier").text = menu ? game.Modifier.title : $"+{game.Gold} gold";
                L("detail").text = menu ? game.Modifier.description : $"{game.Prep.Matches} matches    /    {game.Road.Kills} foes slain";
                B("reward").text = menu ? "Reroll shift  /  Mock ad" : game.Doubled ? "Gold doubled" : "Double gold  /  Mock ad";
                B("reward").SetEnabled(menu || !game.Doubled);
                L("wallet").text = $"Rank {d.caravanRank}     /     {d.gold} gold";
                for (int i = 0; i < 3; i++)
                {
                    int level = d.levels[i];
                    var upgrade = game.config.upgrades[i];
                    int cost = upgrade.Cost(level);
                    bool max = level >= UpgradeData.MaxLevel;
                    shop[i].text = $"{upgrade.title}   Lv {level}    " + (max ? "MAX" : cost + " g");
                    shop[i].SetEnabled(!max && cost <= d.gold);
                }
                B("start").text = menu ? "START SHIFT" : "NEXT SHIFT";
                return;
            }
            second = hp = matches = bossHP = charge = -1;
            L("hint").text = state == Phase.Phase1_Prep ? "Tap the hero on the first card" :
                state == Phase.Phase2_Road ? "Tap lane or portrait to strike" : "Tap when the rings meet";
            if (state == Phase.Phase1_Prep) RefreshCards();
            Draw();
        }

        void RefreshCards()
        {
            for (int i = 0; i < 3; i++)
            {
                int hero = game.Prep.Cards[i];
                Art(monster[i], game.config.monsters[hero]);
                Art(weapon[i], game.config.heroes[hero]);
                names[i].text = Names[hero];
            }
            combo.text = $"COMBO   {game.Prep.Combo}";
        }

        public void Cards(bool correct)
        {
            RefreshCards();
            if (correct)
            {
                slide = .14f;
                if (game.Prep.Matches == 1) L("hint").text = "Build boost for the road and boss";
            }
            else shake = .18f;
            Draw();
        }

        public void Draw()
        {
            int time = Mathf.CeilToInt(game.Remaining);
            if (second != time)
            {
                float duration = game.State == Phase.Phase1_Prep ? 20f : game.State == Phase.Phase2_Road ? 45f : 25f;
                progress.style.width = Length.Percent(100f * (1f - time / duration));
                second = time;
                string title = game.State == Phase.Phase1_Prep ? "GUILD PREP" : game.State == Phase.Phase2_Road ? "THE ROAD" : "GATE BOSS";
                phase.text = title;
                clock.text = $"00:{time:00}";
            }
            int points = game.Prep.Matches * 10;
            if (game.State != Phase.Phase1_Prep) points += game.Road.Kills * 25;
            if (game.State == Phase.Phase3_Boss) points += BossPhaseController.MaxHP - game.Boss.HP;
            if (points != lastScore)
            {
                lastScore = points;
                score.text = $"SCORE {points:N0}";
            }
            if (hp != game.Gate || matches != game.Prep.Matches)
            {
                hp = game.Gate; matches = game.Prep.Matches;
                stats.text = game.State == Phase.Phase2_Road ? $"{game.Biome.title}   /   Boost {game.Prep.Boost:0.00}x" :
                    $"Gate {hp}%      /      Boost {game.Prep.Boost:0.00}x";
                gateLabel.text = $"GATE HP   {hp}%";
                gateFill.style.width = Length.Percent(hp);
                multiplier.text = $"BOOST MULTIPLIER    {game.Prep.Boost:0.00}x";
                boost.style.width = Length.Percent((game.Prep.Boost - 1) / 1.5f * 100);
            }
            if (game.State == Phase.Phase2_Road)
            {
                for (int i = 0; i < beasts.Length; i++)
                {
                    var enemy = game.Road.Enemies[i];
                    var view = beasts[i];
                    if (!enemy.Active)
                    {
                        if (lastLane[i] != -2) { Visible(view, false); lastLane[i] = -2; }
                        continue;
                    }
                    if (lastLane[i] != enemy.Lane)
                    {
                        lastLane[i] = enemy.Lane;
                        lane[enemy.Lane].Add(view);
                        Art(view, game.config.foes[enemy.Lane]);
                        Visible(view, true);
                    }
                    if (lastHealth[i] != enemy.HP)
                    {
                        lastHealth[i] = enemy.HP;
                        health[i].style.width = Length.Percent(100f * enemy.HP / game.Road.EnemyMaxHP);
                    }
                    Move(view, 143 + enemy.X * 304, 4 * Mathf.Sin(enemy.X * 50));
                }
                int percent = Mathf.RoundToInt(game.Road.Charge * 100);
                bool ready = percent == 100 && game.Road.HasTargets;
                if (charge != percent || canClear != ready)
                {
                    charge = percent;
                    canClear = ready;
                    special.text = ready ? "READY" : $"Fire {charge}%";
                    breath.SetEnabled(ready);
                    L("hint").text = ready ? "Dragon Breath ready! Tap the dragon" : "Tap lane or portrait to strike";
                    breath.EnableInClassList("primary", ready);
                }
                Zoom(breath, ready ? 1 + .025f * Mathf.Sin(Time.time * 7) : 1);
            }
            if (game.State == Phase.Phase3_Boss)
            {
                Zoom(ring, game.Boss.RingScale);
                if (waiting != game.Boss.Attempted)
                {
                    waiting = game.Boss.Attempted;
                    parry.text = waiting ? "WAIT FOR NEXT RING" : "PARRY";
                    parry.SetEnabled(!waiting);
                }
                ring.style.opacity = waiting ? .18f : .85f + .15f * Mathf.Sin(Time.time * 10);
                if (bossHP != game.Boss.HP || game.Boss.Combo != lastCombo)
                {
                    lastCombo = game.Boss.Combo;
                    bossHP = game.Boss.HP;
                    bossFill.style.width = Length.Percent(100f * bossHP / BossPhaseController.MaxHP);
                    dragonHP.text = $"Carmine Dragon  {bossHP} HP    /    Combo {lastCombo}";
                }
            }
        }
        int lastCombo;

        public void Strike(int index, int damage)
        {
            if (damage > 0) Popup("-" + damage, 30, 345 + index * 117);
            Move(allies[index], 24, 0);
            punch = .11f;
        }

        public void Impact(string message, bool good)
        {
            Popup(message, 0, 362);
            if (!good) shake = .19f;
            else punch = .15f;
        }

        void Popup(string text, float x, float y)
        {
            var p = pool.Rent();
            p.label.text = text;
            p.life = .65f;
            p.x = x; p.y = y;
            Move(p.label, x, y);
            Visible(p.label, true);
        }

        void LateUpdate()
        {
            if (!game) return;
            if (safe != Screen.safeArea || screen.x != Screen.width || screen.y != Screen.height) Fit();
            float dt = Time.deltaTime;
            if (slide > 0)
            {
                slide = Mathf.Max(0, slide - dt);
                Move(cards, slide * slide * 750, 0);
            }
            if (shake > 0)
            {
                shake = Mathf.Max(0, shake - dt);
                float offset = Mathf.Sin(shake * 110) * shake * 70;
                if (game.State == Phase.Phase1_Prep) Move(cards[0], offset, 0);
                else Move(play, offset, 0);
            }
            if (punch > 0)
            {
                punch = Mathf.Max(0, punch - dt);
                Zoom(shield, 1 + punch * .4f);
                foreach (var ally in allies) if (punch == 0) Move(ally, 0, 0);
            }
            foreach (var p in popups)
            {
                if (p.life <= 0) continue;
                p.life -= dt;
                if (p.life <= 0) { Visible(p.label, false); continue; }
                Move(p.label, p.x, p.y - (.65f - p.life) * 122);
                p.label.style.opacity = Mathf.Min(1, p.life * 4);
            }
        }
    }
}
