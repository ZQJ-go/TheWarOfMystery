using System.Collections;
using CampSystem;
using TMPro;
using TurnSystem;
using UnityEngine;
using UnityEngine.UI;

public class UnitHpView : MonoBehaviour
{
    private static float hpAnimDuration = 0.3f;

    public UnitSystem.UnitBase unit;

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
        if (_hpText == null)
        {
            _hpText = CreateHpText(_hpSlider.transform);
        }

        if (unit == null)
        {
            Debug.LogError($"{gameObject.name}: Unit reference is null!");
            return;
        }

        _hpSlider.maxValue = unit.maxHP;
        _hpSlider.value = unit.hp;
        RefreshHpText(unit.hp);

        unit.onHpChanged += UpdateHp;

        UpdateVisibilityForPlayerCamp();

        if (TurnController.Instance != null)
        {
            TurnController.Instance.onFogRepainted += OnFogRepainted;
        }
    }

    private void OnDestroy()
    {
        if (unit != null)
        {
            unit.onHpChanged -= UpdateHp;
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
        if (unit != null && unit.location != null)
        {
            Camp playerCamp = CampDb.Instance != null ? CampDb.Instance.playerCamp : null;
            shouldShow = playerCamp != null && unit.location.isVisibleToCamp[playerCamp.type];
        }

        Transform canvasTransform = transform.Find("Canvas");
        if (canvasTransform != null && canvasTransform.gameObject.activeSelf != shouldShow)
        {
            canvasTransform.gameObject.SetActive(shouldShow);
        }
    }

    private void RefreshHpText(int currentHp)
    {
        if (_hpText == null || unit == null)
        {
            return;
        }

        _hpText.text = $"{Mathf.Max(0, currentHp)}/{Mathf.Max(1, unit.maxHP)}";
    }

    private TMP_Text CreateHpText(Transform parent)
    {
        GameObject textGo = new GameObject("HpText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textGo.layer = LayerMask.NameToLayer("UI");
        textGo.transform.SetParent(parent, false);

        RectTransform rect = textGo.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(120f, 20f);
        rect.localScale = Vector3.one;

        TextMeshProUGUI text = textGo.GetComponent<TextMeshProUGUI>();
        text.text = "0/0";
        text.fontSize = 10f;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.raycastTarget = false;

        return text;
    }
}
