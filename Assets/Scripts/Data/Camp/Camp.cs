using System;
using System.Collections;
using System.Collections.Generic;
using AISystem;
using BalanceSystem;
using BuffSystem;
using BuildingSystem;
using MapSystem;
using PropertySystem;
using UnityEngine;
using UnitSystem;
using WMGame.WMScript.Constant;
using WMGame.WMScript.Singleton;
using WMGame.WMScript.UIFrame;
using WMGame.AudioFrame;

namespace CampSystem
{
    public enum CampType
    {
        无,
        人类,
        兽人,
        半神
    }

    /// <summary>
    /// 阵营核心数据：资源、单位、建筑、科技点与运行时数值修正。
    /// </summary>
    [Serializable]
    public class Camp
    {
        public CampType type;
        public bool isPlayerCamp;
        public StoredResources resources;
        public List<UnitBase> units = new();
        public List<BuildingBase> buildings = new();
        public List<MapBlock> occupiedBlocks = new();
        public List<PropertyBase> properties = new();
        public int currency;
        public int score;

        public event Action OnChanged;
        private readonly HashSet<string> _researchedTechKeys = new();

        private int _techPoints = 1;
        public int techPoints
        {
            get => _techPoints;
            set
            {
                int clamped = Mathf.Max(0, value);
                if (_techPoints == clamped)
                {
                    return;
                }

                _techPoints = clamped;
                NotifyChanged();
            }
        }

        private bool _isBarracksBlueprintUnlocked;
        public bool isBarracksBlueprintUnlocked
        {
            get => _isBarracksBlueprintUnlocked;
            set
            {
                if (_isBarracksBlueprintUnlocked == value)
                {
                    return;
                }

                _isBarracksBlueprintUnlocked = value;
                NotifyChanged();
            }
        }

        private int _usedPropertiesThisTurn;
        // 资源经验累计进度：用于实现“每采集一定资源奖励一次经验”。
        private int _resourceXpProgress;

        private int _xp;
        public int xp
        {
            get => _xp;
            set
            {
                _xp = Mathf.Max(0, value);
                int gainedLevels = 0;
                while (_xp >= maxXp)
                {
                    _xp -= maxXp;
                    _level++;
                    gainedLevels++;
                    if(isPlayerCamp)
                    {
                        AudioManager.Instance.PlaySfx("升级音效");
                    }
                }

                if (gainedLevels > 0)
                {
                    // 升级系统：每升 1 级额外获得 1 点科技点。
                    _techPoints += gainedLevels;
                }

                NotifyChanged();
            }
        }

        public int maxXp => BalanceTables.GetXpCostForLevel(level);

        private int _level = 1;
        public int level
        {
            get => _level;
            set
            {
                int clamped = Mathf.Max(1, value);
                if (_level == clamped)
                {
                    return;
                }

                if (clamped > _level)
                {
                    // 统一等级提升入口：无论何种来源升到更高等级，都按等级差补发科技点。
                    _techPoints += clamped - _level;
                }

                _level = clamped;
                NotifyChanged();
            }
        }

        // ===== 科技运行时修正参数（默认值=无加成） =====
        public float unitCloseHpMultiplier = 1f;
        public float unitFarHpMultiplier = 1f;
        public float unitCloseAtkMultiplier = 1f;
        public float unitFarAtkMultiplier = 1f;
        public int unitFarRangeBonus = 0;
        public int unitMovementCostDelta = 0;

        public float resourceYieldMultiplier = 1f;
        public float taxIncomeMultiplier = 1f;
        public float populationGrowthMultiplier = 1f;
        public float foodConsumptionMultiplier = 1f;
        public float buildingProductionEfficiencyMultiplier = 1f;
        public float buildingExpandMultiplier = 1f;
        public int buildingExpandFlatBonus = 0;
        public float buildingHpMultiplier = 1f;

        public int turnEndTechPointBonus = 0;
        public int extraPropertyUsePerTurn = 0;
        public int turnEndEconomyFlatBonus = 0;

        public List<BuffBase> buffs = new();

        public static int basicMovement = 12;

        private int _currentMovement;
        public int currentMovement
        {
            get => _currentMovement;
            set
            {
                int clamped = Mathf.Max(0, value);
                if (_currentMovement == clamped)
                {
                    return;
                }

                _currentMovement = clamped;
                NotifyChanged();
            }
        }

        public int maxMovement => Mathf.Max(1, basicMovement);

        public Camp(CampType type, bool isPlayerCamp)
        {
            this.type = type;
            this.isPlayerCamp = isPlayerCamp;
            resources = new StoredResources
            {
                food = 100,
                wood = 100,
                ore = 100
            };

            switch (type)
            {
                case CampType.人类:
                    buffs.Add(new 人类效果());
                    break;
                case CampType.兽人:
                    buffs.Add(new 兽人效果());
                    break;
                case CampType.半神:
                    buffs.Add(new 半神效果());
                    break;
                case CampType.无:
                    throw new ArgumentException("不能创建无阵营。");
            }

            foreach (BuffBase buff in buffs)
            {
                if (buff is IEffectOnStartGame onStartGame)
                {
                    onStartGame.OnStartGame(this);
                }
            }

            currency = WMConstant.阵营初始货币数量;
        }

        public bool AddProperties(PropertyBase property)
        {
            if (property == null)
            {
                return false;
            }

            if (properties.Count >= WMConstant.道具最大数量)
            {
                WarnInvalidPropertyOperation("道具栏已满，无法再添加。");
                return false;
            }

            properties.Add(property);
            NotifyChanged();
            return true;
        }

        public void DeleteProperties(PropertyBase property)
        {
            if (property == null)
            {
                return;
            }

            properties.Remove(property);
            NotifyChanged();
        }

        public bool UseProperties(PropertyBase property, MapBlock block, UnitBase unit)
        {
            if (property == null || !properties.Contains(property))
            {
                WarnInvalidPropertyOperation("你没有这个道具。");
                return false;
            }

            TurnSystem.TurnController turnController = TurnSystem.TurnController.Instance;
            if (turnController == null || turnController.CurrentCamp != this)
            {
                WarnInvalidPropertyOperation("现在不是你的回合。");
                return false;
            }

            if (_usedPropertiesThisTurn >= GetMaxPropertyUsePerTurn())
            {
                WarnInvalidPropertyOperation($"本回合道具使用次数已达上限（{GetMaxPropertyUsePerTurn()}次）。");
                return false;
            }

            property.ApplyEffect(this, block, unit);
            _usedPropertiesThisTurn++;
            DeleteProperties(property);
            return true;
        }

        public int GetMaxPropertyUsePerTurn()
        {
            return WMConstant.每回合最大使用道具数量 + Mathf.Max(0, extraPropertyUsePerTurn);
        }

        public int ApplyUnitMaxHp(UnitType unitType, int baseValue)
        {
            float multiplier = unitType == UnitType.近战 ? unitCloseHpMultiplier : unitFarHpMultiplier;
            return Mathf.Max(1, Mathf.RoundToInt(baseValue * Mathf.Max(0.1f, multiplier)));
        }

        public int ApplyUnitAtk(UnitType unitType, int baseValue)
        {
            float multiplier = unitType == UnitType.近战 ? unitCloseAtkMultiplier : unitFarAtkMultiplier;
            return Mathf.Max(0, Mathf.RoundToInt(baseValue * Mathf.Max(0.1f, multiplier)));
        }

        public int ApplyUnitAtkRange(UnitType unitType, int baseValue)
        {
            if (unitType != UnitType.远程)
            {
                return Mathf.Max(1, baseValue);
            }

            return Mathf.Max(1, baseValue + unitFarRangeBonus);
        }

        public int ApplyUnitMovementCost(int baseValue)
        {
            return Mathf.Max(1, baseValue + unitMovementCostDelta);
        }

        public int ApplyResourceYield(int baseValue)
        {
            return Mathf.Max(0, Mathf.RoundToInt(baseValue * Mathf.Max(0.1f, resourceYieldMultiplier)));
        }

        public int ApplyTaxIncome(int baseValue)
        {
            return Mathf.Max(0, Mathf.RoundToInt(baseValue * Mathf.Max(0.1f, taxIncomeMultiplier)));
        }

        public int ApplyPopulationGrowth(int currentPop, float baseGrowthRate)
        {
            float finalRate = Mathf.Max(0f, baseGrowthRate * Mathf.Max(0f, populationGrowthMultiplier));
            return Mathf.Max(0, Mathf.CeilToInt(currentPop * finalRate));
        }

        public int ApplyFoodConsumption(int baseValue)
        {
            return Mathf.Max(0, Mathf.RoundToInt(baseValue * Mathf.Max(0.1f, foodConsumptionMultiplier)));
        }

        public int ApplyBuildingExpandCount(int baseExpand)
        {
            int scaled = Mathf.RoundToInt(baseExpand * Mathf.Max(0f, buildingExpandMultiplier));
            return Mathf.Max(0, scaled + buildingExpandFlatBonus);
        }

        public int ApplyBuildingMaxHp(int baseHp)
        {
            return Mathf.Max(1, Mathf.RoundToInt(baseHp * Mathf.Max(0.1f, buildingHpMultiplier)));
        }

        public float GetBuildingProductionEfficiency()
        {
            return Mathf.Max(0.1f, buildingProductionEfficiencyMultiplier);
        }

        public int GetOwnedBlockCount()
        {
            HashSet<MapBlock> blocks = new();
            foreach (BuildingBase building in buildings)
            {
                if (building == null)
                {
                    continue;
                }

                foreach (MapBlock block in building.occupiedBlocks)
                {
                    if (block != null && block.owner == type)
                    {
                        blocks.Add(block);
                    }
                }
            }

            return blocks.Count;
        }

        public int GetTotalPopulation()
        {
            int total = 0;
            foreach (BuildingBase building in buildings)
            {
                if (building != null)
                {
                    total += building.pop;
                }
            }

            return total;
        }

        public void AddTechPoints(int amount)
        {
            if (amount == 0)
            {
                return;
            }

            techPoints = _techPoints + amount;
        }

        /// <summary>
        /// 科技树研究状态持久化到阵营运行时数据中，避免面板重开后丢失。
        /// </summary>
        public bool MarkTechResearched(string techKey)
        {
            string normalizedKey = NormalizeTechKey(techKey);
            if (string.IsNullOrEmpty(normalizedKey))
            {
                return false;
            }

            bool added = _researchedTechKeys.Add(normalizedKey);
            if (added)
            {
                NotifyChanged();
            }

            return added;
        }

        public bool IsTechResearched(string techKey)
        {
            string normalizedKey = NormalizeTechKey(techKey);
            if (string.IsNullOrEmpty(normalizedKey))
            {
                return false;
            }

            return _researchedTechKeys.Contains(normalizedKey);
        }

        public bool TrySpendTechPoints(int amount = 1)
        {
            if (amount <= 0)
            {
                return true;
            }

            if (_techPoints < amount)
            {
                return false;
            }

            techPoints = _techPoints - amount;
            return true;
        }

        public void UnlockBarracksByBlueprint()
        {
            isBarracksBlueprintUnlocked = true;
        }

        public void AddScore(string info, int amount)
        {
            score += amount;
            NotifyChanged();

            if (!isPlayerCamp)
            {
                return;
            }

            if (MapGenerator.Instance != null)
            {
                MapGenerator.Instance.StartCoroutine(ShowScoreAddTipWhenReady(info, amount));
            }
        }

        public int GetRank()
        {
            List<Camp> ranked = CampDb.Instance.GetRankedCamps();
            for (int i = 0; i < ranked.Count; i++)
            {
                if (ranked[i] == this)
                {
                    return i + 1;
                }
            }
            throw new Exception("当前阵营不在排行榜中。");
        }

        /// <summary>
        /// 统一经验发放入口：所有行为经验都经由此处，避免分散写魔法数。
        /// </summary>
        public void GainXp(string info, int amount, bool writeLog = true)
        {
            int safeAmount = Mathf.Max(0, amount);
            if (safeAmount <= 0)
            {
                return;
            }

            xp = _xp + safeAmount;

            if (writeLog && isPlayerCamp)
            {
                AIActionLogService.AddLog($"经验+{safeAmount}：{info}（Lv.{level}，当前经验 {xp}/{maxXp}）");
            }
        }

        /// <summary>
        /// 资源采集经验累计：每累计到阈值发放一次经验，余数滚存到后续回合。
        /// </summary>
        public void GainResourceCollectionXp(int collectedAmount)
        {
            int safeCollected = Mathf.Max(0, collectedAmount);
            if (safeCollected <= 0)
            {
                return;
            }

            int threshold = BalanceTables.GetResourceCollectionXpThreshold();
            int reward = BalanceTables.GetResourceCollectionXpReward();
            if (threshold <= 0 || reward <= 0)
            {
                return;
            }

            _resourceXpProgress += safeCollected;
            int totalXpReward = 0;
            while (_resourceXpProgress >= threshold)
            {
                _resourceXpProgress -= threshold;
                totalXpReward += reward;
            }

            if (totalXpReward <= 0)
            {
                return;
            }

            GainXp("收集资源", totalXpReward, false);
            if (isPlayerCamp)
            {
                AIActionLogService.AddLog(
                    $"资源累计经验触发：本次经验+{totalXpReward}，当前进度 {_resourceXpProgress}/{threshold}");
            }
        }

        public void AddCurrency(int amount)
        {
            currency += amount;
            NotifyChanged();
        }

        private IEnumerator ShowScoreAddTipWhenReady(string info, int amount)
        {
            while (UIManager.Instance == null || UIManager.Instance.CurrentPanel is not GameView)
            {
                yield return null;
            }

            if (ScoreAddTipFactory.Instance != null)
            {
                ScoreAddTipFactory.Instance.CreateScoreAddTip(info, amount);
            }
        }

        public bool AddResources(MapResourcesType resourceType, int amount)
        {
            switch (resourceType)
            {
                case MapResourcesType.无:
                    throw new ArgumentException("资源类型无效。");
                case MapResourcesType.粮食:
                    if (resources.food + amount < 0)
                    {
                        return false;
                    }

                    resources.food += amount;
                    break;
                case MapResourcesType.森林:
                    if (resources.wood + amount < 0)
                    {
                        return false;
                    }

                    resources.wood += amount;
                    break;
                case MapResourcesType.矿石:
                    if (resources.ore + amount < 0)
                    {
                        return false;
                    }

                    resources.ore += amount;
                    break;
            }

            NotifyChanged();
            return true;
        }

        public void OnTurnStart()
        {
            currentMovement = maxMovement;
            _usedPropertiesThisTurn = 0;

            foreach (BuildingBase building in buildings)
            {
                building.OnTurnStart();
            }

            foreach (UnitBase unit in units)
            {
                unit.OnTurnStart();
            }

            NotifyChanged();
        }

        public void OnTurnEnd()
        {
            foreach (BuildingBase building in buildings)
            {
                building.OnTurnEnd();
            }

            foreach (UnitBase unit in units)
            {
                unit.OnTurnEnd();
            }

            // 回合末经济结算补充入口：与建筑扩张/人口/生产效率形成完整联动闭环。
            int stage = MapGenerator.Instance != null ? MapGenerator.Instance.lv : 1;
            int settlement = BalanceTables.GetTurnEndEconomySettlement(
                stage,
                level,
                GetOwnedBlockCount(),
                buildings.Count,
                GetTotalPopulation());
            settlement += Mathf.Max(0, turnEndEconomyFlatBonus);
            if (settlement > 0)
            {
                AddCurrency(settlement);
            }

            if (turnEndTechPointBonus > 0)
            {
                AddTechPoints(turnEndTechPointBonus);
            }

            NotifyChanged();
        }

        public void RepaintAllBorder()
        {
            foreach (BuildingBase building in buildings)
            {
                building.RepaintBorder();
            }
        }

        private void WarnInvalidPropertyOperation(string message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                return;
            }

            Debug.LogWarning(message);
            if (isPlayerCamp)
            {
                AIActionLogService.AddLog($"提示：{message}");
            }
        }

        private static string NormalizeTechKey(string techKey)
        {
            return string.IsNullOrWhiteSpace(techKey) ? string.Empty : techKey.Trim();
        }

        private void NotifyChanged()
        {
            OnChanged?.Invoke();
        }
    }

    public class CampDb : Singleton<CampDb>
    {
        private readonly Dictionary<CampType, Camp> _camps = new();
        public void ResetCamps()
        {
            OnCreated();
        }

        protected override void OnCreated()
        {
            base.OnCreated();
            _camps[CampType.人类] = new Camp(CampType.人类, MapGenerator.Instance.playerCampType == CampType.人类);
            _camps[CampType.兽人] = new Camp(CampType.兽人, MapGenerator.Instance.playerCampType == CampType.兽人);
            _camps[CampType.半神] = new Camp(CampType.半神, MapGenerator.Instance.playerCampType == CampType.半神);
        }

        public Camp GetCamp(CampType campType)
        {
            if (_camps.TryGetValue(campType, out Camp camp))
            {
                return camp;
            }

            throw new ArgumentException($"未知的阵营类型：{campType}");
        }

        public List<Camp> GetAllCamps()
        {
            return new List<Camp>(_camps.Values);
        }

        public Camp playerCamp
        {
            get
            {
                foreach (Camp camp in _camps.Values)
                {
                    if (camp.isPlayerCamp)
                    {
                        return camp;
                    }
                }

                throw new Exception("没有找到玩家控制的阵营。");
            }
        }

        public List<Camp> GetRankedCamps()
        {
            List<Camp> ranked = new(GetAllCamps());
            ranked.Sort((a, b) => b.score.CompareTo(a.score));
            return ranked;
        }
    }
}
