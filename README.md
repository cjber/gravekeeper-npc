# Gravekeeper NPC

A tModLoader mod for Terraria that adds the Gravekeeper, a town NPC who sells the drops of enemies you have killed. Each enemy has its own count in your Bestiary; when that enemy's count reaches the threshold, its drops go on his shelves. Bosses, modded bosses, prices and multiplayer sharing are all configurable.

[![CI](https://github.com/cjber/gravekeeper-npc/actions/workflows/ci.yml/badge.svg)](https://github.com/cjber/gravekeeper-npc/actions/workflows/ci.yml)
[![Release](https://img.shields.io/github/v/release/cjber/gravekeeper-npc)](https://github.com/cjber/gravekeeper-npc/releases)

![The Gravekeeper standing beside a cottage at dusk with a few graves and a wooden fence](docs/screenshots/lead-town.png)

The Gravekeeper settles in beside your town.

![Gravekeeper shop sorted rarest first with the buy price tooltip on a rare drop](docs/screenshots/shop.png)

The Gravekeeper's shop sorted rarest first, with the buy price shown for a rare drop.

## Install

Requires tModLoader for Terraria 1.4.4.

From a release: download `gravekeeper-npc.tmod` from the [latest release](https://github.com/cjber/gravekeeper-npc/releases), copy it into your tModLoader `Mods` folder, and enable **Gravekeeper NPC** under Workshop > Manage Mods.

From source: clone this repository, install the .NET 8 SDK, and run `scripts/gate.sh`. If tModLoader is not in the default Steam folder, set `TML_DIR` to your tModLoader install first. Copy `dist/gravekeeper-npc.tmod` into your tModLoader `Mods` folder and enable **Gravekeeper NPC** under Workshop > Manage Mods.

## Using the Gravekeeper

1. Defeat the Eye of Cthulhu and leave a free house. The Gravekeeper moves in like any other town NPC.
2. Kill an enemy until its Bestiary count reaches the threshold. Each enemy is counted on its own: normal enemies need 10 kills of that enemy by default. The threshold is per enemy, not a total across all enemies. Bosses are off until you turn on boss loot (see below).
3. Talk to the Gravekeeper and press **Shop**. Hover an item to see its buy price.
4. When the stock is larger than one shop window of 40 items, press **Next page** in the chat window.

![Talking to the Gravekeeper in the cottage graveyard with Shop and Next page (2/2) buttons](docs/screenshots/chat.png)

Talking to the Gravekeeper, with the Shop and Next page buttons in the chat window.

When nothing is for sale yet, the Gravekeeper names the enemy closest to going on sale and how many more kills it needs.

![Empty shop chat naming the Demon Eye and the three kills left before its drops go on sale](docs/screenshots/progress.png)

Before any stock is ready, the chat window shows which enemy is closest to going on sale and the kills left.

## What he sells

Every item an enemy can drop goes on sale once that enemy's count reaches the threshold. Items that cannot drop in your world, such as Expert-only loot in a Classic world, stay hidden the same as in the Bestiary. If several enemies you have killed can drop the same item, it appears once at the best drop rate among them.

Coins, hearts, mana stars and drops shared by every enemy in a biome (souls, biome keys, event loot) are never sold.

### Bosses

Boss loot is off by default. Turn on **Sell boss loot** and a boss's drops go on sale after you defeat it once; **Defeats before a boss's loot is sold** raises that. In Expert and Master worlds the Bestiary only lists a boss's treasure bag, so the Gravekeeper sells what is inside the bag instead of the bag itself. Items only bosses drop also take the **Boss loot price multiplier**.

![Shop with boss loot turned on, holding drops from seven defeated bosses, most expensive first](docs/screenshots/boss.png)

The shop after defeating seven bosses with boss loot on, sorted most expensive first.

### Modded enemies and bosses

Any modded enemy or boss counts, with no setup: the Gravekeeper reads its Bestiary entry and its drop rules, and a modded boss's treasure bag is opened the same way as a vanilla one. A modded enemy with no Bestiary entry uses the Gravekeeper's own kill count for the world instead, which starts when the mod is added.

### Per-enemy kills

**Kills for specific enemies** lists enemies and bosses with their own kill count, replacing the normal and boss counts. Use it to sell one boss from the start, to ask more kills of an enemy with strong drops, or to set a count of 0 so an enemy's drops are never sold. An enemy listed here is sold even when boss loot is off.

## Prices and order

Prices start at the item's value, with a floor of 5 silver by default, multiplied by the price multiplier (2 by default). Drops rarer than 1 in 10 cost more, up to 6 times the price at the rarest; the rare-drop markup can be turned off. Items only bosses drop are multiplied again by the boss loot price multiplier (1 by default). The vanilla NPC happiness discount or markup applies on top.

Items are sorted by item id by default. The shop order setting also offers cheapest first, most expensive first and rarest first; ties keep the lower item id. Price orders use the price you pay, boss multiplier included, and the order carries across shop pages.

## Settings

Open Settings > Mod Configuration > Gravekeeper NPC. The settings are server-side in multiplayer.

![Gravekeeper NPC settings with the unlocking options and Shop order set to Rarest first](docs/screenshots/config.png)

The Gravekeeper NPC settings.

| Setting | Default | Range | What it does |
| --- | --- | --- | --- |
| Kills before an enemy's loot is sold | 10 | 1 to 1000 | Bestiary kills of one enemy needed before its drops go on sale. |
| Sell boss loot | Off | On or off | Put boss drops on sale after the boss is defeated. |
| Defeats before a boss's loot is sold | 1 | 1 to 100 | Defeats of one boss needed before its drops go on sale. |
| Kills for specific enemies | Empty | Any enemy or boss, 0 or more | Own kill count for each listed enemy. 0 never sells it. Listed enemies sell even with boss loot off. |
| Share kills between players | Off | On or off | Multiplayer only. Every player's kills in the world count for every shop. |
| Price multiplier | 2 | 0.1 to 10 | Multiplies every buy price. |
| Boss loot price multiplier | 1 | 0.1 to 10 | Extra multiplier for items only bosses drop. |
| Minimum price (silver) | 5 | 0 to 100 | The least an item can cost before the multiplier and rare-drop markup. |
| Rare drops cost more | On | On or off | Adds the rarity markup for drops rarer than 1 in 10. Turn off to price by value alone. |
| Shop order | Item ID | Item ID, Cheapest first, Most expensive first, Rarest first | Order of the stock across shop pages. |

## Compatibility

Requires tModLoader for Terraria 1.4.4. Works alongside mods that add enemies and bosses.

### Multiplayer

The settings come from the server. By default each player's shop is built from their own Bestiary, so one player's kills do not unlock loot for another. Turn on **Share kills between players** to count every player's kills in the world toward every shop; a player's own Bestiary still counts, and the higher number wins. The shared count is kept in the world file and starts from the moment the mod is added, so it does not include kills made before. Prices, boss rules and per-enemy kills are the same for everyone.

## Development

```bash
dotnet run --project tests   # unlocking, boss rules, pricing, sorting, paging, hints and the kill tally, no tModLoader needed
scripts/gate.sh              # format check, tests, mod build and package to dist/
scripts/smoke.sh             # headless server load and mod checks after the gate
scripts/capture.sh           # rebuild docs/screenshots from a real client on Xvfb after the gate
python3 scripts/draw_sprites.py   # redraw the NPC sprite sheet and head icon
python3 scripts/draw_icon.py      # redraw the mod icons
```

The mod build needs a local tModLoader install. Set `TML_DIR` if it is not in the default Steam folder. `scripts/gate.sh` fails when tModLoader is missing instead of skipping the mod build. CI installs the pinned tModLoader from `scripts/tml-version.txt`, runs the gate and the load smoke, and uploads `dist/gravekeeper-npc.tmod`. `scripts/capture.sh` builds the test-only helper in `capture/GravekeeperNPCCapture/` and runs a real client with a repo-local save; the helper is never part of the mod package.

See [CONTRIBUTING](https://github.com/cjber/.github/blob/main/CONTRIBUTING.md) and [SECURITY](https://github.com/cjber/.github/blob/main/SECURITY.md). Licensed under [MIT](LICENSE).
