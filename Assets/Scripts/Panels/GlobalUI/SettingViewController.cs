using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WMGame.WMScript.UIFrame;

/* 
 * 描述：
 * 作者：sine5RAD
 */
public class SettingViewController : MonoBehaviour
{
    private static float _minBrightness = 0.1f;
    private static float _maxBrightness = 2.0f;
    private const string ResolutionIndexKey = "Settings.ResolutionIndex";
    private const string FullScreenKey = "Settings.FullScreen";
    private const string BrightnessKey = "Settings.Brightness";

    private enum Resolution
    {
        _1920x1080,
        _1280x720,
        _800x600
    }
    public TMP_Dropdown resolutionDropdown;
    public Toggle fullScreenToggle;
    public Slider brightnessSlider;
    private BrigSatuCont _brigSatuCont;
    private bool _isInitializing;

    // Start is called before the first frame update
    void Start()
    {
        _brigSatuCont = FindObjectOfType<BrigSatuCont>();

        _isInitializing = true;
        LoadSettingsToUI();
        _isInitializing = false;

        resolutionDropdown.onValueChanged.AddListener(OnResolutionChanged);
        fullScreenToggle.onValueChanged.AddListener(OnFullScreenChanged);
        brightnessSlider.minValue = _minBrightness;
        brightnessSlider.maxValue = _maxBrightness;
        brightnessSlider.onValueChanged.AddListener(OnBrightnessChanged);
    }

    // Update is called once per frame
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (UIManager.Instance.CurrentPanel != null &&
                UIManager.Instance.CurrentPanel.uiType.Name == SettingView.uiType.Name)
            {
                SaveSettings();
                UIManager.Instance.Pop();
            }
        }
    }
    private void OnResolutionChanged(int index)
    {
        switch ((Resolution)index)
        {
            case Resolution._1920x1080:
                Screen.SetResolution(1920, 1080, Screen.fullScreen);
                break;
            case Resolution._1280x720:
                Screen.SetResolution(1280, 720, Screen.fullScreen);
                break;
            case Resolution._800x600:
                Screen.SetResolution(800, 600, Screen.fullScreen);
                break;
        }

        if (!_isInitializing)
        {
            SaveSettings();
        }
    }
    private void OnFullScreenChanged(bool isFullScreen)
    {
        Screen.fullScreen = isFullScreen;

        if (!_isInitializing)
        {
            SaveSettings();
        }
    }

    private void OnBrightnessChanged(float value)
    {
        if (_brigSatuCont != null)
        {
            _brigSatuCont.brightness = value;
        }

        if (!_isInitializing)
        {
            SaveSettings();
        }
    }

    private void LoadSettingsToUI()
    {
        brightnessSlider.minValue = _minBrightness;
        brightnessSlider.maxValue = _maxBrightness;

        int defaultResolutionIndex = 0;
        int resolutionIndex = Mathf.Clamp(PlayerPrefs.GetInt(ResolutionIndexKey, defaultResolutionIndex), 0, 2);
        bool isFullScreen = PlayerPrefs.GetInt(FullScreenKey, Screen.fullScreen ? 1 : 0) == 1;
        float brightness = PlayerPrefs.GetFloat(BrightnessKey, 1.0f);
        brightness = Mathf.Clamp(brightness, _minBrightness, _maxBrightness);

        fullScreenToggle.isOn = isFullScreen;
        OnFullScreenChanged(isFullScreen);

        resolutionDropdown.value = resolutionIndex;
        OnResolutionChanged(resolutionIndex);

        brightnessSlider.value = brightness;
        OnBrightnessChanged(brightness);
    }

    private void SaveSettings()
    {
        PlayerPrefs.SetInt(ResolutionIndexKey, resolutionDropdown.value);
        PlayerPrefs.SetInt(FullScreenKey, fullScreenToggle.isOn ? 1 : 0);
        PlayerPrefs.SetFloat(BrightnessKey, brightnessSlider.value);
        PlayerPrefs.Save();
    }
}
