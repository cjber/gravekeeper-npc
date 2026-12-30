# Changelog

All notable changes to this project are documented here. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## [Unreleased]

## [1.5.0] - 2026-12-30

### Added

- Machine translations for French, German, Italian, Polish, Brazilian Portuguese, Russian, Simplified Chinese and Spanish.

## [1.4.0] - 2026-12-23

### Changed

- The shop reads the world's Bestiary, which is stored with the world and synced to every client, so the shop is shared by everyone in the world. Writ of Burial credit still counts only for its holder.
- The "Share kills between players" setting is removed, along with the separate world kill tally that only existed for it.

### Fixed

- Long setting tooltips wrap onto several lines instead of running off the screen.

## [1.3.1] - 2026-12-21

### Changed

- The Writ of Burial explains its 35-tile range and shows a message when no enemy qualifies.
- The player guide explains how shop adjustments affect the base price of 1 gold.

## [1.3.0] - 2026-12-18

### Added

- Writ of Burial, sold by the Gravekeeper for 1 gold: use it near an enemy to bind it, and the next 12 kills of that enemy each count three times towards its stock. The Gravekeeper's chat names the bound enemy.

### Changed

- A shop page holds 39 drops, with the Writ of Burial in the last slot of every page.

## [1.2.0] - 2026-12-17

### Added

- Boss loot has its own settings: defeats needed before a boss's loot is sold (default 1), and a price multiplier for items only bosses drop.
- Per-enemy kill counts: give any enemy or boss, modded ones included, its own kill count, or 0 to never sell it.
- Optional shared kills in multiplayer: every player's kills count toward every shop. Off by default.
- Modded enemies with no Bestiary entry are now counted.

### Changed

- The config screen is grouped under Unlocking, Prices and Shop.

### Fixed

- Bosses in Expert and Master worlds now sell their real loot, not just the treasure bag.
- Sorting by price uses the price you actually pay.

## [1.1.0] - 2026-12-17

### Added

- New config options: minimum price in silver, a switch for the rare-drop markup, and the order items appear in across shop pages.
- When the shop is empty, the Gravekeeper now names the enemy closest to going on sale and how many more kills it needs.

### Fixed

- Boss loot, when enabled, now goes on sale after the boss's first defeat instead of needing the full kill count.

### Changed

- README and store description rewritten for clarity.

## [1.0.0] - 2026-12-16

### Added

- The Gravekeeper town NPC, who moves in after the Eye of Cthulhu is defeated.
- A shop of enemy drops, available per enemy once the Bestiary counts enough kills of it, priced by value and rarity, with paging past 40 items.
- Server-side config for the kill count, price multiplier and boss loot.
