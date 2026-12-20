using System.Collections.Generic;
using UnityEngine;

public class GameManagement : MonoBehaviour
{
    [Header("ゲーム全体の進行データ")]
    [SerializeField, Label("進行データ")] private GameSequenceData gameData;

    [Header("会話パート用NovelEventManager")]
    [SerializeField, Label("会話マネージャー")] private NovelEventManager novelEventManager;

    [Header("敵の文字表示・制限時間管理(ラウンド毎にAnchor位置へ生成するプレハブ)")]
    [SerializeField, Label("文字表示プレハブ")] private TextScaleAnimation textPrefab;
    [SerializeField, Label("文字表示の生成位置")] private Transform textAnchor;

    [Header("敵のスプライト表示")]
    [SerializeField, Label("敵スプライト")] private SpriteRenderer enemySprite;

    [Header("反論組み立てカード")]
    [SerializeField, Label("単語カードの親")] private Transform wordContainer;
    [SerializeField, Label("文の配置位置")] private Transform sentenceLayoutAnchor;

    [Header("プレイヤーライフ管理")]
    [SerializeField, Label("ライフ管理")] private LifeManager lifeManager;

    [Header("単語選択用マウスカーソル")]
    [SerializeField, Label("マウスカーソル")] private MouseControlBase mouse;

    [Header("BGM/SE再生用ハブ")]
    [SerializeField, Label("サウンドハブ")] private SoundHub soundHub;

    [Header("バトルBGM音量上限(クロスフェード時にこの値を超えない)")]
    [SerializeField, Label("BGM音量上限"), Range(0f, 1f)] private float battleBgmVolumeCap = 1f;

    [Header("クリア文字表示用")]
    [SerializeField, Label("クリア文字")] private TMPro.TextMeshProUGUI ClearText;

    [Header("正解/不正解の判定後、次の処理までの間")]
    [SerializeField, Label("判定後の待ち時間(秒)")] private float judgeDelay = 0.5f;

    [Header("判定SE")]
    [SerializeField, Label("完成SE")] private SoundData completeSE;
    [SerializeField, Label("正解SE")] private SoundData successSE;
    [SerializeField, Label("不正解SE")] private SoundData failureSE;

    private RoundManager roundManager;
    private BattleManager battleManager;

    private void Awake()
    {
        NovelAnimationManager animationManager = new NovelAnimationManager(
            FindObjectsByType<NovelAnimationObject>(FindObjectsSortMode.None));

        battleManager = new BattleManager(
            textPrefab,
            textAnchor,
            enemySprite,
            wordContainer,
            sentenceLayoutAnchor,
            lifeManager,
            mouse,
            new List<WordObject>(FindObjectsByType<WordObject>(FindObjectsSortMode.None)),
            new List<WordAsset>(Resources.LoadAll<WordAsset>("WordSettings/WordAssets")),
            animationManager,
            soundHub,
            completeSE,
            successSE,
            failureSE,
            ClearText,
            gameData.rounds.Count - 1,
            judgeDelay
        );

        roundManager = new RoundManager(
            gameData,
            novelEventManager,
            battleManager,
            soundHub,
            animationManager,
            Clear,
            GameOver,
            battleBgmVolumeCap);

        roundManager.InitializeCurrentRound();
    }

#if UNITY_EDITOR
    // デバッグ用: F1で現在のラウンドを強制的に正解扱いにする。
    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.F1) && !PauseManager.IsPaused)
        {
            battleManager.DebugForceCorrect();
        }
    }
#endif

    private void Clear()
    {
        UnityEngine.SceneManagement.SceneManager.LoadScene("End");
    }

    private void GameOver()
    {
        UnityEngine.SceneManagement.SceneManager.LoadScene("BeginPlay");
    }
}