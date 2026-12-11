# Agent instructions (Codex, Claude Code, any other agent)

This is the single source of truth. `CLAUDE.md` just points here.

## Project
Unity 2D (URP) turn-based battle game, "Battle Tower". Scenes: Main Menu, Level Select, First Level, Tower Climb.
Scripts live in `Assets/Scripts/` (Battle, Rooms, Shop, World, Hazards, UI, Audio, Editor).

## Before you start
1. Read `docs/AGENT_NOTES.md` (handoff log from the other agent) and run `git status`.
2. Work on your own branch (e.g. `codex/<topic>` or `claude/<topic>`), ideally in your own git worktree.
   Do not edit the same files as the other agent at the same time.

## Rules
- Only one agent may drive the Unity Editor at a time (Unity MCP, Play mode, builders). Say so in the notes before you start.
- Never hand-edit `.unity`, `.prefab` or `.meta` files. Use the Editor scripts in `Assets/Scripts/Editor/`
  (e.g. Tools > Battle Tower > Rebuild Tower Climb scene) or the Unity Editor itself.
- Never hardcode machine-specific paths (e.g. `C:/Users/<name>/...`). Use project-relative paths such as `Temp/`.
- Editor scripts must not auto-run and modify scenes/assets on load. Make them a `[MenuItem]`.
- Do not commit Unity-regenerated noise unless you changed it on purpose: font SDF assets,
  `Assets/Settings/UniversalRP*.asset`, `ProjectSettings/ProjectSettings.asset`, TMP `LiberationSans SDF.asset`.
  Stage files explicitly; avoid `git add -A`.
- Check the Unity console for errors after script changes. Compile errors block everything.
- Commit small and often, with a clear message. Do not push or force-push unless the user asks.

## When you finish
Append an entry to `docs/AGENT_NOTES.md`: what you changed, what is unfinished, anything the other agent should know.
