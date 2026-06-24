using System.Collections.Generic;
using BuildingSystem;
using CampSystem;
using MapSystem;
using UnitSystem;
using UnityEngine;
using WMGame.WMScript.Constant;
using WMGame.WMScript.Singleton;

namespace AISystem
{
    /// <summary>
    /// AI 娑撶粯甯堕崚璺烘珤閿涙俺绀嬬拹锝嗙槨娑?AI 闂冧絻鎯€閸ョ偛鎮庨崘鍛畱閹碘晛绱堕妴浣盒╅崝銊ｂ偓浣规暰閸戣鍠呯粵鏍︾瑢閹笛嗩攽閵?
    /// </summary>
    public class AIController : MonoSingleton<AIController>
    {
        [Header("AI Settings")]
        [Range(0f, 1f)] public float attackPlayerWeight = 0.5f; // 鏉╂稒鏁鹃悳鈺侇啀缁涙牜鏆愰弶鍐櫢閿涘牆鍙炬担娆愵洤閻滃洩铔嬬挧鍕爱閹碘晛绱堕敍?
        public int expansionActionsPerTurn = 0; // 濮ｅ繐娲栭崥鍫濆讲閹笛嗩攽閻ㄥ嫬婀撮崸妤佸⒖瀵姵顐奸弫?
        public int expansionMovementCost = 3; // 濮ｅ繑顐奸幍鈺佺炊濞戝牐鈧娈戠悰灞藉З閸?
        public int maxUnitActionsPerTurn = 1; // 濮ｅ繐娲栭崥鍫熸付婢舵艾顦╅悶鍡楊樋鐏忔垳閲滈崡鏇氱秴閸斻劋缍?
        public int maxMoveStepsPerAction = 2; // 閸楁洘顐奸崝銊ょ稊閺堚偓婢堆呅╅崝銊︻劄閺?

        /// <summary>
        /// 閸ョ偛鎮庣紒鐔活吀閿涙氨鏁ゆ禍搴ょ翻閸?AI 閸ョ偛鎮庨幀鑽ょ波閺冦儱绻旈妴?
        /// </summary>
        private class TurnActionStats
        {
            public int expandedTiles;
            public int movedTimes;
            public int attackedUnits;
            public int attackedBuildings;
        }

        /// <summary>
        /// AI 閹碘晛绱剁粔璇插З鐠佲€冲灊閿涙氨鏁遍崫顏冮嚋閸楁洑缍呭▽鍨憿閺壜ょ熅瀵板嫬骞撻幍鈺佺炊閵?
        /// </summary>
        private class ExpansionMovePlan
        {
            public UnitBase unit;
            public List<Vector2Int> path;
            public int score;
        }

        /// <summary>
        /// AI 娑撹崵鐡ラ悾銉窗鏉╂稒鏁鹃悳鈺侇啀 / 鐠у嫭绨幍鈺佺炊閵?
        /// </summary>
        private enum AiStrategy
        {
            AttackPlayer,
            ResourceExpansion
        }

        // 缂冩垶鐗搁崶娑欐煙閸氭垵浜哥粔浼欑礄閺囩厧鎼辨い鍧楀仸閹恒儻绱氶妴?
        private static readonly Vector2Int[] Directions =
        {
            new Vector2Int(1, 0),
            new Vector2Int(-1, 0),
            new Vector2Int(0, 1),
            new Vector2Int(0, -1)
        };

        /// <summary>
        /// AI 閸ョ偛鎮庨幍褑顢戦崗銉ュ經閿涙岸鈧瀚ㄧ粵鏍殣閿涘苯鍘涢幍鈺佺炊閿涘苯鍟€閹笛嗩攽閸楁洑缍呴崝銊ょ稊閿涘苯鑻熺拋鏉跨秿閸ョ偛鎮庨幀鑽ょ波閵?
        /// </summary>
        public void ExecuteTurn(Camp aiCamp)
        {
            if (aiCamp == null || aiCamp.isPlayerCamp || MapGenerator.Instance == null)
            {
                return;
            }

            Camp playerCamp = CampDb.Instance.playerCamp;
            if (playerCamp == null)
            {
                return;
            }

            string campName = AIActionLogService.GetCampDisplayName(aiCamp.type);
            AiStrategy strategy = Random.value < attackPlayerWeight ? AiStrategy.AttackPlayer : AiStrategy.ResourceExpansion;
            string strategyName = strategy == AiStrategy.AttackPlayer ? "Attack player" : "Expand resources";
            AIActionLogService.AddLog($"{campName} executes AI strategy: {strategyName}");

            TurnActionStats stats = new TurnActionStats();
            stats.expandedTiles = Expand(aiCamp, playerCamp, strategy, stats);
            ExecuteUnitActions(aiCamp, playerCamp, strategy, stats);

            AIActionLogService.AddLog(
                $"{campName} turn summary: expanded {stats.expandedTiles}, moved {stats.movedTimes}, attacked units {stats.attackedUnits}, attacked buildings {stats.attackedBuildings}.");
        }

        /// <summary>
        /// 閹笛嗩攽閸︽澘娼￠幍鈺佺炊鐞涘奔璐熼敍姘壌閹诡喚鐡ラ悾銉┾偓澶嬪閻╊喗鐖ｉ崷鏉挎健楠炶埖澧搁梽銈堫攽閸斻劌濮忛妴?
        /// </summary>
        private int Expand(Camp aiCamp, Camp playerCamp, AiStrategy strategy, TurnActionStats stats)
        {
            int expandedCount = 0;
            for (int i = 0; i < expansionActionsPerTurn; i++)
            {
                if (aiCamp.currentMovement <= 0)
                {
                    break;
                }

                ExpansionMovePlan plan = FindBestExpansionMovePlan(aiCamp, playerCamp, strategy);
                if (plan == null)
                {
                    break;
                }

                int ownedBefore = GetOwnedBlocks(aiCamp.type).Count;
                if (TryMoveWithLog(plan.unit, plan.path, stats))
                {
                    int ownedAfter = GetOwnedBlocks(aiCamp.type).Count;
                    if (ownedAfter > ownedBefore)
                    {
                        expandedCount += ownedAfter - ownedBefore;
                    }
                }
            }

            return expandedCount;
        }

        /// <summary>
        /// 閸忔娊鏁柅鏄忕帆閿涙I 閹碘晛绱惰箛鍛淬€忛柅姘崇箖婢诡偄鍙虹粔璇插З鐎瑰本鍨氶敍宀€顩﹀銏㈡纯閹恒儲鏁奸崷鏉挎健瑜版帒鐫橀妴?
        /// </summary>
        private ExpansionMovePlan FindBestExpansionMovePlan(Camp aiCamp, Camp playerCamp, AiStrategy strategy)
        {
            List<MapBlock> expansionTargets = GetExpansionTargets(aiCamp.type);
            if (expansionTargets.Count == 0)
            {
                return null;
            }

            List<MapBlock> playerBlocks = strategy == AiStrategy.AttackPlayer
                ? GetOwnedBlocks(playerCamp.type)
                : null;

            ExpansionMovePlan bestPlan = null;
            List<UnitBase> unitsSnapshot = new List<UnitBase>(aiCamp.units);
            foreach (UnitBase unit in unitsSnapshot)
            {
                if (!IsUnitValid(unit, aiCamp))
                {
                    continue;
                }

                foreach (MapBlock target in expansionTargets)
                {
                    List<Vector2Int> path = FindPathToAttackRange(unit, new List<Vector2Int> { ToPos(target) }, 0);
                    if (path == null || path.Count <= 1)
                    {
                        continue;
                    }

                    List<Vector2Int> limitedPath = LimitPathBySteps(path);
                    if (limitedPath == null || limitedPath.Count <= 1)
                    {
                        continue;
                    }

                    Vector2Int finalPos = limitedPath[limitedPath.Count - 1];
                    MapBlock finalBlock = MapGenerator.Instance.mapBlocks[finalPos.x, finalPos.y];
                    int score = ScoreExpansionBlock(finalBlock, strategy, playerBlocks);

                    if (bestPlan == null || score > bestPlan.score)
                    {
                        bestPlan = new ExpansionMovePlan
                        {
                            unit = unit,
                            path = limitedPath,
                            score = score
                        };
                    }
                }
            }

            return bestPlan;
        }

        /// <summary>
        /// 閼惧嘲褰囪ぐ鎾冲闂冧絻鎯€閸欘垱澧垮鐘垫畱鏉堝湱鏅惄顔界垼閸︽澘娼￠敍鍫濇嫲閻溾晛顔嶉崡鐘叉勾鐟欏嫬鍨稉鈧懛杈剧礆閵?
        /// </summary>
        private List<MapBlock> GetExpansionTargets(CampType aiType)
        {
            HashSet<MapBlock> targets = new HashSet<MapBlock>();
            foreach (MapBlock ownedBlock in GetOwnedBlocks(aiType))
            {
                foreach (MapBlock neighbor in GetNeighbors(ownedBlock))
                {
                    if (CanExpandTo(neighbor, aiType))
                    {
                        targets.Add(neighbor);
                    }
                }
            }

            return new List<MapBlock>(targets);
        }

        private int ScoreExpansionBlock(MapBlock block, AiStrategy strategy, List<MapBlock> playerBlocks)
        {
            if (block == null)
            {
                return int.MinValue;
            }

            if (strategy == AiStrategy.AttackPlayer && playerBlocks != null && playerBlocks.Count > 0)
            {
                int distance = GetDistanceToNearest(block, playerBlocks);
                return 1000 - distance * 10 + GetResourceScore(block);
            }

            return GetResourceScore(block);
        }

        /// <summary>
        /// 閹笛嗩攽閸楁洑缍呴崝銊ょ稊閿涙矮绱崗鍫濈毦鐠囨洖甯崷鐗堟暰閸戜紮绱濋弮鐘崇《閺€璇插毊閸掓瑦瀵滅粵鏍殣缁夎濮╅妴?
        /// </summary>
        private void ExecuteUnitActions(Camp aiCamp, Camp playerCamp, AiStrategy strategy, TurnActionStats stats)
        {
            int moveActionCount = 0;
            // 韫囶偆鍙庨柆宥呭坊閿涘矂浼╅崗宥呭礋娴ｅ秷顢戦崝銊よ厬鐞氼偆些闂勩倕顕遍懛瀛樼亣娑撴儳绱撶敮鎼炩偓?
            List<UnitBase> unitsSnapshot = new List<UnitBase>(aiCamp.units);
            foreach (UnitBase unit in unitsSnapshot)
            {
                if (!IsUnitValid(unit, aiCamp))
                {
                    continue;
                }

                // 閸忔娊鏁柅鏄忕帆閿涙碍鏁鹃崙璁崇瑝濞戝牐鈧顢戦崝銊ュ閿涘苯娲滃銈嗘￥鐠侀缚顢戦崝銊ュ閺勵垰鎯佹稉?0閿涘矂鍏橀崗鍫濈毦鐠囨洘鏁鹃崙璁崇濞喡扳偓?
                if (TryAttackInRange(unit, playerCamp, stats))
                {
                    continue;
                }

                // 娴犲懐些閸斻劏顢戞稉鍝勫綀閳ユ粌宕熸担宥呭З娴ｆ粈绗傞梽鎰ㄢ偓婵嗘嫲閳ユ粏顢戦崝銊ュ閳ユ繈妾洪崚韬测偓?
                if (moveActionCount >= maxUnitActionsPerTurn || aiCamp.currentMovement <= 0)
                {
                    continue;
                }

                bool acted = strategy == AiStrategy.AttackPlayer
                    ? TryMoveAndAttackPlayer(unit, playerCamp, stats)
                    : TryMoveToResource(unit, stats);

                if (acted)
                {
                    moveActionCount++;
                }
            }
        }

        /// <summary>
        /// 鏉╂稒鏁剧粵鏍殣閿涙矮绱崗鍫ｆ嫹閸戠粯鏅弬鐟板礋娴ｅ稄绱濋崗鑸殿偧閺€璇插毊瀵よ櫣鐡氶敍灞炬付閸氬骸鎮滈弫灞炬煙妫板棗婀撮幒銊ㄧ箻閵?
        /// </summary>
        private bool TryMoveAndAttackPlayer(UnitBase unit, Camp playerCamp, TurnActionStats stats)
        {
            UnitBase nearestEnemyUnit = FindNearestUnit(unit, playerCamp.units);
            if (nearestEnemyUnit != null)
            {
                List<Vector2Int> unitPath = FindPathToAttackRange(unit, new List<Vector2Int> { ToPos(nearestEnemyUnit.location) }, unit.atkRange);
                TryMoveWithLog(unit, unitPath, stats);
                return TryAttackInRange(unit, playerCamp, stats);
            }

            BuildingBase nearestEnemyBuilding = FindNearestBuilding(unit, playerCamp.buildings);
            if (nearestEnemyBuilding != null)
            {
                List<Vector2Int> targetPositions = new List<Vector2Int>();
                foreach (MapBlock block in nearestEnemyBuilding.occupiedBlocks)
                {
                    targetPositions.Add(ToPos(block));
                }

                List<Vector2Int> buildingPath = FindPathToAttackRange(unit, targetPositions, unit.atkRange);
                TryMoveWithLog(unit, buildingPath, stats);
                return TryAttackInRange(unit, playerCamp, stats);
            }

            List<Vector2Int> territoryGoals = GetTerritoryGoals(playerCamp.type);
            List<Vector2Int> territoryPath = FindPathToAttackRange(unit, territoryGoals, 0);
            return TryMoveWithLog(unit, territoryPath, stats);
        }

        /// <summary>
        /// 鐠у嫭绨粵鏍殣閿涙艾顕伴幍楣冪彯娴犲嘲鈧壈绁┃鎰窗閺嶅洤鑻熺亸婵婄槸缁夎濮╅妴?
        /// </summary>
        private bool TryMoveToResource(UnitBase unit, TurnActionStats stats)
        {
            Vector2Int? target = FindBestResourceTarget(unit);
            if (!target.HasValue)
            {
                return false;
            }

            List<Vector2Int> path = FindPathToAttackRange(unit, new List<Vector2Int> { target.Value }, 0);
            return TryMoveWithLog(unit, path, stats);
        }

        /// <summary>
        /// 閹笛嗩攽缁夎濮╅獮鎯邦唶瑜版洘妫╄箛妤嬬窗娴兼碍瀵滈柊宥囩枂闂勬劕鍩楅崡鏇燁偧缁夎濮╁銉︽殶閵?
        /// </summary>
        private bool TryMoveWithLog(UnitBase unit, List<Vector2Int> path, TurnActionStats stats)
        {
            if (path == null || path.Count <= 1)
            {
                return false;
            }

            List<Vector2Int> limitedPath = LimitPathBySteps(path);
            if (limitedPath.Count <= 1)
            {
                return false;
            }

            Vector2Int before = ToPos(unit.location);
            unit.OnMove(limitedPath);
            Vector2Int after = ToPos(unit.location);
            if (before == after)
            {
                return false;
            }

            stats.movedTimes++;
            string campName = AIActionLogService.GetCampDisplayName(unit.camp.type);
            AIActionLogService.AddLog($"{campName}閸楁洑缍呯粔璇插З閿?{before.x},{before.y}) -> ({after.x},{after.y})");
            return true;
        }

        /// <summary>
        /// 閸︺劌缍嬮崜宥呯殸缁嬪鍞寸亸婵婄槸閺€璇插毊閿涙矮绱崗鍫熸暰閸戣宕熸担宥忕礉閸忚埖顐奸弨璇插毊瀵よ櫣鐡氶妴?
        /// </summary>
        private bool TryAttackInRange(UnitBase unit, Camp playerCamp, TurnActionStats stats)
        {
            string campName = AIActionLogService.GetCampDisplayName(unit.camp.type);

            UnitBase nearestEnemyUnit = FindNearestUnit(unit, playerCamp.units);
            if (nearestEnemyUnit != null && IsInRange(unit.location, nearestEnemyUnit.location, unit.atkRange))
            {
                Vector2Int targetPos = ToPos(nearestEnemyUnit.location);
                if (unit.OnAttack(nearestEnemyUnit))
                {
                    stats.attackedUnits++;
                    AIActionLogService.AddLog(
                        $"{campName} locks enemy unit at ({targetPos.x},{targetPos.y}); damage resolves at end of turn.");
                    return true;
                }
            }

            BuildingBase nearestEnemyBuilding = FindNearestBuilding(unit, playerCamp.buildings);
            if (nearestEnemyBuilding != null && IsBuildingInRange(unit, nearestEnemyBuilding))
            {
                int hpBefore = nearestEnemyBuilding.hp;
                Vector2Int pos = ToPos(nearestEnemyBuilding.location);
                if (unit.OnAttackBuilding(nearestEnemyBuilding))
                {
                    int hpAfter = nearestEnemyBuilding.hp;
                    stats.attackedBuildings++;
                    AIActionLogService.AddLog($"{campName} attacks enemy building at ({pos.x},{pos.y}), hp {hpBefore} -> {hpAfter}");
                    if (hpBefore > 0 && hpAfter <= 0)
                    {
                        AIActionLogService.AddLog($"Enemy building at ({pos.x},{pos.y}) has been destroyed and can now be occupied.");
                    }

                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 鏉╂稒鏁剧粵鏍殣閹碘晛绱堕惄顔界垼閿涙岸鈧瀚ㄩ弴鎾浆鏉╂垹甯虹€瑰爼顣崷鎵畱閸欘垱澧垮鐘叉勾閸фぜ鈧?
        /// </summary>
        private MapBlock FindBestExpansionTowardPlayer(CampType aiType, CampType playerType)
        {
            List<MapBlock> playerBlocks = GetOwnedBlocks(playerType);
            if (playerBlocks.Count == 0)
            {
                return null;
            }

            MapBlock bestBlock = null;
            int bestDistance = int.MaxValue;
            foreach (MapBlock ownedBlock in GetOwnedBlocks(aiType))
            {
                foreach (MapBlock neighbor in GetNeighbors(ownedBlock))
                {
                    if (!CanExpandTo(neighbor, aiType))
                    {
                        continue;
                    }

                    int distance = GetDistanceToNearest(neighbor, playerBlocks);
                    if (distance < bestDistance)
                    {
                        bestDistance = distance;
                        bestBlock = neighbor;
                    }
                }
            }

            return bestBlock;
        }

        /// <summary>
        /// 鐠у嫭绨粵鏍殣閹碘晛绱堕惄顔界垼閿涙岸鈧瀚ㄧ挧鍕爱鐠囧嫬鍨庨張鈧妯兼畱閸欘垱澧垮鐘叉勾閸фぜ鈧?
        /// </summary>
        private MapBlock FindBestExpansionForResource(CampType aiType)
        {
            MapBlock bestBlock = null;
            int bestScore = int.MinValue;
            foreach (MapBlock ownedBlock in GetOwnedBlocks(aiType))
            {
                foreach (MapBlock neighbor in GetNeighbors(ownedBlock))
                {
                    if (!CanExpandTo(neighbor, aiType))
                    {
                        continue;
                    }

                    int score = GetResourceScore(neighbor);
                    if (score > bestScore)
                    {
                        bestScore = score;
                        bestBlock = neighbor;
                    }
                }
            }

            return bestBlock;
        }

        /// <summary>
        /// 閸忋劌娴橀幖婊呭偍鐠у嫭绨惄顔界垼閿涙碍瀵滈垾婊嗙カ濠ф劘鐦庨崚鍡曠喘閸忓牄鈧浇绐涚粋缁橆偧娑斿鈧繈鈧娓舵导妯煎仯閵?
        /// </summary>
        private Vector2Int? FindBestResourceTarget(UnitBase unit)
        {
            Vector2Int start = ToPos(unit.location);
            MapBlock[,] mapBlocks = MapGenerator.Instance.mapBlocks;
            Vector2Int? bestTarget = null;
            int bestScore = int.MinValue;
            int bestDistance = int.MaxValue;

            for (int x = 0; x < WMConstant.MAP_WIDTH; x++)
            {
                for (int y = 0; y < WMConstant.MAP_HEIGHT; y++)
                {
                    MapBlock block = mapBlocks[x, y];
                    if (!CanExpandTo(block, unit.camp.type))
                    {
                        continue;
                    }

                    int score = GetResourceScore(block);
                    if (score <= 0)
                    {
                        continue;
                    }

                    int distance = ManhattanDistance(start, new Vector2Int(x, y));
                    if (score > bestScore || (score == bestScore && distance < bestDistance))
                    {
                        bestScore = score;
                        bestDistance = distance;
                        bestTarget = new Vector2Int(x, y);
                    }
                }
            }

            return bestTarget;
        }

        /// <summary>
        /// 閸︽澘娼＄挧鍕爱鐠囧嫬鍨庨敍姘崇カ濠ф劗鐡戠痪褋鈧焦妲搁崥锔芥箒鐠у嫭绨妴浣规Ц閸氾附妫ゆ稉濠氬厴娴兼艾濂栭崫宥呭瀻閸婄鈧?
        /// </summary>
        private int GetResourceScore(MapBlock block)
        {
            if (block == null)
            {
                return int.MinValue;
            }

            int score = block.resourceLevel * 20;
            if (block.resource != default)
            {
                score += 40;
            }

            if (block.owner == default)
            {
                score += 8;
            }

            return score;
        }

        /// <summary>
        /// 闂勬劕鍩楃捄顖氱窞闂€鍨閿涘矂浼╅崗宥呭礋濞嗏€冲З娴ｆ粎些閸斻劏绻冩潻婧库偓?
        /// </summary>
        private List<Vector2Int> LimitPathBySteps(List<Vector2Int> path)
        {
            if (path == null || path.Count <= 1)
            {
                return path;
            }

            int maxNodes = Mathf.Max(2, Mathf.Min(path.Count, maxMoveStepsPerAction + 1));
            return path.GetRange(0, maxNodes);
        }

        /// <summary>
        /// 閹碘晛绱堕崥鍫熺《閹冨灲閺傤叏绱伴棃鐐碘敄閵嗕線娼杈ㄦ煙閵嗕線娼仦鍗炴勾閵嗕椒绗栧▽鈩冩箒閸楁洑缍呴崡鐘冲祦閵?
        /// </summary>
        private bool CanExpandTo(MapBlock block, CampType aiType)
        {
            if (block == null)
            {
                return false;
            }

            if (block.owner == aiType || (int)block.type == 2)
            {
                return false;
            }

            if (block.unit != null)
            {
                return false;
            }

            return true;
        }

        /// <summary>
        /// 閸︺劌鈧瑩鈧鑵戠€电粯澹橀張鈧潻鎴炴櫕閺傜懓宕熸担宥忕礄閺囩厧鎼辨い鑳獩缁備紮绱氶妴?
        /// </summary>
        private UnitBase FindNearestUnit(UnitBase actor, List<UnitBase> candidates)
        {
            UnitBase nearest = null;
            int bestDistance = int.MaxValue;
            Vector2Int origin = ToPos(actor.location);

            foreach (UnitBase unit in candidates)
            {
                if (unit == null || unit.location == null || unit.hp <= 0)
                {
                    continue;
                }

                int distance = ManhattanDistance(origin, ToPos(unit.location));
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    nearest = unit;
                }
            }

            return nearest;
        }

        /// <summary>
        /// 閸︺劌鈧瑩鈧鑵戠€电粯澹橀張鈧潻鎴炴櫕閺傜懓缂撶粵鎴礄閹稿缂撶粵鎴濆窗妫板棗婀撮崸妤佹付鏉╂垼绐涚粋鏄忣吀缁犳绱氶妴?
        /// </summary>
        private BuildingBase FindNearestBuilding(UnitBase actor, List<BuildingBase> candidates)
        {
            BuildingBase nearest = null;
            int bestDistance = int.MaxValue;
            Vector2Int origin = ToPos(actor.location);

            foreach (BuildingBase building in candidates)
            {
                if (building == null || building.owner == actor.camp || building.hp <= 0)
                {
                    continue;
                }

                int distance = int.MaxValue;
                foreach (MapBlock block in building.occupiedBlocks)
                {
                    int current = ManhattanDistance(origin, ToPos(block));
                    if (current < distance)
                    {
                        distance = current;
                    }
                }

                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    nearest = building;
                }
            }

            return nearest;
        }

        /// <summary>
        /// 瀵よ櫣鐡氶弰顖氭儊閸︺劌鐨犵粙瀣敶閿涙艾缂撶粵鎴滄崲閹板繐宕版０鍡楁勾閸ф绻橀崗銉ョ殸缁嬪宓嗛崣顖涙暰閸戞眹鈧?
        /// </summary>
        private bool IsBuildingInRange(UnitBase actor, BuildingBase building)
        {
            foreach (MapBlock block in building.occupiedBlocks)
            {
                if (IsInRange(actor.location, block, actor.atkRange))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 閺囩厧鎼辨い鑳獩缁傝鐨犵粙瀣灲鐎规哎鈧?
        /// </summary>
        private bool IsInRange(MapBlock from, MapBlock to, int range)
        {
            if (from == null || to == null)
            {
                return false;
            }

            return ManhattanDistance(ToPos(from), ToPos(to)) <= Mathf.Max(1, range);
        }

        /// <summary>
        /// 鐠侯垰绶為幖婊呭偍閿涘湐FS閿涘绱扮紒鍫㈠仯娑撳秴绻€閺勵垳娲伴弽鍥╁仯閿涘苯褰ч棁鈧潻娑樺弳閺€璇插毊閼煎啫娲块妴?
        /// </summary>
        private List<Vector2Int> FindPathToAttackRange(UnitBase unit, List<Vector2Int> targets, int attackRange)
        {
            if (targets == null || targets.Count == 0 || unit == null || unit.location == null)
            {
                return null;
            }

            Vector2Int start = ToPos(unit.location);
            int range = Mathf.Max(0, attackRange);

            bool IsGoal(Vector2Int pos)
            {
                foreach (Vector2Int target in targets)
                {
                    if (ManhattanDistance(pos, target) <= range)
                    {
                        return true;
                    }
                }

                return false;
            }

            if (IsGoal(start))
            {
                return new List<Vector2Int> { start };
            }

            Queue<Vector2Int> queue = new Queue<Vector2Int>();
            Dictionary<Vector2Int, Vector2Int> parent = new Dictionary<Vector2Int, Vector2Int>();
            HashSet<Vector2Int> visited = new HashSet<Vector2Int> { start };
            queue.Enqueue(start);

            while (queue.Count > 0)
            {
                Vector2Int current = queue.Dequeue();
                foreach (Vector2Int dir in Directions)
                {
                    Vector2Int next = current + dir;
                    if (!IsInside(next) || visited.Contains(next) || !IsPassableForUnit(next, unit))
                    {
                        continue;
                    }

                    visited.Add(next);
                    parent[next] = current;
                    if (IsGoal(next))
                    {
                        return BuildPath(start, next, parent);
                    }

                    queue.Enqueue(next);
                }
            }

            return null;
        }

        /// <summary>
        /// 閺嶈宓?parent 閺勭姴鐨犻崶鐐村嚱閻㈢喐鍨氱€瑰本鏆ｇ捄顖氱窞閵?
        /// </summary>
        private List<Vector2Int> BuildPath(Vector2Int start, Vector2Int end, Dictionary<Vector2Int, Vector2Int> parent)
        {
            List<Vector2Int> path = new List<Vector2Int> { end };
            Vector2Int cursor = end;
            while (cursor != start)
            {
                cursor = parent[cursor];
                path.Add(cursor);
            }

            path.Reverse();
            return path;
        }

        /// <summary>
        /// 閸楁洑缍呴崣顖炩偓姘愁攽閸掋倕鐣鹃敍姘崇珶閻ｅ苯鍞撮妴渚€娼仦鍗炴勾閵嗕焦妫ら崗鏈电铂閸楁洑缍呴梼缁樺皡閵嗕焦婀悮顐ｆ櫕閺傜懓鐡ㄥú璇茬紦缁涙垵鐨濋柨浣碘偓?
        /// </summary>
        private bool IsPassableForUnit(Vector2Int pos, UnitBase unit)
        {
            if (!IsInside(pos))
            {
                return false;
            }

            MapBlock block = MapGenerator.Instance.mapBlocks[pos.x, pos.y];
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

        /// <summary>
        /// 閺勵垰鎯侀崷銊ユ勾閸ユ崘绔熼悾灞藉敶閵?
        /// </summary>
        private bool IsInside(Vector2Int pos)
        {
            return pos.x >= 0 && pos.x < WMConstant.MAP_WIDTH && pos.y >= 0 && pos.y < WMConstant.MAP_HEIGHT;
        }

        /// <summary>
        /// 閸楁洑缍呴張澶嬫櫏閹勭墡妤犲矉绱扮€电钖勭€涙ê婀妴浣风秴缂冾喗婀侀弫鍫涒偓浣哥摠濞茶绗栭梼浣冩儉閸栧綊鍘ら妴?
        /// </summary>
        private bool IsUnitValid(UnitBase unit, Camp aiCamp)
        {
            return unit != null && unit.location != null && unit.hp > 0 && unit.camp == aiCamp;
        }

        /// <summary>
        /// 鐠侊紕鐣?source 閸?targets 娑擃厽娓舵潻鎴濇勾閸ф娈戠捄婵堫瀲閵?
        /// </summary>
        private int GetDistanceToNearest(MapBlock source, List<MapBlock> targets)
        {
            int bestDistance = int.MaxValue;
            Vector2Int sourcePos = ToPos(source);
            foreach (MapBlock target in targets)
            {
                int distance = ManhattanDistance(sourcePos, ToPos(target));
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                }
            }

            return bestDistance;
        }

        // 缂冩垶鐗哥捄婵堫瀲娴ｈ法鏁ら弴鐓庢惐妞よ儻绐涚粋姹団偓?
        private int ManhattanDistance(Vector2Int a, Vector2Int b)
        {
            return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
        }

        // MapBlock 娑撳海缍夐弽鐓庢綏閺嶅洣绨版潪顒傛畱娓氭寧宓庨弬瑙勭《閵?
        private Vector2Int ToPos(MapBlock block)
        {
            return new Vector2Int(block.x, block.y);
        }

        /// <summary>
        /// 閼惧嘲褰囬弻鎰版█閽€銉╊暙閸︽澘娼楅弽鍥肠閸氬牞绱濋悽銊ょ艾閹恒劏绻樻稉搴☆嚢鐠侯垳娲伴弽鍥モ偓?
        /// </summary>
        private List<Vector2Int> GetTerritoryGoals(CampType owner)
        {
            List<Vector2Int> goals = new List<Vector2Int>();
            foreach (MapBlock block in GetOwnedBlocks(owner))
            {
                goals.Add(ToPos(block));
            }

            return goals;
        }

        /// <summary>
        /// 閼惧嘲褰囬弻鎰版█閽€銉ョ秼閸撳秴宕版０鍡欐畱閹碘偓閺堝婀撮崸妞尖偓?
        /// </summary>
        private List<MapBlock> GetOwnedBlocks(CampType owner)
        {
            List<MapBlock> blocks = new List<MapBlock>();
            MapBlock[,] mapBlocks = MapGenerator.Instance.mapBlocks;
            for (int x = 0; x < WMConstant.MAP_WIDTH; x++)
            {
                for (int y = 0; y < WMConstant.MAP_HEIGHT; y++)
                {
                    MapBlock block = mapBlocks[x, y];
                    if (block != null && block.owner == owner)
                    {
                        blocks.Add(block);
                    }
                }
            }

            return blocks;
        }

        /// <summary>
        /// 閺嬫矮濡囬崷鏉挎健閸ユ盯鍋﹂崺鐕傜礉閼奉亜濮╂潻鍥ㄦ姢鐡掑﹦鏅担宥囩枂閵?
        /// </summary>
        private IEnumerable<MapBlock> GetNeighbors(MapBlock block)
        {
            foreach (Vector2Int dir in Directions)
            {
                Vector2Int pos = ToPos(block) + dir;
                if (!IsInside(pos))
                {
                    continue;
                }

                yield return MapGenerator.Instance.mapBlocks[pos.x, pos.y];
            }
        }
    }
}
