# Gravekeeper NPC

Tired of farming the same enemy for one rare drop? The **Gravekeeper** is a new town NPC who sells the loot of the enemies you have slain.

![Gravekeeper shop with a buy price tooltip](https://raw.githubusercontent.com/cjber/gravekeeper-npc/main/docs/screenshots/shop.png)

## How it works

- **Moves in** after the Eye of Cthulhu is defeated, once a house is free.
- **Stock grows as you fight.** Each enemy's drops go on sale once your world's Bestiary counts enough kills of it (10 by default). Drops that cannot happen in your world stay hidden, the same as in the Bestiary.
- **Rarer costs more.** Prices start at the item's value times a multiplier (default 2). Drops rarer than 1 in 10 cost more, up to 6 times at the rarest. Happiness discounts still apply.
- **Big stock, no problem.** When there are more than 40 items, press **Next page** in the chat window.
- **Fair by default.** Coins, hearts, mana stars, treasure bags and biome-wide drops (souls, biome keys, event loot) are never sold. Boss loot is off unless you turn it on.

![Gravekeeper chat window with Shop and Next page buttons](https://raw.githubusercontent.com/cjber/gravekeeper-npc/main/docs/screenshots/chat.png)

## Config

Settings > Mod Configuration > Gravekeeper NPC (server-side in multiplayer):

| Option | Default | Range |
| --- | --- | --- |
| Kills to unlock an enemy's loot | 10 | 1 to 1000 |
| Price multiplier | 2 | 0.1 to 10 |
| Sell boss loot | Off | On or off |

## Compatibility

Works with modded enemies: any NPC with a Bestiary entry and drop rules contributes its loot.

Source, issues and changelog: https://github.com/cjber/gravekeeper-npc
