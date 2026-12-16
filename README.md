# Gravekeeper NPC

A [tModLoader](https://tmodloader.net) mod for Terraria players who want to buy enemy drops instead of farming them: it adds the Gravekeeper, a town NPC who sells the loot of enemies you have slain.

[![CI](https://github.com/cjber/gravekeeper-npc/actions/workflows/ci.yml/badge.svg)](https://github.com/cjber/gravekeeper-npc/actions/workflows/ci.yml)

| The Gravekeeper's shop | Paging through a large stock |
| --- | --- |
| ![Gravekeeper shop showing enemy drops with a Mining Helmet buy price tooltip](docs/screenshots/shop.png) | ![Gravekeeper chat window with Shop and Next page (2/3) buttons](docs/screenshots/chat.png) |

## Features

| | |
| --- | --- |
| Moves in | After the Eye of Cthulhu is defeated, once a house is free. |
| Stock | Every item an enemy can drop, unlocked per enemy once your world's Bestiary counts enough kills of it (10 by default). Drops that cannot happen in your world, such as Expert-only loot in a Classic world, stay hidden, the same as in the Bestiary. |
| Prices | The item's value (at least 5 silver) times the price multiplier. Drops rarer than 1 in 10 cost more, up to 6 times at the rarest. The vanilla happiness discount or markup applies on top. |
| Paging | A shop window holds 40 items. When the stock is larger, **Next page** in the chat window opens the next 40. |
| Not sold | Coins, hearts and mana stars, boss treasure bags, and drops shared by every enemy in a biome (souls, biome keys, event loot). Boss loot is off by default. |
| Config | Kills needed to unlock an enemy (1 to 1000), price multiplier (0.1 to 10, default 2) and whether boss loot is sold. Server-side in multiplayer. |

## Install

Requires tModLoader for Terraria 1.4.4.

- **From source:** clone this repo, install the .NET 8 SDK, then run `scripts/gate.sh`. It packages `dist/gravekeeper-npc.tmod`; copy that file into your tModLoader `Mods` folder and enable **Gravekeeper NPC** in Workshop > Manage Mods.

## Quickstart

1. Enable the mod and play a world where the Eye of Cthulhu is dead.
2. Leave a house free; the Gravekeeper moves in like any town NPC.
3. Kill 10 of an enemy (check its Bestiary entry), then talk to the Gravekeeper and press **Shop**.
4. Change the unlock count or prices in Settings > Mod Configuration > Gravekeeper NPC.

## Development

```bash
dotnet run --project tests   # pure stock rules (unlocking, pricing, paging), no tModLoader needed
scripts/gate.sh              # format check, tests, and the full mod build when tModLoader is installed
```

The mod build needs a local tModLoader install (`TML_DIR` overrides the Steam path). CI runs the format check and tests, since tModLoader is not available on GitHub runners.

See [CONTRIBUTING](https://github.com/cjber/.github/blob/main/CONTRIBUTING.md) and [SECURITY](https://github.com/cjber/.github/blob/main/SECURITY.md). Licensed under [MIT](LICENSE).
