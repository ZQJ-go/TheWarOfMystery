using System.Collections.Generic;
using AISystem;
using BalanceSystem;
using BuildingSystem;
using CampSystem;
using CombatSystem;
using UnitSystem;
using UnityEngine;
using UnityEngine.Events;
using WMGame.WMScript.Singleton;
using WMGame.WMScript.UIFrame;

namespace TurnSystem
{
    /// <summary>
    /// 回合控制器：管理回合推进、行动顺序与玩家/AI回合衔接。
    /// </summary>
    public class TurnController : MonoSingleton<TurnController>
    {
        public int currentTurn = 1;
        public int maxTurns => BalanceTables.GetTargetTurns(lv);
        private const int ScoreCheckpointTurnInterval = BalanceTables.ScoreCheckpointTurnInterval;

        private readonly Dictionary<BuildingBase, GameObject> _buildingViews = new();
        private readonly Dictionary<UnitBase, GameObject> _unitViews = new();
        private readonly Queue<Camp> _turnOrder = new();
        private bool _stageRewardGranted; // 当前对局关卡奖励是否已发放

        public UnityAction onTurnEnd;
        public UnityAction<CampType> onFogRepainted;
        public static readonly int basicScoreLine = 200; // 兼容旧逻辑常量，当前回合分数线由 BalanceTables 驱动
        public int lv;
        public int progressCnt = 0;
        public int scoreLine
        {
            get => BalanceTables.GetCheckpointTargetScore(lv, progressCnt, DifficultyMode.Normal);
        }

        private Camp _currentCamp;
        public Camp CurrentCamp => _currentCamp;
        public bool IsPlayerTurn => _currentCamp != null && _currentCamp.isPlayerCamp;

        public void RegistBuilding(BuildingBase building, GameObject view)
        {
            _buildingViews[building] = view;
            var buildingList = CampDb.Instance.GetCamp(building.owner.type).buildings;
            if (!buildingList.Contains(building))
            {
                buildingList.Add(building);
            }
        }

        public void UnregistBuilding(BuildingBase building)
        {
            if (building == null)
            {
                return;
            }

            _buildingViews.Remove(building);
        }

        public void RegistUnit(UnitBase unit, GameObject view)
        {
            _unitViews[unit] = view;
            var unitList = CampDb.Instance.GetCamp(unit.camp.type).units;
            if (!unitList.Contains(unit))
            {
                unitList.Add(unit);
            }
        }

        /// <summary>
        /// 初始化回合系统。
        /// </summary>
        public void InitTurn()
        {
            currentTurn = 1;
            _stageRewardGranted = false;
            AIActionLogService.ClearLogs();
            RecomputeTurnOrder();

            if (!AdvanceToNextCamp())
            {
                return;
            }

            ResolveAiTurns();
        }

        /// <summary>
        /// 开始某阵营回合。
        /// </summary>
        public void StartTurn(Camp camp)
        {
            if (camp == null)
            {
                return;
            }

            if (camp.isPlayerCamp && ShouldCheckScoreAtCurrentTurn())
            {
                int checkpointScoreLine = scoreLine;
                if (camp.score < checkpointScoreLine)
                {
                    string failLog = $"[第{currentTurn}回合] 玩家未达到分数线，游戏失败。";
                    Debug.Log(failLog);
                    AIActionLogService.AddLog(failLog);
                    _currentCamp = null;
                    Lose();
                    return;
                }

                progressCnt++;
            }

            string campName = AIActionLogService.GetCampDisplayName(camp.type);
            string actionLog = $"[第{currentTurn}回合] {campName}（正在行动）";
            Debug.Log(actionLog);

            RepaintFog(camp.type);
            AIActionLogService.AddLog(actionLog);

            if (camp.isPlayerCamp)
            {
                AIActionLogService.AddLog("提示：按 N 键（或点击结束回合按钮）可结束当前回合。");
            }

            camp.OnTurnStart();
            UnitCombatResolver.BeginCampTurn(camp);
        }

        /// <summary>
        /// 玩家阵营每 N 回合做一次阶段分数判定。
        /// </summary>
        private bool ShouldCheckScoreAtCurrentTurn()
        {
            return currentTurn > 0 && currentTurn % ScoreCheckpointTurnInterval == 0;
        }

        public void EndTurn(Camp camp)
        {
            if (camp == null)
            {
                return;
            }

            // 回合结束先统一结算本阵营登记的单位攻击。
            UnitCombatResolver.ResolvePendingUnitAttacks(camp);

            camp.OnTurnEnd();

            // 食物消耗在回合末执行，使用快照避免遍历期间集合变化。
            BuildingBase[] buildingSnapshot = camp.buildings.ToArray();
            foreach (var building in buildingSnapshot)
            {
                if (building == null)
                {
                    continue;
                }

                building.CalcFoodConsumption();
            }

            // 关卡奖励货币发放时机：回合结束。
            TryGrantStageRewardAtTurnEnd(camp);

            string campName = AIActionLogService.GetCampDisplayName(camp.type);
            string actionLog = $"{campName}结束行动";
            Debug.Log(actionLog);
            AIActionLogService.AddLog(actionLog);

            if (TryEndGameByEnemyMainCitiesDestroyed())
            {
                return;
            }

            onTurnEnd?.Invoke();
        }

        /// <summary>
        /// 回合结束时检测是否达成关卡目标，满足则发放一次性关卡奖励货币。
        /// </summary>
        private void TryGrantStageRewardAtTurnEnd(Camp camp)
        {
            if (camp == null || !camp.isPlayerCamp || _stageRewardGranted)
            {
                return;
            }

            int finalTargetScore = BalanceTables.GetFinalTargetScore(lv, DifficultyMode.Normal);
            if (camp.score < finalTargetScore)
            {
                return;
            }

            int rewardCurrency = BalanceTables.GetStageRewardCurrency(lv, DifficultyMode.Normal);
            if (rewardCurrency > 0)
            {
                camp.AddCurrency(rewardCurrency);
                AIActionLogService.AddLog($"达成关卡目标，回合结束奖励货币 +{rewardCurrency}");
            }

            _stageRewardGranted = true;
        }

        public void RequestEndTurnFromPlayer()
        {
            if (_currentCamp == null)
            {
                return;
            }

            if (!_currentCamp.isPlayerCamp)
            {
                Debug.LogWarning("当前不是玩家回合，无法手动结束回合。");
                return;
            }

            EndTurn(_currentCamp);
            if (!AdvanceToNextCamp())
            {
                return;
            }

            ResolveAiTurns();
        }

        [ContextMenu("测试下一回合")]
        public void NextTurn()
        {
            RequestEndTurnFromPlayer();
        }

        /// <summary>
        /// 连续执行 AI 回合，直到轮到玩家或游戏结束。
        /// </summary>
        private void ResolveAiTurns()
        {
            while (_currentCamp != null && !_currentCamp.isPlayerCamp)
            {
                TryBuildSubCityForAiCamp(_currentCamp);
                AIController.Instance.ExecuteTurn(_currentCamp);
                EndTurn(_currentCamp);

                if (!AdvanceToNextCamp())
                {
                    return;
                }
            }
        }

        private void TryBuildSubCityForAiCamp(Camp aiCamp)
        {
            if (aiCamp == null || aiCamp.isPlayerCamp || IsCampEliminated(aiCamp))
            {
                return;
            }

            const int buildInterval = 3;
            if (currentTurn <= 0 || currentTurn % buildInterval != 0)
            {
                return;
            }

            if (!BuildingFactory.CanAffordBuilding(BuildingType.副城, aiCamp))
            {
                return;
            }

            for (int x = 0; x < WMGame.WMScript.Constant.WMConstant.MAP_WIDTH; x++)
            {
                for (int y = 0; y < WMGame.WMScript.Constant.WMConstant.MAP_HEIGHT; y++)
                {
                    Vector2Int pos = new Vector2Int(x, y);
                    if (!BuildingBase.IsLegalPlacement(pos, BuildingType.副城, aiCamp))
                    {
                        continue;
                    }

                    var mapBlock = MapGenerator.Instance.GetMapBlock(pos);
                    if (mapBlock == null)
                    {
                        continue;
                    }

                    try
                    {
                        BuildingFactory.CreateBuilding(BuildingType.副城, mapBlock, aiCamp);
                        string campName = AIActionLogService.GetCampDisplayName(aiCamp.type);
                        AIActionLogService.AddLog($"{campName}建造副城：位置({x},{y})");
                        return;
                    }
                    catch (System.Exception ex)
                    {
                        Debug.LogWarning($"AI建造副城失败：{ex.Message}");
                        continue;
                    }
                }
            }
        }
        [ContextMenu("测试胜利")]
        public void Win()
        {
            UIManager.Instance.Push(new EndView(EndView.uiType, true, currentTurn, CampDb.Instance.playerCamp.score, CampDb.Instance.playerCamp.currency, CampDb.Instance.playerCamp.GetRank()));
        }
        [ContextMenu("测试失败")]
        public void Lose()
        {
            UIManager.Instance.Push(new EndView(EndView.uiType, false, currentTurn, CampDb.Instance.playerCamp.score, CampDb.Instance.playerCamp.currency, CampDb.Instance.playerCamp.GetRank()));
        }

        /// <summary>
        /// 推进到下一个阵营；当一轮阵营执行完后进入下一回合。
        /// </summary>
        private bool AdvanceToNextCamp()
        {
            while (true)
            {
                Camp playerCamp = CampDb.Instance.playerCamp;
                if (IsCampEliminated(playerCamp))
                {
                    AIActionLogService.AddLog("玩家主城已被摧毁，游戏失败。");
                    _currentCamp = null;
                    Lose();
                    return false;
                }

                if (_turnOrder.Count == 0)
                {
                    currentTurn++;
                    string roundLog = $"===== 进入第{currentTurn}回合 =====";
                    Debug.Log(roundLog);
                    AIActionLogService.AddLog(roundLog);
                    if (currentTurn > maxTurns)
                    {
                        Debug.Log("游戏结束");
                        AIActionLogService.AddLog("游戏结束");
                        Win();
                        _currentCamp = null;
                        return false;
                    }

                    RecomputeTurnOrder();
                }

                if (_turnOrder.Count == 0)
                {
                    _currentCamp = null;
                    return false;
                }

                Camp nextCamp = _turnOrder.Dequeue();
                if (IsCampEliminated(nextCamp))
                {
                    string campName = AIActionLogService.GetCampDisplayName(nextCamp.type);
                    AIActionLogService.AddLog($"{campName}主城已被摧毁，跳过该阵营行动。");
                    RecomputeTurnOrder();
                    continue;
                }

                _currentCamp = nextCamp;
                StartTurn(_currentCamp);
                return true;
            }
        }

        public void RecomputeTurnOrder()
        {
            _turnOrder.Clear();

            var nonPlayerCamps = new List<Camp>();
            foreach (var camp in CampDb.Instance.GetAllCamps())
            {
                if (IsCampEliminated(camp))
                {
                    continue;
                }

                if (camp.isPlayerCamp)
                {
                    _turnOrder.Enqueue(camp);
                }
                else
                {
                    nonPlayerCamps.Add(camp);
                }
            }

            for (int i = nonPlayerCamps.Count - 1; i > 0; i--)
            {
                int randomIndex = Random.Range(0, i + 1);
                (nonPlayerCamps[i], nonPlayerCamps[randomIndex]) = (nonPlayerCamps[randomIndex], nonPlayerCamps[i]);
            }

            foreach (var camp in nonPlayerCamps)
            {
                _turnOrder.Enqueue(camp);
            }
        }

        public bool TryEndGameByEnemyMainCitiesDestroyed()
        {
            Camp playerCamp = CampDb.Instance.playerCamp;
            if (playerCamp == null)
            {
                return false;
            }

            foreach (Camp camp in CampDb.Instance.GetAllCamps())
            {
                if (camp == null || camp == playerCamp)
                {
                    continue;
                }

                bool hasAliveMainCity = false;
                foreach (BuildingBase building in camp.buildings)
                {
                    if (building != null && building.type == BuildingType.主城 && building.hp > 0)
                    {
                        hasAliveMainCity = true;
                        break;
                    }
                }

                if (hasAliveMainCity)
                {
                    return false;
                }
            }

            AIActionLogService.AddLog("所有敌方主城已被摧毁，游戏立即胜利。");
            _currentCamp = null;
            Win();
            return true;
        }

        private bool IsCampEliminated(Camp camp)
        {
            if (camp == null)
            {
                return true;
            }

            foreach (BuildingBase building in camp.buildings)
            {
                if (building != null && building.type == BuildingType.主城 && building.hp > 0)
                {
                    return false;
                }
            }

            return true;
        }

        private void ResetMapFog(CampType campType)
        {
            foreach (var block in MapGenerator.Instance.mapBlocks)
            {
                block.isVisibleToCamp[campType] = false;
            }
        }

        public void RepaintFog(CampType campType)
        {
            ResetMapFog(campType);
            Camp camp = CampDb.Instance.GetCamp(campType);
            if (camp == null)
            {
                return;
            }

            foreach (var building in camp.buildings)
            {
                building.PaintFogOfWar();
            }

            foreach (var unit in camp.units)
            {
                unit.PaintFogOfWar();
            }

            onFogRepainted?.Invoke(campType);
        }

    }
}
