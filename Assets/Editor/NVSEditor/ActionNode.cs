// Editor/Nodes/ActionNode.cs
using UnityEditor.Experimental.GraphView;
using System;
using System.Collections.Generic;

namespace NVSEditor
{
    public class ActionNode : BaseNode
    {
        public string ActionKey { get; }

        public ActionNode(ActionNodeData data, List<MethodParamInfo> param, Type returnType, string displayName)
            : base(data, ChooseTitle(displayName, data.MethodKey, "Action"))
        {
            ActionKey = data.MethodKey;

            inputContainer.Add(CreateExecPort(Direction.Input, Port.Capacity.Multi));
            outputContainer.Add(CreateExecPort(Direction.Output, Port.Capacity.Multi));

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
