# Our Winter Game | Unity 6000.7.0f1

Trace the closest feature and tests through input, validation, feedback, saves and guest snapshots. Extend existing systems. Explain the gap before adding one. Keep tuning in `Assets/Vysota/Configuration` and define defaults for old saves.

Use scoped `rg` for symbols or `search_codebase` (compact, limit 3) for concepts. If [RTK](.codex/README.md) is installed, use `.\.codex\bin\rtk.exe` for large diffs and logs. Verify against source, raw logs or `git --no-pager diff`.

## Gameplay (`Assets/Vysota/Scripts`)

- Keep C# and assembly assets under `Scripts`. Put network code in `Networking`, Editor tools in `Editor` and checks in `Tests`. Keep prefabs in `Assets/Vysota/UI` or alongside their art outside Scripts.
- Keep each mechanic in `Gameplay/<feature>`. Rules inherit Vysota.Simulation. Use the existing .asmref pattern for Controls (Vysota.Application), Visuals (Vysota.World) and UI (Vysota.UI). Preserve GUIDs when moving files.
- Keep shared screens in `UI` and game-wide state and command dispatch in `Core`. Keep all parts of a partial class in the same assembly.
- In `Core/Commands/Husbandry.cs`, use `FarmCommands.Evaluate` for hints and availability, `Apply` for execution. Previews and rejected commands must never mutate state.
- Give sites stable IDs via `NextId`. Preserve planting coordinates. Use `WorldQuery.Snap` for grid buildings. Check overlap and island ownership.
- Keep items in `Worker.Pack`. See `Gameplay/Inventory/Items/` and `Gameplay/Inventory/PackGrid.cs`. Test ownership, reconnects with new IDs and layout migration. For trades and recipes, test balances, refunds and competing commands.
- Preserve `Farm.Tick` substeps. Share trajectory math across warnings, hits and rendering. Test long frames.
- Reuse `Session` and its injected `ITransport`. Keep effects local. Late joiners must recover shared state from a snapshot alone.
- Preserve `Wire` field order. Never reuse IDs, field names or enum values. Format changes require protocol and save version bumps, compatible readers, migration and backups.
- Show simulation data via typed views and presenters. Reuse models, materials and pooled effects in `FarmArt` and `FarmLevel`. Follow [FBX export](Docs/ArtPipeline.md) for `WorkerRig`, `HandRig` and `WaterTank`. Run `FieldModelChecks` after replacements.

## Verification

- Register tests in `Assets/Vysota/Scripts/Tests/Network/NetworkChecks.cs`. Run `Vysota.NetworkChecks.Run` using temporary files or save copies. Test shared state on host, guest, late join and reload.
- For visible changes, build with `Vysota.BuildVysota.Review`. Test actions, cancellation, hints, animation, reuse and cleanup in the client. Isolate QA scenarios in separate `VYSOTA_QA` files.
- Release with `Vysota.BuildVysota.Windows`. Update `Docs/Играть.txt` and `Docs/Verification.md`. Separate observed results from estimates.

Keep [architecture](Docs/Architecture.md), [dependencies](Docs/Dependencies.md) and package files in sync. Ship required licenses.
