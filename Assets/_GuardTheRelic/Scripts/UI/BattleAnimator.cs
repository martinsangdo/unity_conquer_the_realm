using UnityEngine;
using UnityEngine.UIElements;

namespace GuardTheRelic
{
    // Views follow stable model pool indices. Animation never gates combat or pointer input.
    internal sealed class BattleAnimator
    {
        readonly GameManager game;
        readonly BattleModel battle;
        readonly VisualElement layer, actors;
        readonly UnitView[] friends, foes;
        readonly Picture[] shots;
        readonly Picture[] flames = new Picture[24];
        readonly ObjectPool<Popup> numbers = new ObjectPool<Popup>(32);
        readonly ObjectPool<Popup> coins = new ObjectPool<Popup>(16);
        float time, sweep, shake, freeze;
        static readonly string[] Values = BuildValues();

        static string[] BuildValues()
        {
            var result = new string[1000];
            for (int i = 0; i < result.Length; i++) result[i] = i.ToString();
            return result;
        }

        static VisualElement Box(VisualElement parent, float width, float height, Color color, float radius = 0)
        {
            var box = new VisualElement { pickingMode = PickingMode.Ignore };
            var s = box.style;
            s.position = Position.Absolute;
            s.left = s.top = 0;
            s.width = width;
            s.height = height;
            s.backgroundColor = color;
            s.borderTopLeftRadius = s.borderTopRightRadius = radius;
            s.borderBottomLeftRadius = s.borderBottomRightRadius = radius;
            parent.Add(box);
            return box;
        }

        static void Move(VisualElement e, float x, float y) => e.style.translate = new Translate(x, y);
        static void Zoom(VisualElement e, float scale, float facing = 1)
            => e.style.scale = new Scale(new Vector3(facing * scale, scale, 1));

        class Picture
        {
            public readonly VisualElement box;
            Sprite sprite;
            bool visible;
            public Picture(VisualElement parent, int size)
            {
                box = Box(parent, size, size, Color.clear);
                box.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
                box.style.display = DisplayStyle.None;
            }
            public void Show(bool on)
            {
                if (visible == on) return;
                visible = on;
                box.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
            }
            public void Paint(Sprite image)
            {
                Show(true);
                if (sprite == image) return;
                sprite = image;
                box.style.backgroundImage = image ? new StyleBackground(image) : StyleKeyword.None;
            }
        }

        sealed class UnitView
        {
            public readonly VisualElement root, fill, aura;
            public readonly Picture art;
            readonly VisualElement[] stars;
            public float pulse;
            int rank;
            bool visible;
            public UnitView(VisualElement parent, bool hero)
            {
                root = Box(parent, 90, 90, Color.clear);
                root.style.display = DisplayStyle.None;
                Move(Box(root, 54, 11, new Color(0,0,0,.32f), 7), 18, 78);
                if (hero)
                {
                    aura = Box(root, 78, 78, new Color(1,.72f,.06f,.25f), 39);
                    Move(aura, 6, 9);
                    stars = new VisualElement[3];
                    // Two crossed diamonds per pip avoid font-dependent star glyphs.
                    for (int i = 0; i < stars.Length; i++)
                    {
                        var star = stars[i] = Box(root, 8, 8, new Color32(255,175,26,255));
                        var center = Box(star, 8, 8, new Color32(255,233,97,255));
                        center.style.rotate = new Rotate(Angle.Degrees(45));
                    }
                }
                art = new Picture(root, 90);
                var track = Box(root, 46, 6, new Color32(40,20,22,255), 3);
                Move(track, 22, 0);
                fill = Box(track, 46, 4, hero ? new Color32(88,231,127,255) : new Color32(255,82,51,255), 2);
                Move(fill, 0, 1);
                fill.style.transformOrigin = new TransformOrigin(0, 0);
            }

            public void Show(bool on)
            {
                if (visible == on) return;
                visible = on;
                root.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
            }

            public void Pose(Sprite sprite, Vector2 position, float size, float hp, float flash,
                             float lift, float advance, float facing, int level = 0)
            {
                Show(true);
                art.Paint(sprite);
                if (rank != level)
                {
                    rank = level;
                    for (int i = 0; i < stars.Length; i++)
                    {
                        stars[i].style.display = i < level ? DisplayStyle.Flex : DisplayStyle.None;
                        Move(stars[i], 41 + (i - (level - 1) * .5f) * 13, 85);
                    }
                }
                if (aura != null) aura.style.opacity = pulse > 0 ? 1 : rank > 1 ? .75f : 0;
                float burst = Mathf.Clamp01(pulse * 4);
                size *= 1 + .22f * Mathf.Sin(burst * Mathf.PI);
                Zoom(root, size);
                // Keep health and the dragon silhouette clear of the top HUD.
                float y = Mathf.Max(65 + (size - 1) * 45, position.y - 30 - size * 37);
                Move(root, position.x - 45, y);
                fill.style.scale = new Scale(new Vector3(Mathf.Clamp01(hp), 1, 1));
                Zoom(art.box, 1, facing);
                Move(art.box, advance, -lift);
                art.box.style.unityBackgroundImageTintColor = flash > .06f
                    ? new Color(1,.38f,.32f) : burst > .5f ? new Color(1,.85f,.38f) : Color.white;
            }
        }

        sealed class Popup : PooledItem
        {
            public VisualElement view;
            public Label text;
            public Picture spark;
            public Vector2 start;
            public float age;
        }

        public BattleAnimator(GameManager game, VisualElement layer)
        {
            this.game = game;
            this.layer = layer;
            battle = game.Battle;
            layer.pickingMode = PickingMode.Ignore;
            actors = Box(layer, 960, 540, Color.clear);
            int slots = 0;
            foreach (var map in game.maps)
                if (map) slots = Mathf.Max(slots, map.placementNodes.Count);
            friends = new UnitView[slots];
            foes = new UnitView[battle.Enemies.Length];
            shots = new Picture[battle.Projectiles.Length];
            for (int i = 0; i < foes.Length; i++) foes[i] = new UnitView(actors, false);
            for (int i = 0; i < friends.Length; i++) friends[i] = new UnitView(actors, true);
            for (int i = 0; i < shots.Length; i++) shots[i] = new Picture(actors, 28);
            for (int i = 0; i < flames.Length; i++) flames[i] = new Picture(actors, 96);
            foreach (var pop in numbers.Items)
            {
                pop.spark = new Picture(layer, 54);
                pop.view = pop.text = new Label { pickingMode = PickingMode.Ignore };
                var style = pop.text.style;
                style.position = Position.Absolute;
                style.left = style.top = 0;
                style.width = 66;
                style.fontSize = 22;
                style.unityTextAlign = TextAnchor.MiddleCenter;
                style.color = Color.white;
                style.unityTextOutlineWidth = 2;
                style.unityTextOutlineColor = (Color)new Color32(54,19,10,255);
                layer.Add(pop.view);
            }
            foreach (var pop in coins.Items)
            {
                var icon = new Picture(layer, 25);
                icon.Paint(game.coin);
                pop.view = icon.box;
            }
            battle.Damage += Hit;
            battle.Coin += Collect;
            battle.Merged += Merge;
            Reset();
        }

        public void Reset()
        {
            sweep = shake = freeze = time = 0;
            Move(layer, 0, 0);
            foreach (var friend in friends) { friend.Show(false); friend.pulse = 0; }
            foreach (var foe in foes) foe.Show(false);
            foreach (var shot in shots) shot.Show(false);
            foreach (var flame in flames) flame.Show(false);
            foreach (var p in numbers.Items) { p.spark.Show(false); p.view.style.display = DisplayStyle.None; }
            foreach (var p in coins.Items) p.view.style.display = DisplayStyle.None;
            numbers.Clear();
            coins.Clear();
        }

        public void Breath() { sweep = .78f; shake = .24f; }
        void Merge(int node) => friends[node].pulse = .25f;

        void Hit(Vector2 position, int damage)
        {
            foreach (var enemy in battle.Enemies)
                if (enemy.Active && enemy.Type == 4 && enemy.Position == position)
                {
                    shake = .11f;
                    freeze = .037f;
                    break;
                }
            var p = numbers.Rent();
            if (p == null) return;
            p.start = position - new Vector2(33, 86);
            p.text.text = Values[Mathf.Clamp(damage, 0, Values.Length - 1)];
            p.age = 0;
            p.view.style.display = DisplayStyle.Flex;
        }

        void Collect(Vector2 position, int amount)
        {
            var p = coins.Rent();
            if (p == null) return;
            p.start = position - new Vector2(12, 42);
            p.age = 0;
            p.view.style.display = DisplayStyle.Flex;
        }
        static Sprite Frame(Sprite[] frames, int index, Sprite fallback)
            => frames != null && frames.Length > 0 && frames[index % frames.Length]
                ? frames[index % frames.Length] : fallback;

        public void Tick(float dt)
        {
            shake = Mathf.Max(0, shake - dt);
            Move(layer, shake * 26 * Mathf.Sin(time * 114), shake * 13 * Mathf.Cos(time * 147));
            // Freeze only visuals. Model timing remains independent of the boss hit effect.
            if (freeze > 0) { freeze -= dt; return; }
            time += dt;
            for (int i = 0; i < friends.Length; i++)
            {
                var view = friends[i];
                if (i >= battle.Heroes.Length || !battle.Heroes[i].Active) { view.Show(false); continue; }
                var h = battle.Heroes[i];
                var data = game.heroes[h.Type];
                int frame = h.AttackTime > .24f ? 1 : h.AttackTime > .12f ? 2 : h.AttackTime > 0 ? 3 : 0;
                float strike = frame == 2 ? 13 : frame == 1 ? -4 : 0;
                view.pulse = Mathf.Max(0, view.pulse - dt);
                var sprite = h.Moving
                    ? Frame(data.runFrames, (int)(time * 11 + i) % 4, Frame(data.frames, 0, data.portrait))
                    : Frame(data.frames, frame, data.portrait);
                view.Pose(sprite, h.Position, 1 + .11f * (h.Level - 1),
                    h.HP / h.MaxHP, h.Flash, Mathf.Sin(time * 4 + i) * 1.8f,
                    h.Moving ? 0 : strike * h.Facing, h.Facing, h.Level);
            }
            for (int i = 0; i < foes.Length; i++)
            {
                var e = battle.Enemies[i];
                if (!e.Active) { foes[i].Show(false); continue; }
                var data = game.enemies[e.Type];
                bool dragon = e.Type == 4;
                float walk = time * 8 + i;
                int frame = dragon ? (e.Flash > 0 ? 3 : e.AttackTime > .23f ? 1 : e.AttackTime > 0 ? 2 : 0)
                                   : (int)walk % 4;
                float lunge = e.AttackTime > 0 ? -12 * Mathf.Sin(e.AttackTime * 9.8f) : 0;
                float size = dragon ? 1.55f : e.Type == 2 || e.Type == 3 ? .93f : .74f;
                float lift = e.Type == 1 || dragon ? 8 + 6 * Mathf.Sin(walk) : 3 * Mathf.Abs(Mathf.Sin(walk));
                foes[i].Pose(Frame(data.frames, frame, data.portrait), e.Position, size, e.HP / e.MaxHP,
                    e.Flash, lift, lunge + 65 * e.Flash, 1);
            }
            for (int i = 0; i < shots.Length; i++)
            {
                var p = battle.Projectiles[i];
                if (!p.Active) { shots[i].Show(false); continue; }
                var shot = shots[i];
                shot.Paint(p.Type == 1 ? game.flame : game.fire);
                Move(shot.box, p.Position.x - 14, p.Position.y - 45);
                float angle = Mathf.Atan2(p.Velocity.y, p.Velocity.x) * Mathf.Rad2Deg;
                shot.box.style.rotate = new Rotate(Angle.Degrees(angle));
            }
            if (sweep > 0)
            {
                sweep = Mathf.Max(0, sweep - dt);
                for (int i = 0; i < flames.Length; i++)
                {
                    var flame = flames[i];
                    if (sweep == 0) { flame.Show(false); continue; }
                    flame.Paint(Frame(game.fireFrames, (int)(time * 15) + i, game.fire));
                    Move(flame.box, 1080 - sweep * 1460 - (i / 8) * 58 + 26 * Mathf.Sin(3.7f * i + time * 14), 42 + (i % 8) * 44);
                    flame.box.style.opacity = Mathf.Min(1, sweep * 8);
                }
            }
            foreach (var p in numbers.Items)
            {
                if (!p.Active) continue;
                float t = (p.age += dt) / .55f;
                if (t < .28f)
                {
                    p.spark.Paint(Frame(game.fireFrames, (int)(t * 14), game.fire));
                    Move(p.spark.box, p.start.x + 6, p.start.y + 29);
                    p.spark.box.style.opacity = 1 - t / .28f;
                }
                else p.spark.Show(false);
                if (t >= 1) { p.Active = false; p.view.style.display = DisplayStyle.None; continue; }
                Move(p.view, p.start.x, p.start.y - 36 * t);
                p.view.style.opacity = Mathf.Min(1, (1 - t) * 3);
                Zoom(p.view, 1.3f - .5f * t);
            }
            foreach (var p in coins.Items)
            {
                if (!p.Active) continue;
                float t = (p.age += dt) / .66f;
                if (t >= 1) { p.Active = false; p.view.style.display = DisplayStyle.None; continue; }
                Vector2 pos = Vector2.Lerp(p.start, new Vector2(658,20), t * t);
                Move(p.view, pos.x, pos.y - 50 * Mathf.Sin(t * Mathf.PI));
                Zoom(p.view, 1 + .28f * Mathf.Sin(t * Mathf.PI * 2));
            }
        }
    }
}
