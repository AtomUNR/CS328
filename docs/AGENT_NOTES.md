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
- Changed: New "Tower Roof" level, built the First Level way (one painted background image, collisions and objects on top),
  from the user's sketch, then restyled: a round castle-tower roof in 2.5D with small drifting clouds, and the dragon (a 2D placeholder image built from the BOSS prefab, walked up to like the wizard) at the top; and a ring of battlements (stone guards) all
  round, a red royal carpet, blue torches, distant castle spires and clouds. It is NOT room/tile based and does not use Tower Climb.
  - `Tools/Tiles/generate_roof_art.py` paints `Assets/Art/Levels/TowerRoof.png`, writes the collision layout
    `TowerRoof_layout.txt` (sizes/positions in world units) and the crown dais `Assets/Art/Levels/TowerRoof/crown_pedestal.png`.
  - `Assets/Scripts/Editor/TowerRoofBuilder.cs` (menu: Tools > Battle Tower > Rebuild Tower Roof scene) copies `First Level.unity`
    to `Assets/Scenes/Tower Roof.unity`, removes the old maps/enemies/traps, adds the picture, one collider that keeps the player inside the circular floor, inside the
    battlements, the arrival portal, the crown dais, and an empty `DragonRestPoint`, and points the CameraFollow at it.
  - `Portal.cs` / `PortalOnDefeat.cs` (new): a blue swirl portal that loads a scene. The wizard's defeat opens one.
  - `BattleManager.FinishVictory`: a monster with a `BossBarrier` (the wizard) opens a portal to "Tower Roof" instead of showing
    the congratulations screen. Only a monster with `LevelBoss` shows it now (the dragon).
- Not touched: `First Level.unity`, Tower Climb and every other scene or prefab. The portal works in First Level without a scene edit.
- To change the roof: edit the layout tables at the top of `generate_roof_art.py`, run it, then rebuild the scene.
- The dragon is a placeholder picture (`Assets/Art/Levels/TowerRoof/dragon.png`, overwrite it with real art). It uses the wizard's attacks until it gets its own.
  The Tower Climb wizard has no `BossBarrier`, so it opens no portal yet (add `PortalOnDefeat` to it if wanted).
  The crown does nothing yet. Not tested in Unity: run the menu item, then check the roof in Play Mode.
- Heads-up: running the builder adds "Tower Roof" to `ProjectSettings/EditorBuildSettings.asset` (a file Codex also has modified),
  and it reads `First Level.unity` (Codex is editing it): rebuild after Codex's changes are merged if the roof should match.

## 2026-12-09 - Claude Code - claude/tower-summit
- Changed: Tower Roof now has the real dragon boss (Skyfall + Ring of Flame attacks, fire animation) plus new content:
  - Enemies (dodge mechanics): Gale Acolyte (wind pushes your essence), Echo Acolyte (your own path replays as attackers), Frost Acolyte (ice slows you).
    Attack patterns in `Assets/Scripts/Enemies/AttackPatterns/`; data in `Assets/Data/Enemies/Summit/`.
  - Hazards (`Assets/Scripts/Hazards/`): Gust Vent (shove), Storm Rod (strikes where you were), Gravity Well (pull).
  - Power-up: Ember Ward (`World/EmberWardPickup.cs`, `World/HitShield.cs`) blocks the next 2 hits in battle and from hazards.
  - `DodgePhaseController` gained `MoveSpeedScale`, `PushEssence` and a HitShield check.
- Tools: `Tools/Tiles/generate_summit_art.py` makes the new sprites; menu `Tools > Battle Tower > Summit > Create attacks and import art`;
  `Rebuild Tower Roof scene` now also places everything (`SummitPopulator.cs`).
- Tested in Play Mode: hazards, Ember Ward, and all three acolyte attacks plus dragon Skyfall start, run and damage correctly (driven by script, player standing still). Frost slow was not directly observed. Echo damage lowered 4 to 3 after a standing-still player died in about 4s.
- Heads-up: roof backgrounds use the default lit sprite material (the legacy unlit one hid the floor). Player movement component is `CharacterMovement`.

- Tower Roof layout (SummitPopulator): the Ember Ward sits by the arrival portal, then three symmetric gates up the carpet:
  wind (two short Gust Vents below the dais blowing across the carpet in turns, lanes ending before the dais), pull (two Gravity Wells at its edges), lightning (two Storm Rods by the dragon).
  Acolytes stand on the outer rim as optional fights. Edit the positions in `SummitPopulator.Populate`, then run "Rebuild Tower Roof scene".
- Roof falls (replaces the earlier "well drops you" idea): the Gust Vent pads (the chevron squares) are now holes. Walk AROUND them:
  step on one and you spiral down the tower into the wizard's room in First Level (`GustVent.OnPad`, `HazardFx.FallToWizardRoom`).
  `World/RoofProgress.cs` notices the fall when First Level loads: the wizard stays gone, his portal is already open, the camera
  switches to the tower interior and the player lands in front of the portal. Walk into it to return to the roof's arrival portal and climb again.
  Gravity Well is back to: pulls you in, 2 damage a second at the core, no range ring.
- Fixed `Portal.Spawn`: the trigger collider was only added when a destination existed at Awake, so spawned portals (including the wizard's real
  one) never worked. The collider is now always added; a portal with no destination still ignores the player.
- Heads-up: falling reloads First Level, so player HP/stats reset like any other scene load.

- Roof hazards removed (Gust Vents, Gravity Wells, Storm Rods): `SummitPopulator` no longer places them; the hazard scripts and `RoofProgress` stay in the project, unused. Level Select: Floor 2 now loads Tower Roof (Tower Climb is no longer reachable from the menu); the Floor 3 button and its editor script were removed.
- Tower Roof: the dragon is sealed until all three acolytes are defeated (`World/DragonSeal.cs`, wired in `TowerRoofBuilder.SealDragon`). While sealed, Z does nothing near the dragon and a "DEFEAT ALL ENEMIES n/3" counter shows in front of it.
- Roof attacks made harder (numbers only, in the pattern prefabs under `Assets/Prefabs/Attacks` and the attack assets under `Assets/Data/Enemies/Summit|Dragon`): acolyte hits 3->4 damage, dragon hits 8->10; wind/echo/frost patterns spawn more, faster and with less warning; Skyfall has 4 fireballs and tracks more; Flame Ring is faster with a narrower gap. The gap and tracking were only nudged so every attack stays dodgeable. If something feels unfair, ease these numbers first.
- Ember Ward pickup removed from the Tower Roof (`SummitPopulator` no longer places it). The `EmberWardPickup`/`HitShield` scripts and art stay in the project, unused.
- Rebuilding the roof no longer resets the attack tuning: `SummitPopulator`/`DragonAttackSetup` keep existing attack pattern prefabs and now create attacks with the harder damage (acolytes 4, dragon 10). Before this, "Rebuild Tower Roof scene" regenerated the prefabs with the old defaults.
- Echo Acolyte (purple) attack reworked: now 16s (was 10s). Besides the chasing echoes (up to 3) it runs a PATH PUZZLE every ~5s: two walls of violet orbs sweep in from the right, each with three openings. Only the glowing opening is real; the other two fill with ghost orbs that fade in and turn solid as the wall nears. Touching a wall or solid ghost is a heavy hit (2x the attack's damage = 8, via `DodgePhaseController.TryTakeHit(multiplier)`). Tested with a bot: following the glow took 0 damage over the full attack, ignoring it took heavy hits. Tuning lives in `Assets/Prefabs/Attacks/EchoTrailPattern.prefab` (puzzleEvery, wallCrossTime, openingFraction, heavyMultiplier, maxEchoes).
- Testing tip: the editor's game loop freezes between tool calls. A throwaway MonoBehaviour that calls `EditorApplication.QueuePlayerLoopUpdate()` in Update keeps it ticking (the throwaway bot is not in the repo).
- Gale Acolyte (teal) attack reworked: now 22s (was 9s), two cycles of WIND PHASE (5.2s) then CYCLONE (0.9s warning + 5s active). Wind phase = the old crosswind (shoves the essence sideways, blades ride the wind) plus aimed FAN volleys every 2.4s (5 blades spread across 55 degrees, aimed at where you are). Cyclone = always opens in the exact middle of the arena and drags the essence in with a pull faster than the essence can run (650/s, easing off inside 140px so there is a small pocket to sidestep in; you cannot run away). The eye in the middle is harmless; the danger is debris spiralling in through it (a new piece every 0.28s). Pull animation: contracting rings plus wind streaks spiralling into the eye. Wind direction flips after each cyclone. Bot-tested by stepping frames (`EditorApplication.Step`, see testing tips): a bot sprinting away is dragged to the middle in ~2s. Tuning is in `Assets/Prefabs/Attacks/GaleCrosswindPattern.prefab` (fanInterval, fanBlades, pullSpeed, holdRadius, cycloneActive, debris*); `SummitPopulator` generates the attack at 22s.
- Testing tip 2: if the editor is unfocused the game loop sticks on frame 1. Pause (`EditorApplication.isPaused = true`) and call `EditorApplication.Step()` in a loop from a RunCommand instead (0.02s per step; don't also call `QueuePlayerLoopUpdate`, it recurses).
- Frost Acolyte (blue) now has FOUR attacks that it cycles through (`Monster.attacks`, in this order), each with a finale in its last seconds:
  1. Frostfield (20s, `FrostfieldPattern`): slow pools that creep outward (poolGrowth) so safe floor shrinks; icicles are marked with a stripe plus a landing ring and shatter into a ring of shards when they land (an icicle landing in a pool shatters the pool too, bigger burst). Finale = faster icicles.
  2. Deep Freeze (18s, `DeepFreezePattern`): the whole arena slows you (0.42x) except 3 moving warm spots (next positions show as rings 1.5s ahead); icicles fall on your column; warm spots shrink in the finale.
  3. Whiteout (18s, `WhiteoutPattern`): snow thickens; walls of ice sweep across with a single gap (touching one outside the gap is a heavy hit, 2x); a slow pool freezes in front of each gap; finale = faster, closer walls.
  4. Ice Spikes (16s, `IceSpikesPattern`): 5 horizontal lanes, 3 marked (flashing) then spikes erupt in them; a slow pool appears in a safe lane; finale marks 4 of 5 lanes.
  Attack data is `Assets/Data/Enemies/Summit/{FrostfieldAttack,DeepFreezeAttack,WhiteoutAttack,IceSpikesAttack}.asset`, prefabs `Assets/Prefabs/Attacks/*Pattern.prefab`. The Tower Roof scene's Frost Acolyte was given the 4-attack array directly (not via a full rebuild); `SummitPopulator` also generates it. Bot-tested by stepping frames: dodging bots take 0 hits in Whiteout/Ice Spikes and ~1 in Deep Freeze; standing still kills in a few hits. Also: Gale cyclone rings now use `HazardFx.ThinRing` (the old ring sprite was orange).
- Dragon (boss) now cycles THREE attacks, all 10 damage per hit (2 hits kill the 20 HP player), each with a finale:
  1. Skyfall (18s): same tracking blast rings, but every blast leaves burning ground (scorch, ~4s, up to 9 at once) that hurts; the last 4s are more, faster volleys (`DragonSkyfallPattern`: scorch*, finale*).
  2. Ring of Flame (18s): same closing ring with a turning gap; in the last 4s every ring is chased by a second ring ~1.15s later whose gap is ~85 degrees round the other way (`DragonFlameRingPattern`: finale*, chase*).
  3. Triple Breath (16s, NEW `DragonBreathPattern`, asset `DragonBreath.asset`): the three heads breathe beams. Thin lines track you for half the warning, lock red, then blaze (0.55s). Beams are aimed `aimOffset` (125) apart measured ACROSS the beams (relative to the line from the middle head to you), so the corridor between them is always wide enough; the finale fires 5 beams. Bot-tested: a bot that moves to a spot >=70px from every beam took 0-1 hits from any start position; standing still dies at the first blaze.
  The Tower Roof scene's Dragon was given the 3-attack array directly; `DragonAttackSetup` / `TowerRoofBuilder` generate it too (generators keep existing prefabs).
- Mana Potion (`Assets/Data/Items/(ITEM) Mana Potion.asset`, art `Assets/Art/Items/ManaPotion.png`): an ordinary inventory item with effect RestoreMP, restores 10 MP (the player has 20 MP max). It is used from the battle Item menu (BattleManager already handled RestoreMP) and from the exploration inventory (C key; `ExplorationInventoryMenu` now handles RestoreMP and shows MP). It is NOT a world pickup. Starting bags in First Level, Tower Climb and Tower Roof each got 2. `SummitPopulator.Setup()` creates/refreshes the asset. To sell it, add a row to the Shop Catalog.
- Level scaling: `Player` now grows with its level. The scene's attack / max HP / max MP are the LEVEL 1 values; each level after the first adds `attackPerLevel` 1, `maxHPPerLevel` 4, `maxMPPerLevel` 3 (Player inspector, "Gained each level"). `Player.AttackDamage` includes the bonus (all battle damage uses it). On level-up the amount gained is also added to current HP/MP (`CharacterStats.SetMaxValues`) and a "LEVEL UP!" popup shows in the world. XP per level is still level x xpPerLevel (50). Monsters do not scale.

## Enemy balance: BOSS/Dragon HP 50, enemy damage halved
- BOSS prefab, Tower Climb dragon and Tower Roof dragon now have 50 max HP (Tower Climb dragon had two CharacterStats components; both set).
- Every `EnemyAttackData` `damagePerHit` was halved (rounded up so none hit 0): 10->5, 5->3, 4->2, 3->2, 2->1. Editor generators (DragonAttackSetup, SummitPopulator, FlamethrowerBuildCheck) updated to match so re-running them doesn't undo it.

## Battle sprite scale
- `Monster.battleScale` (default 1) scales the enemy image on the battle screen; `BattleHudController.BeginBattle` applies it about the centre and lifts the image so its bottom edge stays put. Tower Roof hydra dragon = 2.8 (largest that fits above the dialogue box).

## 2026-12-11 - Codex - codex/guardian-cannons
- Codex is the only agent driving Unity for First Level cannon and speed-pad placement.
- Installed three equally spaced cannon crossings on the exterior path before the Tower Guardian. Each pair alternates sides and warns before firing. A boost pad and a slow pad sit between crossings.
- Verified First Level loads in Play Mode and the entrance cannons and boost pad render. Unity Console showed zero errors. Full traversal, hit timing, and speed-pad balance still need a playtest.
- Cannon and pad visual pass: cast-iron barrel on a wooden carriage with a facing-specific warning fuse. Boost chevrons point up and slow chevrons point down. Codex is the only agent driving Unity for this check.
- Visual check: cannon sprites and boost chevrons rendered in First Level Play Mode with zero Console errors. Slow chevron orientation checked in code.
- Codex is the only agent driving Unity for the cannon scale and stagger check. Cannons are 55% larger and fire on offset lanes. Pad art and trigger footprints are 25% larger.
- Unity Play Mode confirmed the enlarged entrance art and a shot passing below the opposite cannon. Zero Console errors. Full traversal and the slow-pad visuals were not checked in this pass.
- Codex is the only agent driving Unity for the Floor 2 lightning placement and checks.
- Installed random lightning on the upper Tower Roof, with ice-blue pixel warning rings and branched bolts. Each strike checks the player capsule at its impact point once for 2 damage. The roof builder also places it. Verified random warning locations in Play Mode and zero Console errors. Direct-hit damage was reviewed in code but not observed in the play check.
- Codex is the only agent driving Unity for the warning-art check. The strike tell uses a thicker orange/gold ring and marks the exact impact point. Bolt and hit timing remain as before.
- Verified the brighter ring and center dot in Tower Roof Play Mode. Unity Console showed zero errors.
- Codex is the only agent driving Unity for cannon hit verification. Cannonballs sweep their visible radius against the player capsule, disappear on contact, and play a short impact ring.
- Codex is the only agent checking Unity for the Guardian spear fix. One spear per wave now locks onto the essence X at warning time. Narrow arenas still get one aimed spear, and warning edge art lines up with its tint.
- Unity recompiled with zero Console errors. Guardian battle hit and dodge behavior still needs a full Play Mode check.
- Codex is the only agent driving Unity for the Flame Stream attack check.
- First Level Flamethrower now uses Flame Stream: two warned, fixed-aim streams with the original character, flame sprites and audio. The Unity Play Mode check passed standing-still damage, sidestep avoidance, locked aim, audio cutoff, completion and cancellation. The check runs against existing scene assets.
- Codex is the only agent driving Unity for the full-width Flame Stream sweep check.
- Flame Stream now sweeps all the way left to right and back, with a one-second extinguished window at the midpoint of each three-second pass. Unity Play Mode confirmed both directions, stationary damage, a safe crossing during the break, audio cutoff and encounter completion.
- Codex is the only agent driving Unity for the arrow check. Centered warning arrows point along the sweep. During the break, centered arrows point toward the side the flame has passed.
- Unity Play Mode verified centered arrows point in the correct direction for both passes and the return crossing window.
- Follow-up: the midpoint cue now keeps the direction the fire will move when it resumes. During return passes, the centered warnings and pause arrows both point left.
- Re-ran the Play Mode check and verified that the return warning and midpoint cue both point left.
