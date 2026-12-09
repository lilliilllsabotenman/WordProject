using UnityEngine;

// インスペクタでの表示名を変える。描画は Editor/LabelDrawer が行う
// List・配列には使えない (Unity が要素ごとに適用するため)
// 引数にも付けられる (Novel Event Editor がノードの入力欄の表示名に使う)
[System.AttributeUsage(System.AttributeTargets.Field | System.AttributeTargets.Property | System.AttributeTargets.Parameter)]
public class LabelAttribute : PropertyAttribute
{
    public readonly string text;

    public LabelAttribute(string text)
    {
        this.text = text;
    }
}
