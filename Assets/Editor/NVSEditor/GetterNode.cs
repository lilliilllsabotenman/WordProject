// Editor/Nodes/GetterNode.cs
using System;
using System.Collections.Generic;

namespace NVSEditor
{
    // 値を返すだけのノード(Execポートなし)。データはActionNodeDataとして保存する。
    public class GetterNode : BaseNode
    {
        public string ActionKey { get; }

        public GetterNode(ActionNodeData data, List<MethodParamInfo> param, Type returnType, string displayName)
            : base(data, ChooseTitle(displayName, data.MethodKey, "Getter"))
        {
            ActionKey = data.MethodKey;

            foreach (MethodParamInfo p in param)
            {
                AddInput(data, p);
            }

            if (returnType != null && returnType != typeof(void))
            {
                AddOutput("Result", returnType);
            }

            RefreshExpandedState();
            RefreshPorts();
        }
    }
}
