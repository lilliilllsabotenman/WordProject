// Editor/VisualScriptingGraphView.cs
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;
using System;
using System.Collections.Generic;
using System.Linq;

namespace NVSEditor
{
    public class VisualScriptingGraphView : GraphView
    {
        // 編集中のグラフ(ウィンドウから設定される)。nullならグラフ未選択。
        public VisualScriptingGraphData GraphData { get; set; }

        // 右クリックメニューからノードを追加したときに呼ばれる
        public event Action NodeAdded;

        public VisualScriptingGraphView()
        {
            // ズーム・ドラッグ・選択を有効化
            SetupZoom(ContentZoomer.DefaultMinScale, ContentZoomer.DefaultMaxScale);
            this.AddManipulator(new ContentDragger());
            this.AddManipulator(new SelectionDragger());
            this.AddManipulator(new RectangleSelector());

            // グリッド背景
            GridBackground grid = new GridBackground();
            Insert(0, grid);
            grid.StretchToParentSize();

            // 右クリックコンテキストメニュー
            this.AddManipulator(new ContextualMenuManipulator(PopulateContextualMenu));
        }

        // Startノードが1つも無ければ配置する(新規グラフや、Startを含まないデータを開いたとき用)。
        public void EnsureStartNode()
        {
            if (nodes.ToList().OfType<StartNode>().Any()) return;
            AddElement(CreateStartNode());
        }

        // 接続ルール：OutputからInputにのみ繋げる
        public override List<Port> GetCompatiblePorts(Port startPort, NodeAdapter nodeAdapter)
        {
            return ports
                .Where(p => p.direction != startPort.direction && p.node != startPort.node && PortCompatibility.IsCompatible(startPort, p))
                .ToList();
        }

        private void PopulateContextualMenu(ContextualMenuPopulateEvent evt)
        {
            VisualScriptingGraphData graphData = GraphData;
            if (graphData == null)
            {
                evt.menu.AppendAction("グラフが開かれていません(「新規」で作成するか、グラフを選んでください)", null, DropdownMenuAction.Status.Disabled);
                return;
            }

            Type sourceType = graphData != null && !string.IsNullOrEmpty(graphData.TargetTypeName)
                ? Type.GetType(graphData.TargetTypeName)
                : null;

            // ノードは右クリックした位置に置く
            Vector2 position = contentViewContainer.WorldToLocal(evt.mousePosition);

            if (sourceType == null)
            {
                evt.menu.AppendAction("ツールバーの「Target」でノードの種類を選んでください", null, DropdownMenuAction.Status.Disabled);
            }

            // メニューは「カテゴリ/表示名」。カテゴリ未指定のメソッドはノード種別ごとの既定カテゴリに入る。
            List<(string Path, Func<BaseNode> Create)> entries = new List<(string, Func<BaseNode>)>();

            foreach (string actionName in NodeMethodOptions.GetActionNames(sourceType))
            {
                string displayName = NodeMethodOptions.GetActionDisplayName(sourceType, actionName);
                string category = NodeMethodOptions.GetCategory(sourceType, actionName, "アクション");
                entries.Add((category + "/" + displayName, () => new ActionNode(actionName, NodeMethodOptions.GetMethodParams(sourceType, actionName), NodeMethodOptions.GetReturnType(sourceType, actionName), displayName: displayName)));
            }

            foreach (string conditionName in NodeMethodOptions.GetConditionNames(sourceType))
            {
                string displayName = NodeMethodOptions.GetConditionDisplayName(sourceType, conditionName);
                string category = NodeMethodOptions.GetCategory(sourceType, conditionName, "条件");
                entries.Add((category + "/" + displayName, () => new ConditionNode(conditionName, NodeMethodOptions.GetMethodParams(sourceType, conditionName), displayName: displayName)));
            }

            foreach (string getterName in NodeMethodOptions.GetGetterNames(sourceType))
            {
                string displayName = NodeMethodOptions.GetDisplayName(sourceType, getterName);
                string category = NodeMethodOptions.GetCategory(sourceType, getterName, "取得");
                entries.Add((category + "/" + displayName, () => new GetterNode(getterName, NodeMethodOptions.GetMethodParams(sourceType, getterName), NodeMethodOptions.GetReturnType(sourceType, getterName), displayName: displayName)));
            }

            // カテゴリ順にまとめる(同じカテゴリ内は定義順のまま)
            foreach ((string path, Func<BaseNode> create) in entries.OrderBy(e => e.Path.Substring(0, e.Path.IndexOf('/'))))
            {
                evt.menu.AppendAction(path, _ => AddNodeAt(create(), position));
            }

            foreach (MemberVariableData member in graphData.Members)
            {
                string memberName = member.Name;
                Type memberType = string.IsNullOrEmpty(member.TypeName) ? null : Type.GetType(member.TypeName);
                evt.menu.AppendAction("メンバー/取得: " + memberName, _ => AddNodeAt(new GetMemberNode(memberName, memberType), position));
                evt.menu.AppendAction("メンバー/設定: " + memberName, _ => AddNodeAt(new SetMemberNode(memberName, memberType), position));
            }
        }

        private void AddNodeAt(BaseNode node, Vector2 position)
        {
            node.SetPosition(new Rect(position, Vector2.zero));
            AddElement(node);
            // AddElementではgraphViewChangedが発火しないため、未保存の変更として明示的に通知する
            NodeAdded?.Invoke();
        }

        private StartNode CreateStartNode()
        {
            StartNode node = new StartNode();
            node.SetPosition(new UnityEngine.Rect(100, 200, 0, 0));
            return node;
        }
    }
}
