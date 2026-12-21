# Caravan Shift artwork

All active assets are under `Assets/_CaravanShift`. Select `GameConfig.asset` to change sprites. The class order is Sword, Magic, Axe, Ranged. The road uses the first three. Each biome may override the common trail background.

## Dragon Crashers

Imported from Unity Technologies’ [Dragon Crashers UI Toolkit Sample Project 1.7](https://assetstore.unity.com/packages/templates/packs/dragon-crashers-ui-toolkit-sample-project-231178) through Unity Package Manager.

- `DragonCrashers/*_meter_v2.png` are the knight, witch and werewolf from the sample's UI character portraits.
- `DragonCrashers/HomeScreenBackground.png` is the sample's home illustration.
- `DragonCrashers/Atlas.png` is the flattened UI atlas from UI_atlas.psd. Dragon and Coin select regions in that texture.
- `DragonCrashers/ChelaOne-Regular.ttf` is the sample's UI font.

The sample scenes, game code and renderer settings were excluded.

## Supplied and adapted art

- `Illustrated/guild.png` and `Illustrated/party.png` are the supplied guild and road references. Hero, bounty and wagon sprites select regions in these textures.
- `Illustrated/board.png`, `road.png`, `boss.png` and `units.png` were generated from the supplied references with imagegen. The three fighters and three enemies are separate sprites from the units sheet.
- Gameplay labels, controls, cards, health bars and parry rings are live UI Toolkit elements.

## Guard the Relic

- The landscape battlefields in `Assets/_GuardTheRelic/Art` are original generated illustrations. Emerald, Courtyard, Canyon and Frost are assigned through MapData.
- Extra and Run supply additional unit art and four running poses per hero. The four rows of Run are sliced into sprites and assigned through HeroData.runFrames. BattleAnimator selects the movement and combat frames at runtime.
- The game shares portraits, combat poses, font, coin and dragon artwork from the earlier project. Keep the shared assets under `Assets/_CaravanShift` when working on the new scene.

## The Last Caravan

All eight PNGs in `Assets/LastCaravan/Resources/Convoy` were generated with the built-in imagegen tool using the three approved 16:9 Last Caravan concept screens in this conversation. The HUD uses Chela One from the existing Dragon Crashers import. Each .txt file describes sprite bounds from the lower left of its corresponding sheet, in pixels. Rebuild those tables with LastCaravan.Editor.BakeCaravan.Bake after replacing a sheet of the same layout.

### Generation prompts by asset (condensed)

- bg0, bg1, bg2 — Keep the illustrated forest, autumn road and castle bridge scenery respectively. Remove all characters, wagons, effects, lettering, and UI to create unobstructed road layers.
- cart — Transparent three by three atlas of the sun-banner wagon, separate wheel, horse gait poses and three profession carts.
- cast — Four by four transparent atlas of knight stride and attack cycles, archery, healing and casting.
- foes — Four by four transparent atlas of goblin, feral wolf, orc and armored wolf warrior actions.
- boss — Two by two transparent atlas of Emberfang flapping and roaring.
- hud — Three by three transparent atlas of iron cage, hand, heart, bell, coin, pause, wagon, flag and star.

The ninth image, overland.png, was generated with the same built-in tool for the overhead revision. Prompt summary — an illustrated high overhead 16:9 strategy map with one winding gold road from a village to a mountain castle, through woodland and across a river, without UI, units or lettering. TerrainGrid.cs traces the painted road and defines the passable terrain, river crossing and landmark boundaries. Update those positions when replacing the map. CaravanMap.cs handles the camera and projection. The playable camera and overview share this map. The original autumn and bridge backgrounds are retained for reference.

Level 1 woodland.png — original transparent sprite sheet generated with the built-in image tool. Includes deer, rabbits, mallards, cattails, flowers, ponds, mossy rocks and a fallen log. Woodland.cs defines the sprite bounds.

### Empire unit animation

The built-in image generator created the poses in `Assets/LastCaravan/Resources/Convoy/motion.png` using the project's human, Orc, adventurer, worker and wildlife sheets as references. The atlas contains 96 eight-frame clips in reading order. Each cell is 108 × 108 pixels with the ground six pixels above the bottom. Clips wrap across the 28 columns. See `EmpireArt.cs` for the clip indices and sizing of weapon poses. This atlas uses direct UVs and does not need BakeCaravan.

### Conquer the Realm launcher

The built-in image generator created the gold castle crown and the separate Android foreground and blue backdrop. Unity uses the opaque 1024 px master in `Assets/LastCaravan/Icons` for the default and iOS icons. The same folder contains the adaptive layers and the 96 px Android fallback used by `Editor/AndroidLauncherFallback.cs`. The 512 px export is `Builds/ConquerTheRealm-512.png`.

### Studio splash

`Assets/LastCaravan/Resources/Convoy/StudioSplash.png` is an unchanged copy of the supplied `splash_icon_512x512.png`. It appears only at startup, centered on white for one second. The game and launcher artwork remain separate.
