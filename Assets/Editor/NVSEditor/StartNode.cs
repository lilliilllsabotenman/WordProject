// Editor/Nodes/StartNode.cs
using UnityEditor.Experimental.GraphView;

namespace NVSEditor
{
    public class StartNode : BaseNode
    {
        public StartNode(StartNodeData data) : base(data, "開始")
        {
            // Startはインプットなし、アウトプットのみ
            Port execOut = CreateExecPort(Direction.Output, Port.Capacity.Multi);
            outputContainer.Add(execOut);

            capabilities &= ~Capabilities.Deletable; // 削除不可
            RefreshExpandedState();
            RefreshPorts();
        }
    }
}
