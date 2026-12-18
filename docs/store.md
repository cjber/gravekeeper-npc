# Gravekeeper NPC

The Gravekeeper is a town NPC who sells the loot of enemies you have killed. Each enemy has its own count in your Bestiary; once that enemy's count reaches the threshold, its drops go on sale, so you can buy the rare one without farming for hours.

![The Gravekeeper standing beside a cottage at dusk with three graves and a wooden fence](https://raw.githubusercontent.com/cjber/gravekeeper-npc/main/docs/screenshots/lead-town.png)

The Gravekeeper settles in beside your town.

![Gravekeeper shop sorted rarest first with the buy price tooltip on a rare drop](https://raw.githubusercontent.com/cjber/gravekeeper-npc/main/docs/screenshots/shop.png)

The Gravekeeper's shop sorted rarest first, with the buy price shown for a rare drop.

## How it works

The Gravekeeper moves in after the Eye of Cthulhu is defeated, once a house is free.

Every enemy is counted on its own in the Bestiary. Normal enemies need 10 kills of that enemy by default. The threshold is per enemy, not a total across all enemies. Every item an enemy can drop goes on sale once that enemy's count reaches the threshold. Items that cannot drop in your world, such as Expert-only loot in a Classic world, stay hidden the same as in the Bestiary. If several enemies you have killed drop the same item, it appears once at the best drop rate among them.

When nothing is for sale yet, the Gravekeeper names the enemy closest to going on sale and how many more kills it needs.

![Empty shop chat naming the Demon Eye and the three kills left](https://raw.githubusercontent.com/cjber/gravekeeper-npc/main/docs/screenshots/progress.png)

Before any stock is ready, the chat window shows which enemy is closest to going on sale and the kills left.

## Prices and order

Prices start at the item's value, with a floor of 5 silver by default, multiplied by a price multiplier (2 by default). Drops rarer than 1 in 10 cost more, up to 6 times at the rarest, and the vanilla happiness discount or markup applies on top. You can turn the rare-drop markup off and change the minimum price in silver.

## Bosses

Boss loot is off by default. Turn it on and a boss's drops go on sale after you defeat it once, or after as many defeats as you set. In Expert and Master worlds the Gravekeeper sells what is inside the boss's treasure bag. Items only bosses drop can cost extra through a separate boss price multiplier. Modded bosses work the same way.

![Shop with boss loot turned on, holding drops from seven defeated bosses](https://raw.githubusercontent.com/cjber/gravekeeper-npc/main/docs/screenshots/boss.png)

The shop after defeating seven bosses with boss loot on, sorted most expensive first.

You can also give any enemy or boss its own kill count. Set it to 0 and the Gravekeeper never sells that enemy's drops; set a boss's count and it sells even with boss loot off.

A shop window holds 40 items. When the stock is larger, press **Next page** in the chat window. You can sort the stock by item id, cheapest first, most expensive first or rarest first.

Coins, hearts and mana stars, and drops shared by every enemy in a biome (souls, biome keys, event loot) are never sold.

![Talking to the Gravekeeper with Shop and Next page (2/2) buttons](https://raw.githubusercontent.com/cjber/gravekeeper-npc/main/docs/screenshots/chat.png)

Talking to the Gravekeeper, with the Shop and Next page buttons in the chat window.

![Gravekeeper NPC settings showing the unlocking and price options](https://raw.githubusercontent.com/cjber/gravekeeper-npc/main/docs/screenshots/config.png)

The Gravekeeper NPC settings: unlocking and prices.

## Settings

Settings > Mod Configuration > Gravekeeper NPC (server-side in multiplayer):

| Option | Default | Range |
| --- | --- | --- |
| Kills before an enemy's loot is sold | 10 | 1 to 1000 |
| Sell boss loot | Off | On or off |
| Defeats before a boss's loot is sold | 1 | 1 to 100 |
| Kills for specific enemies | Empty | Any enemy or boss, 0 never sells it |
| Share kills between players | Off | On or off |
| Price multiplier | 2 | 0.1 to 10 |
| Boss loot price multiplier | 1 | 0.1 to 10 |
| Minimum price (silver) | 5 | 0 to 100 |
| Rare drops cost more | On | On or off |
| Shop order | Item ID | Item ID, cheapest first, most expensive first, rarest first |

## Compatibility

Requires tModLoader for Terraria 1.4.4. Works in single player and multiplayer. In multiplayer the settings come from the server and each player's shop is built from their own Bestiary; turn on Share kills between players to count everyone's kills in the world for every shop (counted from when the mod is added). Works with modded enemies and bosses: the Gravekeeper reads their Bestiary entries and drop rules, including modded treasure bags.

Source, issues and changelog: https://github.com/cjber/gravekeeper-npc
