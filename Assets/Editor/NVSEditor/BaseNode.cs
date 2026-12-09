// Editor/Nodes/BaseNode.cs
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using System.Collections.Generic;
using System;

namespace NVSEditor
{
    // エディター上のノード。値はグラフのアセット(VisualScriptingGraphData)にあり、入力欄はアセットを直接編集する。
    public abstract class BaseNode : Node
    {
        // 対応するアセット上のノードデータのGuid。
        // アセットのデータはUndoなどで作り直されることがあるため、データへの参照ではなくGuidで引く。
        public string NodeGuid { get; }

        // ノードを作るときにアセット側のデータを補正した(引数の追加・型の変更、タイトルの更新)ならtrue。
        public bool DataChanged { get; internal set; }

        protected VisualElement ParamsContainer;

        private readonly List<ParamSlot> _paramSlots = new List<ParamSlot>();

        // 引数1個分の入力欄の置き場所。入力欄そのものはBindParamsで作る。
        private class ParamSlot
        {
            public string Key;
            public string Label;
            public VisualElement ValueContainer;
            public DialoguePreview Preview;

            // [ParamRange]付きならスライダーにする
            public bool HasRange;
            public float RangeMin;
            public float RangeMax;
        }

        protected BaseNode(BaseNodeData data, string title)
        {
            if (string.IsNullOrEmpty(data.Guid)) data.Guid = System.Guid.NewGuid().ToString();
            NodeGuid = data.Guid;
            this.title = title;

            ParamsContainer = new VisualElement();
            extensionContainer.Add(ParamsContainer);
        }

        // 表示名 → メソッド名 → 種別名 の順に、最初に空でないものをタイトルにする。
        protected static string ChooseTitle(string displayName, string methodKey, string fallback)
        {
            if (!string.IsNullOrEmpty(displayName)) return displayName;
            if (!string.IsNullOrEmpty(methodKey)) return methodKey;
            return fallback;
        }

        // Execポートを生成するヘルパー
        protected Port CreateExecPort(Direction direction, Port.Capacity capacity)
        {
            Port port = Port.Create<Edge>(
                Orientation.Horizontal,
                direction,
                capacity,
                typeof(bool) // Exec接続はboolで型を統一
            );
            port.portName = direction == Direction.Input ? "In" : "Out";
            return port;
        }

        protected Port CreateDataPort(Direction direction, string portName, Type dataType, Port.Capacity capacity = Port.Capacity.Single)
        {
            Port port = Port.Create<Edge>(
                Orientation.Horizontal,
                direction,
                capacity,
                dataType
            );
            port.portName = portName;
            return port;
        }

        // 引数1個分の入力ポートと入力欄の置き場所を作る。
        // dataに同じ名前・同じ型の値があればそれを使い、無ければ(型が違えば警告して)新しい箱を初期値入りで作る。
        protected void AddInput(BaseNodeData data, MethodParamInfo param)
        {
            string key = param.Name;
            Type type = param.Type;

            NodeParamEntry entry = data.Params.Find(e => e.Key == key);
            if (entry == null)
            {
                entry = new NodeParamEntry { Key = key };
                data.Params.Add(entry);
                DataChanged = true;
            }

            if (entry.Value == null || entry.Value.ValueType != type)
            {
                if (entry.Value != null)
                {
                    Debug.LogWarning($"引数 '{key}' の型が {entry.Value.ValueType.Name} から {type.Name} に変わったため、値を初期化しました。");
                }
                entry.Value = (ParamValue)Activator.CreateInstance(typeof(ParamValue<>).MakeGenericType(type));
                object initialValue = GetInitialValue(param);
                if (initialValue != null) entry.Value.Set(initialValue);
                DataChanged = true;
            }

            VisualElement row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.Add(CreateDataPort(Direction.Input, key, type));

            ParamSlot slot = new ParamSlot
            {
                Key = key,
                Label = param.Label,
                ValueContainer = new VisualElement(),
                HasRange = param.HasRange,
                RangeMin = param.RangeMin,
                RangeMax = param.RangeMax
            };
            row.Add(slot.ValueContainer);
            ParamsContainer.Add(row);

            // 会話CSVの引数には、中身のプレビューを付ける
            if (param.ShowDialoguePreview && type == typeof(TextAsset))
            {
                slot.Preview = new DialoguePreview();
                ParamsContainer.Add(slot.Preview);
            }

            _paramSlots.Add(slot);

            RefreshExpandedState();
            RefreshPorts();
        }

        // 新しい箱の初期値。引数に既定値があればそれ、Colorなら不透明の黒(型の既定値は透明で、文字色などが見えなくなるため)。
        private static object GetInitialValue(MethodParamInfo param)
        {
            if (param.DefaultValue != null)
            {
                // enumの既定値は数値で返ることがあるので、enumに戻す
                return param.Type.IsEnum ? Enum.ToObject(param.Type, param.DefaultValue) : param.DefaultValue;
            }

            if (param.Type == typeof(Color)) return Color.black;

            return null;
        }

        protected void AddOutput(string key, Type type)
        {
            Port port = CreateDataPort(Direction.Output, key, type, Port.Capacity.Multi);
            outputContainer.Add(port);

            RefreshExpandedState();
            RefreshPorts();
        }

        // 入力欄をアセットの値につなぐ。nodeIndexはこのノードのデータがGraphData.Nodesの何番目か。
        // ノードの削除などで番号がずれたら、呼び直してつなぎ直す。
        public void BindParams(SerializedObject serializedGraph, int nodeIndex, BaseNodeData data)
        {
            foreach (ParamSlot slot in _paramSlots)
            {
                slot.ValueContainer.Clear();

                int paramIndex = data.Params.FindIndex(e => e.Key == slot.Key);
                SerializedProperty valueProp = paramIndex < 0
                    ? null
                    : serializedGraph.FindProperty($"Nodes.Array.data[{nodeIndex}].Params.Array.data[{paramIndex}].Value.value");

                if (valueProp == null)
                {
                    // Unityが保存できない型(Dictionary、interfaceなど)
                    slot.ValueContainer.Add(new Label("未対応の型"));
                    continue;
                }

                if (slot.HasRange && valueProp.propertyType == SerializedPropertyType.Float)
                {
                    // 範囲付きのfloatは、数値入力付きのスライダーにする
                    Slider slider = new Slider(slot.Label, slot.RangeMin, slot.RangeMax) { showInputField = true };
                    slider.BindProperty(valueProp);
                    slot.ValueContainer.Add(slider);
                    continue;
                }

                PropertyField field = new PropertyField(valueProp, slot.Label);
                field.Bind(serializedGraph);
                slot.ValueContainer.Add(field);

                if (slot.Preview != null)
                {
                    DialoguePreview preview = slot.Preview;
                    preview.SetCsv(valueProp.objectReferenceValue as TextAsset);
                    field.RegisterValueChangeCallback(evt =>
                        preview.SetCsv(evt.changedProperty.objectReferenceValue as TextAsset));
                }
            }
        }
    }
}
