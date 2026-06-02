# 塔防项目 — 交互行为 Bug 报告

> 分析日期: 2026-06-03

---

## 一、点击行为反馈分析

### ✅ 正确的点击反馈

| 场景 | 行为 | 代码位置 |
|------|------|----------|
| 左键点击炮塔 | 选中 + 显示范围圈 + 弹出信息面板 | `TowerBase.OnMouseDown()` → `TowerInfoPanel` |
| 点击空地 | 取消所有炮塔选中、隐藏面板、隐藏范围圈 | `TowerPlacer.HandleGroundClick()` |
| 金币变化 | 建造菜单按钮自动更新可交互状态，HUD 动画滚动 | `BuildMenuPanel.RefreshButtonStates()` / `HUD_Gold` |
| 升级/出售 | 扣费/退费、刷新面板显示、发布事件 | `TowerUpgrade.Upgrade()/Sell()` |
| 快捷键 B | 打开建造菜单，若有预览则取消 | `TowerPlacer.HandleKeyboardShortcuts()` |
| 右键 | 取消放置模式 | `TowerPlacer.Update()` line 84 |
| 波次开始 | 弹出 "Wave N" 提示，2 秒后消失 | `HUD_WaveInfo.OnWaveStarted()` |

### ❌ 点击行为 Bug

#### Bug 1 🔴 严重 — `OnMouseDown` 穿透 UI

- **位置:** `Assets/_Game/Tower/TowerBase.cs:76`
- **描述:** `OnMouseDown()` 是 Unity 物理射线消息，**不经过 `EventSystem.IsPointerOverGameObject()` 检测**。当 UI 面板（如信息面板、建造菜单）遮挡在炮塔上方时，点击 UI 也会触发炮塔选中。
- **修复建议:** 在 `OnMouseDown()` 入口添加 `if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;`

#### Bug 2 🟡 中等 — 右键拖拽与右键取消放置冲突

- **位置:** `CameraController.cs:50` vs `TowerPlacer.cs:84`
- **描述:** CameraController 使用**右键拖拽**进行视角平移，而 TowerPlacer 在放置模式下用**右键单击**取消放置。两种功能无法共存。
- **修复建议:** TowerPlacer 检测右键按下和抬起距离以区分拖拽与单击：
  ```csharp
  if (Input.GetMouseButtonDown(1)) rightClickPos = Input.mousePosition;
  if (Input.GetMouseButtonUp(1) && Vector3.Distance(rightClickPos, Input.mousePosition) < 5f)
      CancelPlacement();
  ```

#### Bug 3 🟡 中等 — 建造菜单金币刷新索引错位

- **位置:** `Assets/_Game/UI/BuildMenuPanel.cs:120-131`
- **描述:** 当 `LevelConfig.availableTowerTypes` 限制了可用炮塔类型时，`towerOptions` 和 `buttonList` 的索引不再一一对应。`RefreshButtonStates()` 仍按 `towerOptions` 的原始索引获取价格来更新按钮状态，导致部分按钮显示错误的塔类型价格。
- **示例:** 可用类型为 `["Arrow", "Sniper"]` 时，`buttonList[1]` 对应 Sniper，但获取的是 `towerOptions[1]`（Cannon）的价格。
- **修复建议:** 维护一个 `List<int>` 记录每个按钮对应的 `towerOptions` 索引，或改用 `List<TowerOption>` 存储实际生成的按钮配置。

#### Bug 4 🟢 低 — 出售后未发布 Deselect 事件

- **位置:** `Assets/_Game/UI/TowerInfoPanel.cs:131-138`
- **描述:** 出售炮塔后调用 `Hide()` 清理了本地引用，但**没有发布 `TowerDeselectedEvent`**。后续扩展（如高亮选中态、状态统计）时会导致状态不一致。
- **修复建议:** `OnSell()` 中先发布 `TowerDeselectedEvent` 再调用 `Hide()`。

#### Bug 5 🟢 低 — 金币动画受 Time.timeScale 影响

- **位置:** `Assets/_Game/UI/HUD_Gold.cs:47-60`
- **描述:** 金币动画使用 `Time.deltaTime`，在游戏加速（2x）时动画加快，暂停时动画冻结。恢复时动画值可能跳跃。
- **修复建议:** 替换为 `Time.unscaledDeltaTime`。

---

## 二、关卡内行为错误分析

### ❌ 关卡内 Bug

#### Bug 6 🔴 严重 — 对象池 Get() 返回未激活对象

- **位置:** `Assets/_Game/Projectile/ProjectilePool.cs:58` 和 `Assets/_Game/Enemy/EnemyPool.cs:47`
- **描述:** 当池中无可用对象时，两个池的 `Get()` 调用 `Create()` 新建对象但**没有调用 `SetActive(true)`**。返回的弹丸/敌人处于未激活状态，其 `Update()` 不会执行，导致弹丸不移动、敌人不寻路。
- **影响:** 预载量不足时新建的弹丸/敌人不可见且不可运行，游戏体验严重受损。
- **修复建议:** 在 `Create()` 末尾添加 `obj.SetActive(true)`。

#### Bug 7 🟡 中等 — 波次完成后 isWaveActive 可能永不重置

- **位置:** `Assets/_Game/Level/LevelManager.cs:102-132`
- **描述:** 当 `SpawnWave` 协程因场景卸载、异常抛出等原因中断时，`isWaveActive` 可能保持为 `true` 但实际没有波次在运行，玩家将永久无法开始新一波次。
- **修复建议:** 在 `OnDisable()` 中重置 `isWaveActive = false`，可增加超时保护。

#### Bug 8 🟢 低 — 敌人生成位置被覆盖

- **位置:** `LevelManager.cs:147` → `EnemyBase.cs:57`
- **描述:** `LevelManager.SpawnEnemy()` 先将位置设为 `enemySpawnPoint.position`，但随后 `EnemyBase.Initialize()` 覆盖为 `waypoints[0].position`。敌人"出生"在第一个路径点，缺少从生成点走到路径点的视觉过渡。
- **修复建议:** 去掉 `EnemyBase.Initialize()` 中的 `transform.position = waypoints[0].position`，让敌人从生成点走向第一个路点。

#### Bug 9 🟢 低 — 炮塔初始冷却缺失

- **位置:** `Assets/_Game/Tower/TowerAttack.cs:17`
- **描述:** `fireCooldown` 初始值为 0，导致炮塔放置后**立即发射第一发子弹**。
- **修复建议:** 在 `Start()` 中设置 `fireCooldown = 1f / stats.fireRate`。

#### Bug 10 🟢 低 — HasNextLevel() 场景名逻辑脆弱

- **位置:** `Assets/_Game/UI/LevelResultPanel.cs:140-146`
- **描述:** 硬编码场景名格式为 `Level_{N}`，高度耦合于命名约定。如果某个关卡改名或跳过编号会静默失败。
- **修复建议:** 改用 `LevelConfig` 中的 `sceneName` 字段判断下一关。

#### Bug 11 🟢 低 — EnemySpawner 死代码

- **位置:** `Assets/_Game/Enemy/EnemySpawner.cs`（全文件）
- **描述:** 整个 `EnemySpawner` 类没有任何地方被调用。波次生成由 `LevelManager.SpawnWave()` 直接管理。
- **修复建议:** 删除该文件或确认用途后移除。

#### Bug 12 🟢 低 — GameSceneLoader 与 GameBootstrap 状态重复设置

- **位置:** `GameSceneLoader.cs:53` + `GameBootstrap.cs:96`
- **描述:** 加载场景后两处先后调用 `ChangeState(GameState.Playing)`，导致 `GameStateChangedEvent` 发布两次。
- **修复建议:** 去掉其中一处的状态转换调用。

#### Bug 13 🟢 低 — 暂停时快捷键仍然响应

- **位置:** `TowerPlacer.cs:91-136`
- **描述:** 游戏暂停时（`Time.timeScale = 0`），键盘快捷键（B 打开菜单、数字键选塔、空格开始波次）仍然可用。
- **修复建议:** 快捷键处理入口增加 `if (GameManager.Instance.CurrentState == GameState.Paused) return;`。

#### Bug 14 🟢 低 — EventBus 线程安全隐患

- **位置:** `Assets/_Game/Core/EventBus.cs:11`
- **描述:** `Dictionary<Type, Delegate>` 不是线程安全的。在 Unity 主线程中一般无问题，但 `Publish` 过程中如果有 `Subscribe`/`Unsubscribe` 操作（回调内订阅/取消订阅）会导致运行时异常。
- **修复建议:** 添加读写锁（`ReaderWriterLockSlim`）或使用 `ConcurrentDictionary`。

---

## Bug 统计

| 严重度 | 数量 | 说明 |
|--------|------|------|
| 🔴 严重 | 2 | UI 穿透导致误操作；对象池返回死对象 |
| 🟡 中等 | 2 | 索引错位 + 右键冲突 |
| 🟢 低 | 10 | 细节缺失、死代码、状态重复等 |
| **合计** | **14** | |
