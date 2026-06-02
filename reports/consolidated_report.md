# Tower Defense — 多Agent系统架构分析报告

> 由 11 个独立 Agent 并行分析各子系统

---

## 总览

| # | 子系统 | Bug | 设计问题 | 未实现功能 | 跨系统问题 |
|---|--------|-----|----------|------------|------------|
| 1 | **Core** | 5 | 7 | 3 | 5 |
| 2 | **Economy** | 7 | 6 | 5 | 4 |
| 3 | **Enemy** | 6 | 7 | 6 | 5 |
| 4 | **Tower** | 5 | 9 | 4 | 6 |
| 5 | **Projectile** | 4 | 9 | 5 | 5 |
| 6 | **Level** | 5 | 7 | 5 | 4 |
| 7 | **Camera** | 7 | 7 | 7 | 4 |
| 8 | **Audio** | 3 | 6 | 5 | 2 |
| 9 | **UI** | 6 | 6 | 4 | 5 |
| 10 | **Tutorial** | 6 | 6 | 5 | 4 |
| 11 | **Editor** | 4 | 7 | 3 | 5 |

---

## Core 子系统

The Core subsystem provides foundational infrastructure: a singleton GameManager with state machine and game speed control, a GameState enum, a static EventBus using ReaderWriterLockSlim for typed pub/sub, a GameBootstrap that initializes core managers and pools at scene start, a generic PoolManager with Queue-based GameObject recycling, and a static SaveManager using JsonUtility for persistence. Overall the architecture is clear but contains several runtime bugs (double-subscriptions on re-enable, MissingReferenceException from destroyed subscribers, unlocked invocation window, missing DontDestroyOnLoad on fallback objects), design redundancies (parallel pool systems in PoolManager vs EnemyPool/ProjectilePool), and fragile cross-system coupling (SaveData embeds TowerBase dependency, dual PlayerPrefs/JSON save paths).

### Bug

**🔴 [critical] EventBus subscription leaks on re-enable causing duplicate handler invocation**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\Core\EventBus.cs`:13
- EventBus.Subscribe uses Delegate.Combine which appends to the existing delegate chain. If a MonoBehaviour is disabled then re-enabled (e.g., scene transition), its OnEnable re-subscribes, creating a duplicate entry. OnLevelCompleted (and all re-subscribed handlers) will fire N times per event, where N is the number of enable cycles. This applies to GameManager, LevelManager, TutorialManager, and any MonoBehavior using this pattern.
- 建议: Change Subscribe to check for existing handler via Delegate.GetInvocationList before combining, or track subscriptions by instance identity and prevent duplicates.

**🔴 [critical] EventBus invokes delegates whose target UnityEngine.Object may be destroyed**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\Core\EventBus.cs`:64
- Publish captures a delegate reference under the read lock but invokes it outside the lock. If the subscribing MonoBehaviour is destroyed (scene unload, manual Destroy) between capture and invocation, the handler's Target is a destroyed UnityEngine.Object, producing a MissingReferenceException on any member access. Even if subscribers properly unsubscribe in OnDisable, the window between lock release and invocation allows race conditions.
- 建议: Wrap invocation in a try-catch for MissingReferenceException, or use weak event pattern (WeakReference to the target), or invoke inside the read lock (slower but safe for Unity's single main thread).

**🟠 [major] ReaderWriterLockSlim not disposed in static EventBus class**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\Core\EventBus.cs`:10
- EventBus declares a static ReaderWriterLockSlim field but never calls Dispose() on it. ReaderWriterLockSlim implements IDisposable and holds OS-level synchronization resources. Since the class is static and lives for the app domain lifetime, these resources leak.
- 建议: Either remove the lock entirely (Unity is single-threaded) or implement a static destructor/module initializer that calls rwLock.Dispose() on domain unload.

**🟠 [major] GameBootstrap creates TowerPlacer and EventSystem without DontDestroyOnLoad**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\Core\GameBootstrap.cs`:73
- The comment at line 72 says 'create one on a persistent object' for TowerPlacer, but the created GameObject is never set to DontDestroyOnLoad. On any scene load, this GameObject is destroyed. Same issue for the EventSystem created at line 80. If scenes reload, every load re-creates these objects and the old ones are lost.
- 建议: Call DontDestroyOnLoad(tpGO) after creation at line 73, and DontDestroyOnLoad(es) after line 81. Also check if an existing instance already exists before creating (like singleton pattern).

**🟡 [minor] GameManager.ChangeState(Menu) called in Start but state already Menu**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\Core\GameManager.cs`:37
- CurrentState defaults to GameState.Menu, then Start() calls ChangeState(GameState.Menu) which is a no-op due to the early return at line 70. The GameStateChangedEvent for entering Menu is never published on startup, so subscribers never learn about the initial Menu state.
- 建议: Initialize CurrentState to a sentinel like GameState.None (or add a None value to the enum) and let ChangeState(Menu) fire the first transition, or publish the event manually in Start even on first entry.

### 设计问题

**🔴 [high] Redundant dual pool system: PoolManager vs EnemyPool/ProjectilePool**
- PoolManager is a general-purpose GameObject pool with configurable preload counts, expandability, and runtime registration. EnemyPool and ProjectilePool are near-identical reimplementations with hardcoded behaviors (no expandable toggle, no parent override via serialization). GameBootstrap.RegisterPools() only registers with EnemyPool and ProjectilePool, never with PoolManager. This means PoolManager's serialized pools list is either unused or used by a different path, creating two parallel pool patterns that fragment the codebase.
- 建议: Eliminate EnemyPool and ProjectilePool. Make PoolManager generic enough to handle all pooling (already is), or have the specialized pools internally use PoolManager rather than duplicating the Queue/Dictionary logic.

**🔴 [high] Dual save system: PlayerPrefs and SaveManager write the same star data**
- GameManager.OnLevelCompleted writes stars to both PlayerPrefs (for LevelSelectUI) and SaveManager's JSON file. This splits save state across two backends with different lifetimes. PlayerPrefs survives uninstalls on some platforms, while the JSON file may or may not. There is no sync mechanism if one is deleted manually. Code querying stars must know which backend to read from, creating a fragile implicit contract.
- 建议: Pick one persistence system. Move LevelSelectUI to read from SaveManager (the JSON file) and remove the PlayerPrefs path entirely, or vice versa.

**🟠 [medium] GameManager.startGold field duplicates EconomyManager.defaultGold**
- GameManager has a serialized startGold (default 200), and EconomyManager has its own serialized defaultGold (default 200). GameManager.StartGame() calls EconomyManager.Instance.ResetGold(startGold), overriding EconomyManager's default. If these values are set differently in the Inspector, the behavior is ambiguous about which is authoritative. LevelConfig also has a startGold field that is never read by GameManager.
- 建议: Remove startGold from GameManager. Have GameManager.StartGame() read from the level's LevelConfig.startGold (via LevelManager), falling back to EconomyManager.defaultGold. This eliminates the redundant field.

**🟠 [medium] SaveData.TowerLayouts is declared but never populated by Core system**
- SaveManager.SaveData has a public field towerLayouts for persisting tower placements, but nothing in the Core subsystem ever writes to it. It appears to be a scaffolding hole waiting for a Tower manager to call SaveData.FromTower() — if that code never materializes, tower layout persistence is silently broken.
- 建议: Either wire it up from the Tower subsystem's save/load logic, or remove the field. Add documentation about which system is responsible for populating it.

**🟡 [low] PoolManager has no maximum capacity for expandable pools**
- When expandable is true, PoolManager.Get() creates new objects infinitely if objects are never returned. This can silently leak memory if callers forget to call Return(). There is no warning threshold or capacity limit.
- 建议: Add an optional maxCapacity field to PoolInfo. Log a warning when exceeded. Consider using ObjectPool from the UnityEngine.Pool namespace (built-in since 2021) to replace the custom implementation.

**🟡 [low] LevelStarEntry is a mutable struct**
- LevelStarEntry is declared as a struct but is mutated by replacement (levelStarEntries[i] = new LevelStarEntry{...}). Mutable structs are an anti-pattern in C#; consumers may inadvertently operate on copies. The SetStars method works but is error-prone.
- 建议: Change LevelStarEntry to a class (or a readonly record struct). Also consider using a Dictionary<int, int> serialized via a custom JsonUtility wrapper instead of the linear-search list.

**🟡 [low] EventBus constraint 'where T : struct' forces value copies on every publish**
- The generic constraint on EventBus methods requires T to be a value type. Each Publish() copies the entire struct. For most events (small int/float fields) this is fine, but some events carry GameObject references (TowerSelectedEvent, TowerPlacedEvent, etc.) which are reference types wrapped in a struct copy — harmless but slightly wasteful.
- 建议: Consider keeping the struct constraint for allocation guarantees, or switch to class with pooling for events that are published frequently (e.g., EnemyKilledEvent).

### 未实现功能

- **GameManager does not publish an initial GameStateChangedEvent for Menu**: When the game starts, CurrentState is already Menu (default), so ChangeState(Menu) in Start() is a no-op. Subscribers to GameStateChangedEvent never receive the initial Menu state. New subscribers registering after Start() will never know the current state.
- **SaveManager.SaveData.TowerLayouts is never populated by any Core code**: The SaveData class has a List<TowerSaveData> towerLayouts field and a FromTower static method, but no Core system ever calls FromTower or populates the list. The field only gets values if external code (Tower subsystem) writes to it, but that caller may not exist.
- **LevelConfig.startGold and LevelConfig.baseLives are never consumed by GameManager**: LevelConfig has serialized startGold and baseLives fields that suggest per-level configuration, but GameManager.StartGame() uses its own serialized startGold and baseLives fields instead. The level-specific values are silently ignored.

### 跨系统问题

- 依赖 Tower.TowerBase: SaveManager.SaveData.FromTower() has a hard compile-time dependency on TowerBase from the Tower subsystem. This creates a circular-adjacent coupling where a Core persistence class must know about specific Tower types. If TowerBase is ever refactored (renaming properties like TotalSpent, CurrentLevel), the save serialization silently corrupts without a compiler error.
- 依赖 Economy.EconomyManager: GameManager.StartGame() directly accesses EconomyManager.Instance to reset gold and lives. If EconomyManager is not initialized (e.g., GameBootstrap failed to create it, or scene order changes), this throws a NullReferenceException. The dependency is implicit — nothing enforces initialization order between GameManager and EconomyManager beyond the Bootstrap script.
- 依赖 Level.LevelManager: GameManager.OnLevelCompleted reads e.LevelIndex from a LevelCompletedEvent published by the Level subsystem. If LevelManager publishes this event after being destroyed/disposed but before subscribers have cleaned up, GameManager will write stale data. The coupling is through a loosely-typed event contract with no validation.
- 依赖 Enemy.EnemyPool, Projectile.ProjectilePool: GameBootstrap.RegisterPools() depends on EnemyPool and ProjectilePool singleton instances to exist. If these are not present in the scene (or destroyed before Start()), the pool registration silently fails. Additionally, these pools duplicate PoolManager's functionality, meaning any bug fix or feature addition must be ported across three separate pool implementations.
- 依赖 Tutorial.TutorialManager: GameBootstrap.StartGame() accesses Tutorial.TutorialManager.Instance via a null-conditional chain. TutorialManager is a separate subsystem with its own singleton lifecycle. If TutorialManager is not in the scene, tutorials silently fail to start. There is no fallback or logging at the 'warn' level — only the null-conditional operator silently skips.


---

## Economy 子系统

The Economy subsystem consists of EconomyManager (singleton managing gold/lives/crystal) and CostConfig (ScriptableObject defining tower costs, upgrade costs, enemy rewards, and sell refund rate). Gold and lives are fully functional with event publishing and UI subscribers. However, the crystal currency is completely disconnected — no code earns or spends it, and no UI subscribes to crystal change events. Furthermore, five CostConfig fields (all enemy reward values, waveCompletionBonus, levelCompletionBonus) are defined but never consumed by any game system; enemy rewards come from a hardcoded serialized field on EnemyBase prefabs. Multiple magic-number fallbacks duplicate config values across EconomyManager, TowerBase, and BuildMenuPanel, creating drift risk.

### Bug

**🔴 [critical] Crystal currency is completely disconnected from gameplay**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\Economy\EconomyManager.cs`:97
- EarnCrystal and SpendCrystal are never called by any game code. CrystalChangedEvent has zero subscribers across all EventBus-using files (HUD_Gold, HUD_Lives, BuildMenuPanel, etc. subscribe to GoldChangedEvent/LivesChangedEvent but none subscribe to CrystalChangedEvent). The crystal resource is pure dead code.
- 建议: Either wire up crystal earning/spending into the game loop and create a HUD crystal display, or remove all crystal-related code from EconomyManager and EventBus.

**🟠 [major] Enemy reward fields in CostConfig are never consumed**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\Economy\CostConfig.cs`:21
- CostConfig.basicEnemyReward, fastEnemyReward, heavyEnemyReward, flyingEnemyReward, and bossEnemyReward are defined but no code ever reads them. EnemyBase uses a [SerializeField] protected int goldReward that is hardcoded per-prefab. Changing CostConfig enemy rewards has zero effect on gameplay. The ConfigGenerator editor script also duplicates these values.
- 建议: Add a GetEnemyReward(EnemyType) method to CostConfig, and modify EnemyBase.Initialize to query EconomyManager.Instance.CostConfig.GetEnemyReward(enemyType) instead of relying on its serialized goldReward field.

**🟠 [major] waveCompletionBonus and levelCompletionBonus in CostConfig are never consumed**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\Economy\CostConfig.cs`:28
- CostConfig.waveCompletionBonus (50) and levelCompletionBonus (200) are defined but no code reads them. LevelManager.SpawnWave uses WaveConfig.waveBonus (a different field on WaveConfig). CostConfig.levelCompletionBonus is never referenced anywhere.
- 建议: Either have LevelManager read CostConfig values instead of WaveConfig.waveBonus, or remove these unused fields from CostConfig to avoid confusion.

**🟠 [major] Displayed tower cost differs from actual payment cost in BuildMenuPanel**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\UI\BuildMenuPanel.cs`:100
- BuildMenuPanel displays option.cost (hardcoded in TowerOption struct) in both the button text (line 100) and the preview panel (line 161), but the actual affordability check uses costConfig.GetTowerCost() (line 140). When these values differ, the player sees one price but the game charges another.
- 建议: Display the config-derived cost throughout: replace option.cost in ShowTowerPreview and InitializeButtons with the result from GetTowerCost(index).

**🟡 [minor] Resources.Load silent fallback produces no warning when it fails**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\Economy\EconomyManager.cs`:33
- If Resources.Load<CostConfig>("Configs/CostConfig") returns null (wrong path, not in Resources folder), costConfig stays null. Every method then silently falls back to hardcoded magic numbers (50, 999, 0.6f) with no log warning, silently masking misconfiguration.
- 建议: Log a Debug.LogError or Debug.LogWarning when Resources.Load fails.

**🟡 [minor] LoseLife can reduce lives below zero**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\Economy\EconomyManager.cs`:89
- If multiple enemies reach the base simultaneously, each calls LoseLife separately. Lives go negative (e.g. -3). GameManager.OnDefeat is called each time but guards against duplicate state change. However, Lives can become meaningfully negative with no clamping.
- 建议: Add an early return when Lives <= 0 at the top of LoseLife to prevent negative values and redundant OnDefeat calls: if (Lives <= 0) return;.

**🟡 [minor] ResetGold and ResetLives publish events with Delta = 0**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\Economy\EconomyManager.cs`:56
- Both ResetGold (line 59) and ResetLives (line 65) publish the change event with Delta = 0. Subscribers that use Delta for animations, flashing effects, or state tracking (e.g., showing 'reset' vs 'earn' vs 'spend') cannot distinguish a reset from a no-op.
- 建议: Do not publish events for Reset methods, or use a negative Delta to signal a reset, or add a bool isReset flag to the event struct.

### 设计问题

**🔴 [high] Magic number fallbacks duplicate CostConfig values across multiple files**
- EconomyManager.GetTowerCost fallback 50 duplicates arrowTowerCost (line 43), GetUpgradeCost fallback 999 is an arbitrary sentinel (line 48), GetRefund fallback 0.6f duplicates sellRefundRate (line 53). Additionally, TowerBase.GetUpgradeCost (line 126) and GetSellRefund (line 145) duplicate the same fallbacks. If CostConfig values change, these fallbacks become stale.
- 建议: Remove method-level fallbacks entirely; if costConfig is null, throw/log early in Awake and don't operate. Or centralize all fallbacks in one place.

**🟠 [medium] CostConfig upgrade costs array uses index 0 for level 1->2, but GetUpgradeCost takes currentLevel**
- CostConfig.GetUpgradeCost computes index = currentLevel - 1. For currentLevel=1 (first upgrade), index=0 is correct. But if currentLevel ever exceeds upgradeCosts.Length, it returns int.MaxValue — a sentinel that could overflow in arithmetic or silently break affordability checks.
- 建议: Return 0 (fully upgraded, zero cost) instead of int.MaxValue, or throw an exception for invalid levels.

**🟠 [medium] No negative-amount guards on currency operations**
- EarnGold(-100), SpendGold(-100), and LoseLife(-100) would all behave counterintuitively because no parameter validation exists. EarnGold(-100) would actually reduce gold. LoseLife(-100) would add lives.
- 建议: Add Mathf.Abs or Debug.Assert / argument guards on public currency methods.

**🟠 [medium] Tight singleton coupling across the codebase**
- EconomyManager.Instance is accessed directly by TowerBase (3 sites), EnemyBase, BuildMenuPanel (3 sites), TowerPlacer, TowerUpgrade, LevelManager, and GameManager. No abstraction or dependency injection layer exists, making isolated testing of any consumer impossible without EconomyManager being present.
- 建议: Consider an interface IEconomyManager and inject it into consumers, or at minimum provide a static helper method to mock/override the instance for testing.

**🟠 [medium] Crystal event published but never consumed**
- CrystalChangedEvent is defined in EventBus and published by EconomyManager.EarnCrystal/SpendCrystal, but zero subscribers exist across all 16 EventBus-using files. The entire crystal notification pipeline is wired on the producer side but has no consumers.
- 建议: Either implement a HUD_Crystal UI element that subscribes, or remove the crystal event and currency fields.

**🟡 [low] ReturnToPoolOrDestroy in EnemyBase does not reset goldReward field**
- When EnemyBase is pooled and reused, Initialize -> ApplyTypeModifiers for Boss type multiplies goldReward *= 10 (line 93). On return to pool, goldReward is not reset to the inspector value. A boss that dies and is reused will still have 10x goldReward from its previous life, even if reused as a non-boss type.
- 建议: Reset goldReward to its original inspector value inside Initialize by storing a serialized default alongside the runtime field, or use CostConfig.GetEnemyReward instead (which avoids mutation entirely).

### 未实现功能

- **No UI for crystal currency**: There is no HUD_Crystal or equivalent component that subscribes to CrystalChangedEvent and displays crystal balance. Players cannot see their crystal count.
- **No crystal earning or spending logic in gameplay**: EarnCrystal and SpendCrystal methods exist on EconomyManager but are never called by any game system. Crates/achievements/bonuses that should award crystal don't exist.
- **CostConfig enemy reward methods are missing**: CostConfig has fields for per-type enemy rewards but exposes no method like GetEnemyReward(EnemyType). Consumers (EnemyBase) rely on serialized per-prefab values instead.
- **CostConfig levelCompletionBonus is not awarded anywhere**: The levelCompletionBonus field (200) exists but no code reads it or awards it when a level is completed. Only wave.waveBonus is awarded per wave.
- **No reset of Crystal on game restart**: Unlike Gold and Lives (which are reset via GameManager.StartGame calling ResetGold/ResetLives), Crystal is set to defaultCrystal only in Awake. A replay of a level would not reset Crystal to its default value if it had been modified.

### 跨系统问题

- 依赖 EventBus (TowerDefense.Core): EconomyManager publishes GoldChangedEvent, LivesChangedEvent, and CrystalChangedEvent via EventBus.Publish. If EventBus has been cleared (Clear()) during scene transitions, these publications are silently dropped — no consumer receives the notification. Since EconomyManager uses DontDestroyOnLoad and persists across scenes, this is a latent bug during loading transitions.
- 依赖 GameManager (TowerDefense.Core): EconomyManager.LoseLife directly calls GameManager.Instance?.OnDefeat() when lives reach zero. This creates a hard two-way dependency: GameManager depends on EconomyManager (reset currency in StartGame), and EconomyManager depends on GameManager (report defeat). If GameManager is destroyed or not yet initialized when lives hit zero, the defeat callback is silently skipped (null-conditional operator).
- 依赖 EnemyBase.goldReward (serialized field bypassing CostConfig): EnemyBase defines its own [SerializeField] goldReward rather than querying CostConfig. Changes to CostConfig enemy reward values have zero effect on actual gold rewards earned by the player. The economy designer cannot tune rewards from a central config.
- 依赖 WaveConfig.waveBonus (bypassing CostConfig.waveCompletionBonus): LevelManager.SpawnWave reads wave.waveBonus from WaveConfig instead of EconomyManager.Instance.CostConfig.waveCompletionBonus, making the CostConfig field dead. Any designer changing waveCompletionBonus in CostConfig will find it has no effect.


---

## Enemy 子系统

The Enemy subsystem comprises EnemyBase (waypoint-following, damageable enemy with a single-timer slow effect and type modifiers) and EnemyPool (dedicated object pool registered by prefab name). Enemies traverse waypoints, can be damaged/slowed by projectiles, and on death or reaching the base they interact with EconomyManager (gold/lives) and publish events through EventBus. The core design is functional but has critical flaws in the slow stacking system (single timer cannot correctly handle overlapping slows from multiple sources), missing rotation reset on pool reuse, and no null-guard on individual waypoint entries. There are no subclasses of EnemyBase yet — all enemy variation is driven by the EnemyType enum modifier system, which mixes transform-state side effects with stat changes. Two parallel pooling systems exist (EnemyPool and the general PoolManager), creating lifecycle inconsistency.

### Bug

**🔴 [critical] Overlapping slows from multiple sources cancel each other incorrectly**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\Enemy\EnemyBase.cs`:66
- ApplySlow uses a single slowTimer/slowMultiplier pair. When the timer expires (line 111-113), ALL slow effects are removed regardless of whether other effects should still be active. Example: Tower A applies 0.7x slow for 8s; 2s later Tower B applies 0.5x slow for 3s. slowMultiplier becomes 0.5 (stronger), slowTimer is max(6,3)=6. After 6 more seconds (t=8 from start), the timer expires and speed returns to 1.0x, even though Tower A's 0.7x slow should still have 2 seconds remaining. This means a shorter, stronger slow from one tower can prematurely cancel a longer, weaker slow from another tower.
- 建议: Replace the single-timer approach with a list of active slow effects. Each effect stores its own amount and expiration time. Recalculate the effective slowMultiplier whenever any effect is added or expires. For a lower-effort fix, track the strongest active slow by recalculating on each timer expiry rather than resetting unconditionally.

**🔴 [critical] NullReferenceException when waypoints array contains null entries**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\Enemy\EnemyBase.cs`:123
- Update() at line 123 accesses waypoints[currentWaypointIndex] without checking if that entry is null. If the LevelManager's waypoints array has empty slots (common in the inspector), accessing .position on line 124 throws a NullReferenceException. The guard at line 41 only checks if the array is null or empty, not individual element validity.
- 建议: Add a null check in Update before accessing the waypoint: if (target == null) { Debug.LogError(...); currentWaypointIndex++; return; } OR add validation in Initialize to reject arrays containing null entries.

**🟠 [major] Transform rotation never reset on pool return**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\Enemy\EnemyBase.cs`:178
- ReturnToPoolOrDestroy resets localScale to Vector3.one, and EnemyPool.Return resets position to Vector3.zero. Neither resets transform.rotation. On reuse, the enemy retains the rotation from its last movement direction before death, causing a one-frame visual pop before Update() applies LookRotation.
- 建议: Add transform.rotation = Quaternion.identity to EnemyPool.Return (line 73) alongside the position reset.

**🟠 [major] EnemyPool.Return does not reset transform state fully**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\Enemy\EnemyPool.cs`:72
- EnemyPool.Return only sets position to Vector3.zero and deactivates the object. It relies on EnemyBase.ReturnToPoolOrDestroy to reset scale, and on LevelManager.SpawnEnemy to set a meaningful position on reuse. If an enemy is retrieved and spawned by any code path that doesn't set position and scale, the enemy will appear at (0,0,0) with stale rotation and possibly non-unit scale. This is a split responsibility that invites bugs.
- 建议: Have EnemyPool.Return reset all transform state (position=Vector3.zero, rotation=Quaternion.identity, localScale=Vector3.one) centrally, and remove the localScale reset from EnemyBase.ReturnToPoolOrDestroy.

**🟡 [minor] PoolKey collision risk using prefab.name as dictionary key**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\Enemy\EnemyPool.cs`:28
- EnemyPool and LevelManager both use prefab.name as the pooling key (lines in EnemyPool: RegisterEnemy, Get, CreateEnemy; EnemyBase line 179; LevelManager line 140-155). If two prefab assets have the same name (e.g., in different folders), they silently collide. If a prefab is renamed, the pool silently falls back to Instantiate. The name 'Enemy' is common enough to cause collisions.
- 建议: Use a ScriptableObject or string constant identifier instead of prefab.name. AssetDatabase.AssetPathToGUID or a custom string key field on the prefab would be stable across renames.

**🟡 [minor] Preloaded pool enemies never get poolReference set on creation**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\Enemy\EnemyPool.cs`:34
- RegisterEnemy preloads enemies via CreateEnemy (line 35) but never calls SetPoolReference on them. The reference is set later by LevelManager.SpawnEnemy (line 154-155) when the enemy is first deployed. If any other code path retrieves an enemy from the pool without calling SetPoolReference, the enemy will be destroyed via Destroy() instead of returned on death.
- 建议: After instantiating in CreateEnemy (line 44-46), call GetComponent<EnemyBase>()?.SetPoolReference(this, key) to set the reference upfront.

### 设计问题

**🔴 [high] Slow system cannot handle overlapping slows from multiple towers**
- The single-timer design (slowTimer/slowMultiplier) is fundamentally unable to model multiple independent slow effects. When any slow effect expires, the enemy's speed snaps back to baseSpeed regardless of other active slows. This is both a bug (incorrect gameplay) and a design flaw: the abstraction should be a list of (amount, expiryTime) tuples that is recalculated whenever an effect is added or expires.
- 建议: Replace slowTimer/slowMultiplier with a List<SlowEffect> where each entry stores amount and endTime. On each Update, filter expired entries and recalculate the strongest multiplier from remaining entries. For performance, cap the list at a reasonable size and use a struct rather than a class.

**🔴 [high] ApplyTypeModifiers applies transform side-effects via compound assignment**
- Heavy uses localScale *= 1.5f, Boss uses localScale *= 2.5f, and Flying uses position += Vector3.up * 3f. These compound operations depend entirely on the transform being in a clean baseline state (scale=Vector3.one, position already at spawn point) when Initialize is called. If any code path skips the reset (e.g., bypassing LevelManager), these compound operations accumulate silently, producing enemies with exponentially growing scales or incorrect Y offsets.
- 建议: Use absolute assignment instead: transform.localScale = Vector3.one * 1.5f for Heavy, Vector3.one * 2.5f for Boss. For Flying, store the flight height as a separate float and apply it as an offset in a dedicated method rather than mutating position directly.

**🟠 [medium] No virtual callback when a waypoint is reached**
- The waypoint advance logic in Update (line 130-133) just increments currentWaypointIndex. Subclasses that need waypoint-specific behavior (e.g., triggering an animation, splitting the path, spawning minions) must override Update entirely, duplicating movement logic.
- 建议: Add a protected virtual void OnWaypointReached(int waypointIndex) method called before incrementing the index. Subclasses can override it for waypoint-specific logic without rewriting movement.

**🟠 [medium] State reset responsibility split across EnemyBase and EnemyPool**
- EnemyBase.Initialize resets gameplay state (health, speed, waypoints, slow). ReturnToPoolOrDestroy resets localScale. EnemyPool.Return resets position and sets inactive. Rotation is never reset. This split means adding a new field requires checking three methods across two classes to ensure it's reset. Missed resets cause stale-state bugs on reuse.
- 建议: Centralize all reset logic into EnemyBase by calling a virtual ResetState() method from both Initialize (for pre-spawn) and ReturnToPoolOrDestroy (for post-death). Have EnemyPool.Return call a single ResetForPool() method on the EnemyBase component rather than touching transform fields directly.

**🟠 [medium] Two parallel pooling systems coexist inconsistently**
- The codebase has both EnemyPool (dedicated enemy pool) and PoolManager (general-purpose pool, line in PoolManager.cs). PoolManager uses DontDestroyOnLoad; EnemyPool does not. PoolManager has expandable support; EnemyPool always creates new instances when the pool is exhausted. EnemyPool duplicates logic that PoolManager already handles, creating two maintenance surfaces.
- 建议: Consider either having EnemyPool wrap PoolManager internally, or removing EnemyPool in favor of registering enemy prefabs with PoolManager directly. At minimum, align lifecycle handling: add DontDestroyOnLoad to EnemyPool if it's meant to survive scene loads.

**🟡 [low] Rotation snapping rather than smooth turning**
- Update applies Quaternion.LookRotation on every frame with no interpolation. Enemies following waypoints with sharp corners will snap instantly to face the next waypoint rather than rotating smoothly. This is visually jarring for organic units.
- 建议: Use Quaternion.RotateTowards or Quaternion.Slerp with a turnSpeed parameter to smooth rotation. Add a [SerializeField] turnSpeed field to allow per-enemy tuning.

**🟡 [low] Inspector SerializeField values are always overridden by ApplyTypeModifiers**
- EnemyType, moveSpeed, and maxHealth are SerializeField on the prefab, but Initialize (line 49) unconditionally overwrites enemyType with the parameter, and ApplyTypeModifiers overwrites speed/health. A developer setting values in the prefab inspector will find them silently ignored at runtime, which is confusing.
- 建议: Either document that type modifiers always override inspector values, or separate 'base stats' (inspector) from 'type multipliers' (enum-driven) more clearly. Consider making the EnemyType on the prefab read-only or removing it in favor of always passing type via Initialize.

### 未实现功能

- **No animation system integration**: EnemyBase has no Animator reference or animation state management. Movement speed changes (slow, type modifiers) don't feed into any animation parameters. Enemies will slide along paths with no walk/run/fly animation support.
- **No health bar or damage feedback visualization**: TakeDamage decrements a health integer silently. There is no visual health bar, damage number popup, hit flash, or material tint to communicate damage to the player. The deathEffect is the only visual feedback and it only appears on death.
- **No armor, damage resistance, or damage-type system**: TakeDamage accepts raw int damage with no modification. There is no armor stat, no damage resistance percentage, no damage type (physical/magic) that enemies could be weak or resistant to. The EnemyType enum could be used for this but isn't.
- **No extensible status effect framework**: Only slow is supported (via ApplySlow). There is no framework for other status effects like stun, burn (damage-over-time), poison, freeze, fear, or knockback. Adding each new status effect would require custom fields and logic in EnemyBase rather than a composable system.
- **No enemy attack or tower-damage system**: Enemies only walk to the base and deal damageToBase when they arrive. They cannot attack towers along the path, heal other enemies, buff nearby enemies, or perform any active behavior beyond movement. There is no attack range, attack cooldown, or target selection logic.
- **No spawn or entry animation/behavior**: Enemies appear instantly at the spawn point on the first enabled frame. There is no spawn animation, no entry-from-off-screen tween, no initial delay before movement starts, and no OnSpawn lifecycle method for subclasses.

### 跨系统问题

- 依赖 EconomyManager: EnemyBase directly accesses EconomyManager.Instance (static singleton) in Die() and ReachBase(). If EconomyManager is not initialized when an enemy dies (e.g., destroyed on scene transition), the null-conditional operator silently skips gold award and life loss. There is no fallback or logging.
- 依赖 LevelManager (via EventBus): The chain EnemyBase.Die() -> EventBus.Publish(EnemyKilledEvent) -> LevelManager.OnEnemyKilled -> SpawnWave coroutine -> GameManager.Instance.OnVictory() contains no null check for GameManager.Instance at the final step (LevelManager line 126: GameManager.Instance.OnVictory()). If GameManager is null when the last enemy dies, this throws a NullReferenceException.
- 依赖 EventBus: EnemyBase publishes struct events (EnemyKilledEvent, EnemyReachedBaseEvent) but does not unsubscribe from anything. While this is fine (it never subscribes), the events carry goldReward int and Vector3 Position values that no current consumer reads (EnemyKilledEvent.Position and GoldReward are published but LevelManager only uses the event to decrement a counter). This suggests the event API is ahead of its consumers.
- 依赖 EnemyPool: EnemyPool does not use DontDestroyOnLoad, unlike EconomyManager and GameManager. On scene reload, the pool is destroyed, all preloaded enemies leak, and a new pool is created. Existing EnemyBase instances holding a stale poolReference get a Unity null reference (which returns true for == null due to Unity's custom null check), causing them to fall back to Destroy() instead of pooling. Pooling benefits are lost on scene transitions.
- 依赖 ProjectileBase (via GetComponent): ProjectileBase calls enemyObj.GetComponent<Enemy.EnemyBase>() to deliver damage and slow effects (ProjectileBase line 121, 138). If the enemy GameObject has a different root component structure (e.g., a parent GameObject with the EnemyBase on a child), the GetComponent silently returns null and no damage/slow is applied. There is no error logging for this case.


---

## Tower 子系统

The Tower subsystem consists of seven classes: TowerBase (config-driven stats, model swap on upgrade, click selection via collider), TowerAttack (target finding via OverlapSphere, rotation, projectile firing with cooldown), TowerConfig (ScriptableObject with per-level stat arrays), TowerData (serializable POCO for tower state, never consumed by a save system), TowerPlacer (preview with material swap, grid snapping from LevelManager, obstacle checks), TowerUpgrade (upgrade/sell with EconomyManager integration), and TowerRangeIndicator (LineRenderer circle, entirely unused by any other class). The subsystem has one prominent code-smell (variable shadowing in TowerAttack.Start), one material-management bug that destroys multi-material previews, dead code in TowerRangeIndicator, and a missing save/load pipeline for TowerData. Cross-system dependencies tie it to EconomyManager, ProjectilePool (by prefab name string), LevelManager (grid snap, build area), AudioManager, and EventBus.

### Bug

**🟠 [major] SetPreviewMaterials destroys multi-material tower models**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\Tower\TowerPlacer.cs`:195
- SetPreviewMaterials replaces ALL materials on ALL child renderers with a single material. If a tower prefab uses multiple materials (e.g., body metal + emissive glass), the preview appears monochrome and visually incorrect. This makes the preview materially different from the placed tower.
- 建议: Either (a) store original materials on StartPlacement and restore them on CancelPlacement/PlaceTower, applying a tint overlay instead of full replacement, or (b) only swap the first material or a specific 'body' material rather than every slot.

**🟡 [minor] r.materials get/set creates material instances and garbage every frame during placement**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\Tower\TowerPlacer.cs`:200
- Accessing Renderer.materials (getter) allocates a new array every call, and the setter creates new Material instances. SetPreviewMaterials is called from UpdatePreviewPosition every frame while IsPlacing is true. This causes continuous allocation and Material instance churn.
- 建议: Cache rendered materials once in StartPlacement and only update color/tint via a temporary material property block (MaterialPropertyBlock) instead of reassigning r.materials every frame.

**🟡 [minor] Preview tower visible at world origin for one frame**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\Tower\TowerPlacer.cs`:46
- StartPlacement calls Instantiate(towerPrefabs[index]) which places the preview at (0,0,0) because no position/rotation is provided. It is not positioned correctly until UpdatePreviewPosition runs on the next frame, causing a one-frame visual glitch.
- 建议: Instantiate the preview at the camera's ground hit point if available, or keep it disabled until the first valid raycast hit.

**🟡 [minor] levelMaterial never applied to tower model on upgrade**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\Tower\TowerBase.cs`:99
- TowerConfig.TowerLevelStats.levelMaterial (Material field) is declared but TowerBase.ApplyStats() never reads or applies it. Upgrading a tower destroys and re-instantiates the same modelPrefab but never changes the material, so towers show no visual difference across levels despite the config supporting per-level materials.
- 建议: In ApplyStats(), after instantiating currentModel, apply currentStats.levelMaterial to the model's renderers.

**🟡 [minor] IsValidPlacement uses hardcoded radius 1f regardless of tower model scale**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\Tower\TowerPlacer.cs`:190
- Physics.OverlapSphere(position, 1f, obstacleLayer) always checks a 1-unit radius. Towers with modelScale > 1 (from TowerLevelStats.modelScale) may collide with obstacles that the 1f sphere does not detect, allowing placement in physically blocked positions.
- 建议: Read the intended tower's modelScale from the TowerConfig or prefab and use that as the overlap radius.

### 设计问题

**🔴 [high] Variable shadowing in TowerAttack.Start() leaves field uninitialized**
- Line 26 declares 'var stats = towerBase?.GetCurrentStats();' which creates a new local variable that shadows the field 'private TowerConfig.TowerLevelStats stats' declared on line 19. The field is never written in Start(). It is only written in Update() on line 35. This is not currently a runtime failure because no code reads the field between Start() and the first Update(), but it is fragile — any future addition that reads this.stats in that window would silently get null. It also confuses readers who see a field that appears initialized in Start() but actually isn't.
- 建议: Remove 'var' from line 26 to assign the field directly: 'stats = towerBase?.GetCurrentStats();'

**🟠 [medium] TowerRangeIndicator is entirely unused dead code**
- TowerRangeIndicator (a Component with LineRenderer-based range circle drawing) is never referenced by any other class. TowerBase manages range display via a serialized GameObject field (rangeIndicator) and simple SetActive/show/hide. TowerRangeIndicator has a ShowRange(range, isValid) method that is never called. It also leaks a Material: SetupLineRenderer creates a new Material('Sprites/Default') every Start but only destroys it on OnDestroy — if the component is added/removed dynamically, materials leak.
- 建议: Either wire TowerRangeIndicator into TowerBase (replacing the GameObject-based indicator), or remove the dead component entirely.

**🟠 [medium] TowerData is never serialized or deserialized**
- TowerData is a [System.Serializable] POCO with a static constructor from TowerBase. It can capture tower state (type, level, totalSpent, position, rotation) but no save/load system or serializer ever reads or writes it. It exists as a half-finished scaffolding for a feature that was never wired up.
- 建议: Integrate TowerData with a save/load manager (e.g., via JSON serialization) so tower state persists across sessions. At a minimum, remove the dead class if serialization is not planned.

**🟠 [medium] RotateTowardsTarget rotates entire TowerBase transform, not just a turret**
- TowerAttack.RotateTowardsTarget applies rotation to 'transform' (the entire tower GameObject). If the tower model has a separate turret child (typical in TD games), the base would rotate with the turret, looking incorrect. No turret pivot transform is exposed or used.
- 建议: Add a serialized turret Transform to TowerBase (or TowerAttack) and rotate only that transform, leaving the base stationary.

**🟠 [medium] Keyboard shortcuts for wave control and speed toggle mixed into TowerPlacer**
- TowerPlacer.HandleKeyboardShortcuts handles Space (start wave), Tab (toggle speed), Escape (cancel placement), B (open build menu), and number keys (quick-select tower). These are game-wide controls placed inside a tower-placement component, violating separation of concerns. The TowerPlacer component must be present and active in the scene for keyboard shortcuts to work.
- 建议: Extract global keyboard handling into a dedicated InputManager or GameManager component. TowerPlacer should only handle placement-specific input.

**🟠 [medium] FindTarget only supports nearest-enemy strategy, hardcoded**
- TowerAttack.FindTarget always picks the enemy closest to the tower. There is no mechanism to select different targeting strategies (farthest-along-path, strongest, weakest) per tower type. The OverlapSphere + closest-distance loop is rigid.
- 建议: Implement a targeting strategy system (enum or strategy pattern) configurable per tower type, with the current nearest-enemy as the default.

**🟡 [low] TowerPlacer overrides snapped position Y with raw hit point Y**
- In UpdatePreviewPosition, snappedPos = levelManager.SnapToGrid(hit.point) returns a grid-aligned position, but then 'snappedPos.y = hit.point.y' immediately overwrites the Y component with the raw raycast hit Y. This could place the tower at a slightly different height than the grid system intended.
- 建议: Use the snapped position's Y directly from SnapToGrid, or ensure the grid system correctly handles height.

**🟡 [low] TowerBase.Upgrade does not validate affordability before spending**
- TowerUpgrade.Upgrade() checks towerBase.CanUpgrade() (level < maxLevel) but does not check this.CanUpgrade() (which also checks EconomyManager.CanAfford). It calls SpendGold directly and returns if it fails. The TowerUpgrade.CanUpgrade() method has an affordability check that Upgrade() never calls, making it an incomplete guard.
- 建议: Call 'if (!CanUpgrade()) return;' at the top of TowerUpgrade.Upgrade() instead of just the towerBase.CanUpgrade() check, to validate affordability before attempting to spend.

**🟡 [low] FireProjectile.get falls back to prefab name string for pool lookup**
- TowerAttack.Fire() calls ProjectilePool.Instance.Get(projPrefab.name). If the pool does not have a key matching the prefab's name, Get returns null and the code falls through to Instantiate. This silently breaks pooling if prefab names change or the pool is not registered with those exact string keys.
- 建议: Either use a consistent PoolKey (e.g., assigned in the pool's inspector rather than derived from the object name) or validate at startup that all projectile prefabs have matching pool entries.

### 未实现功能

- **TowerData has no serialization integration**: TowerData exists as a serializable class with a constructor from TowerBase, but no save/load system reads or writes it. Tower placement, upgrades, and sells are not persisted, so towers are lost on scene reload.
- **TowerRangeIndicator is dead code with no callers**: TowerRangeIndicator (LineRenderer circle) has a fully implemented ShowRange/HideRange/DrawCircle API but is never instantiated or called by TowerBase, TowerPlacer, or any other code. The range is displayed via a simple GameObject.SetActive approach instead.
- **Per-level material (levelMaterial) declared but never applied**: TowerConfig.TowerLevelStats.levelMaterial exists as a field intended to change tower appearance on upgrade, but TowerBase.ApplyStats() ignores it. Towers look identical at all levels.
- **No undo for accidental tower placement**: Once PlaceTower is called and gold is spent, there is no undo mechanism. The sell feature (TowerUpgrade.Sell) is the only recourse, but it refunds less than the cost.

### 跨系统问题

- 依赖 Economy.EconomyManager: TowerBase.Initialize, GetUpgradeCost, GetSellRefund; TowerPlacer.PlaceTower; TowerUpgrade.Upgrade/Sell all call EconomyManager.Instance statically. EconomyManager.GetUpgradeCost(currentLevel) passes only the level (not tower type), so all tower types at the same level share the same upgrade cost. Any change to the EconomyManager API or singleton lifecycle breaks all four consumers.
- 依赖 Projectile.ProjectilePool / Projectile.ProjectileBase: TowerAttack.Fire() calls ProjectilePool.Instance.Get(projPrefab.name) — a string-keyed lookup vulnerable to prefab renames. It also directly calls ProjectileBase.Initialize with a positional 10-parameter call that would silently break if ProjectileBase's signature changes (no compiler errors due to optional parameters with matching defaults).
- 依赖 Level.LevelManager: TowerPlacer calls LevelManager.Instance for SnapToGrid, IsInBuildArea, and StartNextWave. All are called in Update()/event handlers, so LevelManager must exist and be initialized before TowerPlacer runs. The singleton getter returns null silently if LevelManager is missing from the scene, causing SnapToGrid to be skipped and placement to use raw hit points.
- 依赖 Audio.AudioManager: TowerBase.Upgrade() and TowerAttack.Fire() both call AudioManager.Instance.PlaySFX() with a null guard. If AudioManager is missing from the scene, audio is silently skipped. No audio is coupled to tower placement or sell events.
- 依赖 Core.EventBus: Tower subsystem publishes TowerSelectedEvent, TowerDeselectedEvent, TowerPlacedEvent, TowerUpgradedEvent, and TowerSoldEvent. The UI layer presumably subscribes to these. The event structs are plain public-field structs — adding/removing a field from an event struct breaks all subscribers without compile-time errors. There is no guaranteed delivery or subscriber validation.
- 依赖 Enemy.EnemyBase: ProjectileBase.HitTarget calls enemy.TakeDamage(damage) and enemy.ApplySlow(...). These methods are external dependencies. If EnemyBase changes its method signatures or damage/slow contract, projectiles break at runtime.


---

## Projectile 子系统

The Projectile subsystem consists of three files: ProjectileBase (homing projectile with splash, slow, pierce/new-target, and pool lifecycle), ProjectilePool (a dedicated object pool keyed by prefab name), and ExplosionEffect (scale/alpha animation with MaterialPropertyBlock and light flash). The core flow is: TowerAttack retrieves a pooled projectile via ProjectilePool.Get(key), calls ProjectileBase.Initialize() with all stats, and the projectile flies toward its target. On hit, it deals damage, plays VFX, optionally pierces/finds a new target, then returns to the pool. The subsystem works for the common case but has several runtime correctness bugs, GC allocation problems from physics queries and VFX instantiation, fragile pool keying by instance name, and no pooling for impact effects.

### Bug

**🔴 [critical] Splash damage and pierce FindNewTarget can double-hit enemies with multiple colliders**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\Projectile\ProjectileBase.cs`:133
- Physics.OverlapSphere returns ALL colliders within radius. If an enemy has multiple colliders (e.g., a main body and a child hitbox), both are returned and both pass the 'Enemy' tag check. DoSplashDamage() applies damage and slow to each collider's EnemyBase component, hitting the same enemy twice. Similarly, FindNewTarget() uses `col.transform != target` to exclude the current target, but child colliders on the same enemy have different transforms, so the same enemy can be re-selected as the next pierce target.
- 建议: Track hit enemies via a HashSet<EnemyBase> or HashSet<int> (instance IDs) in DoSplashDamage and FindNewTarget to ensure each enemy is only damaged or selected once per pierce or splash event.

**🟠 [major] No visual/physics state reset on pool reuse**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\Projectile\ProjectilePool.cs`:70
- ProjectilePool.Return() only sets the object inactive and resets its position to Vector3.zero. It does not reset rotation, scale, velocity (if Rigidbody is added later), child particle systems, trail renderers, or any other visual state. When the projectile is later retrieved from the pool and Initialize() is called, the first Update() frame corrects rotation via LookRotation, but any particle systems emitting, trail renderers drawing, or child objects in wrong states will produce one frame of visual artifacts.
- 建议: Implement an IResetable interface or use OnDisable to reset visual state: stop emitting particles, clear trails, reset rotation and scale to prefab defaults, and halt any running coroutines beyond the one managed by Initialize.

**🟡 [minor] ExplosionEffect reads sharedMaterial.color every frame instead of caching**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\Projectile\ExplosionEffect.cs`:44
- The AnimateExplosion coroutine calls `r.sharedMaterial.color` every frame during the animation loop. While MaterialPropertyBlock correctly applies per-instance alpha, reading sharedMaterial.color in a loop allocates a Color struct per call and is fragile: if any external code modifies the shared material's base color mid-animation, all active ExplosionEffect instances would jitter to the new color. The base color should be read once in Start() and cached.
- 建议: Cache `r.sharedMaterial.color` into a local Color field inside Start() before the coroutine begins. Use that cached base color each frame instead of re-reading from the material.

**🟡 [minor] FindNewTarget has no null-guard on collider tag check**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\Projectile\ProjectileBase.cs`:157
- The loop `foreach (var col in colliders)` calls `col.CompareTag("Enemy")` without checking if `col` is null. If a collider's GameObject is destroyed between the OverlapSphere call and the tag check (possible via OnDestroy callbacks triggered by this or other systems), this throws a MissingReferenceException.
- 建议: Add a null check: `if (col == null || !col.CompareTag("Enemy")) continue;`

### 设计问题

**🔴 [high] Pool keyed by gameObject.name is fragile**
- ProjectileBase.Initialize() sets `poolKey = gameObject.name` (line 58). The pool key chain spans four files: GameBootstrap registers via `prefab.name`, TowerAttack retrieves via `projPrefab.name`, ProjectilePool.Create() sets `obj.name = key`, and ProjectileBase returns via `gameObject.name`. Any code that renames the instance, any name collision between prefab variants, or any Unity name-mangling (like '(Clone)' suffix) breaks pool matching silently, causing fallback to Instantiate/Destroy and defeating pooling.
- 建议: Use a dedicated PoolKey component with a ScriptableObject ID or a string constant. Alternatively, store the pool key directly on ProjectileBase as a SerializeField set in the prefab, avoiding runtime name resolution entirely.

**🔴 [high] Physics.OverlapSphere allocates GC memory every call**
- Both DoSplashDamage() and FindNewTarget() call Physics.OverlapSphere, which allocates a new Collider[] array each time. In a tower defense game with many projectiles and frequent pierce/splash events, this creates significant per-frame garbage collection pressure.
- 建议: Use Physics.OverlapSphereNonAlloc with a reusable pre-allocated Collider[] buffer sized to the maximum expected overlap count (e.g., 64).

**🔴 [high] hitEffect VFX is Instantiated every hit with no pooling**
- ProjectileBase.HitTarget() instantiates hitEffect via `Instantiate(hitEffect, ...)` on every hit. The ExplosionEffect script (the likely hitEffect component) ends with `Destroy(gameObject)`. This creates constant Instantiate/Destroy churn and GC allocations, which is costly for a tower defense game where many projectiles hit per second.
- 建议: Create an ImpactPool (similar to ProjectilePool) for VFX prefabs, or add a pooling layer to ExplosionEffect. Replace Instantiate/ Destroy with pool Get/Return.

**🟠 [medium] WaitForSeconds allocation on every Initialize**
- AutoDestroy creates `new WaitForSeconds(lifetime)` each time Initialize() is called. Since `lifetime` is a serialized field (same value for all instances of the prefab), this creates unnecessary short-lived GC allocations.
- 建议: Cache a single WaitForSeconds instance as a static or member field set in Awake/Start, or use a custom yield instruction that takes a float.

**🟠 [medium] Uniform preloadCount for all projectile types**
- ProjectilePool uses a single `preloadCount = 30` for every registered projectile type. A slow-fire tower might need only 5, while a fast Gatling tower might need 100. All get 30.
- 建议: Add an overload of Register that accepts a per-type preload count, or read it from a field on the projectile prefab.

**🟠 [medium] FindNewTarget uses hardcoded 20-unit search radius**
- FindNewTarget() uses `Physics.OverlapSphere(transform.position, 20f)` with a hardcoded radius of 20 units. This is not configurable and may cause the projectile to acquire targets far outside the tower's original range, leading to long-distance projectile flights that look odd.
- 建议: Pass the search radius as a parameter from tower stats, or calculate it based on speed * remaining lifetime so the projectile only acquires targets it can actually reach before despawn.

**🟠 [medium] No pool size cap**
- ProjectilePool.Get() creates new instances via Create() when the queue is empty (line 58). These newly created objects are enqueued on Return, so the pool grows indefinitely under sustained fire without any cleanup mechanism.
- 建议: Add a max pool size. When exceeded, new objects are Destroyed on Return instead of enqueued. Consider a cleanup routine or adaptive pool sizing.

**🟠 [medium] Over-lengthy parameter list on Initialize**
- ProjectileBase.Initialize() takes 10 positional parameters (line 32-42). Every caller (TowerAttack) must pass them in the exact order, which is error-prone and fragile to signature changes.
- 建议: Encapsulate stats in a struct (e.g., ProjectileStats) or pass the TowerLevelStats object directly and let ProjectileBase read the fields it needs.

**🟡 [low] ExplosionEffect maps AnimationCurve into a second [0.1, 1] range**
- The AnimateExplosion coroutine computes scale as `startScale + (targetScale - startScale) * scale`, where startScale is Vector3.one * 0.1f. The scaleCurve already maps 0-to-1, producing a result squished into 0.1-to-1.0. This double-mapping is confusing and undocumented.
- 建议: Either adjust the scaleCurve to start at 0.1, or remove the hardcoded 0.1 offset and let the curve define the full range.

### 未实现功能

- **No trail renderer on projectiles**: ProjectileBase has no TrailRenderer component or configuration. Towers typically fire visible projectiles (arrows, bullets, magic bolts), and the absence of trails makes hit direction and projectile arcs hard to read visually. This is a common feature in tower defense games.
- **No VFX/impact effect pooling**: hitEffect is Instantiated per impact and (if ExplosionEffect) Destroyed at end of animation. There is no pool for impact VFX. A dedicated ImpactPool or adding pooling logic to ExplosionEffect would prevent GC spikes during密集 combat.
- **No per-type pool preload configuration**: ProjectilePool.Register() uses the single [SerializeField] preloadCount for all types. There is no way to specify different preload amounts per projectile prefab (e.g., 10 for slow rockets, 50 for fast bullets).
- **ExplosionEffect has no support for pool lifecycle**: The ExplosionEffect script hard-codes Destroy(gameObject) at the end of its animation. If a VFX pool were added, ExplosionEffect would need a ReturnToPool mechanism instead of Destroy.
- **No OnDisable lifecycle hook on ProjectileBase**: When a projectile is deactivated by the pool, there is no OnDisable method to stop emitting particles, clear trails, or reset state. All cleanup is done in Initialize() on the next use, which is too late for one-frame visual artifacts.

### 跨系统问题

- 依赖 Enemy.EnemyBase: ProjectileBase has a hard compile-time dependency on Enemy.EnemyBase. It directly calls GetComponent<Enemy.EnemyBase>() and invokes TakeDamage() and ApplySlow(). If the enemy system is refactored, split, or replaced, ProjectileBase breaks. There is no abstraction (interface or event system).
- 依赖 Enemy tag convention: Both ProjectileBase (splash damage, pierce find-new-target) and TowerAttack (targeting) use CompareTag("Enemy") to identify enemies. If tags are changed or localized, the entire targeting and damage system fails silently. This is a fragile string-based contract shared across subsystems.
- 依赖 Audio.AudioManager: ProjectileBase accesses Audio.AudioManager.Instance as a hard singleton reference. If the audio system is altered or not initialized (GameBootstrap creates it on line 50 as an afterthought), the projectile's hit sound playback throws a null reference.
- 依赖 Pool key naming convention spanning 4 files: The pool key is derived from `gameObject.name` / `prefab.name` across GameBootstrap, TowerAttack, ProjectilePool, and ProjectileBase. Any divergence in naming convention at any point (e.g., a renamed prefab asset, a name suffix) silently breaks pooling and falls back to Instantiate/Destroy, defeating the pooling purpose.
- 依赖 TowerAttack passes stats via 10-parameter Initialize call: TowerAttack.Fire() reads stats from TowerConfig.TowerLevelStats and passes each field individually to ProjectileBase.Initialize(). Any new stat added to projectiles requires editing the Initialize signature, the TowerLevelStats class, and the TowerAttack call site. There is no shared ProjectileStats contract.


---

## Level 子系统

The Level subsystem manages wave-based enemy spawning (via coroutines with per-group delays/intervals), waypoint-based path management, build area grid snapping, and async scene loading with a loading screen. It consists of LevelManager (MonoBehaviour singleton with EventBus-driven enemy count tracking), LevelConfig (ScriptableObject defining waves, star thresholds, and per-level settings), WaveConfig (ScriptableObject defining enemy groups with prefab/count/interval/type/delay), and GameSceneLoader (async scene loader with minimum load time). The subsystem is tightly coupled to EnemyPool, EconomyManager, GameManager, and EventBus via static singletons.

### Bug

**🔴 [critical] LevelConfig.startGold/baseLives never consumed at runtime**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\Core\GameManager.cs`:97
- GameManager.StartGame() (lines 97-102) uses its OWN serialized startGold/baseLives fields to call EconomyManager.ResetGold/ResetLives. LevelConfig defines startGold and baseLives per level in ConfigGenerator (line 91), and they are stored in the ScriptableObject, but GameBootstrap.StartGame() calls GameManager.Instance.StartGame() which never reads LevelManager.Instance.CurrentLevelConfig.startGold/baseLives. Every level starts with the same gold and lives regardless of what the LevelConfig specifies.
- 建议: In GameManager.StartGame(), replace the hardcoded field reads with a lookup: read from LevelManager.Instance?.CurrentLevelConfig?.startGold and .baseLives, falling back to the serialized fields if null.

**🔴 [critical] Race condition in StartNextWave: isWaveActive set too late allowing double-wave start**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\Level\LevelManager.cs`:88
- StartNextWave() checks isWaveActive at line 88, then increments currentWaveIndex at line 90, then calls StartCoroutine at line 97. The coroutine's first line sets isWaveActive=true at line 103 — but this runs at least one frame later (Unity coroutines resume after Update). Between lines 90-97 and the coroutine's execution, a second call to StartNextWave() passes the isWaveActive==false guard, increments currentWaveIndex again, and starts a SECOND parallel SpawnWave coroutine. This is easily triggered on multi-wave levels where the player clicks the START WAVE button rapidly.
- 建议: Set isWaveActive=true immediately at the start of StartNextWave(), before currentWaveIndex++ and StartCoroutine.

**🔴 [critical] Wave spawn coroutine continues running after defeat (no stop mechanism)**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\Level\LevelManager.cs`:101
- If the player loses (lives reach 0) during wave spawn, EconomyManager.LoseLife() calls GameManager.OnDefeat(), but the SpawnWave coroutine has no guard for this. It continues spawning enemies, awarding waveBonus via EconomyManager.Instance.EarnGold (line 121), and may call GameManager.Instance.OnVictory() (line 126) if all waves complete — potentially overriding a Defeat state. The coroutine also uses GameManager.Instance.OnVictory() with no null check (line 126), risking NullReferenceException if GameManager is not initialized.
- 建议: Add a check early in the coroutine and in the while loop for GameManager.Instance.CurrentState == GameState.Defeat (or GameState != Playing), and yield break if the game is over. Also add null-conditional operator to GameManager.Instance?.OnVictory().

**🟠 [major] GameSceneLoader loading screen destroyed by scene load before minLoadTime completes**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\Level\GameSceneLoader.cs`:30
- LoadSceneAsync activates the loadingScreen (line 32-33), then loads a new scene via SceneManager.LoadSceneAsync (line 36). Once isDone is true (line 39-42), the original scene's objects including the loadingScreen have been destroyed (they are not DontDestroyOnLoad). The subsequent minLoadTime wait (lines 44-48) and deactivation attempt (lines 49-51) operate on a destroyed reference — the null check at line 49 prevents an error, but the loading screen was visible for at most 1 frame and provides no real loading indication.
- 建议: Either make the loadingScreen a child of the DontDestroyOnLoad GameSceneLoader GameObject, or set loadingScreen.transform.SetParent(transform, false) with DontDestroyOnLoad, or use a separate additive loading scene.

**🟠 [major] WaveChangedEvent published twice for the same logical wave transition**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\Level\LevelManager.cs`:91
- StartNextWave() publishes a WaveChangedEvent at line 91 when the wave starts. Then SpawnWave() publishes ANOTHER WaveChangedEvent at line 130 when the wave completes (for non-final waves). This means the UI receives two WaveChangedEvents per wave change — one at wave start and one at previous wave end. Consumers like a wave counter UI would receive inconsistent updates: the counter shows the new wave number when clicked, then again when the previous wave completes.
- 建议: Remove the second WaveChangedEvent publish at line 130. The WaveCompletedEvent already signals wave completion, and the WaveChangedEvent at line 91 already updates the UI for the next wave.

### 设计问题

**🔴 [high] aliveEnemyCount unconditionally reset to 0 in OnEnable**
- LevelManager.OnEnable() sets aliveEnemyCount = 0 at line 55. If the LevelManager GameObject is deactivated and reactivated mid-game (e.g., UI panel occlusion, scene focus changes), the counter resets while enemies are still alive. This breaks the while loop in SpawnWave (line 118) which waits for aliveEnemyCount to reach 0 — the loop would exit prematurely because the counter was zeroed, causing an immediate false wave completion.
- 建议: Remove the unconditional reset from OnEnable, or gate it behind a flag that only fires on fresh level initialization (not re-activation). Track reset in a dedicated Start() or Init() method.

**🔴 [high] Pool key uses prefab.name — fragile against asset rename**
- LevelManager.SpawnEnemy (line 141) uses prefab.name as the pool key when calling EnemyPool.Instance.Get(prefab.name). EnemyPool.RegisterEnemy also uses prefab.name (via GameBootstrap line 118). Renaming any enemy prefab in the Unity Editor silently breaks all pool lookups for that enemy type, falling back to Instantiate (line 145) which defeats pooling and creates unpooled GameObjects.
- 建议: Use a dedicated string key field on the prefab (e.g., a ScriptableObject with a GUID), or use the prefab's instance ID stored in a serialized mapping, rather than relying on the name property.

**🟠 [medium] No null-guard on GameManager.Instance.OnVictory() call**
- Line 126 calls GameManager.Instance.OnVictory() without a null check. While GameManager is a DontDestroyOnLoad singleton created by GameBootstrap, if the scene is loaded in isolation for testing or if GameManager is destroyed mid-game, this throws a NullReferenceException. Compare this with EconomyManager.Instance.EarnGold (line 121) which is also unguarded.
- 建议: Use GameManager.Instance?.OnVictory() for consistency, matching the pattern used with GameManager.Instance?.ChangeState() in GameSceneLoader.

**🟠 [medium] No guard against concurrent scene loads in GameSceneLoader**
- LoadGameScene starts a coroutine that calls SceneManager.LoadSceneAsync. If called twice before the first load completes, Unity throws an error ('Cannot load a new scene while a load operation is already in progress'). There is no isCurrentlyLoading guard.
- 建议: Add a private bool isLoading flag, check it at the top of LoadGameScene, and set it false when the coroutine completes.

**🟠 [medium] Wave bonus awarded after defeat state**
- EconomyManager.Instance.EarnGold(wave.waveBonus) at line 121 executes unconditionally after the while loop, even if the game was defeated during the wave. The player could accumulate gold after GameManager.OnDefeat() has been called.
- 建议: Check GameManager.Instance.CurrentState == GameState.Playing before awarding the wave bonus.

**🟡 [low] Empty OnGameStateChanged handler**
- OnGameStateChanged (lines 79-82) is subscribed in OnEnable but the body is empty with a comment explaining manual wave start. This is dead code that still incurs EventBus subscription/unsubscription overhead.
- 建议: Remove the subscription and handler entirely, or implement state-dependent behavior (e.g., stop spawning on pause).

**🟡 [low] totalWaves computed property evaluated every access**
- The property 'private int totalWaves => levelConfig != null ? levelConfig.waves.Length : 0;' is evaluated on every read (lines 38, 87). Since levelConfig.waves is a fixed array on a ScriptableObject, caching it would be marginally more efficient and prevent any theoretical mutation during gameplay.
- 建议: Cache totalWaves in Awake() or Start() as a private int field.

### 未实现功能

- **No level restart/reset method on LevelManager**: LevelManager has no method to reset currentWaveIndex to -1, clear aliveEnemyCount, stop running coroutines, and clean state for a restart. The only way to restart a level is to reload the entire scene (LevelResultPanel line 161 calls SceneManager.LoadScene). This prevents implementing in-place restart or retry-from-checkpoint features.
- **No wave auto-start or preparation phase**: Every wave requires a manual button press (StartNextWave). There is no configuration option for auto-starting the first wave, no countdown/preparation phase between waves, and no inter-wave timer. Common tower defense features like 'next wave in X seconds' or 'send wave early' are absent.
- **No way to stop the spawn coroutine externally**: The SpawnWave coroutine has no cancellation mechanism. If the game ends (defeat/victory) during spawn, the coroutine keeps running. There is no StopAllCoroutines or CancellationTokenSource pattern used. LevelManager has no Stop() or CancelWave() method.
- **No difficulty configuration or enemy stat scaling per level**: LevelConfig has no fields for difficulty multipliers (enemy health, speed, count scaling). All enemy stats are defined per-prefab and per-WaveConfig. There is no global difficulty curve or level-specific handicap system.
- **Star rating only based on lives remaining**: Star thresholds (starsOneLivesRemaining, starsTwoLivesRemaining, starsThreeLivesRemaining) only consider remaining lives. No secondary criteria like completion time, gold remaining, or towers placed are evaluated for bonus stars.

### 跨系统问题

- 依赖 EconomyManager: LevelManager calls EconomyManager.Instance.EarnGold (line 121) with no null guard, assuming EconomyManager is always initialized. EconomyManager is created by GameBootstrap and is a DontDestroyOnLoad singleton. Also, EconomyManager's initial gold/lives are set by GameManager using its own hardcoded fields, completely bypassing LevelConfig's per-level economy settings — creating a disconnect where level designers configure gold/lives in LevelConfig but the runtime uses GameManager's values.
- 依赖 GameManager: LevelManager calls GameManager.Instance.OnVictory() (line 126) without a null check. GameManager.OnVictory() also consumes LevelCompletedEvent to persist star data to PlayerPrefs and SaveManager — but GameManager itself never computes stars (that happens in LevelResultPanel), creating a split responsibility where the UI layer handles star calculation and GameManager handles persistence.
- 依赖 EnemyPool: LevelManager.SpawnEnemy uses prefab.name as the pool key (line 141), relying on EnemyPool having registered the same name via GameBootstrap.RegisterPools (line 118). If GameBootstrap has not registered pools before LevelManager starts spawning (race condition in frame 0), Get returns null and falls back to Instantiate, bypassing pooling entirely.
- 依赖 Tutorial (via LevelConfig): LevelConfig bundles a TutorialStepData[] array (line 32), coupling the level data to tutorial content. GameBootstrap.StartGame() reads this from LevelManager.Instance.CurrentLevelConfig.tutorialSteps (line 105). The Level subsystem has no awareness of tutorial lifecycle, but its config shape is dictated by the tutorial system's needs.


---

## Camera 子系统

The CameraController is a single MonoBehaviour (125 lines of logic) handling WASD/arrow-key pan, middle-mouse and right-click drag, edge-scrolling, scroll-wheel zoom, Q/E orbit rotation, touch pan, touch pinch-zoom, position clamping, and a smooth-focus coroutine. It lives alone in the Camera subsystem -- no Cinemachine, no virtual cameras, no camera stack. It directly manipulates `transform.position` and `transform.rotation` in world space. The most serious issues are an inverted pinch-zoom calculation, a hardcoded z-offset in FocusOnPosition that breaks after rotation, the coroutine fighting with the Update input handlers, right-click drag conflicting with TowerPlacer's right-click-to-cancel, and the complete lack of UI raycast checks.

### Bug

**🔴 [critical] Pinch zoom direction is inverted**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\Camera\CameraController.cs`:125
- When the player spreads two fingers (pinch out), `currentMagnitude` exceeds `prevMagnitude`, so `difference = prevMagnitude - currentMagnitude` is negative. This decreases `position.y`, moving the camera DOWN (zoom in). Standard convention is that spreading zooms OUT. Pinching in (bringing fingers together) also produces the wrong result: difference is positive, camera moves UP (zoom out).
- 建议: Change `difference = prevMagnitude - currentMagnitude` to `difference = currentMagnitude - prevMagnitude`, or equivalently change `position.y += difference * pinchZoomSpeed` to `position.y -= difference * pinchZoomSpeed`.

**🔴 [critical] SmoothMoveTo coroutine fights with Update() input handlers**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\Camera\CameraController.cs`:167
- SmoothMoveTo sets `transform.position` every frame via Lerp, but Update() also runs every frame and modifies `transform.position` through keyboard, mouse, and touch handlers. Player input during a focus transition corrupts the camera position. Additionally, calling FocusOnPosition while a previous coroutine is still running starts a second coroutine, and both write to the same transform simultaneously.
- 建议: Store the Coroutine reference from StartCoroutine and stop any existing one before starting a new one. Add a `bool isFocusing` flag and skip all input handling while it is true, or let the focus animation complete before accepting input.

**🟠 [major] FocusOnPosition hardcodes z-offset that breaks after Q/E rotation**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\Camera\CameraController.cs`:173
- `Vector3 end = new Vector3(target.x, transform.position.y, target.z - 10f)` subtracts 10 from world-Z to place the target in view. This assumes the camera always looks toward world -Z. After the player rotates with Q or E, the offset direction is wrong and the target will not be centered in the frame.
- 建议: Compute the offset relative to the camera's current forward direction: `Vector3 offset = -transform.forward * 10f; Vector3 end = new Vector3(target.x + offset.x, transform.position.y, target.z + offset.z);` or better, compute the world position that centers the target on screen using the camera's projection.

**🟠 [major] Right-click drag conflicts with TowerPlacer's right-click-cancel**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\Camera\CameraController.cs`:50
- CameraController starts a drag on Input.GetMouseButtonDown(1). TowerPlacer (line 86-96) uses Input.GetMouseButtonDown(1) to record drag start position and GetMouseButtonUp(1) with a distance threshold to detect a click vs drag for cancellation. When both components are active during tower placement, CameraController consumes the RMB-down event for dragging, so TowerPlacer's cancel-on-click often fails because the camera is already dragging.
- 建议: Remove RMB drag from CameraController (use only MMB), or check `TowerPlacer.IsPlacing` via a reference or event before consuming RMB, or use Unity's InputSystem with action priorities.

**🟠 [major] Edge scrolling fires during mouse drag**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\Camera\CameraController.cs`:79
- HandleMouseInput() runs edge scrolling logic (lines 79-98) unconditionally, even when `isDragging` is true. If the player drags the camera and the cursor reaches a screen edge, both the drag and edge scroll apply movement additively, causing a speed spike.
- 建议: Wrap the edge-scrolling block in `if (!isDragging)`.

**🟡 [minor] `cam` field is assigned but never used**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\Camera\CameraController.cs`:29
- The private field `cam` is initialized via GetComponent or Camera.main in Start() (lines 35-37) but is never read anywhere in the class. Dead code.
- 建议: Remove the field and its initialization in Start().

**🟡 [minor] Scroll zoom does not clamp X/Z position**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\Camera\CameraController.cs`:69
- The scroll-wheel zoom handler (lines 69-76) clamps only the Y axis. It does not call ClampPosition(). If the camera is at an X/Z boundary from a previous frame's unclamped state, the unclamped value persists until the next pan/edge-scroll.
- 建议: Call `ClampPosition()` after setting the zoomed position on line 75.

### 设计问题

**🔴 [high] No UI raycast check before camera operations**
- CameraController does not check EventSystem.current.IsPointerOverGameObject() before processing mouse clicks, edge scrolling, touch, or keyboard input. This means edge scrolling activates when the cursor is over UI panels, and right-click drag starts when clicking UI elements. TowerPlacer correctly checks this (line 68), creating an inconsistency.
- 建议: Add `if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;` at the top of HandleMouseInput and HandleTouchInput.

**🔴 [high] World-space Translate after Q/E rotation produces non-intuitive movement**
- All pan handlers use `transform.Translate(move, Space.World)`. After the player rotates the camera with Q/E, WASD still moves in fixed world N/S/E/W axes rather than camera-relative forward/back/left/right. While this is a deliberate RTS convention, tower defense players often expect camera-relative movement after rotation.
- 建议: Offer a toggle between world-space and camera-relative panning. For camera-relative, use `transform.TransformDirection(move)` or `transform.right`/`transform.forward`.

**🔴 [high] SmoothMoveTo uses raw Lerp with no easing**
- `Vector3.Lerp(start, end, elapsed/duration)` produces strictly linear motion with abrupt start and stop. No acceleration or deceleration curve. The `elapsed/duration` fraction is also unclamped (though Lerp internally clamps).
- 建议: Use `Vector3.SmoothDamp` with a `ref` velocity parameter for smooth acceleration/deceleration, or apply an easing curve (e.g., `Mathf.SmoothStep` or an AnimationCurve) to the lerp factor.

**🟠 [medium] Touch and mouse share the same `dragOrigin` field**
- The `dragOrigin` Vector3 is used by both mouse dragging (line 52) and touch dragging (line 108). On devices that support both input types simultaneously (some laptops, external monitors with touch), they can corrupt each other's state.
- 建议: Use separate `mouseDragOrigin` and `touchDragOrigin` fields.

**🟠 [medium] Hardcoded 0.01f scaling factors obscure effective speed**
- Mouse drag (line 59) multiplies by `panSpeed * 0.01f` and touch drag (line 113) multiplies by `touchDragSpeed * 0.01f`. These arbitrary divisors make the SerializedField values unintuitive to tune (e.g., at panSpeed=20, effective drag speed is 0.2 units/pixel).
- 建议: Remove the 0.01f scaling. Adjust the SerializedField default values so that the raw value matches a meaningful speed (e.g., units per second per 100 pixels of drag).

**🟡 [low] FocusOnPosition has no early-return for already-at-target**
- If FocusOnPosition is called with a position the camera is already at (or very close to), it still starts a coroutine that runs for the full duration.
- 建议: Check `Vector3.Distance(transform.position, end) < threshold` and return early if already at the target.

**🟡 [low] AllowRotation flag checked twice per frame instead of once**
- Lines 151 and 153 each check `if (allowRotation && ...)`. This works correctly but is redundant.
- 建议: Wrap both Q and E checks inside a single `if (allowRotation) { ... }` block.

### 未实现功能

- **No camera pitch (X-axis tilt) control**: The controller only supports Y-axis rotation (Q/E orbit). There is no way to tilt the camera up or down to change the viewing angle, which is common in tower defense games for better tactical awareness.
- **No zoom-to-cursor**: Scroll wheel zoom always moves straight up/down on the global Y axis. It does not zoom toward the cursor position on the ground plane, which would feel more natural and keep the point under the cursor centered.
- **No pan or zoom inertia/momentum**: All camera movement stops instantly when input ends. There is no deceleration curve, velocity damping, or swipe momentum for touch panning.
- **No collision or obstacle avoidance**: The camera clips through terrain, buildings, and other geometry. There is no camera collision system, no follow distance adjustment, and no obstruction handling (e.g., transparency or FOV push-out when occluded).
- **No Cinemachine integration**: Unity's Cinemachine package is not used. No virtual cameras, no blending between camera states, no procedural camera behaviors like framing targets or look-at constraints.
- **No save/restore or camera state presets**: There is no mechanism to save the current camera position/rotation or restore a preset view (e.g., overview angle, base zoom level).
- **No edge-scroll activation delay or threshold**: Edge scrolling activates the instant the cursor touches the border zone, with no hysteresis delay or activation threshold. This can feel too sensitive on high-DPI displays.

### 跨系统问题

- 依赖 TowerPlacer (Tower subsystem): CameraController consumes right-click (Input.GetMouseButtonDown(1)) for drag-panning. TowerPlacer also uses right-click for cancellation-cancel (lines 86-96), recording the down position and checking drag distance on release. When both are active during tower placement, CameraController starts a drag on RMB-down before TowerPlacer can evaluate whether it is a click or drag. The intent to cancel placement is overridden by camera drag.
- 依赖 EventSystem (UI subsystem): CameraController does not check EventSystem.IsPointerOverGameObject() before any input processing. TowerPlacer does check UI (line 68). This means CameraController will pan/zoom/rotate even when the cursor is hovering over a UI panel, while TowerPlacer correctly ignores UI-clicks. The inconsistency means a player interacting with a build menu will also move the camera.
- 依赖 LevelManager (Level subsystem): CameraController clamps position to hardcoded panLimitX/panLimitZ world-space boundaries. The LevelManager defines the actual buildable area via IsInBuildArea(). If the map changes size or orientation, the camera limits must be manually updated to match -- there is no automatic sync between the two boundaries.
- 依赖 External callers of FocusOnPosition: FocusOnPosition provides no completion callback, no cancel mechanism, and no way to check if a focus animation is in progress. External systems cannot react to the camera arriving at the target, nor can they abort a focus transition started by another system.


---

## Audio 子系统

The Audio subsystem consists of a single AudioManager singleton (MonoBehaviour with DontDestroyOnLoad) that manages one BGM AudioSource (loop) and one SFX AudioSource (PlayOneShot). It provides volume control, Play/Stop methods, and auto-creates AudioSource components if missing in Awake. The SettingsPanel UI reads/writes volume preferences via PlayerPrefs and calls AudioManager to apply them. GameBootstrap ensures an AudioManager always exists at runtime. The SceneGenerator adds AudioManager to editor-created scenes. The implementation is functional but has several bugs, design limitations, and missing features typical of a minimal audio system.

### Bug

**🔴 [critical] SFX volume slider has no real-time effect**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\UI\SettingsPanel.cs`:78
- OnSFXVolumeChanged (line 78) saves the value to PlayerPrefs but never calls ApplyVolume(), so the SFX volume change is never sent to AudioManager.SetSFXVolume(). Moving the SFX slider has no audible effect. The SFX volume only updates if ApplyVolume() is triggered via a different path (BGM slider change or mute toggle).
- 建议: Add 'ApplyVolume();' call inside OnSFXVolumeChanged, matching the pattern already used in OnBGMVolumeChanged.

**🟡 [minor] Initial AudioManager volume not synchronized with saved preferences**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\UI\SettingsPanel.cs`:25
- SettingsPanel.Start() calls LoadSettings() (line 25) which sets slider values, then adds value-change listeners (lines 27-36). ApplyVolume() is never called during startup, so AudioManager's AudioSources remain at their default volume of 1.0 regardless of saved PlayerPrefs values. The sliders display the correct saved value, but audio plays at full volume until the user touches a slider or mute toggle.
- 建议: Call ApplyVolume() at the end of Start() after loading settings and adding listeners, or call it at the end of LoadSettings().

**🟠 [major] AudioListener added to AudioManager GameObject duplicates scene AudioListener**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\Core\GameBootstrap.cs`:54
- GameBootstrap adds an AudioListener component to the AudioManager GameObject as a 'fallback listener'. If the scene already has an AudioListener (e.g., on the Camera), Unity will log a warning about multiple AudioListeners and only one will be active. The AudioListener should live on the Camera or a dedicated GameObject, not the AudioManager.
- 建议: Remove the AudioListener.AddComponent call from GameBootstrap. Ensure each scene has exactly one AudioListener on the main camera.

### 设计问题

**🔴 [high] Single SFX AudioSource limits overlapping sounds**
- PlaySFX uses PlayOneShot on a single sfxSource. Unity's PlayOneShot has a hard internal limit (~32 simultaneous voices) and older versions may drop sounds sooner. With rapid-fire tower attacks, projectile impacts, and UI sounds, overlapping SFX will be silently dropped. There is no AudioSource pool.
- 建议: Implement an SFX AudioSource pool (e.g., a Queue of AudioSources) or use an AudioMixer group with a pooled approach. Instantiate AudioSources on demand and recycle them.

**🔴 [high] SetupSources does not configure pre-assigned AudioSources**
- SetupSources() only sets loop/playOnAwake on AudioSources it creates. If AudioSources are pre-assigned in the prefab/Inspector (not null), their settings are left as-is. A pre-assigned bgmSource with loop=false would not loop, breaking BGM behavior silently.
- 建议: Always apply required settings (bgmSource.loop = true, bgmSource.playOnAwake = false, sfxSource.playOnAwake = false) regardless of whether the source was pre-assigned or created.

**🟠 [medium] No AudioMixer integration**
- The system controls volume directly on AudioSource components. There is no AudioMixer asset, no mixer groups, no snapshots, and no bus structure. This limits the ability to apply effects (reverb, low-pass on pause), duck BGM during SFX, or transition between snapshots (e.g., menu vs gameplay). The SettingsPanel's comment 'Don't double-attenuate' implies Awareness that an AudioMixer ought to exist, but it does not.
- 建议: Create an AudioMixer asset with BGM and SFX buses. Route AudioSources through mixer groups. Control volume via exposed mixer parameters (SetFloat) instead of directly on AudioSource.volume.

**🟠 [medium] BGM has no crossfade or transition support**
- PlayBGM immediately replaces the current clip and calls Play(). There is no crossfade, no volume fade-out/fade-in, and no resume capability. This produces abrupt audio transitions during scene changes or game state changes.
- 建议: Add coroutine-based crossfade methods that tween volume of old clip down and new clip up over a configurable duration.

**🟡 [low] No volume mute or master volume on AudioManager itself**
- Mute functionality is entirely delegated to the SettingsPanel UI. If AudioManager is used from code without the SettingsPanel (e.g., cutscenes, menus), there is no way to mute all audio or set a master volume without accessing individual sources.
- 建议: Add MasterVolume, MuteBGM, MuteSFX properties/methods to AudioManager, and persist them internally or via PlayerPrefs.

**🟡 [low] Volume setter methods silently ignore null sources**
- SetBGMVolume and SetSFXVolume guard with 'if (source != null)' but silently return if the source is null. This masks initialization-order bugs where methods are called before Awake runs.
- 建议: Log a warning when volume is set on a null source to help catch ordering issues during development.

### 未实现功能

- **SFX AudioSource pool**: No mechanism to handle overlapping SFX beyond what a single AudioSource.PlayOneShot provides. Rapid-fire tower attacks, multiple projectile impacts, and UI sounds will overlap and be dropped.
- **Volume persistence in AudioManager**: Volume preferences are saved/loaded only through SettingsPanel's PlayerPrefs calls. AudioManager itself does not load saved volumes on startup, so audio plays at 1.0 until the settings panel initializes and applies values.
- **BGM crossfade/pause/resume**: No ability to smoothly transition between BGM tracks, pause and resume background music, or fade out during scene loads.
- **AudioClip caching and asset management**: No centralized registry of audio clips. Each caller (TowerBase, TowerAttack, ProjectileBase) holds direct references to AudioClips on their config ScriptableObjects. There is no preloading, memory management, or prioritization of audio assets.
- **Spatial/3D audio support**: All sounds play as 2D through the AudioManager. Projectile impacts and tower attacks at different positions in the world do not use spatial blend, so there is no positional audio.

### 跨系统问题

- 依赖 GameBootstrap: Every caller (TowerBase, TowerAttack, ProjectileBase, SettingsPanel) guards AudioManager.Instance with a null check. If GameBootstrap fails to create the AudioManager (e.g., initialization order changes or the boot scene is skipped), all audio is silently dropped — no warning, no log, no fallback. This null-check pattern makes audio failures invisible during development.
- 依赖 SettingsPanel: SettingsPanel directly reads AudioManager.Instance and bypasses any abstraction layer. GameBootstrap explicitly states that missing AudioManager 'causes NRE in TowerAttack, ProjectileBase, TowerBase otherwise' (GameBootstrap.cs line 49), revealing that these subsystems were originally written without null checks and had them retrofitted — meaning audio calls were crashing before the guard was added. This suggests an incomplete retrofitting: the guards exist but audio being missing is not handled gracefully (no fallback, no logging).


---

## UI 子系统

The UI subsystem consists of 10 MonoBehaviour components spanning the full game loop: build menu (tower selection from LevelConfig filter, preview info, placement initiation), tower info panel (stat display, upgrade/sell), level result (victory/defeat stars, scene transitions), level select (grid with stars, unlock logic, dual PlayerPrefs+SaveManager storage), main menu (runtime button wiring from scene hierarchy), settings panel (BGM/SFX/mute/fullscreen/quality), and four HUD widgets (gold with lerp animation, lives with low-health color, wave counter with alert banner, speed toggle). All components use EventBus heavily for cross-system communication. The code is structurally organized but has several definite bugs: SFX slider changes are never applied to AudioManager, quality level preference is saved but never loaded, fullscreen state is not persisted, and preview cost in BuildMenuPanel uses the static config value instead of the dynamic EconomyManager cost. The dual-storage pattern in LevelSelectUI (PlayerPrefs + SaveManager) is fragile dead code since GameManager already handles persistence. Several null-guard gaps exist in HUD Awake methods.

### Bug

**🔴 [critical] SFX volume slider changes are never applied to AudioManager**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\UI\SettingsPanel.cs`:81
- OnSFXVolumeChanged (line 81-82) calls PlayerPrefs.SetFloat for the SFX volume but never calls ApplyVolume(). As a result, dragging the SFX slider updates PlayerPrefs but does not route the new volume to AudioManager.SetSFXVolume(). The change only takes effect if the BGM slider or mute toggle is subsequently adjusted, because those handlers do call ApplyVolume().
- 建议: Add a call to ApplyVolume() at the end of OnSFXVolumeChanged.

**🟠 [major] Quality level preference is saved but never loaded**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\UI\SettingsPanel.cs`:64
- OnQualityChanged (line 113-115) writes PlayerPrefs.SetInt('QualityLevel', index), but LoadSettings (line 64) reads QualitySettings.GetQualityLevel() directly instead of consulting PlayerPrefs first. On next game launch, the quality dropdown resets to Unity's default regardless of what the player chose.
- 建议: Replace qualityDropdown.value = QualitySettings.GetQualityLevel() with reading from PlayerPrefs: int savedQuality = PlayerPrefs.GetInt('QualityLevel', QualitySettings.GetQualityLevel()); qualityDropdown.value = savedQuality; QualitySettings.SetQualityLevel(savedQuality);

**🟠 [major] Fullscreen toggle state is not persisted between sessions**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\UI\SettingsPanel.cs`:107
- OnFullscreenChanged (line 107-109) applies Screen.fullScreen = isFullscreen immediately but never saves the preference to PlayerPrefs. On next launch, LoadSettings reads Screen.fullScreen (which reflects Unity's internal default, not the user's last choice), so the toggle can be out of sync with the player's preference.
- 建议: Add PlayerPrefs.SetInt('Fullscreen', isFullscreen ? 1 : 0) in OnFullscreenChanged, and read it in LoadSettings instead of Screen.fullScreen.

**🟠 [major] Preview cost in BuildMenuPanel shows static cost instead of dynamic EconomyManager cost**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\UI\BuildMenuPanel.cs`:161
- ShowTowerPreview (line 161) displays option.cost (the fixed value from the TowerOption[] serialized array). However, the actual purchase cost is retrieved from EconomyManager.Instance.CostConfig.GetTowerCost() via GetTowerCost(index) at line 146. If a cost override exists in the config, the preview shows a different amount than what the player actually pays.
- 建议: Change ShowTowerPreview to accept and display the dynamic cost: pass GetTowerCost(index) as a parameter and display that instead of option.cost.

**🟠 [major] TowerInfoPanel upgrade/sell silently fails when TowerUpgrade component is missing**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\UI\TowerInfoPanel.cs`:122
- OnUpgrade (line 122-128) and OnSell (line 131-139) check if towerUpgrade != null but provide no feedback when it is null. If a tower lacks the TowerUpgrade component, clicking upgrade or sell does nothing silently, which is confusing. Furthermore, OnTowerSelected (line 58-66) unconditionally fetches TowerUpgrade via GetComponent<TowerUpgrade>(), so it will be null for any tower that doesn't have the component.
- 建议: Add a Debug.LogWarning when towerUpgrade is null, or disable upgrade/sell buttons when the component is missing.

**🟡 [minor] HUD_Gold/Lives/WaveInfo Awake can throw NullReferenceException if serialized reference is null and fallback GetComponent also fails**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\UI\HUD_Gold.cs`:19
- HUD_Gold.Awake (line 19-21) does: if (goldText == null) goldText = GetComponent<TextMeshProUGUI>(); goldText.text = 'Gold: 0'; If both the serialized goldText and GetComponent fail (TextMeshProUGUI is on a child, not the same GameObject), goldText is still null and goldText.text throws NRE. Identical patterns exist in HUD_Lives.Awake (line 15-17) and HUD_WaveInfo.Awake (line 15-17).
- 建议: Guard the assignment with if (goldText != null) before accessing .text in Awake.

### 设计问题

**🔴 [high] LevelSelectUI dual storage (PlayerPrefs + SaveManager) is fragile dead code**
- LevelSelectUI.LoadProgress reads from PlayerPrefs first with a fallback to SaveManager, and writes to both on save. However, GameManager.OnLevelCompleted (the DontDestroyOnLoad singleton) already persists progress to both stores. LevelSelectUI's own OnLevelCompleted handler is dead code because it lives in the LevelSelect scene and never receives events from gameplay. The dual-read fallback can cause data loss: if PlayerPrefs has 0 and SaveManager's deserialization fails, progress is lost entirely because both sources return 0.
- 建议: Remove the LevelSelectUI subscription to LevelCompletedEvent entirely. Let it read-only from PlayerPrefs (which GameManager writes). Remove the SaveManager dual-write path from LevelSelectUI; centralize all persistence in GameManager.

**🔴 [high] SettingsPanel.SaveSettings is a no-op that creates a false sense of safety**
- SaveSettings() (line 67-70) only calls PlayerPrefs.Save(), it does not write any values itself; the individual OnXxxChanged handlers already write to PlayerPrefs immediately on change. This misleads readers into thinking Close() is the persistence point when values are actually persisted eagerly. Additionally, if the panel is deactivated via any code path other than Close() (e.g. MainMenu.OnCloseSettings), SaveSettings is never called and the PlayerPrefs memory cache may be lost on a crash.
- 建议: Either remove SaveSettings entirely and rely on the per-handler PlayerPrefs.Set calls plus an explicit PlayerPrefs.Save after each Set, or restructure so that Close() is the single exit point and all changes are batched.

**🟠 [medium] MainMenu.FindAndWireButton uses expensive full-hierarchy transform search**
- FindAndWireButton iterates all transforms in the Canvas (GetComponentsInChildren<Transform>(true)) to find buttons by GameObject name. This is called 3 times in Start and searches the full hierarchy each time. The parent-fallback heuristic (line 40-50) can match the wrong button if children share names. This pattern exists because scene YAML button onClick fields are left empty.
- 建议: Use [SerializeField] private Button[] references wired in the Inspector, or a single serialized list of Button/action pairs. Eliminate the runtime name-based search entirely.

**🟠 [medium] HUD_SpeedControl uses legacy UnityEngine.UI.Text instead of TextMeshProUGUI**
- All other UI components consistently use TextMeshProUGUI for text, but HUD_SpeedControl.speedText is typed as UnityEngine.UI.Text. This inconsistency means it uses a different font system and cannot benefit from TMP features (rich text, SDF, styling).
- 建议: Change the field type to TextMeshProUGUI and update the Start/UpdateSpeedDisplay methods accordingly.

**🟠 [medium] LevelResultPanel initial display race between OnEnable and Start**
- LevelResultPanel.OnEnable subscribes to GameStateChangedEvent, but Start sets panelRoot.SetActive(false). If a GameStateChangedEvent is published between OnEnable and Start (e.g. from an earlier Awake), the panel briefly appears before Start hides it. Order of execution guarantees OnEnable fires before Start in the same frame, but not relative to other objects.
- 建议: Initialize panelRoot to inactive in Awake before subscribing in OnEnable, or subscribe in Start after the initial state is set.

**🟡 [low] BuildMenuPanel.OnTowerSelected calls ShowTowerPreview before Hide, but preview is inside panelRoot**
- ShowTowerPreview sets text fields that are presumably children of panelRoot. The very next line calls Hide() which deactivates panelRoot, making the preview text invisible. The preview text is set but never visible because the panel is hidden immediately. This does not cause a bug but is misleading code — either the preview elements are outside panelRoot (contradicting the naming) or the text assignments are wasted work.
- 建议: If the preview panel is independent, extract it to a separate serialized root. Otherwise, inline the text assignment into a single helper called only when the panel will remain visible.

### 未实现功能

- **Locked level buttons show no tooltip or requirement info**: LevelSelectUI.GenerateLevelButtons sets locked buttons to non-interactable with a lock emoji text, but provides no tooltip or subtext explaining what is needed to unlock (e.g. 'Requires 1 star on Level X'). The player has no way to know why a level is locked.
- **Defeat result panel does not offer a 'Continue' or 'Watch Ad to Continue' option**: LevelResultPanel.ShowDefeat only shows retry/menu buttons. There is no option to continue after defeat (e.g., spending currency to revive with partial resources), which is common in the genre.
- **Settings quality dropdown has no 'Apply' confirmation**: QualitySettings.SetQualityLevel(index, true) is called immediately on dropdown change with the expensive-apply flag. There is no confirmation step or preview. If the change causes a resolution switch that makes the UI unreadable, the player has no way to revert.
- **HUD_SpeedControl only supports 2 speed levels (1x, 2x)**: The speedLabels array contains only two entries. Many tower defense games support 3 speed levels (1x/2x/3x) or a continuous speed slider. This is a deliberate design choice but limits player control.

### 跨系统问题

- 依赖 EventBus (static singleton): Every UI component subscribes to EventBus events in OnEnable and unsubscribes in OnDisable. Because EventBus stores strong delegates, a UI element that is destroyed without OnDisable firing (e.g. scene unload) will leak a delegate reference, preventing GC of the entire component. All 10 UI files follow this subscription pattern, making the whole subsystem vulnerable to delegate leaks.
- 依赖 EconomyManager (singleton): BuildMenuPanel, TowerInfoPanel, LevelResultPanel, HUD_Gold, and HUD_Lives all access EconomyManager.Instance directly, often without null checks. If EconomyManager is not initialized before these components' Start/Awake, they display default/zero values and never refresh until a gold/lives change event fires. HUD_Gold and HUD_Lives are particularly fragile because their Awake methods assume the TMP reference resolves immediately.
- 依赖 GameManager (DontDestroyOnLoad singleton): HUD_SpeedControl calls GameManager.Instance?.SetGameSpeed(). LevelResultPanel depends on LevelManager.Instance and, indirectly, on GameManager to trigger state transitions. If GameManager is missing or loaded out of order, the speed toggle silently fails and result panels may not trigger.
- 依赖 TutorialManager (optional singleton): BuildMenuPanel (line 115) and TowerInfoPanel (line 127) call Tutorial.TutorialManager.Instance?.OnBuildMenuOpened() / OnActionCompleted() with null-conditional operators. This creates an optional but untestable dependency: behavior changes when a TutorialManager is present in the scene, but there is no interface or abstraction to mock this for testing.
- 依赖 LevelManager (singleton): BuildMenuPanel.InitializeButtons reads LevelManager.Instance.CurrentLevelConfig.availableTowerTypes to filter the build grid. LevelResultPanel.GetCurrentLevelIndex and GetNextLevelSceneName depend on LevelManager.Instance.CurrentLevelConfig. If LevelManager is not ready during Start, the tower grid shows all options and the result panel uses fallback index 0.


---

## Tutorial 子系统

The Tutorial subsystem consists of three classes: TutorialManager (monobehaviour singleton driving step logic via EventBus subscriptions), TutorialOverlay (fade-in/out, arrow pulse, highlight mask), and TutorialStep (serializable data). TutorialManager converts TutorialStepData[] from LevelConfig into internal steps, advances through them on trigger events, and shows instructions via the overlay. The code has several critical runtime bugs — most notably, OnActionCompleted() advancing steps whose trigger type does not match the completed action, and four event handlers that never call OnActionCompleted() at all, leaving their steps permanently stuck. Multiple auto-advance coroutines can stack, skipping steps. The unused displayTime field and two unhandled trigger types (OnFirstEnemySpawned, OnCustom) indicate semi-finished design. HighlightTarget only works with UI elements, silently failing for 3D scene objects.

### Bug

**🔴 [critical] OnActionCompleted advances the step unconditionally, ignoring trigger type mismatch**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\Tutorial\TutorialManager.cs`:144
- OnActionCompleted() checks only waitForAction, never verifying that the completed action matches the current step's triggerType. This means placing a tower, upgrading, opening the build menu, or selecting a tower can advance a step whose trigger is, e.g., OnFirstEnemyKilled, causing premature progression and skipping the intended condition entirely.

**🔴 [critical] Four event handlers never call OnActionCompleted, leaving waitForAction steps permanently stuck**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\Tutorial\TutorialManager.cs`:155
- OnEnemyKilled, OnWaveStarted, OnWaveCompleted, and OnGoldChanged handlers call only CheckTrigger() and never call OnActionCompleted(). If a step triggered by OnFirstEnemyKilled, OnWaveStarted, OnWaveCompleted, or OnGoldReached has waitForAction = true, there is no mechanism to advance past it — the step remains shown forever with no path to completion.

**🟠 [major] Duplicate auto-advance coroutines can stack when the same event fires multiple times**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\Tutorial\TutorialManager.cs`:124
- ShowStep() starts a new AutoAdvance coroutine each time it runs but never stops an existing one. If an event fires twice before the delay elapses (e.g., two tower placements 1 second apart with a 2-second autoContinueDelay), two coroutines run in parallel. The first calls AdvanceStep() and completes the step; the second then calls AdvanceStep() again, skipping the next step entirely. There is no completed guard inside the coroutine itself.

**🟠 [major] Event-triggered steps with waitForAction true are re-shown on every matching event**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\Tutorial\TutorialManager.cs`:187
- CheckTrigger() checks !step.completed, but completed is only set to true inside AdvanceStep(). Since ShowStep() never sets completed = true, a step triggered by an event (e.g., OnTowerPlaced) will be shown again every time the same event fires, as long as AdvanceStep() has not yet been called. This means tutorial instructions can flicker or re-appear repeatedly.

**🟡 [minor] HighlightTarget silently fails for non-UI (3D scene) objects**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\Tutorial\TutorialOverlay.cs`:115
- HighlightTarget calls GetComponent&lt;RectTransform&gt;() on the found GameObject. 3D scene objects have Transform, not RectTransform — the cast returns null. highlightMask.gameObject.SetActive(true) still executes, showing the mask at its default position/size (likely 0,0) instead of at the intended world object. No warning or error is logged.

**🟡 [minor] Auto-advance coroutine not stopped when tutorial completes or step changes**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\Tutorial\TutorialManager.cs`:127
- CompleteTutorial() and AdvanceStep() do not stop any running AutoAdvance coroutine. If a coroutine is pending when the tutorial ends, it will still fire but hit the tutorialActive guard at the top of AdvanceStep(). While not a crash, this is a resource leak and indicates the coroutine should be tracked and stopped.

### 设计问题

**🔴 [high] CheckTrigger only inspects the current step — no lookahead or multi-step matching**
- CheckTrigger matches the incoming event type against exactly the current step. There is no scan-forward logic, so if a step is somehow skipped or the current step's trigger never fires, subsequent steps are unreachable even if their trigger conditions are met. The system assumes linear, in-order step progression with no failure recovery.

**🟠 [medium] displayTime field is dead code — copied from data but never read**
- TutorialStep.displayTime is assigned during StartTutorial but never referenced by TutorialManager or TutorialOverlay. The overlay uses autoContinueDelay for timing. This field is either vestigial or represents a half-implemented feature where an instruction should auto-hide after displayTime seconds even without advancing to the next step.

**🟠 [medium] TutorialStep.completed is publicly settable, risking external corruption**
- The completed field is public. Any external code could set it to true or false, breaking the step sequencing. It should be internal with controlled write access via TutorialManager.

**🟠 [medium] OnTowerPlaced/OnTowerUpgraded handlers call CheckTrigger before OnActionCompleted, causing a redundant ShowStep for the same event**
- In handlers that call both CheckTrigger and OnActionCompleted (OnTowerPlaced, OnTowerUpgraded, OnBuildMenuOpened, OnTowerSelected), CheckTrigger shows the step, then OnActionCompleted immediately advances past it for waitForAction steps. This means ShowStep runs and the overlay briefly flashes the instruction before the step is completed — the instruction is visible for only one frame, which is likely unintended for waitForAction steps.

**🟡 [low] Overlay.ShowInstruction runs gameObject.SetActive(true) unconditionally at start**
- ShowInstruction calls gameObject.SetActive(true) even if all sub-elements are null. While MonoBehaviour methods are technically safe, calling this on an already-active GameObject repeatedly is redundant and bypasses the null-guarded element activations below.

**🟡 [low] No safety check for null overlay prefab or canvas in StartTutorial**
- If tutorialOverlayPrefab or uiCanvas is null, the overlay is never instantiated, but the tutorial still runs (steps are tracked, events fire). ShowStep silently skips overlay calls via null checks, but the player sees no visual feedback. A Debug.LogError would help identify misconfiguration.

### 未实现功能

- **Trigger types OnFirstEnemySpawned and OnCustom are never handled**: The TutorialTriggerType enum defines OnFirstEnemySpawned and OnCustom, but TutorialManager has no event handler for OnFirstEnemySpawned (no EnemySpawnedEvent subscription exists in EventBus) and no dispatch mechanism for OnCustom. Steps configured with these trigger types will never show.
- **No tutorial skip or restart functionality**: There is no public method to skip the current tutorial or restart it from the beginning. CompleteTutorial() is internal and only called when steps are exhausted. Players cannot dismiss the tutorial early, and developers cannot easily reset it for testing.
- **No 3D scene object highlighting**: HighlightTarget uses GameObject.FindGameObjectWithTag + GetComponent<RectTransform>, limiting highlights to UI elements. The subsystem cannot highlight 3D towers, enemies, or level geometry. This is a significant gap for a tower defense game where most interactive objects live in world space.
- **No tutorial completion persistence**: The system never saves whether a tutorial has been completed. Each level restart re-runs the full tutorial. There is no mechanism to mark a tutorial as done and skip it on subsequent playthroughs.
- **displayTime field has no effect**: TutorialStep.displayTime is serialized and copied from LevelConfig data, but neither TutorialManager nor TutorialOverlay ever reads it. The overlay does not implement an auto-hide timeout independent of step advancement, so this field is purely decorative.

### 跨系统问题

- 依赖 EventBus (Core): TutorialManager subscribes to 6 EventBus event types in OnEnable and unsubscribes in OnDisable. If EventBus is cleared (EventBus.Clear()) while the tutorial is active — e.g., during a scene transition — subscriptions are lost silently, and no further trigger events will be received, freezing the tutorial mid-way. The manager does not defend against this.
- 依赖 LevelConfig.tutorialSteps (Level): TutorialManager.StartTutorial accepts TutorialStepData[] that originates from LevelConfig. If LevelConfig.hasTutorial is true but tutorialSteps is null or empty, StartTutorial silently produces an empty step list and immediately calls CompleteTutorial via AdvanceStep, which may cause unexpected TutorialCompletedEvent emissions. No validation is performed at the call site.
- 依赖 Overlay Prefab + Canvas: TutorialManager requires a tutorialOverlayPrefab and uiCanvas reference assigned in the Inspector. If either is missing, the overlay is never instantiated and the tutorial runs silently (no visual instruction, no highlight, no arrow). The prefab must have a TutorialOverlay component; there is no fallback or error logged if it is missing.
- 依赖 EnemySpawnedEvent (missing): The OnFirstEnemySpawned trigger type exists in the enum but there is no EnemySpawnedEvent defined in EventBus and no OnEnemySpawned handler in TutorialManager. Steps using this trigger type can never be reached unless both an event and a handler are added.


---

## Editor 子系统

The Editor Tools subsystem provides a one-click project setup wizard with 4 generator modules (ConfigGenerator, PrefabGenerator, SceneGenerator) plus two fixer utilities (InputFixer, MainMenuButtonFixer). The subsystem is ambitious and functional in isolation but contains a critical ordering dependency that causes a runtime soft-lock: WaveConfigs store direct enemy prefab references that are created before the prefabs exist, leaving all ~45+ enemy groups with null prefabs. This combines with a bug in LevelManager where aliveEnemyCount is incremented even when SpawnEnemy returns early for a null prefab, causing waves to never complete. Additional issues include a broken level unlock chain for Level 2, disabled tower placement obstacle detection, and three redundant button-wiring mechanisms that conflict with each other.

### Bug

**🔴 [critical] WaveConfig enemyPrefab is null, causing game soft-lock after first wave**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\Editor\ConfigGenerator.cs`:158
- ConfigGen.CreateAll() runs before PrefabGen.All() in the FULL AUTO SETUP flow. CreateWaveConfigs() calls GetEnemyPrefab() which loads prefab assets from Assets/Art/Prefabs/ that do not exist yet, returning null for every enemy group across all ~45+ wave configs. At runtime, LevelManager.SpawnEnemy(null, type) returns early (line 138 guard), but aliveEnemyCount is still incremented (line 113) in SpawnWave. The wave completion loop while (aliveEnemyCount > 0) yield return null then waits forever because no enemies were actually spawned and aliveEnemyCount never decrements. The game soft-locks after clicking START WAVE.
- 建议: Re-order execution so that PrefabGen.All() runs before ConfigGen.CreateWaveConfigs(), or add a ConfigGen.LinkEnemyPrefabs() step that runs after PrefabGen and repopulates the enemyPrefab references on all existing WaveConfig assets.

**🟠 [major] Level 2 previousLevelIndex is off by one, breaking level unlock chain**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\Editor\ConfigGenerator.cs`:92
- Level 2 gets lc.previousLevelIndex = idx - 2 = 0, but Level 1 has levelIndex = 1. The value 0 does not correspond to any level (levels are 1-indexed), so the unlock-from-previous mechanism for Level 2 will fail to find Level 1. Levels 3-5 (indices 1-3) correctly reference levels 2-4 respectively.
- 建议: Change line 92 to `lc.previousLevelIndex = idx > 1 ? idx - 1 : -1;` so Level 2 references Level 1 (index 1) and Level 1 has no previous level (-1).

**🟠 [major] Tower placement obstacle detection is completely disabled**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\Editor\SceneGenerator.cs`:293
- TowerPlacer.obstacleLayer is set to SerializedProperty.intValue = 0, which produces a LayerMask with no layers selected (bitmask 0). Physics.OverlapSphere(position, 1f, 0) in TowerPlacer.IsValidPlacement always returns zero colliders, making the obstacle check pass unconditionally. Towers can be placed overlapping each other. Additionally, since tower prefabs retain their primitive CapsuleCollider, they could interfere with each other or with enemy physics.
- 建议: Set obstacleLayer to a meaningful layer bitmask. Create a custom 'Tower' or 'Obstacle' layer and assign towers to it, or set it to include the Default layer (intValue = 1) where towers reside, then remove the CapsuleCollider from tower prefabs during creation.

**🟡 [minor] MainMenu Settings button wired to null action**
- 文件: `D:\Desktop\gitee\my_tower_defense\Assets\_Game\Editor\SceneGenerator.cs`:47
- CreateButton for 'SettingsBtn' is called with null as the UnityAction parameter. The button exists in the scene but its onClick has no listeners. It only works at runtime because MainMenu.Start() auto-wires buttons by name lookup (line 15 of MainMenu.cs), which redundantly overwrites onClick. If the MainMenu component were missing or failed to run, the Settings button would be non-functional.
- 建议: Pass a lambda referencing MainMenu.OnOpenSettings, or remove the lambda approach entirely and rely solely on MainMenu.Start() auto-wiring for all buttons.

### 设计问题

**🔴 [high] Three redundant button wiring mechanisms that conflict**
- SceneGenerator.CreateMainMenu wires buttons via inline C# lambdas passed to CreateButton (lines 46-55). MainMenu.Start() auto-wires buttons by searching transforms by name and adding listeners (MainMenu.cs lines 13-18). MainMenuButtonFixer uses reflection to re-wire buttons at edit time (MainMenuButtonFixer.cs lines 33-35). Only the MainMenu.Start() approach has lasting effect -- the SceneGen lambdas are immediately overwritten by Start(), and MainMenuButtonFixer is unnecessary editor-only code. This is confusing, adds maintenance burden, and indicates the scene generator should wire to MainMenu component methods directly.
- 建议: Remove lambdas from SceneGenerator.CreateMainMenu button creation. Remove MainMenuButtonFixer entirely. If MainMenu.Start() auto-wiring is reliable, use that as the sole mechanism. Otherwise have SceneGen use SerializedObject to set up button onClick persistence via the UnityEvent serialization.

**🔴 [high] WaveConfig/EnemyGroup enemyPrefab field populated at wrong time due to ordering dependency**
- The FULL AUTO SETUP sequence is: ConfigGen.CreateAll() -> SceneGen.CreateAll() -> PrefabGen.All(). ConfigGen.CreateAll() calls CreateWaveConfigs() which sets enemyPrefab on each EnemyGroup via GetEnemyPrefab(), but the prefab assets don't exist yet because PrefabGen hasn't run. Every EnemyGroup serializes null. ConfigGen should either create prefabs first or store only the EnemyType enum and let the runtime resolve the prefab from the pool, avoiding this ordering trap entirely.
- 建议: Eliminate enemyPrefab from EnemyGroup and always resolve through EnemyPool by EnemyType key. The PoolManager approach is more robust and avoids storing direct GameObject references that can stale.

**🔴 [high] Tower prefabs retain CapsuleCollider from Cylinder primitive**
- CreateTowerPrefabs uses GameObject.CreatePrimitive(PrimitiveType.Cylinder) which comes with a default CapsuleCollider. This collider is never removed or made into a trigger on the tower prefab. At runtime, placed towers have physics colliders that can interfere with enemy navmesh/pathfinding, block tower overlap detection, and cause unwanted physics interactions. The TowerPlacer disables preview tower colliders but the placed towers keep them enabled.
- 建议: Destroy the CapsuleCollider component immediately after creating the primitive cylinder, or add go.GetComponent().enabled = false or set isTrigger = true if range detection is desired.

**🟠 [medium] Placement preview materials use UI/Default shader on 3D objects**
- SceneGenerator.CreateLevel creates validPlacementMaterial and invalidPlacementMaterial using Shader.Find('UI/Default'), which is an unlit screen-space shader designed for UI Image rendering. TowerPlacer.SetPreviewMaterials applies these materials to the preview tower's Renderers. When used on 3D geometry (cylinders/spheres), the UI/Default shader may not render correctly in world space, potentially making the placement ghost invisible or visually incorrect.
- 建议: Use Shader.Find('Standard') or Shader.Find('Unlit/Color') with appropriate transparency (RenderMode.Fade) for placement preview materials so they render correctly in 3D world space.

**🟠 [medium] All enemy groups in a wave share the same count and spawnInterval**
- The ConfigGenerator tuple for CreateWaveConfigs stores a single count and interval per wave (5 fields: level, waveNum, name, bonus, groups, t0, t1, t2, count, interval). All 2-4 enemy groups in the wave get the same count and spawnInterval values. This prevents varied group compositions (e.g., 5 basics at 1s followed by 3 fast at 0.5s), limiting wave design to uniform groups.
- 建议: Restructure the data tuple to specify per-group counts and intervals, e.g., using nested tuples or a separate data class per wave entry.

**🟠 [medium] EnemyPool and ProjectilePool added but not configured for initialization**
- SceneGenerator creates EnemyPool and ProjectilePool GameObjects with the component but does not call any initialization. The pools rely on GameBootstrap.RegisterPools() to call RegisterEnemy/Register for each prefab. If GameBootstrap doesn't run (e.g., scene loaded directly without full bootstrap), pools have zero registered prefabs and Get() returns null, causing silent failures in SpawnEnemy.
- 建议: Either pre-populate the pools during scene generation via SerializedObject to set initial prefab registrations, or ensure GameBootstrap is always present and runs before any enemy/projectile spawning.

**🟡 [low] Tags 'Enemy', 'Base', 'SpawnPoint', 'Waypoint' used without validation**
- Objects in generated scenes have tags set via code (e.g., go.tag = 'Enemy'). If these tags do not exist in ProjectSettings/TagManager, Unity silently fails to assign them (or logs a warning). The InputFixer addresses input handling but no fixer handles missing tags.
- 建议: Add a TagFixer utility similar to InputFixer that programmatically adds required tags to ProjectSettings if missing, and include it in the FULL AUTO SETUP flow.

### 未实现功能

- **No post-generation cross-reference validation**: After FULL AUTO SETUP, the wizard displays 'Done' with no verification that generated WaveConfigs have non-null enemy prefabs, TowerConfigs have non-null projectile prefabs, or scene GameObject references point to valid assets. A user who skips steps or runs them out of order gets no feedback until runtime errors occur.
- **No Input System package installation**: InputFixer sets ENABLE_INPUT_SYSTEM and ENABLE_LEGACY_INPUT_MANAGER scripting defines and sets ActiveInputHandler to Both, but never installs the Input System package via Unity Package Manager. If the package is not installed, these defines alone cannot activate the Input System, and the 'Both' setting in InputManager may be ineffective.
- **No layer/tag creation step**: Tags 'Enemy', 'Base', 'SpawnPoint', 'Waypoint' and custom layers for TowerPlacer placement detection are never created in ProjectSettings. The generators assume they exist, but a fresh project may lack them.

### 跨系统问题

- 依赖 PrefabGenerator (Assets/_Game/Editor/PrefabGenerator.cs): ConfigGenerator.CreateWaveConfigs() calls GetEnemyPrefab() which loads from paths like 'Assets/Art/Prefabs/Enemy_Basic.prefab'. These assets are created by PrefabGenerator, which runs later in the FULL AUTO SETUP flow. The dependency fails silently: all enemyPrefab references become null. Fixing this requires either reordering execution (Prefabs before Configs) or adding a separate linking step.
- 依赖 Runtime component field names (TowerBase, TowerPlacer, LevelManager, BuildMenuPanel, LevelSelectUI, GameBootstrap, SettingsPanel): SceneGenerator and PrefabGenerator use SerializedObject.FindProperty() with string field names ('firePoint', 'rangeIndicator', 'towerConfig', 'groundLayer', 'obstacleLayer', 'levelButtonContainer', 'panelRoot', 'enemyPrefabs', 'projectilePrefabs'). Any rename in the runtime component silently breaks the generator without a compile-time error.
- 依赖 ProjectSettings/TagManager: Generated objects have tags set to 'Enemy', 'Base', 'SpawnPoint', 'Waypoint'. These tags must exist in the Unity project's TagManager. If not assigned, objects may not be found by tag-based lookups at runtime (e.g., tower tag checks, enemy detection).
- 依赖 GameBootstrap.RegisterPools() runtime execution: SceneGenerator creates EnemyPool and ProjectilePool GameObjects but never populates them. The pool registration depends entirely on GameBootstrap.Start() calling RegisterPools(), which iterates its enemyPrefabs/projectilePrefabs arrays. If GameBootstrap is not present in the scene (e.g., a scene started independently), pools have zero registered prefabs and Get() returns null.
- 依赖 LevelManager.SpawnWave aliveEnemyCount increment logic: SpawnWave increments aliveEnemyCount BEFORE confirming the enemy was spawned (line 112-113 of LevelManager.cs). SpawnEnemy returns early if prefab is null (line 138), but the counter was already incremented. This coupling between generators (producing null prefabs) and runtime logic (unconditional count increment) creates a soft-lock scenario that neither side handles defensively.

---

## 优先级排序

| 优先级 | 问题 | 子系统 | 描述 |
|--------|------|--------|------|
| 🔴 critical | EventBus subscription leaks on re-enable causing duplicate handler invocation | Core | EventBus.Subscribe uses Delegate.Combine which appends to the existing delegate chain. If a MonoBehaviour is disabled th |
| 🔴 critical | EventBus invokes delegates whose target UnityEngine.Object may be destroyed | Core | Publish captures a delegate reference under the read lock but invokes it outside the lock. If the subscribing MonoBehavi |
| 🔴 critical | Crystal currency is completely disconnected from gameplay | Economy | EarnCrystal and SpendCrystal are never called by any game code. CrystalChangedEvent has zero subscribers across all Even |
| 🔴 critical | Overlapping slows from multiple sources cancel each other incorrectly | Enemy | ApplySlow uses a single slowTimer/slowMultiplier pair. When the timer expires (line 111-113), ALL slow effects are remov |
| 🔴 critical | NullReferenceException when waypoints array contains null entries | Enemy | Update() at line 123 accesses waypoints[currentWaypointIndex] without checking if that entry is null. If the LevelManage |
| 🔴 critical | Splash damage and pierce FindNewTarget can double-hit enemies with multiple colliders | Projectile | Physics.OverlapSphere returns ALL colliders within radius. If an enemy has multiple colliders (e.g., a main body and a c |
| 🔴 critical | LevelConfig.startGold/baseLives never consumed at runtime | Level | GameManager.StartGame() (lines 97-102) uses its OWN serialized startGold/baseLives fields to call EconomyManager.ResetGo |
| 🔴 critical | Race condition in StartNextWave: isWaveActive set too late allowing double-wave start | Level | StartNextWave() checks isWaveActive at line 88, then increments currentWaveIndex at line 90, then calls StartCoroutine a |
| 🔴 critical | Wave spawn coroutine continues running after defeat (no stop mechanism) | Level | If the player loses (lives reach 0) during wave spawn, EconomyManager.LoseLife() calls GameManager.OnDefeat(), but the S |
| 🔴 critical | Pinch zoom direction is inverted | Camera | When the player spreads two fingers (pinch out), `currentMagnitude` exceeds `prevMagnitude`, so `difference = prevMagnit |
| 🔴 critical | SmoothMoveTo coroutine fights with Update() input handlers | Camera | SmoothMoveTo sets `transform.position` every frame via Lerp, but Update() also runs every frame and modifies `transform. |
| 🔴 critical | SFX volume slider has no real-time effect | Audio | OnSFXVolumeChanged (line 78) saves the value to PlayerPrefs but never calls ApplyVolume(), so the SFX volume change is n |
| 🔴 critical | SFX volume slider changes are never applied to AudioManager | UI | OnSFXVolumeChanged (line 81-82) calls PlayerPrefs.SetFloat for the SFX volume but never calls ApplyVolume(). As a result |
| 🔴 critical | OnActionCompleted advances the step unconditionally, ignoring trigger type mismatch | Tutorial | OnActionCompleted() checks only waitForAction, never verifying that the completed action matches the current step's trig |
| 🔴 critical | Four event handlers never call OnActionCompleted, leaving waitForAction steps permanently stuck | Tutorial | OnEnemyKilled, OnWaveStarted, OnWaveCompleted, and OnGoldChanged handlers call only CheckTrigger() and never call OnActi |
| 🔴 critical | WaveConfig enemyPrefab is null, causing game soft-lock after first wave | Editor | ConfigGen.CreateAll() runs before PrefabGen.All() in the FULL AUTO SETUP flow. CreateWaveConfigs() calls GetEnemyPrefab( |
| 🟠 major | ReaderWriterLockSlim not disposed in static EventBus class | Core | EventBus declares a static ReaderWriterLockSlim field but never calls Dispose() on it. ReaderWriterLockSlim implements I |
| 🟠 major | GameBootstrap creates TowerPlacer and EventSystem without DontDestroyOnLoad | Core | The comment at line 72 says 'create one on a persistent object' for TowerPlacer, but the created GameObject is never set |
| 🟠 major | Enemy reward fields in CostConfig are never consumed | Economy | CostConfig.basicEnemyReward, fastEnemyReward, heavyEnemyReward, flyingEnemyReward, and bossEnemyReward are defined but n |
| 🟠 major | waveCompletionBonus and levelCompletionBonus in CostConfig are never consumed | Economy | CostConfig.waveCompletionBonus (50) and levelCompletionBonus (200) are defined but no code reads them. LevelManager.Spaw |
| 🟠 major | Displayed tower cost differs from actual payment cost in BuildMenuPanel | Economy | BuildMenuPanel displays option.cost (hardcoded in TowerOption struct) in both the button text (line 100) and the preview |
| 🟠 major | Transform rotation never reset on pool return | Enemy | ReturnToPoolOrDestroy resets localScale to Vector3.one, and EnemyPool.Return resets position to Vector3.zero. Neither re |
| 🟠 major | EnemyPool.Return does not reset transform state fully | Enemy | EnemyPool.Return only sets position to Vector3.zero and deactivates the object. It relies on EnemyBase.ReturnToPoolOrDes |
| 🟠 major | SetPreviewMaterials destroys multi-material tower models | Tower | SetPreviewMaterials replaces ALL materials on ALL child renderers with a single material. If a tower prefab uses multipl |
| 🟠 major | No visual/physics state reset on pool reuse | Projectile | ProjectilePool.Return() only sets the object inactive and resets its position to Vector3.zero. It does not reset rotatio |
| 🟠 major | GameSceneLoader loading screen destroyed by scene load before minLoadTime completes | Level | LoadSceneAsync activates the loadingScreen (line 32-33), then loads a new scene via SceneManager.LoadSceneAsync (line 36 |
| 🟠 major | WaveChangedEvent published twice for the same logical wave transition | Level | StartNextWave() publishes a WaveChangedEvent at line 91 when the wave starts. Then SpawnWave() publishes ANOTHER WaveCha |
| 🟠 major | FocusOnPosition hardcodes z-offset that breaks after Q/E rotation | Camera | `Vector3 end = new Vector3(target.x, transform.position.y, target.z - 10f)` subtracts 10 from world-Z to place the targe |
| 🟠 major | Right-click drag conflicts with TowerPlacer's right-click-cancel | Camera | CameraController starts a drag on Input.GetMouseButtonDown(1). TowerPlacer (line 86-96) uses Input.GetMouseButtonDown(1) |
| 🟠 major | Edge scrolling fires during mouse drag | Camera | HandleMouseInput() runs edge scrolling logic (lines 79-98) unconditionally, even when `isDragging` is true. If the playe |
| 🟠 major | AudioListener added to AudioManager GameObject duplicates scene AudioListener | Audio | GameBootstrap adds an AudioListener component to the AudioManager GameObject as a 'fallback listener'. If the scene alre |
| 🟠 major | Quality level preference is saved but never loaded | UI | OnQualityChanged (line 113-115) writes PlayerPrefs.SetInt('QualityLevel', index), but LoadSettings (line 64) reads Quali |
| 🟠 major | Fullscreen toggle state is not persisted between sessions | UI | OnFullscreenChanged (line 107-109) applies Screen.fullScreen = isFullscreen immediately but never saves the preference t |
| 🟠 major | Preview cost in BuildMenuPanel shows static cost instead of dynamic EconomyManager cost | UI | ShowTowerPreview (line 161) displays option.cost (the fixed value from the TowerOption[] serialized array). However, the |
| 🟠 major | TowerInfoPanel upgrade/sell silently fails when TowerUpgrade component is missing | UI | OnUpgrade (line 122-128) and OnSell (line 131-139) check if towerUpgrade != null but provide no feedback when it is null |
| 🟠 major | Duplicate auto-advance coroutines can stack when the same event fires multiple times | Tutorial | ShowStep() starts a new AutoAdvance coroutine each time it runs but never stops an existing one. If an event fires twice |
| 🟠 major | Event-triggered steps with waitForAction true are re-shown on every matching event | Tutorial | CheckTrigger() checks !step.completed, but completed is only set to true inside AdvanceStep(). Since ShowStep() never se |
| 🟠 major | Level 2 previousLevelIndex is off by one, breaking level unlock chain | Editor | Level 2 gets lc.previousLevelIndex = idx - 2 = 0, but Level 1 has levelIndex = 1. The value 0 does not correspond to any |
| 🟠 major | Tower placement obstacle detection is completely disabled | Editor | TowerPlacer.obstacleLayer is set to SerializedProperty.intValue = 0, which produces a LayerMask with no layers selected  |
| 🟡 minor | GameManager.ChangeState(Menu) called in Start but state already Menu | Core | CurrentState defaults to GameState.Menu, then Start() calls ChangeState(GameState.Menu) which is a no-op due to the earl |
| 🟡 minor | Resources.Load silent fallback produces no warning when it fails | Economy | If Resources.Load<CostConfig>("Configs/CostConfig") returns null (wrong path, not in Resources folder), costConfig stays |
| 🟡 minor | LoseLife can reduce lives below zero | Economy | If multiple enemies reach the base simultaneously, each calls LoseLife separately. Lives go negative (e.g. -3). GameMana |
| 🟡 minor | ResetGold and ResetLives publish events with Delta = 0 | Economy | Both ResetGold (line 59) and ResetLives (line 65) publish the change event with Delta = 0. Subscribers that use Delta fo |
| 🟡 minor | PoolKey collision risk using prefab.name as dictionary key | Enemy | EnemyPool and LevelManager both use prefab.name as the pooling key (lines in EnemyPool: RegisterEnemy, Get, CreateEnemy; |
| 🟡 minor | Preloaded pool enemies never get poolReference set on creation | Enemy | RegisterEnemy preloads enemies via CreateEnemy (line 35) but never calls SetPoolReference on them. The reference is set  |
| 🟡 minor | r.materials get/set creates material instances and garbage every frame during placement | Tower | Accessing Renderer.materials (getter) allocates a new array every call, and the setter creates new Material instances. S |
| 🟡 minor | Preview tower visible at world origin for one frame | Tower | StartPlacement calls Instantiate(towerPrefabs[index]) which places the preview at (0,0,0) because no position/rotation i |
| 🟡 minor | levelMaterial never applied to tower model on upgrade | Tower | TowerConfig.TowerLevelStats.levelMaterial (Material field) is declared but TowerBase.ApplyStats() never reads or applies |
| 🟡 minor | IsValidPlacement uses hardcoded radius 1f regardless of tower model scale | Tower | Physics.OverlapSphere(position, 1f, obstacleLayer) always checks a 1-unit radius. Towers with modelScale > 1 (from Tower |
| 🟡 minor | ExplosionEffect reads sharedMaterial.color every frame instead of caching | Projectile | The AnimateExplosion coroutine calls `r.sharedMaterial.color` every frame during the animation loop. While MaterialPrope |
| 🟡 minor | FindNewTarget has no null-guard on collider tag check | Projectile | The loop `foreach (var col in colliders)` calls `col.CompareTag("Enemy")` without checking if `col` is null. If a collid |
| 🟡 minor | `cam` field is assigned but never used | Camera | The private field `cam` is initialized via GetComponent or Camera.main in Start() (lines 35-37) but is never read anywhe |
| 🟡 minor | Scroll zoom does not clamp X/Z position | Camera | The scroll-wheel zoom handler (lines 69-76) clamps only the Y axis. It does not call ClampPosition(). If the camera is a |
| 🟡 minor | Initial AudioManager volume not synchronized with saved preferences | Audio | SettingsPanel.Start() calls LoadSettings() (line 25) which sets slider values, then adds value-change listeners (lines 2 |
| 🟡 minor | HUD_Gold/Lives/WaveInfo Awake can throw NullReferenceException if serialized reference is null and fallback GetComponent also fails | UI | HUD_Gold.Awake (line 19-21) does: if (goldText == null) goldText = GetComponent<TextMeshProUGUI>(); goldText.text = 'Gol |
| 🟡 minor | HighlightTarget silently fails for non-UI (3D scene) objects | Tutorial | HighlightTarget calls GetComponent&lt;RectTransform&gt;() on the found GameObject. 3D scene objects have Transform, not  |
| 🟡 minor | Auto-advance coroutine not stopped when tutorial completes or step changes | Tutorial | CompleteTutorial() and AdvanceStep() do not stop any running AutoAdvance coroutine. If a coroutine is pending when the t |
| 🟡 minor | MainMenu Settings button wired to null action | Editor | CreateButton for 'SettingsBtn' is called with null as the UnityAction parameter. The button exists in the scene but its  |


## 子系统评分

| 子系统 | 评分 | 最严重问题 |
|--------|------|-----------|
| Core | 3/10 | EventBus subscription leaks on re-enable causing duplicate handler invocation |
| Economy | 1/10 | Crystal currency is completely disconnected from gameplay |
| Enemy | 1/10 | Overlapping slows from multiple sources cancel each other incorrectly |
| Tower | 2/10 | SetPreviewMaterials destroys multi-material tower models |
| Projectile | 3/10 | Splash damage and pierce FindNewTarget can double-hit enemies with multiple colliders |
| Level | 2/10 | LevelConfig.startGold/baseLives never consumed at runtime |
| Camera | 1/10 | Pinch zoom direction is inverted |
| Audio | 4/10 | SFX volume slider has no real-time effect |
| UI | 1/10 | SFX volume slider changes are never applied to AudioManager |
| Tutorial | 1/10 | OnActionCompleted advances the step unconditionally, ignoring trigger type mismatch |
| Editor | 4/10 | WaveConfig enemyPrefab is null, causing game soft-lock after first wave |


## 总结

本次分析共 **58** 个 Bug（Critical: 16，Major: 23，Minor: 19）

**Top 5 必须修复的问题：**

1. **[critical] Core — EventBus subscription leaks on re-enable causing duplicate handler invocation**: EventBus.Subscribe uses Delegate.Combine which appends to the existing delegate chain. If a MonoBehaviour is disabled th
2. **[critical] Core — EventBus invokes delegates whose target UnityEngine.Object may be destroyed**: Publish captures a delegate reference under the read lock but invokes it outside the lock. If the subscribing MonoBehavi
3. **[critical] Economy — Crystal currency is completely disconnected from gameplay**: EarnCrystal and SpendCrystal are never called by any game code. CrystalChangedEvent has zero subscribers across all Even
4. **[critical] Enemy — Overlapping slows from multiple sources cancel each other incorrectly**: ApplySlow uses a single slowTimer/slowMultiplier pair. When the timer expires (line 111-113), ALL slow effects are remov
5. **[critical] Enemy — NullReferenceException when waypoints array contains null entries**: Update() at line 123 accesses waypoints[currentWaypointIndex] without checking if that entry is null. If the LevelManage