# Gravekeeper NPC

The Gravekeeper is a town NPC who sells the loot of enemies you have killed. Each enemy has its own count in your Bestiary; once that enemy's count reaches the threshold, its drops go on sale, so you can buy the rare one without farming for hours.

![Gravekeeper shop sorted rarest first with the buy price tooltip on a rare drop](https://raw.githubusercontent.com/cjber/gravekeeper-npc/main/docs/screenshots/shop.png)

The Gravekeeper's shop sorted rarest first, with the buy price shown for a rare drop.

## How it works

The Gravekeeper moves in after the Eye of Cthulhu is defeated, once a house is free.

Every enemy is counted on its own in the Bestiary. Normal enemies need 10 kills of that enemy by default; bosses need one defeat when boss loot is turned on. The threshold is per enemy, not a total across all enemies. Every item an enemy can drop goes on sale once that enemy's count reaches the threshold. Items that cannot drop in your world, such as Expert-only loot in a Classic world, stay hidden the same as in the Bestiary. If several enemies you have killed drop the same item, it appears once at the best drop rate among them.

When nothing is for sale yet, the Gravekeeper names the enemy closest to going on sale and how many more kills it needs.

![Empty shop chat naming the Demon Eye and the three kills left](https://raw.githubusercontent.com/cjber/gravekeeper-npc/main/docs/screenshots/progress.png)

Before any stock is ready, the chat window shows which enemy is closest to going on sale and the kills left.

## Prices and order

Prices start at the item's value, with a floor of 5 silver by default, multiplied by a price multiplier (2 by default). Drops rarer than 1 in 10 cost more, up to 6 times at the rarest, and the vanilla happiness discount or markup applies on top. You can turn the rare-drop markup off and change the minimum price in silver.

Boss loot is off by default. Turned on, a boss's drops go on sale after its first defeat.

A shop window holds 40 items. When the stock is larger, press **Next page** in the chat window. You can sort the stock by item id, cheapest first, most expensive first or rarest first.

Coins, hearts and mana stars, boss treasure bags, and drops shared by every enemy in a biome (souls, biome keys, event loot) are never sold.

![Talking to the Gravekeeper with Shop and Next page (2/2) buttons](https://raw.githubusercontent.com/cjber/gravekeeper-npc/main/docs/screenshots/chat.png)

Talking to the Gravekeeper, with the Shop and Next page buttons in the chat window.

![Gravekeeper NPC settings with Shop order set to Rarest first](https://raw.githubusercontent.com/cjber/gravekeeper-npc/main/docs/screenshots/config.png)

The Gravekeeper NPC settings, with Shop order set to Rarest first.

## Settings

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

Requires tModLoader for Terraria 1.4.4. Works in single player and multiplayer. In multiplayer the settings come from the server and each player sees stock built from their own Bestiary. Works with modded enemies: any NPC with a Bestiary entry and drop rules adds its loot.

Source, issues and changelog: https://github.com/cjber/gravekeeper-npc
