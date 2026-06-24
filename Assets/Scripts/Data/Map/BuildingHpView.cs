using System.Collections;
using BuildingSystem;
using CampSystem;
using TMPro;
using TurnSystem;
using UnityEngine;
using UnityEngine.UI;

public class BuildingHpView : MonoBehaviour
{
    private static float hpAnimDuration = 0.3f;

    public BuildingBase building;

    private Slider _hpSlider;
    private TMP_Text _hpText;
    private Coroutine _hpAnimCoroutine;

    private void Start()
    {
        Transform canvasTransform = transform.Find("Canvas");
        if (canvasTransform == null)
        {
            Debug.LogError($"{gameObject.name}: Canvas not found!");
            return;
        }

        Canvas canvas = canvasTransform.GetComponent<Canvas>();
        if (canvas != null)
        {
            canvas.sortingLayerName = "VisibleHp";
        }

        Transform hpSliderTransform = canvasTransform.Find("HpSlider");
        _hpSlider = hpSliderTransform != null ? hpSliderTransform.GetComponent<Slider>() : null;
        if (_hpSlider == null)
        {
            Debug.LogError($"{gameObject.name}: HpSlider not found!");
            return;
        }

        Transform hpTextTransform = canvasTransform.Find("HpSlider/HpText");
        if (hpTextTransform == null)
        {
            hpTextTransform = canvasTransform.Find("HpText");
        }
        _hpText = hpTextTransform != null ? hpTextTransform.GetComponent<TMP_Text>() : null;

        if (building == null)
        {
            Debug.LogError($"{gameObject.name}: Building reference is null!");
            return;
        }

        _hpSlider.maxValue = building.maxHp;
        _hpSlider.value = building.hp;
        RefreshHpText(building.hp);

        building.onHpChanged += UpdateHp;

        UpdateVisibilityForPlayerCamp();

        if (TurnController.Instance != null)
        {
            TurnController.Instance.onFogRepainted += OnFogRepainted;
        }
    }

    private void OnDestroy()
    {
        if (building != null)
        {
            building.onHpChanged -= UpdateHp;
        }

        if (TurnController.Instance != null)
        {
            TurnController.Instance.onFogRepainted -= OnFogRepainted;
        }
    }

    private void UpdateHp(int hp)
    {
        if (_hpAnimCoroutine != null)
        {
            StopCoroutine(_hpAnimCoroutine);
            _hpAnimCoroutine = null;
        }

        _hpAnimCoroutine = StartCoroutine(AnimateHp(_hpSlider.value, hp));
    }

    private IEnumerator AnimateHp(float from, float to)
    {
        float elapsed = 0f;
        while (elapsed < hpAnimDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / hpAnimDuration);
            _hpSlider.value = Mathf.Lerp(from, to, t);
            RefreshHpText(Mathf.RoundToInt(_hpSlider.value));
            yield return null;
        }

        _hpSlider.value = to;
        RefreshHpText(Mathf.RoundToInt(to));
        _hpAnimCoroutine = null;
    }

    private void OnFogRepainted(CampType campType)
    {
        Camp playerCamp = CampDb.Instance != null ? CampDb.Instance.playerCamp : null;
        if (playerCamp == null || campType != playerCamp.type)
        {
            return;
        }

        UpdateVisibilityForPlayerCamp();
    }

    private void UpdateVisibilityForPlayerCamp()
    {
        bool shouldShow = false;
        if (building != null && building.location != null)
        {
            Camp playerCamp = CampDb.Instance != null ? CampDb.Instance.playerCamp : null;
            shouldShow = playerCamp != null && building.location.isVisibleToCamp[playerCamp.type];
        }

        Transform canvasTransform = transform.Find("Canvas");
        if (canvasTransform != null && canvasTransform.gameObject.activeSelf != shouldShow)
        {
            canvasTransform.gameObject.SetActive(shouldShow);
        }
    }

    private void RefreshHpText(int currentHp)
    {
        if (_hpText == null || building == null)
        {
            return;
        }

        _hpText.text = $"{Mathf.Max(0, currentHp)}/{Mathf.Max(1, building.maxHp)}";
    }
}
