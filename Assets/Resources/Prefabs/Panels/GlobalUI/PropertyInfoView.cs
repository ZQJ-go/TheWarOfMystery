using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using WMGame.WMScript.UIFrame;

/* 
 * 描述：
 * 作者：sine5RAD
 */
public class PropertyInfoView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public string infoText; // 显示的文本内容
    public GameObject infoView; // 悬停后显示的UI对象
    private Canvas rootCanvas; // UI根Canvas
    public float hoverDelay = 3f; // 悬停触发时间

    private RectTransform _infoRect;
    private RectTransform _canvasRect;
    private Coroutine _hoverCoroutine;
    private bool _isHovering;
    private bool _resetFlg = false;

    void Awake()
    {
        rootCanvas = UIManager.Instance.canvasObj.GetComponent<Canvas>();
        if (rootCanvas == null)
        {
            rootCanvas = GetComponentInParent<Canvas>();
        }

        if (rootCanvas != null)
        {
            _canvasRect = rootCanvas.GetComponent<RectTransform>();
        }

        if (infoView != null)
        {
            _infoRect = infoView.GetComponent<RectTransform>();
            infoView.SetActive(false);
        }
    }
    void OnDestroy()
    {
        if (_hoverCoroutine != null)
        {
            StopCoroutine(_hoverCoroutine);
        }
        infoView.SetActive(false);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        Debug.Log($"鼠标进入：{gameObject.name}");
        _isHovering = true;
        if (_hoverCoroutine != null)
        {
            StopCoroutine(_hoverCoroutine);
        }
        _hoverCoroutine = StartCoroutine(ShowAfterDelay());
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (_hoverCoroutine != null)
        {
            StopCoroutine(_hoverCoroutine);
            _hoverCoroutine = null;
        }

    }

    private IEnumerator ShowAfterDelay()
    {
        yield return new WaitForSeconds(hoverDelay);

        if (!_isHovering || infoView == null)
        {
            yield break;
        }

        ShowInfoView(Input.mousePosition);
        _hoverCoroutine = null;
    }

    private void ShowInfoView(Vector2 screenPosition)
    {
        if (infoView == null)
        {
            return;
        }
        infoView.SetActive(true);
        infoView.GetComponent<TipController>().ShowTip(infoText);

        if (_infoRect == null)
        {
            _infoRect = infoView.GetComponent<RectTransform>();
        }

        if (_canvasRect == null && rootCanvas != null)
        {
            _canvasRect = rootCanvas.GetComponent<RectTransform>();
        }

        if (_infoRect != null)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(_infoRect);
            MoveInfoView(screenPosition);
        }
        else
        {
            infoView.transform.position = screenPosition;
        }
    }

    private void MoveInfoView(Vector2 screenPosition)
    {
        Vector2 pos;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(rootCanvas.GetComponent<RectTransform>(), Input.mousePosition, rootCanvas.worldCamera, out pos);
        pos.x -= infoView.GetComponent<RectTransform>().rect.width / 2;
        pos.y -= infoView.GetComponent<RectTransform>().rect.height / 2;
        infoView.gameObject.SetActive(true);
        infoView.GetComponent<RectTransform>().anchoredPosition = pos;
    }

    private void HideInfoView()
    {
        if (infoView != null)
        {
            infoView.SetActive(false);
        }
    }
}
