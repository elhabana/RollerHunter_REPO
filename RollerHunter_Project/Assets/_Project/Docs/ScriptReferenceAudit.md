# Script Reference Audit

Scope: `Assets/_Project` only. Third-party packages are intentionally out of scope unless a project-owned reference is broken.

Last audit actions:
- Scanned `Assets/_Project` prefabs, scenes, and assets for script GUID references.
- Scanned textual assets for missing scripts: no `Missing Mono Script`, no `m_Script: {fileID: 0}`, and no all-zero script GUIDs found.
- Checked project serialization settings: `Visible Meta Files` and text serialization are enabled.
- `Gameplay.unity` should still be verified in Unity because a grep scan reported binary content.
- Migrated wave code to infinite runtime generation. `Gameplay.unity` is binary, so its old serialized wave array is kept as hidden compatibility data until the scene is opened and saved in Unity.
- Removed obsolete `LeaderboardManager.cs`; the current leaderboard flow uses `LeaderboardScrollViewUI`, `LeaderboardEntryItemUI`, and `LeaderboardStorage`.
- Split `EnemyHealth` into partial blocks for health data, lifecycle/pooling, death cleanup, and rendering optimization.

## Summary

| Area | Status |
| --- | --- |
| Duplicate class names | None found in `Assets/_Project/Scripts`. |
| Missing script markers | None found in textual `_Project` assets. |
| Unexpected package cleanup | None performed. |
| Runtime lookups | Present mostly as compatibility fallback in UI/game-over/score setup. |
| Per-frame hotspots | Reviewed. Safe cleanup removed empty `Update()` methods and reduced score UI churn. |
| Existing unrelated dirty asset | `Assets/_Packages/TextMesh Pro/Examples & Extras/Resources/Fonts & Materials/Roboto-Bold SDF.asset` is modified outside this audit and was left untouched. |

## Reference Type Legend

| Type | Meaning |
| --- | --- |
| Component | MonoBehaviour placed on a prefab, scene object, or asset in textual `_Project` files. |
| ScriptableObject | Config asset type; `0` textual references can be normal if no config asset exists yet. |
| Helper | Plain C# helper created by other scripts at runtime. `0` textual references is expected. |
| Interface/Data | Interface or serializable data class; not attached directly. |
| Runtime-only | Component/helper created, added, or resolved dynamically. `0` textual references is not automatically an error. |

## Buildings

| Script | Type | Textual refs | Notes |
| --- | --- | ---: | --- |
| `BuildingMarkerPulse.cs` | Runtime-only component | 0 | Added dynamically to round marker VFX by `DefendableBuilding`. Expected. |
| `DefendableBuilding.cs` | Component | 1 | Present on building prefab. Core defense target. |

## Enemies

| Script | Type | Textual refs | Notes |
| --- | --- | ---: | --- |
| `EnemyChase.cs` | Component | 1 | Enemy prefab. Largest script and main AI hotspot. |
| `EnemyConfig.cs` | ScriptableObject | 0 | Config type, no textual config asset found. Expected if using prefab values. |
| `EnemyDetection.cs` | Component | 1 | Enemy prefab trigger detection. |
| `EnemyHealth.cs` | Component | 1 | Enemy prefab. Split into partial blocks; keep this base script on prefabs. |
| `EnemyHealthBarUI.cs` | Component | 1 | Enemy prefab. Camera fallback search is throttled. |
| `EnemyMeleeAttack.cs` | Component | 1 | Enemy prefab attack trigger. |
| `EnemySpawnFeedback.cs` | Component | 1 | Scene component in test scene. |
| `IDamageable.cs` | Interface | 0 | Interface used by player, enemies, and buildings. Expected. |
| `SpawnPoint.cs` | Component | 4 | Spawn points in test scene. |
| `WaveConfigMapper.cs` | Helper | 0 | Static mapper for explicit defendable buildings in `WaveSetConfig`. Expected. |
| `WaveEnemyRoster.cs` | Helper | 0 | Runtime wave state. Expected. |
| `WaveExecutionCoordinator.cs` | Helper | 0 | Runtime wave execution. Expected. |
| `WaveObjectiveDirector.cs` | Helper | 0 | Runtime defense objective director. Expected. |
| `WaveProgressionCoordinator.cs` | Helper | 0 | Runtime infinite wave generator. Expected. |
| `WaveSetConfig.cs` | ScriptableObject | 0 | Config type, no textual config asset found. Create one for Gameplay if you want inspector-driven infinite waves. |
| `WaveSpawner.cs` | Component | 1 | Scene component. Owns infinite wave startup and coordinators. |
| `WaveStartupCoordinator.cs` | Helper | 0 | Runtime preload/warmup helper. Expected. |

## Player

| Script | Type | Textual refs | Notes |
| --- | --- | ---: | --- |
| `CameraConfig.cs` | ScriptableObject | 0 | Config type. Expected if using prefab/scene values. |
| `CameraController.cs` | Component | 1 | Test scene camera controller. Dynamic speed FOV added. |
| `PlayerAnimationController.cs` | Component | 1 | Player prefab. |
| `PlayerCombat.cs` | Component | 2 | Player prefab and test scene. Uses runtime UI fallback for crosshairs. |
| `PlayerDamageVFXFeedback.cs` | Component | 2 | Player prefab and test scene. |
| `PlayerDash.cs` | Component | 1 | Player prefab. |
| `PlayerHealth.cs` | Component | 2 | Player prefab and test scene. |
| `PlayerMovement.cs` | Component | 2 | Player prefab and test scene. |
| `PlayerShootFeedback.cs` | Component | 2 | Player prefab and test scene. |
| `PlayerSkateMovementVFX.cs` | Component | 2 | Player prefab and test scene. VFX now scales by speed. |
| `ProjectileTracerVFX.cs` | Runtime-only component | 0 | Expected on spawned tracer prefab or runtime object. |
| `WeaponConfig.cs` | ScriptableObject | 0 | Config type. Expected if using prefab values. |
| `WeaponShooter.cs` | Component | 2 | Player prefab and test scene. Main combat/auto-aim hotspot. |

## Score System

| Script | Type | Textual refs | Notes |
| --- | --- | ---: | --- |
| `LeaderboardEntryItemUI.cs` | Component | 1 | UI prefab. |
| `LeaderboardManager.cs` | Removed | 0 | Obsolete text-only leaderboard controller removed. Use `LeaderboardScrollViewUI`. |
| `LeaderboardPrefabLibrary.cs` | ScriptableObject | 1 | Resource asset exists. |
| `LeaderboardScrollViewUI.cs` | Runtime/UI component | 0 | Can be found or added by game-over flow. Expected but should be assigned in final scene if possible. |
| `LeaderboardStorage.cs` | Helper | 0 | Static persistence helper. Expected. |
| `MainMenuPlayerNameInput.cs` | Component | 1 | Main menu scene. |
| `PlayerProfileStore.cs` | Helper | 0 | Static profile helper. Expected. |
| `ScoreData.cs` | Data | 0 | Serializable score models. Expected. |
| `ScoreGameplayBinder.cs` | Runtime-only component | 0 | Added by `ScoreManager.EnsureGameplayBinder()`. Expected. |
| `ScoreManager.cs` | Runtime/UI component | 0 | Not found in textual assets; may live in `Gameplay.unity` binary or be missing. Verify in Unity. |

## Systems

| Script | Type | Textual refs | Notes |
| --- | --- | ---: | --- |
| `PooledInstance.cs` | Runtime-only component | 0 | Added by `RuntimePrefabPool` when needed. Expected. |
| `RuntimePrefabPool.cs` | Runtime-only component | 0 | Creates its own hidden pool root. Expected. |

## UI

| Script | Type | Textual refs | Notes |
| --- | --- | ---: | --- |
| `GameOverMenuController.cs` | Runtime/UI component | 0 | Not found in textual assets; likely in binary gameplay scene or missing. Verify in Unity. |
| `MainMenuBackgroundCarousel.cs` | Component | 1 | Main menu scene. |
| `MainMenuController.cs` | Component | 1 | Main menu scene. |
| `MainMenuMusicPlayer.cs` | Component | 1 | Main menu scene. |
| `MainMenuOptions.cs` | Component | 2 | Main menu scene. |
| `MenuButtonHoverSound.cs` | Component | 7 | Main menu buttons. |
| `CodigoVolumen.cs` | Removed | 0 | Empty placeholder removed during optimization pass. |
| `LogicaBrillo.cs` | Component | 1 | Main menu scene. Empty `Update()` removed. |
| `LogicaFullScreen.cs` | Component | 1 | Main menu scene. |
| `LogicaVolumen.cs` | Component | 1 | Main menu scene. |
| `PlayerDeathCameraSwitch.cs` | Component | 2 | Player prefab and test scene. |
| `PlayerHealthUI.cs` | Component | 2 | Player prefab and test scene. |
| `UIBuildingObjective.cs` | Runtime/UI component | 0 | Not found in textual assets; likely in binary gameplay scene or missing. Verify in Unity. |
| `UILoading.cs` | Component | 1 | Main menu scene. |
| `UIWave.cs` | Component | 1 | Test scene. |

## Runtime Lookup Review

| Pattern | Main locations | Decision |
| --- | --- | --- |
| `FindFirstObjectByType` | Game over, wave setup, score binder, loading, health bars | Keep as fallback. Prefer inspector references in final gameplay scene. |
| `GameObject.Find` | Named cameras, panel score, name score | Keep as compatibility fallback. Risk if object names change. |
| `Camera.main` | Combat, death camera switch, enemy health bar | Keep as fallback. Prefer explicit camera references. |
| `Resources.Load` | Leaderboard prefab library | Acceptable; single resource lookup, not per frame. |
| Runtime `Instantiate/Destroy` | Enemy spawn, VFX, score UI | Mostly expected. VFX uses pool where available. Enemy spawn still instantiates wave enemies directly. |

## Hotspot Review

| Script | Reason | Status |
| --- | --- | --- |
| `EnemyChase.cs` | Runs per enemy every frame; NavMesh destination logic is throttled by timers. | Acceptable. Avoid increasing enemy counts without profiling. |
| `WeaponShooter.cs` | Auto-aim scans only while aiming, using non-alloc sphere buffer. | Acceptable. |
| `CameraController.cs` | Collision checks and FOV in `LateUpdate`. | Acceptable for one player camera. |
| `EnemyHealthBarUI.cs` | Per-enemy billboard in `LateUpdate`; camera lookup is throttled. | Acceptable; verify with high enemy counts. |
| `ScoreManager.cs` | Was updating UI every frame even when hidden. | Cleaned to avoid repeated inactive UI writes. |
| Menu option scripts | Had empty `Update()` methods. | Cleaned. |

## Validation Commands

Run these after opening/closing Unity as needed:

```powershell
rg -n "Missing|Missing \(Mono Script\)|m_Script: \{fileID: 0\}|guid: 00000000000000000000000000000000" Assets\_Project -g "*.prefab" -g "*.unity" -g "*.asset"
git diff --check -- Assets\_Project
```

Unity validation still needed:
- Open `Gameplay.unity` and confirm `WaveSpawner` has `enemyPrefab`, `firstRoundEnemyCount = 3`, optional `waveMusicClips`, and the explicit defendable buildings list assigned, preferably via a `WaveSetConfig` asset.
- Confirm `ScoreManager`, `GameOverMenuController`, and `UIBuildingObjective` are present or intentionally resolved dynamically.
- Enter Play Mode from main menu and gameplay scene.
- Confirm no console compile errors.
- Confirm waves, defense objectives, score, player death, and game-over UI still work.

## Placement Checklist

| Item | Where to assign it |
| --- | --- |
| Enemy prefab for infinite waves | `WaveSpawner.enemyPrefab`, or `WaveSetConfig.enemyPrefab` if using a config asset. |
| Initial enemy count | `WaveSpawner.firstRoundEnemyCount = 3`, or the same field in `WaveSetConfig`. |
| Round music | `WaveSpawner.waveMusicClips`, or `WaveSetConfig.waveMusicClips`. Order clips from calm to intense; 1-9 spawned enemies use the first clip, 10-19 the second, 20-29 the third, and higher counts stay on the last clip. |
| Defendable buildings | `WaveSpawner.defendableBuildings`, or `WaveSetConfig.defendableBuildings`. Add only scene `DefendableBuilding` instances here. |
| Runtime/helper scripts | Do not place `WaveExecutionCoordinator`, `WaveObjectiveDirector`, `WaveProgressionCoordinator`, `WaveStartupCoordinator`, or `WaveEnemyRoster` in the scene. |
