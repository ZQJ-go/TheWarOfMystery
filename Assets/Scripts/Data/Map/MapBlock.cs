using System.Collections.Generic;
using AISystem;
using BalanceSystem;
using BuildingSystem;
using CampSystem;
using TurnSystem;
using UnitSystem;
using UnityEngine;
using UnityEngine.Events;

namespace MapSystem
{
    public class CampBoolStateMap : Dictionary<CampType, bool>
    {
        private readonly System.Action _onChanged;

        public CampBoolStateMap(System.Action onChanged)
        {
            _onChanged = onChanged;
            this[CampType.无] = true;
            this[CampType.人类] = false;
            this[CampType.兽人] = false;
            this[CampType.半神] = false;
        }

        public new bool this[CampType key]
        {
            get => base[key];
            set
            {
                bool hasKey = TryGetValue(key, out bool oldValue);
                if (hasKey && oldValue == value)
                {
                    return;
                }

                base[key] = value;
                _onChanged?.Invoke();
            }
        }
    }

    public enum BlockType
    {
        荒地,
        草地,
        山脉,
    }

    [System.Serializable]
    public class MapBlock : IScoreProductor, ILookAble
    {
        public static readonly int 视距 = 2; // 地块视距，默认为2，可以看到周围2格内的地块
        public static readonly int basicOccupationScoreDelta = 5;
        public BlockType type;
        public int x;
        public int y;
        public MapResourcesType resource;
        public int resourceLevel;
        private BuildingBase _ownerBuilding; // 占领该地块的建筑
        public BuildingBase ownerBuilding
        {
            get => _ownerBuilding;
            set
            {
                _ownerBuilding = value;
                _ownerBuilding?.occupiedBlocks.Add(this); // 将该地块添加到占领建筑的占领地块列表中
            }
        }
        public bool hasBuilding
        {
            get
            {
                return ownerBuilding != null && 
                       (this.x >= ownerBuilding.location.x && this.x < ownerBuilding.location.x + ownerBuilding.length) &&
                       (this.y >= ownerBuilding.location.y && this.y < ownerBuilding.location.y + ownerBuilding.width);
            }
        }
        public UnitBase unit;

        private readonly Dictionary<CampType, bool> _isOccupiedByCamp = new Dictionary<CampType, bool>()
        {
            { CampType.无, true },
            { CampType.人类, false },
            { CampType.兽人, false },
            { CampType.半神, false }
        };
        public CampBoolStateMap isExploredByCamp;
        public CampBoolStateMap isVisibleToCamp;

        private CampType _owner;
        public CampType owner
        {
            get => _owner;
            set
            {
                if (_owner == value)
                {
                    return;
                }

                if (this.hasBuilding && ownerBuilding.hp > 0)
                {
                    throw new System.Exception($"地块({x},{y})上仍有存活建筑，无法直接改变归属。");
                }

                CampType previousOwner = _owner;
                var prevOwner = _owner;
                _owner = value;

                if (_isOccupiedByCamp.ContainsKey(value))
                {
                    _isOccupiedByCamp[value] = true;
                    if (value != CampType.无)
                    {
                        GainScore("占领地块", basicOccupationScoreDelta);
                        // 运行时占领经验：避免在地图初始化阶段误发经验（CurrentCamp 为空时不发）。
                        if (TurnController.Instance != null && TurnController.Instance.CurrentCamp != null)
                        {
                            Camp occupiedCamp = CampDb.Instance.GetCamp(value);
                            occupiedCamp.GainXp("占领地块", BalanceTables.GetCaptureBlockXp(occupiedCamp.level));
                        }
                    }
                }

                TryLogOwnerChange(previousOwner, value);
                OnOwnerChange?.Invoke(prevOwner);
            }
        }

        public UnityAction<CampType> OnOwnerChange;
        public UnityAction OnFogStateChanged;

        public MapBlock()
        {
            isExploredByCamp = new CampBoolStateMap(NotifyFogStateChanged);
            isVisibleToCamp = new CampBoolStateMap(NotifyFogStateChanged);
        }

        public void Build(BuildingSystem.BuildingType buildingType, MapBlock location, Camp occupiedCamp)
        {
            if (ownerBuilding != null)
            {
                return;
            }

            ownerBuilding = BuildingSystem.BuildingFactory.CreateBuilding(buildingType, location, occupiedCamp);
        }

        public void CollectResources()
        {
            CollectResources(1f);
        }

        /// <summary>
        /// 资源采集结算：叠加建筑生产效率与阵营资源产出修正。
        /// </summary>
        public void CollectResources(float efficiencyMultiplier)
        {
            if (resource == MapResourcesType.无)
            {
                return;
            }

            Camp ownerCamp = CampDb.Instance.GetCamp(owner);
            int baseYield = MapDb.Instance.GetResourceValues(resource, resourceLevel);
            int scaledYield = Mathf.Max(0, Mathf.RoundToInt(baseYield * Mathf.Max(0f, efficiencyMultiplier)));
            int finalYield = ownerCamp.ApplyResourceYield(scaledYield);

            ownerCamp.AddResources(resource, finalYield);
            GainScore("收集资源", finalYield * 2);
            ownerCamp.GainResourceCollectionXp(finalYield);
        }

        public void GainScore(string info, int score)
        {
            if (owner == CampType.无)
            {
                return;
            }

            CampDb.Instance.GetCamp(owner).AddScore(info, score);
        }

        public int movementCost => MapDb.Instance.GetMovementCost(type, resource);

        private void NotifyFogStateChanged()
        {
            OnFogStateChanged?.Invoke();
        }

        private void TryLogOwnerChange(CampType fromOwner, CampType toOwner)
        {
            TurnController turnController = Object.FindObjectOfType<TurnController>();
            if (turnController == null || turnController.CurrentCamp == null)
            {
                return;
            }

            string newOwnerName = AIActionLogService.GetCampDisplayName(toOwner);
            string oldOwnerName = AIActionLogService.GetCampDisplayName(fromOwner);
            AIActionLogService.AddLog($"{newOwnerName}占领地块({x},{y})，原归属：{oldOwnerName}");
        }

        public void PaintFogOfWar()
        {
            foreach (var block in MapGenerator.Instance.GetBlocksInRange(this, 视距))
            {
                block.isVisibleToCamp[owner] = true;
                block.isExploredByCamp[owner] = true;
            }
        }
    }
}
