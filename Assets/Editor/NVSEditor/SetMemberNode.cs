// Editor/SetMemberNode.cs
using UnityEditor.Experimental.GraphView;
using System;

namespace NVSEditor
{
    public class SetMemberNode : BaseNode
    {
        public string MemberName { get; }

        public SetMemberNode(SetMemberNodeData data, Type portType) : base(data, data.MemberName + " を設定")
        {
            MemberName = data.MemberName;

            inputContainer.Add(CreateExecPort(Direction.Input, Port.Capacity.Multi));
            outputContainer.Add(CreateExecPort(Direction.Output, Port.Capacity.Multi));
            inputContainer.Add(CreateDataPort(Direction.Input, "Value", portType ?? typeof(object)));

            RefreshExpandedState();
            RefreshPorts();
        }
    }
}
