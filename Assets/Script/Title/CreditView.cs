using TMPro;
using UnityEngine;

/// <summary>
/// クレジットの文面(テキストファイル)を画面に表示する。文面の変更はテキストファイルの編集だけで済む。
/// </summary>
public class CreditView : MonoBehaviour
{
    [SerializeField, Label("クレジット文面")] private TextAsset creditText;
    [SerializeField, Label("表示先テキスト")] private TextMeshProUGUI display;

    private void Awake()
    {
        if (creditText == null || display == null)
        {
            Debug.LogWarning("CreditView: クレジット文面または表示先が未設定です。");
            return;
        }

        display.text = creditText.text;
    }
}
