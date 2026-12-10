# Agent handoff log

Newest entry at the bottom. Format: `date - agent - branch`, then changed / unfinished / heads-up.

## 2026-11-30 - Claude Code - TestMain
- Changed: Added the Tower Climb level and hooked it to the "Floor 2" button in Level Select (commit 12ef20a).
  Changed `FlamethrowerBuildCheck.cs` to save screenshots to `Temp/` instead of a hardcoded path on another machine.
- Unfinished: The flamethrower self-test has not been re-run since that fix (Unity MCP disconnected).
  To run it, open First Level and press Play, then read `Temp/FlamethrowerCheck.txt`.
- Heads-up: `FlamethrowerBuildCheck.cs` is `[InitializeOnLoad]` and rewrites `First Level.unity` and the flamethrower
  prefabs on load. That is the likely source of the uncommitted changes to those files. It is now menu-only (Tools > Battle Tower > Flamethrower) and no longer auto-runs.
  Uncommitted Unity noise is left alone: font assets, URP settings, ProjectSettings.asset.

## 2026-11-30 - Claude Code - claude/enemy-stats-button
- Changed: The battle "Stats" command now shows the enemy (name, HP, damage per hit) instead of the player.
  Edits: `BattleManager.cs` (Stats case) and `Monster.cs` (new `DamagePerHitText`). No scenes or prefabs touched.
- Tested: Runtime scripts compile with Unity's C# compiler outside the Editor. Not tested in Play Mode.
- Heads-up: `Monster.attackDamage` is not what hurts the player; damage comes from `EnemyAttackData.damagePerHit`.

## 2026-12-09 - Claude Code - claude/tower-roof
- Changed: New "Tower Roof" level, built from the user's sketch (battlemented back wall, ragged cliff edge on the right,
  clouds, a crown on a dais, an arrival portal, and a `DragonRestPoint` marker where the dragon's feet go).
  - `Assets/Scripts/Editor/TowerRoofBuilder.cs` builds `Assets/Scenes/Tower Roof.unity` (menu: Tools > Battle Tower > Rebuild Tower Roof scene).
    It copies Tower Climb, so Tower Climb must exist first (the builder makes it if missing).
  - `Portal.cs` / `PortalOnDefeat.cs` (new): a blue swirl portal that loads a scene. The wizard's defeat now opens one.
  - `BattleManager.FinishVictory`: a monster with a `BossBarrier` (the wizard) opens a portal to "Tower Roof" instead of showing
    the congratulations screen. Only a monster with `LevelBoss` shows it now (the dragon).
  - `Room.voidColor` + `RoomCamera`: sky colour around the room (black everywhere else).
  - `Tools/Tiles/generate_roof_art.py` makes `Assets/Art/Tiles/roof/*.png` (clouds, crown dais).
  - `TowerClimbBuilder`: `RemoveOldLevel` and `NewTilemap` are now `internal` so the roof builder can reuse them.
- Not touched: `First Level.unity` and every other scene or prefab. The portal works in First Level without a scene edit.
- Unfinished: the dragon is not placed on the roof. Add it at `DragonRestPoint` with a `LevelBoss` component.
  The Tower Climb wizard has no `BossBarrier`, so it opens no portal yet (add `PortalOnDefeat` to it if wanted).
  The crown does nothing yet. Not tested in Unity: run the menu item, then check the roof in Play Mode.
- Heads-up: running the builder adds "Tower Roof" to `ProjectSettings/EditorBuildSettings.asset` (a file Codex also has modified).
