# Codex setup

Open the repository root in Codex. These tools run locally, outside Unity.

- **Search** — Codex starts [codebase-context 2.2.0](https://www.npmjs.com/package/codebase-context/v/2.2.0) via `npx`. The [scan exclusions](codebase-context.json) skip generated Unity folders. The first run downloads the embedding model and builds `.codebase-context/`. Use `rg` while it indexes.
- **Command summaries** — On Windows x64, run `.\.codex\Install-Rtk.ps1` once per checkout. It downloads [RTK OSS 1.3.0](https://github.com/rtk-ai/rtk/releases/tag/v1.3.0), verifies the archive SHA-256 and extracts the binary and license into `.codex/bin/`. No PATH change is needed.
- **Optional automation** — Review the [configuration](config.toml) and [hook](rtk-hook.cjs). In a new session, use **Settings → Hooks** or CLI `/hooks` to [trust or disable the hook](https://learn.chatgpt.com/docs/hooks). It handles standalone PowerShell commands for Git status, history and diffs. Direct RTK calls work without hook approval.

Run from the root with Git, Node.js and PowerShell installed.

```powershell
.\.codex\bin\rtk.exe git diff -- Assets/Vysota/Scripts/Gameplay
git --no-pager diff -- Assets/Vysota/Scripts/Gameplay
.\.codex\bin\rtk.exe log Logs/Editor.log
rg -n 'error (CS|UAL)\d+|Exception:|BuildFailedException' Logs/Editor.log
.\.codex\bin\rtk.exe gain -p
```

Check raw output before drawing conclusions. RTK can truncate diffs and flag Unity's `LogAssemblyErrors` timing as an error. `gain -p` estimates command output savings only.
