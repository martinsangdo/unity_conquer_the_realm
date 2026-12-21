# Conquer the Realm

Conquer the Realm is a real-time strategy game with five selectable levels. Send a scout into the fog, build a settlement, and defend your capital as your kingdom grows.

## Game features

- **Exploration** — Scout the valley to uncover resources and rival kingdoms.
- **Economy** — Assign workers to gather wood, food, and gold. Trade supplies and build houses to support a larger population.
- **Progression** — Advance through three ages, upgrade your troops, and expand into new towns.
- **Combat** — Train knights, archers, and healers. Command groups of units and defend your Town Hall against raids.

**Three ways to win** — Liberate all rival kingdoms, grow five prosperous towns, or defend a monument for 120 seconds. Losing your capital ends the game.

## Second Chance (rewarded ads)

The first launch is ad-free. On a later launch, lose twice on the same map without winning it. A **Watch ad & retry** option appears on the defeat screen when a rewarded ad is ready. **Free Retry** and **Levels** remain available. Victories clear that map’s loss count. Reset clears all loss counts.

- Free retry starts with 190 wood, 140 food and 80 gold. Completing the ad and closing it restarts the same map with 220 wood, 160 food and 80 gold. Verify the bonus survives a save and reload.
- After a load failure, the game retries up to three times, waiting 5, 10 and 20 seconds between attempts. Requests pause while the defeat screen is hidden or the app lacks focus. Test by reconnecting before the next attempt, then verify that starting a new game cancels pending retries.
- Test unavailable ads, dismissal without a reward, and backgrounding on each target device. Players should be able to retry free without receiving a bonus.
- Completed rewards have a 15-minute cooldown and limits of two per app session and four per UTC day. Reset preserves these limits.
- Android builds use the game's AdMob app ID. **Enable Development Build for testing.** Android builds with that option off request live rewarded ads, including internal builds. Android development builds and iOS use Google's [test ad units](https://developers.google.com/admob/unity/test-ads). Unity Editor uses the SDK placeholder. Review consent requirements before publishing.

## Levels

Choose a map at first launch or open **Levels** from the paused map. The game keeps one active save. Choosing another level asks for confirmation before replacing it. A victory lets you advance to the next map or choose any level. After Ember Reach you can replay it or choose another map.

New runs give player workers a 10% work rate bonus at the listed resource. Carrying capacity, travel speed outside weather and total yields are unchanged. Existing saves keep their original geography and rules.

| Level | Routes | Faster work | Main threat |
| --- | --- | --- | --- |
| Emerald Valley | Three wide bridges | Woodcutting | Knights and archers |
| Amber Dunes | Staggered trails through two sandstone ridges | Wild fruit picking | Fast Sand Riders |
| Mistfen | Two rivers surrounding a central island | Fishing | Long-range Reed Archers |
| Frost Pass | Three routes through an east–west mountain range | Hunting | Armored Iron Guards |
| Ember Reach | Basalt causeways across three lava fissures | Gold mining | Cinder Mages with area damage |

Every 75 seconds, a weather ring appears at one crossing for nine seconds. Units on both sides move 10% slower inside the ring. It deals no damage and leaves no lingering effect. The first raid is still scheduled at 125 seconds.

### Defending and attacking

Raids grow from three soldiers to a maximum of six. Rival barracks stop recruiting when the rival has 12 military units active or queued. Build a tower on the approach to your Town Hall and expand away from incoming raids.

The attack shortcut recommends 18 idle troops including at least six melee fighters, four ranged fighters and a healer, after reserving up to two spare fighters near home. Scouts do not count toward this recommendation. The button shows how many guards it will leave behind. To send a smaller group at any time, select it and tap **Rival** on the map.

## Final bosses

The third rival capital is protected until its boss falls. Order your army to attack the capital and it will engage the boss first, then resume the siege. You can still win through prosperous towns or a monument without fighting the boss.

The boss bar shows current health and a countdown. Each spell gives 2.25 seconds of warning and has a six-second cooldown after it resolves.

| Map | Boss | Ability | Counter |
| --- | --- | --- | --- |
| Emerald Valley | Oak Warden | Bark Shield halves incoming damage for four seconds | Focus on the guards while the shield holds |
| Amber Dunes | Dune Tyrant | Sand Cleave hits a straight lane for 55 damage | Move sideways out of the lane |
| Mistfen | Fen Oracle | Bloom Heal restores 65 HP to nearby allies | Finish wounded guards before the cast ends |
| Frost Pass | Frost Giant | Ice Quake deals 55 damage and delays the next attack by 1.5 seconds | Pull troops outside the ring |
| Ember Reach | Ash Regent | Meteor deals 85 damage around a marked target position | Move away before impact |

[Unity screenshots of the five boss encounters](Playtest/Castles)

## Set up the project

Install Git and Unity Hub. In Unity Hub, install Unity Editor **6000.6.10f1**, the version recorded in [ProjectVersion.txt](ProjectSettings/ProjectVersion.txt).

```sh
git clone https://github.com/martinsangdo/unity_conquer_the_realm.git
cd unity_conquer_the_realm
```

In Unity Hub, go to **Projects → Add → Add project from disk** and select the cloned folder containing `Assets`, `Packages`, and `ProjectSettings`. Open it with the editor version above. Wait for Unity to import assets and compile scripts. The [package manifest](Packages/manifest.json) includes local archives for Google Mobile Ads 11.7.0 and Unity External Dependency Manager 2.1.1. Mobile builds may need network access to resolve native dependencies.

## Run in Unity

1. Choose **Tools → Conquer the Realm → Play Emerald Valley**. Unity opens the main scene and enters Play Mode automatically.
2. In the **Game** view, choose a level or resume your saved game. Select the Scout carrying a shield, then click into the fog to explore. Select a worker and click a tree to start gathering wood.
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
