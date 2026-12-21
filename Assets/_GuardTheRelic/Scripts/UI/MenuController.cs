using UnityEngine;
using UnityEngine.UIElements;

namespace GuardTheRelic
{
    internal sealed class MenuController
    {
        readonly GameManager game;
        readonly VisualElement root;
        readonly Button[] maps, upgrades;
        readonly Label[] records, prices, names;
        readonly string[] benefits = { "+20 relic HP", "+10 battle gold", "+10% hero damage", "+10% charge per hit" };

        Button B(string key) => root.Q<Button>(key);
        Label L(string key) => root.Q<Label>(key);

        public MenuController(GameManager game, VisualElement root)
        {
            this.game = game;
            this.root = root;
            B("start").clicked += game.Select;
            B("back").clicked += game.Menu;
            B("sound").clicked += game.ToggleSound;
            B("home").clicked += game.Menu;
            B("next").clicked += () => game.StartLevel(game.Level + 1);
            B("retry").clicked += () => game.StartLevel(game.Level);
            B("revive").clicked += game.Revive;
            B("double").clicked += game.DoubleGold;
            maps = new Button[game.maps.Length];
            records = new Label[maps.Length];
            for (int i = 0; i < maps.Length; i++)
            {
                int index = i;
                var button = maps[i] = new Button(() => game.StartLevel(index)) { name = "map" + i };
                button.AddToClassList("map");
                var art = new VisualElement();
                art.AddToClassList("mapArt");
                HUDController.Paint(art, game.maps[i].backgroundSprite);
                button.Add(art);
                button.Add(new Label(game.maps[i].mapName));
                records[i] = new Label();
                records[i].AddToClassList("gold");
                button.Add(records[i]);
                root.Q<ScrollView>("maps").Add(button);
            }

            upgrades = new Button[game.upgrades.Length];
            prices = new Label[upgrades.Length];
            names = new Label[upgrades.Length];
            for (int i = 0; i < upgrades.Length; i++)
            {
                int index = i;
                var button = upgrades[i] = new Button(() => game.Upgrade(index)) { name = "upgrade" + i };
                button.AddToClassList("upgrade");
                var details = new VisualElement();
                details.Add(names[i] = new Label());
                var desc = new Label(benefits[i]);
                desc.AddToClassList("description");
                details.Add(desc);
                button.Add(details);
                prices[i] = new Label();
                prices[i].AddToClassList("gold");
                button.Add(prices[i]);
                root.Q("upgrades").Add(button);
            }
        }

        public void Refresh()
        {
            var data = game.Data;
            L("wallet").text = $"{data.gold:N0} gold";
            B("sound").text = data.sound ? "Sound on" : "Sound off";
            for (int i = 0; i < upgrades.Length; i++)
            {
                int price = game.Cost(i);
                bool max = data.upgrades[i] >= GameManager.MaxUpgrade;
                prices[i].text = max ? "MAX" : price + " g";
                names[i].text = $"{game.upgrades[i].title}  Lv.{data.upgrades[i]}";
                upgrades[i].SetEnabled(!max && price <= data.gold);
            }
            for (int i = 0; i < maps.Length; i++)
            {
                bool open = i < data.unlocked;
                maps[i].SetEnabled(open);
                records[i].text = !open ? "Locked" : data.stars[i] == 0 ? "Play" : $"{data.stars[i]} / 3 stars";
            }
            bool win = game.State == GameState.Victory;
            if (!win && game.State != GameState.Defeat) return;
            L("outcome").text = win ? "Relic defended!" : "Relic shattered";
            L("rating").text = win ? $"{game.Stars} / 3 stars" : game.Map.mapName;
            L("earnings").text = win ? $"+{game.Reward} permanent gold" : "Block the path with a Knight";
            HUDController.Show(B("revive"), game.CanRevive);
            HUDController.Show(B("double"), game.CanDouble);
            HUDController.Show(B("next"), win && game.Level + 1 < maps.Length);
        }
    }
}
