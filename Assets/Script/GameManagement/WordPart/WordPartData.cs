using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// バトル以外の単語パート(恋愛パートなど)1本分の内容。出題を上から順に進める。
/// </summary>
[CreateAssetMenu(menuName = "Game/Word Part Data")]
public class WordPartData : ScriptableObject
{
    [Header("出題(上から順に進む)")]
    public List<WordPartQuestion> questions = new();

    [Header("選択肢に混ぜる単語(正解の単語は自動で入る)")]
    public List<WordAsset> wordPool = new();
}

[System.Serializable]
public class WordPartQuestion
{
    [Header("出題前の会話(任意)")]
    public NovelGameSettings introDialogue;

    [Header("組み立てる文と、その配置")]
    public SentenceTemplate sentenceTemplate;
    public SentenceLayoutData sentenceLayoutData;

    [Header("正解したときの会話(任意)")]
    public NovelGameSettings correctDialogue;

    [Header("間違えたときの会話(任意)")]
    public NovelGameSettings incorrectDialogue;

    [Header("間違えたら同じ出題をやり直す(オフなら次へ進む)")]
    public bool retryOnIncorrect = true;
}
