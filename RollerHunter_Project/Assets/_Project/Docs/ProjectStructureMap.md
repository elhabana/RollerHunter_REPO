# Project Structure Map

Purpose: keep a compact working map of RollerHunter so future changes can start from the current project shape instead of rediscovering it each time.

## Baseline

- Unity version: `6000.2.10f1`.
- Main packages: URP, Input System, UGUI, AI Navigation, Timeline, Unity Test Framework.
- Build scenes: `Assets/_Project/Scenes/MainMenu.unity` and `Assets/_Project/Scenes/Gameplay.unity`.
- Project-owned code lives under `Assets/_Project/Scripts`.
- Main assets live under `Assets/_Project/Prefabs`, `Assets/_Project/Resources`, `Assets/_Project/Scenes`, `Assets/_Project/Art`, and `Assets/_Project/Audio`.
- Last known C# check: `dotnet build Assembly-CSharp.csproj` completed with 0 errors and 0 warnings.

## Core Systems

### Gameplay and waves

- `WaveSpawner` is the gameplay orchestrator for infinite waves.
- Keep wave execution, target selection, formation logic, progression, startup warmup, and enemy roster behavior in the existing coordinator classes.
- For wave changes, start at `WaveSpawner` and the wave coordinators before touching enemy behavior directly.

### Player

- `PlayerMovement` owns skating-style movement, ground/path checks, jumping, impulses, and aim-driven rotation overrides.
- `WeaponShooter` owns shooting, auto-aim, shot feedback events, target damage, recoil, and nearby enemy alerting.
- `PlayerCombat` owns combat input and crosshair UI state.
- `CameraController` owns follow, mouse capture, camera collision, auto-aim camera steering, aim zoom, and speed FOV.
- `PlayerHealth`, `PlayerDash`, animation, shooting feedback, damage VFX, and skate VFX are separate support components.

### Enemies and buildings

- `EnemyChase` is the main NavMesh AI hotspot and manages player chasing, building assault/support positioning, roaming, return-to-spawn, forced aggro, and hit recoil.
- `EnemyHealth`, `EnemyDetection`, `EnemyMeleeAttack`, `EnemyAnimationController`, and `EnemyDifficultyScaler` complete enemy combat and scaling.
- `DefendableBuilding` owns building health, destruction state, round marker VFX, destroyed VFX, and related events.

### UI, score, and flow

- `MainMenuController` starts the async load from main menu to gameplay and saves the player name.
- `UILoading` can become a persistent transition object across scene loads.
- `GameOverMenuController` handles player death or external game over, final score saving, camera switching, player disable/destroy, leaderboard refresh, and scene reload/menu navigation.
- `ScoreManager` owns runtime score, final score persistence via `PlayerPrefs`, and added-score popup UI.
- `ScoreGameplayBinder` bridges spawned enemies, wave completion, buildings, and score.
- `LeaderboardStorage`, `LeaderboardScrollViewUI`, `LeaderboardEntryItemUI`, and `LeaderboardPrefabLibrary` cover leaderboard persistence and display.
- `UpgradeManager` shows upgrade choices between music-intensity transitions and applies player/enemy scaling.

## Working Rules For Future Changes

- Prefer inspector references when editing scenes or prefabs, but preserve existing runtime fallbacks unless replacing the whole flow intentionally.
- Treat these as high-impact files: `UpgradeManager`, `EnemyChase`, `WeaponShooter`, `WaveSpawner`, `CameraController`, and `GameOverMenuController`.
- Keep player responsibilities separated: movement in `PlayerMovement`, shooting/auto-aim in `WeaponShooter`, combat input in `PlayerCombat`, camera behavior in `CameraController`.
- Keep wave responsibilities separated: `WaveSpawner` orchestrates; coordinator/helper classes do the detailed wave work.
- Be careful with name-based UI fallbacks such as `Panel_Score`, `UIPlayer`, `Crosshair`, `CrosshairAutoAim`, `DeadCam`, and `NameScore`.
- Check `Assets/_Project/Docs/ScriptReferenceAudit.md` before changing script placement, scene references, or runtime fallbacks.

## Verification Defaults

- For script-only changes, run `dotnet build Assembly-CSharp.csproj`.
- For gameplay behavior changes, also validate in Unity Play Mode: `MainMenu -> Gameplay`, wave start/completion, enemy spawning, defended buildings, player death, game over, leaderboard, and upgrades.
- For scene or prefab reference changes, open Unity and confirm the Inspector assignments because `Gameplay.unity` may contain binary serialized data.
