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
