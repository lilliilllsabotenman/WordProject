// Editor/NVSEditor/NovelEventManagerEditor.cs
using UnityEditor;
using UnityEngine;

namespace NVSEditor
{
    // NovelEventManagerのInspectorの一番上に、Novel Event Editorを開くボタンを追加する。
    // ボタンの下は通常のInspectorをそのまま表示する。
    [CustomEditor(typeof(NovelEventManager))]
    public class NovelEventManagerEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            if (GUILayout.Button("Novel Event Editor を開く", GUILayout.Height(28)))
            {
                VisualScriptingEditorWindow.Open();
            }

            EditorGUILayout.Space();

            DrawDefaultInspector();
        }
    }
}
