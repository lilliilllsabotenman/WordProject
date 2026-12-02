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
            OpenGraph(_graphData, askToSave: false);
        }

        private void ConstructGraphView()
        {
            _graphView = new VisualScriptingGraphView
            {
                name = "Novel Event Graph"
            };
            // ウィンドウ全体に広げる
            _graphView.StretchToParentSize();
            _graphView.graphViewChanged += change =>
            {
                hasUnsavedChanges = true;
                return change;
            };
            _graphView.NodeAdded += () => hasUnsavedChanges = true;
            rootVisualElement.Add(_graphView);

            _variablesPanel = new VariablesPanel();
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

        // グラフを切り替える。未保存の変更があれば先に保存するか確認する。
        public void OpenGraph(VisualScriptingGraphData data, bool askToSave = true)
        {
            if (askToSave && !ConfirmDiscardChanges())
            {
                // キャンセルされたら選択欄を元のグラフに戻す
                _graphField?.SetValueWithoutNotify(_graphData);
                return;
            }

            _graphData = data;
            _graphField?.SetValueWithoutNotify(data);
            _graphView.GraphData = data;
            _variablesPanel.SetGraphData(data);
            UpdateTargetTypeLabel();

            GraphSerializer.Load(data, _graphView);
            hasUnsavedChanges = false;
        }

        // 未保存の変更があるときに「保存/破棄/キャンセル」を聞く。続行してよければtrue。
        private bool ConfirmDiscardChanges()
        {
            if (!hasUnsavedChanges || _graphData == null) return true;

            int choice = EditorUtility.DisplayDialogComplex(
                "未保存の変更",
                $"「{_graphData.name}」に保存されていない変更があります。保存しますか？",
                "保存", "キャンセル", "破棄");

            switch (choice)
            {
                case 0: return SaveGraphInternal();
                case 2: return true;
                default: return false;
            }
        }

        private void CreateNewGraph()
        {
            if (!ConfirmDiscardChanges()) return;

            EnsureFolderExists(DefaultGraphFolder);
            string path = EditorUtility.SaveFilePanelInProject(
                "新規グラフの作成", "NovelGraph", "asset", "グラフの保存先を選んでください", DefaultGraphFolder);
            if (string.IsNullOrEmpty(path)) return;

            VisualScriptingGraphData data = CreateInstance<VisualScriptingGraphData>();
            AssetDatabase.CreateAsset(data, path);
            AssetDatabase.SaveAssets();

            OpenGraph(data, askToSave: false);
        }

        private void SaveGraph()
        {
            if (_graphData == null)
            {
                EditorUtility.DisplayDialog("保存できません", "グラフが開かれていません。「新規」で作成するか、グラフを選んでください。", "OK");
                return;
            }

            SaveGraphInternal();
        }

        private bool SaveGraphInternal()
        {
            bool saved = GraphSerializer.Save(_graphData, _graphView.nodes, _graphView.edges);
            if (saved) hasUnsavedChanges = false;
            return saved;
        }

        // ウィンドウを閉じるときに未保存の変更があると、Unity標準の確認ダイアログからここが呼ばれる。
        public override void SaveChanges()
        {
            if (SaveGraphInternal()) base.SaveChanges();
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
            // OnEnableで全要素(ツールバー含む)を作り直すため、ここで全部外しておく。
            rootVisualElement.Clear();
        }
    }
}
