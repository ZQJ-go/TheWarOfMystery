using System.Collections;
using System.Collections.Generic;
using Unity.Burst.CompilerServices;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using UnityEngine.XR;

/* 
 * 描述：圆形滑动条组件，模仿了Unity的Slider组件，提供了圆形滑动条的功能，支持设置初始角度和终止角度，支持重置功能，支持忽略圈内的交互。
 * 作者：sine5RAD
 */
public class RadicalSlider : MonoBehaviour
{
    public bool interactable = true;
    public float firstAngle = 30;
    public float secondAngle = 330;
    public RadicalSliderHandler handler;
    [SerializeField] private float _value;
    public float minValue = 0;
    public float maxValue = 1;
    public float value
    {
        get => _value;
        set
        {
            _value = Mathf.Clamp(value, minValue, maxValue);
            if (wholeNumbers)
            {
                _value = Mathf.Round(_value);
            }

            ApplyValueToVisuals();
            onValueChanged?.Invoke(_value);
        }
    }
    public bool wholeNumbers = false;
    public Image HandlerImage;// 滑块图片
    private float _handleRadius;
    public Image fillImage;// 填充图片
    [SerializeField] private Color32 _fillImageColor = new Color32(255, 255, 255, 255);
    public Color32 fillImageColor
    {
        get => _fillImageColor;
        set
        {
            _fillImageColor = value;
            if (fillImage != null)
            {
                fillImage.color = _fillImageColor;
            }
        }
    }
    public Image backgroundImage;// 背景图片
    [SerializeField] private Color32 _backgroundImageColor = new Color32(255, 255, 255, 255);
    public Color32 backgroundImageColor
    {
        get => _backgroundImageColor;
        set
        {
            _backgroundImageColor = value;
            if (backgroundImage != null)
            {
                backgroundImage.color = _backgroundImageColor;
            }
        }
    }

    public UnityAction<float> onValueChanged;// 值改变事件，参数为当前值
    public UnityAction onReachMinValue;// 达到最小值事件
    public UnityAction onReachMaxValue;// 达到最大值事件

    // Start is called before the first frame update
    void Start()
    {
        _handleRadius = fillImage.GetComponent<RectTransform>().sizeDelta.x / 2;
        ApplyImageColors();
        ApplyRotation();
        value = _value;
        if (backgroundImage != null)
        {
            backgroundImage.fillAmount = (secondAngle - firstAngle) / 360f;
        }
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    private void ApplyImageColors()
    {
        if (fillImage != null)
        {
            fillImage.color = _fillImageColor;
        }

        if (backgroundImage != null)
        {
            backgroundImage.color = _backgroundImageColor;
        }
    }

    private void OnValidate()
    {
        if (maxValue < minValue)
        {
            maxValue = minValue;
        }

        ApplyRotation();
        value = _value;
        ApplyImageColors();
    }

    private void ApplyRotation()
    {
        transform.rotation = Quaternion.Euler(0, 0, -firstAngle);
    }

    private void ApplyValueToVisuals()
    {
        if (HandlerImage == null || fillImage == null)// Handler可以为null
        {
            return;
        }

        float angleRange = secondAngle - firstAngle;
        if(angleRange < 0)
        {
            angleRange += 360;
        }
        if (Mathf.Approximately(angleRange, 0f))
        {
            return;
        }

        float range = maxValue - minValue;
        if (Mathf.Approximately(range, 0f))
        {
            return;
        }

        float ratio = (_value - minValue) / range;
        float angle = Mathf.Lerp(firstAngle, secondAngle, ratio * 360 / angleRange) - firstAngle;
        HandlerImage.transform.rotation = Quaternion.Euler(0, 0, -(angle + firstAngle));
        if (handler != null)
        {
            handler.SetAngle(-(angle + firstAngle));
        }
        fillImage.fillAmount = angle / 360f;
    }

    /// <summary>
    /// 外部强制刷新：用于运行时动态修改 min/max/value 后立即重绘环形进度。
    /// </summary>
    public void ForceRefreshVisuals()
    {
        ApplyRotation();
        ApplyImageColors();
        ApplyValueToVisuals();
    }

    public void SetAngle(float angle)
    {
        if(angle < 0)
        {
            angle += 360;
        }
        value = (maxValue - minValue) * Mathf.InverseLerp(firstAngle, secondAngle, angle);
    }
}
