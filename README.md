# Gravekeeper NPC

A tModLoader mod for Terraria that adds the Gravekeeper, a town NPC who sells the drops of enemies you have killed. Once your world's Bestiary records enough kills of an enemy, its loot goes on his shelves so you can buy the rare drop without a long farm.

[![CI](https://github.com/cjber/gravekeeper-npc/actions/workflows/ci.yml/badge.svg)](https://github.com/cjber/gravekeeper-npc/actions/workflows/ci.yml)
[![Release](https://img.shields.io/github/v/release/cjber/gravekeeper-npc)](https://github.com/cjber/gravekeeper-npc/releases)

![Gravekeeper shop showing enemy drops with a buy price tooltip](docs/screenshots/shop.png)

The Gravekeeper's shop, showing enemy drops and a buy price tooltip.

## Install

Requires tModLoader for Terraria 1.4.4, and the .NET 8 SDK to build from source.

From source:

1. Clone this repository.
2. If tModLoader is not in the default Steam folder, set `TML_DIR` to your tModLoader install.
3. Run `scripts/gate.sh` to build `dist/gravekeeper-npc.tmod`.
4. Copy `dist/gravekeeper-npc.tmod` into your tModLoader `Mods` folder and enable **Gravekeeper NPC** under Workshop > Manage Mods.

## Quickstart

1. Enable the mod and play a world where the Eye of Cthulhu is dead.
2. Leave a house free; the Gravekeeper moves in like any other town NPC.
3. Kill 10 of an enemy (check its Bestiary entry), then talk to the Gravekeeper and press **Shop**.
4. Change the kill count, prices, boss loot or shop order in Settings > Mod Configuration > Gravekeeper NPC.

![Gravekeeper chat window with Shop and Next page (2/3) buttons](docs/screenshots/chat.png)

Talking to the Gravekeeper, with the Shop and Next page buttons in the chat window.

## Features

| | |
| --- | --- |
| Moves in | After the Eye of Cthulhu is defeated, once a house is free. |
| Stock | Every item an enemy can drop, ready per enemy once your world's Bestiary counts enough kills of it (10 by default). Drops that cannot happen in your world, such as Expert-only loot in a Classic world, stay hidden, the same as in the Bestiary. |
| Bosses | Boss loot is off by default. When turned on, a boss's drops go on sale after its first defeat. |
| Prices | The item's value (at least 5 silver by default) times the price multiplier. Drops rarer than 1 in 10 cost more, up to 6 times at the rarest, and that markup can be turned off. The vanilla happiness discount or markup applies on top. |
| Order | Items are sorted by item id by default. You can choose cheapest first, most expensive first or rarest first in the config. |
| Paging | A shop window holds 40 items. When the stock is larger, **Next page** in the chat window opens the next 40. |
| Not sold | Coins, hearts and mana stars, boss treasure bags, and drops shared by every enemy in a biome (souls, biome keys, event loot). |
| Kills hint | When nothing is for sale yet, the Gravekeeper names the enemy closest to going on sale and how many more kills it needs. |
| Config | Kills before an enemy's loot is sold (1 to 1000), price multiplier (0.1 to 10, default 2), minimum price in silver (0 to 100, default 5), rare drops cost more (on by default), sell boss loot (off by default), and shop order. Server-side in multiplayer. |

## Compatibility

Requires tModLoader for Terraria 1.4.4. Works in single player and multiplayer, where the config is server-side. Works with modded enemies: any NPC with a Bestiary entry and drop rules adds its loot.

## Development

```bash
dotnet run --project tests   # unlocking, pricing, sorting, paging and unlock hints, no tModLoader needed
scripts/gate.sh              # format check, tests, and the mod build into dist/
scripts/smoke.sh             # headless server load and mod checks after the gate
```

The mod build needs a local tModLoader install. Set `TML_DIR` if it is not in the default Steam folder. `scripts/gate.sh` fails when tModLoader is missing instead of skipping the mod build. CI installs the pinned tModLoader from `scripts/tml-version.txt`, runs the gate and the load smoke, and uploads `dist/gravekeeper-npc.tmod`.

See [CONTRIBUTING](https://github.com/cjber/.github/blob/main/CONTRIBUTING.md) and [SECURITY](https://github.com/cjber/.github/blob/main/SECURITY.md). Licensed under [MIT](LICENSE).
