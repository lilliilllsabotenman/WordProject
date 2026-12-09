// Editor/Nodes/ConditionNode.cs
using UnityEditor.Experimental.GraphView;
using System;
using System.Collections.Generic;

namespace NVSEditor
{
    public class ConditionNode : BaseNode
    {
        public string ConditionKey { get; }

        public ConditionNode(ConditionNodeData data, List<MethodParamInfo> param, string displayName)
            : base(data, ChooseTitle(displayName, data.MethodKey, "Condition"))
        {
            ConditionKey = data.MethodKey;

            inputContainer.Add(CreateExecPort(Direction.Input, Port.Capacity.Multi));

            foreach (MethodParamInfo p in param)
            {
                AddInput(data, p);
            }

            // ConditionParameterの値ごとに出力ポートを生成
            foreach (ConditionParameter value in Enum.GetValues(typeof(ConditionParameter)))
            {
                Port port = CreateExecPort(Direction.Output, Port.Capacity.Multi);
                port.portName = value.ToString();
                outputContainer.Add(port);
            }

            RefreshExpandedState();
            RefreshPorts();
        }
    }
}
