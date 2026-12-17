# Changelog

All notable changes to this project are documented here. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## [Unreleased]

### Added

- Boss loot has its own settings: defeats needed before a boss's loot is sold (default 1) and a price multiplier for items only bosses drop.
- Kills for specific enemies: give any enemy or boss, modded ones included, its own kill count, or 0 to never sell it. A listed boss sells even when boss loot is off.
- Share kills between players: in multiplayer, every player's kills in the world count toward every shop. Off by default.
- Modded enemies with no Bestiary entry are counted by a tally the world keeps.
- A new screenshot of the shop with boss loot on.

### Fixed

- Bosses in Expert and Master worlds now sell their real loot. Before, only the treasure bag was listed, so their stock was empty.
- Sorting by cheapest or most expensive now uses the price you pay, including the price multiplier, minimum price and rarity markup.

### Changed

- Redrew the Gravekeeper sprite sheet, head icon and mod icons as hand-placed pixel art in a fixed palette.
- Replaced the documentation images with real in-game captures from a staged cottage graveyard, and added the capture script and test-only helper that rebuild them on Xvfb.
- Rewrote the README and store description around the per-enemy Bestiary kill threshold, the settings and how to use the shop.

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
