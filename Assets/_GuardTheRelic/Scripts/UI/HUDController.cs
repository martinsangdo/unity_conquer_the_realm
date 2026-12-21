using UnityEngine;
using UnityEngine.UIElements;

namespace GuardTheRelic
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class HUDController : MonoBehaviour
    {
        GameManager game;
        MenuController menu;
        DragAndMergeController drag;
        BattleAnimator animator;
        VisualElement frame, nodes, relic, hp, charge;
        Button skill, reinforce;
        Label hint, gold, wave, hpText, percent;
        readonly VisualElement[] cards = new VisualElement[4];
        readonly Label[] prices = new Label[4];
        Rect safe;
        Vector2 screen;
        HeroUnit[] current;
        int lastHP, lastGold, lastCharge, lastWave, lastDelay;
        bool guiding;
        internal static void Paint(VisualElement e, Sprite sprite)
        {
            e.style.backgroundImage = sprite ? new StyleBackground(sprite) : StyleKeyword.None;
        }

        internal static void Show(VisualElement e, bool visible)
            => e.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;

        public void Bind(GameManager manager)
        {
            game = manager;
            frame = GetComponent<UIDocument>().rootVisualElement.Q("frame");
            menu = new MenuController(game, frame);
            nodes = frame.Q("nodes");
            relic = frame.Q("relic");
            hp = frame.Q("hp");
            charge = frame.Q("charge");
            hpText = frame.Q<Label>("hpText");
            hint = frame.Q<Label>("hint");
            gold = frame.Q<Label>("gold");
            wave = frame.Q<Label>("wave");
            percent = frame.Q<Label>("percent");
            skill = frame.Q<Button>("breath");
            reinforce = frame.Q<Button>("reinforce");
            reinforce.clicked += game.Reinforce;
            skill.clicked += () => { if (game.Breath()) animator.Breath(); };
            Paint(frame.Q("dragon"), game.enemies[4].portrait);
            Paint(frame.Q("coin"), game.coin);
            var shop = frame.Q("shop");
            for (int i = 0; i < cards.Length; i++)
            {
                var card = cards[i] = new VisualElement { name = "shop" + i };
                card.AddToClassList("card");
                var face = new VisualElement { pickingMode = PickingMode.Ignore };
                face.AddToClassList("face");
                Paint(face, game.heroes[i].portrait);
                var details = new VisualElement { pickingMode = PickingMode.Ignore };
                details.AddToClassList("details");
                details.Add(new Label(i == 3 ? "Wolf" : game.heroes[i].title) { pickingMode = PickingMode.Ignore });
                prices[i] = new Label { pickingMode = PickingMode.Ignore };
                prices[i].AddToClassList("gold");
                details.Add(prices[i]);
                card.Add(face);
                card.Add(details);
                shop.Add(card);
            }
            drag = new DragAndMergeController(game, frame, cards);
            animator = new BattleAnimator(game, frame.Q("actors"));
            Fit();
        }

        void Fit()
        {
            safe = Screen.safeArea;
            screen = new Vector2(Screen.width, Screen.height);
            float scale = Mathf.Min(safe.width / 960, safe.height / 540);
            frame.style.scale = new Scale(new Vector3(scale, scale, 1));
            frame.style.translate = new Translate(safe.center.x - screen.x / 2, screen.y / 2 - safe.center.y);
        }

        public void Refresh()
        {
            drag.Cancel();
            bool main = game.State == GameState.MainMenu, select = game.State == GameState.LevelSelect;
            Show(frame.Q("main"), main);
            Show(frame.Q("select"), select);
            Show(frame.Q("match"), !main && !select);
            Show(frame.Q("results"), game.State == GameState.Victory || game.State == GameState.Defeat);
            Paint(frame, main || select ? game.menuArt : game.Map.backgroundSprite);
            frame.style.unityBackgroundImageTintColor = main || select ? Color.white : game.Map.tintColor;
            menu.Refresh();
            if (main || select) return;
            if (current != game.Battle.Heroes)
            {
                current = game.Battle.Heroes;
                animator.Reset();
                drag.BuildNodes();
                Paint(relic, game.Map.relicSprite);
                relic.style.left = game.Map.relicPosition.x - 45;
                relic.style.top = game.Map.relicPosition.y - 65;
                frame.Q<Label>("place").text = game.Map.mapName;
                lastHP = lastGold = lastCharge = lastWave = lastDelay = -1;
            }
            UpdateBattle();
        }

        void LateUpdate()
        {
            if (!game || frame == null) return;
            if (safe != Screen.safeArea || screen.x != Screen.width || screen.y != Screen.height) Fit();
            if (!game.CanPlay) return;
            UpdateBattle();
            animator.Tick(Time.deltaTime);
        }

        void UpdateBattle()
        {
            BattleModel b = game.Battle;
            int health = Mathf.CeilToInt(b.Relic.HP);
            if (lastHP != health)
            {
                lastHP = health;
                hpText.text = $"RELIC   {health} / {b.Relic.MaxHP:0}";
                hp.style.width = Length.Percent(100 * b.Relic.HP / b.Relic.MaxHP);
            }
            relic.style.unityBackgroundImageTintColor = Color.Lerp(Color.white, Color.red, b.Relic.Flash * 6);
            int delay = b.Countdown > 1.5f ? Mathf.CeilToInt(b.Countdown) : 0;
            if (lastWave != b.Wave || lastDelay != delay)
            {
                lastWave = b.Wave;
                lastDelay = delay;
                wave.text = $"Wave {b.Wave} / {game.Map.waves.Count}" + (delay > 0 ? $"  in {delay}s" : "");
            }
            if (lastGold != b.Gold)
            {
                lastGold = b.Gold;
                gold.text = b.Gold.ToString();
                for (int i = 0; i < cards.Length; i++)
                {
                    int cost = b.Cost(i);
                    cards[i].EnableInClassList("poor", cost > b.Gold);
                    prices[i].text = cost + " g";
                }
            }
            int power = Mathf.FloorToInt(b.Charge * 100);
            if (lastCharge != power)
            {
                lastCharge = power;
                charge.style.width = Length.Percent(power);
                percent.text = power == 100 ? "READY" : power + "%";
                skill.EnableInClassList("ready", power == 100);
            }
            if (skill.enabledSelf != (power == 100)) skill.SetEnabled(power == 100);
            if (reinforce.enabledSelf != game.CanReinforce) reinforce.SetEnabled(game.CanReinforce);
            bool any = false, merge = false;
            for (int i = 0; i < current.Length; i++)
            {
                var node = nodes[i];
                bool active = current[i].Active;
                if (node.ClassListContains("occupied") != active)
                {
                    node.EnableInClassList("occupied", active);
                    ((Label)node[0]).text = active ? "" : "+";
                }
                if (!active) continue;
                any = true;
                if (!merge)
                    for (int j = i + 1; j < current.Length; j++)
                        if (current[j].Active && b.CanDrop(-1, i, j)) { merge = true; break; }
            }
            bool guide = !any && !drag.Busy && game.Level == 0 && b.Gold >= b.Cost(0);
            for (int i = 0; i < current.Length; i++) drag.Sync(i, current[i], guide && i == 0);
            if (guide != guiding)
            {
                guiding = guide;
                cards[0].EnableInClassList("guide", guide);
            }
            if (nodes.childCount > 0)
            {
                var scale = guide ? 1.12f + .11f * Mathf.Sin(Time.time * 6) : 1;
                nodes[0].style.scale = new Scale(new Vector3(scale,scale,1));
            }
            string cue = drag.Busy ? "Set a guard point or merge matching heroes" :
                guide ? "Drag a Knight anywhere to guard" :
                merge ? "Drag matching heroes together to merge" :
                !any ? "Drag a hero onto the field" : "";
            if (hint.text != cue) hint.text = cue;
            hint.style.display = cue.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused) drag?.Cancel();
        }
    }
}
