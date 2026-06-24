using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(RadicalSlider))]
public class RadicalSliderEditor : Editor
{
    private SerializedProperty _valueProperty;
    private SerializedProperty _minValueProperty;
    private SerializedProperty _maxValueProperty;
    private SerializedProperty _wholeNumbersProperty;

    private void OnEnable()
    {
        _valueProperty = serializedObject.FindProperty("_value");
        _minValueProperty = serializedObject.FindProperty("minValue");
        _maxValueProperty = serializedObject.FindProperty("maxValue");
        _wholeNumbersProperty = serializedObject.FindProperty("wholeNumbers");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        DrawPropertiesExcluding(serializedObject, "_value");

        float minValue = _minValueProperty.floatValue;
        float maxValue = _maxValueProperty.floatValue;
        if (maxValue < minValue)
        {
            maxValue = minValue;
        }

        EditorGUI.BeginChangeCheck();
        if (_wholeNumbersProperty.boolValue)
        {
            int intMin = Mathf.RoundToInt(minValue);
            int intMax = Mathf.RoundToInt(maxValue);
            if (intMax < intMin)
            {
                intMax = intMin;
            }

            int currentValue = Mathf.RoundToInt(_valueProperty.floatValue);
            currentValue = EditorGUILayout.IntSlider("Value", currentValue, intMin, intMax);
            if (EditorGUI.EndChangeCheck())
            {
                _valueProperty.floatValue = currentValue;
            }
        }
        else
        {
            float currentValue = Mathf.Clamp(_valueProperty.floatValue, minValue, maxValue);
            currentValue = EditorGUILayout.Slider("Value", currentValue, minValue, maxValue);
            if (EditorGUI.EndChangeCheck())
            {
                _valueProperty.floatValue = currentValue;
            }
        }

        serializedObject.ApplyModifiedProperties();
    }
}
