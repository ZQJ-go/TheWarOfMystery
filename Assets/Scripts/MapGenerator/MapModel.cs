using System;
using System.Collections.Generic;
using AISystem;
using BuildingSystem;
using CampSystem;
using UnitSystem;
using UnityEngine;
using UnityEngine.Events;
using WMGame.WMScript.Constant;

namespace MapSystem
{
    /// <summary>
    /// 鍦板浘uiMVC鏋舵瀯涓殑model锛屽寘鍚細
    /// 1. 瀵昏矾閫昏緫
    /// 2. 鍗曚綅绉诲姩涓庢敾鍑绘寚浠?
    /// </summary>
    public class MapModel
    {
        private UnityAction<MapModel> _onUpdate;

        public void AddListener(UnityAction<MapModel> listener)
        {
            _onUpdate += listener;
        }

        private void Update()
        {
            _onUpdate?.Invoke(this);
        }

        public MapBlock[,] mapBlocks { get; private set; }
        public MapBlock selectedBlock { get; private set; }
        public MapBlock endBlock { get; private set; }
        public UnitBase selectedUnit { get; private set; }
        public List<Vector2Int> shortestPath { get; private set; }

        public MapModel(MapBlock[,] mapBlocks)
        {
            this.mapBlocks = mapBlocks;
        }

        public void SelectBlock(MapBlock block)
        {
            selectedBlock = block;
            endBlock = null;
            shortestPath = null;

            selectedUnit = null;
            if (block != null && block.unit != null && block.unit.camp != null && block.unit.camp.isPlayerCamp)
            {
                selectedUnit = block.unit;
            }

            Update();
        }

        public void SetEndBlock(MapBlock block)
        {
            if (selectedBlock == null || block == null)
            {
                return;
            }

            endBlock = block;
            if (selectedUnit != null)
            {
                ExecuteUnitCommand(block);
                Update();
                return;
            }

            shortestPath = FindPath(
                new Vector2Int(selectedBlock.x, selectedBlock.y),
                new Vector2Int(block.x, block.y),
                pos => IsTerrainPassable(pos));
            Update();
        }

        public string GetOccupationStatus(MapBlock block)
        {
            if (block == null)
            {
                return "鏈煡";
            }

            if ((int)block.type == 2)
            {
                return "不可占领：山脉";
            }

            Camp playerCamp = CampDb.Instance.playerCamp;
            if (block.hasBuilding && block.ownerBuilding.owner != playerCamp && block.ownerBuilding.hp > 0)
            {
                return "涓嶅彲鍗犻锛氬缓绛戞湭鎽ф瘉";
            }

            if (selectedUnit == null || selectedUnit.camp == null || !selectedUnit.camp.isPlayerCamp)
            {
                return "鍙崰棰嗭細璇峰厛閫変腑鎴戞柟鍗曚綅";
            }

            List<Vector2Int> path = FindPath(
                new Vector2Int(selectedUnit.location.x, selectedUnit.location.y),
                new Vector2Int(block.x, block.y),
                pos => IsWalkableForUnit(pos, selectedUnit));

            if (path == null || path.Count == 0)
            {
                return "可占领：当前单位不可达";
            }

            int requiredMovement = GetPathCost(path, selectedUnit);
            if (requiredMovement > selectedUnit.camp.currentMovement)
            {
                return "涓嶅彲鍗犻锛氳鍔ㄥ姏涓嶈冻";
            }

            return "可占领";
        }

        private void ExecuteUnitCommand(MapBlock targetBlock)
        {
            if (selectedUnit == null)
            {
                return;
            }

            if (targetBlock == selectedUnit.location)
            {
                shortestPath = new List<Vector2Int> { new Vector2Int(targetBlock.x, targetBlock.y) };
                return;
            }

            if (targetBlock.unit != null && targetBlock.unit.camp == selectedUnit.camp)
            {
                SelectBlock(targetBlock);
                return;
            }

            if (targetBlock.unit != null && targetBlock.unit.camp != selectedUnit.camp)
            {
                MoveThenAttackUnit(targetBlock.unit);
                return;
            }

            if (targetBlock.hasBuilding && targetBlock.ownerBuilding.owner != selectedUnit.camp)
            {
                MoveThenAttackBuilding(targetBlock.ownerBuilding);
                return;
            }

            MoveUnitTo(targetBlock);
        }

        private void MoveUnitTo(MapBlock targetBlock)
        {
            Vector2Int start = new Vector2Int(selectedUnit.location.x, selectedUnit.location.y);
            Vector2Int target = new Vector2Int(targetBlock.x, targetBlock.y);
            shortestPath = FindPath(start, target, pos => IsWalkableForUnit(pos, selectedUnit));
            if (shortestPath != null && shortestPath.Count > 1)
            {
                selectedUnit.OnMove(shortestPath);
                selectedBlock = selectedUnit.location;
            }
        }

        private void MoveThenAttackUnit(UnitBase targetUnit)
        {
            Vector2Int targetPos = new Vector2Int(targetUnit.location.x, targetUnit.location.y);
            shortestPath = FindPathToAttackRange(selectedUnit, targetPos);
            if (shortestPath != null && shortestPath.Count > 1)
            {
                selectedUnit.OnMove(shortestPath);
                selectedBlock = selectedUnit.location;
            }

            if (IsInAttackRange(selectedUnit.location, targetUnit.location, selectedUnit.atkRange))
            {
                // 鏀诲嚮涓嶆秷鑰楄鍔ㄥ姏锛屽疄闄呬激瀹冲湪鍥炲悎缁撴潫鏃剁粺涓€缁撶畻銆?
                selectedUnit.OnAttack(targetUnit);
            }
        }
        

        private void MoveThenAttackBuilding(BuildingBase targetBuilding)
        {
            Debug.Log($"尝试攻击建筑：{targetBuilding.type}，位置：({targetBuilding.location.x}, {targetBuilding.location.y})");
            List<Vector2Int> attackTargets = new List<Vector2Int>();
            foreach (MapBlock block in targetBuilding.occupiedBlocks)
            {
                attackTargets.Add(new Vector2Int(block.x, block.y));
            }
            shortestPath = FindPathToAttackRange(selectedUnit, attackTargets, selectedUnit.atkRange);
            if (shortestPath != null && shortestPath.Count > 1)
            {
                selectedUnit.OnMove(shortestPath);
                selectedBlock = selectedUnit.location;
            }

            if (IsBuildingInRange(selectedUnit, targetBuilding))
            {
                // 寤虹瓚鏀诲嚮娌跨敤鍗虫椂缁撶畻锛屼絾鍚屾牱鍙椻€滄瘡鍥炲悎浠呮敾鍑讳竴娆♀€濋檺鍒躲€?
                selectedUnit.OnAttackBuilding(targetBuilding);
            }
        }

        private List<Vector2Int> FindPathToAttackRange(UnitBase unit, List<Vector2Int> targetPositions, int attackRange)
        {
            if (unit == null || unit.location == null || targetPositions == null || targetPositions.Count == 0)
            {
                return null;
            }

            Vector2Int start = new Vector2Int(unit.location.x, unit.location.y);
            int range = Mathf.Max(0, attackRange);
            if (range == 0 && targetPositions.Contains(start))
            {
                return new List<Vector2Int> { start };
            }

            List<Vector2Int> bestPath = null;
            int bestCost = int.MaxValue;
            foreach (Vector2Int targetPos in targetPositions)
            {
                List<Vector2Int> path = FindPathToAttackRange(unit, targetPos);
                if (path == null || path.Count == 0)
                {
                    continue;
                }

                Vector2Int finalPos = path[path.Count - 1];
                if (GetManhattanDistance(finalPos, targetPos) > range)
                {
                    continue;
                }

                int pathCost = GetPathCost(path, unit);
                if (pathCost < bestCost)
                {
                    bestCost = pathCost;
                    bestPath = path;
                }
            }

            return bestPath;
        }

        private List<Vector2Int> FindPathToAttackRange(UnitBase unit, Vector2Int targetPos)
        {
            Vector2Int start = new Vector2Int(unit.location.x, unit.location.y);
            int attackRange = Mathf.Max(1, unit.atkRange);

            if (GetManhattanDistance(start, targetPos) <= attackRange)
            {
                return new List<Vector2Int> { start };
            }

            List<Vector2Int> bestPath = null;
            int bestCost = int.MaxValue;
            foreach (Vector2Int candidate in GetAttackPositions(targetPos, attackRange))
            {
                if (!IsWalkableForUnit(candidate, unit))
                {
                    continue;
                }

                List<Vector2Int> path = FindPath(start, candidate, pos => IsWalkableForUnit(pos, unit));
                if (path == null || path.Count == 0)
                {
                    continue;
                }

                int pathCost = GetPathCost(path, unit);
                if (pathCost < bestCost)
                {
                    bestCost = pathCost;
                    bestPath = path;
                }
            }

            return bestPath;
        }

        private IEnumerable<Vector2Int> GetAttackPositions(Vector2Int targetPos, int attackRange)
        {
            for (int x = 0; x < WMConstant.MAP_WIDTH; x++)
            {
                for (int y = 0; y < WMConstant.MAP_HEIGHT; y++)
                {
                    Vector2Int current = new Vector2Int(x, y);
                    int distance = GetManhattanDistance(current, targetPos);
                    if (distance > 0 && distance <= attackRange)
                    {
                        yield return current;
                    }
                }
            }
        }

        private int GetPathCost(List<Vector2Int> path, UnitBase unit)
        {
            int totalCost = 0;
            for (int i = 1; i < path.Count; i++)
            {
                MapBlock block = mapBlocks[path[i].x, path[i].y];
                totalCost += unit.movementCost * block.movementCost;
            }

            return totalCost;
        }

        private bool IsInAttackRange(MapBlock attackerBlock, MapBlock targetBlock, int attackRange)
        {
            if (attackerBlock == null || targetBlock == null)
            {
                return false;
            }

            int range = Mathf.Max(1, attackRange);
            Vector2Int from = new Vector2Int(attackerBlock.x, attackerBlock.y);
            Vector2Int to = new Vector2Int(targetBlock.x, targetBlock.y);
            return GetManhattanDistance(from, to) <= range;
        }

        
        private bool IsBuildingInRange(UnitBase unit, BuildingBase building)
        {
            if (unit == null || unit.location == null || building == null || building.occupiedBlocks == null)
            {
                return false;
            }

            foreach (MapBlock block in building.occupiedBlocks)
            {
                if (block != null && IsInAttackRange(unit.location, block, unit.atkRange))
                {
                    return true;
                }
            }

            return false;
        }
        private static int GetManhattanDistance(Vector2Int from, Vector2Int to)
        {
            return Mathf.Abs(from.x - to.x) + Mathf.Abs(from.y - to.y);
        }

        private bool IsWalkableForUnit(Vector2Int pos, UnitBase unit)
        {
            if (!IsInside(pos))
            {
                return false;
            }

            MapBlock block = mapBlocks[pos.x, pos.y];
            if ((int)block.type == 2)
            {
                return false;
            }

            if (block.unit != null && block.unit != unit)
            {
                return false;
            }

            if (block.hasBuilding && block.ownerBuilding.owner != unit.camp && block.ownerBuilding.hp > 0)
            {
                return false;
            }

            return true;
        }

        private bool IsTerrainPassable(Vector2Int pos)
        {
            return IsInside(pos) && (int)mapBlocks[pos.x, pos.y].type != 2;
        }

        private bool IsInside(Vector2Int pos)
        {
            return pos.x >= 0 && pos.x < WMConstant.MAP_WIDTH && pos.y >= 0 && pos.y < WMConstant.MAP_HEIGHT;
        }

        private List<Vector2Int> FindPath(Vector2Int start, Vector2Int target, Func<Vector2Int, bool> isPassable)
        {
            if (!IsInside(start) || !IsInside(target) || !isPassable(start) || !isPassable(target))
            {
                return null;
            }

            if (start == target)
            {
                return new List<Vector2Int> { start };
            }

            Dictionary<Vector2Int, int> dist = new Dictionary<Vector2Int, int>();
            HashSet<Vector2Int> settled = new HashSet<Vector2Int>();
            Dictionary<Vector2Int, Vector2Int> parent = new Dictionary<Vector2Int, Vector2Int>();
            List<Vector2Int> frontier = new List<Vector2Int>();
            Vector2Int[] directions =
            {
                new Vector2Int(1, 0),
                new Vector2Int(-1, 0),
                new Vector2Int(0, 1),
                new Vector2Int(0, -1)
            };

            dist[start] = 0;
            frontier.Add(start);

            while (frontier.Count > 0)
            {
                int bestIndex = 0;
                int bestDistance = dist[frontier[0]];
                for (int i = 1; i < frontier.Count; i++)
                {
                    int candidateDistance = dist[frontier[i]];
                    if (candidateDistance < bestDistance)
                    {
                        bestDistance = candidateDistance;
                        bestIndex = i;
                    }
                }

                Vector2Int current = frontier[bestIndex];
                frontier.RemoveAt(bestIndex);
                if (!settled.Add(current))
                {
                    continue;
                }

                if (current == target)
                {
                    break;
                }

                foreach (Vector2Int dir in directions)
                {
                    Vector2Int next = current + dir;
                    if (!IsInside(next) || settled.Contains(next) || !isPassable(next))
                    {
                        continue;
                    }

                    int moveCost = mapBlocks[next.x, next.y].movementCost;
                    int newDistance = dist[current] + moveCost;

                    if (!dist.TryGetValue(next, out int oldDistance) || newDistance < oldDistance)
                    {
                        dist[next] = newDistance;
                        parent[next] = current;
                        frontier.Add(next);
                    }
                }
            }

            if (!parent.ContainsKey(target))
            {
                return null;
            }

            List<Vector2Int> reversedPath = new List<Vector2Int>();
            Vector2Int pathNode = target;
            reversedPath.Add(pathNode);

            while (pathNode != start)
            {
                pathNode = parent[pathNode];
                reversedPath.Add(pathNode);
            }

            reversedPath.Reverse();
            return reversedPath;
        }
    }
}

