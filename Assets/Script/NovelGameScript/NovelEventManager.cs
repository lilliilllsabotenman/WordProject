using UnityEngine;
using System;
using System.Collections.Generic;
using System.Threading;
using NovelGameDialogue;
using System.Threading.Tasks;
using MyTween;



public class NovelEventManager : MonoBehaviour
{
    [Header("イベントグラフ(Novel Event Editorで作成)")]
    [SerializeField, Label("イベントグラフ")] private VisualScriptingGraphData eventGraph;

    [Header("共通表示設定")]
    [SerializeField, Label("共通表示設定")] private NovelResourceSettings commonResourceSettings;

    [Header("CharacterKey変換DB")]
    [SerializeField, Label("キャラクターDB")] private CharacterKeyDatabase characterKeyDatabase;

    [Header("ナレーション用")]
    [SerializeField, Label("ナレーション文")] private TMPro.TextMeshProUGUI NarrationText;

    [Header("キャラ会話用")]
    [SerializeField, Label("会話文")] private TMPro.TextMeshProUGUI CharacterDialogueText;

    [Header("キャラ名表示(未使用なら未設定でOK)")]
    [SerializeField, Label("名前欄")] private TMPro.TextMeshProUGUI CharacterNamePlate;

    [Header("BGM/SE再生用ハブ")]
    [SerializeField, Label("サウンドハブ")] private SoundHub soundHub;

    [Header("BGM音量上限(クロスフェード時にこの値を超えない)")]
    [SerializeField, Label("BGM音量上限"), Range(0f, 1f)] private float bgmVolumeCap = 1f;

    [Header("終わった後に進むシーン")]
    [SerializeField, Label("次のシーン名")] private string SceneName;

    [Header("早送り設定")]
    [SerializeField, Label("早送りキー")] private KeyCode fastForwardKey = KeyCode.LeftControl;
    [SerializeField, Label("早送り時の文字送り間隔")] [Range(0f, 0.5f)] private float fastForwardTypingSpeed = 0f;

    [Header("マウスポインタ")]
    [SerializeField, Label("マウスカーソル")] private MouseControlBase mouse;

    private TextDialogueOption textOption;
    private SpriteDictionary spriteDictionary;
    private Dictionary<CharacterKey, CharacterSpriteRenderer> characterRegistry;
    private MessageExecutor mExecutor;
    private NovelAnimationManager animationManager;
    private CancellationTokenSource dialogueCts;
    private CancellationTokenSource graphCts;
    private Task currentDialogueTask;
    private float defaultTypingSpeed;
    private bool isFastForwarding;


    public bool IsPlaying { get; private set; }
    public event Action OnDialogueFinished;

    private void Awake()
    {
        // commonResourceSettingsはシーンをまたいで永続するScriptableObjectなので、
        // 前のシーンで破棄されたTextMeshPro参照が残っていないよう必ずクリアする。
        commonResourceSettings?.option?.Clear();

        if (commonResourceSettings != null && commonResourceSettings.option != null)
        {
            defaultTypingSpeed = commonResourceSettings.option.typingSpeed;
        }

        // このシーン自身のテキストUIも、前回の残留テキスト・アクティブ状態を引きずらないよう初期化する。
        ResetTextUI(NarrationText);
        ResetTextUI(CharacterDialogueText);
        ResetTextUI(CharacterNamePlate);

        if (characterKeyDatabase != null)
        {
            characterKeyDatabase.BuildLookup();
        }

        spriteDictionary = new SpriteDictionary();

        if (commonResourceSettings != null
            && commonResourceSettings.option != null
            && commonResourceSettings.option.Character != null)
        {
            foreach (CharacterSpriteList character in commonResourceSettings.option.Character)
            {
                if (character == null || character.spriteData == null)
                {
                    continue;
                }

                spriteDictionary.Allocation(character.spriteData);
            }
        }

        characterRegistry = new Dictionary<CharacterKey, CharacterSpriteRenderer>();

        CharacterSpriteRenderer[] renderers =
            FindObjectsByType<CharacterSpriteRenderer>(FindObjectsSortMode.None);

        foreach (CharacterSpriteRenderer renderer in renderers)
        {
            if (renderer == null)
            {
                continue;
            }

            CharacterKey key = renderer.GetCharacterKey();

            if (key == null)
            {
                Debug.LogWarning($"{renderer.name} に CharacterKey が設定されていません");
                continue;
            }

            if (characterRegistry.ContainsKey(key))
            {
                Debug.LogWarning(
                    $"CharacterKey 重複: {key.name}\n" +
                    $"既存: {characterRegistry[key].name}\n" +
                    $"新規: {renderer.name}");
            }

            characterRegistry[key] = renderer;
        }

        mExecutor = new MessageExecutor(
            spriteDictionary,
            characterRegistry,
            characterKeyDatabase);

                    if(mouse != null)
        {
            mouse.IsControll = false;
        }
        
    }

    private static void ResetTextUI(TMPro.TextMeshProUGUI text)
    {
        if (text == null)
        {
            return;
        }

        text.text = string.Empty;
        text.gameObject.SetActive(false);
    }

    private void Start()
    {
        animationManager = new NovelAnimationManager(
            UnityEngine.Object.FindObjectsByType<NovelAnimationObject>(FindObjectsSortMode.None),
            () => mExecutor != null && mExecutor.IsSkip);

        _ = Novel();
    }

#region PlayAsync

    public async Task PlayAsync(NovelGameSettings setting)
    {
        if (setting == null)
            return;

        await PlayAsync(setting.dialogueType, setting.DialogueCSV, setting.textColor);
    }

    public async Task PlayAsync(DialogueType dialogueType, TextAsset dialogueCSV, Color textColor)
    {
        if (!EnsureTextOptionForPlay())
        {
            Debug.LogError("NovelEventManager: text option is not configured for Play().");
            return;
        }

        textOption.dialogueText =
            dialogueType switch
            {
                DialogueType.Narration => NarrationText,
                DialogueType.Talk => CharacterDialogueText,
                _ => null
            };

        if (textOption.dialogueText == null)
        {
            // Debug.LogError($"想定外の会話タイプ : {setting.dialogueType}");
            return;
        }

        textOption.dialogueText.color = textColor;

        IsPlaying = true;

        List<DialogueData> dialogueData =
            DialogueCSVLoader.LoadCSV(
                dialogueCSV,
                characterKeyDatabase);

        dialogueCts = new CancellationTokenSource();
        currentDialogueTask = mExecutor.StartDialogueAsync(
            textOption,
            dialogueData,
            dialogueCts.Token);
        await currentDialogueTask;

        // 会話中にこのシーンが破棄された(OnDestroyでキャンセル済み)なら、完了通知を出さず呼び出し元ごと打ち切る。
        if (this == null)
        {
            throw new OperationCanceledException();
        }

        IsPlaying = false;

        OnDialogueFinished?.Invoke();
        OnDialogueFinished = null;
    }

    private async Task PlayAsync(TextAsset csv)
    {
        if (csv == null)
            return;

        if (!EnsureTextOptionForPlay())
            return;

        IsPlaying = true;

        List<DialogueData> dialogueData =
            DialogueCSVLoader.LoadCSV(
                csv,
                characterKeyDatabase);

        dialogueCts = new CancellationTokenSource();
        currentDialogueTask = mExecutor.StartDialogueAsync(
            textOption,
            dialogueData,
            dialogueCts.Token);
        await currentDialogueTask;

        // 会話中にこのシーンが破棄された(OnDestroyでキャンセル済み)なら、完了通知を出さず呼び出し元ごと打ち切る。
        if (this == null)
        {
            throw new OperationCanceledException();
        }

        IsPlaying = false;

        OnDialogueFinished?.Invoke();
        OnDialogueFinished = null;
    }

#endregion

#region グラフのノードから呼ばれる再生処理(NovelNodeSource)

    public Task PlayAnimationAsync(AnimationKey animationKey, AnimationClip animationClip, bool preserveFinalState)
    {
        if (animationManager == null) return Task.CompletedTask;
        return animationManager.PlayAnimation(animationKey, animationClip, preserveFinalState);
    }

    // 完了を待たない(BGMは鳴らし続けるため)。
    public void PlaySound(SoundType type, AudioClip audioClip, float volume, float fadeDuration, float delay)
    {
        if (soundHub == null) return;
        soundHub.Play(type, audioClip, volume, fadeDuration, delay, bgmVolumeCap);
    }

    public void LoadScene(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName)) return;

        if (UnityEngine.SceneManagement.SceneUtility.GetBuildIndexByScenePath(sceneName) < 0)
        {
            Debug.LogError($"シーン '{sceneName}' が Build Settings に登録されていません。");
            return;
        }

        UnityEngine.SceneManagement.SceneManager.LoadScene(sceneName);
    }

#endregion

#region Play

    public void Play(NovelGameSettings setting, Action finishAction)
    {
        OnDialogueFinished += finishAction;
        _ = PlayAsync(setting);
    }

    public void Play(TextAsset csv, Action finishAction)
    {
        OnDialogueFinished += finishAction;
        _ = PlayAsync(csv);
    }
#endregion

    private bool EnsureTextOptionForPlay()
    {
        if (commonResourceSettings == null || commonResourceSettings.option == null)
        {
            return false;
        }

        textOption = commonResourceSettings.option;
        textOption.CharacterText = CharacterNamePlate;

        if (textOption.dialogueText == null)
        {
            textOption.dialogueText = CharacterDialogueText != null ? CharacterDialogueText : NarrationText;
        }

        return textOption.dialogueText != null;
    }

#region 会話ループ
    private async Task Novel()
    {
        if(mouse != null)
        {
            mouse.IsControll = false;
        }

        if (eventGraph != null)
        {
            graphCts = new CancellationTokenSource();
            RuntimeNodeExecutor executor = new RuntimeNodeExecutor(eventGraph, new NovelNodeSource(this));
            try
            {
                await executor.RunAsync(graphCts.Token);
            }
            catch (OperationCanceledException)
            {
                // シーン破棄などで中断された。後続のシーン遷移もしない。
                return;
            }
            catch (Exception e)
            {
                Debug.LogException(e, this);
            }
        }

        if(mouse != null)
        {
            mouse.IsControll = true;
        }


        if (string.IsNullOrEmpty(SceneName))
        {
           // Debug.LogError("SceneName が設定されていません。");
            return;
        }

        int buildIndex = UnityEngine.SceneManagement.SceneUtility.GetBuildIndexByScenePath(SceneName);
        if (buildIndex < 0)
        {
            Debug.LogError($"シーン '{SceneName}' が Build Settings に登録されていません。");
            return;
        }


        UnityEngine.SceneManagement.SceneManager.LoadScene(SceneName);
    }

#endregion

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.RightArrow) && !PauseManager.IsPaused)
        {
            _ = SkipToSceneAsync();
        }

        HandleFastForward();
    }

    private void HandleFastForward()
    {
        if (commonResourceSettings == null || commonResourceSettings.option == null)
        {
            return;
        }

        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "Tutorial") return;

        bool holding = Input.GetKey(fastForwardKey) && !PauseManager.IsPaused;

        mExecutor?.SetSkip(holding);

        if (holding && !isFastForwarding)
        {
            isFastForwarding = true;
            commonResourceSettings.option.typingSpeed = fastForwardTypingSpeed;
        }
        else if (!holding && isFastForwarding)
        {
            isFastForwarding = false;
            commonResourceSettings.option.typingSpeed = defaultTypingSpeed;
        }
    }

    private void OnDestroy()
    {
        // シーン遷移などで破棄されたら、実行中のグラフも止める(次のノードへ進まない)。
        graphCts?.Cancel();
        // 会話の途中で破棄された場合(一時停止→スタートに戻る等)も、会話ループを止める。
        dialogueCts?.Cancel();
    }

    private void OnDisable()
    {
        if (isFastForwarding && commonResourceSettings != null && commonResourceSettings.option != null)
        {
            commonResourceSettings.option.typingSpeed = defaultTypingSpeed;
        }

        isFastForwarding = false;
        mExecutor?.SetSkip(false);
    }

    private async Task SkipToSceneAsync()
    {
        // 実行中の会話コルーチンにキャンセルを伝え、実際に止まるまで待ってから遷移する。
        // これをせずにLoadSceneだけ呼ぶと、裏で会話ループがゾンビ状態のまま動き続け、
        // 新しいシーンのテキストに書き込みが競合して文字が割り込むことがある。
        dialogueCts?.Cancel();

        if (currentDialogueTask != null)
        {
            try
            {
                await currentDialogueTask;
            }
            catch
            {
                // キャンセルによる例外は無視する。
            }
        }
        

        // 次のシーンに破棄済みのTextMeshPro参照などを持ち越さないよう、共有データを解放してから遷移する。
        commonResourceSettings?.option?.Clear();
        IsPlaying = false;
        OnDialogueFinished = null;

    }

}