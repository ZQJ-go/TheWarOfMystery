using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/* 
 * 描述：分数变化提示动画，暂定为向上漂浮的同时渐隐，持续2s
 * 作者：sine5RAD
 */
public class ScoreAddTipAnimation : MonoBehaviour
{
    public float duration = 2f; // 动画持续时间
    private float elapsedTime = 0f; // 已经过去的时间
    public float floatDistance = 20f; // 漂浮距离，可以根据需要调整
    // Update is called once per frame
    void Start()
    {
        elapsedTime = 0f; // 每次启用对象时重置时间
    }
    void Update()
    {
        elapsedTime += Time.deltaTime;
        if(elapsedTime >= duration)
        {
            Destroy(gameObject); // 动画结束后销毁对象
        }
        else
        {
            transform.Translate(Vector3.up * Time.deltaTime * floatDistance / duration); // 向上漂浮，速度为20，可以根据需要调整
            var text = GetComponent<TMPro.TextMeshProUGUI>();
            var color = text.color;
            color.a = duration / 2f; // 根据剩余时间调整透明度，持续2s完全透明
            text.color = color;
        }
    }
}
