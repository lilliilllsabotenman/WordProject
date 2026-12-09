// Editor/VisualScriptingEditorWindow.cs
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.IMGUI.Controls;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace NVSEditor
{
    public class VisualScriptingEditorWindow : EditorWindow
    {
        // 新規グラフを作るときに保存ダイアログが最初に開くフォルダ。
        public const string DefaultGraphFolder = "Assets/Data/NovelGraphs";

        // 編集中のグラフ。ドメインリロード後も開き直せるようシリアライズしておく。
        [SerializeField] private VisualScriptingGraphData _graphData;

        private VisualScriptingGraphView _graphView;
        private VariablesPanel _variablesPanel;
        private ObjectField _graphField;
        private Button _targetTypeButton;

        [MenuItem("Window/Novel Event Editor")]
        public static VisualScriptingEditorWindow Open()
        {
            VisualScriptingEditorWindow window = GetWindow<VisualScriptingEditorWindow>();
            window.titleContent = new GUIContent("Novel Event");
            window.minSize = new Vector2(800, 600);
            return window;
        }

        // Projectウィンドウでグラフアセットをダブルクリックしたときに、このエディターで開く。
        [OnOpenAsset]
        public static bool OnOpenAsset(EntityId entityId, int line)
        {
            if (EditorUtility.EntityIdToObject(entityId) is not VisualScriptingGraphData data) return false;

            Open().OpenGraph(data);
            return true;
        }

        private void OnEnable()
        {
            titleContent = new GUIContent("Novel Event");
            ConstructGraphView();
            AddToolbar();
            OpenGraph(_graphData);
            Undo.undoRedoPerformed += OnUndoRedo;
        }

        private void ConstructGraphView()
        {
            _graphView = new VisualScriptingGraphView
            {
                name = "Novel Event Graph"
            };
            // ウィンドウ全体に広げる
            _graphView.StretchToParentSize();
            rootVisualElement.Add(_graphView);

            _variablesPanel = new VariablesPanel();
            _variablesPanel.Changed += _graphView.SyncSerializedObject;
            _variablesPanel.style.position = Position.Absolute;
            _variablesPanel.style.right = 0;
            _variablesPanel.style.top = 20;
            _variablesPanel.style.bottom = 0;
            rootVisualElement.Add(_variablesPanel);
        }

        private void AddToolbar()
        {
            Toolbar toolbar = new Toolbar();

            ToolbarButton newBtn = new ToolbarButton(CreateNewGraph) { text = "新規" };

            _graphField = new ObjectField
            {
                objectType = typeof(VisualScriptingGraphData),
                allowSceneObjects = false
            };
            _graphField.style.width = 220;
            _graphField.RegisterValueChangedCallback(evt =>
            {
                if (evt.newValue == _graphData) return;
                OpenGraph(evt.newValue as VisualScriptingGraphData);
            });

            ToolbarButton saveBtn = new ToolbarButton(SaveGraph) { text = "保存" };

            _targetTypeButton = new ToolbarButton { text = "Target: (未選択)" };
            _targetTypeButton.clicked += OnTargetTypeClicked;

            toolbar.Add(newBtn);
            toolbar.Add(_graphField);
            toolbar.Add(saveBtn);
            toolbar.Add(_targetTypeButton);
            rootVisualElement.Add(toolbar);
        }

        // グラフを切り替える。編集内容はその場でアセットに入っているので、切り替え前の確認は要らない。
        public void OpenGraph(VisualScriptingGraphData data)
        {
            _graphData = data;
            _graphField?.SetValueWithoutNotify(data);
            _variablesPanel.SetGraphData(data);
            UpdateTargetTypeLabel();

            _graphView.Load(data);
        }

        // Undo/Redoでアセットの中身が戻るので、表示をアセットに合わせて作り直す。
        private void OnUndoRedo()
        {
            if (_graphData == null) return;
            OpenGraph(_graphData);
        }

        private void CreateNewGraph()
        {
            EnsureFolderExists(DefaultGraphFolder);
            string path = EditorUtility.SaveFilePanelInProject(
                "新規グラフの作成", "NovelGraph", "asset", "グラフの保存先を選んでください", DefaultGraphFolder);
            if (string.IsNullOrEmpty(path)) return;

            VisualScriptingGraphData data = CreateInstance<VisualScriptingGraphData>();
            AssetDatabase.CreateAsset(data, path);
            AssetDatabase.SaveAssets();

            OpenGraph(data);
        }

        // 編集中のグラフを今すぐディスクに書き込む(プロジェクトの保存でも書き込まれる)。
        private void SaveGraph()
        {
            if (_graphData == null)
            {
                EditorUtility.DisplayDialog("保存できません", "グラフが開かれていません。「新規」で作成するか、グラフを選んでください。", "OK");
                return;
            }

            GraphSerializer.Save(_graphData, _graphView.edges);
        }

        private void OnTargetTypeClicked()
        {
            if (_graphData == null) return;

            AdvancedDropdownState state = new AdvancedDropdownState();
            TargetTypeDropdown dropdown = new TargetTypeDropdown(state, SetTargetType);
            dropdown.Show(_targetTypeButton.worldBound);
        }

        private void SetTargetType(Type type)
        {
            if (_graphData == null) return;

            _graphData.TargetTypeName = type.AssemblyQualifiedName;
            EditorUtility.SetDirty(_graphData);
            AssetDatabase.SaveAssets();
            _graphView.SyncSerializedObject();

            UpdateTargetTypeLabel();
        }

        private void UpdateTargetTypeLabel()
        {
            if (_targetTypeButton == null) return;

            _targetTypeButton.SetEnabled(_graphData != null);

            Type type = _graphData != null && !string.IsNullOrEmpty(_graphData.TargetTypeName)
                ? Type.GetType(_graphData.TargetTypeName)
                : null;
            _targetTypeButton.text = "Target: " + (type != null ? type.Name : "(未選択)");
        }

        internal static void EnsureFolderExists(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;

            string parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(parent)) EnsureFolderExists(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }

        private void OnDisable()
        {
            Undo.undoRedoPerformed -= OnUndoRedo;

            // OnEnableで全要素(ツールバー含む)を作り直すため、ここで全部外しておく。
            rootVisualElement.Clear();
        }
    }
}
