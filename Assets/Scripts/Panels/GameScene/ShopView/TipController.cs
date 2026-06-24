using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/* 
 * 描述：
 * 作者：sine5RAD
 */
public class TipController : MonoBehaviour, IPointerExitHandler
{
    public TextMeshProUGUI tipText; // 提示文本组件
    public void ShowTip(string message)
    {
        if (tipText != null)
        {
            tipText.text = message;
            tipText.gameObject.SetActive(true);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        gameObject.SetActive(false);
    }
}
