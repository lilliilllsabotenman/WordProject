using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.Events;
using TMPro;

/// <summary>
/// 一時停止機能(Issue #32)。
/// ゲーム起動時に自動生成され、DontDestroyOnLoadで全シーンに常駐する(シーンへの配置は不要)。
/// Pキー、または左上の「一時停止」ボタンで一時停止し、
/// 「スタートに戻る」(Titleシーンへ)/「元に戻る」(再開)を選べる。Title・Credit・Settingシーンでは無効。
/// </summary>
public class PauseManager : MonoBehaviour
{
    private const string TitleSceneName = "Title";

    // ゲーム本編ではないため、一時停止を出さないシーン
    private static readonly string[] UnavailableSceneNames = { TitleSceneName, "Credit", "Setting" };

    private const KeyCode PauseKey = KeyCode.P;

    // シーン側のCanvas(マウスカーソル含む)より手前に描画する
    private const int CanvasSortingOrder = 1000;

    private static PauseManager instance;

    public static bool IsPaused { get; private set; }

    /// <summary>
    /// ゲーム側のクリック・キー入力を無視すべきか。
    /// 一時停止中に加え、一時停止ボタンの上でクリックした場合も会話送り等に流れないようにする。
    /// </summary>
    public static bool IsGameInputBlocked =>
        IsPaused || (instance != null && instance.IsPointerOverPauseButton());

    private bool isAvailableInScene;
    private float timeScaleBeforePause = 1f;

    private GameObject pauseButtonObject;
    private RectTransform pauseButtonRect;
    private GameObject pauseMenuObject;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CreateInstance()
    {
        // Domain Reload無効時に前回のPlayの状態を持ち越さないよう初期化する
        IsPaused = false;

        if (instance != null)
        {
            return;
        }

        GameObject managerObject = new GameObject(nameof(PauseManager));
        DontDestroyOnLoad(managerObject);
        managerObject.AddComponent<PauseManager>();
    }

    private void Awake()
    {
        instance = this;
        BuildUI();

        SceneManager.sceneLoaded += OnSceneLoaded;

        // AfterSceneLoadで生成されるため、最初のシーンのsceneLoadedは既に終わっている
        ApplySceneAvailability(SceneManager.GetActiveScene());
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;

        if (IsPaused)
        {
            Resume();
        }

        if (instance == this)
        {
            instance = null;
        }
    }

    private void Update()
    {
        if (!isAvailableInScene)
        {
            return;
        }

        if (Input.GetKeyDown(PauseKey))
        {
            if (IsPaused)
            {
                Resume();
            }
            else
            {
                Pause();
            }
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ApplySceneAvailability(scene);
    }

    private void ApplySceneAvailability(Scene scene)
    {
        // timeScale・AudioListener.pauseはシーンをまたいで残るため、遷移時は必ず解除する
        if (IsPaused)
        {
            Resume();
        }

        isAvailableInScene = System.Array.IndexOf(UnavailableSceneNames, scene.name) < 0;
        pauseButtonObject.SetActive(isAvailableInScene);
        pauseMenuObject.SetActive(false);
    }

    public void Pause()
    {
        if (IsPaused || !isAvailableInScene)
        {
            return;
        }

        timeScaleBeforePause = Time.timeScale;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        IsPaused = true;

        pauseButtonObject.SetActive(false);
        pauseMenuObject.SetActive(true);
    }

    public void Resume()
    {
        if (!IsPaused)
        {
            return;
        }

        Time.timeScale = timeScaleBeforePause;
        AudioListener.pause = false;
        IsPaused = false;

        pauseMenuObject.SetActive(false);
        pauseButtonObject.SetActive(isAvailableInScene);
    }

    public void ReturnToTitle()
    {
        Resume();
        SceneManager.LoadScene(TitleSceneName);
    }

    private bool IsPointerOverPauseButton()
    {
        if (pauseButtonObject == null || !pauseButtonObject.activeInHierarchy)
        {
            return false;
        }

        // Screen Space Overlayなのでカメラはnull
        return RectTransformUtility.RectangleContainsScreenPoint(pauseButtonRect, Input.mousePosition, null);
    }

#region UI生成(見た目は仮置き)

    private void BuildUI()
    {
        GameObject canvasObject = new GameObject("PauseCanvas", typeof(RectTransform));
        canvasObject.transform.SetParent(transform, false);

        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = CanvasSortingOrder;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasObject.AddComponent<GraphicRaycaster>();

        // 左上の一時停止ボタン
        pauseButtonObject = CreateButton(canvasObject.transform, "PauseButton", "一時停止", new Vector2(240f, 80f), Pause);
        pauseButtonRect = (RectTransform)pauseButtonObject.transform;
        pauseButtonRect.anchorMin = new Vector2(0f, 1f);
        pauseButtonRect.anchorMax = new Vector2(0f, 1f);
        pauseButtonRect.pivot = new Vector2(0f, 1f);
        pauseButtonRect.anchoredPosition = new Vector2(20f, -20f);

        // 一時停止中のメニュー(画面全体を暗くして背面のクリックも遮る)
        pauseMenuObject = new GameObject("PauseMenu", typeof(RectTransform));
        pauseMenuObject.transform.SetParent(canvasObject.transform, false);
        RectTransform menuRect = (RectTransform)pauseMenuObject.transform;
        menuRect.anchorMin = Vector2.zero;
        menuRect.anchorMax = Vector2.one;
        menuRect.offsetMin = Vector2.zero;
        menuRect.offsetMax = Vector2.zero;

        Image dimmer = pauseMenuObject.AddComponent<Image>();
        dimmer.color = new Color(0f, 0f, 0f, 0.6f);

        GameObject titleButton = CreateButton(pauseMenuObject.transform, "ReturnToTitleButton", "スタートに戻る", new Vector2(480f, 110f), ReturnToTitle);
        ((RectTransform)titleButton.transform).anchoredPosition = new Vector2(0f, 80f);

        GameObject resumeButton = CreateButton(pauseMenuObject.transform, "ResumeButton", "元に戻る", new Vector2(480f, 110f), Resume);
        ((RectTransform)resumeButton.transform).anchoredPosition = new Vector2(0f, -80f);

        pauseMenuObject.SetActive(false);
    }

    private static GameObject CreateButton(Transform parent, string objectName, string label, Vector2 size, UnityAction onClick)
    {
        GameObject buttonObject = new GameObject(objectName, typeof(RectTransform));
        buttonObject.transform.SetParent(parent, false);

        RectTransform rect = (RectTransform)buttonObject.transform;
        rect.sizeDelta = size;

        Image background = buttonObject.AddComponent<Image>();
        background.color = new Color(0.15f, 0.15f, 0.15f, 0.9f);

        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = background;
        button.onClick.AddListener(onClick);

        GameObject labelObject = new GameObject("Label", typeof(RectTransform));
        labelObject.transform.SetParent(buttonObject.transform, false);

        RectTransform labelRect = (RectTransform)labelObject.transform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;

        // フォントはTMP Settingsのデフォルト(HigureGothic-Bold SDF)が使われる
        TextMeshProUGUI text = labelObject.AddComponent<TextMeshProUGUI>();
        text.text = label;
        text.fontSize = 40f;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;

        return buttonObject;
    }

#endregion
}
