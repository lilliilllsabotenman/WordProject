// Editor/GetMemberNode.cs
using System;

namespace NVSEditor
{
    public class GetMemberNode : BaseNode
    {
        public string MemberName { get; }

        public GetMemberNode(GetMemberNodeData data, Type portType) : base(data, data.MemberName + " を取得")
        {
            MemberName = data.MemberName;
            AddOutput("Value", portType ?? typeof(object));

            RefreshExpandedState();
            RefreshPorts();
        }
    }
}
