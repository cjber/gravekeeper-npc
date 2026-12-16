# AGENTS.md

tModLoader (Terraria) mod. Mod sources live in `GravekeeperNPC/`; the stock rules in
`GravekeeperNPC/Common/LootCatalog.cs` have no Terraria types so `tests/` runs without tModLoader.

## Commands

- Setup: .NET 8 SDK; tModLoader installed through Steam for the mod build (`TML_DIR` overrides its path).
- Gate: `scripts/gate.sh` (whitespace format check, `dotnet run --project tests`, mod build and package to `dist/`).
- Tests only: `dotnet run --project tests`.
- Release: none yet; the packaged mod is `dist/gravekeeper-npc.tmod`.

## Conventions

- Keep Terraria-free rules (unlocking, merging, pricing, paging) in `Common/LootCatalog.cs` and test them in `tests/Program.cs`.
- `Common/GravekeeperStock.cs` reads Bestiary kill counts and drop rules; the shop is filled in `Gravekeeper.ModifyActiveShop`.
- User-facing text lives in `GravekeeperNPC/Localization/*.hjson`.
- The mod build writes to the repo-local `.tml-save/`, never to your own tModLoader data.

## Standards

- `repo-standards`

## Waivers

- RS-14: no tagged releases yet; the mod ships through the tModLoader Mod Browser.
