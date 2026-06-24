# 数值接入说明（2026-04-24）

## 已接入代码（可直接生效）
- `Assets/Scripts/Data/Balance/BalanceTables.cs`
  - 关卡目标回合（1~10）
  - 四档难度目标分
  - 节点分数阈值（1/3、2/3、最终）
  - 升级经验曲线（100/160/256/410/655 循环）
  - 道具价格
  - 商店道具权重
  - 半神近/远程基础兵种参数
- `Assets/Scripts/Data/Camp/Camp.cs`
  - `maxXp` 改为读取 `BalanceTables.GetXpCostForLevel`
- `Assets/Scripts/Turn/TurnController.cs`
  - `maxTurns` 改为按关卡读取目标回合
  - `scoreLine` 改为按配表节点阈值计算
  - 节点判定仅在“玩家阵营且命中判定回合”时推进
- `Assets/Scripts/Panels/MainMenuScene/LevelSelectorView/LevelSelectorModel.cs`
  - 关卡选择限制到 `1~10`
- `Assets/Scripts/Panels/MainMenuScene/LevelSelectorView/LevelSelectorView.cs`
  - 关卡展示改为配表目标回合
- `Assets/Scripts/Panels/GameScene/ShowView/ShopModel.cs`
  - 商店刷新由均匀随机改为按关卡阶段的加权随机
- `Assets/Scripts/Data/Unit/CloseCombatUnit.cs`
- `Assets/Scripts/Data/Unit/FarCombatUnit.cs`
  - 兵种基础值改为统一读取 `BalanceTables`
- `Assets/Scripts/Data/Property/PropertyBase.cs`
  - 道具价格统一读取 `BalanceTables`
- `Assets/Resources/Data/Building/BuildingHP.csv`
  - 建筑 HP 已更新，军营高等级先用临时值

## 本次新增配表文件
- `关卡目标与判定.csv`
- `经验曲线与来源.csv`
- `科技树规划.csv`
- `商店池与概率.csv`
- `建筑与单位规划.csv`

## 待确认项（请你下课后直接回复我）
- 军营 `lv4/lv5` HP 最终值（当前临时：`8/12`）
- 科技树中 `tech_cost=2` 的 UI 展示与扣点是否允许（当前逻辑默认 1 点）
- 经济结算中“每回合货币收入”是否已存在稳定入口（若无需要补一处结算代码）
- “保命卷轴”道具类型目前仅在规划表，占位未实现
- 人类/兽人的独立兵种参数是否有正式表（当前只先接了半神两类）

## 待接入系统（已留好数据）
- 科技效果数值实际生效逻辑（当前科技面板主要做可研究判定）
- 关卡奖励货币发放（当前有配置，尚未接入结算时机）
- 建筑扩张/人口/生产效率的完整联动数值化

## 后续改值建议
1. 优先改 `BalanceTables.cs`（会直接影响运行时）。
2. 再改 `Resources/Data/Balance/*.csv` 保持策划文档与运行时一致。
3. 修改后做一轮 `dotnet build` + Unity 实机对战 3 局回归（前中后期各 1 局）。
