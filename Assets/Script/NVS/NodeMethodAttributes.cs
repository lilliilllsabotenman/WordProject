// Script/NVS/NodeMethodAttributes.cs
using System;

// Category: 右クリックメニューで「カテゴリ/表示名」の階層に並べるためのカテゴリ名。
//           "/"で区切ると更に階層化できる。未指定ならノード種別ごとの既定カテゴリに入る。

[AttributeUsage(AttributeTargets.Method)]
public class VisualScriptingActionAttribute : Attribute
{
    public string DisplayName;
    public string Category;
}

[AttributeUsage(AttributeTargets.Method)]
public class VisualScriptingConditionAttribute : Attribute
{
    public string DisplayName;
    public string Category;
}

[AttributeUsage(AttributeTargets.Method)]
public class VisualScriptingGetter : Attribute
{
    public string DisplayName;
    public string Category;
}

// INodeActionSource実装クラスに付けると、指定カテゴリのメソッドを右クリックメニューに出さなくなる。
// 継承元(DefaultNodeなど)のメソッドのうち、そのソースでは使わないものを隠すために使う。
// 既に配置済みのノードの読み込み・実行には影響しない。
[AttributeUsage(AttributeTargets.Class)]
public class HideNodeCategoriesAttribute : Attribute
{
    public string[] Categories { get; }

    public HideNodeCategoriesAttribute(params string[] categories)
    {
        Categories = categories ?? Array.Empty<string>();
    }
}
