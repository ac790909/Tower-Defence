# Tower Defense 3D

Unity 2022.3.62f1 3D 塔防游戏，基于迷宫地形的 BFS 路径寻路 + 7 种炮塔 + 9 种敌人。

---

## 快速开始

打开 Unity → 打开任意关卡场景（`Assets/Scenes/Level_1.unity` ~ `Level_6.unity`）→ 点击 ▶ 运行。

主菜单场景：`Assets/Scenes/MainMenu.unity`

> 所有场景已配置好 Build Settings，直接 Play 即可。

---

## 项目架构

```
Assets/
├── _Game/                  → 核心游戏逻辑
│   ├── Core/               → 状态机、事件总线、存档、成就
│   ├── Economy/            → 金币/生命/成本管理
│   ├── Level/              → 关卡管理、迷宫生成、BFS 寻路、波次
│   ├── Tower/              → 炮塔基类/控制器、攻击策略、升级、目标选择
│   ├── Enemy/              → 敌人移动/生成/能力/对象池
│   ├── Projectile/         → 投射物追踪/溅射/穿透/效果
│   ├── Camera/             → 3D 相机控制
│   ├── Audio/              → BGM/SFX 播放
│   ├── UI/                 → HUD/建造/选关/图鉴/结算
│   └── Editor/             → 生成工具、场景生成、修复工具
├── Configs/                → ScriptableObject 配置资产
│   ├── Towers/             → 7 种炮塔配置（升级树/分支/技能）
│   ├── Enemies/            → 9 种敌人配置
│   ├── Levels/             → 关卡配置（可用塔/波次/经济）
│   ├── Waves/              → 波次配置（敌人组/间隔/出生点）
│   └── Mazes/              → 迷宫配置（网格/出生点/终点）
├── Art/                    → 预制体/材质/VFX
├── Scenes/                 → 6 个关卡 + 主菜单 + 选关 + 图鉴
└── Editor/                 → 工具脚本（波次创建/关卡设计）
```

---

## 炮塔设计（7 种）

### Arrow — 箭塔
| 属性 | Lv.1 | Lv.2 → 反隐 | Lv.3 → 穿透 |
|------|------|-------------|-------------|
| 伤害 | 25 | 27 | 30 |
| 攻速 | 1.8s | 1.9s | 2.5s |
| 范围 | 8 | 8 | 9 |
| 花费 | 50G | 80G | 150G |
| 能力 | — | RevealStealth | pierce=3 |
| 特点 | 唯一先天对空，精准速射 | 可发现隐身敌人 | 箭头直线贯穿最多3个敌人 |

### Cannon — 加农炮
| 属性 | Lv.1 | Lv.2 → 破甲 | Lv.3 → 对空 |
|------|------|-------------|-------------|
| 伤害 | 50 | 60 | 70 |
| 攻速 | 0.5s | 0.5s | 0.7s |
| 范围 | 7 | 7 | 8 |
| 花费 | 80G | 100G | 180G |
| 能力 | — | ArmorPierce | EnableAir |
| 特点 | 范围溅射(5m)，集群克星 | 无视护甲减伤 | 可攻击飞行，附加减速40%/3s |

### Magic — 魔法塔
| 属性 | Lv.1 (自带反隐) | Lv.2 → 禁疗 | Lv.3 → 弹射增加 |
|------|-----------------|-------------|-----------------|
| 伤害 | 15 | 20 | 35 |
| 攻速 | 0.8s | 0.8s | 0.8s |
| 范围 | 9 | 9 | 10 |
| 花费 | 60G | 90G | 170G |
| 能力 | RevealStealth | AntiHeal | — |
| 弹射 | 5次 | 5次 | 8次 |
| 特点 | 链式闪电，Magic攻击 | 命中敌人5秒内无法被治疗 | 伤害+弹射大幅提升 |

### Sniper — 狙击塔
| 属性 | Lv.1 | Lv.2 → 破甲 | Lv.3 → 穿透提升 |
|------|------|-------------|-----------------|
| 伤害 | 80 | 100 | 150 |
| 攻速 | 0.4s | 0.4s | 0.4s |
| 范围 | 14 | 14 | 15 |
| 花费 | 120G | 120G | 220G |
| 能力 | — | ArmorPierce + pierce=5 | pierce=8 |
| 特点 | 最远射程最高单发 | 无视护甲，贯穿5个敌人 | 贯穿8个敌人，高伤收割 |

### Ice — 冰霜塔
| 属性 | Lv.1 | Lv.2 → 范围冰冻 | Lv.3 → 定身 |
|------|------|-----------------|-------------|
| 伤害 | 5 | 8 | 12 |
| 攻速 | 0.8s | 0.8s | 0.7s |
| 范围 | 8 | 9 | 9 |
| 花费 | 70G | 100G | 150G |
| 减速 | 30%/6s | 溅射4m 80%/7s | 溅射4m 99%/8s |
| 特点 | Frost攻击，无法对空 | 范围减速控场 | 几乎定身 |

### Buff — 增益塔
| 属性 | Lv.1 | Lv.2 (二选一) | Lv.3 (二选一) |
|------|------|---------------|---------------|
| 范围 | 7m | 7m 或 **10m** | 8m |
| 花费 | 100G | 100G | 200G |
| Lv.2-效果提升 | — | +20%→+40%，攻速+15%→+20% | — |
| Lv.2-范围扩大 | — | 范围 6m→10m | — |
| Lv.3-攻速提升 | — | — | 攻速+60%，增伤+20% |
| Lv.3-全面强化 | — | — | 增伤+35%，攻速+35% |
| 特点 | 自身零输出，光环增益友方 | 二选一分支 | 二选一分支 |

### Tesla — 特斯拉塔
| 属性 | Lv.1 | Lv.2 → 破甲 | Lv.3 (二选一) |
|------|------|-------------|---------------|
| 伤害 | 35 | 40 | 60 或 70 |
| 攻速 | 0.4s | 0.4s | 0.5s 或 0.4s |
| 范围 | 9 | 9 | 10 |
| 花费 | 130G | 100G | 200G |
| 能力 | — | ArmorPierce | — |
| 弹射 | 7次 | 7次 | 10次 或 6次 |
| Lv.3-弹射增加 | — | — | 弹射10次，伤害60 |
| Lv.3-伤害提升 | — | — | 伤害70，弹射6次 |

### CounterAbility 系统

炮塔通过升级获得反制能力，组合标志位：
- `RevealStealth`（反隐）— 可攻击隐身敌人
- `ArmorPierce`（破甲）— 无视护甲减伤
- `AntiHeal`（禁疗）— 禁止敌人回复
- `EnableAir`（对空）— 可攻击飞行单位

---

## 敌人设计（9 种）

| 敌人 | 护甲 | 特性 |
|---|---|---|
| Basic | Light | 标准 |
| Fast | Light | 2× 速度，半血 |
| Heavy | Heavy | 高血量 |
| Stealth | Light | 隐身，需反隐可见 |
| Flying | Light+Air | 飞行路线 |
| Armored | Heavy+Shield | 50% 减伤 |
| Healer | Light | 范围治疗友军 |
| Regen | Heavy | 持续自动回血 |
| Boss | Heavy+Fortified | 高血量高赏金 |

### 护甲克制

| 攻击类型 | Light | Heavy | Fortified | Shield | Air |
|---|---|---|---|---|---|
| Physical | 1.5× | 0.5× | 0.75× | 0.75× | 1.0× |
| Magic | 1.0× | 1.5× | 1.0× | 2.0× | 1.0× |
| Explosive | 2.0× | 0.75× | 0.5× | 1.0× | 1.0× |
| Frost | — | 0.5× | 0.5× | — | — |

---

## 关卡设计（6 关）

| 关卡 | 主题 | 波次 | 可用炮塔 | 经济设定 |
|---|---|---|---|---|
| 1. 新兵训练营 | 教学 | 3 | Arrow, Cannon | 200G 无利息 |
| 2. 空中威胁 | 空军 | 5 | Arrow, Cannon, Magic | 250G 被动+5 |
| 3. 钢铁防线 | 装甲 | 7 | + Sniper, Ice | 300G 利息1% |
| 4. 暗夜侵袭 | 隐身+治疗 | 8 | + Buff | 350G 利息1% |
| 5. 终极试炼 | 全兵种 | 10 | 全部 7 种 | 400G 利息2% |
| 6. 炮塔测试场 | 单塔测试 | 3 | 单塔（按配置） | — |

---

## 菜单和工具

所有自定义菜单已统一归入 **Tower Defense/**：

```
Tower Defense/
├── Setup Wizard              (快捷键 Ctrl+Alt+T)
├── Assets/
│   ├── Import Kenney Model Pack
│   └── Cleanup Temp Models
├── Codex/
│   ├── 1. Generate Database
│   ├── 2. Generate Scene
│   └── 3. Generate All
├── Config/
│   └── Generate Achievement Assets
├── Fix/
│   ├── Range Indicator Materials
│   ├── MainMenu Buttons
│   ├── Input System
│   └── Chinese Font
├── Font/
│   └── Generate Chinese Font
└── Waves/
    ├── Create All Test Waves
    ├── Create Cannon Test Waves
    └── Link to Level 6
```

---

## 核心系统

### 迷宫与寻路
- 所有关卡使用网格化迷宫地形（15×13），运行时由 `BlockTerrainGenerator` 生成
- `MazePathfinder` 使用 BFS 距离图进行路径寻路，O(1) 每个敌人每帧
- 每关有多个出生点 + 每走廊独立终点，BFS 连接性自动验证

### 攻击策略（ScriptableObject）
| 策略 | 适用塔 | 描述 |
|---|---|---|
| `SingleShotAttack` | Arrow, Cannon, Sniper, Ice | 追踪投射物，支持穿透 |
| `ChainAttack` | Magic, Tesla | 弹射攻击，伤害递减 |
| `AoeAttack` | Cannon (Lv.3) | 范围溅射 |
| `SupportBuffAttack` | Buff | 范围增益友方 |

### 投射物效果组件
- `DamageEffect` — 基础伤害
- `SplashEffect` — 范围溅射
- `SlowEffect` — 减速
- `PierceEffect` — 穿透计数

---

## 存档系统

- `SaveManager` → `save.json`（`Application.persistentDataPath`）
- 记录：星星数、最后完成关卡、音量、画质
- 关卡解锁：上一关获得 ≥1 星后解锁下一关

---

## 键盘快捷键

| 按键 | 功能 |
|---|---|
| WASD / 方向键 | 平移相机 |
| 滚轮 | 缩放 |
| Q / E | 旋转视角 |
| 右键拖拽 | 平移相机 |
| B | 打开建造菜单 |
| Space | 开始下一波次 |
| Tab | 1× / 2× / 4× 速度切换 |
| 1~7 | 快速选择炮塔 |
| Esc | 取消放置 / 关闭面板 |

---

## 技术要点

- **Unity 2022.3 LTS**，内置渲染管线（Built-in RP）
- 使用 `UnityEngine.InputSystem` 和旧输入双兼容
- `ScriptableObject` 驱动的配置体系（塔/敌人/波次/关卡）
- `EventBus` 事件总线解耦系统通信
- 对象池（`EnemyPool` / `ProjectilePool`）减少运行时 GC
- 动态天空（Tenkoku）+ 关卡天气氛围
