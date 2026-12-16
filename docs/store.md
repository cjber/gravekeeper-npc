# Gravekeeper NPC

The Gravekeeper is a town NPC who sells the loot of enemies you have slain. Kill enough of an enemy for its drops to appear on his shelves, then buy the rare one without farming for hours.

![Gravekeeper shop showing enemy drops with a buy price tooltip](https://raw.githubusercontent.com/cjber/gravekeeper-npc/main/docs/screenshots/shop.png)

The Gravekeeper's shop, showing enemy drops and a buy price tooltip.

## How it works

The Gravekeeper moves in after the Eye of Cthulhu is defeated, once a house is free.

Every item an enemy can drop goes on sale per enemy once your world's Bestiary counts enough kills of it, 10 by default. Drops that cannot happen in your world, such as Expert-only loot in a Classic world, stay hidden the same as in the Bestiary. When nothing is for sale yet, he names the enemy closest to going on sale and how many more kills it needs.

Prices start at the item's value with a floor of 5 silver, times a price multiplier (default 2). Drops rarer than 1 in 10 cost more, up to 6 times at the rarest, and the vanilla happiness discount or markup applies on top. You can turn the rarity markup off and change the minimum price in silver.

Boss loot is off by default. Turned on, a boss's drops go on sale after its first defeat.

A shop window holds 40 items. When the stock is larger, press **Next page** in the chat window. You can sort the stock by item id, cheapest first, most expensive first or rarest first.

Coins, hearts and mana stars, boss treasure bags, and drops shared by every enemy in a biome (souls, biome keys, event loot) are never sold.

![Gravekeeper chat window with Shop and Next page (2/3) buttons](https://raw.githubusercontent.com/cjber/gravekeeper-npc/main/docs/screenshots/chat.png)

Talking to the Gravekeeper, with the Shop and Next page buttons in the chat window.

## Config

Settings > Mod Configuration > Gravekeeper NPC (server-side in multiplayer):

| Option | Default | Range |
| --- | --- | --- |
| Kills before an enemy's loot is sold | 10 | 1 to 1000 (bosses need one defeat) |
| Price multiplier | 2 | 0.1 to 10 |
| Minimum price (silver) | 5 | 0 to 100 |
| Rare drops cost more | On | On or off |
| Sell boss loot | Off | On or off |
| Shop order | Item ID | Item ID, cheapest first, most expensive first, rarest first |

## Compatibility

Requires tModLoader for Terraria 1.4.4. Works in single player and multiplayer. Works with modded enemies: any NPC with a Bestiary entry and drop rules adds its loot.

Source, issues and changelog: https://github.com/cjber/gravekeeper-npc
