// Editor/NVSEditor/LegacyListConverter.cs
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NVSEditor
{
    // NovelEventManagerの旧リスト(novelGameSettings)を、同じ順番で再生するイベントグラフに変換する。
    // 「開始 → 会話/アニメ/サウンド → … 」と1本につないだグラフを Assets/Data/NovelGraphs に作り、eventGraphに設定する。
    // 旧リスト自体は消さない(変換結果を確認してから、別途フィールドごと削除する)。
    // TODO: 全シーンの変換を確認し、NovelEventManager.novelGameSettingsを削除したらこのクラスも削除する。
    public static class LegacyListConverter
    {
        private const string ScenesFolder = "Assets/Scenes";
        private const int NodesPerRow = 5;

        [MenuItem("Tools/Novel Event/旧リストをグラフに変換")]
        public static void ConvertAllScenes()
        {
            if (!EditorUtility.DisplayDialog(
                    "旧リストをグラフに変換",
                    $"{ScenesFolder} 以下の全シーンを順に開き、NovelEventManager の旧リストをイベントグラフに変換します。\n\n" +
                    $"・グラフは {VisualScriptingEditorWindow.DefaultGraphFolder} に作成されます\n" +
                    "・イベントグラフが設定済みのものはスキップします\n" +
                    "・変換したシーンは保存されます(旧リストは残します)",
                    "変換する", "キャンセル"))
            {
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            SceneSetup[] originalSetup = EditorSceneManager.GetSceneManagerSetup();
            StringBuilder report = new StringBuilder();
            int convertedCount = 0;

            try
            {
                string[] scenePaths = AssetDatabase.FindAssets("t:Scene", new[] { ScenesFolder })
                    .Select(AssetDatabase.GUIDToAssetPath)
                    .ToArray();

                for (int i = 0; i < scenePaths.Length; i++)
                {
                    EditorUtility.DisplayProgressBar("旧リストをグラフに変換", scenePaths[i], (float)i / scenePaths.Length);
                    convertedCount += ConvertScene(scenePaths[i], report);
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                if (originalSetup.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(originalSetup);
            }

            string summary = convertedCount > 0
                ? $"{convertedCount}件を変換しました。\n\n{report}"
                : "変換対象はありませんでした。\n\n" + report;
            Debug.Log("[旧リストをグラフに変換]\n" + summary);
            EditorUtility.DisplayDialog("旧リストをグラフに変換", summary, "OK");
        }

        // 1シーン分を変換して、変換した件数を返す。
        private static int ConvertScene(string scenePath, StringBuilder report)
        {
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            int converted = 0;

            NovelEventManager[] managers = UnityEngine.Object.FindObjectsByType<NovelEventManager>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (NovelEventManager manager in managers)
            {
                SerializedObject so = new SerializedObject(manager);
                SerializedProperty graphProp = so.FindProperty("eventGraph");
                SerializedProperty listProp = so.FindProperty("novelGameSettings");
                string label = $"{scene.name}/{manager.name}";

                List<NovelGameData> items = new List<NovelGameData>();
                for (int i = 0; i < listProp.arraySize; i++)
                {
                    items.Add(listProp.GetArrayElementAtIndex(i).objectReferenceValue as NovelGameData);
                }

                if (!items.Any(item => item != null)) continue;

                if (graphProp.objectReferenceValue != null)
                {
                    report.AppendLine($"・{label}: スキップ(グラフ設定済み)");
                    continue;
                }

                VisualScriptingGraphData graph = BuildGraph(items, out List<string> skipped);

                VisualScriptingEditorWindow.EnsureFolderExists(VisualScriptingEditorWindow.DefaultGraphFolder);
                string assetPath = AssetDatabase.GenerateUniqueAssetPath(
                    $"{VisualScriptingEditorWindow.DefaultGraphFolder}/{scene.name}_{manager.name}.asset");
                AssetDatabase.CreateAsset(graph, assetPath);

                graphProp.objectReferenceValue = graph;
                so.ApplyModifiedPropertiesWithoutUndo();
                converted++;

                int nodeCount = graph.Nodes.Count - 1; // 開始ノードを除く
                report.AppendLine($"・{label}: {nodeCount}ノード → {assetPath}");
                foreach (string s in skipped) report.AppendLine($"    未変換: {s}");
            }

            if (converted > 0)
            {
                AssetDatabase.SaveAssets();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }

            return converted;
        }

        // 旧リストの順番どおりに「開始 → 各ノード」を1本につないだグラフを作る。
        // 空の要素は飛ばす。未対応の種類はskippedに入れて飛ばす。
        private static VisualScriptingGraphData BuildGraph(List<NovelGameData> items, out List<string> skipped)
        {
            skipped = new List<string>();

            VisualScriptingGraphData graph = ScriptableObject.CreateInstance<VisualScriptingGraphData>();
            graph.TargetTypeName = typeof(NovelNodeSource).AssemblyQualifiedName;

            StartNodeData start = new StartNodeData
            {
                Guid = Guid.NewGuid().ToString(),
                Title = "開始",
                Position = new Rect(100, 200, 0, 0)
            };
            graph.Nodes.Add(start);

            string previousGuid = start.Guid;
            int index = 0;

            foreach (NovelGameData item in items)
            {
                if (item == null) continue;

                if (!TryCreateNode(item, out ActionNodeData node))
                {
                    skipped.Add($"{item.name} ({item.GetType().Name})");
                    continue;
                }

                // 横に5個並べたら次の段へ
                node.Guid = Guid.NewGuid().ToString();
                node.Position = new Rect(400 + (index % NodesPerRow) * 320, 200 + (index / NodesPerRow) * 260, 0, 0);
                graph.Nodes.Add(node);

                graph.Edges.Add(new EdgeData
                {
                    OutputNodeGuid = previousGuid,
                    OutputPortName = "Out",
                    InputNodeGuid = node.Guid,
                    InputPortName = "In"
                });

                previousGuid = node.Guid;
                index++;
            }

            return graph;
        }

        // 引数名(Key)はNovelNodeSourceの各メソッドの引数名と一致させる必要がある。
        private static bool TryCreateNode(NovelGameData item, out ActionNodeData node)
        {
            node = item switch
            {
                NovelGameSettings dialogue => CreateNode(nameof(NovelNodeSource.PlayDialogue), "会話を再生", "dialogue", new ParamValue<NovelGameSettings> { value = dialogue }),
                NovelAnimationSettings animation => CreateNode(nameof(NovelNodeSource.PlayAnimation), "アニメーションを再生", "animation", new ParamValue<NovelAnimationSettings> { value = animation }),
                SoundData sound => CreateNode(nameof(NovelNodeSource.PlaySound), "サウンドを再生", "sound", new ParamValue<SoundData> { value = sound }),
                _ => null
            };
            return node != null;
        }

        private static ActionNodeData CreateNode(string methodKey, string title, string paramName, ParamValue value)
        {
            ActionNodeData node = new ActionNodeData { MethodKey = methodKey, Title = title };
            node.Params.Add(new NodeParamEntry { Key = paramName, Value = value });
            return node;
        }
    }
}
