// Editor/GraphSerializer.cs
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using System;
using System.Collections.Generic;
using System.Linq;

namespace NVSEditor
{
    // アセット(VisualScriptingGraphData)のノードデータ → エディター上のノード の生成と、ディスクへの保存を担う。
    // 編集内容はその場でアセットに反映されている(VisualScriptingGraphView)ので、ここで変換して書き戻すことはない。
    public static class GraphSerializer
    {
        // アセットのノードデータから、エディター上のノードを作る。対応しない種別ならnull。
        public static BaseNode CreateNode(BaseNodeData data, VisualScriptingGraphData graph)
        {
            Type sourceType = !string.IsNullOrEmpty(graph.TargetTypeName) ? Type.GetType(graph.TargetTypeName) : null;

            BaseNode node = data switch
            {
                StartNodeData startData => new StartNode(startData),
                ActionNodeData actionData when NodeMethodOptions.IsGetter(sourceType, actionData.MethodKey) => new GetterNode(
                    actionData,
                    NodeMethodOptions.GetMethodParams(sourceType, actionData.MethodKey),
                    NodeMethodOptions.GetReturnType(sourceType, actionData.MethodKey),
                    NodeMethodOptions.GetDisplayName(sourceType, actionData.MethodKey)),
                ActionNodeData actionData => new ActionNode(
                    actionData,
                    NodeMethodOptions.GetMethodParams(sourceType, actionData.MethodKey),
                    NodeMethodOptions.GetReturnType(sourceType, actionData.MethodKey),
                    NodeMethodOptions.GetActionDisplayName(sourceType, actionData.MethodKey)),
                ConditionNodeData conditionData => new ConditionNode(
                    conditionData,
                    NodeMethodOptions.GetMethodParams(sourceType, conditionData.MethodKey),
                    NodeMethodOptions.GetConditionDisplayName(sourceType, conditionData.MethodKey)),
                GetMemberNodeData getMemberData => new GetMemberNode(getMemberData, ResolveMemberType(graph, getMemberData.MemberName)),
                SetMemberNodeData setMemberData => new SetMemberNode(setMemberData, ResolveMemberType(graph, setMemberData.MemberName)),
                _ => null
            };
            if (node == null) return null;

            // 実行時のエラーメッセージにタイトルを使うため、表示名が変わっていたらデータにも反映する。
            if (data.Title != node.title)
            {
                data.Title = node.title;
                node.DataChanged = true;
            }

            node.SetPosition(data.Position);
            return node;
        }

        // アセットをディスクに書き込む。接続に問題があれば知らせる(書き込みは行う)。
        public static void Save(VisualScriptingGraphData data, IEnumerable<Edge> edges)
        {
            if (data == null) return;

            List<Edge> edgeList = edges.ToList();
            List<string> problems = new List<string>();

            if (!PortCompatibility.AreAllCompatible(edgeList, out List<string> incompatibleEdges))
            {
                problems.Add("型が一致しない接続: " + string.Join(", ", incompatibleEdges));
            }

            if (!CycleDetector.HasNoCycles(edgeList, out List<string> cycles))
            {
                problems.Add("循環参照(実行時にクラッシュする可能性があります): " + string.Join(", ", cycles));
            }

            List<string> missing = FindMissingMethodKeys(data);
            if (missing.Count > 0)
            {
                problems.Add("キー未入力のノード: " + string.Join(", ", missing));
            }

            AssetDatabase.SaveAssetIfDirty(data);

            if (problems.Count > 0)
            {
                string message = string.Join("\n", problems);
                Debug.LogWarning($"「{data.name}」を保存しましたが、問題があります:\n{message}", data);
                EditorUtility.DisplayDialog("保存しました(要確認)", message, "OK");
            }
        }

        private static Type ResolveMemberType(VisualScriptingGraphData data, string memberName)
        {
            MemberVariableData member = data.Members.Find(m => m.Name == memberName);
            if (member == null || string.IsNullOrEmpty(member.TypeName)) return null;
            return Type.GetType(member.TypeName);
        }

        // Action/Conditionノードでキー(MethodKey)が空のものを列挙する。
        // 実行時のDictionaryキー不一致(未登録キー)はここでは検出できない(実行側の登録内容をEditorは知らないため)。
        private static List<string> FindMissingMethodKeys(VisualScriptingGraphData data)
        {
            List<string> missing = new List<string>();
            foreach (BaseNodeData nodeData in data.Nodes)
            {
                bool isMissing = nodeData switch
                {
                    ActionNodeData actionData => string.IsNullOrWhiteSpace(actionData.MethodKey),
                    ConditionNodeData conditionData => string.IsNullOrWhiteSpace(conditionData.MethodKey),
                    _ => false
                };
                if (isMissing)
                {
                    missing.Add(nodeData.GetType().Name + " (" + nodeData.Guid.Substring(0, 8) + ")");
                }
            }
            return missing;
        }
    }
}
