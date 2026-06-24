using System.Collections.Generic;
using BuildingSystem;
using PropertySystem;
using UnityEngine;

namespace BalanceSystem
{
    public enum DifficultyMode
    {
        Easy,
        Normal,
        Hard,
        Hell
    }

    public enum UnitArchetype
    {
        CloseCombat,
        FarCombat
    }

    public readonly struct UnitBalanceData
    {
        public readonly int baseHp;
        public readonly int baseAtk;
        public readonly int baseMovementCost;
        public readonly int baseAtkRange;
        public readonly int baseVisionRange;

        public UnitBalanceData(int baseHp, int baseAtk, int baseMovementCost, int baseAtkRange, int baseVisionRange)
        {
            this.baseHp = baseHp;
            this.baseAtk = baseAtk;
            this.baseMovementCost = baseMovementCost;
            this.baseAtkRange = baseAtkRange;
            this.baseVisionRange = baseVisionRange;
        }
    }

    /// <summary>
    /// 全局平衡表：关卡目标、经验曲线、道具价格、建筑成长与兵种基础参数。
    /// </summary>
    public static class BalanceTables
    {
        public const int MaxStage = 10;
        public const int MaxLevel = 15;
        public const int MaxBuildingLevel = 5;
        public const int BarracksMaxLevel = 3;

        /// <summary>
        /// 每隔 N 回合做一次分数阶段判定。
        /// </summary>
        public const int ScoreCheckpointTurnInterval = 5;

        private static readonly int[] XpCostCycle = { 100, 160, 256, 410, 655 };
        // 经验奖励表（按阵营等级读取）：与配表“经验曲线与来源.csv”保持一致。
        private static readonly int[] KillUnitXpByLevel =
        {
            30, 30, 35, 35, 40, 40, 45, 45, 50, 50, 55, 55, 60, 60, 65
        };
        private static readonly int[] CaptureBlockXpByLevel =
        {
            15, 15, 18, 18, 20, 20, 22, 22, 25, 25, 28, 28, 30, 30, 33
        };
        // 战斗胜利/建造建筑/资源采集经验：当前版本补齐行为经验来源。
        public const int ResourceCollectionXpThreshold = 100; // 每累计采集 100 资源触发一次经验奖励
        public const int ResourceCollectionXpReward = 10; // 每次触发奖励经验
        public const int BaseCombatVictoryXp = 5; // 每场胜利战斗基础经验

        private static readonly int[] TargetTurnsByStage =
        {
            22, 21, 20, 19, 18, 17, 16, 15, 14, 14
        };

        private static readonly int[] EasyTargets =
        {
             600,   900,  1350,  2025,  3037,
            4556,  6835, 10252, 15377, 23066
        };

        private static readonly int[] NormalTargets =
        {
            1000,  1500,  2250,  3375,  5062,
            7594, 11391, 17086, 25629, 38443
        };

        private static readonly int[] HardTargets =
        {
            1500,  2250,  3375,  5062,  7593,
           11391, 17086, 25629, 38444, 57664
        };

        private static readonly int[] HellTargets =
        {
             2200,  3300,  4950,  7425, 11136,
            16707, 25060, 37589, 56384, 84575
        };

        private static readonly int[] StageRewardCurrencyByStage =
        {
            50, 80, 120, 160, 210, 270, 340, 420, 510, 620
        };

        private static readonly Dictionary<PropertyType, int> PropertyCosts = new()
        {
            { PropertyType.蓝图碎片, 6 },
            { PropertyType.行动力恢复, 4 },
            { PropertyType.侦查卷轴, 3 },
            { PropertyType.传送卷轴, 6 },
            { PropertyType.撤退卷轴, 3 },
            { PropertyType.增援号角, 5 },
            { PropertyType.治疗药剂, 4 },
            { PropertyType.经验书, 5 }
        };

        private static readonly Dictionary<PropertyType, int> BaseShopWeights = new()
        {
            { PropertyType.增援号角, 10 },
            { PropertyType.治疗药剂, 12 },
            { PropertyType.经验书, 8 },
            { PropertyType.蓝图碎片, 6 },
            { PropertyType.行动力恢复, 11 },
            { PropertyType.侦查卷轴, 10 },
            { PropertyType.传送卷轴, 7 },
            { PropertyType.撤退卷轴, 9 }
        };

        private static readonly UnitBalanceData CloseCombatData = new(
            baseHp: 160,
            baseAtk: 32,
            baseMovementCost: 3,
            baseAtkRange: 1,
            baseVisionRange: 3);

        private static readonly UnitBalanceData FarCombatData = new(
            baseHp: 110,
            baseAtk: 48,
            baseMovementCost: 2,
            baseAtkRange: 2,
            baseVisionRange: 4);

        public static int GetBuildingMaxLevel(BuildingType buildingType)
        {
            return buildingType == BuildingType.军营 ? BarracksMaxLevel : MaxBuildingLevel;
        }

        public static float GetBuildingPopulationGrowthRate(BuildingType buildingType, int level)
        {
            int safeLevel = Mathf.Clamp(level, 1, GetBuildingMaxLevel(buildingType));
            float baseRate = 0.15f + (safeLevel - 1) * 0.03f;
            if (buildingType == BuildingType.军营)
            {
                baseRate *= 0.8f;
            }

            return Mathf.Clamp(baseRate, 0f, 1f);
        }

        public static float GetBuildingProductionEfficiency(BuildingType buildingType, int level)
        {
            int safeLevel = Mathf.Clamp(level, 1, GetBuildingMaxLevel(buildingType));
            float perLevelBonus = buildingType == BuildingType.军营 ? 0.04f : 0.08f;
            return 1f + (safeLevel - 1) * perLevelBonus;
        }

        public static int GetTurnEndEconomySettlement(int stage, int campLevel, int ownedBlocks, int buildingCount, int totalPopulation)
        {
            int safeStage = NormalizeStage(stage);
            int safeLevel = Mathf.Clamp(campLevel, 1, MaxLevel);
            int safeBlocks = Mathf.Max(0, ownedBlocks);
            int safeBuildings = Mathf.Max(0, buildingCount);
            int safePopulation = Mathf.Max(0, totalPopulation);

            int stageBase = 6 + safeStage * 2;
            int levelIncome = safeLevel;
            int territoryIncome = safeBlocks / 4;
            int buildingIncome = safeBuildings * 2;
            int populationIncome = safePopulation / 6;
            return Mathf.Max(0, stageBase + levelIncome + territoryIncome + buildingIncome + populationIncome);
        }

        public static int NormalizeStage(int stage)
        {
            return Mathf.Clamp(stage, 1, MaxStage);
        }

        public static int GetXpCostForLevel(int level)
        {
            int safeLevel = Mathf.Clamp(level, 1, MaxLevel);
            int cycleIndex = (safeLevel - 1) % XpCostCycle.Length;
            return XpCostCycle[cycleIndex];
        }

        public static int GetKillUnitXp(int campLevel)
        {
            return GetLevelBasedValue(KillUnitXpByLevel, campLevel);
        }

        public static int GetCaptureBlockXp(int campLevel)
        {
            return GetLevelBasedValue(CaptureBlockXpByLevel, campLevel);
        }

        public static int GetBuildBuildingXp(int campLevel)
        {
            // 建造建筑经验与占领地块共享成长梯度，便于前中后期节奏一致。
            return GetCaptureBlockXp(campLevel);
        }

        public static int GetCombatVictoryXp(int campLevel)
        {
            int safeLevel = Mathf.Clamp(campLevel, 1, MaxLevel);
            // 每 5 级小幅提升 1 点，避免后期战斗经验过低。
            return BaseCombatVictoryXp + (safeLevel - 1) / 5;
        }

        public static int GetResourceCollectionXpThreshold()
        {
            return ResourceCollectionXpThreshold;
        }

        public static int GetResourceCollectionXpReward()
        {
            return ResourceCollectionXpReward;
        }

        public static int GetTargetTurns(int stage)
        {
            int index = NormalizeStage(stage) - 1;
            return TargetTurnsByStage[index];
        }

        public static int GetFinalTargetScore(int stage, DifficultyMode mode = DifficultyMode.Normal)
        {
            int index = NormalizeStage(stage) - 1;
            return mode switch
            {
                DifficultyMode.Easy => EasyTargets[index],
                DifficultyMode.Hard => HardTargets[index],
                DifficultyMode.Hell => HellTargets[index],
                _ => NormalTargets[index]
            };
        }

        public static int GetCheckpointTargetScore(int stage, int checkpointIndex, DifficultyMode mode = DifficultyMode.Normal)
        {
            int finalTarget = GetFinalTargetScore(stage, mode);
            if (checkpointIndex <= 0)
            {
                return Mathf.RoundToInt(finalTarget / 3f);
            }

            if (checkpointIndex == 1)
            {
                return Mathf.RoundToInt(finalTarget * 2f / 3f);
            }

            return finalTarget;
        }

        public static int GetStageRewardCurrency(int stage, DifficultyMode mode = DifficultyMode.Normal)
        {
            int index = NormalizeStage(stage) - 1;
            int baseReward = StageRewardCurrencyByStage[index];
            return mode switch
            {
                DifficultyMode.Easy => Mathf.RoundToInt(baseReward * 0.8f),
                DifficultyMode.Hard => Mathf.RoundToInt(baseReward * 1.3f),
                DifficultyMode.Hell => Mathf.RoundToInt(baseReward * 1.7f),
                _ => baseReward
            };
        }

        public static int GetPropertyCost(PropertyType type)
        {
            if (PropertyCosts.TryGetValue(type, out int cost))
            {
                return cost;
            }

            return 5;
        }

        public static int GetShopWeight(PropertyType type, int stage)
        {
            int safeStage = NormalizeStage(stage);
            int baseWeight = BaseShopWeights.TryGetValue(type, out int configured) ? configured : 8;

            if (safeStage >= 7)
            {
                if (type == PropertyType.传送卷轴 || type == PropertyType.撤退卷轴 || type == PropertyType.侦查卷轴)
                {
                    baseWeight += 3;
                }

                if (type == PropertyType.治疗药剂)
                {
                    baseWeight -= 2;
                }
            }

            return Mathf.Max(1, baseWeight);
        }

        public static UnitBalanceData GetUnitBalanceData(UnitArchetype archetype)
        {
            return archetype switch
            {
                UnitArchetype.CloseCombat => CloseCombatData,
                UnitArchetype.FarCombat => FarCombatData,
                _ => CloseCombatData
            };
        }

        private static int GetLevelBasedValue(IReadOnlyList<int> valuesByLevel, int level)
        {
            if (valuesByLevel == null || valuesByLevel.Count == 0)
            {
                return 0;
            }

            int safeLevel = Mathf.Clamp(level, 1, valuesByLevel.Count);
            return valuesByLevel[safeLevel - 1];
        }
    }
}
