# Gravekeeper NPC

A tModLoader mod for Terraria that adds the Gravekeeper, a town NPC who sells the drops of enemies you have killed. Buy a Writ of Burial from him to aim your kills at the drop you want.

[![CI](https://github.com/cjber/gravekeeper-npc/actions/workflows/ci.yml/badge.svg)](https://github.com/cjber/gravekeeper-npc/actions/workflows/ci.yml)
[![Release](https://img.shields.io/github/v/release/cjber/gravekeeper-npc)](https://github.com/cjber/gravekeeper-npc/releases)

![The Gravekeeper and the player stand on the grass at dusk facing two zombies wreathed in purple shadowflame, with graves behind them](docs/screenshots/lead-hunt.png)

The player has just bound a Writ of Burial to the zombies by the graves.

## Install

Requires tModLoader for Terraria 1.4.4. From a release: download `gravekeeper-npc.tmod` from the [latest release](https://github.com/cjber/gravekeeper-npc/releases), copy it into your tModLoader `Mods` folder, and enable **Gravekeeper NPC** under Workshop > Manage Mods. From source: clone this repository, install the .NET 8 SDK, run `scripts/gate.sh` (set `TML_DIR` if tModLoader is not in the default Steam folder) and copy `dist/gravekeeper-npc.tmod` into `Mods`.

## Quickstart

1. Defeat the Eye of Cthulhu and leave a free house.
2. Kill enemies until one reaches its kill count.
3. Talk to the Gravekeeper and press **Shop**.

## Meet the Gravekeeper

He moves in after the Eye of Cthulhu is defeated, once a house is free. Talk to him and press **Shop** to see what is ready. Hover an item to see its buy price.

![Talking to the Gravekeeper with Shop and Next page buttons](docs/screenshots/chat.png)

The chat window with the Shop and Next page buttons. A shop page holds 39 items, so a long stock turns pages.

## Sell what you have killed

Normal enemies need 10 kills of that enemy by default. The count is per enemy, not a total, and every item the enemy can drop goes on sale once it is reached. Items that cannot drop in your world stay hidden, as in the Bestiary. Coins, hearts, mana stars and drops shared by every enemy in a biome are never sold.

When nothing is ready, the Gravekeeper names the enemy closest to going on sale and how many kills it still needs.

![Chat window naming the Demon Eye and the kills it still needs](docs/screenshots/progress.png)

Before any stock is ready, the chat names the enemy that is closest.

## Aim your kills with a Writ of Burial

Each shop page ends with a Writ of Burial. Its base price is 1 gold, and normal shop adjustments such as NPC happiness can change what you pay. Use it to bind the nearest eligible non-boss enemy within 35 tiles. Shadowflame rises from every enemy of that type, and your next 12 kills of it each count three times towards the Gravekeeper's stock. The writ's tooltip and the Gravekeeper's chat show the enemy and the kills left. You can bind only one enemy type at a time.

![The shop sorted rarest first, with the Writ of Burial tooltip over the last slot](docs/screenshots/shop.png)

The shop sorted rarest first, with the Writ of Burial in the last slot.

## Boss loot

Boss loot is off by default. Turn it on and a boss's drops go on sale after you defeat it once, or after as many defeats as you set. In Expert and Master worlds the Gravekeeper sells what is inside the treasure bag. Items only bosses drop can cost extra through a separate multiplier. Modded bosses work the same way.

![The shop with boss loot on, holding drops from seven defeated bosses](docs/screenshots/boss.png)

The shop after defeating seven bosses, sorted most expensive first.

## Prices, order and settings

Prices start at the item's value, with a floor of 5 silver, multiplied by 2. Drops rarer than 1 in 10 cost up to 6 times more. You can sort the shop by item id, cheapest first, most expensive first or rarest first, and give any enemy or boss its own kill count, or 0 to never sell it.

![The Gravekeeper NPC settings with the kill and price options](docs/screenshots/config.png)

Settings > Mod Configuration > Gravekeeper NPC.

| Option | Default | Range | What it does |
| --- | --- | --- | --- |
| Kills before an enemy's loot is sold | 10 | 1 to 1000 | Bestiary kills of one enemy needed before its drops go on sale. |
| Sell boss loot | Off | On or off | Put boss drops on sale after the boss is defeated. |
| Defeats before a boss's loot is sold | 1 | 1 to 100 | Defeats of one boss needed before its drops go on sale. |
| Kills for specific enemies | Empty | Any enemy or boss, 0 never sells it | Own kill count for each listed enemy; listed enemies sell even with boss loot off. |
| Price multiplier | 2 | 0.1 to 10 | Multiplies every buy price. |
| Boss loot price multiplier | 1 | 0.1 to 10 | Extra multiplier for items only bosses drop. |
| Minimum price (silver) | 5 | 0 to 100 | The least an item can cost before the multipliers. |
| Rare drops cost more | On | On or off | Adds a markup for drops rarer than 1 in 10. |
| Shop order | Item ID | Item ID, cheapest first, most expensive first, rarest first | Order of the stock across shop pages. |

## Languages

The mod is available in English, French, German, Italian, Polish, Brazilian Portuguese, Russian, Simplified Chinese and Spanish. All languages except English are machine translated. Corrections are welcome.

## Compatibility

Requires tModLoader for Terraria 1.4.4. Works in single player and multiplayer. In multiplayer the settings come from the server. The shop reads the world's Bestiary, which is stored with the world and synced to every client, so the shop is shared by everyone in the world. The one exception is Writ of Burial credit, which counts only for the player who holds the writ. Works with modded enemies and bosses: the Gravekeeper reads their Bestiary entries and drop rules, including modded treasure bags.

## Development

```bash
dotnet run --project tests   # kill counts, writs, boss rules, pricing, sorting, paging and hints, no tModLoader needed
scripts/gate.sh              # format check, tests, mod build and package to dist/
scripts/smoke.sh             # headless server load and mod checks after the gate
scripts/capture.sh           # rebuild docs/screenshots from a real client on Xvfb after the gate
python3 scripts/draw_sprites.py   # redraw the NPC sprite sheet, head icon and Writ of Burial
python3 scripts/draw_icon.py      # redraw the mod icons
```

The mod build needs a local tModLoader install. Set `TML_DIR` if it is not in the default Steam folder. `scripts/gate.sh` fails when tModLoader is missing instead of skipping the mod build. CI installs the pinned tModLoader from `scripts/tml-version.txt`, runs the gate and the load smoke, and uploads `dist/gravekeeper-npc.tmod`. `scripts/capture.sh` builds the test-only helper in `capture/GravekeeperNPCCapture/` and runs a real client with a repo-local save; the helper is never part of the mod package.

See [CONTRIBUTING](https://github.com/cjber/.github/blob/main/CONTRIBUTING.md) and [SECURITY](https://github.com/cjber/.github/blob/main/SECURITY.md). Licensed under [MIT](LICENSE).

## Support

Free, with nothing locked behind it. If it saves you time, you can [sponsor me on GitHub](https://github.com/sponsors/cjber), which takes no fees, or [buy me a coffee on Ko-fi](https://ko-fi.com/cjber). For help or bug reports, [join me on Discord](https://discord.gg/FpHugGxRJY) or [open an issue](https://github.com/cjber/gravekeeper-npc/issues).

[![Join me on Discord](https://raw.githubusercontent.com/cjber/forever-core/main/docs/discord-button.png)](https://discord.gg/FpHugGxRJY) [![Sponsor me on GitHub](https://raw.githubusercontent.com/cjber/forever-core/main/docs/github-sponsors-button.png)](https://github.com/sponsors/cjber) [![Support me on Ko-fi](https://raw.githubusercontent.com/cjber/forever-core/main/docs/kofi-button.png)](https://ko-fi.com/cjber)

Made by Cillian Berragan · [cillian.dev](https://cillian.dev/) · [GitHub](https://github.com/cjber)
