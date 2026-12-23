# AGENTS.md

tModLoader (Terraria) mod. The Gravekeeper is a town NPC who sells the drops of enemies you have killed, ready per enemy once the Bestiary counts enough kills. Mod sources live in `GravekeeperNPC/`; the Terraria-free rules in `GravekeeperNPC/Common/LootCatalog.cs` have no Terraria types so `tests/` runs without tModLoader.

## Commands

- Setup: .NET 8 SDK and tModLoader 1.4.4 (`TML_DIR` overrides the Steam path).
- Gate: `scripts/gate.sh` (whitespace format check, `dotnet run --project tests`, mod build into `.tml-save/`, package to `dist/gravekeeper-npc.tmod`). Fails when tModLoader is missing.
- Tests only: `dotnet run --project tests`.
- Load smoke: `scripts/smoke.sh` after the gate (headless server on a small world, running the `GRAVEKEEPER_NPC_TEST=1` checks in `GravekeeperTestSystem`).
- Screenshots: `scripts/capture.sh` (needs a prior gate; run under `flock` on a shared machine). It builds the test-only helper in `capture/GravekeeperNPCCapture/`, runs a real client on its own Xvfb with a repo-local save and muted audio, and writes `docs/screenshots/`. Never ship the helper.
- Art: `scripts/draw_sprites.py` and `scripts/draw_icon.py` hold every sprite, head icon and mod icon as pixel grids; edit a grid, rerun, and view the PNGs upscaled.
- Release: push a signed `vX.Y.Z` tag on `main` matching `GravekeeperNPC/build.txt`; `release.yml` builds with the pinned tModLoader and attaches the `.tmod` and CHANGELOG notes to the GitHub release. Publish to the Steam Workshop from tModLoader's Mod Sources menu.

## Conventions

- Keep Terraria-free rules (unlocking, merging, pricing, sorting, paging and unlock hints) in `Common/LootCatalog.cs` and test them in `tests/Program.cs`.
- `Common/GravekeeperStock.cs` reads the world's Bestiary kill counts, which are stored with the world and synced to every client, so the shop is shared by everyone in the world, and reads drop rules; the shop is filled in `Gravekeeper.ModifyActiveShop`.
- User-facing text lives in `GravekeeperNPC/Localization/*.hjson`; keys in `en-US_Mods.GravekeeperNPC.hjson` start at `NPCs:` and `Configs:` because the file name supplies `Mods.GravekeeperNPC`.
- The mod build writes to the repo-local `.tml-save/`, never to your own tModLoader data.
- `ModifyActiveShop` runs on the local client only. It reads the world's Bestiary and the talking player's own Writ of Burial credit, so the shop is shared by everyone in the world.
- The capture helper in `capture/` is test-only and must stay out of the mod package. The capture script stages its cottage graveyard in a fresh fixed-seed world.

## Standards

- `repo-standards`
- `game-mod`
- `terraria-mod`

## Waivers

None.
