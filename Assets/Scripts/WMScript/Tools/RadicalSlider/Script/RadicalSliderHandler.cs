using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class RadicalSliderHandler : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    public Image TargetImage;
    public RadicalSlider radicalSlider;
    private Vector3 _center;
    private float _radius;
    private bool _isDragging = false;

    void Start()
    {
        RefreshOrbitData();
    }

    public void SetRotation(float angle)
    {
        TargetImage.transform.rotation = Quaternion.Euler(0, 0, angle);
    }
    public void SetAngle(float angle)
    {
        RefreshOrbitData();
        float normalizedAngle = Mathf.Repeat(angle, 360f);
        SetRotation(normalizedAngle);

        float radians = normalizedAngle * Mathf.Deg2Rad;
        Vector3 offset = _center + new Vector3(Mathf.Cos(radians), Mathf.Sin(radians), 0f) * _radius;
        offset = _center + Quaternion.Euler(0f, 0f, 90f) * (offset - _center);
        transform.position = offset;
    }

    private void RefreshOrbitData()
    {
        if (TargetImage == null)
        {
            return;
        }

        RectTransform rect = radicalSlider.gameObject.GetComponent<RectTransform>();
        _center = rect.position;
        _radius = rect.sizeDelta.x / 2;
        //Debug.Log($"Center: {_center}, Radius: {_radius}");
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!IsInteractable())
        {
            _isDragging = false;
            return;
        }

        _isDragging = true;
        UpdateAngleFromPointer(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!_isDragging || !IsInteractable())
        {
            return;
        }

        UpdateAngleFromPointer(eventData);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        _isDragging = false;
    }

    private void UpdateAngleFromPointer(PointerEventData eventData)
    {
        RefreshOrbitData();

        Camera eventCamera = eventData.pressEventCamera;
        Vector2 centerScreen = RectTransformUtility.WorldToScreenPoint(eventCamera, _center);
        Vector2 direction = centerScreen - eventData.position;
        float angle = -Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;

        radicalSlider.SetAngle(angle);
        SetRotation(angle);
    }

    private bool IsInteractable()
    {
        return radicalSlider != null && radicalSlider.interactable;
    }
}
