using System;
using System.Collections;
using System.Collections.Generic;
using CampSystem;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using WMGame.WMScript.Singleton;

/* 
 * 描述：分数增加提示工厂，负责在游戏界面上生成分数增加的提示
 * 作者：sine5RAD
 */
public class ScoreAddTipFactory : MonoSingleton<ScoreAddTipFactory>
{
    public GameObject scoreAddTipPrefab; // 分数增加提示的预制体
    public GameObject ScoreTip; // 分数增加提示的父物体，生成的提示会被放在这个物体下
    private Queue<GameObject> activeTips = new Queue<GameObject>(); // 活跃的提示队列
    public readonly float 提示队列出队间隔 = 0.4f;
    private float timer = 0f;
    public void CreateScoreAddTip(string info, int amount)
    {
        var tipObj = Instantiate(scoreAddTipPrefab, ScoreTip.transform);
        var tip = tipObj.GetComponent<TextMeshProUGUI>();
        tip.text = $"{info}: {amount.ToString("+0")}"; // 设置提示文本
        // Debug.Log($"创建分数增加提示: {tip.text}"); // 输出日志，检查提示文本是否正确
        tip.color = amount >= 0 ? tip.color : Color.red; // 根据分数增量设置文本颜色，正数为绿色，负数为红色
        SetRandomPositionBelowScoreTip(tipObj);
        tipObj.SetActive(false); // 先将提示对象设置为不活跃，等待出队时再激活显示
        activeTips.Enqueue(tipObj); // 将提示对象加入活跃队列

    }
    /// <summary>
    /// 随机化提示对象的位置，使其在分数提示区域内随机出现
    /// </summary>
    /// <param name="tipObj">要设置位置的提示对象</param>
    private void SetRandomPositionBelowScoreTip(GameObject tipObj)
    {
        RectTransform parentRect = ScoreTip != null ? ScoreTip.GetComponent<RectTransform>() : null;
        RectTransform tipRect = tipObj.GetComponent<RectTransform>();

        if (parentRect != null && tipRect != null)
        {
            float halfWidth = parentRect.rect.width * 0.5f;
            float minX = -halfWidth * 2f;
            float maxX = halfWidth * 2f;

            float minY = -parentRect.rect.height * 2f;
            float maxY = parentRect.rect.height * 2f;

            tipRect.anchoredPosition = new Vector2(
                UnityEngine.Random.Range(minX, maxX),
                UnityEngine.Random.Range(minY, maxY)
            );
            return;
        }
        else throw new Exception("ScoreTip或其RectTransform组件未找到，无法设置提示位置");
    }

    void Update()
    {
        timer += Time.deltaTime;
        if (timer >= 提示队列出队间隔 && activeTips.Count > 0)
        {
            var tipObj = activeTips.Dequeue();
            tipObj.SetActive(true); // 激活提示对象，使其显示在界面上
            timer = 0f; // 重置计时器
        }
    }
}
