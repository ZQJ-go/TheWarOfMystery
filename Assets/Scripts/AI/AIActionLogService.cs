using System;
using System.Collections.Generic;
using CampSystem;
using TurnSystem;
using UnityEngine;

namespace AISystem
{
    /// <summary>
    /// AI 行动日志服务：负责日志收集、裁剪、历史读取与 UI 事件广播。
    /// </summary>
    public static class AIActionLogService
    {
        /// <summary>
        /// 单条日志数据结构（消息文本 + 所属回合）。
        /// </summary>
        private class LogEntry
        {
            public string message;
            public int turn;
        }

        // 外部（UI等）订阅此事件以实时刷新日志显示。
        public static event Action<string> OnLogAdded;

        private const int MaxHistoryCount = 300; // 历史日志最大条数
        private const int KeepRecentTurnCount = 3; // 最少保留最近N个回合
        private static readonly List<LogEntry> HistoryBuffer = new List<LogEntry>(); // 内部结构化缓存
        private static readonly List<string> HistoryView = new List<string>(); // 对外只读字符串视图
        private static int _latestTurn = 1; // 已知最新回合号

        /// <summary>
        /// 历史日志只读视图：供日志面板初始化加载。
        /// </summary>
        public static IReadOnlyList<string> History
        {
            get
            {
                HistoryView.Clear();
                foreach (LogEntry entry in HistoryBuffer)
                {
                    HistoryView.Add(entry.message);
                }

                return HistoryView;
            }
        }

        /// <summary>
        /// 新增日志：记录回合、裁剪历史、打印控制台并触发更新事件。
        /// </summary>
        public static void AddLog(string message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                return;
            }

            int turn = ResolveCurrentTurn();
            if (turn > _latestTurn)
            {
                _latestTurn = turn;
            }

            HistoryBuffer.Add(new LogEntry
            {
                message = message,
                turn = turn
            });

            TrimOldLogs();
            // Debug.Log($"[行动日志] {message}");
            OnLogAdded?.Invoke(message);
        }

        /// <summary>
        /// 清空日志缓存，通常在新对局初始化时调用。
        /// </summary>
        public static void ClearLogs()
        {
            HistoryBuffer.Clear();
            HistoryView.Clear();
            _latestTurn = 1;
        }

        /// <summary>
        /// 阵营枚举到显示名映射。
        /// </summary>
        public static string GetCampDisplayName(CampType campType)
        {
            switch (campType)
            {
                case CampType.人类:
                    return "人类";
                case CampType.兽人:
                    return "兽人";
                case CampType.半神:
                    return "半神";
                case CampType.无:
                    return "无主";
                default:
                    return campType.ToString();
            }
        }

        /// <summary>
        /// 获取当前回合号：优先读取 TurnController，失败则回退到已知回合。
        /// </summary>
        private static int ResolveCurrentTurn()
        {
            TurnController turnController = UnityEngine.Object.FindObjectOfType<TurnController>();
            if (turnController != null)
            {
                return Mathf.Max(1, turnController.currentTurn);
            }

            return _latestTurn;
        }

        /// <summary>
        /// 日志裁剪：先按回合窗口清理，再按总条数上限截断。
        /// </summary>
        private static void TrimOldLogs()
        {
            int minTurn = Mathf.Max(1, _latestTurn - KeepRecentTurnCount + 1);
            HistoryBuffer.RemoveAll(entry => entry.turn < minTurn);

            if (HistoryBuffer.Count > MaxHistoryCount)
            {
                HistoryBuffer.RemoveRange(0, HistoryBuffer.Count - MaxHistoryCount);
            }
        }
    }
}
