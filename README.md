# Conquer the Realm

Conquer the Realm is a real-time strategy game set in Emerald Valley. Send a scout into the fog, build a settlement, and defend your capital as your kingdom grows.

## Game features

- **Exploration** — Scout the valley to uncover resources and rival kingdoms.
- **Economy** — Assign workers to gather wood, food, and gold. Trade supplies and build houses to support a larger population.
- **Progression** — Advance through three ages, upgrade your troops, and expand into new towns.
- **Combat** — Train knights, archers, and healers. Command groups of units and defend your Town Hall against raids.

**Three ways to win** — Liberate all rival kingdoms, grow five prosperous towns, or defend a monument for 120 seconds. Losing your capital ends the game.

## Set up the project

Install Git and Unity Hub. In Unity Hub, install Unity Editor **6000.6.10f1**, the version recorded in [ProjectVersion.txt](ProjectSettings/ProjectVersion.txt).

```sh
git clone https://github.com/martinsangdo/unity_conquer_the_realm.git
cd unity_conquer_the_realm
```

In Unity Hub, go to **Projects → Add → Add project from disk** and select the cloned folder containing `Assets`, `Packages`, and `ProjectSettings`. Open it with the editor version above. Wait for Unity to import assets and compile scripts. The [package manifest](Packages/manifest.json) uses only built-in Unity modules.

## Run in Unity

1. Choose **Tools → Conquer the Realm → Play Emerald Valley**. Unity opens the main scene and enters Play Mode automatically.
2. In the **Game** view, select the Scout carrying a shield, then click into the fog to explore. Select a worker and click a tree to start gathering wood.
3. Click the **Play** button in the Unity toolbar to stop.

If the Tools entry is missing, check the **Console** for compilation errors. You can also open [LastCaravan.unity](Assets/LastCaravan/LastCaravan.unity) in the Project window and press **Play**. The main scene still uses the earlier LastCaravan name.

## Controls

| Action | Mouse and keyboard | Touch |
| --- | --- | --- |
| Select a unit | Click the unit | Tap the unit |
| Move or attack | With a unit selected, click terrain or an enemy | Tap terrain or an enemy after selecting a unit |
| Select a group | Hold and drag around troops | Touch and hold, then drag around troops |
| Pan the camera | Drag or use WASD | Drag |
| Zoom | Scroll the mouse wheel | Pinch |
