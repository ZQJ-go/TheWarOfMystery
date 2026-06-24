using System.Collections.Generic;
using AISystem;
using BalanceSystem;
using BuffSystem;
using BuildingSystem;
using CampSystem;
using CombatSystem;
using MapSystem;
using TurnSystem;
using UnityEngine;
using UnityEngine.Events;
using WMGame.AudioFrame;

namespace UnitSystem
{
    /// <summary>
    /// 兵种类型：当前版本仅包含近战与远程两类。
    /// </summary>
    public enum UnitType
    {
        近战,
        远程
    }

    /// <summary>
    /// 单位基类：负责维护单位核心数据、移动、攻击、死亡和视野逻辑。
    /// </summary>
    public class UnitBase : ILookAble
    {
        public GameObject unitGo; // 单位对应的游戏对象（预制体实例）
        // 防止重复触发死亡结算（重复扣分、重复移除单位）
        private bool _isDead;
        // 关键状态：控制“同一单位同回合只能攻击一次”
        private bool _hasAttackedThisTurn;

        public MapBlock location; // 单位当前所在地图块
        public UnitType type; // 单位类型（近战/远程）
        public string name;
        private int _hp;
        public int hp
        {
            get => _hp;
            set
            {
                _hp = Mathf.Clamp(value, 0, maxHP);
                onHpChanged?.Invoke(_hp);
            }
        }
        public UnityAction<int> onHpChanged; // HP变化事件，参数为当前HP值
        public void Heal(int amount)
        {
            hp += amount;
        }
        public void HealByPercentage(float percentage)
        {
            int healAmount = Mathf.RoundToInt(maxHP * percentage);
            Heal(healAmount);
        }
        // 以下基础属性由具体兵种子类覆写，形成兵种数据差异。
        protected virtual int BaseHP => 100;
        protected virtual int BaseAtk => 20;
        protected virtual int BaseMovementCost => 1;
        protected virtual int BaseAtkRange => 1;
        protected virtual int BaseVisionRange => 3;
        public BuildingBase ownerBuilding;// 生成该单位的建筑
        public BuildingBase lastBlockOwnerBuilding; // 上一个地块所属建筑
        private GameObject _unitView; // 单位显示对象（挂在地块 mainSlot 下）
        public int maxHP
        {
            get
            {
                int maxHp = BaseHP;
                foreach (var buff in camp.buffs)
                {
                    if (buff is IEffectOnMaxHp hpBuff)
                    {
                        maxHp = hpBuff.OnCalcMaxHp(maxHp);
                    }
                }

                // 科技与阵营修正统一在 Camp 里做，保证所有兵种入口一致。
                if (camp != null)
                {
                    maxHp = camp.ApplyUnitMaxHp(type, maxHp);
                }

                return Mathf.Max(1, maxHp);
            }
        }

        public int lv;

        public int atk
        {
            get
            {
                int attack = BaseAtk;
                foreach (var buff in camp.buffs)
                {
                    if (buff is IEffectOnAtk atkBuff)
                    {
                        attack = atkBuff.OnCalcAtk(attack);
                    }
                }

                if (camp != null)
                {
                    attack = camp.ApplyUnitAtk(type, attack);
                }

                return Mathf.Max(0, attack);
            }
        }

        public int movementCost
        {
            get
            {
                int cost = BaseMovementCost;
                if (camp != null)
                {
                    cost = camp.ApplyUnitMovementCost(cost);
                }

                return Mathf.Max(1, cost);
            }
        }

        public int atkRange
        {
            get
            {
                int range = BaseAtkRange;
                if (camp != null)
                {
                    range = camp.ApplyUnitAtkRange(type, range);
                }

                return Mathf.Max(1, range);
            }
        }

        public Camp camp; // 单位所属阵营
        public MapSystem.StoredResources cost; // 单位造价（当前尚未完全接入）
        public Queue<Vector2Int> pathQueue = new Queue<Vector2Int>(); // 当前待执行的移动路径队列

        // 关键步骤：单位创建时绑定地块与阵营，并注册到回合系统。
        public UnitBase(MapBlock location, Camp camp)
        {
            this.location = location;
            location.unit = this;
            this.camp = camp;
            hp = maxHP;
            TurnController.Instance.RegistUnit(this, null);
        }

        // 关键方法：单位生成后统一初始化入口（血量/等级/初始占领）。
        public virtual void OnCreate()
        {
            hp = maxHP;
            lv = 0;
            // 优先使用生产建筑；若为空则回退到历史建筑/出生地建筑，避免引用链断开。
            BuildingBase occupyBuilding = ownerBuilding ?? lastBlockOwnerBuilding ?? location?.ownerBuilding;
            TryOccupyBlock(occupyBuilding);
            if (location != null && location.ownerBuilding != null && location.ownerBuilding.owner == camp)
            {
                lastBlockOwnerBuilding = location.ownerBuilding;
            }
            else
            {
                lastBlockOwnerBuilding = ResolveFallbackOwnerBuilding(occupyBuilding);
            }
            EnsureUnitView();
        }

        /// <summary>
        /// 解析单位当前可用的“归属建筑”：
        /// 1. 优先使用传入建筑
        /// 2. 回退到 lastBlockOwnerBuilding / ownerBuilding
        /// 3. 必须属于本阵营，否则丢弃，避免跨阵营脏引用
        /// </summary>
        private BuildingBase ResolveFallbackOwnerBuilding(BuildingBase preferred)
        {
            BuildingBase resolved = preferred ?? lastBlockOwnerBuilding ?? ownerBuilding;
            if (resolved != null && (resolved.owner == null || resolved.owner != camp))
            {
                return null;
            }

            return resolved;
        }

        /// <summary>
        /// 判断目标地块是否为“敌方存活建筑地块”。
        /// </summary>
        private bool IsEnemyAliveBuildingBlock(MapBlock block)
        {
            if (block == null || !block.hasBuilding || block.ownerBuilding == null || camp == null)
            {
                return false;
            }

            return block.ownerBuilding.owner != camp && block.ownerBuilding.hp > 0;
        }

        /// <summary>
        /// 占领地块：
        /// 1. 敌方存活建筑地块不可直接占领（也不可进入）
        /// 2. 敌方废墟建筑地块：进入后触发建筑占领
        /// 3. 普通地块：改变 owner，并挂接到本方可追溯建筑
        /// </summary>
        private bool TryOccupyBlock(BuildingBase preferredOwnerBuilding)
        {
            if (location == null || camp == null)
            {
                return false;
            }

            BuildingBase occupyBuilding = ResolveFallbackOwnerBuilding(preferredOwnerBuilding);

            if (IsEnemyAliveBuildingBlock(location))
            {
                return false;
            }

            if (location.hasBuilding && location.ownerBuilding != null && location.ownerBuilding.owner != camp)
            {
                return false;
            }

            if (location.owner != camp.type)
            {
                location.owner = camp.type;
            }

            // 普通地块才回填 ownerBuilding，避免覆盖真实建筑归属。
            if (!location.hasBuilding && occupyBuilding != null)
            {
                location.ownerBuilding = occupyBuilding;
                if (!occupyBuilding.occupiedBlocks.Contains(location))
                {
                    occupyBuilding.occupiedBlocks.Add(location);
                }

                // Debug.Log("将地块(" + location.x + "," + location.y + ")的所有权转移给建筑" + occupyBuilding.type + "，当前地块所属建筑占领列表数量：" + occupyBuilding.occupiedBlocks.Count);
            }

            return true;
        }
        public void PlayAnimation(string animationName, float duration)
        {
            GOAnimeController animeController = unitGo.GetComponent<GOAnimeController>();
            if (animeController != null)
            {
                animeController.PlayAnimation(animationName, duration);
            }
            else
            {
                Debug.LogWarning($"单位{type}的GameObject缺少GOAnimeController组件，无法播放动画。");
            }
        }
        public void PlayAnimation(string animationName, Vector2Int target)
        {
            var targetPrefab = MapGenerator.Instance.tileInstances[target.x, target.y];
            if (targetPrefab == null)
            {
                Debug.LogWarning($"目标地块({target.x},{target.y})的预制体实例丢失，无法播放动画。");
                return;
            }
            if (unitGo == null)
            {
                Debug.LogWarning($"单位{type}的GameObject引用丢失，无法播放动画。");
                return;
            }
            GOAnimeController animeController = unitGo.GetComponent<GOAnimeController>();
            if (animeController != null)
            {
                animeController.PlayBulletAnimation(animationName, new Vector3(targetPrefab.transform.position.x, 0.5f, targetPrefab.transform.position.z));
            }
            else
            {
                Debug.LogWarning($"单位{type}的GameObject缺少GOAnimeController组件，无法播放动画。");
            }
        }

        private void EnsureUnitView()
        {
            if (location == null || camp == null)
            {
                return;
            }

            if (_unitView == null)
            {
                Sprite sprite = LoadUnitSprite();
                if (sprite == null)
                {
                    return;
                }

                _unitView = new GameObject($"Unit_{camp.type}_{type}");
                SpriteRenderer renderer = _unitView.AddComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                renderer.sortingOrder = 0;
            }

            AttachUnitViewToCurrentBlock();
        }

        private Sprite LoadUnitSprite()
        {
            if (camp == null)
            {
                return null;
            }

            string spritePath = null;
            // 这里注释掉“半神近战/远程自定义贴图显示”逻辑，改为使用单位预制体自身的士兵显示。
            // if (camp.type == CampType.半神)
            // {
            //     spritePath = type == UnitType.近战 ? "Art/God/半神近" : "Art/God/半神远";
            // }

            if (string.IsNullOrEmpty(spritePath))
            {
                return null;
            }

            Sprite sprite = Resources.Load<Sprite>(spritePath);
            if (sprite == null)
            {
                Debug.LogWarning($"未找到单位贴图：{spritePath}");
            }

            return sprite;
        }

        private void AttachUnitViewToCurrentBlock()
        {
            if (_unitView == null || location == null || MapGenerator.Instance == null)
            {
                return;
            }

            GameObject tile = MapGenerator.Instance.tileInstances[location.x, location.y];
            if (tile == null)
            {
                return;
            }

            Transform slot = tile.transform.Find("Up/mainSlot");
            if (slot == null)
            {
                return;
            }

            _unitView.transform.SetParent(slot, false);
            _unitView.transform.localPosition = Vector3.zero;
            _unitView.transform.localRotation = Quaternion.Euler(45f, 45f, 0f);
            _unitView.transform.localScale = Vector3.one * 0.04f;

            SpriteRenderer renderer = _unitView.GetComponent<SpriteRenderer>();
            if (renderer == null)
            {
                return;
            }

            Camp playerCamp = CampDb.Instance != null ? CampDb.Instance.playerCamp : null;
            bool isVisible = playerCamp != null && location.isVisibleToCamp[playerCamp.type];
            renderer.sortingLayerName = isVisible ? "VisibleUnit" : "Unit";
        }
        // 关键方法：单位攻击单位（本版本改为“登记攻击”，回合结束统一结算）。
        public virtual bool OnAttack(UnitBase target)
        {
            return UnitCombatResolver.TryQueueUnitAttack(this, target);
        }

        // 回合结算入口：由战斗结算器传入已确定的伤害值，避免重复走登记逻辑。
        public virtual bool OnAttack(UnitBase target, int resolvedDamage)
        {
            if (_isDead || target == null || target.hp <= 0 || target.location == null || camp == null)
            {
                return false;
            }
            if (this is CloseCombatUnit)
            {
                AudioManager.Instance.PlaySfx("近战攻击音效");
            }
            else
                switch (camp.type)
                {
                    case CampType.人类:
                        PlayAnimation("子弹", new Vector2Int(target.location.x, target.location.y));
                        AudioManager.Instance.PlaySfx("远程枪械攻击音效");
                        break;
                    case CampType.半神:
                        PlayAnimation("魔法弹", new Vector2Int(target.location.x, target.location.y));
                        AudioManager.Instance.PlaySfx("魔法攻击游音效");
                        break;
                    case CampType.兽人:
                        PlayAnimation("弓箭", new Vector2Int(target.location.x, target.location.y));
                        AudioManager.Instance.PlaySfx("远程弓箭攻击音效");
                        break;
                }

            target.OnAttacked(this, resolvedDamage);
            return true;
        }

        // 关键方法：单位受击与击杀结算入口。
        public virtual void OnAttacked(UnitBase attacker, int damage)
        {
            Debug.Log($"单位{type}受到攻击：攻击者({attacker.type})，伤害{damage}，当前HP{hp} -> {Mathf.Max(0, hp - damage)}");
            if (unitGo != null)
            {
                PlayAnimation("受击", 0.5f);
            }
            else Debug.LogWarning($"单位{type}的GameObject引用丢失，无法播放受击动画。");
            hp -= damage;
            if (Check())
            {
                attacker.camp.AddScore("击杀单位", 100);
            }
        }

        // 关键步骤：死亡时从地图和阵营单位列表中移除，并刷新战争迷雾。
        public virtual void OnDeath()
        {
            // 幂等保护：已死亡则不重复执行死亡流程
            if (_isDead)
            {
                return;
            }
            GameObject.Destroy(unitGo);
            AudioManager.Instance.PlaySfx("死亡音效");

            _isDead = true;
            // 关键步骤：死亡后立刻清空移动队列，避免继续执行旧路径
            pathQueue.Clear();

            // 关键日志：统一记录单位死亡事件，便于战斗回放与排查。
            Vector2Int? deathPos = location != null ? new Vector2Int(location.x, location.y) : (Vector2Int?)null;
            if (camp != null && deathPos.HasValue)
            {
                string campName = AIActionLogService.GetCampDisplayName(camp.type);
                AIActionLogService.AddLog($"{campName}单位死亡：位置({deathPos.Value.x},{deathPos.Value.y})，兵种{type}");
            }

            if (location != null && location.unit == this)
            {
                location.unit = null;
            }

            if (camp != null)
            {
                camp.AddScore("单位死亡", -100);
                camp.units.Remove(this);
                TurnController.Instance.RepaintFog(camp.type);
            }

            if (_unitView != null)
            {
                Object.Destroy(_unitView);
                _unitView = null;
            }
        }

        // 关键方法：将完整路径写入队列，再交给逐格移动逻辑执行。
        public virtual void OnMove(IReadOnlyList<Vector2Int> path)
        {
            // 关键保护：无效状态（死亡/丢失引用）不再进入移动流程
            if (_isDead || location == null || camp == null)
            {
                pathQueue.Clear();
                return;
            }

            pathQueue.Clear();
            if (path == null || path.Count <= 1)
            {
                return;
            }

            for (int i = 1; i < path.Count; i++)
            {
                pathQueue.Enqueue(path[i]);
            }

            OnMove();
        }

        // 关键步骤：逐格移动并扣除行动力；遇到阻挡或行动力不足时停止。
        public virtual void OnMove()
        {
            while (pathQueue.Count > 0)
            {
                // 关键保护：高频碰撞后单位可能已经死亡或状态失效，直接停止移动
                if (_isDead || hp <= 0 || location == null || camp == null)
                {
                    pathQueue.Clear();
                    break;
                }

                Vector2Int nextPos = pathQueue.Peek();
                MapBlock nextBlock = MapGenerator.Instance.GetMapBlock(nextPos);
                if (nextBlock == null)
                {
                    break;
                }

                if (nextBlock == location)
                {
                    pathQueue.Dequeue();
                    continue;
                }

                if (nextBlock.unit != null && nextBlock.unit != this)
                {
                    break;
                }

                // 存活敌方建筑地块不可进入，避免“走上去直接改归属”导致主城误占领。
                if (IsEnemyAliveBuildingBlock(nextBlock))
                {
                    break;
                }


                int totalMovementCost = movementCost * nextBlock.movementCost;// 基础行动力花费
                foreach (var buff in camp.buffs)
                {
                    if (buff is IEffectOnMove moveBuff)
                    {
                        totalMovementCost = moveBuff.OnCalcMovementCost(totalMovementCost, nextBlock);
                    }
                }
                if (camp.currentMovement < totalMovementCost)
                {
                    if (camp.isPlayerCamp)
                    {
                        string campName = AIActionLogService.GetCampDisplayName(camp.type);
                        AIActionLogService.AddLog(
                            $"{campName}行动力不足：需要{totalMovementCost}，当前{camp.currentMovement}。可按 N 键（或点击结束回合按钮）结束回合。");
                    }

                    break;
                }

                camp.currentMovement -= totalMovementCost;
                pathQueue.Dequeue();

                // 关键修复：直接由当前单位执行传送，避免 location.unit 在碰撞后为 null 时空引用
                TeleportTo(nextBlock);
            }
        }


        public void SetUnitGo(GameObject go)
        {
            unitGo = go;
            unitGo.GetComponent<UnitHpView>().unit = this;
            var mainSlot = MapGenerator.Instance.tileInstances[location.x, location.y].transform.Find("Up/mainSlot");
            if (mainSlot != null)
            {
                unitGo.transform.SetParent(mainSlot, false);
            }
            else
            {
                Debug.LogWarning($"地块({location.x},{location.y})的预制体缺少 mainSlot 子对象，单位无法正确挂载。");
            }
            go.transform.localPosition = new Vector3(-0.1f, 0, -0.1f);
        }
        // 关键方法：单位攻击建筑（攻击不消耗行动力，但仍占用本回合攻击次数）。
        public virtual bool OnAttackBuilding(BuildingBase target)
        {
            if (target == null || target.owner == camp)
            {
                return false;
            }

            if (!TryConsumeAttackChance())
            {
                if (camp != null && camp.isPlayerCamp)
                {
                    AIActionLogService.AddLog("该单位本回合已攻击，无法再次攻击。");
                }

                return false;
            }

            target.OnDamaged(atk);
            if (target.hp <= 0)
            {
                // 只摧毁，不立即占领。占领必须由单位“移动进入废墟建筑地块”触发。
                target.hp = 0;

                // 主城被摧毁时立即检测胜利条件，避免强制推进到下一回合。
                if (target.type == BuildingType.主城 && TurnController.Instance != null)
                {
                    TurnController.Instance.TryEndGameByEnemyMainCitiesDestroyed();
                }
            }

            return true;
        }

        public virtual void OnTurnStart()
        {
            // 每回合开始重置攻击次数，保证“每单位每回合仅能攻击一次”。
            _hasAttackedThisTurn = false;
        }

        public virtual void OnTurnEnd()
        {
        }

        // 通用生存检测：生命值 <= 0 触发死亡流程。
        public virtual bool Check()
        {
            if (hp <= 0)
            {
                OnDeath();
                return true;
            }

            return false;
        }

        // 根据单位视野半径刷新可见与已探索状态。
        public void PaintFogOfWar()
        {
            foreach (var block in MapGenerator.Instance.GetBlocksInRange(location, BaseVisionRange))
            {
                block.isVisibleToCamp[camp.type] = true;
                block.isExploredByCamp[camp.type] = true;
            }
        }

        // 传送逻辑（道具/特殊效果复用），同时同步占领与迷雾。
        public void TeleportTo(MapBlock targetBlock)
        {
            if (_isDead || targetBlock == null || location == null)
            {
                return;
            }

            if (targetBlock == location)
            {
                return;
            }

            if (targetBlock.unit != null && targetBlock.unit != this)
            {
                throw new System.Exception("无法传送到已有单位的地块！");
            }

            // 存活敌方建筑地块不可进入，避免错误占领。
            if (IsEnemyAliveBuildingBlock(targetBlock))
            {
                return;
            }

            MapBlock previousBlock = location;
            if (previousBlock.unit == this)
            {
                previousBlock.unit = null;
            }

            BuildingBase occupyBuilding = ResolveFallbackOwnerBuilding(lastBlockOwnerBuilding ?? ownerBuilding);
            location = targetBlock;
            location.unit = this;
            if (!TryOccupyBlock(occupyBuilding))
            {
                // 保护：占领失败时回滚位置，避免单位“站进非法地块”。
                location.unit = null;
                location = previousBlock;
                location.unit = this;
                return;
            }

            if (location.ownerBuilding != null && location.ownerBuilding.owner == camp)
            {
                lastBlockOwnerBuilding = location.ownerBuilding;
            }
            else
            {
                lastBlockOwnerBuilding = ResolveFallbackOwnerBuilding(occupyBuilding);
            }

            if (unitGo != null)
            {
                unitGo.transform.SetParent(MapGenerator.Instance.tileInstances[location.x, location.y].transform.Find("Up/mainSlot"), false);
                unitGo.transform.localPosition = new Vector3(-0.1f, 0, -0.1f);
            }
            else
            {
                Debug.LogWarning($"单位{type}的GameObject引用丢失，无法正确更新位置。");
            }

            AttachUnitViewToCurrentBlock();
            TurnController.Instance.RepaintFog(camp.type);
        }

        // 关键方法：尝试消耗本回合攻击次数（成功才允许发起攻击）。
        public bool TryConsumeAttackChance()
        {
            if (_isDead || hp <= 0 || camp == null || location == null)
            {
                return false;
            }

            if (_hasAttackedThisTurn)
            {
                return false;
            }

            _hasAttackedThisTurn = true;
            return true;
        }

    }
}

namespace CombatSystem
{
    /// <summary>
    /// 单位战斗结算器：
    /// 1. 记录本回合单位攻击意图
    /// 2. 在回合结束时统一计算伤害/死亡/占领
    /// </summary>
    public static class UnitCombatResolver
    {
        /// <summary>
        /// 待结算攻击指令。
        /// </summary>
        private class PendingUnitAttack
        {
            public UnitSystem.UnitBase attacker;
            public UnitSystem.UnitBase target;
            public int damage;
            public int counterDamage;
            public Vector2Int targetPos;
        }

        // 当前回合尚未结算的攻击队列（按发起顺序记录）
        private static readonly List<PendingUnitAttack> PendingAttacks = new List<PendingUnitAttack>();

        /// <summary>
        /// 阵营回合开始时调用：清空上一回合残留的待结算攻击。
        /// </summary>
        public static void BeginCampTurn(Camp camp)
        {
            PendingAttacks.Clear();
        }

        /// <summary>
        /// 登记单位攻击：不立即扣血，只在回合末统一结算。
        /// </summary>
        public static bool TryQueueUnitAttack(UnitSystem.UnitBase attacker, UnitSystem.UnitBase target)
        {
            if (!CanQueueAttack(attacker, target, out string failReason))
            {
                if (attacker != null && attacker.camp != null && attacker.camp.isPlayerCamp && !string.IsNullOrWhiteSpace(failReason))
                {
                    AIActionLogService.AddLog(failReason);
                }

                return false;
            }

            if (!attacker.TryConsumeAttackChance())
            {
                if (attacker.camp != null && attacker.camp.isPlayerCamp)
                {
                    AIActionLogService.AddLog("该单位本回合已攻击，无法再次攻击。");
                }

                return false;
            }

            PendingAttacks.Add(new PendingUnitAttack
            {
                attacker = attacker,
                target = target,
                damage = Mathf.Max(0, attacker.atk),
                counterDamage = Mathf.Max(0, target.atk),
                targetPos = new Vector2Int(target.location.x, target.location.y)
            });

            string attackerCampName = AIActionLogService.GetCampDisplayName(attacker.camp.type);
            AIActionLogService.AddLog(
                $"{attackerCampName}单位发起攻击：({attacker.location.x},{attacker.location.y}) -> ({target.location.x},{target.location.y})，将在回合结束结算伤害。");
            return true;
        }

        /// <summary>
        /// 阵营回合结束时调用：统一结算当前阵营登记的攻击。
        /// </summary>
        public static void ResolvePendingUnitAttacks(Camp actingCamp)
        {
            if (actingCamp == null || PendingAttacks.Count == 0)
            {
                return;
            }

            List<PendingUnitAttack> currentCampAttacks = new List<PendingUnitAttack>();
            for (int i = 0; i < PendingAttacks.Count; i++)
            {
                PendingUnitAttack attack = PendingAttacks[i];
                if (attack != null && attack.attacker != null && attack.attacker.camp == actingCamp)
                {
                    currentCampAttacks.Add(attack);
                }
            }

            // 从总队列剔除本回合要结算的指令，避免重复结算。
            PendingAttacks.RemoveAll(attack => attack != null && attack.attacker != null && attack.attacker.camp == actingCamp);

            if (currentCampAttacks.Count == 0)
            {
                return;
            }

            // 双向互殴结算：每条攻击都会产生两段伤害（攻击者 -> 防守者，防守者 -> 攻击者）。
            List<PendingUnitAttack> validAttacks = new List<PendingUnitAttack>();
            Dictionary<UnitSystem.UnitBase, int> totalIncomingDamage = new Dictionary<UnitSystem.UnitBase, int>();
            Dictionary<UnitSystem.UnitBase, UnitSystem.UnitBase> lastSourceByVictim = new Dictionary<UnitSystem.UnitBase, UnitSystem.UnitBase>();

            foreach (PendingUnitAttack attack in currentCampAttacks)
            {
                if (!IsAttackStillValid(attack))
                {
                    continue;
                }

                validAttacks.Add(attack);
                AddIncomingDamage(totalIncomingDamage, lastSourceByVictim, attack.target, attack.damage, attack.attacker);
                AddIncomingDamage(totalIncomingDamage, lastSourceByVictim, attack.attacker, attack.counterDamage, attack.target);
            }

            List<UnitSystem.UnitBase> deadUnits = new List<UnitSystem.UnitBase>();
            foreach (KeyValuePair<UnitSystem.UnitBase, int> pair in totalIncomingDamage)
            {
                UnitSystem.UnitBase victim = pair.Key;
                int totalDamage = Mathf.Max(0, pair.Value);
                if (victim == null || victim.hp <= 0 || totalDamage <= 0 || victim.location == null)
                {
                    continue;
                }

                UnitSystem.UnitBase source = lastSourceByVictim.TryGetValue(victim, out UnitSystem.UnitBase attacker)
                    ? attacker
                    : null;

                if (source == null)
                {
                    continue;
                }

                int hpBefore = victim.hp;
                bool attackResolved = source.OnAttack(victim, totalDamage);
                int realDamage = hpBefore - victim.hp;
                if (!attackResolved)
                {
                    continue;
                }

                string attackerCampName = source != null && source.camp != null
                    ? AIActionLogService.GetCampDisplayName(source.camp.type)
                    : "未知阵营";
                string defenderCampName = victim.camp != null
                    ? AIActionLogService.GetCampDisplayName(victim.camp.type)
                    : "未知阵营";

                AIActionLogService.AddLog(
                    $"{attackerCampName}对{defenderCampName}单位造成{realDamage}点伤害：位置({victim.location.x},{victim.location.y})，生命 {hpBefore} -> {victim.hp}");

                if (victim.hp <= 0)
                {
                    deadUnits.Add(victim);
                }
            }

            AwardCombatVictoryXp(validAttacks);

            foreach (UnitSystem.UnitBase deadUnit in deadUnits)
            {
                if (deadUnit == null || deadUnit.hp > 0)
                {
                    continue;
                }

                UnitSystem.UnitBase killer = lastSourceByVictim.TryGetValue(deadUnit, out UnitSystem.UnitBase source)
                    ? source
                    : null;
                MapBlock deathBlock = deadUnit.location;
                Camp deadCamp = deadUnit.camp;
                Camp killerCamp = killer != null ? killer.camp : null;

                if (killerCamp != null && killerCamp != deadCamp)
                {
                    killerCamp.AddScore("击杀单位", 100);
                    killerCamp.GainXp("击杀单位", BalanceTables.GetKillUnitXp(killerCamp.level));
                }

                deadUnit.OnDeath();

                if (deathBlock != null && killerCamp != null && killerCamp != deadCamp)
                {
                    TryOccupyDeathBlock(deathBlock, killerCamp);
                    TurnController.Instance.RepaintFog(killerCamp.type);
                }

                string attackerCampName = killerCamp != null
                    ? AIActionLogService.GetCampDisplayName(killerCamp.type)
                    : "未知阵营";
                string deadCampName = deadCamp != null
                    ? AIActionLogService.GetCampDisplayName(deadCamp.type)
                    : "未知阵营";
                Vector2Int deathPos = deathBlock != null ? new Vector2Int(deathBlock.x, deathBlock.y) : default;
                AIActionLogService.AddLog(
                    $"{attackerCampName}击杀了{deadCampName}单位：位置({deathPos.x},{deathPos.y})");
            }
        }

        private static void AddIncomingDamage(
            Dictionary<UnitSystem.UnitBase, int> totalIncomingDamage,
            Dictionary<UnitSystem.UnitBase, UnitSystem.UnitBase> lastSourceByVictim,
            UnitSystem.UnitBase victim,
            int damage,
            UnitSystem.UnitBase source)
        {
            if (victim == null || source == null || damage <= 0)
            {
                return;
            }

            if (!totalIncomingDamage.ContainsKey(victim))
            {
                totalIncomingDamage[victim] = 0;
            }

            totalIncomingDamage[victim] += Mathf.Max(0, damage);
            lastSourceByVictim[victim] = source;
        }

        /// <summary>
        /// 战斗胜利经验：同一场对战中“存活且对手死亡”的胜方获得经验。
        /// </summary>
        private static void AwardCombatVictoryXp(List<PendingUnitAttack> validAttacks)
        {
            if (validAttacks == null || validAttacks.Count == 0)
            {
                return;
            }

            foreach (PendingUnitAttack attack in validAttacks)
            {
                if (attack == null || attack.attacker == null || attack.target == null)
                {
                    continue;
                }

                bool attackerAlive = attack.attacker.hp > 0;
                bool targetAlive = attack.target.hp > 0;
                if (attackerAlive == targetAlive)
                {
                    continue;
                }

                Camp winnerCamp = attackerAlive ? attack.attacker.camp : attack.target.camp;
                if (winnerCamp == null)
                {
                    continue;
                }

                winnerCamp.GainXp("战斗胜利", BalanceTables.GetCombatVictoryXp(winnerCamp.level));
            }
        }

        private static bool CanQueueAttack(UnitSystem.UnitBase attacker, UnitSystem.UnitBase target, out string failReason)
        {
            failReason = null;
            if (attacker == null || target == null)
            {
                failReason = "攻击失败：目标不存在。";
                return false;
            }

            if (attacker == target)
            {
                failReason = "攻击失败：不能攻击自己。";
                return false;
            }

            if (attacker.camp == null || target.camp == null || attacker.location == null || target.location == null)
            {
                failReason = "攻击失败：单位状态无效。";
                return false;
            }

            if (attacker.camp == target.camp)
            {
                failReason = "攻击失败：不能攻击友方单位。";
                return false;
            }

            if (attacker.hp <= 0 || target.hp <= 0)
            {
                failReason = "攻击失败：攻击方或目标已死亡。";
                return false;
            }

            if (!IsInAttackRange(attacker, target))
            {
                failReason = "攻击失败：目标不在攻击范围内。";
                return false;
            }

            return true;
        }

        private static bool IsAttackStillValid(PendingUnitAttack attack)
        {
            if (attack == null || attack.attacker == null || attack.target == null)
            {
                return false;
            }

            if (attack.attacker.camp == null || attack.target.camp == null)
            {
                return false;
            }

            if (attack.attacker.hp <= 0 || attack.target.hp <= 0)
            {
                return false;
            }

            if (attack.target.location == null)
            {
                return false;
            }

            if (attack.attacker.camp == attack.target.camp)
            {
                return false;
            }

            return true;
        }

        private static bool IsInAttackRange(UnitSystem.UnitBase attacker, UnitSystem.UnitBase target)
        {
            int dx = Mathf.Abs(attacker.location.x - target.location.x);
            int dy = Mathf.Abs(attacker.location.y - target.location.y);
            return dx + dy <= Mathf.Max(1, attacker.atkRange);
        }

        /// <summary>
        /// 击杀后尝试占领死亡单位所在地块。
        /// </summary>
        private static void TryOccupyDeathBlock(MapBlock deathBlock, Camp occupierCamp)
        {
            if (deathBlock == null || occupierCamp == null)
            {
                return;
            }

            if (deathBlock.owner == occupierCamp.type)
            {
                return;
            }

            // 建筑地块不在“击杀即占领”逻辑里处理，统一改为“移动进入后占领”。
            if (deathBlock.hasBuilding && deathBlock.ownerBuilding != null)
            {
                return;
            }

            try
            {
                deathBlock.owner = occupierCamp.type;
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"占领击杀地块失败：{ex.Message}");
            }
        }
    }
}

