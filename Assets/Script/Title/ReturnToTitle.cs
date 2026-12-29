using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// クレジット・設定画面からスタート画面へ戻る。「戻る」ボタンとEscキーに対応。
/// </summary>
public class ReturnToTitle : MonoBehaviour
{
    private const string TitleSceneName = "Title";

    [SerializeField, Label("戻るボタン")] private Button returnButton;

    private void Awake()
    {
        if (returnButton != null) returnButton.onClick.AddListener(Return);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) Return();
    }

    private void Return()
    {
        SceneManager.LoadScene(TitleSceneName);
    }
}
