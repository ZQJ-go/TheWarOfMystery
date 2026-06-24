using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UIElements;

public class KeepUIInScreen : MonoBehaviour, IDragHandler
{
    // Start is called before the first frame update
    public RectTransform rectTransform;
    public Canvas canvas;

    void Start()
    {
    }

    public void OnDrag(PointerEventData eventData)
    {
        rectTransform.anchoredPosition += eventData.delta / canvas.scaleFactor;
        ClampToScreen();
    }

    void OnEnable()
    {
        ClampToScreen();
    }

    public void ClampToScreen()
    {
        Vector2 clampedPosition = rectTransform.anchoredPosition;
        Rect rect = rectTransform.rect;
        Rect canvasRect = canvas.pixelRect;

        float minX = (2 * rect.width - canvasRect.width) * rectTransform.pivot.x;
        float minY = (2 * rect.height - canvasRect.height) * rectTransform.pivot.y;
        float maxX = (canvasRect.width - 2 * rect.width) * rectTransform.pivot.x;
        float maxY = (canvasRect.height - 2 * rect.height) * rectTransform.pivot.y;

        clampedPosition.x = Mathf.Clamp(clampedPosition.x, minX, maxX);
        clampedPosition.y = Mathf.Clamp(clampedPosition.y, minY, maxY);

        rectTransform.anchoredPosition = clampedPosition;
    }

    public void OnPointerDown()
    {
        rectTransform.SetAsLastSibling();
    }
}
