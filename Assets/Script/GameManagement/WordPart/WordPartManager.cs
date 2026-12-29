using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MyTween;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// バトル以外の単語パート(恋愛パートなど)の進行役(Issue #15の土台)。
/// 「会話 → 文の組み立て → 正誤ごとの会話」を出題の数だけ繰り返し、最後に次のシーンへ進む。
/// ライフ・制限時間・ゲームオーバーは持たない。
/// 好感度や分岐などの独自ルールは、このクラスを継承してOnAnsweredAsync / OnFinishedを上書きして足す。
/// </summary>
public class WordPartManager : MonoBehaviour
{
    [Header("パートの内容")]
    [SerializeField, Label("パートデータ")] private WordPartData partData;

    [Header("会話パート用NovelEventManager")]
    [SerializeField, Label("会話マネージャー")] private NovelEventManager novelEventManager;

    [Header("文の組み立てカード")]
    [SerializeField, Label("単語カードの親")] private Transform wordContainer;
    [SerializeField, Label("文の配置位置")] private Transform sentenceLayoutAnchor;

    [Header("単語選択用マウスカーソル")]
    [SerializeField, Label("マウスカーソル")] private MouseControlBase mouse;

    [Header("判定後、次の処理までの間")]
    [SerializeField, Label("判定後の待ち時間(秒)")] private float judgeDelay = 0.5f;

    [Header("終わった後に進むシーン")]
    [SerializeField, Label("次のシーン名")] private string nextSceneName;

    private SentencePuzzle puzzle;
    private TaskCompletionSource<bool> answer;

    private async void Start()
    {
        if (partData == null)
        {
            Debug.LogError("WordPartManager: パートデータが未設定です。", this);
            return;
        }

        puzzle = new SentencePuzzle(
            wordContainer,
            sentenceLayoutAnchor,
            mouse,
            new List<WordObject>(FindObjectsByType<WordObject>(FindObjectsSortMode.None)),
            partData.wordPool,
            OnSentenceCompleted);

        puzzle.AcceptInput = false;
        puzzle.HideWords();

        try
        {
            foreach (WordPartQuestion question in partData.questions)
            {
                await PlayQuestionAsync(question);
            }
        }
        catch (OperationCanceledException)
        {
            // 途中でシーンを抜けた(一時停止→スタートに戻る等)。以降の進行はしない。
            return;
        }

        OnFinished();
    }

    /// <summary>
    /// 1回答えるたびに、正誤ごとの会話より前に呼ばれる。好感度の増減などはここに足す。
    /// </summary>
    protected virtual Task OnAnsweredAsync(WordPartQuestion question, bool correct)
    {
        return Task.CompletedTask;
    }

    /// <summary>
    /// 全部の出題が終わったときに呼ばれる。結果に応じて行き先を変える場合は上書きする。
    /// </summary>
    protected virtual void OnFinished()
    {
        if (string.IsNullOrEmpty(nextSceneName)) return;

        SceneManager.LoadScene(nextSceneName);
    }

    private async Task PlayQuestionAsync(WordPartQuestion question)
    {
        if (question.sentenceTemplate == null)
        {
            Debug.LogError("WordPartManager: 組み立てる文が未設定の出題を飛ばします。", this);
            return;
        }

        await PlayDialogueAsync(question.introDialogue);

        bool correct;
        do
        {
            correct = await AskAsync(question);

            await OnAnsweredAsync(question, correct);
            await PlayDialogueAsync(correct ? question.correctDialogue : question.incorrectDialogue);
        }
        while (!correct && question.retryOnIncorrect);
    }

    private async Task<bool> AskAsync(WordPartQuestion question)
    {
        answer = new TaskCompletionSource<bool>();

        puzzle.SetQuestion(question.sentenceTemplate, question.sentenceLayoutData);
        puzzle.AcceptInput = true;

        bool correct = await answer.Task;

        puzzle.HideWords();
        return correct;
    }

    private async Task OnSentenceCompleted(bool correct)
    {
        // 判定待ちの間に追加でクリックされて二重判定にならないようにする。
        puzzle.AcceptInput = false;

        await TweenActions.AnimateAsync(judgeDelay, null, _ => { });

        answer.TrySetResult(correct);
    }

    private async Task PlayDialogueAsync(NovelGameSettings dialogue)
    {
        if (dialogue == null || novelEventManager == null) return;

        await novelEventManager.PlayAsync(dialogue);
    }
}
