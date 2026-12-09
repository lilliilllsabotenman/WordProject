using UnityEditor;
using UnityEngine;

// [Label] が付いたフィールドを、指定した名前で描画する
[CustomPropertyDrawer(typeof(LabelAttribute))]
public class LabelDrawer : PropertyDrawer
{
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        label.text = ((LabelAttribute)attribute).text;
        EditorGUI.PropertyField(position, property, label, true);
    }

    // 子を持つ型 (ItemUIData など) でも、開いたときの高さが合うようにする
    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        return EditorGUI.GetPropertyHeight(property, label, true);
    }
}
