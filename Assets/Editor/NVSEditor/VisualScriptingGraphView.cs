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
    // グラフの表示と編集。ノードの追加・削除・移動・接続は、その場でアセット(GraphData)に反映する。
    // ディスクへの書き込みはUnityの通常のアセットと同じく、保存ボタンかプロジェクトの保存で行われる。
    public class VisualScriptingGraphView : GraphView
    {
        // 編集中のグラフ。nullならグラフ未選択。
        public VisualScriptingGraphData GraphData { get; private set; }

        // ノードの入力欄をアセットの値につなぐためのもの。
        private SerializedObject _serializedGraph;

        // 読み込み中は、ノードの削除・追加をアセットに反映しない。
        private bool _isLoading;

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

            graphViewChanged = OnGraphViewChanged;
        }

        // アセットの内容で表示を作り直す。dataがnullなら空にするだけ。
        public void Load(VisualScriptingGraphData data)
        {
            GraphData = data;
            _serializedGraph = data != null ? new SerializedObject(data) : null;

            _isLoading = true;
            try
            {
                DeleteElements(graphElements.ToList());
                if (data == null) return;

                bool dataChanged = false;
                Dictionary<string, BaseNode> nodeMap = new Dictionary<string, BaseNode>();

                foreach (BaseNodeData nodeData in data.Nodes)
                {
                    if (nodeData == null) continue;

                    BaseNode node = GraphSerializer.CreateNode(nodeData, data);
                    if (node == null) continue;

                    dataChanged |= node.DataChanged;
                    AddElement(node);
                    nodeMap[node.NodeGuid] = node;
                }

                foreach (EdgeData edgeData in data.Edges)
                {
                    if (!nodeMap.TryGetValue(edgeData.OutputNodeGuid, out BaseNode outputNode)) continue;
                    if (!nodeMap.TryGetValue(edgeData.InputNodeGuid, out BaseNode inputNode)) continue;

                    Port outputPort = outputNode.Query<Port>().ToList()
                        .Find(p => p.direction == Direction.Output && p.portName == edgeData.OutputPortName);
                    Port inputPort = inputNode.Query<Port>().ToList()
                        .Find(p => p.direction == Direction.Input && p.portName == edgeData.InputPortName);
                    if (outputPort == null || inputPort == null) continue;

                    AddElement(outputPort.ConnectTo(inputPort));
                }

                dataChanged |= EnsureStartNode();

                if (dataChanged) EditorUtility.SetDirty(data);
            }
            finally
            {
                _isLoading = false;
            }

            RebindAll();
        }

        // アセットをこのビューの外(変数パネルなど)から書き換えたときに呼ぶ。
        // 入力欄が古い内容のままアセットへ書き戻さないよう、読み込み直しておく。
        public void SyncSerializedObject()
        {
            _serializedGraph?.Update();
        }

        // 接続ルール：OutputからInputにのみ繋げる
        public override List<Port> GetCompatiblePorts(Port startPort, NodeAdapter nodeAdapter)
        {
            return ports
                .Where(p => p.direction != startPort.direction && p.node != startPort.node && PortCompatibility.IsCompatible(startPort, p))
                .ToList();
        }

        // Startノードが1つも無ければ配置する(新規グラフや、Startを含まないデータを開いたとき用)。追加したらtrue。
        private bool EnsureStartNode()
        {
            if (nodes.ToList().OfType<StartNode>().Any()) return false;

            StartNodeData data = new StartNodeData { Position = new Rect(100, 200, 0, 0) };
            BaseNode node = GraphSerializer.CreateNode(data, GraphData);
            GraphData.Nodes.Add(data);
            AddElement(node);
            return true;
        }

        private GraphViewChange OnGraphViewChanged(GraphViewChange change)
        {
            if (_isLoading || GraphData == null) return change;

            RejectCyclicEdges(change);

            Undo.RecordObject(GraphData, "Novel Event Graph の編集");
            bool nodesRemoved = false;

            if (change.elementsToRemove != null)
            {
                foreach (GraphElement element in change.elementsToRemove)
                {
                    if (element is BaseNode node)
                    {
                        string guid = node.NodeGuid;
                        GraphData.Nodes.RemoveAll(n => n != null && n.Guid == guid);
                        GraphData.Edges.RemoveAll(e => e.OutputNodeGuid == guid || e.InputNodeGuid == guid);
                        nodesRemoved = true;
                    }
                    else if (element is Edge edge && ToEdgeData(edge) is EdgeData removed)
                    {
                        GraphData.Edges.RemoveAll(e => IsSameEdge(e, removed));
                    }
                }
            }

            if (change.movedElements != null)
            {
                foreach (GraphElement element in change.movedElements)
                {
                    if (element is not BaseNode node) continue;

                    BaseNodeData data = GraphData.Nodes.Find(n => n != null && n.Guid == node.NodeGuid);
                    if (data != null) data.Position = node.GetPosition();
                }
            }

            if (change.edgesToCreate != null)
            {
                foreach (Edge edge in change.edgesToCreate)
                {
                    if (ToEdgeData(edge) is EdgeData created) GraphData.Edges.Add(created);
                }
            }

            EditorUtility.SetDirty(GraphData);

            // ノードを消すとGraphData.Nodesの番号がずれるので、入力欄をつなぎ直す。
            if (nodesRemoved) RebindAll();
            else _serializedGraph.Update();

            return change;
        }

        // 新しい接続で循環参照ができるなら、その接続をやめる(実行時に無限再帰でクラッシュするため)。
        private void RejectCyclicEdges(GraphViewChange change)
        {
            if (change.edgesToCreate == null || change.edgesToCreate.Count == 0) return;

            List<Edge> currentEdges = edges.ToList();
            // 読み込んだ時点で循環があるグラフでは、新しい接続をすべて拒否しないよう検査しない。
            if (!CycleDetector.HasNoCycles(currentEdges, out _)) return;

            if (CycleDetector.HasNoCycles(currentEdges.Concat(change.edgesToCreate), out List<string> cycles)) return;

            Debug.LogWarning("循環参照になるため接続しませんでした(実行時にクラッシュする可能性があります): " + string.Join(", ", cycles));
            change.edgesToCreate.Clear();
        }

        private static EdgeData ToEdgeData(Edge edge)
        {
            if (edge.output?.node is not BaseNode outputNode) return null;
            if (edge.input?.node is not BaseNode inputNode) return null;

            return new EdgeData
            {
                OutputNodeGuid = outputNode.NodeGuid,
                OutputPortName = edge.output.portName,
                InputNodeGuid = inputNode.NodeGuid,
                InputPortName = edge.input.portName
            };
        }

        private static bool IsSameEdge(EdgeData a, EdgeData b)
        {
            return a.OutputNodeGuid == b.OutputNodeGuid
                   && a.OutputPortName == b.OutputPortName
                   && a.InputNodeGuid == b.InputNodeGuid
                   && a.InputPortName == b.InputPortName;
        }

        // 全ノードの入力欄を、アセット上の今の位置(GraphData.Nodesの番号)でつなぎ直す。
        private void RebindAll()
        {
            if (GraphData == null) return;

            _serializedGraph.Update();
            foreach (BaseNode node in nodes.ToList().OfType<BaseNode>())
            {
                int index = GraphData.Nodes.FindIndex(n => n != null && n.Guid == node.NodeGuid);
                if (index < 0) continue;

                node.BindParams(_serializedGraph, index, GraphData.Nodes[index]);
            }
        }

        private void PopulateContextualMenu(ContextualMenuPopulateEvent evt)
        {
            VisualScriptingGraphData graphData = GraphData;
            if (graphData == null)
            {
                evt.menu.AppendAction("グラフが開かれていません(「新規」で作成するか、グラフを選んでください)", null, DropdownMenuAction.Status.Disabled);
                return;
            }

            Type sourceType = !string.IsNullOrEmpty(graphData.TargetTypeName)
                ? Type.GetType(graphData.TargetTypeName)
                : null;

            // ノードは右クリックした位置に置く
            Vector2 position = contentViewContainer.WorldToLocal(evt.mousePosition);

            if (sourceType == null)
            {
                evt.menu.AppendAction("ツールバーの「Target」でノードの種類を選んでください", null, DropdownMenuAction.Status.Disabled);
            }

            // メニューは「カテゴリ/表示名」。カテゴリ未指定のメソッドはノード種別ごとの既定カテゴリに入る。
            List<(string Path, Func<BaseNodeData> Create)> entries = new List<(string, Func<BaseNodeData>)>();

            foreach (string actionName in NodeMethodOptions.GetActionNames(sourceType))
            {
                string displayName = NodeMethodOptions.GetActionDisplayName(sourceType, actionName);
                string category = NodeMethodOptions.GetCategory(sourceType, actionName, "アクション");
                entries.Add((category + "/" + displayName, () => new ActionNodeData { MethodKey = actionName }));
            }

            foreach (string conditionName in NodeMethodOptions.GetConditionNames(sourceType))
            {
                string displayName = NodeMethodOptions.GetConditionDisplayName(sourceType, conditionName);
                string category = NodeMethodOptions.GetCategory(sourceType, conditionName, "条件");
                entries.Add((category + "/" + displayName, () => new ConditionNodeData { MethodKey = conditionName }));
            }

            foreach (string getterName in NodeMethodOptions.GetGetterNames(sourceType))
            {
                string displayName = NodeMethodOptions.GetDisplayName(sourceType, getterName);
                string category = NodeMethodOptions.GetCategory(sourceType, getterName, "取得");
                // GetterもActionNodeDataとして保存する(読み込み時にメソッドの属性でGetterと判定される)
                entries.Add((category + "/" + displayName, () => new ActionNodeData { MethodKey = getterName }));
            }

            // カテゴリ順にまとめる(同じカテゴリ内は定義順のまま)
            foreach ((string path, Func<BaseNodeData> create) in entries.OrderBy(e => e.Path.Substring(0, e.Path.IndexOf('/'))))
            {
                evt.menu.AppendAction(path, _ => AddNodeAt(create(), position));
            }

            foreach (MemberVariableData member in graphData.Members)
            {
                string memberName = member.Name;
                evt.menu.AppendAction("メンバー/取得: " + memberName, _ => AddNodeAt(new GetMemberNodeData { MemberName = memberName }, position));
                evt.menu.AppendAction("メンバー/設定: " + memberName, _ => AddNodeAt(new SetMemberNodeData { MemberName = memberName }, position));
            }
        }

        private void AddNodeAt(BaseNodeData data, Vector2 position)
        {
            if (GraphData == null) return;

            data.Position = new Rect(position, Vector2.zero);
            BaseNode node = GraphSerializer.CreateNode(data, GraphData);
            if (node == null) return;

            Undo.RecordObject(GraphData, "ノードを追加");
            GraphData.Nodes.Add(data);
            EditorUtility.SetDirty(GraphData);

            AddElement(node);

            _serializedGraph.Update();
            node.BindParams(_serializedGraph, GraphData.Nodes.Count - 1, data);
        }
    }
}
