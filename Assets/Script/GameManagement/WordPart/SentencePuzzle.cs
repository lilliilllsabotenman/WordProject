using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

/// <summary>
/// 「単語を選んで文を組み立て、正誤を判定する」部分だけを担う共通部品。
/// ライフ・制限時間・演出などのルールは持たず、判定結果を呼び出し側(BattleManager / WordPartManager)へ渡す。
/// </summary>
public class SentencePuzzle
{
    private readonly MouseControlBase mouse;
    private readonly Func<bool, Task> answered;

    private readonly SentenceJudgement judgement = new();
    private readonly WordSlot wordSlot;
    private readonly SentenceCardPlacer placer;
    private readonly WordManager wordManager;

    private SentenceTemplate template;
    private SentenceLayoutData layoutData;
    private bool acceptInput;

    /// <summary>単語の選択を受け付けるか。判定中・会話中はfalseにする。</summary>
    public bool AcceptInput
    {
        get => acceptInput;
        set
        {
            acceptInput = value;
            if (mouse != null) mouse.IsControll = value;
        }
    }

    /// <param name="answered">スロットが全部埋まったときに、正誤を渡して呼ぶ処理。</param>
    public SentencePuzzle(
        Transform wordContainer,
        Transform sentenceLayoutAnchor,
        MouseControlBase mouse,
        List<WordObject> wordObjects,
        List<WordAsset> wordPool,
        Func<bool, Task> answered,
        Action wordPlaced = null)
    {
        this.mouse = mouse;
        this.answered = answered;

        placer = new SentenceCardPlacer(wordContainer, sentenceLayoutAnchor);
        wordSlot = new WordSlot(OnFulled, new WordSlotFiller(), wordPlaced);
        wordManager = new WordManager(wordObjects, wordPool);

        if (mouse != null) mouse.MouseSubscrive(OnWordClicked);
    }

    /// <summary>出題する文を設定し、スロットと単語を並べる。</summary>
    public void SetQuestion(SentenceTemplate template, SentenceLayoutData layoutData)
    {
        this.template = template;
        this.layoutData = layoutData;

        judgement.SetAnswer(template);
        ResetQuestion();
    }

    /// <summary>同じ文のまま、スロットを空にして単語を配り直す。</summary>
    public void ResetQuestion()
    {
        wordSlot.Initialize(template, placer.Place(template, layoutData));
        wordManager.Initialize(template);
    }

    public void ShowWords()
    {
        wordManager.ActivateObjects();
    }

    public void HideWords()
    {
        wordManager.DeactivateAll();
    }

    private void OnWordClicked(WordAsset word)
    {
        if (!acceptInput) return;

        wordSlot.AddWord(word);
    }

    private async void OnFulled(List<WordAsset> words)
    {
        try
        {
            await answered(judgement.Judgement(words));
        }
        catch (OperationCanceledException)
        {
            // 判定後の演出中にシーンを抜けた(一時停止→スタートに戻る等)。以降の進行はしない。
        }
    }
}
