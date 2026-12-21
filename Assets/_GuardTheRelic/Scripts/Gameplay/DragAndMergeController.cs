using UnityEngine;
using UnityEngine.UIElements;

namespace GuardTheRelic
{
    internal sealed class DragAndMergeController
    {
        readonly GameManager game;
        readonly VisualElement frame, ghost, range, nodes;
        readonly VisualElement[] cards;
        VisualElement capture;
        int pointer = -1, source = -1, shop = -1, selected = -1;
        Vector2 start;
        bool dragged;
        HeroUnit held;
        public bool Busy => pointer >= 0 || selected >= 0;

        public DragAndMergeController(GameManager manager, VisualElement frame, VisualElement[] cards)
        {
            game = manager;
            this.frame = frame;
            this.cards = cards;
            range = frame.Q("range");
            ghost = frame.Q("ghost");
            nodes = frame.Q("nodes");
            nodes.pickingMode = PickingMode.Position;
            nodes.RegisterCallback<PointerDownEvent>(e =>
            {
                if (selected < 0 || !game.CanPlay || e.button != 0) return;
                game.DropAt(selected, -1, frame.WorldToLocal(e.position));
                Cancel();
            });
            for (int i = 0; i < cards.Length; i++) Listen(cards[i], i, -1);
        }

        public void BuildNodes()
        {
            Cancel();
            nodes.Clear();
            for (int i = 0; i < game.Map.placementNodes.Count; i++)
            {
                var point = game.Map.placementNodes[i];
                var node = new VisualElement { name = "node" + i };
                node.AddToClassList("node");
                node.style.left = point.x - 36;
                node.style.top = point.y - 36;
                var socket = new Label("+") { pickingMode = PickingMode.Ignore };
                socket.AddToClassList("socket");
                node.Add(socket);
                var marker = new VisualElement { pickingMode = PickingMode.Ignore };
                marker.AddToClassList("guard-marker");
                node.Add(marker);
                nodes.Add(node);
                Listen(node, -1, i);
            }
        }

        void Listen(VisualElement view, int type, int index)
        {
            // Captured pointer events can be dispatched to the captor alone.
            view.RegisterCallback<PointerMoveEvent>(Move);
            view.RegisterCallback<PointerUpEvent>(End);
            view.RegisterCallback<PointerCancelEvent>(e => { if (e.pointerId == pointer) Cancel(); });
            view.RegisterCallback<PointerCaptureOutEvent>(e => { if (e.pointerId == pointer) Cancel(); });
            view.RegisterCallback<PointerDownEvent>(e =>
            {
                if (!game.CanPlay || pointer >= 0 || e.button != 0) return;
                if (index >= 0 && selected >= 0) return;
                Cancel();
                if (index >= 0 && !game.Battle.Heroes[index].Active) return;
                if (type >= 0 && game.Battle.Gold < game.Battle.Cost(type)) return;
                pointer = e.pointerId;
                capture = view;
                shop = type;
                source = index;
                if (index >= 0) held = game.Battle.Heroes[index];
                start = frame.WorldToLocal(e.position);
                view.CapturePointer(pointer);
                int hero = type >= 0 ? type : game.Battle.Heroes[index].Type;
                var data = game.heroes[hero];
                HUDController.Paint(ghost, data.frames != null && data.frames.Length > 0 ? data.frames[0] : data.portrait);
                float radius = held?.AggroRange ?? (data.range + (hero == 1 || hero == 2 ? 60 : 90));
                range.style.width = range.style.height = 2 * radius;
                range.style.left = range.style.top = -radius;
                Highlight(-1);
            });
        }

        public void Sync(int i, HeroUnit hero, bool guide)
        {
            if (held == hero && !hero.Active) Cancel();
            var node = nodes[i];
            node.pickingMode = hero.Active ? PickingMode.Position : PickingMode.Ignore;
            node.style.opacity = hero.Active || guide ? 1 : 0;
            var offset = hero.Active ? hero.Position + Vector2.down * 16 - game.Map.placementNodes[i] : Vector2.zero;
            node.style.translate = new Translate(offset.x, offset.y);
            var home = node[1];
            bool away = hero.Active && (hero.Home - hero.Position).sqrMagnitude > 24 * 24;
            HUDController.Show(home, away);
            if (away)
            {
                Vector2 delta = hero.Home - hero.Position;
                home.style.translate = new Translate(delta.x, delta.y);
            }
        }

        void Highlight(int nearest)
        {
            for (int i = 0; i < nodes.childCount; i++)
            {
                bool valid = source >= 0 && game.Battle.Heroes[i].Active && game.Battle.CanDrop(shop, source, i);
                nodes[i].EnableInClassList("valid", valid);
                nodes[i].EnableInClassList("hover", valid && nearest == i);
            }
        }

        void Move(PointerMoveEvent e)
        {
            if (pointer < 0 || e.pointerId != pointer) return;
            Vector2 pos = frame.WorldToLocal(e.position);
            if (!dragged && (pos - start).sqrMagnitude < 36) return;
            dragged = true;
            if (held != null) held.Held = true;
            int hit = game.Battle.MergeTarget(source, pos);
            if (hit >= 0) pos = game.Battle.Heroes[hit].Home;
            range.style.backgroundColor = hit >= 0 || game.Battle.CanGuard(pos, source)
                ? new Color(.2f, 1, .55f, .17f) : new Color(1, .12f, .1f, .25f);
            HUDController.Show(ghost, true);
            HUDController.Show(range, true);
            ghost.style.translate = new Translate(pos.x - 45, pos.y - 60);
            range.style.translate = new Translate(pos.x, pos.y);
            Highlight(hit);
        }

        void End(PointerUpEvent e)
        {
            if (pointer < 0 || e.pointerId != pointer) return;
            var end = frame.WorldToLocal(e.position);
            int tap = shop;
            bool select = shop >= 0 && !dragged && (end - start).sqrMagnitude < 36;
            if (dragged || (end - start).sqrMagnitude >= 36) game.DropAt(shop, source, end);
            Cancel();
            if (select)
            {
                shop = selected = tap;
                cards[tap].AddToClassList("selected");
                Highlight(-1);
            }
        }

        public void Cancel()
        {
            if (held != null) held.Held = false;
            held = null;
            int old = pointer;
            pointer = -1;
            if (old >= 0 && capture != null && capture.HasPointerCapture(old)) capture.ReleasePointer(old);
            capture = null;
            if (selected >= 0) cards[selected].RemoveFromClassList("selected");
            shop = source = selected = -1;
            dragged = false;
            HUDController.Show(ghost, false);
            HUDController.Show(range, false);
            foreach (var node in nodes.Children())
            {
                node.RemoveFromClassList("hover");
                node.RemoveFromClassList("valid");
            }
        }
    }
}
